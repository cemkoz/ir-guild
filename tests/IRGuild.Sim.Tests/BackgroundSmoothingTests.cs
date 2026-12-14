using IRGuild.Sim.Numerics;
using IRGuild.Sim.Systems;
using Xunit;

namespace IRGuild.Sim.Tests;

/// <summary>Background workshops taper below break-even instead of switching on/off (economy.backgroundSmoothBand).</summary>
public class BackgroundSmoothingTests
{
    private static readonly Fixed Band = Fixed.FromDecimal(0.1m);

    [Fact]
    public void ProfitableWorkshop_RunsFull()
    {
        Assert.Equal(100, EconomySystems.SmoothedBatches(100, margin: 5, unitCost: 1000, Band));
        Assert.Equal(100, EconomySystems.SmoothedBatches(100, margin: 0, unitCost: 1000, Band));
    }

    [Fact]
    public void BelowBreakEven_OutputFallsLinearly_ToZeroAtTheBandEdge()
    {
        // band width = 0.1 × 1000 = 100 farthings a batch
        Assert.Equal(75, EconomySystems.SmoothedBatches(100, margin: -25, unitCost: 1000, Band));
        Assert.Equal(10, EconomySystems.SmoothedBatches(100, margin: -90, unitCost: 1000, Band));
        Assert.Equal(0, EconomySystems.SmoothedBatches(100, margin: -100, unitCost: 1000, Band));
        Assert.Equal(0, EconomySystems.SmoothedBatches(100, margin: -500, unitCost: 1000, Band));
    }

    [Fact]
    public void ZeroBand_KeepsTheOldOnOffRule()
    {
        Assert.Equal(100, EconomySystems.SmoothedBatches(100, margin: 1, unitCost: 1000, Fixed.Zero));
        Assert.Equal(0, EconomySystems.SmoothedBatches(100, margin: 0, unitCost: 1000, Fixed.Zero));
        Assert.Equal(0, EconomySystems.SmoothedBatches(100, margin: -1, unitCost: 1000, Fixed.Zero));
    }

    [Fact]
    public void ShippedData_SmoothsBackgroundWork()
    {
        var data = TestData.Load();
        Assert.True(data.Economy.BackgroundSmoothBand > Fixed.Zero);
    }
}
