using Godot;

namespace IRGuild.Client;

/// <summary>A lineage node's frame: building elevation inside, with the ink convention of the commodity folio:
/// solid = known, dashed = expected, dotted = rumoured, hatched with a padlock = unknown.</summary>
public partial class NodeFrame : Control
{
    public Texture2D? Picture;
    public ArtsData.State State;
    public bool Selected;
    public bool Pennant; // the player operates works of this family and this is the newest known method

    public override void _Draw()
    {
        var r = new Rect2(Vector2.Zero, Size);
        var ink = Palette.Ink;
        bool faint = State is ArtsData.State.Expected or ArtsData.State.Rumoured;
        DrawRect(r, State == ArtsData.State.Unknown ? Palette.PaperDeep : Palette.PaperLight);

        if (State == ArtsData.State.Unknown)
        {
            // Engraver's hatching at 45°, clipped to the frame.
            var hatch = new Color(Palette.InkFaint, 0.45f);
            for (float c = -r.Size.Y; c < r.Size.X; c += 9)
            {
                var a = new Vector2(c, r.Size.Y);
                var b = new Vector2(c + r.Size.Y, 0);
                if (a.X < 0) { a = new Vector2(0, r.Size.Y + c); }
                if (b.X > r.Size.X) { b = new Vector2(r.Size.X, r.Size.Y - (r.Size.X - c)); }
                DrawLine(a, b, hatch, 1);
            }
            // Padlock.
            var cx = Size.X / 2; var cy = Size.Y / 2 + 6;
            DrawArc(new Vector2(cx, cy - 10), 10, Mathf.Pi, Mathf.Tau, 16, Palette.Gilt.Darkened(0.2f), 4);
            DrawRect(new Rect2(cx - 15, cy - 10, 30, 24), Palette.Gilt);
            DrawRect(new Rect2(cx - 15, cy - 10, 30, 24), Palette.Gilt.Darkened(0.35f), false, 1.5f);
            DrawCircle(new Vector2(cx, cy), 3, Palette.Ink);
        }
        else if (Picture != null)
        {
            var pad = 8f;
            var avail = Size - new Vector2(pad * 2, pad * 2);
            var ts = Picture.GetSize();
            var scale = Mathf.Min(avail.X / ts.X, avail.Y / ts.Y);
            var sz = ts * scale;
            var pos = (Size - sz) / 2;
            DrawTextureRect(Picture, new Rect2(pos, sz), false, new Color(1, 1, 1, faint ? 0.42f : 1f));
        }

        var border = Selected ? Palette.Prussian : State == ArtsData.State.Unknown ? Palette.InkSoft : ink;
        float w = Selected ? 3 : 1.5f;
        switch (State)
        {
            case ArtsData.State.Expected: Dashed(r, border, w, 7, 5); break;
            case ArtsData.State.Rumoured: Dashed(r, border, w, 2, 4); break;
            default: DrawRect(r, border, false, w); break;
        }
        if (Pennant)
        {
            var p = new Vector2(6, -2);
            DrawLine(p, p + new Vector2(0, -16), ink, 1.5f);
            DrawColoredPolygon(new[] { p + new Vector2(0, -16), p + new Vector2(14, -12), p + new Vector2(0, -8) }, Palette.Madder);
        }
    }

    private void Dashed(Rect2 r, Color c, float w, float dash, float gap)
    {
        var tl = r.Position; var br = r.End;
        var tr = new Vector2(br.X, tl.Y); var bl = new Vector2(tl.X, br.Y);
        foreach (var (a, b) in new[] { (tl, tr), (tr, br), (br, bl), (bl, tl) })
        {
            var len = a.DistanceTo(b); var dir = (b - a) / len;
            for (float s = 0; s < len; s += dash + gap)
                DrawLine(a + dir * s, a + dir * Mathf.Min(s + dash, len), c, w);
        }
    }
}
