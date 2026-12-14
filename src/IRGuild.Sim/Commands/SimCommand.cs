using System.Text.Json.Serialization;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Commands;

/// <summary>
/// Every change to the world from outside the tick pipeline (player, AI, scenario script, network)
/// is a serialisable command applied at the start of its tick. Lockstep multiplayer networks
/// commands, not state; replays and saves are seed + command log. See CONTRACT.md.
/// Invalid commands are not exceptions: they are rejected and logged as an event for the issuing firm.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(AdjustStockCommand), "adjust_stock")]
[JsonDerivedType(typeof(BuildCommand), "build")]
[JsonDerivedType(typeof(UpgradeBuildingCommand), "upgrade_building")]
[JsonDerivedType(typeof(RetrofitBuildingCommand), "retrofit_building")]
[JsonDerivedType(typeof(DemolishBuildingCommand), "demolish_building")]
[JsonDerivedType(typeof(SetBuildingAutomationCommand), "set_building_automation")]
[JsonDerivedType(typeof(FundTownCommand), "fund_town")]
[JsonDerivedType(typeof(SetPayCommand), "set_pay")]
[JsonDerivedType(typeof(SetStaffingCommand), "set_staffing")]
[JsonDerivedType(typeof(BuyCommand), "buy")]
[JsonDerivedType(typeof(SellCommand), "sell")]
[JsonDerivedType(typeof(CreateRouteCommand), "create_route")]
[JsonDerivedType(typeof(DeleteRouteCommand), "delete_route")]
[JsonDerivedType(typeof(Trade.SetOrderCommand), "set_order")]
[JsonDerivedType(typeof(Trade.DeleteOrderCommand), "delete_order")]
[JsonDerivedType(typeof(Trade.MoveOrderCommand), "move_order")]
[JsonDerivedType(typeof(Trade.SetRouteOrderCommand), "set_route_order")]
[JsonDerivedType(typeof(Trade.OfferCommand), "offer")]
[JsonDerivedType(typeof(Trade.WithdrawOfferCommand), "withdraw_offer")]
[JsonDerivedType(typeof(Trade.ExpandWarehouseCommand), "expand_warehouse")]
[JsonDerivedType(typeof(Trade.OpenAgencyCommand), "open_agency")]
[JsonDerivedType(typeof(Trade.CloseAgencyCommand), "close_agency")]
[JsonDerivedType(typeof(Politics.LobbyCommand), "lobby")]
[JsonDerivedType(typeof(Politics.BuyBoroughCommand), "buy_borough")]
[JsonDerivedType(typeof(Politics.BuyPlaceCommand), "buy_place")]
[JsonDerivedType(typeof(Politics.StandForSeatCommand), "stand_for_seat")]
[JsonDerivedType(typeof(Politics.ProposeBillCommand), "propose_bill")]
[JsonDerivedType(typeof(Politics.PromotePrivateActCommand), "promote_private_act")]
[JsonDerivedType(typeof(Lines.PromoteLineCommand), "promote_line")]
[JsonDerivedType(typeof(Lines.SubscribeLineCommand), "subscribe_line")]
[JsonDerivedType(typeof(Politics.FoundLeagueCommand), "found_league")]
[JsonDerivedType(typeof(Politics.JoinLeagueCommand), "join_league")]
[JsonDerivedType(typeof(Politics.DebatePledgeCommand), "debate_pledge")]
[JsonDerivedType(typeof(Politics.DebateSpeechCommand), "debate_speech")]
[JsonDerivedType(typeof(Politics.DebateRebuttalCommand), "debate_rebuttal")]
[JsonDerivedType(typeof(Politics.DebateAbstainCommand), "debate_abstain")]
[JsonDerivedType(typeof(Politics.DebateAdvanceCommand), "debate_advance")]
[JsonDerivedType(typeof(BuyLandCommand), "buy_land")]
[JsonDerivedType(typeof(SellLandCommand), "sell_land")]
[JsonDerivedType(typeof(BuildCountryHouseCommand), "build_country_house")]
[JsonDerivedType(typeof(PhilanthropyCommand), "philanthropy")]
[JsonDerivedType(typeof(SetEducationCommand), "set_education")]
[JsonDerivedType(typeof(AppointManagerCommand), "appoint_manager")]
[JsonDerivedType(typeof(DismissManagerCommand), "dismiss_manager")]
[JsonDerivedType(typeof(HireExpertCommand), "hire_expert")]
[JsonDerivedType(typeof(ReleaseExpertCommand), "release_expert")]
[JsonDerivedType(typeof(PlaceExpertCommand), "place_expert")]
[JsonDerivedType(typeof(ProposeMatchCommand), "propose_match")]
[JsonDerivedType(typeof(SetMarriageHoldCommand), "set_marriage_hold")]
[JsonDerivedType(typeof(OpenAccountCommand), "open_account")]
[JsonDerivedType(typeof(ArrangeOverdraftCommand), "arrange_overdraft")]
[JsonDerivedType(typeof(DiscountBillCommand), "discount_bill")]
[JsonDerivedType(typeof(TakeMortgageCommand), "take_mortgage")]
[JsonDerivedType(typeof(TakePartnerCommand), "take_partner")]
[JsonDerivedType(typeof(RepayLoanCommand), "repay_loan")]
[JsonDerivedType(typeof(SetBillRenewalCommand), "set_bill_renewal")]
[JsonDerivedType(typeof(FoundInstitutionCommand), "found_institution")]
[JsonDerivedType(typeof(EndowInstitutionCommand), "endow_institution")]
[JsonDerivedType(typeof(SetPatronageCommand), "set_patronage")]
[JsonDerivedType(typeof(RenameInstitutionCommand), "rename_institution")]
[JsonDerivedType(typeof(RestyleInstitutionCommand), "restyle_institution")]
[JsonDerivedType(typeof(Press.PlaceAdvertCommand), "place_advert")]
[JsonDerivedType(typeof(Press.PrintAttackCommand), "print_attack")]
[JsonDerivedType(typeof(Press.PrintCampaignCommand), "print_campaign")]
[JsonDerivedType(typeof(Press.PlaceNoticeCommand), "place_notice")]
[JsonDerivedType(typeof(Press.BuyNewspaperCommand), "buy_newspaper")]
[JsonDerivedType(typeof(Press.SellNewspaperCommand), "sell_newspaper")]
[JsonDerivedType(typeof(Press.SetEditorialLineCommand), "set_editorial_line")]
public abstract record SimCommand(long Tick)
{
    internal abstract void Apply(GameData data, WorldState state);

    private protected static Firm? FindFirm(WorldState s, string id) => s.Firms.FirstOrDefault(f => f.Id == id);

    private protected static void Reject(WorldState s, Firm? f, string why) => s.Log(f?.Index ?? -1, "Cannot do that: " + why);

    private protected static bool TryIndex(Func<int> resolve, out int index)
    {
        try { index = resolve(); return true; }
        catch (GameDataException) { index = -1; return false; }
    }
}

/// <summary>Debug/scenario command: add (or remove) goods from a city's market.</summary>
public sealed record AdjustStockCommand(long Tick, string City, string Good, long Delta) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState state)
    {
        int ix = state.Ix(data.CityIndex(City), data.GoodIndex(Good));
        long next = state.Stock[ix] + Delta;
        state.Stock[ix] = next < 0 ? 0 : next;
    }
}

/// <summary>
/// Build on a named plot of the city (e.g. "riverside-2"), or on the first free suitable plot when Plot is null.
/// Method names the production method (ADR-012); null = the cheapest available now.
/// </summary>
public sealed record BuildCommand(long Tick, string Firm, string City, string BuildingType, string? Plot = null, string? Method = null) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null || !TryIndex(() => data.CityIndex(City), out int c) || !TryIndex(() => data.BuildingTypeIndex(BuildingType), out int t))
        { Reject(s, f, "unknown firm, city or building type."); return; }
        int plot = -1;
        if (Plot != null && (plot = FirmActions.PlotIndex(data, s, c, Plot)) < 0)
        { Reject(s, f, $"{data.Cities[c].Name} has no plot '{Plot}'."); return; }
        int m = -1;
        if (Method != null && !TryIndex(() => data.Technology.MethodIndex(Method), out m)) { Reject(s, f, $"unknown method '{Method}'."); return; }
        if (FirmActions.Build(data, s, f, c, t, out var err, plot: plot, method: m) is null) Reject(s, f, err!);
    }
}

/// <summary>Re-equip a works with a later method of its lineage (ADR-012): costs the method's retrofit share of its build cost per level.</summary>
public sealed record RetrofitBuildingCommand(long Tick, string Firm, long BuildingId, string Method) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        var b = s.Buildings.FirstOrDefault(x => x.Id == BuildingId);
        if (f is null || b is null || b.Firm != f.Index) { Reject(s, f, "no such building."); return; }
        if (!TryIndex(() => data.Technology.MethodIndex(Method), out int m)) { Reject(s, f, $"unknown method '{Method}'."); return; }
        if (!FirmActions.Retrofit(data, s, f, b, m, out var err)) Reject(s, f, err!);
    }
}

public sealed record UpgradeBuildingCommand(long Tick, string Firm, long BuildingId) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        var b = s.Buildings.FirstOrDefault(x => x.Id == BuildingId);
        if (f is null || b is null || b.Firm != f.Index) { Reject(s, f, "no such building."); return; }
        if (!FirmActions.Upgrade(data, s, f, b, out var err)) Reject(s, f, err!);
    }
}

public sealed record DemolishBuildingCommand(long Tick, string Firm, long BuildingId) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        var b = s.Buildings.FirstOrDefault(x => x.Id == BuildingId);
        if (f is null || b is null || b.Firm != f.Index) { Reject(s, f, "no such building."); return; }
        FirmActions.Demolish(data, s, f, b);
    }
}

public sealed record SetBuildingAutomationCommand(long Tick, string Firm, long BuildingId, bool AutoBuyInputs, bool AutoSellOutputs) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        var b = s.Buildings.FirstOrDefault(x => x.Id == BuildingId);
        if (f is null || b is null || b.Firm != f.Index) { Reject(s, f, "no such building."); return; }
        b.AutoBuyInputs = AutoBuyInputs;
        // ADR-039: selling is a standing order now. The flag stays for old command logs and bots: on gives the works' outputs
        // their Sell orders (default hold-back and floor), off removes them. Unchanged, it leaves the player's orders alone.
        bool sells = Trade.Logistics.SellsLocally(data, s, b, Trade.Logistics.SellMask(s, f.Index));
        if (AutoSellOutputs && !sells) Trade.Logistics.EnsureSellOrders(data, s, b);
        else if (!AutoSellOutputs && sells) Trade.Logistics.RemoveSellOrders(data, s, b);
    }
}

/// <summary>
/// Give money to a town's improvement fund (ADR-026): spent on civic works over the following months, which raise the town's pull.
/// Counts as philanthropy for the family's status (ADR-013).
/// </summary>
public sealed record FundTownCommand(long Tick, string Firm, string City, long Farthings) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null || !TryIndex(() => data.CityIndex(City), out int c)) { Reject(s, f, "unknown firm or town."); return; }
        if (!TownSystem.Grows(data, c) || !s.Towns.Enabled) { Reject(s, f, $"{data.Cities[c].Name} has no improvement fund."); return; }
        if (f.Bankrupt) { Reject(s, f, "the firm is bankrupt."); return; }
        if (Farthings <= 0) { Reject(s, f, "the amount must be positive."); return; }
        if (f.Spendable < Farthings) { Reject(s, f, "not enough cash or credit for the gift."); return; }
        f.Cash -= Farthings;
        f.FamilyThisMonth += Farthings;
        TownSystem.Give(s, c, f.Index, Farthings);
        if (data.Dynasty != null && s.Dynasty.OfFirm(f.Index) is { } fam)
        {
            fam.Status += Dynasty.DynastyData.F(data.Dynasty.File.Status.PhilanthropyStatusPerThousandPounds) * Fixed.Ratio(Farthings, 960_000);
            Dynasty.DynastySystem.Recompute(data, s);
        }
        if (f.IsPlayer) s.Log(f.Index, $"The family gives {Money.Format(Farthings)} to the improvement of {data.Cities[c].Name}.");
    }
}

/// <summary>Pay a works' hands over the town rate (ADR-026): 0 to the data maximum (50%) percent. Costs wages; draws people to the town.</summary>
public sealed record SetPayCommand(long Tick, string Firm, long BuildingId, int PremiumPercent) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        var b = s.Buildings.FirstOrDefault(x => x.Id == BuildingId);
        if (f is null || b is null || b.Firm != f.Index) { Reject(s, f, "no such building."); return; }
        int max = data.Towns?.File.MaxPayPremiumPercent ?? 50;
        if (PremiumPercent < 0 || PremiumPercent > max) { Reject(s, f, $"pay over the town rate must be 0 to {max}%."); return; }
        b.PayPremiumPercent = PremiumPercent;
    }
}

/// <summary>
/// Staff a works at 0–100% of a full complement (ADR-029). Wages and output scale with it; the works runs at that level whatever
/// the price. Taking on hands again after standing a works down (0 → more) costs economy.restartCostMonthsOfWages of the new bill.
/// </summary>
public sealed record SetStaffingCommand(long Tick, string Firm, long BuildingId, int StaffPercent) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        var b = s.Buildings.FirstOrDefault(x => x.Id == BuildingId);
        if (f is null || b is null || b.Firm != f.Index) { Reject(s, f, "no such building."); return; }
        if (f.IsAi) { Reject(s, f, "AI houses staff their own works."); return; }
        if (StaffPercent < 0 || StaffPercent > 100) { Reject(s, f, "staffing must be 0 to 100%."); return; }
        if (b.StaffPercent == 0 && StaffPercent > 0 && data.Economy.RestartCostMonthsOfWages > Fixed.Zero)
        {
            var m = Tech.Technology.Of(data, b);
            long restart = data.Economy.RestartCostMonthsOfWages.MulRound(WageSystem.Monthly(data, s, b.City, m.WagesPerLevel) * b.Level * StaffPercent / 100);
            f.Cash -= restart;
            f.WagesThisMonth += restart;
            b.Book(Building.Acct.Wages, restart);
            b.Book(Building.Acct.Restart, restart);
            b.ProfitThisMonth -= restart;
        }
        b.StaffPercent = StaffPercent;
    }
}

public sealed record BuyCommand(long Tick, string Firm, string City, string Good, long Quantity) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null || f.Bankrupt || !TryIndex(() => data.CityIndex(City), out int c) || !TryIndex(() => data.GoodIndex(Good), out int g))
        { Reject(s, f, "unknown firm, city or good."); return; }
        if (!data.Cities[c].HasMarket[g]) { Reject(s, f, $"{data.Cities[c].Name} has no market for {data.Goods[g].Name}."); return; }
        if (!s.Introduced(data, g)) { Reject(s, f, $"{data.Goods[g].Name} is not made or sold before {data.Goods[g].FromYear}."); return; }
        if (!Trade.Agencies.MayTrade(data, f, c)) { Reject(s, f, $"you have no agent at {data.Cities[c].Name}: open an agency there first."); return; }
        var (q, cost) = Markets.Buy(data, s, f, c, g, Quantity);
        if (q == 0) Reject(s, f, "nothing bought (no stock or no cash).");
        else if (f.IsPlayer) s.Log(f.Index, $"Bought {q} {data.Goods[g].Unit} of {data.Goods[g].Name} in {data.Cities[c].Name} for {Money.Format(cost)}.");
    }
}

public sealed record SellCommand(long Tick, string Firm, string City, string Good, long Quantity) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null || f.Bankrupt || !TryIndex(() => data.CityIndex(City), out int c) || !TryIndex(() => data.GoodIndex(Good), out int g))
        { Reject(s, f, "unknown firm, city or good."); return; }
        if (!data.Cities[c].HasMarket[g]) { Reject(s, f, $"{data.Cities[c].Name} has no market for {data.Goods[g].Name}."); return; }
        if (!s.Introduced(data, g)) { Reject(s, f, $"{data.Goods[g].Name} is not made or sold before {data.Goods[g].FromYear}."); return; }
        if (!Trade.Agencies.MayTrade(data, f, c)) { Reject(s, f, $"you have no agent at {data.Cities[c].Name}: open an agency there first."); return; }
        // ADR-027: an instant sale goes to the dealers at a discount; patient sellers offer instead (OfferCommand).
        var (q, rev) = Trade.Logistics.SellNow(data, s, f, c, g, Quantity);
        if (q == 0) Reject(s, f, "nothing to sell in that warehouse.");
        else if (f.IsPlayer) s.Log(f.Index, $"Sold {q} {data.Goods[g].Unit} of {data.Goods[g].Name} in {data.Cities[c].Name} for {Money.Format(rev)}.");
    }
}

public sealed record CreateRouteCommand(long Tick, string Firm, string From, string To, string Good, long QuantityPerMonth,
    bool BuyAtOrigin, bool SellAtDestination, bool Insured = false, long Threshold = -1, long OfferFloor = 0, long MaxBuyPrice = 0) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null || f.Bankrupt || !TryIndex(() => data.CityIndex(From), out int a) || !TryIndex(() => data.CityIndex(To), out int b)
            || !TryIndex(() => data.GoodIndex(Good), out int g))
        { Reject(s, f, "unknown firm, city or good."); return; }
        if (!data.Goods[g].Tradable) { Reject(s, f, $"{data.Goods[g].Name} cannot be carried between towns."); return; }
        if (Threshold < -1 || OfferFloor < 0 || MaxBuyPrice < 0) { Reject(s, f, "invalid route settings."); return; }
        if (a == b || (QuantityPerMonth <= 0 && Threshold < 0) || QuantityPerMonth < 0 || !Systems.Transport.Path(data, s, a, b, g).Reachable) { Reject(s, f, "a route needs two connected cities and a positive quantity."); return; }
        foreach (int c in new[] { a, b })
            if (!Trade.Agencies.MayTrade(data, f, c)) { Reject(s, f, $"you have no agent at {data.Cities[c].Name}: open an agency there first."); return; }
        s.Routes.Add(new TradeRoute
        {
            Id = s.NextEntityId++, Firm = f.Index, From = a, To = b, Good = g,
            QuantityPerMonth = QuantityPerMonth, BuyAtOrigin = BuyAtOrigin, SellAtDestination = SellAtDestination, Insured = Insured,
            Threshold = Threshold, OfferFloor = OfferFloor, MaxBuyPrice = MaxBuyPrice, Priority = Trade.SetOrderCommand.NextPriority(s, f.Index),
        });
        s.Log(f.Index, $"New route: {QuantityPerMonth} {data.Goods[g].Unit} of {data.Goods[g].Name} a month, {data.Cities[a].Name} → {data.Cities[b].Name}.");
    }
}

public sealed record DeleteRouteCommand(long Tick, string Firm, long RouteId) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        int removed = s.Routes.RemoveAll(r => r.Id == RouteId && f != null && r.Firm == f.Index);
        if (removed == 0) Reject(s, f, "no such route.");
    }
}
