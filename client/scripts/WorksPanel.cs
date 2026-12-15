using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim;
using IRGuild.Sim.Commands;

namespace IRGuild.Client;

/// <summary>House book. Staffing is a local plan until the player applies it. All other orders act directly.</summary>
public partial class Main
{
    private long _worksPanelOpen = -1;
    private int? _staffPlan;
    private int? _focusStaff;
    private long _revealWorks = -1;

    private void SelectWorks(long id)
    {
        if (_worksPanelOpen != id) _staffPlan = null;
        _focusStaff = null;
        _revealWorks = id < 0 ? _worksPanelOpen : id;
        _worksPanelOpen = id;
    }

    private void RefreshWorksPanel()
    {
        if (_tabs.CurrentTab == 0 && _townTab == "works") RefreshCity();
        else RefreshFirm();
    }

    private bool CollapseWorks()
    {
        if (_worksPanelOpen < 0) return false;
        if (_tabs.CurrentTab == 0 && !_game!.Snap.Buildings.Any(b => b.Id == _worksPanelOpen && b.City == _city)) return false;
        SelectWorks(-1);
        RefreshWorksPanel();
        return true;
    }

    private void AddWorksPanel(Container parent, string? city = null)
    {
        var g = _game!;
        var p = g.Player;
        var mine = g.Snap.Buildings.Where(b => b.Firm == g.Me && (city == null || b.City == city)).ToList();
        // Visiting another town must not discard a pending staffing preview in the global book.
        if (_worksPanelOpen >= 0 && !g.Snap.Buildings.Any(b => b.Firm == g.Me && b.Id == _worksPanelOpen)) SelectWorks(-1);
        long total = city == null && p.WorksBridge is { } bridge ? bridge.WorksProfit : mine.Sum(b => b.ProfitLastMonth);
        var head = Ui.Row(Ui.Caps($"Works · {mine.Count}", 13, Palette.Prussian),
            new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (city == null && p.SpanOfControl > 0)
            head.AddChild(Kit.Label($"Span {p.Establishments}/{p.SpanOfControl}", Kit.Italic, 18, Palette.InkSoft));
        parent.AddChild(head);
        if (mine.Count == 0)
        {
            var empty = city != null ? "You own no works here." : "No works yet. Select a town on the map to compare building sites.";
            parent.AddChild(Ui.Label(empty, 14, UiTheme.InkSoft, true));
        }
        var list = Ui.Column(3);
        parent.AddChild(list);
        string view = "firm-works:" + city;
        if (_revealWorks >= 0 && mine.FirstOrDefault(b => b.Id == _revealWorks) is { } picked)
            g.Sectors.Reveal(view, g.Sectors.Works(picked.Type).Sector);
        foreach (var (rows, b) in g.Sectors.Buildings(list, view, mine, b => g.Sectors.Works(b.Type)))
            rows.AddChild(WorksPanelRow(b, city != null));
        if (mine.Count > 0)
        {
            bool closed = mine.Any(b => b.RecentAccounts is { Count: > 0 });
            var totalRow = Ui.Row(Kit.Label("Works, at quoted prices", Kit.Serif, 18, Palette.InkSoft, true),
                Kit.Label(closed ? Signed(total) : "—", Kit.Bold, 20, closed ? Ui.ProfitColor(total) : Palette.InkSoft));
            totalRow.TooltipText = QuotedHint;
            totalRow.MouseFilter = MouseFilterEnum.Pass;
            parent.AddChild(totalRow);
        }
    }

    private static long StaffedCapacity(BuildingSnapshot b, int percent) => b.CapacityPerMonth * percent / 100;

    private string WorksState(BuildingSnapshot b)
    {
        if (b.StaffPercent == 0) return "Stood down";
        if (b.Status == "Unstaffed") return "Awaiting shift";
        if (b.Status == "NoInputs")
        {
            var g = _game!;
            foreach (var i in RecipeOf(b).Inputs)
            {
                var gd = g.Data.Goods[i.Good];
                if (g.Holding(b.City, gd.Id) < i.Quantity) return $"Short of {gd.Name.ToLowerInvariant()}";
            }
            return "Idle last shift";
        }
        if (b.Status == "Working" && b.BuiltTick > 0 && GameClock.MonthIndex(b.BuiltTick) == GameClock.MonthIndex(_game!.Tick))
            return "New";
        return b.Status == "NoCash" ? "Out of credit" : StatusText(b);
    }

    private static string PlotKindText(string plot)
    {
        if (string.IsNullOrEmpty(plot)) return "";
        int dash = plot.LastIndexOf('-');
        string kind = dash > 0 && plot[(dash + 1)..].All(char.IsDigit) ? plot[..dash] : plot;
        return kind.Replace('_', ' ').Replace('-', ' ');
    }

    private LinkButton WorksTownLink(BuildingSnapshot b, bool compact)
    {
        string town = _game!.City(b.City).Name;
        var link = new LinkButton
        {
            Text = town + " ›",
            MouseFilter = MouseFilterEnum.Stop,
            FocusMode = FocusModeEnum.All,
            MouseDefaultCursorShape = CursorShape.PointingHand,
            SizeFlagsHorizontal = compact ? SizeFlags.ShrinkEnd : SizeFlags.ShrinkBegin,
            TooltipText = $"Open your works in {town}",
            AccessibilityName = $"Show {BuildingName(b.Type)} in {town}"
        };
        link.AddThemeFontOverride("font", Kit.Serif);
        link.AddThemeFontSizeOverride("font_size", Kit.Px(19));
        link.AddThemeColorOverride("font_color", Palette.Prussian);
        link.Pressed += () => OpenWorksTown(b);
        return link;
    }

    private Control WorksPanelRow(BuildingSnapshot b, bool local)
    {
        var g = _game!;
        bool open = _worksPanelOpen == b.Id;
        var card = new PanelContainer();
        var edge = UiTheme.Box(Palette.PaperLight, open ? Palette.Prussian : Palette.PaperEdge, 1, 0, 12, 7);
        if (open) edge.BorderWidthLeft = 4;
        card.AddThemeStyleboxOverride("panel", edge);
        var col = Ui.Column(6);
        card.AddChild(col);

        var row = Ui.Row();
        row.MouseFilter = MouseFilterEnum.Stop;
        row.MouseDefaultCursorShape = CursorShape.PointingHand;
        row.FocusMode = FocusModeEnum.All;
        row.AccessibilityName = $"{BuildingName(b.Type)}, {g.City(b.City).Name}, {WorksState(b)}, {b.StaffPercent}% staffed";
        row.TooltipText = g.City(b.City).Name + " · " + PlotKindText(b.Plot) + "\n" + OutputText(g.Data, b);
        row.AddChild(new TextureRect
        {
            Texture = CityView.Icon(b.Type),
            CustomMinimumSize = open ? new Vector2(90, 66) : new Vector2(54, 42),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore
        });
        var names = Ui.Column(1);
        names.MouseFilter = MouseFilterEnum.Ignore;
        var method = TechOf(b.Method);
        string methodName = method?.Name ?? "Original method";
        if (method?.Obsolete == true) methodName += " · obsolete";
        string state = WorksState(b);
        if (b.StaffPercent is > 0 and < 100) state += $" · {b.StaffPercent}% staffed";
        if (open)
        {
            var place = Ui.Row();
            place.MouseFilter = MouseFilterEnum.Ignore;
            if (!local) place.AddChild(WorksTownLink(b, false));
            string site = local && b.Plot.Length > 0 ? b.Plot.Replace('-', ' ').ToUpperInvariant() + " · " : "";
            place.AddChild(Kit.Label($"{site}SIZE {b.Level}", Kit.Caps, 16, Palette.Prussian, true));
            names.AddChild(place);
        }
        names.AddChild(Kit.Label(BuildingName(b.Type) + (!open && b.Level > 1 ? $" ×{b.Level}" : ""),
            Kit.Bold, open ? 29 : 23, Palette.Ink, true));
        names.AddChild(Kit.Label(open ? methodName : $"{state} · {methodName}", open ? Kit.Serif : Kit.Sans,
            open ? 20 : 18, open || b.StaffPercent == 0 ? Palette.InkSoft : Palette.Ink, true));
        row.AddChild(names);
        var money = Ui.Column(1);
        money.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        money.MouseFilter = MouseFilterEnum.Ignore;
        void Right(Label label)
        {
            label.HorizontalAlignment = HorizontalAlignment.Right;
            money.AddChild(label);
        }
        var last = b.RecentAccounts?.LastOrDefault();
        if (open) Right(Kit.Label("LAST MONTH", Kit.Caps, 16, Palette.InkSoft));
        var profit = Kit.Label(last == null ? "—" : Signed(last.Profit), Kit.Bold, open ? 28 : 21,
            last == null ? Palette.InkSoft : Ui.ProfitColor(last.Profit));
        Right(profit);
        row.TooltipText += last == null ? "\nNo closed month yet." : "\nOutput is valued at local prices. Cash arrives when goods sell.";
        if (open)
        {
            var status = Kit.Label(state, Kit.Sans, 16, Palette.Prussian, true);
            status.CustomMinimumSize = new Vector2(144, 0);
            Right(status);
        }
        else if (!local) money.AddChild(WorksTownLink(b, true));
        else if (b.Plot.Length > 0) Right(Kit.Label(b.Plot.Replace('-', ' '), Kit.Sans, 16, Palette.InkSoft));
        row.AddChild(money);
        row.AddChild(Kit.Label(open ? "⌄" : "›", Kit.Serif, 23, Palette.Prussian));
        row.FocusEntered += row.QueueRedraw;
        row.FocusExited += row.QueueRedraw;
        row.Draw += () =>
        {
            if (row.HasFocus()) row.DrawRect(new Rect2(Vector2.Zero, row.Size), Palette.Prussian, false, 2);
        };
        row.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
                && !(e.IsActionPressed("ui_accept") && !e.IsEcho())) return;
            row.AcceptEvent();
            SelectWorks(open ? -1 : b.Id);
            RefreshWorksPanel();
        };
        col.AddChild(row);
        var risks = WorksWarnings(b).ToList();
        if (open)
        {
            foreach (var risk in risks) col.AddChild(WarningSlip(risk));
            col.AddChild(WorksPlan(b));
        }
        else if (risks.Count > 0)
        {
            var alert = WorksAction("Warning · " + risks[0].Reason + "  ›", () => { SelectWorks(b.Id); RefreshWorksPanel(); }, risks[0].Detail);
            alert.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            alert.AddThemeColorOverride("font_color", new Color("653910"));
            alert.Alignment = HorizontalAlignment.Left;
            col.AddChild(alert);
        }
        if (b.Id == _revealWorks)
        {
            _revealWorks = -1;
            RevealWorksRow(row);
        }
        return card;
    }

    // Wait for the nested containers to lay out. Only scroll for an explicit selection, never on a clock tick.
    private async void RevealWorksRow(Control row)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!GodotObject.IsInstanceValid(row) || !row.IsVisibleInTree()) return;
        row.GrabFocus();
        for (Node? n = row.GetParent(); n != null; n = n.GetParent())
        {
            if (n is not ScrollContainer sc) continue;
            sc.ScrollVertical += (int)(row.GlobalPosition.Y - sc.GlobalPosition.Y) - 12;
            break;
        }
    }

    private static Button WorksAction(string label, Action go, string? tip = null, bool disabled = false, bool primary = false)
    {
        var btn = Ui.Button(label, go, tip, disabled);
        btn.FocusMode = FocusModeEnum.All;
        if (primary)
        {
            btn.AddThemeStyleboxOverride("normal", UiTheme.Box(Palette.Prussian, Palette.Prussian, 1, 0, 10, 6));
            btn.AddThemeStyleboxOverride("hover", UiTheme.Box(Palette.Ink, Palette.Ink, 1, 0, 10, 6));
            btn.AddThemeColorOverride("font_color", Palette.PaperLight);
            btn.AddThemeColorOverride("font_focus_color", Palette.PaperLight);
            btn.AddThemeColorOverride("font_pressed_color", Palette.PaperLight);
            btn.AddThemeColorOverride("font_hover_color", Palette.PaperLight);
        }
        return btn;
    }

    // Keep each house's disclosure preferences through weekly and command refreshes, never across campaigns.
    private sealed class WorksFolds
    {
        public readonly HashSet<long> CostsClosed = new();
        public readonly HashSet<long> PlantOpen = new();
    }
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameSession, WorksFolds> _worksFolds = new();

    private static Control WorksPaper(Control inside, Color? paper = null)
    {
        var box = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        box.AddThemeStyleboxOverride("panel", UiTheme.Box(paper ?? Palette.PaperLight, Palette.PaperEdge, 1, 0, 11, 7));
        box.AddChild(inside);
        return box;
    }

    private static Control WorksPair(Control left, Control right)
    {
        var pair = Ui.Row(WorksPaper(left), WorksPaper(right, Palette.Paper));
        pair.AddThemeConstantOverride("separation", -1);
        return pair;
    }

    private static HBoxContainer WorksHeading(string title, string note, bool caps = false)
    {
        var line = Ui.Rule();
        line.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        line.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return Ui.Row(Kit.Label(title, Kit.Bold, 22, Palette.Prussian), line,
            Kit.Label(caps ? note.ToUpperInvariant() : note, caps ? Kit.Caps : Kit.Serif, caps ? 16 : 19, Palette.InkSoft));
    }

    // Toggle only the sheet below this line. Never replace the scroll container on a disclosure click.
    private static void WorksDisclosure(VBoxContainer parent, string title, string note, Control sheet,
        HashSet<long> overrides, long id, bool defaultOpen)
    {
        var head = WorksHeading(title, note);
        var arrow = Kit.Label("", Kit.Serif, 21, Palette.Prussian);
        head.AddChild(arrow);
        head.FocusMode = FocusModeEnum.All;
        head.MouseFilter = MouseFilterEnum.Stop;
        head.MouseDefaultCursorShape = CursorShape.PointingHand;
        head.CustomMinimumSize = new Vector2(0, 32);
        foreach (Control child in head.GetChildren()) child.MouseFilter = MouseFilterEnum.Ignore;
        void Display()
        {
            sheet.Visible = defaultOpen != overrides.Contains(id);
            arrow.Text = sheet.Visible ? "▾" : "›";
            head.AccessibilityName = $"{title}, {note}, {(sheet.Visible ? "expanded" : "collapsed")}";
        }
        head.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
                && !(e.IsActionPressed("ui_accept") && !e.IsEcho())) return;
            head.AcceptEvent();
            if (!overrides.Add(id)) overrides.Remove(id);
            Display();
        };
        head.FocusEntered += head.QueueRedraw;
        head.FocusExited += head.QueueRedraw;
        head.Draw += () =>
        {
            if (head.HasFocus()) head.DrawRect(new Rect2(Vector2.Zero, head.Size), Palette.Prussian, false, 2);
        };
        Display();
        if (Whistle.On && defaultOpen)
        {
            foreach (var node in head.GetChildren())
            {
                if (node is Label caption) caption.AddThemeColorOverride("font_color", node == head.GetChild(0) ? Whistle.Cream : Whistle.Gold);
                if (node is HSeparator rule) rule.Modulate = new Color(1,1,1,.1f);
            }
            var band = new PanelContainer();
            band.AddThemeStyleboxOverride("panel", UiTheme.Box(Whistle.Black, Whistle.Black, 0, 0, 9, 0));
            band.AddChild(head);
            parent.AddChild(band);
        }
        else parent.AddChild(head);
        parent.AddChild(sheet);
    }

    private static void WorksFact(VBoxContainer box, string name, string value, bool bold = false, Color? color = null,
        Action? open = null, string? tip = null)
    {
        var caption = Kit.Label(name, bold ? Kit.Bold : Kit.Sans, 18, bold ? Palette.Ink : Palette.InkSoft, true);
        var row = Ui.Row(caption);
        row.CustomMinimumSize = new Vector2(0, 25);
        row.Draw += () => row.DrawLine(Vector2.Zero, new Vector2(row.Size.X, 0), new Color(Palette.PaperEdge, .5f));
        if (open != null)
        {
            var link = new LinkButton { Text = value, FocusMode = FocusModeEnum.All, TooltipText = tip ?? name,
                AccessibilityName = $"{tip ?? name}, {value}", SizeFlagsVertical = SizeFlags.ShrinkCenter };
            link.AddThemeFontOverride("font", Kit.Sans);
            link.AddThemeFontSizeOverride("font_size", Kit.Px(19));
            link.AddThemeColorOverride("font_color", Palette.Prussian);
            link.Pressed += open;
            row.AddChild(link);
        }
        else
        {
            var amount = Kit.Label(value, bold ? Kit.Bold : Kit.Sans, bold ? 20 : 19, color ?? Palette.Ink);
            amount.HorizontalAlignment = HorizontalAlignment.Right;
            row.AddChild(amount);
            if (tip != null) { row.TooltipText = tip; row.MouseFilter = MouseFilterEnum.Pass; }
        }
        box.AddChild(row);
    }

    private void WorksCosts(VBoxContainer col, BuildingSnapshot b, WorksFolds folds)
    {
        if (b.RecentAccounts?.LastOrDefault() is not { } last)
        {
            col.AddChild(WorksHeading("Cost breakdown", "No closed month yet"));
            return;
        }
        var costs = Ui.Column(2);
        var result = Ui.Column(2);
        var inputs = RecipeOf(b).Inputs;
        long total = last.Inputs + last.Wages + last.Running;
        WorksFact(costs, inputs.Length == 1 ? _game!.Data.Goods[inputs[0].Good].Name : "Materials", Ui.Money(last.Inputs));
        WorksFact(costs, "Wages", Ui.Money(last.Wages));
        WorksFact(costs, "Running and upkeep", Ui.Money(last.Running));
        WorksFact(result, "Output value", Ui.Money(last.Sales), tip: "Goods valued at local prices when made. Cash arrives when goods sell.");
        WorksFact(result, "Total costs", Ui.Money(-total));
        WorksFact(result, "Quoted profit", Signed(last.Profit), true, Ui.ProfitColor(last.Profit), tip: QuotedHint);
        WorksDisclosure(col, "Cost breakdown", $"Last month    {Ui.Money(total)}", WorksPair(costs, result), folds.CostsClosed, b.Id, true);
    }

    private static Button WorksLink(string label, string icon, string tip, Action go)
    {
        var button = WorksAction(label, go, tip);
        button.Icon = Tex($"res://assets/ui/png/icons/24/{icon}.png");
        button.Flat = label != "";
        button.AccessibilityName = tip;
        button.MouseDefaultCursorShape = CursorShape.PointingHand;
        button.AddThemeColorOverride("font_color", Palette.Prussian);
        button.AddThemeFontSizeOverride("font_size", Kit.Px(20));
        return button;
    }

    private Control WorksProduction(BuildingSnapshot b, long capacity, HFlowContainer links)
    {
        var g = _game!;
        var r = RecipeOf(b);
        var left = Ui.Column(2);
        var right = Ui.Column(2);
        string town = g.City(b.City).Name;

        void Good(VBoxContainer box, IRGuild.Sim.Data.GoodQty q, bool input)
        {
            var good = g.Data.Goods[q.Good];
            string id = good.Id;
            var market = g.Market(b.City, id);
            long units = capacity * q.Quantity;
            long held = g.Holding(b.City, id);
            string Qty(long n) => $"{Ui.Qty(n)} {good.Unit}";
            var name = Ui.Column(0);
            name.AddChild(Kit.Label(input ? "INPUT" : "OUTPUT", Kit.Caps, 15, Palette.InkSoft));
            name.AddChild(Kit.Label(good.Name, Kit.Bold, 22, Palette.Ink, true));
            box.AddChild(Ui.Row(GoodIconRect(id, 40), name));
            WorksFact(box, input ? "Needed" : "Capacity", Qty(units), true);
            WorksFact(box, "In store", Qty(held), tip: $"Shared by your works in {town}.");
            var connections = new List<string>();
            if (input)
            {
                WorksFact(box, "Local supply", market.Status == GoodStatus.Active ? Qty(market.Stock) : "No trade here");
                long inbound = g.Snap.Shipments.Where(s => s.Firm == g.Me && s.To == b.City && s.Good == id).Sum(s => s.Quantity);
                if (inbound > 0) WorksFact(box, "On the way", Qty(inbound));
                foreach (var route in g.Snap.Routes.Where(rt => rt.Firm == g.Me && rt.To == b.City && rt.Good == id))
                    connections.Add($"From {g.City(route.From).Name}");
                foreach (var other in g.Snap.Buildings.Where(o => o.Firm == g.Me && o.City == b.City && o.Id != b.Id
                    && RecipeOf(o).Outputs.Any(x => x.Good == q.Good)))
                    connections.Add(BuildingName(other.Type) + (other.StaffPercent == 0 ? " (stood down)" : ""));
                long shortage = units - held;
                if (shortage > 0)
                {
                    if (!b.AutoBuyInputs || market.Status != GoodStatus.Active || market.Stock < shortage)
                        connections.Add($"Need {Qty(shortage)} beyond stores");
                    links.AddChild(WorksLink($"Find {good.Name.ToLowerInvariant()}", "barge",
                        $"Plan a delivery of {Qty(shortage)} to {town}. Inbound cargo excluded.",
                        () => OpenSupplyPlanner(b.City, id, shortage)));
                }
            }
            else
            {
                long listed = g.Player.OnOffer?.FirstOrDefault(o => o.City == b.City && o.Good == id)?.Quantity ?? 0;
                WorksFact(box, listed > q.Quantity * b.BatchesLastMonth ? "Unsold on offer" : "On offer", Qty(listed), open: listed > 0 ? () => OpenSellingDesk(id) : null,
                    tip: $"Your unsold offers in {town}" + (listed > 0 ? " · Selling desk" : ""));
                foreach (var route in g.Snap.Routes.Where(rt => rt.Firm == g.Me && rt.From == b.City && rt.Good == id))
                    connections.Add($"To {g.City(route.To).Name}");
            }
            WorksFact(box, "Local price", market.Status == GoodStatus.Active ? Ui.UnitPrice(market.PriceFarthings, good) : "No trade here",
                open: () => ShowPriceBook(id, b.City), tip: $"Compare {good.Name.ToLowerInvariant()} prices");
            if (connections.Count > 0)
                box.AddChild(Kit.Label(string.Join(" · ", connections), Kit.Sans, 17, Palette.InkSoft, true));
        }

        if (r.Inputs.Length == 0) left.AddChild(Kit.Label("No inputs required", Kit.Serif, 20, Palette.InkSoft, true));
        foreach (var item in r.Inputs) Good(left, item, true);
        foreach (var item in r.Outputs) Good(right, item, false);
        var buy = new CheckBox { Text = "Buy locally", ButtonPressed = b.AutoBuyInputs, FocusMode = FocusModeEnum.All,
            TooltipText = "Buy missing inputs from the local market.", Visible = r.Inputs.Length > 0 };
        var sell = new CheckBox { Text = "Sell output here", ButtonPressed = b.AutoSellOutputs, FocusMode = FocusModeEnum.All,
            TooltipText = "Offer spare stock to local buyers each week." };
        buy.Toggled += on => g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, b.Id, on, sell.ButtonPressed));
        sell.Toggled += on => g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, b.Id, buy.ButtonPressed, on));
        foreach (var (side, toggle) in new[] { (left, buy), (right, sell) })
        {
            side.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            side.AddChild(toggle);
        }
        return WorksPair(left, right);
    }

    private Control WorksPlan(BuildingSnapshot b)
    {
        var g = _game!;
        var d = g.Data;
        var bt = d.BuildingTypes[d.BuildingTypeIndex(b.Type)];
        var tech = TechOf(b.Method);
        var col = Ui.Column(6);
        col.AddChild(Ui.Rule());
        var folds = _worksFolds.GetValue(g, _ => new WorksFolds());
        WorksCosts(col, b, folds);
        var links = new HFlowContainer();
        int staff = _staffPlan ?? b.StaffPercent;
        string period = staff != b.StaffPercent ? "Preview" : "One month";
        string level = staff == 100 ? "full staff" : $"{staff}% staffing";
        col.AddChild(WorksHeading("Production", $"{period} at {level}", caps: true));
        col.AddChild(WorksProduction(b, StaffedCapacity(b, staff), links));

        var pay = new OptionButton
        {
            FocusMode = FocusModeEnum.All,
            TooltipText = "Pay above the town rate to attract workers. Changes take effect immediately."
        };
        int[] steps = { 0, 10, 20, 30, 40, 50 };
        foreach (var s in steps) pay.AddItem(s == 0 ? "Town pay" : $"+{s}% pay");
        pay.Select(Math.Max(0, Array.FindLastIndex(steps, s => s <= b.PayPremiumPercent)));
        pay.ItemSelected += ix => g.Do(new SetPayCommand(g.Tick, g.Me, b.Id, steps[ix]));
        var scale = Ui.Row();
        scale.AddThemeConstantOverride("separation", 1);
        foreach (int choice in new[] { 0, 25, 50, 75, 100 })
        {
            var btn = WorksAction(choice == 0 ? "Off" : choice == 100 ? "Full" : $"{choice}%", () =>
            {
                _staffPlan = choice == b.StaffPercent ? null : choice;
                _focusStaff = choice;
                RefreshWorksPanel();
            }, "Preview wages, capacity and stock needs. Apply to change staffing.", primary: staff == choice);
            btn.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            btn.CustomMinimumSize = new Vector2(0, 36);
            btn.AccessibilityName = $"Preview {choice}% staffing" + (staff == choice ? ", selected" : "");
            scale.AddChild(btn);
            if (choice == _focusStaff)
            {
                _focusStaff = null;
                Callable.From(() =>
                {
                    if (GodotObject.IsInstanceValid(btn) && btn.IsVisibleInTree()) btn.GrabFocus();
                }).CallDeferred();
            }
        }
        // The snapshot reports the town index rounded to per mille. Mark money estimates accordingly.
        // ADR-029 applies the restart charge to basic wages before the player's pay premium.
        long rate = g.Snap.Wages?.Towns.FirstOrDefault(w => w.City == b.City)?.LevelPermille ?? 1000;
        long perLevel = (long)Math.Round((tech?.WagesPerLevel ?? bt.WagesPerMonthFarthings) * rate / 1000m, MidpointRounding.AwayFromZero);
        long basic = perLevel * b.Level * staff / 100;
        long payroll = basic + basic * b.PayPremiumPercent / 100;
        var staffing = Ui.Column(4);
        var payrollLine = WorksHeading("Staffing", $"Wages ≈ {Ui.Money(payroll)} / month");
        payrollLine.MouseFilter = MouseFilterEnum.Pass;
        payrollLine.TooltipText = "Hands are paid even when materials run short." + (b.Managed ? " Manager’s pay is separate." : "");
        col.AddChild(payrollLine);
        col.AddChild(WorksPaper(staffing));
        pay.AccessibilityName = "Pay premium";
        scale.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        staffing.AddChild(Ui.Row(scale, pay));

        bool restart = b.StaffPercent == 0 && staff > 0;
        void ApplyStaff(int percent)
        {
            _staffPlan = null;
            _focusStaff = percent;
            g.Do(new SetStaffingCommand(g.Tick, g.Me, b.Id, percent));
        }
        if (staff != b.StaffPercent)
        {
            long fee = d.Economy.RestartCostMonthsOfWages.MulRound(basic);
            string label = staff == 0 ? "Stand down" : restart ? $"Rehire at {staff}%" : $"Set staff to {staff}%";
            string note = staff == 0 ? "Rehiring costs one month’s basic wages." : restart
                ? $"Rehiring ≈ {Ui.Money(fee)} up front" : $"Currently {b.StaffPercent}% staffed";
            staffing.AddChild(Ui.Row(Kit.Label(note, Kit.Serif, 18, Palette.Ink, true),
                WorksAction("Cancel", () => { _staffPlan = null; _focusStaff = b.StaffPercent; RefreshWorksPanel(); }),
                WorksAction(label, () => ApplyStaff(staff), primary: true)));
        }
        else if (staff > 0 && (b.ProfitLastMonth < 0 || b.Status is "NoInputs" or "NoCash"))
            staffing.AddChild(WorksAction("Stand down", () => ApplyStaff(0), "Stop work. Rehiring costs a month’s basic wages."));

        bool affordable = g.Player.Cash + g.Player.CreditLimit >= b.UpgradeCost;
        WorksDisclosure(col, "Plant", affordable ? $"Expand for {Ui.Money(b.UpgradeCost)}" : $"Beyond credit · {Ui.Money(b.UpgradeCost)}",
            WorksPlant(b, perLevel), folds.PlantOpen, b.Id, false);
        col.AddChild(Ui.Rule());
        links.AddChild(WorksLink("Ledger", "ledger", "Monthly accounts and supply for these works",
            () => ShowLedger("works", "b" + b.Id.ToString(CultureInfo.InvariantCulture))));
        links.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.AddChild(Ui.Row(links, WorksLink("", "warehouse", $"{g.City(b.City).Name} warehouse", () => OpenWarehouse(b.City))));
        return col;
    }

    // FirmActions.Demolish uses the sum of level costs at the current method.
    // UpgradeCost is the current level times the method's base cost.
    private long SaleValue(BuildingSnapshot b) =>
        _game!.Data.Scenario.DemolishRefundShare.MulRound(b.UpgradeCost * (b.Level + 1L) / 2);

    private void ReviewSale(BuildingSnapshot b)
    {
        var g = _game!;
        long proceeds = SaleValue(b);
        var prompt = new ConfirmationDialog
        {
            Title = $"Sell {BuildingName(b.Type)} in {g.City(b.City).Name}?",
            DialogText = $"Remove this works and free its plot for {Ui.Money(proceeds)}?\n"
                + $"Last month’s result  {Signed(b.ProfitLastMonth)}     ·     Cash after sale  {Ui.Money(g.Player.Cash + proceeds)}\n"
                + "Warehouse orders remain in force. This sale cannot be undone.",
            OkButtonText = "Sell works",
            CancelButtonText = "Keep works"
        };
        prompt.Confirmed += () =>
        {
            var live = g.Snap.Buildings.FirstOrDefault(x => x.Id == b.Id && x.Firm == g.Me);
            if (live == null || SaleValue(live) != proceeds) return;
            SelectWorks(-1);
            g.Do(new DemolishBuildingCommand(g.Tick, g.Me, b.Id));
            if (_ledgerOpen) ShowLedger("works");
        };
        prompt.VisibilityChanged += () => { if (!prompt.Visible) prompt.QueueFree(); };
        AddChild(prompt);
        prompt.PopupCentered();
    }

    private Control WorksPlant(BuildingSnapshot b, long perLevel)
    {
        var g = _game!;
        var d = g.Data;
        var p = g.Player;
        var r = RecipeOf(b);
        var col = Ui.Column(6);
        foreach (var (mth, cost, gain) in g.Sim.RetrofitOptions(b.Id))
        {
            var mt = TechOf(mth);
            string change = mt?.Kind == "rebuild" ? "Rebuild" : "Re-equip";
            col.AddChild(Ui.Row(Kit.Label($"{mt?.Name ?? mth} · {Signed(gain)} / month at national prices", Kit.Serif, 18, Palette.Ink, true),
                WorksAction($"{change} · {Ui.Money(cost)}", () => g.Do(new RetrofitBuildingCommand(g.Tick, g.Me, b.Id, mth)), null,
                    p.Cash + p.CreditLimit < cost)));
        }
        long nextWages = perLevel * (b.Level + 1);
        foreach (var output in r.Outputs)
        {
            var good = d.Goods[output.Good];
            long amount = b.CapacityPerMonth / b.Level * (b.Level + 1) * output.Quantity;
            WorksFact(col, $"{good.Name} at size {b.Level + 1} · full staff", $"{Ui.Qty(amount)} {good.Unit} / month");
        }
        WorksFact(col, "Wages at full staff", $"≈ {Ui.Money(nextWages + nextWages * b.PayPremiumPercent / 100)} / month");
        WorksFact(col, "Cash after expansion", Ui.Money(p.Cash - b.UpgradeCost));
        var acts = new HFlowContainer();
        acts.AddChild(WorksAction("Expand · " + Ui.Money(b.UpgradeCost), () => g.Do(new UpgradeBuildingCommand(g.Tick, g.Me, b.Id)),
            "Adds capacity and wages equal to the original works", p.Cash + p.CreditLimit < b.UpgradeCost));
        acts.AddChild(WorksAction("Sell · " + Ui.Money(SaleValue(b)) + "…", () => ReviewSale(b),
            $"Recovers {d.Scenario.DemolishRefundShare.ToDecimal():P0} of what you put in"));
        col.AddChild(acts);
        return WorksPaper(col);
    }
}
