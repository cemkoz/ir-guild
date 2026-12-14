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
        int extraLevels = 0, appointed = 0;
        foreach (var b in s.Buildings)
            if (b.Firm == firm)
            {
                // Works run by an appointed family member or son-in-law don't draw on the head's span (Dynasty).
                if (Appointed(s, b)) { appointed++; continue; }
                extraLevels += b.Level - 1;
            }
        return Establishments(s, firm) - appointed + extraLevels / 2;
    }

    private static bool Appointed(WorldState s, Building b) =>
        s.Dynasty.Enabled && s.Dynasty.OfFirm(b.Firm) is { } fam && s.Dynasty.AppointeeOf(b.Id) is int id && id >= 0
        && s.Dynasty.People[id] is { Alive: true } p && (p.Family == fam.Index || Dynasty.DynastyManagement.IsSonInLaw(s.Dynasty, p, fam.Index));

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
        return AgencyLoss(data, Managed(data, s, firm));
    }

    /// <summary>Agency loss share at a given managed load: perSpan × (managed / span)^exponent, capped. Convex for exponent &gt; 1,
    /// so each establishment beyond the family's span costs more than the last.</summary>
    public static Fixed AgencyLoss(GameData data, int managed) => AgencyLoss(data.Economy, managed);

    public static Fixed AgencyLoss(Economy e, int managed)
    {
        if (managed <= 0 || e.FamilySpanOfControl <= 0) return Fixed.Zero;
        Fixed r = Fixed.Ratio(managed, e.FamilySpanOfControl), loss = e.AgencyLossPerSpan;
        for (int k = 0; k < Math2.MaxInt(1, e.AgencyLossExponent); k++)
        {
            loss = loss * r;
            if (loss > e.AgencyLossCap) return e.AgencyLossCap;
        }
        return loss > e.AgencyLossCap ? e.AgencyLossCap : loss;
    }

    /// <summary>True when a hired manager runs this works: it is beyond the family's span and no family member or son-in-law is appointed to it.</summary>
    public static bool IsManaged(GameData data, WorldState s, Building b)
    {
        int span = data.Economy.FamilySpanOfControl;
        if (span <= 0 || Appointed(s, b)) return false;
        int rank = 0;
        foreach (var o in s.Buildings) if (o.Firm == b.Firm && o.Id < b.Id && !Appointed(s, o)) rank++;
        return rank >= span;
    }

    /// <summary>Whether a Send order created now would rank beyond the family's span (as <see cref="IsManaged(GameData, WorldState, TradeRoute)"/> ranks it).</summary>
    public static bool NewRouteManaged(GameData data, WorldState s, int firm)
    {
        int span = data.Economy.FamilySpanOfControl;
        if (span <= 0) return false;
        int rank = 0;
        foreach (var o in s.Buildings) if (o.Firm == firm && !Appointed(s, o)) rank++;
        foreach (var o in s.Routes) if (o.Firm == firm) rank++;
        return rank >= span;
    }

    public static bool IsManaged(GameData data, WorldState s, TradeRoute r)
    {
        int span = data.Economy.FamilySpanOfControl;
        if (span <= 0) return false;
        int rank = 0;
        foreach (var o in s.Buildings) if (o.Firm == r.Firm && !Appointed(s, o)) rank++;
        foreach (var o in s.Routes) if (o.Firm == r.Firm && o.Id < r.Id) rank++;
        return rank >= span;
    }
}
