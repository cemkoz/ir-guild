using IRGuild.Sim;
using IRGuild.Sim.Data;
using Xunit;

namespace IRGuild.Sim.Tests;

/// <summary>
/// Specialised AI houses (ADR-014): manufacturers build only in their trades and deal only in its goods; trading houses
/// run buy-and-sell ventures within their allowance; the number of houses is a setup choice, 0..pool size.
/// </summary>
public class AiHouseTests
{
    private static readonly Dictionary<string, string[]> Focus = new()
    {
        ["ai_halden"] = new[] { "spinning_mill", "weaving_shed" },
        ["ai_corvell"] = new[] { "coal_pit", "iron_mine", "blast_furnace", "hardware_workshop", "iron_forge", "engineering_works" },
        ["ai_marrick"] = new[] { "cutlery_workshop", "coal_pit", "iron_mine", "blast_furnace", "steelworks" },
        ["ai_ashworth"] = new[] { "farm", "coal_pit", "iron_mine" },
        ["ai_garside"] = new[] { "weaving_shed" },
    };

    [Fact]
    public void Default_count_seats_the_first_four_houses_and_the_setting_picks_the_first_n()
    {
        var data = TestData.Load();
        Assert.Equal(4, data.Scenario.DefaultAiHouses);
        Assert.Equal(8, data.Scenario.AiFirms.Length);
        var def = new Simulation(data, 1, "merchant");
        Assert.Equal(4, def.AiHouses);
        Assert.Equal(new[] { "ai_corvell", "ai_halden", "ai_marrick", "ai_tavener" },
            def.Snapshot().Firms.Where(f => f.IsAi).Select(f => f.Id).ToArray());
        for (int n = 0; n <= data.Scenario.AiFirms.Length; n++)
        {
            var sim = new Simulation(data, 1, "merchant", aiHouses: n);
            var ids = sim.Snapshot().Firms.Where(f => f.IsAi).Select(f => f.Id).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Assert.Equal(data.Scenario.AiFirms.Take(n).Select(a => a.Id).OrderBy(x => x, StringComparer.Ordinal).ToArray(), ids);
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => new Simulation(data, 1, "merchant", aiHouses: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Simulation(data, 1, "merchant", aiHouses: 9));
    }

    [Fact]
    public void The_count_is_part_of_the_setup_and_runs_stay_deterministic()
    {
        var data = TestData.Load();
        string Run(int n)
        {
            var sim = new Simulation(data, 5, "merchant", aiHouses: n);
            for (int m = 0; m < 24; m++) sim.StepMonth();
            return sim.StateHash();
        }
        Assert.Equal(Run(6), Run(6));
        Assert.NotEqual(Run(6), Run(5));
        Assert.Equal(Run(0), Run(0));
        // A clone keeps the setting.
        var a = new Simulation(data, 5, "merchant", aiHouses: 2);
        Assert.Equal(2, a.Clone().AiHouses);
    }

    [Fact]
    public void A_world_with_no_houses_runs()
    {
        var sim = new Simulation(TestData.Load(), 3, "merchant", aiHouses: 0);
        for (int m = 0; m < 36; m++) sim.StepMonth();
        var snap = sim.Snapshot();
        Assert.DoesNotContain(snap.Firms, f => f.IsAi);
        Assert.All(snap.Buildings, b => Assert.Equal(Simulation.PlayerFirmId, b.Firm));
    }

    [Fact]
    public void Specialised_houses_build_only_in_their_trades_and_deal_only_in_its_goods()
    {
        // Out of their trade only after two idle years (no works built in the 24 months before), and traders likewise.
        var data = TestData.Load();
        var sim = new Simulation(data, 42, "merchant", aiHouses: 8);
        int built = 0;
        long idle = 24L * Simulation.TicksPerMonth;
        var checkedIds = new HashSet<long>();
        for (int m = 0; m < 30 * 12; m++)
        {
            sim.StepMonth();
            var snap = sim.Snapshot();
            foreach (var b in snap.Buildings.Where(b => b.Firm.StartsWith("ai_") && checkedIds.Add(b.Id)))
            {
                bool trader = b.Firm is "ai_tavener" or "ai_pemberton";
                if (!trader && Focus.ContainsKey(b.Firm) && Focus[b.Firm].Contains(b.Type)) { built++; continue; }
                if (!trader && !Focus.ContainsKey(b.Firm)) continue;
                Assert.DoesNotContain(snap.Buildings, o => o.Firm == b.Firm && o.Id != b.Id && o.BuiltTick < b.BuiltTick && b.BuiltTick - o.BuiltTick < idle);
                Assert.True(b.BuiltTick >= idle, $"{b.Firm} left its trade for {b.Type} before two years were out");
            }
            if (m % 12 != 11) continue;
            foreach (var r in snap.Routes.Where(r => r.BuyAtOrigin && Focus.ContainsKey(r.Firm)))
            {
                var types = Focus[r.Firm].Concat(snap.Buildings.Where(b => b.Firm == r.Firm).Select(b => b.Type)).Distinct();
                var goods = types.Select(t => data.Recipes[data.BuildingTypes[data.BuildingTypeIndex(t)].Recipe])
                    .SelectMany(rc => rc.Inputs.Concat(rc.Outputs)).Select(g => data.Goods[g.Good].Id);
                Assert.Contains(r.Good, goods);
            }
        }
        Assert.True(built > 0, "the manufacturing houses built nothing in their own trades");
    }

    [Fact]
    public void Trading_houses_run_ventures_within_their_allowance_and_the_london_house_insures_overseas()
    {
        var data = TestData.Load();
        var sim = new Simulation(data, 42, "merchant", aiHouses: 8);
        bool tavener = false, pemberton = false;
        for (int m = 0; m < 40 * 12; m++)
        {
            sim.StepMonth();
            var snap = sim.Snapshot();
            bool Abroad(string city) => snap.Cities.First(c => c.Id == city).Abroad;
            foreach (var id in new[] { "ai_tavener", "ai_pemberton" })
            {
                var spec = data.Scenario.AiFirms.First(a => a.Id == id);
                // Ventures (buy here, sell there); a merchant that has bought into works also ships their goods.
                var rs = snap.Routes.Where(r => r.Firm == id && r.BuyAtOrigin && r.SellAtDestination).ToList();
                Assert.True(rs.Count <= spec.MaxRoutes);
                Assert.True(rs.Count(r => Abroad(r.From) || Abroad(r.To)) <= spec.MaxOverseas);
                if (spec.Insure) Assert.All(rs.Where(r => Abroad(r.From) || Abroad(r.To)), r => Assert.True(r.Insured));
            }
            tavener |= snap.Routes.Any(r => r.Firm == "ai_tavener");
            pemberton |= snap.Routes.Any(r => r.Firm == "ai_pemberton");
        }
        Assert.True(tavener && pemberton, "a trading house never traded");
    }

    [Fact]
    public void Most_houses_survive_sixty_years_and_none_takes_most_of_the_wealth()
    {
        // Averaged over seeds: one seed's history can be unkind to any one house.
        // Eight seeds: per-house survival is ~0.77 (Dec 2026), so four seeds' 32 house-runs swing by ±2.4 on noise alone
        // (27/32 before the monthly-trends change, 23/32 after, while eight seeds gave 50/64 and 49/64).
        var seeds = new ulong[] { 1, 2, 3, 42, 5, 6, 7, 8 };
        int survived = 0;
        double shareSum = 0;
        var notes = new List<string>();
        foreach (var seed in seeds)
        {
            var sim = new Simulation(TestData.Load(), seed, "merchant", aiHouses: 8);
            for (int m = 0; m < 60 * 12; m++) sim.StepMonth();
            var houses = sim.Snapshot().Firms.Where(f => f.IsAi).ToList();
            survived += houses.Count(f => !f.Bankrupt);
            long total = houses.Where(f => !f.Bankrupt).Sum(f => Math.Max(0, f.NetWorth));
            var top = houses.Where(f => !f.Bankrupt).DefaultIfEmpty(houses[0]).OrderByDescending(f => f.NetWorth).First(); // the leader among the living (a bankrupt house's book value is not wealth)
            notes.Add($"seed {seed}: {houses.Count(f => !f.Bankrupt)}/8 alive, top {top.Id} {100 * Math.Max(0, top.NetWorth) / Math.Max(1, total)}%");
            shareSum += (double)Math.Max(0, top.NetWorth) / Math.Max(1, total);
        }
        // A runaway house is one that takes nearly everything, on average across histories. Concentration among the houses
        // follows the economy's sector returns (in Dec 2026 Ashworth's Tyneside coal or Corvell's engineering lead with
        // 55–80%, mean ~68%): that is calibration, tracked by `irguild-playtest houses`, whose yardstick is houses against
        // the player. This guards only against one house swallowing the field. It is a loosening, not the target: the target
        // is far lower (no family firm of the period held more than a modest share of its rivals' combined wealth), and the
        // leading-house share is a playtest scorecard moment so calibration drives it down. Tighten this as it falls.
        Assert.True(shareSum / seeds.Length < 0.85, $"the leading house averages over 85% of the houses' wealth: {string.Join("; ", notes)}");
        // Guard at 2/3 (about two standard errors under the current ~0.77): a real regression trips it, seed noise does not.
        Assert.True(survived * 3 >= seeds.Length * 8 * 2, $"only {survived} of {seeds.Length * 8} house-runs survived (want 2/3): {string.Join("; ", notes)}");
    }

    [Fact]
    public void Data_rejects_a_default_beyond_the_pool()
    {
        var spec = TestData.Load().Scenario;
        Assert.InRange(spec.DefaultAiHouses, 0, spec.AiFirms.Length);
        Assert.All(spec.AiFirms, a => Assert.True(a.MaxOverseas <= a.MaxRoutes));
    }

    [Fact]
    public void Difficulty_is_a_setup_choice_with_normal_as_default_and_changes_only_ai_behaviour_and_capital()
    {
        var data = TestData.Load();
        Assert.Equal(new[] { "easy", "normal", "hard" }, data.Scenario.AiDifficulties.Select(d => d.Id).ToArray());
        Assert.Equal("normal", new Simulation(data, 1, "merchant").AiDifficultyId);
        Assert.Throws<ArgumentException>(() => new Simulation(data, 1, "merchant", aiDifficulty: "brutal"));
        var easy = new Simulation(data, 1, "merchant", aiDifficulty: "easy").Snapshot();
        var hard = new Simulation(data, 1, "merchant", aiDifficulty: "hard").Snapshot();
        // The player's start is the same; only the houses' opening capital differs (never above the scenario's figure).
        Assert.Equal(easy.Firms.First(f => f.IsPlayer).Cash, hard.Firms.First(f => f.IsPlayer).Cash);
        foreach (var a in data.Scenario.AiFirms.Take(4))
        {
            Assert.True(easy.Firms.First(f => f.Id == a.Id).Cash < hard.Firms.First(f => f.Id == a.Id).Cash);
            Assert.True(hard.Firms.First(f => f.Id == a.Id).Cash <= a.Cash);
        }
        string Run(string d)
        {
            var sim = new Simulation(data, 9, "merchant", aiDifficulty: d);
            for (int m = 0; m < 24; m++) sim.StepMonth();
            return sim.StateHash();
        }
        Assert.Equal(Run("hard"), Run("hard"));
        Assert.NotEqual(Run("hard"), Run("easy"));
        Assert.Equal("easy", new Simulation(data, 1, "merchant", aiDifficulty: "easy").Clone().AiDifficultyId);
    }

    [Fact]
    public void Houses_build_only_in_their_home_towns()
    {
        var data = TestData.Load();
        var sim = new Simulation(data, 7, "merchant", aiHouses: 8, aiDifficulty: "hard");
        for (int m = 0; m < 30 * 12; m++) sim.StepMonth();
        foreach (var a in data.Scenario.AiFirms.Where(a => a.Towns is not null))
            Assert.All(sim.Snapshot().Buildings.Where(b => b.Firm == a.Id), b => Assert.True(a.BuildsIn(data.CityIndex(b.City)), $"{a.Id} built in {b.City}"));
    }
}
