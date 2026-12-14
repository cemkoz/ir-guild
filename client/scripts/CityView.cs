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
    private string? _previewPlot, _previewType;
    private readonly Dictionary<string, Texture2D?> _sprites = new();

    // From the art plan (if any): exact polygons and sprite anchors per sim plot, plus decorative fixtures and props.
    private readonly Dictionary<string, Vector2[]> _poly = new();
    private readonly Dictionary<string, (Vector2 anchor, float scale)> _anchor = new();
    private readonly List<(string asset, Vector2 anchor, float scale, Vector2[]? poly, bool unavailable)> _fixtures = new();
    private readonly List<(string asset, Vector2 at, float scale)> _props = new();
    // Art-only `unavailable` plots: spare ground that a private Act's extra plot (ADR-011, "<kind>-x<n>") is drawn on.
    private readonly List<(string terrain, Vector2[] poly, Vector2 anchor, float scale)> _spare = new();

    private const float RiverY = 400, RiverHalfWidth = 26;


    public override void _Ready()
    {
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Stop;
        // Hover details are drawn as a card on the plan (DrawHoverCard), not as a system tooltip.
        CompendiumBook.LoadFonts();
        BuildChrome();
    }

    // ───────────── chrome: breadcrumb and zoom/layer control (ui-style-guide §0, _mock_city_view) ─────────────

    private PanelContainer _townPlate = null!;
    private TextureRect _people = null!;
    private Label _crumbCity = null!, _population = null!, _freePlots = null!, _layer = null!;

    private static StyleBoxFlat Plate()
    {
        var sb = UiTheme.Box(Palette.Paper, Palette.Ink, 1, 0, 14, 8);
        sb.ShadowColor = new Color(0, 0, 0, 0.25f);
        sb.ShadowSize = 3;
        return sb;
    }

    private static Button Flat(string text, Action onPress, string tip)
    {
        var b = new Button { Text = text, Flat = true, FocusMode = FocusModeEnum.None, TooltipText = tip, MouseDefaultCursorShape = CursorShape.PointingHand };
        b.AddThemeFontSizeOverride("font_size", Ui.Scale(16));
        b.AddThemeColorOverride("font_color", UiTheme.Ink);
        b.AddThemeColorOverride("font_hover_color", Palette.Prussian);
        b.Pressed += onPress;   // was never connected: "Zoom out" and "Britain" did nothing (Cem, build 71)
        return b;
    }

    private void BuildChrome()
    {
        var crumb = _townPlate = new PanelContainer { Position = new Vector2(16, 14) };
        crumb.Resized += QueueRedraw;
        crumb.AddThemeStyleboxOverride("panel", Plate());
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 0);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        var britain = Flat("← Britain", () => BackRequested?.Invoke(), "The map of Britain");
        britain.AddThemeColorOverride("font_color", UiTheme.InkSoft);
        row.AddChild(britain);
        var chev = Ui.Label("›", 16, UiTheme.InkSoft);
        chev.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(chev);
        _crumbCity = Ui.Label("", 20);
        _crumbCity.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(_crumbCity);
        col.AddChild(row);
        var figures = Ui.Row();
        figures.AddChild(_people = new TextureRect
        {
            Texture = GD.Load<Texture2D>("res://assets/ui/png/icons/24/population.png"),
            CustomMinimumSize = new Vector2(24, 24), StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore
        });
        _population = Ui.Label("", 18, Palette.Prussian);
        _population.AddThemeFontOverride("font", Widgets.Kit.Bold);
        _population.MouseFilter = MouseFilterEnum.Pass;
        figures.AddChild(_population);
        _freePlots = Ui.Label("", 12, UiTheme.InkSoft);
        _freePlots.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        figures.AddChild(_freePlots);
        col.AddChild(figures);
        crumb.AddChild(col);
        AddChild(crumb);

        var zoom = new PanelContainer();
        zoom.AddThemeStyleboxOverride("panel", Plate());
        zoom.SetAnchorsPreset(LayoutPreset.BottomLeft);
        zoom.GrowVertical = GrowDirection.Begin;
        zoom.OffsetLeft = 16; zoom.OffsetBottom = -16; zoom.OffsetTop = -16; zoom.OffsetRight = 16;
        var zr = new HBoxContainer();
        zr.AddThemeConstantOverride("separation", 14);
        var btns = new VBoxContainer();
        btns.AddThemeConstantOverride("separation", 6);
        Button Step(string t, float f, string tip)
        {
            var b = new Button { Text = t, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(44, 44), TooltipText = tip };
            b.AddThemeFontSizeOverride("font_size", Ui.Scale(20));
            b.Pressed += () =>
            {
                if (f < 1 && _zoom <= 1.0001f) { BackRequested?.Invoke(); return; }
                ZoomAbout(Size / 2, f);
                UpdateLayer();
            };
            return b;
        }
        btns.AddChild(Step("+", 1.35f, "Zoom in (scroll up)"));
        btns.AddChild(Step("−", 1 / 1.35f, "Zoom out; at the widest, back to Britain (scroll down)"));
        zr.AddChild(btns);
        var lc = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkBegin };
        lc.AddThemeConstantOverride("separation", 0);
        lc.AddChild(Ui.Label("LAYER", 11, UiTheme.InkSoft));
        _layer = Ui.Label("Town", 18);
        lc.AddChild(_layer);
        var hint = Ui.Label("right-drag to pan", 11, UiTheme.InkSoft);
        lc.AddChild(hint);
        zr.AddChild(lc);
        zoom.AddChild(zr);
        AddChild(zoom);
    }

    private void UpdateLayer()
    {
        if (_layer != null) _layer.Text = _zoom <= 1.0001f ? "Town" : _zoom < 2 ? "Streets" : "Plots";
    }

    public void Bind(GameSession game) => _game = game;

    public void ShowMapPopulation(bool visible)
    {
        _people.Visible = _population.Visible = visible;
        RefreshTownFigures();
    }

    public void RefreshTownFigures()
    {
        if (_game == null || City.Length == 0 || _population == null) return;
        var snap = _game.CitySnap(City);
        _population.Text = Ui.Qty(snap.Population);
        _population.AccessibilityName = "Population " + _population.Text;
        _freePlots.Text = (_population.Visible ? "·  " : "") + $"{snap.Plots.Count(p => p.Building is null)} of {snap.Plots.Count} plots free";
    }

    /// <summary>Shows a building type ghosted on a vacant plot while its build folio is open
    /// (design proposal 2026-12-13, "Plot 6 · Preview"). Pass nulls to clear. Cleared by Open().</summary>
    public void SetPreview(string? plotId, string? buildingType)
    {
        _previewPlot = plotId;
        _previewType = buildingType;
        QueueRedraw();
    }

    public void Open(string city)
    {
        City = city;
        _hover = null;
        _previewPlot = _previewType = null;
        _zoom = 1;
        _pan = Vector2.Zero;
        _plots.Clear();
        _background = _fadingFrom = null;
        _edition = ""; _fade = 1f;
        _size = new Vector2(1200, 800);
        _poly.Clear(); _anchor.Clear(); _fixtures.Clear(); _props.Clear(); _spare.Clear(); _civicSites.Clear(); _hoverCivic = -1;
        string path = $"res://assets/city/{city}/plots.json";
        if (FileAccess.FileExists(path)) LoadPlan(city, path);
        var snap = _game!.CitySnap(city);
        PlaceUnplannedPlots(snap);
        if (_crumbCity != null) _crumbCity.Text = snap.Name;
        RefreshTownFigures();
        UpdateLayer();
        // Headless screenshot check: --hover <plot id> shows that plot's hover card.
        var args = OS.GetCmdlineUserArgs();
        int hi = Array.IndexOf(args, "--hover");
        if (hi >= 0 && hi + 1 < args.Length) CallDeferred(nameof(DebugHover), args[hi + 1]);
        // --preview <plot id>:<building type> ghosts a build on a plot.
        int pi = Array.IndexOf(args, "--preview");
        if (pi >= 0 && pi + 1 < args.Length && args[pi + 1].Split(':') is { Length: 2 } pv) SetPreview(pv[0], pv[1]);
        QueueRedraw();
    }

    private void DebugHover(string plot)
    {
        _hover = plot;
        _mouse = _poly.TryGetValue(plot, out var poly) ? ToScreen(poly.Aggregate(Vector2.Zero, (a, b) => a + b) / poly.Length)
            : _plots.TryGetValue(plot, out var r) ? ToScreen(r).GetCenter() : Size / 2;
        QueueRedraw();
    }

    /// <summary>Reads the art set's plan (client/assets/city/README.md): plan.svg plus plots.json in plan units.</summary>
    private void LoadPlan(string city, string path)
    {
        static Vector2 V(Godot.Variant v) { var a = v.AsGodotArray(); return new Vector2((float)a[0].AsDouble(), (float)a[1].AsDouble()); }
        var root = Json.ParseString(FileAccess.GetFileAsString(path)).AsGodotDictionary();
        _size = new Vector2((float)root["width"].AsDouble(), (float)root["height"].AsDouble());
        SyncEdition(false);   // plan.svg or an era edition (CityEditions.cs)
        if (root.TryGetValue("civicSites", out var sites))
            _civicSites.AddRange(sites.AsGodotArray().Select(V));
        foreach (var item in root["plots"].AsGodotArray())
        {
            var d = item.AsGodotDictionary();
            var poly = d["polygon"].AsGodotArray().Select(V).ToArray();
            var anchor = V(d["anchor"]);
            float scale = (float)d["draw_scale"].AsDouble();
            string? simId = d.TryGetValue("sim_id", out var sid) && sid.VariantType == Variant.Type.String ? sid.AsString() : null;
            if (simId != null)
            {
                float x0 = poly.Min(q => q.X), y0 = poly.Min(q => q.Y);
                _plots[simId] = new Rect2(x0, y0, poly.Max(q => q.X) - x0, poly.Max(q => q.Y) - y0);
                _poly[simId] = poly;
                _anchor[simId] = (anchor, scale);
            }
            else
            {
                string asset = d.TryGetValue("building", out var bv) && bv.VariantType == Variant.Type.String ? bv.AsString() : "";
                bool unavailable = d["initial_state"].AsString() == "unavailable";
                _fixtures.Add((asset, anchor, scale, poly, unavailable));
                if (unavailable && asset == "" && d.TryGetValue("terrain", out var tv)) _spare.Add((tv.AsString(), poly, anchor, scale));
            }
        }
        if (root.TryGetValue("props", out var props))
            foreach (var item in props.AsGodotArray())
            {
                var d = item.AsGodotDictionary();
                _props.Add((d["asset"].AsString(), new Vector2((float)d["x"].AsDouble(), (float)d["y"].AsDouble()), (float)d["s"].AsDouble()));
            }
    }

    /// <summary>
    /// Gives every sim plot somewhere to be drawn. Without an art plan: procedural positions. With one: plots the plan doesn't
    /// place (extra plots from private Acts, which appear mid-game) take the plan's spare ground of matching terrain, or else a
    /// copy of a same-kind plot moved to clear ground. Re-run whenever the town gains a plot.
    /// </summary>
    private void PlaceUnplannedPlots(CitySnapshot snap)
    {
        if (_poly.Count == 0)
        {
            foreach (var kind in snap.Plots.Select(p => p.Kind).Distinct())
            {
                var ids = snap.Plots.Where(p => p.Kind == kind).Select(p => p.Id).ToList();
                for (int i = 0; i < ids.Count; i++)
                    if (!_plots.ContainsKey(ids[i])) _plots[ids[i]] = ProceduralPlot(kind, i, ids.Count);
            }
            return;
        }
        foreach (var plot in snap.Plots)
        {
            if (_poly.ContainsKey(plot.Id)) continue;
            string terrain = plot.Kind switch { "riverside" => "waterside", "wharf" => "canal", "town" => "street", _ => "edge" };
            int si = _spare.FindIndex(x => x.terrain == terrain);
            if (si < 0 && plot.Kind is "wharf" or "riverside") si = _spare.FindIndex(x => x.terrain is "waterside" or "canal");
            Vector2[] poly; Vector2 anchor; float scale;
            if (si >= 0)
            {
                (_, poly, anchor, scale) = _spare[si];
                var used = poly;
                _spare.RemoveAt(si);
                _fixtures.RemoveAll(f => ReferenceEquals(f.poly, used));
            }
            else
            {
                // Copy a plot of the same kind (or any plot) and slide it until it clears every placed plot.
                var src = snap.Plots.FirstOrDefault(p => p.Kind == plot.Kind && _poly.ContainsKey(p.Id))?.Id ?? _poly.Keys.First();
                var basePoly = _poly[src];
                var (baseAnchor, baseScale) = _anchor[src];
                var bb = Bounds(basePoly);
                Vector2 off = Vector2.Zero;
                bool found = false;
                for (int ring = 1; ring <= 12 && !found; ring++)
                    foreach (var dir in new[] { Vector2.Right, Vector2.Left, Vector2.Down, Vector2.Up })
                    {
                        var o = dir * ring * (dir.X != 0 ? bb.Size.X + 16 : bb.Size.Y + 16);
                        var r = new Rect2(bb.Position + o, bb.Size);
                        if (r.Position.X < 0 || r.Position.Y < 0 || r.End.X > _size.X || r.End.Y > _size.Y) continue;
                        if (_poly.Values.Any(q => Bounds(q).Grow(6).Intersects(r)) || _civicSites.Any(p => CivicBounds(p).Intersects(r))) continue;
                        off = o; found = true; break;
                    }
                poly = basePoly.Select(q => q + off).ToArray();
                anchor = baseAnchor + off; scale = baseScale;
            }
            _poly[plot.Id] = poly;
            _anchor[plot.Id] = (anchor, scale);
            _plots[plot.Id] = Bounds(poly);
        }
    }

    private static Rect2 Bounds(Vector2[] poly)
    {
        float x0 = poly.Min(q => q.X), y0 = poly.Min(q => q.Y);
        return new Rect2(x0, y0, poly.Max(q => q.X) - x0, poly.Max(q => q.Y) - y0);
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

    // Zoom within the town: 1 = whole plan fits; the wheel zooms about the cursor; drag with any button to pan.
    private float _zoom = 1;
    private Vector2 _pan;
    private bool _dragging;
    private Vector2 _mouse;
    private const float MaxZoom = 3;

    /// <summary>Width on the right covered by the floating card: the plan is fitted into the rest.</summary>
    public float InsetRight { get; set; }

    private Vector2 Area => new(Mathf.Max(200, Size.X - InsetRight), Size.Y);

    private (float s, Vector2 o) Xf()
    {
        var area = Area;
        float fit = Mathf.Min(area.X / _size.X, area.Y / _size.Y);
        float s = fit * _zoom;
        return (s, (area - _size * s) / 2 + _pan);
    }

    private void ZoomAbout(Vector2 screen, float factor)
    {
        var plan = ToPlan(screen);
        _zoom = Mathf.Clamp(_zoom * factor, 1, MaxZoom);
        if (_zoom <= 1.0001f) { _pan = Vector2.Zero; QueueRedraw(); return; }
        // Keep the plan point under the cursor fixed.
        var (s, o) = Xf();
        _pan += screen - (plan * s + o);
        ClampPan();
        QueueRedraw();
    }

    private void ClampPan()
    {
        var (s, _) = Xf();
        var extra = (_size * s - Size) / 2;
        _pan = new Vector2(Mathf.Clamp(_pan.X, -Mathf.Max(0, extra.X), Mathf.Max(0, extra.X)), Mathf.Clamp(_pan.Y, -Mathf.Max(0, extra.Y), Mathf.Max(0, extra.Y)));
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

    private Vector2 ToPlan(Vector2 screen)
    {
        var (s, o) = Xf();
        return (screen - o) / s;
    }

    private string? PlotAt(Vector2 screen)
    {
        var at = ToPlan(screen);
        foreach (var (id, poly) in _poly)
        {
            if (Geometry2D.IsPointInPolygon(at, poly)) return id;
            // The building rises above its footprint: the sprite counts as part of the plot.
            if (_anchor.TryGetValue(id, out var a) && new Rect2(a.anchor - new Vector2(64, 84) * a.scale, new Vector2(128, 84) * a.scale).HasPoint(at)
                && PlotHasBuilding(id)) return id;
        }
        foreach (var (id, r) in _plots) if (!_poly.ContainsKey(id) && ToScreen(r).Grow(4).HasPoint(screen)) return id;
        return null;
    }

    private bool PlotHasBuilding(string id) => _game!.CitySnap(City).Plots.FirstOrDefault(p => p.Id == id)?.Building != null;

    // ───────────── input ─────────────

    public override void _GuiInput(InputEvent e)
    {
        if (_game is null) return;
        if (e is InputEventMouseMotion mm)
        {
            if (_dragging) { _pan += mm.Relative; ClampPan(); QueueRedraw(); return; }
            int civic = CivicAt(mm.Position);
            if (civic != _hoverCivic) { _hoverCivic = civic; QueueRedraw(); }
            var h = civic < 0 ? PlotAt(mm.Position) : null;
            _mouse = mm.Position;
            if (h != _hover || h != null) { _hover = h; QueueRedraw(); }
            MouseDefaultCursorShape = civic >= 0 || h != null ? CursorShape.PointingHand : CursorShape.Arrow;
        }
        else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right or MouseButton.Middle } drag)
        {
            _dragging = drag.Pressed;
            AcceptEvent();
        }
        else if (e is InputEventMouseButton { Pressed: true } mb)
        {
            if (mb.ButtonIndex == MouseButton.WheelUp) { ZoomAbout(mb.Position, 1.15f); UpdateLayer(); AcceptEvent(); return; }
            if (mb.ButtonIndex == MouseButton.WheelDown)
            {
                if (_zoom <= 1.0001f) BackRequested?.Invoke(); else ZoomAbout(mb.Position, 1 / 1.15f);
                UpdateLayer();
                AcceptEvent();
                return;
            }
            if (mb.ButtonIndex != MouseButton.Left) return;
            int civic = CivicAt(mb.Position);
            if (civic >= 0) { CivicClicked?.Invoke(civic); AcceptEvent(); return; }
            var id = PlotAt(mb.Position);
            if (id == null) return;
            PlotClicked?.Invoke(id, Occupant(id));
            AcceptEvent();
        }
    }

    private BuildingSnapshot? Occupant(string plotId)
    {
        var p = _game!.CitySnap(City).Plots.FirstOrDefault(x => x.Id == plotId);
        return p?.Building is long b ? _game.Snap.Buildings.FirstOrDefault(x => x.Id == b) : null;
    }

    // No _GetTooltip: the styled hover card (DrawHoverCard) is the only hover (Cem saw both at once, 2026-12-13).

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

    /// <summary>Building lists use the same tinted plate as plots on the town plan.</summary>
    public static Texture2D? Icon(string type)
    {
        var guide = SectorGuide.Active;
        return guide.Badge(guide.Works(type).Sector, Widgets.Kit.BuildingArt(type));
    }

    private Texture2D? Sprite(string type)
    {
        if (_sprites.TryGetValue(type, out var t)) return t;
        string path = type.StartsWith("filler/") ? $"res://assets/city/{type}.svg" : $"res://assets/buildings/{type}.svg";
        if (!ResourceLoader.Exists(path) && Widgets.Kit.BuildingFile.TryGetValue(type, out var f)) path = $"res://assets/buildings/{f}.svg";
        t = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        _sprites[type] = t;
        return t;
    }

    public override void _Draw()
    {
        if (_game is null || City == "") return;
        var (s, _) = Xf();
        DrawRect(new Rect2(Vector2.Zero, Size), Whistle.On ? Whistle.Black : new Color("1a3039"));
        SyncEdition(true);
        if (_background != null)
        {
            var mat = ToScreen(new Rect2(Vector2.Zero, _size));
            DrawRect(mat.Grow(4), new Color("423226"));
            DrawRect(mat.Grow(6), new Color("b19158"), false, 1.4f);
            DrawRect(mat.Grow(11), new Color("a38554"), false, .95f);
            DrawBackground();
        }
        else DrawProceduralGround(s);

        var font = GetThemeDefaultFont();
        var snap = _game.CitySnap(City);
        if (snap.Plots.Count != _plots.Count) PlaceUnplannedPlots(snap);   // a private Act has added a plot
        if (_poly.Count > 0) DrawPlanPlots(s, font, snap);
        else foreach (var plot in snap.Plots)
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
                if (plot.Id == _previewPlot && _previewType != null)
                {
                    var pt = Sprite(_previewType);
                    if (pt != null)
                    {
                        var ts = pt.GetSize();
                        float k = Mathf.Min(r.Size.X / ts.X, r.Size.Y / ts.Y);
                        DrawTextureRect(pt, new Rect2(r.GetCenter() - ts * k / 2, ts * k), false, new Color(1, 1, 1, 0.72f));
                    }
                    DrawRect(r.Grow(2), Palette.Prussian, false, 2.5f);
                    DrawPreviewPlate(font, new Vector2(r.GetCenter().X, r.Position.Y - 6), plot);
                }
                else DrawString(font, r.GetCenter() + new Vector2(-sz.X / 2, 5), lbl, HorizontalAlignment.Left, -1, Ui.Scale(11), new Color(UiTheme.Ink, 0.55f));
                continue;
            }
            bool mine = b.Firm == _game.Me;
            if (hover) DrawRect(r.Grow(3), new Color(UiTheme.Ink, 0.55f));
            var tex = Sprite(b.Type);
            if (tex != null)
            {
                var ts = tex.GetSize();
                float k = Mathf.Min(r.Size.X / ts.X, r.Size.Y / ts.Y);
                var dst = new Rect2(r.GetCenter() - ts * k / 2, ts * k);
                DrawBadge(dst, b.Type);
                DrawTextureRect(tex, dst, false);
            }
            else DrawRect(r, UiTheme.ParchmentDark);
            // Owner pennant: navy swallowtail for you, grey for rivals; size number if expanded.
            DrawPennant(r.Position + new Vector2(r.Size.X - 6, 4), 22 * s + 6, mine, HouseColours.For(_game, b.Firm));
            if (b.Level > 1)
                DrawString(font, r.Position + new Vector2(4, Ui.Scale(13)), $"×{b.Level}", HorizontalAlignment.Left, -1, Ui.Scale(12), UiTheme.Ink);
            if (mine && b.Status is not ("Working" or "Unstaffed") && b.StaffPercent > 0)
                DrawCircle(r.Position + new Vector2(10, r.Size.Y - 10), 6, UiTheme.Bad);
        }

        DrawCivicSites(snap);
        DrawWorksMarks(font, snap);
        DrawHoverCard(font, snap);
    }

    /// <summary>Plot type and cost, ownership restrictions or the current works.</summary>
    private void DrawHoverCard(Font font, CitySnapshot snap)
    {
        if (_hover == null || _dragging) return;
        var plot = snap.Plots.FirstOrDefault(p => p.Id == _hover);
        if (plot == null) return;
        var b = Occupant(plot.Id);
        string title, figure, note;
        Color figColor = UiTheme.Ink;
        if (b == null)
        {
            var fits = _game!.Data.BuildingTypes.Where(t => t.FitsPlot(plot.Kind) && _game.WorksAvailable(t)
                && (t.RequiresResource < 0 || _game.City(City).HasResource[t.RequiresResource])).ToList();
            var available = fits.Where(t => _game.BuildGate(t.Id)?.Ok != false).ToList();
            bool mineByAct = plot.ReservedFor == _game.Me;
            title = (plot.ReservedFor == null ? "Vacant plot" : mineByAct ? "Your land by private Act" : "Reserved by private Act") + $" · {Cap(KindName(plot.Kind))}";
            figure = fits.Count == 0 ? "Nothing fits here" : available.Count == 0 ? "Experience required"
                : "from " + Ui.Money(available.Min(t => t.BuildCostFarthings));
            note = plot.ReservedFor != null && !mineByAct ? $"Granted to {_game.Snap.Firms.FirstOrDefault(f => f.Id == plot.ReservedFor)?.Name ?? plot.ReservedFor}; closed to you."
                : "";
        }
        else
        {
            var firm = _game!.Snap.Firms.First(f => f.Id == b.Firm);
            string name = _game.Data.BuildingTypes[_game.Data.BuildingTypeIndex(b.Type)].Name;
            bool mine = _game.IsMe(firm);
            title = name + (b.Level > 1 ? $" ×{b.Level}" : "") + " · " + (mine ? "yours" : firm.Name);
            figure = (b.ProfitLastMonth >= 0 ? "+" : "−") + Ui.Money(Math.Abs(b.ProfitLastMonth)) + " last month";
            figColor = b.ProfitLastMonth >= 0 ? UiTheme.Good : UiTheme.Bad;
            note = Main.OutputText(_game.Data, b);
        }
        int ts = Ui.Scale(16), fs = Ui.Scale(22), ns = Ui.Scale(14);
        float wrap = 340;
        var italic = CompendiumBook.ItalicFont ?? font;
        var noteLines = WrapText(italic, note, ns, wrap);
        float w = Mathf.Max(font.GetStringSize(title, HorizontalAlignment.Left, -1, ts).X, wrap * (noteLines.Count > 1 ? 1 : 0)) + 36;
        w = Mathf.Max(w, font.GetStringSize(figure, HorizontalAlignment.Left, -1, fs).X + 36);
        foreach (var l in noteLines) w = Mathf.Max(w, italic.GetStringSize(l, HorizontalAlignment.Left, -1, ns).X + 36);
        float h = 16 + ts + 8 + fs + 6 + noteLines.Count * (ns + 6) + 10;
        var pos = _mouse + new Vector2(22, 18);
        if (pos.X + w > Area.X - 8) pos.X = _mouse.X - w - 18;
        if (pos.Y + h > Size.Y - 8) pos.Y = Size.Y - 8 - h;
        var r = new Rect2(pos, new Vector2(w, h));
        DrawRect(new Rect2(pos + new Vector2(3, 4), r.Size), new Color(0, 0, 0, 0.18f));
        DrawRect(r, Palette.PaperLight);
        DrawRect(r, UiTheme.Ink, false, 1.2f);
        DrawRect(r.Grow(-4), Palette.PaperEdge, false, 1f);
        float y = pos.Y + 14 + ts;
        DrawString(font, new Vector2(pos.X + 18, y), title, HorizontalAlignment.Left, -1, ts, UiTheme.Ink);
        y += 8 + fs;
        DrawString(font, new Vector2(pos.X + 18, y), figure, HorizontalAlignment.Left, -1, fs, figColor);
        y += 6;
        foreach (var l in noteLines) { y += ns + 6; DrawString(italic, new Vector2(pos.X + 18, y), l, HorizontalAlignment.Left, -1, ns, UiTheme.InkSoft); }
    }

    private static List<string> WrapText(Font f, string text, int size, float width)
    {
        var lines = new List<string>();
        if (text == "") return lines;
        var cur = "";
        foreach (var word in text.Split(' '))
        {
            var t = cur == "" ? word : cur + " " + word;
            if (f.GetStringSize(t, HorizontalAlignment.Left, -1, size).X > width && cur != "") { lines.Add(cur); cur = word; }
            else cur = t;
        }
        if (cur != "") lines.Add(cur);
        return lines;
    }

    private static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    /// <summary>Plan mode: plot overlays (plot_styles.md), then every elevation and prop in painter's order (by anchor y).</summary>
    private void DrawPlanPlots(float s, Font font, CitySnapshot snap)
    {
        foreach (var f in _fixtures.Where(f => f.unavailable && f.poly != null))
        {
            var pts = f.poly!.Select(ToScreen).ToArray();
            DrawColoredPolygon(pts, new Color(UiTheme.Ink, 0.12f));
        }
        var drawables = new List<(float y, Action draw)>();
        foreach (var plot in snap.Plots)
        {
            if (!_poly.TryGetValue(plot.Id, out var poly)) continue;
            var pts = poly.Select(ToScreen).ToArray();
            var closed = pts.Append(pts[0]).ToArray();
            bool hover = plot.Id == _hover;
            var b = plot.Building is long bid ? _game!.Snap.Buildings.FirstOrDefault(x => x.Id == bid) : null;
            bool mine = b?.Firm == _game!.Me;
            if (b == null && plot.Id == _previewPlot && _previewType != null)
            {
                DrawColoredPolygon(pts, new Color(Palette.Prussian, 0.14f));
                DrawPolyline(closed, Palette.Prussian, 3f, true);
                var (anchor, scale) = _anchor[plot.Id];
                var pv = plot; var ptex = Sprite(_previewType);
                drawables.Add((anchor.Y, () =>
                {
                    DrawElevation(ptex, anchor, scale, new Vector2(64, 84), s, null, false, font, 0.72f);
                    float top = pts.Min(q => q.Y);
                    var topLeft = ToScreen(anchor - new Vector2(64, 84) * scale);
                    DrawPreviewPlate(font, new Vector2(ToScreen(anchor).X, Mathf.Min(top, topLeft.Y) - 6), pv);
                }));
            }
            else if (b == null)
            {
                DrawVacantPlot(pts, plot, hover, s);
                if (plot.ReservedFor == _game!.Me)   // a private Act's plot, yours to build on: gilt border over the kind's marks
                    DrawPolyline(closed, UiTheme.Gold, hover ? 5f : 4f, true);
            }
            else
            {
                var ink = _game.Sectors.Ink(_game.Sectors.Works(b.Type).Sector);
                DrawColoredPolygon(pts, new Color(ink, hover ? 0.5f : 0.28f));
                DrawPolyline(closed, ink, hover ? 3f : 1.5f, true);
                var (anchor, scale) = _anchor[plot.Id];
                var bb = b;
                drawables.Add((anchor.Y, () => DrawElevation(Sprite(bb.Type), anchor, scale, new Vector2(64, 84), s, bb, mine, font)));
            }
        }
        foreach (var f in _fixtures.Where(f => f.asset != ""))
        {
            var ff = f;
            var origin = f.asset.StartsWith("filler/") ? new Vector2(32, 44) : new Vector2(64, 84);
            drawables.Add((f.anchor.Y, () => DrawElevation(Sprite(ff.asset), ff.anchor, ff.scale, origin, s, null, false, font)));
        }
        foreach (var pr in _props)
        {
            var pp = pr;
            drawables.Add((pr.at.Y, () =>
            {
                var tex = Sprite("filler/" + pp.asset.Replace("filler/", ""));
                if (tex == null) return;
                var ts = tex.GetSize();
                DrawElevation(tex, pp.at, pp.scale, new Vector2(ts.X / 2, ts.Y - 1), s, null, false, font);
            }));
        }
        foreach (var (_, draw) in drawables.OrderBy(d => d.y)) draw();
    }

    private void DrawBadge(Rect2 dst, string type)
    {
        var guide = _game!.Sectors;
        string sector = guide.Works(type).Sector;
        DrawRect(dst.Grow(2), guide.Tint(sector));
        DrawRect(dst.Grow(2), guide.Ink(sector), false, 2.5f);
    }

    private void DrawElevation(Texture2D? tex, Vector2 anchor, float scale, Vector2 origin, float s, BuildingSnapshot? b, bool mine, Font font, float alpha = 1f)
    {
        if (tex == null) return;
        var ts = tex.GetSize();
        var topLeft = ToScreen(anchor - origin * scale);
        var dst = new Rect2(topLeft, ts * scale * s);
        if (b != null) DrawBadge(dst, b.Type);
        DrawTextureRect(tex, dst, false, new Color(1, 1, 1, alpha));
        if (b == null) return;
        DrawPennant(new Vector2(dst.End.X - 4, dst.Position.Y - (mine ? 12 : 0)), mine ? 28 : 18, mine, HouseColours.For(_game!, b.Firm));
        if (b.Level > 1)
            DrawString(font, dst.Position + new Vector2(2, Ui.Scale(12)), $"×{b.Level}", HorizontalAlignment.Left, -1, Ui.Scale(12), UiTheme.Ink);
        if (mine && b.Status is not ("Working" or "Unstaffed") && b.StaffPercent > 0) DrawCircle(new Vector2(dst.Position.X + 8, dst.End.Y - 8), 5, UiTheme.Bad);
    }

    /// <summary>Ownership mark: a navy swallowtail for the house, a plain grey pennant for rivals.</summary>
    private void DrawPennant(Vector2 at, float pole, bool mine, Color? colour = null)
    {
        DrawLine(at, at + new Vector2(0, pole), UiTheme.Ink, 1.5f);
        if (mine)
        {
            var fly = new[] { at, at + new Vector2(-25, 0), at + new Vector2(-18, 8), at + new Vector2(-25, 16), at + new Vector2(0, 16) };
            DrawColoredPolygon(fly, colour ?? Palette.Prussian);
            DrawLine(at + new Vector2(-14, 8), at + new Vector2(-4, 8), UiTheme.Parchment, 2f);
            DrawPolyline(fly.Append(at).ToArray(), UiTheme.Parchment, 1.4f, true);
        }
        else if (colour is Color paint)
        {
            var fly = new[] { at, at + new Vector2(-18, 5), at + new Vector2(0, 10) };
            DrawColoredPolygon(fly, paint);
            DrawPolyline(fly.Append(at).ToArray(), UiTheme.Ink, 1f, true);
        }
        else DrawColoredPolygon(new[] { at, at + new Vector2(-14, 4), at + new Vector2(0, 8) }, UiTheme.Rival);
    }

    /// <summary>"Plot · Preview" label plate centred above a ghosted build.</summary>
    private void DrawPreviewPlate(Font font, Vector2 bottomCentre, PlotSnapshot plot)
    {
        int fs = Ui.Scale(12);
        string num = plot.Id.Contains('-') ? " " + plot.Id[(plot.Id.LastIndexOf('-') + 1)..] : "";
        string text = $"{Cap(plot.Kind == "pithead" ? "pit-head" : plot.Kind)}{num} · Preview";
        var sz = font.GetStringSize(text, HorizontalAlignment.Left, -1, fs);
        var box = new Rect2(bottomCentre - new Vector2(sz.X / 2 + 10, sz.Y + 8), new Vector2(sz.X + 20, sz.Y + 8));
        box.Position = new Vector2(Mathf.Clamp(box.Position.X, 4, Mathf.Max(4, Area.X - box.Size.X - 4)), Mathf.Max(4, box.Position.Y));
        DrawRect(box, Palette.Prussian);
        DrawString(font, box.Position + new Vector2(10, 4 + font.GetAscent(fs)), text, HorizontalAlignment.Left, -1, fs, UiTheme.Parchment);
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
