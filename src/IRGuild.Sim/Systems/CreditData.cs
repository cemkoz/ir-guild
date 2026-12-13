using System.Text.Json;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;

namespace IRGuild.Sim.Systems;

// Raw shape of data/game/lenders.json (schema: data/schemas/game/lenders.schema.json). camelCase keys. ADR-014.
// Money in farthings, rates per year, shares in [0, 1]. Blocks carry `calibration`.

public sealed class LendersFile
{
    public string Calibration { get; init; } = "";
    public UsuryDef Usury { get; init; } = new();
    public BankRateDef BankRate { get; init; } = new();
    public BanksDef Banks { get; init; } = new();
    public List<TownDef> Towns { get; init; } = new();
    public List<JointStockStep> JointStockPerTown { get; init; } = new();
    public TradeCreditDef TradeCredit { get; init; } = new();
    public BillDef Bill { get; init; } = new();
    public OverdraftDef Overdraft { get; init; } = new();
    public MortgageDef Mortgage { get; init; } = new();
    public PartnerDef Partner { get; init; } = new();
    public PanicsDef Panics { get; init; } = new();
    public DistressDef Distress { get; init; } = new();
}

/// <summary>Forced sale before bankruptcy: a solvent firm long beyond its line sells works, worst first, at a discount.</summary>
public sealed class DistressDef
{
    public string Calibration { get; init; } = "";
    /// <summary>Discount on a works' ordinary sale value (the demolish refund) when sold under distress.</summary>
    public decimal SaleDiscount { get; init; } = 0.35m;
}

public sealed class UsuryDef
{
    public string Calibration { get; init; } = "";
    public decimal CapAnnual { get; init; } = 0.05m;
    public int BillsExemptFromYear { get; init; } = 1833;
    public int RepealedInYear { get; init; } = 1854;
}

public sealed class RateStep { public int FromYear { get; init; } public decimal Rate { get; init; } }
public sealed class BankRateDef { public string Calibration { get; init; } = ""; public List<RateStep> Path { get; init; } = new(); }

public sealed class BanksDef
{
    public string Calibration { get; init; } = "";
    public long PrivateCapacity1770Farthings { get; init; }
    public long JointStockCapacity1770Farthings { get; init; }
    public decimal CapacityGrowthAnnual { get; init; }
    public decimal SingleBorrowerShare { get; init; } = 0.3m;
    public int StartRelationshipMonths { get; init; } = 12;
    public List<string> Names { get; init; } = new();
}

public sealed class CountStep { public int FromYear { get; init; } public int Count { get; init; } }
public sealed class JointStockStep { public int AfterYears { get; init; } public int Count { get; init; } }

public sealed class TownDef
{
    public string City { get; init; } = "";
    public int JointStockFromYear { get; init; } = 9999;
    public List<CountStep> PrivateBanks { get; init; } = new();
}

public sealed class TradeCreditDef
{
    public string Calibration { get; init; } = "";
    public decimal Months { get; init; } = 2;
    public decimal CostAnnual { get; init; } = 0.1m;
    public int SmoothingMonths { get; init; } = 6;
}

public sealed class BillDef
{
    public string Calibration { get; init; } = "";
    public List<int> TenorsMonths { get; init; } = new() { 2, 3 };
    public decimal Spread { get; init; }
    public decimal SalesMonths { get; init; } = 2;
    public long FeeFarthings { get; init; }
    public decimal FeeShare { get; init; }
}

public sealed class OverdraftDef
{
    public string Calibration { get; init; } = "";
    public decimal Spread { get; init; }
    public decimal CommissionShare { get; init; }
    public long FeeFarthings { get; init; }
    public int MinRelationshipMonths { get; init; } = 12;
    public decimal MinSigma { get; init; } = 0.3m;
    public decimal CollateralShare { get; init; } = 0.4m;
}

public sealed class MortgageDef
{
    public string Calibration { get; init; } = "";
    public decimal WorksLtv { get; init; } = 0.6m;
    public decimal LandLtv { get; init; } = 0.66m;
    public List<int> TermsYears { get; init; } = new() { 10 };
    public decimal Spread { get; init; }
    public long FeeFarthings { get; init; }
    public decimal FeeShare { get; init; }
    public int ForeclosureMonths { get; init; } = 3;
}

public sealed class PartnerDef
{
    public string Calibration { get; init; } = "";
    public decimal KinShareOfWealth { get; init; } = 0.1m;
    public decimal SleepingShareOfNetWorth { get; init; } = 0.5m;
    public decimal SleepingMinSigma { get; init; } = 0.4m;
    public decimal ProfitPremium { get; init; } = 1.25m;
    public decimal MaxProfitShare { get; init; } = 0.5m;
    public long FeeFarthings { get; init; }
    public int NoticeMonths { get; init; } = 3;
    public decimal PanicWithdrawal { get; init; }
}

public sealed class ShockDef
{
    public int Year { get; init; }
    public int FromMonth { get; init; }
    public int Months { get; init; } = 1;
    public decimal Hazard { get; init; }
    public decimal Weight { get; init; } = 1;
    public string Label { get; init; } = "";
}

public sealed class PanicsDef
{
    public string Calibration { get; init; } = "";
    public decimal BaseMonthlyHazard { get; init; }
    public decimal UtilisationThreshold { get; init; } = 0.7m;
    public decimal UtilisationSlope { get; init; }
    public int MinMonths { get; init; } = 3;
    public int MaxMonths { get; init; } = 6;
    public decimal MinSeverity { get; init; } = 0.5m;
    public decimal RandomPanicWeight { get; init; } = 0.4m;
    public decimal BaseCut { get; init; }
    public decimal RationingPerPoint { get; init; }
    public decimal MaxCut { get; init; } = 0.85m;
    public decimal PremiumMax { get; init; }
    public decimal RenewalRefusal { get; init; }
    public decimal BankFailurePerMonth { get; init; }
    public List<ShockDef> Shocks { get; init; } = new();
}

/// <summary>lenders.json resolved: Fixed rates and city indices. Null on GameData = the ADR-006 line (no lenders).</summary>
public sealed class CreditData
{
    public required LendersFile File { get; init; }
    /// <summary>Per city: the town's definition, or null where there are no banks (abroad, small towns).</summary>
    public required TownDef?[] TownOfCity { get; init; }

    public static Fixed F(decimal d) => Fixed.FromDecimal(d);

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static CreditData Parse(string json, GameData data) =>
        Resolve(JsonSerializer.Deserialize<LendersFile>(json, JsonOptions) ?? throw new GameDataException("Empty lenders.json."), data);

    public static CreditData Resolve(LendersFile file, GameData data)
    {
        var towns = new TownDef?[data.Cities.Count];
        foreach (var t in file.Towns)
        {
            int c = data.CityIndex(t.City);
            if (towns[c] != null) throw new GameDataException($"lenders.json: town '{t.City}' listed twice.");
            towns[c] = t;
        }
        if (file.Banks.Names.Count == 0) throw new GameDataException("lenders.json: banks.names must not be empty.");
        if (file.Bill.TenorsMonths.Count == 0 || file.Mortgage.TermsYears.Count == 0)
            throw new GameDataException("lenders.json: bill tenors and mortgage terms must not be empty.");
        return new CreditData { File = file, TownOfCity = towns };
    }

    public static int CountAt(List<CountStep> steps, int year)
    {
        int n = 0;
        foreach (var s in steps) if (s.FromYear <= year) n = s.Count;
        return n;
    }

    public Fixed BankRate(int year)
    {
        decimal r = File.Usury.CapAnnual;
        foreach (var s in File.BankRate.Path) if (s.FromYear <= year) r = s.Rate;
        return F(r);
    }

    public int JointStockTarget(TownDef t, int year)
    {
        if (year < t.JointStockFromYear) return 0;
        int n = 0;
        foreach (var s in File.JointStockPerTown) if (t.JointStockFromYear + s.AfterYears <= year) n = s.Count;
        return n;
    }
}
