using IRGuild.Sim.Data;
using IRGuild.Sim.Random;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Dynasty;

/// <summary>
/// Country seats (ADR-013 addendum "Country seats"): where a family's estate sits on the Britain map. A family gets a seat the
/// first time it holds land or begins a country house: a county near its firm's home town (background families: any county),
/// a generated name and a small offset. Drawn from a side stream keyed by the family index, so it never shifts other streams.
/// The seat is kept for good (selling the land does not move it) and passes with the estate to an heir-at-law.
/// </summary>
internal static class Seats
{
    /// <summary>Give a seat to every living family that holds land or a house and has none yet. Called from Recompute.</summary>
    internal static void Ensure(GameData data, WorldState s)
    {
        var sd = data.Dynasty!.File.Seats;
        if (sd.Counties.Count == 0) return;
        foreach (var fam in s.Dynasty.Families)
        {
            if (fam.SeatCounty >= 0 || fam.Extinct) continue;
            if (fam.Land.Count == 0 && fam.HouseStarted < 0) continue;
            Assign(data, s, fam);
        }
    }

    private static void Assign(GameData data, WorldState s, FamilyState fam)
    {
        var sd = data.Dynasty!.File.Seats;
        var rng = Rng.ForSubsystem(s.Dynasty.Seed ^ Rng.SplitMix64(0x5EA7_0000_0000UL + (ulong)(uint)fam.Index), "dynasty-seat");
        uint pick = rng.NextUInt(), name = rng.NextUInt(), dx = rng.NextUInt(), dy = rng.NextUInt();
        string? home = fam.Firm >= 0 ? data.Cities[s.Firms[fam.Firm].HomeCity].Id : null;
        var near = new List<int>();
        if (home != null)
            for (int i = 0; i < sd.Counties.Count; i++)
                if (sd.Counties[i].Near.Contains(home)) near.Add(i);
        fam.SeatCounty = near.Count > 0 ? near[(int)(pick % (uint)near.Count)] : (int)(pick % (uint)sd.Counties.Count);
        int names = Math2.MaxInt(1, sd.Stems.Count * sd.Endings.Count * sd.Kinds.Count);
        fam.SeatName = (int)(name % (uint)names);
        uint span = (uint)(2 * sd.Jitter + 1);
        fam.SeatDx = (int)(dx % span) - sd.Jitter;
        fam.SeatDy = (int)(dy % span) - sd.Jitter;
    }

    /// <summary>Pass the seat with the estate (heir-at-law).</summary>
    internal static void Transfer(FamilyState from, FamilyState to)
    {
        to.SeatCounty = from.SeatCounty; to.SeatName = from.SeatName; to.SeatDx = from.SeatDx; to.SeatDy = from.SeatDy;
    }

    internal static string Name(SeatsDef sd, int code)
    {
        if (sd.Stems.Count == 0 || sd.Endings.Count == 0 || sd.Kinds.Count == 0) return "";
        int stem = code % sd.Stems.Count; code /= sd.Stems.Count;
        int ending = code % sd.Endings.Count; code /= sd.Endings.Count;
        int kind = code % sd.Kinds.Count;
        return $"{sd.Stems[stem]}{sd.Endings[ending]} {sd.Kinds[kind]}";
    }
}
