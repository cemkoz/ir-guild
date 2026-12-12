using IRGuild.Sim.Random;

namespace IRGuild.Sim.Tests;

public class RngTests
{
    [Fact]
    public void Pcg32_MatchesReferenceImplementation()
    {
        // Known-answer test from the reference pcg32-demo (seed 42, sequence 54).
        var rng = new Rng(42, 54);
        uint[] expected = { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e };
        foreach (var e in expected) Assert.Equal(e, rng.NextUInt());
    }

    [Fact]
    public void SubsystemStreams_AreIndependentAndReproducible()
    {
        var a1 = Rng.ForSubsystem(7, "supply-shocks");
        var a2 = Rng.ForSubsystem(7, "supply-shocks");
        var b = Rng.ForSubsystem(7, "politics");
        var xs = Enumerable.Range(0, 16).Select(_ => a1.NextUInt()).ToArray();
        Assert.Equal(xs, Enumerable.Range(0, 16).Select(_ => a2.NextUInt()).ToArray());
        Assert.NotEqual(xs, Enumerable.Range(0, 16).Select(_ => b.NextUInt()).ToArray());
    }

    [Fact]
    public void BoundedDraws_StayInRange_AndCoverIt()
    {
        var rng = new Rng(1, 1);
        var seen = new bool[7];
        for (int i = 0; i < 10_000; i++)
        {
            uint v = rng.NextUInt(7);
            Assert.InRange(v, 0u, 6u);
            seen[v] = true;
        }
        Assert.All(seen, Assert.True);
    }

    [Fact]
    public void NormalApprox_HasRoughlyUnitMoments()
    {
        var rng = new Rng(3, 3);
        const int n = 20_000;
        double sum = 0, sumSq = 0;
        for (int i = 0; i < n; i++)
        {
            double z = (double)rng.NextStandardNormalApprox().ToDecimal();
            sum += z;
            sumSq += z * z;
        }
        double mean = sum / n, variance = sumSq / n - mean * mean;
        Assert.InRange(mean, -0.05, 0.05);
        Assert.InRange(variance, 0.95, 1.05);
    }
}
