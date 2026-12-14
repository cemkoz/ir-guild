using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Hashing;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim;

/// <summary>
/// Entry point for clients (Godot, CLI, tests, bots). Clients only (a) enqueue commands and
/// (b) read snapshots. They never mutate WorldState directly. 1 tick = 1 month.
/// </summary>
public sealed class Simulation
{
    /// <summary>One tick is one day (ADR-004).</summary>
    public const int TicksPerYear = GameClock.DaysPerYear;
    public const int TicksPerMonth = GameClock.DaysPerMonth;
    public const string PlayerFirmId = Scenario.PlayerFirmId;

    private readonly List<(long seq, SimCommand cmd)> _pending = new();
    private long _seq;

    public GameData Data { get; }
    internal WorldState State { get; }
    public string? StartOptionId { get; }
    /// <summary>Rival AI houses seated at the start (the first N of <see cref="Scenario.AiFirms"/>).</summary>
    public int AiHouses { get; }
    /// <summary>Rival skill chosen at setup (an id from <see cref="Scenario.AiDifficulties"/>).</summary>
    public string AiDifficultyId { get; } = "normal";

    /// <param name="startOption">Player start: a preset id ("merchant", "gentry") or a <see cref="StartSpec"/> wire string
    /// ("gentry/newcastle/mining"). Null = the scenario's first option. Also the default start of external firms.
    /// Ignored when the data has no scenario (no firms at all).</param>
    /// <param name="withPlayer">False runs only AI firms (for headless balance runs).</param>
    /// <param name="interactiveDebates">True pauses the game for Great Debates until every human seat has pledged, spoken and
    /// rebutted (or the host sends debate_advance). Must be equal on all lockstep peers. False resolves debates at once (CLI, bots).</param>
    /// <param name="externalFirms">Extra externally controlled (non-AI) firms, e.g. bots in a league. Each gets the
    /// start option's cash and buildings. Ids must be unique and not "player". Created after the player, before AI firms.</param>
    /// <param name="externalStarts">Optional per-firm starts for <paramref name="externalFirms"/> (same length; null entries use
    /// <paramref name="startOption"/>). Multiplayer: each seat's own family. Must be equal on all lockstep peers.</param>
    /// <param name="aiHouses">How many rival AI houses to seat, 0..<see cref="Scenario.AiFirms"/>.Length: the first N of the scenario's
    /// house list, in list order. Null = <see cref="Scenario.DefaultAiHouses"/>. Must be equal on all lockstep peers.</param>
    /// <param name="aiDifficulty">Rival skill, an id from <see cref="Scenario.AiDifficulties"/> (e.g. "easy", "normal", "hard").
    /// Null = <see cref="Scenario.DefaultAiDifficulty"/>. Must be equal on all lockstep peers.</param>
    public Simulation(GameData data, ulong seed, string? startOption = null, bool withPlayer = true,
        IReadOnlyList<string>? externalFirms = null, bool interactiveDebates = false, int? aiHouses = null, string? aiDifficulty = null,
        IReadOnlyList<string?>? externalStarts = null)
    {
        Data = data;
        State = new WorldState(data, seed);
        var scen = data.Scenario;
        var families = new List<Dynasty.FamilySpec?>();
        ResolvedStart Start(string? text) =>
            (text is null ? new StartSpec(scen.StartOptions[0].Id) : StartSpec.Parse(text)).Resolve(data);
        void Seat(Firm f, ResolvedStart rs)
        {
            foreach (var (city, type) in rs.Buildings)
                if (FirmActions.Build(data, State, f, city, type, out _, free: true) is null) f.Cash += data.BuildingTypes[type].BuildCostFarthings;
            families.Add(rs.Family);
        }
        if (withPlayer && scen.StartOptions.Length > 0)
        {
            var rs = Start(startOption);
            StartOptionId = rs.Spec.ToString();
            Seat(AddFirm(PlayerFirmId, "Your family firm", true, false, rs.HomeCity, rs.Cash), rs);
        }
        if (externalFirms is { Count: > 0 })
        {
            if (scen.StartOptions.Length == 0) throw new ArgumentException("External firms need a scenario with start options.");
            if (externalStarts != null && externalStarts.Count != externalFirms.Count)
                throw new ArgumentException("externalStarts must have one entry per external firm.", nameof(externalStarts));
            for (int i = 0; i < externalFirms.Count; i++)
            {
                var id = externalFirms[i];
                if (id == PlayerFirmId || State.Firms.Any(f => f.Id == id) || scen.AiFirms.Any(a => a.Id == id))
                    throw new ArgumentException($"Duplicate firm id '{id}'.", nameof(externalFirms));
                var rs = Start(externalStarts?[i] ?? startOption);
                Seat(AddFirm(id, id, false, false, rs.HomeCity, rs.Cash), rs);
            }
        }
        AiHouses = aiHouses ?? scen.DefaultAiHouses;
        if (AiHouses < 0 || AiHouses > scen.AiFirms.Length)
            throw new ArgumentOutOfRangeException(nameof(aiHouses), $"AI houses must be 0..{scen.AiFirms.Length}, got {AiHouses}.");
        int diff = scen.AiDifficultyIndex(aiDifficulty ?? scen.DefaultAiDifficulty);
        if (diff < 0) throw new ArgumentException($"Unknown AI difficulty '{aiDifficulty}'.", nameof(aiDifficulty));
        State.AiDifficulty = diff;
        AiDifficultyId = scen.AiDifficulties[diff].Id;
        foreach (var ai in scen.AiFirms.Take(AiHouses).OrderBy(a => a.Id, StringComparer.Ordinal))
            AddFirm(ai.Id, ai.Name, false, true, ai.HomeCity, scen.AiDifficulties[diff].StartCashShare.MulRound(ai.Cash));
        State.Politics = Politics.PoliticsState.Create(data, seed, State.Firms.Count, interactiveDebates);
        Transport.UpdateEras(data, State, log: false);
        EconomySystems.Prices(data, State, immediate: true); // initial prices from initial stocks
        Dynasty.DynastySystem.Init(data, State, families);
        CreditSystem.Init(data, State);
        WageSystem.Init(data, State);
        TownSystem.Init(data, State);
        BoomSystem.Init(data, State);
        Lines.LineSystem.Init(data, State);
        Transport.UpdateEras(data, State, log: false);
        BurnIn(BurnInMonths);
        Press.PressSystem.Init(data, State);
        foreach (var f in State.Firms) f.CreditLimit = Credit.Limit(data, State, f);
    }

    /// <summary>Months of background economy run before 1 January 1770, so the opening prices are settled ones.</summary>
    public const int BurnInMonths = 36;

    /// <summary>
    /// Burn-in (Cem, 2026-12-13): run the background economy (hinterland output, background industry, carriers, households,
    /// overhang, posted prices) for <paramref name="months"/> months before the game starts, with no firm acting and no annual
    /// step, then set the clock back to day 0. Goods still on the road keep their remaining journey. Part of the start state:
    /// deterministic, identical on every lockstep peer, and before any command, so saves and replays start after it.
    /// </summary>
    private void BurnIn(int months)
    {
        // Draw 1770's trend rates and harvest first and set the harvest at once, so the burn-in settles prices under the
        // opening year's conditions; Step skips this draw on day 0 (one draw per year). Trends and population stay at their
        // 1770 levels through the burn-in and start compounding monthly from 1 January 1770.
        EconomySystems.Annual(Data, State, immediate: true);
        for (long t = 0; t < (long)months * TicksPerMonth; t++)
        {
            EconomySystems.Arrivals(Data, State);
            if (GameClock.IsWeekStart(State.Tick))
            {
                int week = GameClock.WeekOfMonth(State.Tick);
                Array.Clear(State.LinkTonnesThisWeek);
                Trade.Logistics.RollOfftake(State);
                EconomySystems.Endowments(Data, State, week);
                EconomySystems.Industries(Data, State, week);
                EconomySystems.Trade(Data, State, week);
                EconomySystems.Households(Data, State, week);
            }
            if (GameClock.IsMonthEnd(State.Tick))
            {
                EconomySystems.Overhang(Data, State);
                EconomySystems.Prices(Data, State);
            }
            State.Tick++;
        }
        long shift = State.Tick;
        State.Tick = 0;
        for (int i = 0; i < State.InTransit.Count; i++)
        {
            var sh = State.InTransit[i];
            State.InTransit[i] = sh with { ArrivalTick = sh.ArrivalTick - shift, DepartTick = sh.DepartTick - shift };
        }
        Array.Clear(State.LinkTonnesThisWeek);
        Array.Clear(State.Produced);
        State.Events.Clear();
        State.PriceClampHits = 0;
        State.UnmetDemandUnits = 0;
    }

    private Simulation(Simulation o)
    {
        Data = o.Data;
        State = o.State.Clone();
        StartOptionId = o.StartOptionId;
        AiHouses = o.AiHouses;
        AiDifficultyId = o.AiDifficultyId;
        _pending.AddRange(o._pending);
        CommandLog.AddRange(o.CommandLog);
        _seq = o._seq;
    }

    /// <summary>
    /// Deterministic fork: an independent simulation whose future, given the same commands, is identical
    /// to this one's (same hash at every tick). Pending commands are copied. Cost is O(state), no replay.
    /// For rollout/MCTS planners and "what-if" previews.
    /// </summary>
    public Simulation Clone() => new(this);

    private Firm AddFirm(string id, string name, bool isPlayer, bool isAi, int home, long cash)
    {
        var f = new Firm
        {
            Index = State.Firms.Count, Id = id, Name = name, IsPlayer = isPlayer, IsAi = isAi, HomeCity = home,
            Inventory = new long[State.CityCount * State.GoodCount], Agencies = new bool[State.CityCount],
            OnOffer = new long[State.CityCount * State.GoodCount], OfferFloor = new long[State.CityCount * State.GoodCount],
            WarehouseTonnes = Enumerable.Repeat(Data.Economy.WarehouseBaseTonnes, State.CityCount).ToArray(),
            SoldUnitsThisMonth = Data.Economy.WorksProfitOnSales ? new long[State.CityCount * State.GoodCount] : Array.Empty<long>(),
            FlowThisMonth = isAi ? Array.Empty<long>() : new long[Firm.FlowKinds * State.CityCount * State.GoodCount],
            FlowLastMonth = isAi ? Array.Empty<long>() : new long[Firm.FlowKinds * State.CityCount * State.GoodCount],
        };
        f.Cash = cash;
        State.Firms.Add(f);
        return f;
    }

    public long Tick => State.Tick;

    /// <summary>A Great Debate is open: Step() applies due commands but does not advance the tick until it closes.</summary>
    public bool DebateOpen => State.Politics.Debate != null;

    /// <summary>Queue a command. Commands for past ticks are rejected; same-tick order is enqueue order.</summary>
    public void Enqueue(SimCommand cmd)
    {
        if (cmd.Tick < State.Tick)
            throw new InvalidOperationException($"Command for tick {cmd.Tick} arrived at tick {State.Tick}.");
        _pending.Add((_seq++, cmd));
    }

    /// <summary>
    /// Apply a command now, between ticks (single-player UI responsiveness). Equivalent to Enqueue at the
    /// current tick, because due commands are the first thing Step applies. cmd.Tick must equal Tick.
    /// </summary>
    public void Execute(SimCommand cmd)
    {
        if (cmd.Tick != State.Tick) throw new InvalidOperationException($"Execute needs a command for tick {State.Tick}.");
        ApplyDueCommands();
        cmd.Apply(Data, State);
        CommandLog.Add(cmd);
    }

    /// <summary>Every command applied so far, in order. Seed + start option + this log reproduces the game.</summary>
    public List<SimCommand> CommandLog { get; } = new();

    /// <summary>
    /// Advance one day. Daily: commands and arrivals. Weekly (first day of each week):
    /// hinterland output, background industry, firms' production, routes, carriers, household buying, firms' local sales. Monthly (last day): AI reviews,
    /// posted prices, accounts. Monthly quantities in data are split into exact weekly or daily slices.
    /// </summary>
    public void Step()
    {
        long t = State.Tick;
        ApplyDueCommands();
        if (Politics.PoliticsSystem.Paused(State)) return; // Great Debate open: the game is paused (ADR-011)
        if (GameClock.IsMonthStart(t) && State.Month == 0)
        {
            if (t > 0) EconomySystems.Annual(Data, State); // 1770's trends and harvest shocks were drawn before the burn-in

            Tech.TechnologySystem.Annual(Data, State);
            Dynasty.DynastySystem.Annual(Data, State);
            CreditSystem.Annual(Data, State);
            WageSystem.Annual(Data, State);
            Lines.LineSystem.Annual(Data, State);
            Transport.UpdateEras(Data, State, log: true);
            Press.PressSystem.Annual(Data, State);
        }
        if (GameClock.IsMonthStart(t)) { EconomySystems.Monthly(Data, State); TownSystem.Monthly(Data, State); }
        EconomySystems.Arrivals(Data, State);
        if (GameClock.IsWeekStart(t))
        {
            int week = GameClock.WeekOfMonth(t);
            Array.Clear(State.LinkTonnesThisWeek);
            Trade.Logistics.RollOfftake(State);
            EconomySystems.Endowments(Data, State, week);
            EconomySystems.Industries(Data, State, week);
            EconomySystems.BoomEntrants(Data, State, week);
            Trade.Logistics.BuyOrders(Data, State);
            FirmSystems.Buildings(Data, State, week);
            Trade.Logistics.WarehousePass(Data, State, week);
            EconomySystems.Trade(Data, State, week);
            EconomySystems.Households(Data, State, week);
            if (Trade.Logistics.Paced(Data)) Trade.Logistics.Fills(Data, State);
            else FirmSystems.WeeklySales(Data, State);
            Lines.LineSystem.Weekly(Data, State);
            Press.PressSystem.Weekly(Data, State);
        }
        if (GameClock.IsMonthEnd(t))
        {
            AiSystem.Run(Data, State);
            EconomySystems.Overhang(Data, State);
            EconomySystems.Prices(Data, State);
            Politics.PoliticsSystem.MonthEnd(Data, State);
            CreditSystem.MonthEnd(Data, State);
            Dynasty.DynastySystem.MonthEnd(Data, State);
            Lines.LineSystem.MonthEnd(Data, State);
            Trade.Logistics.MonthEnd(Data, State);
            FirmSystems.Accounts(Data, State);
            BoomSystem.MonthEnd(Data, State);
            Press.PressSystem.MonthEnd(Data, State);
        }
        State.Tick++;
    }

    /// <summary>Advance to the start of the next month (a whole month when called at a month start).</summary>
    public void StepMonth()
    {
        do { Step(); if (DebateOpen) return; } while (!GameClock.IsMonthStart(State.Tick));
    }

    public void RunTicks(long ticks)
    {
        for (long i = 0; i < ticks; i++) Step();
    }

    public string StateHash() => StateHasher.Hash(State);

    public WorldSnapshot Snapshot() => WorldSnapshot.From(Data, State);

    /// <summary>Cheapest current path for a good between two towns, with freight per tonne at this week's congestion.</summary>
    public (PathInfo Path, long CostNowPerTonne) Path(int from, int to, int good)
    {
        var p = Transport.Path(Data, State, from, to, good);
        return (p, Transport.PathCostNow(Data, State, p, Data.Goods[good].Bulk));
    }

    /// <summary>Risk on a path now: chance of loss in permille, and why it is closed to private firms (null if open).</summary>
    public (long LossPermille, string? ClosedBecause) PathRisk(PathInfo p)
    {
        int cl = Transport.ClosedLink(Data, State, p);
        return (Transport.PathLossRate(Data, State, p).MulRound(1000), cl >= 0 ? Transport.Era(Data, State, cl).Notes ?? "closed to private trade" : null);
    }

    /// <summary>Planning helper for clients: what buying qty now would cost (no state change).</summary>
    public long QuoteBuy(string city, string good, long qty)
    {
        int c = Data.CityIndex(city), g = Data.GoodIndex(good);
        qty = Math2.MinLong(Math2.MaxLong(qty, 0), State.Stock[State.Ix(c, g)]);
        return Data.Cities[c].HasMarket[g] ? Markets.BuyCost(Data, State, c, g, qty) : 0;
    }

    /// <summary>Planning helper for clients: what selling qty now would raise (no state change).</summary>
    public long QuoteSell(string city, string good, long qty)
    {
        int c = Data.CityIndex(city), g = Data.GoodIndex(good);
        return Data.Cities[c].HasMarket[g] ? Markets.SaleRevenue(Data, State, c, g, qty) : 0;
    }

    /// <summary>What an instant sale to the dealers (SellCommand) would raise now: the market quote less the dealer discount (ADR-027).</summary>
    public long QuoteSellNow(string city, string good, long qty)
    {
        long q = QuoteSell(city, good, qty);
        return q - Data.Economy.DealerDiscount.MulRound(q);
    }

    /// <summary>ADR-040 read-only quote: buying up to qty here now, and how far a mid-price cap (0 = none) lets a buy order go.</summary>
    public Trade.BuyQuote QuoteBuyOrder(string city, string good, long qty, long capFarthings = 0) =>
        Trade.Quotes.Buy(Data, State, Data.CityIndex(city), Data.GoodIndex(good), qty, capFarthings);

    /// <summary>ADR-040 read-only quote: putting qty more units on offer here (paced selling) at a floor (0 = 70% of today's price, −1 = any).</summary>
    public Trade.PacedSaleQuote QuotePacedSale(string firm, string city, string good, long qty, long floorFarthings = 0) =>
        Trade.Quotes.PacedSale(Data, State, FirmOf(firm), Data.CityIndex(city), Data.GoodIndex(good), qty, floorFarthings);

    /// <summary>ADR-040 read-only quote: the all-in cost of landing qty units at another town by a Send order now (routeId ≥ 0: that order).</summary>
    public Trade.DeliveredQuote QuoteDelivered(string firm, string from, string to, string good, long qty, bool buyAtOrigin = false,
        long maxBuyPrice = 0, bool insured = false, long routeId = -1) =>
        Trade.Quotes.Delivered(Data, State, FirmOf(firm), Data.CityIndex(from), Data.CityIndex(to), Data.GoodIndex(good), qty, buyAtOrigin,
            maxBuyPrice, insured, routeId);

    /// <summary>ADR-040: where a works type (and method) could go in a town now, plot kind by plot kind, and what stands in the way.</summary>
    public Tech.SiteEligibility SiteEligibility(string firm, string city, string buildingType, string? method = null) =>
        Tech.Sites.Eligibility(Data, State, FirmOf(firm).Index, Data.CityIndex(city), Data.BuildingTypeIndex(buildingType),
            method is null ? -1 : Data.Technology.MethodIndex(method));

    /// <summary>ADR-040: every method of a works' type, with whether it can be fitted now (and why not), its cost, and the monthly
    /// gain at the works' own town prices and wages as well as at national prices. Empty for unknown ids.</summary>
    public IReadOnlyList<Tech.RetrofitEstimate> RetrofitEstimates(long buildingId)
    {
        var b = State.Buildings.FirstOrDefault(x => x.Id == buildingId);
        return b is null ? Array.Empty<Tech.RetrofitEstimate>() : Tech.Sites.RetrofitEstimates(Data, State, b);
    }

    private Firm FirmOf(string id) => State.Firms.FirstOrDefault(f => f.Id == id) ?? throw new ArgumentException($"No firm '{id}'.");

    /// <summary>
    /// Planning helper: monthly profit of one new building of this type in this city, buying a month's inputs
    /// and selling a month's output in the local market at current prices, including its own price impact and
    /// the bid-ask spread. Goods with no local market are valued at their reference price (as if shipped).
    /// Also returns whether it can be built there now (resources and a free suitable plot).
    /// </summary>
    public (bool allowed, long monthlyProfit) EstimateBuilding(string city, string buildingType, string? method = null)
    {
        int c = Data.CityIndex(city);
        int t = Data.BuildingTypeIndex(buildingType);
        var bt = Data.BuildingTypes[t];
        var me = method is null ? Tech.Technology.BestNew(Data, State, t) : Data.Technology.Methods[Data.Technology.MethodIndex(method)];
        var r = Data.Recipes[me.Recipe];
        long cap = me.BatchesPerLevel;
        long m = -WageSystem.Monthly(Data, State, c, me.WagesPerLevel) - cap * Tech.Technology.ConversionPerBatch(Data, State, me);
        foreach (var i in r.Inputs)
            m -= Data.Cities[c].HasMarket[i.Good] ? Markets.BuyCost(Data, State, c, i.Good, cap * i.Quantity)
                : cap * i.Quantity * Data.Goods[i.Good].BasePriceFarthings;
        foreach (var o in r.Outputs)
        {
            long qty = cap * o.Quantity;
            // Honest books: the town takes only about a month of its offtake, less what other sellers already have waiting.
            if (Data.Economy.WorksProfitOnSales && Data.Cities[c].HasMarket[o.Good])
            {
                int ix = State.Ix(c, o.Good);
                long absorb = 4 * Math2.MaxLong(State.OfftakeAvg[ix], State.OfftakeLastWeek[ix]) - State.OnOfferTotal(ix);
                qty = Math2.MinLong(qty, Math2.MaxLong(0, absorb));
            }
            m += Data.Cities[c].HasMarket[o.Good] ? Markets.SaleRevenue(Data, State, c, o.Good, qty)
                : qty * Data.Goods[o.Good].BasePriceFarthings;
        }
        bool allowed = FirmActions.CanBuildNow(Data, State, c, bt, -1, me) && me.BuildingType == t && Tech.Technology.Buildable(Data, State, me);
        return (allowed, m);
    }

    /// <summary>The method a new works of this type would use by default now (cheapest at national prices), ADR-012.</summary>
    public string DefaultMethod(string buildingType) => Tech.Technology.BestNew(Data, State, Data.BuildingTypeIndex(buildingType)).Id;

    /// <summary>
    /// Methods a works could be re-equipped with now, with the cost and the monthly profit gain at national prices
    /// (full capacity), cheapest unit cost first. Empty for unknown ids.
    /// </summary>
    public IReadOnlyList<(string Method, long Cost, long MonthlyGain)> RetrofitOptions(long buildingId)
    {
        var b = State.Buildings.FirstOrDefault(x => x.Id == buildingId);
        if (b is null) return Array.Empty<(string, long, long)>();
        return Tech.Technology.RetrofitOptions(Data, State, b)
            .Select(m => { var (gain, cost) = Tech.Technology.RetrofitGain(Data, State, b, m); return (m.Id, cost, gain); }).ToList();
    }

    private void ApplyDueCommands()
    {
        if (_pending.Count == 0) return;
        var due = _pending.Where(p => p.cmd.Tick == State.Tick).OrderBy(p => p.seq).ToList();
        foreach (var (_, cmd) in due) { cmd.Apply(Data, State); CommandLog.Add(cmd); }
        _pending.RemoveAll(p => p.cmd.Tick == State.Tick);
    }
}
