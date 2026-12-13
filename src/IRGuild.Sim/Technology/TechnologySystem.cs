using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Tech;

/// <summary>Technology state (ADR-012): the background economy's national mix of methods. Cloned and hashed.</summary>
public sealed class TechnologyState
{
    /// <summary>Background capacity share per method; per works type the shares sum to exactly 1.</summary>
    public Fixed[] Share { get; }
    /// <summary>Whether the method has entered the background mix (seeded at its first year, or present in 1770).</summary>
    public bool[] Seeded { get; }

    private TechnologyState(Fixed[] share, bool[] seeded) { Share = share; Seeded = seeded; }

    public static TechnologyState Create(GameData data) => new(
        data.Technology.Methods.Select(m => m.InitialShare).ToArray(),
        data.Technology.Methods.Select(m => m.InitialShare > Fixed.Zero).ToArray());

    internal TechnologyState Clone() => new((Fixed[])Share.Clone(), (bool[])Seeded.Clone());

    internal void Hash(Action<long> w)
    {
        w(Share.Length);
        foreach (var x in Share) w(x.Raw);
        foreach (var x in Seeded) w(x ? 1 : 0);
    }
}

/// <summary>Method figures and choices for firms, and background diffusion (ADR-012).</summary>
public static class Technology
{
    public static Method Of(GameData data, Building b) => data.Technology.Methods[b.Method];

    /// <summary>Whether the method can be used now; for a firm, its head's character may bring it forward (Innovator, ADR-013).</summary>
    public static bool Available(GameData data, WorldState s, Method m, int firm = -1) =>
        s.Year(data) + (firm >= 0 ? Dynasty.StatusQuery.EarlyAccessYears(data, s, firm) : 0) >= m.FromYear;

    public static bool Patented(GameData data, WorldState s, Method m) => s.Year(data) < m.PatentUntilYear;

    /// <summary>
    /// Obsolete: the trade has abandoned the method (under 2% of background capacity while a later method of the type holds the
    /// majority). Nobody builds new works with it any more (machine makers, trained hands); existing works keep running.
    /// </summary>
    public static bool Obsolete(GameData data, WorldState s, Method m)
    {
        var tech = data.Technology;
        if (!tech.Enabled || !s.Technology.Seeded[m.Index] || s.Technology.Share[m.Index] >= ObsoleteShare) return false;
        foreach (int k in tech.MethodsOf[m.BuildingType])
            if (tech.Methods[k].FromYear > m.FromYear && s.Technology.Share[k] > Fixed.Half) return true;
        return false;
    }

    private static readonly Fixed ObsoleteShare = Fixed.FromDecimal(0.02m);

    /// <summary>Whether a firm can put up a new works with this method now.</summary>
    public static bool Buildable(GameData data, WorldState s, Method m, int firm = -1) => !m.BackgroundOnly && Available(data, s, m, firm) && !Obsolete(data, s, m);

    /// <summary>Running cost per batch for a firm's works: the method's running cost plus any patent licence.</summary>
    public static long ConversionPerBatch(GameData data, WorldState s, Method m) =>
        m.ConversionPerBatch + (Patented(data, s, m) ? m.LicencePerBatch : 0);

    /// <summary>Mean posted price of a good across British towns that trade it (reference price if none).</summary>
    public static long NationalPrice(GameData data, WorldState s, int good)
    {
        long sum = 0, n = 0;
        for (int c = 0; c < s.CityCount; c++)
            if (!data.Cities[c].Abroad && data.Cities[c].HasMarket[good]) { sum += s.PriceFarthings[s.Ix(c, good)]; n++; }
        return n == 0 ? data.Goods[good].BasePriceFarthings : sum / n;
    }

    /// <summary>Full unit cost per batch at national prices: non-input cost + inputs (licence included while patented).</summary>
    public static Fixed UnitCost(GameData data, WorldState s, Method m)
    {
        // Mining methods cost more as the national shallow field is worked out, by their depth sensitivity (ADR-025).
        Fixed c = Systems.Deposits.MethodCostFactor(data, s, m.BuildingType, m.Index) * m.NonInputCostPerBatch
            + Fixed.FromInt(Patented(data, s, m) ? m.LicencePerBatch : 0);
        foreach (var i in data.Recipes[m.Recipe].Inputs) c += Fixed.FromInt(i.Quantity * NationalPrice(data, s, i.Good));
        return c;
    }

    /// <summary>
    /// The cheapest method a firm can build now for this type (lowest unit cost at national prices; later wins ties). With
    /// <paramref name="minAgeYears"/> &gt; 0, only methods at least that old are considered (an Old-fashioned head of family).
    /// </summary>
    public static Method BestNew(GameData data, WorldState s, int type, int minAgeYears = 0, int firm = -1)
    {
        var tech = data.Technology;
        // Fall back to the base (a type whose base is not yet available is refused by Build); otherwise the cheapest buildable.
        Method best = tech.Methods[tech.BaseOf[type]];
        Fixed bestCost = Buildable(data, s, best, firm) ? UnitCost(data, s, best) : Fixed.MaxValue;
        foreach (int k in tech.MethodsOf[type])
        {
            var m = tech.Methods[k];
            if (!Buildable(data, s, m, firm) || k == best.Index) continue;
            if (minAgeYears > 0 && s.Year(data) - m.FromYear < minAgeYears) continue;
            Fixed c = UnitCost(data, s, m);
            if (c <= bestCost) { best = m; bestCost = c; }
        }
        return best;
    }

    /// <summary>
    /// Whether a works using method a can be refitted to m: a is reached from m through improves without passing through a
    /// rebuild method (the self-acting mule improves the steam mule, a new mill, so it can't be fitted to a water-frame mill).
    /// </summary>
    public static bool IsRetrofitAncestor(GameData data, int a, int m)
    {
        foreach (int p in data.Technology.Methods[m].Improves)
            if (p == a || (data.Technology.Methods[p].Kind == MethodKind.Retrofit && IsRetrofitAncestor(data, a, p))) return true;
        return false;
    }

    /// <summary>Why this works cannot be re-equipped with method m now (null if it can, cost aside).</summary>
    public static string? RetrofitBlocked(GameData data, WorldState s, Building b, Method m)
    {
        var bt = data.BuildingTypes[b.Type];
        if (m.BuildingType != b.Type) return $"{m.Name} is not a method for {Systems.FirmActions.Article(bt.Name)} {bt.Name}.";
        if (m.Index == b.Method) return "The works already uses that method.";
        if (m.BackgroundOnly) return $"{m.Name} is not worked in a manufactory.";
        if (!Available(data, s, m, b.Firm)) return $"{m.Name} is not available until {m.FromYear}.";
        if (m.Kind == MethodKind.Rebuild) return $"{m.Name} needs a new works; it can't be fitted to an old one.";
        if (!IsRetrofitAncestor(data, b.Method, m.Index)) return $"{m.Name} doesn't build on the works' {Of(data, b).Name}.";
        return null;
    }

    /// <summary>Cost of re-equipping b with m; the owner's head's character scales it (Innovator cheaper, Old-fashioned dearer).</summary>
    public static long RetrofitCost(GameData data, WorldState s, Building b, Method m) =>
        Dynasty.StatusQuery.RetrofitCostFactor(data, s, b.Firm).MulRound(m.RetrofitShare.MulRound(m.BuildCostPerLevel * b.Level));

    /// <summary>Methods this works could be re-equipped with now, cheapest unit cost first.</summary>
    public static IReadOnlyList<Method> RetrofitOptions(GameData data, WorldState s, Building b) =>
        data.Technology.MethodsOf[b.Type].Select(k => data.Technology.Methods[k])
            .Where(m => RetrofitBlocked(data, s, b, m) is null)
            .OrderBy(m => UnitCost(data, s, m).Raw).ThenBy(m => m.Index).ToList();

    /// <summary>
    /// Hook for AI houses: monthly profit gain (at national prices, full capacity) from re-equipping b with m, and its cost.
    /// Positive gain / cost × 12 is the annual return on the retrofit.
    /// </summary>
    public static (long MonthlyGain, long Cost) RetrofitGain(GameData data, WorldState s, Building b, Method m)
    {
        var cur = Of(data, b);
        long Monthly(Method x)
        {
            long batches = x.BatchesPerLevel * b.Level;
            long value = 0;
            foreach (var o in data.Recipes[x.Recipe].Outputs) value += o.Quantity * NationalPrice(data, s, o.Good);
            long inputs = 0;
            foreach (var i in data.Recipes[x.Recipe].Inputs) inputs += i.Quantity * NationalPrice(data, s, i.Good);
            return batches * (value - inputs - ConversionPerBatch(data, s, x)) - Systems.WageSystem.Monthly(data, s, b.City, x.WagesPerLevel) * b.Level;
        }
        return (Monthly(m) - Monthly(cur), RetrofitCost(data, s, b, m));
    }

    // ───────── background economy ─────────

    /// <summary>Background capacity multiplier for a works type in a town, relative to 1770 (1 abroad or without methods).</summary>
    public static Fixed OutputFactor(GameData data, WorldState s, int type, int city)
    {
        var tech = data.Technology;
        if (type < 0 || data.Cities[city].Abroad || tech.MethodsOf[type].Length <= 1) return Fixed.One;
        Fixed sum = Fixed.Zero;
        foreach (int k in tech.MethodsOf[type]) sum += s.Technology.Share[k] * tech.Methods[k].BackgroundOutput;
        return sum / tech.InitialOutputIndex[type];
    }

    /// <summary>Background running-cost multiplier relative to 1770.</summary>
    public static Fixed CostFactor(GameData data, WorldState s, int type, int city)
    {
        var tech = data.Technology;
        if (type < 0 || data.Cities[city].Abroad || tech.MethodsOf[type].Length <= 1) return Fixed.One;
        Fixed sum = Fixed.Zero;
        foreach (int k in tech.MethodsOf[type])
            sum += s.Technology.Share[k] * Systems.Deposits.MethodCostFactor(data, s, type, k) * tech.Methods[k].NonInputCostPerBatch;
        return sum / tech.InitialCostIndex[type];
    }

    /// <summary>Share-weighted quantity of the base recipe's i-th input per batch (the base quantity abroad).</summary>
    public static Fixed InputPerBatch(GameData data, WorldState s, int type, int city, int input)
    {
        var tech = data.Technology;
        if (data.Cities[city].Abroad || tech.MethodsOf[type].Length <= 1)
            return Fixed.FromInt(tech.MethodInputs[tech.BaseOf[type]][input]);
        Fixed q = Fixed.Zero;
        foreach (int k in tech.MethodsOf[type]) q += s.Technology.Share[k] * tech.MethodInputs[k][input];
        return q;
    }

    /// <summary>Share of background output made with method m (capacity share × output per unit of capacity).</summary>
    public static Fixed OutputShare(GameData data, WorldState s, Method m)
    {
        var tech = data.Technology;
        Fixed sum = Fixed.Zero;
        foreach (int k in tech.MethodsOf[m.BuildingType]) sum += s.Technology.Share[k] * tech.Methods[k].BackgroundOutput;
        return sum <= Fixed.Zero ? Fixed.Zero : s.Technology.Share[m.Index] * m.BackgroundOutput / sum;
    }
}

internal static class TechnologySystem
{
    private static readonly Fixed MaxStep = Fixed.One;

    /// <summary>
    /// January: new methods enter at the seed share; then one replicator step per works type,
    /// Δs_m = λ · s_m · (c̄ − c_m) / ū at national prices (ADR-012). No randomness.
    /// </summary>
    public static void Annual(GameData data, WorldState s)
    {
        var tech = data.Technology;
        if (!tech.Enabled) return;
        var st = s.Technology;
        int year = s.Year(data);
        for (int t = 0; t < tech.MethodsOf.Length; t++)
        {
            var own = tech.MethodsOf[t];
            if (own.Length <= 1 || tech.DiffusionRate[t] <= Fixed.Zero) continue;

            foreach (int k in own)
            {
                var m = tech.Methods[k];
                if (st.Seeded[k] || year < m.FromYear) continue;
                st.Seeded[k] = true;
                Fixed keep = Fixed.One - tech.SeedShare;
                foreach (int j in own) st.Share[j] = st.Share[j] * keep;
                st.Share[k] += tech.SeedShare;
            }

            var cost = new Fixed[own.Length];
            Fixed cBar = Fixed.Zero, uBar = Fixed.Zero;
            for (int i = 0; i < own.Length; i++)
            {
                var m = tech.Methods[own[i]];
                cost[i] = Technology.UnitCost(data, s, m);
                cBar += st.Share[own[i]] * cost[i];
                uBar += st.Share[own[i]] * m.NonInputCostPerBatch;
            }
            if (uBar <= Fixed.Zero) continue;
            for (int i = 0; i < own.Length; i++)
            {
                int k = own[i];
                if (st.Share[k] <= Fixed.Zero) continue;
                Fixed advantage = (cBar - cost[i]) / uBar;
                Fixed lambda = tech.DiffusionRate[t];
                if (advantage > Fixed.Zero && Technology.Patented(data, s, tech.Methods[k])) lambda = lambda * tech.PatentDrag;
                Fixed step = Fixed.Clamp(lambda * advantage, -MaxStep, MaxStep);
                st.Share[k] = Fixed.Max(Fixed.Zero, st.Share[k] + st.Share[k] * step);
            }
            Normalise(tech, st, own, tech.BaseOf[t]);
        }
    }

    /// <summary>Drop shares below the extinction level, rescale to sum 1, and put the rounding remainder on the largest share.</summary>
    internal static void Normalise(TechnologyData tech, TechnologyState st, int[] own, int baseMethod)
    {
        Fixed sum = Fixed.Zero;
        foreach (int k in own)
        {
            if (st.Share[k] < tech.ExtinctionShare) st.Share[k] = Fixed.Zero;
            sum += st.Share[k];
        }
        if (sum <= Fixed.Zero) { st.Share[baseMethod] = Fixed.One; return; }
        Fixed total = Fixed.Zero;
        int largest = own[0];
        foreach (int k in own)
        {
            st.Share[k] = st.Share[k] / sum;
            total += st.Share[k];
            if (st.Share[k] > st.Share[largest]) largest = k;
        }
        st.Share[largest] += Fixed.One - total;
    }
}
