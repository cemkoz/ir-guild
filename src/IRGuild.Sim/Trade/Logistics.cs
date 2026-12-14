using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Trade;

/// <summary>
/// ADR-027: warehouses, standing orders and paced selling.
///
/// Weekly, in order:
/// 1. <see cref="BuyOrders"/> (before production): BuyUpTo orders top their warehouse up, within their price cap.
/// 2. <see cref="WarehousePass"/> (after production, in the old Routes slot): each firm's Keep / Send / Offer orders run in
///    Priority order, each seeing only the free stock the ones above left; then works set to "sell output here" offer
///    what is still free of their outputs, at the auto-sell floor.
/// 3. <see cref="Fills"/> (after households): goods on offer sell, at most θ × last week's offtake per market, pro rata.
///
/// With <c>economy.absorptionShare</c> = 0 the pre-ADR-027 rules hold: offers sell at once (within their floor).
/// </summary>
public static class Logistics
{
    /// <summary>Paced selling is on (θ &gt; 0).</summary>
    public static bool Paced(GameData data) => data.Economy.AbsorptionShare > Fixed.Zero;

    /// <summary>Roll the weekly offtake counter (week start, before anything draws on dealers' stock).</summary>
    internal static void RollOfftake(WorldState s)
    {
        Array.Copy(s.Offtake, s.OfftakeLastWeek, s.Offtake.Length);
        // Round away from zero so a thin market's average reaches its weekly offtake (a plain /4 stuck it at 0 below 4 units a week).
        for (int i = 0; i < s.Offtake.Length; i++)
        {
            long d = s.Offtake[i] - s.OfftakeAvg[i];
            s.OfftakeAvg[i] += d >= 0 ? (d + 3) / 4 : (d - 3) / 4;
        }
        Array.Clear(s.Offtake);
    }

    /// <summary>Weekly offtake that paced selling feeds: the week's, or its moving average if that is more (a pause in the
    /// background works that use a good, e.g. weavers taking yarn, doesn't stop the market taking offers).</summary>
    public static long AbsorptionBase(WorldState s, int ix, long week) => Math2.MaxLong(week, s.OfftakeAvg[ix]);

    /// <summary>What a firm's works in a town use of a good in a week at full capacity.</summary>
    public static long WeeklyUse(GameData data, WorldState s, int firm, int city, int good)
    {
        long use = 0;
        foreach (var b in s.Buildings)
        {
            if (b.Firm != firm || b.City != city) continue;
            var m = Tech.Technology.Of(data, b);
            foreach (var i in data.Recipes[m.Recipe].Inputs)
                if (i.Good == good) use = Math2.SatAdd(use, i.Quantity * m.BatchesPerLevel * b.Level / GameClock.WeeksPerMonth);
        }
        return use;
    }

    /// <summary>Default hold-back of a works' Sell order: a month of the firm's own works' use in the town.</summary>
    public const int DefaultSellHoldWeeks = GameClock.WeeksPerMonth;

    /// <summary>Units a Sell order holds back for the firm's own works before it offers the rest.</summary>
    public static long SellHoldBack(GameData data, WorldState s, WarehouseOrder o) =>
        Math2.MaxLong(o.Amount, o.Weeks > 0 ? o.Weeks * WeeklyUse(data, s, o.Firm, o.City, o.Good) : 0);

    /// <summary>Per warehouse slot (city × good) of one firm: an enabled Sell order offers it (the works there "sell locally").</summary>
    public static bool[] SellMask(WorldState s, int firm)
    {
        var mask = new bool[s.CityCount * s.GoodCount];
        foreach (var o in s.Orders) if (o.Firm == firm && o.Kind == OrderKind.Sell && o.Enabled) mask[s.Ix(o.City, o.Good)] = true;
        return mask;
    }

    /// <summary>A works sells locally when an enabled Sell order offers any of its outputs in its town.</summary>
    public static bool SellsLocally(GameData data, WorldState s, Building b, bool[] mask)
    {
        foreach (var o in data.Recipes[Tech.Technology.Of(data, b).Recipe].Outputs) if (mask[s.Ix(b.City, o.Good)]) return true;
        return false;
    }

    /// <summary>Give a works a default Sell order (hold a month of own use, auto-sell floor) for each output its firm does not yet sell here.</summary>
    public static void EnsureSellOrders(GameData data, WorldState s, Building b)
    {
        foreach (var op in data.Recipes[Tech.Technology.Of(data, b).Recipe].Outputs)
        {
            if (!data.Cities[b.City].HasMarket[op.Good]) continue;
            var o = s.Orders.FirstOrDefault(x => x.Firm == b.Firm && x.City == b.City && x.Good == op.Good && x.Kind == OrderKind.Sell);
            if (o != null) { o.Enabled = true; continue; }
            s.Orders.Add(new WarehouseOrder
            {
                Id = s.NextEntityId++, Firm = b.Firm, City = b.City, Good = op.Good, Kind = OrderKind.Sell,
                Weeks = DefaultSellHoldWeeks, Priority = SetOrderCommand.NextPriority(s, b.Firm),
            });
        }
    }

    /// <summary>Stop selling a works' outputs in its town (its firm's Sell orders there go).</summary>
    public static void RemoveSellOrders(GameData data, WorldState s, Building b)
    {
        foreach (var op in data.Recipes[Tech.Technology.Of(data, b).Recipe].Outputs)
            s.Orders.RemoveAll(x => x.Firm == b.Firm && x.City == b.City && x.Good == op.Good && x.Kind == OrderKind.Sell);
    }

    /// <summary>Units a Keep order holds back now.</summary>
    public static long KeepAmount(GameData data, WorldState s, WarehouseOrder o) =>
        o.Weeks > 0 ? o.Weeks * WeeklyUse(data, s, o.Firm, o.City, o.Good) : o.Amount;

    // ───────────────────────── 1. Buy orders ─────────────────────────

    internal static void BuyOrders(GameData data, WorldState s)
    {
        foreach (var o in s.Orders)
        {
            if (o.Kind != OrderKind.BuyUpTo) continue;
            o.LastWeek = 0;
            o.LastRequested = 0;
            var f = s.Firms[o.Firm];
            if (!o.Enabled || f.Bankrupt || !Agencies.MayTrade(data, f, o.City))
            {
                o.LastBlocker = !o.Enabled ? OrderBlock.Disabled : f.Bankrupt ? OrderBlock.FirmBankrupt : OrderBlock.NoAgency;
                continue;
            }
            int ix = s.Ix(o.City, o.Good);
            long need = o.Amount - f.Inventory[ix];
            if (need <= 0) { o.LastBlocker = OrderBlock.AlreadyStocked; continue; }
            o.LastRequested = need;
            if (o.PriceLimit > 0) need = Markets.BuyableBelow(data, s, o.City, o.Good, need, o.PriceLimit);
            o.LastWeek = Markets.Buy(data, s, f, o.City, o.Good, need).qty;
            o.LastBlocker = o.LastWeek > 0 ? OrderBlock.None : MarketBlock(data, s, f, o.City, o.Good)
                ?? (s.Stock[ix] <= 0 ? OrderBlock.MarketEmpty : need <= 0 ? OrderBlock.PriceLimit : OrderBlock.NoCash);
        }
    }

    /// <summary>Why a firm can't trade a good in a town at all now (no market, not yet traded, no agency abroad); null if it can.</summary>
    public static OrderBlock? MarketBlock(GameData data, WorldState s, Firm f, int city, int good) =>
        !data.Cities[city].HasMarket[good] ? OrderBlock.NoMarket
        : !s.Introduced(data, good) ? OrderBlock.NotYetTraded
        : !Agencies.MayTrade(data, f, city) ? OrderBlock.NoAgency
        : null;

    // ───────────────────────── 2. Warehouse pass ─────────────────────────

    internal static void WarehousePass(GameData data, WorldState s, int week)
    {
        bool paced = Paced(data);
        foreach (var f in s.Firms)
        {
            if (f.Bankrupt) continue;
            // This firm's Keep/Offer orders and routes, in priority order (ties by id: creation order).
            var items = new List<(long prio, long id, WarehouseOrder? order, TradeRoute? route)>();
            foreach (var o in s.Orders) if (o.Firm == f.Index && o.Kind is OrderKind.Keep or OrderKind.Offer) items.Add((o.Priority, o.Id, o, null));
            foreach (var r in s.Routes) if (r.Firm == f.Index) items.Add((r.Priority, r.Id, null, r));
            var sells = new List<WarehouseOrder>();
            foreach (var o in s.Orders) if (o.Firm == f.Index && o.Kind == OrderKind.Sell) sells.Add(o);
            if (items.Count == 0 && sells.Count == 0 && !f.IsAi) continue;
            items.Sort((a, b) => a.prio != b.prio ? a.prio.CompareTo(b.prio) : a.id.CompareTo(b.id));

            // Free stock per warehouse slot: what orders above have not kept, sent or offered.
            var free = (long[])f.Inventory.Clone();
            foreach (var (_, _, o, r) in items)
            {
                if (o != null)
                {
                    o.LastWeek = 0;
                    o.LastRequested = 0;
                    if (!o.Enabled) { o.LastBlocker = OrderBlock.Disabled; continue; }
                    int ix = s.Ix(o.City, o.Good);
                    if (o.Kind == OrderKind.Keep)
                    {
                        o.LastRequested = KeepAmount(data, s, o);
                        long kept = Math2.MinLong(free[ix], o.LastRequested);
                        free[ix] -= kept;
                        o.LastWeek = kept;
                        o.LastBlocker = kept > 0 ? OrderBlock.None : OrderBlock.NothingFree;
                    }
                    else // Offer
                    {
                        long q = Math2.MaxLong(0, free[ix] - o.Amount);
                        o.LastRequested = q;
                        if (q <= 0) { o.LastBlocker = free[ix] > 0 ? OrderBlock.AllHeldBack : OrderBlock.NothingFree; continue; }
                        long offered = Offer(data, s, f, o.City, o.Good, q, o.PriceLimit);
                        free[ix] -= offered;
                        o.LastWeek = offered;
                        o.LastBlocker = offered > 0 ? OrderBlock.None : MarketBlock(data, s, f, o.City, o.Good) ?? OrderBlock.PriceLimit;
                    }
                }
                else if (r != null)
                {
                    r.SentLastWeek = 0;
                    r.ResetTry(s.Tick);
                    if (!r.Enabled) { r.LastBlocker = RouteBlock.Disabled; continue; }
                    int ix = s.Ix(r.From, r.Good);
                    long perWeek = GameClock.Slice(r.QuantityPerMonth, week, GameClock.WeeksPerMonth);
                    long want = r.Threshold < 0 ? perWeek : Math2.MaxLong(0, free[ix] - r.Threshold);
                    if (r.Threshold >= 0 && r.QuantityPerMonth > 0) want = Math2.MinLong(want, perWeek);
                    r.LastRequested = Math2.MaxLong(0, want);
                    r.LastLimitStock = free[ix];
                    long invBefore = f.Inventory[ix];
                    long sent = Ship(data, s, f, r, want, free[ix], week);
                    free[ix] = Math2.MaxLong(0, free[ix] + f.Inventory[ix] - invBefore); // + bought − shipped
                    r.SentLastWeek = sent;
                }
            }

            // Last: Sell orders (ADR-039, "sell surplus here") offer what is still free over their hold-back for the firm's own works
            // here. Unpaced, they sell in FirmSystems.WeeklySales after households instead.
            if (paced)
            {
                sells.Sort((a, b) => a.Priority != b.Priority ? a.Priority.CompareTo(b.Priority) : a.Id.CompareTo(b.Id));
                foreach (var o in sells)
                {
                    o.LastWeek = 0;
                    o.LastRequested = 0;
                    int ix = s.Ix(o.City, o.Good);
                    if (!o.Enabled || free[ix] <= 0) { o.LastBlocker = !o.Enabled ? OrderBlock.Disabled : OrderBlock.NothingFree; continue; }
                    long hold = Math2.MinLong(free[ix], SellHoldBack(data, s, o));
                    free[ix] -= hold;
                    if (free[ix] <= 0) { o.LastBlocker = OrderBlock.AllHeldBack; continue; }
                    o.LastRequested = free[ix];
                    long floor = o.PriceLimit > 0 ? o.PriceLimit : Markets.AutoSellFloor.MulRound(s.PriceFarthings[ix]);
                    long offered = Offer(data, s, f, o.City, o.Good, free[ix], floor);
                    free[ix] -= offered;
                    o.LastWeek = offered;
                    o.LastBlocker = offered > 0 ? OrderBlock.None : MarketBlock(data, s, f, o.City, o.Good) ?? OrderBlock.PriceLimit;
                }
            }
            if (f.IsAi) ClearDeadStock(data, s, f, free);
        }
    }

    /// <summary>
    /// AI housekeeping: goods an AI house holds where nothing of its own uses or ships them (a cargo that could not leave, a
    /// route closed) go on offer at any price, so they neither rot in a warehouse paying upkeep nor sit out of the accounts.
    /// </summary>
    private static void ClearDeadStock(GameData data, WorldState s, Firm f, long[] free)
    {
        for (int c = 0; c < s.CityCount; c++)
        {
            bool any = false;
            for (int g = 0; g < s.GoodCount && !any; g++) any = free[s.Ix(c, g)] > 0;
            if (!any) continue;
            long[]? yard = YardUnits(data, s, f.Index, c);
            for (int g = 0; g < s.GoodCount; g++)
            {
                int ix = s.Ix(c, g);
                if (free[ix] <= 0 || (yard != null && yard[g] > 0)) continue;
                bool shipped = false;
                foreach (var r in s.Routes) if (r.Firm == f.Index && r.Enabled && r.From == c && r.Good == g) { shipped = true; break; }
                if (shipped) continue;
                free[ix] -= Offer(data, s, f, c, g, free[ix], 0);
            }
        }
    }

    /// <summary>Move qty from a firm's free stock onto the market's offer list (paced), or sell it now within the floor (unpaced).</summary>
    internal static long Offer(GameData data, WorldState s, Firm f, int city, int good, long qty, long floor)
    {
        if (qty <= 0 || !data.Cities[city].HasMarket[good] || !s.Introduced(data, good) || !Agencies.MayTrade(data, f, city)) return 0;
        if (!Paced(data))
        {
            long q = floor > 0 ? Markets.SellableAbove(data, s, city, good, qty, floor) : qty;
            return Markets.Sell(data, s, f, city, good, q).qty;
        }
        return PutOnOffer(data, s, f, city, good, qty, floor);
    }

    /// <summary>Goods from the firm's warehouse go on offer there (they stay the firm's until a fill). The floor is the latest set.</summary>
    public static long PutOnOffer(GameData data, WorldState s, Firm f, int city, int good, long qty, long floor)
    {
        if (!data.Cities[city].HasMarket[good]) return 0;
        int ix = s.Ix(city, good);
        qty = Math2.MinLong(qty, f.Inventory[ix]);
        if (qty <= 0) return 0;
        f.Inventory[ix] -= qty;
        f.OnOffer[ix] = Math2.SatAdd(f.OnOffer[ix], qty);
        f.OfferFloor[ix] = Math2.MaxLong(0, floor);
        return qty;
    }

    /// <summary>Take goods back off offer into the warehouse.</summary>
    public static long Withdraw(WorldState s, Firm f, int city, int good, long qty)
    {
        int ix = s.Ix(city, good);
        qty = Math2.MinLong(qty, f.OnOffer[ix]);
        if (qty <= 0) return 0;
        f.OnOffer[ix] -= qty;
        f.Inventory[ix] += qty;
        return qty;
    }

    /// <summary>
    /// A Send order: buys the shortfall at origin if asked (within its price cap), then ships up to <paramref name="want"/> of the
    /// warehouse's free stock (<paramref name="free"/>), limited by the carriers' space and the firm's cash (ADR-007/008).
    /// Returns units that left the warehouse.
    /// </summary>
    private static long Ship(GameData data, WorldState s, Firm f, TradeRoute rt, long want, long free, int week)
    {
        if (want <= 0) { rt.LastBlocker = RouteBlock.NothingToSend; return 0; }
        var path = Transport.Path(data, s, rt.From, rt.To, rt.Good);
        if (!path.Reachable) { rt.LastBlocker = RouteBlock.Unreachable; return 0; }
        // chartered monopoly: private firms may not trade here yet
        if (Transport.ClosedLink(data, s, path) >= 0) { rt.LastBlocker = RouteBlock.ClosedToPrivateTrade; return 0; }
        Fixed tonnesPerUnit = data.Goods[rt.Good].WeightTonnes;
        var cut = RouteBlock.None;
        // The carriers' space is shared with everyone on the way (ADR-007): ship no more than is left this week.
        if (tonnesPerUnit > Fixed.Zero)
        {
            long space = (Fixed.FromInt(Transport.PathRemainingTonnes(data, s, path)) / tonnesPerUnit).Floor();
            rt.LastLimitSpace = Math2.MaxLong(0, space);
            if (space < want) { want = space; cut = RouteBlock.NoCarrierSpace; }
        }
        if (want <= 0) { rt.LastBlocker = RouteBlock.NoCarrierSpace; return 0; }
        long ratePerTonne = Transport.PathCostNow(data, s, path, data.Goods[rt.Good].Bulk);
        int ixFrom = s.Ix(rt.From, rt.Good);
        bool buying = rt.BuyAtOrigin && want > free;
        if (buying)
        {
            long shortfall = want - free;
            if (rt.MaxBuyPrice > 0) shortfall = Markets.BuyableBelow(data, s, rt.From, rt.Good, shortfall, rt.MaxBuyPrice);
            rt.LastBought = Markets.Buy(data, s, f, rt.From, rt.Good, shortfall).qty;
            free += rt.LastBought;
        }
        long qty = Math2.MinLong(want, Math2.MinLong(free, f.Inventory[ixFrom]));
        if (qty < want && cut == RouteBlock.None) cut = buying ? RouteBlock.BuyCapOrNoSupply : RouteBlock.NoStock;
        long CarriageFor(long q) => (tonnesPerUnit * q).MulRound(ratePerTonne);
        long carriage = CarriageFor(qty);
        bool cashCut = false;
        while (qty > 0 && carriage > Math2.MaxLong(0, f.Spendable))
        {
            qty = qty / 2;
            carriage = CarriageFor(qty);
            cashCut = true;
        }
        if (cashCut)
        {
            rt.LastLimitCash = qty;
            if (cut == RouteBlock.None) cut = RouteBlock.NoCash;
        }
        rt.LastBlocker = cut;
        if (qty <= 0) return 0;
        f.Inventory[ixFrom] -= qty;
        f.Cash -= carriage;
        Transport.Use(s, path, (tonnesPerUnit * qty).Ceiling());
        long left = qty;
        if (Management.IsManaged(data, s, rt))
        {
            // An agent beyond the family's span: salary, and a share of the goods goes astray.
            long salary = GameClock.Slice(data.Economy.ManagerSalaryPerMonthFarthings, week, GameClock.WeeksPerMonth);
            f.Cash -= salary;
            f.WagesThisMonth += salary;
            left -= Management.LossShare(data, s, rt.Firm).MulRound(left);
        }
        rt.LastSent = qty;
        rt.LastAgentLoss = qty - left;
        rt.LastDepartTick = s.Tick;
        f.AddFlow(World.Firm.Flow.Dispatched, ixFrom, qty);
        f.AddFlow(World.Firm.Flow.AgentLoss, ixFrom, qty - left);
        f.CarriageThisMonth += carriage;
        rt.ShippedThisMonth += left;
        // Marine risk (ADR-008): the cargo may be lost; insured cargoes pay a premium and recover their value.
        Fixed loss = Transport.PathLossRate(data, s, path);
        long insured = 0;
        if (rt.Insured && loss > Fixed.Zero)
        {
            insured = left * Markets.UnitValue(data, s, rt.From, rt.Good);
            long premium = (loss * data.Economy.InsuranceLoading).MulRound(insured);
            f.Cash -= premium;
            f.InsuranceThisMonth += premium;
        }
        bool lost = Transport.DrawLoss(s, loss, rt.Firm, rt.From, rt.To, rt.Good);
        s.InTransit.Add(new Shipment(s.Tick + path.LagDays, rt.To, rt.Good, left, rt.Firm, rt.SellAtDestination)
            { FromCity = rt.From, DepartTick = s.Tick, Lost = lost, InsuredValue = insured, OfferFloor = rt.OfferFloor, RouteId = rt.Id });
        return qty;
    }

    // ───────────────────────── 3. Fills ─────────────────────────

    /// <summary>
    /// Weekly fills of goods on offer: per market, A = θ × last week's offtake, shared pro rata among the firms whose floor the
    /// bid meets (largest remainder by firm index). Each fill earns the bid at the stock the price reads, and is cut so the price
    /// does not fall below that firm's floor. Then AI houses short of cash sell what is left on offer to the dealers.
    /// </summary>
    internal static void Fills(GameData data, WorldState s)
    {
        if (!Paced(data)) return;
        int n = s.Firms.Count;
        var share = new long[n];
        var rem = new long[n];
        for (int ix = 0; ix < s.Stock.Length; ix++)
        {
            long total = 0;
            foreach (var f in s.Firms) if (f.OnOffer[ix] > 0) { total = 1; break; }
            if (total == 0) continue;
            int city = ix / s.GoodCount, good = ix % s.GoodCount;
            long bid = Markets.UnitBid(data, s, city, good);
            long eligible = 0;
            foreach (var f in s.Firms)
                if (f.OnOffer[ix] > 0 && !f.Bankrupt && (f.OfferFloor[ix] <= 0 || bid >= f.OfferFloor[ix])) eligible = Math2.SatAdd(eligible, f.OnOffer[ix]);
            if (eligible <= 0) continue;
            long cap = data.Economy.AbsorptionShare.MulRound(AbsorptionBase(s, ix, s.OfftakeLastWeek[ix]));
            if (cap <= 0) continue;
            long take = Math2.MinLong(cap, eligible);
            // Pro rata with largest remainders (Int128: offers × take can pass 2^63).
            long given = 0;
            for (int i = 0; i < n; i++)
            {
                var f = s.Firms[i];
                bool ok = f.OnOffer[ix] > 0 && !f.Bankrupt && (f.OfferFloor[ix] <= 0 || bid >= f.OfferFloor[ix]);
                if (!ok) { share[i] = rem[i] = 0; continue; }
                Int128 num = (Int128)f.OnOffer[ix] * take;
                share[i] = (long)(num / eligible);
                rem[i] = (long)(num % eligible);
                given += share[i];
            }
            for (long left = take - given; left > 0; left--)
            {
                int best = -1;
                for (int i = 0; i < n; i++) if (rem[i] > 0 && (best < 0 || rem[i] > rem[best])) best = i;
                if (best < 0) break;
                share[best]++;
                rem[best] = 0;
            }
            for (int i = 0; i < n; i++) if (share[i] > 0) Fill(data, s, s.Firms[i], city, good, share[i]);
        }
        foreach (var f in s.Firms)
            if (f.IsAi && !f.Bankrupt && f.Spendable < 0)
                for (int ix = 0; ix < f.OnOffer.Length; ix++)
                    if (f.OnOffer[ix] > 0) SellNow(data, s, f, ix / s.GoodCount, ix % s.GoodCount, f.OnOffer[ix]);
    }

    /// <summary>One firm's fill: up to qty of its goods on offer pass to the dealers at the bid (never below its floor).</summary>
    private static void Fill(GameData data, WorldState s, Firm f, int city, int good, long qty)
    {
        int ix = s.Ix(city, good);
        qty = Math2.MinLong(qty, f.OnOffer[ix]);
        long floor = f.OfferFloor[ix];
        Fixed k = data.Economy.OfferPriceWeight;
        if (floor > 0 && k < Fixed.One)
        {
            // The seen stock rises by (1 − κ) × q as goods pass from the offer list to the dealers: keep the price at the floor.
            long lo = 0, hi = qty;
            while (lo < hi)
            {
                long mid = lo + (hi - lo + 1) / 2;
                long seenAfter = Markets.Seen(data, s, ix) + (Fixed.One - k).MulRound(mid);
                if (Markets.PriceAt(data, s, city, good, seenAfter) >= floor) lo = mid; else hi = mid - 1;
            }
            qty = lo;
        }
        if (qty <= 0) return;
        long revenue = Press.PressSystem.WithPremium(data, s, f, city, good, qty * Markets.UnitBid(data, s, city, good)); // ADR-030 brand premium
        f.OnOffer[ix] -= qty;
        if (f.SoldUnitsThisMonth.Length > 0) f.SoldUnitsThisMonth[ix] = Math2.SatAdd(f.SoldUnitsThisMonth[ix], qty);
        f.AddFlow(Firm.Flow.Sold, ix, qty);
        f.AddFlow(Firm.Flow.Revenue, ix, revenue);
        s.Stock[ix] = Math2.SatAdd(s.Stock[ix], qty);
        f.Cash += revenue;
        f.SalesThisMonth += revenue;
        f.MarketFeesThisMonth += Markets.WedgeFee(data, s, city, good, revenue);
    }

    /// <summary>
    /// Instant sale to the dealers (SellCommand; AI cash calls): from free stock first, then goods on offer, at the bid less the
    /// dealer discount (ADR-027). Returns (sold, revenue).
    /// </summary>
    public static (long qty, long revenue) SellNow(GameData data, WorldState s, Firm f, int city, int good, long qty)
    {
        int ix = s.Ix(city, good);
        long fromOffer = Math2.MinLong(f.OnOffer[ix], Math2.MaxLong(0, qty - f.Inventory[ix]));
        if (fromOffer > 0) Withdraw(s, f, city, good, fromOffer);
        long cashBefore = f.Cash, salesBefore = f.SalesThisMonth;
        var (sold, revenue) = Markets.Sell(data, s, f, city, good, qty);
        long discount = data.Economy.DealerDiscount.MulRound(revenue);
        long net = Press.PressSystem.WithPremium(data, s, f, city, good, revenue - discount); // ADR-030 brand premium
        if (net != revenue)
        {
            f.Cash = cashBefore + net;
            f.SalesThisMonth = salesBefore + net;
            f.AddFlow(World.Firm.Flow.Revenue, ix, net - revenue);
        }
        return (sold, net);
    }

    // ───────────────────────── Month end: warehouse upkeep ─────────────────────────

    /// <summary>Tonnes a firm holds in a town (free stock and goods on offer).</summary>
    public static long TonnesHeld(GameData data, WorldState s, Firm f, int city) => Tonnes(data, s, f, city, yard: false);

    /// <summary>
    /// Tonnes that count against the warehouse: what the firm holds in a town beyond its works' yard there. A works keeps a
    /// month of its own inputs and output in its yard at no charge (ADR-027), so storage bites on stockpiles and traders' goods.
    /// </summary>
    public static long TonnesStored(GameData data, WorldState s, Firm f, int city) => Tonnes(data, s, f, city, yard: true);

    private static long Tonnes(GameData data, WorldState s, Firm f, int city, bool yard)
    {
        long[]? free = yard ? YardUnits(data, s, f.Index, city) : null;
        Fixed t = Fixed.Zero;
        for (int g = 0; g < s.GoodCount; g++)
        {
            int ix = s.Ix(city, g);
            long q = f.Inventory[ix] + f.OnOffer[ix];
            if (free != null) q -= free[g];
            if (q > 0) t += data.Goods[g].WeightTonnes * q;
        }
        return t.Ceiling();
    }

    /// <summary>Units of each good a firm's works in a town hold in their yards: a month of inputs at capacity plus a month's output. Null when it has none there.</summary>
    public static long[]? YardUnits(GameData data, WorldState s, int firm, int city)
    {
        long[]? units = null;
        foreach (var b in s.Buildings)
        {
            if (b.Firm != firm || b.City != city) continue;
            units ??= new long[s.GoodCount];
            var m = Tech.Technology.Of(data, b);
            long batches = m.BatchesPerLevel * b.Level;
            var r = data.Recipes[m.Recipe];
            foreach (var i in r.Inputs) units[i.Good] = Math2.SatAdd(units[i.Good], i.Quantity * batches);
            foreach (var o in r.Outputs) units[o.Good] = Math2.SatAdd(units[o.Good], o.Quantity * batches);
        }
        return units;
    }

    /// <summary>
    /// Upkeep where the firm keeps a warehouse (holds goods in a town with none of its works), plus storage on tonnes held beyond
    /// the works' yards and over capacity; booked as warehousing (ADR-034), apart from carriage.
    /// </summary>
    internal static void MonthEnd(GameData data, WorldState s)
    {
        var e = data.Economy;
        if (e.WarehouseUpkeepPerMonthFarthings <= 0 && e.StoragePerTonneMonthFarthings <= 0) return;
        foreach (var f in s.Firms)
        {
            if (f.Bankrupt) continue;
            for (int c = 0; c < s.CityCount; c++)
            {
                bool holds = false;
                for (int g = 0; g < s.GoodCount && !holds; g++) holds = f.Inventory[s.Ix(c, g)] + f.OnOffer[s.Ix(c, g)] > 0;
                if (!holds) continue;
                bool works = false;
                foreach (var b in s.Buildings) if (b.Firm == f.Index && b.City == c) { works = true; break; }
                long cost = works ? 0 : e.WarehouseUpkeepPerMonthFarthings;
                long cap = f.WarehouseTonnes.Length > c ? f.WarehouseTonnes[c] : 0;
                if (e.StoragePerTonneMonthFarthings > 0)
                    cost += Math2.MaxLong(0, TonnesStored(data, s, f, c) - cap) * e.StoragePerTonneMonthFarthings;
                if (cost <= 0) continue;
                f.Cash -= cost;
                f.StorageThisMonth += cost;
            }
        }
    }
}
