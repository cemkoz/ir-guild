using System.Text;

namespace IRGuild.Sim.Hashing;

/// <summary>FNV-1a 64-bit. Stable string hashing (string.GetHashCode is randomised per process).</summary>
public static class Fnv1a
{
    public static ulong Hash64(string s) => Hash64(Encoding.UTF8.GetBytes(s));

    public static ulong Hash64(ReadOnlySpan<byte> data)
    {
        ulong h = 14695981039346656037UL;
        foreach (byte b in data)
        {
            h ^= b;
            h = unchecked(h * 1099511628211UL);
        }
        return h;
    }
}
