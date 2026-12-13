using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Sim.Dynasty;

namespace IRGuild.Client.Widgets;

/// <summary>The rooms of the country-house cutaway. Each says what its people are doing.</summary>
public enum EstateRoom { Study, Drawing, Library, Dowager, Nursery, Gallery, Dining, Away }

/// <summary>One person placed in the house. Line is the short caption under the portrait; Badge a small-caps
/// office line (e.g. "IN PARLIAMENT · J.P."); Tag a gilt tag above the portrait (e.g. "3 SUITORS").
/// Doing, Traits and KnowHow feed the person folio.</summary>
public sealed record EstatePerson(long Id, string Name, string Line, PortraitSpec Spec, EstateRoom Room, string? Badge = null, string? Tag = null,
    string Doing = "", string[]? Traits = null, (string Label, int Permille)[]? KnowHow = null);

/// <summary>A button for the person folio, supplied by the screen (it sends the command).</summary>
public sealed record EstateAction(string Label, Action Run, bool Primary = false);

/// <summary>Everything the house screen shows. HouseState: "built", "building" or "none" (no seat yet: the town house).</summary>
public sealed record EstateModel(string Title, string Subtitle, string Facts, string HouseState, int Year, IReadOnlyList<EstatePerson> People,
    IReadOnlyList<string> Letters, string? StateNote = null);

/// <summary>
/// The family seat as a cut-away country house (mock: client/assets/ui/_mock_estate_house.png, approved by Cem
/// 2026-12-13). <see cref="Build"/> returns the whole screen body: the cutaway, the strip of those away from home and
/// the person folio on the right. <see cref="FromFamily"/> places a FamilySnapshot's people in rooms by what they do.
/// The screen supplies the actions per person (it owns the commands).
/// </summary>
public static partial class EstateHouse
{
    /// <summary>The house screen body. onPerson fires when a person is picked (house or strip); actions gives the
    /// folio buttons for a person (null = none).</summary>
    public static Control Build(EstateModel m, Action<long>? onPerson = null, Func<long, IReadOnlyList<EstateAction>>? actions = null)
    {
        var root = new HBoxContainer();
        root.AddThemeConstantOverride("separation", Kit.Px(18));
        var left = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 2.3f };
        left.AddThemeConstantOverride("separation", Kit.Px(8));
        root.AddChild(left);

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", Kit.Px(14));
        var titles = new VBoxContainer();
        titles.AddChild(Kit.Label(m.Title, Kit.Bold, 28, Ink));
        titles.AddChild(Kit.Label(m.Subtitle, Kit.Italic, 16, Soft));
        head.AddChild(titles);
        var facts = Kit.Label(m.Facts, Kit.Serif, 16, Ink, wrap: true);
        facts.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        head.AddChild(facts);
        left.AddChild(head);

        var cut = new EstateCutaway { Model = m, SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(640, 380) * Kit.U };
        left.AddChild(cut);

        var folio = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1f };
        folio.AddThemeConstantOverride("separation", Kit.Px(6));
        var away = m.People.Where(p => p.Room == EstateRoom.Away).ToList();
        if (away.Count > 0)
        {
            var strip = new HBoxContainer();
            strip.AddThemeConstantOverride("separation", Kit.Px(10));
            strip.AddChild(Kit.Label("AWAY", Kit.Caps, 12, Soft));
            foreach (var p in away) strip.AddChild(AwayCard(p, id => Pick(id)));
            left.AddChild(strip);
        }

        root.AddChild(folio);

        void Pick(long id)
        {
            cut.Selected = id;
            foreach (var c in folio.GetChildren()) c.QueueFree();
            var p = m.People.FirstOrDefault(x => x.Id == id);
            if (p != null) Folio(folio, p, actions?.Invoke(id));
            onPerson?.Invoke(id);
        }
        cut.PersonClicked += Pick;
        var first = m.People.FirstOrDefault(p => p.Room == EstateRoom.Study) ?? m.People.FirstOrDefault(p => p.Room != EstateRoom.Gallery);
        if (first != null) { cut.Selected = first.Id; Folio(folio, first, actions?.Invoke(first.Id)); }
        return root;
    }

    private static Control AwayCard(EstatePerson p, Action<long> pick)
    {
        var b = new Button { Flat = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Kit.Px(10));
        var por = new Portrait(p.Spec, 56 * Kit.U) { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddChild(por);
        var col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        col.AddChild(Kit.Label(p.Name, Kit.Bold, 16, Ink));
        var l = Kit.Label(p.Line, Kit.Italic, 14, Soft, wrap: true);
        col.AddChild(l);
        row.AddChild(col);
        b.AddChild(row);
        b.CustomMinimumSize = new Vector2(220, 76) * Kit.U;
        row.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        b.Pressed += () => pick(p.Id);
        var sb = new StyleBoxFlat { BgColor = new Color("FBF6E8"), BorderColor = new Color("C9B892") };
        sb.SetBorderWidthAll(1);
        b.AddThemeStyleboxOverride("normal", sb);
        b.AddThemeStyleboxOverride("hover", sb);
        b.AddThemeStyleboxOverride("pressed", sb);
        return b;
    }

    private static void Folio(VBoxContainer f, EstatePerson p, IReadOnlyList<EstateAction>? acts)
    {
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", Kit.Px(14));
        top.AddChild(new Portrait(p.Spec, 110 * Kit.U));
        var names = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        names.AddChild(Kit.Label(p.Name, Kit.Bold, 26, Ink, wrap: true));
        names.AddChild(Kit.Label(p.Line, Kit.Italic, 16, Soft, wrap: true));
        if (p.Badge != null) names.AddChild(Kit.Label(p.Badge, Kit.Caps, 12, Green));
        if (p.Traits is { Length: > 0 })
        {
            var chips = new HFlowContainer();
            foreach (var t in p.Traits) chips.AddChild(Chip(TraitName(t)));
            names.AddChild(chips);
        }
        top.AddChild(names);
        f.AddChild(top);
        if (p.Doing != "")
        {
            f.AddChild(Kit.Label("DOING NOW", Kit.Caps, 12, Soft));
            f.AddChild(Kit.Label(p.Doing, Kit.Serif, 17, Ink, wrap: true));
        }
        var kh = (p.KnowHow ?? Array.Empty<(string, int)>()).Where(k => k.Permille > 0).OrderByDescending(k => k.Permille).Take(4).ToList();
        if (kh.Count > 0)
        {
            f.AddChild(Kit.Label("KNOW-HOW · WHAT THEY COULD RUN WELL", Kit.Caps, 12, Soft));
            foreach (var (label, pm) in kh) f.AddChild(new KnowHowBar(label, pm));
        }
        if (acts is { Count: > 0 })
        {
            f.AddChild(Kit.Label("NEXT STEPS", Kit.Caps, 12, Soft));
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", Kit.Px(8));
            flow.AddThemeConstantOverride("v_separation", Kit.Px(8));
            foreach (var a in acts)
            {
                var b = new Button { Text = a.Label };
                b.AddThemeFontSizeOverride("font_size", Kit.Px(16));
                if (a.Primary)
                {
                    var sb = new StyleBoxFlat { BgColor = Ink, ContentMarginLeft = Kit.Px(14), ContentMarginRight = Kit.Px(14), ContentMarginTop = Kit.Px(6), ContentMarginBottom = Kit.Px(6) };
                    foreach (var st in new[] { "normal", "hover", "pressed" }) b.AddThemeStyleboxOverride(st, sb);
                    foreach (var st in new[] { "font_color", "font_hover_color", "font_pressed_color" }) b.AddThemeColorOverride(st, PaperL);
                }
                b.Pressed += a.Run;
                flow.AddChild(b);
            }
            f.AddChild(flow);
        }
    }

    /// <summary>Trait id → words ("improving_landlord" → "Improving landlord"); a name passes through unchanged.</summary>
    public static string TraitName(string id)
    {
        var s = id.Replace('_', ' ').Trim();
        return s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
    }

    private static Control Chip(string text)
    {
        var p = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = new Color("F7F1E3"), BorderColor = Faint };
        sb.SetBorderWidthAll(1);
        sb.ContentMarginLeft = sb.ContentMarginRight = Kit.Px(8);
        sb.ContentMarginTop = sb.ContentMarginBottom = Kit.Px(1);
        p.AddThemeStyleboxOverride("panel", sb);
        p.AddChild(Kit.Label(text, Kit.Serif, 14, Ink));
        return p;
    }

    private sealed partial class KnowHowBar : MockControl
    {
        private readonly string _label; private readonly int _pm;
        public KnowHowBar(string label, int pm) { _label = label; _pm = pm; MinMock = new Vector2(300, 24); }
        protected override void Paint()
        {
            Kit.Text(this, Kit.Serif, 16, new Vector2(0, 17), _label, Ink);
            float x0 = 200, x1 = Size.X - 44;
            DrawRect(new Rect2(x0, 8, x1 - x0, 8), new Color("E2D5B8"));
            DrawRect(new Rect2(x0, 8, (x1 - x0) * Mathf.Clamp(_pm / 1000f, 0, 1), 8), Prussian);
            Kit.Text(this, Kit.Sans, 15, new Vector2(Size.X, 17), (_pm / 10).ToString(), Ink, HorizontalAlignment.Right);
        }
    }

    /// <summary>The country-seat glyph for the Britain map (mock _mock_estate_map.png): the house elevation in its
    /// park, a pennant in the family colour; scaffolding while houseState is "building"; a gilt ring when yours.
    /// pos is the house centre in the canvas's current coordinates; scale 1 ≈ 100 px wide. Leaves the transform reset.</summary>
    public static void DrawSeat(CanvasItem ci, Vector2 pos, float scale, Color familyColour, string houseState, bool yours)
    {
        ci.DrawSetTransform(pos, 0, new Vector2(scale, scale));
        void Rr(float x, float y, float w, float h, Color f, float sw = 1.2f) { ci.DrawRect(new Rect2(x, y, w, h), f); ci.DrawRect(new Rect2(x, y, w, h), Ink, false, sw); }
        Vector2[] El(float cx, float cy, float rx, float ry) => Enumerable.Range(0, 40).Select(i => new Vector2(cx + rx * Mathf.Cos(i * Mathf.Tau / 40), cy + ry * Mathf.Sin(i * Mathf.Tau / 40))).ToArray();
        if (yours) { var ring = El(0, 8, 52, 27).ToList(); ring.Add(ring[0]); ci.DrawPolyline(ring.ToArray(), Gilt, 3, true); }
        var park = El(0, 8, 44, 20);
        ci.DrawColoredPolygon(park, new Color("A7B07A") with { A = 0.6f });
        var pl = park.ToList(); pl.Add(park[0]);
        Kit.Line(ci, pl, Sap, 1.2f, Kit.Dash.Dashed);
        foreach (var (dx, dy) in new[] { (-34f, 6f), (-26f, 16f), (30f, 4f), (36f, 14f), (22f, 20f) })
        { ci.DrawCircle(new Vector2(dx, dy), 4.5f, Sap); ci.DrawArc(new Vector2(dx, dy), 4.5f, 0, Mathf.Tau, 12, Ink, 0.8f, true); }
        if (houseState == "building")
        {
            Rr(-20, -6, 40, 18, Paper); Rr(-20, 4, 16, 8, new Color("E8DCC0"), 1);
            foreach (var (a, b) in new[] { (new Vector2(-24, 14), new Vector2(-24, -14)), (new Vector2(24, 14), new Vector2(24, -14)), (new Vector2(-24, -10), new Vector2(24, -10)), (new Vector2(-24, 2), new Vector2(24, 2)), (new Vector2(-24, -10), new Vector2(-12, 2)), (new Vector2(12, 2), new Vector2(24, -10)) })
                ci.DrawLine(a, b, Umber, 1.6f, true);
        }
        else
        {
            Rr(-28, -2, 12, 14, new Color("E8DCC0")); Rr(16, -2, 12, 14, new Color("E8DCC0"));
            Rr(-16, -10, 32, 22, new Color("F2EAD6"), 1.4f);
            var ped = new[] { new Vector2(-9, -10), new Vector2(0, -17), new Vector2(9, -10) };
            ci.DrawColoredPolygon(ped, new Color("F2EAD6")); ci.DrawPolyline(ped.Append(ped[0]).ToArray(), Ink, 1.2f, true);
            foreach (var dx in new[] { -6f, -2f, 2f, 6f }) ci.DrawLine(new Vector2(dx, -10), new Vector2(dx, 12), Ink, 1, true);
            foreach (var dx in new[] { -14f, -11f, 8f, 11f }) { ci.DrawRect(new Rect2(dx, -6, 3, 4), Soot); ci.DrawRect(new Rect2(dx, 2, 3, 4), Soot); }
        }
        ci.DrawLine(new Vector2(0, -17), new Vector2(0, -34), Ink, 1.4f, true);
        var flag = new[] { new Vector2(0, -34), new Vector2(16, -34), new Vector2(12, -29), new Vector2(16, -24), new Vector2(0, -24) };
        ci.DrawColoredPolygon(flag, familyColour); ci.DrawPolyline(flag.Append(flag[0]).ToArray(), Ink, 1, true);
        ci.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    // ───────── placing a family in its house ─────────

    /// <summary>Places a family's people in rooms by what they are doing. industryNames is indexed like KnowHowPermille;
    /// worksName names a works id (null if unknown). Seat name and county come from the screen (FamilySnapshot.Seat).</summary>
    public static EstateModel FromFamily(FamilySnapshot f, int year, IReadOnlyList<string> industryNames, Func<long, string?> worksName,
        string? seatName = null, string? county = null)
    {
        var people = new List<EstatePerson>();
        string cls = f.Class;
        PortraitSpec Spec(PersonSnapshot p, bool dead = false) => new(p.Id, p.Male, p.Age, year, cls, p.Traits, dead);
        (string, int)[] Kh(PersonSnapshot p) => p.KnowHowPermille.Select((v, i) => (i < industryNames.Count ? industryNames[i] : "?", (int)v)).ToArray();
        string First(PersonSnapshot p) => p.Name.Split(' ')[0];
        string Works(long? id) => id is long w ? worksName(w) ?? "a works" : "";
        var suitors = f.Suitors.ToDictionary(s => s.PersonId, s => s.Suitors.Count);
        string office = string.Join(" · ", new[] { f.Seats > 0 ? "IN PARLIAMENT" : null, f.Magistrate ? "J.P." : null }.Where(s => s != null));

        foreach (var p in f.Members)
        {
            EstateRoom room; string line, doing; string? badge = null, tag = null;
            string runs = p.Manages != null ? $"runs the {Works(p.Manages)}" : "";
            if (p.Role == "head")
            {
                room = EstateRoom.Study; line = "head" + (runs != "" ? " · " + runs : "");
                badge = office == "" ? null : office;
                doing = "Head of the family" + (runs != "" ? $"; {runs} himself." : ", directing the works from the study.");
            }
            else if (p.Manages != null) { room = EstateRoom.Away; line = $"managing the {Works(p.Manages)}"; doing = $"Away, managing the {Works(p.Manages)}."; }
            else if (p.Age < 10) { room = EstateRoom.Nursery; line = $"{p.Age}"; doing = "In the nursery."; }
            else if (p.Role == "widow") { room = EstateRoom.Dowager; line = "widow" + (p.JointureFarthings > 0 ? $" · £{p.JointureFarthings / 960:N0} a year" : ""); doing = "A widow on her jointure, kept for life."; }
            else if (p.Role == "wife") { room = EstateRoom.Drawing; line = "wife"; doing = "Mistress of the house."; }
            else if (p.Eligible)
            {
                room = EstateRoom.Drawing; line = p.Male ? "looking for a wife" : "out this season";
                if (suitors.TryGetValue(p.Id, out int n) && n > 0) tag = $"{n} SUITOR{(n == 1 ? "" : "S")}";
                doing = p.Male ? "Of an age to marry; looking for a match." : "Out this season; suitors call in the drawing room.";
            }
            else if (p.Age < 21)
            {
                room = EstateRoom.Library;
                string? ind = p.ApprenticeIndustry is string a ? IndustryName(a, industryNames) : null;
                line = ind != null ? $"learning {ind.ToLowerInvariant()}" : p.Schooled || p.Education != "none" ? $"at {Edu(p.Education)}" : "at lessons";
                doing = ind != null ? $"Apprenticed to {ind.ToLowerInvariant()}." : $"In the schoolroom; {line}.";
            }
            else if (p.Role == "daughter-in-law") { room = EstateRoom.Drawing; line = "daughter-in-law"; doing = "At home."; }
            else { room = EstateRoom.Dining; line = "at home"; doing = "At home, with no works to run: a manager in waiting."; }
            people.Add(new EstatePerson(p.Id, $"{First(p)}, {p.Age}", line, Spec(p), room, badge, tag, doing, p.Traits, Kh(p)));
        }
        foreach (var p in f.SonsInLaw)
            people.Add(new EstatePerson(p.Id, $"{p.Name}, {p.Age}", "son-in-law" + (p.Manages != null ? $" · manages the {Works(p.Manages)}" : ""), Spec(p),
                EstateRoom.Away, Doing: p.Manages != null ? $"Married into the family; manages the {Works(p.Manages)}." : "Married into the family.", Traits: p.Traits, KnowHow: Kh(p)));
        var letters = new List<string>();
        if (f.Kin != null)
        {
            foreach (var p in f.Kin.Where(k => k.Role == "deceased").OrderByDescending(k => k.DeathYear ?? 0).Take(3))
                people.Add(new EstatePerson(p.Id, First(p), $"d. {p.DeathYear}", Spec(p, true), EstateRoom.Gallery, Doing: $"Died {p.DeathYear}, aged {p.Age}."));
            foreach (var p in f.Kin.Where(k => k.Role == "daughter-out"))
            {
                string mrs = p.SpouseFamily != null ? $"Mrs {p.SpouseFamily}" : "married";
                people.Add(new EstatePerson(p.Id, $"{First(p)}, {p.Age}", $"married out · {mrs}", Spec(p), EstateRoom.Away, Doing: $"Married into the {p.SpouseFamily} family."));
                letters.Add($"A letter from {First(p)} ({mrs})");
            }
        }
        string title = f.House == "none" ? $"The {f.Surname}s at home" : seatName ?? $"{f.Surname} Hall";
        string sub = string.Join(" · ", new[] { county, $"the {f.Surname}s", f.Rank }.Where(s => !string.IsNullOrEmpty(s)));
        string facts = $"Land £{f.LandFarthings / 960:N0} · rents £{f.LandRentLastYear / 960:N0} a year\nHousehold £{f.DrawingsPerYear / 960:N0} a year";
        string? note = f.House == "building" ? "BUILDING · THE HOUSE IS GOING UP" : f.House == "none" ? "NO COUNTRY SEAT YET · THE TOWN HOUSE" : null;
        return new EstateModel(title, sub, facts, f.House, year, people, letters, note);
    }

    private static string IndustryName(string id, IReadOnlyList<string> names) => id switch
    {
        "agriculture" => "Agriculture", "mining" => "Mining", "iron" => "Ironmaking", "metalwares" => "Hardware", "textiles" => "Spinning and weaving",
        "trade" => "Trade", "banking" => "Banking", _ => id,
    };
    private static string Edu(string e) => e switch { "none" => "home", _ => e.Replace('_', ' ') };

    internal static readonly Color Ink = new("2B2420"), Soft = new("5A4E44"), Faint = new("8C7E6E"), Paper = new("EFE6D2"), PaperL = new("F7F1E3"),
        Halo = new("F4EEDF"), Prussian = new("2F4F6F"), Madder = new("8E2F3A"), Umber = new("7A5434"), Gilt = new("B08D3C"), Green = new("346454"),
        Sap = new("6F7F3F"), Soot = new("4A4440"), Ochre = new("C3913A");
}

/// <summary>The cut-away house itself: rooms, furniture and each person's portrait in the room for what they do.
/// Drawn in a 1296×760 design space scaled to fit. Raises PersonClicked(id).</summary>
public partial class EstateCutaway : Control
{
    public event Action<long>? PersonClicked;
    private EstateModel? _m;
    public EstateModel? Model { get => _m; set { _m = value; QueueRedraw(); } }
    private long? _sel, _hover;
    public long? Selected { get => _sel; set { _sel = value; QueueRedraw(); } }
    private readonly List<(long Id, Rect2 R)> _hits = new();

    private const float W = 1296, H = 760;
    private float _s = 1; private Vector2 _o;
    private static Color Ink => EstateHouse.Ink;

    public EstateCutaway() { MouseFilter = MouseFilterEnum.Stop; }

    private static readonly Dictionary<EstateRoom, (Rect2 Box, string Name, string Note, Color Wall)> Rooms = new()
    {
        [EstateRoom.Drawing] = (new Rect2(150, 220, 330, 230), "Drawing room", "the season · callers and suitors", new Color("E4D3C9")),
        [EstateRoom.Library] = (new Rect2(480, 220, 336, 230), "Library and schoolroom", "lessons, apprenticeships", new Color("E9E0C6")),
        [EstateRoom.Dowager] = (new Rect2(816, 220, 330, 230), "Dowager’s rooms", "a jointure for life", new Color("DCE2DD")),
        [EstateRoom.Study] = (new Rect2(150, 450, 300, 250), "Study", "where the works are run from", new Color("E5DDC6")),
        [EstateRoom.Gallery] = (new Rect2(450, 450, 396, 250), "Hall and gallery", "the family’s dead · letters", new Color("EDE5D0")),
        [EstateRoom.Dining] = (new Rect2(846, 450, 300, 250), "Dining room", "family at home", new Color("E6D9CB")),
    };
    // portrait slots (x, y, width) per room; more people than slots shows "+N"
    private static readonly Dictionary<EstateRoom, (float X, float Y, float W)[]> Slots = new()
    {
        [EstateRoom.Drawing] = new[] { (166f, 268f, 76f), (270f, 300f, 64f), (376f, 300f, 64f) },
        [EstateRoom.Library] = new[] { (572f, 276f, 72f), (690f, 290f, 64f) },
        [EstateRoom.Dowager] = new[] { (920f, 268f, 80f), (1000f, 290f, 64f) },
        [EstateRoom.Study] = new[] { (196f, 506f, 84f) },
        [EstateRoom.Gallery] = new[] { (474f, 500f, 62f), (580f, 500f, 62f) },
        [EstateRoom.Dining] = new[] { (870f, 520f, 64f), (986f, 520f, 64f) },
        [EstateRoom.Nursery] = new[] { (612f, 152f, 36f), (650f, 152f, 36f), (574f, 168f, 32f), (690f, 168f, 32f) },
    };

    public override void _Draw()
    {
        if (_m == null) return;
        _s = Mathf.Min(Size.X / W, Size.Y / H);
        _o = (Size - new Vector2(W, H) * _s) / 2;
        _hits.Clear();
        Design();
        House();
        var placed = new List<(EstatePerson P, Rect2 R, bool Small)>();
        var extra = new Dictionary<EstateRoom, int>();
        foreach (var g in _m.People.Where(p => p.Room != EstateRoom.Away).GroupBy(p => p.Room))
        {
            var slots = Slots[g.Key];
            int i = 0;
            foreach (var p in g)
            {
                if (i >= slots.Length) { extra[g.Key] = extra.GetValueOrDefault(g.Key) + 1; continue; }
                var (x, y, w) = slots[i++];
                placed.Add((p, new Rect2(x, y, w, w * 1.25f), g.Key == EstateRoom.Nursery));
            }
        }
        // portraits draw in control pixels and reset the transform themselves
        foreach (var (p, r, _) in placed)
        {
            var px = new Rect2(_o + r.Position * _s, r.Size * _s);
            PortraitArt.Draw(this, px, p.Spec);
            _hits.Add((p.Id, px));
        }
        Design();
        var crowd = placed.GroupBy(t => t.P.Room).ToDictionary(g => g.Key, g => g.Count());
        foreach (var (p, r, small) in placed)
        {
            float room = crowd[p.Room] > 1 ? 112 : 200;
            if (p.Id == _sel) Line(new[] { r.Position + new Vector2(-8, -8), r.Position + new Vector2(r.Size.X + 8, -8), r.Position + new Vector2(r.Size.X + 8, r.Size.Y + 44), r.Position + new Vector2(-8, r.Size.Y + 44) }, EstateHouse.Prussian, 3, true);
            else if (p.Id == _hover) Line(new[] { r.Position + new Vector2(-6, -6), r.Position + new Vector2(r.Size.X + 6, -6), r.Position + new Vector2(r.Size.X + 6, r.Size.Y + 42), r.Position + new Vector2(-6, r.Size.Y + 42) }, EstateHouse.Faint, 2, true);
            if (p.Room == EstateRoom.Gallery) Poly(new[] { new Vector2(r.End.X - 18, r.Position.Y + 2), new Vector2(r.End.X, r.Position.Y + 2), new Vector2(r.End.X - 9, r.Position.Y + 16) }, Ink, Ink, 0);
            if (small) continue;
            float cx = r.Position.X + r.Size.X / 2, y = r.End.Y + 18;
            Txt(Kit.Bold, r.Size.X >= 70 ? 16 : 14, new Vector2(cx, y), Fit(Kit.Bold, r.Size.X >= 70 ? 16 : 14, p.Name, room - 4), Ink, HorizontalAlignment.Center);
            if (p.Line != "") Txt(Kit.Italic, 13, new Vector2(cx, y + 17), Fit(Kit.Italic, 13, p.Line, room), EstateHouse.Soft, HorizontalAlignment.Center);
            if (p.Badge != null) Txt(Kit.Caps, 11, new Vector2(cx, y + 34), p.Badge, EstateHouse.Green, HorizontalAlignment.Center);
            if (p.Tag != null)
            {
                float tw = Kit.Width(Kit.Caps, p.Tag + " ›", 12) + 16;
                var tr = new Rect2(cx - tw / 2, r.Position.Y - 34, tw, 24);
                DrawRect(tr, new Color("F6EBCB")); DrawRect(tr, EstateHouse.Gilt, false, 1.2f);
                Kit.Text(this, Kit.Caps, 12, new Vector2(cx, tr.Position.Y + 17), p.Tag + " ›", new Color("7A5A1A"), HorizontalAlignment.Center);
            }
        }
        var kids = _m.People.Where(p => p.Room == EstateRoom.Nursery).Select(p => p.Name.Split(',')[0]).ToList();
        Txt(Kit.Caps, 12, new Vector2(648, 207), kids.Count == 0 ? "NURSERY" : "NURSERY · " + string.Join(" · ", kids).ToUpperInvariant(), Ink, HorizontalAlignment.Center, false);
        foreach (var (room, n) in extra)
        {
            var b = room == EstateRoom.Nursery ? new Rect2(700, 150, 80, 60) : Rooms[room].Box;
            Txt(Kit.Italic, 14, new Vector2(b.End.X - 12, b.Position.Y + 24), $"+{n} more", EstateHouse.Soft, HorizontalAlignment.Right);
        }
        if (_m.Letters.Count > 0) Txt(Kit.Italic, 14, new Vector2(470, 652), _m.Letters[0] + (_m.Letters.Count > 1 ? $" and {_m.Letters.Count - 1} more" : ""), Ink);
        if (_m.HouseState == "building") Scaffold();
        if (_m.StateNote != null)
        {
            float tw = Kit.Width(Kit.Caps, _m.StateNote, 13) + 24;
            var tr = new Rect2(648 - tw / 2, 726, tw, 26);
            DrawRect(tr, EstateHouse.PaperL); DrawRect(tr, Ink, false, 1.5f);
            Kit.Text(this, Kit.Caps, 13, new Vector2(648, 744), _m.StateNote, Ink, HorizontalAlignment.Center);
        }
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static string Fit(Font f, int size, string s, float max)
    {
        if (Kit.Width(f, s, size) <= max) return s;
        while (s.Length > 1 && Kit.Width(f, s + "…", size) > max) s = s[..^1];
        return s.TrimEnd() + "…";
    }

    private void Design() => DrawSetTransform(_o, 0, new Vector2(_s, _s));

    // ───────── drawing helpers (design space) ─────────
    private void R(float x, float y, float w, float h, Color fill, float sw = 3)
    {
        DrawRect(new Rect2(x, y, w, h), fill);
        if (sw > 0) DrawRect(new Rect2(x, y, w, h), Ink, false, sw);
    }
    private void Poly(Vector2[] pts, Color fill, Color stroke, float sw = 3)
    {
        DrawColoredPolygon(pts, fill);
        if (sw > 0) Line(pts, stroke, sw, true);
    }
    private void Line(IReadOnlyList<Vector2> pts, Color c, float w, bool closed = false)
    {
        var l = pts.ToList(); if (closed) l.Add(pts[0]);
        DrawPolyline(l.ToArray(), c, w, true);
    }
    private void L(float x0, float y0, float x1, float y1, Color c, float w) => DrawLine(new Vector2(x0, y0), new Vector2(x1, y1), c, w, true);
    private void Txt(Font f, int size, Vector2 at, string s, Color c, HorizontalAlignment align = HorizontalAlignment.Left, bool halo = true)
    {
        float w = Kit.Width(f, s, size);
        float x = align switch { HorizontalAlignment.Center => at.X - w / 2, HorizontalAlignment.Right => at.X - w, _ => at.X };
        if (halo) DrawRect(new Rect2(x - 4, at.Y - size * 0.8f, w + 8, size * 1.05f), EstateHouse.Halo with { A = 0.85f });
        DrawString(f, new Vector2(x, at.Y), s, HorizontalAlignment.Left, -1, size, c);
    }

    private void House()
    {
        bool none = _m!.HouseState == "none";
        R(0, 0, W, H, new Color("D9E0DA"), 0);
        var lawn = new List<Vector2> { new(0, 700) };
        for (int i = 1; i <= 24; i++) lawn.Add(new Vector2(W * i / 24f, 700 - 8 * Mathf.Sin(i * 0.5f)));
        lawn.Add(new Vector2(W, H)); lawn.Add(new Vector2(0, H));
        DrawColoredPolygon(lawn.ToArray(), none ? new Color("C9BFA6") : new Color("A7B07A"));
        if (!none)
            foreach (var (cx, cy, r) in new[] { (40f, 640f, 46f), (90f, 670f, 34f), (1250f, 630f, 50f), (1200f, 668f, 36f) })
            { DrawCircle(new Vector2(cx, cy), r, EstateHouse.Sap); DrawArc(new Vector2(cx, cy), r, 0, Mathf.Tau, 40, Ink, 1.2f, true); }

        Poly(new[] { new Vector2(134, 214), new Vector2(648, 120), new Vector2(1162, 214) }, EstateHouse.Faint, Ink, 4);
        R(130, 206, 1036, 14, new Color("E8DCC0"), 2);
        foreach (var (room, (box, name, note, wall)) in Rooms) Room(box, name, room == EstateRoom.Dining && _m.People.Any(p => p.Room == EstateRoom.Dining) ? "family at home" : note, wall);
        Poly(new[] { new Vector2(480, 214), new Vector2(648, 134), new Vector2(816, 214) }, Paper, Ink, 3);

        // furniture
        bool fewDrawing = _m.People.Count(p => p.Room == EstateRoom.Drawing) <= 2;
        if (fewDrawing) { Window(420, 262); Piano(346, 428); }
        Books(492, 280, 64, 140); Books(764, 280, 44, 140);
        Window(866, 270); Fireplace(1064, 428);
        Desk(330, 678); Window(386, 500);
        R(304, 512, 62, 46, EstateHouse.PaperL, 2);
        Line(new[] { new Vector2(306, 548), new Vector2(320, 530), new Vector2(330, 538), new Vector2(342, 524), new Vector2(356, 534) }, EstateHouse.Prussian, 1.6f);
        Stair(670, 678, 170, 210); Table(468, 678);
        R(620, 600, 46, 100, EstateHouse.Soot, 2);
        Table(940, 678, 150); Fireplace(1060, 678);
    }

    private static Color Paper => EstateHouse.Paper;

    private void Room(Rect2 b, string name, string note, Color wall)
    {
        DrawRect(b, wall);
        for (float x = b.Position.X + 14; x < b.End.X - 4; x += 22) L(x, b.Position.Y + 4, x, b.End.Y - 26, new Color(0.17f, 0.14f, 0.13f, 0.07f), 5);
        R(b.Position.X, b.End.Y - 22, b.Size.X, 22, new Color("B59870"), 1);
        for (float x = b.Position.X + 30; x < b.End.X; x += 46) L(x, b.End.Y - 22, x, b.End.Y, EstateHouse.Umber, 1);
        DrawRect(b, Ink, false, 5);
        Kit.Text(this, Kit.Caps, 13, new Vector2(b.Position.X + 12, b.Position.Y + 24), name.ToUpperInvariant(), Ink);
        Kit.Text(this, Kit.Italic, 14, new Vector2(b.Position.X + 12, b.Position.Y + 42), note, EstateHouse.Soft);
    }
    private void Window(float x, float y, float w = 46, float h = 80)
    {
        R(x, y, w, h, new Color("C9D6D4"), 2);
        L(x + w / 2, y, x + w / 2, y + h, Ink, 1.2f); L(x, y + h / 3, x + w, y + h / 3, Ink, 1.2f); L(x, y + 2 * h / 3, x + w, y + 2 * h / 3, Ink, 1.2f);
        var cur = EstateHouse.Madder with { A = 0.55f };
        Poly(new[] { new Vector2(x - 6, y), new Vector2(x + 1, y + h / 2), new Vector2(x - 2, y + h + 6), new Vector2(x - 8, y + h + 6) }, cur, Ink, 1);
        Poly(new[] { new Vector2(x + w + 6, y), new Vector2(x + w - 1, y + h / 2), new Vector2(x + w + 2, y + h + 6), new Vector2(x + w + 8, y + h + 6) }, cur, Ink, 1);
    }
    private void Fireplace(float x, float floor)
    {
        R(x, floor - 64, 70, 64, new Color("E8DCC0"), 1.6f);
        R(x + 14, floor - 40, 42, 40, EstateHouse.Soot, 0);
        Poly(new[] { new Vector2(x + 22, floor - 4), new Vector2(x + 28, floor - 20), new Vector2(x + 34, floor - 8), new Vector2(x + 40, floor - 22), new Vector2(x + 46, floor - 4) }, new Color("D9A936"), new Color("9E3826"), 1.2f);
        R(x - 6, floor - 70, 82, 8, new Color("E8DCC0"), 1.4f);
    }
    private void Books(float x, float y, float w, float h)
    {
        R(x, y, w, h, EstateHouse.Umber with { A = 0.25f }, 2);
        Color[] cols = { EstateHouse.Madder, EstateHouse.Prussian, EstateHouse.Sap, EstateHouse.Umber, EstateHouse.Gilt };
        for (int r = 0; r < (int)(h / 28); r++)
        {
            float yy = y + r * 28, xx = x + 4; int i = 0;
            while (xx < x + w - 8)
            {
                float bw = 6 + (i * 7) % 6;
                R(xx, yy + 4 + i % 3, bw, 22 - i % 3, cols[i % 5], 0.6f);
                xx += bw + 1; i++;
            }
            L(x, yy + 27, x + w, yy + 27, Ink, 2);
        }
    }
    private void Desk(float x, float floor)
    {
        R(x, floor - 46, 110, 10, EstateHouse.Umber, 1.4f);
        R(x + 6, floor - 36, 30, 36, EstateHouse.Umber with { A = 0.7f }, 1);
        R(x + 74, floor - 36, 30, 36, EstateHouse.Umber with { A = 0.7f }, 1);
        R(x + 30, floor - 60, 40, 14, EstateHouse.PaperL, 1);
    }
    private void Piano(float x, float floor)
    {
        Poly(new[] { new Vector2(x, floor - 52), new Vector2(x + 120, floor - 52), new Vector2(x + 130, floor - 40), new Vector2(x + 130, floor - 34), new Vector2(x, floor - 34) }, EstateHouse.Soot, Ink, 1.4f);
        R(x + 6, floor - 40, 100, 6, EstateHouse.PaperL, 0.8f);
        L(x + 10, floor - 34, x + 10, floor, Ink, 3); L(x + 120, floor - 34, x + 120, floor, Ink, 3);
    }
    private void Table(float x, float floor, float w = 100)
    {
        R(x, floor - 40, w, 8, EstateHouse.Umber, 1.4f);
        L(x + 10, floor - 32, x + 10, floor, Ink, 3); L(x + w - 10, floor - 32, x + w - 10, floor, Ink, 3);
        if (w <= 100 && _m!.Letters.Count > 0) { R(x + 50, floor - 50, 28, 10, EstateHouse.PaperL, 1); DrawCircle(new Vector2(x + 64, floor - 45), 3, new Color("9E3826")); }
    }
    private void Stair(float x, float y, float w, float h)
    {
        Poly(new[] { new Vector2(x, y), new Vector2(x + w, y - h), new Vector2(x + w, y) }, new Color("E8DCC0"), Ink, 0);
        for (int i = 0; i < 10; i++)
            Line(new[] { new Vector2(x + i * w / 10, y - i * h / 10), new Vector2(x + (i + 1) * w / 10, y - i * h / 10), new Vector2(x + (i + 1) * w / 10, y - (i + 1) * h / 10) }, Ink, 1.4f);
        L(x, y - 34, x + w, y - h - 34, EstateHouse.Umber, 4);
        for (int i = 1; i < 10; i++) L(x + i * w / 10, y - i * h / 10 - 34, x + i * w / 10, y - i * h / 10, EstateHouse.Umber, 1.4f);
    }
    private void Scaffold()
    {
        var pole = EstateHouse.Umber;
        for (float x = 140; x <= 1160; x += 102) L(x, 120, x, 700, pole, 4);
        for (float y = 200; y < 700; y += 110) L(130, y, 1170, y, pole, 3);
        for (float x = 140; x < 1160; x += 204) L(x, 420, x + 102, 310, pole, 2);
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion mm)
        {
            long? h = _hits.FirstOrDefault(t => t.R.HasPoint(mm.Position)).Id is long id && id != 0 ? id : null;
            if (h != _hover) { _hover = h; MouseDefaultCursorShape = h != null ? CursorShape.PointingHand : CursorShape.Arrow; QueueRedraw(); }
        }
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mb)
        {
            foreach (var (id, r) in _hits) if (r.HasPoint(mb.Position)) { PersonClicked?.Invoke(id); AcceptEvent(); break; }
        }
    }
}
