using System;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Dynasty;

namespace IRGuild.Client;

public partial class Main
{
    // A temporary right-hand page. Recruitment never changes the selected town or plot.
    private sealed record HiringPage(string City, string? Works, Action? Return);
    private HiringPage? _hiring;
    private ExperienceSnapshot? _shownPool;
    private (HireExpertCommand Command, int LogStart, long LastId)? _waitingForHire;
    private string? _hireError;
    private bool _managersOpen, _showPayroll;
    private long? _assignExpert, _dismissExpert;

    private static string TradeName(ExperienceSnapshot x, string id) =>
        x.Industries.FirstOrDefault(i => i.Id == id)?.Name ?? id;
    private static string ManagerSkill(long amount) => (amount / 1000m).ToString("0.00", CultureInfo.InvariantCulture);
    private static Button ManagerButton(string text, Action run, string? tip = null)
    {
        var button = Ui.Button(text, run, tip);
        button.FocusMode = FocusModeEnum.All;
        return button;
    }

    private void ClearHiring()
    {
        _hiring = null;
        _shownPool = null;
        _hireError = null;
    }

    private void OpenHiring(string city, string? buildingType = null, Action? returnToPlot = null)
    {
        if (_game?.Experience == null) return;
        _hireError = null;
        _hiring = new HiringPage(city, buildingType, returnToPlot);
        DrawHiring();
    }

    private void HiringBack()
    {
        var back = _hiring?.Return;
        ClearHiring();
        if (back == null) ShowCardTabs();
        else back();
    }

    private void RequestHire(ExpertPoolSnapshot offer)
    {
        if (_waitingForHire != null || _game?.Experience is not { } x || _hiring == null) return;
        var g = _game;
        if (!x.Pool.Contains(offer)) { DrawHiring(); return; }
        var cmd = new HireExpertCommand(g.Tick, g.Me, offer.City, offer.Industry, offer.Tier);
        _waitingForHire = (cmd, g.Sim.CommandLog.Count, x.Experts.Select(e => e.Id).DefaultIfEmpty(-1).Max());
        _hireError = null;
        g.Do(cmd);
        if (_hiring != null && _waitingForHire != null) DrawHiring();
    }

    // Wait for the host's actual result. A second player may have filled the last vacancy.
    private void RefreshHiring(GameSession g)
    {
        if (g.Experience is not { } x) return;
        if (_waitingForHire is { } wait)
        {
            var c = wait.Command;
            bool hired = x.Experts.Any(e => e.Id > wait.LastId && e.City == c.City && e.Industry == c.Industry && e.Tier == c.Tier);
            if (!hired && g.Net != null && !g.Sim.CommandLog.Skip(wait.LogStart).Any(a => a is HireExpertCommand h && h == (c with { Tick = h.Tick }))) return;
            _waitingForHire = null;
            if (_hiring == null) return;
            if (hired)
            {
                if (_hiring.Return != null) HiringBack();
                else OpenManagers();
                return;
            }
            _shownPool = null;
            _hireError = "The appointment fell through. Check the remaining candidates.";
        }
        if (_hiring != null && (_shownPool == null || !_shownPool.Pool.SequenceEqual(x.Pool) || !_shownPool.Experts.SequenceEqual(x.Experts)))
            DrawHiring();
    }

    private void DrawHiring()
    {
        if (_game?.Experience is not { } x || _hiring is not { } page) return;
        var g = _game;
        _shownPool = x;
        var gate = page.Works == null ? null : g.BuildGate(page.Works);
        bool Eligible(ExpertPoolSnapshot p) => gate == null ||
            (p.Industry == gate.Industry && p.KnowHowPermille >= gate.NeedPermille);
        var towns = g.Snap.Cities.Where(c => !c.Abroad || c.Id == page.City || x.Pool.Any(p => p.City == c.Id))
            .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        var content = Ui.Column(12);
        var back = ManagerButton(page.Works == null ? page.Return == null ? "‹ Industry" : "‹ Managers" : $"‹ {BuildingName(page.Works)}", HiringBack);
        back.ClipText = true;
        back.CustomMinimumSize = new Vector2(Math.Min(270, 42 + back.Text.Length * 12), 0);
        var location = _buildSite is { } plot ? $"{g.City(plot.City).Name} · {plot.Plot.Replace('-', ' ')}" : g.City(_city).Name;
        content.AddChild(Ui.Row(back, Ui.Label(location, 15, Palette.Prussian, true)));
        var heading = Ui.Label("Hire a manager", 26, null, true);
        Ui.UseDisplayFont(heading);
        var engraving = new TextureRect { Texture = Tex($"res://assets/ui/towns/{page.City}.svg"),
            CustomMinimumSize = new Vector2(185, 60), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        content.AddChild(Ui.Row(heading, engraving));
        if (gate != null)
        {
            var need = Ui.Column(7);
            need.AddChild(Ui.Row(TierMark(gate.Tier), Ui.Label(BuildingName(gate.BuildingType), 18, null, true)));
            need.AddChild(Ui.Row(Ui.Label(TradeName(x, gate.Industry), 15, null, true),
                Ui.Label(ManagerSkill(gate.NeedPermille) + " required", 15, Palette.Prussian)));
            var panel = new PanelContainer();
            panel.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 0, 12, 10));
            panel.AddChild(need);
            content.AddChild(panel);
        }
        var city = new OptionButton { AccessibilityName = "Recruitment town", SizeFlagsHorizontal = SizeFlags.ExpandFill,
            FitToLongestItem = false, ClipText = true };
        foreach (var t in towns)
        {
            int count = x.Pool.Where(p => p.City == t.Id && Eligible(p)).Sum(p => p.Available);
            city.AddItem($"{t.Name}   ·   {count} {(gate == null ? "available" : "qualified")}");
        }
        city.Selected = towns.FindIndex(c => c.Id == page.City);
        city.Disabled = _waitingForHire != null;
        city.ItemSelected += i => OpenHiring(towns[(int)i].Id, page.Works, page.Return);
        content.AddChild(Ui.Row(Ui.Label("Hire from"), city));
        var local = x.Pool.Where(p => p.City == page.City).OrderByDescending(Eligible)
            .ThenBy(p => TradeName(x, p.Industry)).ThenByDescending(p => p.Tier).ToList();
        if (!local.Any(Eligible))
        {
            var alternative = towns.FirstOrDefault(t => x.Pool.Any(p => p.City == t.Id && Eligible(p)));
            if (local.Count == 0)
                content.AddChild(Ui.Label($"Nobody in {g.City(page.City).Name} has run such works yet. Someone must pioneer the trade here first.", 15, UiTheme.InkSoft, true));
            if (alternative != null)
                content.AddChild(ManagerButton($"See candidates in {alternative.Name} ›",
                    () => OpenHiring(alternative.Id, page.Works, page.Return)));
            else if (gate != null)
                content.AddChild(Ui.Label("No qualified manager in any town yet.", 15, Palette.Umber, true));
        }
        if (local.Count > 0)
        {
            var grid = new GridContainer { Columns = 5, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            grid.AddThemeConstantOverride("h_separation", 12);
            grid.AddThemeConstantOverride("v_separation", 14);
            foreach (var title in new[] { "Trade", "Skill", "Free", "Pay / mo", "" }) grid.AddChild(Ui.Caps(title));
            foreach (var p in local)
            {
                var name = TradeName(x, p.Industry);
                var trade = Ui.Row(TierMark(p.Tier), Ui.Label(name, 15, null, true));
                trade.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                grid.AddChild(trade);
                foreach (var value in new[] { ManagerSkill(p.KnowHowPermille), p.Available.ToString(), Ui.Money(p.SalaryPerMonthFarthings) })
                {
                    var number = Ui.Label(value);
                    number.HorizontalAlignment = HorizontalAlignment.Right;
                    grid.AddChild(number);
                }
                if (Eligible(p))
                {
                    var hire = ManagerButton("Hire", () => RequestHire(p), $"Hire for {Ui.Money(p.SalaryPerMonthFarthings)} per month");
                    hire.AccessibilityName = $"Hire a tier {p.Tier} manager for {name}";
                    hire.Disabled = _waitingForHire != null;
                    hire.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                    grid.AddChild(hire);
                }
                else grid.AddChild(Ui.Label(p.Industry == gate!.Industry ? $"Below {ManagerSkill(gate.NeedPermille)}" : "Other trade", 12, Palette.InkSoft));
            }
            content.AddChild(grid);
        }
        if (_waitingForHire != null || _hireError != null)
            content.AddChild(Ui.Label(_hireError ?? "Waiting for the host…", 14, Palette.Umber, true));
        content.AddChild(Ui.Rule());
        content.AddChild(Ui.Label("Pay starts on hiring, even while a manager waits for a works.", 14, Palette.InkSoft, true));
        var payroll = ManagerButton("Your managers ›", OpenManagers);
        payroll.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        content.AddChild(payroll);
        var scroll = Ui.Scroll(Ui.Pad(content, 10));
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever;
        scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Reserve;
        ShowBuildCard(scroll);
    }

    private void OpenManagers()
    {
        _managersOpen = _showPayroll = true;
        _dismissExpert = _assignExpert = null;
        SelectPage(1);
    }

    private void AddManagers(GameSession g)
    {
        if (g.Experience is not { } x) return;
        _firmBody.AddChild(Ui.Rule());
        var head = ManagerButton("", () =>
        {
            _managersOpen = !_managersOpen;
            _assignExpert = _dismissExpert = null;
            RefreshFirm();
        });
        head.AccessibilityName = $"Managers, {x.Experts.Count} hired";
        var summary = Ui.Row(Ui.Heading("Managers"),
            Ui.Label(x.Experts.Count == 0 ? "None hired" : $"{x.Experts.Count} hired", 14, UiTheme.InkSoft, true));
        if (x.Experts.Count > 0) summary.AddChild(Ui.Label($"{Ui.Money(x.Experts.Sum(e => e.SalaryPerMonthFarthings))} / mo"));
        summary.AddChild(Ui.Label(_managersOpen ? "▾" : "▸"));
        foreach (var child in summary.GetChildren().OfType<Control>()) child.MouseFilter = MouseFilterEnum.Ignore;
        var inset = Ui.Pad(summary, 8);
        head.CustomMinimumSize = new Vector2(0, 53);
        summary.MouseFilter = inset.MouseFilter = MouseFilterEnum.Ignore;
        head.AddChild(inset);
        inset.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _firmBody.AddChild(head);
        if (_showPayroll && _firmBody.GetParent().GetParent() is ScrollContainer scroll)
        {
            // A confirmed hire can switch tabs and redraw Firm twice in the same frame.
            // Scroll only after the surviving row and the scroll range have both settled.
            void Reveal()
            {
                if (!IsInstanceValid(head) || !head.IsVisibleInTree() || !_showPayroll) return;
                _showPayroll = false;
                scroll.ScrollVertical = (int)head.Position.Y;
            }
            GetTree().Connect(SceneTree.SignalName.ProcessFrame, Callable.From(Reveal), (uint)ConnectFlags.OneShot);
        }
        if (!_managersOpen) return;
        if (x.Experts.Count == 0)
        {
            _firmBody.AddChild(ManagerButton("Hire a manager ›", () => OpenHiring(_city, null, OpenManagers)));
            return;
        }
        foreach (var expert in x.Experts.OrderBy(e => e.Id))
        {
            var paper = new PanelContainer();
            paper.AddThemeStyleboxOverride("panel", UiTheme.Box(Palette.PaperLight, Palette.PaperEdge, 1, 0, 12, 10));
            var rows = Ui.Column(8);
            paper.AddChild(rows);
            _firmBody.AddChild(paper);
            rows.AddChild(Ui.Row(TierMark(expert.Tier), Ui.Label(TradeName(x, expert.Industry), 17, null, true),
                Ui.Label(ManagerSkill(expert.KnowHowPermille), 16, Palette.Prussian)));
            rows.AddChild(Ui.Row(Ui.Label($"{g.City(expert.City).Name} · Hired {expert.HiredYear}", 14, Palette.InkSoft, true),
                Ui.Label($"{Ui.Money(expert.SalaryPerMonthFarthings)} / mo")));
            string Describe(BuildingSnapshot b) => $"{BuildingName(b.Type)} · {g.City(b.City).Name} · {b.Plot.Replace('-', ' ')}";
            var current = g.Snap.Buildings.FirstOrDefault(b => b.Id == expert.Building && b.Firm == g.Me);
            rows.AddChild(Ui.Label(current == null ? "Waiting for a works" : Describe(current), 15, null, true));
            var actions = Ui.Row(
                ManagerButton("Put in charge of…", () =>
                {
                    _dismissExpert = null;
                    _assignExpert = _assignExpert == expert.Id ? null : expert.Id;
                    RefreshFirm();
                }),
                ManagerButton("Let go", () => { _assignExpert = null; _dismissExpert = expert.Id; RefreshFirm(); }));
            rows.AddChild(actions);
            if (_dismissExpert == expert.Id)
            {
                rows.AddChild(Ui.Rule());
                rows.AddChild(Ui.Label(current == null ? "Release this manager?" : $"Release the manager of {Describe(current)}?", 15, null, true));
                rows.AddChild(Ui.Row(ManagerButton("Keep", () => { _dismissExpert = null; RefreshFirm(); }),
                    ManagerButton("Let go", () =>
                    {
                        _dismissExpert = null;
                        g.Do(new ReleaseExpertCommand(g.Tick, g.Me, expert.Id));
                    })));
            }
            if (_assignExpert != expert.Id) continue;
            rows.AddChild(Ui.Rule());
            void Assign(long id)
            {
                _assignExpert = null;
                g.Do(new PlaceExpertCommand(g.Tick, g.Me, expert.Id, id));
            }
            var choices = g.Snap.Buildings.Where(b => b.Firm == g.Me && b.Id != expert.Building &&
                g.BuildGate(b.Type)?.Industry == expert.Industry).ToList();
            if (choices.Count == 0) rows.AddChild(Ui.Label("No other works in this trade.", 14, UiTheme.InkSoft));
            foreach (var b in choices)
            {
                bool occupied = x.Experts.Any(e => e.Building == b.Id);
                var pick = ManagerButton(Describe(b) + (occupied ? " · replace manager" : ""), () => Assign(b.Id));
                pick.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                pick.Alignment = HorizontalAlignment.Left;
                rows.AddChild(pick);
            }
            if (current != null)
                rows.AddChild(ManagerButton("Take off this works", () => Assign(-1), "Keep the manager on the payroll for a new works."));
        }
    }
}
