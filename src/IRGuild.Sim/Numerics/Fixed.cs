using System.Globalization;

namespace IRGuild.Sim.Numerics;

/// <summary>
/// Signed Q32.32 fixed-point number. Used for every non-integer quantity in the sim
/// (rates, elasticities, ratios). Arithmetic is integer-only, so results are bit-identical
/// on every platform and runtime, which lockstep multiplayer and replays require.
/// Range ≈ ±2.1e9, resolution 2^-32 ≈ 2.3e-10.
/// </summary>
public readonly struct Fixed : IEquatable<Fixed>, IComparable<Fixed>
{
    public const int FracBits = 32;
    public const long OneRaw = 1L << FracBits;

    public readonly long Raw;

    private Fixed(long raw) => Raw = raw;

    public static Fixed FromRaw(long raw) => new(raw);
    public static Fixed FromInt(long value) => new(checked(value << FracBits));

    /// <summary>Exact conversion from decimal (decimal arithmetic is software-defined, hence deterministic).</summary>
    public static Fixed FromDecimal(decimal value) =>
        new((long)decimal.Round(value * OneRaw, MidpointRounding.ToEven));

    /// <summary>a / b as a fixed-point ratio of two integers.</summary>
    public static Fixed Ratio(long numerator, long denominator) =>
        new((long)(((Int128)numerator << FracBits) / denominator));

    public static readonly Fixed Zero = new(0);
    public static readonly Fixed One = new(OneRaw);
    public static readonly Fixed Half = new(OneRaw / 2);
    public static readonly Fixed MaxValue = new(long.MaxValue);
    public static readonly Fixed MinValue = new(long.MinValue);

    /// <summary>Largest integer ≤ value.</summary>
    public long Floor() => Raw >> FracBits;
    public long Ceiling() => -((-Raw) >> FracBits);

    /// <summary>Round half to even toward an integer.</summary>
    public long Round()
    {
        long floor = Raw >> FracBits;
        long frac = Raw & (OneRaw - 1);
        long half = OneRaw / 2;
        if (frac > half || (frac == half && (floor & 1) != 0)) return floor + 1;
        return floor;
    }

    /// <summary>Multiplies an integer by this factor and rounds to nearest (half even).</summary>
    public long MulRound(long value)
    {
        Int128 p = (Int128)value * Raw;
        Int128 floor = p >> FracBits;
        Int128 frac = p - (floor << FracBits);
        long half = OneRaw / 2;
        if (frac > half || (frac == half && (floor & 1) != 0)) floor += 1;
        return (long)floor;
    }

    public static Fixed operator +(Fixed a, Fixed b) => new(checked(a.Raw + b.Raw));
    public static Fixed operator -(Fixed a, Fixed b) => new(checked(a.Raw - b.Raw));
    public static Fixed operator -(Fixed a) => new(checked(-a.Raw));
    public static Fixed operator *(Fixed a, Fixed b) => new(checked((long)(((Int128)a.Raw * b.Raw) >> FracBits)));
    public static Fixed operator /(Fixed a, Fixed b) => new(checked((long)(((Int128)a.Raw << FracBits) / b.Raw)));
    public static Fixed operator *(Fixed a, long b) => new(checked(a.Raw * b));

    public static bool operator <(Fixed a, Fixed b) => a.Raw < b.Raw;
    public static bool operator >(Fixed a, Fixed b) => a.Raw > b.Raw;
    public static bool operator <=(Fixed a, Fixed b) => a.Raw <= b.Raw;
    public static bool operator >=(Fixed a, Fixed b) => a.Raw >= b.Raw;
    public static bool operator ==(Fixed a, Fixed b) => a.Raw == b.Raw;
    public static bool operator !=(Fixed a, Fixed b) => a.Raw != b.Raw;

    public static Fixed Min(Fixed a, Fixed b) => a.Raw <= b.Raw ? a : b;
    public static Fixed Max(Fixed a, Fixed b) => a.Raw >= b.Raw ? a : b;
    public static Fixed Clamp(Fixed v, Fixed lo, Fixed hi) => v < lo ? lo : v > hi ? hi : v;

    public bool Equals(Fixed other) => Raw == other.Raw;
    public override bool Equals(object? obj) => obj is Fixed f && f.Raw == Raw;
    public override int GetHashCode() => Raw.GetHashCode();
    public int CompareTo(Fixed other) => Raw.CompareTo(other.Raw);

    /// <summary>Display only. Never feed the result back into the sim.</summary>
    public decimal ToDecimal() => (decimal)Raw / OneRaw;
    public override string ToString() => ToDecimal().ToString("0.######", CultureInfo.InvariantCulture);
}
