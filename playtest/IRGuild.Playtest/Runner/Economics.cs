using System.Globalization;
using IRGuild.Playtest.Core;
using IRGuild.Playtest.Policies;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Runner;

/// <summary>
/// Static economics probe: in AI-only worlds, the best estimated annual return (own price impact, carriage,
/// wages included; working capital in the denominator) of each plan family and building type, at given years.
/// Answers "which activities pay, and by how much", independent of bot skill.
/// </summary>
public static class Economics
{
    public static void Run(GameData data, int seeds, int[] atYears, TextWriter o)
    {
        var gen = new CandidateGenerator();
        var kinds = new HashSet<PlanKind> { PlanKind.Build, PlanKind.Chain, PlanKind.Route };
        o.WriteLine("year,seed,family,best_annual_return,best_label");
        for (ulong seed = 1; seed <= (ulong)seeds; seed++)
        {
            // An idle player firm (gets quotes; it never acts) in an otherwise normal world.
            var sim = new Simulation(data, seed, "merchant");
            int done = 0;
            foreach (var y in atYears.OrderBy(v => v))
            {
                sim.RunTicks(y * Simulation.TicksPerYear - done);
                done = y * Simulation.TicksPerYear;
                var x = new BotContext(sim, Simulation.PlayerFirmId);
                var plans = gen.Generate(x, kinds).Where(p => p.Kind != PlanKind.Hold).ToList();
                var families = plans.GroupBy(p => p.Kind == PlanKind.Build ? "build:" + p.Label.Split(' ')[1] : p.Kind.ToString().ToLowerInvariant());
                foreach (var f in families.OrderBy(f => f.Key, StringComparer.Ordinal))
                {
                    var best = f.OrderByDescending(p => p.AnnualReturn).First();
                    o.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{y},{seed},{f.Key},{best.AnnualReturn:F4},\"{best.Label}\""));
                }
            }
        }
    }
}
