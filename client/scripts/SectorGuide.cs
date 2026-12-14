using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Sim.Data;

namespace IRGuild.Client;

/// <summary>Industry register for the client. Lists filter first, so a hidden good cannot leave an empty heading.</summary>
internal sealed class SectorGuide
{
    private readonly GameData _data;
    private readonly Dictionary<string, Sector> _sectors;
    private readonly Dictionary<string, Color> _inks;
    private readonly HashSet<(string view, string sector)> _folded = new();

    public SectorGuide(GameData data)
    {
        _data = data;
        _sectors = data.Sectors.ToDictionary(s => s.Id);
        _inks = data.Sectors.ToDictionary(s => s.Id, s => InkOnPaper(new Color(s.Colour)));
    }

    // The two pale pigments in the approved plate need darker impressions to clear 3:1 on ledger paper.
    // Check any new pigments as well. Relative luminance is computed in linear RGB.
    private static Color InkOnPaper(Color ink)
    {
        if (ink == Palette.Ochre) return new Color("916c2b");
        if (ink == Palette.Gamboge) return new Color("a37f29");
        static float Luminance(Color rgb)
        {
            var c = rgb.SrgbToLinear();
            return .2126f * c.R + .7152f * c.G + .0722f * c.B;
        }
        float paper = Luminance(Palette.Paper) + .05f;
        while (paper / (Luminance(ink) + .05f) < 3.01f) ink = ink.Darkened(.025f);
        return ink;
    }

    public void Reveal(string view, string sector) => _folded.Remove((view, sector));
    public Color Ink(string sector) => _inks.GetValueOrDefault(sector, Palette.InkSoft);
    public Color Tint(string sector) => Palette.Paper.Lerp(Ink(sector), .25f);
    public string FamilySector(ArtsData.Family family, ArtsData data)
    {
        var methods = data.InFamily(family.Id).ToList();
        foreach (string type in family.SimTypes.Concat(methods.Select(m => m.Building)))
            if (_data.BuildingTypes.FirstOrDefault(b => b.Id == type) is { } building) return building.Sector;
        foreach (var method in methods)
            if (_data.Goods.FirstOrDefault(g => g.Id == method.OutputGood) is { } good) return good.Sector;
        return "";   // Historical families without a corresponding simulation trade follow the register.
    }

    public BuildingType Works(string type) => _data.BuildingTypes[_data.BuildingTypeIndex(type)];
    private int Order(string id) => _sectors.GetValueOrDefault(id)?.Index ?? int.MaxValue;
    public static int Stage(Good good) => good.Category switch
    {
        "raw_material" => 0, "intermediate" => 1, "consumer" => 2, _ => 3,
    };
    public int Stage(BuildingType type) => Stage(_data.Goods[_data.Recipes[type.Recipe].Outputs[0].Good]);

    public IEnumerable<IGrouping<string, T>> Groups<T>(IEnumerable<T> source, Func<T, string> sector)
        => source.GroupBy(sector).OrderBy(group => Order(group.Key));

    public IEnumerable<(VBoxContainer rows, T item)> Goods<T>(Container parent, string view, IEnumerable<T> source, Func<T, Good> good)
    {
        foreach (var group in Groups(source, item => good(item).Sector))
        {
            var rows = Section(parent, view, group.Key, group.Count());
            foreach (var item in group.OrderBy(item => Stage(good(item)))) yield return (rows, item);
        }
    }

    public IEnumerable<(VBoxContainer rows, T item)> Buildings<T>(Container parent, string view, IEnumerable<T> source, Func<T, BuildingType> type)
    {
        foreach (var group in Groups(source, item => type(item).Sector))
        {
            var rows = Section(parent, view, group.Key, group.Count());
            foreach (var item in group.OrderBy(item => Stage(type(item)))) yield return (rows, item);
        }
    }

    /// <summary>Collapse the rows in place. Keep the header focused, and preserve fold state across month ticks.</summary>
    public VBoxContainer Section(Container parent, string view, string id, int count)
    {
        var rows = Ui.Column(parent.GetThemeConstant("separation"));
        if (_sectors.TryGetValue(id, out var sector))
        {
            var key = (view, id);
            rows.Visible = !_folded.Contains(key);
            var head = new Button
            {
                ToggleMode = true, FocusMode = Control.FocusModeEnum.All, Alignment = HorizontalAlignment.Left,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand,
                Text = sector.Name, Icon = Swatch(id), TooltipText = sector.Name,
            };
            head.AddThemeFontSizeOverride("font_size", Ui.Scale(14));
            head.AddThemeConstantOverride("h_separation", 9);
            foreach (var state in new[] { "normal", "pressed", "hover", "hover_pressed" })
            {
                var box = UiTheme.Box(state.StartsWith("hover", StringComparison.Ordinal) ? Tint(id).Lightened(.22f) : Tint(id),
                    Ink(id), 0, 0, 10, 3);
                box.ContentMarginRight = 66;
                head.AddThemeStyleboxOverride(state, box);
            }
            foreach (var state in new[] { "", "_pressed", "_hover", "_hover_pressed", "_focus" })
                head.AddThemeColorOverride("font" + state + "_color", Palette.Ink);
            var tail = Ui.Label("", 13, Palette.Ink);
            tail.MouseFilter = Control.MouseFilterEnum.Ignore;
            tail.HorizontalAlignment = HorizontalAlignment.Right;
            tail.VerticalAlignment = VerticalAlignment.Center;
            head.AddChild(tail);
            tail.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            tail.OffsetRight = -10;
            void Display(bool open)
            {
                rows.Visible = open;
                tail.Text = count + (open ? "   ▾" : "   ▸");
            }
            head.SetPressedNoSignal(rows.Visible);
            Display(rows.Visible);
            head.Toggled += open =>
            {
                if (open) _folded.Remove(key); else _folded.Add(key);
                Display(open);
            };
            parent.AddChild(head);
        }
        parent.AddChild(rows);
        return rows;
    }

    /// <summary>Compact pickers retain each option's original index for the command or chart.</summary>
    public void PickList(OptionButton picker, IEnumerable<(int index, string name, string sector, int stage)> choices, int selected)
    {
        picker.Clear();
        foreach (var group in Groups(choices, c => c.sector))
        {
            if (_sectors.TryGetValue(group.Key, out var s)) picker.AddSeparator(s.Name);
            foreach (var item in group.OrderBy(c => c.stage))
            {
                picker.AddIconItem(Swatch(group.Key), item.name, item.index);
                if (item.index == selected) picker.Selected = picker.ItemCount - 1;
            }
        }
    }

    /// <summary>The order sheet has a sentence-style popup. Its group headings toggle without picking a good.</summary>
    public void OrderChoices(PopupMenu popup, List<(string Name, string Note, string Value)> options, Action<string> pick)
    {
        const string view = "order-picker";
        var choices = options.Select((o, i) => (good: _data.Goods.FirstOrDefault(g => g.Id == o.Value), index: i))
            .Where(x => x.good != null).ToArray();
        var groups = Groups(choices, x => x.good!.Sector).ToList();
        popup.HideOnItemSelection = false;
        void Populate()
        {
            popup.Clear();
            foreach (var group in groups)
            {
                if (_sectors.TryGetValue(group.Key, out var s))
                {
                    bool closed = _folded.Contains((view, s.Id));
                    popup.AddIconItem(Swatch(s.Id), $"{s.Name}   {group.Count()}   {(closed ? "▸" : "▾")}", options.Count + s.Index);
                    if (closed) continue;
                }
                foreach (var item in group.OrderBy(x => Stage(x.good!)))
                {
                    var (name, note, _) = options[item.index];
                    popup.AddItem("     " + name + (note == "" ? "" : "  ·  " + note), item.index);
                }
            }
            int toggle = options.FindIndex(o => o.Value == "");
            if (toggle >= 0) popup.AddItem(options[toggle].Name, toggle);
        }
        Populate();
        popup.IdPressed += id =>
        {
            if (id < options.Count)
            {
                popup.Hide();
                pick(options[(int)id].Value);
                return;
            }
            var key = (view, _data.Sectors[(int)id - options.Count].Id);
            if (!_folded.Add(key)) _folded.Remove(key);
            Populate();
            popup.ResetSize();
        };
    }

    public static void Align(IEnumerable<GridContainer> grids)
    {
        // Measure after the grids enter the tree and inherit the game's fonts.
        var first = grids.First();
        if (!first.IsInsideTree())
        {
            first.Ready += () => Align(grids);
            return;
        }
        var columns = grids.SelectMany(grid => grid.GetChildren().OfType<Control>()
            .Select((child, index) => (child, column: index % grid.Columns))).GroupBy(c => c.column);
        foreach (var column in columns)
        {
            float width = column.Max(c => c.child.GetCombinedMinimumSize().X);
            foreach (var (child, _) in column)
            {
                child.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                child.CustomMinimumSize = new Vector2(width, child.CustomMinimumSize.Y);
            }
        }
    }

    private readonly Dictionary<string, Texture2D> _swatches = new();
    public Texture2D Swatch(string id)
    {
        if (_swatches.TryGetValue(id, out var texture)) return texture;
        int size = Ui.Scale(11);
        using var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        image.Fill(Ink(id));
        return _swatches[id] = ImageTexture.CreateFromImage(image);
    }

    // The small, static icon helpers also serve the Compendium before any session exists.
    private static SectorGuide? _active;
    public static SectorGuide Active
    {
        get => _active ??= new SectorGuide(GameData.LoadEmbedded());
        set => _active = value;
    }

    private readonly Dictionary<string, Texture2D?> _goods = new();
    public Texture2D? GoodIcon(string id)
    {
        if (_goods.TryGetValue(id, out var cached)) return cached;
        string file = id switch { "raw_rubber" => "rubber", "soda" => "soda_alkali", "telephony" => "telephone", _ => id };
        var original = Widgets.Kit.Tex($"res://assets/goods/{file}.svg");
        var good = _data.Goods.FirstOrDefault(g => g.Id == id);
        if (original == null || good == null || !_inks.TryGetValue(good.Sector, out var ink)) return _goods[id] = original;

        // Imported textures also work in exported builds, where the source SVG isn't present.
        // The older drawings of telephones, cars and petroleum have different frames from their
        // current categories. Take only the central illustration and use the data's category frame.
        string frame = good.Category == "capital" ? "technology" : good.Category;
        var blank = Widgets.Kit.Tex($"res://assets/goods/frame_{frame}.svg");
        if (blank == null) return _goods[id] = original;
        using var image = blank.GetImage();
        using var art = original.GetImage();
        int width = image.GetWidth(), height = image.GetHeight();
        if (art.GetWidth() != width || art.GetHeight() != height) art.Resize(width, height);
        var wash = Tint(good.Sector);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            var pixel = image.GetPixel(x, y);
            if (pixel.A <= 0) continue;
            float r = new Vector2((x + .5f) * 64 / width - 32, (y + .5f) * 64 / height - 32).Length();
            if (r <= 21.6f) pixel = art.GetPixel(x, y);
            if (r < 24 && pixel.IsEqualApprox(Palette.Paper)) pixel = wash;
            else if (r >= 24 && pixel.V > .22f && pixel.V < .85f) pixel = new Color(ink, pixel.A);
            image.SetPixel(x, y, pixel);
        }
        image.GenerateMipmaps();
        return _goods[id] = ImageTexture.CreateFromImage(image);
    }

    private readonly Dictionary<(string, Texture2D), Texture2D> _badges = new();
    public Texture2D? Badge(string sector, Texture2D? art)
    {
        if (!_sectors.ContainsKey(sector)) return art;
        art ??= Widgets.Kit.Icon("factory");
        if (art == null) return Swatch(sector);
        if (_badges.TryGetValue((sector, art), out var cached)) return cached;
        using var source = art.GetImage();
        source.Convert(Image.Format.Rgba8);
        int w = source.GetWidth(), h = source.GetHeight();
        int pad = Math.Max(3, w / 13), rule = Math.Max(2, w / 23);
        using var plate = Image.CreateEmpty(w + 2 * pad, h + 2 * pad, false, Image.Format.Rgba8);
        plate.Fill(Ink(sector));
        plate.FillRect(new Rect2I(rule, rule, w + 2 * (pad - rule), h + 2 * (pad - rule)), Tint(sector));
        plate.BlendRect(source, new Rect2I(0, 0, w, h), new Vector2I(pad, pad));
        plate.GenerateMipmaps();
        return _badges[(sector, art)] = ImageTexture.CreateFromImage(plate);
    }
}
