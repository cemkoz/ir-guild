using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Commands;

// Civic institutions (ADR-028). Capital and upkeep are family spending (drawings), not investment in the firm: mostly consumption.

/// <summary>Found an institution of a type in a town on a free civic site, with an optional name and look (style, material, ornament ids).</summary>
public sealed record FoundInstitutionCommand(long Tick, string Firm, string City, string Type, string? Name = null,
    string? Style = null, string? Material = null, string? Ornament = null) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        var civic = data.Civic;
        if (f is null || civic is null || !s.Towns.Enabled || !TryIndex(() => data.CityIndex(City), out int c) || !TownSystem.Grows(data, c))
        { Reject(s, f, "unknown firm or town, or towns have no institutions."); return; }
        if (f.Bankrupt) { Reject(s, f, "the firm is bankrupt."); return; }
        int type = civic.TypeIndex(Type);
        if (type < 0) { Reject(s, f, $"unknown institution '{Type}'."); return; }
        var def = civic.File.Types[type];
        if (InstitutionSystem.Locked(data, s, c, type) is { } why) { Reject(s, f, $"cannot found a {def.Name} in {data.Cities[c].Name}: {why}."); return; }
        if (!InstitutionLook.TryResolve(data, s, Style, Material, Ornament, out int st, out int mat, out int orn, out string? bad)) { Reject(s, f, bad!); return; }
        string name = Name?.Trim() is { Length: > 0 } n ? n : $"The {f.Name} {def.Name}";
        if (Name is not null && name.Length > civic.File.NameMaxLength) { Reject(s, f, $"a name may have at most {civic.File.NameMaxLength} characters."); return; }
        long cost = civic.Capital(type, orn);
        if (f.Spendable < cost) { Reject(s, f, $"not enough cash or credit to found the {def.Name} ({Money.Format(cost)})."); return; }
        f.Cash -= cost;
        f.FamilyThisMonth += cost;
        int year = s.Year(data);
        var inst = new Institution
        {
            Id = s.Towns.NextInstitutionId++, City = c, Type = type, Patron = f.Index, Founded = year, Capital = cost, Name = name,
            Style = st, Material = mat, Ornament = orn, Restyled = year,
        };
        if (data.Dynasty != null && s.Dynasty.OfFirm(f.Index) is { } fam)
        {
            inst.FoundingStatus = Dynasty.DynastyData.F(data.Dynasty.File.Status.PhilanthropyStatusPerThousandPounds) * Fixed.Ratio(cost, 960_000)
                                  * Fixed.FromDecimal(def.Prestige);
            fam.Status += inst.FoundingStatus;
            Dynasty.DynastySystem.Recompute(data, s);
        }
        s.Towns.Institutions.Add(inst);
        if (f.IsPlayer) s.Log(f.Index, $"{name} is founded in {data.Cities[c].Name} ({Money.Format(cost)}; upkeep {Money.Format(civic.TypeUpkeep[type])} a year).");
    }
}

/// <summary>Add to an institution's endowment: upkeep is paid from it before the patron pays. Anyone may endow.</summary>
public sealed record EndowInstitutionCommand(long Tick, string Firm, long Institution, long Farthings) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        var i = InstitutionSystem.Find(s, Institution);
        if (f is null || i is null) { Reject(s, f, "no such institution."); return; }
        if (f.Bankrupt) { Reject(s, f, "the firm is bankrupt."); return; }
        if (Farthings <= 0) { Reject(s, f, "the amount must be positive."); return; }
        if (f.Spendable < Farthings) { Reject(s, f, "not enough cash or credit for the endowment."); return; }
        f.Cash -= Farthings;
        f.FamilyThisMonth += Farthings;
        i.Endowment += Farthings;
        if (f.IsPlayer) s.Log(f.Index, $"The family endows {i.Name} with {Money.Format(Farthings)}.");
    }
}

/// <summary>Whether the patron pays upkeep the endowment cannot (if not, quality decays once the endowment runs out).</summary>
public sealed record SetPatronageCommand(long Tick, string Firm, long Institution, bool Pays) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        var i = InstitutionSystem.Find(s, Institution);
        if (f is null || i is null || i.Patron != f.Index) { Reject(s, f, "only the patron can change that."); return; }
        i.PatronPays = Pays;
    }
}

public sealed record RenameInstitutionCommand(long Tick, string Firm, long Institution, string Name) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        var i = InstitutionSystem.Find(s, Institution);
        if (f is null || i is null || i.Patron != f.Index) { Reject(s, f, "only the patron can rename it."); return; }
        string n = Name?.Trim() ?? "";
        if (n.Length == 0 || n.Length > data.Civic!.File.NameMaxLength) { Reject(s, f, $"a name needs 1 to {data.Civic!.File.NameMaxLength} characters."); return; }
        i.Name = n;
    }
}

/// <summary>Reface an institution in a new style, material or ornament: costs a share of its capital, once a decade. Ornament is fixed at founding.</summary>
public sealed record RestyleInstitutionCommand(long Tick, string Firm, long Institution, string? Style = null, string? Material = null) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        var i = InstitutionSystem.Find(s, Institution);
        var civic = data.Civic;
        if (f is null || civic is null || i is null || i.Patron != f.Index) { Reject(s, f, "only the patron can restyle it."); return; }
        int year = s.Year(data);
        if (year < i.Restyled + civic.File.RestyleEveryYears) { Reject(s, f, $"it can be refaced again in {i.Restyled + civic.File.RestyleEveryYears}."); return; }
        if (!InstitutionLook.TryResolve(data, s, Style ?? civic.File.Styles[i.Style].Id, Material ?? civic.File.Materials[i.Material].Id,
                civic.File.Ornaments[i.Ornament].Id, out int st, out int mat, out _, out string? bad)) { Reject(s, f, bad!); return; }
        long cost = civic.RestyleShare.MulRound(i.Capital);
        if (f.Spendable < cost) { Reject(s, f, $"not enough cash or credit to reface it ({Money.Format(cost)})."); return; }
        f.Cash -= cost;
        f.FamilyThisMonth += cost;
        i.Style = st; i.Material = mat; i.Restyled = year;
        if (f.IsPlayer) s.Log(f.Index, $"{i.Name} is refaced ({Money.Format(cost)}).");
    }
}

internal static class InstitutionLook
{
    /// <summary>Resolves look ids (null = the first listed); each must be in fashion by this year.</summary>
    internal static bool TryResolve(GameData data, WorldState s, string? style, string? material, string? ornament,
        out int st, out int mat, out int orn, out string? why)
    {
        var file = data.Civic!.File;
        int year = s.Year(data);
        st = InstitutionsData.PartIndex(file.Styles, style);
        mat = InstitutionsData.PartIndex(file.Materials, material);
        orn = InstitutionsData.PartIndex(file.Ornaments, ornament);
        why = st < 0 ? $"unknown style '{style}'." : mat < 0 ? $"unknown material '{material}'." : orn < 0 ? $"unknown ornament '{ornament}'." : null;
        if (why is null && file.Styles[st].FromYear > year) why = $"{file.Styles[st].Name} is not built before {file.Styles[st].FromYear}.";
        if (why is null && file.Materials[mat].FromYear > year) why = $"{file.Materials[mat].Name} is not used before {file.Materials[mat].FromYear}.";
        if (why is null && file.Ornaments[orn].FromYear > year) why = $"{file.Ornaments[orn].Name} is not built before {file.Ornaments[orn].FromYear}.";
        return why is null;
    }
}
