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
    public float MonthProgress { get; set; }

    private static readonly Rect2 World = new(-80, 120, 1160, 900);

    // Rough England & Wales coastline (lon, lat), closed through southern Scotland.
    private static readonly (double lon, double lat)[] Coast =
    {
        (-3.05, 54.98), (-3.45, 54.75), (-3.6, 54.5), (-3.35, 54.12), (-2.85, 54.05), (-3.05, 53.82), (-3.0, 53.55),
        (-3.05, 53.43), (-3.2, 53.38), (-3.6, 53.3), (-4.1, 53.25), (-4.6, 53.35), (-4.4, 53.0), (-4.75, 52.8),
        (-4.1, 52.6), (-4.1, 52.3), (-4.7, 52.08), (-5.25, 51.88), (-5.05, 51.62), (-4.3, 51.68), (-3.9, 51.57),
        (-3.2, 51.43), (-2.65, 51.6), (-3.0, 51.2), (-3.6, 51.22), (-4.2, 51.2), (-4.55, 51.0), (-5.0, 50.6),
        (-5.7, 50.06), (-5.1, 50.0), (-4.2, 50.33), (-3.5, 50.32), (-3.35, 50.65), (-2.45, 50.6), (-1.95, 50.6),
        (-1.3, 50.78), (-0.8, 50.74), (0.25, 50.75), (1.0, 50.92), (1.4, 51.15), (1.42, 51.36), (0.65, 51.45),
        (0.95, 51.62), (0.9, 51.8), (1.3, 51.95), (1.75, 52.45), (1.68, 52.75), (1.3, 52.95), (0.5, 52.95),
        (0.2, 52.8), (0.35, 53.1), (0.12, 53.45), (-0.1, 53.62), (-0.22, 54.0), (-0.42, 54.22), (-0.62, 54.5),
        (-1.15, 54.62), (-1.3, 54.8), (-1.45, 55.05), (-1.62, 55.6), (-2.0, 55.8), (-2.6, 56.05), (-4.2, 56.1),
        (-5.0, 55.8), (-5.0, 55.0), (-4.4, 54.8), (-3.6, 54.95),
    };
    private static readonly Vector2[] CoastWorld = Coast.Select(p => new Vector2((float)((p.lon + 3.5) * 250), (float)((54.2 - p.lat) * 330))).ToArray();

    public void Bind(GameSession game)
    {
        ClipContents = true;
        _game = game;
        QueueRedraw();
    }

    public void Select(string? city)
    {
        SelectedCity = city;
        QueueRedraw();
    }

    private (float scale, Vector2 offset) Transform()
    {
        float scale = Mathf.Min(Size.X / World.Size.X, Size.Y / World.Size.Y);
        var offset = (Size - World.Size * scale) / 2 - World.Position * scale;
        return (scale, offset);
    }

    private Vector2 ToScreen(Vector2 world)
    {
        var (s, o) = Transform();
        return world * s + o;
    }

    private Vector2 CityPos(string id)
    {
        var c = _game!.City(id);
        return ToScreen(new Vector2(c.MapX, c.MapY));
    }

    private float CityRadius(long population) => 7f + Mathf.Sqrt(population) / 55f;

    public override void _GuiInput(InputEvent e)
    {
        if (_game is null || e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mb) return;
        string? best = null;
        float bestD = float.MaxValue;
        foreach (var c in _game.Snap.Cities)
        {
            float d = CityPos(c.Id).DistanceTo(mb.Position);
            if (d < CityRadius(c.Population) + 18 && d < bestD) { best = c.Id; bestD = d; }
        }
        if (best != null)
        {
            Select(best);
            CityClicked?.Invoke(best);
            AcceptEvent();
        }
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), UiTheme.Sea);
        var coast = CoastWorld.Select(ToScreen).ToArray();
        if (Geometry2D.TriangulatePolygon(coast).Length > 0) DrawColoredPolygon(coast, UiTheme.Land);
        DrawPolyline(coast.Append(coast[0]).ToArray(), UiTheme.LandEdge, 1.5f, true);
        if (_game is null) return;
        var font = GetThemeDefaultFont();
        var data = _game.Data;
        var snap = _game.Snap;

        // Transport links.
        foreach (var l in data.Links)
        {
            var a = CityPos(data.Cities[l.CityA].Id);
            var b = CityPos(data.Cities[l.CityB].Id);
            switch (l.Mode)
            {
                case "road": DrawDashedLine(a, b, UiTheme.Road, 2f, 8f); break;
                case "coastal_sea":
                case "ocean": DrawSeaLane(a, b); break;
                default: DrawLine(a, b, UiTheme.Canal, 3f, true); break;
            }
        }

        // The player's standing routes, along their actual paths.
        foreach (var r in snap.Routes.Where(r => r.Firm == _game.Me))
            for (int i = 0; i + 1 < r.Path.Length; i++)
                DrawLine(CityPos(r.Path[i]), CityPos(r.Path[i + 1]), new Color(UiTheme.Gold, 0.55f), 7f, true);

        // Cargo in transit: interpolate along the straight line between endpoints.
        float now = snap.Tick + MonthProgress;
        foreach (var sh in snap.Shipments)
        {
            float span = Mathf.Max(1, sh.ArrivalTick - sh.DepartTick);
            float t = Mathf.Clamp((now - sh.DepartTick) / span, 0, 1);
            var p = CityPos(sh.From).Lerp(CityPos(sh.To), t);
            if (sh.Firm == _game.Me) DrawCircle(p, 5f, UiTheme.Gold);
            else if (sh.Firm != null) DrawCircle(p, 3.5f, UiTheme.Rival);
            else DrawCircle(p, 2f, new Color(UiTheme.InkSoft, 0.45f));
        }

        // Cities.
        foreach (var c in snap.Cities)
        {
            var p = CityPos(c.Id);
            float r = CityRadius(c.Population);
            if (c.Id == SelectedCity) DrawCircle(p, r + 6, new Color(UiTheme.Gold, 0.45f));
            DrawCircle(p, r, new Color("8c2d19"));
            DrawArc(p, r, 0, Mathf.Tau, 40, UiTheme.Ink, 1.5f, true);
            int mine = snap.Buildings.Count(b => b.City == c.Id && b.Firm == _game.Me);
            int rivals = snap.Buildings.Count(b => b.City == c.Id && b.Firm != _game.Me);
            string name = c.Name;
            var size = font.GetStringSize(name, HorizontalAlignment.Left, -1, 17);
            var labelPos = p + new Vector2(-size.X / 2, -r - 8);
            DrawRect(new Rect2(labelPos + new Vector2(-4, -size.Y + 4), size + new Vector2(8, 2)), new Color(UiTheme.Parchment, 0.85f));
            DrawString(font, labelPos, name, HorizontalAlignment.Left, -1, 17, UiTheme.Ink);
            string sub = $"{c.Population / 1000:N0}k people";
            if (mine > 0) sub += $" · {mine} yours";
            if (rivals > 0) sub += $" · {rivals} rival works";
            var subSize = font.GetStringSize(sub, HorizontalAlignment.Left, -1, 12);
            DrawString(font, p + new Vector2(-subSize.X / 2, r + 16), sub, HorizontalAlignment.Left, -1, 12, UiTheme.InkSoft);
        }

        // Legend.
        var lg = new Vector2(14, Size.Y - 92);
        DrawRect(new Rect2(lg - new Vector2(8, 18), new Vector2(250, 96)), new Color(UiTheme.Parchment, 0.9f));
        DrawDashedLine(lg + new Vector2(0, 0), lg + new Vector2(40, 0), UiTheme.Road, 2f, 8f);
        DrawString(font, lg + new Vector2(50, 5), "Turnpike road (dear, slow)", HorizontalAlignment.Left, -1, 13, UiTheme.Ink);
        DrawLine(lg + new Vector2(0, 20), lg + new Vector2(40, 20), UiTheme.Canal, 3f);
        DrawString(font, lg + new Vector2(50, 25), "River / canal (cheap)", HorizontalAlignment.Left, -1, 13, UiTheme.Ink);
        DrawSeaLane(lg + new Vector2(0, 40), lg + new Vector2(40, 40));
        DrawString(font, lg + new Vector2(50, 45), "Coastal shipping", HorizontalAlignment.Left, -1, 13, UiTheme.Ink);
        DrawCircle(lg + new Vector2(20, 60), 5f, UiTheme.Gold);
        DrawString(font, lg + new Vector2(50, 65), "Your cargo (grey: rivals)", HorizontalAlignment.Left, -1, 13, UiTheme.Ink);
    }

    private void DrawSeaLane(Vector2 a, Vector2 b)
    {
        // Bow the lane outward so coastal routes read as going round by sea.
        var mid = (a + b) / 2;
        var normal = (b - a).Orthogonal().Normalized();
        var ctrl = mid + normal * (a.DistanceTo(b) * 0.18f);
        var pts = new List<Vector2>();
        for (int i = 0; i <= 24; i++)
        {
            float t = i / 24f;
            pts.Add(a.Lerp(ctrl, t).Lerp(ctrl.Lerp(b, t), t));
        }
        for (int i = 0; i + 1 < pts.Count; i += 2) DrawLine(pts[i], pts[i + 1], UiTheme.SeaRoute, 2.5f, true);
    }
}
