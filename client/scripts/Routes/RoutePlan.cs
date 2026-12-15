using System;
using System.Collections.Generic;
using System.Linq;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Client.Routes;

/// <summary>The way between two towns for one good, as the route planner shows it.</summary>
public sealed record Leg(bool Reachable, string[] Path, string Modes, int LagDays, long CarriagePerUnit, long LossPermille,
    string? ClosedBecause, int NewsDays, long SpareTonnesPerMonth, long RatePerTonne = 0);

/// <summary>
/// One good on a planned route, per display lot (Ui.Lot): what one lot costs you to buy at the origin and fetches at the
/// destination (the quotes, so the bid-ask spread is in), carriage, and the most profitable month's load at today's prices.
/// </summary>
public sealed record GoodLine(Good Good, Leg Leg, bool MarketFrom, bool MarketTo, long BuyLot, long SellLot, long CarriageLot,
    long StockFrom, long Holding, long MaxUnits, long BestQty, long BestNet, long SmallNet, long MadeFrom = 0, long UsedTo = 0)
{
    /// <summary>Your own works touch this good on this route: they make it at the origin or use it at the destination.</summary>
    public bool Own => MadeFrom > 0 || UsedTo > 0;
    /// <summary>Delivered cost of a lot: what you pay at the origin plus carriage.</summary>
    public long Delivered => BuyLot + CarriageLot;
    /// <summary>What a lot fetches at the far end less its delivered cost, before your load's own effect on prices.</summary>
    public long Margin => SellLot - Delivered;
    public bool Tradeable => Leg.Reachable && MarketFrom && MarketTo;
    public bool Pays => Tradeable && BestNet > 0;
}

/// <summary>
/// Planning arithmetic for the route planner. Client-side only: it reads the snapshot and the sim's non-mutating quote
/// helpers (Simulation.Path / PathRisk / QuoteBuy / QuoteSell), so nothing here touches state or determinism.
/// </summary>
public static class RoutePlan
{
    public static string ModeName(string mode) => mode switch
    {
        "road" => "Road", "canal" or "river_canal" => "Canal", "rail" => "Rail", "coastal_sea" => "Coaster",
        "coastal_steam" => "Steamer", "ocean" => "Ocean", "ocean_steam" => "Ocean steam", _ => mode.Replace("_", " "),
    };

    public static Leg Leg(GameSession g, string from, string to, Good gd)
    {
        var (path, ratePerTonne) = g.Sim.Path(g.Data.CityIndex(from), g.Data.CityIndex(to), gd.Index);
        if (!path.Reachable) return new Leg(false, Array.Empty<string>(), "", 0, 0, 0, null, 0, 0);
        var (loss, closed) = g.Sim.PathRisk(path);
        var links = g.Snap.Links ?? Array.Empty<LinkSnapshot>();
        int news = 0;
        long spare = long.MaxValue;
        var modes = new List<string>();
        foreach (int li in path.Links)
        {
            if (li < 0 || li >= links.Count) continue;
            var l = links[li];
            news += l.NewsLagDays;
            if (l.WeeklyCapacityTonnes > 0) spare = Math.Min(spare, Math.Max(0, l.WeeklyCapacityTonnes - l.TonnesThisWeek) * GameClock.WeeksPerMonth);
            string m = ModeName(l.Mode);
            if (!modes.Contains(m)) modes.Add(m);
        }
        return new Leg(true, path.Cities.Select(i => g.Data.Cities[i].Id).ToArray(), string.Join(" + ", modes), path.LagDays,
            gd.WeightTonnes.MulRound(ratePerTonne), loss, closed, news, spare, ratePerTonne);
    }

    /// <summary>
    /// Net of one month's run of <paramref name="qty"/> units at today's prices, with this run's own price impact at both ends.
    /// Uninsured cargo carries the expected loss; insured cargo pays the premium (risk × 1.3) instead. Null when the run does
    /// not sell (goods go to your warehouse, so there is no sale to quote). Without buying, the goods come from your warehouse
    /// (e.g. your own works' output) at no cost here: the figure is the sale less carriage and risk.
    /// </summary>
    public static (long Net, long Cost, long Revenue, long Carriage, long Risk)? Run(GameSession g, string from, string to, Good gd, Leg leg,
        long qty, bool buy, bool sell, bool insure)
    {
        if (!sell || qty <= 0 || !leg.Reachable) return null;
        long cost = buy ? g.Sim.QuoteBuy(from, gd.Id, qty) : 0, revenue = g.Sim.QuoteSell(to, gd.Id, qty);
        long carriage = Freight(gd, leg, qty);
        long risk = leg.LossPermille <= 0 ? 0 : insure ? (buy ? cost : revenue) * leg.LossPermille / 1000 * 13 / 10 : revenue * leg.LossPermille / 1000;
        return (revenue - cost - carriage - risk, cost, revenue, carriage, risk);
    }

    /// <summary>Each weekly departure pays the rounded cost for its entire load, even for light goods.</summary>
    internal static long Freight(Good good, Leg leg, long quantity)
    {
        long cost = 0;
        for (int week = 0; week < GameClock.WeeksPerMonth; week++)
            cost += (good.WeightTonnes * GameClock.Slice(quantity, week, GameClock.WeeksPerMonth)).MulRound(leg.RatePerTonne);
        return cost;
    }

    /// <summary>Today's supply estimate. Earlier sends, offers and works may still change available stock.</summary>
    internal sealed record Supply(string City, Leg Way, long Own, long Kept, long Buy, long Purchase, long Freight,
        long MarketStock, bool HasMarket, int Earlier)
    {
        public long Units => Own + Buy;
        public long Outlay => Purchase + Freight;
    }

    internal static IEnumerable<Supply> Suppliers(GameSession g, string to, Good good, long quantity, bool buy)
    {
        if (!good.Tradable || !g.Known(good) || !g.HasAgency(to)) yield break;
        var orders = g.Player.Orders ?? Array.Empty<OrderSnapshot>();
        foreach (var c in g.Snap.Cities.Where(c => c.Id != to && g.HasAgency(c.Id)))
        {
            var way = Leg(g, c.Id, to, good);
            if (!way.Reachable || way.ClosedBecause != null) continue;
            var market = g.Market(c.Id, good.Id);
            long holding = g.Holding(c.Id, good.Id);
            long stock = market.Status == GoodStatus.Active ? market.Stock : 0;
            if (holding == 0 && market.Status != GoodStatus.Active) continue;
            var prior = orders.Where(x => x.City == c.Id && x.Good == good.Id && x.Enabled).ToList();
            long kept = Math.Min(holding, prior.Where(x => x.Kind == "keep").Sum(x => x.Holding));
            int earlier = prior.Count(x => x.Kind == "offer") +
                g.Snap.Routes.Count(r => r.Firm == g.Me && r.From == c.Id && r.Good == good.Id && r.Enabled);
            long available = Math.Min(quantity, MaxUnits(good, way, stock, holding - kept, buy));
            long own = Math.Min(holding - kept, available);
            long purchase = available > own ? g.Sim.QuoteBuy(c.Id, good.Id, available - own) : 0;
            yield return new Supply(c.Id, way, own, kept, available - own, purchase,
                Freight(good, way, available), stock, market.Status == GoodStatus.Active, earlier);
        }
    }

    /// <summary>Most a month's run can carry: origin stock (or your warehouse there), and the spare room on the busiest link.</summary>
    public static long MaxUnits(Good gd, Leg leg, long stockFrom, long holding, bool buy)
    {
        long goods = buy ? stockFrom + holding : holding;
        decimal w = gd.WeightTonnes.ToDecimal();
        long room = leg.SpareTonnesPerMonth == long.MaxValue || w <= 0 ? long.MaxValue : (long)(leg.SpareTonnesPerMonth / w);
        return Math.Max(0, Math.Min(goods, room));
    }

    /// <summary>The quantity (in display lots) that maximises a month's net at today's prices: a coarse scan, then a finer one.</summary>
    public static (long Qty, long Net) Best(GameSession g, string from, string to, Good gd, Leg leg, long max, bool insure)
    {
        long lot = Math.Max(1, Ui.Lot(gd));
        if (max < lot) return (0, 0);
        long bestQ = 0, bestNet = 0;
        void Try(long q)
        {
            q = Math.Clamp(q / lot * lot, lot, max / lot * lot);
            var r = Run(g, from, to, gd, leg, q, true, true, insure);
            if (r is { } v && v.Net > bestNet) { bestNet = v.Net; bestQ = q; }
        }
        const int steps = 16;
        for (int i = 1; i <= steps; i++) Try(max * i / steps);
        for (int i = 1; i <= 8; i++) Try(max >> (i + 4));   // small runs, where a thin market rewards restraint
        if (bestQ > 0)
        {
            long span = Math.Max(lot, max / steps);
            for (int i = -4; i <= 4; i++) Try(bestQ + span * i / 4);
        }
        return (bestQ, bestNet);
    }

    /// <summary>
    /// What your own works in a town made and used last month, by good id (recipe quantities × batches run; Cem: "show how
    /// much you're actually producing in a location").
    /// </summary>
    public static Dictionary<string, (long Made, long Used)> OwnFlows(GameSession g, string city)
    {
        var res = new Dictionary<string, (long Made, long Used)>();
        foreach (var b in g.Snap.Buildings.Where(b => b.Firm == g.Me && b.City == city))
        {
            var bt = g.Data.BuildingTypes[g.Data.BuildingTypeIndex(b.Type)];
            var method = g.Data.Technology is { Enabled: true } && b.Method != ""
                ? g.Data.Technology.Methods.FirstOrDefault(m => m.Id == b.Method) : null;
            var r = g.Data.Recipes[method?.Recipe ?? bt.Recipe];
            foreach (var o in r.Outputs) { var id = g.Data.Goods[o.Good].Id; res.TryGetValue(id, out var v); res[id] = (v.Made + o.Quantity * b.BatchesLastMonth, v.Used); }
            foreach (var i in r.Inputs) { var id = g.Data.Goods[i.Good].Id; res.TryGetValue(id, out var v); res[id] = (v.Made, v.Used + i.Quantity * b.BatchesLastMonth); }
        }
        return res;
    }

    /// <summary>Every good you could carry between two towns: your own works' goods first, then most profitable first.</summary>
    public static List<GoodLine> Lines(GameSession g, string from, string to, bool insure, IEnumerable<Good> goods)
    {
        var res = new List<GoodLine>();
        if (from == to) return res;
        var made = OwnFlows(g, from);
        var used = OwnFlows(g, to);
        foreach (var gd in goods)
        {
            var leg = Leg(g, from, to, gd);
            var mf = g.Market(from, gd.Id);
            var mt = g.Market(to, gd.Id);
            long holding = g.Holding(from, gd.Id);
            long max = MaxUnits(gd, leg, mf.Status == GoodStatus.Active ? mf.Stock : 0, holding, true);
            bool both = leg.Reachable && mf.Status == GoodStatus.Active && mt.Status == GoodStatus.Active;
            var (q, net) = both ? Best(g, from, to, gd, leg, max, insure) : (0, 0);
            long lot = Math.Max(1, Ui.Lot(gd));
            long buy = mf.Status == GoodStatus.Active ? (mf.Stock >= lot ? g.Sim.QuoteBuy(from, gd.Id, lot) : mf.PriceFarthings * lot) : 0;
            long sell = mt.Status == GoodStatus.Active ? g.Sim.QuoteSell(to, gd.Id, lot) : 0;
            long small = both ? Run(g, from, to, gd, leg, lot * 10, true, true, insure)?.Net ?? 0 : 0;
            res.Add(new GoodLine(gd, leg, mf.Status == GoodStatus.Active, mt.Status == GoodStatus.Active, buy, sell, leg.CarriagePerUnit * lot, mf.Stock, holding, max, q, net, small,
                made.TryGetValue(gd.Id, out var m) ? m.Made : 0, used.TryGetValue(gd.Id, out var u) ? u.Used : 0));
        }
        // Paying goods by best month; then the rest by how little a small load loses; goods with no trade last.
        return res.OrderByDescending(l => l.Own).ThenByDescending(l => l.Tradeable).ThenByDescending(l => l.Pays ? l.BestNet : l.SmallNet).ToList();
    }
}
