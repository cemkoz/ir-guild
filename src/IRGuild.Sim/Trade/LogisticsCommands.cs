using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Trade;

// ADR-027 commands: standing orders on warehouses, one-off offers, Send-order settings on routes, warehouse expansion.

/// <summary>
/// Create (OrderId = 0) or edit a Keep / Offer / BuyUpTo / Sell order on a firm's warehouse. Kind: "keep", "offer", "buy" or "sell".
/// Sell (ADR-039): hold back max(Amount, Weeks × the local works' use), offer the rest at floor PriceLimit (0 = the auto-sell
/// floor of today's price); it runs after every other order and route.
/// Keep: Amount units, or Weeks × the local works' weekly use when Weeks &gt; 0. Offer: the free surplus over Amount, floor
/// PriceLimit (farthings a unit, 0 = any). BuyUpTo: up to Amount on hand, no dearer than PriceLimit (0 = no cap).
/// A new order runs after the firm's existing orders and routes.
/// </summary>
public sealed record SetOrderCommand(long Tick, string Firm, string City, string Good, string Kind, long Amount,
    int Weeks = 0, long PriceLimit = 0, bool Enabled = true, long OrderId = 0) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null || f.Bankrupt || !TryIndex(() => data.CityIndex(City), out int c) || !TryIndex(() => data.GoodIndex(Good), out int g))
        { Reject(s, f, "unknown firm, city or good."); return; }
        OrderKind kind;
        switch (Kind)
        {
            case "keep": kind = OrderKind.Keep; break;
            case "offer": kind = OrderKind.Offer; break;
            case "buy": kind = OrderKind.BuyUpTo; break;
            case "sell": kind = OrderKind.Sell; break;
            default: Reject(s, f, $"unknown order kind '{Kind}'."); return;
        }
        if (Amount < 0 || Weeks < 0 || PriceLimit < 0) { Reject(s, f, "amounts, weeks and prices cannot be negative."); return; }
        if (kind != OrderKind.Keep && !data.Cities[c].HasMarket[g]) { Reject(s, f, $"{data.Cities[c].Name} has no market for {data.Goods[g].Name}."); return; }
        if (!Agencies.MayTrade(data, f, c)) { Reject(s, f, $"you have no agent at {data.Cities[c].Name}: open an agency there first."); return; }
        WarehouseOrder? o;
        if (OrderId != 0)
        {
            o = s.Orders.FirstOrDefault(x => x.Id == OrderId && x.Firm == f.Index);
            if (o is null || o.City != c || o.Good != g) { Reject(s, f, "no such order."); return; }
        }
        else
        {
            o = new WarehouseOrder { Id = s.NextEntityId++, Firm = f.Index, City = c, Good = g, Priority = NextPriority(s, f.Index) };
            s.Orders.Add(o);
        }
        o.Kind = kind;
        o.Amount = Amount;
        o.Weeks = kind is OrderKind.Keep or OrderKind.Sell ? Weeks : 0;
        o.PriceLimit = kind == OrderKind.Keep ? 0 : PriceLimit;
        o.Enabled = Enabled;
    }

    internal static long NextPriority(WorldState s, int firm)
    {
        long p = 0;
        foreach (var o in s.Orders) if (o.Firm == firm && o.Priority >= p) p = o.Priority + 1;
        foreach (var r in s.Routes) if (r.Firm == firm && r.Priority >= p) p = r.Priority + 1;
        return p;
    }
}

public sealed record DeleteOrderCommand(long Tick, string Firm, long OrderId) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null || s.Orders.RemoveAll(o => o.Id == OrderId && o.Firm == f.Index) == 0) Reject(s, f, "no such order.");
    }
}

/// <summary>
/// Move an order or route (by id) one place up (Delta &lt; 0) or down (Delta &gt; 0) in the firm's order of evaluation.
/// Priorities are renumbered 0..n−1 so the sequence stays dense.
/// </summary>
public sealed record MoveOrderCommand(long Tick, string Firm, long Id, int Delta) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null) { Reject(s, f, "unknown firm."); return; }
        var items = new List<(long prio, long id, WarehouseOrder? o, TradeRoute? r)>();
        foreach (var o in s.Orders) if (o.Firm == f.Index && o.Kind != OrderKind.BuyUpTo) items.Add((o.Priority, o.Id, o, null));
        foreach (var r in s.Routes) if (r.Firm == f.Index) items.Add((r.Priority, r.Id, null, r));
        items.Sort((a, b) => a.prio != b.prio ? a.prio.CompareTo(b.prio) : a.id.CompareTo(b.id));
        int at = items.FindIndex(x => x.id == Id);
        if (at < 0) { Reject(s, f, "no such order or route."); return; }
        int to = Math2.MaxInt(0, Math2.MinInt(items.Count - 1, at + Delta));
        var moving = items[at];
        items.RemoveAt(at);
        items.Insert(to, moving);
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].o is { } o) o.Priority = i;
            else items[i].r!.Priority = i;
        }
    }
}

/// <summary>
/// Send-order settings on a route (ADR-027). Threshold: −1 = ship QuantityPerMonth each month; ≥ 0 = ship the free surplus over
/// it (capped at QuantityPerMonth when that is positive). OfferFloor: floor for goods offered on arrival. MaxBuyPrice: cap when
/// buying at origin (0 = none).
/// </summary>
public sealed record SetRouteOrderCommand(long Tick, string Firm, long RouteId, long QuantityPerMonth, long Threshold = -1,
    long OfferFloor = 0, long MaxBuyPrice = 0, bool Enabled = true) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        var r = s.Routes.FirstOrDefault(x => x.Id == RouteId && f != null && x.Firm == f.Index);
        if (f is null || r is null) { Reject(s, f, "no such route."); return; }
        if (QuantityPerMonth < 0 || Threshold < -1 || OfferFloor < 0 || MaxBuyPrice < 0) { Reject(s, f, "invalid route settings."); return; }
        if (QuantityPerMonth == 0 && Threshold < 0) { Reject(s, f, "a fixed route needs a positive quantity."); return; }
        r.QuantityPerMonth = QuantityPerMonth;
        r.Threshold = Threshold;
        r.OfferFloor = OfferFloor;
        r.MaxBuyPrice = MaxBuyPrice;
        r.Enabled = Enabled;
    }
}

/// <summary>One-off: put Quantity of the firm's stock in a town on offer there at a floor (farthings a unit; 0 = any price).</summary>
public sealed record OfferCommand(long Tick, string Firm, string City, string Good, long Quantity, long Floor = 0) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null || f.Bankrupt || !TryIndex(() => data.CityIndex(City), out int c) || !TryIndex(() => data.GoodIndex(Good), out int g))
        { Reject(s, f, "unknown firm, city or good."); return; }
        if (!data.Cities[c].HasMarket[g]) { Reject(s, f, $"{data.Cities[c].Name} has no market for {data.Goods[g].Name}."); return; }
        if (!s.Introduced(data, g)) { Reject(s, f, $"{data.Goods[g].Name} is not made or sold before {data.Goods[g].FromYear}."); return; }
        if (!Agencies.MayTrade(data, f, c)) { Reject(s, f, $"you have no agent at {data.Cities[c].Name}: open an agency there first."); return; }
        if (Logistics.Offer(data, s, f, c, g, Quantity, Floor) == 0) Reject(s, f, "nothing to offer in that warehouse.");
    }
}

public sealed record WithdrawOfferCommand(long Tick, string Firm, string City, string Good, long Quantity) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null || !TryIndex(() => data.CityIndex(City), out int c) || !TryIndex(() => data.GoodIndex(Good), out int g))
        { Reject(s, f, "unknown firm, city or good."); return; }
        if (Logistics.Withdraw(s, f, c, g, Quantity) == 0) Reject(s, f, "nothing on offer there.");
    }
}

/// <summary>Add economy.warehouseExpandTonnes of capacity to the firm's warehouse in a town, for economy.warehouseExpandFarthings.</summary>
public sealed record ExpandWarehouseCommand(long Tick, string Firm, string City) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null || f.Bankrupt || !TryIndex(() => data.CityIndex(City), out int c)) { Reject(s, f, "unknown firm or city."); return; }
        var e = data.Economy;
        if (e.WarehouseExpandTonnes <= 0) { Reject(s, f, "warehouses cannot be enlarged."); return; }
        if (f.Spendable < e.WarehouseExpandFarthings) { Reject(s, f, "not enough money to enlarge the warehouse."); return; }
        f.Cash -= e.WarehouseExpandFarthings;
        f.InvestmentThisMonth += e.WarehouseExpandFarthings;
        f.WarehouseTonnes[c] = Math2.SatAdd(f.WarehouseTonnes[c], e.WarehouseExpandTonnes);
        if (f.IsPlayer) s.Log(f.Index, $"Warehouse at {data.Cities[c].Name} enlarged to {f.WarehouseTonnes[c]} tons.");
    }
}
