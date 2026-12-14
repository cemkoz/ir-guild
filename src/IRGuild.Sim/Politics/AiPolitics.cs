using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Politics;

/// <summary>
/// AI houses in Parliament: they bring in burden bills against rivals, human or AI alike, and spend to pass their own and to
/// block those aimed at them. Proposals come in <see cref="AiBills.ProposeMonth"/>, months before the session, so a targeted
/// house has time to lobby against them; the money is spent at the start of the session. Uses the same commands as players.
/// Randomness: one stream per year ("politics:ai:YEAR"), one draw per house index whatever the house's state, so nothing
/// persists between years and the hasher needs no new field.
/// </summary>
internal static class AiPolitics
{
    /// <param name="tuning">Tests only: replaces data's <see cref="AiBills"/>.</param>
    internal static void Propose(GameData data, WorldState s, int year, AiBills? tuning = null)
    {
        var ai = tuning ?? data.Politics.Ai; var ps = s.Politics;
        if (ai is null || ps.Debate != null) return;
        var rng = Random.Rng.ForSubsystem(s.Seed, "politics:ai:" + year);
        int n = ps.FirmCount, types = data.BuildingTypes.Count;
        var levels = new long[n * types];
        foreach (var b in s.Buildings) levels[b.Firm * types + b.Type] += b.Level;
        for (int fi = 0; fi < n; fi++)
        {
            Fixed draw = rng.NextUnit();   // always one draw per house
            var f = s.Firms[fi];
            if (!f.IsAi || f.Bankrupt || f.Cash < ai.MinCashFarthings) continue;
            if (year < PoliticsSystem.NextBillYear(data, s, fi)) continue;
            if (ps.Acts.Any(a => a.Kind == ActKind.Bill && a.Promoter == fi && a.Stage == ActStage.Proposed)) continue;
            int target = Target(s, ai, levels, types, fi);
            // One standing grudge per pair: no second burden on a house it already burdens (or is trying to).
            if (target >= 0 && ps.Acts.Any(a => a.Template == BillTemplate.Burden && a.Promoter == fi && a.TargetFirm == target
                    && a.Stage is ActStage.Proposed or ActStage.Passed)) continue;
            if (target < 0) continue;
            Fixed chance = Fixed.Min(ai.MaxChance, ai.ChancePerYear + ai.HostilityChance * ps.Hostility[fi * n + target]);
            if (draw >= chance) continue;
            var t = s.Firms[target];
            var cmd = new ProposeBillCommand(s.Tick, f.Id, "burden", TargetFirm: t.Id, Permille: ai.Permille);
            if (cmd.Run(data, s, f) is not null) continue;
            s.Log(target, $"{f.Name} has brought in a bill to burden your house: a levy of {ai.Permille / 10}% of your sales. Lobby against it before the session.");
        }
    }

    /// <summary>
    /// The rival a house most wants to burden: capacity in the house's own trades (works levels of the types it runs), plus its
    /// grudges (hostility × weight). Rivals with no sales are not worth a bill. Ties go to the lower index. -1 = none.
    /// </summary>
    internal static int Target(WorldState s, AiBills ai, long[] levels, int types, int fi)
    {
        var ps = s.Politics;
        int best = -1; Fixed bestScore = Fixed.Zero;
        for (int g = 0; g < ps.FirmCount; g++)
        {
            var r = s.Firms[g];
            if (g == fi || r.Bankrupt || r.LastMonth.Sales <= 0) continue;
            long overlap = 0;
            for (int t = 0; t < types; t++) if (levels[fi * types + t] > 0) overlap += levels[g * types + t];
            Fixed score = Fixed.FromInt(overlap) + ai.HostilityWeight * ps.Hostility[fi * ps.FirmCount + g];
            if (score > bestScore) { best = g; bestScore = score; }
        }
        return best;
    }

    /// <summary>
    /// At the start of the session: on each burden bill before the House, an AI target spends to block it and an AI promoter to
    /// pass it, each a share of a year's levy at stake, capped at a share of its cash.
    /// </summary>
    internal static void Lobby(GameData data, WorldState s, AiBills? tuning = null)
    {
        var ai = tuning ?? data.Politics.Ai; var ps = s.Politics;
        if (ai is null) return;
        foreach (var a in ps.Acts.ToList())
        {
            if (a.Kind != ActKind.Bill || a.Template != BillTemplate.Burden || a.Stage != ActStage.Proposed || a.TargetFirm < 0) continue;
            long stake = 12 * s.Firms[a.TargetFirm].LastMonth.Sales * a.Permille / 1000;
            Spend(data, s, a, a.TargetFirm, "no", ai.DefendShare.MulRound(stake), ai);
            if (a.Promoter >= 0) Spend(data, s, a, a.Promoter, "aye", ai.PromoteShare.MulRound(stake), ai);
        }
    }

    private static void Spend(GameData data, WorldState s, ActState a, int fi, string side, long want, AiBills ai)
    {
        var f = s.Firms[fi];
        if (!f.IsAi || f.Bankrupt || a.Stance[fi] != 0) return;
        long amount = long.Min(want, ai.MaxSpendShareOfCash.MulRound(long.Max(0, f.Cash)));
        new LobbyCommand(s.Tick, f.Id, a.Id, side, long.Max(0, amount)).Run(data, s, f);
    }
}
