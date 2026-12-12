using IRGuild.Sim.Data;
using IRGuild.Sim.World;

namespace IRGuild.Sim;

/// <summary>Immutable read model for clients. Copying, so clients can hold it across ticks.</summary>
public sealed record WorldSnapshot(long Tick, int Year, int Month, IReadOnlyList<CitySnapshot> Cities,
    long PriceClampHits, long UnmetDemandUnits, int ShipmentsInTransit)
{
    internal static WorldSnapshot From(GameData data, WorldState s)
    {
        var cities = new List<CitySnapshot>(s.CityCount);
        for (int c = 0; c < s.CityCount; c++)
        {
            var markets = new List<MarketSnapshot>(s.GoodCount);
            for (int g = 0; g < s.GoodCount; g++)
                markets.Add(new MarketSnapshot(data.Goods[g].Id, s.Stock[s.Ix(c, g)], s.PriceFarthings[s.Ix(c, g)]));
            cities.Add(new CitySnapshot(data.Cities[c].Id, data.Cities[c].Name, s.Population[c], markets));
        }
        return new WorldSnapshot(s.Tick, s.Year(data), s.Month, cities, s.PriceClampHits, s.UnmetDemandUnits, s.InTransit.Count);
    }
}

public sealed record CitySnapshot(string Id, string Name, long Population, IReadOnlyList<MarketSnapshot> Markets);
public sealed record MarketSnapshot(string Good, long Stock, long PriceFarthings);
