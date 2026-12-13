using IRGuild.Sim.Commands;

namespace IRGuild.Playtest.Core;

public enum PlanKind { Hold, Build, Upgrade, Chain, Route, Close, Exploit, Retrofit }

/// <summary>
/// A candidate macro-action: a bundle of contract commands plus the features a policy scores it by.
/// Follow-ups are configuration steps that need ids not known yet (e.g. automation of a new building).
/// </summary>
public sealed record Plan(
    string Label,
    PlanKind Kind,
    IReadOnlyList<SimCommand> Commands,
    IReadOnlyList<FollowUp> FollowUps,
    long Outlay,                 // cash committed now (capex, or working capital for routes)
    long EstMonthlyProfit)       // at current prices, own price impact included
{
    /// <summary>Plots this plan needs: (city index, building type index), one entry per new building.</summary>
    public IReadOnlyList<(int City, int Type)> Plots { get; init; } = Array.Empty<(int, int)>();
    /// <summary>Gross monthly sales of the new activity, if known (used to price agency loss on it).</summary>
    public long EstMonthlyRevenue { get; init; }
    /// <summary>True when the new works would supply, or be supplied by, an own works in the same town.</summary>
    public bool Linked { get; init; }
    public double AnnualReturn => Outlay <= 0 ? (EstMonthlyProfit > 0 ? 10 : 0) : 12.0 * EstMonthlyProfit / Outlay;
    public static Plan Hold(long tick) => new("hold", PlanKind.Hold, Array.Empty<SimCommand>(), Array.Empty<FollowUp>(), 0, 0);
}

/// <summary>Set automation on the newest own building of a type in a city, once it exists.</summary>
public sealed record FollowUp(string City, string BuildingType, bool AutoBuyInputs, bool AutoSellOutputs, long AfterTick);
