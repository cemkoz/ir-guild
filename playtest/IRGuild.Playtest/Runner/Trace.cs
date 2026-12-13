using IRGuild.Playtest.Agents;
using IRGuild.Playtest.Core;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Runner;

/// <summary>Plays one game and prints every command the agent issued, rejections, and yearly accounts.</summary>
public static class Trace
{
    public static void Run(GameData data, ulong seed, int years, string spec, string start, TextWriter o)
    {
        var sim = new Simulation(data, seed, start);
        var agent = GameRunner.MakeAgent(spec, seed);
        var me = Simulation.PlayerFirmId;
        for (int t = 0; t < years * 12; t++)
        {
            var x = new BotContext(sim, me);
            foreach (var e in x.Snap.Events.Where(e => e.Tick >= sim.Tick - Simulation.TicksPerMonth && e.Firm == me))
                o.WriteLine($"  t{e.Tick,4} event: {e.Message}");
            if (x.Firm.Bankrupt) break;
            agent.Act(x);
            foreach (var c in x.Issued) o.WriteLine($"  t{sim.Tick,4} cmd: {c}");
            sim.StepMonth();
            if (sim.Tick % Simulation.TicksPerYear == 0)
            {
                var s = sim.Snapshot(); var f = s.Firms.First(f => f.Id == me);
                o.WriteLine($"{s.Year - 1}: cash £{f.Cash / 960.0:F0}  NW £{f.NetWorth / 960.0:F0}  profit/mo £{f.LastMonthProfit / 960.0:F0}  works {s.Buildings.Count(b => b.Firm == me)}  routes {s.Routes.Count(r => r.Firm == me)}");
            }
        }
    }

}
