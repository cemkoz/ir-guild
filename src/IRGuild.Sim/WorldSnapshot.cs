using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim;

/// <summary>Immutable read model for clients. A copy, so clients can hold it across ticks. Entities are referenced by string id.</summary>
public sealed record WorldSnapshot(
    long Tick, int Year, int Month, int Day,
    IReadOnlyList<CitySnapshot> Cities,
    long PriceClampHits, long UnmetDemandUnits, int ShipmentsInTransit,
    IReadOnlyList<FirmSnapshot> Firms,
    IReadOnlyList<BuildingSnapshot> Buildings,
    IReadOnlyList<RouteSnapshot> Routes,
    IReadOnlyList<ShipmentSnapshot> Shipments,
    IReadOnlyList<EventSnapshot> Events,
    IReadOnlyList<TrendSnapshot> Trends,
    IReadOnlyList<LinkSnapshot>? Links = null,
    Politics.PoliticsSnapshot? Politics = null,
    IReadOnlyList<Dynasty.FamilySnapshot>? Families = null,
    IReadOnlyList<TechnologySnapshot>? Technologies = null,
    CreditSnapshot? Credit = null,
    WagesSnapshot? Wages = null,
    IReadOnlyList<SectorBoomSnapshot>? Booms = null,
    IReadOnlyList<Lines.LineSnapshot>? Lines = null)
{
    public FirmSnapshot? Player => Firms.FirstOrDefault(f => f.IsPlayer);

    /// <summary>The goods catalogue with each good's national status (Active / Dormant / NotYet), in data order. Clients hide goods
    /// that are not Active unless the house deals in them (FirmSnapshot.GoodsInPlay). docs/specs/goods-visibility-ui.md.</summary>
    public IReadOnlyList<GoodSnapshot> Goods { get; init; } = Array.Empty<GoodSnapshot>();

    /// <summary>Know-how, build gates and hired managers of each non-AI house (ADR-036); null when tiers are off.</summary>
    public IReadOnlyList<Dynasty.ExperienceSnapshot>? Experience { get; init; }

    /// <summary>Newspapers (ADR-030); null without newspapers.json.</summary>
    public IRGuild.Sim.Press.PressSnapshot? Press { get; init; }

    /// <summary>ADR-034: the works' profits, line by line, to the firm's operating profit for the last closed month.</summary>
    private static WorksBridge Bridge(WorldState s, Firm f)
    {
        long profit = 0, net = 0, writeDown = 0, lost = 0, restart = 0, expert = 0, worksWages = 0, notInProfit = 0;
        foreach (var b in s.Buildings)
        {
            if (b.Firm != f.Index || b.MonthsClosed == 0) continue;
            profit += b.ProfitLastMonth;
            var a = b.RecentAccounts()[^1];
            net += a[(int)Building.Acct.Sales] - a[(int)Building.Acct.Inputs];
            writeDown += a[(int)Building.Acct.WriteDown];
            lost += a[(int)Building.Acct.LostValue];
            restart += a[(int)Building.Acct.Restart];
            expert += a[(int)Building.Acct.Expert];
            worksWages += a[(int)Building.Acct.Wages];
            notInProfit += a[(int)Building.Acct.Sales] - a[(int)Building.Acct.Inputs] - a[(int)Building.Acct.Wages] - a[(int)Building.Acct.Running] - b.ProfitLastMonth;
        }
        var lm = f.LastMonth;
        long unsold = net - (lm.Sales - lm.Purchases);
        long finance = lm.Interest + lm.Insurance;
        long other = profit - unsold - lm.Carriage - lm.Storage - finance - f.LastMonthProfit;
        return new WorksBridge(profit, unsold, lm.Carriage, lm.Storage, finance, other)
        {
            WriteDowns = writeDown, LostOutput = lost, Restarts = restart, ExpertSalaries = expert,
            WagesOutsideWorks = lm.Wages - worksWages, NotInWorksProfit = notInProfit,
        };
    }

    private static List<WorksMonth> WorksMonths(Building b)
    {
        var acc = b.RecentAccounts();
        var prof = b.RecentProfits();
        var list = new List<WorksMonth>(acc.Length);
        for (int i = 0; i < acc.Length; i++)
        {
            var a = acc[i];
            list.Add(new WorksMonth(a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7])
            {
                Restart = a[(int)Building.Acct.Restart], Expert = a[(int)Building.Acct.Expert], WriteDown = a[(int)Building.Acct.WriteDown],
                LostValue = a[(int)Building.Acct.LostValue], OutputMade = a[(int)Building.Acct.OutputMade], OutputLost = a[(int)Building.Acct.OutputLost],
                NotInProfit = a[0] - a[1] - a[2] - a[3] - prof[i],
            });
        }
        return list;
    }

    /// <summary>ADR-040: last month's goods flows per warehouse slot (non-AI firms; slots with any movement or holding).</summary>
    private static IReadOnlyList<GoodFlowSnapshot>? Flows(GameData data, WorldState s, Firm f)
    {
        if (f.FlowLastMonth.Length == 0) return null;
        int n = f.Inventory.Length;
        long L(Firm.Flow k, int ix) => f.FlowLastMonth[(int)k * n + ix];
        var list = new List<GoodFlowSnapshot>();
        for (int ix = 0; ix < n; ix++)
        {
            long closing = f.FlowThisMonth[ix]; // this month's opening = last month's closing
            bool any = closing != 0;
            for (int k = 0; k < Firm.FlowKinds && !any; k++) any = f.FlowLastMonth[k * n + ix] != 0;
            if (!any) continue;
            long opening = L(Firm.Flow.Opening, ix), made = L(Firm.Flow.Made, ix), bought = L(Firm.Flow.Bought, ix), arrived = L(Firm.Flow.Arrived, ix);
            long used = L(Firm.Flow.Used, ix), sold = L(Firm.Flow.Sold, ix), sent = L(Firm.Flow.Dispatched, ix);
            long unexplained = closing - (opening + made + bought + arrived - used - sold - sent);
            list.Add(new GoodFlowSnapshot(data.Cities[ix / s.GoodCount].Id, data.Goods[ix % s.GoodCount].Id, opening, made, L(Firm.Flow.Lost, ix),
                bought, arrived, used, L(Firm.Flow.UsedOwn, ix), sold, sent, L(Firm.Flow.AgentLoss, ix), closing, unexplained,
                L(Firm.Flow.Revenue, ix), L(Firm.Flow.Cost, ix)));
        }
        return list;
    }

    /// <summary>"NoCarrierSpace" → "no-carrier-space".</summary>
    internal static string Kebab(string name)
    {
        var sb = new System.Text.StringBuilder(name.Length + 4);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (char.IsUpper(c) && i > 0) sb.Append('-');
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }

    private static RouteTrySnapshot RouteTry(TradeRoute r)
    {
        string status = r.LastTryTick < 0 ? "untried"
            : r.LastBlocker == RouteBlock.Disabled ? "disabled"
            : r.LastRequested <= 0 ? "idle"
            : r.LastSent >= r.LastRequested ? "sent"
            : r.LastSent > 0 ? "partial" : "failed";
        long? Lim(long v) => v < 0 ? null : v;
        return new RouteTrySnapshot(r.LastTryTick, status, Kebab(r.LastBlocker.ToString()), r.LastRequested, r.LastSent, r.LastAgentLoss,
            r.LastSent - r.LastAgentLoss, r.LastBought, Lim(r.LastLimitStock), Lim(r.LastLimitSpace), Lim(r.LastLimitCash),
            r.LastDepartTick >= 0 ? r.LastDepartTick : null);
    }

    internal static WorldSnapshot From(GameData data, WorldState s)
    {
        var cities = new List<CitySnapshot>(s.CityCount);
        var madeIn = new bool[s.GoodCount][];
        for (int g = 0; g < s.GoodCount; g++) madeIn[g] = SnapshotGoods.MadeIn(data, s, g);
        var marketStatus = new GoodStatus[s.GoodCount][];
        for (int g = 0; g < s.GoodCount; g++)
        {
            marketStatus[g] = new GoodStatus[s.CityCount];
            for (int c = 0; c < s.CityCount; c++) marketStatus[g][c] = SnapshotGoods.Market(data, s, c, g, madeIn[g]);
        }
        for (int c = 0; c < s.CityCount; c++)
        {
            var markets = new List<MarketSnapshot>(s.GoodCount);
            for (int g = 0; g < s.GoodCount; g++)
                markets.Add(new MarketSnapshot(data.Goods[g].Id, s.Stock[s.Ix(c, g)], s.PriceFarthings[s.Ix(c, g)], data.Cities[c].HasMarket[g], s.Produced[s.Ix(c, g)],
                    s.OnOfferTotal(s.Ix(c, g)), data.Economy.AbsorptionShare.MulRound(s.OfftakeAvg[s.Ix(c, g)])) // shown smoothed: the 4-week average, not this week's lumps
                { Status = marketStatus[g][c] });
            var cd = data.Cities[c];
            int nPlots = FirmActions.PlotCount(data, s, c);
            var plots = new List<PlotSnapshot>(nPlots);
            for (int p = 0; p < nPlots; p++)
            {
                if (!TownSystem.PlotOpen(data, s, c, p)) continue; // growth plot not yet open (ADR-026): listed in Growth.UpcomingPlots
                long? occupant = null;
                foreach (var b in s.Buildings) if (b.City == c && b.Plot == p) { occupant = b.Id; break; }
                int reserved = FirmActions.PlotReservedFor(data, s, c, p);
                plots.Add(new PlotSnapshot(FirmActions.PlotId(data, s, c, p), FirmActions.PlotKind(data, s, c, p), occupant, reserved >= 0 ? s.Firms[reserved].Id : null));
            }
            cities.Add(new CitySnapshot(cd.Id, cd.Name, s.Population[c], markets, plots, cd.Abroad, cd.Region) { Growth = TownGrowthSnapshot.Of(data, s, c) });
        }

        string FirmId(int i) => s.Firms[i].Id;
        var firms = s.Firms.Select(f =>
        {
            var inv = new List<InventorySnapshot>();
            long stockValue = 0;
            for (int c = 0; c < s.CityCount; c++)
                for (int g = 0; g < s.GoodCount; g++)
                {
                    long q = f.Inventory[s.Ix(c, g)];
                    if (q == 0) continue;
                    inv.Add(new InventorySnapshot(data.Cities[c].Id, data.Goods[g].Id, q));
                    // Liquidation value: what selling the whole holding here would raise now (half the
                    // reference price where there is no market), so cornering a market can't inflate it.
                    stockValue += data.Cities[c].HasMarket[g] ? Markets.SaleRevenue(data, s, c, g, q) : q * data.Goods[g].BasePriceFarthings / 2;
                }
            // ADR-027: goods on offer, valued at today's bid (the price already reads them).
            var offers = new List<OfferSnapshot>();
            for (int ix = 0; ix < f.OnOffer.Length; ix++)
            {
                if (f.OnOffer[ix] <= 0) continue;
                int oc = ix / s.GoodCount, og = ix % s.GoodCount;
                offers.Add(new OfferSnapshot(data.Cities[oc].Id, data.Goods[og].Id, f.OnOffer[ix], f.OfferFloor[ix]));
                stockValue += f.OnOffer[ix] * Markets.UnitBid(data, s, oc, og);
            }
            var warehouses = new List<WarehouseSnapshot>();
            for (int c = 0; c < s.CityCount; c++)
            {
                long held = Trade.Logistics.TonnesHeld(data, s, f, c);
                if (held > 0 || (f.Agencies.Length > c && f.Agencies[c]) || s.Buildings.Any(b => b.Firm == f.Index && b.City == c))
                    warehouses.Add(new WarehouseSnapshot(data.Cities[c].Id, f.WarehouseTonnes.Length > c ? f.WarehouseTonnes[c] : 0, held));
            }
            var orders = s.Orders.Where(o => o.Firm == f.Index).Select(o => new OrderSnapshot(o.Id, data.Cities[o.City].Id, data.Goods[o.Good].Id,
                o.Kind switch { OrderKind.Keep => "keep", OrderKind.Offer => "offer", OrderKind.Sell => "sell", _ => "buy" }, o.Amount, o.Weeks, o.PriceLimit, o.Priority,
                o.Enabled, o.LastWeek, o.Kind switch
                {
                    OrderKind.Keep => Trade.Logistics.KeepAmount(data, s, o),
                    OrderKind.Sell => Trade.Logistics.SellHoldBack(data, s, o),
                    _ => o.Amount,
                }) { Blocker = Kebab(o.LastBlocker.ToString()), Requested = o.LastRequested, OnOfferNow = f.OnOffer[s.Ix(o.City, o.Good)],
                     FloorMet = f.OfferFloor[s.Ix(o.City, o.Good)] <= 0 || !data.Cities[o.City].HasMarket[o.Good]
                                || Markets.UnitBid(data, s, o.City, o.Good) >= f.OfferFloor[s.Ix(o.City, o.Good)] }).ToList();
            long plant = 0;
            foreach (var b in s.Buildings.Where(b => b.Firm == f.Index))
                for (int l = 1; l <= b.Level; l++) plant += Tech.Technology.Of(data, b).BuildCostPerLevel * l / 2;
            // ADR-034 addendum: land (ADR-013) and canal/railway shares (ADR-022) are the house's; bills, mortgages and partners'
            // capital are owed (an overdraft is already negative cash), as in CreditSystem.NetWorth.
            long shares = IRGuild.Sim.Lines.LineSystem.Holdings(s, f.Index);
            long land = CreditSystem.LandValue(s, f.Index);
            long debts = 0;
            foreach (var l in s.Credit.Loans)
                if (l.Firm == f.Index && l.Kind is LoanKind.Bill or LoanKind.Mortgage or LoanKind.Partner) debts += l.Principal;
            return new FirmSnapshot(f.Id, f.Name, f.IsPlayer, f.IsAi, data.Cities[f.HomeCity].Id, f.Cash, f.Bankrupt, f.MonthsInDebt,
                f.LastMonthProfit, f.Cash + stockValue + plant + shares + land - debts,
                f.LastMonth.Sales, f.LastMonth.Purchases, f.LastMonth.Wages, f.LastMonth.ProductionCosts, f.LastMonth.Carriage,
                f.LastMonth.Investment, inv, f.LastMonth.MarketFees, Management.Establishments(s, f.Index), data.Economy.FamilySpanOfControl,
                (int)(Management.LossShare(data, s, f.Index) * 1000).Round(), f.CreditLimit, f.LastMonth.Interest, f.LastMonth.Insurance, f.LastMonth.Family,
                Enumerable.Range(0, f.Agencies.Length).Where(c => f.Agencies[c]).Select(c => data.Cities[c].Id).ToList(),
                offers, warehouses, orders) { GoodsInPlay = SnapshotGoods.InPlay(data, s, f), Storage = f.LastMonth.Storage, Rent = f.LastMonth.Rent,
                  LandDrawingsPerYear = data.Dynasty is not null && s.Dynasty.Enabled && s.Dynasty.OfFirm(f.Index) is { } lf ? Dynasty.DynastySystem.LandDrawingsPerYear(data, s, lf) : 0,
                  WorksBridge = Bridge(s, f), Flows = Flows(data, s, f),
                  NetWorthParts = new NetWorthParts(stockValue, plant, shares, land, debts) };
        }).ToList();
        var goods = Enumerable.Range(0, s.GoodCount).Select(g => SnapshotGoods.Good(data, s, g, marketStatus[g])).ToList();

        var sellMasks = new bool[s.Firms.Count][];
        var buildings = s.Buildings.Select(b =>
        {
            var bt = data.BuildingTypes[b.Type];
            return new BuildingSnapshot(b.Id, FirmId(b.Firm), data.Cities[b.City].Id, bt.Id, b.Level, b.AutoBuyInputs,
                Trade.Logistics.SellsLocally(data, s, b, sellMasks[b.Firm] ??= Trade.Logistics.SellMask(s, b.Firm)),
                b.BatchesLastMonth, Tech.Technology.Of(data, b).BatchesPerLevel * b.Level, b.ProfitLastMonth, b.ProfitTrend, b.Status.ToString(),
                FirmActions.UpgradeCost(data, b), b.BuiltTick, FirmActions.PlotId(data, s, b.City, b.Plot), Management.IsManaged(data, s, b),
                Tech.Technology.Of(data, b).Id, b.ProfitToDate, b.RecentProfits(),
                WorksMonths(b))
            { PayPremiumPercent = b.PayPremiumPercent, StaffPercent = b.StaffPercent };
        }).ToList();

        var routes = s.Routes.Select(r =>
        {
            var p = Transport.Path(data, s, r.From, r.To, r.Good);
            long carriagePerUnit = data.Goods[r.Good].WeightTonnes.MulRound(Transport.PathCostNow(data, s, p, data.Goods[r.Good].Bulk));
            return new RouteSnapshot(r.Id, FirmId(r.Firm), data.Cities[r.From].Id, data.Cities[r.To].Id, data.Goods[r.Good].Id,
                r.QuantityPerMonth, r.BuyAtOrigin, r.SellAtDestination, r.ShippedLastMonth, carriagePerUnit, p.LagDays,
                p.Cities.Select(c => data.Cities[c].Id).ToArray(), Management.IsManaged(data, s, r), r.Insured,
                Transport.PathLossRate(data, s, p).MulRound(1000), Transport.ClosedLink(data, s, p) is int cl && cl >= 0 ? Transport.Era(data, s, cl).Notes ?? "closed to private trade" : null,
                r.Threshold, r.OfferFloor, r.MaxBuyPrice, r.Priority, r.Enabled, r.SentLastWeek, r.ShippedThisMonth)
            {
                LastTry = RouteTry(r),
                AgentLossPermille = Management.IsManaged(data, s, r) ? Management.LossShare(data, s, r.Firm).MulRound(1000) : 0,
                InTransit = s.InTransit.Where(sh => sh.RouteId == r.Id).OrderBy(sh => sh.DepartTick)
                    .Select(sh => new CargoSnapshot(sh.Quantity, sh.DepartTick, sh.ArrivalTick)).ToList(),
                LastArrival = r.LastArrivalTick >= 0 ? new CargoArrivalSnapshot(r.LastArrivalTick, r.LastArrived, r.LastArrivalLost) : null,
            };
        }).ToList();

        var shipments = s.InTransit.Select(sh => new ShipmentSnapshot(data.Cities[sh.FromCity].Id, data.Cities[sh.ToCity].Id,
            data.Goods[sh.Good].Id, sh.Quantity, sh.Firm < 0 ? null : FirmId(sh.Firm), sh.DepartTick, sh.ArrivalTick)).ToList();

        var events = s.Events.Select(e => new EventSnapshot(e.Tick, e.Firm < 0 ? null : FirmId(e.Firm), e.Message)).ToList();

        int year = s.Year(data);
        long Permille(Fixed x) => x.MulRound(1000);
        var trends = data.Trends.Select(t => new TrendSnapshot(t.Id, t.Name, data.Goods[t.Good].Id, t.IsSupply ? "supply" : "demand",
            t.StartYear, t.EndYear, Permille(t.MeanAnnualGrowth), Permille(t.AnnualSd), t.AnnouncedYear, year >= t.AnnouncedYear,
            year >= t.StartYear && year <= t.EndYear, Permille(s.TrendLevel[t.Index]),
            Permille(s.TrendRate[t.Index]), t.Notes)).ToList();
        var links = data.Links.Select(l =>
        {
            var e = Transport.Era(data, s, l.Index);
            var next = l.Eras.FirstOrDefault(x => x.FromYear > year);
            return new LinkSnapshot(data.Cities[l.CityA].Id, data.Cities[l.CityB].Id, e.Mode, e.Miles, e.LagDays, e.CapacityTonnesPerMonth,
                s.LinkTonnesThisWeek[l.Index], Transport.WeeklyCapacity(data, s, l.Index), e.BulkFarthingsPerTonne, e.MerchandiseFarthingsPerTonne,
                Permille(Transport.CongestionFactor(data, s, l.Index)), e.Notes, next?.FromYear, next?.Mode, e.PrivateTrade, Permille(e.LossRate),
                Transport.NewsLagWeeks(data, s, l.Index) * GameClock.DaysPerWeek, l.TelegraphYear == 0 ? null : l.TelegraphYear);
        }).ToList();
        return new WorldSnapshot(s.Tick, s.Year(data), s.Month, s.DayOfMonth + 1, cities, s.PriceClampHits, s.UnmetDemandUnits, s.InTransit.Count,
            firms, buildings, routes, shipments, events, trends, links, IRGuild.Sim.Politics.PoliticsSnapshot.From(data, s), Dynasty.DynastySnapshots.From(data, s),
            TechnologySnapshot.All(data, s), CreditSnapshot.From(data, s), WagesSnapshot.From(data, s), SectorBoomSnapshot.All(data, s),
            IRGuild.Sim.Lines.LineSnapshot.All(data, s)) { Press = IRGuild.Sim.Press.PressSnapshot.From(data, s), Goods = goods, Experience = Dynasty.ExperienceSnapshot.All(data, s) };
    }
}

/// <summary>
/// A secular trend (ADR-004). Rates are per mille per year; Level is the good's cumulative supply or demand
/// multiplier (all its trends of that kind) ×1000. Clients should only show trends with Announced = true.
/// </summary>
public sealed record TrendSnapshot(string Id, string Name, string Good, string Kind, int StartYear, int EndYear,
    long MeanPermille, long SdPermille, int AnnouncedYear, bool Announced, bool Active, long LevelPermille, long ThisYearPermille, string Notes);

public sealed record CitySnapshot(string Id, string Name, long Population, IReadOnlyList<MarketSnapshot> Markets,
    IReadOnlyList<PlotSnapshot> Plots, bool Abroad = false, string? Region = null)
{
    /// <summary>Why the town is growing (ADR-026); null for towns on a fixed growth rate (abroad).</summary>
    public TownGrowthSnapshot? Growth { get; init; }
}

/// <summary>
/// A town's growth terms (ADR-026), as of the first of this month. Target = Pull × (BasePeople + WorksPeople), and the population
/// moves part of the way there each month. Pull = Wage × Provisions × Amenity (per mille each, 1000 = neutral).
/// Edition = the era edition of the town plan reached (0 = the 1770 plan; else 1815, 1835, 1848, 1871 or 1895); it never goes back.
/// Fund = improvement fund not yet spent; Amenity = civic works stock; AmenityFull = the stock at which the amenity term is full.
/// Census = the historical path this month; the target is held between MinTarget and MaxTarget (a band around it).
/// </summary>
public sealed record TownGrowthSnapshot(long Target, long BasePeople, long WorksPeople, long PullPermille, long WagePermille,
    long ProvisionsPermille, long AmenityPermille, long Fund, long Amenity, long AmenityFull, int Edition, long NextEditionAt,
    long Peak, IReadOnlyList<GrowthPlotSnapshot> UpcomingPlots, IReadOnlyList<TownGiftSnapshot> Gifts, long Census = 0, long MinTarget = 0, long MaxTarget = 0)
{
    /// <summary>Civic institutions and service coverage (ADR-029); null without institutions.json.</summary>
    public CivicSnapshot? Civic { get; init; }

    internal static TownGrowthSnapshot? Of(GameData data, WorldState s, int c)
    {
        var t = data.Towns;
        var def = t?.OfCity[c];
        if (t is null || def is null || !s.Towns.Enabled) return null;
        var ts = s.Towns;
        int ed = TownSystem.Edition(data, s, c);
        long next = 0;
        foreach (var st in def.Stages) if (st.Edition > ed && (next == 0 || st.Population < next)) next = st.Population;
        var plots = new List<GrowthPlotSnapshot>();
        var opens = t.PlotOpensAt[c];
        for (int p = 0; p < opens.Length; p++)
            if (opens[p] > ts.Peak[c]) plots.Add(new GrowthPlotSnapshot(data.Cities[c].PlotIds[p], data.Cities[c].PlotKinds[p], opens[p]));
        plots.Sort((a, b) => a.Population.CompareTo(b.Population));
        var gifts = new List<TownGiftSnapshot>();
        for (int f = 0; f < s.Firms.Count; f++)
            if (TownSystem.GivenBy(s, c, f) is long g && g > 0) gifts.Add(new TownGiftSnapshot(s.Firms[f].Id, g));
        Fixed pull = ts.WagePull[c] * ts.ProvisionsPull[c] * ts.AmenityPull[c];
        var (lo, hi) = t.Band(c, s.Year(data), s.Month);
        return new TownGrowthSnapshot(ts.Target[c], ts.BasePeople[c], ts.WorksPeople[c], pull.MulRound(1000), ts.WagePull[c].MulRound(1000),
            ts.ProvisionsPull[c].MulRound(1000), ts.AmenityPull[c].MulRound(1000), ts.Fund[c], ts.Amenity[c],
            t.AmenityFarthingsPerHead * s.Population[c], ed, next, ts.Peak[c], plots, gifts, ts.Census[c],
            lo, hi) { Civic = CivicSnapshot.Of(data, s, c) };
    }
}

/// <summary>
/// A town's civic institutions (ADR-029). Each service's coverage = min(1, Σ capacity × quality / population) (streets also counts the
/// improvement fund's civic stock). Health scales the works term (HealthFactorPermille, 600 with none … 1150 with full coverage);
/// streets, culture and learning add pull. Sites = civic sites for houses' institutions; SitesUsed = taken.
/// Found lists every type with its base cost (before ornament) and, if it cannot be founded now, why (Locked).
/// </summary>
public sealed record CivicSnapshot(long HealthFactorPermille, IReadOnlyList<ServiceSnapshot> Services, IReadOnlyList<InstitutionSnapshot> Institutions,
    int Sites, int SitesUsed, IReadOnlyList<InstitutionOptionSnapshot> Found)
{
    /// <summary>
    /// Learning effects in this town (ADR-028 phase 2), per mille, 1000 = none: works' wage bill (mechanics' institute), cost of
    /// re-equipping works (university college), and know-how learning of families whose home town this is (university college).
    /// EarlyMethodsYears = years early a house adopts new methods while it patronises a funded Literary and Philosophical Society.
    /// </summary>
    public long WageFactorPermille { get; init; } = 1000;
    public long RetrofitFactorPermille { get; init; } = 1000;
    public long LearnFactorPermille { get; init; } = 1000;
    public int EarlyMethodsYears { get; init; }

    internal static CivicSnapshot? Of(GameData data, WorldState s, int c)
    {
        var civic = data.Civic;
        if (civic is null) return null;
        var ts = s.Towns;
        long p = s.Population[c];
        var list = new List<InstitutionSnapshot>();
        var served = new long[Service.Count];
        foreach (var i in ts.Institutions)
        {
            if (i.City != c) continue;
            var def = civic.File.Types[i.Type];
            long n = InstitutionSystem.Served(data, i);
            served[civic.TypeService[i.Type]] += n;
            list.Add(new InstitutionSnapshot(i.Id, def.Id, def.Name, civic.File.Services[civic.TypeService[i.Type]].Id, i.Name,
                i.Patron >= 0 ? s.Firms[i.Patron].Id : null, i.Founded, i.Quality.MulRound(1000), def.Capacity, n, i.Endowment,
                i.Patron >= 0 ? civic.TypeUpkeep[i.Type] : 0, i.PatronPays, i.Funded, civic.File.Styles[i.Style].Id,
                civic.File.Materials[i.Material].Id, civic.File.Ornaments[i.Ornament].Id, i.Restyled + civic.File.RestyleEveryYears,
                i.Capital));
        }
        Fixed fill = ts.Coverage[c * Service.Count + Service.Streets] - Fixed.Min(Fixed.One, Fixed.Ratio(served[Service.Streets], Math2.MaxLong(1, p)));
        Fixed[] alpha = { Fixed.Zero, civic.StreetsPull, civic.CulturePull, civic.LearningPull };
        var services = new List<ServiceSnapshot>();
        for (int k = 0; k < Service.Count; k++)
        {
            Fixed cov = ts.Coverage[c * Service.Count + k];
            long min, now, max;
            if (k == Service.Health) { min = civic.H0.MulRound(1000); now = ts.HealthFactor[c].MulRound(1000); max = civic.H1.MulRound(1000); }
            else { min = 1000; now = (Fixed.One + alpha[k] * cov).MulRound(1000); max = (Fixed.One + alpha[k]).MulRound(1000); }
            services.Add(new ServiceSnapshot(civic.File.Services[k].Id, civic.File.Services[k].Name, cov.MulRound(1000), served[k],
                k == Service.Streets ? Fixed.Max(Fixed.Zero, fill).MulRound(p) : 0, now, min, max));
        }
        var found = new List<InstitutionOptionSnapshot>();
        for (int k = 0; k < civic.File.Types.Count; k++)
        {
            var def = civic.File.Types[k];
            found.Add(new InstitutionOptionSnapshot(def.Id, def.Name, civic.File.Services[civic.TypeService[k]].Id, civic.TypeCapital[k],
                civic.TypeUpkeep[k], def.Capacity, InstitutionSystem.Locked(data, s, c, k)));
        }
        return new CivicSnapshot(ts.HealthFactor[c].MulRound(1000), services, list, InstitutionSystem.Sites(data, s, c),
            InstitutionSystem.SitesUsed(s, c), found)
        {
            WageFactorPermille = InstitutionSystem.WageFactor(data, s, c).MulRound(1000),
            RetrofitFactorPermille = InstitutionSystem.RetrofitFactor(data, s, c).MulRound(1000),
            LearnFactorPermille = InstitutionSystem.TownLearnFactor(data, s, c).MulRound(1000),
            EarlyMethodsYears = civic.File.LitAndPhilEarlyYears,
        };
    }
}

/// <summary>
/// One service in a town. CoveragePermille = people served / population (capped at 1000). Served = Σ capacity × quality of its
/// institutions; FundServed = people the improvement fund's civic stock counts for (streets only). EffectPermille = what the service
/// does now: for health the factor on people works bring (EffectMinPermille with no coverage … EffectMaxPermille with full); for the
/// others the pull factor (1000 = none).
/// </summary>
public sealed record ServiceSnapshot(string Id, string Name, long CoveragePermille, long Served, long FundServed, long EffectPermille,
    long EffectMinPermille, long EffectMaxPermille);

/// <summary>
/// An institution. Patron = founding house id, or null if founded by public subscription (historical). Served = Capacity × quality.
/// UpkeepPerYear is paid from Endowment first, then by the patron if PatronPays; Funded = last month's upkeep was met (else quality
/// falls). Style/Material/Ornament are look ids from institutions.json (the client draws the elevation). RestyleFrom = first year it
/// can be refaced again.
/// </summary>
public sealed record InstitutionSnapshot(long Id, string Type, string TypeName, string Service, string Name, string? Patron, int Founded,
    long QualityPermille, long Capacity, long Served, long Endowment, long UpkeepPerYear, bool PatronPays, bool Funded, string Style,
    string Material, string Ornament, int RestyleFrom, long Capital);

/// <summary>A type a house could found here: base capital (plain ornament; each ornament step adds 15%), upkeep a year, capacity; Locked = why not now, or null.</summary>
public sealed record InstitutionOptionSnapshot(string Type, string Name, string Service, long Capital, long UpkeepPerYear, long Capacity, string? Locked);

/// <summary>A growth plot that opens when the town first reaches Population.</summary>
public sealed record GrowthPlotSnapshot(string Id, string Kind, long Population);
/// <summary>What a house has given to the town's improvement fund in all.</summary>
public sealed record TownGiftSnapshot(string Firm, long Farthings);

/// <summary>A building plot in a city. Building is the id of the works standing on it, if any.</summary>
/// <param name="ReservedFor">Firm id a private-Act plot is reserved for (ADR-011); null for open plots.</param>
public sealed record PlotSnapshot(string Id, string Kind, long? Building, string? ReservedFor = null);
/// <param name="Produced">Cumulative units made in this town since 1770, by background producers and works (ADR-018).</param>
/// <param name="OnOfferTotal">Units all firms have on offer here (ADR-027); the price reads Stock + κ × this.</param>
/// <param name="AbsorptionPerWeek">Units of goods on offer the market takes at the next weekly fill: θ × this week's offtake so far (every background draw happens at the week start, so this is the whole week but for later purchases).</param>
public sealed record MarketSnapshot(string Good, long Stock, long PriceFarthings, bool HasMarket = true, long Produced = 0,
    long OnOfferTotal = 0, long AbsorptionPerWeek = 0)
{
    /// <summary>Closed (no market here), NotYet (before the good's year), Dormant (nothing to buy, nobody makes it here) or Active.</summary>
    public GoodStatus Status { get; init; } = GoodStatus.Active;
}
public sealed record InventorySnapshot(string City, string Good, long Quantity);
public sealed record FirmSnapshot(string Id, string Name, bool IsPlayer, bool IsAi, string HomeCity, long Cash, bool Bankrupt, int MonthsInDebt,
    long LastMonthProfit, long NetWorth, long Sales, long Purchases, long Wages, long ProductionCosts, long Carriage, long Investment,
    IReadOnlyList<InventorySnapshot> Inventory, long MarketFees = 0, int Establishments = 0, int SpanOfControl = 0, int AgencyLossPermille = 0,
    long CreditLimit = 0, long Interest = 0, long Insurance = 0, long Family = 0, IReadOnlyList<string>? Agencies = null,
    IReadOnlyList<OfferSnapshot>? OnOffer = null, IReadOnlyList<WarehouseSnapshot>? Warehouses = null, IReadOnlyList<OrderSnapshot>? Orders = null)
{
    /// <summary>Goods the house deals in (held, on offer, made or used by its works, carried on its routes, in its orders), ordinal order.
    /// Clients always show these, whatever their status.</summary>
    public IReadOnlyList<string> GoodsInPlay { get; init; } = Array.Empty<string>();
    /// <summary>Warehousing last month (ADR-034): upkeep of warehouses away from works and storage over capacity. Was inside Carriage.</summary>
    public long Storage { get; init; }
    /// <summary>Land rent received last month (monthly, ADR-034 addendum). Below operating profit; no longer inside <see cref="Family"/>.</summary>
    public long Rent { get; init; }
    /// <summary>Yearly household drawings that the family's land brings on (wealth-rate share at today's standing), to set against
    /// the land's rent (<c>FamilySnapshot</c> LastLandRent) on screen.</summary>
    public long LandDrawingsPerYear { get; init; }
    /// <summary>Last month's bridge from the sum of the works' profits to the firm's operating profit (ADR-034).</summary>
    public WorksBridge? WorksBridge { get; init; }
    /// <summary>Last month's goods flows per warehouse slot (ADR-040): made, lost, bought, arrived, used, sold, dispatched, held. Non-AI firms; null for AI houses.</summary>
    public IReadOnlyList<GoodFlowSnapshot>? Flows { get; init; }
    /// <summary>What <see cref="NetWorth"/> is made of: NetWorth = Cash + Stock + Plant + Shares + Land − Debts.</summary>
    public NetWorthParts? NetWorthParts { get; init; }
}

/// <summary>
/// Net worth by part (ADR-034 addendum). Stock: warehouse goods at what selling them here would raise, goods on offer at the bid.
/// Plant: works at half their build cost per level. Shares: canal and railway subscriptions at par. Land: the family's land at
/// cost. Debts: bills, mortgages and partners' capital (an overdraft is negative cash). The country house is not counted.
/// </summary>
public sealed record NetWorthParts(long Stock, long Plant, long Shares, long Land, long Debts);

/// <summary>
/// From the works' profits to the firm's operating profit, last month (ADR-034). Exact:
/// <c>LastMonthProfit = WorksProfit − UnsoldAndTrading − Carriage − Storage − Finance − Other</c>.
/// </summary>
/// <param name="WorksProfit">Sum of the firm's works' <c>ProfitLastMonth</c>: output valued at the town's quoted (middle) price as it is made,
/// less the unsold share written off at month end when <c>economy.worksProfitOnSales</c> is on (honest books, PR 209).</param>
/// <param name="UnsoldAndTrading">The works' output less inputs at quoted prices, less what the firm actually took at market (sales less
/// purchases). Positive: output still in the warehouse or on offer, or sold under the quoted price; negative: stock from earlier months sold,
/// or trading gains.</param>
/// <param name="Carriage">Freight on routes and agency upkeep.</param>
/// <param name="Storage">Warehousing (as <see cref="FirmSnapshot.Storage"/>).</param>
/// <param name="Finance">Interest and the stock carry charge, plus insurance (premiums less claims).</param>
/// <param name="Other">Costs no works carries: route agents' salaries, levies, riot damage.</param>
public sealed record WorksBridge(long WorksProfit, long UnsoldAndTrading, long Carriage, long Storage, long Finance, long Other)
{
    // Memos (ADR-040), farthings, last month. Each is already inside a line above; none is added again.
    /// <summary>Unsold output written off the works' sales at month end (honest books): already in WorksProfit.</summary>
    public long WriteDowns { get; init; }
    /// <summary>Value of output agents or thin know-how lost: already in WorksProfit.</summary>
    public long LostOutput { get; init; }
    /// <summary>Works restart costs (in the works' Wages). The AI's are not in WorksProfit; see NotInWorksProfit.</summary>
    public long Restarts { get; init; }
    /// <summary>Hired expert managers' salaries charged to works (in WorksProfit).</summary>
    public long ExpertSalaries { get; init; }
    /// <summary>Firm wages no works carries: route agents beyond the family's span, unplaced experts. Inside Other.</summary>
    public long WagesOutsideWorks { get; init; }
    /// <summary>Costs in the works' accounts their ProfitLastMonth leaves out (AI restarts). Inside Other with the opposite sign.</summary>
    public long NotInWorksProfit { get; init; }
}
/// <summary>Goods a firm has on offer at a town's market (ADR-027), and the lowest price a unit it takes (0 = any).</summary>
public sealed record OfferSnapshot(string City, string Good, long Quantity, long FloorFarthings);
/// <summary>A firm's warehouse in a town (ADR-027): capacity and tonnes held (free stock + goods on offer). Over capacity pays storage.</summary>
public sealed record WarehouseSnapshot(string City, long CapacityTonnes, long TonnesHeld);
/// <summary>
/// A standing order (ADR-027). Kind: keep / offer / buy / sell. Amount: units (keep: fixed amount; offer, sell: keep back this many;
/// buy: top up to). Weeks &gt; 0 on keep and sell = weeks of the local works' use. Holding = what a keep or sell order holds back now.
/// Priority is shared with routes; sell orders ("sell surplus here", ADR-039) always run after every other order and route.
/// </summary>
public sealed record OrderSnapshot(long Id, string City, string Good, string Kind, long Amount, int Weeks, long PriceLimit, long Priority,
    bool Enabled, long LastWeek, long Holding)
{
    /// <summary>Why it did nothing last week (ADR-040): none, not-tried, disabled, nothing-free, no-market, not-yet-traded, no-agency,
    /// price-limit, market-empty, no-cash, already-stocked, all-held-back, firm-bankrupt.</summary>
    public string Blocker { get; init; } = "none";
    /// <summary>Units it wanted last week (keep: to hold; offer/sell: to put on offer; buy: to top up), before market and cash limits.</summary>
    public long Requested { get; init; }
    /// <summary>Offer and sell orders: units of this good the firm has on offer here now, and whether today's bid meets the order's
    /// floor (false = waiting below the floor, fills stopped).</summary>
    public long OnOfferNow { get; init; }
    public bool FloorMet { get; init; } = true;
}
/// <summary>AutoSellOutputs (ADR-039): derived, an enabled Sell order offers one of the works' outputs in its town.</summary>
public sealed record BuildingSnapshot(long Id, string Firm, string City, string Type, int Level, bool AutoBuyInputs, bool AutoSellOutputs,
    long BatchesLastMonth, long CapacityPerMonth, long ProfitLastMonth, long ProfitTrend, string Status, long UpgradeCost, long BuiltTick,
    string Plot, bool Managed = false, string Method = "", long ProfitToDate = 0, IReadOnlyList<long>? RecentProfits = null,
    IReadOnlyList<WorksMonth>? RecentAccounts = null)
{
    /// <summary>Pay over the town rate, percent (ADR-026 set_pay).</summary>
    public int PayPremiumPercent { get; init; }
    /// <summary>Staffing, percent of a full complement (ADR-029 set_staffing; 100 for AI houses).</summary>
    public int StaffPercent { get; init; } = 100;
}
/// <summary>
/// One closed month of a works' accounts (farthings at local prices): Sales − Inputs − Wages − Running = profit. Input units used and
/// bought in the market by its own auto-buy (the rest came from the firm's warehouse: own supply); on those purchases, the broker's
/// commission and the spread paid over the middle price.
/// </summary>
public sealed record WorksMonth(long Sales, long Inputs, long Wages, long Running, long InputUnitsUsed, long InputUnitsBought, long Commission, long Spread)
{
    public long Profit => Sales - Inputs - Wages - Running;
    /// <summary>Memo, inside <see cref="Wages"/>: restarting the idle works (ADR-025). An AI house's restart stays out of its
    /// <c>ProfitLastMonth</c> (Cem, 2026-12-14), so <see cref="NotInProfit"/> shows it.</summary>
    public long Restart { get; init; }
    /// <summary>Memo, inside <see cref="Wages"/>: the hired expert manager's salary (ADR-036). In the works' profit.</summary>
    public long Expert { get; init; }
    /// <summary>Memo, already off <see cref="Sales"/>: unsold output written off at month end (honest books).</summary>
    public long WriteDown { get; init; }
    /// <summary>Memo, already off <see cref="Sales"/>: value of output an agent or thin know-how lost (ADR-005, ADR-013).</summary>
    public long LostValue { get; init; }
    /// <summary>Output units the works made, before losses; and units lost. Delivered = OutputMade − OutputLost.</summary>
    public long OutputMade { get; init; }
    public long OutputLost { get; init; }
    /// <summary>Profit − ProfitLastMonth for the month: costs in this account the works' profit figure leaves out (AI restarts). 0 for the player.</summary>
    public long NotInProfit { get; init; }
}

/// <summary>
/// One warehouse slot's goods last month (ADR-040), units unless named. Closing = Opening + Made + Bought + Arrived − Used − Sold − Dispatched
/// + Unexplained (Unexplained is 0 in normal play; non-zero only in a firm's first month). Lost, UsedOwn and AgentLoss are memos: Lost never
/// reached the warehouse; UsedOwn is the part of Used not bought that week; AgentLoss is the part of Dispatched an agent lost on the way.
/// Revenue and Cost are farthings for Sold and Bought. Pooled: this is the firm's slot, not any one works' share.
/// </summary>
public sealed record GoodFlowSnapshot(string City, string Good, long Opening, long Made, long Lost, long Bought, long Arrived, long Used,
    long UsedOwn, long Sold, long Dispatched, long AgentLoss, long Closing, long Unexplained, long Revenue, long Cost);

/// <summary>
/// A production method (ADR-012). Share = its share of background capacity in Britain, OutputShare = of background output,
/// per mille. Kind is "retrofit" or "rebuild". Cost figures are per size level; UnitCost is per batch at national prices.
/// </summary>
public sealed record TechnologySnapshot(string Id, string Name, string BuildingType, string Kind, int FromYear, bool Available,
    bool BackgroundOnly, string[] Improves, long SharePermille, long OutputSharePermille, int PatentUntilYear, string? HistoryId,
    long BatchesPerLevel, long WagesPerLevel, long ConversionPerBatch, long BuildCostPerLevel, long RetrofitCostPerLevel,
    long LicencePerBatch, long UnitCostPerBatch, bool Obsolete = false)
{
    internal static IReadOnlyList<TechnologySnapshot> All(GameData data, WorldState s)
    {
        var tech = data.Technology;
        if (!tech.Enabled) return Array.Empty<TechnologySnapshot>();
        return tech.Methods.Select(m => new TechnologySnapshot(m.Id, m.Name, data.BuildingTypes[m.BuildingType].Id,
            m.Kind == Tech.MethodKind.Retrofit ? "retrofit" : "rebuild", m.FromYear, Tech.Technology.Available(data, s, m), m.BackgroundOnly,
            m.Improves.Select(k => tech.Methods[k].Id).ToArray(), s.Technology.Share[m.Index].MulRound(1000),
            Tech.Technology.OutputShare(data, s, m).MulRound(1000), m.PatentUntilYear, m.HistoryId,
            m.BatchesPerLevel, m.WagesPerLevel, m.ConversionPerBatch, m.BuildCostPerLevel, m.RetrofitShare.MulRound(m.BuildCostPerLevel),
            m.LicencePerBatch, Tech.Technology.UnitCost(data, s, m).Round(), Tech.Technology.Obsolete(data, s, m))).ToList();
    }
}
public sealed record RouteSnapshot(long Id, string Firm, string From, string To, string Good, long QuantityPerMonth, bool BuyAtOrigin,
    bool SellAtDestination, long ShippedLastMonth, long CarriagePerUnitFarthings, int LagDays, string[] Path, bool Managed = false, bool Insured = false,
    long LossPermille = 0, string? ClosedBecause = null, long Threshold = -1, long OfferFloor = 0, long MaxBuyPrice = 0, long Priority = 0,
    bool Enabled = true, long SentLastWeek = 0, long ShippedThisMonth = 0)
{
    /// <summary>The last weekly try (ADR-040); see <see cref="RouteTrySnapshot"/>.</summary>
    public RouteTrySnapshot? LastTry { get; init; }
    /// <summary>Share of each departure an agent beyond the family's span loses, per mille (0 when the family runs the order).</summary>
    public long AgentLossPermille { get; init; }
    /// <summary>This order's cargoes on the road or at sea now, oldest first.</summary>
    public IReadOnlyList<CargoSnapshot> InTransit { get; init; } = Array.Empty<CargoSnapshot>();
    /// <summary>The last cargo of this order to come in: tick, units landed, lost at sea. Null until one has.</summary>
    public CargoArrivalSnapshot? LastArrival { get; init; }
}

/// <summary>
/// A Send order's last weekly try (ADR-040). Status: "untried" (no weekly pass yet), "disabled", "idle" (tried, asked for nothing:
/// stock at or under the threshold, or no share of the monthly amount this week), "sent" (sent all it asked), "partial" (sent some),
/// "failed" (asked, sent nothing). Blocker: none, not-tried, disabled, nothing-to-send, no-stock, unreachable, closed-to-private-trade,
/// no-carrier-space, no-cash, buy-cap-or-no-supply, firm-bankrupt — for partial, the first limit that cut it. Limits are units;
/// null = did not bind or not reached. Sent is units that left the warehouse; AgentLoss of those never travelled; Delivered = Sent − AgentLoss
/// is the cargo (it can still be lost at sea).
/// </summary>
public sealed record RouteTrySnapshot(long Tick, string Status, string Blocker, long Requested, long Sent, long AgentLoss, long Delivered,
    long BoughtAtOrigin, long? FreeStock, long? CarrierSpace, long? CashAllows, long? LastDepartTick);
/// <summary>A cargo on its way: units, departure and arrival ticks (the sim does not reveal a loss at sea before arrival).</summary>
public sealed record CargoSnapshot(long Quantity, long DepartTick, long ArrivalTick);
public sealed record CargoArrivalSnapshot(long Tick, long Quantity, bool LostAtSea);
public sealed record ShipmentSnapshot(string From, string To, string Good, long Quantity, string? Firm, long DepartTick, long ArrivalTick);
public sealed record EventSnapshot(long Tick, string? Firm, string Message);

/// <summary>A transport link as currently worked (ADR-007). Freight is per tonne; congestion is a per-mille multiplier.</summary>
public sealed record LinkSnapshot(string CityA, string CityB, string Mode, long Miles, int LagDays, long CapacityTonnesPerMonth,
    long TonnesThisWeek, long WeeklyCapacityTonnes, long BulkFarthingsPerTonne, long MerchandiseFarthingsPerTonne, long CongestionPermille,
    string? Notes, int? NextEraYear, string? NextEraMode, bool PrivateTrade = true, long LossPermille = 0,
    int NewsLagDays = 0, int? TelegraphYear = null);

/// <summary>Wage levels (ADR-017): per town, ×1000 of the 1770 base wage, with the historical path for comparison.
/// AdaptiveFromYear is null while wages follow history.</summary>
public sealed record WagesSnapshot(IReadOnlyList<TownWageSnapshot> Towns, int? AdaptiveFromYear)
{
    internal static WagesSnapshot? From(GameData data, WorldState s)
    {
        if (data.Wages is null || !s.Wages.Enabled) return null;
        int year = s.Year(data);
        return new WagesSnapshot(Enumerable.Range(0, s.CityCount).Select(c => new TownWageSnapshot(data.Cities[c].Id,
            s.Wages.Level[c].MulRound(1000), data.Wages.Historical(c, year).MulRound(1000))).ToList(),
            s.Wages.AdaptiveFromYear >= 0 ? s.Wages.AdaptiveFromYear : null);
    }
}

public sealed record TownWageSnapshot(string City, long LevelPermille, long HistoricalPermille);

/// <summary>
/// Entry pressure in a town's trade in one good (ADR-021). ExcessReturnPermille: trailing mean of firms' return on operating assets
/// over the hurdle (bank rate + risk premium). RunMonths: how long it has stayed positive (negative = losses). HazardPermillePerYear:
/// the chance a boom (positive) or slump (negative) fires within a year, zero until the run is long enough; a rising value is the
/// rumour of coming competition. CapacityPermille: background capacity relative to trend (1000 = no boom yet).
/// Listed for every town × good where firms' works make the good or a boom has fired.
/// </summary>
public sealed record SectorBoomSnapshot(string City, string Good, long ExcessReturnPermille, int RunMonths, long HazardPermillePerYear,
    long CapacityPermille, int? LastEventYear, long EntrantOutputPerMonth = 0)
{
    internal static IReadOnlyList<SectorBoomSnapshot>? All(GameData data, WorldState s)
    {
        if (data.Booms is null || !s.Booms.Enabled) return null;
        var b = s.Booms;
        var list = new List<SectorBoomSnapshot>();
        for (int ix = 0; ix < b.Factor.Length; ix++)
        {
            if (b.Run[ix] == 0 && b.Factor[ix] == Fixed.One && b.Excess[ix] == Fixed.Zero && b.Extra[ix] == 0) continue;
            list.Add(new SectorBoomSnapshot(data.Cities[ix / s.GoodCount].Id, data.Goods[ix % s.GoodCount].Id, b.Excess[ix].MulRound(1000), b.Run[ix],
                BoomSystem.Hazard(data, s, ix).MulRound(1000), b.Factor[ix].MulRound(1000), b.LastEventYear[ix] >= 0 ? b.LastEventYear[ix] : null, b.Extra[ix]));
        }
        return list;
    }
}
