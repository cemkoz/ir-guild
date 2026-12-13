using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace IRGuild.Client.Widgets;

/// <summary>An institution's look (ADR-028): style Palladian | Greek Revival | Gothic Revival | Italianate; material
/// brick | stone | terracotta; ornament plain | columned | towered | domed. Ids are matched case-insensitively and
/// with or without spaces/underscores ("gothic_revival" = "Gothic Revival").</summary>
public sealed record CivicLook(string Style, string Material, string Ornament);

/// <summary>
/// Civic building elevations drawn from parts (the kit Cem approved 2026-12-13; prototype tools/art/ui/civic_kit.py,
/// sheet client/assets/ui/_mock_institutions_kit.png): a body and roof per style, a porch / tower / dome per style, and
/// the material as a palette, so 4 × 3 × 4 = 48 looks from about 20 parts. Engraved style: ink outlines, flat washes,
/// right-side hatching, hatched ground line. Draw into any rect: the 256×260 design space is fitted and centred.
/// The optional frieze letters the name on the entablature (classical) or a band between the floors.
/// </summary>
public static class CivicArt
{
    static readonly Color Ink = new("2B2420"), Glass = new("B4C4C2"), Door = new("7A5434"), Soot = new("4A4440"), Paper = new("F7F1E3"),
        Copper = new("7E9A8E");
    const float SW = 3, X0 = 40, X1 = 216, TOP = 96, GND = 184;

    private static (Color Wall, Color Trim, Color Course) Mat(string m) => Key(m) switch
    {
        "brick" => (new("B86A50"), new("E8DCC0"), new("8E4A36")),
        "terracotta" => (new("C9774F"), new("E6BE8E"), new("9A5232")),
        _ => (new("DCCFAE"), new("EFE6D2"), new("A39684")),
    };
    private static Color Roof(string style) => style switch { "gothicrevival" => new("5E5A58"), "italianate" => new("7A5434"), _ => new("8C7E6E") };
    public static string Key(string s) => new string(s.ToLowerInvariant().Where(char.IsLetter).ToArray());

    /// <summary>The ornament's step (0 plain … 3 domed): each step adds 15% to capital (ADR-028).</summary>
    public static int OrnamentStep(string ornament) => Key(ornament) switch { "columned" => 1, "towered" => 2, "domed" => 3, _ => 0 };

    public static void Draw(CanvasItem ci, Rect2 rect, CivicLook look, string? frieze = null, bool ground = true)
    {
        float sc = Mathf.Min(rect.Size.X / 256f, rect.Size.Y / 260f);
        var origin = rect.Position + (rect.Size - new Vector2(256, 260) * sc) / 2 + new Vector2(0, 60 * sc);
        ci.DrawSetTransform(origin, 0, new Vector2(sc, sc));
        var p = new P(ci);
        string st = Key(look.Style), orn = Key(look.Ornament);
        var m = Mat(look.Material);
        bool sideTower = orn == "towered" && st is "gothicrevival" or "italianate";
        if (orn == "towered" && !sideTower) Towered(p, st, m);
        if (orn == "domed") Domed(p, st, m);
        Body(p, st, Key(look.Material), m);
        RoofPart(p, st, m);
        if (sideTower) Towered(p, st, m);
        if (orn == "columned") Columned(p, st, m);
        if (!string.IsNullOrEmpty(frieze)) Frieze(ci, p, st, orn, m, frieze!);
        if (ground)
        {
            p.L(6, GND, 250, GND, Ink, 3.4f);
            for (float x = 10; x < 248; x += 11) p.L(x, GND + 10, x + 7, GND + 2, Ink with { A = 0.6f }, 1.2f);
        }
        ci.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    // ───────── parts ─────────
    private static void Window(P p, string st, float cx, float y, float h, Color trim)
    {
        const float w = 14; float x = cx - w / 2;
        List<Vector2> pts = st switch
        {
            "gothicrevival" => p.Path(new Vector2(x, y + h), new Vector2(x, y + 9), Q(new Vector2(x, y + 9), new Vector2(x, y), new Vector2(cx, y - 5)), Q(new Vector2(cx, y - 5), new Vector2(x + w, y), new Vector2(x + w, y + 9)), new Vector2(x + w, y + h)),
            "italianate" => p.Path(new Vector2(x, y + h), new Vector2(x, y + 7), Arc(new Vector2(cx, y + 7), 7, Mathf.Pi, Mathf.Tau), new Vector2(x + w, y + h)),
            _ => p.Path(new Vector2(x, y + h), new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h)),
        };
        p.Poly(pts, Glass, 2.2f);
        p.L(cx, y + 2, cx, y + h, Ink, 1.1f); p.L(x, y + h * .5f, x + w, y + h * .5f, Ink, 1.1f);
        if (st == "palladian") p.R(x - 2, y - 5, w + 4, 4, trim, 1.4f);
        else if (st == "greekrevival") p.R(x - 3, y - 6, w + 6, 5, trim, 1.6f);
    }

    private static void DoorPart(P p, string st, float cx)
    {
        const float w = 22, y = GND - 38; float x = cx - w / 2;
        List<Vector2> pts = st switch
        {
            "gothicrevival" => p.Path(new Vector2(x, GND), new Vector2(x, y + 12), Q(new Vector2(x, y + 12), new Vector2(x, y), new Vector2(cx, y - 6)), Q(new Vector2(cx, y - 6), new Vector2(x + w, y), new Vector2(x + w, y + 12)), new Vector2(x + w, GND)),
            "italianate" or "palladian" => p.Path(new Vector2(x, GND), new Vector2(x, y + 11), Arc(new Vector2(cx, y + 11), 11, Mathf.Pi, Mathf.Tau), new Vector2(x + w, GND)),
            _ => p.Path(new Vector2(x, GND), new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, GND)),
        };
        p.Poly(pts, Door, 2.4f);
        p.L(cx, y + 6, cx, GND, Ink, 1.2f);
    }

    private static void Body(P p, string st, string mat, (Color Wall, Color Trim, Color Course) m)
    {
        p.R(X0, TOP, X1 - X0, GND - TOP, m.Wall, 0);
        float step = mat == "brick" ? 5 : 9;
        for (float y = TOP + step; y < GND; y += step) p.L(X0 + 1, y, X1 - 1, y, m.Course with { A = 0.7f }, 0.6f);
        if (mat == "terracotta") p.R(X0, TOP + 40, X1 - X0, 6, m.Trim, 1.4f);
        if (st == "palladian") for (float y = GND - 40; y < GND; y += 8) p.L(X0, y, X1, y, Ink, 1.2f);
        const int bays = 7;
        for (int i = 0; i < bays; i++)
        {
            float cx = X0 + (X1 - X0) * (i + .5f) / bays;
            Window(p, st, cx, TOP + 14, 26, m.Trim);
            if (i != bays / 2) Window(p, st, cx, GND - 36, 26, m.Trim);
        }
        DoorPart(p, st, (X0 + X1) / 2);
        p.Hatch(X1 - 14, TOP, X1, GND);
        p.R(X0, TOP, X1 - X0, GND - TOP, null, SW);
    }

    private static void RoofPart(P p, string st, (Color Wall, Color Trim, Color Course) m)
    {
        float cx = (X0 + X1) / 2;
        switch (st)
        {
            case "palladian":
                p.R(X0 - 6, TOP - 8, X1 - X0 + 12, 8, m.Trim);
                for (float x = X0; x <= X1; x += 9) p.R(x, TOP - 20, 3, 12, m.Trim, 1.2f);
                p.R(X0 - 4, TOP - 22, X1 - X0 + 8, 4, m.Trim, 1.6f);
                p.Poly(new() { new(cx - 40, TOP - 8), new(cx, TOP - 34), new(cx + 40, TOP - 8) }, m.Trim);
                break;
            case "greekrevival":
                p.R(X0 - 6, TOP - 16, X1 - X0 + 12, 16, m.Trim);
                p.L(X0 - 6, TOP - 9, X1 + 6, TOP - 9, Ink, 1.2f);
                p.R(cx - 44, TOP - 32, 88, 16, m.Trim);
                break;
            case "gothicrevival":
                p.Poly(new() { new(X0 - 4, TOP), new(X0 + 30, TOP - 46), new(X1 - 30, TOP - 46), new(X1 + 4, TOP) }, Roof(st));
                p.Poly(new() { new(cx - 30, TOP), new(cx, TOP - 50), new(cx + 30, TOP) }, m.Wall, 4);
                foreach (var x in new[] { X0 + 2, X1 - 2 }) Pinnacle(p, x, TOP, 14, 26, m.Trim);
                p.Poly(p.Path(new Vector2(cx - 8, TOP - 8), new Vector2(cx - 8, TOP - 22), Q(new Vector2(cx - 8, TOP - 22), new Vector2(cx, TOP - 34), new Vector2(cx + 8, TOP - 22)), new Vector2(cx + 8, TOP - 8)), Glass, 2);
                break;
            default: // italianate
                p.Poly(new() { new(X0 - 10, TOP), new(X0 + 24, TOP - 22), new(X1 - 24, TOP - 22), new(X1 + 10, TOP) }, Roof(st));
                p.R(X0 - 10, TOP - 4, X1 - X0 + 20, 6, m.Trim, 1.8f);
                for (float x = X0 - 6; x <= X1 + 6; x += 12) p.R(x, TOP + 2, 4, 6, m.Trim, 1);
                break;
        }
    }

    private static void Pinnacle(P p, float x, float baseY, float body, float tip, Color trim, float w = 4, float sw = 2) =>
        p.Poly(new() { new(x - w, baseY), new(x - w, baseY - body), new(x, baseY - tip), new(x + w, baseY - body), new(x + w, baseY) }, trim, sw);

    private static void Columned(P p, string st, (Color Wall, Color Trim, Color Course) m)
    {
        float cx = (X0 + X1) / 2;
        if (st == "gothicrevival")
        {
            p.R(cx - 42, GND - 54, 84, 54, m.Wall);
            for (int i = 0; i < 3; i++)
            {
                float ax = cx - 42 + 6 + i * 26;
                p.Poly(p.Path(new Vector2(ax, GND), new Vector2(ax, GND - 26), Q(new Vector2(ax, GND - 26), new Vector2(ax, GND - 40), new Vector2(ax + 11, GND - 46)), Q(new Vector2(ax + 11, GND - 46), new Vector2(ax + 22, GND - 40), new Vector2(ax + 22, GND - 26)), new Vector2(ax + 22, GND)), Soot, 2);
            }
            p.Poly(new() { new(cx - 48, GND - 54), new(cx, GND - 84), new(cx + 48, GND - 54) }, m.Trim);
            return;
        }
        bool greek = st == "greekrevival";
        int n = greek ? 6 : 4;
        float top = greek ? TOP + 8 : TOP + 4, w = greek ? 104 : 84;
        p.R(cx - w / 2 - 4, GND - 6, w + 8, 6, m.Trim);
        for (int i = 0; i < n; i++)
        {
            float x = cx - w / 2 + i * (w - 10) / (n - 1);
            p.R(x, top + 10, 10, GND - 6 - top - 10, m.Trim, 2.2f);
            p.R(x - 2, top + 6, 14, 5, m.Trim, 1.4f);
            if (st == "italianate") p.R(x - 2, GND - 14, 14, 8, m.Trim, 1.4f);
        }
        p.R(cx - w / 2 - 6, top - 4, w + 12, 10, m.Trim);
        float rise = greek ? 18 : 26;
        p.Poly(new() { new(cx - w / 2 - 8, top - 4), new(cx, top - 4 - rise), new(cx + w / 2 + 8, top - 4) }, m.Trim);
        p.Hatch(cx + w / 2 - 6, top + 10, cx + w / 2 + 4, GND - 6, 5);
    }

    private static void Towered(P p, string st, (Color Wall, Color Trim, Color Course) m)
    {
        if (st == "gothicrevival")
        {
            float x = X1 - 6, w = 30;
            p.R(x, TOP - 58, w, GND - TOP + 58, m.Wall);
            p.Poly(p.Path(new Vector2(x + 9, TOP - 18), new Vector2(x + 9, TOP - 36), Q(new Vector2(x + 9, TOP - 36), new Vector2(x + 15, TOP - 46), new Vector2(x + 21, TOP - 36)), new Vector2(x + 21, TOP - 18)), Soot, 2);
            foreach (var xx in new[] { x + 2, x + w - 2 }) Pinnacle(p, xx, TOP - 58, 8, 16, m.Trim, 3, 1.6f);
            p.Poly(new() { new(x + 2, TOP - 58), new(x + w / 2, TOP - 128), new(x + w - 2, TOP - 58) }, Roof(st));
            p.Hatch(x + w - 8, TOP - 58, x + w, GND);
            return;
        }
        if (st == "italianate")
        {
            float x = X0 - 28, w = 30;
            p.R(x, TOP - 62, w, GND - TOP + 62, m.Wall);
            p.R(x - 3, TOP - 66, w + 6, 6, m.Trim, 1.8f);
            for (int i = 0; i < 2; i++)
            {
                float a = x + 6 + i * 10;
                p.Poly(p.Path(new Vector2(a, TOP - 38), new Vector2(a, TOP - 50), Arc(new Vector2(a + 4, TOP - 50), 4, Mathf.Pi, Mathf.Tau), new Vector2(a + 8, TOP - 38)), Soot, 1.6f);
            }
            p.Poly(new() { new(x - 5, TOP - 66), new(x + w / 2, TOP - 84), new(x + w + 5, TOP - 66) }, Roof(st));
            p.Hatch(x + w - 8, TOP - 62, x + w, GND);
            return;
        }
        float cx = (X0 + X1) / 2, b = TOP - (st == "palladian" ? 34 : 32);
        p.R(cx - 14, b - 40, 28, 42, m.Trim);
        p.Circle(new(cx, b - 22), 8, Paper, 2);
        p.L(cx, b - 22, cx, b - 28, Ink, 1.4f); p.L(cx, b - 22, cx + 4, b - 20, Ink, 1.4f);
        p.R(cx - 10, b - 58, 20, 18, m.Trim);
        p.L(cx - 4, b - 56, cx - 4, b - 42, Ink, 1.4f); p.L(cx + 4, b - 56, cx + 4, b - 42, Ink, 1.4f);
        p.Poly(p.Path(new Vector2(cx - 12, b - 58), Q(new Vector2(cx - 12, b - 58), new Vector2(cx, b - 78), new Vector2(cx + 12, b - 58))), Roof(st));
        p.L(cx, b - 68, cx, b - 80, Ink, 2);
    }

    private static void Domed(P p, string st, (Color Wall, Color Trim, Color Course) m)
    {
        float cx = (X0 + X1) / 2;
        if (st == "gothicrevival")
        {
            float b = TOP - 40;
            p.R(cx - 18, b - 30, 36, 34, m.Trim);
            foreach (var xx in new[] { cx - 8, cx + 8 })
                p.Poly(p.Path(new Vector2(xx - 4, b - 4), new Vector2(xx - 4, b - 18), Q(new Vector2(xx - 4, b - 18), new Vector2(xx, b - 26), new Vector2(xx + 4, b - 18)), new Vector2(xx + 4, b - 4)), Glass, 1.4f);
            p.Poly(new() { new(cx - 20, b - 30), new(cx, b - 62), new(cx + 20, b - 30) }, Roof(st));
            foreach (var xx in new[] { cx - 18, cx + 18 }) Pinnacle(p, xx, b - 30, 8, 14, m.Trim, 3, 1.4f);
            return;
        }
        float bb = TOP - (st == "palladian" ? 34 : 32) + 4;
        p.R(cx - 30, bb - 18, 60, 18, m.Trim);
        for (float xx = cx - 24; xx <= cx + 24; xx += 8) p.L(xx, bb - 16, xx, bb - 2, Ink, 1.2f);
        var dome = st == "italianate" ? Roof(st) : Copper;
        var pts = new List<Vector2> { new(cx - 32, bb - 18) };
        for (int i = 0; i <= 24; i++) { float a = Mathf.Pi + i * Mathf.Pi / 24; pts.Add(new(cx + 32 * Mathf.Cos(a), bb - 18 + 30 * Mathf.Sin(a))); }
        p.Poly(pts, dome);
        foreach (var k in new[] { -20f, -8f, 8f, 20f }) p.Line(Q(new(cx + k, bb - 18), new(cx + k * .6f, bb - 40), new(cx, bb - 48)), Ink, 1);
        p.R(cx - 6, bb - 60, 12, 12, m.Trim, 1.6f);
        p.Poly(p.Path(new Vector2(cx - 7, bb - 60), Q(new Vector2(cx - 7, bb - 60), new Vector2(cx, bb - 70), new Vector2(cx + 7, bb - 60))), dome, 1.6f);
    }

    private static void Frieze(CanvasItem ci, P p, string st, string orn, (Color Wall, Color Trim, Color Course) m, string text)
    {
        float y = st == "palladian" ? TOP - 2 : TOP - 6, maxw = 150;
        bool band = st is "italianate" or "gothicrevival";
        if (band) y = TOP + 47;
        if (orn == "columned" && st != "gothicrevival") { y = (st == "greekrevival" ? TOP + 10 : TOP + 6) + 1; maxw = 80; band = false; }
        string s = text.ToUpperInvariant();
        var font = Kit.Caps;
        int size = 7;
        float w = Kit.Width(font, s, size);
        while (w > maxw && size > 4) { size--; w = Kit.Width(font, s, size); }
        if (band) p.R(128 - maxw / 2 - 4, y - 7, maxw + 8, 9, m.Trim, 1);
        ci.DrawString(font, new Vector2(128 - Mathf.Min(w, maxw) / 2, y), s, HorizontalAlignment.Left, maxw, size, Ink);
    }

    // ───────── geometry ─────────
    private static List<Vector2> Q(Vector2 a, Vector2 c, Vector2 b, int n = 8)
    {
        var o = new List<Vector2>();
        for (int i = 1; i <= n; i++) { float t = i / (float)n, u = 1 - t; o.Add(u * u * a + 2 * u * t * c + t * t * b); }
        return o;
    }
    private static List<Vector2> Arc(Vector2 c, float r, float a0, float a1, int n = 10)
    {
        var o = new List<Vector2>();
        for (int i = 0; i <= n; i++) { float a = a0 + (a1 - a0) * i / n; o.Add(c + new Vector2(r * Mathf.Cos(a), r * Mathf.Sin(a))); }
        return o;
    }

    private sealed class P
    {
        private readonly CanvasItem _ci;
        public P(CanvasItem ci) { _ci = ci; }
        public List<Vector2> Path(params object[] parts)
        {
            var o = new List<Vector2>();
            foreach (var x in parts) { if (x is Vector2 v) o.Add(v); else if (x is IEnumerable<Vector2> l) o.AddRange(l); }
            return o;
        }
        public void R(float x, float y, float w, float h, Color? fill, float sw = SW)
        {
            var r = new Rect2(x, y, w, h);
            if (fill is Color f) _ci.DrawRect(r, f);
            if (sw > 0) _ci.DrawRect(r, Ink, false, sw);
        }
        public void Poly(List<Vector2> pts, Color fill, float sw = SW)
        {
            var arr = pts.ToArray();
            if (Geometry2D.TriangulatePolygon(arr).Length > 0) _ci.DrawColoredPolygon(arr, fill);
            if (sw > 0) { var c = pts.ToList(); c.Add(pts[0]); _ci.DrawPolyline(c.ToArray(), Ink, sw, true); }
        }
        public void Line(List<Vector2> pts, Color c, float w) => _ci.DrawPolyline(pts.ToArray(), c, w, true);
        public void L(float x0, float y0, float x1, float y1, Color c, float w) => _ci.DrawLine(new(x0, y0), new(x1, y1), c, w, true);
        public void Circle(Vector2 c, float r, Color fill, float sw) { _ci.DrawCircle(c, r, fill); _ci.DrawArc(c, r, 0, Mathf.Tau, 24, Ink, sw, true); }
        public void Hatch(float x0, float y0, float x1, float y1, float step = 6)
        {
            // diagonal lines clipped to the rect by hand (no clip in immediate drawing)
            float h = y1 - y0;
            for (float i = -h; i < x1 - x0; i += step)
            {
                Vector2 a = new(x0 + i, y1), b = new(x0 + i + h, y0);
                if (a.X < x0) { a = new(x0, y1 - (x0 - a.X)); }
                if (b.X > x1) { b = new(x1, y0 + (b.X - x1)); }
                if (a.X <= x1 && b.X >= x0 && a.Y >= y0 && b.Y <= y1) _ci.DrawLine(a, b, Ink with { A = 0.55f }, 0.9f, true);
            }
        }
    }
}

/// <summary>An elevation as a control (e.g. the look picker's tiles and live preview).</summary>
public partial class CivicElevation : Control
{
    private CivicLook _look = new("Palladian", "stone", "plain");
    private string? _frieze;
    public CivicLook Look { get => _look; set { _look = value; QueueRedraw(); } }
    public string? Frieze { get => _frieze; set { _frieze = value; QueueRedraw(); } }
    public CivicElevation() { MouseFilter = MouseFilterEnum.Pass; CustomMinimumSize = new Vector2(128, 130); }
    public override void _Draw() => CivicArt.Draw(this, new Rect2(Vector2.Zero, Size), _look, _frieze);
}
