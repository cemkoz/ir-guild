using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>
/// Freight, capacity and routing (ADR-007). Each link is worked in eras (road, then canal, then rail), chosen by year.
/// Freight per tonne = miles × rate(mode, class) + terminal charges. A link carries at most a quarter of its monthly
/// capacity each week, shared by every carrier and firm; above the congestion threshold its rate rises linearly to
/// (1 + premium) at full use. Paths are cheapest-cost routes per freight class, rebuilt when an era changes.
/// </summary>
public static class Transport
{
    public static LinkEra Era(GameData data, WorldState s, int link) => data.Links[link].Eras[s.LinkEra[link]];

    /// <summary>
    /// Weeks a carrier's news of the far end is behind (ADR-023). Overland, the post outruns the freight and news is
    /// fresh within the week; by sea, news comes with the ships (the era's passage). Zero once the telegraph or a cable
    /// joins the link. Capped at the history the sim keeps.
    /// </summary>
    public static int NewsLagWeeks(GameData data, WorldState s, int link)
    {
        var l = data.Links[link];
        if (l.TelegraphYear > 0 && s.Year(data) >= l.TelegraphYear) return 0;
        var e = Era(data, s, link);
        if (e.Mode is not ("coastal_sea" or "coastal_steam" or "ocean" or "ocean_steam")) return 0;
        return Math2.MinInt(e.LagDays / GameClock.DaysPerWeek, WorldState.NewsWeeks - 1);
    }

    public static long WeeklyCapacity(GameData data, WorldState s, int link) =>
        Era(data, s, link).CapacityTonnesPerMonth / GameClock.WeeksPerMonth;

    public static long BaseCost(GameData data, WorldState s, int link, bool bulk)
    {
        var e = Era(data, s, link);
        return bulk ? e.BulkFarthingsPerTonne : e.MerchandiseFarthingsPerTonne;
    }

    /// <summary>1 + premium × (u − θ)/(1 − θ) for utilisation u above the threshold θ.</summary>
    public static Fixed CongestionFactor(GameData data, WorldState s, int link)
    {
        long cap = Math2.MaxLong(1, WeeklyCapacity(data, s, link));
        Fixed u = Fixed.Ratio(s.LinkTonnesThisWeek[link], cap);
        Fixed th = data.Economy.CongestionThreshold;
        if (u <= th) return Fixed.One;
        if (u > Fixed.One) u = Fixed.One;
        return Fixed.One + Era(data, s, link).CongestionPremium * ((u - th) / (Fixed.One - th));
    }

    public static long CostNow(GameData data, WorldState s, int link, bool bulk) =>
        CongestionFactor(data, s, link).MulRound(BaseCost(data, s, link, bulk));

    public static long RemainingTonnes(GameData data, WorldState s, int link) =>
        Math2.MaxLong(0, WeeklyCapacity(data, s, link) - s.LinkTonnesThisWeek[link]);

    public static PathInfo Path(GameData data, WorldState s, int from, int to, int good) =>
        data.Goods[good].Tradable ? Paths(data, s)[data.Goods[good].Bulk ? 0 : 1][from, to] : PathInfo.Unreachable;

    /// <summary>Freight per tonne along a path at this week's congestion.</summary>
    public static long PathCostNow(GameData data, WorldState s, PathInfo p, bool bulk)
    {
        long c = 0;
        foreach (int l in p.Links) c += CostNow(data, s, l, bulk);
        return c;
    }

    public static long PathRemainingTonnes(GameData data, WorldState s, PathInfo p)
    {
        long r = long.MaxValue;
        foreach (int l in p.Links) r = Math2.MinLong(r, RemainingTonnes(data, s, l));
        return p.Links.Length == 0 ? 0 : r;
    }

    /// <summary>Chance a cargo on this path is lost: 1 − Π(1 − loss) over its links (ADR-008).</summary>
    public static Fixed PathLossRate(GameData data, WorldState s, PathInfo p)
    {
        Fixed survive = Fixed.One;
        foreach (int l in p.Links) survive = survive * (Fixed.One - Era(data, s, l).LossRate);
        return Fixed.One - survive;
    }

    /// <summary>The first link on the path closed to private firms (a chartered monopoly), or −1.</summary>
    public static int ClosedLink(GameData data, WorldState s, PathInfo p)
    {
        foreach (int l in p.Links) if (!Era(data, s, l).PrivateTrade) return l;
        return -1;
    }

    /// <summary>Deterministic loss draw for one cargo: its own RNG stream keyed by tick, owner, route and good.</summary>
    public static bool DrawLoss(WorldState s, Fixed lossRate, int firm, int from, int to, int good)
    {
        if (lossRate <= Fixed.Zero) return false;
        var rng = Random.Rng.ForSubsystem(s.Seed, $"wreck:{s.Tick}:{firm}:{from}:{to}:{good}");
        return rng.NextUnit() < lossRate;
    }

    public static void Use(WorldState s, PathInfo p, long tonnes)
    {
        foreach (int l in p.Links) s.LinkTonnesThisWeek[l] += tonnes;
    }

    /// <summary>Set each link's era from the current year. Returns true if any changed (and logs openings).</summary>
    internal static bool UpdateEras(GameData data, WorldState s, bool log)
    {
        int year = s.Year(data);
        bool changed = false;
        for (int l = 0; l < data.Links.Count; l++)
        {
            var eras = data.Links[l].Eras;
            int e = 0;
            // A canal or railway era waits for its project (ADR-021); other eras open on their date.
            for (int i = 0; i < eras.Length; i++) if (Lines.LineSystem.EraAllowed(data, s, l, i, year)) e = i;
            if (e == s.LinkEra[l]) continue;
            s.LinkEra[l] = e;
            changed = true;
            if (log)
            {
                var link = data.Links[l];
                string what = eras[e].Notes ?? $"a new {eras[e].Mode.Replace('_', ' ')} service";
                s.Log(-1, $"{data.Cities[link.CityA].Name}–{data.Cities[link.CityB].Name}: {what} opens. Carriage now {eras[e].LagDays} day(s).");
            }
        }
        return changed;
    }

    /// <summary>[class (0 bulk, 1 merchandise)][from, to]. Derived from eras; cached on state (not hashed).</summary>
    public static PathInfo[][,] Paths(GameData data, WorldState s)
    {
        var cache = s.PathCache;
        if (cache.Paths is not null && cache.Eras is not null && cache.Eras.AsSpan().SequenceEqual(s.LinkEra)) return cache.Paths;
        cache.Eras = (int[])s.LinkEra.Clone();
        cache.Paths = new[] { ShortestPaths(data, s, bulk: true), ShortestPaths(data, s, bulk: false) };
        return cache.Paths;
    }

    /// <summary>Dijkstra from every city on uncongested freight; ties broken by lower lag then lower city index.</summary>
    private static PathInfo[,] ShortestPaths(GameData data, WorldState s, bool bulk)
    {
        int n = data.Cities.Count;
        var result = new PathInfo[n, n];
        for (int src = 0; src < n; src++)
        {
            var cost = new long[n];
            var lag = new int[n];
            var prev = new int[n];
            var prevLink = new int[n];
            var done = new bool[n];
            for (int i = 0; i < n; i++) { cost[i] = long.MaxValue; prev[i] = -1; prevLink[i] = -1; }
            cost[src] = 0;
            for (int iter = 0; iter < n; iter++)
            {
                int u = -1;
                for (int i = 0; i < n; i++)
                    if (!done[i] && cost[i] != long.MaxValue &&
                        (u < 0 || cost[i] < cost[u] || (cost[i] == cost[u] && lag[i] < lag[u]))) u = i;
                if (u < 0) break;
                done[u] = true;
                foreach (var l in data.Links)
                {
                    int v = l.CityA == u ? l.CityB : l.CityB == u ? l.CityA : -1;
                    if (v < 0 || done[v]) continue;
                    long nc = cost[u] + BaseCost(data, s, l.Index, bulk);
                    int nl = lag[u] + Era(data, s, l.Index).LagDays;
                    if (nc < cost[v] || (nc == cost[v] && nl < lag[v])) { cost[v] = nc; lag[v] = nl; prev[v] = u; prevLink[v] = l.Index; }
                }
            }
            for (int dst = 0; dst < n; dst++)
            {
                if (cost[dst] == long.MaxValue || dst == src)
                {
                    result[src, dst] = new PathInfo(dst == src, 0, 0, dst == src ? new[] { src } : Array.Empty<int>(), Array.Empty<int>());
                    continue;
                }
                var hops = new List<int>();
                var ls = new List<int>();
                for (int v = dst; v >= 0; v = prev[v]) { hops.Add(v); if (prevLink[v] >= 0) ls.Add(prevLink[v]); }
                hops.Reverse();
                ls.Reverse();
                result[src, dst] = new PathInfo(true, cost[dst], lag[dst], hops.ToArray(), ls.ToArray());
            }
        }
        return result;
    }
}
