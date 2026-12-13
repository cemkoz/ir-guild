using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Politics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Lines;

/// <summary>Shared checks for line commands (ADR-022).</summary>
public abstract record LineCommand(long Tick, string Firm, string Project) : SimCommand(Tick)
{
    internal sealed override void Apply(GameData data, WorldState s)
    {
        var f = s.Firms.FirstOrDefault(x => x.Id == Firm);
        if (data.Lines is null || !s.Lines.Enabled) { Reject(s, f, "there are no canal or railway projects in this scenario."); return; }
        if (f is null || f.Bankrupt) { Reject(s, f, "unknown or bankrupt firm."); return; }
        int p = data.Lines.ProjectIndex(Project);
        if (p < 0) { Reject(s, f, $"no line project '{Project}'."); return; }
        var err = Run(data, s, f, p);
        if (err != null) Reject(s, f, err);
    }

    internal abstract string? Run(GameData data, WorldState s, Firm f, int project);
}

/// <summary>
/// Promote a canal or railway: pay the parliamentary fees (surveys, counsel, agents) and put its bill before the next
/// session. Rivals, and the owners of the line it would replace, may lobby against it.
/// </summary>
public sealed record PromoteLineCommand(long Tick, string Firm, string Project) : LineCommand(Tick, Firm, Project)
{
    internal override string? Run(GameData data, WorldState s, Firm f, int project)
    {
        var p = data.Lines!.Projects[project];
        int year = s.Year(data);
        if (s.Lines.Stage[project] != LineStage.Unpromoted) return $"the {p.Name} has already been promoted.";
        if (year < p.AvailableYear) return $"no one can build a {p.Kind} like the {p.Name} before {p.AvailableYear}.";
        if (f.Spendable < p.ActFeeFarthings) return "not enough cash or credit for the parliamentary fees.";
        if (data.Politics.Enabled) PoliticsSystem.Spend(s.Politics, f, p.ActFeeFarthings);
        else f.Cash -= p.ActFeeFarthings;
        LineSystem.Promote(data, s, project, f.Index);
        return null;
    }
}

/// <summary>Subscribe capital to a line whose bill is before Parliament or that is being built; dividends follow the share.</summary>
public sealed record SubscribeLineCommand(long Tick, string Firm, string Project, long Farthings) : LineCommand(Tick, Firm, Project)
{
    internal override string? Run(GameData data, WorldState s, Firm f, int project)
    {
        var p = data.Lines!.Projects[project]; var ls = s.Lines;
        if (ls.Stage[project] is not (LineStage.Bill or LineStage.Building)) return $"the {p.Name} is not raising capital.";
        if (Farthings <= 0) return "amounts must be positive.";
        long left = p.CapitalFarthings - ls.SubscribedTotal(project);
        if (left <= 0) return $"the {p.Name} is fully subscribed.";
        long amount = Math2.MinLong(Farthings, left);
        if (f.Spendable < amount) return "not enough cash or credit.";
        f.Cash -= amount;
        f.InvestmentThisMonth += amount;
        ls.Subscribed[project][f.Index] += amount;
        s.Log(f.Index, $"{f.Name} subscribes {Money.Format(amount)} to the {p.Name}.");
        return null;
    }
}
