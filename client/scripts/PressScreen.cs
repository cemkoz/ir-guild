using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Press;

namespace IRGuild.Client;

public partial class Main
{
    private void OpenPress(string? paper = null, long? issueNumber = null)
    {
        if (_game == null) return;
        CloseOverlay();
        _inMenu = false;
        _args.TryGetValue("press", out var page);
        var screen = new PressScreen(_game, CloseOverlay, paper, page, issueNumber);
        screen.SetAnchorsPreset(LayoutPreset.FullRect);
        screen.OffsetTop = TopBarHeight;
        _overlay = screen;
        AddChild(screen);
        _debate?.Sync(_game);
    }
}

/// <summary>The weekly press. Drafts are private to this screen. All printed copy and prices come from the game.</summary>
public partial class PressScreen : Control
{
    private readonly GameSession _g;
    private readonly Action _close;
    private string? _paper;
    private long? _issueTick; // null follows the latest edition
    private string _page, _kind;
    private string _message = "";
    private static readonly Color Navy = new("193950"), Cream = new("f8eed7");
    private readonly VBoxContainer _content = Ui.Column(10);
    private readonly HBoxContainer _bar = Ui.Row();
    private readonly VBoxContainer _desk = Ui.Column(13);
    private Control _toolbar = null!;
    private ScrollContainer _deskScroll = null!;
    private ScrollContainer _scroll = null!;
    private long _issueStamp = -1;
    private int _queued;
    private bool _sending;
    private long Available => _g.Player.Cash + _g.Player.CreditLimit;
    private PressSnapshot Press => _g.Snap.Press!;
    private PaperSnapshot Paper => Press.Papers.First(p => p.Id == _paper);
    private IEnumerable<PendingPieceSnapshot> Queue => Press.Pending.Where(x => x.Firm == _g.Me);
    private string FirmName(string id) => _g.Snap.Firms.FirstOrDefault(f => f.Id == id)?.Name ?? id;
    private string ActName(string id) => _g.Snap.Politics?.Acts.FirstOrDefault(a => a.Id == id)?.Name ?? id;
    private string Date(long tick) => $"{GameClock.DayOfMonth(tick) + 1} {Ui.MonthName(GameClock.MonthOfYear(tick))} {_g.Snap.Year + tick / GameClock.DaysPerYear - _g.Tick / GameClock.DaysPerYear}";
    private string NextIssue => Date(_g.Tick + (GameClock.DaysPerWeek - GameClock.DayOfWeek(_g.Tick)) % GameClock.DaysPerWeek);
    private static string Line(long lean) => lean < 0 ? "Whig" : lean > 0 ? "Tory" : "Independent";
    private static string Sum(long f)
    {
        if (f == 0) return "Free";
        string part = ((f % 4) switch { 1 => "¼", 2 => "½", 3 => "¾", _ => "" });
        if (f < 48) return $"{f / 4}{part}d";
        var value = Money.FormatLsd(f - f % 4);
        return value.EndsWith('d') ? value[..^1] + part + "d" : value + (part.Length == 0 ? "" : " " + part + "d");
    }

    public PressScreen(GameSession game, Action close, string? paper, string? page, long? issueNumber)
    {
        _g = game;
        _close = close;
        _paper = paper;
        if (issueNumber != null)
            _issueTick = game.Snap.Press?.Papers.FirstOrDefault(p => p.Id == paper)?.Issues.FirstOrDefault(i => i.Number == issueNumber)?.Tick;
        // --press news opens the most recent historical edition for a reproducible capture.
        if (page == "news" && issueNumber == null)
        {
            var recent = game.Snap.Press?.Papers
                .SelectMany(p => p.Issues.Where(i => i.Items.Any(IsHeadline)).Select(i => (Paper: p.Id, Issue: i)))
                .OrderByDescending(x => x.Issue.Tick).FirstOrDefault();
            if (recent is { Issue: not null } news) { _paper = news.Paper; _issueTick = news.Issue.Tick; }
        }
        _page = page switch { "owner" or "pending" => page, "advert" or "attack" or "write" or "notice" => "write", _ => "front" };
        _kind = page is "advert" or "attack" or "notice" ? page : "campaign";
    }

    public override void _Ready()
    {
        var frame = new PanelContainer();
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
        frame.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color("142834"), UiTheme.Ink, 1, 0, 26, 20));
        AddChild(frame);
        var col = Ui.Column(0);
        var row = Ui.Row(col, Ui.Spacer(10));
        frame.AddChild(row);
        _toolbar = Box(_bar, Navy, 14, 10);
        col.AddChild(_toolbar);
        _scroll = Ui.Scroll(Box(_content, new Color("faf3e3"), 24, 18));
        _deskScroll = Ui.Scroll(Box(_desk, new Color("efe4cc"), 18, 16));
        _deskScroll.HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever;
        _deskScroll.CustomMinimumSize = new(325, 0);
        _deskScroll.SizeFlagsHorizontal = SizeFlags.Fill;
        row.AddChild(_deskScroll);
        _scroll.GetChild<Control>(0).SizeFlagsVertical = SizeFlags.ExpandFill;
        _deskScroll.GetChild<Control>(0).SizeFlagsVertical = SizeFlags.ExpandFill;
        _scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever;
        _scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Reserve;
        col.AddChild(_scroll);
        _g.Changed += Sync;
        ShowPage(_page);
    }

    public override void _ExitTree() => _g.Changed -= Sync;

    private void Sync()
    {
        if (_sending || IsQueuedForDeletion() || _g.Snap.Press is not { } press) return;
        long stamp = press.Papers.Select(p => p.Issues.LastOrDefault()?.Tick ?? -1).DefaultIfEmpty(-1).Max();
        if (stamp == _issueStamp && !_g.NewWeek && _queued == Queue.Count()) return;
        int y = _scroll.ScrollVertical;
        var focus = GetViewport().GuiGetFocusOwner();
        int caret = focus is LineEdit line ? line.CaretColumn : -1;
        int row = focus is TextEdit text ? text.GetCaretLine() : -1;
        int column = focus is TextEdit edit ? edit.GetCaretColumn() : -1;
        bool inside = focus != null && IsAncestorOf(focus);
        ShowPage(_page, true);
        if (inside && _page == "write")
        {
            if (caret >= 0 && _headline != null) { _headline.GrabFocus(); _headline.CaretColumn = caret; }
            if (row >= 0 && _body != null) { _body.GrabFocus(); _body.SetCaretLine(row); _body.SetCaretColumn(column); }
        }
        _scroll.SetDeferred("scroll_vertical", y);
    }

    private void ShowPage(string page, bool preserve = false)
    {
        _page = page;
        Ui.Clear(_bar);
        Ui.Clear(_content);
        Ui.Clear(_desk);
        _toolbar.Visible = page != "front" || _g.Snap.Press is not { Papers.Count: > 0 };
        _deskScroll.Visible = !_toolbar.Visible;
        if (!preserve) _deskScroll.ScrollVertical = 0;
        if (!preserve) { _scroll.ScrollVertical = 0; _message = ""; }
        if (_g.Snap.Press is not { Papers.Count: > 0 })
        {
            _bar.AddChild(Ui.Button("‹ Back", _close));
            _content.AddChild(Title("No newspapers in this scenario"));
            return;
        }
        if (!Press.Papers.Any(x => x.Id == _paper))
            _paper = (Press.Papers.FirstOrDefault(x => x.Active) ?? Press.Papers.MinBy(x => x.Founded)!).Id;
        var p = Paper;
        _queued = Queue.Count();
        _issueStamp = Press.Papers.Max(x => x.Issues.LastOrDefault()?.Tick ?? -1);
        var papers = Press.Papers.ToList();
        var nav = page == "front" ? (Container)_desk : _bar;
        if (page == "front") nav.AddChild(Ui.Row(Caption("Newspapers"), Ui.Button("‹ Back", _close, "Close (Esc)")));
        nav.AddChild(Select(papers.Select(x => x.Name + (!x.Active ? $" · {x.Founded}" : "")), papers.IndexOf(p), i =>
        {
            _paper = papers[i].Id;
            _issueTick = null;
            ShowPage(_page);
        }));
        if (page == "front")
        {
            if (_message != "") _desk.AddChild(Note(_message));
            Front(p);
            return;
        }
        foreach (var (key, title) in new[] { ("front","Front page"), ("write","Write a piece"), ("owner","Proprietor"), ("pending",$"Pending ({_queued})") })
            _bar.AddChild(Tab(title, () => ShowPage(key), page == key, true));
        var cash = Ui.Label("Cash  " + Ui.Money(_g.Player.Cash), 14, Cream);
        cash.TooltipText = $"With credit  {Ui.Money(Available)}";
        _bar.AddChild(cash);
        _bar.AddChild(Ui.Button("‹ Back", _close, "Close (Esc)"));
        if (_message != "") _content.AddChild(Note(_message));
        switch (page)
        {
            case "write": Write(p); break;
            case "owner": Proprietor(p); break;
            case "pending": Pending(); break;
        }
    }

    private void Send(PressCommand command, string page, string result)
    {
        int before = Queue.Count();
        _sending = true;
        try { _g.Do(command); }
        finally { _sending = false; }
        if (_g.Net != null) _message = "Sent to the host. Check Dispatches for refusals.";
        else
        {
            bool applied = command switch
            {
                BuyNewspaperCommand buy => Press.Papers.Any(p => p.Id == buy.Paper && p.Owner == _g.Me),
                SellNewspaperCommand sell => Press.Papers.Any(p => p.Id == sell.Paper && p.Owner == null),
                SetEditorialLineCommand edit => Paper.Owner == _g.Me && Paper.LeanPermille == edit.LeanPermille &&
                    Paper.Causes.Select(c => c.Act + ":" + c.Side).SequenceEqual(edit.Causes ?? Array.Empty<string>()),
                _ => Queue.Count() > before
            };
            if (!applied) page = _page; // keep the draft open on refusal
            _message = applied ? result : _g.Snap.Events.LastOrDefault(e => e.Tick == _g.Tick && e.Firm == _g.Me &&
                e.Message.StartsWith("Cannot do that", StringComparison.Ordinal))?.Message ?? "Order refused. Check Dispatches.";
        }
        ShowPage(page, true);
        _scroll.ScrollVertical = 0;
    }

    private static Button Tab(string name, Action click, bool selected, bool inverse = false)
    {
        var b = Ui.Button(name, click);
        if (selected == inverse) return b;
        b.AddThemeStyleboxOverride("normal", UiTheme.Box(Navy, Navy, 1, 1, 10, 5));
        b.AddThemeColorOverride("font_color", Cream);
        return b;
    }

    private static OptionButton Select(IEnumerable<string> names, int value, Action<int> pick)
    {
        var box = new OptionButton { FitToLongestItem = false, ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        box.GetPopup().AddThemeFontSizeOverride("font_size", Ui.Scale(14));
        foreach (var name in names) box.AddItem(name);
        if (box.ItemCount == 0) { box.AddItem("None available"); box.Disabled = true; }
        box.Select(Math.Clamp(value, 0, box.ItemCount - 1));
        box.TooltipText = box.Text;
        box.ItemSelected += i => { box.TooltipText = box.Text; pick((int)i); };
        return box;
    }

    private static PanelContainer Box(Control c, Color bg, int x = 16, int y = 12)
    {
        var panel = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        panel.AddThemeStyleboxOverride("panel", UiTheme.Box(bg, UiTheme.Rule, 1, 0, x, y));
        panel.AddChild(c);
        return panel;
    }

    private static Label Title(string s, int size = 25)
    {
        var label = Ui.Label(s, size, UiTheme.Ink, true);
        Ui.UseDisplayFont(label);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        return label;
    }

    private static Label Note(string s) => Ui.Label(s, 13, UiTheme.InkSoft, true);
    private static Label Caption(string s)
    {
        var label = Ui.Caps(s);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return label;
    }

    private static bool IsHeadline(PressItemSnapshot item) =>
        !item.Paid && item.Kind.StartsWith("history_", StringComparison.Ordinal);

    private static string EditionLabel(IssueSnapshot issue, string when)
    {
        string? title = issue.Items.FirstOrDefault(IsHeadline)?.Headline;
        string suffix = string.IsNullOrWhiteSpace(title) ? "" : "   ·   " + (title.Length > 58 ? title[..55] + "…" : title);
        return $"No. {issue.Number}  ·  {when}{suffix}";
    }

    private void Front(PaperSnapshot p)
    {
        var city = _g.City(p.City).Name;
        _content.AddChild(Ui.Rule());
        _content.AddChild(Title(p.Name, 52));
        _content.AddChild(Ui.Rule());
        var issues = p.Issues.Reverse().ToList();
        if (issues.Count == 0)
        {
            _content.AddChild(Title(p.Active ? $"First issue due {NextIssue}" : $"First published in {city} in {p.Founded}"));
            _content.AddChild(Ui.Spacer(0, 16));
            _content.AddChild(Caption("The press"));
            foreach (var paper in Press.Papers.OrderBy(x => x.Founded))
                _content.AddChild(Ui.Button($"{paper.Name}   ·   {_g.City(paper.City).Name}   ·   {(paper.Active ? "Read the latest issue" : "From " + paper.Founded)}",
                    () => { _paper = paper.Id; _issueTick = null; ShowPage("front"); }, disabled: paper.Id == p.Id));
            _content.AddChild(Title("Family notices, announcements of trade and letters to the editor", 20));
        }
        else
        {
            int index = Math.Max(0, issues.FindIndex(i => i.Tick == _issueTick));
            if (_issueTick.HasValue && issues[index].Tick != _issueTick) _issueTick = null;
            var issue = issues[index];
            void Flip(int i) { _issueTick = i == 0 ? null : issues[i].Tick; ShowPage("front"); }
            var archive = Select(issues.Select((x,i) => EditionLabel(x, i == 0 ? "Latest" : Date(x.Tick))), index, Flip);
            _desk.AddChild(Ui.Row(Ui.Button("‹", () => Flip(index + 1), "Older issue", index + 1 == issues.Count),
                archive, Ui.Button("›", () => Flip(index - 1), "Newer issue", index == 0)));
            _content.AddChild(Ui.Row(Ui.Caps("No. " + issue.Number),
                Caption(city + "  ·  " + Date(issue.Tick)), Ui.Caps("Price " + Sum(p.PriceFarthings))));
            _content.AddChild(Ui.Rule());

            var leadColumn = Ui.Column(12);
            leadColumn.SizeFlagsStretchRatio = 1.6f;
            var reports = Ui.Column(10);
            _content.AddChild(Ui.Row(leadColumn, new VSeparator(), reports));
            bool empty = issue.Items.Count == 0;
            string lead = issue.Items.FirstOrDefault(IsHeadline)?.Section
                ?? issue.Items.FirstOrDefault(x => x.Section == "Business")?.Section
                ?? issue.Items.FirstOrDefault(x => x.Section != "Advertisements")?.Section
                ?? issue.Items.FirstOrDefault()?.Section ?? "";
            var middle = leadColumn;
            bool rail = _g.Snap.Year + issue.Tick / GameClock.DaysPerYear - _g.Tick / GameClock.DaysPerYear >= 1830;
            var plate = GD.Load<Texture2D>(rail ? "res://assets/era/vignettes/vignette_railway_mania.svg" : "res://assets/menu/prospectus_prices.svg");
            if (plate != null)
            {
                middle.AddChild(new TextureRect { Texture = plate, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    CustomMinimumSize = new(0, empty ? 240 : 185), StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
            }
            if (empty)
            {
                middle.AddChild(Title("From the printing office", 24));
                middle.AddChild(Caption("No reports in this issue"));
                middle.AddChild(Ui.Rule());
                middle.AddChild(Note("Next issue  ·  " + NextIssue));
            }
            foreach (var section in issue.Items.Select(i => i.Section).Distinct())
            {
                var items = issue.Items.Where(i => i.Section == section).OrderByDescending(IsHeadline).ToArray();
                if (items.Length == 0) continue;
                var col = section == lead || section == "Correspondence" ? leadColumn : reports;
                if (col.GetChildCount() > 0) col.AddChild(Ui.Rule());
                col.AddChild(Caption(section));
                foreach (var item in items)
                {
                    if (item != items[0]) col.AddChild(Ui.Rule());
                    if (IsHeadline(item))
                        col.AddChild(Caption(item.Kind["history_".Length..].Replace('_', ' ')));
                    if (item.Paid) col.AddChild(Caption(section == "Advertisements" ? "Advertisement" : "Communicated"));
                    col.AddChild(Title(item.Headline, col == leadColumn ? 31 : 21));
                    col.AddChild(Ui.Label(item.Body, col == leadColumn ? 18 : 16, UiTheme.Ink, true));
                }
            }
            // Market snapshots are current. Never attribute today's quotations to an archived date.
            if (_issueTick == null)
            {
                var markets = _g.CitySnap(p.City).Markets.Where(m => m.Status == GoodStatus.Active).ToList();
                if (markets.Count > 0)
                {
                    if (reports.GetChildCount() > 0) reports.AddChild(Ui.Rule());
                    reports.AddChild(Title("Today’s prices", 22));
                    reports.AddChild(Caption(city + "  ·  " + Date(_g.Tick)));
                    foreach (var market in markets.OrderBy(m => _g.Good(m.Good).Name))
                    {
                        var good = _g.Good(market.Good);
                        reports.AddChild(Ui.Row(Ui.Label(good.Name, 13, UiTheme.Ink, true),
                            Ui.Label(Ui.UnitPrice(market.PriceFarthings, good), 13, Navy)));
                    }
                }
            }
            if (reports.GetChildCount() == 0)
            {
                reports.AddChild(Title("From the archive", 22));
                reports.AddChild(Caption($"No. {issue.Number}  ·  {Date(issue.Tick)}"));
                reports.AddChild(Ui.Button("Return to the latest number", () => Flip(0)));
            }
            var mentions = issue.Items.Where(i => i.Target == _g.Me || i.Author == _g.Me).Select(i => i.Section).Distinct().ToArray();
            if (mentions.Length > 0)
            {
                var strip = Ui.Row(Ui.Label("Your house appears in " + string.Join(", ", mentions) + ".", 14, Cream, true));
                if (Notices(p).Any()) strip.AddChild(Ui.Button("Place a notice", () => { _kind = "notice"; ShowPage("write"); }));
                _desk.AddChild(Box(strip, Navy, 12, 7));
            }
        }
        _content.AddChild(Ui.Rule());
        _desk.AddChild(Ui.Row(Caption("Circulation"), Caption("Editorial line")));
        _desk.AddChild(Ui.Row(Title($"{p.Circulation:N0}", 22), Title(Line(p.LeanPermille), 22)));
        _desk.AddChild(Ui.Rule());
        _desk.AddChild(Tab("Write a piece   ›", () => { _kind = "campaign"; ShowPage("write"); }, true));
        _desk.AddChild(Ui.Button("Advertise   ›", () => { _kind = "advert"; ShowPage("write"); }));
        if (_queued > 0) _desk.AddChild(Ui.Button($"Pending ({_queued})   ›", () => ShowPage("pending")));
        _desk.AddChild(Ui.Rule());
        _desk.AddChild(Ui.Caps("Proprietor"));
        _desk.AddChild(Ui.Label(p.Owner == null ? "Independent" : FirmName(p.Owner), 17, Navy, true));
        _desk.AddChild(Ui.Button($"Ownership   ·   {Ui.Money(p.Value)}   ›", () => ShowPage("owner")));
        _desk.AddChild(new TextureRect { Texture = GD.Load<Texture2D>("res://assets/menu/title_vignette.svg"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, CustomMinimumSize = new(0, 120),
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
        _content.AddChild(Ui.Row(Ui.Caps("Duties today"), Caption("Stamp  " + Sum(Press.StampFarthings)), Caption("Paper  " + Sum(Press.PaperDutyFarthings)),
            Caption("Per advert  " + Sum(Press.AdvertDutyFarthings))));
    }

    private sealed class Draft
    {
        public string? Id;
        public string? Detail;
        public int Intensity = 1;
        public string Headline = "", Body = "";
    }
    private readonly Dictionary<string, Draft> _drafts = new();
    private LineEdit? _headline;
    private TextEdit? _body;
    private IEnumerable<OpenNoticeSnapshot> Notices(PaperSnapshot p) =>
        Press.OpenNotices.Where(n => n.Firm == _g.Me && !n.UsedIn.Contains(p.Id) && n.Deadline >= _g.Tick);
    private IEnumerable<CampaignQuoteSnapshot> Campaigns(PaperSnapshot p) => Press.Campaigns.Where(a => a.Paper == p.Id);

    private string PrintedName(string id)
    {
        var f = _g.Snap.Firms.FirstOrDefault(x => x.Id == id);
        return f is { IsAi: false } && _g.Snap.Families?.FirstOrDefault(x => x.Firm == id) is { } family
            ? "Messrs. " + family.Surname : f?.Name ?? "";
    }

    private static string Clean(string text) => new string(text.Replace('\n', ' ').Where(c => !char.IsControl(c)).ToArray()).Trim();

    private void Write(PaperSnapshot p)
    {
        _headline = null;
        _body = null;
        if (!_drafts.TryGetValue(_kind, out var d)) _drafts[_kind] = d = new Draft();
        var rules = _g.Data.Press!;
        bool ad = _kind == "advert", notice = _kind == "notice", attack = _kind == "attack";
        _content.AddChild(Ui.Row(Ui.Heading("Write a piece"), Caption(p.Active ? $"Next issue  ·  {NextIssue}" : $"From {p.Founded}"),
            Ui.Italic($"{Line(p.LeanPermille)}  ·  {p.Circulation:N0} copies")));
        _content.AddChild(Ui.Rule());
        var left = Ui.Column(8);
        left.SizeFlagsStretchRatio = 1.16f;
        var right = Ui.Column(12);
        _content.AddChild(Ui.Row(left, Ui.Spacer(12), right));
        var tabs = Ui.Row();
        foreach (var (kind, label) in new[] { ("campaign", "Campaign"), ("attack", "Attack"), ("advert", "Advert"), ("notice", "Family notice") })
            tabs.AddChild(Tab(label, () => { _kind = kind; ShowPage("write"); }, kind == _kind));
        left.AddChild(tabs);

        var choices = new List<(string Id, string Label)>();
        var details = new List<(string Id, string Label)>();
        string field;
        if (ad)
        {
            field = "Consumer good";
            choices.AddRange(_g.Data.Goods.Where(g => _g.Snap.Goods[g.Index].Status is not (GoodStatus.NotYet or GoodStatus.Closed) && (_g.Snap.Goods[g.Index].Status == GoodStatus.Active || _g.Player.GoodsInPlay.Contains(g.Id)) && g.HouseholdDemandPer1000PerMonth.Raw > 0).Select(g => (g.Id, g.Name)));
        }
        else if (notice)
        {
            field = "Open family events";
            choices.AddRange(Notices(p).Select(n => (n.Id.ToString(), $"{n.Kind} · {n.Subject} · by {Date(n.Deadline)}")));
            d.Intensity = 1;
        }
        else if (attack)
        {
            field = "Rival house";
            choices.AddRange(_g.Snap.Firms.Where(f => !_g.IsMe(f) && !f.Bankrupt).Select(f => (f.Id, f.Name)));
            details.AddRange(Press.Charges.Select(c => (c, char.ToUpperInvariant(c[0]) + c[1..])));
        }
        else
        {
            field = "Campaign";
            choices.AddRange(Campaigns(p).Select(a => (a.Act, ActName(a.Act))));
            choices.Add(("@seat", "Our seat in Parliament"));
            details.Add(("pro","For"));
            details.Add(("con","Against"));
        }
        if (d.Id == null) d.Id = choices.FirstOrDefault().Id;
        if (d.Detail == null) d.Detail = details.FirstOrDefault().Id;
        int selected = choices.FindIndex(c => c.Id == d.Id);
        bool stale = d.Id != null && selected < 0;
        if (stale) { choices.Insert(0, ("", "Selection expired · choose again")); selected = 0; }
        left.AddChild(Ui.Caps(field));
        var option = Select(choices.Select(x => x.Label), selected, i =>
        {
            if (choices[i].Id == "") return;
            d.Id = choices[i].Id;
            ShowPage("write");
        });
        left.AddChild(option);
        if (details.Count > 0 && d.Id != "@seat")
        {
            left.AddChild(Ui.Caps(attack ? "Charge" : "Side"));
            left.AddChild(Select(details.Select(x => x.Label), details.FindIndex(x => x.Id == d.Detail), i => { d.Detail = details[i].Id; ShowPage("write"); }));
        }
        if (!notice)
        {
            left.AddChild(Ui.Caps("Intensity"));
            left.AddChild(Select(new[] { "I   ·   Standard", "II   ·   Prominent", "III   ·   Full spread" }, d.Intensity - 1,
                i => { d.Intensity = i + 1; ShowPage("write"); }));
        }

        var preview = Ui.Column(7);
        preview.AddChild(Title(p.Name, 24));
        preview.AddChild(Ui.Rule());
        preview.AddChild(Caption(ad ? "Advertisement" : "Communicated"));
        var head = Title("", 20);
        var body = Ui.Label("", 15, UiTheme.Ink, true);
        preview.AddChild(head);
        preview.AddChild(body);
        right.AddChild(Box(preview, Cream));
        var quote = Ui.Column(8);
        right.AddChild(Box(quote, new Color("e4cfa8")));
        var cost = p.Owner == _g.Me ? (notice || ad ? Press.AdvertDutyFarthings : 0L)
            : p.Costs.First(x => x.Kind == _kind).ByIntensity[d.Intensity - 1];
        quote.AddChild(Ui.Row(Ui.Heading(Sum(cost)), Caption((p.Owner == _g.Me ? "Owner space free" : "Space") +
            ((notice || ad) && Press.AdvertDutyFarthings > 0 ? $" + {Sum(Press.AdvertDutyFarthings)} duty" : ""))));
        bool seat = d.Id == "@seat";
        var family = Notices(p).FirstOrDefault(n => n.Id.ToString() == d.Id);
        quote.AddChild(Ui.Row(Ui.Label("Charge", 15), Ui.Label(Ui.Money(cost), 15, Navy)));
        quote.AddChild(Ui.Row(Ui.Label("Cash after", 15), Ui.Label(Ui.Money(_g.Player.Cash - cost), 15, Navy)));
        string? reason = !p.Active ? $"First published in {p.Founded}." :
            _g.Player.Bankrupt ? "A bankrupt house cannot place a piece." :
            stale ? "That choice is no longer available." :
            d.Id == null ? (notice ? "No unused family notices for this paper. Births, weddings and deaths open a notice." : "No eligible choices.") :
            attack && d.Id == p.Owner ? "The paper will not print an attack on its proprietor." :
            seat && _g.Snap.Politics?.Families.FirstOrDefault(f => f.Firm == _g.Me)?.Standing != true ? "Stand for a seat in Parliament first." :
            Available < cost ? $"Short by {Ui.Money(cost - Available)} including credit." : null;
        if (_kind == "campaign" && !seat && p.Owner != _g.Me && reason == null)
        {
            var policy = Campaigns(p).First(x => x.Act == d.Id);
            reason = d.Detail == "pro" ? policy.RefusesPro : policy.RefusesCon;
            // An independent paper and the generic quote both have owner index -1. Check its published party line too.
            var party = p.LeanPermille < 0 ? "whig" : "tory";
            var line = _g.Snap.Politics?.Acts.FirstOrDefault(a => a.Id == d.Id)?.PartyLine?.FirstOrDefault(x => x.Party == party)?.Permille ?? 0;
            if (p.Owner == null && line * (d.Detail == "pro" ? 1 : -1) < -500)
                reason = "The paper will not campaign against its party’s line.";
        }
        string effect = ad ? "Builds a premium on your own sales in the paper’s markets." :
            notice ? "Increases the standing of your family." : attack ? "Reduces the rival’s standing. The charge only changes the wording." :
            seat ? "Improves your chance at the next election." : "Moves public opinion towards your side.";
        quote.AddChild(Note(effect));
        var status = Ui.Label("", 14, Navy, true);
        quote.AddChild(status);
        var pay = Tab(cost == 0 ? "Queue for " + NextIssue : "Pay & queue for " + NextIssue, Submit, true);
        quote.AddChild(pay);
        var hc = Ui.Caps("Headline");
        var bc = Ui.Caps("Body");
        if (ad)
        {
            int paper = rules.PaperIndex(p.Id);
            var markets = _g.Data.Cities.Where(c => rules.ReachOf(paper, _g.Data.CityIndex(c.Id), _g.Data.Cities.Count).Raw > 0).Select(c => c.Name);
            left.AddChild(Ui.Caps("Brand premium"));
            left.AddChild(Ui.Label($"Up to {rules.File.BrandMax * 100:0.##}%  ·  {rules.File.AdvertDecayQuarter * 100:0.##}% of advertising influence fades each quarter.", 15, Navy, true));
            left.AddChild(Note("Markets   " + string.Join(", ", markets)));
        }
        else
        {
            if (!notice)
            {
                left.AddChild(hc);
                _headline = new LineEdit { Text = d.Headline, MaxLength = rules.File.HeadlineMax, PlaceholderText = "Use the editor’s headline" };
                _headline.TextChanged += value => { d.Headline = value; UpdateProof(); };
                left.AddChild(_headline);
            }
            left.AddChild(bc);
            var edit = new TextEdit { Text = d.Body, PlaceholderText = "Leave blank for the paper’s wording", CustomMinimumSize = new Vector2(0, 106),
                WrapMode = TextEdit.LineWrappingMode.Boundary };
            edit.AddThemeColorOverride("font_color", UiTheme.Ink);
            edit.AddThemeColorOverride("caret_color", Navy);
            edit.AddThemeColorOverride("font_placeholder_color", UiTheme.InkSoft);
            edit.AddThemeStyleboxOverride("normal", UiTheme.Box(Cream, UiTheme.Rule));
            edit.TextChanged += () => { d.Body = edit.Text; UpdateProof(); };
            left.AddChild(edit);
            _body = edit;
            edit.TooltipText = "Wording does not affect the outcome. Line breaks print as spaces.";
            edit.AccessibilityDescription = edit.TooltipText;
        }
        UpdateProof();

        void UpdateProof()
        {
            var kind = notice ? "notice_" + family?.Kind : _kind == "campaign" ? (seat ? "campaign_seat" : "campaign_act") : _kind;
            var pair = rules.TemplateFor(kind);
            var template = p.LeanPermille < 0 ? pair?.Whig : pair?.Tory;
            string Fill(string s) => s.Replace("{house}", PrintedName(_g.Me)).Replace("{town}", _g.City(_g.Player.HomeCity).Name)
                .Replace("{good}", ad && !stale && d.Id != null ? _g.Good(d.Id).Name.ToLowerInvariant() : "")
                .Replace("{subject}", family?.Subject ?? "").Replace("{target}", attack ? PrintedName(d.Id ?? "") : "")
                .Replace("{charge}", d.Detail ?? "").Replace("{act}", ActName(d.Id ?? "")).Replace("{side}", d.Detail == "pro" ? "for" : "against");
            hc.Text = $"HEADLINE   {d.Headline.Length} / {rules.File.HeadlineMax}";
            bc.Text = $"BODY   {d.Body.Length} / {rules.File.BodyMax}";
            bool over = d.Body.Length > rules.File.BodyMax || d.Headline.Length > rules.File.HeadlineMax;
            head.Text = stale || d.Id == null ? "No selection" : Clean(d.Headline) is { Length: > 0 } h ? h : Fill(template?.Headline ?? "");
            body.Text = stale || d.Id == null ? "" : Clean(d.Body) is { Length: > 0 } b ? b : Fill(template?.Body ?? "");
            status.Text = over ? "Shorten the text to the printed limits." : reason ?? "Accepted. Charged now, with no cancellation.";
            pay.Disabled = reason != null || over;
        }

        void Submit()
        {
            if (d.Id == null || reason != null) return;
            PressCommand cmd = _kind switch
            {
                "advert" => new PlaceAdvertCommand(_g.Tick, _g.Me, p.Id, d.Id, d.Intensity),
                "notice" => new PlaceNoticeCommand(_g.Tick, _g.Me, p.Id, family!.Id, d.Body),
                "attack" => new PrintAttackCommand(_g.Tick, _g.Me, p.Id, d.Id, d.Detail!, d.Intensity, d.Headline, d.Body),
                _ => new PrintCampaignCommand(_g.Tick, _g.Me, p.Id, seat ? "seat" : "act", seat ? null : d.Id, seat ? null : d.Detail, d.Intensity, d.Headline, d.Body)
            };
            int before = Queue.Count();
            Send(cmd, "pending", "Sent to " + p.Name + ".");
            if (Queue.Count() > before) _drafts.Remove(_kind);
        }
    }

    private void Pending()
    {
        _content.AddChild(Ui.Row(Title("Next issue   ·   " + NextIssue), Ui.Button("Write a piece", () => ShowPage("write"))));
        _content.AddChild(Ui.Rule());
        if (!Queue.Any()) _content.AddChild(Note("Your house has no pieces waiting for print."));
        else _content.AddChild(Note("Payment received. Entries are final."));
        foreach (var x in Queue)
        {
            var col = Ui.Column();
            col.AddChild(Ui.Row(Ui.Heading(Press.Papers.First(p => p.Id == x.Paper).Name),
                Caption(x.Kind.Replace('_',' ') + "  ·  " + x.Intensity), Ui.Heading(Sum(x.Cost))));
            if (x.Target != null) col.AddChild(Note("Concerning " + FirmName(x.Target)));
            if (x.Act != null) col.AddChild(Note(ActName(x.Act)));
            if (x.Headline != "") col.AddChild(Title(x.Headline, 20));
            col.AddChild(Ui.Label(x.Body != "" ? x.Body : "The paper will supply the wording.", 15, UiTheme.Ink, true));
            _content.AddChild(Box(col, Cream));
        }
    }

    private sealed class Editorial
    {
        public int Lean;
        public readonly string[] Causes = { "", "" };
    }
    private readonly Dictionary<string, Editorial> _editorial = new();

    private void Proprietor(PaperSnapshot p)
    {
        _content.AddChild(Title("The proprietor’s book"));
        _content.AddChild(Ui.Rule());
        var left = Ui.Column(12);
        var right = Ui.Column(10);
        _content.AddChild(Ui.Row(left, Ui.Spacer(12), right));
        foreach (var paper in Press.Papers)
        {
            bool mine = paper.Owner == _g.Me;
            var row = Ui.Column();
            row.AddChild(Ui.Caps($"{_g.City(paper.City).Name}  ·  {Line(paper.LeanPermille)}  ·  {paper.Circulation:N0} copies"));
            string? why = !paper.Active ? $"First published in {paper.Founded}." :
                _g.Player.Bankrupt ? "A bankrupt house cannot trade." :
                !mine && paper.Owner != null ? "Owned by " + FirmName(paper.Owner) + "." :
                !mine && paper.Value > Available ? $"Short by {Ui.Money(paper.Value - Available)} including credit." : null;
            var select = Tab(paper.Name, () => { _paper = paper.Id; _issueTick = null; ShowPage("owner"); }, p == paper);
            select.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            select.ClipText = true;
            var trade = Ui.Button((mine ? "Sell  " : "Buy  ") + Ui.Money(paper.Value), () =>
            {
                _paper = paper.Id;
                _issueTick = null;
                _editorial.Remove(paper.Id);
                PressCommand order = mine ? new SellNewspaperCommand(_g.Tick, _g.Me, paper.Id) : new BuyNewspaperCommand(_g.Tick, _g.Me, paper.Id);
                Send(order, "owner", (mine ? "Sold " : "Bought ") + paper.Name + ".");
            }, why, why != null);
            row.AddChild(Ui.Row(select, trade));
            row.AddChild(Note(why ?? (mine ? "Selling clears your causes and restores the original line." : "Independent proprietors.")));
            left.AddChild(Box(row, Cream));
        }
        right.AddChild(Caption("Accounts"));
        right.AddChild(Title(p.Name, 23));
        if (!p.Active) { right.AddChild(Note($"The first edition appears in {p.Founded}.")); return; }
        void Account(string title, string value) => right.AddChild(Ui.Row(Ui.Label(title, 15, UiTheme.Ink, true), Ui.Label(value, 15, Navy)));
        Account("Circulation per issue", Ui.Qty(p.Circulation));
        Account("Editions a week", $"{p.EditionsPerWeekPermille / 1000d:0.##}");
        Account("Cover price before duty", Sum(p.CoverFarthings));
        Account("Owner’s share of space", $"{p.OwnedSharePermille / 10d:0.#}%");
        right.AddChild(Ui.Rule());
        right.AddChild(Note($"Readers leave when owners fill the paper with their own pieces. At full saturation, target circulation falls by {_g.Data.Press!.File.OwnedPenalty * 100:0.#}%."));
        if (_g.CirculationHistory.TryGetValue(p.Id, out var history) && history.Count > 1)
        {
            var graph = new PriceChart { Title = "Circulation per issue · monthly observations", Format = v => $"{v:N0}",
                Window = 24, LastMonthIndex = _g.Snap.Year * 12 + _g.Snap.Month, FromZero = false, CustomMinimumSize = new(0, 185) };
            graph.Series.Add(("Copies", Navy, history));
            right.AddChild(graph);
        }
        if (p.Owner != _g.Me)
        {
            right.AddChild(Title("Rights of ownership", 21));
            right.AddChild(Ui.Label("Take the profits, set the editorial line and back two causes. Print without space charges, pay the duties and see private reports on rivals and supply.", 15, UiTheme.Ink, true));
            return;
        }

        left.AddChild(Caption("Editorial line"));
        if (!_editorial.TryGetValue(p.Id, out var d))
        {
            d = new Editorial { Lean = (int)p.LeanPermille };
            for (int i = 0; i < Math.Min(2, p.Causes.Count); ++i) d.Causes[i] = p.Causes[i].Act + ":" + p.Causes[i].Side;
            _editorial[p.Id] = d;
        }
        var slider = new HSlider { MinValue = -1000, MaxValue = 1000, Step = 1, Value = d.Lean, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var status = Note("");
        var save = Tab("Set line", () =>
        {
            var causes = d.Causes.Where(c => c.Length > 0).ToArray();
            _editorial.Remove(p.Id);
            Send(new SetEditorialLineCommand(_g.Tick, _g.Me, p.Id, d.Lean, causes), "owner", "Editorial line saved.");
        }, true);
        void Validate()
        {
            bool conflict = d.Causes[0] != "" && d.Causes[0].Split(':')[0] == d.Causes[1].Split(':')[0];
            status.Text = conflict ? "Choose two different Acts." : Line(d.Lean) + (d.Lean == 0 ? "" : $"  {Math.Abs(d.Lean) / 10d:0.#}%");
            save.Disabled = conflict;
        }
        slider.ValueChanged += v => { d.Lean = (int)v; Validate(); };
        left.AddChild(Ui.Row(Ui.Label("Whig"), slider, Ui.Label("Tory")));
        var options = new List<(string Key, string Text)> { ("", "No cause") };
        foreach (var a in Campaigns(p))
        {
            options.Add((a.Act + ":pro","For   ·   " + ActName(a.Act)));
            options.Add((a.Act + ":con","Against   ·   " + ActName(a.Act)));
        }
        foreach (int index in new[] { 0, 1 })
        {
            int selected = options.FindIndex(x => x.Key == d.Causes[index]);
            if (selected < 0) d.Causes[index] = "";
            left.AddChild(Ui.Row(Ui.Caps(index == 0 ? "First cause" : "Second cause"),
                Select(options.Select(x => x.Text), selected, i => { d.Causes[index] = options[i].Key; Validate(); })));
        }
        Validate();
        left.AddChild(Ui.Row(status, save));
        if (p.Intelligence is not { } intel) return;
        var reports = Ui.Column(8);
        reports.AddChild(Caption("Private intelligence"));
        if (intel.Rivals.Count == 0) reports.AddChild(Note("No rival houses reported in difficulty."));
        foreach (var r in intel.Rivals)
            reports.AddChild(Ui.Label($"{FirmName(r.Firm)}   ·   {r.MonthsInArrears} months beyond credit   ·   debt is {r.DebtToAssetsPermille / 10d:0.#}% of assets", 14, UiTheme.Ink, true));
        reports.AddChild(Ui.Rule());
        reports.AddChild(Caption("Harvest and supply"));
        if (intel.Shocks.Count == 0) reports.AddChild(Note(_g.Snap.Month < 6 ? "Reports arrive in July." : "No supply shocks reported."));
        foreach (var s in intel.Shocks)
            reports.AddChild(Ui.Label($"{_g.City(s.City).Name}  ·  {_g.Good(s.Good).Name}  ·  {s.ShockPermille / 10d:0.#}% of normal", 14, UiTheme.Ink, true));
        right.AddChild(Box(reports, Cream));
    }
}
