using System.Text.Json;
using System.Text.Json.Serialization;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;

namespace IRGuild.Sim.Dynasty;

// Raw shape of data/game/dynasty.json (schema: data/schemas/game/dynasty.schema.json). camelCase keys.
// Money in farthings, rates per year, shares in [0, 1]. Every block carries `calibration`.

public sealed class DynastyFile
{
    public string Calibration { get; init; } = "";
    public List<IndustryDef> Industries { get; init; } = new();
    public DemographyDef Demography { get; init; } = new();
    public KnowHowDef KnowHow { get; init; } = new();
    public ManagersDef Managers { get; init; } = new();
    /// <summary>Hired expert managers (ADR-036); absent = none can be hired.</summary>
    public ExpertsDef Experts { get; init; } = new();
    public MarriageDef Marriage { get; init; } = new();
    public StatusDef Status { get; init; } = new();
    public NamesDef Names { get; init; } = new();
    public List<FamilySpec> StartOptions { get; init; } = new();
    public List<FamilySpec> AiFamilies { get; init; } = new();
    public FamilySpec? DefaultAiFamily { get; init; }
    public List<BackgroundTemplate> BackgroundFamilies { get; init; } = new();
    public TraitsDef Traits { get; init; } = new();
    public SeatsDef Seats { get; init; } = new();
}

/// <summary>Country seats: where a family's estate sits on the Britain map (map units of client/assets/map/britain_layout.json).</summary>
public sealed class SeatsDef
{
    public string Calibration { get; init; } = "";
    /// <summary>Largest offset, in map units, of a seat from its county point (so neighbours do not overlap).</summary>
    public int Jitter { get; init; }
    public List<string> Stems { get; init; } = new();
    public List<string> Endings { get; init; } = new();
    public List<string> Kinds { get; init; } = new();
    public List<CountyDef> Counties { get; init; } = new();
}

public sealed class CountyDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public int X { get; init; }
    public int Y { get; init; }
    /// <summary>Home towns (city ids) whose families settle here.</summary>
    public List<string> Near { get; init; } = new();
}

/// <summary>Character traits (ADR-013 addendum "Character traits"): drawn at birth, partly inherited, small effects.</summary>
public sealed class TraitsDef
{
    public string Calibration { get; init; } = "";
    /// <summary>Chance that a child takes each heritable trait a parent has (each parent separately).</summary>
    public decimal InheritChance { get; init; } = 0.3m;
    public int MaxPerPerson { get; init; } = 3;
    /// <summary>A person with no trait drawn gets one flavour trait (so everyone has at least one).</summary>
    public int MinPerPerson { get; init; } = 1;
    public List<TraitDef> List { get; init; } = new();
    /// <summary>Probe knob (empty in play): every member of a firm house carries these traits. Used by dynasty-report --force-trait.</summary>
    public List<string> ForceOnFirmHouses { get; init; } = new();
}

public sealed class TraitDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    /// <summary>specialisation | politics | consumption | health | flavour.</summary>
    public string Category { get; init; } = "flavour";
    public string Description { get; init; } = "";
    /// <summary>Chance a newborn draws it fresh (before inheritance), times classBoost for its birth class.</summary>
    public decimal Prevalence { get; init; }
    public bool Heritable { get; init; }
    /// <summary>Traits sharing a group exclude each other (e.g. innovator / old_fashioned).</summary>
    public string? Group { get; init; }
    public Dictionary<string, decimal> ClassBoost { get; init; } = new();
    /// <summary>
    /// Effects (missing = neutral). Multipliers: drawings, learn (in `industries`, all if empty), mortality, fertility, landRent,
    /// retrofitCost, aiRetrofit, aiLeverage, oratory, patronage, officeStatus, tradeDecay. Additive: magistrateSigma (bar shift),
    /// statusPerYear, minMethodAge (years an AI head waits before re-equipping with a method), gambleLossChance, gambleLossShare,
    /// gambleWinChance, gambleWinShare, leaning (−1 radical … +1 ultra-Tory), earlyAccessYears.
    /// </summary>
    public Dictionary<string, decimal> Effects { get; init; } = new();
    public List<string> Industries { get; init; } = new();
}

public sealed class IndustryDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public List<string> BuildingTypes { get; init; } = new();
    /// <summary>Industries whose know-how combines well with this one in a marriage (the A matrix of the note, symmetric).</summary>
    public List<string> Complements { get; init; } = new();
}

public sealed class AgeRate
{
    public int ToAge { get; init; }
    public decimal Rate { get; init; }
}

/// <summary>A value at a year; between points it is interpolated linearly, outside them held flat.</summary>
public sealed class YearValue
{
    public int Year { get; init; }
    public decimal Value { get; init; }
}

public sealed class DemographyDef
{
    public string Calibration { get; init; } = "";
    /// <summary>Annual death probability for ages below ToAge (first matching band).</summary>
    public List<AgeRate> Mortality { get; init; } = new();
    public int FertileFromAge { get; init; } = 18;
    public int FertileToAge { get; init; } = 44;
    public decimal AnnualBirthRate { get; init; } = 0.3m;
    public decimal MaleBirthShare { get; init; } = 0.512m;
    public int AdultAge { get; init; } = 16;
    public int HeadMinAge { get; init; } = 18;
    /// <summary>Younger sons who neither head, are heir, nor run a works leave the family's books at this age (with wife and children).</summary>
    public int DepartAge { get; init; } = 26;
    /// <summary>Multiplier on every mortality band by calendar year (the mortality decline). Empty = 1.</summary>
    public List<YearValue> MortalityTrend { get; init; } = new();
    /// <summary>Multiplier on the birth rate by calendar year (the fertility transition). Empty = 1.</summary>
    public List<YearValue> FertilityTrend { get; init; } = new();
    /// <summary>Share of women who never bear a child (primary sterility; fixed per woman from the seed).</summary>
    public decimal SterileShare { get; init; }
}

public sealed class KnowHowDef
{
    public string Calibration { get; init; } = "";
    /// <summary>Know-how at which an industry counts as "at the frontier" for the family.</summary>
    public decimal FrontierThreshold { get; init; } = 0.6m;
    public decimal LearnByDoingPerYear { get; init; } = 0.25m;
    public decimal TeachRatePerYear { get; init; } = 0.15m;
    public decimal ApprenticeTeachMultiplier { get; init; } = 2m;
    public int TeachFromAge { get; init; } = 12;
    public int TeachToAge { get; init; } = 24;
    public decimal DecayPerYear { get; init; } = 0.05m;
    /// <summary>Industries one adult can keep practising (head's attention); others decay.</summary>
    public int AttentionIndustries { get; init; } = 2;
    /// <summary>A son-in-law's know-how counts at this discount in the family's frontier test.</summary>
    public decimal SonInLawFamilyDiscount { get; init; } = 0.6m;
    public decimal HiredManagerKnowHow { get; init; } = 0.6m;
    /// <summary>Output share kept with zero know-how; full output at the frontier threshold.</summary>
    public decimal ProductivityFloor { get; init; } = 0.85m;
    /// <summary>Hired agency loss rises by this share times the owner's know-how gap (he cannot judge the work).</summary>
    public decimal OwnerGapAgencyLoss { get; init; } = 0.5m;

    // ADR-036: complexity tiers. Empty TierThresholds = no build gate and no practice ceilings (the pre-036 rules).
    public string TierCalibration { get; init; } = "";
    /// <summary>Know-how needed to build a works of tier 1, 2, 3.</summary>
    public List<decimal> TierThresholds { get; init; } = new();
    /// <summary>Highest know-how that running a works of tier 1, 2, 3 can teach.</summary>
    public List<decimal> TierCeilings { get; init; } = new();
    /// <summary>Learning by doing rises by this much a year for each further works the family runs in the industry...</summary>
    public decimal LearnPerExtraWorks { get; init; }
    /// <summary>...up to this rate.</summary>
    public decimal LearnByDoingMax { get; init; } = 0.25m;
    /// <summary>Related (complement) know-how counts towards the gate at this share, capped at SpilloverCap.</summary>
    public decimal SpilloverShare { get; init; }
    public decimal SpilloverCap { get; init; }
    /// <summary>Tier-3 works a qualified head of family can run himself; every other one needs its own qualified manager.</summary>
    public int HeadTopTierWorks { get; init; } = 2;
}

/// <summary>Hired expert managers (ADR-036): poached from running works, they carry that works' tier of know-how.</summary>
public sealed class ExpertsDef
{
    public string Calibration { get; init; } = "";
    /// <summary>Know-how of a manager hired out of a works of tier 1, 2, 3. Empty = no experts.</summary>
    public List<decimal> KnowHowByTier { get; init; } = new();
    /// <summary>Hireable managers per running works of that tier in the town.</summary>
    public int PerWorks { get; init; } = 1;
    /// <summary>A firm's own works counts towards its town's pool only after this many years (managers of its own take bringing on).</summary>
    public int OwnWorksTrainYears { get; init; }
    public long SalaryBasePerMonthFarthings { get; init; }
    /// <summary>Salary = base × (1 + quadratic × k²).</summary>
    public decimal SalaryQuadratic { get; init; }
    /// <summary>The family's head learns from its experts in their industry at this rate a year (towards the expert's know-how).</summary>
    public decimal TeachPerYear { get; init; }
}

public sealed class ManagersDef
{
    public string Calibration { get; init; } = "";
    public decimal SonInLawLambdaMin { get; init; } = 0.4m;
    public decimal SonInLawLambdaMax { get; init; } = 0.8m;
    public decimal SonInLawLambdaBase { get; init; } = 0.5m;
    public decimal LambdaPerChild { get; init; } = 0.05m;
    public decimal LambdaPerSurplus { get; init; } = 0.1m;
    public decimal WidowerLambdaFactor { get; init; } = 0.5m;
    public decimal DismissalLambdaPenalty { get; init; } = 0.2m;
    /// <summary>Share of the family's status stock lost when it dismisses a son-in-law (a public quarrel).</summary>
    public decimal DismissalStatusCost { get; init; } = 0.03m;
}

public sealed class MarriageDef
{
    public string Calibration { get; init; } = "";
    public int WomenFromAge { get; init; } = 18;
    public int WomenToAge { get; init; } = 35;
    /// <summary>Upper age for widows in the market (0 = same as WomenToAge).</summary>
    public int WidowToAge { get; init; }
    public int MenFromAge { get; init; } = 21;
    public int MenToAge { get; init; } = 45;
    /// <summary>Chance an eligible single is "in the market" in a given year (search friction).</summary>
    public decimal AnnualMeetRate { get; init; } = 0.55m;
    public decimal StatusComplementarity { get; init; } = 1.0m;     // a
    public decimal StatusForMoney { get; init; } = 0.4m;            // b
    public decimal KnowHowComplementarity { get; init; } = 0.3m;    // c
    /// <summary>Surplus bonus when both families are of the same business or professional class (occupational endogamy).</summary>
    public decimal SameTradeNetwork { get; init; }
    public decimal SameDenomination { get; init; } = 0.3m;          // d
    /// <summary>Extra endogamy for Quakers while marrying out meant disownment (to QuakerDisownmentEndYear).</summary>
    public decimal QuakerEndogamy { get; init; } = 1.0m;
    public int QuakerDisownmentEndYear { get; init; } = 1859;
    public decimal AgeGapPenaltyPerYear { get; init; } = 0.03m;     // f
    public int PreferredAgeGap { get; init; } = 3;                  // m (husband older)
    /// <summary>The prestige cost families internalise when matching below their rank (kappa) and its titled multiplier (nu).</summary>
    public decimal PrestigeCostRank { get; init; } = 0.8m;
    public decimal PrestigeTitledMultiplier { get; init; } = 1.5m;
    /// <summary>Extra standing a titled family loses at the wedding when it marries down (1 + this, times the base loss).</summary>
    public decimal WeddingTitledMultiplier { get; init; } = 1.5m;
    public decimal AffectionSd { get; init; } = 0.15m;
    public decimal MarriageCost { get; init; } = 0.3m;
    /// <summary>Maximum rank distance (in sigma) at which two families' children ever meet.</summary>
    public decimal MaxSigmaDistance { get; init; } = 0.6m;
    /// <summary>Portion = wealth × (share + premium × max(0, sigma_groom − sigma_bride)), capped, rounded down to the grid.</summary>
    public decimal PortionShareOfWealth { get; init; } = 0.08m;
    public decimal PortionStatusPremium { get; init; } = 0.25m;
    public decimal PortionMaxShare { get; init; } = 0.25m;
    public List<long> PortionGridFarthings { get; init; } = new();
    /// <summary>Annual jointure to a widow as a share of the portion she brought.</summary>
    public decimal JointureRate { get; init; } = 0.1m;
    /// <summary>Status stock lost at the wedding by the higher-ranked family, per unit sigma gap, as a share of its stock.</summary>
    public decimal WeddingPrestigeLoss { get; init; } = 0.15m;
    public decimal WeddingPrestigeGain { get; init; } = 0.05m;
    public int SuitorsShown { get; init; } = 5;
}

public sealed class TitleDef
{
    public string Id { get; init; } = "";
    public decimal PerDecade { get; init; }
    public decimal MinSigma { get; init; }
    public decimal StatusPerYear { get; init; }
    public decimal OnAward { get; init; }
    /// <summary>Supply per decade by calendar year (overrides PerDecade where given).</summary>
    public List<YearValue> PerDecadeByYear { get; init; } = new();
    /// <summary>Earliest year a family of this class can receive the honour (e.g. first manufacturing peerage).</summary>
    public List<ClassFromYear> ClassFromYear { get; init; } = new();
    /// <summary>Land the family must hold (farthings); 0 = the magistrate's qualification. A peerage wanted an estate to support it.</summary>
    public long MinLandFarthings { get; init; }
}

public sealed class ClassFromYear
{
    public string Class { get; init; } = "";
    public int Year { get; init; }
}

public sealed class StatusDef
{
    public string Calibration { get; init; } = "";
    public decimal BaseDepreciation { get; init; } = 0.02m;
    public decimal TradeDepreciation { get; init; } = 0.03m;
    public decimal GentryTradeMultiplier { get; init; } = 1.0m;
    /// <summary>Status per £1,000 of land per year once fully matured.</summary>
    public decimal LandStatusPerThousandPounds { get; init; } = 0.05m;
    public int LandMaturityYears { get; init; } = 25;
    public decimal LandRentAnnual { get; init; } = 0.03m;
    public decimal LandCollateralShare { get; init; } = 0.3m;
    public decimal ForeclosureStatusPerThousandPounds { get; init; } = 0.1m;
    /// <summary>Land counts for status in full up to this value (0 = no cap); beyond it at LandStatusAboveCapShare.</summary>
    public long LandStatusFullUpToFarthings { get; init; }
    public decimal LandStatusAboveCapShare { get; init; } = 0.25m;
    public long CountryHouseCostFarthings { get; init; }
    public int CountryHouseBuildYears { get; init; } = 4;
    public decimal CountryHouseStatusPerYear { get; init; } = 0.6m;
    public long SchoolingCostPerYearFarthings { get; init; }
    public int SchoolFromAge { get; init; } = 13;
    public int SchoolToAge { get; init; } = 21;
    public decimal SchooledHeadStatusPerYear { get; init; } = 0.4m;
    public decimal PhilanthropyStatusPerThousandPounds { get; init; } = 0.2m;
    public decimal MagistrateMinSigma { get; init; } = 0.5m;
    public long MagistrateMinLandFarthings { get; init; }
    public decimal MagistrateStatusPerYear { get; init; } = 0.2m;
    public decimal MpStatusPerYearPerSeat { get; init; } = 0.4m;
    /// <summary>Test and Corporation Acts: Dissenters may not hold office before this year; Catholics before CatholicOfficeYear.</summary>
    public int DissenterOfficeYear { get; init; } = 1828;
    public int CatholicOfficeYear { get; init; } = 1829;
    public List<TitleDef> Titles { get; init; } = new();
    /// <summary>Credit line multiplier = 1 + slope × (sigma − 0.5), clamped to [min, max].</summary>
    public decimal CreditSlope { get; init; } = 0.4m;
    public decimal CreditMin { get; init; } = 0.8m;
    public decimal CreditMax { get; init; } = 1.2m;
    public decimal PatronageMinSigma { get; init; } = 0.7m;
    public long PatronageAnnualFarthings { get; init; }
    /// <summary>AI families put this share of cash above their reserve into land each January.</summary>
    public decimal AiLandShareOfSurplus { get; init; } = 0.1m;
    public long AiCashReserveFarthings { get; init; }
    /// <summary>Background families' wealth growth per year (they have no firm).</summary>
    public decimal BackgroundWealthGrowth { get; init; } = 0.03m;
    /// <summary>Household drawings a year: (DrawingsBase + DrawingsWealthRate × wealth) × (1 + DrawingsStatusSlope × σ).</summary>
    public long DrawingsBaseFarthings { get; init; }
    public decimal DrawingsWealthRate { get; init; }
    public decimal DrawingsStatusSlope { get; init; }
    /// <summary>A firm family draws only from cash above this plus two months' running costs.</summary>
    public long DrawingsReserveFarthings { get; init; }
    /// <summary>Status a year per £1,000 of wealth outside land (town respectability), counted up to WealthStatusCapFarthings.</summary>
    public decimal WealthStatusPerThousandPounds { get; init; }
    public long WealthStatusCapFarthings { get; init; }
}

public sealed class NamesDef
{
    public List<string> Male { get; init; } = new();
    public List<string> Female { get; init; } = new();
    public List<string> Surnames { get; init; } = new();
}

public sealed class MemberSpec
{
    public string Role { get; init; } = "child";   // head, spouse, child
    public string Sex { get; init; } = "m";
    public int Age { get; init; }
    public string? Name { get; init; }
    public Dictionary<string, decimal> KnowHow { get; init; } = new();
}

public sealed class FamilySpec
{
    public string Id { get; init; } = "";
    public string? Surname { get; init; }
    public string Class { get; init; } = "merchant";
    public string Denomination { get; init; } = "anglican";
    public decimal Status { get; init; }
    public long LandFarthings { get; init; }
    public int LandHeldYears { get; init; }
    public bool CountryHouse { get; init; }
    public string? Title { get; init; }
    /// <summary>AI families only: share of cash above the reserve put into land each year; null = status.aiLandShareOfSurplus.</summary>
    public decimal? LandShareOfSurplus { get; init; }
    public List<MemberSpec> Members { get; init; } = new();
}

public sealed class BackgroundTemplate
{
    public string Class { get; init; } = "gentry";
    public int Count { get; init; }
    public string Denomination { get; init; } = "anglican";
    public decimal StatusMin { get; init; }
    public decimal StatusMax { get; init; }
    public long WealthFarthings { get; init; }
    public long LandFarthings { get; init; }
    public string? Title { get; init; }
    public Dictionary<string, decimal> KnowHow { get; init; } = new();
}

public enum SocialClass { Peer, Gentry, Professions, Merchant, Manufacturer, Artisan }
/// <summary>A resolved trait: Fixed effects (multipliers neutral at 1, additive terms at 0).</summary>
public sealed class Trait
{
    public required TraitDef Def { get; init; }
    public int Group { get; init; } = -1;
    public Fixed Prevalence { get; init; }
    /// <summary>Prevalence multiplier by birth class (SocialClass index).</summary>
    public required Fixed[] ClassBoost { get; init; }
    public required bool[] LearnIn { get; init; }
    public Fixed Drawings { get; init; } = Fixed.One;
    public Fixed Learn { get; init; } = Fixed.One;
    public Fixed Mortality { get; init; } = Fixed.One;
    public Fixed Fertility { get; init; } = Fixed.One;
    public Fixed LandRent { get; init; } = Fixed.One;
    public Fixed RetrofitCost { get; init; } = Fixed.One;
    public Fixed AiRetrofit { get; init; } = Fixed.One;
    public Fixed AiLeverage { get; init; } = Fixed.One;
    public Fixed Oratory { get; init; } = Fixed.One;
    public Fixed Patronage { get; init; } = Fixed.One;
    public Fixed OfficeStatus { get; init; } = Fixed.One;
    public Fixed TradeDecay { get; init; } = Fixed.One;
    public Fixed MagistrateSigma { get; init; }
    public Fixed StatusPerYear { get; init; }
    public int MinMethodAge { get; init; }
    /// <summary>Years before the trade a head with this trait may build or re-equip with a new method.</summary>
    public int EarlyAccessYears { get; init; }
    public Fixed GambleLossChance { get; init; }
    public Fixed GambleLossShare { get; init; }
    public Fixed GambleWinChance { get; init; }
    public Fixed GambleWinShare { get; init; }
    /// <summary>Political leaning: −1 radical … +1 ultra-Tory (0 = none). Read by politics via StatusQuery.Leaning.</summary>
    public Fixed Leaning { get; init; }
    public bool Flavour { get; init; }
}

public enum Denomination { Anglican, Quaker, Unitarian, Methodist, Catholic, Jewish }

/// <summary>Resolved, index-based dynasty data. Industries are in file order (the index used by know-how vectors).</summary>
public sealed class DynastyData
{
    public required DynastyFile File { get; init; }
    public required IReadOnlyList<IndustryDef> Industries { get; init; }
    /// <summary>Industry index per building type (-1 = none).</summary>
    public required int[] IndustryOfBuildingType { get; init; }
    /// <summary>Symmetric know-how complementarity matrix, 1 on the diagonal.</summary>
    public required Fixed[,] Complement { get; init; }
    public required Fixed[] MortalityRate { get; init; }
    public required int[] MortalityToAge { get; init; }

    public int IndustryCount => Industries.Count;
    /// <summary>ADR-036 build gate and practice ceilings are on (knowHow.tierThresholds set).</summary>
    public bool Tiers => File.KnowHow.TierThresholds.Count == 3;

    /// <summary>Traits in file order (bit i of Person.Traits = trait i).</summary>
    public Trait[] Traits { get; private set; } = Array.Empty<Trait>();
    /// <summary>Bit mask of the probe's forced traits (0 in play).</summary>
    public ulong ForcedTraits { get; private set; }

    /// <summary>Probe use only (dynasty-report --force-trait): force traits on every member of a firm house.</summary>
    internal void ForceTraits(IEnumerable<string> ids)
    {
        foreach (var id in ids)
        {
            int i = TraitIndex(id);
            if (i < 0) throw new GameDataException($"Unknown trait '{id}'.");
            ForcedTraits |= 1UL << i;
        }
    }

    public int TraitIndex(string id)
    {
        for (int i = 0; i < Traits.Length; i++) if (Traits[i].Def.Id == id) return i;
        return -1;
    }

    public int IndustryIndex(string id)
    {
        for (int i = 0; i < Industries.Count; i++) if (Industries[i].Id == id) return i;
        throw new GameDataException($"Unknown industry '{id}' in dynasty.json.");
    }

    public static Fixed F(decimal d) => Fixed.FromDecimal(d);

    /// <summary>Piecewise-linear value of a year series; <paramref name="otherwise"/> when the series is empty.</summary>
    public static Fixed AtYear(List<YearValue> series, int year, Fixed otherwise)
    {
        if (series.Count == 0) return otherwise;
        if (year <= series[0].Year) return F(series[0].Value);
        for (int i = 1; i < series.Count; i++)
        {
            var a = series[i - 1];
            var b = series[i];
            if (year > b.Year) continue;
            Fixed t = Fixed.FromInt(year - a.Year) / Fixed.FromInt(b.Year - a.Year);
            return F(a.Value) + (F(b.Value) - F(a.Value)) * t;
        }
        return F(series[^1].Value);
    }

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static DynastyData Parse(string json, GameData data)
    {
        var file = JsonSerializer.Deserialize<DynastyFile>(json, JsonOptions) ?? throw new GameDataException("Empty dynasty.json.");
        return Resolve(file, data);
    }

    public static DynastyData Resolve(DynastyFile file, GameData data)
    {
        if (file.Industries.Count == 0) throw new GameDataException("dynasty.json: no industries.");
        var ind = file.Industries;
        var byType = Enumerable.Repeat(-1, data.BuildingTypes.Count).ToArray();
        for (int i = 0; i < ind.Count; i++)
            foreach (var bt in ind[i].BuildingTypes)
            {
                int t = data.BuildingTypeIndex(bt);
                if (byType[t] >= 0) throw new GameDataException($"dynasty.json: building type '{bt}' in two industries.");
                byType[t] = i;
            }
        var khd = file.KnowHow;
        if (khd.TierThresholds.Count > 0)
        {
            if (khd.TierThresholds.Count != 3 || khd.TierCeilings.Count != 3)
                throw new GameDataException("dynasty.json: knowHow.tierThresholds and tierCeilings need three values (tiers 1-3).");
            for (int t = 0; t < byType.Length; t++)
                if (byType[t] < 0) throw new GameDataException($"dynasty.json: building type '{data.BuildingTypes[t].Id}' is in no industry (ADR-036 needs every works type in one).");
        }
        if (file.Experts.KnowHowByTier.Count is not (0 or 3)) throw new GameDataException("dynasty.json: experts.knowHowByTier needs three values.");
        var res = new DynastyData
        {
            File = file, Industries = ind, IndustryOfBuildingType = byType,
            Complement = new Fixed[ind.Count, ind.Count],
            MortalityRate = file.Demography.Mortality.Select(m => F(m.Rate)).ToArray(),
            MortalityToAge = file.Demography.Mortality.Select(m => m.ToAge).ToArray(),
        };
        for (int i = 0; i < ind.Count; i++)
        {
            res.Complement[i, i] = Fixed.One;
            foreach (var c in ind[i].Complements)
            {
                int j = res.IndustryIndex(c);
                res.Complement[i, j] = res.Complement[j, i] = Fixed.Half;
            }
        }
        foreach (var spec in file.StartOptions.Concat(file.AiFamilies).Concat(file.DefaultAiFamily is null ? [] : [file.DefaultAiFamily]))
            foreach (var m in spec.Members) foreach (var k in m.KnowHow.Keys) res.IndustryIndex(k);
        foreach (var b in file.BackgroundFamilies) foreach (var k in b.KnowHow.Keys) res.IndustryIndex(k);
        res.Traits = ResolveTraits(file, res);
        foreach (var id in file.Traits.ForceOnFirmHouses)
        {
            int i = res.TraitIndex(id);
            if (i < 0) throw new GameDataException($"dynasty.json: forced trait '{id}' is not defined.");
            res.ForcedTraits |= 1UL << i;
        }
        if (file.Names.Male.Count == 0 || file.Names.Female.Count == 0 || file.Names.Surnames.Count == 0)
            throw new GameDataException("dynasty.json: names lists must not be empty.");
        return res;
    }

    private static readonly string[] EffectKeys =
    {
        "drawings", "learn", "mortality", "fertility", "landRent", "retrofitCost", "aiRetrofit", "aiLeverage", "oratory", "patronage",
        "officeStatus", "tradeDecay", "magistrateSigma", "statusPerYear", "minMethodAge", "gambleLossChance", "gambleLossShare",
        "gambleWinChance", "gambleWinShare", "leaning", "earlyAccessYears",
    };

    private static Trait[] ResolveTraits(DynastyFile file, DynastyData res)
    {
        var list = file.Traits.List;
        if (list.Count > 64) throw new GameDataException("dynasty.json: at most 64 traits.");
        var groups = new List<string>();
        var outp = new Trait[list.Count];
        for (int i = 0; i < list.Count; i++)
        {
            var d = list[i];
            for (int j = 0; j < i; j++) if (list[j].Id == d.Id) throw new GameDataException($"dynasty.json: trait '{d.Id}' defined twice.");
            foreach (var k in d.Effects.Keys)
                if (Array.IndexOf(EffectKeys, k) < 0) throw new GameDataException($"dynasty.json: trait '{d.Id}' has unknown effect '{k}'.");
            Fixed Eff(string k, decimal neutral) => F(d.Effects.TryGetValue(k, out var v) ? v : neutral);
            var boost = new Fixed[6];
            for (int c = 0; c < 6; c++) boost[c] = Fixed.One;
            foreach (var kv in d.ClassBoost.OrderBy(kv => kv.Key, StringComparer.Ordinal)) boost[(int)ParseClass(kv.Key)] = F(kv.Value);
            var learnIn = new bool[res.IndustryCount];
            if (d.Industries.Count == 0) Array.Fill(learnIn, true);
            foreach (var ind in d.Industries) learnIn[res.IndustryIndex(ind)] = true;
            int group = -1;
            if (d.Group is { Length: > 0 } g)
            {
                group = groups.IndexOf(g);
                if (group < 0) { groups.Add(g); group = groups.Count - 1; }
            }
            outp[i] = new Trait
            {
                Def = d, Group = group, Prevalence = F(d.Prevalence), ClassBoost = boost, LearnIn = learnIn,
                Drawings = Eff("drawings", 1), Learn = Eff("learn", 1), Mortality = Eff("mortality", 1), Fertility = Eff("fertility", 1),
                LandRent = Eff("landRent", 1), RetrofitCost = Eff("retrofitCost", 1), AiRetrofit = Eff("aiRetrofit", 1), AiLeverage = Eff("aiLeverage", 1),
                Oratory = Eff("oratory", 1), Patronage = Eff("patronage", 1), OfficeStatus = Eff("officeStatus", 1), TradeDecay = Eff("tradeDecay", 1),
                MagistrateSigma = Eff("magistrateSigma", 0), StatusPerYear = Eff("statusPerYear", 0),
                MinMethodAge = (int)(d.Effects.TryGetValue("minMethodAge", out var mma) ? mma : 0),
                EarlyAccessYears = (int)(d.Effects.TryGetValue("earlyAccessYears", out var eay) ? eay : 0),
                GambleLossChance = Eff("gambleLossChance", 0), GambleLossShare = Eff("gambleLossShare", 0),
                GambleWinChance = Eff("gambleWinChance", 0), GambleWinShare = Eff("gambleWinShare", 0), Leaning = Eff("leaning", 0),
                Flavour = d.Category == "flavour",
            };
        }
        return outp;
    }

    public static SocialClass ParseClass(string s) => s switch
    {
        "peer" => SocialClass.Peer, "gentry" => SocialClass.Gentry, "professions" => SocialClass.Professions,
        "merchant" => SocialClass.Merchant, "manufacturer" => SocialClass.Manufacturer, "artisan" => SocialClass.Artisan,
        _ => throw new GameDataException($"dynasty.json: unknown class '{s}'."),
    };

    public static Denomination ParseDenomination(string s) => s switch
    {
        "anglican" => Denomination.Anglican, "quaker" => Denomination.Quaker, "unitarian" => Denomination.Unitarian,
        "methodist" => Denomination.Methodist, "catholic" => Denomination.Catholic, "jewish" => Denomination.Jewish,
        _ => throw new GameDataException($"dynasty.json: unknown denomination '{s}'."),
    };
}
