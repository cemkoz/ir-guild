using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>Firm-owned production, standing trade routes, and monthly accounts/bankruptcy.</summary>
internal static class FirmSystems
{
    /// <summary>
    /// Each building pays wages and then:
    /// - if it sells its output locally (AutoSellOutputs), it only runs when a batch pays at local prices;
    ///   if its output is shipped elsewhere, it runs whenever it has inputs and cash;
    /// - with AutoBuyInputs it buys a month's inputs locally (never pushing the price up more than 40%);
    /// - with AutoSellOutputs it sells output locally (never pushing the price down more than 30%);
    ///   anything unsold stays in the firm's warehouse.
    /// ProfitLastMonth is value added at local prices: (outputs − inputs) × local price − running costs − wages.
    /// </summary>
    public static void Buildings(GameData data, WorldState s, int week)
    {
        foreach (var b in s.Buildings)
        {
            var f = s.Firms[b.Firm];
            if (f.Bankrupt) continue;
            var method = Tech.Technology.Of(data, b);
            var r = data.Recipes[method.Recipe];
            long convPerBatch = Tech.Technology.ConversionPerBatch(data, s, method);
            bool managed = Management.IsManaged(data, s, b);
            long salary = Dynasty.DynastyManagement.PaysSalary(data, s, b, managed) ? GameClock.Slice(data.Economy.ManagerSalaryPerMonthFarthings, week, GameClock.WeeksPerMonth) : 0;
            long payroll = WageSystem.Monthly(data, s, b.City, method.WagesPerLevel) * b.Level;
            if (b.PayPremiumPercent > 0) payroll += payroll * b.PayPremiumPercent / 100; // ADR-026 set_pay
            long wages = GameClock.Slice(payroll, week, GameClock.WeeksPerMonth) + salary;
            f.Cash -= wages;
            f.WagesThisMonth += wages;
            b.Book(Building.Acct.Wages, wages);

            long cap = GameClock.Slice(method.BatchesPerLevel * b.Level, week, GameClock.WeeksPerMonth);
            // The method's running cost (and any patent licence) replaces the recipe's (ADR-012).
            long margin = Markets.BatchMargin(data, s, b.City, r) + r.ConversionCostFarthings - convPerBatch;
            // Hysteresis: a running works stops below −band and an idle one restarts above +band (relighting a furnace or
            // re-manning a pit is not free), so works don't chatter on and off around break-even.
            long band = data.Economy.RunHysteresis == Fixed.Zero ? 0 : (data.Economy.RunHysteresis * UnitOutputValue(data, s, b.City, r)).Floor();
            bool runs = !b.AutoSellOutputs || (b.Status == BuildingStatus.Unprofitable ? margin > band : margin > -band);
            if (runs && b.Status == BuildingStatus.Unprofitable && data.Economy.RestartCostMonthsOfWages > Fixed.Zero)
            {
                // ADR-025: starting an idle works again costs months of its wage bill (relighting, re-manning, re-finding custom).
                long restart = data.Economy.RestartCostMonthsOfWages.MulRound(WageSystem.Monthly(data, s, b.City, method.WagesPerLevel) * b.Level);
                f.Cash -= restart;
                f.WagesThisMonth += restart;
                b.Book(Building.Acct.Wages, restart);
            }
            long inVal = 0, units = 0; // input value per batch at the prices the margin used
            foreach (var i in r.Inputs) { inVal += i.Quantity * Markets.UnitValue(data, s, b.City, i.Good); units += i.Quantity; }

            if (b.AutoBuyInputs && runs)
                foreach (var i in r.Inputs)
                {
                    long need = cap * i.Quantity - f.Inventory[s.Ix(b.City, i.Good)];
                    if (need <= 0) continue;
                    long mid = Markets.UnitValue(data, s, b.City, i.Good);
                    var (got, paid) = Markets.Buy(data, s, f, b.City, i.Good, Markets.BuyableWithin(data, s, b.City, i.Good, need, Markets.AutoBuyCeiling));
                    if (got <= 0) continue;
                    // What buying through the market cost over its middle price: the broker's commission, and the rest is the spread.
                    long fee = Markets.FeeIn(data, s, b.City, i.Good, paid, purchase: true);
                    b.Book(Building.Acct.InputUnitsBought, got);
                    b.Book(Building.Acct.Commission, fee);
                    b.Book(Building.Acct.Spread, Math2.MaxLong(0, paid - fee - got * mid));
                }

            long batches = runs ? cap : 0;
            foreach (var i in r.Inputs) batches = Math2.MinLong(batches, f.Inventory[s.Ix(b.City, i.Good)] / i.Quantity);
            if (convPerBatch > 0) batches = Math2.MinLong(batches, Math2.MaxLong(0, f.Spendable) / convPerBatch);

            b.Status = batches > 0 ? BuildingStatus.Working
                : !runs ? BuildingStatus.Unprofitable
                : f.Spendable <= 0 ? BuildingStatus.NoCash
                : BuildingStatus.NoInputs;

            if (batches > 0)
            {
                foreach (var i in r.Inputs) f.Inventory[s.Ix(b.City, i.Good)] -= batches * i.Quantity;
                // Share of output not delivered: agency loss (ADR-005, with appointees), then know-how (Dynasty.Productivity).
                Fixed loss = Fixed.One - (Fixed.One - Dynasty.DynastyManagement.BuildingLoss(data, s, b, managed))
                    * Dynasty.Productivity.KnowHowFactor(data, s, b, managed);
                foreach (var o in r.Outputs)
                {
                    long made = batches * o.Quantity;
                    f.Inventory[s.Ix(b.City, o.Good)] += made - loss.MulRound(made);
                    s.Produced[s.Ix(b.City, o.Good)] = Math2.SatAdd(s.Produced[s.Ix(b.City, o.Good)], made - loss.MulRound(made));
                }
                if (loss > Fixed.Zero) margin -= (loss * UnitOutputValue(data, s, b.City, r)).Floor();
                long conv = batches * convPerBatch;
                f.Cash -= conv;
                f.ProductionCostsThisMonth += conv;
                // Sales − inputs − running − wages = the works' profit (value added at local prices, as ProfitThisMonth).
                b.Book(Building.Acct.Sales, batches * (margin + inVal + convPerBatch));
                b.Book(Building.Acct.Inputs, batches * inVal);
                b.Book(Building.Acct.Running, conv);
                b.Book(Building.Acct.InputUnitsUsed, batches * units);
            }
            b.BatchesThisMonth += batches;
            b.ProfitThisMonth += batches * margin - wages;
        }
    }

    private static Fixed UnitOutputValue(GameData data, WorldState s, int city, Recipe r)
    {
        long v = 0;
        foreach (var o in r.Outputs) v += o.Quantity * Markets.UnitValue(data, s, city, o.Good);
        return Fixed.FromInt(v);
    }

    /// <summary>
    /// Weekly, after production and shipping: works set to sell locally sell the week's output in one sale
    /// (never pushing the price down more than AutoSellFloor). One sale per firm, town and good, in canonical order.
    /// Weekly rather than daily so markets and treasuries move once a week, with production (Cem, 2026-12-13; ADR-004).
    /// </summary>
    public static void WeeklySales(GameData data, WorldState s)
    {
        foreach (var f in s.Firms)
        {
            if (f.Bankrupt) continue;
            bool[]? sells = null;
            foreach (var b in s.Buildings)
            {
                if (b.Firm != f.Index || !b.AutoSellOutputs) continue;
                sells ??= new bool[f.Inventory.Length];
                foreach (var o in data.Recipes[Tech.Technology.Of(data, b).Recipe].Outputs) sells[s.Ix(b.City, o.Good)] = true;
            }
            if (sells is null) continue;
            for (int ix = 0; ix < sells.Length; ix++)
            {
                if (!sells[ix] || f.Inventory[ix] <= 0) continue;
                int city = ix / s.GoodCount, good = ix % s.GoodCount;
                Markets.Sell(data, s, f, city, good, Markets.SellableWithin(data, s, city, good, f.Inventory[ix], Markets.AutoSellFloor));
            }
        }
    }

    /// <summary>Standing routes ship from the firm's warehouse at origin to its warehouse at destination.</summary>
    public static void Routes(GameData data, WorldState s, int week)
    {
        foreach (var rt in s.Routes)
        {
            var f = s.Firms[rt.Firm];
            if (f.Bankrupt) continue;
            long perWeek = GameClock.Slice(rt.QuantityPerMonth, week, GameClock.WeeksPerMonth);
            var path = Transport.Path(data, s, rt.From, rt.To, rt.Good);
            if (!path.Reachable) continue;
            if (Transport.ClosedLink(data, s, path) >= 0) continue; // chartered monopoly: private firms may not trade here yet
            Fixed tonnesPerUnit = data.Goods[rt.Good].WeightTonnes;
            // The carriers' space is shared with everyone on the way (ADR-007): ship no more than is left this week.
            if (tonnesPerUnit > Fixed.Zero)
                perWeek = Math2.MinLong(perWeek, (Fixed.FromInt(Transport.PathRemainingTonnes(data, s, path)) / tonnesPerUnit).Floor());
            if (perWeek <= 0) continue;
            long ratePerTonne = Transport.PathCostNow(data, s, path, data.Goods[rt.Good].Bulk);
            int ixFrom = s.Ix(rt.From, rt.Good);
            if (rt.BuyAtOrigin)
            {
                long shortfall = perWeek - f.Inventory[ixFrom];
                if (shortfall > 0) Markets.Buy(data, s, f, rt.From, rt.Good, shortfall);
            }
            long qty = Math2.MinLong(perWeek, f.Inventory[ixFrom]);
            long CarriageFor(long q) => (tonnesPerUnit * q).MulRound(ratePerTonne);
            long carriage = CarriageFor(qty);
            while (qty > 0 && carriage > Math2.MaxLong(0, f.Spendable))
            {
                qty = qty / 2;
                carriage = CarriageFor(qty);
            }
            if (qty <= 0) continue;
            f.Inventory[ixFrom] -= qty;
            f.Cash -= carriage;
            Transport.Use(s, path, (tonnesPerUnit * qty).Ceiling());
            if (Management.IsManaged(data, s, rt))
            {
                // An agent beyond the family's span: salary, and a share of the goods goes astray.
                long salary = GameClock.Slice(data.Economy.ManagerSalaryPerMonthFarthings, week, GameClock.WeeksPerMonth);
                f.Cash -= salary;
                f.WagesThisMonth += salary;
                qty -= Management.LossShare(data, s, rt.Firm).MulRound(qty);
            }
            f.CarriageThisMonth += carriage;
            rt.ShippedThisMonth += qty;
            // Marine risk (ADR-008): the cargo may be lost; insured cargoes pay a premium and recover their value.
            Fixed loss = Transport.PathLossRate(data, s, path);
            long insured = 0;
            if (rt.Insured && loss > Fixed.Zero)
            {
                insured = qty * Markets.UnitValue(data, s, rt.From, rt.Good);
                long premium = (loss * data.Economy.InsuranceLoading).MulRound(insured);
                f.Cash -= premium;
                f.InsuranceThisMonth += premium;
            }
            bool lost = Transport.DrawLoss(s, loss, rt.Firm, rt.From, rt.To, rt.Good);
            s.InTransit.Add(new Shipment(s.Tick + path.LagDays, rt.To, rt.Good, qty, rt.Firm, rt.SellAtDestination)
                { FromCity = rt.From, DepartTick = s.Tick, Lost = lost, InsuredValue = insured });
        }
    }

    /// <summary>Value of each firm's stock (warehouses and own goods on the road) at local prices; null when the carry charge is off.</summary>
    private static long[]? StockCarried(GameData data, WorldState s)
    {
        if (data.Economy.StockCarryShareOfBankRate == Fixed.Zero) return null;
        var v = new long[s.Firms.Count];
        foreach (var f in s.Firms)
        {
            if (f.Bankrupt) continue;
            for (int ix = 0; ix < f.Inventory.Length; ix++)
                if (f.Inventory[ix] > 0)
                    v[f.Index] = Math2.SatAdd(v[f.Index], f.Inventory[ix] * Markets.UnitValue(data, s, ix / s.GoodCount, ix % s.GoodCount));
        }
        foreach (var sh in s.InTransit)
            if (sh.Firm >= 0 && !s.Firms[sh.Firm].Bankrupt)
                v[sh.Firm] = Math2.SatAdd(v[sh.Firm], sh.Quantity * Markets.UnitValue(data, s, sh.ToCity, sh.Good));
        return v;
    }

    /// <summary>Close the month: record profit and bankrupt firms that stay in debt too long.</summary>
    public static void Accounts(GameData data, WorldState s)
    {
        foreach (var b in s.Buildings)
        {
            b.BatchesLastMonth = b.BatchesThisMonth;
            b.ProfitLastMonth = b.ProfitThisMonth;
            b.ProfitTrend += (b.ProfitLastMonth - b.ProfitTrend) / 6;
            b.CloseMonth(b.ProfitLastMonth);
            b.BatchesThisMonth = b.ProfitThisMonth = 0;
        }
        foreach (var r in s.Routes) { r.ShippedLastMonth = r.ShippedThisMonth; r.ShippedThisMonth = 0; }
        long[]? carried = StockCarried(data, s);
        foreach (var f in s.Firms)
        {
            if (f.Bankrupt) continue;
            if (carried is not null && carried[f.Index] > 0)
            {
                // ADR-025: stock in warehouses and on the road ties up working capital, financed at the bank rate.
                Fixed rate = (data.Credit is { } cd ? cd.BankRate(s.Year(data)) : data.Economy.CreditInterestAnnual) * data.Economy.StockCarryShareOfBankRate;
                long carry = (rate / Fixed.FromInt(12)).MulRound(carried[f.Index]);
                f.Cash -= carry;
                f.InterestThisMonth += carry;
            }
            // Interest, fees, partners' shares and contracts falling due (ADR-014; the ADR-006 line without lenders.json).
            CreditSystem.FirmMonthEnd(data, s, f);
            Trade.Agencies.Upkeep(data, f);
            f.CloseMonth();
            f.CreditLimit = Credit.Limit(data, s, f);
            f.MonthsInDebt = f.Cash < -f.CreditLimit ? f.MonthsInDebt + 1 : 0;
            if (f.MonthsInDebt == 1 && f.IsPlayer)
                s.Log(f.Index, $"Your firm is beyond its credit line. Get back within it in {data.Scenario.BankruptcyMonths} months or face bankruptcy.");
            CreditSystem.AfterDistress(data, s, f);
            if (f.MonthsInDebt >= data.Scenario.BankruptcyMonths)
            {
                CreditSystem.OnBankrupt(data, s, f);
                f.Bankrupt = true;
                s.Buildings.RemoveAll(b => b.Firm == f.Index);
                s.Routes.RemoveAll(r => r.Firm == f.Index);
                s.Log(f.Index, $"{f.Name} has been declared bankrupt. Its works are sold to pay creditors.");
            }
        }
    }
}
