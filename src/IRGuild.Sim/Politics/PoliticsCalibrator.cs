using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Politics;

/// <summary>
/// Tools for calibrating Act intercepts α_a so that hands-off runs pass each Act near its historical year (Acts note §2).
/// Politics barely feeds back into bread prices in hands-off runs, so we record the bread series from full runs once and
/// then replay the politics subsystem alone, which is ~1000× cheaper than a full run. Not used by the game itself.
/// </summary>
public static class PoliticsCalibrator
{
    /// <summary>Bread-price excess seen at each session of a full hands-off run (AI firms only).</summary>
    public static Fixed[] RecordBread(GameData data, ulong seed, int years)
    {
        var sim = new Simulation(data, seed, withPlayer: false);
        var bread = new Fixed[years];
        for (int y = 0; y < years; y++)
            for (int m = 0; m < GameClock.MonthsPerYear; m++)
            {
                sim.StepMonth();
                if (m == data.Politics.SessionMonth) bread[y] = sim.State.Politics.BreadExcess;
            }
        return bread;
    }

    /// <summary>
    /// Replay politics alone, 1770 + years, with the given bread series and intercepts (indexed like data.Politics.Acts).
    /// Returns each register Act's passage year (0 = not passed by lastYear).
    /// </summary>
    public static int[] PassYears(GameData data, ulong seed, Fixed[] bread, Fixed[] alphas, int lastYear)
    {
        var s = new WorldState(data, seed) { Politics = PoliticsState.Create(data, seed, 0, false) };
        var ps = s.Politics;
        for (int i = 0; i < alphas.Length; i++) ps.Acts[i].Alpha = alphas[i];
        int start = data.Economy.StartYear;
        for (int y = start; y <= lastYear && y - start < bread.Length; y++)
        {
            ps.BreadExcess = bread[y - start];
            PoliticsSystem.Session(data, s, y);
            if (s.Events.Count > 100) s.Events.Clear();
        }
        var years = new int[alphas.Length];
        for (int i = 0; i < alphas.Length; i++) years[i] = ps.Acts[i].Stage == ActStage.Passed ? ps.Acts[i].PassedYear : 0;
        return years;
    }

    /// <summary>Passage years of every register Act in a full simulation (for validation runs).</summary>
    public static int[] PassYears(Simulation sim)
    {
        var ps = sim.State.Politics;
        var years = new int[sim.Data.Politics.Acts.Length];
        for (int i = 0; i < years.Length; i++) years[i] = ps.Acts[i].Stage == ActStage.Passed ? ps.Acts[i].PassedYear : 0;
        return years;
    }

    public static Fixed[] CurrentAlphas(GameData data) => data.Politics.Acts.Select(a => a.Alpha).ToArray();
}
