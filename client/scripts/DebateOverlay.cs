using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Net;
using IRGuild.Sim;
using IRGuild.Sim.Politics;

namespace IRGuild.Client;

/// <summary>
/// The Great Debate sheet (Acts note §3b, ADR-011). The game is paused while it is open. Phases: sealed pledge, one speech
/// (the clerk and menu choices supply the labels), one rebuttal, then the division with its decomposition.
/// </summary>
public partial class DebateOverlay : Control
{
    private static readonly long[] Amounts = { 0, 100, 500, 1000, 5000, 20000 };
    private GameSession? _g;
    private string _key = "";
    private string? _shownDivision;
    private bool _resultOpen;

    // Composer state, reset per debate phase.
    private int _side = 1, _amountIx = 2;
    private readonly HashSet<string> _addr = new(), _frames = new(), _claims = new(), _contests = new();
    private readonly Dictionary<string, Claim> _claimById = new();

    // The speech draft survives rebuilds. Multiplayer also records speeches heard from the floor.
    private string _draft = "";
    private bool _speaking, _typing, _rebuilding;
    private LockstepPeer? _heardFrom;
    private readonly List<(string Name, string Text)> _heard = new();

    public event Action? Closed;

    public DebateOverlay()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
    }

    /// <summary>Call after every snapshot change. Shows the sheet while a debate is open, then the division result once.</summary>
    public void Sync(GameSession g)
    {
        _g = g;
        if (g.Net != null && !ReferenceEquals(g.Net, _heardFrom))
        {
            _heardFrom = g.Net;
            g.Net.SpeechHeard += (name, text) => Callable.From(() => { _heard.Add((name, text)); if (Visible) Rebuild(); }).CallDeferred();
        }
        var pol = g.Snap.Politics;
        if (pol?.Debate is { } d)
        {
            string key = d.Act + "/" + d.Phase + "/" + string.Join(",", d.Seats.Select(s => $"{s.Pledged}{s.Spoke}{s.Rebutted}{s.Abstained}"));
            if (key != _key)
            {
                if (!_key.StartsWith(d.Act + "/")) { _heard.Clear(); _draft = ""; }
                if (!_key.StartsWith(d.Act + "/" + d.Phase + "/")) { _addr.Clear(); _frames.Clear(); _claims.Clear(); _contests.Clear(); _speaking = _typing = false; }
                _key = key;
                Rebuild();
            }
            Visible = true;
            Raise();
            return;
        }
        _key = "";
        if (pol?.LastDivision is { Multipliers.Count: > 0 } div && (div.Act + div.Year) != _shownDivision)
        {
            _shownDivision = div.Act + div.Year;
            _resultOpen = true;
            Rebuild();
            Visible = true;
            return;
        }
        if (!_resultOpen) Visible = false;
    }

    public bool Blocking => Visible;

    /// <summary>Stay above full-screen sheets (the Parliament screen, the Ledger) opened after this overlay.</summary>
    private void Raise()
    {
        if (Visible && GetParent() is { } p && GetIndex() != p.GetChildCount() - 1) p.MoveChild(this, -1);
    }

    private void Rebuild()
    {
        _rebuilding = true;
        foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
        _rebuilding = false;
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(dim);
        var center = new CenterContainer();
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(center);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(820, 0) };
        panel.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, Palette.Prussian, 2, 2, 28, 22));
        center.AddChild(panel);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(780, 640), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        panel.AddChild(scroll);
        var col = Ui.Column(10);
        scroll.AddChild(col);
        var g = _g!;
        var pol = g.Snap.Politics!;
        if (pol.Debate is { } d) BuildDebate(col, g, pol, d);
        else if (pol.LastDivision is { } div) BuildResult(col, g, pol, div);
    }

    // ------------------------------------------------------------------ the debate

    private void BuildDebate(VBoxContainer col, GameSession g, PoliticsSnapshot pol, DebateSnapshot d)
    {
        var act = pol.Acts.First(a => a.Id == d.Act);
        col.AddChild(Ui.Label("A GREAT DEBATE · THE GAME IS PAUSED", 12, Palette.Prussian));
        col.AddChild(Ui.Label(act.Name, 24));
        col.AddChild(Ui.Label(EffectsLine(g, act), 14, UiTheme.InkSoft, true));
        col.AddChild(Stepper(d.Phase));
        col.AddChild(Ui.Label($"Chance the Ayes carry it now: {ParliamentPanel.Pct(d.DivisionPermilleNow)}", 16, Palette.Prussian));
        col.AddChild(Ui.Rule());

        var me = d.Seats.FirstOrDefault(s => s.Firm == g.Me);
        if (me is null) { col.AddChild(Ui.Label("Your family has no voice in this debate.", 14, UiTheme.InkSoft)); }
        else switch (d.Phase)
        {
            case "Pledge": Pledge(col, g, d, me); break;
            case "Speech": Speech(col, g, pol, d, act, me); break;
            default: Rebuttal(col, g, pol, d, me); break;
        }

        col.AddChild(Ui.Rule());
        col.AddChild(Ui.Label("MEMBERS", 12, UiTheme.InkSoft));
        foreach (var s in d.Seats)
        {
            string state = d.Phase switch
            {
                "Pledge" => s.Pledged ? "has pledged (sealed)" : "considering",
                "Speech" => s.Abstained ? "abstains" : s.Spoke ? "has spoken" : "preparing a speech",
                _ => s.Abstained || !s.Spoke ? "silent" : s.Rebutted ? "has replied" : "preparing a reply",
            };
            string side = s.Side > 0 ? "Aye" : s.Side < 0 ? "No" : "";
            string money = d.Phase != "Pledge" && s.PledgeFarthings > 0 ? $" · {Ui.Money(s.PledgeFarthings)}" : "";
            col.AddChild(Ui.Label($"{ParliamentPanel.FirmName(g, s.Firm)} — {state} {side}{money}", 14));
        }
        if (g.Net is null)
            col.AddChild(Ui.Label("Single player: the House waits for you.", 12, UiTheme.InkSoft));
        else
            col.AddChild(Ui.Label("Pledges stay sealed until every member has pledged. A phase closes after two minutes if someone is away.", 12, UiTheme.InkSoft, true));
    }

    private static Control Stepper(string phase)
    {
        var row = Ui.Row();
        string[] steps = { "Pledge", "Speech", "Rebuttal", "Division" };
        int at = Array.IndexOf(steps, phase);
        for (int i = 0; i < steps.Length; i++)
        {
            row.AddChild(Ui.Label((i < at ? "✓ " : i == at ? "● " : "○ ") + steps[i], 14, i == at ? Palette.Prussian : UiTheme.InkSoft));
            if (i < steps.Length - 1) row.AddChild(Ui.Label("—", 14, UiTheme.InkSoft));
        }
        return row;
    }

    private void Pledge(VBoxContainer col, GameSession g, DebateSnapshot d, DebateSeatSnapshot me)
    {
        col.AddChild(Folio.Section(1, "Whip and pledge"));
        if (me.Pledged) { col.AddChild(Ui.Label("Your pledge is sealed. Waiting for the other members.", 15)); return; }
        col.AddChild(Ui.Label("Commit money and your seats to one side. Pledges are revealed together, so nobody can outbid you at the last moment.", 14, UiTheme.InkSoft, true));
        var side = new OptionButton();
        side.AddItem("Aye: for the bill"); side.AddItem("No: against it");
        side.Selected = _side > 0 ? 0 : 1;
        side.ItemSelected += i => _side = i == 0 ? 1 : -1;
        var amt = new OptionButton();
        foreach (var a in Amounts) amt.AddItem(a == 0 ? "votes only" : "£" + a.ToString("N0", CultureInfo.InvariantCulture));
        amt.Selected = _amountIx;
        amt.ItemSelected += i => _amountIx = (int)i;
        col.AddChild(Ui.Row(side, amt,
            Ui.Button("Seal pledge", () => g.Do(new DebatePledgeCommand(g.Tick, g.Me, d.Act, _side > 0 ? "aye" : "no", Amounts[_amountIx] * Money.FarthingsPerPound))),
            Ui.Button("Stay out of it", () => g.Do(new DebateAbstainCommand(g.Tick, g.Me, d.Act)))));
    }

    private void Speech(VBoxContainer col, GameSession g, PoliticsSnapshot pol, DebateSnapshot d, ActSnapshot act, DebateSeatSnapshot me)
    {
        col.AddChild(Folio.Section(2, "Your speech"));
        Heard(col);
        if (me.Spoke || me.Abstained)
        {
            col.AddChild(Ui.Label(me.Abstained ? "You sit silent." : "You have spoken. Waiting for the other members.", 15));
            if (me.Spoke) ClerkRecord(col, g, pol, d.Act, d.OpenedTick);
            return;
        }
        if (g.Net is { CanClassifySpeech: true } net) { FreeSpeech(col, g, d, net); return; }
        col.AddChild(Ui.Label("Persuasion multiplies the influence of your pledge by ×0.8 to ×1.3.", 14, UiTheme.InkSoft, true));

        void Deliver()
        {
            string text = g.Net == null ? _draft.Trim() : "";
            if (text.Length == 0 && _addr.Count == 0) return;
            var menu = new SpeechLabels(_addr.ToArray(), _frames.ToArray(), _claims.Select(c => _claimById[c]).ToArray(), Array.Empty<string>());
            var labels = text.Length == 0 ? menu : SpeechClerk.Label(g.Sim, d.Act, text, menu);
            string hash = text.Length == 0 ? "menu:" + string.Join("|", _addr.Concat(_frames).Concat(_claims)) : LockstepPeer.SpeechHash(text);
            g.Do(new DebateSpeechCommand(g.Tick, g.Me, d.Act, hash, labels));
        }

        var deliver = Ui.Button("Deliver the speech", Deliver);
        void UpdateDelivery() => deliver.Disabled = _addr.Count == 0 && (g.Net != null || string.IsNullOrWhiteSpace(_draft));
        if (g.Net == null)
        {
            col.AddChild(Ui.Label("IN YOUR OWN WORDS (OPTIONAL)", 12, UiTheme.InkSoft));
            col.AddChild(Ui.Label("Write freely. The clerk notes whom you address, what you argue and any figures you cite. Where your words are unclear, your ticks below are used.", 13, UiTheme.InkSoft, true));
            SpeechEditor(col, 110, UpdateDelivery);
        }
        UpdateDelivery();
        col.AddChild(Ui.Row(deliver, Ui.Button("Stay silent", () => g.Do(new DebateAbstainCommand(g.Tick, g.Me, d.Act)))));

        col.AddChild(Ui.Label("ADDRESS", 12, UiTheme.InkSoft));
        var addr = new HFlowContainer();
        addr.AddThemeConstantOverride("h_separation", 14);
        foreach (var f in pol.Factions)
        {
            var stake = act.Stakes.First(s => s.Faction == f.Id).Permille;
            string lean = stake > 150 ? "leans Aye" : stake < -150 ? "leans No" : "undecided";
            addr.AddChild(Check($"{f.Name} ({ParliamentPanel.Pct(f.SeatsPermille)}, {lean})", _addr, f.Id, CaresAbout(g, f.Id), changed: UpdateDelivery));
        }
        col.AddChild(addr);

        col.AddChild(Ui.Label("ARGUE FROM", 12, UiTheme.InkSoft));
        var frames = new HFlowContainer();
        frames.AddThemeConstantOverride("h_separation", 14);
        foreach (var fr in pol.Frames) frames.AddChild(Check(fr.Name, _frames, fr.Id));
        col.AddChild(frames);

        col.AddChild(Ui.Label($"CITE (UP TO {g.Data.Politics.MaxClaims})", 12, UiTheme.InkSoft));
        _claimById.Clear();
        var claims = Ui.Column(2);
        foreach (var (id, text, claim) in Facts(g, pol, act))
        {
            _claimById[id] = claim;
            claims.AddChild(Check(text, _claims, id, null, g.Data.Politics.MaxClaims));
        }
        col.AddChild(claims);
    }

    /// <summary>In multiplayer the host labels each speech and submits it for the seat.</summary>
    private void FreeSpeech(VBoxContainer col, GameSession g, DebateSnapshot d, LockstepPeer net)
    {
        col.AddChild(Ui.Label("Address the House in your own words. Persuasion multiplies what you pledged (×0.8 to ×1.3). Speak to the factions that can still be moved, in terms they heed, and cite true figures: the clerk checks every number against the record. Appeals to the clerk himself are struck out.", 14, UiTheme.InkSoft, true));
        if (_speaking)
        {
            col.AddChild(Ui.Label("The House hears you. The clerk is weighing your speech…", 15, Palette.Prussian));
            return;
        }
        var deliver = Ui.Button("Deliver the speech", () =>
        {
            if (string.IsNullOrWhiteSpace(_draft)) return;
            _speaking = true; _typing = false;
            net.Speak(_draft.Trim());
            Rebuild();
        });
        void UpdateDelivery() => deliver.Disabled = string.IsNullOrWhiteSpace(_draft);
        SpeechEditor(col, 180, UpdateDelivery);
        UpdateDelivery();
        col.AddChild(Ui.Row(deliver, Ui.Button("Stay silent", () => g.Do(new DebateAbstainCommand(g.Tick, g.Me, d.Act)))));
    }

    private void SpeechEditor(VBoxContainer col, int height, Action changed)
    {
        var box = new TextEdit
        {
            Text = _draft, CustomMinimumSize = new Vector2(0, height),
            WrapMode = TextEdit.LineWrappingMode.Boundary, PlaceholderText = "Mr Speaker, the price of bread in London…"
        };
        box.AddThemeFontSizeOverride("font_size", Ui.Scale(15));
        box.AddThemeColorOverride("font_color", UiTheme.Ink);
        box.AddThemeColorOverride("font_placeholder_color", UiTheme.InkSoft);
        box.AddThemeColorOverride("caret_color", Palette.Prussian);
        box.AddThemeColorOverride("selection_color", new Color(Palette.Prussian, .22f));
        box.AddThemeStyleboxOverride("normal", UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 1, 10, 8));
        box.AddThemeStyleboxOverride("focus", UiTheme.Box(Colors.Transparent, Palette.Prussian, 2, 1));
        var count = Ui.Label($"{_draft.Length} / {SpeechClerk.MaxChars}", 12, UiTheme.InkSoft);
        void EndOfDraft()
        {
            int line = box.GetLineCount() - 1;
            box.SetCaretLine(line);
            box.SetCaretColumn(box.GetLine(line).Length);
        }
        box.TextChanged += () =>
        {
            var text = box.Text;
            if (text.Length > SpeechClerk.MaxChars)
            {
                int n = SpeechClerk.MaxChars;
                if (char.IsHighSurrogate(text[n - 1])) n--;
                box.Text = text[..n];
                EndOfDraft();
            }
            _draft = box.Text;
            count.Text = $"{_draft.Length} / {SpeechClerk.MaxChars}";
            changed();
        };
        box.FocusEntered += () => _typing = true;
        box.FocusExited += () => { if (!_rebuilding) _typing = false; };
        if (_typing) Callable.From(() =>
        {
            if (!IsInstanceValid(box) || !box.IsInsideTree()) return;
            box.GrabFocus();
            EndOfDraft();
        }).CallDeferred();
        col.AddChild(box);
        col.AddChild(count);
    }

    // Only the player's own command is visible before rebuttal. Scope it to this
    // debate so a previous session on the same bill cannot supply the record.
    private static void ClerkRecord(VBoxContainer col, GameSession g, PoliticsSnapshot pol, string act, long since, SpeechLabels? labels = null)
    {
        labels ??= g.Sim.CommandLog.OfType<DebateSpeechCommand>()
            .LastOrDefault(c => c.Tick >= since && c.Firm == g.Me && c.Act == act)?.Labels;
        if (labels == null) return;

        static string InSentence(string name) => name.StartsWith("The ", StringComparison.Ordinal) ? "the " + name[4..] : name;
        var notes = new List<string>();
        if (labels.Addressees.Length > 0)
            notes.Add("Addressed " + string.Join(", ", labels.Addressees.Select(id => InSentence(pol.Factions.FirstOrDefault(f => f.Id == id)?.Name ?? id))));
        if (labels.Frames.Length > 0)
            notes.Add("Argued from " + string.Join(", ", labels.Frames.Select(id => InSentence(g.Data.Politics.Frames.FirstOrDefault(f => f.Id == id)?.Name ?? id))));
        if (labels.Claims.Length > 0)
            notes.Add($"Cited {labels.Claims.Length} {(labels.Claims.Length == 1 ? "figure" : "figures")} (checked at the division)");

        col.AddChild(Ui.Label("THE CLERK RECORDS", 12, Palette.Prussian));
        if (notes.Count > 0) col.AddChild(Ui.Label(string.Join("  ·  ", notes), 14, UiTheme.Ink, true));
        foreach (var flag in labels.Flags)
        {
            string? line = flag switch
            {
                "manipulation" => "The clerk struck out an appeal to himself.",
                "anachronism" => "Members laughed at a reference to things not yet known.",
                "off_topic" => "The clerk could find no argument relevant to the debate.",
                _ => null
            };
            if (line != null) col.AddChild(Ui.Label(line, 14, UiTheme.InkSoft, true));
        }
    }


    /// <summary>What other members said aloud this debate (free-text rooms only).</summary>
    private void Heard(VBoxContainer col)
    {
        if (_heard.Count == 0) return;
        col.AddChild(Ui.Label("FROM THE FLOOR", 12, UiTheme.InkSoft));
        foreach (var (name, text) in _heard.TakeLast(4))
            col.AddChild(Ui.Label($"{name}: “{(text.Length > 400 ? text[..400] + "…" : text)}”", 13, UiTheme.Ink, true));
    }

    private void Rebuttal(VBoxContainer col, GameSession g, PoliticsSnapshot pol, DebateSnapshot d, DebateSeatSnapshot me)
    {
        col.AddChild(Folio.Section(3, "Reply"));
        Heard(col);
        if (me.Spoke) ClerkRecord(col, g, pol, d.Act, d.OpenedTick, me.Speech);
        if (me.Rebutted || me.Abstained || !me.Spoke) { col.AddChild(Ui.Label("Waiting for the other replies.", 15)); return; }
        col.AddChild(Ui.Label("One reply: challenge a fact another member cited, or press again on a bloc already addressed. No new fronts. Challenging a true fact costs you.", 14, UiTheme.InkSoft, true));
        var addressed = d.Seats.Where(s => s.Speech != null).SelectMany(s => s.Speech!.Addressees).Distinct().ToHashSet();
        foreach (var s in d.Seats.Where(s => s.Firm != g.Me && s.Speech != null))
        {
            var sp = s.Speech!;
            col.AddChild(Ui.Label($"{ParliamentPanel.FirmName(g, s.Firm)} addressed {string.Join(", ", sp.Addressees.Select(a => pol.Factions.FirstOrDefault(f => f.Id == a)?.Name ?? a))}" +
                $" on {string.Join(", ", sp.Frames.Select(f => pol.Frames.FirstOrDefault(x => x.Id == f)?.Name ?? f))}.", 14, UiTheme.Ink, true));
            for (int i = 0; i < sp.Claims.Length && i < g.Data.Politics.MaxClaims; i++)
                col.AddChild(Check($"Challenge: {Describe(g, sp.Claims[i])}", _contests, s.Firm + "#" + i.ToString(CultureInfo.InvariantCulture)));
        }
        if (addressed.Count > 0)
        {
            col.AddChild(Ui.Label("PRESS AGAIN ON", 12, UiTheme.InkSoft));
            var addr = new HFlowContainer();
            addr.AddThemeConstantOverride("h_separation", 14);
            foreach (var f in pol.Factions.Where(f => addressed.Contains(f.Id))) addr.AddChild(Check(f.Name, _addr, f.Id, CaresAbout(g, f.Id)));
            col.AddChild(addr);
            var frames = new HFlowContainer();
            frames.AddThemeConstantOverride("h_separation", 14);
            foreach (var fr in pol.Frames) frames.AddChild(Check(fr.Name, _frames, fr.Id));
            col.AddChild(frames);
        }
        col.AddChild(Ui.Row(
            Ui.Button("Reply", () =>
            {
                var contests = _contests.Select(c => { var p = c.Split('#'); return new ClaimContest(p[0], int.Parse(p[1], CultureInfo.InvariantCulture)); }).ToArray();
                g.Do(new DebateRebuttalCommand(g.Tick, g.Me, d.Act, new SpeechLabels(_addr.ToArray(), _frames.ToArray(), Array.Empty<Claim>(), Array.Empty<string>(), contests)));
            }),
            Ui.Button("No reply: to the division", () => g.Do(new DebateRebuttalCommand(g.Tick, g.Me, d.Act, SpeechLabels.Empty)))));
    }

    // ------------------------------------------------------------------ the division

    private void BuildResult(VBoxContainer col, GameSession g, PoliticsSnapshot pol, DivisionSnapshot div)
    {
        col.AddChild(Ui.Label("THE HOUSE DIVIDES", 12, Palette.Prussian));
        col.AddChild(Ui.Label(div.Name, 24));
        col.AddChild(Ui.Label(div.Passed ? "The Ayes have it. The bill is carried." : "The Noes have it. The bill is lost.", 20, div.Passed ? UiTheme.Good : UiTheme.Bad));
        col.AddChild(Ui.Label($"The Ayes had a {ParliamentPanel.Pct(div.ProbabilityPermille)} chance.", 15, UiTheme.InkSoft));
        col.AddChild(Folio.Section(1, "What decided it"));
        col.AddChild(Bar("Historical forces", div.HistoricalLogitPermille, "Interests in the House, opinion out of doors, dear bread and the temper of the country."));
        col.AddChild(Bar("Money and influence", div.ResourcesLogitPermille, "Pledges, lobbying, seats and Leagues on both sides."));
        col.AddChild(Bar("Persuasion", div.PersuasionLogitPermille, "How the speeches multiplied each side's resources."));
        col.AddChild(Folio.Section(2, "Speeches"));
        foreach (var m in div.Multipliers)
            col.AddChild(Ui.Label($"{ParliamentPanel.FirmName(g, m.Firm)}: ×{(m.MultiplierPermille / 1000.0).ToString("0.00", CultureInfo.InvariantCulture)}", 15,
                m.MultiplierPermille > 1000 ? UiTheme.Good : m.MultiplierPermille < 1000 ? UiTheme.Bad : UiTheme.Ink));
        ClerkRecord(col, g, pol, div.Act, (long)(div.Year - g.Data.Economy.StartYear) * GameClock.DaysPerYear);
        col.AddChild(Ui.Button("Return to business", () => { _resultOpen = false; Visible = false; Closed?.Invoke(); }));
    }

    private static Control Bar(string name, long logitPermille, string tip)
    {
        var row = Ui.Row();
        var l = Ui.Label(name, 15); l.CustomMinimumSize = new Vector2(220, 0); l.TooltipText = tip; l.MouseFilter = MouseFilterEnum.Pass;
        row.AddChild(l);
        float w = Math.Min(260f, Math.Abs(logitPermille) / 1000f * 60f);
        var left = new Control { CustomMinimumSize = new Vector2(260, 16) };
        var right = new Control { CustomMinimumSize = new Vector2(260, 16) };
        var bar = new ColorRect { Color = logitPermille >= 0 ? Palette.Verdigris : Palette.Vermilion, Size = new Vector2(w, 14) };
        if (logitPermille >= 0) right.AddChild(bar); else { bar.Position = new Vector2(260 - w, 0); left.AddChild(bar); }
        row.AddChild(left);
        row.AddChild(new ColorRect { Color = UiTheme.Ink, CustomMinimumSize = new Vector2(2, 16) });
        row.AddChild(right);
        row.AddChild(Ui.Label((logitPermille >= 0 ? "toward Aye " : "toward No ") + (Math.Abs(logitPermille) / 1000.0).ToString("0.0", CultureInfo.InvariantCulture), 13, UiTheme.InkSoft));
        return row;
    }

    // ------------------------------------------------------------------ helpers

    private CheckBox Check(string text, HashSet<string> set, string id, string? tip = null, int max = int.MaxValue, Action? changed = null)
    {
        var c = new CheckBox { Text = text, ButtonPressed = set.Contains(id), TooltipText = tip ?? "", FocusMode = FocusModeEnum.None };
        c.AddThemeFontSizeOverride("font_size", Ui.Scale(13));
        c.Toggled += on =>
        {
            if (on && set.Count >= max) { c.SetPressedNoSignal(false); return; }
            if (on) set.Add(id); else set.Remove(id);
            changed?.Invoke();
        };
        return c;
    }

    /// <summary>What each bloc heeds, as the press of the day would put it (the two frames it is most receptive to).</summary>
    private static string CaresAbout(GameSession g, string faction)
    {
        var p = g.Data.Politics;
        int f = p.FactionIndex(faction);
        var top = p.Frames.Where(fr => fr.FromYear <= g.Snap.Year).OrderByDescending(fr => fr.Receptivity[f].Raw).Take(2).Select(fr => fr.Name.ToLowerInvariant());
        return "The papers say they heed " + string.Join(" and ", top) + ".";
    }

    /// <summary>True facts the player may cite, from the snapshot. Choosing which are relevant is the skill.</summary>
    private static IEnumerable<(string id, string text, Claim claim)> Facts(GameSession g, PoliticsSnapshot pol, ActSnapshot act)
    {
        yield return ("bread", $"Bread stands at {ParliamentPanel.Pct(pol.BreadIndexPermille)} of its usual price", new Claim("bread", Value: pol.BreadIndexPermille));
        yield return ("threat", $"The temper of the country is at {ParliamentPanel.Pct(pol.ThreatPermille)}", new Claim("threat", Value: pol.ThreatPermille));
        var goods = new HashSet<string> { "grain" };
        int ai = g.Data.Politics.ActIndex(act.Id);
        if (ai >= 0) foreach (var gi in g.Data.Politics.Acts[ai].RelevantGoods) goods.Add(g.Data.Goods[gi].Id);
        if (act.Good != null) goods.Add(act.Good);
        foreach (var gd in goods)
        {
            var m = g.Market("london", gd);
            yield return ("price:" + gd, $"{g.Good(gd).Name} sells at {Ui.Money(m.PriceFarthings)} in London", new Claim("price", "london", gd, Value: m.PriceFarthings));
        }
        foreach (var c in new[] { "manchester", "birmingham" })
            yield return ("pop:" + c, $"{g.City(c).Name} has {Ui.Qty(g.CitySnap(c).Population)} people", new Claim("population", c, Value: g.CitySnap(c).Population));
        if (ai >= 0)
            foreach (var r in g.Data.Politics.Acts[ai].Requires)
            {
                var req = g.Data.Politics.Acts[r];
                yield return ("act:" + req.Id, $"The {req.Name} is law", new Claim("act_passed", Act: req.Id, Value: 1));
            }
    }

    private static string Describe(GameSession g, Claim c) => c.Kind switch
    {
        "bread" => $"bread at {ParliamentPanel.Pct(c.Value)} of normal",
        "threat" => $"the country's temper at {ParliamentPanel.Pct(c.Value)}",
        "price" => $"{c.Good} at {Ui.Money(c.Value)} in {c.City}",
        "population" => $"{c.City} has {Ui.Qty(c.Value)} people",
        "act_passed" => $"{c.Act} {(c.Value != 0 ? "is" : "is not")} law",
        _ => c.Kind,
    };

    private static string EffectsLine(GameSession g, ActSnapshot a)
    {
        var p = g.Data.Politics;
        int i = p.ActIndex(a.Id);
        return i >= 0 ? $"First pressed in {p.Acts[i].ProposedFrom}; historically carried in {p.Acts[i].Year}." : "";
    }
}
