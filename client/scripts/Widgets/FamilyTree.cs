using System.Collections.Generic;
using System.Linq;
using Godot;

namespace IRGuild.Client.Widgets;

/// <summary>One person on the tree. Generation 0 = the head's generation (head, spouse, widowed parent drawn at -1),
/// 1 = children, 2 = grandchildren. PartnerOf names the Id of the person this one married (drawn beside them, joined
/// by the double rule and gilt knot). Line is a short caption (age, role, what they manage).</summary>
public sealed record TreeNode(long Id, string Name, string Line, int Generation, PortraitSpec Spec, long? PartnerOf = null, bool Head = false);

/// <summary>
/// A family tree in the dynasty kit's grammar (client/assets/dynasty/README.md): each person a framed portrait with
/// name and caption; spouses side by side on a double rule with a gilt knot; descent by a single ink line from the
/// couple's knot down to a bar over the children. The head's node takes a gilt double rule; the deceased mourning.
/// Generations are rows; within a row, people come in the order given, each followed by their partner.
/// Raises PersonClicked(id).
/// </summary>
public partial class FamilyTree : Control
{
    public event System.Action<long>? PersonClicked;
    private readonly List<TreeNode> _nodes = new();
    private readonly Dictionary<long, Rect2> _rects = new();
    private long? _hover;
    public float PortraitWidth { get; set; } = 84;

    public IReadOnlyList<TreeNode> Nodes { get => _nodes; set { _nodes.Clear(); _nodes.AddRange(value); Layout(); } }

    public FamilyTree() { TextureFilter = TextureFilterEnum.LinearWithMipmaps; MouseFilter = MouseFilterEnum.Stop; }

    private float CellW => PortraitWidth * 1.75f;
    private float RowH => PortraitWidth * 1.25f + 62;

    private void Layout()
    {
        _rects.Clear();
        var rows = _nodes.Where(n => n.PartnerOf is null).GroupBy(n => n.Generation).OrderBy(g => g.Key).ToList();
        float width = 0;
        int r = 0;
        foreach (var row in rows)
        {
            float x = 0;
            foreach (var n in row)
            {
                _rects[n.Id] = new Rect2(x, r * RowH, CellW, RowH);
                x += CellW;
                foreach (var p in _nodes.Where(p => p.PartnerOf == n.Id)) { _rects[p.Id] = new Rect2(x, r * RowH, CellW, RowH); x += CellW; }
                x += 14;
            }
            width = Mathf.Max(width, x);
            r++;
        }
        // centre each row on the widest
        foreach (var row in rows)
        {
            var ids = row.SelectMany(n => new[] { n.Id }.Concat(_nodes.Where(p => p.PartnerOf == n.Id).Select(p => p.Id))).ToList();
            float rowW = ids.Max(i => _rects[i].End.X);
            float off = (width - rowW) / 2;
            foreach (var i in ids) _rects[i] = _rects[i] with { Position = _rects[i].Position + new Vector2(off, 0) };
        }
        CustomMinimumSize = new Vector2(width, rows.Count * RowH);
        QueueRedraw();
    }

    private Rect2 PortraitRect(Rect2 cell) => new(cell.Position + new Vector2((cell.Size.X - PortraitWidth) / 2, 8), new Vector2(PortraitWidth, PortraitWidth * 1.25f));

    public override void _Draw()
    {
        var ink = new Color("2B2420"); var soft = new Color("5A4E44"); var gilt = new Color("B08D3C");
        var serif = Kit.Bold; var italic = Kit.Italic;
        // couples: double rule + knot; descent from the knot (or the single parent) to the next row
        var byGen = _nodes.GroupBy(n => n.Generation).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var n in _nodes.Where(n => n.PartnerOf is { } pid && _rects.ContainsKey(pid)))
        {
            var a = PortraitRect(_rects[n.PartnerOf!.Value]); var b = PortraitRect(_rects[n.Id]);
            float y = a.GetCenter().Y;
            DrawLine(new Vector2(a.End.X, y - 2), new Vector2(b.Position.X, y - 2), ink, 1.2f);
            DrawLine(new Vector2(a.End.X, y + 2), new Vector2(b.Position.X, y + 2), ink, 1.2f);
            var k = new Vector2((a.End.X + b.Position.X) / 2, y);
            DrawArc(k + new Vector2(-3, 0), 4.5f, 0, Mathf.Tau, 16, gilt, 1.6f);
            DrawArc(k + new Vector2(3, 0), 4.5f, 0, Mathf.Tau, 16, gilt, 1.6f);
        }
        var gens = byGen.Keys.OrderBy(k => k).ToList();
        for (int gi = 0; gi + 1 < gens.Count; gi++)
        {
            var parents = byGen[gens[gi]].Where(n => n.PartnerOf is null).ToList();
            var kids = byGen[gens[gi + 1]].Where(n => n.PartnerOf is null).Select(n => _rects[n.Id]).ToList();
            if (parents.Count == 0 || kids.Count == 0) continue;
            // descent comes from the head's couple if present, else the first
            var p = parents.FirstOrDefault(n => n.Head) ?? parents[0];
            var pr = PortraitRect(_rects[p.Id]);
            var partner = _nodes.FirstOrDefault(x => x.PartnerOf == p.Id);
            float sx = partner != null ? (pr.End.X + PortraitRect(_rects[partner.Id]).Position.X) / 2 : pr.GetCenter().X;
            float top = _rects[p.Id].End.Y - 6, bar = top + 10;
            DrawLine(new Vector2(sx, partner != null ? pr.GetCenter().Y + 6 : pr.End.Y + 30), new Vector2(sx, bar), ink, 1.8f);
            float x0 = Mathf.Min(sx, kids.Min(k => PortraitRect(k).GetCenter().X)), x1 = Mathf.Max(sx, kids.Max(k => PortraitRect(k).GetCenter().X));
            DrawLine(new Vector2(x0, bar), new Vector2(x1, bar), ink, 1.8f);
            foreach (var k in kids) DrawLine(new Vector2(PortraitRect(k).GetCenter().X, bar), new Vector2(PortraitRect(k).GetCenter().X, PortraitRect(k).Position.Y + 2), ink, 1.8f);
        }
        foreach (var n in _nodes)
        {
            if (!_rects.TryGetValue(n.Id, out var cell)) continue;
            var pr = PortraitRect(cell);
            PortraitArt.Draw(this, pr, n.Spec);
            if (n.Head) { DrawRect(pr.Grow(4), gilt, false, 1.4f); DrawRect(pr.Grow(7), gilt, false, 0.8f); }
            if (_hover == n.Id) DrawRect(pr.Grow(3), soft, false, 1f);
            float ty = pr.End.Y + 16;
            DrawString(serif, new Vector2(cell.Position.X, ty), n.Name, HorizontalAlignment.Center, cell.Size.X, 14, n.Spec.Deceased ? soft : ink);
            DrawString(italic, new Vector2(cell.Position.X, ty + 16), n.Line, HorizontalAlignment.Center, cell.Size.X, 12, soft);
        }
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion mm)
        {
            long? h = _rects.FirstOrDefault(kv => PortraitRect(kv.Value).HasPoint(mm.Position)).Key is var k && k != 0 && PortraitRect(_rects[k]).HasPoint(mm.Position) ? k : null;
            if (h != _hover) { _hover = h; QueueRedraw(); }
        }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mb)
            foreach (var kv in _rects) if (PortraitRect(kv.Value).HasPoint(mb.Position)) { PersonClicked?.Invoke(kv.Key); AcceptEvent(); break; }
    }
}
