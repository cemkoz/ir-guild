using System;
using Godot;
using IRGuild.Client.Routes;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Trade;

namespace IRGuild.Client;

/// <summary>Logistics screens (ADR-027): the warehouse page with its standing orders, and the order builder.</summary>
public partial class Main
{
    /// <summary>Full-sheet page over the map, like the Ledger and the route planner.</summary>
    private void OpenSheet(Control content)
    {
        CloseOverlay();
        _inMenu = false;
        var dim = new ColorRect { Color = new Color("6b4a2e"), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        dim.OffsetTop = TopBarHeight;
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color("3b3430"), new Color("2b2420"), 2, 2, 6, 6));
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
        frame.OffsetLeft = 22; frame.OffsetRight = -22; frame.OffsetTop = 16; frame.OffsetBottom = -16;
        var page = new PanelContainer();
        page.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 0, 28, 20));
        frame.AddChild(page);
        page.AddChild(content);
        dim.AddChild(frame);
        AddChild(dim);
        _overlay = dim;
    }

    private void OpenWarehouse(string city)
    {
        if (_game is null) return;
        OpenSheet(new WarehouseScreen(_game, city, CloseOverlay, (c, id, kind) => OpenOrderBuilder(c, id, kind)) { OpenSelling = () => OpenSellingDesk(null) });
    }

    private void OpenSellingDesk(string? good)
    {
        if (_game is null) return;
        OpenSheet(new SellingDesk(_game, good, CloseOverlay));
    }

    private bool _logisticsLast; // headless check only: --logistics last

    private void OpenLogisticsMap()
    {
        if (_game is null) return;
        var map = new LogisticsMap(_game, () => { CloseOverlay(); ShowLedger("routes", null); },
            (c, id, kind) => OpenOrderBuilder(c, id, kind, OpenLogisticsMap), OpenWarehouse, OpenSellingDesk);
        OpenSheet(map);
        if (_logisticsLast) Callable.From(() => map.ShowLastMonth()).CallDeferred();
    }

    private void OpenOrderBuilder(string city, long? id, string? kind, Action? back = null)
    {
        if (_game is null) return;
        OpenSheet(new OrderBuilder(_game, city, id, kind, back ?? (() => OpenWarehouse(city))));
    }

    /// <summary>Headless check only (--demo-offer good:town,town): buy a large lot in each town and put it on offer there, floors around today's price.</summary>
    private void DemoOffer(string spec)
    {
        var g = _game!;
        var parts = spec.Split(':');
        string good = parts[0];
        var towns = parts[1].Split(',');
        for (int i = 0; i < towns.Length; i++)
        {
            var m = g.Market(towns[i], good);
            long q = System.Math.Max(1, System.Math.Min(m.Stock / 3, g.Player.Cash / 5 / System.Math.Max(1, m.PriceFarthings))); // leave cash for carriage
            g.Do(new BuyCommand(g.Tick, g.Me, towns[i], good, q));
        }
        g.AdvanceDays(1);
        for (int i = 0; i < towns.Length; i++)
        {
            long held = g.Holding(towns[i], good);
            long floor = g.Market(towns[i], good).PriceFarthings * (i == 1 ? 115 : 85) / 100; // the second town is held under its floor
            if (held > 0) g.Do(new OfferCommand(g.Tick, g.Me, towns[i], good, held, floor));
        }
        g.AdvanceDays(1);
    }

    /// <summary>Headless check only (--demo-orders city): a keep order, a surplus send and an offer, so the screens show something.</summary>
    private void DemoOrders(string city)
    {
        var g = _game!;
        var flows = RoutePlan.OwnFlows(g, city);
        foreach (var (good, f) in flows)
        {
            if (f.Used > 0) g.Do(new SetOrderCommand(g.Tick, g.Me, city, good, "keep", 0, Weeks: 2));
            if (f.Made > 0)
            {
                string? to = null;
                foreach (var c in g.Snap.Cities)
                    if (c.Id != city && !g.City(c.Id).Abroad && RoutePlan.Leg(g, city, c.Id, g.Good(good)).Reachable && g.Market(c.Id, good).HasMarket) { to = c.Id; break; }
                if (to != null && g.Good(good).Tradable)
                    g.Do(new CreateRouteCommand(g.Tick, g.Me, city, to, good, f.Made / 2, false, true, false, -1, g.Market(to, good).PriceFarthings * 9 / 10));
                g.Do(new SetOrderCommand(g.Tick, g.Me, city, good, "offer", 0, PriceLimit: g.Market(city, good).PriceFarthings * 9 / 10));
            }
        }
    }
}
