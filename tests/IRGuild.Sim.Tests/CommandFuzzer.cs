using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

/// <summary>
/// Builds commands of every registered type by reflection, filling each constructor parameter from the live world
/// (ids harvested from the snapshot and game data) so that many are valid and the rest are rejected. New command
/// types are covered automatically. Used by the wire-coverage test and the multiplayer soak.
/// </summary>
internal sealed class CommandFuzzer
{
    /// <summary>Every command type registered for the wire, from the JsonDerivedType attributes on SimCommand.</summary>
    public static readonly Type[] Registered = typeof(SimCommand).GetCustomAttributes<JsonDerivedTypeAttribute>().Select(a => a.DerivedType).ToArray();

    /// <summary>Every concrete SimCommand in the sim assembly.</summary>
    public static readonly Type[] Concrete = typeof(SimCommand).Assembly.GetTypes()
        .Where(t => typeof(SimCommand).IsAssignableFrom(t) && !t.IsAbstract).OrderBy(t => t.FullName, StringComparer.Ordinal).ToArray();

    private readonly System.Random _rng;
    private Dictionary<string, List<JsonElement>> _ids = new(StringComparer.OrdinalIgnoreCase);
    private List<string> _allStrings = new();
    private List<long> _allNumbers = new();
    private static readonly string[] Words = { "aye", "no", "for", "against", "hard", "normal", "easy", "grammar", "apprentice", "university",
        "fraud", "adulteration", "cotton", "iron", "gothic", "classical", "brick", "stone", "reform", "free_trade",
        "keep", "offer", "buy", "register", "seat", "none", "works", "bounty", "duty", "regulation", "burden", "sell", "school", "travel", "trade", "engineering", "textiles" };

    public CommandFuzzer(int seed) { _rng = new System.Random(seed); }

    private string _firm = "";
    private long _budget; // what this round of orders may still spend
    private long _cash; // the seat's cash: spending orders stay small against it, so bots stay solvent for decades

    /// <summary>Refresh the id pools from the current world, as seen by <paramref name="firm"/> (its own things are preferred).</summary>
    public void Observe(Simulation sim, string firm = "")
    {
        _firm = firm;
        _cash = sim.Snapshot().Firms.FirstOrDefault(f => f.Id == firm)?.Cash ?? 0;
        _budget = System.Math.Min(System.Math.Max(0, _cash) / 4, 2000L * 960);
        var ids = new Dictionary<string, List<JsonElement>>(StringComparer.OrdinalIgnoreCase);
        void Add(string key, JsonElement v)
        {
            if (!ids.TryGetValue(key, out var l)) ids[key] = l = new List<JsonElement>();
            if (l.Count < 400) l.Add(v.Clone());
        }
        void WalkData(object? o, string key, int depth, HashSet<object> seen)
        {
            if (o is null || depth > 5 || o is string || o.GetType().IsPrimitive || o.GetType().IsEnum || !seen.Add(o)) return;
            if (o is System.Collections.IEnumerable en)
            {
                int n = 0;
                foreach (var x in en) { if (++n > 500) break; WalkData(x, key, depth + 1, seen); }
                return;
            }
            var t = o.GetType();
            if (t.Namespace?.StartsWith("IRGuild", StringComparison.Ordinal) != true) return;
            if (t.GetProperty("Id")?.GetValue(o) is string id) Add(key, Str(id));
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.GetIndexParameters().Length > 0 || p.PropertyType == typeof(string) || p.PropertyType.IsPrimitive) continue;
                if (typeof(IEnumerable<int>).IsAssignableFrom(p.PropertyType))
                {
                    if (p.GetValue(o) is IEnumerable<int> ns) foreach (var n in ns.Take(20)) { using var d = JsonDocument.Parse(n.ToString(System.Globalization.CultureInfo.InvariantCulture)); Add(p.Name, d.RootElement.Clone()); }
                    continue;
                }
                object? v; try { v = p.GetValue(o); } catch (Exception) { continue; }
                WalkData(v, p.Name, depth + 1, seen);
            }
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (!f.FieldType.IsPrimitive && f.FieldType != typeof(string)) WalkData(f.GetValue(o), f.Name, depth + 1, seen);
        }
        string me = _firm;
        void Walk(JsonElement e, string parent, bool own = false)
        {
            if (e.ValueKind == JsonValueKind.Object && (e.TryGetProperty("Firm", out var of) || e.TryGetProperty("Owner", out of))
                && of.ValueKind == JsonValueKind.String && of.GetString() == me) own = true;
            if (own && e.ValueKind == JsonValueKind.Object && e.TryGetProperty("Id", out var oid)) Add("own:" + parent, oid);
            if (e.ValueKind == JsonValueKind.Array) { foreach (var x in e.EnumerateArray()) Walk(x, parent, own); return; }
            if (e.ValueKind != JsonValueKind.Object) return;
            foreach (var p in e.EnumerateObject())
            {
                if (p.Value.ValueKind is JsonValueKind.String or JsonValueKind.Number)
                {
                    if (p.Name is "Id") Add(parent, p.Value);
                    else if (p.Name.EndsWith("Id", StringComparison.Ordinal) || p.Name is "Good" or "City" or "Firm" or "Act" or "Bank" or "Paper" or "Port" or "Person")
                        Add(p.Name.EndsWith("Id", StringComparison.Ordinal) && p.Name.Length > 2 ? p.Name[..^2] : p.Name, p.Value);
                }
                else Walk(p.Value, p.Name, own);
            }
        }
        var opts = new JsonSerializerOptions { NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals, MaxDepth = 256 };
        using (var doc = JsonDocument.Parse(JsonSerializer.Serialize(sim.Snapshot(), opts))) Walk(doc.RootElement, "root");
        WalkData(sim.Data, "data", 0, new HashSet<object>(ReferenceEqualityComparer.Instance));
        foreach (var g in sim.Data.Goods) Add("Good", Str(g.Id));
        foreach (var c in sim.Data.Cities) { Add("City", Str(c.Id)); if (c.Abroad) Add("Port", Str(c.Id)); }
        foreach (var b in sim.Data.BuildingTypes) { Add("BuildingType", Str(b.Id)); }
        foreach (var a in sim.Data.Politics.Acts) Add("Act", Str(a.Id));
        _ids = ids;
        _allStrings = ids.Values.SelectMany(l => l).Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString()!).Distinct().ToList();
        _allNumbers = ids.Values.SelectMany(l => l).Where(v => v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out _)).Select(v => v.GetInt64()).Distinct().ToList();
        _allStrings.Sort(StringComparer.Ordinal);
        _allNumbers.Sort();
    }

    private static JsonElement Str(string s) { using var d = JsonDocument.Parse(JsonSerializer.Serialize(s)); return d.RootElement.Clone(); }

    /// <summary>Candidates for a parameter named <paramref name="name"/>: pools whose key matches it (City → Cities, BuildingId → Buildings...).</summary>
    private List<JsonElement>? Pool(string name)
    {
        string stem = name.EndsWith("Id", StringComparison.Ordinal) && name.Length > 2 ? name[..^2] : name;
        stem = stem switch
        {
            "Candidate" or "Person" => "Members", "Target" or "TargetFirm" => "Firms", "Project" => "Projects", "From" or "To" => "City",
            "TenorMonths" => "TenorsMonths", "Years" => "TermsYears", "Kind" when _rng.Next(2) == 0 => "Types", "Kind" => "-", _ => stem,
        };
        foreach (var k in new[] { "own:" + stem, "own:" + stem + "s", "own:" + stem + "es" })
            if (_ids.TryGetValue(k, out var own) && _rng.Next(4) != 0) return own;
        if (_ids.TryGetValue(stem, out var l)) return l;
        foreach (var k in new[] { stem + "s", stem + "es", stem.TrimEnd('y') + "ies" }) if (_ids.TryGetValue(k, out l)) return l;
        var hit = _ids.Keys.Where(k => k.StartsWith(stem, StringComparison.OrdinalIgnoreCase)).OrderBy(k => k, StringComparer.Ordinal).FirstOrDefault();
        return hit is null ? null : _ids[hit];
    }

    public IEnumerable<string> Keys() => _ids.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => $"{k.Key}: {k.Value.Count} e.g. {string.Join(",", k.Value.Take(4))}");

    private T Pick<T>(IReadOnlyList<T> xs) => xs[_rng.Next(xs.Count)];

    private object? Value(ParameterInfo p, string firm, IReadOnlyList<string> firms)
    {
        var t = Nullable.GetUnderlyingType(p.ParameterType) ?? p.ParameterType;
        string name = p.Name!;
        bool nullable = Nullable.GetUnderlyingType(p.ParameterType) != null || (!t.IsValueType && new NullabilityInfoContext().Create(p).WriteState == NullabilityState.Nullable);
        if (nullable && _rng.Next(name is "Plot" or "Method" ? 2 : 4) == 0) return null;
        if (name == "Tick") return 0L;
        if (name == "Firm" && t == typeof(string)) return _rng.Next(20) == 0 ? Pick(firms) : firm; // now and then try someone else's firm
        if (t == typeof(string))
        {
            if (name is "Text" or "Headline" or "Name" or "Title") return "Fuzz " + _rng.Next(1000);
            if (name is "Side") return _rng.Next(2) == 0 ? "aye" : "no";
            if (name is "Kind" && _rng.Next(2) == 0) return Pick(new[] { "keep", "offer", "buy", "none", "school", "works" });
            if (name is "Template") return Pick(new[] { "register", "bounty", "duty", "regulation", "burden" });
            var pool = Pool(name)?.Where(v => v.ValueKind == JsonValueKind.String).ToList();
            if (pool is { Count: > 0 } && _rng.Next(8) != 0) return Pick(pool).GetString();
            return _rng.Next(3) == 0 ? Pick(Words) : _allStrings.Count > 0 ? Pick(_allStrings) : "x";
        }
        if (t == typeof(long) || t == typeof(int))
        {
            long v;
            if (name is "OrderId" or "Id" && _rng.Next(2) == 0) return t == typeof(int) ? 0 : 0L; // 0 = a new order
            if (name is "Intensity") return t == typeof(int) ? (object)_rng.Next(1, 4) : (long)_rng.Next(1, 4);
            var pool = Pool(name)?.Where(x => x.ValueKind == JsonValueKind.Number && x.TryGetInt64(out _)).ToList();
            if (pool is { Count: > 0 } && _rng.Next(6) != 0) v = Pick(pool).GetInt64();
            else if (name.Contains("Farthings") || name is "Portion") v = _rng.Next(20) == 0 ? (long)_rng.Next(0, 5000) * 960 : System.Math.Max(0, _cash) / _rng.Next(20, 200);
            else if (name is "Floor") v = (long)_rng.Next(0, 200) * 96;
            else if (name.Contains("Percent") || name.Contains("Permille")) v = _rng.Next(-20, 1200);
            else if (name is "Quantity" or "Delta") v = _rng.Next(-5, 300);
            else if (name is "TenorMonths" or "Years" or "Intensity") v = _rng.Next(0, 30);
            else v = _rng.Next(3) == 0 && _allNumbers.Count > 0 ? Pick(_allNumbers) : _rng.Next(-1, 50);
            return t == typeof(int) ? (object)(int)Math.Clamp(v, int.MinValue, int.MaxValue) : v;
        }
        if (t == typeof(bool)) return _rng.Next(2) == 0;
        if (t.IsEnum) { var vs = Enum.GetValues(t); return vs.GetValue(_rng.Next(vs.Length)); }
        if (t == typeof(string[])) return Enumerable.Range(0, _rng.Next(3)).Select(_ => Pick(Words)).ToArray();
        if (t == typeof(Politics.SpeechLabels)) return RandomLabels();
        if (t.IsArray) return Array.CreateInstance(t.GetElementType()!, 0);
        // Records (e.g. nested specs): build recursively.
        var ctor = t.GetConstructors().OrderByDescending(c => c.GetParameters().Length).FirstOrDefault();
        return ctor?.Invoke(ctor.GetParameters().Select(q => Value(q, firm, firms)).ToArray());
    }

    private Politics.SpeechLabels RandomLabels()
    {
        string[] Some(string key) => (Pool(key)?.Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString()!).ToList() is { Count: > 0 } l)
            ? Enumerable.Range(0, _rng.Next(3)).Select(_ => Pick(l)).Distinct().ToArray() : Array.Empty<string>();
        var claims = Enumerable.Range(0, _rng.Next(3)).Select(_ => new Politics.Claim(Pick(new[] { "price", "population", "threat", "bread", "act_passed" }),
            Pool("City") is { } c ? Pick(c).GetString() : null, Pool("Good") is { } g ? Pick(g).GetString() : null, null, _rng.Next(0, 5000))).ToArray();
        return new Politics.SpeechLabels(Some("Factions"), Some("Frames"), claims, Array.Empty<string>());
    }

    /// <summary>A command of type <paramref name="t"/> for <paramref name="firm"/>.</summary>
    public SimCommand Make(Type t, string firm, IReadOnlyList<string> firms)
    {
        var ctor = t.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
        return (SimCommand)ctor.Invoke(ctor.GetParameters().Select(p => Value(p, firm, firms)).ToArray());
    }

    /// <summary>A random player command (not the host-only or firm-less ones).</summary>
    public SimCommand Next(string firm, IReadOnlyList<string> firms)
    {
        var t = Pick(PlayerTypes);
        return Make(t, firm, firms);
    }

    /// <summary>
    /// Like <see cref="Next"/>, but tries up to <paramref name="tries"/> candidates on a copy of the world and returns the
    /// first one the sim accepts (no "Cannot do that" event) within the round's budget (¼ of the seat's cash), so the soak exercises real state changes, not just refusals.
    /// Falls back to the last candidate. Counts acceptances per type in <see cref="Accepted"/>.
    /// </summary>
    public SimCommand NextValid(Simulation sim, string firm, IReadOnlyList<string> firms, int tries) => NextValid(Pick(PlayerTypes), sim, firm, firms, tries);

    public SimCommand NextValid(Type t, Simulation sim, string firm, IReadOnlyList<string> firms, int tries)
    {
        SimCommand cmd = Make(t, firm, firms);
        for (int i = 0; i < tries; i++)
        {
            if (i > 0) cmd = Make(t, firm, firms);
            var copy = sim.Clone();
            long tick = copy.Tick;
            long cashBefore = copy.Snapshot().Firms.FirstOrDefault(f => f.Id == firm)?.Cash ?? 0;
            copy.Execute(cmd with { Tick = tick });
            copy.Step();
            var after = copy.Snapshot();
            long cashAfter = after.Firms.FirstOrDefault(f => f.Id == firm)?.Cash ?? 0;
            long spend = cashBefore - cashAfter;
            bool affordable = spend <= _budget; // stay solvent for decades: at most a quarter of the cash per round of orders
            if (affordable && !after.Events.Any(e => e.Tick == tick && e.Message.StartsWith("Cannot do that", StringComparison.Ordinal)))
            {
                Accepted[t.Name] = Accepted.GetValueOrDefault(t.Name) + 1;
                if (spend > 0) _budget -= spend;
                return cmd;
            }
        }
        return cmd;
    }

    public Dictionary<string, int> Accepted { get; } = new();

    /// <summary>Command types in dependency order (things to own first, then the orders that act on them), for a guided tour.</summary>
    public static readonly string[][] Tour =
    {
        new[] { "BuildCommand", "OpenAgencyCommand", "OpenAccountCommand", "ExpandWarehouseCommand", "BuyCommand", "BuyLandCommand",
                "BuyNewspaperCommand", "FoundInstitutionCommand", "TakeMortgageCommand", "TakePartnerCommand", "PromoteLineCommand", "LobbyCommand" },
        new[] { "SetOrderCommand", "CreateRouteCommand", "OfferCommand", "SellCommand", "ArrangeOverdraftCommand", "DiscountBillCommand",
                "SetPayCommand", "SetStaffingCommand", "SetBuildingAutomationCommand", "UpgradeBuildingCommand", "RetrofitBuildingCommand",
                "AppointManagerCommand", "SetEducationCommand", "PlaceAdvertCommand", "SetEditorialLineCommand", "PrintAttackCommand",
                "PrintCampaignCommand", "EndowInstitutionCommand", "SetPatronageCommand", "RenameInstitutionCommand", "RestyleInstitutionCommand",
                "SubscribeLineCommand", "FoundLeagueCommand", "PhilanthropyCommand", "SetMarriageHoldCommand", "FundTownCommand" },
        new[] { "SetRouteOrderCommand", "MoveOrderCommand", "WithdrawOfferCommand", "SetBillRenewalCommand", "RepayLoanCommand",
                "DismissManagerCommand", "PlaceNoticeCommand", "JoinLeagueCommand", "ProposeBillCommand", "PromotePrivateActCommand", "ProposeMatchCommand" },
        new[] { "DeleteOrderCommand", "DeleteRouteCommand", "SellNewspaperCommand", "CloseAgencyCommand", "SellLandCommand", "DemolishBuildingCommand" },
    };

    public static readonly Type[] PlayerTypes = Registered.Where(t => t.GetConstructors().Any(c => c.GetParameters().Any(p => p.Name == "Firm"))).ToArray();
}
