using System;
using System.Collections.Generic;
using System.Linq;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>One line of a works' unit cost, per display lot of its main output (farthings). Input lines carry the good id.</summary>
public sealed record UnitCostLine(string Kind, string Label, long PerLot, string? Good = null);

/// <summary>
/// A works' economics at today's local prices, per display lot (Ui.Lot) of its main output, running full. Computed the way
/// FirmSystems.Buildings does: inputs at local prices, wages at the town's wage level, the method's running cost and any patent
/// licence, the manager's salary and the agency loss at hired-managed works, less by-products. Shared by Intelligence's
/// Full accounts and the Ledger's works folio.
/// </summary>
public sealed record WorksUnit(string MainGood, long Lot, long CapacityBatches, long OutputPerBatch, long WagesPerMonth, long SalaryPerMonth,
    long AgencyPermille, IReadOnlyList<UnitCostLine> Lines, long UnitCost, long PriceHere, long Margin)
{
    public long InputsPerLot => Lines.Where(l => l.Kind == "input").Sum(l => l.PerLot);
}

public static class WorksEconomics
{
    /// <summary>Null when the works makes nothing (no outputs).</summary>
    public static WorksUnit? Unit(GameSession g, BuildingSnapshot b)
    {
        var d = g.Data;
        var bt = d.BuildingTypes[d.BuildingTypeIndex(b.Type)];
        var tech = d.Technology;
        var method = tech is { Enabled: true } && b.Method != "" ? tech.Methods.FirstOrDefault(m => m.Id == b.Method) : null;
        var recipe = d.Recipes[method?.Recipe ?? bt.Recipe];
        if (recipe.Outputs.Length == 0) return null;
        long capacity = (method?.BatchesPerLevel ?? bt.BatchesPerMonth) * b.Level;
        long wageLevel = g.Snap.Wages?.Towns.FirstOrDefault(t => t.City == b.City)?.LevelPermille ?? 1000;
        long wages = (method?.WagesPerLevel ?? bt.WagesPerMonthFarthings) * b.Level * wageLevel / 1000;
        long salary = b.Managed ? d.Economy.ManagerSalaryPerMonthFarthings : 0;
        long running = method?.ConversionPerBatch ?? recipe.ConversionCostFarthings;
        long licence = method != null && g.Snap.Year < method.PatentUntilYear ? method.LicencePerBatch : 0;
        long agency = b.Managed ? g.Snap.Firms.First(f => f.Id == b.Firm).AgencyLossPermille : 0;
        var city = d.Cities[d.CityIndex(b.City)];
        long Local(int good) => city.HasMarket[good] ? g.Market(b.City, d.Goods[good].Id).PriceFarthings : d.Goods[good].BasePriceFarthings;

        var main = recipe.Outputs[0];
        var mg = d.Goods[main.Good];
        long lot = Ui.Lot(mg);
        long unitsFull = Math.Max(1, main.Quantity * capacity);
        long PerBatch(long perBatch) => perBatch * lot / Math.Max(1, main.Quantity);
        long PerMonth(long perMonth) => perMonth * lot / unitsFull;
        var lines = new List<UnitCostLine>();
        foreach (var i in recipe.Inputs) lines.Add(new("input", d.Goods[i.Good].Name, PerBatch(i.Quantity * Local(i.Good)), d.Goods[i.Good].Id));
        lines.Add(new("wages", "Wages", PerMonth(wages)));
        if (salary > 0) lines.Add(new("manager", "Manager's salary", PerMonth(salary)));
        lines.Add(new("running", "Running cost", PerBatch(running)));
        if (licence > 0) lines.Add(new("licence", "Patent licence", PerBatch(licence)));
        long price = Local(main.Good) * lot;
        if (agency > 0) lines.Add(new("agency", "Lost to agency", price * agency / 1000));
        long by = PerBatch(recipe.Outputs.Skip(1).Sum(o => o.Quantity * Local(o.Good)));
        if (by > 0) lines.Add(new("byproduct", "Less by-products", -by));
        long unit = lines.Sum(l => l.PerLot);
        return new WorksUnit(mg.Id, lot, capacity, main.Quantity, wages, salary, agency, lines, unit, price, price - unit);
    }
}
