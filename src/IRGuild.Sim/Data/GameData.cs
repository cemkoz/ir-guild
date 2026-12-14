using System.Text.Json;
using IRGuild.Sim.Numerics;

namespace IRGuild.Sim.Data;

/// <summary>
/// Immutable, index-resolved game data. All string ids are resolved to dense integer indices,
/// sorted by ordinal id, so iteration order is canonical regardless of file order.
/// </summary>
public sealed class GameData
{
    /// <summary>Plot kinds a city can offer: town streets, riverside (water power), wharf (docks), field (farmland and works), pithead.</summary>
    public static readonly string[] PlotKindNames = { "field", "pithead", "riverside", "town", "wharf" };

    public required IReadOnlyList<Good> Goods { get; init; }
    public required IReadOnlyList<City> Cities { get; init; }
    public required IReadOnlyList<Recipe> Recipes { get; init; }
    public required IReadOnlyList<Link> Links { get; init; }
    public required Economy Economy { get; init; }
    public IReadOnlyList<BuildingType> BuildingTypes { get; init; } = Array.Empty<BuildingType>();
    public Scenario Scenario { get; init; } = Scenario.Empty;
    /// <summary>Secular supply and demand trends, sorted by id (ADR-004).</summary>
    public IReadOnlyList<Trend> Trends { get; init; } = Array.Empty<Trend>();
    /// <summary>Parliament and politics (ADR-011). Empty (disabled) when politics.json is absent.</summary>
    public Politics.PoliticsData Politics { get; private set; } = IRGuild.Sim.Politics.PoliticsData.Empty;

    /// <summary>Attach politics data (resolved against this data's ids).</summary>
    public GameData WithPolitics(Politics.PoliticsFile? file)
    {
        if (file != null) Politics = IRGuild.Sim.Politics.PoliticsData.Build(file, this);
        return this;
    }
    /// <summary>Families, marriage and status (data/game/dynasty.json). Null = the dynasty layer is off.</summary>
    public Dynasty.DynastyData? Dynasty { get; internal set; }
    /// <summary>Production methods and diffusion (data/game/technologies.json, ADR-012). Without the file: one base method per type.</summary>
    public Tech.TechnologyData Technology { get; internal set; } = null!;
    /// <summary>Banks, loan contracts and panics (data/game/lenders.json, ADR-014). Null = the ADR-006 credit line.</summary>
    public Systems.CreditData? Credit { get; internal set; }
    /// <summary>Canal and railway projects (ADR-021); null = every link era opens on its date.</summary>
    public Lines.LinesData? Lines { get; internal set; }
    /// <summary>Town wage levels by year and the adaptive phase (data/game/wages.json, ADR-017). Null = base wages throughout.</summary>
    public Systems.WagesData? Wages { get; internal set; }
    /// <summary>Endogenous town growth (data/game/towns.json, ADR-026). Null = fixed growth rates from cities.json.</summary>
    public Systems.TownsData? Towns { get; internal set; }
    /// <summary>Civic institutions (data/game/institutions.json, ADR-028). Null = the single improvement fund of ADR-026.</summary>
    public Systems.InstitutionsData? Civic { get; internal set; }
    /// <summary>Newspapers (data/game/newspapers.json, ADR-030). Null = no press.</summary>
    public IRGuild.Sim.Press.PressData? Press { get; internal set; }
    /// <summary>Entry booms and busts (data/game/booms.json, ADR-021). Null = background capacity follows trends only.</summary>
    public Systems.BoomsData? Booms { get; internal set; }
    /// <summary>Class-income household demand (ADR-034); null without classes.json (every good keeps its single rate).</summary>
    public Systems.ClassesData? Classes { get; internal set; }
    /// <summary>Sectors in display order (sectors.json); empty without the file.</summary>
    public IReadOnlyList<Sector> Sectors { get; internal set; } = Array.Empty<Sector>();
    public int SectorIndex(string id) => IndexOf(Sectors, s => s.Id, id, "sector");

    internal void WithSectors(SectorsFile? f)
    {
        if (f is null) return;
        RequireUnique(f.Sectors.Select(x => x.Id), "sector");
        Sectors = f.Sectors.Select((x, i) => new Sector(i, x.Id, x.Name, x.Colour, x.Pigment ?? "")).ToList();
        foreach (var g in Goods)
            if (!Sectors.Any(x => x.Id == g.Sector)) throw new GameDataException($"Good '{g.Id}': unknown sector '{g.Sector}'.");
        foreach (var b in BuildingTypes)
            if (!Sectors.Any(x => x.Id == b.Sector)) throw new GameDataException($"Building type '{b.Id}': unknown sector '{b.Sector}'.");
    }
    /// <summary>Cheapest path between every pair of cities (by carriage cost per tonne). [from, to].</summary>

    public int BuildingTypeIndex(string id) => IndexOf(BuildingTypes, b => b.Id, id, "building type");

    private static ConstructionBill? ConstructionBillOf(ConstructionBillFile? f, Func<string, int> good)
    {
        if (f is null || !f.Enabled) return null;
        var rows = f.Goods.Select(x => (g: good(x.Good), share: x.Share)).OrderBy(x => x.g).ToArray();
        if (rows.Select(r => r.g).Distinct().Count() != rows.Length) throw new GameDataException("economy.constructionBill: a good is listed twice.");
        if (rows.Any(r => r.share <= 0m) || rows.Sum(r => r.share) >= 1m)
            throw new GameDataException("economy.constructionBill: shares must be > 0 and sum to less than 1.");
        if (f.ShortfallPremium < 0m || f.MaxShareOfStock <= 0m || f.MaxShareOfStock > 1m)
            throw new GameDataException("economy.constructionBill: shortfallPremium ≥ 0 and 0 < maxShareOfStock ≤ 1.");
        return new ConstructionBill(rows.Select(r => r.g).ToArray(), rows.Select(r => Fixed.FromDecimal(r.share)).ToArray(),
            Fixed.FromDecimal(f.ShortfallPremium), Fixed.FromDecimal(f.MaxShareOfStock));
    }

    public int GoodIndex(string id) => IndexOf(Goods, g => g.Id, id, "good");
    public int CityIndex(string id) => IndexOf(Cities, c => c.Id, id, "city");

    private static int IndexOf<T>(IReadOnlyList<T> list, Func<T, string> key, string id, string kind)
    {
        for (int i = 0; i < list.Count; i++)
            if (string.Equals(key(list[i]), id, StringComparison.Ordinal)) return i;
        throw new GameDataException($"Unknown {kind} id '{id}'.");
    }

    public static GameData LoadFromDirectory(string dir)
    {
        var opts = new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = false };
        T Read<T>(string file)
        {
            string path = Path.Combine(dir, file);
            if (!File.Exists(path)) throw new GameDataException($"Missing data file: {path}");
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), opts)
                   ?? throw new GameDataException($"Empty data file: {path}");
        }
        string politicsPath = Path.Combine(dir, "politics.json");
        var gd = Build(
            Read<List<GoodFile>>("goods.json"),
            Read<List<CityFile>>("cities.json"),
            Read<List<RecipeFile>>("recipes.json"),
            Read<List<LinkFile>>("links.json"),
            Read<EconomyFile>("economy.json"),
            File.Exists(Path.Combine(dir, "buildings.json")) ? Read<List<BuildingTypeFile>>("buildings.json") : null,
            File.Exists(Path.Combine(dir, "scenario.json")) ? Read<ScenarioFile>("scenario.json") : null)
            .WithPolitics(File.Exists(politicsPath) ? IRGuild.Sim.Politics.PoliticsData.Parse(File.ReadAllText(politicsPath)) : null);
        string towns = Path.Combine(dir, "towns.json");
        if (File.Exists(towns)) gd.Towns = IRGuild.Sim.Systems.TownsData.Parse(File.ReadAllText(towns), gd);
        string civic = Path.Combine(dir, "institutions.json");
        if (gd.Towns != null && File.Exists(civic)) gd.Civic = IRGuild.Sim.Systems.InstitutionsData.Parse(File.ReadAllText(civic), gd);
        string tech = Path.Combine(dir, "technologies.json");
        if (File.Exists(tech)) gd.Technology = IRGuild.Sim.Tech.TechnologyData.Parse(File.ReadAllText(tech), gd);
        string dyn = Path.Combine(dir, "dynasty.json");
        if (File.Exists(dyn)) gd.Dynasty = IRGuild.Sim.Dynasty.DynastyData.Parse(File.ReadAllText(dyn), gd);
        string lenders = Path.Combine(dir, "lenders.json");
        if (File.Exists(lenders)) gd.Credit = IRGuild.Sim.Systems.CreditData.Parse(File.ReadAllText(lenders), gd);
        string wages = Path.Combine(dir, "wages.json");
        if (File.Exists(wages)) gd.Wages = IRGuild.Sim.Systems.WagesData.Parse(File.ReadAllText(wages), gd);
        string sectors = Path.Combine(dir, "sectors.json");
        if (File.Exists(sectors)) gd.WithSectors(Read<SectorsFile>("sectors.json"));
        string classes = Path.Combine(dir, "classes.json");
        if (File.Exists(classes)) gd.Classes = IRGuild.Sim.Systems.ClassesData.Parse(File.ReadAllText(classes), gd);
        string booms = Path.Combine(dir, "booms.json");
        if (File.Exists(booms)) gd.Booms = IRGuild.Sim.Systems.BoomsData.Parse(File.ReadAllText(booms), gd);
        string lines = Path.Combine(dir, "lines.json");
        if (File.Exists(lines)) gd.Lines = IRGuild.Sim.Lines.LinesData.Parse(File.ReadAllText(lines), gd);
        string press = Path.Combine(dir, "newspapers.json");
        if (File.Exists(press)) { gd.Press = IRGuild.Sim.Press.PressData.Parse(File.ReadAllText(press), gd); gd.Press.ResolveTraits(gd.Dynasty); }
        string headlines = Path.Combine(dir, "headlines.json");
        if (gd.Press != null && File.Exists(headlines)) gd.Press.Headlines = IRGuild.Sim.Press.HeadlinesData.Parse(File.ReadAllText(headlines), gd);
        return gd;
    }

    /// <summary>Loads the copy of data/game compiled into this assembly (used by the game client).</summary>
    public static GameData LoadEmbedded()
    {
        var asm = typeof(GameData).Assembly;
        T Read<T>(string file)
        {
            using var stream = asm.GetManifestResourceStream("IRGuild.Data." + file)
                ?? throw new GameDataException($"Embedded data file missing: {file}");
            return JsonSerializer.Deserialize<T>(stream, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip })
                   ?? throw new GameDataException($"Empty embedded data file: {file}");
        }
        var gd = Build(Read<List<GoodFile>>("goods.json"), Read<List<CityFile>>("cities.json"),
            Read<List<RecipeFile>>("recipes.json"), Read<List<LinkFile>>("links.json"), Read<EconomyFile>("economy.json"),
            Read<List<BuildingTypeFile>>("buildings.json"), Read<ScenarioFile>("scenario.json"))
            .WithPolitics(asm.GetManifestResourceStream("IRGuild.Data.politics.json") is { } ps ? IRGuild.Sim.Politics.PoliticsData.Parse(ps) : null);
        using (var towns = asm.GetManifestResourceStream("IRGuild.Data.towns.json"))
            if (towns != null) gd.Towns = IRGuild.Sim.Systems.TownsData.Parse(new StreamReader(towns).ReadToEnd(), gd);
        using (var civic = asm.GetManifestResourceStream("IRGuild.Data.institutions.json"))
            if (gd.Towns != null && civic != null) gd.Civic = IRGuild.Sim.Systems.InstitutionsData.Parse(new StreamReader(civic).ReadToEnd(), gd);
        using (var tech = asm.GetManifestResourceStream("IRGuild.Data.technologies.json"))
            if (tech != null) gd.Technology = IRGuild.Sim.Tech.TechnologyData.Parse(new StreamReader(tech).ReadToEnd(), gd);
        using (var dyn = asm.GetManifestResourceStream("IRGuild.Data.dynasty.json"))
            if (dyn != null) gd.Dynasty = IRGuild.Sim.Dynasty.DynastyData.Parse(new StreamReader(dyn).ReadToEnd(), gd);
        using (var lenders = asm.GetManifestResourceStream("IRGuild.Data.lenders.json"))
            if (lenders != null) gd.Credit = IRGuild.Sim.Systems.CreditData.Parse(new StreamReader(lenders).ReadToEnd(), gd);
        using (var wages = asm.GetManifestResourceStream("IRGuild.Data.wages.json"))
            if (wages != null) gd.Wages = IRGuild.Sim.Systems.WagesData.Parse(new StreamReader(wages).ReadToEnd(), gd);
        using (var sectors = asm.GetManifestResourceStream("IRGuild.Data.sectors.json"))
            if (sectors != null) gd.WithSectors(JsonSerializer.Deserialize<SectorsFile>(sectors, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip }));
        using (var classes = asm.GetManifestResourceStream("IRGuild.Data.classes.json"))
            if (classes != null) gd.Classes = IRGuild.Sim.Systems.ClassesData.Parse(new StreamReader(classes).ReadToEnd(), gd);
        using (var booms = asm.GetManifestResourceStream("IRGuild.Data.booms.json"))
            if (booms != null) gd.Booms = IRGuild.Sim.Systems.BoomsData.Parse(new StreamReader(booms).ReadToEnd(), gd);
        using (var lines = asm.GetManifestResourceStream("IRGuild.Data.lines.json"))
            if (lines != null) gd.Lines = IRGuild.Sim.Lines.LinesData.Parse(new StreamReader(lines).ReadToEnd(), gd);
        using (var press = asm.GetManifestResourceStream("IRGuild.Data.newspapers.json"))
            if (press != null) { gd.Press = IRGuild.Sim.Press.PressData.Parse(new StreamReader(press).ReadToEnd(), gd); gd.Press.ResolveTraits(gd.Dynasty); }
        using (var headlines = asm.GetManifestResourceStream("IRGuild.Data.headlines.json"))
            if (gd.Press != null && headlines != null) gd.Press.Headlines = IRGuild.Sim.Press.HeadlinesData.Parse(new StreamReader(headlines).ReadToEnd(), gd);
        return gd;
    }

    /// <summary>Placeholder overhang loss by category (ADR-016): food and finished goods 2%/month, intermediates 1%, raw materials 0.5%.</summary>
    private static decimal DefaultOverhangLoss(string? category) => category switch
    {
        "food" or "consumer" => 0.02m,
        "intermediate" => 0.01m,
        _ => 0.005m,
    };

    public static GameData Build(
        IEnumerable<GoodFile> goodFiles, IEnumerable<CityFile> cityFiles, IEnumerable<RecipeFile> recipeFiles,
        IEnumerable<LinkFile> linkFiles, EconomyFile economy,
        IEnumerable<BuildingTypeFile>? buildingFiles = null, ScenarioFile? scenarioFile = null)
    {
        var goodsSorted = goodFiles.OrderBy(g => g.Id, StringComparer.Ordinal).ToList();
        RequireUnique(goodsSorted.Select(g => g.Id), "good");
        int G(string id)
        {
            int i = goodsSorted.FindIndex(g => string.Equals(g.Id, id, StringComparison.Ordinal));
            if (i < 0) throw new GameDataException($"Unknown good id '{id}'.");
            return i;
        }

        var goods = goodsSorted.Select((g, i) =>
        {
            if (g.BasePriceFarthings <= 0) throw new GameDataException($"Good '{g.Id}': basePriceFarthings must be > 0.");
            if (g.HouseholdDemandPer1000PerMonth < 0) throw new GameDataException($"Good '{g.Id}': negative demand.");
            if (g.WeightKgPerUnit <= 0) throw new GameDataException($"Good '{g.Id}': weightKgPerUnit must be > 0.");
            if (g.FreightClass is not null and not "bulk" and not "merchandise")
                throw new GameDataException($"Good '{g.Id}': freightClass must be bulk or merchandise.");
            return new Good(i, g.Id, g.Name, g.Unit, Fixed.FromDecimal(g.WeightKgPerUnit / 1000m), g.BasePriceFarthings, Fixed.FromDecimal(g.HouseholdDemandPer1000PerMonth),
                Fixed.FromDecimal(g.DemandElasticity))
            {
                Bulk = g.FreightClass is null ? g.Category is "raw_material" or "food" : g.FreightClass == "bulk", Category = g.Category ?? "",
                OverhangLossPerMonth = Fixed.FromDecimal(g.OverhangLossPerMonth ?? DefaultOverhangLoss(g.Category)),
                FromYear = g.FromYear, Tradable = g.Tradable, Sector = g.Sector ?? "",
            };
        }).ToList();

        var trends = goodsSorted.SelectMany((g, gi) => (g.Trends ?? Array.Empty<TrendFile>()).Select(t => (t, gi)))
            .OrderBy(x => x.t.Id, StringComparer.Ordinal).ToList();
        RequireUnique(trends.Select(x => x.t.Id), "trend");
        var trendList = trends.Select((x, i) =>
        {
            var t = x.t;
            if (t.Kind != "supply" && t.Kind != "demand") throw new GameDataException($"Trend '{t.Id}': kind must be supply or demand.");
            if (t.EndYear < t.StartYear || t.AnnualSd < 0 || t.MeanAnnualGrowth <= -0.5m || t.MeanAnnualGrowth >= 0.5m)
                throw new GameDataException($"Trend '{t.Id}': bad years, mean or sd.");
            return new Trend(i, t.Id, t.Name, x.gi, t.Kind == "supply", t.StartYear, t.EndYear,
                Fixed.FromDecimal(t.MeanAnnualGrowth), Fixed.FromDecimal(t.AnnualSd), t.AnnouncedYear, t.Notes ?? "")
            { CityIds = t.Cities?.ToArray() };
        }).ToList();

        var recipesSorted = recipeFiles.OrderBy(r => r.Id, StringComparer.Ordinal).ToList();
        RequireUnique(recipesSorted.Select(r => r.Id), "recipe");
        var recipes = recipesSorted.Select((r, i) =>
        {
            if (r.Outputs.Count == 0) throw new GameDataException($"Recipe '{r.Id}' has no outputs.");
            return new Recipe(i, r.Id, r.Name,
                r.Inputs.Select(q => new GoodQty(G(q.Good), Positive(q.Quantity, r.Id))).ToArray(),
                r.Outputs.Select(q => new GoodQty(G(q.Good), Positive(q.Quantity, r.Id))).ToArray(),
                r.ConversionCostFarthings);
        }).ToList();
        int R(string id)
        {
            int i = recipesSorted.FindIndex(r => string.Equals(r.Id, id, StringComparison.Ordinal));
            if (i < 0) throw new GameDataException($"Unknown recipe id '{id}'.");
            return i;
        }

        var citiesSorted = cityFiles.OrderBy(c => c.Id, StringComparer.Ordinal).ToList();
        long depth = economy.MarketDepthMultiplier < 1 ? 1 : economy.MarketDepthMultiplier;
        RequireUnique(citiesSorted.Select(c => c.Id), "city");
        var cities = citiesSorted.Select((c, i) =>
        {
            var initial = new long[goods.Count];
            var target = new long[goods.Count];
            var hasMarket = new bool[goods.Count];
            var industrial = new long[goods.Count];
            // Only listed goods are traded in this city. Unlisted goods have no market: no price
            // formation, no trade, no household demand.
            RequireUnique(c.Markets.Select(m => m.Good), $"market in city '{c.Id}'");
            foreach (var m in c.Markets)
            {
                int g = G(m.Good);
                if (m.TargetStock <= 0 || m.InitialStock < 0) throw new GameDataException($"City '{c.Id}' market '{m.Good}': bad stock.");
                // Market depth (ADR-004): stocks scale up so one firm's trade dents prices only slightly.
                long d = c.MarketDepthMultiplier is long cd && cd >= 1 ? cd : depth;
                initial[g] = m.InitialStock * d;
                target[g] = m.TargetStock * d;
                hasMarket[g] = true;
                if (m.IndustrialDemandPerMonth < 0) throw new GameDataException($"City '{c.Id}' market '{m.Good}': negative industrial demand.");
                industrial[g] = m.IndustrialDemandPerMonth;
            }
            var endow = c.Endowments.OrderBy(e => e.Good, StringComparer.Ordinal).Select(e => new Endowment(
                G(e.Good), e.BaseOutputPerMonth, Fixed.FromDecimal(e.SupplyElasticity), Fixed.FromDecimal(e.AnnualShockSd))).ToArray();
            var inds = c.Industries.OrderBy(x => x.Recipe, StringComparer.Ordinal)
                .Select(x => new Industry(R(x.Recipe), x.BatchesPerMonth)).ToArray();
            foreach (var e in endow)
                if (!hasMarket[e.Good]) throw new GameDataException($"City '{c.Id}': endowment good '{goods[e.Good].Id}' has no market.");
            foreach (var ind in inds)
                foreach (var q in recipes[ind.Recipe].Inputs.Concat(recipes[ind.Recipe].Outputs))
                    if (!hasMarket[q.Good]) throw new GameDataException($"City '{c.Id}': recipe '{recipes[ind.Recipe].Id}' uses '{goods[q.Good].Id}' with no market.");
            for (int g = 0; g < goods.Count; g++)
                if (goods[g].HouseholdDemandPer1000PerMonth > Fixed.Zero && !hasMarket[g] && !c.Abroad)
                    throw new GameDataException($"City '{c.Id}': consumer good '{goods[g].Id}' needs a market (abroad ports may leave it out, ADR-019).");
            var resources = new bool[goods.Count];
            foreach (var e in endow) resources[e.Good] = true;
            // Plots: ids "<kind>-<n>", ordered by kind (ordinal) then n, so the order never depends on JSON key order.
            var plotIds = new List<string>();
            var plotKinds = new List<string>();
            foreach (var kind in (c.Plots?.Keys ?? Enumerable.Empty<string>()).OrderBy(k => k, StringComparer.Ordinal))
            {
                if (!PlotKindNames.Contains(kind)) throw new GameDataException($"City '{c.Id}': unknown plot kind '{kind}'.");
                for (int n = 1; n <= c.Plots![kind]; n++) { plotIds.Add($"{kind}-{n}"); plotKinds.Add(kind); }
            }
            return new City(i, c.Id, c.Name, c.Population1770, Fixed.FromDecimal(c.AnnualPopulationGrowth),
                initial, target, hasMarket, endow, inds, resources, c.MapX, c.MapY, plotIds.ToArray(), plotKinds.ToArray())
            { Abroad = c.Abroad, Region = c.Region, IndustrialDemand = industrial };
        }).ToList();
        int C(string id)
        {
            int i = citiesSorted.FindIndex(c => string.Equals(c.Id, id, StringComparison.Ordinal));
            if (i < 0) throw new GameDataException($"Unknown city id '{id}'.");
            return i;
        }

        trendList = trendList.Select(t => t.CityIds is null ? t : t with
        {
            Applies = Enumerable.Range(0, cities.Count).Select(ci => t.CityIds.Contains(cities[ci].Id, StringComparer.Ordinal)).ToArray(),
        }).ToList();
        foreach (var t in trendList)
            foreach (var id in t.CityIds ?? Array.Empty<string>()) C(id);
        var modes = economy.TransportModes ?? new Dictionary<string, TransportModeFile>();
        var links = linkFiles
            .Select(l =>
            {
                int a = C(l.From), b = C(l.To);
                if (a == b) throw new GameDataException($"Link {l.From}->{l.To} is a self-loop.");
                if (l.Eras is null || l.Eras.Count == 0) throw new GameDataException($"Link {l.From}->{l.To}: needs at least one era.");
                var eras = l.Eras.OrderBy(e => e.FromYear).Select(e =>
                {
                    if (!modes.TryGetValue(e.Mode, out var m)) throw new GameDataException($"Link {l.From}->{l.To}: unknown transport mode '{e.Mode}'.");
                    if (e.LagDays < 1 || e.Miles <= 0 || e.CapacityTonnesPerMonth <= 0)
                        throw new GameDataException($"Link {l.From}->{l.To} ({e.FromYear}): bad miles, lag or capacity.");
                    if (e.FreightMultiplier <= 0) throw new GameDataException($"Link {l.From}->{l.To} ({e.FromYear}): freightMultiplier must be > 0.");
                    // An era's freightMultiplier scales the mode's rates, e.g. war-time freight and insurance (1814 colliers).
                    var fm = Fixed.FromDecimal(e.FreightMultiplier);
                    return new LinkEra(e.FromYear, e.Mode, e.Miles, e.LagDays, e.CapacityTonnesPerMonth,
                        fm.MulRound(e.Miles * m.BulkFarthingsPerTonMile + m.TerminalFarthingsPerTonne),
                        fm.MulRound(e.Miles * m.MerchandiseFarthingsPerTonMile + m.TerminalFarthingsPerTonne),
                        Fixed.FromDecimal(m.CongestionPremium), e.Notes)
                    { PrivateTrade = e.PrivateTrade, LossRate = Fixed.FromDecimal(e.LossRate) };
                }).ToArray();
                if (eras.Select(e => e.FromYear).Distinct().Count() != eras.Length)
                    throw new GameDataException($"Link {l.From}->{l.To}: two eras start in the same year.");
                return (a: Math2.MinInt(a, b), b: Math2.MaxInt(a, b), eras, tel: l.TelegraphYear ?? 0);
            })
            .OrderBy(x => x.a).ThenBy(x => x.b)
            .Select((x, i) => new Link(i, x.a, x.b, x.eras) { TelegraphYear = x.tel })
            .ToList();
        for (int i = 1; i < links.Count; i++)
            if (links[i].CityA == links[i - 1].CityA && links[i].CityB == links[i - 1].CityB)
                throw new GameDataException("Two links join the same pair of towns; use eras for a change of mode.");

        var eco = new Economy(economy.StartYear,
            Fixed.FromDecimal(economy.PriceFlexibility),
            Fixed.FromDecimal(economy.PriceFloorFactor),
            Fixed.FromDecimal(economy.PriceCeilingFactor),
            Fixed.FromDecimal(economy.TraderShareOfStockPerMonth),
            Fixed.FromDecimal(economy.MinArbitrageMargin),
            Fixed.FromDecimal(economy.BackgroundCostMultiplier),
            Fixed.FromDecimal(economy.BidAskSpread))
        {
            PriceAdjustmentPerMonth = economy.PriceAdjustmentPerMonth is decimal a ? Fixed.FromDecimal(a) : Fixed.One,
            MarketFeeShare = Fixed.FromDecimal(economy.MarketFeeShare),
            CongestionThreshold = Fixed.FromDecimal(economy.CongestionThreshold),
            InsuranceLoading = Fixed.FromDecimal(economy.InsuranceLoading),
            FamilySpanOfControl = economy.FamilySpanOfControl,
            ManagerSalaryPerMonthFarthings = economy.ManagerSalaryPerMonthFarthings,
            AgencyFeeFarthings = economy.AgencyFeeFarthings, AgencyUpkeepPerMonthFarthings = economy.AgencyUpkeepPerMonthFarthings,
            AbsorptionShare = Fixed.FromDecimal(economy.AbsorptionShare), OfferPriceWeight = Fixed.FromDecimal(economy.OfferPriceWeight),
            DealerDiscount = Fixed.FromDecimal(economy.DealerDiscount), WarehouseBaseTonnes = economy.WarehouseBaseTonnes,
            WarehouseUpkeepPerMonthFarthings = economy.WarehouseUpkeepPerMonthFarthings, StoragePerTonneMonthFarthings = economy.StoragePerTonneMonthFarthings,
            WarehouseExpandTonnes = economy.WarehouseExpandTonnes, WarehouseExpandFarthings = economy.WarehouseExpandFarthings,
            AgencyLossPerSpan = Fixed.FromDecimal(economy.AgencyLossPerSpan),
            AgencyLossCap = Fixed.FromDecimal(economy.AgencyLossCap),
            AgencyLossExponent = economy.AgencyLossExponent,
            RunHysteresis = Fixed.FromDecimal(economy.RunHysteresis),
            SpreadDepthExponent = Fixed.FromDecimal(economy.SpreadDepthExponent),
            BidAskSpreadMax = Fixed.FromDecimal(economy.BidAskSpreadMax),
            RestartCostMonthsOfWages = Fixed.FromDecimal(economy.RestartCostMonthsOfWages),
            StockCarryShareOfBankRate = Fixed.FromDecimal(economy.StockCarryShareOfBankRate),
            IncumbentMode = economy.IncumbentMode,
            IncumbentShare = Fixed.FromDecimal(economy.IncumbentShare),
            IncumbentSmoothBand = Fixed.FromDecimal(economy.IncumbentSmoothBand),
            IncumbentExitPerMonth = Fixed.FromDecimal(economy.IncumbentExitPerMonth),
            IncumbentTechLocked = economy.IncumbentTechLocked,
            IncumbentCrowdOut = Fixed.FromDecimal(economy.IncumbentCrowdOut),
            IncumbentOnTop = economy.IncumbentOnTop,
            CarriersPayWedge = economy.CarriersPayWedge,
            WorksProfitOnSales = economy.WorksProfitOnSales,
            BackgroundSmoothBand = Fixed.FromDecimal(economy.BackgroundSmoothBand),
            CarrierFlowMemory = Fixed.FromDecimal(economy.CarrierFlowMemory),
            CarrierDeepMarketShare = Fixed.FromDecimal(economy.CarrierDeepMarketShare),
            CarrierYieldMultiplier = Fixed.FromDecimal(economy.CarrierYieldMultiplier),
            CreditCollateralShare = Fixed.FromDecimal(economy.CreditCollateralShare),
            CreditInterestAnnual = Fixed.FromDecimal(economy.CreditInterestAnnual),
            ConstructionBill = ConstructionBillOf(economy.ConstructionBill, G),
        };
        if (eco.PriceFlexibility == Fixed.One || eco.PriceFlexibility <= Fixed.Zero)
            throw new GameDataException("economy: priceFlexibility must be > 0 and ≠ 1 (the trade-cost integral divides by 1 − η).");
        if (eco.PriceFloorFactor <= Fixed.Zero || eco.PriceCeilingFactor <= Fixed.One)
            throw new GameDataException("economy: price floor must be > 0 and ceiling > 1.");

        var btSorted = (buildingFiles ?? Array.Empty<BuildingTypeFile>()).OrderBy(b => b.Id, StringComparer.Ordinal).ToList();
        RequireUnique(btSorted.Select(b => b.Id), "building type");
        var buildingTypes = btSorted.Select((b, i) =>
        {
            if (b.BuildCostFarthings <= 0 || b.WagesPerMonthFarthings < 0 || b.BatchesPerMonth <= 0)
                throw new GameDataException($"Building type '{b.Id}': bad cost, wages or capacity.");
            foreach (var k in b.PlotKinds ?? Array.Empty<string>())
                if (!PlotKindNames.Contains(k)) throw new GameDataException($"Building '{b.Id}': unknown plot kind '{k}'.");
            return new BuildingType(i, b.Id, b.Name, R(b.Recipe), b.BuildCostFarthings, b.WagesPerMonthFarthings,
                b.BatchesPerMonth, b.RequiresResource is null ? -1 : G(b.RequiresResource),
                (b.PlotKinds ?? Array.Empty<string>()).OrderBy(k => k, StringComparer.Ordinal).ToArray())
            {
                Sector = b.Sector ?? goods[recipes[R(b.Recipe)].Outputs[0].Good].Sector,
                Tier = b.Tier is >= 1 and <= 3 ? b.Tier : throw new GameDataException($"Building type '{b.Id}': tier must be 1, 2 or 3."),
            };
        }).ToList();
        int B(string id)
        {
            int i = btSorted.FindIndex(b => string.Equals(b.Id, id, StringComparison.Ordinal));
            if (i < 0) throw new GameDataException($"Unknown building type '{id}'.");
            return i;
        }

        AiFirmSpec AiSpec(AiFirmFile a)
        {
            var focus = (a.Focus ?? Array.Empty<string>()).Select(B).OrderBy(x => x).ToArray();
            bool[]? goodsDealt = null;
            if (a.TradeGoods is { } tg)
            {
                goodsDealt = new bool[goods.Count];
                if (tg == "focus")
                    foreach (int t in focus)
                    {
                        var r = recipes[buildingTypes[t].Recipe];
                        foreach (var x in r.Inputs) goodsDealt[x.Good] = true;
                        foreach (var x in r.Outputs) goodsDealt[x.Good] = true;
                    }
                else if (tg != "any") throw new GameDataException($"AI house '{a.Id}': tradeGoods must be \"any\" or \"focus\".");
                else goodsDealt = null;
            }
            if (a.MaxOverseas > a.MaxRoutes) throw new GameDataException($"AI house '{a.Id}': maxOverseas exceeds maxRoutes.");
            foreach (var t in a.Towns ?? Array.Empty<string>()) C(t); // unknown town ids fail loudly
            foreach (var k in a.Funding ?? Array.Empty<string>())
                if (Array.IndexOf(AiFirmSpec.FundingKinds, k) < 0)
                    throw new GameDataException($"AI house '{a.Id}': funding '{k}' is not one of {string.Join(", ", AiFirmSpec.FundingKinds)}.");
            if (a.Leverage is < 0m or > 0.9m) throw new GameDataException($"AI house '{a.Id}': leverage must be 0..0.9.");
            return new AiFirmSpec(a.Id, a.Name, a.Cash, C(a.HomeCity))
            {
                Description = a.Description ?? "", Trader = a.Trader, Focus = focus,
                MaxRoutes = a.MaxRoutes ?? (a.Trader ? 8 : 0), MaxOverseas = a.MaxOverseas, Insure = a.Insure,
                MinAnnualReturn = a.MinAnnualReturn is { } m ? Fixed.FromDecimal(m) : null,
                TradeGoods = goodsDealt,
                Leverage = a.Leverage is { } lv ? Fixed.FromDecimal(lv) : Fixed.FromDecimal(0.25m),
                Funding = a.Funding is { Count: > 0 } fu ? fu.ToArray() : AiFirmSpec.DefaultFunding,
                Towns = a.Towns is { Count: > 0 } ts ? Enumerable.Range(0, cities.Count).Select(i => ts.Contains(cities[i].Id)).ToArray() : null,
            };
        }

        var scenario = Scenario.Empty;
        if (scenarioFile != null)
        {
            RequireUnique(scenarioFile.StartOptions.Select(o => o.Id), "start option");
            RequireUnique(scenarioFile.AiFirms.Select(o => o.Id).Append(Scenario.PlayerFirmId), "firm");
            scenario = new Scenario(
                scenarioFile.StartOptions.Select(o => new StartOption(o.Id, o.Name, o.Description, o.Cash, C(o.HomeCity),
                    o.Buildings.Select(b => (C(b.City), B(b.Type))).ToArray())).ToArray(),
                scenarioFile.AiFirms.Select(a => AiSpec(a)).ToArray(),
                scenarioFile.BankruptcyMonths, scenarioFile.AiReviewEveryMonths,
                Fixed.FromDecimal(scenarioFile.AiMinAnnualReturn), Fixed.FromDecimal(scenarioFile.DemolishRefundShare))
            {
                AiPlotReserveShare = Fixed.FromDecimal(scenarioFile.AiPlotReserveShare),
                AiStrategy = scenarioFile.AiStrategy is { } st
                    ? new AiStrategy(Fixed.FromDecimal(st.OutsideFocusHaircut), Fixed.FromDecimal(st.AwayTownHaircut))
                    { RetrenchOnlyLosers = st.RetrenchOnlyLosers, WorkingCapitalReserve = st.WorkingCapitalReserve, DropLosingSellRoutes = st.DropLosingSellRoutes }
                    : null,
                DefaultAiHouses = scenarioFile.DefaultAiHouses ?? scenarioFile.AiFirms.Count,
                AiDifficulties = scenarioFile.AiDifficulties is { Count: > 0 } ds
                    ? ds.Select(d => new AiDifficulty(d.Id, d.Name, d.Description ?? "", d.ReviewEveryMonths, d.TradeReviewEveryMonths,
                        Fixed.FromDecimal(d.HurdleAdd), d.ChoiceSpread, d.LotStockDivisor, Fixed.FromDecimal(d.RouteShare),
                        Fixed.FromDecimal(d.StartCashShare))
                    {
                        CreditUse = Fixed.FromDecimal(d.CreditUse), LeverageScale = Fixed.FromDecimal(d.LeverageScale),
                        PanicCaution = Fixed.FromDecimal(d.PanicCaution), MatchMaturity = d.MatchMaturity,
                    }).ToArray()
                    : new[] { AiDifficulty.Standard(scenarioFile.AiReviewEveryMonths) },
                DefaultAiDifficulty = scenarioFile.DefaultAiDifficulty ?? "normal",
            };
            RequireUnique(scenario.AiDifficulties.Select(d => d.Id), "AI difficulty");
            foreach (var d in scenario.AiDifficulties)
                if (d.ReviewEveryMonths < 1 || d.TradeReviewEveryMonths < 1 || d.ChoiceSpread < 1 || d.LotStockDivisor < 1)
                    throw new GameDataException($"scenario.json: AI difficulty '{d.Id}' needs review periods, choice spread and lot divisor ≥ 1.");
            if (scenario.AiDifficultyIndex(scenario.DefaultAiDifficulty) < 0)
                throw new GameDataException($"scenario.json: defaultAiDifficulty '{scenario.DefaultAiDifficulty}' is not a difficulty.");
            if (scenario.DefaultAiHouses < 0 || scenario.DefaultAiHouses > scenario.AiFirms.Length)
                throw new GameDataException($"scenario.json: defaultAiHouses must be 0..{scenario.AiFirms.Length}.");
        }

        var gd = new GameData
        {
            Goods = goods, Cities = cities, Recipes = recipes, Links = links, Economy = eco,
            BuildingTypes = buildingTypes, Scenario = scenario, Trends = trendList,
        };
        gd.Technology = IRGuild.Sim.Tech.TechnologyData.Implicit(gd);
        return gd;
    }

    private static long Positive(long q, string ctx) =>
        q > 0 ? q : throw new GameDataException($"Recipe '{ctx}': quantities must be > 0.");

    private static void RequireUnique(IEnumerable<string> ids, string kind)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in ids)
            if (!seen.Add(id)) throw new GameDataException($"Duplicate {kind} id '{id}'.");
    }
}

public sealed record Good(int Index, string Id, string Name, string Unit, Fixed WeightTonnes, long BasePriceFarthings,
    Fixed HouseholdDemandPer1000PerMonth, Fixed DemandElasticity)
{
    /// <summary>Bulk goods (coal, grain, raw materials) travel at the cheaper bulk freight rate (ADR-007).</summary>
    public bool Bulk { get; init; }
    /// <summary>First year the good exists (ADR-019): before it its markets are closed, nobody makes, eats or carries it. 0 = always.</summary>
    public int FromYear { get; init; }
    /// <summary>False for goods that cannot be carried between towns (electricity): no carriers, no routes (ADR-019).</summary>
    public bool Tradable { get; init; } = true;
    /// <summary>food, raw_material, intermediate or consumer (goods.json): the stage, drawn as the icon's frame shape.</summary>
    public string Category { get; init; } = "";
    /// <summary>Sector id (sectors.json): list grouping and colour. Empty only in data without sectors.</summary>
    public string Sector { get; init; } = "";
    /// <summary>
    /// Share of a market's stock above its target that is lost each month (spoilage, storage, goods carried off to
    /// markets the model does not represent). Bounds overhangs at roughly surplus ÷ rate. ADR-016.
    /// </summary>
    public Fixed OverhangLossPerMonth { get; init; }
}
public readonly record struct GoodQty(int Good, long Quantity);
/// <summary>A sector: list group and colour (hex "#RRGGBB") shared by its goods and works types.</summary>
public sealed record Sector(int Index, string Id, string Name, string Colour, string Pigment);
/// <summary>
/// A secular trend: from StartYear to EndYear (inclusive) the good's base supply (hinterland output, background
/// industry) or household demand grows each year at Mean + Sd·z, z ~ N(0,1) drawn from the trend's own stream.
/// AnnouncedYear is when it becomes public knowledge (information investments may reveal it earlier, later).
/// </summary>
public sealed record Trend(int Index, string Id, string Name, int Good, bool IsSupply, int StartYear, int EndYear,
    Fixed MeanAnnualGrowth, Fixed AnnualSd, int AnnouncedYear, string Notes)
{
    /// <summary>Towns the trend applies to (ADR-008); null = everywhere.</summary>
    public string[]? CityIds { get; init; }
    /// <summary>Per city index: whether the trend moves that town's supply or demand. Resolved at load.</summary>
    public bool[] Applies { get; init; } = Array.Empty<bool>();
    public bool AppliesTo(int city) => Applies.Length == 0 || Applies[city];
}
public sealed record Recipe(int Index, string Id, string Name, GoodQty[] Inputs, GoodQty[] Outputs, long ConversionCostFarthings);
public readonly record struct Endowment(int Good, long BaseOutputPerMonth, Fixed SupplyElasticity, Fixed AnnualShockSd);
public readonly record struct Industry(int Recipe, long BatchesPerMonth);
public sealed record City(int Index, string Id, string Name, long Population1770, Fixed AnnualPopulationGrowth,
    long[] InitialStock, long[] TargetStock, bool[] HasMarket, Endowment[] Endowments, Industry[] Industries,
    bool[] HasResource, int MapX, int MapY, string[] PlotIds, string[] PlotKinds)
{
    public int PlotIndex(string plotId) => Array.IndexOf(PlotIds, plotId);
    /// <summary>An overseas port (ADR-008): trade only, no plots; prices set by a deep local market.</summary>
    public bool Abroad { get; init; }
    public string? Region { get; init; }
    /// <summary>Background trades' monthly use of each good at the reference price, before town growth (e.g. soap and glass works
    /// buying soda): demand like households', price-elastic with the good's elasticity. 0 for most goods.</summary>
    public long[] IndustrialDemand { get; init; } = Array.Empty<long>();
}
public sealed record BuildingType(int Index, string Id, string Name, int Recipe, long BuildCostFarthings,
    long WagesPerMonthFarthings, long BatchesPerMonth, int RequiresResource, string[] PlotKinds)
{
    /// <summary>Sector id (sectors.json): its own, or its recipe's main output's.</summary>
    public string Sector { get; init; } = "";
    /// <summary>Complexity tier 1–3 (ADR-036): the know-how needed to build one (dynasty.json knowHow.tierThresholds).</summary>
    public int Tier { get; init; } = 1;
    /// <summary>True if this building may stand on a plot of the given kind. No kinds listed means any plot.</summary>
    public bool FitsPlot(string kind) => PlotKinds.Length == 0 || Array.IndexOf(PlotKinds, kind) >= 0;
    /// <summary>Plot kinds a new works of this type with method m may stand on: the method's own list, else the type's (ADR-041).</summary>
    public string[] PlotKindsFor(Tech.Method? m) => m is { PlotKinds.Length: > 0 } ? m.PlotKinds : PlotKinds;
    public bool FitsPlot(string kind, Tech.Method? m) { var k = PlotKindsFor(m); return k.Length == 0 || Array.IndexOf(k, kind) >= 0; }
}
/// <summary>Cheapest path between two towns for one freight class, at uncongested rates (ADR-007).</summary>
public sealed record PathInfo(bool Reachable, long CostFarthingsPerTonne, int LagDays, int[] Cities, int[] Links)
{
    public static readonly PathInfo Unreachable = new(false, 0, 0, Array.Empty<int>(), Array.Empty<int>());
}
public sealed record StartOption(string Id, string Name, string Description, long Cash, int HomeCity, (int City, int Type)[] Buildings);
public sealed record AiFirmSpec(string Id, string Name, long Cash, int HomeCity)
{
    public string Description { get; init; } = "";
    /// <summary>Building types this house specialises in (sorted). Empty: generalist.</summary>
    public int[] Focus { get; init; } = Array.Empty<int>();
    /// <summary>A trading house: runs buy-and-sell routes instead of building works.</summary>
    public bool Trader { get; init; }
    /// <summary>Most buy-and-sell ventures the house runs at once (0: none, beyond shipping its own output).</summary>
    public int MaxRoutes { get; init; }
    /// <summary>Of those, most that touch an overseas port (ADR-008).</summary>
    public int MaxOverseas { get; init; }
    /// <summary>Insures its overseas cargoes with the underwriters.</summary>
    public bool Insure { get; init; }
    /// <summary>Hurdle rate on new works and ventures; null = <see cref="Scenario.AiMinAnnualReturn"/>.</summary>
    public Fixed? MinAnnualReturn { get; init; }
    /// <summary>Goods the house deals in, by good index; null = any good.</summary>
    public bool[]? TradeGoods { get; init; }
    /// <summary>Towns where the house may build, by city index; null = anywhere. A family firm works where it lives.</summary>
    public bool[]? Towns { get; init; }
    public bool BuildsIn(int city) => Towns is null || Towns[city];
    /// <summary>The house's temperament towards debt (ADR-014): most debt it will carry as a share of its assets.</summary>
    public Fixed Leverage { get; init; } = Fixed.FromDecimal(0.25m);
    /// <summary>Where it raises money, in order of preference: bill, mortgage (on its works), land, kin, partner.</summary>
    public string[] Funding { get; init; } = DefaultFunding;
    public static readonly string[] FundingKinds = { "bill", "mortgage", "land", "kin", "partner" };
    public static readonly string[] DefaultFunding = { "bill", "mortgage", "kin" };
    public bool DealsIn(int good) => TradeGoods is null || TradeGoods[good];

    /// <summary>A house with no scenario entry: builds anything, no ventures.</summary>
    public static readonly AiFirmSpec Generalist = new("", "", 0, 0);
}
/// <summary>
/// How capable the rival houses are (ADR-015): how often they review, how far down their list of good projects they
/// may pick, their hurdle, how many ventures they run and how large, and their opening capital. Skill and caution only:
/// no difficulty changes what anything costs or what the houses can see.
/// </summary>
public sealed record AiDifficulty(string Id, string Name, string Description, int ReviewEveryMonths, int TradeReviewEveryMonths,
    Fixed HurdleAdd, int ChoiceSpread, int LotStockDivisor, Fixed RouteShare, Fixed StartCashShare)
{
    /// <summary>Share of the bankers' line the house will spend on new works (0 = cash only).</summary>
    public Fixed CreditUse { get; init; } = Fixed.Zero;
    /// <summary>Scales each house's leverage target (ADR-014).</summary>
    public Fixed LeverageScale { get; init; } = Fixed.One;
    /// <summary>0..1: how far the house reads the money market. When banks are stretched or in panic it borrows less (target
    /// × (1 − caution × stress)) and holds more cash (reserve × (1 + 2 × caution × stress)).</summary>
    public Fixed PanicCaution { get; init; } = Fixed.Zero;
    /// <summary>Funds plant with long money (mortgages, partners) before bills, whatever its temperament.</summary>
    public bool MatchMaturity { get; init; }
    /// <summary>The Phase 1 behaviour, for data without difficulties.</summary>
    public static AiDifficulty Standard(int reviewEvery) =>
        new("normal", "Normal", "", reviewEvery, 1, Fixed.Zero, 3, 40, Fixed.One, Fixed.One);
}
public sealed record Scenario(StartOption[] StartOptions, AiFirmSpec[] AiFirms, int BankruptcyMonths,
    int AiReviewEveryMonths, Fixed AiMinAnnualReturn, Fixed DemolishRefundShare)
{
    public const string PlayerFirmId = "player";
    /// <summary>AI firms won't take a plot if that would leave less than this share of a town's suitable plots free (room for the player).</summary>
    public Fixed AiPlotReserveShare { get; init; } = Fixed.Zero;
    /// <summary>Rival houses in a new game unless the setup says otherwise (the first N of <see cref="AiFirms"/>).</summary>
    public int DefaultAiHouses { get; init; }
    /// <summary>Open sector choice (ADR-035); null = the ADR-015 rule (own trades and towns only, other trades after two idle years).</summary>
    public AiStrategy? AiStrategy { get; init; }
    /// <summary>Rival skill levels, easiest first (ADR-015).</summary>
    public AiDifficulty[] AiDifficulties { get; init; } = { AiDifficulty.Standard(3) };
    public string DefaultAiDifficulty { get; init; } = "normal";
    public int AiDifficultyIndex(string id)
    {
        for (int i = 0; i < AiDifficulties.Length; i++) if (AiDifficulties[i].Id == id) return i;
        return -1;
    }
    public static readonly Scenario Empty = new(Array.Empty<StartOption>(), Array.Empty<AiFirmSpec>(), 6, 3, Fixed.Zero, Fixed.Zero);
}
/// <summary>
/// ADR-035: a house may build any trade in any home town. Expected returns outside its own trades are judged at (1 − OutsideFocusHaircut)
/// (waived after two idle years), and in towns outside its list at (1 − AwayTownHaircut), against the same hurdle and in the same ranking.
/// </summary>
public sealed record AiStrategy(Fixed OutsideFocusHaircut, Fixed AwayTownHaircut)
{
    /// <summary>A house short of cash sells only works losing money on their own smoothed accounts.</summary>
    public bool RetrenchOnlyLosers { get; init; }
    /// <summary>Reserve = 3 months of the works' whole outlay (inputs, wages, running); a new works must also cover its own 3 months.</summary>
    public bool WorkingCapitalReserve { get; init; }
    /// <summary>Routes selling own output elsewhere are dropped once the far bid less carriage no longer beats home.</summary>
    public bool DropLosingSellRoutes { get; init; }
}
public sealed record Link(int Index, int CityA, int CityB, LinkEra[] Eras)
{
    /// <summary>Year the telegraph (or a submarine cable) joins the two ends; 0 = never (ADR-023).</summary>
    public int TelegraphYear { get; init; }
}
/// <summary>A link as worked from FromYear: freight per tonne for bulk and merchandise (miles × rate + terminal charges).</summary>
public sealed record LinkEra(int FromYear, string Mode, long Miles, int LagDays, long CapacityTonnesPerMonth,
    long BulkFarthingsPerTonne, long MerchandiseFarthingsPerTonne, Fixed CongestionPremium, string? Notes)
{
    /// <summary>False while a chartered monopoly (e.g. the East India Company) shuts private firms out (ADR-008).</summary>
    public bool PrivateTrade { get; init; } = true;
    /// <summary>Chance a cargo is lost on the passage (wreck, capture).</summary>
    public Fixed LossRate { get; init; } = Fixed.Zero;
}
public sealed record Economy(int StartYear, Fixed PriceFlexibility, Fixed PriceFloorFactor, Fixed PriceCeilingFactor,
    Fixed TraderShareOfStockPerMonth, Fixed MinArbitrageMargin, Fixed BackgroundCostMultiplier, Fixed BidAskSpread)
{
    /// <summary>Share of the gap to the stock-implied price that the posted price closes each month (1 = no smoothing).</summary>
    public Fixed PriceAdjustmentPerMonth { get; init; } = Fixed.One;
    /// <summary>Fee on every market purchase and sale by a firm (brokerage, search, carting), on top of the spread.</summary>
    public Fixed MarketFeeShare { get; init; } = Fixed.Zero;
    /// <summary>Works and routes a family runs itself (ADR-005). 0 disables management costs. Family managers will raise it.</summary>
    public int FamilySpanOfControl { get; init; }
    /// <summary>Salary of a hired manager (works) or agent (route), per establishment beyond the span.</summary>
    public long ManagerSalaryPerMonthFarthings { get; init; }
    /// <summary>Opening an overseas agency (ADR-024): the agent's engagement, passage and first commission.</summary>
    public long AgencyFeeFarthings { get; init; }
    /// <summary>An agency's standing cost per month (clerk, correspondence, retainer).</summary>
    public long AgencyUpkeepPerMonthFarthings { get; init; }
    /// <summary>ADR-027 paced selling: share θ of a market's last-week offtake that goods on offer may fill each week.
    /// 0 = goods on offer fill at once (instant selling, the pre-ADR-027 rule).</summary>
    public Fixed AbsorptionShare { get; init; } = Fixed.Zero;
    /// <summary>κ: weight of all firms' goods on offer in the stock the price reads (S + κ·OnOffer).</summary>
    public Fixed OfferPriceWeight { get; init; } = Fixed.Zero;
    /// <summary>Discount under the bid for an instant sale to the dealers (SellCommand, AI cash calls).</summary>
    public Fixed DealerDiscount { get; init; } = Fixed.Zero;
    /// <summary>Warehouse capacity every firm starts with in each town, tonnes (0 = unlimited).</summary>
    public long WarehouseBaseTonnes { get; init; }
    /// <summary>Monthly upkeep of a warehouse in a town where the firm holds goods.</summary>
    public long WarehouseUpkeepPerMonthFarthings { get; init; }
    /// <summary>Monthly charge per tonne held above capacity.</summary>
    public long StoragePerTonneMonthFarthings { get; init; }
    public long WarehouseExpandTonnes { get; init; }
    public long WarehouseExpandFarthings { get; init; }
    /// <summary>Output lost at hired-managed establishments per span's worth of them (shirking, pilferage, slow decisions).</summary>
    public Fixed AgencyLossPerSpan { get; init; } = Fixed.Zero;
    public Fixed AgencyLossCap { get; init; } = Fixed.Zero;
    /// <summary>Convexity of the agency loss in managed load: loss = perSpan × (managed / span)^exponent, capped (1 = linear, ADR-005).</summary>
    public int AgencyLossExponent { get; init; } = 1;
    /// <summary>Stop/restart band for auto-selling works, as a share of a batch's output value: a running works stops only when its
    /// margin falls below −band, an idle one restarts only above +band (no week-to-week chatter at the break-even price).</summary>
    public Fixed RunHysteresis { get; init; }
    /// <summary>ADR-025: spread = bidAskSpread · (deepest British market's stock / this market's)^κ, capped at bidAskSpreadMax (κ = 0: uniform).</summary>
    public Fixed SpreadDepthExponent { get; init; }
    public Fixed BidAskSpreadMax { get; init; } = Fixed.One;
    /// <summary>ADR-025: an idle auto-selling works pays this many months of its wages to start again (relighting, re-manning).</summary>
    public Fixed RestartCostMonthsOfWages { get; init; }
    /// <summary>ADR-025: monthly charge on stock held and goods on the road, as a share of the bank rate (working capital).</summary>
    public Fixed StockCarryShareOfBankRate { get; init; }
    /// <summary>Incumbent-industry experiment (ADR-031 draft). 0 = background workshops run only when they pay (as before);
    /// 1 = incumbents always run at capacity; 2 = utilisation falls smoothly to 0 as the margin falls to −band × unit cost;
    /// 3 = as 4, and capacity exits at incumbentExitPerMonth while they lose money (no re-entry);
    /// 4 = always staffed (running cost sunk) but run only while outputs cover materials.</summary>
    public int IncumbentMode { get; init; }
    /// <summary>Share of each town's background capacity run by incumbents (see IncumbentOnTop).</summary>
    public Fixed IncumbentShare { get; init; } = Fixed.One;
    public Fixed IncumbentSmoothBand { get; init; }
    public Fixed IncumbentExitPerMonth { get; init; }
    /// <summary>Incumbents keep the base method's cost and output (no technique diffusion).</summary>
    public bool IncumbentTechLocked { get; init; }
    /// <summary>Share of firms' output of the good in the town that displaces incumbent capacity (the historical path minus modern output).</summary>
    public Fixed IncumbentCrowdOut { get; init; }
    /// <summary>false: incumbents take incumbentShare of the background's capacity; true: the background keeps all of it and
    /// incumbents add incumbentShare on top.</summary>
    public bool IncumbentOnTop { get; init; }
    /// <summary>Background trading house (ADR-031 draft): carriers need the market wedge at both ends on top of their margin.</summary>
    public bool CarriersPayWedge { get; init; }
    /// <summary>Honest works books: a works selling locally counts as profit only the share of its month's output that the
    /// firm actually sold in that town; the build estimate sells only what the town absorbs in a month.</summary>
    public bool WorksProfitOnSales { get; init; }
    /// <summary>Background workshops run full while a batch pays and taper to 0 at margin −b·c (c = unit cost); 0 = on/off at break-even.</summary>
    public Fixed BackgroundSmoothBand { get; init; }
    /// <summary>Carriers' damped controller (0 = off): the standing flow is a slow average of past flows (this weight a week)
    /// plus traderShareOfStockPerMonth × the gap-closing quantity, instead of integrating the gap (which oscillates).</summary>
    public Fixed CarrierFlowMemory { get; init; }
    /// <summary>Carriers' margin and market fee in the deepest markets, as a share of the full rate (0 = off, full everywhere);
    /// rises linearly with the market's spread to the full rate at bidAskSpreadMax.</summary>
    public Fixed CarrierDeepMarketShare { get; init; }
    /// <summary>On a lane (link, direction, good) where a non-AI firm has goods on the road, carriers trade only a gap above this
    /// multiple of their own cost (carriage + margin + loss + wedges); 0 = they never step back.</summary>
    public Fixed CarrierYieldMultiplier { get; init; }
    /// <summary>Share of plant (half build cost per level) and stock (local value) that bankers lend against (ADR-006).</summary>
    public Fixed CreditCollateralShare { get; init; } = Fixed.Zero;
    /// <summary>Annual interest on overdrafts. Usury Laws capped it at 5% until 1833 (bills) and 1854 (all loans).</summary>
    public Fixed CreditInterestAnnual { get; init; } = Fixed.Zero;
    /// <summary>Share of a link's weekly capacity in use above which freight rates rise (congestion premium, ADR-007).</summary>
    public Fixed CongestionThreshold { get; init; } = Fixed.FromDecimal(0.8m);
    /// <summary>Marine premium = loss rate × loading × cargo value (underwriters' margin, ADR-008).</summary>
    public Fixed InsuranceLoading { get; init; } = Fixed.FromDecimal(1.3m);
    /// <summary>ADR-038 construction bill; null = works are paid for wholly in cash.</summary>
    public ConstructionBill? ConstructionBill { get; init; }
}

/// <summary>ADR-038: shares of a works' capital cost paid in goods (bought at the town's market), in canonical good order.</summary>
public sealed record ConstructionBill(int[] Goods, Fixed[] Shares, Fixed ShortfallPremium, Fixed MaxShareOfStock)
{
    public Fixed TotalShare
    {
        get { var t = Fixed.Zero; foreach (var x in Shares) t += x; return t; }
    }
}

public sealed class GameDataException(string message) : Exception(message);

internal static class Math2
{
    /// <summary>a + b for non-negative quantities, saturating at long.MaxValue instead of overflowing.</summary>
    public static long SatAdd(long a, long b) => b > 0 && a > long.MaxValue - b ? long.MaxValue : a + b;
    public static int MinInt(int a, int b) => a < b ? a : b;
    public static int MaxInt(int a, int b) => a > b ? a : b;
    public static long MinLong(long a, long b) => a < b ? a : b;
    public static long MaxLong(long a, long b) => a > b ? a : b;
}
