using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Random;

namespace IRGuild.Sim.World;

/// <summary>Goods in transit along a link. Arrive at <see cref="ArrivalTick"/>.</summary>
public readonly record struct Shipment(long ArrivalTick, int ToCity, int Good, long Quantity);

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
    public long[] PriceFarthings { get; }
    /// <summary>Annual supply shock multiplier per [city * goodCount + good].</summary>
    public Fixed[] SupplyShock { get; }
    public List<Shipment> InTransit { get; } = new();

    // Cumulative diagnostics (hashed too, they are part of state).
    public long PriceClampHits { get; internal set; }
    public long UnmetDemandUnits { get; internal set; }

    internal Rng ShockRng { get; }

    public WorldState(GameData data, ulong seed)
    {
        Seed = seed;
        GoodCount = data.Goods.Count;
        CityCount = data.Cities.Count;
        Population = data.Cities.Select(c => c.Population1770).ToArray();
        Stock = new long[CityCount * GoodCount];
        PriceFarthings = new long[CityCount * GoodCount];
        SupplyShock = new Fixed[CityCount * GoodCount];
        for (int c = 0; c < CityCount; c++)
            for (int g = 0; g < GoodCount; g++)
            {
                Stock[Ix(c, g)] = data.Cities[c].InitialStock[g];
                PriceFarthings[Ix(c, g)] = data.Goods[g].BasePriceFarthings;
                SupplyShock[Ix(c, g)] = Fixed.One;
            }
        ShockRng = Rng.ForSubsystem(seed, "supply-shocks");
    }

    public int Ix(int city, int good) => city * GoodCount + good;

    public int Year(GameData data) => data.Economy.StartYear + (int)(Tick / 12);
    public int Month => (int)(Tick % 12);

    /// <summary>Population relative to 1770, used to scale capacities in Phase 0.</summary>
    public Fixed GrowthFactor(GameData data, int city) =>
        Fixed.Ratio(Population[city], data.Cities[city].Population1770);
}
