using IRGuild.Sim.Data;
using IRGuild.Sim.World;

namespace IRGuild.Sim;

/// <summary>
/// Whether a good is in play, so clients can hide the rest (Cem 2026-12-14; spec docs/specs/goods-visibility-ui.md).
/// Closed: the town has no market for it. NotYet: before the good's fromYear. Active: stock or goods on offer in the
/// market, or a works or background industry in the town makes it. Dormant: otherwise (introduced, but nothing to buy
/// and nobody makes it). Derived from state at snapshot time; adds no state.
/// </summary>
public enum GoodStatus { Closed, NotYet, Dormant, Active }

/// <summary>One good in the catalogue, with its national status: Active when any town's market is Active or any firm holds it.</summary>
public sealed record GoodSnapshot(string Id, string Name, string Category, string Unit, int FromYear, bool Tradable, GoodStatus Status)
{
    /// <summary>Sector id (GameData.Sectors: name, colour); one colour per sector across goods and works types.</summary>
    public string Sector { get; init; } = "";
}

internal static class SnapshotGoods
{
    /// <summary>Per city: does a firm's works (by its current method) or the town's background industry make the good?</summary>
    internal static bool[] MadeIn(GameData data, WorldState s, int good)
    {
        var made = new bool[s.CityCount];
        for (int c = 0; c < s.CityCount; c++)
            foreach (var ind in data.Cities[c].Industries)
                if (ind.BatchesPerMonth > 0 && Makes(data.Recipes[ind.Recipe], good)) { made[c] = true; break; }
        foreach (var b in s.Buildings)
            if (!made[b.City] && Makes(data.Recipes[Tech.Technology.Of(data, b).Recipe], good)) made[b.City] = true;
        return made;
    }

    private static bool Makes(Recipe r, int good)
    {
        foreach (var o in r.Outputs) if (o.Good == good) return true;
        return false;
    }

    internal static GoodStatus Market(GameData data, WorldState s, int c, int g, bool[] madeIn)
    {
        if (!data.Cities[c].HasMarket[g]) return GoodStatus.Closed;
        if (!s.Introduced(data, g)) return GoodStatus.NotYet;
        int ix = s.Ix(c, g);
        return s.Stock[ix] > 0 || s.OnOfferTotal(ix) > 0 || madeIn[c] ? GoodStatus.Active : GoodStatus.Dormant;
    }

    internal static GoodSnapshot Good(GameData data, WorldState s, int g, IReadOnlyList<GoodStatus> markets)
    {
        var good = data.Goods[g];
        GoodStatus status;
        if (!s.Introduced(data, g)) status = GoodStatus.NotYet;
        else if (markets.Any(m => m == GoodStatus.Active) || s.Firms.Any(f => Holds(s, f, g))) status = GoodStatus.Active;
        else status = GoodStatus.Dormant;
        return new GoodSnapshot(good.Id, good.Name, good.Category, good.Unit, good.FromYear, good.Tradable, status) { Sector = good.Sector };
    }

    private static bool Holds(WorldState s, Firm f, int g)
    {
        for (int c = 0; c < s.CityCount; c++)
        {
            int ix = s.Ix(c, g);
            if (f.Inventory[ix] > 0 || (ix < f.OnOffer.Length && f.OnOffer[ix] > 0)) return true;
        }
        return false;
    }

    /// <summary>
    /// Goods a firm deals in: held or on offer anywhere, made or used by its works (current method), carried on its
    /// routes, or named in its standing orders. Ordinal order.
    /// </summary>
    internal static IReadOnlyList<string> InPlay(GameData data, WorldState s, Firm f)
    {
        var used = new bool[s.GoodCount];
        for (int c = 0; c < s.CityCount; c++)
            for (int g = 0; g < s.GoodCount; g++)
            {
                int ix = s.Ix(c, g);
                if (f.Inventory[ix] != 0 || (ix < f.OnOffer.Length && f.OnOffer[ix] > 0)) used[g] = true;
            }
        foreach (var b in s.Buildings)
        {
            if (b.Firm != f.Index) continue;
            var r = data.Recipes[Tech.Technology.Of(data, b).Recipe];
            foreach (var q in r.Inputs) used[q.Good] = true;
            foreach (var q in r.Outputs) used[q.Good] = true;
        }
        foreach (var r in s.Routes) if (r.Firm == f.Index) used[r.Good] = true;
        foreach (var o in s.Orders) if (o.Firm == f.Index) used[o.Good] = true;
        var ids = new List<string>();
        for (int g = 0; g < s.GoodCount; g++) if (used[g]) ids.Add(data.Goods[g].Id);
        ids.Sort(StringComparer.Ordinal);
        return ids;
    }
}
