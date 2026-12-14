using System.Text.Json;
using IRGuild.Sim.Data;
using IRGuild.Sim.Dynasty;
using IRGuild.Sim.Numerics;

namespace IRGuild.Sim.Press;

// Newspapers (ADR-030). Raw shape of data/game/newspapers.json (schema: data/schemas/game/newspapers.schema.json).

public sealed class PressFile
{
    public string Calibration { get; init; } = "";
    public string? Notes { get; init; }
    /// <summary>Copies per unit of influence: I = C / InfluenceCopies.</summary>
    public long InfluenceCopies { get; init; } = 10_000;
    /// <summary>ε: circulation elasticity to the price of a copy (cover + stamp + paper duty), relative to PriceRefPence.</summary>
    public decimal Elasticity { get; init; } = 1.5m;
    public decimal PriceRefPence { get; init; } = 7m;
    /// <summary>ρ: circulation lost per unit share of paid space taken by the owner's own pieces.</summary>
    public decimal OwnedPenalty { get; init; } = 0.5m;
    /// <summary>Space units an issue holds besides paid pieces (news, the paper's own matter): the denominator of the owned share.</summary>
    public int IssueBaseSpace { get; init; } = 20;
    /// <summary>m_i and the cost multiplier for intensity 1, 2, 3.</summary>
    public List<decimal> EffectByIntensity { get; init; } = new() { 1m, 2.5m, 6m };
    public List<decimal> CostByIntensity { get; init; } = new() { 1m, 3m, 8m };
    /// <summary>Farthings per 1,000 copies of circulation at intensity 1, by kind.</summary>
    public PressRates Rates { get; init; } = new();
    public decimal AttackStatus { get; init; } = 0.05m;
    public decimal CampaignOpinion { get; init; } = 0.006m;
    public decimal ActHeatDivisor { get; init; } = 4m;
    public decimal SeatChance { get; init; } = 0.01m;
    public decimal SeatChanceMax { get; init; } = 0.15m;
    public decimal NoticeStatus { get; init; } = 0.05m;
    public int NoticeWindowMonths { get; init; } = 3;
    /// <summary>Share of the advert stock lost each quarter.</summary>
    public decimal AdvertDecayQuarter { get; init; } = 0.25m;
    public decimal BrandMax { get; init; } = 0.05m;
    public decimal BrandScale { get; init; } = 10m;
    public decimal CauseOpinionPerYear { get; init; } = 0.05m;
    public decimal ValueMultiple { get; init; } = 12m;
    /// <summary>Extra effect of every piece for a head of house with this trait (Letters: +25%).</summary>
    public string? LettersTrait { get; init; } = "letters";
    public decimal LettersBonus { get; init; } = 0.25m;
    public int MaxPerSection { get; init; } = 6;
    public decimal PriceMoveNews { get; init; } = 0.2m;
    public int IssuesKept { get; init; } = 12;
    public int HeadlineMax { get; init; } = 80;
    public int BodyMax { get; init; } = 600;
    public int WireKept { get; init; } = 256;
    /// <summary>Literacy index λ(t) (share of adults who can read a paper).</summary>
    public List<YearValue> Literacy { get; init; } = new();
    public PressDuties Duties { get; init; } = new();
    public PressAi Ai { get; init; } = new();
    public List<PaperDef> Papers { get; init; } = new();
    /// <summary>Templates by kind id: each has a whig and a tory version (headline and body with {placeholders}).</summary>
    public Dictionary<string, TemplatePair> Templates { get; init; } = new();
    public List<string> Charges { get; init; } = new();
}

public sealed class PressRates
{
    public decimal Advert { get; init; } = 48;
    public decimal Notice { get; init; } = 96;
    public decimal Attack { get; init; } = 1920;
    public decimal Campaign { get; init; } = 1920;
}

public sealed class PencePoint { public int Year { get; init; } public decimal Pence { get; init; } }

public sealed class PressDuties
{
    public string Calibration { get; init; } = "";
    /// <summary>Stamp per copy while the high_stamp lever is on (step series).</summary>
    public List<PencePoint> Stamp { get; init; } = new();
    /// <summary>Stamp once the high stamp is gone and while newspaper_stamp is on.</summary>
    public decimal StampLowPence { get; init; } = 1;
    /// <summary>Duty per advert or notice while advert_duty is on (step series).</summary>
    public List<PencePoint> Advert { get; init; } = new();
    /// <summary>Paper duty per copy while paper_duty is on.</summary>
    public decimal PaperPence { get; init; } = 1;
    public string HighStampLever { get; init; } = "high_stamp";
    public string StampLever { get; init; } = "newspaper_stamp";
    public string AdvertLever { get; init; } = "advert_duty";
    public string PaperLever { get; init; } = "paper_duty";
}

public sealed class PressAi
{
    public decimal AdvertChance { get; init; } = 0.25m;
    public decimal CampaignChance { get; init; } = 0.05m;
    public decimal AttackChance { get; init; } = 0.0167m;
    public decimal NoticeChance { get; init; } = 0.5m;
    public decimal CampaignMinStake { get; init; } = 0.5m;
    public string Faction { get; init; } = "manufacturers";
    public int Intensity { get; init; } = 2;
    public Dictionary<string, decimal> AttackByDifficulty { get; init; } = new();
    public Dictionary<string, decimal> AttackByTrait { get; init; } = new();
}

public sealed class PaperDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string City { get; init; } = "";
    public int Founded { get; init; }
    public decimal Lean { get; init; }
    /// <summary>Reach weight by town id; towns not listed get DefaultReach (0 = none).</summary>
    public Dictionary<string, decimal> Reach { get; init; } = new();
    public decimal DefaultReach { get; init; }
    /// <summary>k_j: copies per literate reachable person at the reference price.</summary>
    public decimal Scale { get; init; }
    /// <summary>Cover price net of stamp and paper duty (step series).</summary>
    public List<PencePoint> Cover { get; init; } = new();
    public List<YearValue> EditionsPerWeek { get; init; } = new();
    /// <summary>The paper's share of its market relative to its founding years (1 = alone): falls as the penny papers enter after the
    /// 1855 repeal (Daily Telegraph 1855, Manchester Examiner, the halfpenny press). A series, not modelled entry.</summary>
    public List<YearValue> MarketShare { get; init; } = new();
    /// <summary>Background advertising revenue as a share of copy revenue.</summary>
    public decimal AdShare { get; init; } = 1m;
    public decimal Margin { get; init; } = 0.1m;
    public decimal FloorPounds { get; init; }
    public string Calibration { get; init; } = "";
    public string? Source { get; init; }
}

public sealed class Template { public string Headline { get; init; } = ""; public string Body { get; init; } = ""; }
public sealed class TemplatePair { public Template Whig { get; init; } = new(); public Template Tory { get; init; } = new(); }

/// <summary>Resolved press data.</summary>
public sealed class PressData
{
    public required PressFile File { get; init; }
    public required int[] PaperCity { get; init; }
    /// <summary>Reach weight [paper · cities + city].</summary>
    public required Fixed[] Reach { get; init; }
    public required Fixed[] Lean { get; init; }
    public required Fixed[] EffectMul { get; init; }
    public required Fixed[] CostMul { get; init; }
    public int HighStampLever = -1, StampLever = -1, AdvertLever = -1, PaperLever = -1;
    public int LettersTrait = -1;
    public int[] AttackTraits = Array.Empty<int>();
    public Fixed[] AttackTraitMul = Array.Empty<Fixed>();
    public int Faction = -1;
    /// <summary>Historical headlines (ADR-036); null without headlines.json.</summary>
    public HeadlinesData? Headlines { get; internal set; }
    public int PaperCount => File.Papers.Count;

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = false,
    };

    public int PaperIndex(string id)
    {
        for (int i = 0; i < File.Papers.Count; i++) if (File.Papers[i].Id == id) return i;
        return -1;
    }

    public Fixed ReachOf(int paper, int city, int cities) => Reach[paper * cities + city];

    public TemplatePair? TemplateFor(string kind) => File.Templates.TryGetValue(kind, out var t) ? t : null;

    public static Fixed F(decimal d) => Fixed.FromDecimal(d);

    /// <summary>Step series: the value of the last point at or before the year (the first point's before it).</summary>
    public static Fixed Step(List<PencePoint> series, int year)
    {
        if (series.Count == 0) return Fixed.Zero;
        var v = series[0].Pence;
        foreach (var p in series) if (p.Year <= year) v = p.Pence;
        return F(v);
    }

    public static PressData Parse(string json, GameData data)
    {
        var file = JsonSerializer.Deserialize<PressFile>(json, JsonOptions) ?? throw new GameDataException("Empty newspapers.json.");
        int n = file.Papers.Count, cities = data.Cities.Count;
        if (file.EffectByIntensity.Count != 3 || file.CostByIntensity.Count != 3)
            throw new GameDataException("newspapers.json: effectByIntensity and costByIntensity need three values.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var city = new int[n];
        var reach = new Fixed[n * cities];
        var lean = new Fixed[n];
        for (int j = 0; j < n; j++)
        {
            var p = file.Papers[j];
            if (!ids.Add(p.Id)) throw new GameDataException($"newspapers.json: paper '{p.Id}' listed twice.");
            city[j] = data.CityIndex(p.City);
            lean[j] = F(p.Lean);
            for (int c = 0; c < cities; c++) reach[j * cities + c] = F(p.DefaultReach);
            foreach (var (cid, w) in p.Reach) reach[j * cities + data.CityIndex(cid)] = F(w);
            if (p.Cover.Count == 0 || p.EditionsPerWeek.Count == 0) throw new GameDataException($"newspapers.json: '{p.Id}' needs cover and editionsPerWeek.");
        }
        var pd = new PressData
        {
            File = file, PaperCity = city, Reach = reach, Lean = lean,
            EffectMul = file.EffectByIntensity.Select(F).ToArray(), CostMul = file.CostByIntensity.Select(F).ToArray(),
        };
        var pol = data.Politics;
        if (pol.Enabled)
        {
            pd.HighStampLever = pol.LeverIndex(file.Duties.HighStampLever);
            pd.StampLever = pol.LeverIndex(file.Duties.StampLever);
            pd.AdvertLever = pol.LeverIndex(file.Duties.AdvertLever);
            pd.PaperLever = pol.LeverIndex(file.Duties.PaperLever);
            for (int f = 0; f < pol.Factions.Length; f++) if (pol.Factions[f].Id == file.Ai.Faction) pd.Faction = f;
        }
        return pd;
    }

    /// <summary>Resolve trait ids once the dynasty data is loaded (it loads after the press file's dependencies).</summary>
    internal void ResolveTraits(DynastyData? dd)
    {
        if (dd is null) return;
        int Trait(string? id) { if (id is null) return -1; for (int i = 0; i < dd.Traits.Length; i++) if (dd.Traits[i].Def.Id == id) return i; return -1; }
        LettersTrait = Trait(File.LettersTrait);
        var t = new List<int>(); var m = new List<Fixed>();
        foreach (var (id, mul) in File.Ai.AttackByTrait.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            int i = Trait(id);
            if (i >= 0) { t.Add(i); m.Add(F(mul)); }
        }
        AttackTraits = t.ToArray(); AttackTraitMul = m.ToArray();
    }
}
