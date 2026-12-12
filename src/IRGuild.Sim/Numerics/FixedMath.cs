using System.Numerics;

namespace IRGuild.Sim.Numerics;

/// <summary>
/// Integer-only transcendental functions on <see cref="Fixed"/>. Deterministic by construction:
/// no floating point, no platform libm. Accuracy ≈ 1e-8 relative over the ranges the sim uses
/// (see FixedMathTests).
/// </summary>
public static class FixedMath
{
    private const int TableFracBits = 62;
    // Exp2Table[k] = 2^(2^-(k+1)) in Q2.62, built by repeated integer square roots of 2.
    private static readonly ulong[] Exp2Table = BuildExp2Table();

    private static ulong[] BuildExp2Table()
    {
        var t = new ulong[32];
        UInt128 prev = (UInt128)2 << TableFracBits; // 2.0 in Q62
        for (int k = 0; k < 32; k++)
        {
            prev = ISqrt(prev << TableFracBits);
            t[k] = (ulong)prev;
        }
        return t;
    }

    /// <summary>floor(sqrt(n)) for 128-bit unsigned n (Newton's method, integer-only).</summary>
    internal static UInt128 ISqrt(UInt128 n)
    {
        if (n < 2) return n;
        int bits = 128 - (int)UInt128.LeadingZeroCount(n);
        UInt128 x = (UInt128)1 << ((bits + 1) / 2); // x ≥ sqrt(n)
        while (true)
        {
            UInt128 y = (x + n / x) >> 1;
            if (y >= x) return x;
            x = y;
        }
    }

    /// <summary>Base-2 logarithm. x must be &gt; 0.</summary>
    public static Fixed Log2(Fixed x)
    {
        if (x.Raw <= 0) throw new ArgumentOutOfRangeException(nameof(x), "Log2 requires x > 0.");
        ulong raw = (ulong)x.Raw;
        int msb = 63 - BitOperations.LeadingZeroCount(raw);
        int intPart = msb - Fixed.FracBits;
        // Normalise mantissa to [1, 2) in Q32.
        ulong y = msb >= Fixed.FracBits ? raw >> (msb - Fixed.FracBits) : raw << (Fixed.FracBits - msb);
        long result = (long)intPart << Fixed.FracBits;
        const ulong two = 2UL << Fixed.FracBits;
        for (int i = Fixed.FracBits - 1; i >= 0; i--)
        {
            y = (ulong)(((UInt128)y * y) >> Fixed.FracBits);
            if (y >= two)
            {
                y >>= 1;
                result |= 1L << i;
            }
        }
        return Fixed.FromRaw(result);
    }

    /// <summary>2^y. Saturates to Fixed.MaxValue on overflow and to 0 on underflow.</summary>
    public static Fixed Exp2(Fixed y)
    {
        long intPart = y.Raw >> Fixed.FracBits;
        ulong frac = (ulong)(y.Raw & (Fixed.OneRaw - 1));
        ulong acc = 1UL << TableFracBits; // 1.0 in Q62
        for (int k = 0; k < Fixed.FracBits; k++)
        {
            if ((frac & (1UL << (Fixed.FracBits - 1 - k))) != 0)
                acc = (ulong)(((UInt128)acc * Exp2Table[k]) >> TableFracBits);
        }
        // acc in [1, 2) as Q62 → Q32 with rounding.
        long q32 = (long)((acc + (1UL << (TableFracBits - Fixed.FracBits - 1))) >> (TableFracBits - Fixed.FracBits));
        if (intPart >= 0)
        {
            if (intPart >= 62 - Fixed.FracBits) return Fixed.MaxValue;
            return Fixed.FromRaw(q32 << (int)intPart);
        }
        if (intPart <= -63) return Fixed.Zero;
        return Fixed.FromRaw(q32 >> (int)-intPart);
    }

    /// <summary>x^e for x &gt; 0.</summary>
    public static Fixed Pow(Fixed x, Fixed e)
    {
        if (e == Fixed.Zero) return Fixed.One;
        return Exp2(Log2(x) * e);
    }
}
