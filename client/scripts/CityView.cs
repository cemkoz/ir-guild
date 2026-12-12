using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>
/// The town layer: a plan of one city with its building plots. Empty plots can be clicked to build;
/// your own works can be clicked to manage them; hovering anything shows details.
/// Plot geometry comes from res://assets/city/&lt;city&gt;_plots.json when the art set provides one
/// ({"size":[w,h], "background":"res://…", "plots":{"riverside-1":[x,y,w,h], …}}), otherwise from a
/// procedural plan: a river across the middle (riverside plots and wharves), streets to the north (town plots),
/// fields to the south-west and pit-heads to the south-east.
/// </summary>
public partial class CityView : Control
{
    private GameSession? _game;
    public string City { get; private set; } = "";
    /// <summary>Clicked plot id and the building on it, if any.</summary>
    public event Action<string, BuildingSnapshot?>? PlotClicked;
    public event Action? BackRequested;

    private Vector2 _size = new(1200, 800);
    private Texture2D? _background;
    private readonly Dictionary<string, Rect2> _plots = new();
    private string? _hover;
    private readonly Dictionary<string, Texture2D?> _sprites = new();

    private const float RiverY = 400, RiverHalfWidth = 26;

    /// <summary>Building type id → sprite in res://assets/buildings/.</summary>
    private static readonly Dictionary<string, string> SpriteFile = new()
    {
        ["farm"] = "farm", ["coal_pit"] = "colliery", ["iron_mine"] = "iron_mine", ["import_house"] = "warehouse",
        ["blast_furnace"] = "blast_furnace", ["hardware_workshop"] = "hardware_workshop", ["cutlery_workshop"] = "cutlers_workshop",
        ["spinning_mill"] = "spinning_mill", ["weaving_shed"] = "weaving_shed",
    };

    public override void _Ready()
    {
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Stop;
        TooltipText = " "; // enables _GetTooltip
        var back = Ui.Button("‹ Britain", () => BackRequested?.Invoke(), "Back to the map of Britain (Esc, or scroll out)");
        back.Position = new Vector2(12, 12);
        AddChild(back);
    }

    public void Bind(GameSession game) => _game = game;

    public void Open(string city)
    {
        City = city;
        _hover = null;
        _plots.Clear();
        _background = null;
        _size = new Vector2(1200, 800);
        string path = $"res://assets/city/{city}_plots.json";
        if (FileAccess.FileExists(path))
        {
            var root = Json.ParseString(FileAccess.GetFileAsString(path)).AsGodotDictionary();
            if (root.TryGetValue("size", out var sz)) { var a = sz.AsGodotArray(); _size = new Vector2((float)a[0].AsDouble(), (float)a[1].AsDouble()); }
            if (root.TryGetValue("background", out var bg) && ResourceLoader.Exists(bg.AsString())) _background = GD.Load<Texture2D>(bg.AsString());
            if (root.TryGetValue("plots", out var pl))
                foreach (var (k, v) in pl.AsGodotDictionary())
                {
                    var r = v.AsGodotArray();
                    _plots[k.AsString()] = new Rect2((float)r[0].AsDouble(), (float)r[1].AsDouble(), (float)r[2].AsDouble(), (float)r[3].AsDouble());
                }
        }
        // Procedural positions for any plot the art file doesn't place.
        var snap = _game!.CitySnap(city);
        foreach (var kind in snap.Plots.Select(p => p.Kind).Distinct())
        {
            var ids = snap.Plots.Where(p => p.Kind == kind).Select(p => p.Id).ToList();
            for (int i = 0; i < ids.Count; i++)
                if (!_plots.ContainsKey(ids[i])) _plots[ids[i]] = ProceduralPlot(kind, i, ids.Count);
        }
        QueueRedraw();
    }

    private static Rect2 ProceduralPlot(string kind, int i, int n)
    {
        var plot = new Vector2(118, 78);
        // Alternate banks for water plots; two rows elsewhere.
        switch (kind)
        {
            case "riverside":
            {
                int col = i / 2;
                bool north = i % 2 == 0;
                float x = 70 + col * 200;
                return new Rect2(x, north ? RiverY - RiverHalfWidth - 14 - plot.Y : RiverY + RiverHalfWidth + 14, plot);
            }
            case "wharf":
            {
                int col = i / 2;
                bool north = i % 2 == 0;
                float x = 720 + col * 150;
                return new Rect2(x, north ? RiverY - RiverHalfWidth - 14 - plot.Y : RiverY + RiverHalfWidth + 14, plot);
            }
            case "town":
            {
                int perRow = Math.Max(4, (n + 1) / 2);
                int row = i / perRow, col = i % perRow;
                float span = 1200 - 2 * 250;
                float step = perRow > 1 ? Math.Min(150, (span - plot.X) / (perRow - 1)) : 0;
                return new Rect2(250 + col * step, 70 + row * 120, plot);
            }
            case "field":
            {
                int row = i / 3, col = i % 3;
                return new Rect2(40 + col * 150, 560 + row * 110, plot);
            }
            default: // pithead
            {
                int row = i / 3, col = i % 3;
                return new Rect2(740 + col * 150, 560 + row * 110, plot);
            }
        }
    }

    // ───────────── coordinates ─────────────

    private (float s, Vector2 o) Xf()
    {
        float s = Mathf.Min(Size.X / _size.X, Size.Y / _size.Y);
        return (s, (Size - _size * s) / 2);
    }

    private Rect2 ToScreen(Rect2 r)
    {
        var (s, o) = Xf();
        return new Rect2(r.Position * s + o, r.Size * s);
    }

    private Vector2 ToScreen(Vector2 p)
    {
        var (s, o) = Xf();
        return p * s + o;
    }

    private string? PlotAt(Vector2 screen)
    {
        foreach (var (id, r) in _plots) if (ToScreen(r).Grow(4).HasPoint(screen)) return id;
        return null;
    }

    // ───────────── input ─────────────

    public override void _GuiInput(InputEvent e)
    {
        if (_game is null) return;
        if (e is InputEventMouseMotion mm)
        {
            var h = PlotAt(mm.Position);
            if (h != _hover) { _hover = h; QueueRedraw(); }
            MouseDefaultCursorShape = h != null ? CursorShape.PointingHand : CursorShape.Arrow;
        }
        else if (e is InputEventMouseButton { Pressed: true } mb)
        {
            if (mb.ButtonIndex == MouseButton.WheelDown) { BackRequested?.Invoke(); AcceptEvent(); return; }
            if (mb.ButtonIndex != MouseButton.Left) return;
            var id = PlotAt(mb.Position);
            if (id == null) return;
            PlotClicked?.Invoke(id, Occupant(id));
            AcceptEvent();
        }
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (Visible && e is InputEventKey { Pressed: true, Keycode: Key.Escape }) { BackRequested?.Invoke(); GetViewport().SetInputAsHandled(); }
    }

    private BuildingSnapshot? Occupant(string plotId)
    {
        var p = _game!.CitySnap(City).Plots.FirstOrDefault(x => x.Id == plotId);
        return p?.Building is long b ? _game.Snap.Buildings.FirstOrDefault(x => x.Id == b) : null;
    }

    public override string _GetTooltip(Vector2 atPosition)
    {
        if (_game is null) return "";
        var id = PlotAt(atPosition);
        if (id == null) return "";
        var plot = _game.CitySnap(City).Plots.First(p => p.Id == id);
        string kind = KindName(plot.Kind);
        var b = Occupant(id);
        if (b == null)
        {
            var fits = _game.Data.BuildingTypes.Where(t => t.FitsPlot(plot.Kind)).Select(t => t.Name).ToList();
            return $"Empty {kind} plot\nSuits: {string.Join(", ", fits)}\nClick to build.";
        }
        var firm = _game.Snap.Firms.First(f => f.Id == b.Firm);
        string name = _game.Data.BuildingTypes[_game.Data.BuildingTypeIndex(b.Type)].Name;
        string owner = firm.IsPlayer ? "Yours" : $"Owned by {firm.Name}";
        string size = b.Level > 1 ? $" (size {b.Level})" : "";
        string profit = (b.ProfitLastMonth >= 0 ? "+" : "") + Ui.Money(b.ProfitLastMonth) + " last month";
        return $"{name}{size}\n{owner}\nRan {b.BatchesLastMonth} of {b.CapacityPerMonth} batches · {profit}" +
               (firm.IsPlayer ? "\nClick to manage." : "");
    }

    public static string KindName(string kind) => kind switch
    {
        "riverside" => "riverside (water power)",
        "wharf" => "wharf",
        "town" => "town",
        "field" => "field",
        "pithead" => "pit-head",
        _ => kind,
    };

    // ───────────── drawing ─────────────

    private Texture2D? Sprite(string type)
    {
        if (_sprites.TryGetValue(type, out var t)) return t;
        string path = $"res://assets/buildings/{(SpriteFile.TryGetValue(type, out var f) ? f : type)}.svg";
        t = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        _sprites[type] = t;
        return t;
    }

    public override void _Draw()
    {
        if (_game is null || City == "") return;
        var (s, _) = Xf();
        DrawRect(new Rect2(Vector2.Zero, Size), UiTheme.Sea.Lerp(UiTheme.Land, 0.85f));
        if (_background != null) DrawTextureRect(_background, ToScreen(new Rect2(Vector2.Zero, _size)), false);
        else DrawProceduralGround(s);

        var font = GetThemeDefaultFont();
        var snap = _game.CitySnap(City);
        foreach (var plot in snap.Plots)
        {
            if (!_plots.TryGetValue(plot.Id, out var wr)) continue;
            var r = ToScreen(wr);
            bool hover = plot.Id == _hover;
            var b = plot.Building is long bid ? _game.Snap.Buildings.FirstOrDefault(x => x.Id == bid) : null;
            if (b == null)
            {
                DrawRect(r, new Color(UiTheme.Parchment, hover ? 0.9f : 0.45f));
                DashedRect(r, hover ? UiTheme.Gold : new Color(UiTheme.Ink, 0.45f), hover ? 2.5f : 1.2f);
                string lbl = plot.Kind == "pithead" ? "pit-head" : plot.Kind;
                var sz = font.GetStringSize(lbl, HorizontalAlignment.Left, -1, Ui.Scale(11));
                DrawString(font, r.GetCenter() + new Vector2(-sz.X / 2, 5), lbl, HorizontalAlignment.Left, -1, Ui.Scale(11), new Color(UiTheme.Ink, 0.55f));
                continue;
            }
            bool mine = b.Firm == _game.Me;
            if (hover || mine) DrawRect(r.Grow(3), new Color(mine ? UiTheme.Gold : UiTheme.Ink, hover ? 0.55f : 0.3f));
            var tex = Sprite(b.Type);
            if (tex != null)
            {
                var ts = tex.GetSize();
                float k = Mathf.Min(r.Size.X / ts.X, r.Size.Y / ts.Y);
                var dst = new Rect2(r.GetCenter() - ts * k / 2, ts * k);
                DrawTextureRect(tex, dst, false);
            }
            else DrawRect(r, UiTheme.ParchmentDark);
            // Owner pennant: gold for you, grey for rivals; size number if expanded.
            var flagAt = r.Position + new Vector2(r.Size.X - 6, 4);
            DrawLine(flagAt, flagAt + new Vector2(0, 22 * s + 6), UiTheme.Ink, 1.5f);
            DrawColoredPolygon(new[] { flagAt, flagAt + new Vector2(-16, 5), flagAt + new Vector2(0, 10) }, mine ? UiTheme.Gold : UiTheme.Rival);
            if (b.Level > 1)
                DrawString(font, r.Position + new Vector2(4, Ui.Scale(13)), $"×{b.Level}", HorizontalAlignment.Left, -1, Ui.Scale(12), UiTheme.Ink);
            if (b.Status != "Working")
                DrawCircle(r.Position + new Vector2(10, r.Size.Y - 10), 6, UiTheme.Bad);
        }

        // Title cartouche.
        string title = snap.Name;
        string sub = $"{snap.Population / 1000:N0}k people · {snap.Plots.Count(p => p.Building is null)} of {snap.Plots.Count} plots free";
        var tsz = font.GetStringSize(title, HorizontalAlignment.Left, -1, Ui.Scale(26));
        var ssz = font.GetStringSize(sub, HorizontalAlignment.Left, -1, Ui.Scale(13));
        float w = Mathf.Max(tsz.X, ssz.X) + 32;
        var box = new Rect2(new Vector2((Size.X - w) / 2, 10), new Vector2(w, tsz.Y + ssz.Y + 14));
        DrawRect(box, new Color(UiTheme.Parchment, 0.92f));
        DrawRect(box, UiTheme.Ink, false, 1.2f);
        DrawString(font, new Vector2((Size.X - tsz.X) / 2, box.Position.Y + tsz.Y), title, HorizontalAlignment.Left, -1, Ui.Scale(26), UiTheme.Ink);
        DrawString(font, new Vector2((Size.X - ssz.X) / 2, box.Position.Y + tsz.Y + ssz.Y + 4), sub, HorizontalAlignment.Left, -1, Ui.Scale(13), UiTheme.InkSoft);

        // Key.
        var key = new Vector2(14, Size.Y - 14);
        DrawString(font, key, "Hover a plot for details · click an empty plot to build · Esc or scroll out for Britain",
            HorizontalAlignment.Left, -1, Ui.Scale(12), UiTheme.InkSoft);
    }

    private void DrawProceduralGround(float s)
    {
        // Fields (south-west) and spoil heaps (south-east).
        var fields = ToScreen(new Rect2(20, 520, 480, 260));
        DrawRect(fields, new Color("c9c08e"));
        for (float y = fields.Position.Y + 8; y < fields.End.Y; y += 10 * s + 4)
            DrawLine(new Vector2(fields.Position.X, y), new Vector2(fields.End.X, y), new Color(UiTheme.Ink, 0.07f), 1);
        var pits = ToScreen(new Rect2(720, 520, 470, 260));
        DrawRect(pits, new Color("bdb39a"));

        // Streets and terraces to the north.
        var town = ToScreen(new Rect2(200, 30, 800, 290));
        DrawRect(town, new Color("ddd2b4"));
        for (int i = 0; i < 5; i++)
        {
            float x = 200 + i * 200;
            DrawLine(ToScreen(new Vector2(x, 30)), ToScreen(new Vector2(x, RiverY - RiverHalfWidth)), new Color(UiTheme.Ink, 0.25f), 6 * s);
        }
        DrawLine(ToScreen(new Vector2(200, 165)), ToScreen(new Vector2(1000, 165)), new Color(UiTheme.Ink, 0.25f), 6 * s);
        // Terraced rows as flavour along the main street.
        for (float x = 210; x < 990; x += 14)
        {
            if (((int)x / 14) % 11 == 0) continue;
            DrawRect(ToScreen(new Rect2(x, 154, 11, 8)), new Color("a8553a", 0.55f));
            DrawRect(ToScreen(new Rect2(x, 168, 11, 8)), new Color("a8553a", 0.55f));
        }

        // The river (a gentle meander) with a towpath.
        var pts = new List<Vector2>();
        for (int i = 0; i <= 48; i++)
        {
            float x = i * 1200f / 48;
            pts.Add(ToScreen(new Vector2(x, RiverY + 10 * Mathf.Sin(x / 140f))));
        }
        DrawPolyline(pts.ToArray(), new Color(UiTheme.Ink, 0.35f), (RiverHalfWidth * 2 + 6) * s, true);
        DrawPolyline(pts.ToArray(), UiTheme.Sea, RiverHalfWidth * 2 * s, true);
        DrawPolyline(pts.ToArray(), new Color(1, 1, 1, 0.18f), 3 * s, true);
    }

    private void DashedRect(Rect2 r, Color c, float w)
    {
        DrawDashedLine(r.Position, new Vector2(r.End.X, r.Position.Y), c, w, 6);
        DrawDashedLine(new Vector2(r.End.X, r.Position.Y), r.End, c, w, 6);
        DrawDashedLine(r.End, new Vector2(r.Position.X, r.End.Y), c, w, 6);
        DrawDashedLine(new Vector2(r.Position.X, r.End.Y), r.Position, c, w, 6);
    }
}
