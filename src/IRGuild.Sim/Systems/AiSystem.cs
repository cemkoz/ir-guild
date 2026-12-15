using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Tech;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>
/// Rule-based rival firms (Phase 1): greedy return-on-investment builders that ship output to the best
/// market and close persistent loss-makers. Each AI firm reviews every N months (staggered by firm index).
/// They see only current prices, and they account for their own price impact, as a careful merchant would.
/// </summary>
internal static class AiSystem
{
    private const int ClosureAgeDays = 24 * GameClock.DaysPerMonth;
    /// <summary>Diagnostics only (never set in play): receives a line per candidate a review considers.</summary>
    internal static Action<string>? Trace;

    public static void Run(GameData data, WorldState s)
    {
        var diff = data.Scenario.AiDifficulties[s.AiDifficulty];
        int every = diff.ReviewEveryMonths, tradeEvery = diff.TradeReviewEveryMonths;
        int month = (int)GameClock.MonthIndex(s.Tick);
        foreach (var f in s.Firms)
        {
            if (!f.IsAi || f.Bankrupt) continue;
            var spec = data.Scenario.AiFirms.FirstOrDefault(a => a.Id == f.Id) ?? AiFirmSpec.Generalist;
            // Liquidity (checked monthly): a firm over its credit line first stops buying cargoes, then sells the works
            // that are losing most (by their own smoothed accounts) until it is back within the line.
            if (f.Cash < -f.CreditLimit) s.Routes.RemoveAll(r => r.Firm == f.Index && r.BuyAtOrigin);
            while (f.Cash < -f.CreditLimit)
            {
                var worst = s.Buildings.Where(b => b.Firm == f.Index).OrderBy(b => b.ProfitTrend).ThenBy(b => b.Id).FirstOrDefault();
                if (worst is null) break;
                Close(data, s, f, worst);
            }
            // Debt (ADR-014): a bill is rolled over only while the house needs the money; a house with the cash lets it run off.
            ManageDebt(data, s, f, diff);
            // Materials keep coming only while the works use them: a supply route whose goods are piling up in the
            // warehouse (over two months' worth) is stopped; the works' own local buying covers any later need.
            s.Routes.RemoveAll(r => r.Firm == f.Index && r.BuyAtOrigin && !r.SellAtDestination
                && f.Inventory[s.Ix(r.To, r.Good)] > 2 * r.QuantityPerMonth);
            ClearSurplusStock(data, s, f);
            if (data.Scenario.AiStrategy is { DropLosingSellRoutes: true }) DropLosingSellRoutes(data, s, f);
            // A trading house reviews monthly: its commitments are a month's cargo, not a mill.
            if (spec.Trader)
            {
                if ((month + f.Index) % tradeEvery == 0) TradeReview(data, s, f, spec, diff);
                // A merchant with no venture worth sailing for two years puts his capital into works instead.
                if (!Idle(s, f) || s.Routes.Any(r => r.Firm == f.Index && r.BuyAtOrigin && r.SellAtDestination)) continue;
            }
            if ((month + f.Index) % every != 0) continue;
            // Always draw exactly one number per review so the AI stream doesn't depend on choices. A less able house
            // may settle on any of its top few projects, not the best.
            uint pick = s.AiRng.NextUInt((uint)diff.ChoiceSpread);
            long hurdle = (spec.MinAnnualReturn ?? data.Scenario.AiMinAnnualReturn).MulRound(1000) + diff.HurdleAdd.MulRound(1000);

            // 1. Close persistent loss-makers, and the routes that served them. Judged on the works' own smoothed
            // accounts, not as if built anew (which would count its own output against it and close sound works).
            foreach (var b in s.Buildings.Where(b => b.Firm == f.Index && s.Tick - b.BuiltTick >= ClosureAgeDays && b.ProfitTrend < 0
                         && b.ProfitLastMonth < 0).ToList())
                Close(data, s, f, b);
            // A works' own accounts are kept at local prices before its sales move them; the firm's books are the truth.
            // A house in overdraft whose books show a loss retrenches: it sells its weakest works (least profit per pound
            // invested) at each review until it pays its way again.
            // ADR-035: only works that are not paying their way on their own smoothed accounts are sold this way. A month's loss
            // on the books while every works earns is working capital (inputs bought ahead, stock awaiting sale); the overdraft
            // line is there for it, and selling sound plant at the demolition refund destroyed the houses (2026-12-14 probe).
            if (f.Cash < 0 && f.LastMonthProfit < 0)
            {
                var weakest = s.Buildings.Where(b => b.Firm == f.Index && s.Tick - b.BuiltTick >= ClosureAgeDays
                        && (data.Scenario.AiStrategy is not { RetrenchOnlyLosers: true } || b.ProfitTrend <= 0))
                    .OrderBy(b => b.ProfitTrend * 1000 / Math2.MaxLong(1, FirmActions.UpgradeCost(data, b))).ThenBy(b => b.Id).FirstOrDefault();
                if (weakest is not null) Close(data, s, f, weakest);
            }

            // ADR-036: a house keeps no hired manager without a works for him to run.
            if (s.Dynasty.Experts.Count > 0)
                s.Dynasty.Experts.RemoveAll(e => e.Firm == f.Index && (e.Building < 0 || !s.Buildings.Any(b => b.Id == e.Building)));

            // 2. Expand into the best-returning project it can afford with a 25% cash buffer, keeping back three
            // months' wages for the works it already runs (a house that spends its last pound on plant is one bad
            // quarter from the bankers' door).
            long reserve = Reserve(data, s, f, diff);
            long free = f.Cash + diff.CreditUse.MulRound(Math2.MaxLong(0, f.CreditLimit)) - reserve;
            // Beyond its own cash a house may borrow up to its leverage target (ADR-014): plans are judged on cash plus
            // that headroom, and the money is raised only for the project chosen.
            long cash = free;
            free += Headroom(data, s, f, spec, diff);
            var options = new List<Option>();
            // A new site beyond the family's span needs a hired manager: salary plus the agency loss (ADR-005).
            var eco = data.Economy;
            int sites = Management.Establishments(s, f.Index), load = Management.Load(s, f.Index);
            bool nextManaged = eco.FamilySpanOfControl > 0 && sites >= eco.FamilySpanOfControl;
            // The marginal loss counts the extra leakage on every site already under hired managers too:
            // (m+1)·L(m+1) − m·L(m) of one site's output, not just L(m+1).
            // An Old-fashioned head of family builds only with methods that have proved themselves (ADR-013 "Character traits").
            int waitYears = Dynasty.StatusQuery.MinMethodAge(data, s, f.Index);
            // A house that has found nothing worth building in its own trade for two years looks beyond it, in its own towns.
            bool diversify = Idle(s, f);
            var strategy = data.Scenario.AiStrategy;
            Fixed nextLoss = nextManaged ? MarginalAgencyLoss(eco, Math2.MaxInt(1, load + 1 - eco.FamilySpanOfControl)) : Fixed.Zero;
            for (int c = 0; c < s.CityCount; c++)
                for (int t = 0; t < data.BuildingTypes.Count; t++)
                {
                    var bt = data.BuildingTypes[t];
                    bool inFocus = InFocus(spec.Focus, t), home = spec.BuildsIn(c);
                    // ADR-035: with a strategy the house may enter any trade in any home town at a premium over its hurdle;
                    // its own trades get a discount. Without one, ADR-015's cage (own trades and towns; others after idling).
                    // Returns elsewhere are judged at a haircut (multiplicative, so the edge holds whatever the level of returns).
                    Fixed judged = Fixed.One;
                    if (strategy is null) { if ((!diversify && !inFocus) || !home) continue; }
                    else
                    {
                        if (data.Cities[c].Abroad) continue;
                        if (!inFocus && !diversify) judged = judged * (Fixed.One - strategy.OutsideFocusHaircut);
                        if (!home) judged = judged * (Fixed.One - strategy.AwayTownHaircut);
                    }
                    if (!FirmActions.CanBuildAt(data, c, bt)) continue;
                    // A new works uses the cheapest method the trade offers now (ADR-012); its plot kinds may differ from the type's (ADR-041).
                    var method = Technology.BestNew(data, s, t, waitYears, f.Index);
                    if (!Technology.Buildable(data, s, method, f.Index)) continue;
                    if (FirmActions.AiPlot(data, s, c, bt, -1, method) < 0) continue;
                    // ADR-036: the house needs the know-how for the works' tier; failing that, it may hire a manager out of
                    // such a works in this town, whose salary then counts against the works.
                    int hireTier = 0;
                    if (!Dynasty.Experience.Check(data, s, f.Index, t).Ok)
                    {
                        if (!Dynasty.Experience.ExpertsOn(data, s)) continue;
                        hireTier = Dynasty.Experience.BestAvailableTier(data, s, c, data.Dynasty!.IndustryOfBuildingType[t], f.Index, bt.Tier);
                        if (hireTier == 0) continue;
                    }
                    long buildCost = method.BuildCostPerLevel;
                    var o = Evaluate(data, s, c, t, method);
                    Trace?.Invoke($"{s.Tick / GameClock.DaysPerMonth} {f.Id} build {data.Cities[c].Id} {bt.Id} cost £{buildCost / 960} free £{free / 960} profit/m £{(o is null ? -1 : o.Value.MonthlyProfit / 960)} ret {(o is null ? 0 : o.Value.MonthlyProfit * 12 * 1000 / buildCost)} hurdle {hurdle}");
                    if (buildCost + buildCost / 4 > free) continue;
                    if (o is null) continue;
                    if (strategy is { WorkingCapitalReserve: true } && buildCost + buildCost / 4 + 3 * Math2.MaxLong(0, o.Value.Revenue - o.Value.MonthlyProfit) > free) continue;
                    // Output in a trade the family doesn't know comes out short (ADR-013 know-how): an unfamiliar works is
                    // judged at the output the family could actually get from it.
                    o = o.Value with { MonthlyProfit = o.Value.MonthlyProfit - (Fixed.One - FamilyKnowHow(data, s, f, t)).MulRound(Math2.MaxLong(0, o.Value.Revenue)) };
                    if (hireTier > 0)
                        o = o.Value with { MonthlyProfit = o.Value.MonthlyProfit - Dynasty.Experience.ExpertSalary(data.Dynasty!, Dynasty.Experience.ExpertKnowHow(data.Dynasty!, hireTier)) };
                    if (nextManaged)
                        o = o.Value with { MonthlyProfit = o.Value.MonthlyProfit - (hireTier > 0 ? 0 : eco.ManagerSalaryPerMonthFarthings) - nextLoss.MulRound(Math2.MaxLong(0, o.Value.Revenue)) };
                    long annualPermille = o.Value.MonthlyProfit * 12 * 1000 / buildCost;
                    annualPermille = judged.MulRound(annualPermille);
                    if (annualPermille < hurdle) continue;
                    long owned = s.Buildings.Count(b => b.Firm == f.Index && b.City == c && b.Type == t);
                    options.Add(o.Value with { ReturnPermille = annualPermille / (1 + owned), Method = method.Index, Cost = buildCost, HireTier = hireTier });
                }
            // Expanding existing works needs no new plot: the outlet for capital once a town fills up. Only works that
            // are paying their way on their own accounts are expanded.
            foreach (var b in s.Buildings.Where(b => b.Firm == f.Index && b.ProfitTrend > 0).OrderBy(b => b.Id))
            {
                long cost = FirmActions.UpgradeCost(data, b);
                if (cost + cost / 4 > free) continue;
                var o = Evaluate(data, s, b.City, b.Type, Technology.Of(data, b));
                if (o is null) continue;
                long annualPermille = o.Value.MonthlyProfit * 12 * 1000 / cost;
                if (annualPermille < hurdle) continue;
                if (options.Any(x => x.UpgradeId != 0 && x.City == b.City && x.Type == b.Type)) continue;
                long owned = s.Buildings.Count(x => x.Firm == f.Index && x.City == b.City && x.Type == b.Type);
                options.Add(o.Value with { ReturnPermille = annualPermille / (1 + owned), UpgradeId = b.Id, Cost = cost });
            }
            // Re-equipping a works with a later method of its lineage (ADR-012), judged on the gain at national prices. The
            // head's character colours the judgement: an Innovator sees more in it, an Old-fashioned head less, and waits
            // until a method has proved itself for years (ADR-013 addendum "Character traits").
            Fixed appetite = Dynasty.StatusQuery.AiRetrofitAppetite(data, s, f.Index);
            foreach (var b in s.Buildings.Where(b => b.Firm == f.Index).OrderBy(b => b.Id))
            {
                var opts = Technology.RetrofitOptions(data, s, b).Where(x => s.Year(data) - x.FromYear >= waitYears).ToList();
                if (opts.Count == 0) continue;
                var m = opts[0];
                var (gain, cost) = Technology.RetrofitGain(data, s, b, m);
                if (gain <= 0 || cost <= 0 || cost + cost / 4 > free) continue;
                long annualPermille = appetite.MulRound(gain * 12 * 1000 / cost);
                if (annualPermille < hurdle) continue;
                options.Add(new Option(b.City, b.Type, b.City, gain, ReturnPermille: annualPermille, UpgradeId: b.Id, Method: m.Index, Retrofit: true, Cost: cost));
            }
            if (options.Count > 0)
            {
                options.Sort((a, b) => a.ReturnPermille != b.ReturnPermille ? b.ReturnPermille.CompareTo(a.ReturnPermille)
                    : a.City != b.City ? a.City.CompareTo(b.City) : a.Type != b.Type ? a.Type.CompareTo(b.Type)
                    : a.UpgradeId != b.UpgradeId ? a.UpgradeId.CompareTo(b.UpgradeId) : a.Retrofit.CompareTo(b.Retrofit));
                // The house settles on one of its top few projects; if the bankers won't fund it, it falls back down the
                // list to the best one it can pay for, rather than sitting on its cash. No house borrows to expand while
                // its books show a loss.
                int first = (int)(pick % (uint)Math2.MinInt(diff.ChoiceSpread, options.Count));
                Option? funded = null;
                // It asks the bankers once, for the project it chose; whatever that raises stays in hand for the next best.
                long want = options[first].Cost + options[first].Cost / 4 - cash;
                if (want > 0 && f.LastMonthProfit >= 0) cash += Raise(data, s, f, spec, diff, want, plant: true);
                for (int k = 0; k < options.Count; k++)
                {
                    var o = options[(first + k) % options.Count];
                    if (o.Cost + o.Cost / 4 <= cash) { funded = o; break; }
                }
                if (funded is null) goto trade;
                var choice = funded.Value;
                Building? built;
                if (choice.Retrofit)
                {
                    built = s.Buildings.First(b => b.Id == choice.UpgradeId);
                    FirmActions.Retrofit(data, s, f, built, choice.Method, out _);
                    built = null; // routes unchanged
                }
                else if (choice.UpgradeId != 0)
                {
                    built = s.Buildings.First(b => b.Id == choice.UpgradeId);
                    if (!FirmActions.Upgrade(data, s, f, built, out _)) built = null;
                }
                else
                {
                    var hired = choice.HireTier > 0
                        ? Dynasty.Experience.Hire(data, s, f.Index, choice.City, data.Dynasty!.IndustryOfBuildingType[choice.Type], choice.HireTier, out _) : null;
                    built = FirmActions.Build(data, s, f, choice.City, choice.Type, out _,
                        plot: FirmActions.AiPlot(data, s, choice.City, data.BuildingTypes[choice.Type], -1,
                            choice.Method >= 0 ? data.Technology.Methods[choice.Method] : null), method: choice.Method);
                    if (built is null && hired is not null) Dynasty.Experience.Release(s, hired);
                }
                if (built is not null)
                {
                    if (choice.SellCity != choice.City) AddSellRoutes(data, s, f, choice);
                    AddSupplyRoutes(data, s, f, choice);
                }
            }
            // 3. A specialised house also deals in the goods of its own trade (buying its materials where they are
            // cheap, selling its wares where they are dear), within its route allowance.
            trade:
            InvestInLines(data, s, f, diff, hurdle);
            if (spec.MaxRoutes > 0) TradeReview(data, s, f, spec, diff);
        }
    }

    /// <summary>
    /// Stock a house holds in a town beyond two months of what its own works there use and its own routes carry out of it
    /// (output piling up past a route's volume) goes on offer there, paced (ADR-027), no lower than the auto-sell floor. Stock
    /// that nothing of the house's uses or ships is Logistics.ClearDeadStock's. Stock ties up money (ADR-025's carry charge).
    /// </summary>
    private static void ClearSurplusStock(GameData data, WorldState s, Firm f)
    {
        int goods = s.GoodCount;
        for (int c = 0; c < data.Cities.Count; c++)
            for (int g = 0; g < goods; g++)
            {
                long have = f.Inventory[s.Ix(c, g)];
                if (have <= 0 || !data.Cities[c].HasMarket[g]) continue;
                long need = 0;
                foreach (var b in s.Buildings)
                {
                    if (b.Firm != f.Index || b.City != c) continue;
                    var m = Technology.Of(data, b);
                    foreach (var i in data.Recipes[m.Recipe].Inputs)
                        if (i.Good == g) need = Math2.SatAdd(need, i.Quantity * m.BatchesPerLevel * b.Level);
                }
                foreach (var r in s.Routes)
                    if (r.Firm == f.Index && r.From == c && r.Good == g) need = Math2.SatAdd(need, r.QuantityPerMonth);
                // Stock nothing of the house's uses or ships is Logistics.ClearDeadStock's (ADR-027); this is the surplus over a need.
                long surplus = have - 2 * need;
                if (need == 0 || surplus <= 0) continue;
                Trade.Logistics.Offer(data, s, f, c, g, surplus, Markets.AutoSellFloor.MulRound(s.PriceFarthings[s.Ix(c, g)]));
            }
    }

    /// <summary>Sell a works (and the sell routes that only it fed).</summary>
    private static void Close(GameData data, WorldState s, Firm f, Building b)
    {
        var outputs = data.Recipes[Technology.Of(data, b).Recipe].Outputs.Select(o => o.Good).ToArray();
        var inputs = data.Recipes[Technology.Of(data, b).Recipe].Inputs.Select(i => i.Good).ToArray();
        FirmActions.Demolish(data, s, f, b);
        // Supply routes that fed only this works stop too.
        s.Routes.RemoveAll(r => r.Firm == f.Index && r.BuyAtOrigin && !r.SellAtDestination && r.To == b.City && Array.IndexOf(inputs, r.Good) >= 0
            && !s.Buildings.Any(o => o.Firm == f.Index && o.City == b.City
                && Array.Exists(data.Recipes[Technology.Of(data, o).Recipe].Inputs, x => x.Good == r.Good)));
        s.Routes.RemoveAll(r => r.Firm == f.Index && !r.BuyAtOrigin && r.From == b.City && Array.IndexOf(outputs, r.Good) >= 0
            && !s.Buildings.Any(o => o.Firm == f.Index && o.City == b.City
                && Array.Exists(data.Recipes[Technology.Of(data, o).Recipe].Outputs, x => x.Good == r.Good)));
    }

    private static void AddSellRoutes(GameData data, WorldState s, Firm f, Option choice)
    {
        var built = s.Buildings.Where(b => b.Firm == f.Index && b.City == choice.City && b.Type == choice.Type);
        foreach (var b in built) Trade.Logistics.RemoveSellOrders(data, s, b); // shipped away, not sold here
        var recipe = data.Recipes[data.Technology.Methods[choice.Method].Recipe];
        foreach (var o in recipe.Outputs)
        {
            var existing = s.Routes.FirstOrDefault(r => r.Firm == f.Index && r.From == choice.City && r.To == choice.SellCity && r.Good == o.Good && !r.BuyAtOrigin);
            long qty = data.Technology.Methods[choice.Method].BatchesPerLevel * o.Quantity;
            if (existing != null) { existing.QuantityPerMonth += qty; continue; }
            s.Routes.Add(new TradeRoute
            {
                Id = s.NextEntityId++, Firm = f.Index, From = choice.City, To = choice.SellCity, Good = o.Good,
                QuantityPerMonth = qty, BuyAtOrigin = false, SellAtDestination = true,
            });
        }
    }

    /// <summary>Materials bought in another town (a cotton master buys his cotton at the port) arrive by a standing route.</summary>
    private static void AddSupplyRoutes(GameData data, WorldState s, Firm f, Option choice)
    {
        var m = data.Technology.Methods[choice.Method];
        var r = data.Recipes[m.Recipe];
        for (int i = 0; i < r.Inputs.Length; i++)
        {
            int src = choice.Sources is { } ss ? ss[i] : choice.City;
            if (src == choice.City) continue;
            long qty = m.BatchesPerLevel * r.Inputs[i].Quantity;
            var existing = s.Routes.FirstOrDefault(x => x.Firm == f.Index && x.From == src && x.To == choice.City && x.Good == r.Inputs[i].Good && x.BuyAtOrigin && !x.SellAtDestination);
            if (existing != null) { existing.QuantityPerMonth += qty; continue; }
            s.Routes.Add(new TradeRoute
            {
                Id = s.NextEntityId++, Firm = f.Index, From = src, To = choice.City, Good = r.Inputs[i].Good,
                QuantityPerMonth = qty, BuyAtOrigin = true, SellAtDestination = false,
            });
        }
    }

    /// <summary>A specialised house builds only in its own trades; an empty focus is a generalist.</summary>
    /// <summary>The know-how factor the family would bring to a new works of this type (its own best, no appointee).</summary>
    private static Fixed FamilyKnowHow(GameData data, WorldState s, Firm f, int type)
    {
        var dd = data.Dynasty;
        if (dd is null || !s.Dynasty.Enabled) return Fixed.One;
        var fam = s.Dynasty.OfFirm(f.Index);
        int n = dd.IndustryOfBuildingType[type];
        if (fam is null || n < 0) return Fixed.One;
        var kh = dd.File.KnowHow;
        Fixed floor = Dynasty.DynastyData.F(kh.ProductivityFloor);
        return floor + (Fixed.One - floor) * Fixed.Min(Fixed.One, fam.KnowHow[n] / Dynasty.DynastyData.F(kh.FrontierThreshold));
    }

    /// <summary>
    /// ADR-035: a route that carries the house's own output to sell elsewhere is dropped once the far market, less carriage, pays
    /// no more than selling at home (prices move; carriage does not). The works then sell locally. Without this a house kept
    /// shipping Newcastle coal to London at a loss for years while every works showed a profit (2026-12-14 probe, seed 3).
    /// </summary>
    private static void DropLosingSellRoutes(GameData data, WorldState s, Firm f)
    {
        s.Routes.RemoveAll(r =>
        {
            if (r.Firm != f.Index || r.BuyAtOrigin || !r.SellAtDestination || !data.Cities[r.From].HasMarket[r.Good]) return false;
            var p = Transport.Path(data, s, r.From, r.To, r.Good);
            long carriage = data.Goods[r.Good].WeightTonnes.MulRound(Transport.PathCostNow(data, s, p, data.Goods[r.Good].Bulk));
            return Markets.UnitBid(data, s, r.To, r.Good) - carriage <= Markets.UnitBid(data, s, r.From, r.Good);
        });
    }

    private const long IdleTicks = 24L * GameClock.DaysPerMonth;

    /// <summary>No works built for two years (or ever, two years in): the house's own trade offers it nothing.</summary>
    private static bool Idle(WorldState s, Firm f)
    {
        long last = 0;
        foreach (var b in s.Buildings) if (b.Firm == f.Index && b.BuiltTick > last) last = b.BuiltTick;
        return s.Tick - last >= IdleTicks;
    }

    private static bool InFocus(int[] focus, int type) => focus.Length == 0 || Array.IndexOf(focus, type) >= 0;

    private static readonly long[] TradeLots = { 10, 25, 50, 100, 250, 500, 1000, 2500, 5000, 10000, 25000, 50000 };

    /// <summary>
    /// A house's trade review: drop buy-and-sell routes whose margin has gone, then open the best new one in the goods it
    /// deals in, sized to the lot with the largest monthly margin after its own price impact at both ends, carriage, a 5%
    /// risk allowance, the expected loss at sea (or the premium, if it insures) and, beyond the family's span, an agent's
    /// salary and the agency loss (ADR-005). The lot must clear the house's hurdle on the capital tied up
    /// (purchase cost × months in transit) and fit within its budget for one more venture. Paths through a chartered
    /// monopoly are skipped (ADR-008).
    /// </summary>
    private static void TradeReview(GameData data, WorldState s, Firm f, AiFirmSpec spec, AiDifficulty diff)
    {
        int maxRoutes = spec.MaxRoutes == 0 ? 0 : Math2.MaxInt(1, (int)diff.RouteShare.MulRound(spec.MaxRoutes));
        int maxOverseas = Math2.MinInt(spec.MaxOverseas, maxRoutes);
        foreach (var r in s.Routes.Where(r => r.Firm == f.Index && r.BuyAtOrigin && r.SellAtDestination).ToList())
        {
            // Judge a standing route without its own lot in the agency count (it is already in it).
            if (TradeMargin(data, s, f, spec, diff, r.From, r.To, r.Good, r.QuantityPerMonth, extraLoad: 0).margin <= 0)
                s.Routes.Remove(r);
        }
        // An agent at a port the house no longer trades with is let go (ADR-024).
        for (int c = 0; c < s.CityCount; c++)
            if (f.Agencies[c] && !s.Routes.Any(r => r.Firm == f.Index && (r.From == c || r.To == c))
                && !s.InTransit.Any(sh => sh.Firm == f.Index && (sh.ToCity == c || sh.FromCity == c)))
                Trade.Agencies.Close(data, s, f, c);
        int ventures = s.Routes.Count(r => r.Firm == f.Index && r.BuyAtOrigin && r.SellAtDestination);
        if (ventures >= maxRoutes) return;
        // Capital: a merchant keeps a reserve and spreads the rest over the ventures it may still open.
        long reserve = Reserve(data, s, f, diff);
        long own = Math2.MaxLong(0, f.Cash - reserve);
        long budget = (own + Headroom(data, s, f, spec, diff)) / (1 + maxRoutes - ventures);
        int overseasCount = s.Routes.Count(r => r.Firm == f.Index && r.BuyAtOrigin && r.SellAtDestination && (data.Cities[r.From].Abroad || data.Cities[r.To].Abroad));
        long hurdle = (spec.MinAnnualReturn ?? data.Scenario.AiMinAnnualReturn).MulRound(1000) + diff.HurdleAdd.MulRound(1000);
        (int from, int to, int good, long qty, long margin) best = (-1, -1, -1, 0, 0);
        for (int c = 0; c < s.CityCount; c++)
        {
            for (int d = 0; d < s.CityCount; d++)
            {
                if (d == c || (data.Cities[c].Abroad && data.Cities[d].Abroad)) continue;
                bool overseas = data.Cities[c].Abroad || data.Cities[d].Abroad;
                if (overseas && overseasCount >= maxOverseas) continue;
                // A port abroad needs the house's own agent there (ADR-024): the first venture carries the agency's fee.
                int port = data.Cities[c].Abroad ? c : data.Cities[d].Abroad ? d : -1;
                long agencyFee = port >= 0 && !f.Agencies[port] ? data.Economy.AgencyFeeFarthings : 0;
                for (int g = 0; g < data.Goods.Count; g++)
                {
                    if (!spec.DealsIn(g)) continue;
                    if (!data.Cities[c].HasMarket[g] || !data.Cities[d].HasMarket[g]) continue;
                    if (s.Routes.Any(r => r.Firm == f.Index && r.From == c && r.To == d && r.Good == g)) continue;
                    var path = Transport.Path(data, s, c, d, g);
                    if (!path.Reachable) continue;
                    long months = 1 + path.LagDays / GameClock.DaysPerMonth;
                    foreach (long q in TradeLots)
                    {
                        var (margin, cost) = TradeMargin(data, s, f, spec, diff, c, d, g, q, extraLoad: 1);
                        if (cost <= 0 || cost + agencyFee > budget) break;
                        if (agencyFee > 0) margin -= data.Economy.AgencyUpkeepPerMonthFarthings;
                        Trace?.Invoke($"{s.Tick / GameClock.DaysPerMonth} {f.Id} trade {data.Cities[c].Id}->{data.Cities[d].Id} {data.Goods[g].Id} q{q} cost £{cost / 960} budget £{budget / 960} margin £{margin / 960} ret {(margin > 0 ? margin * 12 * 1000 / (cost * months) : 0)} hurdle {hurdle}");
                        if (margin <= 0) continue;
                        long ret = margin * 12 * 1000 / (cost * months);
                        if (ret < hurdle) continue;
                        if (margin > best.margin) best = (c, d, g, q, margin);
                    }
                }
            }
        }
        if (best.from < 0) return;
        // A merchant's working capital is a month's cargo per month at sea; what his own cash doesn't cover he raises.
        {
            var bp = Transport.Path(data, s, best.from, best.to, best.good);
            long tied = Markets.BuyCost(data, s, best.from, best.good, best.qty) * (1 + bp.LagDays / GameClock.DaysPerMonth);
            long gap = tied - own / (1 + maxRoutes - ventures);
            if (gap > 0 && Raise(data, s, f, spec, diff, gap, plant: false) < gap) return;
        }
        bool insure = spec.Insure && (data.Cities[best.from].Abroad || data.Cities[best.to].Abroad);
        foreach (int c in new[] { best.from, best.to })
            if (data.Cities[c].Abroad && !f.Agencies[c]) Trade.Agencies.Open(data, s, f, c);
        s.Routes.Add(new TradeRoute
        {
            Id = s.NextEntityId++, Firm = f.Index, From = best.from, To = best.to, Good = best.good,
            QuantityPerMonth = best.qty, BuyAtOrigin = true, SellAtDestination = true, Insured = insure,
        });
    }

    private static (long margin, long cost) TradeMargin(GameData data, WorldState s, Firm f, AiFirmSpec spec, AiDifficulty diff, int c, int d, int g, long q, int extraLoad)
    {
        if (q <= 0 || q > s.Stock[s.Ix(c, g)] / diff.LotStockDivisor || q > s.Stock[s.Ix(d, g)] / diff.LotStockDivisor) return (long.MinValue, 0);
        var path = Transport.Path(data, s, c, d, g);
        if (!path.Reachable || Transport.ClosedLink(data, s, path) >= 0) return (long.MinValue, 0);
        long cost = Markets.BuyCost(data, s, c, g, q);
        long revenue = Markets.SaleRevenue(data, s, d, g, q);
        long carriage = (data.Goods[g].WeightTonnes * q).MulRound(path.CostFarthingsPerTonne);
        Fixed lossRate = Transport.PathLossRate(data, s, path);
        bool insure = spec.Insure && (data.Cities[c].Abroad || data.Cities[d].Abroad);
        long sea = insure ? (lossRate * data.Economy.InsuranceLoading).MulRound(cost) : lossRate.MulRound(revenue);
        long risk = revenue / 20 + sea;
        // Beyond the family's span an agent runs the venture: his salary, and a share of the goods goes astray.
        var eco = data.Economy;
        long agency = 0;
        int span = eco.FamilySpanOfControl;
        if (span > 0 && Management.Load(s, f.Index) + extraLoad > span)
        {
            Fixed loss = MarginalAgencyLoss(eco, Management.Load(s, f.Index) + extraLoad - span);
            agency = eco.ManagerSalaryPerMonthFarthings + loss.MulRound(revenue);
        }
        return (revenue - risk - cost - carriage - agency, cost);
    }

    // ───────────────────────── Canal and railway subscriptions (ADR-022) ─────────────────────────

    /// <summary>
    /// A house puts spare cash (beyond its reserve; never borrowed) into a line that is before Parliament or being built
    /// when the line's expected return clears half its plant hurdle: a line is a safer asset than a mill. The expectation
    /// is what open lines of the same kind earn now on their capital; before any line of that kind is open, half of what
    /// the other kind earns. Holdings (at par, already in <see cref="Assets"/>) are capped at a quarter of the house's
    /// assets and a fifth of any one line. No draws.
    /// </summary>
    private static void InvestInLines(GameData data, WorldState s, Firm f, AiDifficulty diff, long hurdlePermille)
    {
        var d = data.Lines;
        if (d is null || !s.Lines.Enabled || f.Bankrupt) return;
        var ls = s.Lines;
        long spare = f.Cash - Reserve(data, s, f, diff);
        if (spare <= 0) return;
        long room = Assets(data, s, f) / LineAssetShareDivisor - Lines.LineSystem.Holdings(s, f.Index);
        foreach (var p in d.Projects)
        {
            if (spare <= 0 || room <= 0) return;
            if (ls.Stage[p.Index] is not (Lines.LineStage.Bill or Lines.LineStage.Building)) continue;
            long expected = ExpectedLineReturnPermille(data, s, p.Kind);
            if (expected <= 0 || expected * 2 < hurdlePermille) continue;
            long cap = p.CapitalFarthings / LineProjectShareDivisor - ls.Subscribed[p.Index][f.Index];
            long left = p.CapitalFarthings - ls.SubscribedTotal(p.Index);
            long amount = Math2.MinLong(Math2.MinLong(spare / 2, room), Math2.MinLong(cap, left));
            if (amount < MinLineSubscription) continue;
            f.Cash -= amount;
            f.InvestmentThisMonth += amount;
            ls.Subscribed[p.Index][f.Index] += amount;
            s.Log(f.Index, $"{f.Name} subscribes {Money.Format(amount)} to the {p.Name}.");
            spare -= amount;
            room -= amount;
        }
    }

    private const long LineAssetShareDivisor = 4, LineProjectShareDivisor = 5, MinLineSubscription = 100 * 960;

    /// <summary>Annual return (‰) that open lines of this kind earn on their capital now; else half the other kind's; else 0.</summary>
    internal static long ExpectedLineReturnPermille(GameData data, WorldState s, string kind)
    {
        long same = 0, other = 0, capSame = 0, capOther = 0;
        foreach (var p in data.Lines!.Projects)
        {
            if (s.Lines.Stage[p.Index] != Lines.LineStage.Open) continue;
            long rev = s.Lines.RevenueLastMonth[p.Index] * 12, cap = Lines.LineSystem.CapitalNow(data, s, p);
            if (p.Kind == kind) { same += rev; capSame += cap; }
            else { other += rev; capOther += cap; }
        }
        if (capSame > 0) return same * 1000 / capSame;
        return capOther > 0 ? other * 500 / capOther : 0;
    }

    // ───────────────────────── Borrowing (ADR-014) ─────────────────────────

    /// <summary>Months of wages held back, raised when the money market looks stretched by a house that reads it.</summary>
    private static long Reserve(GameData data, WorldState s, Firm f, AiDifficulty diff)
    {
        long wages = 3 * s.Buildings.Where(b => b.Firm == f.Index).Sum(b => WageSystem.Monthly(data, s, b.City, data.BuildingTypes[b.Type]) * b.Level);
        // ADR-035: with a strategy the reserve is three months of the works' whole running outlay (inputs, wages, running costs
        // from their own last closed month), not wages alone: a mill's cotton bill is most of its working capital.
        if (data.Scenario.AiStrategy is { WorkingCapitalReserve: true })
        {
            long outlay = 0;
            foreach (var b in s.Buildings)
            {
                if (b.Firm != f.Index) continue;
                var acc = b.RecentAccounts();
                outlay += acc.Length == 0 ? WageSystem.Monthly(data, s, b.City, data.BuildingTypes[b.Type]) * b.Level : acc[^1][1] + acc[^1][2] + acc[^1][3];
            }
            wages = Math2.MaxLong(wages, 3 * outlay);
        }
        Fixed caution = diff.PanicCaution * Stress(data, s);
        return wages + (Fixed.FromInt(2) * caution).MulRound(wages);
    }

    /// <summary>0..1, from what anyone can see in the Loans tab: 1 in a panic, else how far the banks' lending is past the
    /// danger line (utilisation above the threshold, scaled to the rest of the way to full).</summary>
    internal static Fixed Stress(GameData data, WorldState s)
    {
        if (data.Credit is null || !s.Credit.Enabled) return Fixed.Zero;
        if (s.Credit.InPanic) return Fixed.One;
        Fixed thr = CreditData.F(data.Credit.File.Panics.UtilisationThreshold), u = CreditSystem.Utilisation(s);
        if (u <= thr || thr >= Fixed.One) return Fixed.Zero;
        return Fixed.Min(Fixed.One, (u - thr) / (Fixed.One - thr));
    }

    /// <summary>Contracted debt: bills, mortgages and partners' capital, plus any overdrawn balance.</summary>
    internal static long Debt(WorldState s, Firm f)
    {
        long d = Math2.MaxLong(0, -f.Cash);
        if (!s.Credit.Enabled) return d;
        foreach (var l in s.Credit.Loans)
            if (l.Firm == f.Index && l.Kind is LoanKind.Bill or LoanKind.Mortgage or LoanKind.Partner) d += l.Principal;
        return d;
    }

    /// <summary>Plant, stock, land and cash in hand.</summary>
    internal static long Assets(GameData data, WorldState s, Firm f) =>
        Credit.Collateral(data, s, f) + (s.Credit.Enabled ? CreditSystem.LandValue(s, f.Index) : 0) + Math2.MaxLong(0, f.Cash);

    /// <summary>How much more the house will borrow: its leverage target on assets (cut by caution × stress) less its debt.</summary>
    internal static long Headroom(GameData data, WorldState s, Firm f, AiFirmSpec spec, AiDifficulty diff)
    {
        if (data.Credit is null || !s.Credit.Enabled) return 0;
        Fixed target = spec.Leverage * diff.LeverageScale * Dynasty.StatusQuery.AiLeverageFactor(data, s, f.Index) * (Fixed.One - diff.PanicCaution * Stress(data, s));
        if (target <= Fixed.Zero) return 0;
        // Debt as a share of assets after borrowing x: (D + x) / (A + x) ≤ t  ⇔  x ≤ (tA − D) / (1 − t).
        long a = Assets(data, s, f), d = Debt(s, f);
        long room = target.MulRound(a) - d;
        if (room <= 0 || target >= Fixed.One) return 0;
        return (room * 1000) / Math2.MaxLong(1, 1000 - target.MulRound(1000));
    }

    /// <summary>
    /// Raise at least <paramref name="need"/> in cash through the house's preferred contracts, each sized to what is left
    /// and to what the lender offers. A house that matches maturities funds plant with long money first. Returns cash raised.
    /// </summary>
    internal static long Raise(GameData data, WorldState s, Firm f, AiFirmSpec spec, AiDifficulty diff, long need, bool plant)
    {
        var cd = data.Credit;
        if (cd is null || !s.Credit.Enabled || need <= 0) return 0;
        var order = spec.Funding;
        if (plant && diff.MatchMaturity && Array.IndexOf(order, "bill") >= 0)
            order = order.Where(k => k != "bill").Append("bill").ToArray();
        // In a panic a cautious house signs nothing short.
        bool shortOk = diff.PanicCaution * Stress(data, s) < Fixed.FromDecimal(0.5m);
        long raised = 0;
        foreach (var kind in order)
        {
            long left = need - raised;
            if (left <= 0) break;
            switch (kind)
            {
                case "bill":
                    if (!shortOk) break;
                    int tenor = cd.File.Bill.TenorsMonths.Max();
                    foreach (var b in s.Credit.Banks)
                    {
                        if (b.Failed || b.Relationship[f.Index] < 0) continue;
                        left = need - raised;
                        if (left <= 0) break;
                        var (face, _) = CreditSystem.BillOffer(data, s, f, b);
                        // Face to net `left` after discount and fee (a little over, to be safe).
                        long want = left + left / 20 + CreditSystem.BillFee(cd, left);
                        long amt = Math2.MinLong(face, want);
                        if (amt < 10 * Math2.MaxLong(1, cd.File.Bill.FeeFarthings)) continue;
                        long before = f.Cash;
                        CreditSystem.DiscountBill(data, s, f, b, amt, tenor, renew: true);
                        raised += f.Cash - before;
                    }
                    break;
                case "mortgage":
                    foreach (var w in s.Buildings.Where(x => x.Firm == f.Index).OrderBy(x => x.Id).ToList())
                    {
                        left = need - raised;
                        if (left <= 0) break;
                        raised += Mortgage(data, s, f, w.Id, left);
                    }
                    break;
                case "land":
                    raised += Mortgage(data, s, f, -1, left);
                    break;
                case "kin":
                case "partner":
                {
                    bool kin = kind == "kin";
                    var (cap, _) = CreditSystem.PartnerOffer(data, s, f, kin);
                    long amt = Math2.MinLong(cap, left + cd.File.Partner.FeeFarthings);
                    if (amt < 10 * Math2.MaxLong(1, cd.File.Partner.FeeFarthings)) break;
                    long before = f.Cash;
                    CreditSystem.TakePartner(data, s, f, amt, kin);
                    raised += f.Cash - before;
                    break;
                }
            }
        }
        if (raised != 0) f.CreditLimit = Credit.Limit(data, s, f);
        return raised;
    }

    private static long Mortgage(GameData data, WorldState s, Firm f, long building, long left)
    {
        var cd = data.Credit!;
        var (max, _) = CreditSystem.MortgageOffer(data, s, f, building);
        long amt = Math2.MinLong(max, left + CreditSystem.MortgageFee(cd, left));
        if (amt < 10 * Math2.MaxLong(1, cd.File.Mortgage.FeeFarthings)) return 0;
        long before = f.Cash;
        CreditSystem.TakeMortgage(data, s, f, building, amt, cd.File.Mortgage.TermsYears.Max());
        return f.Cash - before;
    }

    /// <summary>
    /// Monthly: bills are rolled over only while the house needs the money (cash beyond its reserve doesn't cover them);
    /// at a review month, surplus cash first buys out sleeping partners, then pays off mortgages, then kin.
    /// </summary>
    internal static void ManageDebt(GameData data, WorldState s, Firm f, AiDifficulty diff)
    {
        if (data.Credit is null || !s.Credit.Enabled) return;
        long spare = f.Cash - Reserve(data, s, f, diff);
        foreach (var l in s.Credit.Loans)
        {
            if (l.Firm != f.Index || l.Kind != LoanKind.Bill) continue;
            bool covered = spare >= l.Principal;
            l.Renew = !covered;
            if (covered) spare -= l.Principal;
        }
        if (GameClock.MonthIndex(s.Tick) % 12 != (f.Index % 12)) return;
        foreach (var kind in new[] { (LoanKind.Partner, false), (LoanKind.Mortgage, false), (LoanKind.Partner, true) })
            foreach (var l in s.Credit.Loans.Where(x => x.Firm == f.Index && x.Kind == kind.Item1 && (kind.Item1 != LoanKind.Partner || x.Kin == kind.Item2) && !x.Notice)
                         .OrderBy(x => x.Id).ToList())
            {
                if (spare < 2 * l.Principal) continue;
                f.Cash -= l.Principal;
                spare -= l.Principal;
                s.Credit.Loans.Remove(l);
            }
    }

    /// <summary>Agency loss share at <paramref name="managed"/> sites beyond the span; mirrors <see cref="Management.LossShare"/>.</summary>
    private static Fixed AgencyLossAt(Economy eco, int managed) => Management.AgencyLoss(eco, managed);

    /// <summary>Output share lost across the firm by taking the managed count from m−1 to m, per site of output:
    /// m·L(m) − (m−1)·L(m−1). Under a rising L this exceeds L(m), because every managed site leaks more.</summary>
    private static Fixed MarginalAgencyLoss(Economy eco, int managed)
    {
        if (managed <= 0) return Fixed.Zero;
        return Fixed.FromInt(managed) * AgencyLossAt(eco, managed) - Fixed.FromInt(managed - 1) * AgencyLossAt(eco, managed - 1);
    }

    private readonly record struct Option(int City, int Type, int SellCity, long MonthlyProfit, long ReturnPermille = 0, long UpgradeId = 0,
        long Revenue = 0, int Method = 0, bool Retrofit = false, int[]? Sources = null, long Cost = 0, int HireTier = 0);

    /// <summary>
    /// Monthly profit of one level of a works of type t at city c using method m, including the price impact of buying a
    /// full month's inputs (each where it is cheapest delivered: at home, or in another British town plus carriage) and
    /// selling a full month's output in the best reachable home market (net of carriage).
    /// </summary>
    private static Option? Evaluate(GameData data, WorldState s, int c, int t, Method m)
    {
        var r = data.Recipes[m.Recipe];
        long cap = m.BatchesPerLevel;
        long cost = WageSystem.Monthly(data, s, c, m.WagesPerLevel) + cap * Technology.ConversionPerBatch(data, s, m);
        var sources = new int[r.Inputs.Length];
        for (int k = 0; k < r.Inputs.Length; k++)
        {
            var i = r.Inputs[k];
            long q = cap * i.Quantity;
            long best = long.MaxValue;
            int src = -1;
            for (int d = 0; d < s.CityCount; d++)
            {
                if (data.Cities[d].Abroad || !data.Cities[d].HasMarket[i.Good]) continue;
                if (q > s.Stock[s.Ix(d, i.Good)] / 2) continue; // can't source reliably there
                long delivered = Markets.BuyCost(data, s, d, i.Good, q);
                if (d != c)
                {
                    var path = Transport.Path(data, s, d, c, i.Good);
                    if (!path.Reachable || Transport.ClosedLink(data, s, path) >= 0) continue;
                    delivered += (data.Goods[i.Good].WeightTonnes * q).MulRound(path.CostFarthingsPerTonne);
                    delivered += delivered / 20; // carriage risk and capital in transit
                }
                if (delivered < best) { best = delivered; src = d; }
            }
            if (src < 0) return null;
            sources[k] = src;
            cost += best;
        }
        long bestRevenue = long.MinValue;
        int bestCity = -1;
        for (int d = 0; d < s.CityCount; d++)
        {
            // AI manufacturers sell at home; overseas ventures are the merchant's game (ADR-008).
            if (data.Cities[d].Abroad) continue;
            if (!Transport.Path(data, s, c, d, r.Outputs[0].Good).Reachable) continue;
            long revenue = 0;
            bool ok = true;
            foreach (var o in r.Outputs)
            {
                if (!data.Cities[d].HasMarket[o.Good]) { ok = false; break; }
                long q = cap * o.Quantity;
                revenue += Markets.SaleRevenue(data, s, d, o.Good, q);
                if (d != c) revenue -= (data.Goods[o.Good].WeightTonnes * q).MulRound(Transport.Path(data, s, c, d, o.Good).CostFarthingsPerTonne);
            }
            if (!ok) continue;
            if (d != c) revenue -= revenue / 20; // prefer local sales unless shipping clearly pays (risk, capital in transit)
            if (revenue > bestRevenue) { bestRevenue = revenue; bestCity = d; }
        }
        if (bestCity < 0) return null;
        return new Option(c, t, bestCity, bestRevenue - cost, Revenue: bestRevenue, Method: m.Index, Sources: sources);
    }
}
