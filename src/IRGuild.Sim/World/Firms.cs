using IRGuild.Sim.Data;

namespace IRGuild.Sim.World;

/// <summary>A firm (the player's family firm or an AI rival). Owns cash, warehouses in every city, buildings and routes.</summary>
public sealed class Firm
{
    public required int Index { get; init; }
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required bool IsPlayer { get; init; }
    /// <summary>Driven by AiSystem. False for the player and for externally controlled firms (bots, other humans).</summary>
    public required bool IsAi { get; init; }
    public required int HomeCity { get; init; }
    public long Cash { get; internal set; }
    /// <summary>Warehouse stock, [city * goodCount + good].</summary>
    public required long[] Inventory { get; init; }
    public bool Bankrupt { get; internal set; }
    public int MonthsInDebt { get; internal set; }
    /// <summary>The last completed month's cash flow (what clients show).</summary>
    public Ledger LastMonth { get; internal set; }
    /// <summary>Cash flow of the month in progress, by category. Rolled into LastMonth at month end.</summary>
    public long SalesThisMonth { get; internal set; }
    public long PurchasesThisMonth { get; internal set; }
    public long WagesThisMonth { get; internal set; }
    public long ProductionCostsThisMonth { get; internal set; }
    public long CarriageThisMonth { get; internal set; }
    public long InvestmentThisMonth { get; internal set; }
    /// <summary>Warehousing this month: upkeep of warehouses away from the firm's works, and storage on tonnes held over capacity
    /// (ADR-027). Booked apart from carriage so a firm with no routes sees why it pays (ADR-034).</summary>
    public long StorageThisMonth { get; internal set; }
    /// <summary>Land rent received this month (ADR-013, monthly since the ADR-034 addendum). Below operating profit, apart from Family.</summary>
    public long RentThisMonth { get; internal set; }
    /// <summary>Market fees paid this month (already inside purchases and sales; shown so integration's saving is visible).</summary>
    public long MarketFeesThisMonth { get; internal set; }
    public long LastMonthProfit { get; internal set; }
    /// <summary>Overdraft the firm's bankers allow, secured on plant and stock; reviewed each month end (ADR-006).</summary>
    public long CreditLimit { get; internal set; }
    public long InterestThisMonth { get; internal set; }
    /// <summary>Marine insurance premiums paid less claims received this month (ADR-008).</summary>
    public long InsuranceThisMonth { get; internal set; }
    /// <summary>Net paid out to and for the family this month (portions, jointures, schooling, gifts) less portions
    /// received (ADR-013). Below operating profit: drawings, not a cost of the business.</summary>
    public long FamilyThisMonth { get; internal set; }
    /// <summary>Cash the firm can spend now: its balance plus the undrawn credit line.</summary>
    public long Spendable => Cash + CreditLimit;
    /// <summary>Overseas agencies, by city (ADR-024): a firm trades at an abroad port only through its own agent there.</summary>
    public bool[] Agencies { get; init; } = Array.Empty<bool>();
    /// <summary>Goods offered at the town's market, [city * goodCount + good] (ADR-027): still the firm's until a weekly fill.</summary>
    public long[] OnOffer { get; init; } = Array.Empty<long>();
    /// <summary>Lowest price (farthings a unit) the firm takes for its goods on offer there; 0 = any (ADR-027).</summary>
    public long[] OfferFloor { get; init; } = Array.Empty<long>();
    /// <summary>Warehouse capacity in tonnes per city (ADR-027).</summary>
    public long[] WarehouseTonnes { get; init; } = Array.Empty<long>();
    /// <summary>Units sold this month per [city * goodCount + good] (economy.worksProfitOnSales only; empty otherwise).</summary>
    public long[] SoldUnitsThisMonth { get; init; } = Array.Empty<long>();

    internal Firm Clone() => new()
    {
        Index = Index, Id = Id, Name = Name, IsPlayer = IsPlayer, IsAi = IsAi, HomeCity = HomeCity, Inventory = (long[])Inventory.Clone(),
        Cash = Cash, Bankrupt = Bankrupt, MonthsInDebt = MonthsInDebt, SalesThisMonth = SalesThisMonth,
        PurchasesThisMonth = PurchasesThisMonth, WagesThisMonth = WagesThisMonth, ProductionCostsThisMonth = ProductionCostsThisMonth,
        CarriageThisMonth = CarriageThisMonth, InvestmentThisMonth = InvestmentThisMonth, StorageThisMonth = StorageThisMonth, RentThisMonth = RentThisMonth, MarketFeesThisMonth = MarketFeesThisMonth, LastMonthProfit = LastMonthProfit,
        CreditLimit = CreditLimit, InterestThisMonth = InterestThisMonth, InsuranceThisMonth = InsuranceThisMonth, FamilyThisMonth = FamilyThisMonth,
        LastMonth = LastMonth, Agencies = (bool[])Agencies.Clone(),
        OnOffer = (long[])OnOffer.Clone(), OfferFloor = (long[])OfferFloor.Clone(), WarehouseTonnes = (long[])WarehouseTonnes.Clone(),
        SoldUnitsThisMonth = (long[])SoldUnitsThisMonth.Clone(),
    };

    internal void CloseMonth()
    {
        LastMonth = new Ledger(SalesThisMonth, PurchasesThisMonth, WagesThisMonth, ProductionCostsThisMonth, CarriageThisMonth, InvestmentThisMonth,
            MarketFeesThisMonth, InterestThisMonth, InsuranceThisMonth, FamilyThisMonth, StorageThisMonth, RentThisMonth);
        LastMonthProfit = OperatingProfitThisMonth;
        SalesThisMonth = PurchasesThisMonth = WagesThisMonth = ProductionCostsThisMonth = CarriageThisMonth = InvestmentThisMonth = 0;
        MarketFeesThisMonth = InterestThisMonth = InsuranceThisMonth = FamilyThisMonth = StorageThisMonth = RentThisMonth = 0;
    }

    internal long OperatingProfitThisMonth =>
        SalesThisMonth - PurchasesThisMonth - WagesThisMonth - ProductionCostsThisMonth - CarriageThisMonth - StorageThisMonth - InterestThisMonth - InsuranceThisMonth;
}

public readonly record struct Ledger(long Sales, long Purchases, long Wages, long ProductionCosts, long Carriage, long Investment,
    long MarketFees = 0, long Interest = 0, long Insurance = 0, long Family = 0, long Storage = 0, long Rent = 0);

/// <summary>A building owned by a firm. Capacity, wages and cost scale with Level.</summary>
public sealed class Building
{
    public required long Id { get; init; }
    public required int Firm { get; init; }
    public required int City { get; init; }
    public required int Type { get; init; }
    public required long BuiltTick { get; init; }
    /// <summary>Index into the city's plot list (<see cref="Data.City.PlotIds"/>).</summary>
    public required int Plot { get; init; }
    public int Level { get; internal set; } = 1;
    /// <summary>Production method (index into <see cref="Data.GameData.Technology"/> methods), ADR-012.</summary>
    public int Method { get; internal set; }
    public bool AutoBuyInputs { get; internal set; } = true;
    /// <summary>Pay over the town rate, in percent (ADR-026 set_pay): raises the wage bill and the works' pull on the town.</summary>
    public int PayPremiumPercent { get; internal set; }
    /// <summary>
    /// Staffing, percent of a full complement (ADR-029 set_staffing): a player's works runs at this level whatever the price,
    /// paying wages and making output in proportion. AI houses keep their own run rule and leave this at 100.
    /// </summary>
    public int StaffPercent { get; internal set; } = 100;
    public long BatchesLastMonth { get; internal set; }
    public long BatchesThisMonth { get; internal set; }
    public long ProfitThisMonth { get; internal set; }
    public long ProfitLastMonth { get; internal set; }
    /// <summary>Exponentially smoothed monthly profit (weight 1/6 on the newest month).</summary>
    public long ProfitTrend { get; internal set; }
    public BuildingStatus Status { get; internal set; } = BuildingStatus.Working;
    /// <summary>Sum of every closed month's ProfitLastMonth since the works was built.</summary>
    public long ProfitToDate { get; internal set; }
    /// <summary>Closed months counted; the ring below holds the last min(MonthsClosed, 12).</summary>
    public long MonthsClosed { get; internal set; }
    internal long[] ProfitRing = new long[ProfitRingMonths];
    public const int ProfitRingMonths = 12;

    /// <summary>The last (up to) 12 monthly profits, oldest first.</summary>
    public long[] RecentProfits()
    {
        int n = (int)Math2.MinLong(MonthsClosed, ProfitRingMonths);
        var r = new long[n];
        for (int i = 0; i < n; i++) r[i] = ProfitRing[(int)((MonthsClosed - n + i) % ProfitRingMonths)];
        return r;
    }

    /// <summary>Per-works monthly account lines (indices <see cref="Acct"/>): this month so far, and a ring of the last 12 closed months.</summary>
    internal long[] AcctThisMonth = new long[AcctLines];
    internal long[] AcctRing = new long[AcctLines * ProfitRingMonths];
    public const int AcctLines = 8;
    public enum Acct { Sales = 0, Inputs = 1, Wages = 2, Running = 3, InputUnitsUsed = 4, InputUnitsBought = 5, Commission = 6, Spread = 7 }

    internal void Book(Acct line, long amount) => AcctThisMonth[(int)line] = Math2.SatAdd(AcctThisMonth[(int)line], amount);

    /// <summary>The last (up to) 12 closed months' account lines, oldest first.</summary>
    public long[][] RecentAccounts()
    {
        int n = (int)Math2.MinLong(MonthsClosed, ProfitRingMonths);
        var r = new long[n][];
        for (int i = 0; i < n; i++)
        {
            int slot = (int)((MonthsClosed - n + i) % ProfitRingMonths);
            r[i] = AcctRing.AsSpan(slot * AcctLines, AcctLines).ToArray();
        }
        return r;
    }

    internal void CloseMonth(long profit)
    {
        Array.Copy(AcctThisMonth, 0, AcctRing, (int)(MonthsClosed % ProfitRingMonths) * AcctLines, AcctLines);
        Array.Clear(AcctThisMonth);
        ProfitToDate = Math2.SatAdd(ProfitToDate, profit);
        ProfitRing[(int)(MonthsClosed % ProfitRingMonths)] = profit;
        MonthsClosed++;
    }

    internal Building Clone() => new()
    {
        Id = Id, Firm = Firm, City = City, Type = Type, BuiltTick = BuiltTick, Plot = Plot, Level = Level, Method = Method, AutoBuyInputs = AutoBuyInputs,
        BatchesLastMonth = BatchesLastMonth, BatchesThisMonth = BatchesThisMonth, ProfitThisMonth = ProfitThisMonth, ProfitLastMonth = ProfitLastMonth,
        ProfitTrend = ProfitTrend, Status = Status, PayPremiumPercent = PayPremiumPercent, StaffPercent = StaffPercent, ProfitToDate = ProfitToDate, MonthsClosed = MonthsClosed, ProfitRing = (long[])ProfitRing.Clone(),
        AcctThisMonth = (long[])AcctThisMonth.Clone(), AcctRing = (long[])AcctRing.Clone(),
    };
}

public enum BuildingStatus { Working = 0, NoInputs = 1, Unprofitable = 2, NoCash = 3, Unstaffed = 4 }

/// <summary>A standing monthly shipment between a firm's warehouses (optionally buying at origin and selling at destination).</summary>
public sealed class TradeRoute
{
    public required long Id { get; init; }
    public required int Firm { get; init; }
    public required int From { get; init; }
    public required int To { get; init; }
    public required int Good { get; init; }
    public long QuantityPerMonth { get; internal set; }
    public bool BuyAtOrigin { get; internal set; }
    public bool SellAtDestination { get; internal set; }
    /// <summary>Insure each cargo with the underwriters (ADR-008): pay a premium, recover the value if lost.</summary>
    public bool Insured { get; internal set; }
    public long ShippedLastMonth { get; internal set; }
    public long ShippedThisMonth { get; internal set; }
    /// <summary>ADR-027 Send order: −1 = ship QuantityPerMonth (fixed); ≥ 0 = ship the free surplus over this many units
    /// (capped at QuantityPerMonth a month when that is positive).</summary>
    public long Threshold { get; internal set; } = -1;
    /// <summary>Floor (farthings a unit) for goods put on offer on arrival; 0 = any price.</summary>
    public long OfferFloor { get; internal set; }
    /// <summary>Most (farthings a unit) the route pays when buying at origin; 0 = no cap.</summary>
    public long MaxBuyPrice { get; internal set; }
    /// <summary>Place in the firm's order of evaluation (shared with warehouse orders); lower runs first.</summary>
    public long Priority { get; internal set; }
    public bool Enabled { get; internal set; } = true;
    public long SentLastWeek { get; internal set; }

    internal TradeRoute Clone() => new()
    {
        Id = Id, Firm = Firm, From = From, To = To, Good = Good, QuantityPerMonth = QuantityPerMonth,
        BuyAtOrigin = BuyAtOrigin, SellAtDestination = SellAtDestination, Insured = Insured, ShippedLastMonth = ShippedLastMonth, ShippedThisMonth = ShippedThisMonth,
        Threshold = Threshold, OfferFloor = OfferFloor, MaxBuyPrice = MaxBuyPrice, Priority = Priority, Enabled = Enabled, SentLastWeek = SentLastWeek,
    };
}

/// <summary>ADR-027 standing order kinds kept on a warehouse (Send orders are <see cref="TradeRoute"/>s).</summary>
public enum OrderKind { Keep = 0, Offer = 1, BuyUpTo = 2, Sell = 3 }

/// <summary>
/// A standing order on a firm's warehouse (ADR-027). Keep: hold Amount (or Weeks × the firm's local works' weekly use when Weeks &gt; 0).
/// Offer: put the free surplus over Amount on offer here, floor PriceLimit. BuyUpTo: buy to Amount on hand, no dearer than PriceLimit.
/// Sell (ADR-038, "sell surplus here"): runs after every other order and route; holds back max(Amount, Weeks × the firm's local
/// works' weekly use) for its own works and offers the rest, floor PriceLimit or, at 0, the auto-sell floor of today's price.
/// Every new works gets one for each of its outputs; a works whose output a Sell order offers "sells locally" (AI run rule, honest books).
/// </summary>
public sealed class WarehouseOrder
{
    public required long Id { get; init; }
    public required int Firm { get; init; }
    public required int City { get; init; }
    public required int Good { get; init; }
    public OrderKind Kind { get; internal set; }
    public long Amount { get; internal set; }
    public int Weeks { get; internal set; }
    public long PriceLimit { get; internal set; }
    public long Priority { get; internal set; }
    public bool Enabled { get; internal set; } = true;
    /// <summary>Units this order kept, offered or bought last week (for the warehouse screen).</summary>
    public long LastWeek { get; internal set; }

    internal WarehouseOrder Clone() => new()
    {
        Id = Id, Firm = Firm, City = City, Good = Good, Kind = Kind, Amount = Amount, Weeks = Weeks, PriceLimit = PriceLimit,
        Priority = Priority, Enabled = Enabled, LastWeek = LastWeek,
    };
}

/// <summary>Something the player should hear about. Kept in state (and hashed) so replays show the same log.</summary>
public readonly record struct GameEvent(long Tick, int Firm, string Message);
