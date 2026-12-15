using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>
/// Vacant plots readable at a glance (Cem, 2026-12-13: "you should be able to tell what type a vacant plot is ... whether
/// a field can build an iron mine"). Each plot kind gets its own wash, ground texture, edge and badge, coded by colour AND
/// shape so it survives colour-blindness and small zoom:
///   riverside: river-blue wash, ripple lines, double edge, round badge with a water-wheel;
///   wharf:     ochre wash, plank lines, heavy edge with bollards, square badge with an anchor;
///   town:      brick wash, diagonal hatching, gabled (house-shaped) badge;
///   field:     green wash, furrows, diamond badge with a wheatsheaf;
///   pit-head:  soot wash, cross-hatching, hexagon badge with crossed pick and hammer, plus a roundel for each mineral
///              that can be sunk there (the mines' outputs: coal, ironstone).
/// A key in the top-right names the five. Graphics-owned; CityView calls <see cref="DrawVacantPlot"/> and
/// <see cref="DrawPlotKey"/>.
/// </summary>
public partial class CityView
{
    private sealed record PlotLook(Color Wash, Color Edge, Color Texture, float TexAngle, float TexGap, bool Cross, string Name);

    private static readonly Dictionary<string, PlotLook> Looks = new()
    {
        ["riverside"] = new(new Color(Palette.Prussian, 0.30f), Palette.Prussian, new Color(Palette.Prussian, 0.55f), 0, 7, false, "Riverside · water power"),
        ["wharf"] = new(new Color(Palette.Ochre, 0.42f), Palette.Umber, new Color(Palette.Umber, 0.55f), 90, 6, false, "Wharf · by water"),
        ["town"] = new(new Color(Palette.Madder, 0.26f), Palette.Madder, new Color(Palette.Madder, 0.45f), 45, 6, false, "Town · streets"),
        ["field"] = new(new Color(Palette.SapGreen, 0.38f), Palette.SapGreen, new Color(Palette.SapGreen, 0.70f), -20, 6, false, "Field · open ground"),
        ["pithead"] = new(new Color(Palette.Soot, 0.40f), Palette.Ink, new Color(Palette.Ink, 0.45f), 45, 6, true, "Pit-head · minerals"),
    };

    private static PlotLook LookOf(string kind) =>
        Looks.TryGetValue(kind, out var l) ? l : new(new Color(UiTheme.Parchment, 0.45f), UiTheme.Ink, new Color(UiTheme.Ink, 0.3f), 45, 8, false, kind);

    /// <summary>Minerals that can be sunk on a plot: outputs of the mines that fit it and whose resource the town has.</summary>
    private List<string> MineralsFor(PlotSnapshot plot)
    {
        var data = _game!.Data;
        var has = _game.City(City).HasResource;
        return data.BuildingTypes.Where(t => t.RequiresResource >= 0 && t.FitsPlot(plot.Kind) && has[t.RequiresResource])
            .Select(t => data.Goods[t.RequiresResource].Id).Distinct().ToList();
    }

    private void DrawVacantPlot(Vector2[] pts, PlotSnapshot plot, bool hover, float s)
    {
        var look = LookOf(plot.Kind);
        if (!hover && _previewType != null && _previewPlot != null)
        {
            if (!FitsPreview(plot.Kind))
            {
                DrawColoredPolygon(pts, new Color(Palette.PaperLight, .22f));
                DrawPolyline(pts.Append(pts[0]).ToArray(), new Color(look.Edge, .73f), 1.6f, true);
                return;
            }
            look = look with { Wash = new Color(look.Wash, Mathf.Min(1, look.Wash.A * 1.5f)) };
        }
        DrawColoredPolygon(pts, hover ? look.Wash.Lerp(UiTheme.Parchment, 0.35f) with { A = 0.85f } : look.Wash);
        // ground texture, clipped to the plot
        TextureLines(pts, look.TexAngle, look.TexGap * Mathf.Clamp(s * 1.6f, 0.8f, 2f), look.Texture, plot.Kind == "riverside");
        if (look.Cross) TextureLines(pts, -look.TexAngle, look.TexGap * Mathf.Clamp(s * 1.6f, 0.8f, 2f), look.Texture, false);
        // edge
        var closed = pts.Append(pts[0]).ToArray();
        var edge = hover ? Palette.Prussian : look.Edge;
        switch (plot.Kind)
        {
            case "riverside":
                DrawPolyline(closed, edge, hover ? 3f : 2f, true);
                DrawPolyline(Inset(pts, 4).Append(Inset(pts, 4)[0]).ToArray(), new Color(edge, 0.7f), 1f, true);
                break;
            case "wharf":
                DrawPolyline(closed, edge, hover ? 4f : 3f, true);
                foreach (var p in pts) { DrawCircle(p, 3.5f, Palette.Ink); DrawCircle(p, 1.6f, Palette.PaperLight); }
                break;
            default:
                for (int i = 0; i < pts.Length; i++)
                    DrawDashedLine(pts[i], pts[(i + 1) % pts.Length], edge, hover ? 3f : 2f, 7);
                break;
        }
        // badge at the centroid, sized to the plot (clamped so it reads at every zoom)
        var c = Centroid(pts);
        var (min, max) = (pts.Aggregate(pts[0], (a, b) => new Vector2(Mathf.Min(a.X, b.X), Mathf.Min(a.Y, b.Y))),
                          pts.Aggregate(pts[0], (a, b) => new Vector2(Mathf.Max(a.X, b.X), Mathf.Max(a.Y, b.Y))));
        float r = Mathf.Clamp(Mathf.Min(max.X - min.X, max.Y - min.Y) * 0.28f, 11, 24);
        var minerals = plot.Kind == "pithead" ? MineralsFor(plot) : new List<string>();
        if (minerals.Count > 0) c.Y -= r * 0.55f;
        DrawKindBadge(c, r, plot.Kind, hover);
        if (minerals.Count > 0)
        {
            float mr = r * 0.62f, gap = mr * 2.3f;
            var start = c + new Vector2(-(minerals.Count - 1) * gap / 2, r + mr + 3);
            for (int i = 0; i < minerals.Count; i++)
            {
                var mc = start + new Vector2(i * gap, 0);
                DrawCircle(mc, mr + 2.5f, Palette.PaperLight);
                DrawArc(mc, mr + 2.5f, 0, Mathf.Tau, 24, Palette.Ink, 1.5f, true);
                Kit.Picture(this, Kit.GoodIcon(minerals[i]), new Rect2(mc - new Vector2(mr, mr), new Vector2(2 * mr, 2 * mr)));
            }
        }
    }

    /// <summary>The kind badge: shape and glyph per plot kind (round, square, gable, diamond, hexagon).</summary>
    private void DrawKindBadge(Vector2 c, float r, string kind, bool hover)
    {
        var look = LookOf(kind);
        var fill = kind == "pithead" ? Palette.Soot : look.Edge;
        Vector2[] shape = kind switch
        {
            "riverside" => Ring(c, r, 24, 0),
            "wharf" => Ring(c, r * 1.2f, 4, Mathf.Pi / 4),
            "town" => new[] { c + new Vector2(0, -r * 1.1f), c + new Vector2(r, -r * 0.2f), c + new Vector2(r, r), c + new Vector2(-r, r), c + new Vector2(-r, -r * 0.2f) },
            "field" => Ring(c, r * 1.15f, 4, 0),
            "pithead" => Ring(c, r * 1.08f, 6, Mathf.Pi / 6),
            _ => Ring(c, r, 24, 0),
        };
        var shadow = shape.Select(p => p + new Vector2(2, 2)).ToArray();
        DrawColoredPolygon(shadow, new Color(Palette.Ink, 0.35f));
        DrawColoredPolygon(shape, Palette.PaperLight);
        DrawColoredPolygon(shape.Select(p => c + (p - c) * 0.84f).ToArray(), fill);
        DrawPolyline(shape.Append(shape[0]).ToArray(), hover ? Palette.Prussian : Palette.Ink, hover ? 2.5f : 1.5f, true);
        var g = Palette.PaperLight;
        float w = Mathf.Max(1.5f, r * 0.12f), k = r * 0.55f;
        switch (kind)
        {
            case "riverside": // water-wheel: rim, hub, eight paddles
                DrawArc(c, k, 0, Mathf.Tau, 24, g, w, true);
                for (int i = 0; i < 8; i++)
                {
                    var d = Vector2.Right.Rotated(i * Mathf.Tau / 8);
                    DrawLine(c + d * k * 0.25f, c + d * k * 1.25f, g, w, true);
                }
                DrawCircle(c, w * 1.2f, g);
                break;
            case "wharf": // anchor
                DrawLine(c + new Vector2(0, -k), c + new Vector2(0, k), g, w, true);
                DrawLine(c + new Vector2(-k * 0.5f, -k * 0.55f), c + new Vector2(k * 0.5f, -k * 0.55f), g, w, true);
                DrawArc(c, k * 0.85f, Mathf.Pi * 0.15f, Mathf.Pi * 0.85f, 12, g, w, true);
                DrawArc(c + new Vector2(0, -k * 1.05f), k * 0.22f, 0, Mathf.Tau, 10, g, w * 0.8f, true);
                break;
            case "town": // two houses: door and window
                DrawRect(new Rect2(c + new Vector2(-k * 0.25f, k * 0.15f), new Vector2(k * 0.5f, k * 0.85f)), g);
                DrawRect(new Rect2(c + new Vector2(-k * 0.75f, -k * 0.2f), new Vector2(k * 0.35f, k * 0.35f)), g);
                DrawRect(new Rect2(c + new Vector2(k * 0.4f, -k * 0.2f), new Vector2(k * 0.35f, k * 0.35f)), g);
                break;
            case "field": // wheatsheaf: three stalks, a band
                for (int i = -1; i <= 1; i++)
                {
                    var top = c + new Vector2(i * k * 0.55f, -k);
                    DrawLine(c + new Vector2(i * k * 0.2f, k), top, g, w, true);
                    DrawCircle(top, w * 1.4f, g);
                }
                DrawLine(c + new Vector2(-k * 0.45f, k * 0.1f), c + new Vector2(k * 0.45f, k * 0.1f), g, w * 1.3f, true);
                break;
            case "pithead": // crossed pick and hammer
                DrawLine(c + new Vector2(-k, k), c + new Vector2(k * 0.8f, -k * 0.8f), g, w, true);
                DrawLine(c + new Vector2(k, k), c + new Vector2(-k * 0.8f, -k * 0.8f), g, w, true);
                DrawArc(c + new Vector2(k * 0.8f, -k * 0.8f), k * 0.55f, Mathf.Pi * 0.75f - 1.2f, Mathf.Pi * 0.75f + 1.2f, 8, g, w, true);
                DrawRect(new Rect2(c + new Vector2(-k * 1.05f, -k * 1.05f), new Vector2(k * 0.55f, k * 0.4f)), g);
                break;
        }
    }

    /// <summary>"Vacant plots" key in the top-right of the town view.</summary>
    private void DrawPlotKey(Font font, CitySnapshot snap)
    {
        var kinds = new[] { "town", "riverside", "wharf", "field", "pithead" }
            .Where(k => snap.Plots.Any(p => p.Kind == k && p.Building == null)).ToList();
        if (kinds.Count == 0) return;
        int fs = Ui.Scale(14), hs = Ui.Scale(12);
        float row = Mathf.Max(30, fs * 2.0f), r = row * 0.36f;
        float w = kinds.Max(k => font.GetStringSize(LookOf(k).Name, HorizontalAlignment.Left, -1, fs).X) + r * 2 + 40;
        float h = kinds.Count * row + hs + 22;
        var box = new Rect2(new Vector2(Area.X - w - 16, 16), new Vector2(w, h));
        if (box.Position.X < _townPlate.GetRect().End.X + 10)
        {
            // At laptop widths keep the plan clear with a single line under the town name.
            const float cell = 60;
            var line = new Rect2(16, _townPlate.GetRect().End.Y + 6, cell * kinds.Count, 36);
            DrawRect(line, Palette.PaperLight);
            DrawRect(line, Palette.Ink, false, 1);
            for (int i = 0; i < kinds.Count; i++)
            {
                var centre = line.Position + new Vector2(18 + i * cell, 18);
                DrawKindBadge(centre, 12, kinds[i], false);
                int count = snap.Plots.Count(p => p.Kind == kinds[i] && p.Building == null);
                DrawString(font, centre + new Vector2(16, 6), count.ToString(), HorizontalAlignment.Left, -1, fs, Palette.Ink);
            }
            return;
        }
        DrawRect(box.Grow(3), Palette.Ink);
        DrawRect(box, new Color(Palette.PaperLight, 0.96f));
        DrawRect(box.Grow(-4), Palette.PaperEdge, false, 1);
        DrawString(font, box.Position + new Vector2(14, 10 + font.GetAscent(hs)), "VACANT PLOTS", HorizontalAlignment.Left, -1, hs, Palette.InkSoft);
        for (int i = 0; i < kinds.Count; i++)
        {
            var c = box.Position + new Vector2(14 + r, hs + 18 + row * i + row / 2);
            DrawKindBadge(c, r, kinds[i], false);
            DrawString(font, c + new Vector2(r + 12, font.GetAscent(fs) / 2 - 2), LookOf(kinds[i]).Name, HorizontalAlignment.Left, -1, fs, Palette.Ink);
        }
    }

    // ── geometry helpers ──

    private void TextureLines(Vector2[] poly, float angleDeg, float gap, Color col, bool wavy)
    {
        var dir = Vector2.Right.Rotated(Mathf.DegToRad(angleDeg));
        var nrm = new Vector2(-dir.Y, dir.X);
        var c = Centroid(poly);
        float ext = poly.Max(p => (p - c).Length()) + 2;
        for (float t = -ext; t <= ext; t += gap)
        {
            Vector2[] line;
            if (wavy)
            {
                int n = 16;
                line = Enumerable.Range(0, n + 1).Select(i =>
                {
                    float u = -ext + 2 * ext * i / n;
                    return c + nrm * t + dir * u + nrm * Mathf.Sin(u * 0.35f) * gap * 0.22f;
                }).ToArray();
            }
            else line = new[] { c + nrm * t - dir * ext, c + nrm * t + dir * ext };
            foreach (var seg in Geometry2D.IntersectPolylineWithPolygon(line, poly))
                if (seg.Length >= 2) DrawPolyline(seg, col, 1f, true);
        }
    }

    private static Vector2 Centroid(Vector2[] pts)
    {
        float a = 0, cx = 0, cy = 0;
        for (int i = 0; i < pts.Length; i++)
        {
            var p = pts[i]; var q = pts[(i + 1) % pts.Length];
            float cr = p.X * q.Y - q.X * p.Y;
            a += cr; cx += (p.X + q.X) * cr; cy += (p.Y + q.Y) * cr;
        }
        if (Mathf.Abs(a) < 1e-3f) return pts.Aggregate(Vector2.Zero, (s, p) => s + p) / pts.Length;
        return new Vector2(cx, cy) / (3 * a);
    }

    private static Vector2[] Inset(Vector2[] pts, float d)
    {
        var c = Centroid(pts);
        return pts.Select(p => { var v = p - c; float l = v.Length(); return l > d * 2 ? c + v * ((l - d) / l) : p; }).ToArray();
    }

    private static Vector2[] Ring(Vector2 c, float r, int n, float rot) =>
        Enumerable.Range(0, n).Select(i => c + Vector2.Right.Rotated(rot + i * Mathf.Tau / n) * r).ToArray();
}
