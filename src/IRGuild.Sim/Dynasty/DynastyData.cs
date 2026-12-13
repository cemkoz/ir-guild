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
    public MarriageDef Marriage { get; init; } = new();
    public StatusDef Status { get; init; } = new();
    public NamesDef Names { get; init; } = new();
    public List<FamilySpec> StartOptions { get; init; } = new();
    public List<FamilySpec> AiFamilies { get; init; } = new();
    public FamilySpec? DefaultAiFamily { get; init; }
    public List<BackgroundTemplate> BackgroundFamilies { get; init; } = new();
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
        if (file.Names.Male.Count == 0 || file.Names.Female.Count == 0 || file.Names.Surnames.Count == 0)
            throw new GameDataException("dynasty.json: names lists must not be empty.");
        return res;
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
