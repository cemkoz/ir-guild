using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Tech;

/// <summary>
/// Read-only site and re-equipment estimates (ADR-040): where a works could go, and what each method would cost and earn in the works'
/// own town. Pure functions of (data, state); they repeat the checks <c>FirmActions.Build</c> and <c>FirmActions.Retrofit</c> make,
/// in the same order, without their side effects.
/// </summary>
public static class Sites
{
    public static SiteEligibility Eligibility(GameData data, WorldState s, int firm, int city, int type, int method)
    {
        var bt = data.BuildingTypes[type];
        var f = s.Firms[firm];
        var m = method >= 0 ? data.Technology.Methods[method] : Technology.BestNew(data, s, type, firm: firm);
        var c = data.Cities[city];
        // Plot kinds: every kind the town has, with how many plots are open, free to this firm, and still to open with growth.
        int n = FirmActions.PlotCount(data, s, city);
        var kinds = new List<PlotKindSite>();
        foreach (var kind in GameData.PlotKindNames)
        {
            int total = 0, open = 0, free = 0, upcoming = 0;
            for (int p = 0; p < n; p++)
            {
                if (FirmActions.PlotKind(data, s, city, p) != kind) continue;
                total++;
                if (!TownSystem.PlotOpen(data, s, city, p)) { upcoming++; continue; }
                open++;
                int r = FirmActions.PlotReservedFor(data, s, city, p);
                if (!FirmActions.PlotTaken(s, city, p) && (r < 0 || r == firm)) free++;
            }
            if (total == 0) continue;
            kinds.Add(new PlotKindSite(kind, bt.FitsPlot(kind), open, free, upcoming));
        }
        var blockers = new List<string>();
        string? reason = null;
        void Block(string code, string why) { blockers.Add(code); reason ??= why; }
        if (f.Bankrupt) Block("firm-bankrupt", "The firm is bankrupt.");
        if (!FirmActions.CanBuildAt(data, city, bt))
            Block("no-resource", $"{bt.Name} needs local {data.Goods[bt.RequiresResource].Name.ToLowerInvariant()} deposits, which {c.Name} lacks.");
        int plot = FirmActions.FreePlot(data, s, city, bt, firm);
        if (plot < 0)
        {
            bool anyKind = kinds.Any(k => k.Fits);
            Block(anyKind ? "no-free-plot" : "no-suitable-plot",
                anyKind ? $"Every {string.Join(" or ", bt.PlotKinds)} plot open in {c.Name} is taken."
                        : $"{c.Name} has no {string.Join(" or ", bt.PlotKinds)} plots.");
        }
        if (m.BuildingType != type) Block("wrong-method", $"{m.Name} is not a method for {bt.Name}.");
        if (m.BackgroundOnly) Block("background-only", $"{m.Name} is not worked in a manufactory.");
        if (!Technology.Available(data, s, m, firm)) Block("not-yet-available", $"{m.Name} is not available until {m.FromYear}.");
        if (Technology.Obsolete(data, s, m)) Block("obsolete", $"Nobody builds {m.Name} any more.");
        long bill = ConstructionBills.Quote(data, s, city, m.BuildCostPerLevel);
        if (f.Spendable < bill) Block("no-cash", "Not enough cash or credit.");
        var gate = Dynasty.Experience.Check(data, s, firm, type);
        if (!gate.Ok) Block("know-how", gate.Reason ?? "The house lacks the know-how.");
        return new SiteEligibility(c.Id, bt.Id, m.Id, bt.PlotKinds.Length == 0 ? GameData.PlotKindNames : bt.PlotKinds, kinds,
            plot >= 0 ? FirmActions.PlotId(data, s, city, plot) : null, bill, blockers.Count == 0, blockers, reason);
    }

    /// <summary>Every method of the works' type except its own, fittable or not, cheapest unit cost first.</summary>
    public static IReadOnlyList<RetrofitEstimate> RetrofitEstimates(GameData data, WorldState s, Building b)
    {
        var cur = Technology.Of(data, b);
        var list = new List<RetrofitEstimate>();
        foreach (int k in data.Technology.MethodsOf[b.Type])
        {
            var m = data.Technology.Methods[k];
            if (m.Index == b.Method || m.BackgroundOnly) continue;
            string? why = Technology.RetrofitBlocked(data, s, b, m);
            long cost = Technology.RetrofitCost(data, s, b, m);
            long bill = ConstructionBills.Quote(data, s, b.City, cost);
            if (why is null && s.Firms[b.Firm].Spendable < bill) why = "Not enough cash or credit to re-equip.";
            var (national, _) = Technology.RetrofitGain(data, s, b, m);
            long local = LocalMonthly(data, s, b, m) - LocalMonthly(data, s, b, cur);
            string code = why is null ? "ok" : m.Kind == MethodKind.Rebuild ? "needs-new-works"
                : !Technology.Available(data, s, m, b.Firm) ? "not-yet-available"
                : !Technology.IsRetrofitAncestor(data, b.Method, m.Index) ? "other-lineage"
                : s.Firms[b.Firm].Spendable < bill ? "no-cash" : "blocked";
            list.Add(new RetrofitEstimate(m.Id, m.Name, m.Kind == MethodKind.Retrofit ? "retrofit" : "rebuild", m.FromYear, why is null, code, why,
                cost, bill, local, national, local > 0 ? (bill + local - 1) / local : -1, Technology.UnitCost(data, s, m).Round()));
        }
        return list.OrderBy(e => e.UnitCostPerBatch).ThenBy(e => e.Method, StringComparer.Ordinal).ToList();
    }

    /// <summary>Monthly profit of the works with method m at full capacity, at its own town's prices and wages (reference price where
    /// the town has no market for a good), with its own pay premium and staffing ignored.</summary>
    private static long LocalMonthly(GameData data, WorldState s, Building b, Method m)
    {
        var r = data.Recipes[m.Recipe];
        long batches = m.BatchesPerLevel * b.Level;
        long margin = -Technology.ConversionPerBatch(data, s, m);
        foreach (var o in r.Outputs) margin += o.Quantity * Markets.UnitValue(data, s, b.City, o.Good);
        foreach (var i in r.Inputs) margin -= i.Quantity * Markets.UnitValue(data, s, b.City, i.Good);
        return batches * margin - WageSystem.Monthly(data, s, b.City, m.WagesPerLevel) * b.Level;
    }
}

/// <summary>
/// Where a works type could be built in a town now (ADR-040). PlotKindsNeeded: the type's plot kinds (all kinds when it takes any).
/// Kinds: per plot kind in the town, whether the type fits it and how many plots are open, free to this house and still to open with
/// growth. FirstFreePlot: the plot a build without a plot id would take. Bill: farthings incl. construction bills. CanBuild: no blockers.
/// Blockers (codes, in the order Build checks them): firm-bankrupt, no-resource, no-suitable-plot, no-free-plot, wrong-method,
/// background-only, not-yet-available, obsolete, no-cash, know-how. Reason: the first blocker in words.
/// </summary>
public sealed record SiteEligibility(string City, string BuildingType, string Method, IReadOnlyList<string> PlotKindsNeeded,
    IReadOnlyList<PlotKindSite> Kinds, string? FirstFreePlot, long Bill, bool CanBuild, IReadOnlyList<string> Blockers, string? Reason);

public sealed record PlotKindSite(string Kind, bool Fits, int Open, int Free, int Upcoming);

/// <summary>
/// Re-equipping one works with a method (ADR-040). CanFit: it could be done now. Code: ok, needs-new-works (a rebuild method),
/// not-yet-available, other-lineage, no-cash, blocked. Reason: in words (null when ok). Cost: farthings before construction bills;
/// Bill: with them. LocalMonthlyGain: monthly profit change at full capacity at the works' own town prices and wages; NationalMonthlyGain:
/// the same at national prices (what AI houses use). PaybackMonths: Bill / LocalMonthlyGain rounded up (−1 when no gain).
/// UnitCostPerBatch: the method's national unit cost, the order of the list.
/// </summary>
public sealed record RetrofitEstimate(string Method, string Name, string Kind, int FromYear, bool CanFit, string Code, string? Reason,
    long Cost, long Bill, long LocalMonthlyGain, long NationalMonthlyGain, long PaybackMonths, long UnitCostPerBatch);
