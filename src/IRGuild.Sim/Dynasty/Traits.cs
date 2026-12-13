using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Random;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Dynasty;

/// <summary>
/// Character traits (ADR-013 addendum "Character traits"). Drawn once, at birth, from a side stream keyed by the person's id,
/// so adding traits never shifts the demography or marriage streams. Each heritable trait of either parent passes with
/// probability inheritChance; then each trait may be drawn fresh at its prevalence × the birth class's boost. Traits of one
/// group exclude each other; at most maxPerPerson; anyone left with none gets one flavour trait. Effects are small and
/// multiplicative: a family's choices follow its head (drawings follow the head and wife).
/// </summary>
public static class Traits
{
    internal static ulong Draw(DynastyData dd, ulong seed, DynastyState st, Person p, SocialClass birthClass, bool firmHouse)
    {
        var tr = dd.Traits;
        if (tr.Length == 0) return 0;
        var cfg = dd.File.Traits;
        var rng = Rng.ForSubsystem(seed ^ Rng.SplitMix64(0x7EA1_7000_0000UL + (ulong)(uint)p.Id), "dynasty-traits");
        ulong mask = firmHouse ? dd.ForcedTraits : 0;
        int count = BitCount(mask);
        Fixed inherit = DynastyData.F(cfg.InheritChance);
        int max = Math2.MaxInt(1, cfg.MaxPerPerson);
        // Two draws per trait (inheritance, fresh) and one for the fallback, whatever happens.
        var uInherit = new Fixed[tr.Length];
        var uFresh = new Fixed[tr.Length];
        for (int i = 0; i < tr.Length; i++) { uInherit[i] = rng.NextUnit(); uFresh[i] = rng.NextUnit(); }
        uint fallback = rng.NextUInt(1 << 16);

        bool Add(int i)
        {
            if ((mask & (1UL << i)) != 0 || count >= max) return false;
            int g = tr[i].Group;
            if (g >= 0)
                for (int j = 0; j < tr.Length; j++)
                    if (j != i && tr[j].Group == g && (mask & (1UL << j)) != 0) return false;
            mask |= 1UL << i;
            count++;
            return true;
        }

        for (int i = 0; i < tr.Length; i++)
        {
            if (!tr[i].Def.Heritable) continue;
            int carriers = 0;
            if (p.Father >= 0 && st.People[p.Father].Has(i)) carriers++;
            if (p.Mother >= 0 && st.People[p.Mother].Has(i)) carriers++;
            if (carriers == 0) continue;
            // 1 − (1 − q)^carriers
            Fixed q = carriers == 1 ? inherit : inherit + inherit - inherit * inherit;
            if (uInherit[i] < q) Add(i);
        }
        for (int i = 0; i < tr.Length; i++)
            if (uFresh[i] < tr[i].Prevalence * tr[i].ClassBoost[(int)birthClass]) Add(i);
        if (count < cfg.MinPerPerson)
        {
            int flavours = 0;
            for (int i = 0; i < tr.Length; i++) if (tr[i].Flavour) flavours++;
            if (flavours > 0)
            {
                int k = (int)(fallback % (uint)flavours);
                for (int i = 0; i < tr.Length; i++)
                    if (tr[i].Flavour && k-- == 0) { Add(i); break; }
            }
        }
        return mask;
    }

    private static int BitCount(ulong x)
    {
        int c = 0;
        while (x != 0) { x &= x - 1; c++; }
        return c;
    }

    /// <summary>Product of a multiplier over a person's traits.</summary>
    internal static Fixed Product(DynastyData dd, Person? p, Func<Trait, Fixed> f)
    {
        Fixed r = Fixed.One;
        if (p is null || p.Traits == 0) return r;
        var tr = dd.Traits;
        for (int i = 0; i < tr.Length; i++) if (p.Has(i)) r *= f(tr[i]);
        return r;
    }

    /// <summary>Sum of an additive effect over a person's traits.</summary>
    internal static Fixed Sum(DynastyData dd, Person? p, Func<Trait, Fixed> f)
    {
        Fixed r = Fixed.Zero;
        if (p is null || p.Traits == 0) return r;
        var tr = dd.Traits;
        for (int i = 0; i < tr.Length; i++) if (p.Has(i)) r += f(tr[i]);
        return r;
    }

    internal static Person? HeadOf(DynastyState st, FamilyState fam) =>
        fam.Head >= 0 && st.People[fam.Head].Alive ? st.People[fam.Head] : null;

    /// <summary>A multiplier on the family's conduct: its head's traits.</summary>
    internal static Fixed Head(DynastyData dd, DynastyState st, FamilyState fam, Func<Trait, Fixed> f) => Product(dd, HeadOf(st, fam), f);

    private static readonly Fixed DrawingsMin = Fixed.FromDecimal(0.4m), DrawingsMax = Fixed.FromInt(4);

    /// <summary>Household drawings multiplier: the head's and the wife's tastes, together, clamped to [0.4, 4].</summary>
    internal static Fixed DrawingsFactor(DynastyData dd, DynastyState st, FamilyState fam)
    {
        var head = HeadOf(st, fam);
        if (head is null) return Fixed.One;
        Fixed r = Product(dd, head, t => t.Drawings);
        if (head.Spouse >= 0 && st.People[head.Spouse] is { Alive: true } w && w.Family == fam.Index) r *= Product(dd, w, t => t.Drawings);
        return Fixed.Clamp(r, DrawingsMin, DrawingsMax);
    }

    /// <summary>Learning-by-doing multiplier for a person in industry n.</summary>
    internal static Fixed LearnFactor(DynastyData dd, Person p, int n) => Product(dd, p, t => t.LearnIn[n] ? t.Learn : Fixed.One);

    /// <summary>
    /// Gambling, once a year: a head with a gambling trait may lose a share of what the family has to hand, or win a share of it.
    /// Losses come out of cash on hand only (a firm is never overdrawn by them). One side stream per family and year.
    /// </summary>
    internal static void Gambling(GameData data, WorldState s, int year)
    {
        var dd = data.Dynasty!;
        var st = s.Dynasty;
        if (dd.Traits.Length == 0) return;
        foreach (var fam in st.Families)
        {
            fam.GamblingLastYear = 0;
            if (fam.Extinct) continue;
            var head = HeadOf(st, fam);
            if (head is null) continue;
            Fixed lossChance = Sum(dd, head, t => t.GambleLossChance), winChance = Sum(dd, head, t => t.GambleWinChance);
            if (lossChance <= Fixed.Zero && winChance <= Fixed.Zero) continue;
            var rng = Rng.ForSubsystem(s.Seed ^ Rng.SplitMix64(((ulong)(uint)year << 20) ^ (ulong)(uint)fam.Index), "dynasty-gambling");
            Fixed u = rng.NextUnit(), size = rng.NextUnit();
            long purse = DynastySystem.Spendable(s, fam);
            // Size of the throw: between half and one and a half times the nominal share.
            Fixed scale = Fixed.Half + size;
            bool player = fam.Firm >= 0 && s.Firms[fam.Firm].IsPlayer;
            if (u < lossChance)
            {
                long loss = Math2.MinLong(purse, (Sum(dd, head, t => t.GambleLossShare) * scale).MulRound(purse));
                if (loss <= 0) continue;
                DynastySystem.Pay(s, fam, loss);
                fam.GamblingLastYear = -loss;
                if (player) s.Log(fam.Firm, $"{DynastySystem.FullName(dd, s, head)} has lost {Money.Format(loss)} at the tables this year.");
            }
            else if (u < lossChance + winChance)
            {
                long win = (Sum(dd, head, t => t.GambleWinShare) * scale).MulRound(purse);
                if (win <= 0) continue;
                DynastySystem.Pay(s, fam, -win);
                fam.GamblingLastYear = win;
                if (player) s.Log(fam.Firm, $"A run of luck: {DynastySystem.FullName(dd, s, head)} has won {Money.Format(win)} at Newmarket and the tables.");
            }
        }
    }
}
