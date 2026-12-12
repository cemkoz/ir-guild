namespace IRGuild.Sim.Random;

/// <summary>
/// PCG32 (O'Neill 2014, XSH-RR). Small, fast, statistically sound, and fully specified,
/// so its output is identical on every platform. Each sim subsystem owns its own stream,
/// derived from the world seed and a stable subsystem name, so adding a draw in one
/// subsystem never shifts another subsystem's sequence.
/// </summary>
public sealed class Rng
{
    private const ulong Multiplier = 6364136223846793005UL;
    private ulong _state;
    private readonly ulong _inc;

    public Rng(ulong seed, ulong stream)
    {
        _inc = (stream << 1) | 1UL;
        _state = 0;
        NextUInt();
        _state += seed;
        NextUInt();
    }

    private Rng(Rng other)
    {
        _state = other._state;
        _inc = other._inc;
    }

    /// <summary>Independent copy continuing the same sequence.</summary>
    public Rng Clone() => new(this);

    /// <summary>Stream for a named subsystem. Name hashing uses FNV-1a (stable across runs).</summary>
    public static Rng ForSubsystem(ulong worldSeed, string subsystem) =>
        new(SplitMix64(worldSeed ^ Hashing.Fnv1a.Hash64(subsystem)), Hashing.Fnv1a.Hash64(subsystem));

    public static ulong SplitMix64(ulong x)
    {
        x += 0x9E3779B97F4A7C15UL;
        x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
        x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
        return x ^ (x >> 31);
    }

    public uint NextUInt()
    {
        ulong old = _state;
        _state = unchecked(old * Multiplier + _inc);
        uint xorshifted = (uint)(((old >> 18) ^ old) >> 27);
        int rot = (int)(old >> 59);
        return (xorshifted >> rot) | (xorshifted << ((-rot) & 31));
    }

    /// <summary>Uniform integer in [0, bound) without modulo bias (Lemire's method).</summary>
    public uint NextUInt(uint bound)
    {
        if (bound == 0) throw new ArgumentOutOfRangeException(nameof(bound));
        ulong m = (ulong)NextUInt() * bound;
        uint low = (uint)m;
        if (low < bound)
        {
            uint threshold = (uint)(-(int)bound) % bound;
            while (low < threshold)
            {
                m = (ulong)NextUInt() * bound;
                low = (uint)m;
            }
        }
        return (uint)(m >> 32);
    }

    /// <summary>Uniform in [0, 1).</summary>
    public Numerics.Fixed NextUnit() => Numerics.Fixed.FromRaw(NextUInt());

    /// <summary>Approximately N(0,1): Irwin–Hall sum of 12 uniforms minus 6. Bounded in [-6, 6].</summary>
    public Numerics.Fixed NextStandardNormalApprox()
    {
        long sum = 0;
        for (int i = 0; i < 12; i++) sum += NextUInt();
        return Numerics.Fixed.FromRaw(sum - 6 * Numerics.Fixed.OneRaw);
    }

    internal ulong State => _state;
    internal ulong Increment => _inc;
}
