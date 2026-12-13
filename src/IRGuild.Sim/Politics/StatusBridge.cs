using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Politics;

/// <summary>
/// The only place politics talks to the dynasty/status module (status-mechanic.md). Agreed interface with the dynasty
/// thread: IRGuild.Sim.Dynasty.StatusQuery { Sigma, Rank, SeatsHeld, SetSeatsHeld, AddStatus, StatusStock }.
/// Wired to StatusQuery (ADR-013); σ falls back to the family's wealth rank only when dynasty.json is absent.
/// </summary>
internal static class StatusBridge
{
    /// <summary>Positional status σ ∈ [0,1] of a family (firm index).</summary>
    public static Fixed Sigma(GameData data, WorldState s, int firm) =>
        s.Dynasty.Enabled ? Dynasty.StatusQuery.Sigma(data, s, firm) : WealthRank(data, s, firm);

    /// <summary>Fallback when the dynasty layer is off: percentile rank of (cash + plant) among solvent firms.</summary>
    private static Fixed WealthRank(GameData data, WorldState s, int firm)
    {
        long mine = Wealth(data, s, firm);
        int below = 0, n = 0;
        for (int f = 0; f < s.Firms.Count; f++)
        {
            if (s.Firms[f].Bankrupt || f == firm) continue;
            n++;
            if (Wealth(data, s, f) < mine) below++;
        }
        return n == 0 ? Fixed.Half : Fixed.Ratio(below, n);
    }

    private static long Wealth(GameData data, WorldState s, int f) => s.Firms[f].Cash + PoliticsSystem.PlantValue(data, s, f);

    /// <summary>Tell the dynasty module a family's seats in Parliament changed (StatusQuery.SetSeatsHeld).</summary>
    public static void SeatsChanged(WorldState s, int firm)
    {
        Dynasty.StatusQuery.SetSeatsHeld(s, firm, s.Politics.Boroughs[firm] + s.Politics.Seats[firm]);
    }

    /// <summary>Status gained or lost by a political act (StatusQuery.AddStatus). Negative allowed.</summary>
    public static void AddStatus(WorldState s, int firm, Fixed amount, string reason)
    {
        Dynasty.StatusQuery.AddStatus(s, firm, amount, reason);
    }
}
