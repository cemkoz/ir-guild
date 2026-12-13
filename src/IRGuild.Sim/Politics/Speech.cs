using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Politics;

/// <summary>
/// A factual claim made in a speech, as extracted by the classifier or picked from the menu. Checked by code against
/// the world (never trusted). Kinds: "price" (City, Good, Value = farthings), "population" (City, Value = people),
/// "act_passed" (Act, Value = 1 passed / 0 not), "threat" (Value = permille), "bread" (Value = bread index in permille of normal).
/// </summary>
public sealed record Claim(string Kind, string? City = null, string? Good = null, string? Act = null, long Value = 0);

/// <summary>A rebuttal contesting claim number <c>Claim</c> (0-based) of another firm's speech.</summary>
public sealed record ClaimContest(string Firm, int Claim);

/// <summary>
/// What a speech does, as closed-list labels (Acts note §3b). The model (LLM or menu) produces only these; scores are
/// computed by <see cref="Persuasion"/>. Unknown ids are ignored. Flags: "manipulation", "anachronism", "off_topic".
/// </summary>
public sealed record SpeechLabels(string[] Addressees, string[] Frames, Claim[] Claims, string[] Flags, ClaimContest[]? Contests = null)
{
    public static readonly SpeechLabels Empty = new(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<Claim>(), Array.Empty<string>());
}

/// <summary>Deterministic speech scoring: labels → persuasion multiplier M ∈ [min, max] (Fixed arithmetic only).</summary>
public static class Persuasion
{
    internal static (bool True, bool Relevant) Check(GameData data, WorldState s, ActState act, Claim c)
    {
        var p = data.Politics;
        var def = act.Def >= 0 ? p.Acts[act.Def] : null;
        Fixed tol = p.ClaimTolerance;
        bool Near(long claimed, long actual) =>
            actual == 0 ? claimed == 0 : (claimed - actual < 0 ? actual - claimed : claimed - actual) <= tol.MulRound(actual < 0 ? -actual : actual);
        int city = -1, good = -1;
        if (c.City != null) for (int i = 0; i < data.Cities.Count; i++) if (data.Cities[i].Id == c.City) city = i;
        if (c.Good != null) for (int i = 0; i < data.Goods.Count; i++) if (data.Goods[i].Id == c.Good) good = i;
        switch (c.Kind)
        {
            case "price":
                if (city < 0 || good < 0) return (false, false);
                bool rel = def != null ? Array.IndexOf(def.RelevantGoods, good) >= 0 : act.Good == good;
                return (Near(c.Value, s.PriceFarthings[s.Ix(city, good)]), rel);
            case "population":
                if (city < 0) return (false, false);
                return (Near(c.Value, s.Population[city]), def != null && def.ThreatTrigger > Fixed.Zero);
            case "act_passed":
            {
                int ai = -1;
                for (int i = 0; i < s.Politics.Acts.Count; i++) if (s.Politics.Acts[i].Id == c.Act) ai = i;
                if (ai < 0) return (false, false);
                bool passed = s.Politics.Acts[ai].Stage == ActStage.Passed;
                bool relevant = def != null && s.Politics.Acts[ai].Def >= 0 && Array.IndexOf(def.Requires, s.Politics.Acts[ai].Def) >= 0;
                return ((c.Value != 0) == passed, relevant);
            }
            case "threat":
            {
                long actual = s.Politics.Threat.MulRound(1000);
                long d = c.Value - actual; if (d < 0) d = -d;
                return (d <= 150, def != null && (def.ThreatTrigger > Fixed.Zero || def.BreadTrigger > Fixed.Zero));
            }
            case "bread":
                return (Near(c.Value, (Fixed.One + s.Politics.BreadExcess).MulRound(1000)), def != null && def.BreadTrigger > Fixed.Zero);
            default:
                return (false, false);
        }
    }

    private static bool Has(string[] flags, string f) { foreach (var x in flags) if (x == f) return true; return false; }

    /// <summary>Persuasion multiplier for seat <paramref name="seat"/> of the open debate.</summary>
    internal static Fixed Multiplier(GameData data, WorldState s, Debate d, int seat)
    {
        var p = data.Politics;
        var ps = s.Politics;
        var bid = d.Bids[seat];
        if (bid.Abstained || bid.Speech is null) return Fixed.One;
        var act = ps.Acts[d.Act];
        int year = s.Year(data);
        var sp = bid.Speech;
        var rb = bid.Rebuttal ?? SpeechLabels.Empty;
        if (Has(sp.Flags, "manipulation") || Has(rb.Flags, "manipulation")) return p.DebateMin;

        // Factions addressed by anyone in the speech round (rebuttals may only address these).
        var addressedInDebate = new bool[p.Factions.Length];
        foreach (var b in d.Bids)
            if (b.Speech != null && !b.Abstained)
                foreach (var a in b.Speech.Addressees) { int f = p.FactionIndex(a); if (f >= 0) addressedInDebate[f] = true; }

        int anachronisms = Has(sp.Flags, "anachronism") ? 1 : 0;
        Fixed Score(SpeechLabels l, bool rebuttal)
        {
            var addr = new bool[p.Factions.Length];
            int nAddr = 0;
            foreach (var a in l.Addressees)
            {
                int f = p.FactionIndex(a);
                if (f < 0 || addr[f] || (rebuttal && !addressedInDebate[f])) continue;
                addr[f] = true; nAddr++;
            }
            var frames = new bool[p.Frames.Length];
            foreach (var fr in l.Frames)
            {
                int k = p.FrameIndex(fr);
                if (k < 0) continue;
                if (p.Frames[k].FromYear > year) { anachronisms++; continue; }
                frames[k] = true;
            }
            if (nAddr == 0) return Fixed.Zero;
            Fixed maxW = Fixed.Zero;
            foreach (var w in ps.FactionSeats) maxW = Fixed.Max(maxW, w);
            if (maxW.Raw == 0) return Fixed.Zero;
            Fixed total = Fixed.Zero;
            for (int f = 0; f < p.Factions.Length; f++)
            {
                if (!addr[f]) continue;
                bool any = false;
                Fixed best = Fixed.Zero;
                for (int k = 0; k < p.Frames.Length; k++)
                {
                    if (!frames[k]) continue;
                    // Diminishing returns: uses of this frame by your side in this debate, and by you in recent debates.
                    int uses = ps.FrameUses[d.Seats[seat] * p.Frames.Length + k];
                    for (int o = 0; o < d.Bids.Length; o++)
                        if (o != seat && d.Bids[o].Side == bid.Side && d.Bids[o].Speech is { } os && !d.Bids[o].Abstained && Array.IndexOf(os.Frames, p.Frames[k].Id) >= 0) uses++;
                    Fixed r = p.Frames[k].Receptivity[f];
                    for (int u = 0; u < uses && u < 16; u++) r = r * p.FrameDecay;
                    if (!any || r > best) { best = r; any = true; }
                }
                Fixed stake = act.Stakes.Length > f ? act.Stakes[f] : Fixed.Zero;
                if (stake < Fixed.Zero) stake = -stake;
                Fixed closeness = Fixed.Max(Fixed.Zero, Fixed.One - stake / p.SwingStakeBand);
                total += ps.FactionSeats[f] / maxW * closeness * best;
            }
            return total / Fixed.FromInt(nAddr);
        }

        Fixed score = Score(sp, false) + p.RebuttalWeight * Score(rb, true);

        // Evidence: true relevant claims count; false claims cost, more when refuted in rebuttal.
        Fixed evidence = Fixed.One;
        var myId = s.Firms[d.Seats[seat]].Id;
        for (int i = 0; i < sp.Claims.Length && i < p.MaxClaims; i++)
        {
            var (ok, rel) = Check(data, s, act, sp.Claims[i]);
            if (ok) { if (rel) evidence += p.EvidenceBonus; continue; }
            bool refuted = false;
            foreach (var other in d.Bids)
                if (other.Rebuttal?.Contests is { } cs)
                    foreach (var c in cs) if (c.Firm == myId && c.Claim == i) refuted = true;
            evidence -= refuted ? p.FalseClaimPenalty : p.FalseClaimPenalty / Fixed.FromInt(2);
        }
        if (rb.Contests is { } mine)
        {
            int n = 0;
            foreach (var c in mine)
            {
                if (n++ >= p.MaxClaims) break;
                int target = -1;
                for (int o = 0; o < d.Seats.Length; o++) if (s.Firms[d.Seats[o]].Id == c.Firm && o != seat) target = o;
                if (target < 0 || d.Bids[target].Speech is not { } ts || c.Claim < 0 || c.Claim >= ts.Claims.Length || c.Claim >= p.MaxClaims) continue;
                var (ok, _) = Check(data, s, act, ts.Claims[c.Claim]);
                evidence += ok ? -(p.FalseClaimPenalty / Fixed.FromInt(2)) : p.RefutationBonus;
            }
        }
        if (evidence < Fixed.Zero) evidence = Fixed.Zero;
        if (anachronisms > 2) anachronisms = 2;
        Fixed m = Fixed.One + p.DebateGain * score * evidence - p.AnachronismPenalty * anachronisms;
        if (Has(sp.Flags, "off_topic")) m = Fixed.Min(m, Fixed.One);
        return Fixed.Clamp(m, p.DebateMin, p.DebateMax);
    }

    /// <summary>
    /// Menu speech for AI families and the offline fallback's "suggest" button: address the largest swing faction with its
    /// most receptive available frame. Same labels, same scoring path.
    /// </summary>
    public static SpeechLabels Suggest(GameData data, WorldState s, string actId, int side)
    {
        var p = data.Politics; var ps = s.Politics;
        var act = ps.Acts.FirstOrDefault(a => a.Id == actId);
        if (act is null || p.Factions.Length == 0) return SpeechLabels.Empty;
        int year = s.Year(data);
        int bestF = -1; Fixed bestV = Fixed.Zero;
        for (int f = 0; f < p.Factions.Length; f++)
        {
            Fixed stake = act.Stakes[f]; if (stake < Fixed.Zero) stake = -stake;
            Fixed v = ps.FactionSeats[f] * Fixed.Max(Fixed.Zero, Fixed.One - stake / p.SwingStakeBand);
            if (bestF < 0 || v > bestV) { bestF = f; bestV = v; }
        }
        int bestK = -1; Fixed bestR = Fixed.Zero;
        for (int k = 0; k < p.Frames.Length; k++)
        {
            if (p.Frames[k].FromYear > year) continue;
            if (bestK < 0 || p.Frames[k].Receptivity[bestF] > bestR) { bestK = k; bestR = p.Frames[k].Receptivity[bestF]; }
        }
        return new SpeechLabels(new[] { p.Factions[bestF].Id }, bestK >= 0 ? new[] { p.Frames[bestK].Id } : Array.Empty<string>(),
            Array.Empty<Claim>(), Array.Empty<string>());
    }
}
