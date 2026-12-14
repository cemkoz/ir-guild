using System.Text.Json;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;

namespace IRGuild.Sim.Tech;

// Raw shape of data/game/technologies.json (schema: data/schemas/game/technologies.schema.json), ADR-012.
// Coefficients are relative to the works type's base method (the type's own figures in buildings.json).

public sealed class TechnologyFile
{
    public string Calibration { get; init; } = "";
    /// <summary>Share of a new method's capacity when it first appears in the background economy.</summary>
    public decimal SeedShare { get; init; } = 0.01m;
    /// <summary>Shares below this die out (set to 0) so obsolete methods leave the mix.</summary>
    public decimal ExtinctionShare { get; init; } = 0.0005m;
    /// <summary>Multiplier on a patented method's diffusion rate (licensing friction).</summary>
    public decimal PatentDrag { get; init; } = 0.5m;
    /// <summary>Annual charge on plant (interest + depreciation), for unit costs in the diffusion comparison.</summary>
    public decimal CapitalChargeAnnual { get; init; } = 0.1m;
    public List<TypeTechFile> Types { get; init; } = new();
}

public sealed class TypeTechFile
{
    public string BuildingType { get; init; } = "";
    /// <summary>λ: replicator rate per year per unit of cost advantage (share of value added).</summary>
    public decimal DiffusionRate { get; init; } = 0.5m;
    /// <summary>θ: labour share of the type's per-batch running (conversion) cost.</summary>
    public decimal LabourShareOfRunningCost { get; init; } = 0.5m;
    public string Calibration { get; init; } = "";
    public List<MethodFile> Methods { get; init; } = new();
}

public sealed class MethodFile
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string? HistoryId { get; init; }
    public bool Base { get; init; }
    /// <summary>"retrofit" (fit to an existing works whose method is an ancestor) or "rebuild" (new works only).</summary>
    public string Kind { get; init; } = "retrofit";
    public bool BackgroundOnly { get; init; }
    public int FromYear { get; init; }
    public List<string> Improves { get; init; } = new();
    public decimal LabourProductivity { get; init; } = 1m;
    public decimal CapitalPerOutput { get; init; } = 1m;
    public decimal OtherCostFactor { get; init; } = 1m;
    public decimal Scale { get; init; } = 1m;
    /// <summary>Wage of this method's workers relative to the type's (e.g. cottage spinners vs mill hands).</summary>
    public decimal RelativeWage { get; init; } = 1m;
    /// <summary>Plot kinds a new works with this method may stand on; null = the building type's (ADR-041).</summary>
    public List<string>? PlotKinds { get; init; }
    /// <summary>Background output per unit of capacity relative to base; null = labour productivity (fixed workforce).</summary>
    public decimal? BackgroundOutput { get; init; }
    public string? Recipe { get; init; }
    public decimal RetrofitShare { get; init; } = 0.5m;
    public decimal InitialShare { get; init; }
    public int? PatentUntilYear { get; init; }
    public long LicenceFarthingsPerBatch { get; init; }
    public string Calibration { get; init; } = "";
    public string? Notes { get; init; }
}

public enum MethodKind { Retrofit, Rebuild }

/// <summary>A production method (vintage) with its works figures resolved (ADR-012).</summary>
public sealed record Method(int Index, string Id, string Name, int BuildingType, MethodKind Kind, bool BackgroundOnly, int FromYear,
    int[] Improves, int Recipe, long BatchesPerLevel, long WagesPerLevel, long ConversionPerBatch, long BuildCostPerLevel,
    Fixed RetrofitShare, Fixed LabourProductivity, Fixed BackgroundOutput, Fixed InitialShare, int PatentUntilYear, long LicencePerBatch)
{
    public string? HistoryId { get; init; }
    public string Calibration { get; init; } = "";
    public string? Notes { get; init; }
    /// <summary>Plot kinds a new works with this method may stand on, sorted; empty = the building type's (ADR-041).</summary>
    public string[] PlotKinds { get; init; } = System.Array.Empty<string>();
    /// <summary>Non-input cost per batch (wages + running cost + capital charge), for diffusion and background costs.</summary>
    public Fixed NonInputCostPerBatch { get; init; }
    /// <summary>Whole labour bill of one size level a month at 1770 wages: the works' wages plus the labour share θ of its running cost
    /// (hands paid by the piece). Town growth counts it as employment (ADR-026).</summary>
    public long LabourPerLevel { get; init; }
}

public sealed class TechnologyData
{
    public required IReadOnlyList<Method> Methods { get; init; }
    /// <summary>Per works type: its methods, oldest first (base first among firm methods).</summary>
    public required int[][] MethodsOf { get; init; }
    /// <summary>Per works type: index of the base method.</summary>
    public required int[] BaseOf { get; init; }
    public required Fixed[] DiffusionRate { get; init; }
    /// <summary>Per type: Σ s₀·o_m and Σ s₀·u_m at the initial mix (normalisers for background capacity and cost).</summary>
    public required Fixed[] InitialOutputIndex { get; init; }
    public required Fixed[] InitialCostIndex { get; init; }
    /// <summary>Per type: g, the labour-cost scale that makes the 1770 mix cost the type's own figures (1 when the mix is the base).</summary>
    public required Fixed[] LabourCostScale { get; init; }
    /// <summary>Per recipe: the works type whose base recipe it is (background industries), or -1.</summary>
    public required int[] TypeOfRecipe { get; init; }
    /// <summary>Per good: the works type with methods whose base recipe makes it (hinterland endowments), or -1.</summary>
    public required int[] TypeOfGood { get; init; }
    /// <summary>Per type: every input good any of its methods uses (ADR-018), in a fixed order.</summary>
    public required int[][] InputGoods { get; init; }
    /// <summary>Per method: units of each of its type's <see cref="InputGoods"/> per batch (0 = not used).</summary>
    public required long[][] MethodInputs { get; init; }
    public Fixed SeedShare { get; init; }
    public Fixed ExtinctionShare { get; init; }
    public Fixed PatentDrag { get; init; }
    public Fixed CapitalChargeAnnual { get; init; }
    /// <summary>True when data/game/technologies.json was loaded (false: one implicit base method per type).</summary>
    public bool Enabled { get; init; }

    public int MethodIndex(string id)
    {
        for (int i = 0; i < Methods.Count; i++) if (string.Equals(Methods[i].Id, id, StringComparison.Ordinal)) return i;
        throw new GameDataException($"Unknown method '{id}'.");
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static TechnologyData Parse(string json, GameData data) =>
        Resolve(JsonSerializer.Deserialize<TechnologyFile>(json, JsonOptions) ?? throw new GameDataException("Empty technologies.json."), data);

    /// <summary>No technologies.json: one base method per works type, figures exactly the type's own.</summary>
    public static TechnologyData Implicit(GameData data) => Resolve(new TechnologyFile(), data, enabled: false);

    public static TechnologyData Resolve(TechnologyFile file, GameData data, bool enabled = true)
    {
        static Fixed F(decimal d) => Fixed.FromDecimal(d);
        static string[] PlotKindsOf(MethodFile mf)
        {
            if (mf.PlotKinds is null) return System.Array.Empty<string>();
            foreach (var k in mf.PlotKinds)
                if (System.Array.IndexOf(GameData.PlotKindNames, k) < 0) throw new GameDataException($"Method '{mf.Id}': unknown plot kind '{k}'.");
            if (mf.PlotKinds.Count == 0) throw new GameDataException($"Method '{mf.Id}': plotKinds, when given, lists at least one kind.");
            return mf.PlotKinds.Distinct().OrderBy(k => k, System.StringComparer.Ordinal).ToArray();
        }
        var byType = new TypeTechFile?[data.BuildingTypes.Count];
        foreach (var tf in file.Types)
        {
            int t = data.BuildingTypeIndex(tf.BuildingType);
            if (byType[t] != null) throw new GameDataException($"technologies.json: type '{tf.BuildingType}' listed twice.");
            byType[t] = tf;
        }
        Fixed charge = F(file.CapitalChargeAnnual);
        var methods = new List<Method>();
        var methodsOf = new int[data.BuildingTypes.Count][];
        var baseOf = new int[data.BuildingTypes.Count];
        var rate = new Fixed[data.BuildingTypes.Count];
        var outIx = new Fixed[data.BuildingTypes.Count];
        var costIx = new Fixed[data.BuildingTypes.Count];
        var labourScale = new Fixed[data.BuildingTypes.Count];
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int t = 0; t < data.BuildingTypes.Count; t++)
        {
            var bt = data.BuildingTypes[t];
            var baseRecipe = data.Recipes[bt.Recipe];
            var tf = byType[t];
            var files = tf?.Methods ?? new List<MethodFile>();
            if (files.Count == 0)
                files = new List<MethodFile> { new() { Id = bt.Id, Name = bt.Name, Base = true, InitialShare = 1m, Calibration = "implicit base" } };
            Fixed theta = F(tf?.LabourShareOfRunningCost ?? 0.5m);
            if (theta < Fixed.Zero || theta > Fixed.One) throw new GameDataException($"technologies.json: '{bt.Id}' labour share must be in [0, 1].");
            rate[t] = F(tf?.DiffusionRate ?? 0m);
            var own = new List<int>();
            int baseIx = -1;
            Fixed shareSum = Fixed.Zero;
            // Pass 1: validate and resolve each method's raw figures relative to the type's own (which are the 1770 national average).
            var raw = new List<(MethodFile mf, MethodKind kind, int recipe, int[] improves, long batches, Fixed labour, Fixed other, long build)>();
            foreach (var mf in files)
            {
                if (!ids.Add(mf.Id)) throw new GameDataException($"technologies.json: duplicate method id '{mf.Id}'.");
                if (mf.LabourProductivity <= 0 || mf.CapitalPerOutput <= 0 || mf.OtherCostFactor < 0 || mf.Scale <= 0 || mf.RelativeWage <= 0
                    || mf.RetrofitShare < 0 || mf.InitialShare < 0 || mf.LicenceFarthingsPerBatch < 0 || (mf.BackgroundOutput ?? 1m) <= 0)
                    throw new GameDataException($"Method '{mf.Id}': bad coefficients.");
                var kind = mf.Kind switch
                {
                    "retrofit" => MethodKind.Retrofit,
                    "rebuild" => MethodKind.Rebuild,
                    _ => throw new GameDataException($"Method '{mf.Id}': kind must be retrofit or rebuild."),
                };
                if (mf.Base && (mf.LabourProductivity != 1m || mf.CapitalPerOutput != 1m || mf.OtherCostFactor != 1m || mf.Scale != 1m
                                || mf.RelativeWage != 1m || mf.Recipe != null || mf.BackgroundOnly))
                    throw new GameDataException($"Method '{mf.Id}': the base method has all coefficients 1 and no recipe override.");
                if (mf.Base) { if (baseIx >= 0) throw new GameDataException($"technologies.json: '{bt.Id}' has two base methods."); baseIx = raw.Count; }
                int recipe = mf.Recipe is null ? bt.Recipe : RecipeIndex(data, mf.Recipe);
                var r = data.Recipes[recipe];
                // Inputs may differ (a Bessemer converter takes pig iron where a crucible shop took bar iron, ADR-018); outputs may not.
                if (r.Outputs.Length != baseRecipe.Outputs.Length
                    || r.Outputs.Where((o, i) => o.Good != baseRecipe.Outputs[i].Good || o.Quantity != baseRecipe.Outputs[i].Quantity).Any())
                    throw new GameDataException($"Method '{mf.Id}': recipe '{r.Id}' must make the same outputs as '{baseRecipe.Id}'.");
                int first = methods.Count;
                var improves = mf.Improves.Select(id =>
                {
                    int k = raw.FindIndex(x => x.mf.Id == id);
                    if (k < 0) throw new GameDataException($"Method '{mf.Id}': improves '{id}', which is not an earlier method of '{bt.Id}' (list methods oldest first).");
                    return first + k;
                }).ToArray();
                Fixed labourPerOutput = F(mf.RelativeWage) / F(mf.LabourProductivity);
                long batches = Math2.MaxLong(1, F(mf.Scale).MulRound(bt.BatchesPerMonth));
                long build = Math2.MaxLong(1, (F(mf.Scale) * F(mf.CapitalPerOutput)).MulRound(bt.BuildCostFarthings));
                raw.Add((mf, kind, recipe, improves, batches, labourPerOutput, F(mf.OtherCostFactor), build));
                shareSum += F(mf.InitialShare);
            }
            if (baseIx < 0) throw new GameDataException($"technologies.json: '{bt.Id}' has no base method.");
            long dev = (shareSum - Fixed.One).Raw;
            if (dev > 1 << 16 || dev < -(1 << 16))
                throw new GameDataException($"technologies.json: '{bt.Id}' initial shares sum to {shareSum}, not 1.");

            // Running cost per batch at the type's figures: labour (wages + θ of conversion) and other (1−θ of conversion).
            Fixed wagePerBatch = Fixed.Ratio(bt.WagesPerMonthFarthings, bt.BatchesPerMonth);
            Fixed labourBase = wagePerBatch + theta * baseRecipe.ConversionCostFarthings;
            Fixed otherBase = (Fixed.One - theta) * baseRecipe.ConversionCostFarthings;
            Fixed Capital(long build, long batches) => Fixed.Ratio(charge.MulRound(build), batches * 12);
            // The type's figures are the 1770 national average. Labour cost scale g makes the 1770 mix cost exactly that:
            // g·Σs₀·labour_m + Σs₀·(other_m + capital_m) = labour_base + other_base + capital_base (g = 1 when the mix is the base).
            Fixed mixLabour = Fixed.Zero, mixRest = Fixed.Zero;
            foreach (var x in raw)
            {
                Fixed s0 = F(x.mf.InitialShare);
                mixLabour += s0 * (x.labour * labourBase);
                mixRest += s0 * (x.other * otherBase + Capital(x.build, x.batches));
            }
            Fixed target = labourBase + otherBase + Capital(bt.BuildCostFarthings, bt.BatchesPerMonth);
            Fixed g = mixLabour <= Fixed.Zero ? Fixed.One : (target - mixRest) / mixLabour;
            if (g <= Fixed.Zero) throw new GameDataException($"technologies.json: '{bt.Id}' initial mix costs more in capital and materials than the type's figures.");
            if (raw[baseIx].mf.InitialShare == 1m) g = Fixed.One;

            // Pass 2: works figures. wages/level = base·σ·g·w/p; conversion/batch = base·(θ·g·w/p + (1−θ)·f); build/level = base·σ·κ.
            foreach (var x in raw)
            {
                var mf = x.mf;
                Fixed lab = g * x.labour;
                long wages = (F(mf.Scale) * lab).MulRound(bt.WagesPerMonthFarthings);
                long conv = (theta * lab + (Fixed.One - theta) * x.other).MulRound(baseRecipe.ConversionCostFarthings);
                Fixed u = Fixed.Ratio(wages, x.batches) + Fixed.FromInt(conv) + Capital(x.build, x.batches);
                Fixed p = F(mf.LabourProductivity);
                var m = new Method(methods.Count, mf.Id, mf.Name, t, x.kind, mf.BackgroundOnly, mf.FromYear, x.improves, x.recipe,
                    x.batches, wages, conv, x.build, F(mf.RetrofitShare), p, mf.BackgroundOutput is { } bo ? F(bo) : p, F(mf.InitialShare),
                    mf.PatentUntilYear ?? 0, mf.LicenceFarthingsPerBatch)
                {
                    HistoryId = mf.HistoryId, Calibration = mf.Calibration, Notes = mf.Notes, NonInputCostPerBatch = u,
                    PlotKinds = PlotKindsOf(mf),
                    LabourPerLevel = wages + (theta * lab).MulRound(baseRecipe.ConversionCostFarthings) * x.batches,
                };
                if (mf.Base) baseIx = methods.Count;
                own.Add(methods.Count);
                methods.Add(m);
            }
            labourScale[t] = g;
            methodsOf[t] = own.ToArray();
            baseOf[t] = baseIx;
            Fixed oi = Fixed.Zero, ci = Fixed.Zero;
            foreach (int k in own) { oi += methods[k].InitialShare * methods[k].BackgroundOutput; ci += methods[k].InitialShare * methods[k].NonInputCostPerBatch; }
            outIx[t] = oi; costIx[t] = ci;
        }

        var typeOfRecipe = Enumerable.Repeat(-1, data.Recipes.Count).ToArray();
        var typeOfGood = Enumerable.Repeat(-1, data.Goods.Count).ToArray();
        for (int t = 0; t < data.BuildingTypes.Count; t++)
        {
            int r = data.BuildingTypes[t].Recipe;
            if (typeOfRecipe[r] < 0) typeOfRecipe[r] = t;
            if (methodsOf[t].Length > 1)
                foreach (var o in data.Recipes[r].Outputs.Take(1))
                    if (typeOfGood[o.Good] < 0) typeOfGood[o.Good] = t;
        }
        // Per type: the union of its methods' input goods (first appearance, methods oldest first), and each method's
        // quantity per batch in that order (0 where its recipe doesn't use the good). Background industries use the mix.
        var inputGoods = new int[data.BuildingTypes.Count][];
        var methodInputs = new long[methods.Count][];
        for (int t = 0; t < data.BuildingTypes.Count; t++)
        {
            var goods = new List<int>();
            foreach (int k in methodsOf[t])
                foreach (var q in data.Recipes[methods[k].Recipe].Inputs)
                    if (!goods.Contains(q.Good)) goods.Add(q.Good);
            inputGoods[t] = goods.ToArray();
            foreach (int k in methodsOf[t])
            {
                var qty = new long[goods.Count];
                foreach (var q in data.Recipes[methods[k].Recipe].Inputs) qty[goods.IndexOf(q.Good)] += q.Quantity;
                methodInputs[k] = qty;
            }
        }
        for (int c = 0; c < data.Cities.Count; c++)
            foreach (var ind in data.Cities[c].Industries)
            {
                int t = typeOfRecipe[ind.Recipe];
                if (t < 0) continue;
                foreach (int g in inputGoods[t])
                    if (!data.Cities[c].HasMarket[g])
                        throw new GameDataException($"City '{data.Cities[c].Id}': its {data.BuildingTypes[t].Id} industry can switch to methods using '{data.Goods[g].Id}', which has no market there.");
            }
        return new TechnologyData
        {
            InputGoods = inputGoods, MethodInputs = methodInputs,
            Methods = methods, MethodsOf = methodsOf, BaseOf = baseOf, DiffusionRate = rate,
            InitialOutputIndex = outIx, InitialCostIndex = costIx, LabourCostScale = labourScale, TypeOfRecipe = typeOfRecipe, TypeOfGood = typeOfGood,
            SeedShare = F(file.SeedShare), ExtinctionShare = F(file.ExtinctionShare), PatentDrag = F(file.PatentDrag),
            CapitalChargeAnnual = charge, Enabled = enabled,
        };
    }

    private static int RecipeIndex(GameData data, string id)
    {
        for (int i = 0; i < data.Recipes.Count; i++) if (data.Recipes[i].Id == id) return i;
        throw new GameDataException($"technologies.json: unknown recipe '{id}'.");
    }
}
