using IRGuild.Sim.Random;

namespace IRGuild.Sim.Lines;

public enum LineStage { Unpromoted = 0, Bill = 1, Building = 2, Open = 3 }

/// <summary>Canal and railway projects (ADR-022). All of it is cloned and hashed.</summary>
public sealed class LinesState
{
    public bool Enabled { get; private init; }
    public LineStage[] Stage { get; private init; } = Array.Empty<LineStage>();
    /// <summary>Firm that promoted the line (-1: a company of outside investors).</summary>
    public int[] Promoter { get; private init; } = Array.Empty<int>();
    /// <summary>Politics act id of the line's bill while it is before Parliament ("" otherwise).</summary>
    public string[] ActId { get; private init; } = Array.Empty<string>();
    public long[] OpenTick { get; private init; } = Array.Empty<long>();
    public int[] OpenedYear { get; private init; } = Array.Empty<int>();
    /// <summary>[project][firm]: capital subscribed, farthings. The rest is held by outside investors.</summary>
    public long[][] Subscribed { get; private init; } = Array.Empty<long[]>();
    public long[] RevenueThisMonth { get; private init; } = Array.Empty<long>();
    public long[] RevenueLastMonth { get; private init; } = Array.Empty<long>();
    /// <summary>[firm]: dividends received this month and last.</summary>
    public long[] IncomeLastMonth { get; private init; } = Array.Empty<long>();
    /// <summary>[link]: tonnes carried since January (all carriers and firms), for the promotion hazard.</summary>
    public long[] LinkTonnesYear { get; private init; } = Array.Empty<long>();
    public Rng[] Rng { get; private init; } = Array.Empty<Rng>();

    public static LinesState Disabled() => new() { Enabled = false };

    internal static LinesState Create(LinesData d, ulong seed, int firms, int links)
    {
        int n = d.Projects.Length;
        return new LinesState
        {
            Enabled = true, Stage = new LineStage[n], Promoter = Enumerable.Repeat(-1, n).ToArray(), ActId = Enumerable.Repeat("", n).ToArray(),
            OpenTick = new long[n], OpenedYear = new int[n], Subscribed = Enumerable.Range(0, n).Select(_ => new long[firms]).ToArray(),
            RevenueThisMonth = new long[n], RevenueLastMonth = new long[n], IncomeLastMonth = new long[firms],
            LinkTonnesYear = new long[links],
            Rng = d.Projects.Select(p => Random.Rng.ForSubsystem(seed, "lines:" + p.Id)).ToArray(),
        };
    }

    internal LinesState Clone() => new()
    {
        Enabled = Enabled, Stage = (LineStage[])Stage.Clone(), Promoter = (int[])Promoter.Clone(), ActId = (string[])ActId.Clone(),
        OpenTick = (long[])OpenTick.Clone(), OpenedYear = (int[])OpenedYear.Clone(), Subscribed = Subscribed.Select(x => (long[])x.Clone()).ToArray(),
        RevenueThisMonth = (long[])RevenueThisMonth.Clone(), RevenueLastMonth = (long[])RevenueLastMonth.Clone(),
        IncomeLastMonth = (long[])IncomeLastMonth.Clone(),
        LinkTonnesYear = (long[])LinkTonnesYear.Clone(), Rng = Rng.Select(r => r.Clone()).ToArray(),
    };

    internal void Hash(Action<long> w, Action<ulong> u)
    {
        w(Enabled ? 1 : 0);
        if (!Enabled) return;
        w(Stage.Length);
        for (int p = 0; p < Stage.Length; p++)
        {
            w((long)Stage[p]); w(Promoter[p]); u(Hashing.Fnv1a.Hash64(ActId[p])); w(OpenTick[p]); w(OpenedYear[p]);
            foreach (var x in Subscribed[p]) w(x);
            w(RevenueThisMonth[p]); w(RevenueLastMonth[p]); u(Rng[p].State); u(Rng[p].Increment);
        }
        foreach (var x in IncomeLastMonth) w(x);
        foreach (var x in LinkTonnesYear) w(x);
    }

    public long SubscribedTotal(int p)
    {
        long t = 0;
        foreach (var x in Subscribed[p]) t += x;
        return t;
    }
}
