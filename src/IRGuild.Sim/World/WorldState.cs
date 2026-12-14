using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Random;

namespace IRGuild.Sim.World;

/// <summary>
/// Goods in transit. Firm = -1 for the background carriers (arrive in the market); otherwise the goods arrive
/// in that firm's warehouse, and are sold on arrival when SellOnArrival is set.
/// </summary>
public readonly record struct Shipment(long ArrivalTick, int ToCity, int Good, long Quantity, int Firm = -1, bool SellOnArrival = false)
{
    public int FromCity { get; init; }
    public long DepartTick { get; init; }
    /// <summary>Decided at departure (ADR-008): the cargo will not arrive.</summary>
    public bool Lost { get; init; }
    /// <summary>Sum the underwriters pay if the cargo is lost (0 = uninsured).</summary>
    public long InsuredValue { get; init; }
    /// <summary>Floor for goods put on offer on arrival (ADR-027); 0 = any price.</summary>
    public long OfferFloor { get; init; }
    /// <summary>The Send order (TradeRoute id) that dispatched it; −1 for carriers' cargoes (ADR-040).</summary>
    public long RouteId { get; init; } = -1;
}

/// <summary>
/// The complete mutable state of the world. Everything here is hashed by StateHasher;
/// anything that influences the future MUST live here (not in system-local statics),
/// or save/load and lockstep break.
/// Layout: dense arrays indexed [city * goodCount + good], canonical order from GameData.
/// </summary>
public sealed class WorldState
{
    public ulong Seed { get; }
    public long Tick { get; internal set; }
    public int GoodCount { get; }
    public int CityCount { get; }

    public long[] Population { get; }
    public long[] Stock { get; }
    /// <summary>Cumulative units made per [city·goods + good] by background producers and firms' works (output metrics; ADR-018).</summary>
    public long[] Produced { get; }
    /// <summary>Town population when each good came in (ADR-020): 1770 for the original goods, else set when its markets open. Indexed like Stock.</summary>
    public long[] IntroPopulation { get; }
    public long[] PriceFarthings { get; }
    /// <summary>Annual supply shock multiplier per [city * goodCount + good].</summary>
    /// <summary>Incumbent capacity left, per town × industry slot (ADR-031 draft, exit mode only; empty otherwise).</summary>
    public Fixed[] IncumbentCapacity { get; }
    /// <summary>Cumulative operating losses of incumbents (farthings; ADR-031 draft probe).</summary>
    public long IncumbentLossFarthings { get; set; }
    public Fixed[] SupplyShock { get; }
    /// <summary>This year's drawn supply shock, phased into <see cref="SupplyShock"/> over August–October as the harvest becomes known.</summary>
    public Fixed[] SupplyShockNext { get; }
    public List<Shipment> InTransit { get; } = new();
    /// <summary>Cumulative secular-trend multipliers per [city·goods + good] (ADR-004, city-scoped since ADR-008).</summary>
    public Fixed[] SupplyTrend { get; }
    public Fixed[] DemandTrend { get; }
    /// <summary>This year's realised growth rate per trend (0 when inactive), indexed like GameData.Trends.</summary>
    public Fixed[] TrendRate { get; }
    /// <summary>Each trend's own cumulative level (what the trend has done so far), indexed like GameData.Trends.</summary>
    public Fixed[] TrendLevel { get; }
    internal Rng[] TrendRng { get; }

    // Cumulative diagnostics (hashed too, they are part of state).
    public long PriceClampHits { get; internal set; }
    public long UnmetDemandUnits { get; internal set; }

    /// <summary>Parliament and politics (ADR-011). Created with 0 firms here; Simulation re-creates it once firms exist.</summary>
    public Politics.PoliticsState Politics { get; internal set; }

    internal Rng ShockRng { get; }
    internal Rng AiRng { get; }
    /// <summary>Index into Scenario.AiDifficulties: how capable the rival houses are (ADR-015). Fixed at setup.</summary>
    public int AiDifficulty { get; internal set; }

    public List<Firm> Firms { get; } = new();
    public List<Building> Buildings { get; } = new();
    public List<TradeRoute> Routes { get; } = new();
    /// <summary>Warehouse standing orders (ADR-027), in creation order; evaluated by Priority.</summary>
    public List<WarehouseOrder> Orders { get; } = new();
    /// <summary>Units drawn from dealers' stock this week, per market (households, firms, carriers, background works; ADR-027).</summary>
    public long[] Offtake { get; }
    /// <summary>Last week's <see cref="Offtake"/>: what paced selling's absorption is sized on.</summary>
    public long[] OfftakeLastWeek { get; }
    /// <summary>Weekly moving average of <see cref="Offtake"/> (a quarter of each week's change): absorption never collapses to
    /// nothing in a week when background works happen to pause (ADR-027 calibration).</summary>
    public long[] OfftakeAvg { get; }
    public List<GameEvent> Events { get; } = new();
    public long NextEntityId { get; internal set; } = 1;
    /// <summary>Families, people, marriages and status (src/IRGuild.Sim/Dynasty). Disabled when the data has no dynasty.json.</summary>
    public Dynasty.DynastyState Dynasty { get; internal set; } = IRGuild.Sim.Dynasty.DynastyState.Disabled();
    /// <summary>Background mix of production methods (ADR-012).</summary>
    public Tech.TechnologyState Technology { get; internal set; }
    /// <summary>Banks, loan contracts and panics (ADR-014). Disabled when the data has no lenders.json.</summary>
    public Systems.CreditState Credit { get; internal set; } = Systems.CreditState.Disabled();
    /// <summary>Canal and railway projects (ADR-021).</summary>
    public Lines.LinesState Lines { get; internal set; } = IRGuild.Sim.Lines.LinesState.Disabled();
    /// <summary>Town wage levels (ADR-017). Disabled when the data has no wages.json.</summary>
    public Systems.WageState Wages { get; internal set; } = Systems.WageState.Disabled();
    /// <summary>Endogenous town growth (ADR-026).</summary>
    public Systems.TownState Towns { get; internal set; } = Systems.TownState.Disabled();
    public Systems.BoomState Booms { get; internal set; } = Systems.BoomState.Disabled();
    /// <summary>Newspapers (ADR-030). Disabled when the data has no newspapers.json.</summary>
    public IRGuild.Sim.Press.PressState Press { get; internal set; } = IRGuild.Sim.Press.PressState.Disabled();
    public const int MaxEvents = 200;

    /// <summary>Derived price-curve constants (pure function of data + target stock). Not state: not hashed, rebuilt on clone.</summary>
    internal sealed class PriceCurveCache(int n)
    {
        public readonly long[] Target = Enumerable.Repeat(-1L, n).ToArray();
        public readonly long[] SCeil = new long[n], SFloor = new long[n], GCeil = new long[n], GFloor = new long[n];
    }
    internal PriceCurveCache CurveCache { get; }

    /// <summary>Current era index per link (ADR-007).</summary>
    public int[] LinkEra { get; }
    /// <summary>Tonnes moved over each link this week by all carriers and firms; reset at each week start.</summary>
    public long[] LinkTonnesThisWeek { get; }
    /// <summary>Background carriers' standing weekly flow per [(link·2 + direction)·goods + good] (ADR-007).</summary>
    public long[] CarrierFlow { get; }
    /// <summary>Slow average of CarrierFlow (economy.carrierFlowMemory); empty when off.</summary>
    public long[] CarrierFlowAvg { get; }
    /// <summary>Weekly stock by market, a ring of <see cref="NewsWeeks"/> weeks (ADR-023): what news from a far market can tell a carrier.</summary>
    public long[] StockHistory { get; }
    /// <summary>Weeks of carrier trading so far (indexes <see cref="StockHistory"/>).</summary>
    public long NewsWeek { get; internal set; }
    public const int NewsWeeks = 24;

    /// <summary>Derived shortest paths for the current eras. Not state: not hashed, rebuilt on demand.</summary>
    internal sealed class TransportPathCache
    {
        public int[]? Eras;
        public PathInfo[][,]? Paths;
    }
    internal TransportPathCache PathCache { get; } = new();

    internal void Log(int firm, string message)
    {
        Events.Add(new GameEvent(Tick, firm, message));
        if (Events.Count > MaxEvents) Events.RemoveRange(0, Events.Count - MaxEvents);
    }

    internal static int IncumbentStride(GameData data)
    {
        int n = 1;
        foreach (var c in data.Cities) if (c.Industries.Length > n) n = c.Industries.Length;
        return n;
    }

    public WorldState(GameData data, ulong seed)
    {
        Seed = seed;
        GoodCount = data.Goods.Count;
        CityCount = data.Cities.Count;
        Population = data.Cities.Select(c => c.Population1770).ToArray();
        Stock = new long[CityCount * GoodCount];
        Produced = new long[CityCount * GoodCount];
        IntroPopulation = new long[CityCount * GoodCount];
        for (int c = 0; c < CityCount; c++) for (int g = 0; g < GoodCount; g++) IntroPopulation[c * GoodCount + g] = Population[c];
        PriceFarthings = new long[CityCount * GoodCount];
        Offtake = new long[CityCount * GoodCount];
        OfftakeLastWeek = new long[CityCount * GoodCount];
        OfftakeAvg = new long[CityCount * GoodCount];
        IncumbentCapacity = data.Economy.IncumbentMode == 3
            ? Enumerable.Repeat(Fixed.One, CityCount * IncumbentStride(data)).ToArray() : Array.Empty<Fixed>();
        SupplyShock = new Fixed[CityCount * GoodCount];
        SupplyShockNext = new Fixed[CityCount * GoodCount];
        SupplyTrend = Enumerable.Repeat(Fixed.One, CityCount * GoodCount).ToArray();
        DemandTrend = Enumerable.Repeat(Fixed.One, CityCount * GoodCount).ToArray();
        TrendRate = new Fixed[data.Trends.Count];
        TrendLevel = Enumerable.Repeat(Fixed.One, data.Trends.Count).ToArray();
        // One stream per trend, so adding a trend never shifts another's draws.
        TrendRng = data.Trends.Select(t => Rng.ForSubsystem(seed, "trend:" + t.Id)).ToArray();
        for (int c = 0; c < CityCount; c++)
            for (int g = 0; g < GoodCount; g++)
            {
                Stock[Ix(c, g)] = data.Cities[c].InitialStock[g];
                PriceFarthings[Ix(c, g)] = data.Goods[g].BasePriceFarthings;
                SupplyShock[Ix(c, g)] = Fixed.One;
                SupplyShockNext[Ix(c, g)] = Fixed.One;
            }
        CurveCache = new PriceCurveCache(CityCount * GoodCount);
        LinkEra = new int[data.Links.Count];
        LinkTonnesThisWeek = new long[data.Links.Count];
        CarrierFlow = new long[data.Links.Count * 2 * GoodCount];
        CarrierFlowAvg = data.Economy.CarrierFlowMemory > Numerics.Fixed.Zero ? new long[CarrierFlow.Length] : Array.Empty<long>();
        StockHistory = new long[NewsWeeks * CityCount * GoodCount];
        ShockRng = Rng.ForSubsystem(seed, "supply-shocks");
        AiRng = Rng.ForSubsystem(seed, "ai-firms");
        Politics = global::IRGuild.Sim.Politics.PoliticsState.Create(data, seed, 0, false);
        Technology = Tech.TechnologyState.Create(data);
    }

    /// <summary>Deep copy. Everything reachable from state is copied; GameData is immutable and shared.</summary>
    private WorldState(WorldState o)
    {
        Seed = o.Seed; Tick = o.Tick; GoodCount = o.GoodCount; CityCount = o.CityCount;
        Population = (long[])o.Population.Clone();
        Stock = (long[])o.Stock.Clone();
        Produced = (long[])o.Produced.Clone();
        IntroPopulation = (long[])o.IntroPopulation.Clone();
        PriceFarthings = (long[])o.PriceFarthings.Clone();
        IncumbentCapacity = (Numerics.Fixed[])o.IncumbentCapacity.Clone();
        IncumbentLossFarthings = o.IncumbentLossFarthings;
        SupplyShock = (Numerics.Fixed[])o.SupplyShock.Clone();
        SupplyShockNext = (Numerics.Fixed[])o.SupplyShockNext.Clone();
        SupplyTrend = (Fixed[])o.SupplyTrend.Clone();
        DemandTrend = (Fixed[])o.DemandTrend.Clone();
        TrendRate = (Fixed[])o.TrendRate.Clone();
        TrendLevel = (Fixed[])o.TrendLevel.Clone();
        TrendRng = o.TrendRng.Select(r => r.Clone()).ToArray();
        InTransit = new List<Shipment>(o.InTransit);
        PriceClampHits = o.PriceClampHits;
        UnmetDemandUnits = o.UnmetDemandUnits;
        ShockRng = o.ShockRng.Clone();
        AiRng = o.AiRng.Clone();
        AiDifficulty = o.AiDifficulty;
        Firms = o.Firms.Select(f => f.Clone()).ToList();
        Buildings = o.Buildings.Select(b => b.Clone()).ToList();
        Routes = o.Routes.Select(r => r.Clone()).ToList();
        Orders = o.Orders.Select(r => r.Clone()).ToList();
        Offtake = (long[])o.Offtake.Clone();
        OfftakeLastWeek = (long[])o.OfftakeLastWeek.Clone();
        OfftakeAvg = (long[])o.OfftakeAvg.Clone();
        Events = new List<GameEvent>(o.Events);
        NextEntityId = o.NextEntityId;
        Dynasty = o.Dynasty.Clone();
        Credit = o.Credit.Clone();
        Lines = o.Lines.Clone();
        Wages = o.Wages.Clone();
        Towns = o.Towns.Clone();
        Booms = o.Booms.Clone();
        Press = o.Press.Clone();
        CurveCache = new PriceCurveCache(CityCount * GoodCount);
        LinkEra = (int[])o.LinkEra.Clone();
        LinkTonnesThisWeek = (long[])o.LinkTonnesThisWeek.Clone();
        CarrierFlow = (long[])o.CarrierFlow.Clone();
        CarrierFlowAvg = (long[])o.CarrierFlowAvg.Clone();
        StockHistory = (long[])o.StockHistory.Clone();
        NewsWeek = o.NewsWeek;
        Politics = o.Politics.Clone();
        Technology = o.Technology.Clone();
    }

    internal WorldState Clone() => new(this);

    public int Ix(int city, int good) => city * GoodCount + good;

    /// <summary>All firms' goods on offer in a market (ADR-027). The price reads stock + κ × this.</summary>
    public long OnOfferTotal(int ix)
    {
        long t = 0;
        foreach (var f in Firms) if (f.OnOffer.Length > ix) t = Math2.SatAdd(t, f.OnOffer[ix]);
        return t;
    }

    public int Year(GameData data) => data.Economy.StartYear + (int)(Tick / GameClock.DaysPerYear);
    public int Month => GameClock.MonthOfYear(Tick);
    public int DayOfMonth => GameClock.DayOfMonth(Tick);

    /// <summary>Population relative to 1770, used to scale capacities in Phase 0.</summary>
    /// <summary>Whether a good exists yet (ADR-019).</summary>
    public bool Introduced(GameData data, int good) => Year(data) >= data.Goods[good].FromYear;

    public Fixed GrowthFactor(GameData data, int city) =>
        Fixed.Ratio(Population[city], data.Cities[city].Population1770);

    /// <summary>Population relative to when the good came in (ADR-020): background capacity and market depth of a
    /// good introduced after 1770 grow with the town from its introduction, not from 1770. Same as GrowthFactor for 1770 goods.</summary>
    public Fixed GrowthFactor(GameData data, int city, int good) =>
        Fixed.Ratio(Population[city], Math2.MaxLong(1, IntroPopulation[Ix(city, good)]));
}
