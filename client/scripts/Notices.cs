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
                + "See the Compendium's Arts for its costs and output.", "Open the Compendium", () => Compendium.Open(this)));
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
                "Open Parliament", () => { _tabs.CurrentTab = 4; }));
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

    private void ShowNextNotice()
    {
        if (_noticeCard != null && IsInstanceValid(_noticeCard)) return;
        if (_notices.Count == 0 || _game is null) { ResumeAfterNotices(); return; }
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
        col.AddChild(Ui.Label(n.Text, 15, UiTheme.InkSoft, true));
        var row = Ui.Row();
        void Close() { p.QueueFree(); _noticeCard = null; Callable.From(ShowNextNotice).CallDeferred(); }
        if (n.Action != null && n.Open != null) row.AddChild(Ui.Button(n.Action + " ›", () => { _notices.Clear(); Close(); n.Open(); }));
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
        var months = g.MyMonths.Where(m => m.Year == year).Select(m => m.Accounts).ToList();
        long profit = months.Sum(m => m.LastMonthProfit), sales = months.Sum(m => m.Sales), wages = months.Sum(m => m.Wages);
        long worthNow = g.Player.NetWorth;
        long worthThen = g.MyMonths.Where(m => m.Year == year).Select(m => m.Accounts.NetWorth).FirstOrDefault(worthNow);
        long t0 = (long)(year - g.Data.Economy.StartYear) * GameClock.DaysPerYear, t1 = t0 + GameClock.DaysPerYear;

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.35f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Ink, 2, 2, 30, 24));
        p.SetAnchorsPreset(LayoutPreset.Center);
        p.OffsetLeft = -460; p.OffsetRight = 460; p.OffsetTop = 0; p.OffsetBottom = 0;   // grows from the centre to fit
        p.GrowHorizontal = GrowDirection.Both; p.GrowVertical = GrowDirection.Both;
        dim.AddChild(p);
        var col = Ui.Column(12);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.AddChild(Ui.Label("THE YEAR IN REVIEW", 12, UiTheme.InkSoft));
        col.AddChild(EraTitle($"{g.HouseTitle}, {year}", 32));

        // Accounts
        col.AddChild(Ui.Heading("Accounts"));
        col.AddChild(Figs(("PROFIT", (profit >= 0 ? "+" : "") + Ui.Money(profit), Ui.ProfitColor(profit)), ("SALES", Ui.Money(sales), UiTheme.Ink),
            ("WAGES", Ui.Money(wages), UiTheme.Ink), ("NET WORTH", Ui.Money(worthNow), UiTheme.Ink)));
        long dw = worthNow - worthThen;
        var mine = g.Snap.Buildings.Where(b => b.Firm == g.Me).ToList();
        var best = mine.OrderByDescending(b => b.RecentProfits?.Sum() ?? b.ProfitLastMonth).FirstOrDefault();
        var worst = mine.OrderBy(b => b.RecentProfits?.Sum() ?? b.ProfitLastMonth).FirstOrDefault();
        string works = mine.Count == 0 ? "You own no works yet." :
            $"Best works: {Pretty(g, best!)}." + (mine.Count > 1 && worst != best && (worst!.RecentProfits?.Sum() ?? worst.ProfitLastMonth) < 0 ? $" Losing money: {Pretty(g, worst)}." : "");
        col.AddChild(Ui.Label($"Your house is worth {(dw >= 0 ? "+" : "−")}{Ui.Money(Math.Abs(dw))} more than a year ago. {works}", 15, UiTheme.InkSoft, true));

        // Built
        var built = g.Snap.Buildings.Where(b => b.BuiltTick > 0 && b.BuiltTick >= t0 && b.BuiltTick < t1).ToList();   // tick 0 = the starting holdings
        var myBuilt = built.Where(b => b.Firm == g.Me).ToList();
        col.AddChild(Ui.Heading("Built"));
        col.AddChild(Ui.Label((myBuilt.Count == 0 ? "You built nothing." : "You built " + string.Join(", ", myBuilt.Select(b => Pretty(g, b))) + ".")
            + (built.Count > myBuilt.Count ? $" Rival houses built {built.Count - myBuilt.Count} works"
                + (built.Where(b => b.Firm != g.Me).GroupBy(b => b.City).OrderByDescending(x => x.Count()).FirstOrDefault() is { } top ? $", most in {g.City(top.Key).Name}." : ".") : " Rivals built nothing."),
            15, UiTheme.InkSoft, true));

        // Family
        if (MyFamily(g) is { } fam)
        {
            col.AddChild(Ui.Heading("Family"));
            var lines = new List<string>();
            var born = fam.Members.Where(m => !_familyLastYear.ContainsKey(m.Id) && m.Age <= 1).Select(m => m.Name).ToList();
            var gone = _familyLastYear.Where(kv => fam.Members.All(m => m.Id != kv.Key)).Select(kv => kv.Value.Name).ToList();
            var wed = fam.Members.Where(m => m.SpouseId != null && _familyLastYear.TryGetValue(m.Id, out var was) && was.Spouse == null)
                .Select(m => $"{m.Name} married {m.SpouseName}").ToList();
            if (born.Count > 0) lines.Add("Born: " + string.Join(", ", born) + ".");
            if (wed.Count > 0) lines.Add(string.Join("; ", wed) + ".");
            if (gone.Count > 0) lines.Add("No longer with the family: " + string.Join(", ", gone) + ".");
            if (lines.Count == 0) lines.Add("A quiet year for the family.");
            var head = fam.HeadId is long h ? fam.Members.FirstOrDefault(m => m.Id == h) : null;
            lines.Add($"{(head != null ? $"Head of the house: {head.Name}, {head.Age}. " : "")}Standing: {fam.Rank}" + (fam.StatusTrendMilli != 0 ? (fam.StatusTrendMilli > 0 ? ", rising." : ", slipping.") : ".")
                + (fam.Seats > 0 ? $" Seats in Parliament: {fam.Seats}." : ""));
            var unwed = fam.Members.Count(m => m.Eligible && m.SpouseId == null);
            if (unwed > 0) lines.Add($"{unwed} of the family can marry this year: the council meets now.");
            col.AddChild(Ui.Label(string.Join(" ", lines), 15, UiTheme.InkSoft, true));
        }

        // The nation
        var passed = g.Snap.Politics?.Acts.Where(a => a.Stage == "Passed" && a.PassedYear == year).Select(a => a.Name).ToList() ?? new();
        var newTech = (g.Snap.Technologies ?? Array.Empty<TechnologySnapshot>()).Where(t => t.Available && !t.BackgroundOnly && t.FromYear == year && year > g.Data.Economy.StartYear).Select(t => t.Name).ToList();
        if (passed.Count + newTech.Count > 0)
        {
            col.AddChild(Ui.Heading("The nation"));
            col.AddChild(Ui.Label((passed.Count > 0 ? "Acts passed: " + string.Join(", ", passed) + ". " : "")
                + (newTech.Count > 0 ? "New methods: " + string.Join(", ", newTech) + "." : ""), 15, UiTheme.InkSoft, true));
        }

        var row = Ui.Row();
        void Close() { dim.QueueFree(); _noticeCard = null; Callable.From(ShowNextNotice).CallDeferred(); }
        if (g.Snap.Families != null) row.AddChild(Ui.Button("Family council ›", () => { Close(); _tabs.CurrentTab = 5; }, "Marriages, schooling, heirs"));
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
