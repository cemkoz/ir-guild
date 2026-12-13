using IRGuild.Sim.Data;
using IRGuild.Sim.Dynasty;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace IRGuild.Sim.Tests;

/// <summary>Character traits (ADR-013 addendum "Character traits").</summary>
public class TraitTests(ITestOutputHelper output)
{
    private static void RunYears(Simulation sim, int years) => sim.RunTicks(years * Simulation.TicksPerYear);

    private static int Count(ulong x) { int c = 0; while (x != 0) { x &= x - 1; c++; } return c; }

    private static int T(Simulation sim, string id) => sim.Data.Dynasty!.TraitIndex(id);

    private static Simulation Forced(string trait, int aiHouses = 4, string start = "merchant")
    {
        var data = GameData.LoadFromDirectory(TestData.GameDataDir);
        data.Dynasty!.ForceTraits([trait]);
        return new Simulation(data, 42, start, aiHouses: aiHouses);
    }

    [Fact]
    public void Everyone_has_one_to_three_traits_groups_exclude_and_the_draw_is_deterministic()
    {
        var a = new Simulation(TestData.Load(), 7, "merchant");
        var b = new Simulation(TestData.Load(), 7, "merchant");
        RunYears(a, 30); RunYears(b, 30);
        var dd = a.Data.Dynasty!;
        Assert.True(dd.Traits.Length >= 20);
        Assert.Equal(a.State.Dynasty.People.Count, b.State.Dynasty.People.Count);
        for (int i = 0; i < a.State.Dynasty.People.Count; i++)
        {
            var p = a.State.Dynasty.People[i];
            Assert.Equal(p.Traits, b.State.Dynasty.People[i].Traits);
            Assert.InRange(Count(p.Traits), 1, 3);
            for (int x = 0; x < dd.Traits.Length; x++)
                for (int y = x + 1; y < dd.Traits.Length; y++)
                    if (dd.Traits[x].Group >= 0 && dd.Traits[x].Group == dd.Traits[y].Group) Assert.False(p.Has(x) && p.Has(y));
        }
        // A different seed gives different characters.
        var c = new Simulation(TestData.Load(), 8, "merchant");
        Assert.NotEqual(a.State.Dynasty.People.Take(40).Select(p => p.Traits), c.State.Dynasty.People.Take(40).Select(p => p.Traits));
    }

    [Fact]
    public void Heritable_traits_run_in_families()
    {
        var sim = new Simulation(TestData.Load(), 11, "merchant");
        RunYears(sim, 70);
        var dd = sim.Data.Dynasty!;
        var st = sim.State.Dynasty;
        int withParent = 0, withParentHas = 0, without = 0, withoutHas = 0;
        foreach (var p in st.People)
        {
            if (p.Father < 0 || p.Mother < 0) continue;
            for (int i = 0; i < dd.Traits.Length; i++)
            {
                if (!dd.Traits[i].Def.Heritable) continue;
                bool parent = st.People[p.Father].Has(i) || st.People[p.Mother].Has(i);
                if (parent) { withParent++; if (p.Has(i)) withParentHas++; }
                else { without++; if (p.Has(i)) withoutHas++; }
            }
        }
        double inherited = (double)withParentHas / withParent, fresh = (double)withoutHas / without;
        output.WriteLine($"P(trait | a parent has it) = {inherited:0.000} (n={withParent}); P(trait | neither) = {fresh:0.000}");
        Assert.InRange(inherited, 0.2, 0.6);
        Assert.InRange(fresh, 0.01, 0.12);
    }

    [Fact]
    public void Consumption_traits_scale_household_drawings()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        var dd = sim.Data.Dynasty!;
        var st = sim.State.Dynasty;
        var fam = st.Families[0];
        var head = st.People[fam.Head];
        var wife = st.People[head.Spouse];
        int flavour = T(sim, "chess");
        head.Traits = 1UL << flavour; wife.Traits = 1UL << flavour;
        long plain = DynastySystem.DrawingsPerYear(sim.Data, sim.State, fam);
        head.Traits = 1UL << T(sim, "frugal");
        long frugal = DynastySystem.DrawingsPerYear(sim.Data, sim.State, fam);
        head.Traits = 1UL << T(sim, "spendthrift");
        wife.Traits = 1UL << T(sim, "collector");
        long lavish = DynastySystem.DrawingsPerYear(sim.Data, sim.State, fam);
        Assert.InRange(frugal * 1000 / plain, 595, 605);
        Assert.InRange(lavish * 1000 / plain, 2995, 3005);
        _ = dd;
    }

    [Fact]
    public void A_gambler_never_loses_more_than_the_cash_in_hand_and_both_wins_and_losses_happen()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        var st = sim.State.Dynasty;
        var fam = st.Families[0];
        st.People[fam.Head].Traits = 1UL << T(sim, "gambler");
        var f = sim.State.Firms[0];
        int wins = 0, losses = 0;
        for (int year = 1771; year < 1971; year++)
        {
            f.Cash = 960 * 1000;
            long before = f.Cash;
            Traits.Gambling(sim.Data, sim.State, year);
            Assert.True(f.Cash >= 0);
            Assert.Equal(fam.GamblingLastYear, f.Cash - before);
            if (fam.GamblingLastYear > 0) wins++;
            if (fam.GamblingLastYear < 0) losses++;
        }
        output.WriteLine($"200 years: {losses} losses, {wins} wins");
        Assert.InRange(losses, 12, 40);
        Assert.InRange(wins, 6, 30);
        // With no cash, nothing is lost.
        f.Cash = -5000;
        Traits.Gambling(sim.Data, sim.State, 2000);
        Assert.True(fam.GamblingLastYear >= 0);
    }

    [Fact]
    public void Innovators_reequip_cheaper_and_old_fashioned_heads_dearer()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        var st = sim.State.Dynasty;
        var head = st.People[st.Families[0].Head];
        head.Traits = 1UL << T(sim, "innovator");
        Assert.Equal(Fixed.FromDecimal(0.85m), StatusQuery.RetrofitCostFactor(sim.Data, sim.State, 0));
        head.Traits = 1UL << T(sim, "old_fashioned");
        Assert.Equal(Fixed.FromDecimal(1.25m), StatusQuery.RetrofitCostFactor(sim.Data, sim.State, 0));
        Assert.Equal(25, StatusQuery.MinMethodAge(sim.Data, sim.State, 0));
        var fam = sim.Snapshot().Families!.First(x => x.Firm == Simulation.PlayerFirmId);
        Assert.Equal(1250, fam.RetrofitCostPermille);
        Assert.Contains("old_fashioned", fam.Members.First(m => m.Role == "head").Traits!);
    }

    [Fact]
    public void Old_fashioned_ai_heads_build_and_reequip_only_with_methods_a_generation_old()
    {
        var sim = Forced("old_fashioned");
        var dd = sim.Data.Dynasty!;
        int of = dd.TraitIndex("old_fashioned");
        var methodOf = new Dictionary<long, int>();
        int retrofits = 0;
        for (int y = 0; y < 90; y++)
        {
            RunYears(sim, 1);
            int year = sim.State.Year(sim.Data);
            foreach (var b in sim.State.Buildings.Where(b => sim.State.Firms[b.Firm].IsAi).OrderBy(b => b.Id))
            {
                if (methodOf.TryGetValue(b.Id, out var was) && was != b.Method)
                {
                    retrofits++;
                    var head = Traits.HeadOf(sim.State.Dynasty, sim.State.Dynasty.OfFirm(b.Firm)!);
                    if (head != null && head.Has(of))
                        Assert.True(year - sim.Data.Technology.Methods[b.Method].FromYear >= 24,
                            $"{b.Id} re-equipped in {year} with a method from {sim.Data.Technology.Methods[b.Method].FromYear}");
                }
                else if (!methodOf.ContainsKey(b.Id) && y > 0 && b.Method != sim.Data.Technology.BaseOf[b.Type])
                {
                    var head = Traits.HeadOf(sim.State.Dynasty, sim.State.Dynasty.OfFirm(b.Firm)!);
                    if (head != null && head.Has(of))
                        Assert.True(year - sim.Data.Technology.Methods[b.Method].FromYear >= 24,
                            $"{b.Id} built in {year} with a method from {sim.Data.Technology.Methods[b.Method].FromYear}");
                }
                methodOf[b.Id] = b.Method;
            }
        }
        output.WriteLine($"retrofits by AI houses over 90 years: {retrofits}");
        // Forced traits reach every member born into a firm house.
        Assert.All(sim.State.Dynasty.People.Where(p => sim.State.Dynasty.Families[p.BirthFamily].Firm >= 0), p => Assert.True(p.Has(of)));
    }

    [Fact]
    public void Robust_people_outlive_sickly_ones()
    {
        // Pooled over seeds: one history's few dozen deaths per trait are too noisy to order (and any change to the
        // economy reshuffles who dies when).
        var robustAges = new List<int>(); var sicklyAges = new List<int>();
        foreach (ulong seed in new ulong[] { 5, 6, 7 })
        {
            var sim = new Simulation(TestData.Load(), seed, "merchant");
            RunYears(sim, 110);
            int robust = T(sim, "robust"), sickly = T(sim, "sickly");
            foreach (var p in sim.State.Dynasty.People.Where(p => p.DeathYear >= 0 && p.BirthYear >= 1770))
            {
                if (p.Has(robust)) robustAges.Add(p.DeathYear - p.BirthYear);
                if (p.Has(sickly)) sicklyAges.Add(p.DeathYear - p.BirthYear);
            }
        }
        double r = robustAges.Count == 0 ? 0 : robustAges.Average(), k = sicklyAges.Count == 0 ? 0 : sicklyAges.Average();
        output.WriteLine($"age at death: robust {r:0.0} (n={robustAges.Count}), sickly {k:0.0} (n={sicklyAges.Count})");
        Assert.True(r > k);
    }
}

public class InnovatorEarlyAccessTests
{
    [Fact]
    public void An_innovator_head_may_use_a_new_method_a_year_before_the_trade()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        var tech = sim.Data.Technology;
        int year = sim.State.Year(sim.Data);
        // A manufactory method that arrives next year.
        var m = tech.Methods.FirstOrDefault(x => !x.BackgroundOnly && x.FromYear == year + 1)
                ?? tech.Methods.Where(x => !x.BackgroundOnly && x.FromYear > year).OrderBy(x => x.FromYear).First();
        while (sim.State.Year(sim.Data) < m.FromYear - 1) sim.RunTicks(Simulation.TicksPerYear);
        Assert.Equal(m.FromYear - 1, sim.State.Year(sim.Data));
        var st = sim.State.Dynasty;
        var head = st.People[st.Families[0].Head];
        head.Traits = 1UL << sim.Data.Dynasty!.TraitIndex("chess");
        Assert.False(IRGuild.Sim.Tech.Technology.Available(sim.Data, sim.State, m, 0));
        Assert.False(IRGuild.Sim.Tech.Technology.Available(sim.Data, sim.State, m));
        head.Traits = 1UL << sim.Data.Dynasty!.TraitIndex("innovator");
        Assert.Equal(1, StatusQuery.EarlyAccessYears(sim.Data, sim.State, 0));
        Assert.True(IRGuild.Sim.Tech.Technology.Available(sim.Data, sim.State, m, 0));
        Assert.False(IRGuild.Sim.Tech.Technology.Available(sim.Data, sim.State, m), "the trade at large still waits");
        Assert.Equal(1, sim.Snapshot().Families!.First(f => f.Firm == Simulation.PlayerFirmId).EarlyAccessYears);
    }
}

public class FamilyTreeSnapshotTests
{
    [Fact]
    public void The_player_family_snapshot_carries_parents_the_recent_dead_and_daughters_married_out()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        sim.RunTicks(30 * Simulation.TicksPerYear);
        var fam = sim.Snapshot().Families!.First(f => f.Firm == Simulation.PlayerFirmId);
        Assert.NotNull(fam.Kin);
        Assert.All(fam.Kin!.Where(k => k.Role == "deceased"), k => Assert.NotNull(k.DeathYear));
        Assert.All(fam.Kin!.Where(k => k.Role == "daughter-out"), k => Assert.Null(k.DeathYear));
        // Children born in play have both parents.
        var born = fam.Members.Where(m => m.Age < 30 && m.Role is "son" or "daughter").ToList();
        Assert.All(born, m => { Assert.NotNull(m.FatherId); Assert.NotNull(m.MotherId); });
        // AI houses carry no kin list (it is only for the player's tree).
        Assert.All(sim.Snapshot().Families!.Where(f => f.Firm != null && f.Firm != Simulation.PlayerFirmId), f => Assert.Null(f.Kin));
        Assert.True(fam.Kin!.Count > 0);
    }
}
