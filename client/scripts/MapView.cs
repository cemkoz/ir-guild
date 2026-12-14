using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>
/// Schematic map of England: coastline, cities, transport links, the player's routes and moving cargo.
/// Map coordinates come from data (cities.json mapX/mapY), using x = (lon + 3.5)·250, y = (54.2 − lat)·330.
/// </summary>
public partial class MapView : Control
{
    private GameSession? _game;
    public string? SelectedCity { get; private set; }
    public event Action<string>? CityClicked;
    /// <summary>Fraction of the current month elapsed (for animating cargo between ticks).</summary>
    public float TickProgress { get; set; }

    // Map space is the art set's britain.svg viewBox (1600×2000): x = 800 + (lon + 3.5)·0.580703·165, y = 1000 − (lat − 55.3)·165.
    // Which side of the marker a town's name goes (-1 left, +1 right, 2 name and details both above, default name above and details below), so close towns don't collide.
    private static readonly System.Collections.Generic.Dictionary<string, int> LabelSide = new() { ["liverpool"] = -1, ["sheffield"] = 1, ["manchester"] = 2 };

    private static readonly Rect2 World = new(620, 1010, 680, 670); // the Tyne, the Midlands, the North-West and London
    private const string MapTexture = "res://assets/map/britain.svg";
    private const string LayoutJson = "res://assets/map/britain_layout.json";
    private Texture2D? _map;
    private string _mapFile = "";
    /// <summary>Era edition of the sheet (tools/art/map_editions.py): britain_1815/1848/1880.svg, same boundaries as EraKit.</summary>
    private void SyncMapEdition()
    {
        int year = _game?.Snap.Year ?? 1770;
        int era = !CityView.PeriodEditions ? 1770 : year >= 1880 ? 1880 : year >= 1848 ? 1848 : year >= 1815 ? 1815 : 1770;
        string file = era == 1770 ? MapTexture : $"res://assets/map/britain_{era}.svg";
        if (file == _mapFile) return;
        _mapFile = file;
        if (ResourceLoader.Exists(file)) _map = GD.Load<Texture2D>(file);
    }
    private readonly System.Collections.Generic.Dictionary<string, Texture2D> _markers = new();
    private Texture2D? _ringSel, _ringHover;

    // Tier by population (names match britain_layout.json tiers).
    private Texture2D? Marker(long pop)
    {
        string t = pop >= 200_000 ? "metropolis" : pop >= 50_000 ? "great_town" : pop >= 20_000 ? "borough" : "town";
        return _markers.TryGetValue(t, out var tex) ? tex : null;
    }
    private readonly Dictionary<string, Vector2> _cityXY = new();

    public static Vector2 Project(double lon, double lat) =>
        new((float)(800 + (lon + 3.5) * 0.580703 * 165), (float)(1000 - (lat - 55.3) * 165));

    // Sea lanes go round the coast, not across land (lon, lat waypoints between the two ports).
    private static readonly Dictionary<(string, string), (double lon, double lat)[]> SeaLanes = new()
    {
        [("liverpool", "london")] = new[] { (-3.6, 53.55), (-4.8, 53.45), (-5.5, 52.0), (-5.9, 50.0), (-3.5, 50.15), (-1.2, 50.6), (1.5, 51.05), (1.3, 51.45), (0.6, 51.5) },
        [("newcastle", "london")] = new[] { (-1.2, 55.0), (-0.9, 54.5), (0.2, 53.9), (0.7, 53.2), (1.8, 52.7), (1.7, 52.0), (1.3, 51.6), (0.6, 51.5) },
        [("sheffield", "london")] = new[] { (-0.8, 53.65), (0.1, 53.65), (0.5, 53.3), (1.8, 52.7), (1.7, 52.0), (1.3, 51.6), (0.6, 51.5) },
    };

    // Foreign ports sit as badges on the edges of the map (fraction of height; left = Americas, right = Europe and the East).
    private static readonly Dictionary<string, (bool right, float y)> AbroadEdge = new()
    {
        ["new_york"] = (false, 0.30f), ["us_south"] = (false, 0.60f), ["para"] = (false, 0.82f),
        ["hamburg"] = (true, 0.17f), ["bombay"] = (true, 0.29f), ["canton"] = (true, 0.41f),
    };
    // Where ocean shipping leaves British waters from each home port (lon, lat).
    private static readonly Dictionary<string, (double lon, double lat)[]> OceanExit = new()
    {
        ["liverpool"] = new[] { (-3.6, 53.55), (-4.8, 53.45) },
        ["london"] = new[] { (0.6, 51.5), (1.3, 51.45) },
        ["newcastle"] = new[] { (-1.2, 55.0) },
    };

    private bool IsAbroad(string id) => _game!.Snap.Cities.FirstOrDefault(c => c.Id == id)?.Abroad ?? false;

    public void Bind(GameSession game)
    {
        ClipContents = true;
        if (ResourceLoader.Exists(MapTexture)) { _map = GD.Load<Texture2D>(MapTexture); _mapFile = MapTexture; }
        foreach (var t in new[] { "town", "borough", "great_town", "metropolis" })
            if (ResourceLoader.Exists($"res://assets/map/city_{t}.svg")) _markers[t] = GD.Load<Texture2D>($"res://assets/map/city_{t}.svg");
        if (ResourceLoader.Exists("res://assets/map/city_ring_selected.svg")) _ringSel = GD.Load<Texture2D>("res://assets/map/city_ring_selected.svg");
        if (ResourceLoader.Exists("res://assets/map/city_ring_hover.svg")) _ringHover = GD.Load<Texture2D>("res://assets/map/city_ring_hover.svg");
        if (FileAccess.FileExists(LayoutJson))
        {
            var root = Json.ParseString(FileAccess.GetFileAsString(LayoutJson)).AsGodotDictionary();
            foreach (var c in root["cities"].AsGodotArray())
            {
                var d = c.AsGodotDictionary();
                _cityXY[d["id"].AsString()] = new Vector2((float)d["x"].AsDouble(), (float)d["y"].AsDouble());
            }
        }
        _game = game;
        QueueRedraw();
    }

    public void Select(string? city)
    {
        SelectedCity = city;
        QueueRedraw();
    }

    /// <summary>Draw the key in the corner (off for the small map in the route planner).</summary>
    public bool ShowLegend { get; set; } = true;
    /// <summary>Which ports abroad to draw and accept clicks on (null: all). The route planner shows only those with an agency.</summary>
    public Func<string, bool>? ShowPort { get; set; }
    private bool PortShown(CitySnapshot c) => !c.Abroad || (ShowPortsOnSheet && (ShowPort == null || ShowPort(c.Id)));

    // Route planner preview: origin, destination, the chosen path (town ids) and a plate such as "Canal · 9 days".
    private string? _planFrom, _planTo, _planPlate;
    private string[] _planPath = Array.Empty<string>();

    /// <summary>Zoom to the planned route's towns (route planner's small map).</summary>
    public bool FitPlan { get; set; }
    private Rect2? _focus;

    private Vector2? WorldPos(string id) =>
        _game == null || IsAbroad(id) ? null : _cityXY.TryGetValue(id, out var xy) ? xy
            : Project(_game.City(id).MapX / 250.0 - 3.5, 54.2 - _game.City(id).MapY / 330.0);

    /// <summary>World rect around the path's home towns, padded, at least a county wide; null (all Britain) if it goes abroad.</summary>
    private Rect2? PlanFocus()
    {
        var ids = _planPath.Length > 0 ? _planPath : new[] { _planFrom, _planTo }.OfType<string>().ToArray();
        if (ids.Length == 0 || ids.Any(IsAbroad)) return null;
        var pts = ids.Select(WorldPos).OfType<Vector2>().ToList();
        var r = new Rect2(pts[0], Vector2.Zero);
        foreach (var p in pts) r = r.Expand(p);
        r = r.Grow(90);
        var min = new Vector2(320, 320);
        if (r.Size.X < min.X) r = r.GrowIndividual((min.X - r.Size.X) / 2, 0, (min.X - r.Size.X) / 2, 0);
        if (r.Size.Y < min.Y) r = r.GrowIndividual(0, (min.Y - r.Size.Y) / 2, 0, (min.Y - r.Size.Y) / 2);
        return r;
    }

    private string? _planFromNote, _planToNote;
    /// <summary>A line under each end of the planned route (e.g. what your works there make).</summary>
    public void SetPlanNotes(string? fromNote, string? toNote) { _planFromNote = fromNote; _planToNote = toNote; QueueRedraw(); }

    public void SetPlan(string? from, string? to, string[] path, string? plate)
    {
        _planFrom = from; _planTo = to; _planPath = path; _planPlate = plate;
        if (FitPlan) { _focus = PlanFocus(); _pan = Vector2.Zero; }
        QueueRedraw();
    }

    /// <summary>Zoom to these towns (logistics map); null or empty = all Britain.</summary>
    public void FocusOn(IReadOnlyCollection<string>? towns)
    {
        var keep = (_planPath, _planFrom, _planTo);
        _planPath = towns?.Where(t => !IsAbroad(t)).ToArray() ?? Array.Empty<string>();
        _planFrom = _planTo = null;
        _focus = _planPath.Length > 0 ? PlanFocus() : null;
        (_planPath, _planFrom, _planTo) = keep;
        _pan = Vector2.Zero;
        QueueRedraw();
    }

    /// <summary>Draw the player's standing routes as gold bands (off where an overlay draws them itself).</summary>
    public bool ShowMyRoutes { get; set; } = true;

    /// <summary>Where a town sits on screen now (for overlays drawn over the map).</summary>
    public Vector2 ScreenPos(string id) => CityPos(id);

    /// <summary>Width on the right covered by the floating card: Britain is fitted into the rest.</summary>
    public float InsetRight { get; set; }

    private Vector2 Area => new(Mathf.Max(200, Size.X - InsetRight), Size.Y);

    private (float scale, Vector2 offset) Transform()
    {
        var area = Area;
        float topMargin = Lens > 0 ? 66 : 0;
        area.Y -= topMargin;
        var w = _focus ?? World;
        float scale = Mathf.Min(area.X / w.Size.X, area.Y / w.Size.Y);
        var offset = (area - w.Size * scale) / 2 - w.Position * scale + _pan + new Vector2(0, topMargin);
        return (scale, offset);
    }

    private Vector2 ToScreen(Vector2 world)
    {
        var (s, o) = Transform();
        return world * s + o;
    }

    private Vector2 CityPos(string id)
    {
        // Ports abroad sit at the sheet's edge but move with the map, so lanes to them don't swing as you pan (Cem).
        if (AbroadEdge.TryGetValue(id, out var edge)) return new Vector2(edge.right ? Area.X - 96 : 96, Size.Y * edge.y) + _pan;
        if (_cityXY.TryGetValue(id, out var xy)) return ToScreen(xy);
        var c = _game!.City(id); // fall back to the sim's schematic coordinates (x = (lon+3.5)·250, y = (54.2−lat)·330)
        return ToScreen(Project(c.MapX / 250.0 - 3.5, 54.2 - c.MapY / 330.0));
    }

    private float CityRadius(long population) => 7f + Mathf.Sqrt(population) / 55f;

    private string? _hover;

    // Drag to nudge Britain about (Cem: "move the map a little by dragging"). Left-drag past a few pixels pans
    // instead of clicking; right/middle drag always pans. Clamped so the Midlands stay on screen.
    private Vector2 _pan, _pressAt;
    private bool _pressed, _panning;
    private const float DragSlop = 6;

    private void PanBy(Vector2 d)
    {
        var lim = Area * 0.3f;
        _pan = new Vector2(Mathf.Clamp(_pan.X + d.X, -lim.X, lim.X), Mathf.Clamp(_pan.Y + d.Y, -lim.Y, lim.Y));
        QueueRedraw();
    }

    private readonly Dictionary<string, Rect2> _townLabels = new();

    private string? CityAt(Vector2 pos)
    {
        foreach (var (id, box) in _townLabels) if (box.HasPoint(pos)) return id;
        string? best = null;
        float bestD = float.MaxValue;
        foreach (var c in _game!.Snap.Cities.Where(PortShown))
        {
            float d = CityPos(c.Id).DistanceTo(pos);
            if (d < (c.Abroad ? 60 : CityRadius(c.Population) + 18) && d < bestD) { best = c.Id; bestD = d; }
        }
        return best;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (_game is null) return;
        if (e is InputEventMouseMotion mm)
        {
            if ((mm.ButtonMask & (MouseButtonMask.Right | MouseButtonMask.Middle)) != 0) { PanBy(mm.Relative); AcceptEvent(); return; }
            if (_pressed && (mm.ButtonMask & MouseButtonMask.Left) != 0)
            {
                if (!_panning && mm.Position.DistanceTo(_pressAt) > DragSlop) { _panning = true; PanBy(mm.Position - _pressAt); }
                else if (_panning) PanBy(mm.Relative);
                if (_panning) { MouseDefaultCursorShape = CursorShape.Drag; AcceptEvent(); return; }
            }
            var h = CityAt(mm.Position);
            if (h != _hover) { _hover = h; QueueRedraw(); }
            MouseDefaultCursorShape = h != null ? CursorShape.PointingHand : CursorShape.Arrow;
            SeatInput(e, h); // country seats (MapSeats.cs)
            return;
        }
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } lb)
        {
            if (lb.Pressed) { _pressed = true; _panning = false; _pressAt = lb.Position; AcceptEvent(); return; }
            bool wasPan = _panning;
            _pressed = _panning = false;
            if (wasPan) { MouseDefaultCursorShape = CursorShape.Arrow; AcceptEvent(); return; }
            if (CityAt(lb.Position) == null && SeatInput(e, null)) { AcceptEvent(); return; }
        }
        else if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }) return;
        var mb = (InputEventMouseButton)e;
        var best = CityAt(mb.Position);
        if (best != null)
        {
            Select(best);
            CityClicked?.Invoke(best);
            AcceptEvent();
        }
    }

    // Only the main map has a lens. Route previews keep their own focus and annotations.
    public int Lens { get; set; }
    public bool ShowPortsOnSheet { get; set; } = true;
    public string PriceGood { get; set; } = "cotton_cloth";

    private string LensNote(CitySnapshot town)
    {
        var g = _game!;
        var snap = g.Snap;
        string id = town.Id;
        switch (Lens)
        {
            case 2:
                int incoming = snap.Routes.Count(r => r.Firm == g.Me && r.To == id);
                int outgoing = snap.Routes.Count(r => r.Firm == g.Me && r.From == id);
                return incoming + outgoing == 0 ? "" : $"{incoming} in · {outgoing} out";
            case 3:
                var m = g.Market(id, PriceGood);
                return m.HasMarket && g.Known(PriceGood) ? Ui.UnitPrice(m.PriceFarthings, g.Good(PriceGood)) : "No quote";
            case 4:
                var free = town.Plots.Where(p => p.Building == null && (p.ReservedFor == null || p.ReservedFor == g.Me)).ToList();
                return $"{free.Count} free · {free.Count(p => p.Kind == "riverside")} river · {free.Count(p => p.Kind == "pithead")} pit";
            case 5:
                var links = (snap.Links ?? Array.Empty<LinkSnapshot>()).Where(l => l.CityA == id || l.CityB == id).ToList();
                return links.Count == 0 ? "Isolated" : $"{links.Count} links · {Ui.Days(links.Min(l => l.LagDays))} min";
            case 7:
                var seats = snap.Politics?.Families.Where(f => snap.Firms.Any(h => h.Id == f.Firm && h.HomeCity == id)).Sum(f => f.Seats);
                return seats == null ? "No Parliament" : $"{seats} seats · home firms";
            default: return "";
        }
    }

    private void DrawHouseFlag(Vector2 centre, int count, Font font)
    {
        var foot = centre + new Vector2(-9, -10);
        var top = foot + new Vector2(0, -29);
        DrawLine(foot, top, UiTheme.Parchment, 4, true);
        DrawLine(foot, top, UiTheme.Ink, 1.6f, true);
        float w = 17 + 9 * count.ToString().Length;
        var fly = new[] { top, top + new Vector2(w, 0), top + new Vector2(w - 4, 10),
            top + new Vector2(w, 20), top + new Vector2(0, 20) };
        DrawColoredPolygon(fly, HouseColours.For(_game!, _game!.Me) ?? Palette.Prussian);
        DrawPolyline(fly.Append(top).ToArray(), UiTheme.Parchment, 1.3f, true);
        DrawString(font, top + new Vector2(0, 15), count.ToString(), HorizontalAlignment.Center, w - 4, 15, UiTheme.Parchment);
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("617f84"));
        SyncMapEdition();
        if (_map != null)
        {
            var (sc, _) = Transform();
            // Skip the sheet's printed neat-line (a few px at the edges): with the full-screen frame it would show
            // as dark ticks beside the floating card.
            const float trim = 16;
            var src = new Rect2(trim, trim, 1600 - 2 * trim, 2000 - 2 * trim);
            var tex = _map.GetSize();
            var srcPx = new Rect2(src.Position * tex / new Vector2(1600, 2000), src.Size * tex / new Vector2(1600, 2000));
            DrawTextureRectRegion(_map, new Rect2(ToScreen(src.Position), src.Size * sc), srcPx);
            // Behind the floating card: plain sea, so the sheet's margin marks don't peek out around it.
            if (InsetRight > 0) DrawRect(new Rect2(Area.X, 0, Size.X - Area.X, Size.Y), new Color("617f84"));
        }
        if (_game is null) return;
        var font = GetThemeDefaultFont();
        var data = _game.Data;
        var snap = _game.Snap;

        _courses.Clear();
        _cargo.Clear();
        _reserved.Clear();
        if (Lens > 0) Water();

        // Transport links.
        foreach (var l in snap.Links ?? Array.Empty<LinkSnapshot>())
        {
            if (!ShowPortsOnSheet && (IsAbroad(l.CityA) || IsAbroad(l.CityB))) continue;
            if (ShowPort != null && ((IsAbroad(l.CityA) && !ShowPort(l.CityA)) || (IsAbroad(l.CityB) && !ShowPort(l.CityB)))) continue;
            var a = CityPos(l.CityA);
            var b = CityPos(l.CityB);
            switch (l.Mode)
            {
                case "rail":
                    DrawLine(a, b, UiTheme.Ink, 3f, true);
                    var rn = (b - a).Orthogonal().Normalized() * 4;
                    for (float d = 8; d < a.DistanceTo(b) - 4; d += 10) { var p0 = a.Lerp(b, d / a.DistanceTo(b)); DrawLine(p0 - rn, p0 + rn, UiTheme.Ink, 1.2f); }
                    break;
                case "road":
                case "river_canal":
                case "canal":
                    var way = Course(l.CityA, l.CityB);
                    bool canal = l.Mode != "road";
                    DrawPolyline(way, new Color(canal ? UiTheme.Canal : Palette.Umber, Lens == 1 ? .76f : .89f), canal ? 4.7f : 3.6f, true);
                    DrawPolyline(way, new Color(Palette.PaperLight, Lens == 1 ? .56f : .95f), canal ? 1.7f : 1.3f, true);
                    break;
                case "coastal_sea":
                case "coastal_steam":
                case "ocean":
                case "ocean_steam": DrawSeaLane(l.CityA, l.CityB, l.PrivateTrade ? 1f : 0.3f); break;
                default:
                    DrawLine(a, b, UiTheme.Canal, 3f, true);
                    var n = (b - a).Orthogonal().Normalized() * 5;
                    for (float d = 12; d < a.DistanceTo(b) - 6; d += 18) { var p0 = a.Lerp(b, d / a.DistanceTo(b)); DrawLine(p0 - n, p0 + n, UiTheme.Canal, 1.4f); }
                    break;
            }
        }

        // The player's standing routes, along their actual paths.
        foreach (var r in snap.Routes.Where(r => ShowMyRoutes && r.Firm == _game.Me))
            DrawHouseRoute(r.Path, r.Good);

        DrawPlanPath();

        // Cargo in transit: along the roads, canals, rails and sea lanes it actually takes (Cem: not cross-country).
        float now = snap.Tick + TickProgress;
        if (_pathMonth != snap.Month) { _pathCache.Clear(); _pathMonth = snap.Month; }
        foreach (var sh in snap.Shipments)
        {
            if (Lens == 1 && sh.Firm != _game.Me) continue;
            float span = Mathf.Max(1, sh.ArrivalTick - sh.DepartTick);
            float t = Mathf.Clamp((now - sh.DepartTick) / span, 0, 1);
            var p = AlongPath(ShipmentPoints(sh), t);
            if (sh.Firm == _game.Me) DrawCircle(p, 5f, HouseColours.For(_game, sh.Firm) ?? UiTheme.Gold);
            else if (sh.Firm != null) DrawCircle(p, 3.5f, HouseColours.For(_game, sh.Firm) ?? UiTheme.Rival);
            else DrawCircle(p, 2f, new Color(UiTheme.InkSoft, 0.45f));
        }

        // Foreign ports: house-style cartouches on the map's edge, a chevron pointing out to sea.
        foreach (var c in snap.Cities.Where(c => c.Abroad && PortShown(c))) DrawPortCartouche(c);

        if (Lens > 0) DrawSeats(); // country seats, under the towns (MapSeats.cs)

        _townLabels.Clear();
        // Cities.
        foreach (var c in snap.Cities.Where(c => !c.Abroad))
        {
            var p = CityPos(c.Id);
            float r = CityRadius(c.Population);
            // Tier marker (assets/map/city_*.svg, 48x48 centred) with hover/selected rings.
            var marker = Marker(c.Population);
            float ms = Mathf.Max(50f, (r + 6) * 2.4f);
            var mrect = new Rect2(p - new Vector2(ms, ms) / 2, new Vector2(ms, ms));
            if (marker != null) DrawTextureRect(marker, mrect, false);
            else { DrawCircle(p, r, new Color("8c2d19")); DrawArc(p, r, 0, Mathf.Tau, 40, UiTheme.Ink, 1.5f, true); }
            var ring = c.Id == SelectedCity ? _ringSel : c.Id == _hover ? _ringHover : null;
            if (ring != null) DrawTextureRect(ring, mrect.Grow(ms * 0.12f), false);
            else if (c.Id == SelectedCity) DrawCircle(p, r + 6, new Color(UiTheme.Gold, 0.45f));
            r = Mathf.Max(r, ms * 0.36f); // labels clear the marker
            int mine = snap.Buildings.Count(b => b.City == c.Id && b.Firm == _game.Me);
            int rivals = snap.Buildings.Count(b => b.City == c.Id && b.Firm != _game.Me);
            bool owned = Lens > 0 && mine > 0;
            font = owned ? Widgets.Kit.Bold : GetThemeDefaultFont();
            string name = c.Name;
            var size = font.GetStringSize(name, HorizontalAlignment.Left, -1, Ui.Scale(17));
            string sub = $"{c.Population / 1000:N0}k people";
            if (mine > 0) sub += $" · {mine} yours";
            if (rivals > 0) sub += $" · {rivals} rival works";
            string note = LensNote(c);
            if (note.Length > 0) sub = note;
            else if (owned) sub = $"{c.Population / 1000:N0}k people · {mine} yours";
            if (owned) DrawHouseFlag(p, mine, font);
            var subSize = font.GetStringSize(sub, HorizontalAlignment.Left, -1, Ui.Scale(12));
            int side = LabelSide.TryGetValue(c.Id, out var sd) ? sd : 0;
            Vector2 labelPos, subPos;
            if (side == 2)
            {
                subPos = p + new Vector2(-subSize.X / 2, -r - 6);
                labelPos = p + new Vector2(-size.X / 2, -r - 24);
            }
            else if (side == 0)
            {
                labelPos = p + new Vector2(-size.X / 2, -r - 8);
                subPos = p + new Vector2(-subSize.X / 2, r + 16);
            }
            else
            {
                float gap = r + 8;
                labelPos = side < 0 ? p + new Vector2(-gap - size.X, 2) : p + new Vector2(gap, 2);
                subPos = side < 0 ? p + new Vector2(-gap - subSize.X, 18) : p + new Vector2(gap, 18);
            }
            if (owned && side is 0 or 2)
            {
                labelPos.Y -= 24;
                if (side == 2) subPos.Y -= 24;
            }
            _townLabels[c.Id] = new Rect2(labelPos - new Vector2(2, size.Y * 0.8f), size + new Vector2(4, 0));
            _reserved.Add(mrect.Grow(5));
            _reserved.Add(_townLabels[c.Id].Grow(3));
            // Each player with works here gets one matching shield, in lobby order.
            if (_game.Net is { } peer && mine + rivals > 0)
            {
                var owners = peer.Seats.Where(seat => snap.Buildings.Any(b => b.City == c.Id && b.Firm == seat.FirmId)).ToArray();
                float y = side is 1 or -1 ? -r - 6 : r - 16;
                for (int j = 0; j < owners.Length; j++)
                {
                    var top = p + new Vector2((j - owners.Length * .5f) * 18, y);
                    DrawTextureRect(HouseColours.Arms(owners[j]), new Rect2(top, new Vector2(18, 21)), false);
                }
            }
            // Label on a paper halo, no box.
            DrawStringOutline(font, labelPos, name, HorizontalAlignment.Left, -1, Ui.Scale(17), 6, UiTheme.Parchment);
            DrawString(font, labelPos, name, HorizontalAlignment.Left, -1, Ui.Scale(17), owned ? new Color("142f43") : new Color("221b17"));
            // One details line at a time: the town under the pointer, else the selected one.
            if (owned || note.Length > 0 || c.Id == (_hover != null && !IsAbroad(_hover) ? _hover : SelectedCity))
            {
                _reserved.Add(new Rect2(subPos-new Vector2(4, subSize.Y*.8f), subSize+new Vector2(8, 2)));
                if (note.Length > 0 || owned) DrawRect(new Rect2(subPos - new Vector2(3, subSize.Y * 0.8f), subSize + new Vector2(6, 1)), new Color(UiTheme.Parchment, 0.95f));
                DrawStringOutline(font, subPos, sub, HorizontalAlignment.Left, -1, Ui.Scale(12), 5, UiTheme.Parchment);
                DrawString(font, subPos, sub, HorizontalAlignment.Left, -1, Ui.Scale(12), UiTheme.InkSoft);
            }
        }

        if (Lens == 2) DrawCargoMarks();
        DrawPlanEnds();

        // Legend.
        if (!ShowLegend) return;
        font = GetThemeDefaultFont();
        if (Lens == 2)
        {
            if (_cargo.Count == 0) return;
            var pt = new Vector2(26, Size.Y - 32);
            DrawLine(pt, pt + new Vector2(45, 0), Palette.Umber, 6, true);
            DrawLine(pt, pt + new Vector2(45, 0), Palette.Gilt, 3, true);
            DrawStringOutline(font, pt+new Vector2(56,6), "Your routes", HorizontalAlignment.Left, -1, Ui.Scale(14), 5, UiTheme.Parchment);
            DrawString(font, pt+new Vector2(56,6), "Your routes", HorizontalAlignment.Left, -1, Ui.Scale(14), Palette.Ink);
            return;
        }
        var lg = new Vector2(14, Size.Y - 92);
        DrawRect(new Rect2(lg - new Vector2(8, 18), new Vector2(250, 96)), new Color(UiTheme.Parchment, 0.9f));
        DrawLine(lg, lg + new Vector2(40, 0), UiTheme.Road, 4f);
        DrawLine(lg, lg + new Vector2(40, 0), Palette.PaperLight, 1.5f);
        DrawString(font, lg + new Vector2(50, 5), "Turnpike road (dear, slow)", HorizontalAlignment.Left, -1, Ui.Scale(13), UiTheme.Ink);
        DrawLine(lg + new Vector2(0, 20), lg + new Vector2(40, 20), UiTheme.Canal, 3f);
        DrawString(font, lg + new Vector2(50, 25), "River / canal (cheap)", HorizontalAlignment.Left, -1, Ui.Scale(13), UiTheme.Ink);
        DrawDashedLine(lg + new Vector2(0, 40), lg + new Vector2(40, 40), UiTheme.SeaRoute, 2f, 8f);
        DrawString(font, lg + new Vector2(50, 45), "Coastal and ocean shipping", HorizontalAlignment.Left, -1, Ui.Scale(13), UiTheme.Ink);
        DrawCircle(lg + new Vector2(20, 60), 5f, HouseColours.For(_game, _game.Me) ?? UiTheme.Gold);
        DrawString(font, lg + new Vector2(50, 65), _game.Net == null ? "Your cargo (grey: rivals)" : "Cargo in house colours", HorizontalAlignment.Left, -1, Ui.Scale(13), UiTheme.Ink);
    }

    private void DrawPortCartouche(CitySnapshot c)
    {
        var p = CityPos(c.Id);
        bool right = AbroadEdge.TryGetValue(c.Id, out var edge) && edge.right;
        bool hover = c.Id == _hover, sel = c.Id == SelectedCity;
        var nameFont = IRGuild.Client.Widgets.Kit.Bold;
        var regionFont = IRGuild.Client.Widgets.Kit.Italic;
        int ns = Ui.Scale(13), rs = Ui.Scale(11);
        string name = c.Name, region = c.Region ?? "";
        float tw = Mathf.Max(nameFont.GetStringSize(name, HorizontalAlignment.Left, -1, ns).X, regionFont.GetStringSize(region, HorizontalAlignment.Left, -1, rs).X);
        float w = Mathf.Max(150, tw + 58), h = 50;
        // Hang the cartouche off the sheet's edge: chevron 6 px in from the screen edge.
        float x0 = right ? Area.X - 18 - w : 18;
        var box = new Rect2(new Vector2(x0, p.Y - h / 2), new Vector2(w, h));
        _reserved.Add(box.Grow(5));
        // Chevron to the open sea, so it reads as "this way, off the sheet".
        float cx = right ? box.End.X : box.Position.X, dir = right ? 1 : -1;
        var chev = new[] { new Vector2(cx, p.Y - 11), new Vector2(cx + dir * 12, p.Y), new Vector2(cx, p.Y + 11) };
        var paper = hover ? Palette.PaperLight : Palette.Paper;
        if (sel) DrawRect(box.Grow(5), new Color(Palette.Gilt, 0.55f));
        DrawRect(box, paper);
        DrawColoredPolygon(chev, paper);
        var edgeCol = hover || sel ? Palette.Prussian : Palette.Ink;
        DrawPolyline(new[] { chev[0], chev[1], chev[2] }, edgeCol, 1.5f, true);
        DrawRect(box, edgeCol, false, 1.5f);
        DrawRect(box.Grow(-4), Palette.PaperEdge, false, 1);
        // Ship glyph on the inboard side.
        var ship = IRGuild.Client.Widgets.Kit.Icon("ship");
        float textL = box.Position.X + (right ? 40 : 14), textR = box.End.X - (right ? 12 : 40);
        if (ship != null)
            DrawTextureRect(ship, new Rect2(right ? box.Position.X + 9 : box.End.X - 35, p.Y - 13, 26, 26), false, new Color(1, 1, 1, 0.8f));
        float tc = (textL + textR) / 2;
        var nsz = nameFont.GetStringSize(name, HorizontalAlignment.Left, -1, ns);
        var rsz = regionFont.GetStringSize(region, HorizontalAlignment.Left, -1, rs);
        DrawString(nameFont, new Vector2(tc - nsz.X / 2, p.Y - 3), name, HorizontalAlignment.Left, -1, ns, Palette.Ink);
        DrawString(regionFont, new Vector2(tc - rsz.X / 2, p.Y + 15), region, HorizontalAlignment.Left, -1, rs, Palette.InkSoft);
    }

    private readonly Dictionary<(string, string, string), string[]> _pathCache = new();
    private int _pathMonth = -1;

    /// <summary>The towns a cargo passes through (cached per month: new links change the cheapest path).</summary>
    private string[] ShipmentTowns(ShipmentSnapshot sh)
    {
        var key = (sh.From, sh.To, sh.Good);
        if (_pathCache.TryGetValue(key, out var towns)) return towns;
        var d = _game!.Data;
        towns = new[] { sh.From, sh.To };
        try
        {
            var (path, _) = _game.Sim.Path(d.CityIndex(sh.From), d.CityIndex(sh.To), d.GoodIndex(sh.Good));
            if (path.Reachable && path.Cities.Length >= 2) towns = path.Cities.Select(c => d.Cities[c].Id).ToArray();
        }
        catch (ArgumentException) { }
        return _pathCache[key] = towns;
    }

    /// <summary>Screen polyline for a cargo: straight along land links, the drawn sea lanes at sea.</summary>
    private List<Vector2> ShipmentPoints(ShipmentSnapshot sh)
    {
        var towns = ShipmentTowns(sh);
        var pts = new List<Vector2> { CityPos(towns[0]) };
        for (int i = 0; i + 1 < towns.Length; i++)
        {
            string a = towns[i], b = towns[i + 1];
            pts.AddRange(Course(a, b).Skip(1));
        }
        return pts;
    }

    private static Vector2 AlongPath(List<Vector2> pts, float t)
    {
        if (pts.Count == 1) return pts[0];
        float total = 0;
        for (int i = 0; i + 1 < pts.Count; i++) total += pts[i].DistanceTo(pts[i + 1]);
        float want = total * t;
        for (int i = 0; i + 1 < pts.Count; i++)
        {
            float seg = pts[i].DistanceTo(pts[i + 1]);
            if (want <= seg || i + 2 == pts.Count) return seg <= 0 ? pts[i + 1] : pts[i].Lerp(pts[i + 1], Mathf.Clamp(want / seg, 0, 1));
            want -= seg;
        }
        return pts[^1];
    }

    private Vector2[] LanePoints(string a, string b)
    {
        bool aAb = IsAbroad(a), bAb = IsAbroad(b);
        if (aAb && bAb) return new[] { CityPos(a), CityPos(b) };
        if (aAb || bAb)
        {
            string home = aAb ? b : a, away = aAb ? a : b;
            var exit = OceanExit.TryGetValue(home, out var e) ? e.Select(q => ToScreen(Project(q.lon, q.lat))) : Enumerable.Empty<Vector2>();
            var pts = exit.Prepend(CityPos(home)).Append(CityPos(away)).ToArray();
            return aAb ? pts.Reverse().ToArray() : pts;
        }
        if (SeaLanes.TryGetValue((a, b), out var wp)) return wp.Select(p => ToScreen(Project(p.lon, p.lat))).Prepend(CityPos(a)).Append(CityPos(b)).ToArray();
        if (SeaLanes.TryGetValue((b, a), out wp)) return wp.Reverse().Select(p => ToScreen(Project(p.lon, p.lat))).Prepend(CityPos(a)).Append(CityPos(b)).ToArray();
        return new[] { CityPos(a), CityPos(b) };
    }

    private void DrawSeaLane(string a, string b, float alpha = 1f)
    {
        var pts = Course(a, b);
        var ink = new Color("f6dfb0", alpha * (Lens == 1 ? .4f : .93f));
        // Keep a continuous dash phase across the many short segments of a bend.
        float phase = 0;
        for (int i = 1; i < pts.Length; i++)
        {
            var a0 = pts[i - 1];
            var vector = pts[i] - a0;
            float length = vector.Length();
            if (length < .001f) continue;
            var dir = vector / length;
            for (float along = -phase; along < length; along += 16f)
                if (along + 8 > 0)
                    DrawLine(a0 + dir*Mathf.Max(0, along), a0 + dir*Mathf.Min(length, along+8), ink, 2f, true);
            phase = (phase + length) % 16f;
        }
    }

    private Vector2[] PlanPoints()
    {
        var pts = new List<Vector2>();
        for (int i = 0; i + 1 < _planPath.Length; i++)
        {
            string a = _planPath[i], b = _planPath[i + 1];
            var seg = Course(a, b);
            pts.AddRange(pts.Count > 0 ? seg.Skip(1) : seg);
        }
        return pts.ToArray();
    }

    private void DrawPlanPath()
    {
        if (_planPath.Length < 2) return;
        var pts = PlanPoints();
        DrawPolyline(pts, Palette.PaperLight, 12f, true);
        DrawPolyline(pts, Palette.Prussian, 6f, true);
        for (int i = 0; i + 1 < pts.Length; i++) DrawDashedLine(pts[i], pts[i + 1], Palette.PaperLight, 2f, 10f);
    }

    private void DrawPlanEnds()
    {
        var font = IRGuild.Client.Widgets.Kit.Caps;
        int cs = Ui.Scale(11);
        void End(string? id, Color fill, string caption, string? note)
        {
            if (id == null) return;
            var p = CityPos(id);
            DrawCircle(p, 17, Palette.PaperLight);
            DrawCircle(p, 13, fill);
            DrawArc(p, 17, 0, Mathf.Tau, 40, Palette.Ink, 2f, true);
            DrawArc(p, 13, 0, Mathf.Tau, 40, Palette.Ink, 1.5f, true);
            var sz = font.GetStringSize(caption, HorizontalAlignment.Left, -1, cs);
            var at = p + new Vector2(-sz.X / 2, 36);
            DrawStringOutline(font, at, caption, HorizontalAlignment.Left, -1, cs, 5, Palette.Paper);
            DrawString(font, at, caption, HorizontalAlignment.Left, -1, cs, Palette.Ink);
            if (note == null) return;
            // Gilt plate (route planner mock v2): "YOUR WORKS" over one or two lines of what they make and use.
            var nf = IRGuild.Client.Widgets.Kit.Bold;
            int ns = Ui.Scale(12), hs = Ui.Scale(9);
            var lines = note.Split('\n');
            float w = lines.Max(l => nf.GetStringSize(l, HorizontalAlignment.Left, -1, ns).X) + 22;
            float lh = ns + 4, h = hs + 8 + lh * lines.Length + 6;
            var box = new Rect2(new Vector2(Mathf.Clamp(p.X - w / 2, 4, Mathf.Max(4, Size.X - w - 4)), at.Y + 8), new Vector2(w, h));
            DrawRect(box, new Color("F6EBCB"));
            DrawRect(box, Palette.Gilt, false, 1);
            DrawRect(new Rect2(box.Position, new Vector2(3, box.Size.Y)), Palette.Gilt);
            DrawString(font, box.Position + new Vector2(12, hs + 5), "YOUR WORKS", HorizontalAlignment.Left, -1, hs, new Color("8A6A22"));
            for (int i = 0; i < lines.Length; i++)
                DrawString(nf, box.Position + new Vector2(12, hs + 8 + lh * (i + 1)), lines[i], HorizontalAlignment.Left, -1, ns, Palette.Ink);
        }
        End(_planFrom, Palette.Gilt, "BUY HERE", _planFromNote);
        End(_planTo, Palette.Verdigris, "SELL HERE", _planToNote);
        if (_planPlate != null && _planPath.Length >= 2)
        {
            var pts = PlanPoints();
            // Plate at the path's halfway point by length.
            float total = 0;
            for (int i = 0; i + 1 < pts.Length; i++) total += pts[i].DistanceTo(pts[i + 1]);
            float half = total / 2, run = 0;
            var mid = pts[0];
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                float d = pts[i].DistanceTo(pts[i + 1]);
                if (run + d >= half) { mid = pts[i].Lerp(pts[i + 1], (half - run) / Mathf.Max(1, d)); break; }
                run += d;
            }
            var pf = IRGuild.Client.Widgets.Kit.Bold;
            int ps = Ui.Scale(14);
            var sz = pf.GetStringSize(_planPlate, HorizontalAlignment.Left, -1, ps);
            var box = new Rect2(mid + new Vector2(-sz.X / 2 - 8, 10), new Vector2(sz.X + 16, sz.Y + 6));
            box.Position = new Vector2(Mathf.Clamp(box.Position.X, 4, Mathf.Max(4, Size.X - box.Size.X - 4)), box.Position.Y);
            DrawRect(box, Palette.Prussian);
            DrawString(pf, box.Position + new Vector2(8, sz.Y - 1), _planPlate, HorizontalAlignment.Left, -1, ps, Palette.PaperLight);
        }
    }
}
