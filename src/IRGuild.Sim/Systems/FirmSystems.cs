using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>Firm-owned production, standing trade routes, and monthly accounts/bankruptcy.</summary>
internal static class FirmSystems
{
    /// <summary>
    /// Each building pays wages and then:
    /// - if it sells its output locally (a Sell order offers it, ADR-039), it only runs when a batch pays at local prices;
    ///   if its output is shipped elsewhere, it runs whenever it has inputs and cash;
    /// - with AutoBuyInputs it buys a month's inputs locally (never pushing the price up more than 40%);
    /// - selling is the warehouse's Sell orders' (Trade.Logistics), which hold back the firm's own works' use first;
    ///   auto-buy takes the firm's own goods back off offer before it buys through a broker.
    /// ProfitLastMonth is value added at local prices: (outputs − inputs) × local price − running costs − wages.
    /// </summary>
    public static void Buildings(GameData data, WorldState s, int week)
    {
        Dynasty.Experience.PaySalaries(data, s, week); // ADR-036 hired expert managers
        int maxInputs = 0;
        foreach (var rc in data.Recipes) maxInputs = Math2.MaxInt(maxInputs, rc.Inputs.Length);
        Span<long> boughtNow = stackalloc long[maxInputs];
        var sellMasks = new bool[s.Firms.Count][];
        foreach (var b in s.Buildings)
        {
            var f = s.Firms[b.Firm];
            if (f.Bankrupt) continue;
            var method = Tech.Technology.Of(data, b);
            var r = data.Recipes[method.Recipe];
            long convPerBatch = Tech.Technology.ConversionPerBatch(data, s, method);
            bool managed = Management.IsManaged(data, s, b);
            long salary = Dynasty.DynastyManagement.PaysSalary(data, s, b, managed) ? GameClock.Slice(data.Economy.ManagerSalaryPerMonthFarthings, week, GameClock.WeeksPerMonth) : 0;
            // ADR-029: a player's works runs at the staffing the player sets; the AI decides for itself below.
            bool handStaffed = !f.IsAi;
            bool sellsHere = Trade.Logistics.SellsLocally(data, s, b, sellMasks[b.Firm] ??= Trade.Logistics.SellMask(s, b.Firm));
            int staff = handStaffed ? b.StaffPercent : 100;
            long payroll = WageSystem.Monthly(data, s, b.City, method.WagesPerLevel) * b.Level * staff / 100;
            if (b.PayPremiumPercent > 0) payroll += payroll * b.PayPremiumPercent / 100; // ADR-026 set_pay
            payroll = InstitutionSystem.WageFactor(data, s, b.City).MulRound(payroll); // ADR-028 mechanics' institute
            long wages = GameClock.Slice(payroll, week, GameClock.WeeksPerMonth) + salary;
            f.Cash -= wages;
            f.WagesThisMonth += wages;
            b.Book(Building.Acct.Wages, wages);

            long cap = GameClock.Slice(method.BatchesPerLevel * b.Level * staff / 100, week, GameClock.WeeksPerMonth);
            // The method's running cost (and any patent licence) replaces the recipe's (ADR-012).
            long margin = Markets.BatchMargin(data, s, b.City, r) + r.ConversionCostFarthings - convPerBatch;
            // Hysteresis: a running works stops below −band and an idle one restarts above +band (relighting a furnace or
            // re-manning a pit is not free), so works don't chatter on and off around break-even.
            long band = data.Economy.RunHysteresis == Fixed.Zero ? 0 : (data.Economy.RunHysteresis * UnitOutputValue(data, s, b.City, r)).Floor();
            bool runs = handStaffed ? staff > 0
                : !sellsHere || (b.Status == BuildingStatus.Unprofitable ? margin > band : margin > -band);
            // A works selling here stops while more than two months of its output still waits on offer unsold (ADR-027 pacing):
            // the local price says a batch pays, but the market is not taking what it already has.
            if (!handStaffed && runs && sellsHere && Trade.Logistics.Paced(data) && r.Outputs.Length > 0)
            {
                var o = r.Outputs[0];
                if (f.OnOffer[s.Ix(b.City, o.Good)] > 2 * o.Quantity * method.BatchesPerLevel * b.Level) runs = false;
            }
            if (!handStaffed && runs && b.Status == BuildingStatus.Unprofitable && data.Economy.RestartCostMonthsOfWages > Fixed.Zero)
            {
                // ADR-025: starting an idle works again costs months of its wage bill (relighting, re-manning, re-finding custom).
                long restart = data.Economy.RestartCostMonthsOfWages.MulRound(WageSystem.Monthly(data, s, b.City, method.WagesPerLevel) * b.Level);
                f.Cash -= restart;
                f.WagesThisMonth += restart;
                b.Book(Building.Acct.Wages, restart);
                b.Book(Building.Acct.Restart, restart); // memo: AI restarts stay out of ProfitThisMonth (Cem, 2026-12-14)
            }
            long inVal = 0, units = 0; // input value per batch at the prices the margin used
            foreach (var i in r.Inputs) { inVal += i.Quantity * Markets.UnitValue(data, s, b.City, i.Good); units += i.Quantity; }

            // Units of each input this works bought at market this week (the rest it uses is own supply).
            boughtNow.Clear();
            if (b.AutoBuyInputs && runs)
                for (int k = 0; k < r.Inputs.Length; k++)
                {
                    var i = r.Inputs[k];
                    long need = cap * i.Quantity - f.Inventory[s.Ix(b.City, i.Good)];
                    if (need <= 0) continue;
                    // Own supply first: the firm's own goods waiting on offer in this town come back off offer before
                    // the works buys the same good through a broker (it would pay the ask while its own stock sells at the bid).
                    if (f.OnOffer[s.Ix(b.City, i.Good)] > 0)
                    {
                        need -= Trade.Logistics.Withdraw(s, f, b.City, i.Good, need);
                        if (need <= 0) continue;
                    }
                    long mid = Markets.UnitValue(data, s, b.City, i.Good);
                    var (got, paid) = Markets.Buy(data, s, f, b.City, i.Good, Markets.BuyableWithin(data, s, b.City, i.Good, need, Markets.AutoBuyCeiling));
                    if (got <= 0) continue;
                    boughtNow[k] = got;
                    // What buying through the market cost over its middle price: the broker's commission, and the rest is the spread.
                    long fee = Markets.FeeIn(data, s, b.City, i.Good, paid, purchase: true);
                    b.Book(Building.Acct.InputUnitsBought, got);
                    b.Book(Building.Acct.Commission, fee);
                    b.Book(Building.Acct.Spread, Math2.MaxLong(0, paid - fee - got * mid));
                }

            long batches = runs ? cap : 0;
            foreach (var i in r.Inputs) batches = Math2.MinLong(batches, f.Inventory[s.Ix(b.City, i.Good)] / i.Quantity);
            // A player's works short of cash for running costs draws on an overdraft if its banks offer one (lenders.json autoForWorks).
            if (!f.IsAi && convPerBatch > 0 && batches > 0 && f.Spendable < batches * convPerBatch) CreditSystem.AutoOverdraft(data, s, f);
            if (convPerBatch > 0) batches = Math2.MinLong(batches, Math2.MaxLong(0, f.Spendable) / convPerBatch);

            b.Status = batches > 0 ? BuildingStatus.Working
                : handStaffed && staff == 0 ? BuildingStatus.Unstaffed
                : !runs ? BuildingStatus.Unprofitable
                : f.Spendable <= 0 ? BuildingStatus.NoCash
                : BuildingStatus.NoInputs;

            if (batches > 0)
            {
                for (int k = 0; k < r.Inputs.Length; k++)
                {
                    var i = r.Inputs[k];
                    int ix = s.Ix(b.City, i.Good);
                    f.Inventory[ix] -= batches * i.Quantity;
                    // Own supply used counts as disposed of for honest books: a works whose output the firm's own works use
                    // next door has not left it unsold (it is transferred at the quoted price, as the user books it).
                    long own = Math2.MaxLong(0, batches * i.Quantity - boughtNow[k]);
                    if (own > 0 && f.SoldUnitsThisMonth.Length > 0) f.SoldUnitsThisMonth[ix] = Math2.SatAdd(f.SoldUnitsThisMonth[ix], own);
                    f.AddFlow(Firm.Flow.Used, ix, batches * i.Quantity);
                    f.AddFlow(Firm.Flow.UsedOwn, ix, own);
                }
                // Share of output not delivered: agency loss (ADR-005, with appointees), then know-how (Dynasty.Productivity).
                Fixed loss = Fixed.One - (Fixed.One - Dynasty.DynastyManagement.BuildingLoss(data, s, b, managed))
                    * Dynasty.Productivity.KnowHowFactor(data, s, b, managed);
                foreach (var o in r.Outputs)
                {
                    long made = batches * o.Quantity, lost = loss.MulRound(made);
                    int oix = s.Ix(b.City, o.Good);
                    f.Inventory[oix] += made - lost;
                    s.Produced[oix] = Math2.SatAdd(s.Produced[oix], made - lost);
                    f.AddFlow(Firm.Flow.Made, oix, made - lost);
                    f.AddFlow(Firm.Flow.Lost, oix, lost);
                    b.Book(Building.Acct.OutputMade, made);
                    b.Book(Building.Acct.OutputLost, lost);
                }
                if (loss > Fixed.Zero)
                {
                    long lostPerBatch = (loss * UnitOutputValue(data, s, b.City, r)).Floor();
                    margin -= lostPerBatch;
                    b.Book(Building.Acct.LostValue, batches * lostPerBatch);
                }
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

    /// <summary>
    /// Honest books (economy.worksProfitOnSales): a works selling locally counts as profit only the share of the month's output
    /// that its firm sold in that town; the unsold rest comes off its sales and profit (it waits on offer, worth something only
    /// if it ever sells). Shares are per firm, town and good, over all its local-selling works there.
    /// </summary>
    private static void WriteDownUnsold(GameData data, WorldState s)
    {
        // Every recipe in data/game has one output, so a works' delivered units this month are its output units less its losses.
        static long Delivered(Building x) => Math2.MaxLong(0, x.AcctThisMonth[(int)Building.Acct.OutputMade] - x.AcctThisMonth[(int)Building.Acct.OutputLost]);
        var masks = new bool[s.Firms.Count][];
        bool Sells(Building x) => Trade.Logistics.SellsLocally(data, s, x, masks[x.Firm] ??= Trade.Logistics.SellMask(s, x.Firm));

        foreach (var b in s.Buildings)
        {
            var f = s.Firms[b.Firm];
            if (!Sells(b) || b.BatchesThisMonth <= 0 || f.Bankrupt || f.SoldUnitsThisMonth.Length == 0) continue;
            long cut = 0;
            foreach (var o in data.Recipes[Tech.Technology.Of(data, b).Recipe].Outputs)
            {
                int ix = s.Ix(b.City, o.Good);
                // The firm's own sales in this town against all its local-selling works' output of the good there.
                // Delivered units (made less what agents and thin know-how lost): lost output is already off the works' sales.
                long total = 0;
                foreach (var x in s.Buildings)
                    if (x.Firm == b.Firm && x.City == b.City && Sells(x) && x.BatchesThisMonth > 0)
                        foreach (var xo in data.Recipes[Tech.Technology.Of(data, x).Recipe].Outputs)
                            if (xo.Good == o.Good) total = Math2.SatAdd(total, Delivered(x));
                long sold = f.SoldUnitsThisMonth[ix];
                if (total <= 0 || sold >= total) continue;
                long mine = Delivered(b);
                long unsold = (long)((Int128)mine * (total - sold) / total);
                cut = Math2.SatAdd(cut, unsold * Markets.UnitValue(data, s, b.City, o.Good));
            }
            if (cut <= 0) continue;
            b.ProfitThisMonth -= cut;
            b.Book(Building.Acct.Sales, -cut);
            b.Book(Building.Acct.WriteDown, cut);
        }
        foreach (var f in s.Firms) if (f.SoldUnitsThisMonth.Length > 0) Array.Clear(f.SoldUnitsThisMonth);
    }

    private static Fixed UnitOutputValue(GameData data, WorldState s, int city, Recipe r)
    {
        long v = 0;
        foreach (var o in r.Outputs) v += o.Quantity * Markets.UnitValue(data, s, city, o.Good);
        return Fixed.FromInt(v);
    }

    /// <summary>
    /// Weekly, after production and shipping, under unpaced rules (economy.absorptionShare = 0): Sell orders sell the free surplus
    /// over their hold-back in one sale (never pushing the price down more than AutoSellFloor), in order of creation.
    /// Weekly rather than daily so markets and treasuries move once a week, with production (Cem, 2026-12-13; ADR-004).
    /// </summary>
    public static void WeeklySales(GameData data, WorldState s)
    {
        // Unpaced rules: each Sell order (ADR-039) sells the free surplus over its hold-back at once, within its floor.
        foreach (var o in s.Orders)
        {
            if (o.Kind != OrderKind.Sell) continue;
            o.LastWeek = 0;
            if (!o.Enabled) continue;
            var f = s.Firms[o.Firm];
            int ix = s.Ix(o.City, o.Good);
            if (f.Bankrupt || f.Inventory[ix] <= 0) continue;
            long surplus = f.Inventory[ix] - Trade.Logistics.SellHoldBack(data, s, o);
            if (surplus <= 0) continue;
            long q = o.PriceLimit > 0 ? Markets.SellableAbove(data, s, o.City, o.Good, surplus, o.PriceLimit)
                : Markets.SellableWithin(data, s, o.City, o.Good, surplus, Markets.AutoSellFloor);
            o.LastWeek = Markets.Sell(data, s, f, o.City, o.Good, q).qty;
        }
    }

    /// <summary>Value of each firm's stock (warehouses, goods on offer and own goods on the road) at local prices; null when the carry charge is off.</summary>
    private static long[]? StockCarried(GameData data, WorldState s)
    {
        if (data.Economy.StockCarryShareOfBankRate == Fixed.Zero) return null;
        var v = new long[s.Firms.Count];
        foreach (var f in s.Firms)
        {
            if (f.Bankrupt) continue;
            for (int ix = 0; ix < f.Inventory.Length; ix++)
            {
                long held = Math2.SatAdd(f.Inventory[ix], f.OnOffer[ix]); // goods on offer are still the firm's (ADR-027)
                if (held > 0)
                    v[f.Index] = Math2.SatAdd(v[f.Index], held * Markets.UnitValue(data, s, ix / s.GoodCount, ix % s.GoodCount));
            }
        }
        foreach (var sh in s.InTransit)
            if (sh.Firm >= 0 && !s.Firms[sh.Firm].Bankrupt)
                v[sh.Firm] = Math2.SatAdd(v[sh.Firm], sh.Quantity * Markets.UnitValue(data, s, sh.ToCity, sh.Good));
        return v;
    }

    /// <summary>Close the month: record profit and bankrupt firms that stay in debt too long.</summary>
    public static void Accounts(GameData data, WorldState s)
    {
        if (data.Economy.WorksProfitOnSales) WriteDownUnsold(data, s);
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
            f.CloseFlows();
            f.CreditLimit = Credit.Limit(data, s, f);
            if (!f.IsAi && f.Cash < 0) { CreditSystem.AutoOverdraft(data, s, f); f.CreditLimit = Credit.Limit(data, s, f); } // wages run past cash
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
                s.Orders.RemoveAll(o => o.Firm == f.Index);
                for (int ix = 0; ix < f.OnOffer.Length; ix++) // ADR-027: its offers leave the market
                    if (f.OnOffer[ix] > 0) Trade.Logistics.Withdraw(s, f, ix / s.GoodCount, ix % s.GoodCount, f.OnOffer[ix]);
                s.Log(f.Index, $"{f.Name} has been declared bankrupt. Its works are sold to pay creditors.");
                Press.PressSystem.Post(s, Press.WireKind.Bankrupt, f.Index, f.HomeCity, -1, 0, f.Name);
            }
        }
    }
}
