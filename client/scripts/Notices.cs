using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Dynasty;
using IRGuild.Sim.Politics;

namespace IRGuild.Client;

/// <summary>
/// Cem's playtest (2026-12-13): popups when something important happens (a new technology or good, a bill proposed
/// or passed), and a yearly overview each January in place of the abrupt pause-and-jump to the Family tab.
/// Both pause a single-player game; notices queue and show one at a time.
/// </summary>
public partial class Main
{
    private sealed record Notice(string Kicker, string Title, string Text, string? Action = null, Action? Open = null);

    private readonly Queue<Notice> _notices = new();
    private PanelContainer? _noticeCard;
    private HashSet<string>? _seenTech, _seenGoods, _seenActs;
    private int _yearBookYear;

    // What the family looked like last January, so the overview can say who was born, died or married.
    private Dictionary<long, (string Name, long? Spouse)> _familyLastYear = new();

    /// <summary>Called each refresh: finds new technologies, goods and Acts, and opens the yearly overview in January.</summary>
    private void CheckNotices(GameSession g)
    {
        var tech = (g.Snap.Technologies ?? Array.Empty<TechnologySnapshot>()).Where(t => t.Available && !t.BackgroundOnly).ToList();
        var goods = g.Data.Goods.Where(g.Known).ToList();
        var acts = g.Snap.Politics?.Acts.Where(a => a.Stage is "Proposed" or "Passed").ToList() ?? new List<ActSnapshot>();
        string ActKey(ActSnapshot a) => a.Id + ":" + a.Stage;

        if (_seenTech is null && _args.ContainsKey("notices"))   // headless check: --notices treats everything to date as news
            _seenTech = new();
        if (_seenTech is null)   // first look at this game: everything so far is old news
        {
            _seenTech = tech.Select(t => t.Id).ToHashSet();
            _seenGoods = goods.Select(x => x.Id).ToHashSet();
            _seenActs = acts.Select(ActKey).ToHashSet();
            _yearBookYear = g.Snap.Year;
            RememberFamily(g);
            return;
        }
        foreach (var t in tech.Where(t => _seenTech.Add(t.Id)))
        {
            string bt = g.Data.BuildingTypes.FirstOrDefault(b => b.Id == t.BuildingType)?.Name ?? t.BuildingType;
            _notices.Enqueue(new Notice("NEW METHOD · " + t.FromYear, t.Name,
                (t.Kind == "rebuild" ? $"A new way to build {Article(bt.ToLowerInvariant())}: it needs a new works or a rebuild. " : $"Existing {bt.ToLowerInvariant()} works can be re-equipped with it. ")
                + (t.PatentUntilYear > g.Snap.Year ? $"Under patent until {t.PatentUntilYear}: users pay a licence. " : "")
                + "See the Compendium's Arts for its costs and output.", "Open the Compendium", () => FollowLink("method:" + t.Id)));
        }
        _seenGoods ??= new(); _seenActs ??= new();
        foreach (var gd in goods.Where(x => _seenGoods!.Add(x.Id)))
            _notices.Enqueue(new Notice("NEW GOOD · " + gd.FromYear, gd.Name, $"{gd.Name} now trades in the markets.",
                "See it in Intelligence", () => OpenInfo("goods", gd.Id)));
        foreach (var a in acts.Where(a => _seenActs!.Add(ActKey(a))))
        {
            bool passed = a.Stage == "Passed";
            _notices.Enqueue(new Notice(passed ? "ACT PASSED" : "BILL BEFORE PARLIAMENT", a.Name,
                passed ? $"The {a.Name} has passed into law ({a.PassedYear})."
                       : $"A Bill for the {a.Name} has been brought in. Chance it passes this session: {ParliamentPanel.Pct(a.ProbabilityNowPermille)}. You can lobby for or against it.",
                "Open Parliament", OpenParliament));
        }

        // The yearly overview replaces the old January pause + jump to the Family tab.
        if (g.Snap.Month == 0 && g.Snap.Tick > 0 && g.Snap.Year > _yearBookYear)
        {
            _yearBookYear = g.Snap.Year;
            _councilYear = g.Snap.Year;
            ShowYearBook(g, g.Snap.Year - 1);
            RememberFamily(g);
            return;
        }
        ShowNextNotice();
    }

    private void RememberFamily(GameSession g)
    {
        var fam = MyFamily(g);
        _familyLastYear = fam?.Members.ToDictionary(m => m.Id, m => (m.Name, m.SpouseId)) ?? new();
    }

    private static FamilySnapshot? MyFamily(GameSession g) => g.Snap.Families?.FirstOrDefault(f => f.Firm == g.Me);

    private int _resumeSpeed;      // the speed a notice paused, restored when the last one is closed with Continue
    private bool _resumeOnClose;

    private void PauseForNotice(GameSession g)
    {
        if (g.Net is null) { if (_speed > 0) _resumeSpeed = _speed; _speed = 0; SetSpeed(0); }
    }

    /// <summary>Continue (Cem): when the last notice closes, the clock runs again at the speed it had.</summary>
    private void ResumeAfterNotices()
    {
        if (!_resumeOnClose || _game is null || _game.Net != null) return;
        _resumeOnClose = false;
        int s = _resumeSpeed > 0 ? _resumeSpeed : 1;
        _resumeSpeed = 0;
        SetSpeed(s);
    }

    // A link consumes only the current notice. A book may be replaced by another
    // in the same frame. Wait for that navigation to settle before presenting more.
    private void ResumeUnreadNotices()
    {
        if (_notices.Count > 0) Callable.From(ShowNextNotice).CallDeferred();
    }

    private CompendiumBook? _noticeBook;

    private void ShowNextNotice()
    {
        if (_noticeCard != null && IsInstanceValid(_noticeCard)) return;
        if (_notices.Count == 0 || _game is null) { ResumeAfterNotices(); return; }
        if (_overlay != null || _inMenu || _game.GameOver) return;
        if (GetChildren().OfType<CompendiumBook>().FirstOrDefault() is { } book)
        {
            if (_noticeBook != book)
            {
                _noticeBook = book;
                book.TreeExited += () => { _noticeBook = null; ResumeUnreadNotices(); };
            }
            return;
        }
        var n = _notices.Dequeue();
        _resumeOnClose = false;
        PauseForNotice(_game);
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Ink, 2, 2, 22, 18));
        p.SetAnchorsPreset(LayoutPreset.CenterTop);
        p.OffsetTop = TopBarHeight + 40;
        p.OffsetLeft = -300 - (CardWidth + 2 * CardMargin) / 2; p.OffsetRight = 300 - (CardWidth + 2 * CardMargin) / 2;   // centred over the map, clear of the card
        p.GrowHorizontal = GrowDirection.Both;
        var col = Ui.Column(10);
        col.AddChild(Ui.Label(n.Kicker + (_notices.Count > 0 ? $"   ·   {_notices.Count} more" : ""), 12, UiTheme.InkSoft));
        col.AddChild(Ui.Label(n.Title, 26, UiTheme.Ink, true));
        col.AddChild(Rich.Label(Rich.Auto(n.Text), 15, UiTheme.InkSoft));
        var row = new HFlowContainer();
        void Close() { p.QueueFree(); _noticeCard = null; Callable.From(ShowNextNotice).CallDeferred(); }
        if (n.Action != null && n.Open != null) row.AddChild(Ui.Button(n.Action + " ›", () => { Close(); n.Open(); }));
        row.AddChild(Ui.Button("Continue", () => { _resumeOnClose = true; Close(); }, "Enter"));
        if (_notices.Count > 0) row.AddChild(Ui.Button("Dismiss all", () => { _notices.Clear(); _resumeOnClose = true; Close(); }));
        col.AddChild(row);
        p.AddChild(col);
        AddChild(p);
        _noticeCard = p;
    }

    /// <summary>The yearly overview: last year's accounts, works built, the family and the nation.</summary>
    private void ShowYearBook(GameSession g, int year)
    {
        PauseForNotice(g);
        if (_noticeCard != null && IsInstanceValid(_noticeCard)) _noticeCard.QueueFree();
        // Each January snapshot closes the preceding December.
        var months = g.MyMonths.Where(m => (m.Year == year && m.Month > 0) || (m.Year == year + 1 && m.Month == 0))
            .Select(m => m.Accounts).ToList();
        long profit = months.Sum(m => m.LastMonthProfit), sales = months.Sum(m => m.Sales), wages = months.Sum(m => m.Wages);
        long worthNow = g.Player.NetWorth;
        long worthThen = g.MyMonths.Where(m => m.Year == year).Select(m => m.Accounts.NetWorth).FirstOrDefault(worthNow);
        long t0 = (long)(year - g.Data.Economy.StartYear) * GameClock.DaysPerYear, t1 = t0 + GameClock.DaysPerYear;

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.35f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Ink, 2, 2, 30, 24));
        p.SetAnchorsPreset(LayoutPreset.Center);
        p.OffsetLeft = -460; p.OffsetRight = 460;
        p.OffsetTop = -320; p.OffsetBottom = 320;
        dim.AddChild(p);
        var col = Ui.Column(8);
        col.AddChild(Ui.Label("THE YEAR IN REVIEW", 12, UiTheme.InkSoft));
        col.AddChild(EraTitle($"{g.HouseTitle}, {year}", 32));

        // Long family lists and late-game accounts scroll independently of the title and actions.
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever
        };
        var body = Ui.Column(8);
        scroll.AddChild(body);
        col.AddChild(scroll);

        VBoxContainer Section(string title)
        {
            var box = new PanelContainer();
            box.AddThemeStyleboxOverride("panel", Folio.RowBox(false));
            var content = Ui.Column(4);
            var line = Ui.Rule();
            line.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            content.AddChild(Ui.Row(Ui.Heading(title), line));
            box.AddChild(content);
            body.AddChild(box);
            return content;
        }

        static void Fact(VBoxContainer section, string caption, string value, Color? ink = null)
        {
            var label = Ui.Caps(caption);
            label.CustomMinimumSize = new Vector2(202, 0);
            label.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            section.AddChild(Ui.Row(label, Ui.Label(value, 15, ink, true)));
        }

        var accounts = Section("Accounts");
        var figures = Ui.Row();
        void Amount(string caption, long value, bool signed = false)
        {
            var cell = Ui.Column(1);
            cell.AddChild(Ui.Caps(caption));
            string amount = (signed && value > 0 ? "+" : "") + Ui.Money(value);
            cell.AddChild(Ui.Label(amount, 19, signed ? Ui.ProfitColor(value) : UiTheme.Ink, true));
            figures.AddChild(cell);
        }
        Amount("Profit", profit, true);
        Amount("Sales", sales);
        Amount("Wages", wages);
        Amount("Net worth", worthNow);
        Amount("Worth change", worthNow - worthThen, true);
        accounts.AddChild(figures);

        var mine = g.Snap.Buildings.Where(b => b.Firm == g.Me).ToList();
        static long Earnings(BuildingSnapshot b) => b.RecentProfits?.Sum() ?? b.ProfitLastMonth;
        if (mine.Count == 0) Fact(accounts, "Works", "None");
        else
        {
            var best = mine.MaxBy(Earnings)!;
            var worst = mine.MinBy(Earnings)!;
            Fact(accounts, "Best works", Pretty(g, best));
            if (worst != best && Earnings(worst) < 0)
                Fact(accounts, "Losing money", Pretty(g, worst), UiTheme.Bad);
        }

        var works = Section("Built");
        var built = g.Snap.Buildings.Where(b => b.BuiltTick > 0 && b.BuiltTick >= t0 && b.BuiltTick < t1).ToList();
        var myBuilt = built.Where(b => b.Firm == g.Me).ToList();
        var rivals = built.Where(b => b.Firm != g.Me).ToList();
        var top = rivals.GroupBy(b => b.City).OrderByDescending(x => x.Count()).FirstOrDefault();
        Fact(works, "Your house", myBuilt.Count == 0 ? "None" : string.Join("\n", myBuilt.Select(b => Pretty(g, b))));
        Fact(works, "Rival houses", top == null ? "None" : $"{rivals.Count} works  ·  {top.Count()} in {g.City(top.Key).Name}");

        if (MyFamily(g) is { } fam)
        {
            var family = Section("Family");
            var head = fam.HeadId is long h ? fam.Members.FirstOrDefault(m => m.Id == h) : null;
            if (head != null) Fact(family, "Head of house", $"{head.Name}, {head.Age}");
            string trend = fam.StatusTrendMilli > 0 ? "  ·  Rising" : fam.StatusTrendMilli < 0 ? "  ·  Slipping" : "";
            Fact(family, "Standing", $"{fam.Rank}{trend}");
            if (fam.Seats > 0) Fact(family, "Parliamentary seats", fam.Seats.ToString());
            var born = fam.Members.Where(m => !_familyLastYear.ContainsKey(m.Id) && m.Age <= 1).Select(m => m.Name).ToList();
            var gone = _familyLastYear.Where(kv => fam.Members.All(m => m.Id != kv.Key)).Select(kv => kv.Value.Name).ToList();
            var wed = fam.Members.Where(m => m.SpouseId != null && _familyLastYear.TryGetValue(m.Id, out var was) && was.Spouse == null)
                .Select(m => $"{m.Name} and {m.SpouseName}").ToList();
            if (born.Count > 0) Fact(family, "Births", string.Join(", ", born));
            if (wed.Count > 0) Fact(family, "Marriages", string.Join("\n", wed));
            if (gone.Count > 0) Fact(family, "Left the family", string.Join(", ", gone));
            if (born.Count + wed.Count + gone.Count == 0) Fact(family, "Family events", "None");
            var unwed = fam.Members.Count(m => m.Eligible && m.SpouseId == null);
            if (unwed > 0) Fact(family, "Family council", $"{unwed} eligible to marry this year");
        }

        var passed = g.Snap.Politics?.Acts.Where(a => a.Stage == "Passed" && a.PassedYear == year).Select(a => a.Name).ToList() ?? new();
        var newTech = (g.Snap.Technologies ?? Array.Empty<TechnologySnapshot>()).Where(t => t.Available && !t.BackgroundOnly && t.FromYear == year && year > g.Data.Economy.StartYear).Select(t => t.Name).ToList();
        if (passed.Count + newTech.Count > 0)
        {
            var nation = Section("The nation");
            if (passed.Count > 0) Fact(nation, "Acts passed", string.Join("\n", passed));
            if (newTech.Count > 0) Fact(nation, "New methods", string.Join("\n", newTech));
        }

        var row = Ui.Row();
        void Close() { dim.QueueFree(); _noticeCard = null; Callable.From(ShowNextNotice).CallDeferred(); }
        if (g.Snap.Families != null) row.AddChild(Ui.Button("Family council ›", () => { Close(); SelectPage(5); }, "Marriages, schooling, heirs"));
        row.AddChild(Ui.Button("Ledger ›", () => { Close(); ShowLedger("accounts", null); }));
        row.AddChild(Ui.Button("Continue", () => { _resumeOnClose = true; Close(); }, "Enter"));
        col.AddChild(row);
        p.AddChild(col);
        AddChild(dim);
        _noticeCard = p;   // notices wait behind the overview
    }

    private static string Article(string noun) => ("aeiou".Contains(noun.Length > 0 ? noun[0] : 'x') ? "an " : "a ") + noun;

    private static string Pretty(GameSession g, BuildingSnapshot b) =>
        $"{g.Data.BuildingTypes.FirstOrDefault(t => t.Id == b.Type)?.Name ?? b.Type}, {g.City(b.City).Name}";
}
