using IRGuild.Sim.Data;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Lines;

/// <summary>A family's subscription to a line.</summary>
public sealed record LineSubscription(string Firm, long Farthings);

/// <summary>
/// A canal or railway project (ADR-022). Stage: "unpromoted", "bill" (before Parliament: lobby on ActId), "building", "open".
/// Links are "from-to" town ids. OpensTick is set while building. RevenueLastMonth is the company's net revenue,
/// shared pro rata to subscribed capital over CapitalNow (capital grows with later
/// capacity eras, raised from outside investors); outside investors hold the rest.
/// </summary>
public sealed record LineSnapshot(string Id, string Name, string Kind, IReadOnlyList<string> Links, string Stage, string? Promoter,
    int AvailableYear, int HistoricalYear, long CapitalFarthings, long ActFeeFarthings, int BuildMonths, long SubscribedFarthings,
    IReadOnlyList<LineSubscription> Subscriptions, string? ActId, long? OpensTick, int? OpenedYear, long RevenueLastMonthFarthings,
    long CapitalNowFarthings, string? Notes)
{
    internal static IReadOnlyList<LineSnapshot>? All(GameData data, WorldState s)
    {
        var d = data.Lines;
        if (d is null || !s.Lines.Enabled) return null;
        var ls = s.Lines;
        return d.Projects.Select(p =>
        {
            int i = p.Index;
            var subs = new List<LineSubscription>();
            for (int f = 0; f < s.Firms.Count; f++) if (ls.Subscribed[i][f] > 0) subs.Add(new LineSubscription(s.Firms[f].Id, ls.Subscribed[i][f]));
            string stage = ls.Stage[i] switch { LineStage.Bill => "bill", LineStage.Building => "building", LineStage.Open => "open", _ => "unpromoted" };
            return new LineSnapshot(p.Id, p.Name, p.Kind,
                p.Eras.Select(x => $"{data.Cities[data.Links[x.Link].CityA].Id}-{data.Cities[data.Links[x.Link].CityB].Id}").ToList(),
                stage, ls.Promoter[i] >= 0 ? s.Firms[ls.Promoter[i]].Id : null, p.AvailableYear, p.HistoricalYear, p.CapitalFarthings,
                p.ActFeeFarthings, p.BuildMonths, ls.SubscribedTotal(i), subs, ls.ActId[i] == "" ? null : ls.ActId[i],
                ls.Stage[i] == LineStage.Building ? ls.OpenTick[i] : null, ls.Stage[i] == LineStage.Open ? ls.OpenedYear[i] : null,
                ls.RevenueLastMonth[i], LineSystem.CapitalNow(data, s, p), p.Notes);
        }).ToList();
    }
}
