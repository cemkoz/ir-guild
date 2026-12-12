using System.Security.Cryptography;
using IRGuild.Sim.Numerics;

namespace IRGuild.Sim.Tests;

public class FixedMathTests
{
    private static double D(Fixed f) => (double)f.ToDecimal();

    [Fact]
    public void ISqrt_IsExactFloor()
    {
        var r = new System.Random(1); // test-only; the sim bans System.Random
        for (int i = 0; i < 2000; i++)
        {
            UInt128 n = ((UInt128)(ulong)r.NextInt64() << 64) | (ulong)r.NextInt64();
            n >>= r.Next(0, 127);
            UInt128 s = FixedMath.ISqrt(n);
            Assert.True(s * s <= n);
            Assert.True((s + 1) * (s + 1) > n);
        }
    }

    [Theory]
    [InlineData(0.001)] [InlineData(0.1)] [InlineData(0.5)] [InlineData(1)] [InlineData(1.000001)]
    [InlineData(2)] [InlineData(3.7)] [InlineData(1000)] [InlineData(1e6)]
    public void Log2_MatchesDouble(double x)
    {
        var fx = Fixed.FromDecimal((decimal)x);
        double got = D(FixedMath.Log2(fx));
        // Compare against the exactly representable input, so we test the algorithm, not quantisation.
        Assert.InRange(got - Math.Log2(D(fx)), -2e-8, 2e-8);
    }

    [Theory]
    [InlineData(-20)] [InlineData(-3.25)] [InlineData(-0.5)] [InlineData(0)] [InlineData(0.000001)]
    [InlineData(0.5)] [InlineData(1)] [InlineData(4.75)] [InlineData(20)]
    public void Exp2_MatchesDoubleRelative(double y)
    {
        var fy = Fixed.FromDecimal((decimal)y);
        double expected = Math.Pow(2, D(fy));
        double got = D(FixedMath.Exp2(fy));
        // Absolute floor of 2^-31 covers Q32.32 resolution for tiny results.
        Assert.True(Math.Abs(got - expected) <= expected * 1e-8 + 5e-10, $"2^{y}: got {got}, expected {expected}");
    }

    [Fact]
    public void Pow_MatchesDoubleOverSimRange()
    {
        // The sim evaluates ratio^elasticity with ratio in [1e-4, 1e4] and |elasticity| ≤ 2.
        foreach (double x in new[] { 1e-4, 0.01, 0.2, 0.5, 0.9, 1.0, 1.1, 2, 7.5, 100, 1e4 })
            foreach (double e in new[] { -2, -1.2, -0.3, 0, 0.3, 0.6, 1, 2 })
            {
                double expected = Math.Pow(x, e);
                double got = D(FixedMath.Pow(Fixed.FromDecimal((decimal)x), Fixed.FromDecimal((decimal)e)));
                Assert.True(Math.Abs(got - expected) <= expected * 2e-6 + 1e-9, $"{x}^{e}: got {got}, expected {expected}");
            }
    }

    [Fact]
    public void Exp2_SaturatesInsteadOfOverflowing()
    {
        Assert.Equal(Fixed.MaxValue, FixedMath.Exp2(Fixed.FromInt(40)));
        Assert.Equal(Fixed.Zero, FixedMath.Exp2(Fixed.FromInt(-70)));
    }

    /// <summary>
    /// Golden test: pins the exact bits of 4,096 Pow evaluations. If this fails on one OS/arch but
    /// passes on another, determinism is broken. Change the golden only with an ADR.
    /// </summary>
    [Fact]
    public void Pow_GoldenBits_AreStable()
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buf = new byte[8];
        for (int i = 1; i <= 64; i++)
            for (int j = -32; j < 32; j++)
            {
                var x = Fixed.Ratio(i * i, 97);
                var e = Fixed.Ratio(j, 16);
                BitConverter.TryWriteBytes(buf, FixedMath.Pow(x, e).Raw);
                sha.AppendData(buf);
            }
        string hash = Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
        Assert.Equal(GoldenPowHash, hash);
    }

    internal const string GoldenPowHash = "1ad526cea2d4dd360dc9776919516d6d55a99d2a198bdabc0d71b21af17f874a";
}
