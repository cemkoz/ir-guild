using System.Buffers.Binary;
using System.Security.Cryptography;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Hashing;

/// <summary>
/// SHA-256 over a canonical little-endian encoding of the full WorldState. Two runs are
/// considered identical iff their hashes match. Any field added to WorldState must be added here.
/// </summary>
public static class StateHasher
{
    public static string Hash(WorldState s)
    {
        using var ms = new MemoryStream();
        var buf = new byte[8];
        void W(long v) { BinaryPrimitives.WriteInt64LittleEndian(buf, v); ms.Write(buf, 0, 8); }
        void U(ulong v) { BinaryPrimitives.WriteUInt64LittleEndian(buf, v); ms.Write(buf, 0, 8); }

        U(s.Seed);
        W(s.Tick);
        W(s.CityCount);
        W(s.GoodCount);
        foreach (var p in s.Population) W(p);
        foreach (var x in s.Stock) W(x);
        foreach (var x in s.Produced) W(x);
        foreach (var x in s.IntroPopulation) W(x);
        foreach (var x in s.PriceFarthings) W(x);
        foreach (var x in s.IncumbentCapacity) W(x.Raw);
        if (s.IncumbentLossFarthings != 0) W(s.IncumbentLossFarthings);
        foreach (var x in s.SupplyShock) W(x.Raw);
        foreach (var x in s.SupplyShockNext) W(x.Raw);
        foreach (var x in s.SupplyTrend) W(x.Raw);
        foreach (var x in s.DemandTrend) W(x.Raw);
        foreach (var x in s.TrendRate) W(x.Raw);
        foreach (var x in s.TrendLevel) W(x.Raw);
        foreach (var r in s.TrendRng) U(r.State);
        foreach (var x in s.LinkEra) W(x);
        foreach (var x in s.LinkTonnesThisWeek) W(x);
        foreach (var x in s.CarrierFlow) W(x);
        foreach (var x in s.CarrierFlowAvg) W(x);
        foreach (var x in s.StockHistory) W(x);
        W(s.NewsWeek);
        W(s.InTransit.Count);
        foreach (var sh in s.InTransit)
        {
            W(sh.ArrivalTick); W(sh.ToCity); W(sh.Good); W(sh.Quantity);
            W(sh.Firm); W(sh.SellOnArrival ? 1 : 0); W(sh.FromCity); W(sh.DepartTick); W(sh.Lost ? 1 : 0); W(sh.InsuredValue); W(sh.OfferFloor); W(sh.RouteId);
        }
        W(s.Firms.Count);
        foreach (var f in s.Firms)
        {
            U(Fnv1a.Hash64(f.Id)); W(f.IsAi ? 1 : 0); W(f.Cash); W(f.Bankrupt ? 1 : 0); W(f.MonthsInDebt); W(f.LastMonthProfit);
            W(f.SalesThisMonth); W(f.PurchasesThisMonth); W(f.WagesThisMonth); W(f.ProductionCostsThisMonth);
            W(f.CarriageThisMonth); W(f.InvestmentThisMonth); W(f.MarketFeesThisMonth); W(f.LastMonth.MarketFees);
            W(f.LastMonth.Sales); W(f.LastMonth.Purchases); W(f.LastMonth.Wages); W(f.LastMonth.ProductionCosts);
            W(f.LastMonth.Carriage); W(f.LastMonth.Investment); W(f.CreditLimit); W(f.InterestThisMonth); W(f.LastMonth.Interest); W(f.InsuranceThisMonth); W(f.LastMonth.Insurance); W(f.FamilyThisMonth); W(f.LastMonth.Family); W(f.StorageThisMonth); W(f.LastMonth.Storage); W(f.RentThisMonth); W(f.LastMonth.Rent);
            foreach (var x in f.Inventory) W(x);
            foreach (var a in f.Agencies) W(a ? 1 : 0);
            foreach (var x in f.OnOffer) W(x);
            foreach (var x in f.OfferFloor) W(x);
            foreach (var x in f.WarehouseTonnes) W(x);
            foreach (var x in f.SoldUnitsThisMonth) W(x);
            foreach (var x in f.FlowThisMonth) W(x);
            foreach (var x in f.FlowLastMonth) W(x);
        }
        W(s.Buildings.Count);
        foreach (var b in s.Buildings)
        {
            W(b.Id); W(b.Firm); W(b.City); W(b.Type); W(b.Plot); W(b.Level); W(b.Method); W(b.BuiltTick);
            W(b.AutoBuyInputs ? 1 : 0); W(b.PayPremiumPercent); W(b.StaffPercent);
            W(b.BatchesLastMonth); W(b.BatchesThisMonth); W(b.ProfitThisMonth); W(b.ProfitLastMonth); W(b.ProfitTrend); W((long)b.Status);
            W(b.ProfitToDate); W(b.MonthsClosed); foreach (var p in b.ProfitRing) W(p);
            foreach (var p in b.AcctThisMonth) W(p); foreach (var p in b.AcctRing) W(p);
        }
        W(s.Routes.Count);
        foreach (var r in s.Routes)
        {
            W(r.Id); W(r.Firm); W(r.From); W(r.To); W(r.Good); W(r.QuantityPerMonth);
            W(r.BuyAtOrigin ? 1 : 0); W(r.SellAtDestination ? 1 : 0); W(r.ShippedLastMonth); W(r.ShippedThisMonth); W(r.Insured ? 1 : 0);
            W(r.Threshold); W(r.OfferFloor); W(r.MaxBuyPrice); W(r.Priority); W(r.Enabled ? 1 : 0); W(r.SentLastWeek);
            W(r.LastTryTick); W(r.LastDepartTick); W(r.LastRequested); W(r.LastSent); W(r.LastAgentLoss); W(r.LastBought);
            W(r.LastLimitStock); W(r.LastLimitSpace); W(r.LastLimitCash); W((long)r.LastBlocker);
            W(r.LastArrivalTick); W(r.LastArrived); W(r.LastArrivalLost ? 1 : 0);
        }
        W(s.Orders.Count);
        foreach (var o in s.Orders)
        {
            W(o.Id); W(o.Firm); W(o.City); W(o.Good); W((long)o.Kind); W(o.Amount); W(o.Weeks); W(o.PriceLimit); W(o.Priority); W(o.Enabled ? 1 : 0); W(o.LastWeek);
            W((long)o.LastBlocker); W(o.LastRequested);
        }
        foreach (var x in s.Offtake) W(x);
        foreach (var x in s.OfftakeLastWeek) W(x);
        foreach (var x in s.OfftakeAvg) W(x);
        W(s.Events.Count);
        foreach (var e in s.Events) { W(e.Tick); W(e.Firm); U(Fnv1a.Hash64(e.Message)); }
        W(s.NextEntityId);
        U(s.AiRng.State);
        W(s.AiDifficulty);
        W(s.PriceClampHits);
        W(s.UnmetDemandUnits);
        U(s.ShockRng.State);
        U(s.ShockRng.Increment);
        s.Politics.Write(W, U);
        s.Dynasty.Hash(W, U);
        s.Technology.Hash(W);
        s.Credit.Hash(W, U);
        s.Lines.Hash(W, U);
        s.Wages.Hash(W);
        s.Towns.Hash(W);
        s.Booms.Hash(W);
        s.Press.Hash(W, U);

        return Convert.ToHexString(SHA256.HashData(ms.ToArray())).ToLowerInvariant();
    }
}
