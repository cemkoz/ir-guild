using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Politics;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Lines;

/// <summary>
/// Canal and railway lines as projects (ADR-022). A project is promoted (by a family, or by outside investors when traffic
/// and the times call for it), needs a private Act, is built over its build months with subscribed capital, and then its
/// link era opens. Subscribers share the line's net revenue each month.
/// </summary>
public static class LineSystem
{
    internal static void Init(GameData data, WorldState s)
    {
        var d = data.Lines;
        if (d is null) return;
        s.Lines = LinesState.Create(d, s.Seed, s.Firms.Count, data.Links.Count);
        foreach (var p in d.Projects)
            if (p.Underway)
            {
                // The Act passed before 1770: being cut at the start, open on the era's date.
                s.Lines.Stage[p.Index] = LineStage.Building;
                s.Lines.OpenTick[p.Index] = (long)(p.HistoricalYear - data.Economy.StartYear) * GameClock.DaysPerYear;
            }
    }

    /// <summary>Whether an era may be worked now: an era waiting for a project needs the project open (ADR-022).</summary>
    internal static bool EraAllowed(GameData data, WorldState s, int link, int era, int year)
    {
        var d = data.Lines;
        if (d is null || !s.Lines.Enabled) return data.Links[link].Eras[era].FromYear <= year;
        int own = d.EraProject[link][era], gate = d.EraGate[link][era];
        if (gate >= 0 && s.Lines.Stage[gate] != LineStage.Open) return false;
        return own >= 0 || data.Links[link].Eras[era].FromYear <= year; // a project's own era opens with it, early or late
    }

    /// <summary>January: one draw per project; outside investors promote a line with a hazard that rises with time and traffic.</summary>
    internal static void Annual(GameData data, WorldState s)
    {
        var d = data.Lines;
        if (d is null || !s.Lines.Enabled) return;
        var ls = s.Lines;
        int year = s.Year(data);
        foreach (var p in d.Projects)
        {
            Fixed draw = ls.Rng[p.Index].NextUnit(); // always one draw per project per year
            if (ls.Stage[p.Index] != LineStage.Unpromoted || year < p.AvailableYear) continue;
            Fixed u = Utilisation(data, s, p);
            Fixed logit = d.HazardSlope * Fixed.FromInt(year - p.PromoteYear) + d.UtilisationWeight * (u - Fixed.Half);
            if (draw < Logistic(logit)) Promote(data, s, p.Index, -1);
        }
        Array.Clear(ls.LinkTonnesYear);
    }

    /// <summary>Last year's tonnage over the project's links as a share of what they could carry in a year (capped at 1).</summary>
    internal static Fixed Utilisation(GameData data, WorldState s, LineProject p)
    {
        long used = 0, cap = 0;
        foreach (var (l, _) in p.Eras)
        {
            used += s.Lines.LinkTonnesYear[l];
            cap += Transport.Era(data, s, l).CapacityTonnesPerMonth * 12;
        }
        return cap <= 0 ? Fixed.Zero : Fixed.Min(Fixed.One, Fixed.Ratio(used, cap));
    }

    /// <summary>Put the line's bill before Parliament (the July session decides). Without a Parliament it is authorised at once.</summary>
    internal static void Promote(GameData data, WorldState s, int project, int firm)
    {
        var d = data.Lines!; var ls = s.Lines; var p = d.Projects[project];
        ls.Promoter[project] = firm;
        string who = firm >= 0 ? s.Firms[firm].Name : "A company of subscribers";
        if (!data.Politics.Enabled)
        {
            Authorise(data, s, project);
            return;
        }
        var ps = s.Politics;
        var a = new ActState
        {
            Kind = ActKind.Private, Line = project, Promoter = firm, Stage = ActStage.Proposed, ProposedYear = s.Year(data),
            Alpha = d.ActAlpha, Stakes = new Fixed[data.Politics.Factions.Length], Name = $"{p.Name} Act",
            EffortPro = new Fixed[ps.FirmCount], EffortCon = new Fixed[ps.FirmCount], Stance = new int[ps.FirmCount],
        };
        if (firm >= 0)
        {
            // The promoter's fees are its first effort: counsel, surveys and agents (as for other private Acts).
            a.EffortPro[firm] = PoliticsSystem.EffortFor(data, s, firm, p.ActFeeFarthings);
            a.Stance[firm] = 1;
        }
        a.Id = $"line-{p.Id}-{ps.NextId++}";
        a.Rng = Random.Rng.ForSubsystem(s.Seed, "politics:bill:" + a.Id);
        ps.Acts.Add(a);
        ls.Stage[project] = LineStage.Bill;
        ls.ActId[project] = a.Id;
        s.Log(-1, $"{who} petitions Parliament for the {a.Name} ({p.Kind}, {Money.Format(p.CapitalFarthings)} of capital). Families may subscribe.");
    }

    /// <summary>Royal assent: work starts; the outside investors take up whatever families have not subscribed.</summary>
    internal static void Authorise(GameData data, WorldState s, int project)
    {
        var p = data.Lines!.Projects[project]; var ls = s.Lines;
        ls.Stage[project] = LineStage.Building;
        ls.ActId[project] = "";
        ls.OpenTick[project] = s.Tick + (long)p.BuildMonths * GameClock.DaysPerMonth;
        s.Log(-1, $"Royal assent for the {p.Name}. Work begins; it should open in about {(p.BuildMonths + 6) / 12} year(s).");
    }

    /// <summary>The bill lapsed: the project can be promoted again; subscriptions are returned.</summary>
    internal static void Lapsed(GameData data, WorldState s, int project)
    {
        var ls = s.Lines;
        ls.Stage[project] = LineStage.Unpromoted;
        ls.ActId[project] = "";
        ls.Promoter[project] = -1;
        for (int f = 0; f < ls.Subscribed[project].Length; f++)
        {
            long x = ls.Subscribed[project][f];
            if (x <= 0) continue;
            ls.Subscribed[project][f] = 0;
            if (!s.Firms[f].Bankrupt) s.Firms[f].Cash += x;
        }
    }

    /// <summary>Weekly, after the carriers: tonnage for the hazard, and the line companies' net revenue on what they carried.</summary>
    internal static void Weekly(GameData data, WorldState s)
    {
        var d = data.Lines;
        if (d is null || !s.Lines.Enabled) return;
        var ls = s.Lines;
        for (int l = 0; l < data.Links.Count; l++) ls.LinkTonnesYear[l] += s.LinkTonnesThisWeek[l];
        for (int l = 0; l < data.Links.Count; l++)
        {
            int p = d.EraGate[l][s.LinkEra[l]];
            if (p < 0 || ls.Stage[p] != LineStage.Open || s.LinkTonnesThisWeek[l] <= 0) continue;
            var e = Transport.Era(data, s, l);
            long perTonne = (e.BulkFarthingsPerTonne + e.MerchandiseFarthingsPerTonne) / 2;
            ls.RevenueThisMonth[p] += (d.TollShare * d.Projects[p].OtherRevenueFactor).MulRound(s.LinkTonnesThisWeek[l] * perTonne);
        }
    }

    /// <summary>Month end, before the accounts: lines that are finished open; dividends are paid on subscribed capital.</summary>
    internal static void MonthEnd(GameData data, WorldState s)
    {
        var d = data.Lines;
        if (d is null || !s.Lines.Enabled) return;
        var ls = s.Lines;
        bool opened = false;
        foreach (var p in d.Projects)
        {
            if (ls.Stage[p.Index] != LineStage.Building || s.Tick < ls.OpenTick[p.Index] - 1) continue;
            ls.Stage[p.Index] = LineStage.Open;
            ls.OpenedYear[p.Index] = data.Economy.StartYear + (int)((s.Tick + 1) / GameClock.DaysPerYear); // usable from the next day
            opened = true;
        }
        if (opened) Transport.UpdateEras(data, s, log: true);
        Array.Clear(ls.IncomeLastMonth); // dividends for the month just closed
        foreach (var p in d.Projects)
        {
            long rev = ls.RevenueThisMonth[p.Index];
            ls.RevenueLastMonth[p.Index] = rev;
            ls.RevenueThisMonth[p.Index] = 0;
            if (rev <= 0) continue;
            long capital = CapitalNow(data, s, p);
            for (int f = 0; f < s.Firms.Count; f++)
            {
                long sub = ls.Subscribed[p.Index][f];
                if (sub <= 0 || s.Firms[f].Bankrupt) continue;
                long pay = (long)((Int128)rev * sub / capital);
                s.Firms[f].Cash += pay;
                ls.IncomeLastMonth[f] += pay;
            }
        }
    }

    /// <summary>A firm's canal and railway subscriptions at par (collateral and wealth; 0 when lines are off).</summary>
    public static long Holdings(WorldState s, int firm)
    {
        var ls = s.Lines;
        if (!ls.Enabled) return 0;
        long v = 0;
        for (int p = 0; p < ls.Subscribed.Length; p++) v += ls.Subscribed[p][firm];
        return v;
    }

    /// <summary>
    /// The company's capital now. Later eras that the project gates (doubled track, more trains) are paid for by new capital
    /// raised from outside investors in proportion to the added capacity, so subscribers are diluted:
    /// capital × Σ capacity now / Σ capacity of the project's own eras, over the links where it is the working line.
    /// </summary>
    public static long CapitalNow(GameData data, WorldState s, LineProject p)
    {
        var d = data.Lines!;
        long own = 0, now = 0;
        foreach (var (l, e) in p.Eras)
        {
            if (d.EraGate[l][s.LinkEra[l]] != p.Index) continue;
            own += data.Links[l].Eras[e].CapacityTonnesPerMonth;
            now += Transport.Era(data, s, l).CapacityTonnesPerMonth;
        }
        return own <= 0 || now <= own ? p.CapitalFarthings : (long)((Int128)p.CapitalFarthings * now / own);
    }

    private static readonly Fixed Twenty = Fixed.FromInt(20);
    // Clamped here: 2^(30·log2 e) overflows Q32.32, and years far from promoteYear give large logits.
    private static Fixed Logistic(Fixed x) => PoliticsSystem.Logistic(Fixed.Clamp(x, -Twenty, Twenty));
}
