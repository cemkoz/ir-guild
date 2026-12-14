using System.Text.Json.Serialization;

namespace IRGuild.Sim.Data;

// Raw file shapes for data/game/*.json. The JSON Schemas in data/schemas/game/ are the
// authoritative contract; these records mirror them. Money is in farthings (1d = 4 farthings,
// £1 = 960 farthings). Quantities are whole units of each good's `unit`. Time: 1 tick = 1 month.

public sealed record GoodFile(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("unit")] string Unit,
    [property: JsonPropertyName("weightKgPerUnit")] decimal WeightKgPerUnit,
    [property: JsonPropertyName("basePriceFarthings")] long BasePriceFarthings,
    [property: JsonPropertyName("householdDemandPer1000PerMonth")] decimal HouseholdDemandPer1000PerMonth,
    [property: JsonPropertyName("demandElasticity")] decimal DemandElasticity,
    [property: JsonPropertyName("calibration")] string Calibration,
    [property: JsonPropertyName("notes")] string? Notes,
    [property: JsonPropertyName("trends")] IReadOnlyList<TrendFile>? Trends = null,
    [property: JsonPropertyName("freightClass")] string? FreightClass = null,
    [property: JsonPropertyName("overhangLossPerMonth")] decimal? OverhangLossPerMonth = null,
    [property: JsonPropertyName("fromYear")] int FromYear = 0,
    [property: JsonPropertyName("tradable")] bool Tradable = true,
    [property: JsonPropertyName("sector")] string? Sector = null);

/// <summary>A secular trend in a good's base supply or household demand (ADR-004). Its yearly rate is random around the mean.</summary>
public sealed record TrendFile(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("kind")] string Kind,
    [property: JsonPropertyName("startYear")] int StartYear,
    [property: JsonPropertyName("endYear")] int EndYear,
    [property: JsonPropertyName("meanAnnualGrowth")] decimal MeanAnnualGrowth,
    [property: JsonPropertyName("annualSd")] decimal AnnualSd,
    [property: JsonPropertyName("announcedYear")] int AnnouncedYear,
    [property: JsonPropertyName("calibration")] string Calibration,
    [property: JsonPropertyName("notes")] string? Notes = null,
    [property: JsonPropertyName("cities")] IReadOnlyList<string>? Cities = null);

public sealed record MarketFile(
    [property: JsonPropertyName("good")] string Good,
    [property: JsonPropertyName("initialStock")] long InitialStock,
    [property: JsonPropertyName("targetStock")] long TargetStock,
    [property: JsonPropertyName("industrialDemandPerMonth")] long IndustrialDemandPerMonth = 0);

public sealed record EndowmentFile(
    [property: JsonPropertyName("good")] string Good,
    [property: JsonPropertyName("baseOutputPerMonth")] long BaseOutputPerMonth,
    [property: JsonPropertyName("supplyElasticity")] decimal SupplyElasticity,
    [property: JsonPropertyName("annualShockSd")] decimal AnnualShockSd);

public sealed record IndustryFile(
    [property: JsonPropertyName("recipe")] string Recipe,
    [property: JsonPropertyName("batchesPerMonth")] long BatchesPerMonth);

public sealed record CityFile(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("population1770")] long Population1770,
    [property: JsonPropertyName("annualPopulationGrowth")] decimal AnnualPopulationGrowth,
    [property: JsonPropertyName("markets")] IReadOnlyList<MarketFile> Markets,
    [property: JsonPropertyName("endowments")] IReadOnlyList<EndowmentFile> Endowments,
    [property: JsonPropertyName("industries")] IReadOnlyList<IndustryFile> Industries,
    [property: JsonPropertyName("calibration")] string Calibration,
    [property: JsonPropertyName("notes")] string? Notes,
    [property: JsonPropertyName("mapX")] int MapX = 0,
    [property: JsonPropertyName("mapY")] int MapY = 0,
    [property: JsonPropertyName("plots")] IReadOnlyDictionary<string, int>? Plots = null,
    [property: JsonPropertyName("abroad")] bool Abroad = false,
    [property: JsonPropertyName("region")] string? Region = null,
    [property: JsonPropertyName("marketDepthMultiplier")] long? MarketDepthMultiplier = null);

public sealed record GoodQuantityFile(
    [property: JsonPropertyName("good")] string Good,
    [property: JsonPropertyName("quantity")] long Quantity);

public sealed record RecipeFile(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("inputs")] IReadOnlyList<GoodQuantityFile> Inputs,
    [property: JsonPropertyName("outputs")] IReadOnlyList<GoodQuantityFile> Outputs,
    [property: JsonPropertyName("conversionCostFarthings")] long ConversionCostFarthings,
    [property: JsonPropertyName("calibration")] string Calibration,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record LinkFile(
    [property: JsonPropertyName("from")] string From,
    [property: JsonPropertyName("to")] string To,
    [property: JsonPropertyName("eras")] IReadOnlyList<LinkEraFile> Eras,
    [property: JsonPropertyName("calibration")] string Calibration,
    [property: JsonPropertyName("notes")] string? Notes = null,
    [property: JsonPropertyName("telegraphYear")] int? TelegraphYear = null);

/// <summary>How a link is worked from a given year (ADR-007): a canal or railway opening changes mode, distance, time and capacity.</summary>
public sealed record LinkEraFile(
    [property: JsonPropertyName("fromYear")] int FromYear,
    [property: JsonPropertyName("mode")] string Mode,
    [property: JsonPropertyName("miles")] long Miles,
    [property: JsonPropertyName("lagDays")] int LagDays,
    [property: JsonPropertyName("capacityTonnesPerMonth")] long CapacityTonnesPerMonth,
    [property: JsonPropertyName("notes")] string? Notes = null,
    [property: JsonPropertyName("privateTrade")] bool PrivateTrade = true,
    [property: JsonPropertyName("lossRate")] decimal LossRate = 0m,
    [property: JsonPropertyName("freightMultiplier")] decimal FreightMultiplier = 1m);

public sealed record TransportModeFile(
    [property: JsonPropertyName("bulkFarthingsPerTonMile")] long BulkFarthingsPerTonMile,
    [property: JsonPropertyName("merchandiseFarthingsPerTonMile")] long MerchandiseFarthingsPerTonMile,
    [property: JsonPropertyName("terminalFarthingsPerTonne")] long TerminalFarthingsPerTonne,
    [property: JsonPropertyName("congestionPremium")] decimal CongestionPremium);

public sealed record EconomyFile(
    [property: JsonPropertyName("startYear")] int StartYear,
    [property: JsonPropertyName("priceFlexibility")] decimal PriceFlexibility,
    [property: JsonPropertyName("priceFloorFactor")] decimal PriceFloorFactor,
    [property: JsonPropertyName("priceCeilingFactor")] decimal PriceCeilingFactor,
    [property: JsonPropertyName("traderShareOfStockPerMonth")] decimal TraderShareOfStockPerMonth,
    [property: JsonPropertyName("minArbitrageMargin")] decimal MinArbitrageMargin,
    [property: JsonPropertyName("calibration")] string Calibration,
    [property: JsonPropertyName("backgroundCostMultiplier")] decimal BackgroundCostMultiplier = 1m,
    [property: JsonPropertyName("bidAskSpread")] decimal BidAskSpread = 0m,
    [property: JsonPropertyName("marketDepthMultiplier")] long MarketDepthMultiplier = 1,
    [property: JsonPropertyName("priceAdjustmentPerMonth")] decimal? PriceAdjustmentPerMonth = null,
    [property: JsonPropertyName("marketFeeShare")] decimal MarketFeeShare = 0m,
    [property: JsonPropertyName("familySpanOfControl")] int FamilySpanOfControl = 0,
    [property: JsonPropertyName("managerSalaryPerMonthFarthings")] long ManagerSalaryPerMonthFarthings = 0,
    [property: JsonPropertyName("agencyFeeFarthings")] long AgencyFeeFarthings = 0,
    [property: JsonPropertyName("agencyUpkeepPerMonthFarthings")] long AgencyUpkeepPerMonthFarthings = 0,
    [property: JsonPropertyName("absorptionShare")] decimal AbsorptionShare = 0m,
    [property: JsonPropertyName("offerPriceWeight")] decimal OfferPriceWeight = 0m,
    [property: JsonPropertyName("dealerDiscount")] decimal DealerDiscount = 0m,
    [property: JsonPropertyName("warehouseBaseTonnes")] long WarehouseBaseTonnes = 0,
    [property: JsonPropertyName("warehouseUpkeepPerMonthFarthings")] long WarehouseUpkeepPerMonthFarthings = 0,
    [property: JsonPropertyName("storagePerTonneMonthFarthings")] long StoragePerTonneMonthFarthings = 0,
    [property: JsonPropertyName("warehouseExpandTonnes")] long WarehouseExpandTonnes = 0,
    [property: JsonPropertyName("warehouseExpandFarthings")] long WarehouseExpandFarthings = 0,
    [property: JsonPropertyName("agencyLossPerSpan")] decimal AgencyLossPerSpan = 0m,
    [property: JsonPropertyName("agencyLossCap")] decimal AgencyLossCap = 0m,
    [property: JsonPropertyName("agencyLossExponent")] int AgencyLossExponent = 1,
    [property: JsonPropertyName("runHysteresis")] decimal RunHysteresis = 0m,
    [property: JsonPropertyName("spreadDepthExponent")] decimal SpreadDepthExponent = 0m,
    [property: JsonPropertyName("bidAskSpreadMax")] decimal BidAskSpreadMax = 1m,
    [property: JsonPropertyName("restartCostMonthsOfWages")] decimal RestartCostMonthsOfWages = 0m,
    [property: JsonPropertyName("stockCarryShareOfBankRate")] decimal StockCarryShareOfBankRate = 0m,
    [property: JsonPropertyName("incumbentMode")] int IncumbentMode = 0,
    [property: JsonPropertyName("incumbentShare")] decimal IncumbentShare = 1m,
    [property: JsonPropertyName("incumbentSmoothBand")] decimal IncumbentSmoothBand = 0.2m,
    [property: JsonPropertyName("incumbentExitPerMonth")] decimal IncumbentExitPerMonth = 0m,
    [property: JsonPropertyName("incumbentTechLocked")] bool IncumbentTechLocked = false,
    [property: JsonPropertyName("incumbentCrowdOut")] decimal IncumbentCrowdOut = 0m,
    [property: JsonPropertyName("incumbentOnTop")] bool IncumbentOnTop = false,
    [property: JsonPropertyName("carriersPayWedge")] bool CarriersPayWedge = false,
    [property: JsonPropertyName("carrierYieldMultiplier")] decimal CarrierYieldMultiplier = 0m,
    [property: JsonPropertyName("worksProfitOnSales")] bool WorksProfitOnSales = false,
    [property: JsonPropertyName("backgroundSmoothBand")] decimal BackgroundSmoothBand = 0m,
    [property: JsonPropertyName("carrierFlowMemory")] decimal CarrierFlowMemory = 0m,
    [property: JsonPropertyName("carrierDeepMarketShare")] decimal CarrierDeepMarketShare = 0m,
    [property: JsonPropertyName("creditCollateralShare")] decimal CreditCollateralShare = 0m,
    [property: JsonPropertyName("creditInterestAnnual")] decimal CreditInterestAnnual = 0m,
    [property: JsonPropertyName("transportModes")] IReadOnlyDictionary<string, TransportModeFile>? TransportModes = null,
    [property: JsonPropertyName("congestionThreshold")] decimal CongestionThreshold = 0.8m,
    [property: JsonPropertyName("insuranceLoading")] decimal InsuranceLoading = 1.3m,
    [property: JsonPropertyName("constructionBill")] ConstructionBillFile? ConstructionBill = null);

/// <summary>ADR-038: part of every works' build, expansion and re-equip cost is paid in goods bought from the local market.</summary>
public sealed record ConstructionBillFile(
    [property: JsonPropertyName("enabled")] bool Enabled,
    [property: JsonPropertyName("goods")] IReadOnlyList<ConstructionBillGoodFile> Goods,
    [property: JsonPropertyName("shortfallPremium")] decimal ShortfallPremium = 0.25m,
    [property: JsonPropertyName("maxShareOfStock")] decimal MaxShareOfStock = 0.5m,
    [property: JsonPropertyName("calibration")] string? Calibration = null);

public sealed record ConstructionBillGoodFile(
    [property: JsonPropertyName("good")] string Good,
    [property: JsonPropertyName("share")] decimal Share);

public sealed record BuildingTypeFile(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("recipe")] string Recipe,
    [property: JsonPropertyName("buildCostFarthings")] long BuildCostFarthings,
    [property: JsonPropertyName("wagesPerMonthFarthings")] long WagesPerMonthFarthings,
    [property: JsonPropertyName("batchesPerMonth")] long BatchesPerMonth,
    [property: JsonPropertyName("calibration")] string Calibration,
    [property: JsonPropertyName("requiresResource")] string? RequiresResource = null,
    [property: JsonPropertyName("plotKinds")] IReadOnlyList<string>? PlotKinds = null,
    [property: JsonPropertyName("sector")] string? Sector = null,
    [property: JsonPropertyName("tier")] int Tier = 1);

public sealed record StartBuildingFile(
    [property: JsonPropertyName("city")] string City,
    [property: JsonPropertyName("type")] string Type);

public sealed record StartOptionFile(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("cash")] long Cash,
    [property: JsonPropertyName("homeCity")] string HomeCity,
    [property: JsonPropertyName("buildings")] IReadOnlyList<StartBuildingFile> Buildings);

public sealed record AiFirmFile(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("cash")] long Cash,
    [property: JsonPropertyName("homeCity")] string HomeCity,
    [property: JsonPropertyName("description")] string? Description = null,
    [property: JsonPropertyName("focus")] IReadOnlyList<string>? Focus = null,
    [property: JsonPropertyName("trader")] bool Trader = false,
    [property: JsonPropertyName("maxRoutes")] int? MaxRoutes = null,
    [property: JsonPropertyName("maxOverseas")] int MaxOverseas = 0,
    [property: JsonPropertyName("insure")] bool Insure = false,
    [property: JsonPropertyName("minAnnualReturn")] decimal? MinAnnualReturn = null,
    [property: JsonPropertyName("tradeGoods")] string? TradeGoods = null,
    [property: JsonPropertyName("towns")] IReadOnlyList<string>? Towns = null,
    [property: JsonPropertyName("leverage")] decimal? Leverage = null,
    [property: JsonPropertyName("funding")] IReadOnlyList<string>? Funding = null);

public sealed record ScenarioFile(
    [property: JsonPropertyName("startOptions")] IReadOnlyList<StartOptionFile> StartOptions,
    [property: JsonPropertyName("aiFirms")] IReadOnlyList<AiFirmFile> AiFirms,
    [property: JsonPropertyName("bankruptcyMonths")] int BankruptcyMonths,
    [property: JsonPropertyName("aiReviewEveryMonths")] int AiReviewEveryMonths,
    [property: JsonPropertyName("aiMinAnnualReturn")] decimal AiMinAnnualReturn,
    [property: JsonPropertyName("demolishRefundShare")] decimal DemolishRefundShare,
    [property: JsonPropertyName("calibration")] string Calibration,
    [property: JsonPropertyName("aiPlotReserveShare")] decimal AiPlotReserveShare = 0m,
    [property: JsonPropertyName("defaultAiHouses")] int? DefaultAiHouses = null,
    [property: JsonPropertyName("aiDifficulties")] IReadOnlyList<AiDifficultyFile>? AiDifficulties = null,
    [property: JsonPropertyName("defaultAiDifficulty")] string? DefaultAiDifficulty = null,
    [property: JsonPropertyName("aiStrategy")] AiStrategyFile? AiStrategy = null);

/// <summary>How AI houses choose trades and towns (ADR-035): haircuts on expected returns, 0..1.</summary>
public sealed record AiStrategyFile(
    [property: JsonPropertyName("outsideFocusHaircut")] decimal OutsideFocusHaircut,
    [property: JsonPropertyName("awayTownHaircut")] decimal AwayTownHaircut,
    [property: JsonPropertyName("retrenchOnlyLosers")] bool RetrenchOnlyLosers,
    [property: JsonPropertyName("workingCapitalReserve")] bool WorkingCapitalReserve,
    [property: JsonPropertyName("dropLosingSellRoutes")] bool DropLosingSellRoutes,
    [property: JsonPropertyName("calibration")] string Calibration);

public sealed record AiDifficultyFile(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("reviewEveryMonths")] int ReviewEveryMonths,
    [property: JsonPropertyName("tradeReviewEveryMonths")] int TradeReviewEveryMonths,
    [property: JsonPropertyName("hurdleAdd")] decimal HurdleAdd,
    [property: JsonPropertyName("choiceSpread")] int ChoiceSpread,
    [property: JsonPropertyName("lotStockDivisor")] int LotStockDivisor,
    [property: JsonPropertyName("routeShare")] decimal RouteShare,
    [property: JsonPropertyName("startCashShare")] decimal StartCashShare,
    [property: JsonPropertyName("creditUse")] decimal CreditUse = 0m,
    [property: JsonPropertyName("leverageScale")] decimal LeverageScale = 1m,
    [property: JsonPropertyName("panicCaution")] decimal PanicCaution = 0m,
    [property: JsonPropertyName("matchMaturity")] bool MatchMaturity = false);

/// <summary>data/game/sectors.json: list groups and colours for goods and works types (Cem 2026-12-14).</summary>
public sealed record SectorsFile(
    [property: JsonPropertyName("calibration")] string Calibration,
    [property: JsonPropertyName("sectors")] IReadOnlyList<SectorFile> Sectors,
    [property: JsonPropertyName("notes")] string? Notes = null);

public sealed record SectorFile(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("colour")] string Colour,
    [property: JsonPropertyName("pigment")] string? Pigment = null);
