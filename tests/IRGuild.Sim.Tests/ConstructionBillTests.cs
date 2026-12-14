using System.Text.Json.Nodes;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Data;
using IRGuild.Sim.Systems;
using Xunit;

namespace IRGuild.Sim.Tests;

/// <summary>ADR-038: works are paid for partly in goods bought at the town's market.</summary>
public class ConstructionBillTests
{
    private const string P = Simulation.PlayerFirmId;

    private static readonly Lazy<GameData> Enabled = new(() =>
    {
        string dir = Path.Combine(Path.GetTempPath(), "irguild-bill-" + Environment.ProcessId);
        Directory.CreateDirectory(dir);
        foreach (var f in Directory.GetFiles(TestData.GameDataDir)) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)), true);
        string eco = Path.Combine(dir, "economy.json");
        var node = JsonNode.Parse(File.ReadAllText(eco))!;
        node["constructionBill"]!["enabled"] = true;
        File.WriteAllText(eco, node.ToJsonString());
        return GameData.LoadFromDirectory(dir);
    });

    [Fact]
    public void ShippedData_PaysWorksInCash()
    {
        var data = TestData.Load();
        Assert.Null(data.Economy.ConstructionBill);
        var sim = new Simulation(data, 42, "merchant");
        Assert.Equal(123_456, ConstructionBills.Quote(data, sim.State, data.CityIndex("manchester"), 123_456));
    }

    [Fact]
    public void Enabled_BuildingDrawsMachineryFromTheTownsMarket()
    {
        var data = Enabled.Value;
        Assert.NotNull(data.Economy.ConstructionBill);
        var sim = new Simulation(data, 42, "merchant");
        var s = sim.State;
        int mcr = data.CityIndex("manchester"), mach = data.GoodIndex("machinery");
        int ix = s.Ix(mcr, mach);
        long stock = s.Stock[ix], offtake = s.Offtake[ix];
        long cash = s.Firms.Single(f => f.Id == P).Cash;
        var mill = data.BuildingTypes.Single(b => b.Id == "spinning_mill");
        long cost = Tech.Technology.BestNew(data, s, mill.Index, firm: s.Firms.Single(f => f.Id == P).Index).BuildCostPerLevel;
        long quote = ConstructionBills.Quote(data, s, mcr, cost);
        Assert.Equal(stock, s.Stock[ix]); // a quote moves nothing

        var firm = s.Firms.Single(f => f.Id == P);
        Assert.NotNull(FirmActions.Build(data, s, firm, mcr, mill.Index, out var err));
        Assert.Null(err);
        long want = Fixed.FromDecimal(0.15m).MulRound(cost) / data.Goods[mach].BasePriceFarthings;
        Assert.True(s.Stock[ix] < stock, "machinery stock fell");
        Assert.True(s.Offtake[ix] >= offtake + Math.Min(want, stock / 2), "the bill counts as offtake");
        // Near base prices the bill is close to the headline cost (spread, fee and price slope on top).
        Assert.InRange(quote, cost * 8 / 10, cost * 13 / 10);
        Assert.Equal(cash - quote, firm.Cash);
    }

    [Fact]
    public void Enabled_WhatTheMarketCannotSupply_ComesInAtAPremium()
    {
        var data = Enabled.Value;
        var sim = new Simulation(data, 42, "merchant");
        var s = sim.State;
        int mcr = data.CityIndex("manchester");
        long cost = 4_000L * 960;
        long full = ConstructionBills.Quote(data, s, mcr, cost);
        foreach (int g in data.Economy.ConstructionBill!.Goods) s.Stock[s.Ix(mcr, g)] = 0;
        long empty = ConstructionBills.Quote(data, s, mcr, cost);
        Assert.True(empty > full, $"empty markets {empty} vs stocked {full}");
        // goods share 25% at base × 1.25 + 75% cash
        Assert.InRange(empty, cost * 1_0625 / 1_0000 - 960, cost * 1_0625 / 1_0000 + 960);
    }
}
