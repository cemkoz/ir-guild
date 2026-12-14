using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Numerics;

namespace IRGuild.Client;

public partial class Main
{
    private readonly HashSet<(string City, string Good)> _expandedMarket = new();
    private readonly Dictionary<(string City, string Good), long> _marketLots = new();

    // Invert the sale cap to estimate overall demand. Its basis is the higher
    // of current and smoothed weekly offtake. This is not a month-end count.
    private const string DemandHint = "Estimated monthly demand from households, industry and merchants. Uses the higher of this week’s demand and the recent weekly average.";

    private static string LocalDemand(GameSession g, MarketSnapshot m)
    {
        var share = g.Data.Economy.AbsorptionShare;
        return share > Fixed.Zero
            ? $"≈{Ui.Qty((Fixed.One / share).MulRound(m.AbsorptionPerWeek * GameClock.WeeksPerMonth))} {g.Good(m.Good).Unit}"
            : "—";
    }

    private (string, Control)? MarketGoodTip(string id)
    {
        if (_game is not { } g) return null;
        var m = g.Market(_city, id);
        if (m.Status != GoodStatus.Active) return null;
        var good = g.Good(id);
        string Units(long n) => $"{Ui.Qty(n)} {good.Unit}";
        var col = TipColumn();
        col.AddChild(TipAmounts(
            ("Local price", Ui.UnitPrice(m.PriceFarthings, good)),
            ("Local stock", Units(m.Stock)),
            ("Demand / month", LocalDemand(g, m)),
            ("In your warehouse", Units(g.Holding(_city, id)))));
        return ($"{good.Name} · {g.City(_city).Name}", col);
    }

    private void TownMarket(CitySnapshot city)
    {
        var g = _game!;
        var header = new MarginContainer();
        header.AddThemeConstantOverride("margin_left", 12);
        header.AddThemeConstantOverride("margin_right", 12);
        var titles = Ui.Row();
        var first = Ui.Caps("Good");
        first.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        titles.AddChild(first);
        MarketColumns(titles, Ui.Caps("Price"), Ui.Caps("× Base"), Ui.Caps("Demand / mo"), Ui.Label(""));
        header.AddChild(titles);
        _cityBody.AddChild(header);

        var board = new GoodsList(g, GoodsView.Town, city.Id);
        foreach (var (rows, good) in g.Sectors.Goods(_cityBody, "market", board.Items, x => x))
        {
            var m = g.Market(city.Id, good.Id);
            bool active = m.Status == GoodStatus.Active;
            var key = (city.Id, m.Good);
            var card = new PanelContainer();
            var content = Ui.Column(8);
            var head = Ui.Row();
            head.MouseFilter = MouseFilterEnum.Stop;
            head.MouseDefaultCursorShape = CursorShape.PointingHand;
            head.FocusMode = FocusModeEnum.All;
            head.AccessibilityName = active ? $"Trade {good.Name}" : $"{good.Name} · no trade here";
            var icon = new TextureRect
            {
                Texture = GoodIcon(m.Good), CustomMinimumSize = new Vector2(36, 36),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Pass, TooltipText = active ? "~marketgood:" + m.Good : "No trade here"
            };
            head.AddChild(icon);
            // The good opens Intelligence. The rest of the row expands trading in place.
            int examples = good.Name.IndexOf(" (", StringComparison.Ordinal);
            var name = Ui.Label(examples > 0 ? good.Name[..examples] : good.Name, 16, Palette.Prussian, true);
            name.TooltipText = icon.TooltipText;
            name.MouseFilter = MouseFilterEnum.Stop;
            name.FocusMode = FocusModeEnum.All;
            name.MouseDefaultCursorShape = CursorShape.PointingHand;
            name.AccessibilityName = $"Intelligence · {good.Name}";
            name.GuiInput += e =>
            {
                if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
                    && !e.IsActionPressed("ui_accept")) return;
                name.AcceptEvent();
                Tips.Follow("good:" + m.Good);
            };
            name.FocusEntered += () => name.AddThemeColorOverride("font_color", Palette.Umber);
            name.FocusExited += () => name.AddThemeColorOverride("font_color", Palette.Prussian);
            head.AddChild(name);
            double rel = m.PriceFarthings / (double)Math.Max(1, good.BasePriceFarthings);
            string demand = active ? LocalDemand(g, m) : "—";
            var arrow = Ui.Label("", 16, Palette.Prussian);
            MarketColumns(head, Ui.Label(active ? Ui.UnitPrice(m.PriceFarthings, good) : "No trade here", 15),
                Ui.Label(active ? "×" + rel.ToString("0.00", CultureInfo.InvariantCulture) : "—", 15), Ui.Label(demand, 14), arrow);
            content.AddChild(head);
            card.AddChild(content);
            rows.AddChild(card);
            if (!active)
            {
                card.AddThemeStyleboxOverride("panel", Folio.RowBox(false));
                head.FocusMode = FocusModeEnum.None;
                head.MouseDefaultCursorShape = CursorShape.Arrow;
                continue;
            }

            // Mutate only the detail underneath this heading. Closing a different
            // row above it or rebuilding the ScrollContainer would shift the click.
            Control? detail = null;
            void Display(bool open)
            {
                card.AddThemeStyleboxOverride("panel", Folio.RowBox(open));
                arrow.Text = open ? "▾" : "▸";
                if (open && detail == null)
                {
                    detail = MarketTrade(city.Id, m);
                    content.AddChild(detail);
                }
                if (detail != null) detail.Visible = open;
            }
            Display(_expandedMarket.Contains(key));
            head.GuiInput += e =>
            {
                if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
                    && !e.IsActionPressed("ui_accept")) return;
                if (!_expandedMarket.Add(key)) _expandedMarket.Remove(key);
                Display(_expandedMarket.Contains(key));
                head.AcceptEvent();
            };
            head.FocusEntered += () => arrow.AddThemeColorOverride("font_color", Palette.Umber);
            head.FocusExited += () => arrow.AddThemeColorOverride("font_color", Palette.Prussian);
        }
        board.AddToggle(_cityBody, RefreshCity);
    }

    private static void MarketColumns(HBoxContainer row, Label price, Label multiple, Label demand, Label arrow)
    {
        demand.MouseFilter = MouseFilterEnum.Pass;
        demand.TooltipText = DemandHint;
        foreach (var (label, width) in new[] { (price, 141), (multiple, 74), (demand, 137), (arrow, 20) })
        {
            label.HorizontalAlignment = HorizontalAlignment.Right;
            label.CustomMinimumSize = new Vector2(width, 0);
            if (label != arrow) label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            row.AddChild(label);
        }
    }

    private Control MarketTrade(string city, MarketSnapshot m)
    {
        var g = _game!;
        var good = g.Good(m.Good);
        var key = (city, m.Good);
        long lot = _marketLots.GetValueOrDefault(key, 100L);
        long mine = g.Holding(city, m.Good);
        var output = g.OutputLastMonth(city, m.Good);
        var body = Ui.Column(7);
        body.AddChild(Ui.Rule());
        var facts = Ui.Row();
        void Fact(string title, string value, string tip)
        {
            var column = Ui.Column(2);
            column.AddChild(Ui.Caps(title));
            column.AddChild(Ui.Label(value, 16, null, true));
            column.TooltipText = tip;
            facts.AddChild(column);
        }
        string Units(long n) => $"{Ui.Qty(n)} {good.Unit}";
        const string pending = "Available after the first full month.";
        Fact("Base price", Ui.UnitPrice(good.BasePriceFarthings, good), "The reference price for the market multiple.");
        Fact("Local output", output == null ? "—" : Units(output.Value.Town), output == null ? pending :
            "Total made here last month, including your works, after production losses.");
        Fact("Your output", output == null ? "—" : Units(output.Value.Own), output == null ? pending :
            "Your completed batches here last month, before management and know-how adjustments.");
        body.AddChild(facts);
        body.AddChild(Ui.Rule());

        var sizes = new OptionButton { AccessibilityName = "Lot size in " + good.Unit };
        foreach (long size in TradeSizes) sizes.AddItem(Ui.Qty(size));
        sizes.Selected = Array.IndexOf(TradeSizes, lot);
        var buy = Ui.Button("", () => g.Do(new BuyCommand(g.Tick, g.Me, city, m.Good, Math.Min(lot, m.Stock))));
        var sell = Ui.Button("", () => g.Do(new SellCommand(g.Tick, g.Me, city, m.Good, Math.Min(lot, mine))));
        buy.FocusMode = sell.FocusMode = FocusModeEnum.All;
        void Quote()
        {
            long take = Math.Min(lot, m.Stock), offer = Math.Min(lot, mine);
            long cost = g.Sim.QuoteBuy(city, m.Good, take);
            long proceeds = g.Sim.QuoteSellNow(city, m.Good, offer);
            bool agency = g.HasAgency(city);
            buy.Disabled = !agency || take == 0 || cost > g.Player.Cash + g.Player.CreditLimit;
            sell.Disabled = !agency || offer == 0;
            buy.Text = take == 0 ? "Buy" : $"Buy {Ui.Qty(take)} · {Ui.Money(cost)}";
            sell.Text = offer == 0 ? "Sell" : $"Sell {Ui.Qty(offer)} · {Ui.Money(proceeds)}";
            const string noAgency = "Open an agency here to trade.";
            buy.TooltipText = !agency ? noAgency : take == 0 ? "None available here." : buy.Disabled
                ? "Beyond your credit limit. Choose a smaller lot." : $"Buy {Units(take)} including the merchant’s margin and price impact.";
            sell.TooltipText = !agency ? noAgency : offer == 0 ? "None in your warehouse here." : $"Sell {Units(offer)} on this market.";
        }
        sizes.ItemSelected += i => { _marketLots[key] = lot = TradeSizes[i]; Quote(); };
        Quote();
        VBoxContainer TradeColumn(string title, Button action)
        {
            var column = Ui.Column(3);
            column.AddChild(Ui.Label(title, 13, UiTheme.InkSoft, true));
            action.ClipText = true;
            column.AddChild(action);
            return column;
        }
        var picker = TradeColumn("Lot size", sizes);
        picker.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        picker.CustomMinimumSize = new Vector2(112, 0);
        body.AddChild(Ui.Row(picker, TradeColumn("Local stock  " + Units(m.Stock), buy),
            TradeColumn("Yours  " + Units(mine), sell)));
        body.AddChild(CompendiumLink("goods:" + m.Good, "Compendium"));
        return body;
    }
}
