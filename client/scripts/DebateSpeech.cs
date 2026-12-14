using System;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Net;
using IRGuild.Sim.Politics;

namespace IRGuild.Client;

public partial class DebateOverlay
{
    private int _speechTab;

    private static TextureRect SpeechArt(Texture2D? texture, int width, int height) => new()
    {
        Texture = texture, CustomMinimumSize = new Vector2(width, height),
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize
    };

    private static void SpeechHeader(VBoxContainer col, GameSession g, DebateSnapshot d, ActSnapshot act, DebateSeatSnapshot me)
    {
        var band = new PanelContainer();
        band.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.Prussian, Palette.Prussian, 0, 0, 14, 8));
        var heading = Ui.Caps($"House of Commons  ·  {g.Snap.Year}", 12, Palette.PaperLight);
        heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        band.AddChild(Ui.Row(SpeechArt(Kit.Icon("politics"), 26, 26), heading,
            Ui.Label("✓ Pledge    —", 13, Palette.Paper), Ui.Label("Speech", 14, new Color("ffdb91")),
            Ui.Label("—    Rebuttal    —    Division", 13, Palette.Paper)));
        col.AddChild(band);

        var title = Ui.Column(2);
        var bill = Ui.Label(act.Name, 27, Palette.Prussian, true);
        Ui.UseDisplayFont(bill);
        title.AddChild(bill);
        int ai = g.Data.Politics.ActIndex(act.Id);
        var def = ai >= 0 ? g.Data.Politics.Acts[ai] : null;
        string proposal = ParliamentPanel.Effects(g, act, def);
        if (def?.Effects.Duties is { Length: 1 } duties)
        {
            var (good, rate) = duties[0];
            var name = g.Data.Goods[good].Name.ToLowerInvariant();
            proposal = rate == 0 ? $"Repeals the duty on imported {name}." : $"Imposes a {ParliamentPanel.Pct(rate)} duty on imported {name}.";
        }
        title.AddChild(Ui.Label(string.IsNullOrWhiteSpace(proposal) ? EffectsLine(g, act) : proposal, 13, UiTheme.InkSoft, true));
        var pledge = Ui.Column(2);
        pledge.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        pledge.AddChild(Ui.Caps("Your pledge", 12, Palette.Umber));
        string amount = me.PledgeFarthings == 0 ? "Votes only" : Ui.Money(me.PledgeFarthings);
        pledge.AddChild(Ui.Label(me.Abstained ? "Abstained" : $"{amount} · {(me.Side > 0 ? "Aye" : "No")}", 17, Palette.Prussian));
        pledge.AddChild(Ui.Label($"Aye chance  {ParliamentPanel.Pct(d.DivisionPermilleNow)}", 12, UiTheme.InkSoft));
        var scene = SpeechArt(Kit.Tex("res://assets/era/vignettes/vignette_reform_agitation.svg"), 114, 72);
        col.AddChild(Ui.Row(scene, Ui.Spacer(4), title, new VSeparator(), Ui.Spacer(4), pledge));
        col.AddChild(Ui.Rule());
    }

    private static Button SpeechButton(string text, Action? onPress = null, bool primary = false)
    {
        var b = new Button { Text = text };
        if (onPress != null) b.Pressed += onPress;
        b.FocusMode = FocusModeEnum.All;
        b.AddThemeFontSizeOverride("font_size", Ui.Scale(13));
        b.AddThemeStyleboxOverride("focus", UiTheme.Box(Colors.Transparent, Palette.Gamboge, 2, 1));
        if (primary)
        {
            b.AddThemeStyleboxOverride("normal", UiTheme.Box(Palette.Prussian, Palette.Prussian, 1, 1, 15, 8));
            b.AddThemeStyleboxOverride("hover", UiTheme.Box(Palette.Prussian.Lightened(.12f), Palette.Prussian, 1, 1, 15, 8));
            b.AddThemeStyleboxOverride("pressed", UiTheme.Box(Palette.Prussian.Darkened(.18f), Palette.Prussian, 1, 1, 15, 8));
            b.AddThemeStyleboxOverride("disabled", UiTheme.Box(Palette.PaperDeep, UiTheme.Rule, 1, 1, 15, 8));
            b.AddThemeColorOverride("font_disabled_color", UiTheme.InkSoft);
            foreach (var key in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
                b.AddThemeColorOverride(key, Palette.PaperLight);
        }
        return b;
    }

    private void Speech(VBoxContainer col, GameSession g, PoliticsSnapshot pol, DebateSnapshot d, ActSnapshot act, DebateSeatSnapshot me)
    {
        if (me.Spoke || me.Abstained || _speaking)
        {
            col.AddChild(Ui.Label(me.Abstained ? "You sit silent." : me.Spoke ? "You have spoken. Waiting for the other members." :
                "The House hears you. The clerk is weighing your speech…", 15, Palette.Prussian));
            if (me.Spoke) ClerkRecord(col, g, pol, d, me);
            Heard(col);
            return;
        }

        // A network speech always goes to the host as text. Only single-player supports the mixed draft + menu.
        var net = g.Net;
        bool textEnabled = net == null || net.CanClassifySpeech;
        bool menuEnabled = net == null || !net.CanClassifySpeech;
        var editor = Ui.Column(7);
        var notes = Ui.Column(6);
        var paper = new PanelContainer { CustomMinimumSize = new Vector2(388, 0) };
        paper.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, UiTheme.Rule, 1, 0, 18, 12));
        paper.AddChild(notes);
        col.AddChild(Ui.Row(editor, Ui.Spacer(10), paper));

        notes.AddChild(Ui.Caps("The Great Debate", 12, Palette.Umber));
        var title = Ui.Italic("The clerk’s notes", 19, Palette.Prussian);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        notes.AddChild(title);
        notes.AddChild(SpeechArt(Kit.Tex("res://assets/ui/png/divider_rule@2x.png"), 0, 11));
        (Label value, Label source) Entry(string name)
        {
            var caption = Ui.Caps(name, 12, Palette.Umber);
            caption.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var source = Ui.Italic("", 12);
            var value = Ui.Label("", 14, UiTheme.Ink, true);
            notes.AddChild(Ui.Row(caption, source));
            notes.AddChild(value);
            notes.AddChild(Ui.Rule());
            return (value, source);
        }
        var addressed = Entry("Addressed");
        var argued = Entry("Argued from");
        var cited = Entry("Cited");
        var advice = Ui.Label("", 13, UiTheme.InkSoft, true);
        notes.AddChild(advice);

        var deliver = SpeechButton("Deliver the speech", Deliver, true);
        var count = Ui.Label("", 12, UiTheme.InkSoft);
        if (textEnabled)
        {
            var box = new TextEdit
            {
                Text = _draft, PlaceholderText = menuEnabled ? "Write in your own words or choose below." : "Mr Speaker, the price of bread in London…",
                WrapMode = TextEdit.LineWrappingMode.Boundary, CustomMinimumSize = new Vector2(0, menuEnabled ? 130 : 215)
            };
            box.AddThemeFontSizeOverride("font_size", Ui.Scale(15));
            box.AddThemeColorOverride("font_color", UiTheme.Ink);
            box.AddThemeColorOverride("font_placeholder_color", UiTheme.InkSoft);
            box.AddThemeColorOverride("caret_color", Palette.Prussian);
            box.AddThemeColorOverride("selection_color", new Color(Palette.Prussian, .22f));
            box.AddThemeStyleboxOverride("normal", UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 1, 12, 10));
            box.AddThemeStyleboxOverride("focus", UiTheme.Box(Colors.Transparent, Palette.Prussian, 2, 1));
            var label = Ui.Label("Your speech", 19, Palette.Prussian);
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var example = SpeechButton("Example");
            var clear = SpeechButton("Clear draft");
            example.Pressed += () => SetDraft("Gentlemen of the counties, hunger breeds riot. Will you make a hungry man pay yet more for his loaf?");
            clear.Pressed += () => SetDraft("");
            editor.AddChild(Ui.Row(label, example, clear));
            editor.AddChild(box);
            var hint = menuEnabled ? "Write freely. Your ticks fill in what the clerk misses." : "The clerk records whom you address, what you argue and any figures you cite.";
            editor.AddChild(Ui.Row(Ui.Label(hint, 12, UiTheme.InkSoft, true), count));
            void FocusDraft()
            {
                if (!GodotObject.IsInstanceValid(box) || !box.IsInsideTree()) return;
                box.GrabFocus();
                int last = box.GetLineCount() - 1;
                box.SetCaretLine(last);
                box.SetCaretColumn(box.GetLine(last).Length);
            }
            void SetDraft(string value)
            {
                box.Text = value;
                _draft = value;
                FocusDraft();
                UpdateDraft();
            }
            void UpdateDraft()
            {
                count.Text = $"{_draft.Length:N0} / {SpeechClerk.MaxChars:N0}";
                example.Disabled = _draft.Length > 0;
                example.TooltipText = example.Disabled ? "Clear your draft to try the example." : "Insert a sample speech.";
                clear.Disabled = _draft.Length == 0;
                RefreshNotes();
            }
            box.TextChanged += () =>
            {
                var text = box.Text;
                if (text.Length > SpeechClerk.MaxChars)
                {
                    int n = SpeechClerk.MaxChars;
                    if (char.IsHighSurrogate(text[n - 1])) n--;
                    SetDraft(text[..n]);
                    return;
                }
                _draft = text;
                UpdateDraft();
            };
            box.FocusEntered += () => _typing = true;
            box.FocusExited += () => { if (!_rebuilding) _typing = false; };
            if (_typing) Callable.From(FocusDraft).CallDeferred();
            if (menuEnabled) SpeechChoices(editor, g, pol, act, RefreshNotes);
            UpdateDraft();
        }
        else
        {
            SpeechChoices(editor, g, pol, act, RefreshNotes);
            RefreshNotes();
        }

        col.AddChild(Ui.Rule());
        var rules = g.Data.Politics;
        var weight = $"A speech can multiply the influence of your money and seats by ×{rules.DebateMin} to ×{rules.DebateMax}."
            + (net == null ? " The House waits while you write." : "");
        var silent = SpeechButton("Stay silent", () => g.Do(new DebateAbstainCommand(g.Tick, g.Me, d.Act)));
        col.AddChild(Ui.Row(Ui.Label(weight, 13, UiTheme.InkSoft, true), silent, deliver));
        Heard(col);

        SpeechLabels? Menu() => menuEnabled ? new SpeechLabels(_addr.ToArray(), _frames.ToArray(),
            _claims.Select(id => _claimById[id]).ToArray(), Array.Empty<string>()) : null;

        void RefreshNotes()
        {
            string draft = textEnabled ? _draft.Trim() : "";
            var words = draft.Length == 0 ? SpeechLabels.Empty : SpeechClerk.Label(g.Sim, d.Act, draft);
            var menu = _addr.Count + _frames.Count + _claims.Count == 0 ? null : Menu();
            // Let the same clerk combine text and choices for both the preview and delivery.
            var labels = menu == null ? words : draft.Length == 0 ? menu : SpeechClerk.Label(g.Sim, d.Act, draft, menu);
            static string Source(int heard, int selected) => heard > 0 ? selected > 0 ? "Draft over choices" : "From draft" : selected > 0 ? "From choices" : "";
            addressed.source.Text = Source(words.Addressees.Length, _addr.Count);
            argued.source.Text = Source(words.Frames.Length, _frames.Count);
            cited.source.Text = Source(words.Claims.Length, _claims.Count);
            addressed.value.Text = Factions(pol, labels);
            argued.value.Text = Arguments(g, labels);
            cited.value.Text = labels.Claims.Length == 0 ? "—" : string.Join(" · ", labels.Claims.Select(c => Describe(g, c)));
            var warnings = Warnings(labels);
            advice.Text = warnings.Length > 0 ? warnings : "The House checks figures at the division. A false claim can weaken your case.";
            deliver.Disabled = draft.Length == 0 && (!menuEnabled || _addr.Count == 0);
            deliver.TooltipText = deliver.Disabled ? menuEnabled ? "Write a speech or address at least one faction." : "Write a speech to deliver it." : "";
        }

        void Deliver()
        {
            string draft = textEnabled ? _draft.Trim() : "";
            if (draft.Length == 0 && (!menuEnabled || _addr.Count == 0)) return;
            _typing = false;
            if (net is { CanClassifySpeech: true })
            {
                _speaking = true;
                net.Speak(draft);
                Rebuild();
                return;
            }
            var menu = Menu()!;
            var labels = draft.Length == 0 ? menu : SpeechClerk.Label(g.Sim, d.Act, draft, menu);
            var hash = draft.Length == 0 ? "menu:" + string.Join("|", _addr.Concat(_frames).Concat(_claims)) : LockstepPeer.SpeechHash(draft);
            g.Do(new DebateSpeechCommand(g.Tick, g.Me, d.Act, hash, labels));
        }
    }

    private void SpeechChoices(VBoxContainer editor, GameSession g, PoliticsSnapshot pol, ActSnapshot act, Action changed)
    {
        var tabs = new TabContainer { UseHiddenTabsForMinSize = false };
        tabs.AddThemeFontSizeOverride("font_size", Ui.Scale(13));
        editor.AddChild(tabs);
        var addresses = Ui.Column(2);
        addresses.Name = "Address";
        var arguments = Ui.Column(2);
        arguments.Name = "Argue from";
        var facts = Ui.Column(2);
        facts.Name = "Cite";
        tabs.AddChild(addresses);
        tabs.AddChild(arguments);
        tabs.AddChild(facts);
        tabs.CurrentTab = _speechTab;
        tabs.TabChanged += index => _speechTab = (int)index;

        var claimChoices = new System.Collections.Generic.List<CheckBox>();
        void MarkChoices()
        {
            static string Caption(string name, int count) => count == 0 ? name : $"{name} · {count}";
            tabs.SetTabTitle(0, Caption("Address", _addr.Count));
            tabs.SetTabTitle(1, Caption("Argue from", _frames.Count));
            tabs.SetTabTitle(2, Caption("Cite", _claims.Count));
            foreach (var c in claimChoices) c.Disabled = !c.ButtonPressed && _claims.Count >= g.Data.Politics.MaxClaims;
        }
        void Changed() { MarkChoices(); changed(); }

        var factions = new GridContainer { Columns = 2 };
        addresses.AddChild(factions);
        foreach (var f in pol.Factions)
        {
            var stake = act.Stakes.First(s => s.Faction == f.Id).Permille;
            string lean = stake > 150 ? "Aye" : stake < -150 ? "No" : "Open";
            var choice = Check(f.Name, _addr, f.Id, CaresAbout(g, f.Id), changed: Changed);
            choice.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var share = Ui.Label($"{ParliamentPanel.Pct(f.SeatsPermille)} · {lean}", 12, UiTheme.InkSoft);
            share.MouseFilter = MouseFilterEnum.Pass;
            share.TooltipText = "Seat share and likely vote";
            var row = Ui.Row(choice, share);
            row.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            factions.AddChild(row);
        }
        var frames = new GridContainer { Columns = 2 };
        arguments.AddChild(frames);
        foreach (var frame in pol.Frames)
            frames.AddChild(Check(frame.Name, _frames, frame.Id, changed: Changed));
        _claimById.Clear();
        facts.AddChild(Ui.Label($"Choose up to {g.Data.Politics.MaxClaims} facts from the record.", 12, UiTheme.InkSoft));
        foreach (var (id, text, claim) in Facts(g, pol, act))
        {
            _claimById[id] = claim;
            var choice = Check(text, _claims, id, null, g.Data.Politics.MaxClaims, Changed);
            claimChoices.Add(choice);
            facts.AddChild(choice);
        }
        MarkChoices();
    }

    private static string Factions(PoliticsSnapshot pol, SpeechLabels labels) =>
        labels.Addressees.Length == 0 ? "—" : string.Join(" · ", labels.Addressees.Select(id => pol.Factions.FirstOrDefault(f => f.Id == id)?.Name ?? id));

    private static string Arguments(GameSession g, SpeechLabels labels) =>
        labels.Frames.Length == 0 ? "—" : string.Join(" · ", labels.Frames.Select(id => g.Data.Politics.Frames.FirstOrDefault(f => f.Id == id)?.Name ?? id));

    private static string Warnings(SpeechLabels labels) => string.Join(" ", labels.Flags.Select(flag => flag switch
    {
        "manipulation" => "The clerk struck out an appeal to himself.",
        "anachronism" => "Members laughed at a reference to things not yet known.",
        "off_topic" => "The clerk could find no argument relevant to the debate.",
        _ => ""
    })).Trim();

    // Speeches are sealed until rebuttal. During the wait use only our own accepted command.
    private static void ClerkRecord(VBoxContainer col, GameSession g, PoliticsSnapshot pol, DebateSnapshot d, DebateSeatSnapshot me)
    {
        var labels = me.Speech ?? g.Sim.CommandLog.OfType<DebateSpeechCommand>()
            .LastOrDefault(c => c.Tick >= d.OpenedTick && c.Act == d.Act && c.Firm == g.Me)?.Labels;
        if (labels == null) return;
        var minutes = Ui.Column(4);
        minutes.AddChild(Ui.Caps("The clerk’s record", 12, Palette.Umber));
        minutes.AddChild(Ui.Label($"Addressed   {Factions(pol, labels)}     /     Argued from   {Arguments(g, labels)}", 14, UiTheme.Ink, true));
        if (labels.Claims.Length > 0)
            minutes.AddChild(Ui.Label("Cited   " + string.Join(" · ", labels.Claims.Select(c => Describe(g, c))) + "   (checked at the division)", 13, UiTheme.InkSoft, true));
        string warnings = Warnings(labels);
        if (warnings.Length > 0) minutes.AddChild(Ui.Italic(warnings, 13, Palette.Umber, true));
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.Paper, Palette.PaperEdge, 1, 1, 12, 10));
        panel.AddChild(minutes);
        col.AddChild(panel);
    }
}
