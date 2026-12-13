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

    internal static WorldSnapshot From(GameData data, WorldState s)
    {
        var cities = new List<CitySnapshot>(s.CityCount);
        for (int c = 0; c < s.CityCount; c++)
        {
            var markets = new List<MarketSnapshot>(s.GoodCount);
            for (int g = 0; g < s.GoodCount; g++)
                markets.Add(new MarketSnapshot(data.Goods[g].Id, s.Stock[s.Ix(c, g)], s.PriceFarthings[s.Ix(c, g)], data.Cities[c].HasMarket[g], s.Produced[s.Ix(c, g)],
                    s.OnOfferTotal(s.Ix(c, g)), data.Economy.AbsorptionShare.MulRound(Trade.Logistics.AbsorptionBase(s, s.Ix(c, g), s.Offtake[s.Ix(c, g)]))));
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
                o.Kind switch { OrderKind.Keep => "keep", OrderKind.Offer => "offer", _ => "buy" }, o.Amount, o.Weeks, o.PriceLimit, o.Priority,
                o.Enabled, o.LastWeek, o.Kind == OrderKind.Keep ? Trade.Logistics.KeepAmount(data, s, o) : o.Amount)).ToList();
            long plant = 0;
            foreach (var b in s.Buildings.Where(b => b.Firm == f.Index))
                for (int l = 1; l <= b.Level; l++) plant += Tech.Technology.Of(data, b).BuildCostPerLevel * l / 2;
            return new FirmSnapshot(f.Id, f.Name, f.IsPlayer, f.IsAi, data.Cities[f.HomeCity].Id, f.Cash, f.Bankrupt, f.MonthsInDebt,
                f.LastMonthProfit, f.Cash + stockValue + plant,
                f.LastMonth.Sales, f.LastMonth.Purchases, f.LastMonth.Wages, f.LastMonth.ProductionCosts, f.LastMonth.Carriage,
                f.LastMonth.Investment, inv, f.LastMonth.MarketFees, Management.Establishments(s, f.Index), data.Economy.FamilySpanOfControl,
                (int)(Management.LossShare(data, s, f.Index) * 1000).Round(), f.CreditLimit, f.LastMonth.Interest, f.LastMonth.Insurance, f.LastMonth.Family,
                Enumerable.Range(0, f.Agencies.Length).Where(c => f.Agencies[c]).Select(c => data.Cities[c].Id).ToList(),
                offers, warehouses, orders);
        }).ToList();

        var buildings = s.Buildings.Select(b =>
        {
            var bt = data.BuildingTypes[b.Type];
            return new BuildingSnapshot(b.Id, FirmId(b.Firm), data.Cities[b.City].Id, bt.Id, b.Level, b.AutoBuyInputs, b.AutoSellOutputs,
                b.BatchesLastMonth, Tech.Technology.Of(data, b).BatchesPerLevel * b.Level, b.ProfitLastMonth, b.ProfitTrend, b.Status.ToString(),
                FirmActions.UpgradeCost(data, b), b.BuiltTick, FirmActions.PlotId(data, s, b.City, b.Plot), Management.IsManaged(data, s, b),
                Tech.Technology.Of(data, b).Id, b.ProfitToDate, b.RecentProfits(),
                b.RecentAccounts().Select(a => new WorksMonth(a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7])).ToList())
            { PayPremiumPercent = b.PayPremiumPercent };
        }).ToList();

        var routes = s.Routes.Select(r =>
        {
            var p = Transport.Path(data, s, r.From, r.To, r.Good);
            long carriagePerUnit = data.Goods[r.Good].WeightTonnes.MulRound(Transport.PathCostNow(data, s, p, data.Goods[r.Good].Bulk));
            return new RouteSnapshot(r.Id, FirmId(r.Firm), data.Cities[r.From].Id, data.Cities[r.To].Id, data.Goods[r.Good].Id,
                r.QuantityPerMonth, r.BuyAtOrigin, r.SellAtDestination, r.ShippedLastMonth, carriagePerUnit, p.LagDays,
                p.Cities.Select(c => data.Cities[c].Id).ToArray(), Management.IsManaged(data, s, r), r.Insured,
                Transport.PathLossRate(data, s, p).MulRound(1000), Transport.ClosedLink(data, s, p) is int cl && cl >= 0 ? Transport.Era(data, s, cl).Notes ?? "closed to private trade" : null,
                r.Threshold, r.OfferFloor, r.MaxBuyPrice, r.Priority, r.Enabled, r.SentLastWeek, r.ShippedThisMonth);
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
            IRGuild.Sim.Lines.LineSnapshot.All(data, s));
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
            lo, hi);
    }
}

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
    long OnOfferTotal = 0, long AbsorptionPerWeek = 0);
public sealed record InventorySnapshot(string City, string Good, long Quantity);
public sealed record FirmSnapshot(string Id, string Name, bool IsPlayer, bool IsAi, string HomeCity, long Cash, bool Bankrupt, int MonthsInDebt,
    long LastMonthProfit, long NetWorth, long Sales, long Purchases, long Wages, long ProductionCosts, long Carriage, long Investment,
    IReadOnlyList<InventorySnapshot> Inventory, long MarketFees = 0, int Establishments = 0, int SpanOfControl = 0, int AgencyLossPermille = 0,
    long CreditLimit = 0, long Interest = 0, long Insurance = 0, long Family = 0, IReadOnlyList<string>? Agencies = null,
    IReadOnlyList<OfferSnapshot>? OnOffer = null, IReadOnlyList<WarehouseSnapshot>? Warehouses = null, IReadOnlyList<OrderSnapshot>? Orders = null);
/// <summary>Goods a firm has on offer at a town's market (ADR-027), and the lowest price a unit it takes (0 = any).</summary>
public sealed record OfferSnapshot(string City, string Good, long Quantity, long FloorFarthings);
/// <summary>A firm's warehouse in a town (ADR-027): capacity and tonnes held (free stock + goods on offer). Over capacity pays storage.</summary>
public sealed record WarehouseSnapshot(string City, long CapacityTonnes, long TonnesHeld);
/// <summary>
/// A standing order (ADR-027). Kind: keep / offer / buy. Amount: units (keep: fixed amount; offer: keep back this many; buy: top up
/// to). Weeks &gt; 0 on keep = weeks of the local works' use. Holding = what a keep order holds back now. Priority is shared with routes.
/// </summary>
public sealed record OrderSnapshot(long Id, string City, string Good, string Kind, long Amount, int Weeks, long PriceLimit, long Priority,
    bool Enabled, long LastWeek, long Holding);
public sealed record BuildingSnapshot(long Id, string Firm, string City, string Type, int Level, bool AutoBuyInputs, bool AutoSellOutputs,
    long BatchesLastMonth, long CapacityPerMonth, long ProfitLastMonth, long ProfitTrend, string Status, long UpgradeCost, long BuiltTick,
    string Plot, bool Managed = false, string Method = "", long ProfitToDate = 0, IReadOnlyList<long>? RecentProfits = null,
    IReadOnlyList<WorksMonth>? RecentAccounts = null)
{
    /// <summary>Pay over the town rate, percent (ADR-026 set_pay).</summary>
    public int PayPremiumPercent { get; init; }
}
/// <summary>
/// One closed month of a works' accounts (farthings at local prices): Sales − Inputs − Wages − Running = profit. Input units used and
/// bought in the market by its own auto-buy (the rest came from the firm's warehouse: own supply); on those purchases, the broker's
/// commission and the spread paid over the middle price.
/// </summary>
public sealed record WorksMonth(long Sales, long Inputs, long Wages, long Running, long InputUnitsUsed, long InputUnitsBought, long Commission, long Spread)
{
    public long Profit => Sales - Inputs - Wages - Running;
}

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
    bool Enabled = true, long SentLastWeek = 0, long ShippedThisMonth = 0);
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
