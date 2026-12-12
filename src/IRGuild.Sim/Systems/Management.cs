using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>
/// Span of control (ADR-005). A family runs its first <see cref="Economy.FamilySpanOfControl"/> establishments
/// (works by id, then routes by id) itself. Each one beyond that needs a hired manager or agent, who draws a salary
/// and loses a share of output: L = min(cap, lossPerSpan × (load − span) / span), where load counts each site or
/// route once and each expansion level beyond the first as half a site. Control loss grows with size, so
/// returns to scale diminish; family members with know-how (later) widen the span and cut the loss.
/// Pure functions of state: nothing new is stored.
/// </summary>
public static class Management
{
    public static int Establishments(WorldState s, int firm)
    {
        int n = 0;
        foreach (var b in s.Buildings) if (b.Firm == firm) n++;
        foreach (var r in s.Routes) if (r.Firm == firm) n++;
        return n;
    }

    /// <summary>Management load: one per site or route, plus half a site per expansion level beyond the first.</summary>
    public static int Load(WorldState s, int firm)
    {
        int extraLevels = 0;
        foreach (var b in s.Buildings) if (b.Firm == firm) extraLevels += b.Level - 1;
        return Establishments(s, firm) + extraLevels / 2;
    }

    /// <summary>Load beyond the family's span (what drives the agency loss).</summary>
    public static int Managed(GameData data, WorldState s, int firm)
    {
        int span = data.Economy.FamilySpanOfControl;
        return span <= 0 ? 0 : Math2.MaxInt(0, Load(s, firm) - span);
    }

    /// <summary>Share of output lost at each hired-managed establishment of this firm.</summary>
    public static Fixed LossShare(GameData data, WorldState s, int firm)
    {
        var e = data.Economy;
        int managed = Managed(data, s, firm);
        if (managed == 0) return Fixed.Zero;
        Fixed loss = e.AgencyLossPerSpan * Fixed.Ratio(managed, e.FamilySpanOfControl);
        return loss > e.AgencyLossCap ? e.AgencyLossCap : loss;
    }

    public static bool IsManaged(GameData data, WorldState s, Building b)
    {
        int span = data.Economy.FamilySpanOfControl;
        if (span <= 0) return false;
        int rank = 0;
        foreach (var o in s.Buildings) if (o.Firm == b.Firm && o.Id < b.Id) rank++;
        return rank >= span;
    }

    public static bool IsManaged(GameData data, WorldState s, TradeRoute r)
    {
        int span = data.Economy.FamilySpanOfControl;
        if (span <= 0) return false;
        int rank = 0;
        foreach (var o in s.Buildings) if (o.Firm == r.Firm) rank++;
        foreach (var o in s.Routes) if (o.Firm == r.Firm && o.Id < r.Id) rank++;
        return rank >= span;
    }
}
