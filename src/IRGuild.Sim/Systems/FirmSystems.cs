using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Systems;

/// <summary>Firm-owned production, standing trade routes, and monthly accounts/bankruptcy.</summary>
internal static class FirmSystems
{
    public static void ResetMonth(WorldState s)
    {
        foreach (var f in s.Firms) f.ResetMonth();
    }

    /// <summary>
    /// Each building pays wages and then:
    /// - if it sells its output locally (AutoSellOutputs), it only runs when a batch pays at local prices;
    ///   if its output is shipped elsewhere, it runs whenever it has inputs and cash;
    /// - with AutoBuyInputs it buys a month's inputs locally (never pushing the price up more than 40%);
    /// - with AutoSellOutputs it sells output locally (never pushing the price down more than 30%);
    ///   anything unsold stays in the firm's warehouse.
    /// ProfitLastMonth is value added at local prices: (outputs − inputs) × local price − running costs − wages.
    /// </summary>
    public static void Buildings(GameData data, WorldState s)
    {
        foreach (var b in s.Buildings)
        {
            var f = s.Firms[b.Firm];
            if (f.Bankrupt) continue;
            var type = data.BuildingTypes[b.Type];
            var r = data.Recipes[type.Recipe];
            long wages = type.WagesPerMonthFarthings * b.Level;
            f.Cash -= wages;
            f.WagesThisMonth += wages;

            long cap = type.BatchesPerMonth * b.Level;
            long margin = Markets.BatchMargin(data, s, b.City, r);
            bool runs = !b.AutoSellOutputs || margin > 0;

            if (b.AutoBuyInputs && runs)
                foreach (var i in r.Inputs)
                {
                    long need = cap * i.Quantity - f.Inventory[s.Ix(b.City, i.Good)];
                    if (need > 0) Markets.Buy(data, s, f, b.City, i.Good,
                        Markets.BuyableWithin(data, s, b.City, i.Good, need, Markets.AutoBuyCeiling));
                }

            long batches = runs ? cap : 0;
            foreach (var i in r.Inputs) batches = Math2.MinLong(batches, f.Inventory[s.Ix(b.City, i.Good)] / i.Quantity);
            if (r.ConversionCostFarthings > 0) batches = Math2.MinLong(batches, Math2.MaxLong(0, f.Cash) / r.ConversionCostFarthings);

            b.Status = batches > 0 ? BuildingStatus.Working
                : !runs ? BuildingStatus.Unprofitable
                : f.Cash <= 0 ? BuildingStatus.NoCash
                : BuildingStatus.NoInputs;

            if (batches > 0)
            {
                foreach (var i in r.Inputs) f.Inventory[s.Ix(b.City, i.Good)] -= batches * i.Quantity;
                foreach (var o in r.Outputs) f.Inventory[s.Ix(b.City, o.Good)] += batches * o.Quantity;
                long conv = batches * r.ConversionCostFarthings;
                f.Cash -= conv;
                f.ProductionCostsThisMonth += conv;
            }
            b.BatchesLastMonth = batches;

            if (b.AutoSellOutputs)
                foreach (var o in r.Outputs)
                    Markets.Sell(data, s, f, b.City, o.Good,
                        Markets.SellableWithin(data, s, b.City, o.Good, f.Inventory[s.Ix(b.City, o.Good)], Markets.AutoSellFloor));

            b.ProfitLastMonth = batches * margin - wages;
            b.ProfitTrend += (b.ProfitLastMonth - b.ProfitTrend) / 6;
        }
    }

    /// <summary>Standing routes ship from the firm's warehouse at origin to its warehouse at destination.</summary>
    public static void Routes(GameData data, WorldState s)
    {
        foreach (var rt in s.Routes)
        {
            var f = s.Firms[rt.Firm];
            rt.ShippedLastMonth = 0;
            if (f.Bankrupt) continue;
            var path = data.Paths[rt.From, rt.To];
            if (!path.Reachable) continue;
            int ixFrom = s.Ix(rt.From, rt.Good);
            if (rt.BuyAtOrigin)
            {
                long shortfall = rt.QuantityPerMonth - f.Inventory[ixFrom];
                if (shortfall > 0) Markets.Buy(data, s, f, rt.From, rt.Good, shortfall);
            }
            long qty = Math2.MinLong(rt.QuantityPerMonth, f.Inventory[ixFrom]);
            Fixed tonnesPerUnit = data.Goods[rt.Good].WeightTonnes;
            long CarriageFor(long q) => (tonnesPerUnit * q).MulRound(path.CostFarthingsPerTonne);
            long carriage = CarriageFor(qty);
            while (qty > 0 && carriage > Math2.MaxLong(0, f.Cash))
            {
                qty = qty / 2;
                carriage = CarriageFor(qty);
            }
            if (qty <= 0) continue;
            f.Inventory[ixFrom] -= qty;
            f.Cash -= carriage;
            f.CarriageThisMonth += carriage;
            rt.ShippedLastMonth = qty;
            s.InTransit.Add(new Shipment(s.Tick + path.LagMonths, rt.To, rt.Good, qty, rt.Firm, rt.SellAtDestination)
                { FromCity = rt.From, DepartTick = s.Tick });
        }
    }

    /// <summary>Close the month: record profit and bankrupt firms that stay in debt too long.</summary>
    public static void Accounts(GameData data, WorldState s)
    {
        foreach (var f in s.Firms)
        {
            if (f.Bankrupt) continue;
            f.LastMonthProfit = f.OperatingProfitThisMonth;
            f.MonthsInDebt = f.Cash < 0 ? f.MonthsInDebt + 1 : 0;
            if (f.MonthsInDebt == 1 && f.IsPlayer)
                s.Log(f.Index, $"Your firm is overdrawn. Clear the debt within {data.Scenario.BankruptcyMonths} months or face bankruptcy.");
            if (f.MonthsInDebt >= data.Scenario.BankruptcyMonths)
            {
                f.Bankrupt = true;
                s.Buildings.RemoveAll(b => b.Firm == f.Index);
                s.Routes.RemoveAll(r => r.Firm == f.Index);
                s.Log(f.Index, $"{f.Name} has been declared bankrupt. Its works are sold to pay creditors.");
            }
        }
    }
}
