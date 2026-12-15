using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text;
using Godot;

namespace IRGuild.Client.Widgets;

/// <summary>Who to draw. Era is the calendar year (dress follows it); Rank 0 labouring … 2 merchant/manufacturer,
/// 3 gentry, 4 peer; Class picks the small accent (gentry star, manufacturer's watch chain). Seed keeps a person's face
/// the same all their life (use the person id).</summary>
public sealed record PortraitSpec(long Seed, bool Male, int Age, int Year, string Class = "Merchant", string[]? Traits = null, bool Deceased = false);

/// <summary>
/// Engraved profile portraits for family members, drawn at runtime: a bust facing left in the 160×200 space of the
/// dynasty portrait frames (opening = ellipse at 80,100, radii 60×80), so a frame from res://assets/dynasty/frames
/// can be laid on top. Face shape is seeded per person; hair, dress and lines follow age, sex, era, class and traits
/// (old_fashioned and the over-sixties dress one era back; dandy gets the showy neckcloth; sickly is thinner and paler;
/// robust is fuller). Palette and hatching follow the ledger style: ink contour, flat washes, engraver's line shading
/// with light from the upper left.
/// </summary>
public static class PortraitArt
{
    private static readonly Vector2 C = new(80, 100);
    private const float Rx = 60, Ry = 80;
    private static Vector2[]? _oval;
    private static Vector2[] Oval => _oval ??= Enumerable.Range(0, 72).Select(i => C + new Vector2(Rx * Mathf.Cos(i * Mathf.Tau / 72), Ry * Mathf.Sin(i * Mathf.Tau / 72))).ToArray();

    static readonly Color Ink = new("2B2420"), Soft = new("5A4E44"), Faint = new("8C7E6E"), PaperL = new("F7F1E3"), Paper = new("EFE6D2"),
        Skin = new("F0E2C9"), SkinPale = new("F2EBDD"), Gilt = new("B08D3C"), Madder = new("8E2F3A"), Prussian = new("2F4F6F"),
        Soot = new("4A4440"), Umber = new("7A5434"), Sap = new("6F7F3F"), Powder = new("E9E3D6"), Linen = new("FBF7EC");

    /// <summary>The frame texture for the year (same set as the head-of-family portrait).</summary>
    public static string FramePath(int year) => "res://assets/dynasty/frames/" + (year < 1830 ? "portrait_oval_copperplate_1770" : year < 1860 ? "portrait_oval_steel_1830" : year < 1900 ? "portrait_oval_litho_1860" : "portrait_oval_chromo_1900") + ".svg";

    // ───────── geometry helpers ─────────
    private static List<Vector2> Bez(Vector2 a, Vector2 b, Vector2 c, Vector2 d, int n = 10)
    {
        var o = new List<Vector2>();
        for (int i = 1; i <= n; i++) { float t = i / (float)n, u = 1 - t; o.Add(u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d); }
        return o;
    }
    private static List<Vector2> Spline(IList<Vector2> p, int n = 6)
    {
        var o = new List<Vector2> { p[0] };
        for (int i = 0; i < p.Count - 1; i++)
        {
            Vector2 p0 = p[Math.Max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Math.Min(p.Count - 1, i + 2)];
            for (int k = 1; k <= n; k++)
            {
                float t = k / (float)n, t2 = t * t, t3 = t2 * t;
                o.Add(0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
            }
        }
        return o;
    }
    private static Vector2[] Ellipse(Vector2 c, float rx, float ry, int n = 24, float rot = 0)
    {
        var o = new Vector2[n];
        for (int i = 0; i < n; i++) { float a = i * Mathf.Tau / n; o[i] = c + new Vector2(rx * Mathf.Cos(a), ry * Mathf.Sin(a)).Rotated(rot); }
        return o;
    }
    private static Vector2[] V(params float[] xy) { var o = new Vector2[xy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = new(xy[2 * i], xy[2 * i + 1]); return o; }

    private sealed class Pen
    {
        public CanvasItem? Ci;
        public StringBuilder? Svg;
        public float Scale = 1;
        public Vector2 Offset;
        public Vector2[] Clip = Oval;

        private void Path(Vector2[] pts, Color color, float width = 0, bool closed = false)
        {
            if (Svg == null)
            {
                var p = Scale == 1 ? pts : pts.Select(v => Offset + v / Scale).ToArray();
                if (width == 0)
                {
                    if (Geometry2D.TriangulatePolygon(p).Length > 0) Ci!.DrawColoredPolygon(p, color);
                }
                else Ci!.DrawPolyline(closed ? p.Append(p[0]).ToArray() : p, color, width, true);
                return;
            }
            var inv = CultureInfo.InvariantCulture;
            Svg.Append("<path d='M");
            foreach (Vector2 v in pts)
            {
                var point = Offset + v / Scale;
                Svg.Append(inv, $"{point.X:0.##},{point.Y:0.##} ");
            }
            if (closed || width == 0) Svg.Append('Z');
            if (width == 0) Svg.Append("' fill='#");
            else Svg.Append(inv, $"' fill='none' stroke-width='{width:0.##}' stroke='#");
            Svg.Append(color.ToHtml(false));
            if (color.A < 1) Svg.Append(inv, $"' opacity='{color.A:0.###}");
            Svg.Append("'/>");
        }

        public IEnumerable<Vector2[]> Clipped(Vector2[] poly)
        {
            if (poly.Length < 3) yield break;
            foreach (var p in Geometry2D.IntersectPolygons(poly, Clip)) if (p.Length >= 3) yield return p;
        }
        public void Fill(Vector2[] poly, Color c)
        {
            foreach (var p in Clipped(poly)) Path(p, c);
        }
        public void Outline(Vector2[] poly, Color c, float w = 1.1f)
        {
            foreach (var p in Clipped(poly)) Path(p, c, w, true);
        }
        public void Line(Vector2[] pts, Color c, float w = 0.8f)
        {
            foreach (var seg in Geometry2D.IntersectPolylineWithPolygon(pts, Clip)) if (seg.Length >= 2) Path(seg, c, w);
        }
        /// <summary>Parallel hatching at angle (degrees) inside poly.</summary>
        public void Hatch(Vector2[] poly, float angleDeg, float step, Color c, float w = 0.55f)
        {
            foreach (var p in Clipped(poly))
            {
                var dir = Vector2.Right.Rotated(Mathf.DegToRad(angleDeg)); var n = new Vector2(-dir.Y, dir.X);
                float lo = p.Min(q => q.Dot(n)), hi = p.Max(q => q.Dot(n));
                float along0 = p.Min(q => q.Dot(dir)) - 2, along1 = p.Max(q => q.Dot(dir)) + 2;
                for (float k = lo + step / 2; k < hi; k += step)
                {
                    var a = n * k + dir * along0; var b = n * k + dir * along1;
                    foreach (var seg in Geometry2D.IntersectPolylineWithPolygon(new[] { a, b }, p)) if (seg.Length >= 2) Path(seg, c, w);
                }
            }
        }
    }

    // ───────── the portrait ─────────
    // Hairlines as thin as 0.1 screen pixels disappear when drawn straight into a
    // small row. Engrave once at 2x, then use mipmaps for the table and tree.
    // Trait arrays are recreated on each snapshot, so the key uses their values.
    private readonly record struct Face(long Id, bool Male, int Age, int Year, string Class, string Traits, bool Deceased);
    private static readonly Dictionary<Face, ImageTexture> Faces = new();
    private static readonly Queue<Face> Oldest = new();
    private static readonly Dictionary<string, Texture2D> Frames = new();

    private static Texture2D? Frame(int year)
    {
        string path = FramePath(year);
        if (Frames.TryGetValue(path, out var frame) && GodotObject.IsInstanceValid(frame)) return frame;
        // Exported resources have import remaps. Never open source SVG files directly.
        string png = path.Replace("/frames/", "/png/2x/frames/").Replace(".svg", ".png");
        foreach (string file in new[] { png, path })
        {
            if (!ResourceLoader.Exists(file) || GD.Load<Texture2D>(file) is not { } tex) continue;
            using var image = tex.GetImage();
            if (image != null && !image.IsEmpty() && image.GenerateMipmaps() == Error.Ok)
                return Frames[path] = ImageTexture.CreateFromImage(image);
            return Frames[path] = tex;
        }
        return null;
    }

    public static void Draw(CanvasItem ci, Rect2 rect, PortraitSpec s, bool frame = true)
    {
        float sc = Mathf.Min(rect.Size.X / 160f, rect.Size.Y / 200f);
        if (sc <= 0) return;
        var size = new Vector2(160, 200) * sc;
        var target = new Rect2(rect.GetCenter() - size / 2, size);
        var key = new Face(s.Seed, s.Male, s.Age, s.Year, s.Class, string.Join("|", s.Traits ?? Array.Empty<string>()), s.Deceased);
        if (!Faces.TryGetValue(key, out var texture))
        {
            var svg = new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='160' height='200' viewBox='0 0 160 200' stroke-linejoin='round' stroke-linecap='round'>");
            Engrave(new Pen { Svg = svg }, s);
            using var image = new Image();
            if (image.LoadSvgFromString(svg.Append("</svg>").ToString(), 2) == Error.Ok && !image.IsEmpty() && image.GetUsedRect().HasArea())
            {
                image.GenerateMipmaps();
                texture = ImageTexture.CreateFromImage(image);
                if (Oldest.Count >= 40) Faces.Remove(Oldest.Dequeue());
                Faces.Add(key, texture);
                Oldest.Enqueue(key);
            }
        }
        if (texture != null) ci.DrawTextureRect(texture, target, false);
        else
        {
            // Keep the procedural drawing available on builds without SVG support.
            ci.DrawSetTransform(target.Position, 0, Vector2.One * sc);
            Engrave(new Pen { Ci = ci }, s);
            ci.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
        if (frame && Frame(s.Year) is { } border) ci.DrawTextureRect(border, target, false);
    }

    private static void Engrave(Pen pen, PortraitSpec s)
    {
        using var rng = new RandomNumberGenerator { Seed = (ulong)(s.Seed * 2654435761L + 97) };
        float R(float a, float b) => rng.RandfRange(a, b);
        var traits = s.Traits ?? Array.Empty<string>();
        bool T(string id) => traits.Contains(id);



        // background: paper with fine horizontal ruling, as in a stipple-and-line engraving
        pen.Fill(Oval, PaperL);
        for (float y = C.Y - Ry + 2; y < C.Y + Ry; y += 2.6f) pen.Line(new[] { new Vector2(0, y), new Vector2(160, y) }, Faint with { A = 0.28f }, 0.45f);

        // age, era, build
        int age = s.Age;
        bool child = age < 13, youth = age < 21;
        int[] eras = { 1770, 1815, 1848, 1871, 1895 };
        int ei = s.Year >= 1888 ? 4 : s.Year >= 1865 ? 3 : s.Year >= 1840 ? 2 : s.Year >= 1810 ? 1 : 0;
        int lag = (age >= 60 ? 1 : 0) + (T("old_fashioned") ? 1 : 0);
        ei = Math.Max(0, ei - lag);
        int era = eras[ei];
        bool gentle = s.Class is "Gentry" or "Peer";
        bool works = s.Class == "Manufacturer";
        float fat = (T("robust") ? 2.5f : 0) - (T("sickly") ? 2.5f : 0) + (age > 45 ? 1.5f : 0) + R(-1, 1);

        // per-person face (seeded once, so it persists through life)
        float noseLen = R(-3f, 4f), hook = R(-2.2f, 3.2f), chinX = R(-3f, 3f), brow = R(-2f, 2f), lipFull = R(0, 1.4f);
        bool beardy = rng.Randf() < 0.55f, balding = rng.Randf() < 0.45f, greys = rng.Randf() < 0.6f;
        var hairCols = new[] { Soot, Umber, Ink, Umber, new Color("A07850") };
        var hairBase = hairCols[rng.RandiRange(0, hairCols.Length - 1)];

        // children are drawn smaller and lower in the oval; the transform keeps one geometry for everyone
        if (child)
        {
            float k = 0.8f + age * 0.012f;
            pen.Offset = new Vector2(80 * (1 - k), 200 * (1 - k) - 6);
            pen.Clip = Oval.Select(p => (p - pen.Offset) / k).ToArray();
            pen.Scale = 1 / k;
            noseLen = 4 + noseLen * 0.3f; hook = -1.5f; chinX = 1.5f;
        }

        float dy = s.Male ? 9 : 13;           // women's heads sit a little lower in the frame
        Vector2 o(float x, float y) => new(x, y + dy);

        // ── body and dress ──
        var shoulders = s.Male
            ? V(8, 200, 12, 176, 22, 154, 46, 145, 66, 140, 98, 136, 124, 140, 142, 154, 150, 178, 154, 200)
            : V(14, 200, 18, 180, 28, 162, 48, 152, 66, 148, 96, 146, 120, 150, 136, 160, 144, 180, 148, 200);
        for (int i = 0; i < shoulders.Length; i++) shoulders[i] += new Vector2(shoulders[i].X < 80 ? -fat : fat, 0);
        var neck = new[] { o(66, 104), o(98, 100), o(102 + fat * .4f, 150), o(62 - fat * .3f, 150) };

        Color coat = s.Male
            ? era switch { 1770 => gentle ? Prussian : T("serious") ? Soot : Madder, 1815 => gentle ? Prussian : Soot, _ => Soot }
            : era switch { 1770 => gentle ? Madder : Sap, 1815 => Linen, 1848 => gentle ? Prussian : Umber, 1871 => Madder, _ => Soot };
        if (T("dandy") && s.Male && era >= 1815) coat = Prussian;
        if (T("frugal") || T("serious")) coat = coat.Darkened(0.15f);

        pen.Fill(shoulders, coat.Lerp(PaperL, 0.35f));
        pen.Hatch(shoulders, 45, 2.4f, Ink with { A = 0.45f });
        pen.Hatch(V(100, 130, 170, 130, 170, 210, 100, 210).Intersect(shoulders), -40, 2.6f, Ink with { A = 0.35f });
        pen.Outline(shoulders, Ink, 1.2f);

        // leg-of-mutton sleeves (1895 women) and puff sleeves (1815 women)
        if (!s.Male && era >= 1895) { var puff = Ellipse(new(132, 168), 22, 26); pen.Fill(puff, coat.Lerp(PaperL, 0.3f)); pen.Hatch(puff, 60, 2.2f, Ink with { A = .45f }); pen.Outline(puff, Ink); }
        if (!s.Male && era == 1815) { var puff = Ellipse(new(128, 160), 16, 12); pen.Fill(puff, Linen); pen.Hatch(puff, 80, 3f, Faint with { A = .6f }); pen.Outline(puff, Ink); }

        // neck (skin) — high collars of 1815/1895 men and 1871/1895 women cover it later
        Color skin = T("sickly") ? SkinPale : Skin;
        pen.Fill(neck, skin);
        pen.Hatch(new[] { o(86, 104), o(100, 100), o(104, 150), o(84, 150) }, 80, 2.6f, Soft with { A = .4f });
        pen.Line(new[] { o(98, 100), o(102 + fat * .4f, 150) }, Ink, 1f);
        pen.Line(new[] { o(64, 112), o(62 - fat * .3f, 150) }, Ink, 1f);

        // décolletage for 1770/1815 women: skin triangle with fichu or ribbon
        if (!s.Male && era <= 1815)
        {
            var dec = V(50, 150, 104, 148, 96, 172, 60, 176);
            pen.Fill(dec, skin); pen.Outline(dec, Ink, .9f);
            if (era == 1770) { var fichu = V(48, 150, 70, 156, 92, 150, 108, 148, 100, 162, 78, 172, 56, 168); pen.Fill(fichu, Linen); pen.Hatch(fichu, 20, 3.2f, Faint with { A = .6f }); pen.Outline(fichu, Ink, .9f); }
        }

        // collars and neckcloths
        if (s.Male)
        {
            switch (era)
            {
                case 1770:
                {
                    var stock = new[] { o(64, 124), o(98, 120), o(98, 134), o(62, 138) };
                    pen.Fill(stock, Linen); pen.Outline(stock, Ink, .9f);
                    var jabot = V(56, 138, 70, 136, 74, 150, 66, 164, 54, 156);
                    pen.Fill(jabot, Linen); pen.Hatch(jabot, 75, 2.8f, Faint with { A = .7f }); pen.Outline(jabot, Ink, .9f);
                    var col = V(96, 118, 116, 124, 126, 142, 104, 140);
                    pen.Fill(col, coat.Lerp(PaperL, .2f)); pen.Hatch(col, 30, 2f, Ink with { A = .5f }); pen.Outline(col, Ink);
                    break;
                }
                case 1815:
                {
                    var cravat = new[] { o(60, 110), o(100, 106), o(102, 132), o(58, 136) };
                    pen.Fill(cravat, Linen); pen.Hatch(cravat, 10, 3f, Faint with { A = .6f }); pen.Outline(cravat, Ink, .9f);
                    var point = new[] { o(62, 110), o(70, 98), o(72, 112) };                         // collar point against the cheek
                    pen.Fill(point, Linen); pen.Outline(point, Ink, .9f);
                    if (T("dandy")) { var bow = Ellipse(o(60, 138), 9, 6); pen.Fill(bow, Linen); pen.Outline(bow, Ink, .9f); }
                    var col = V(94, 108, 118, 116, 128, 146, 104, 138);
                    pen.Fill(col, coat.Lerp(PaperL, .2f)); pen.Hatch(col, 30, 2f, Ink with { A = .5f }); pen.Outline(col, Ink);
                    break;
                }
                case 1848:
                {
                    var stock = new[] { o(62, 114), o(100, 110), o(100, 128), o(60, 132) };
                    pen.Fill(stock, Ink.Lerp(Soot, .5f)); pen.Outline(stock, Ink);
                    var point = new[] { o(63, 114), o(68, 106), o(72, 115) };
                    pen.Fill(point, Linen); pen.Outline(point, Ink, .8f);
                    pen.Line(V(64, 140, 78, 170, 84, 200), Ink, 1.1f);                           // frock-coat lapel
                    break;
                }
                default:
                {
                    float top = era == 1895 ? 108 : 116;
                    var collar = new[] { o(62, top), o(100, top - 4), o(100, 132), o(60, 136) };
                    pen.Fill(collar, Linen); pen.Outline(collar, Ink, .9f);
                    var tie = era == 1895 ? V(58, 136, 66, 136, 68, 168, 62, 176, 56, 168) : V(54, 136, 70, 134, 66, 142, 56, 146);
                    pen.Fill(tie, T("dandy") ? Madder.Lerp(PaperL, .2f) : Ink.Lerp(Soot, .4f)); pen.Outline(tie, Ink, .9f);
                    pen.Line(V(72, 138, 90, 168, 96, 200), Ink, 1.1f);
                    pen.Line(V(62, 138, 50, 160), Ink, 1.1f);
                    break;
                }
            }
            if (gentle && age >= 21) { var star = Enumerable.Range(0, 16).Select(i => new Vector2(118, 178) + Vector2.Right.Rotated(i * Mathf.Tau / 16) * (i % 2 == 0 ? 9 : 4)).ToArray(); pen.Fill(star, Gilt); pen.Outline(star, Ink, .7f); }
            if (works && age >= 21) pen.Line(Spline(V(96, 176, 108, 184, 124, 182)).ToArray(), Gilt, 1.4f);
        }
        else
        {
            switch (era)
            {
                case 1848:
                {
                    var lace = V(50, 150, 106, 146, 112, 158, 50, 164);
                    pen.Fill(lace, Linen); pen.Outline(lace, Ink, .8f);
                    for (float x = 52; x < 110; x += 6) pen.Line(Spline(V(x, 164, x + 3, 167, x + 6, 163)).ToArray(), Ink, .6f);
                    break;
                }
                case 1871:
                case 1895:
                {
                    float top = era == 1895 ? 110 : 128;
                    var col = new[] { o(60, top), o(100, top - 4), o(102, 150), o(58, 152) };
                    pen.Fill(col, coat.Lerp(PaperL, era == 1895 ? .55f : .35f)); pen.Hatch(col, 90, 2.4f, Ink with { A = .35f }); pen.Outline(col, Ink, .9f);
                    var brooch = Ellipse(new(66, 150), 4, 5); pen.Fill(brooch, Gilt); pen.Outline(brooch, Ink, .7f);
                    break;
                }
            }
            if (gentle && age >= 16) for (int i = 0; i < 9; i++) { var p = Ellipse(new Vector2(56 + i * 5.5f, 156 + Mathf.Sin(i * .4f) * 3), 1.7f, 1.7f, 8); pen.Fill(p, Linen); pen.Outline(p, Soft, .5f); }
        }

        // ── head ──
        var face = s.Male
            ? new List<Vector2> { o(60, 50), o(57 + brow * .3f, 62), o(56 + brow, 69), o(57, 74), o(52 + hook * .5f, 79 - hook), o(49 - noseLen, 84), o(55, 87), o(54 - lipFull, 91), o(56, 94), o(54 - lipFull, 97), o(57 + chinX * .3f, 101), o(54 + chinX, 107), o(58 + chinX * .5f, 113 + fat * .3f), o(68, 115 + fat * .5f) }
            : new List<Vector2> { o(61, 56), o(59, 66), o(58 + brow * .5f, 72), o(58, 77), o(55 + hook * .3f, 82 - hook * .6f), o(52 - noseLen * .6f, 88), o(57, 90), o(56 - lipFull, 94), o(58, 96), o(56 - lipFull, 99), o(58, 102), o(57 + chinX * .6f, 107), o(61, 112 + fat * .3f), o(70, 114 + fat * .4f) };
        if (age >= 62) { face[^2] += new Vector2(1.5f, 2); face[^3] += new Vector2(1.5f, 0); }   // receding chin, softer jaw
        var head = Spline(face, 5);
        head.AddRange(Bez(head[^1], o(76 + fat, 118 + fat), o(90 + fat, 118), o(100, 110)));
        head.AddRange(Bez(head[^1], o(106, 104), o(110, 94), o(110, 82)));
        head.AddRange(Bez(head[^1], o(112, 62), o(104, 42), o(86, 36)));
        head.AddRange(Bez(head[^1], o(72, 32), o(62, 40), head[0]));
        var headArr = head.ToArray();
        pen.Fill(headArr, skin);
        // engraver's shade behind the cheek line (light from the front-left)
        var shade = Geometry2D.IntersectPolygons(headArr, new[] { o(78, 30), o(130, 30), o(130, 130), o(70, 130), o(74, 100) });
        foreach (var sh in shade) pen.Hatch(sh, 78, 2.5f, Soft with { A = T("sickly") ? .25f : .38f });
        pen.Hatch(Geometry2D.IntersectPolygons(headArr, new[] { o(54, 100), o(80, 100), o(80, 125), o(54, 125) }).FirstOrDefault() ?? Array.Empty<Vector2>(), 20, 2.6f, Soft with { A = .3f });
        pen.Outline(headArr, Ink, 1.2f);

        // features
        float ey = s.Male ? 71 : 78;
        pen.Line(Spline(new[] { o(60, ey - 1), o(64, ey - 2.2f), o(68, ey - .6f) }).ToArray(), Ink, .9f);          // upper lid
        pen.Line(new[] { o(61, ey + .4f), o(66, ey + .8f) }, Ink, .7f);
        var pupil = Ellipse(o(62.5f, ey - .4f), 1.1f, 1.1f, 8); pen.Fill(pupil, Ink);
        pen.Line(Spline(new[] { o(57, ey - 6 + brow * .3f), o(62, ey - 7.5f), o(69, ey - 6.2f) }).ToArray(), s.Male ? Ink : Soft, s.Male ? 1.4f : 1f);
        float nt = s.Male ? 84 : 88;
        pen.Line(Spline(new[] { o(54 - noseLen * .5f, nt + 1), o(57, nt + 1.5f), o(58, nt - 1) }).ToArray(), Ink, .7f);   // nostril
        pen.Line(new[] { o(s.Male ? 55 : 57, s.Male ? 94 : 96), o(s.Male ? 60 : 61, s.Male ? 94.5f : 96.5f) }, Ink, .8f);   // mouth
        var ear = Spline(new[] { o(90, ey + 2), o(86, ey + 1), o(84, ey + 8), o(86, ey + 16), o(90, ey + 17) }).ToArray();
        pen.Line(ear, Ink, 1f);
        pen.Line(Spline(new[] { o(88.5f, ey + 5), o(87, ey + 9), o(88.5f, ey + 13) }).ToArray(), Soft, .7f);
        if (age >= 42) pen.Line(Spline(new[] { o(58, nt + 3), o(61, nt + 7), o(62, nt + 12) }).ToArray(), Soft, .6f);   // nasolabial
        if (age >= 55) { pen.Line(new[] { o(70, ey - 1), o(74, ey - 3) }, Soft, .5f); pen.Line(new[] { o(70, ey + 1), o(74, ey + 1.5f) }, Soft, .5f); pen.Line(Spline(new[] { o(60, ey - 12), o(66, ey - 13), o(72, ey - 12) }).ToArray(), Soft, .5f); }
        if (age >= 65) pen.Line(Spline(new[] { o(66, 110), o(72, 116), o(80, 117) }).ToArray(), Soft, .6f);          // jowl
        if (child || !s.Male) { var blush = Ellipse(o(70, ey + 11), 5, 3.5f, 12); pen.Fill(blush, Madder with { A = .12f }); }

        // ── hair ──
        Color hair = hairBase;
        if (age >= 45 && greys) hair = hair.Lerp(Faint, Mathf.Clamp((age - 45) / 25f, 0, 1));
        if (age >= 68) hair = Paper;
        bool powdered = era == 1770 && age >= 16 && (gentle || s.Class == "Merchant" || !s.Male);
        if (powdered) hair = Powder;
        Color hairInk = hair.Luminance > 0.7f ? Faint : Ink;

        void HairShape(Vector2[] poly, float ang = 62, float step = 2.1f)
        {
            pen.Fill(poly, hair.Lerp(PaperL, hair.Luminance > .7f ? 0 : .25f));
            pen.Hatch(poly, ang, step, hairInk with { A = hair.Luminance > .7f ? .55f : .75f });
            pen.Outline(poly, Ink, 1f);
        }
        var cap = new List<Vector2>();                                      // the default cap: hairline over the crown to the nape
        cap.AddRange(Bez(o(59, 52), o(64, 34), o(84, 28), o(100, 36)));
        cap.AddRange(Bez(cap[^1], o(114, 46), o(116, 70), o(108, 92)));
        cap.AddRange(Bez(cap[^1], o(104, 100), o(98, 100), o(94, 92)));
        cap.AddRange(Bez(cap[^1], o(92, 78), o(80, 70), o(72, 62)));
        cap.AddRange(Bez(cap[^1], o(66, 58), o(62, 58), o(59, 52)));

        if (child)
        {
            if (s.Male) HairShape(cap.ToArray());
            else
            {
                var loose = cap.Concat(new[] { o(108, 92), o(112, 120), o(104, 140), o(96, 132), o(94, 104) }).ToArray();
                HairShape(Geometry2D.ConvexHull(loose)); var ribbon = Ellipse(o(102, 44), 6, 4, 12, .5f); pen.Fill(ribbon, Madder.Lerp(PaperL, .2f)); pen.Outline(ribbon, Ink, .8f);
            }
        }
        else if (s.Male)
        {
            bool bald = balding && age >= 48 && era >= 1815 && !(era == 1770);
            switch (era)
            {
                case 1770:
                    HairShape(cap.ToArray(), 20, 2.4f);
                    foreach (var y in new[] { 82f, 92f }) { var roll = Ellipse(o(98, y), 7, 4.5f, 16); pen.Fill(roll, hair); pen.Hatch(roll, 0, 1.8f, hairInk with { A = .6f }); pen.Outline(roll, Ink, .9f); }
                    var queue = new[] { o(106, 96), o(116, 120), o(110, 140), o(102, 122) };
                    pen.Fill(queue, Ink.Lerp(Soot, .4f)); pen.Outline(queue, Ink);
                    break;
                case 1815:
                    if (!bald) HairShape(cap.ToArray().Concat(new[] { o(56, 54), o(60, 46), o(55, 48) }).ToArray(), 120, 2.2f);
                    else HairShape(new[] { o(96, 58), o(112, 70), o(108, 96), o(94, 92), o(92, 72) });
                    var burn = new[] { o(88, 74), o(94, 76), o(90, 100), o(85, 98) }; HairShape(burn, 90, 2f);
                    break;
                case 1848:
                    if (!bald) HairShape(cap.ToArray(), 40); else HairShape(new[] { o(96, 56), o(112, 70), o(108, 96), o(94, 92), o(92, 72) });
                    pen.Line(new[] { o(70, 42), o(84, 36) }, PaperL, 1.2f);   // parting
                    var chop = new[] { o(86, 74), o(94, 78), o(92, 104), o(76, 114), o(72, 108), o(84, 96) }; HairShape(chop, 95, 1.9f);
                    break;
                case 1871:
                    if (!bald) HairShape(cap.ToArray(), 40); else HairShape(new[] { o(96, 56), o(112, 70), o(108, 96), o(94, 92), o(92, 72) });
                    if (beardy && age >= 24)
                    {
                        var beard = Spline(new[] { o(86, 74), o(94, 82), o(96, 106), o(84, 126), o(66, 132), o(54, 124), o(52, 104), o(56, 96), o(62, 97), o(76, 98), o(86, 90) }, 4).ToArray();
                        HairShape(beard, 100, 1.8f);
                    }
                    else { var chop2 = new[] { o(86, 74), o(94, 78), o(92, 104), o(78, 112), o(84, 96) }; HairShape(chop2, 95, 1.9f); }
                    var tache = new[] { o(52, 88.5f), o(62, 88), o(66, 92), o(56, 92.5f) }; if (age >= 24) HairShape(tache, 10, 1.4f);
                    break;
                default:
                {
                    var crop = Bez(o(60, 50), o(66, 36), o(86, 32), o(100, 38)).Concat(Bez(o(100, 38), o(112, 48), o(112, 72), o(104, 88))).Concat(new[] { o(94, 82), o(84, 64), o(70, 56) }).ToArray();
                    if (!bald) HairShape(crop, 30, 2f); else HairShape(new[] { o(98, 60), o(110, 72), o(104, 88), o(94, 82) });
                    if (age >= 22) { var tache2 = new[] { o(51, 88), o(60, 87.5f), o(66, 91), o(57, 92.5f), o(50, 92) }; HairShape(tache2, 10, 1.4f); }
                    break;
                }
            }
        }
        else
        {
            switch (era)
            {
                case 1770:
                {
                    var pouf = Spline(new[] { o(60, 56), o(56, 34), o(66, 10), o(92, 4), o(116, 18), o(122, 50), o(112, 84), o(98, 92), o(94, 76), o(76, 64) }, 5).ToArray();
                    HairShape(pouf, 15, 2.4f);
                    foreach (var y in new[] { 74f, 86f, 98f }) { var curl = Ellipse(o(104, y), 6, 5, 14); pen.Fill(curl, hair); pen.Outline(curl, Ink, .8f); }
                    if (gentle) { var plume = Spline(new[] { o(96, 8), o(110, -6), o(126, 0) }).ToArray(); pen.Line(plume, Ink, 2.4f); }
                    break;
                }
                case 1815:
                {
                    HairShape(cap.ToArray(), 30, 2.2f);
                    foreach (var (x, y) in new[] { (60f, 54f), (66f, 48f), (72f, 44f) }) { var c2 = Ellipse(o(x, y), 4.5f, 4, 12); pen.Fill(c2, hair); pen.Outline(c2, Ink, .8f); }
                    var bun = Ellipse(o(106, 50), 11, 10); HairShape(bun, 140, 2f);
                    break;
                }
                case 1848:
                {
                    HairShape(cap.ToArray(), 10, 2.2f);
                    pen.Line(new[] { o(66, 42), o(80, 34) }, PaperL, 1.2f);
                    for (int i = 0; i < 3; i++) { var r = Ellipse(o(96 + i * 2, 88 + i * 10), 4.5f, 6, 14); pen.Fill(r, hair); pen.Hatch(r, 90, 1.6f, hairInk with { A = .7f }); pen.Outline(r, Ink, .8f); }
                    break;
                }
                case 1871:
                {
                    HairShape(cap.ToArray(), 30, 2.2f);
                    var chignon = Ellipse(o(110, 78), 12, 15, 24, .3f); HairShape(chignon, 120, 2f);
                    break;
                }
                default:
                {
                    var pomp = Spline(new[] { o(58, 54), o(56, 38), o(70, 24), o(94, 22), o(112, 34), o(114, 64), o(104, 90), o(94, 84), o(84, 66), o(70, 58) }, 5).ToArray();
                    HairShape(pomp, 25, 2.1f);
                    var bun = Ellipse(o(100, 22), 9, 7); HairShape(bun, 140, 1.8f);
                    break;
                }
            }
            if (age >= 58 && era <= 1848)
            {   // widow's / matron's cap
                var mob = Spline(new[] { o(56, 50), o(62, 30), o(88, 20), o(114, 30), o(118, 60), o(110, 84) }, 5).Concat(new[] { o(100, 78), o(84, 56), o(64, 54) }).ToArray();
                pen.Fill(mob, Linen); pen.Hatch(mob, 0, 3f, Faint with { A = .5f }); pen.Outline(mob, Ink, .9f);
                var ruff = Spline(new[] { o(56, 52), o(52, 46), o(58, 44) }).ToArray(); pen.Line(ruff, Ink, .8f);
            }
        }

        // the ear sits over the hair
        pen.Line(ear, Ink, 1f);

        // mourning: a sable crape band across the lower oval for the deceased
        if (s.Deceased)
        {
            var band = new[] { new Vector2(14, 160), new Vector2(150, 128), new Vector2(150, 142), new Vector2(14, 174) };
            pen.Fill(band, Ink with { A = .8f });
        }


    }

    private static Vector2[] Intersect(this Vector2[] a, Vector2[] b) => Geometry2D.IntersectPolygons(a, b).FirstOrDefault() ?? Array.Empty<Vector2>();
}

/// <summary>A portrait as a control: set Spec; sizes to keep the 4:5 frame aspect.</summary>
public partial class Portrait : Control
{
    private PortraitSpec? _spec;
    public PortraitSpec? Spec { get => _spec; set { _spec = value; QueueRedraw(); } }
    public bool Framed { get; set; } = true;
    public Portrait() { TextureFilter = TextureFilterEnum.LinearWithMipmaps; CustomMinimumSize = new Vector2(80, 100); MouseFilter = MouseFilterEnum.Pass; }
    public Portrait(PortraitSpec spec, float width = 80) : this() { _spec = spec; CustomMinimumSize = new Vector2(width, width * 1.25f); }
    public override void _Draw() { if (_spec != null) PortraitArt.Draw(this, new Rect2(Vector2.Zero, Size), _spec, Framed); }
}
