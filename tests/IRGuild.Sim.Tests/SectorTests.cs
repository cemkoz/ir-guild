namespace IRGuild.Sim.Tests;

/// <summary>Sectors: one list group and colour for goods and works types (Cem 2026-12-14, docs/specs/sectors-and-colours.md).</summary>
public class SectorTests
{
    [Fact]
    public void EveryGoodAndWorksType_HasAKnownSector_AndWorksWearTheirOutputs()
    {
        var d = TestData.Load();
        Assert.True(d.Sectors.Count >= 10);
        Assert.All(d.Sectors, s => Assert.Matches("^#[0-9A-Fa-f]{6}$", s.Colour));
        Assert.Equal(d.Sectors.Count, d.Sectors.Select(s => s.Colour.ToUpperInvariant()).Distinct().Count());
        Assert.All(d.Goods, g => Assert.Contains(d.Sectors, s => s.Id == g.Sector));
        foreach (var b in d.BuildingTypes)
            Assert.Equal(d.Goods[d.Recipes[b.Recipe].Outputs[0].Good].Sector, b.Sector);
        Assert.Equal("textiles", d.BuildingTypes[d.BuildingTypeIndex("spinning_mill")].Sector);
        Assert.Equal("textiles", new Simulation(d, 1, "merchant").Snapshot().Goods.First(g => g.Id == "cotton_yarn").Sector);
    }

    [Fact]
    public void ReservedColours_AreNotSectorColours()
    {
        // Profit/loss (verdigris, vermilion), the player's madder and money's gilt stay reserved (style guide).
        var reserved = new[] { "#4F8A7B", "#B5432F", "#8E2F3A", "#B08D3C", "#346454", "#9E3826" };
        Assert.All(TestData.Load().Sectors, s => Assert.DoesNotContain(s.Colour.ToUpperInvariant(), reserved));
    }
}
