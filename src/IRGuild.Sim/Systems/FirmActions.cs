using IRGuild.Sim.Data;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>Validated firm actions shared by player commands and the AI. Each returns false with a reason on rejection.</summary>
internal static class FirmActions
{
    public static bool CanBuildAt(GameData data, int city, BuildingType bt) =>
        bt.RequiresResource < 0 || data.Cities[city].HasResource[bt.RequiresResource];

    public static Building? Build(GameData data, WorldState s, Firm f, int city, int type, out string? error, bool free = false)
    {
        var bt = data.BuildingTypes[type];
        error = null;
        if (f.Bankrupt) error = "The firm is bankrupt.";
        else if (!CanBuildAt(data, city, bt))
            error = $"{char.ToUpperInvariant(Article(bt.Name)[0])}{Article(bt.Name)[1..]} {bt.Name} needs local {data.Goods[bt.RequiresResource].Name.ToLowerInvariant()} deposits, which {data.Cities[city].Name} lacks.";
        else if (!free && f.Cash < bt.BuildCostFarthings) error = $"Not enough cash to build {Article(bt.Name)} {bt.Name}.";
        if (error != null) return null;

        if (!free)
        {
            f.Cash -= bt.BuildCostFarthings;
            f.InvestmentThisMonth += bt.BuildCostFarthings;
        }
        var b = new Building { Id = s.NextEntityId++, Firm = f.Index, City = city, Type = type, BuiltTick = s.Tick };
        s.Buildings.Add(b);
        if (!free) s.Log(f.Index, $"{f.Name} built {Article(bt.Name)} {bt.Name} in {data.Cities[city].Name}.");
        return b;
    }

    internal static string Article(string noun) => "aeiouAEIOU".Contains(noun[0]) ? "an" : "a";

    public static long UpgradeCost(GameData data, Building b) => data.BuildingTypes[b.Type].BuildCostFarthings * b.Level;

    public static bool Upgrade(GameData data, WorldState s, Firm f, Building b, out string? error)
    {
        long cost = UpgradeCost(data, b);
        error = f.Cash < cost ? "Not enough cash to expand." : null;
        if (error != null) return false;
        f.Cash -= cost;
        f.InvestmentThisMonth += cost;
        b.Level++;
        s.Log(f.Index, $"{f.Name} expanded its {data.BuildingTypes[b.Type].Name} in {data.Cities[b.City].Name} to size {b.Level}.");
        return true;
    }

    public static void Demolish(GameData data, WorldState s, Firm f, Building b)
    {
        var bt = data.BuildingTypes[b.Type];
        long invested = 0;
        for (int l = 1; l <= b.Level; l++) invested += bt.BuildCostFarthings * l;
        long refund = data.Scenario.DemolishRefundShare.MulRound(invested);
        f.Cash += refund;
        s.Buildings.Remove(b);
        s.Log(f.Index, $"{f.Name} sold its {bt.Name} in {data.Cities[b.City].Name}.");
    }
}
