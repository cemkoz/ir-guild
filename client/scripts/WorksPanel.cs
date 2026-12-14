using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim;
using IRGuild.Sim.Commands;

namespace IRGuild.Client;

/// <summary>
/// Firm tab › Your works, to the approved mock (graphics/works/works-panel-mock.png): one lean row per works
/// (building art, name + status tag, town · plot kind, inputs → output icons with a missing input struck through,
/// profit a month, a thin utilisation bar). A click expands the row in place: a "why" box with a fix when it is idle,
/// Takes in / Makes with quantities and where goods come from or go, the method, pay, and the actions.
/// </summary>
public partial class Main
{
    private long _worksPanelOpen = -1;

    private void AddWorksPanel(Container parent)
    {
        var g = _game!;
        var p = g.Player;
        var mine = g.Snap.Buildings.Where(b => b.Firm == g.Me).ToList();
        long total = p.WorksBridge?.WorksProfit ?? mine.Sum(b => b.ProfitLastMonth);
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", Kit.Px(8));
        head.AddChild(Kit.Label("Your works", Kit.Bold, 26, Palette.Ink));
        var sub = Kit.Label($"· {mine.Count}" + (p.SpanOfControl > 0 ? $" · span of control {Math.Min(p.Establishments, p.SpanOfControl)} of {p.SpanOfControl}" : ""), Kit.Italic, 17, Palette.InkSoft);
        sub.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        head.AddChild(sub);
        head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        parent.AddChild(head);
        if (mine.Count == 0)
        {
            parent.AddChild(Ui.Label("None yet. Open a town (click it on the map) and build.", 13, UiTheme.InkSoft, true));
            return;
        }
        var list = Ui.Column(Kit.Px(8));
        foreach (var (rows, b) in g.Sectors.Buildings(list, "firm-works", mine, b => g.Sectors.Works(b.Type))) rows.AddChild(WorksPanelRow(b));
        parent.AddChild(list);
        var totalRow = Ui.Row(Ui.Label("Works, at quoted prices", 14, UiTheme.InkSoft, true),
            Ui.Label(Signed(total), 15, Ui.ProfitColor(total)));
        totalRow.TooltipText = QuotedHint;
        parent.AddChild(totalRow);
        parent.AddChild(Kit.Label("Click a row for what's going on. Every figure and its history is in the Ledger.", Kit.Italic, 14, Palette.InkSoft, true));
    }

    /// <summary>Inputs this works lacks for one batch (your own works only).</summary>
    private List<string> MissingInputs(BuildingSnapshot b)
    {
        var g = _game!;
        var d = g.Data;
        var r = d.Recipes[d.BuildingTypes[d.BuildingTypeIndex(b.Type)].Recipe];
        if (b.Status != "NoInputs") return new List<string>();
        return r.Inputs.Where(i => g.Holding(b.City, d.Goods[i.Good].Id) < i.Quantity).Select(i => d.Goods[i.Good].Id).ToList();
    }

    private static string PlotKindText(string plot)
    {
        if (string.IsNullOrEmpty(plot)) return "";
        int dash = plot.LastIndexOf('-');
        string kind = dash > 0 && plot[(dash + 1)..].All(char.IsDigit) ? plot[..dash] : plot;
        return kind.Replace('_', ' ').Replace('-', ' ');
    }

    private Control WorksPanelRow(BuildingSnapshot b)
    {
        var g = _game!;
        var d = g.Data;
        var bt = d.BuildingTypes[d.BuildingTypeIndex(b.Type)];
        var r = d.Recipes[bt.Recipe];
        bool open = _worksPanelOpen == b.Id;
        bool working = b.Status == "Working";
        var missing = MissingInputs(b);

        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        var sb = new StyleBoxFlat { BgColor = Palette.PaperLight, BorderColor = open ? Palette.Prussian : Palette.PaperEdge };
        sb.SetBorderWidthAll(open ? 2 : 1);
        sb.SetContentMarginAll(Kit.Px(12));
        card.AddThemeStyleboxOverride("panel", sb);
        long id = b.Id;
        card.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                _worksPanelOpen = open ? -1 : id;
                RefreshFirm();
            }
        };
        var col = Ui.Column(Kit.Px(6));
        card.AddChild(col);

        // ── The lean row.
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Kit.Px(12));
        var art = new TextureRect { Texture = CityView.Icon(b.Type), CustomMinimumSize = new Vector2(Kit.Px(58), Kit.Px(48)),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
        row.AddChild(art);

        var names = Ui.Column(0);
        names.MouseFilter = MouseFilterEnum.Ignore;
        names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        top.AddThemeConstantOverride("separation", Kit.Px(8));
        top.AddChild(Kit.Label(BuildingName(b.Type) + (b.Level > 1 ? $" ×{b.Level}" : ""), Kit.Bold, 23, Palette.Ink));
        top.AddChild(StatusTag(b, missing));
        names.AddChild(top);
        string where = g.City(b.City).Name + (PlotKindText(b.Plot) is { Length: > 0 } k ? " · " + k : "");
        names.AddChild(Kit.Label(where, Kit.Italic, 17, Palette.InkSoft));
        row.AddChild(names);

        var flow = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        flow.AddThemeConstantOverride("separation", Kit.Px(4));
        foreach (var i in r.Inputs) flow.AddChild(GoodToken(d.Goods[i.Good].Id, missing.Contains(d.Goods[i.Good].Id)));
        flow.AddChild(Kit.Label("→", Kit.Serif, 16, Palette.InkFaint));
        foreach (var o in r.Outputs) flow.AddChild(GoodToken(d.Goods[o.Good].Id, false));
        row.AddChild(flow);

        var money = Ui.Column(0);
        money.MouseFilter = MouseFilterEnum.Ignore;
        money.CustomMinimumSize = new Vector2(Kit.Px(96), 0);
        var pl = Kit.Label((b.ProfitLastMonth >= 0 ? "+" : "−") + Ui.Money(Math.Abs(b.ProfitLastMonth)), Kit.Bold, 22, Ui.ProfitColor(b.ProfitLastMonth));
        pl.HorizontalAlignment = HorizontalAlignment.Right;
        money.AddChild(pl);
        var am = Kit.Label("a month", Kit.Italic, 13, Palette.InkSoft);
        am.HorizontalAlignment = HorizontalAlignment.Right;
        money.AddChild(am);
        row.AddChild(money);
        var chev = Kit.Label(open ? "▾" : "›", Kit.Serif, 18, Palette.Prussian);
        chev.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(chev);
        col.AddChild(row);

        foreach (var output in r.Outputs)
        {
            var good = d.Goods[output.Good];
            long offered = g.Player.OnOffer?.FirstOrDefault(o => o.City == b.City && o.Good == good.Id)?.Quantity ?? 0;
            if (offered > output.Quantity * b.BatchesLastMonth)
                col.AddChild(Ui.Label($"{good.Name} · {Ui.Qty(offered)} {good.Unit} unsold on offer in {g.City(b.City).Name}", 13, UiTheme.InkSoft, true));
        }

        // Thin utilisation bar under the row.
        float util = b.CapacityPerMonth > 0 ? Math.Clamp(b.BatchesLastMonth / (float)b.CapacityPerMonth, 0f, 1f) : 0f;
        var bar = new Control { CustomMinimumSize = new Vector2(0, Kit.Px(5)), MouseFilter = MouseFilterEnum.Ignore, TooltipText = OutputText(d, b) };
        bar.Draw += () =>
        {
            float x0 = Kit.Px(70), w = bar.Size.X - x0;
            bar.DrawRect(new Rect2(x0, 0, w, bar.Size.Y), Palette.PaperDeep);
            bar.DrawRect(new Rect2(x0, 0, w * util, bar.Size.Y), util < 0.5f ? Palette.Vermilion : Palette.SapGreen);
        };
        col.AddChild(bar);

        if (open) col.AddChild(WorksDetail(b, missing));
        return card;
    }

    /// <summary>The coloured status tag beside the name: WORKING, SHORT OF X, IDLE, NEW.</summary>
    private Control StatusTag(BuildingSnapshot b, List<string> missing)
    {
        var g = _game!;
        bool isNew = b.BuiltTick > 0 && GameClock.MonthIndex(b.BuiltTick) == GameClock.MonthIndex(g.Tick);
        bool partial = b.StaffPercent == 100 && b.Status == "Working" && b.CapacityPerMonth > 0 && b.BatchesLastMonth * 10 < b.CapacityPerMonth * 9 && !isNew;
        (string text, Color c) = b.Status switch
        {
            _ when b.StaffPercent == 0 => ("STOOD DOWN", Palette.InkSoft),
            "Unstaffed" => ("STOOD DOWN", Palette.InkSoft),
            "Working" when b.StaffPercent < 100 => ($"{b.StaffPercent}% STAFF", Palette.Prussian),
            "Working" when isNew => ("NEW", Palette.Prussian),
            "Working" when partial => ("PART TIME", Palette.Umber),
            "Working" => ("WORKING", Palette.Verdigris),
            "NoInputs" when missing.Count == 1 => ("SHORT OF " + g.Good(missing[0]).Name.ToUpperInvariant(), Palette.Umber),
            "NoInputs" => ("IDLE", Palette.LossText),
            "Unprofitable" => ("IDLE", Palette.LossText),
            "NoCash" => ("NO CASH", Palette.LossText),
            _ => (b.Status.ToUpperInvariant(), Palette.LossText),
        };
        var tag = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var s = new StyleBoxFlat { BgColor = new Color(c, 0.06f), BorderColor = c };
        s.SetBorderWidthAll(1);
        s.ContentMarginLeft = s.ContentMarginRight = Kit.Px(5);
        s.ContentMarginTop = s.ContentMarginBottom = Kit.Px(1);
        tag.AddThemeStyleboxOverride("panel", s);
        tag.AddChild(Kit.Label(text, Kit.Caps, 11, c));
        return tag;
    }

    /// <summary>A goods icon, struck through in red when the works lacks it.</summary>
    private static Control GoodToken(string good, bool struck)
    {
        int sz = Kit.Px(34);
        var holder = new Control { CustomMinimumSize = new Vector2(sz, sz), MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var t = new TextureRect { Texture = Kit.GoodIcon(good), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore, Modulate = struck ? new Color(1, 1, 1, 0.55f) : Colors.White };
        t.SetAnchorsPreset(LayoutPreset.FullRect);
        holder.AddChild(t);
        if (struck)
            holder.Draw += () => holder.DrawLine(new Vector2(2, holder.Size.Y - 2), new Vector2(holder.Size.X - 2, 2), Palette.LossText, Kit.Px(3), true);
        return holder;
    }

    /// <summary>The expanded part of a works row.</summary>
    private Control WorksDetail(BuildingSnapshot b, List<string> missing)
    {
        var g = _game!;
        var d = g.Data;
        var p = g.Player;
        var bt = d.BuildingTypes[d.BuildingTypeIndex(b.Type)];
        var r = d.Recipes[bt.Recipe];
        long id = b.Id;
        var col = Ui.Column(Kit.Px(8));
        col.MouseFilter = MouseFilterEnum.Stop; // clicks inside the detail don't fold the row
        col.AddChild(new ColorRect { Color = Palette.PaperEdge, CustomMinimumSize = new Vector2(0, 1) });

        // ── Why: only when it is not working (or working part time).
        if (WhyBox(b, missing) is { } why) col.AddChild(why);

        Control Section(string t) => Kit.Label(t.ToUpperInvariant(), Kit.Caps, 13, Palette.InkSoft);
        Control Line(string good, string name, string? tag, string note, string right, Color rightColor)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", Kit.Px(8));
            row.AddChild(GoodToken(good, false));
            var mid = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            mid.AddThemeConstantOverride("separation", Kit.Px(6));
            var nl = Kit.Label(name, Kit.Serif, 19, Palette.Ink);
            nl.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            mid.AddChild(nl);
            if (tag != null)
            {
                var tg = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
                var s = new StyleBoxFlat { BgColor = new Color(Palette.LossText, 0.06f), BorderColor = Palette.LossText };
                s.SetBorderWidthAll(1);
                s.ContentMarginLeft = s.ContentMarginRight = Kit.Px(5);
                tg.AddThemeStyleboxOverride("panel", s);
                tg.AddChild(Kit.Label(tag, Kit.Caps, 11, Palette.LossText));
                mid.AddChild(tg);
            }
            if (note.Length > 0)
            {
                var nt = Kit.Label("· " + note, Kit.Italic, 16, Palette.InkSoft, true);
                nt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                nt.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                mid.AddChild(nt);
            }
            row.AddChild(mid);
            var rl = Kit.Label(right, Kit.Serif, 18, rightColor);
            rl.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(rl);
            return row;
        }

        if (r.Inputs.Length > 0)
        {
            col.AddChild(Section("Takes in, each month at full work"));
            foreach (var i in r.Inputs)
            {
                var good = d.Goods[i.Good];
                var m = g.Market(b.City, good.Id);
                long held = g.Holding(b.City, good.Id);
                var src = new List<string>();
                if (b.AutoBuyInputs && m.HasMarket) src.Add("bought here");
                foreach (var rt in g.Snap.Routes.Where(rt => rt.Firm == g.Me && rt.To == b.City && rt.Good == good.Id))
                    src.Add($"from {g.City(rt.From).Name} by route");
                foreach (var ob in g.Snap.Buildings.Where(o => o.Firm == g.Me && o.City == b.City && o.Id != b.Id
                    && d.Recipes[d.BuildingTypes[d.BuildingTypeIndex(o.Type)].Recipe].Outputs.Any(x => x.Good == i.Good)))
                    src.Add($"from your {BuildingName(ob.Type).ToLowerInvariant()} here");
                string? tag = !m.HasMarket ? "NONE HERE" : m.Stock < i.Quantity ? "SOLD OUT" : null;
                if (src.Count == 0) src.Add(m.HasMarket ? "buying is off" : "no source");
                col.AddChild(Line(good.Id, good.Name, tag, string.Join("; ", src),
                    $"{Ui.Qty(i.Quantity * (b.CapacityPerMonth * b.StaffPercent / 100))} {good.Unit} · {Ui.Qty(held)} in store", held < i.Quantity && b.Status == "NoInputs" ? Palette.LossText : Palette.Ink));
            }
        }

        col.AddChild(Section("Makes"));
        bool isNew = b.BuiltTick > 0 && GameClock.MonthIndex(b.BuiltTick) == GameClock.MonthIndex(g.Tick);
        foreach (var o in r.Outputs)
        {
            var good = d.Goods[o.Good];
            var m = g.Market(b.City, good.Id);
            var dest = new List<string>();
            if (b.AutoSellOutputs) dest.Add(m.HasMarket ? $"sold here at {Ui.UnitPrice(m.PriceFarthings, good)}" : "no market here");
            foreach (var rt in g.Snap.Routes.Where(rt => rt.Firm == g.Me && rt.From == b.City && rt.Good == good.Id))
                dest.Add($"to {g.City(rt.To).Name} by route");
            if (dest.Count == 0) dest.Add($"kept in store ({Ui.Qty(g.Holding(b.City, good.Id))} there)");
            string made = isNew ? "new this month" : $"{Ui.Qty(o.Quantity * b.BatchesLastMonth)} of {Ui.Qty(o.Quantity * b.CapacityPerMonth)} {good.Unit}";
            col.AddChild(Line(good.Id, good.Name, null, string.Join("; ", dest), made, Palette.Ink));
        }

        // ── This works: method, wages, pay.
        col.AddChild(Section("This works"));
        var tech = TechOf(b.Method);
        long wages = b.RecentAccounts is { Count: > 0 } ra ? ra[^1].Wages : 0;
        string method = tech != null ? $"{tech.Name}, since {tech.FromYear}" + (tech.Obsolete ? " (now obsolete)" : "") : RecipeText(bt, b.Method);
        col.AddChild(Kit.Label(method + (wages > 0 ? $" · wages {Ui.Money(wages)} last month" : "") + (b.Managed ? " · run by a hired manager" : ""),
            Kit.Serif, 17, tech?.Obsolete == true ? Palette.LossText : Palette.Ink, true));
        foreach (var (mth, cost, gain) in g.Sim.RetrofitOptions(b.Id).Take(2))
        {
            var mt = TechOf(mth);
            string mid = mth;
            col.AddChild(Ui.Row(
                Ui.Button($"{(mt?.Kind == "rebuild" ? "Rebuild with" : "Re-equip with")} {mt?.Name ?? mth}: {Ui.Money(cost)}",
                    () => g.Do(new RetrofitBuildingCommand(g.Tick, g.Me, id, mid)), null, p.Cash + p.CreditLimit < cost),
                Ui.Label((gain >= 0 ? "+" : "−") + Ui.Money(Math.Abs(gain)) + " a month", 13, Ui.ProfitColor(gain))));
        }

        // Pay over the town rate (ADR-026).
        var pay = new OptionButton { FocusMode = FocusModeEnum.All, AccessibilityName = "Pay", TooltipText = "Paying above the town rate attracts hands and increases wages." };
        int[] steps = { 0, 10, 20, 30, 40, 50 };
        foreach (var s in steps) pay.AddItem(s == 0 ? "the town rate" : $"+{s}% over the town rate");
        pay.Select(Math.Max(0, Array.FindLastIndex(steps, s => s <= b.PayPremiumPercent)));
        pay.ItemSelected += ix => g.Do(new SetPayCommand(g.Tick, g.Me, id, steps[ix]));
        var labour = new HFlowContainer();
        labour.AddThemeConstantOverride("h_separation", Kit.Px(20));
        labour.AddChild(Ui.Row(Kit.Label("Pay", Kit.Serif, 16, Palette.Ink), pay));
        if (b.Firm == g.Me)
        {
            var staff = new OptionButton
            {
                AccessibilityName = "Staff", FocusMode = FocusModeEnum.All,
                TooltipText = "Staffing scales wages and output. Taking hands back on costs a month’s wages at the new level."
            };
            foreach (int level in new[] { 0, 25, 50, 75, 100 }.Append(b.StaffPercent).Distinct().OrderBy(x => x))
            {
                staff.AddItem(level switch { 0 => "Stood down", 100 => "Full complement", _ => $"{level}% of hands" }, level);
                if (level == b.StaffPercent) staff.Select(staff.ItemCount - 1);
            }
            staff.ItemSelected += ix => g.Do(new SetStaffingCommand(g.Tick, g.Me, id, staff.GetItemId((int)ix)));
            labour.AddChild(Ui.Row(Kit.Label("Staff", Kit.Serif, 16, Palette.Ink), staff));
        }
        col.AddChild(labour);
        if (b.StaffPercent == 0)
            col.AddChild(Ui.Label("Taking hands back on costs a month’s wages at the new level.", 13, UiTheme.InkSoft, true));

        // Until standing orders land, the two switches live here.
        var buy = new CheckBox { Text = "Buy inputs here", ButtonPressed = b.AutoBuyInputs, FocusMode = FocusModeEnum.None };
        var sell = new CheckBox { Text = "Sell output here", ButtonPressed = b.AutoSellOutputs, FocusMode = FocusModeEnum.None };
        buy.Toggled += on => g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, id, on, sell.ButtonPressed));
        sell.Toggled += on => g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, id, buy.ButtonPressed, on));
        col.AddChild(Ui.Row(buy, sell));

        var acts = new HFlowContainer();
        acts.AddThemeConstantOverride("h_separation", Kit.Px(8));
        acts.AddChild(Ui.Button("Expand · " + Ui.Money(b.UpgradeCost), () => g.Do(new UpgradeBuildingCommand(g.Tick, g.Me, id)),
            "Adds capacity (and wages) equal to the original works", p.Cash + p.CreditLimit < b.UpgradeCost));
        acts.AddChild(Ui.Button("Sell works", () => { _worksPanelOpen = -1; g.Do(new DemolishBuildingCommand(g.Tick, g.Me, id)); },
            $"Recovers {d.Scenario.DemolishRefundShare.ToDecimal():P0} of what you put in"));
        col.AddChild(acts);
        var ledger = new LinkButton { Text = "Full accounts in the Ledger ›", Underline = LinkButton.UnderlineMode.OnHover, SizeFlagsHorizontal = SizeFlags.ShrinkEnd };
        ledger.AddThemeColorOverride("font_color", Palette.Prussian);
        ledger.Pressed += () => ShowLedger("works", "b" + id.ToString(CultureInfo.InvariantCulture));
        col.AddChild(ledger);
        return col;
    }

    /// <summary>The red box saying why a works is idle (or part time), with the fix one click away.</summary>
    private Control? WhyBox(BuildingSnapshot b, List<string> missing)
    {
        var g = _game!;
        var d = g.Data;
        var r = d.Recipes[d.BuildingTypes[d.BuildingTypeIndex(b.Type)].Recipe];
        long id = b.Id;
        string town = g.City(b.City).Name;
        string? head = null, body = null;
        var fixes = new List<Button>();
        Button Primary(string t, Action a)
        {
            var btn = Ui.Button(t, a);
            var s = new StyleBoxFlat { BgColor = Palette.Ink };
            s.SetContentMarginAll(Kit.Px(8));
            btn.AddThemeStyleboxOverride("normal", s);
            btn.AddThemeStyleboxOverride("hover", s);
            btn.AddThemeColorOverride("font_color", Palette.PaperLight);
            btn.AddThemeColorOverride("font_hover_color", Palette.PaperLight);
            return btn;
        }
        if (b.StaffPercent == 0 || b.Status == "Unstaffed") return null;
        switch (b.Status)
        {
            case "NoInputs" when missing.Count > 0:
            {
                var good = g.Good(missing[0]);
                var m = g.Market(b.City, good.Id);
                head = $"Idle: no {good.Name.ToLowerInvariant()}.";
                body = !m.HasMarket ? $"{town} has no market for it, and nothing of yours brings it in."
                    : !b.AutoBuyInputs ? $"Buying here is switched off, and nothing of yours brings it in."
                    : m.Stock < 1 ? $"{town} has none on sale, and nothing of yours brings it in."
                    : $"{town}'s price is too dear to buy at ({Ui.UnitPrice(m.PriceFarthings, good)}).";
                if (m.HasMarket && !b.AutoBuyInputs)
                    fixes.Add(Primary("Buy it here", () => g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, id, true, b.AutoSellOutputs))));
                else fixes.Add(Primary("Ship it in ›", OpenRouteDialog));
                string gid = good.Id;
                fixes.Add(Ui.Button($"Find {good.Name.ToLowerInvariant()} ›", () => ShowPriceBook(gid), "Where it is made and what it costs, town by town"));
                break;
            }
            case "Unprofitable":
            {
                head = "Idle: it doesn't pay at local prices.";
                body = $"Its inputs cost more here than its output fetches in {town}. Ship the output where it fetches more, or bring cheaper inputs in.";
                fixes.Add(Primary("Keep working, ship the output ›", () => { g.Do(new SetBuildingAutomationCommand(g.Tick, g.Me, id, b.AutoBuyInputs, false)); OpenRouteDialog(); }));
                if (r.Outputs.Length > 0) { string og = d.Goods[r.Outputs[0].Good].Id; fixes.Add(Ui.Button("Prices ›", () => ShowPriceBook(og))); }
                break;
            }
            case "NoCash":
                head = "Idle: no cash for wages and materials.";
                body = "The firm is at the end of its credit. Sell stock, borrow, or close a losing works.";
                fixes.Add(Primary("Loans ›", () => ShowLedger("loans")));
                break;
            default:
                if (b.Status == "Working" && b.StaffPercent == 100 && b.CapacityPerMonth > 0 && b.BatchesLastMonth * 10 < b.CapacityPerMonth * 9
                    && !(b.BuiltTick > 0 && GameClock.MonthIndex(b.BuiltTick) == GameClock.MonthIndex(g.Tick)))
                {
                    head = $"Part time last month: {OutputText(d, b).ToLowerInvariant()}.";
                    body = "Some weeks it ran short of inputs or they were too dear. A steadier supply (a route, or your own works) keeps it at full work.";
                }
                else if (b.Status != "Working") { head = StatusText(b) + "."; body = ""; }
                break;
        }
        if (head is null) return null;
        var box = new PanelContainer();
        var s = new StyleBoxFlat { BgColor = new Color("F3E1DA"), BorderColor = Palette.LossText, BorderWidthLeft = Kit.Px(4) };
        s.SetContentMarginAll(Kit.Px(12));
        box.AddThemeStyleboxOverride("panel", s);
        var col = Ui.Column(Kit.Px(8));
        var txt = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass };
        txt.AddThemeFontOverride("normal_font", Kit.Serif);
        txt.AddThemeFontOverride("bold_font", Kit.Bold);
        txt.AddThemeFontSizeOverride("normal_font_size", Kit.Px(18));
        txt.AddThemeFontSizeOverride("bold_font_size", Kit.Px(18));
        txt.AddThemeColorOverride("default_color", Palette.Ink);
        txt.Text = $"[b]{head}[/b] {body}";
        col.AddChild(txt);
        if (fixes.Count > 0)
        {
            var fr = new HFlowContainer();
            fr.AddThemeConstantOverride("h_separation", Kit.Px(8));
            foreach (var f in fixes) fr.AddChild(f);
            col.AddChild(fr);
        }
        box.AddChild(col);
        return box;
    }
}
