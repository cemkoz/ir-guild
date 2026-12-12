using IRGuild.Sim.Numerics;

namespace IRGuild.Sim.Tests;

public class FixedTests
{
    [Fact]
    public void Arithmetic_IsExactForRepresentableValues()
    {
        var a = Fixed.FromDecimal(1.5m);
        var b = Fixed.FromDecimal(0.25m);
        Assert.Equal(Fixed.FromDecimal(1.75m), a + b);
        Assert.Equal(Fixed.FromDecimal(1.25m), a - b);
        Assert.Equal(Fixed.FromDecimal(0.375m), a * b);
        Assert.Equal(Fixed.FromInt(6), a / b);
    }

    [Theory]
    [InlineData(10, 0.5, 5)]
    [InlineData(3, 0.5, 2)]   // 1.5 → 2 (half to even)
    [InlineData(5, 0.5, 2)]   // 2.5 → 2 (half to even)
    [InlineData(-3, 0.5, -2)] // -1.5 → -2
    [InlineData(1000, 0.333, 333)]
    public void MulRound_RoundsHalfToEven(long value, double factor, long expected)
    {
        Assert.Equal(expected, Fixed.FromDecimal((decimal)factor).MulRound(value));
    }

    [Fact]
    public void Ratio_MatchesDivision()
    {
        Assert.Equal(Fixed.FromDecimal(0.75m), Fixed.Ratio(3, 4));
        Assert.Equal(Fixed.FromInt(-2), Fixed.Ratio(-8, 4));
    }

    [Fact]
    public void Overflow_Throws()
    {
        Assert.Throws<OverflowException>(() => Fixed.FromInt(int.MaxValue) * Fixed.FromInt(4));
    }
}
