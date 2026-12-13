using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>
/// Phase 0 economy. Each system is a pure function of (data, state) that mutates state in a
/// fixed order. All quantities are integers; all non-integer factors are Fixed.
/// Calibration values are placeholders (see data/game/*.json "calibration" fields).
/// </summary>
internal static class EconomySystems
{
    private static readonly Fixed ResponseFloor = Fixed.FromDecimal(0.1m);
    private static readonly Fixed ResponseCeiling = Fixed.FromInt(10);
    private static readonly Fixed ShockFloor = Fixed.FromDecimal(0.2m);
    private static readonly Fixed ShockCeiling = Fixed.FromInt(2);

    private static readonly Fixed TrendRateLimit = Fixed.FromDecimal(0.4m);

    /// <summary>
    /// 1 January: draw the year's trend rates and supply (harvest) shocks, one draw each per year in canonical order.
    /// Nothing lands on the day (Cem, 2026-12-13: no January jump): <see cref="Monthly"/> compounds trends and population a
    /// twelfth at a time and phases the harvest in over August–October. <paramref name="immediate"/> sets the shock at once
    /// (the pre-1770 burn-in, which settles prices under 1770's harvest).
    /// </summary>
    public static void Annual(GameData data, WorldState s, bool immediate = false)
    {
        int year = s.Year(data);
        foreach (var t in data.Trends)
        {
            Fixed z = s.TrendRng[t.Index].NextStandardNormalApprox(); // always one draw per trend per year
            bool active = year >= t.StartYear && year <= t.EndYear;
            s.TrendRate[t.Index] = active ? Fixed.Clamp(t.MeanAnnualGrowth + t.AnnualSd * z, -TrendRateLimit, TrendRateLimit) : Fixed.Zero;
        }
        for (int c = 0; c < s.CityCount; c++)
        {
            var city = data.Cities[c];
            // A new good (ADR-019) opens with its markets at their reference stock, as the 1770 goods did.
            for (int g = 0; g < s.GoodCount; g++)
                if (data.Goods[g].FromYear == year)
                {
                    s.IntroPopulation[s.Ix(c, g)] = s.Population[c]; // growth of this good's trade counts from now (ADR-020)
                    if (city.HasMarket[g]) s.Stock[s.Ix(c, g)] = Markets.TargetStock(data, s, c, g);
                }
            // Draw a shock for every good in canonical order (even with no endowment) so that adding
            // an endowment in data never shifts the random stream for other cities or goods.
            for (int g = 0; g < s.GoodCount; g++)
            {
                Fixed z = s.ShockRng.NextStandardNormalApprox();
                Fixed sd = Fixed.Zero;
                foreach (var e in city.Endowments) if (e.Good == g) sd = e.AnnualShockSd;
                int ix = s.Ix(c, g);
                s.SupplyShockNext[ix] = Fixed.Clamp(Fixed.One + sd * z, ShockFloor, ShockCeiling);
                if (immediate) s.SupplyShock[ix] = s.SupplyShockNext[ix];
            }
        }
    }

    /// <summary>Month 0 = January.</summary>
    public const int HarvestFirstMonth = 7, HarvestLastMonth = 9; // August–October

    /// <summary>
    /// First day of each month: a twelfth of each active trend's annual rate and of each town's population growth, and in
    /// August–October a third (then a half, then the rest) of the way from last year's harvest to this year's.
    /// </summary>
    public static void Monthly(GameData data, WorldState s)
    {
        int year = s.Year(data);
        foreach (var t in data.Trends)
        {
            if (year < t.StartYear || year > t.EndYear) continue;
            Fixed step = Fixed.One + s.TrendRate[t.Index] / Fixed.FromInt(12);
            s.TrendLevel[t.Index] = s.TrendLevel[t.Index] * step;
            var levels = t.IsSupply ? s.SupplyTrend : s.DemandTrend;
            for (int c = 0; c < s.CityCount; c++)
                if (t.AppliesTo(c)) levels[s.Ix(c, t.Good)] = levels[s.Ix(c, t.Good)] * step;
        }
        for (int c = 0; c < s.CityCount; c++)
            if (!TownSystem.Grows(data, c)) // towns in towns.json grow from what is built in them (ADR-026)
                s.Population[c] += (data.Cities[c].AnnualPopulationGrowth / Fixed.FromInt(12)).MulRound(s.Population[c]);
        int m = s.Month;
        if (m >= HarvestFirstMonth && m <= HarvestLastMonth)
        {
            Fixed left = Fixed.FromInt(HarvestLastMonth - m + 1);
            for (int i = 0; i < s.SupplyShock.Length; i++)
                s.SupplyShock[i] = s.SupplyShock[i] + (s.SupplyShockNext[i] - s.SupplyShock[i]) / left;
        }
    }

    public static void Arrivals(GameData data, WorldState s)
    {
        int write = 0;
        var arrived = new List<Shipment>();
        for (int i = 0; i < s.InTransit.Count; i++)
        {
            var sh = s.InTransit[i];
            if (sh.ArrivalTick <= s.Tick) arrived.Add(sh);
            else s.InTransit[write++] = sh;
        }
        s.InTransit.RemoveRange(write, s.InTransit.Count - write);
        foreach (var sh in arrived)
        {
            int ix = s.Ix(sh.ToCity, sh.Good);
            if (sh.Lost)
            {
                if (sh.Firm < 0) continue;
                var owner = s.Firms[sh.Firm];
                if (sh.InsuredValue > 0 && !owner.Bankrupt) { owner.Cash += sh.InsuredValue; owner.InsuranceThisMonth -= sh.InsuredValue; }
                if (owner.IsPlayer)
                    s.Log(sh.Firm, $"Your cargo of {sh.Quantity} {data.Goods[sh.Good].Unit} {data.Goods[sh.Good].Name.ToLowerInvariant()} bound for {data.Cities[sh.ToCity].Name} was lost at sea."
                        + (sh.InsuredValue > 0 ? $" The underwriters pay {Money.Format(sh.InsuredValue)}." : " It was not insured."));
                continue;
            }
            if (sh.Firm < 0) { s.Stock[ix] = Math2.SatAdd(s.Stock[ix], sh.Quantity); continue; }
            var firm = s.Firms[sh.Firm];
            firm.Inventory[ix] += sh.Quantity;
            if (sh.SellOnArrival && !firm.Bankrupt)
            {
                // ADR-027: with paced selling the cargo goes on offer there (sold weekly at the market's pace); else it sells at once.
                if (IRGuild.Sim.Trade.Logistics.Paced(data)) IRGuild.Sim.Trade.Logistics.PutOnOffer(data, s, firm, sh.ToCity, sh.Good, sh.Quantity, sh.OfferFloor);
                else Markets.Sell(data, s, firm, sh.ToCity, sh.Good, sh.Quantity);
            }
        }
    }

    /// <summary>Raw-material output from the hinterland: base × growth × shock × (p/p̄)^ε_s.</summary>
    public static void Endowments(GameData data, WorldState s, int week)
    {
        for (int c = 0; c < s.CityCount; c++)
        {
            foreach (var e in data.Cities[c].Endowments)
            {
                if (!s.Introduced(data, e.Good)) continue;
                int ix = s.Ix(c, e.Good);
                Fixed growth = s.GrowthFactor(data, c, e.Good);
                Fixed relPrice = Fixed.Ratio(s.PriceFarthings[ix], data.Goods[e.Good].BasePriceFarthings);
                Fixed response = Fixed.Clamp(FixedMath.Pow(relPrice, e.SupplyElasticity), ResponseFloor, ResponseCeiling);
                // Hinterland technique (ADR-012): e.g. steam winding raises a coalfield's output, drainage a county's yields.
                Fixed tech = Tech.Technology.OutputFactor(data, s, data.Technology.TypeOfGood[e.Good], c);
                Fixed factor = growth * s.SupplyShock[ix] * response * s.SupplyTrend[ix] * tech * BoomSystem.Factor(s, ix);
                long made = GameClock.Slice(factor.MulRound(e.BaseOutputPerMonth), week, GameClock.WeeksPerMonth);
                s.Stock[ix] = Math2.SatAdd(s.Stock[ix], made);
                s.Produced[ix] = Math2.SatAdd(s.Produced[ix], made);
            }
        }
    }

    /// <summary>Workshops convert inputs to outputs when it pays at local prices.</summary>
    public static void Industries(GameData data, WorldState s, int week)
    {
        for (int c = 0; c < s.CityCount; c++)
        {
            foreach (var ind in data.Cities[c].Industries)
            {
                var r = data.Recipes[ind.Recipe];
                if (!s.Introduced(data, r.Outputs[0].Good)) continue;
                Fixed growth = s.GrowthFactor(data, c, r.Outputs[0].Good);
                int type = data.Technology.TypeOfRecipe[ind.Recipe];
                Fixed outFactor = type >= 0 ? Tech.Technology.OutputFactor(data, s, type, c) : Fixed.One;
                // Secular supply trends of the main output scale background industry too (workforce and capital; technique is in outFactor).
                // Busts (ADR-021) scale the town's background capacity in its main output down.
                Fixed trend = s.SupplyTrend[s.Ix(c, r.Outputs[0].Good)] * BoomSystem.Factor(s, s.Ix(c, r.Outputs[0].Good));
                RunBackground(data, s, c, ind.Recipe, (growth * trend * outFactor).MulRound(ind.BatchesPerMonth), week, data.Economy.BackgroundCostMultiplier);
            }
        }
    }

    /// <summary>Entrants drawn in by booms (ADR-021): extra output of a town × good, run like a background workshop (same recipe,
    /// inputs bought from the town's market) at the entrants' cost, so a boom also bids up its inputs.</summary>
    public static void BoomEntrants(GameData data, WorldState s, int week)
    {
        var bd = data.Booms;
        if (bd is null || !s.Booms.Enabled) return;
        for (int ix = 0; ix < s.Booms.Extra.Length; ix++)
        {
            long extra = s.Booms.Extra[ix];
            int rec = bd.EntrantRecipe[ix];
            if (extra <= 0 || rec < 0) continue;
            int c = ix / s.GoodCount;
            var r = data.Recipes[rec];
            if (!s.Introduced(data, r.Outputs[0].Good)) continue;
            RunBackground(data, s, c, rec, extra / Math2.MaxLong(1, r.Outputs[0].Quantity), week, bd.EntrantCostMultiplier);
        }
    }

    /// <summary>One week of a background workshop running recipe <paramref name="recipe"/> in town c, up to its monthly batches,
    /// when it pays at local prices and while inputs last.</summary>
    private static void RunBackground(GameData data, WorldState s, int c, int recipe, long batchesPerMonth, int week, Fixed costMultiplier)
    {
        var r = data.Recipes[recipe];
        // Technique (ADR-012): the national mix of methods sets running cost and input use (1 abroad).
        int type = data.Technology.TypeOfRecipe[recipe];
        Fixed costFactor = type >= 0 ? Tech.Technology.CostFactor(data, s, type, c) : Fixed.One;
        // Input goods: the union over the type's methods (ADR-018); a recipe with no works type uses its own.
        int[] inGoods = type >= 0 ? data.Technology.InputGoods[type] : r.Inputs.Select(q => q.Good).ToArray();
        var perBatch = new Fixed[inGoods.Length];
        for (int k = 0; k < inGoods.Length; k++)
            perBatch[k] = type >= 0 ? Tech.Technology.InputPerBatch(data, s, type, c, k) : Fixed.FromInt(r.Inputs[k].Quantity);
        // Background producers (putting-out system) are less efficient than a firm's manufactory; boom entrants are new capital
        // and run nearer a firm's cost (booms.json entrantCostMultiplier).
        long margin = -(costMultiplier * costFactor * WageSystem.BackgroundCostFactor(data, s, c)).MulRound(r.ConversionCostFarthings);
        foreach (var o in r.Outputs) margin += o.Quantity * s.PriceFarthings[s.Ix(c, o.Good)];
        for (int k = 0; k < inGoods.Length; k++) margin -= perBatch[k].MulRound(s.PriceFarthings[s.Ix(c, inGoods[k])]);
        if (margin <= 0) return;

        long batches = GameClock.Slice(batchesPerMonth, week, GameClock.WeeksPerMonth);
        for (int k = 0; k < inGoods.Length; k++)
            if (perBatch[k] > Fixed.Zero)
                batches = Math2.MinLong(batches, (long)(((Int128)s.Stock[s.Ix(c, inGoods[k])] << 32) / perBatch[k].Raw));
        if (batches <= 0) return;
        for (int k = 0; k < inGoods.Length; k++)
        {
            long used = perBatch[k].MulRound(batches);
            s.Stock[s.Ix(c, inGoods[k])] -= used;
            s.Offtake[s.Ix(c, inGoods[k])] = Math2.SatAdd(s.Offtake[s.Ix(c, inGoods[k])], used);
        }
        foreach (var o in r.Outputs)
        {
            s.Stock[s.Ix(c, o.Good)] = Math2.SatAdd(s.Stock[s.Ix(c, o.Good)], batches * o.Quantity);
            s.Produced[s.Ix(c, o.Good)] = Math2.SatAdd(s.Produced[s.Ix(c, o.Good)], batches * o.Quantity);
        }
    }

    /// <summary>Household consumption, weekly: pop/1000 × base × (p̄/p)^ε_d, limited by stock.</summary>
    public static void Households(GameData data, WorldState s, int week)
    {
        for (int c = 0; c < s.CityCount; c++)
        {
            for (int g = 0; g < s.GoodCount; g++)
            {
                var good = data.Goods[g];
                if (good.HouseholdDemandPer1000PerMonth == Fixed.Zero || !data.Cities[c].HasMarket[g] || !s.Introduced(data, g)) continue;
                int ix = s.Ix(c, g);
                Fixed relPrice = Fixed.Ratio(good.BasePriceFarthings, s.PriceFarthings[ix]);
                Fixed response = Fixed.Clamp(FixedMath.Pow(relPrice, good.DemandElasticity), ResponseFloor, ResponseCeiling);
                long demand = GameClock.Slice((response * s.DemandTrend[ix]).MulRound(good.HouseholdDemandPer1000PerMonth.MulRound(s.Population[c]) / 1000), week, GameClock.WeeksPerMonth);
                long consumed = Math2.MinLong(demand, s.Stock[ix]);
                s.Stock[ix] -= consumed;
                s.Offtake[ix] = Math2.SatAdd(s.Offtake[ix], demand); // demand wanted, met or not: what paced selling can feed (ADR-027)
                s.UnmetDemandUnits += demand - consumed;
            }
        }
    }

    /// <summary>
    /// Arbitrage carriers: on each link and direction, ship goods whose destination price exceeds
    /// origin price + carriage (at this week's congestion) by the minimum margin. Link capacity is shared, best margin first.
    /// </summary>
    public static void Trade(GameData data, WorldState s, int week)
    {
        var candidates = new List<(long marginPermille, int good)>(s.GoodCount);
        // Goods already on the way to each market (all carriers), so traders don't pile into the same gap.
        var incoming = new long[s.Stock.Length];
        foreach (var sh in s.InTransit) if (sh.Firm < 0) incoming[s.Ix(sh.ToCity, sh.Good)] = Math2.SatAdd(incoming[s.Ix(sh.ToCity, sh.Good)], sh.Quantity);
        // News (ADR-023): this week's stocks go into the ring; a carrier sees a far market as it was when the last ship
        // or packet left it, until the telegraph or a cable joins the two ends.
        int cells = s.Stock.Length;
        Array.Copy(s.Stock, 0, s.StockHistory, (int)(s.NewsWeek % WorldState.NewsWeeks) * cells, cells);
        foreach (var link in data.Links)
        {
            int newsWeeks = (int)Math2.MinLong(Transport.NewsLagWeeks(data, s, link.Index), s.NewsWeek);
            int newsSlot = (int)((s.NewsWeek - newsWeeks) % WorldState.NewsWeeks) * cells;
            for (int dir = 0; dir < 2; dir++)
            {
                int from = dir == 0 ? link.CityA : link.CityB;
                int to = dir == 0 ? link.CityB : link.CityA;
                candidates.Clear();
                for (int g = 0; g < s.GoodCount; g++)
                {
                    if (!data.Cities[from].HasMarket[g] || !data.Cities[to].HasMarket[g]) continue;
                    if (!data.Goods[g].Tradable || !s.Introduced(data, g)) continue;
                    // Carriers price off stocks (what a trade would actually pay), counting goods already afloat
                    // to the destination as if landed, so weekly shipments don't overshoot slow posted prices.
                    long pFrom = Markets.PriceAt(data, s, from, g, s.Stock[s.Ix(from, g)]);
                    long pTo = Markets.PriceAt(data, s, to, g, Math2.SatAdd(s.StockHistory[newsSlot + s.Ix(to, g)], incoming[s.Ix(to, g)]));
                    long carriage = data.Goods[g].WeightTonnes.MulRound(Transport.CostNow(data, s, link.Index, data.Goods[g].Bulk));
                    long net = pTo - pFrom - carriage;
                    // Carriers price in the risk of losing the cargo on the passage (ADR-008).
                    long minNet = (data.Economy.MinArbitrageMargin + Transport.Era(data, s, link.Index).LossRate).MulRound(pFrom);
                    // Signed: a gap below the carriers' margin winds the standing flow down.
                    candidates.Add(((net - minNet) * 1000 / Math2.MaxLong(1, pTo), g));
                }
                candidates.Sort((x, y) => x.marginPermille != y.marginPermille
                    ? y.marginPermille.CompareTo(x.marginPermille)
                    : x.good.CompareTo(y.good));

                foreach (var (excessPermille, g) in candidates)
                {
                    // Link capacity is shared by all carriers and firms, both directions (ADR-007).
                    long remaining = Transport.RemainingTonnes(data, s, link.Index);
                    int ixFrom = s.Ix(from, g), ixTo = s.Ix(to, g);
                    int flowIx = (link.Index * 2 + dir) * s.GoodCount + g;
                    Fixed weight = data.Goods[g].WeightTonnes;
                    long fits = weight > Fixed.Zero ? (Fixed.FromInt(remaining) / weight).Floor() : long.MaxValue;
                    // Gap-closing volume (ADR-005). With p = p̄(T/S)^η, moving q lowers ln p_to by ≈ ηq/S_to and raises
                    // ln p_from by ≈ ηq/S_from, so the excess margin x closes at q* = x·H/η, H = S_from·S_to/(S_from+S_to).
                    // Carriers keep a standing weekly flow and adjust it by TraderShareOfStockPerMonth × q* each week (a PI
                    // controller): the flow settles where the gap is carriage + margin, with no standing error even when
                    // the destination consumes steadily during a long voyage. Goods afloat count as landed.
                    // A stocked-out destination sits on the price ceiling, where the local slope says nothing; floor its
                    // stock at a tenth of normal so the controller still responds to a famine (else the gain collapses to 0).
                    long sFrom = Math2.MaxLong(1, s.Stock[ixFrom]);
                    long sTo = Math2.MaxLong(Math2.MaxLong(1, Markets.TargetStock(data, s, to, g) / 10), Math2.SatAdd(s.StockHistory[newsSlot + ixTo], incoming[ixTo]));
                    long harmonic = (long)((Int128)sFrom * sTo / (sFrom + sTo));
                    Fixed perWeek = data.Economy.TraderShareOfStockPerMonth;
                    long qStar = (Fixed.Ratio(excessPermille, 1000) / data.Economy.PriceFlexibility).MulRound(harmonic);
                    long desired = Math2.MaxLong(0, s.CarrierFlow[flowIx] + perWeek.MulRound(qStar));
                    long qty = Math2.MaxLong(0, Math2.MinLong(Math2.MinLong(desired, fits), s.Stock[ixFrom] / 2));
                    s.CarrierFlow[flowIx] = qty;
                    if (qty <= 0) continue;
                    incoming[ixTo] += qty;
                    s.Stock[ixFrom] -= qty;
                    s.Offtake[ixFrom] = Math2.SatAdd(s.Offtake[ixFrom], qty);
                    s.LinkTonnesThisWeek[link.Index] += (weight * qty).Ceiling();
                    long lag = Transport.Era(data, s, link.Index).LagDays;
                    bool lost = Transport.DrawLoss(s, Transport.Era(data, s, link.Index).LossRate, -1, from, to, g);
                    s.InTransit.Add(new Shipment(s.Tick + lag, to, g, qty) { FromCity = from, DepartTick = s.Tick, Lost = lost });
                }
            }
        }
        s.NewsWeek++;
    }

    /// <summary>Iso-elastic stock pricing: p = p̄ (S*/S)^η, clamped to [floor·p̄, ceiling·p̄].</summary>
    /// <summary>
    /// Monthly: a share of each market's stock above its target is lost (ADR-016). Without it, supply trends that
    /// outrun demand pile up stock without bound (hundreds of millions of units by 1914) and overflow sums.
    /// </summary>
    public static void Overhang(GameData data, WorldState s)
    {
        for (int c = 0; c < s.CityCount; c++)
            for (int g = 0; g < s.GoodCount; g++)
            {
                if (!data.Cities[c].HasMarket[g] || !s.Introduced(data, g)) continue; // nothing spoils in a market not yet open
                int ix = s.Ix(c, g);
                long excess = s.Stock[ix] - Markets.TargetStock(data, s, c, g);
                if (excess <= 0) continue;
                s.Stock[ix] -= data.Goods[g].OverhangLossPerMonth.MulRound(excess);
            }
    }

    public static void Prices(GameData data, WorldState s, bool immediate = false)
    {
        for (int c = 0; c < s.CityCount; c++)
            for (int g = 0; g < s.GoodCount; g++)
            {
                if (!data.Cities[c].HasMarket[g] || !s.Introduced(data, g)) continue; // no market (yet): price stays at reference
                int ix = s.Ix(c, g);
                long target = Markets.PriceAt(data, s, c, g, Markets.Seen(data, s, ix), out bool clamped);
                if (clamped) s.PriceClampHits++;
                // Posted prices close only part of the gap each month: merchants revise slowly (ADR-004).
                long old = s.PriceFarthings[ix];
                s.PriceFarthings[ix] = immediate ? target : old + data.Economy.PriceAdjustmentPerMonth.MulRound(target - old);
            }
    }
}
