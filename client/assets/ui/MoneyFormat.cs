// Pure money formatting for the client. No floating point; input is the sim's long farthings.
// 960 farthings = GBP 1 = 20s; 48 farthings = 1s = 12d; 4 farthings = 1d.
using System.Text;

namespace IRGuild.Client;

public static class MoneyFormat
{
    const ulong FarthingsPerPound = 960, FarthingsPerShilling = 48, FarthingsPerPenny = 4;
    const string Minus = "−";

    static void Split(long farthings, out bool neg, out ulong pounds, out ulong s, out ulong d, out ulong f)
    {
        neg = farthings < 0;
        ulong a = neg ? (ulong)(-(farthings + 1)) + 1UL : (ulong)farthings; // safe for long.MinValue
        pounds = a / FarthingsPerPound; a %= FarthingsPerPound;
        s = a / FarthingsPerShilling; a %= FarthingsPerShilling;
        d = a / FarthingsPerPenny; f = a % FarthingsPerPenny;
    }

    static string Thousands(ulong n)
    {
        string raw = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var sb = new StringBuilder();
        for (int i = 0; i < raw.Length; i++)
        {
            if (i > 0 && (raw.Length - i) % 3 == 0) sb.Append(',');
            sb.Append(raw[i]);
        }
        return sb.ToString();
    }

    static string Frac(ulong f) => f switch { 1 => "¼", 2 => "½", 3 => "¾", _ => "" };

    /// <summary>Full form with quarter glyphs (zero parts omitted below the leading unit).
    /// Examples: 1156200 -> "£1,204 7s 6d"; 1156202 -> "£1,204 7s 6½d"; 5760 -> "£6"; 5766 -> "£6 0s 1½d"; 360 -> "7s 6d"; 5 -> "1¼d"; 0 -> "0d"; -360 -> "−7s 6d".</summary>
    public static string Full(long farthings)
    {
        Split(farthings, out bool neg, out ulong p, out ulong s, out ulong d, out ulong f);
        var sb = new StringBuilder(neg ? Minus : "");
        bool hasPence = d > 0 || f > 0;
        if (p > 0)
        {
            sb.Append('£').Append(Thousands(p));
            if (s > 0 || hasPence) sb.Append(' ').Append(s).Append('s');
            if (hasPence) sb.Append(' ').Append(d).Append(Frac(f)).Append('d');
        }
        else
        {
            if (s > 0) sb.Append(s).Append('s');
            if (hasPence) { if (s > 0) sb.Append(' '); sb.Append(d).Append(Frac(f)).Append('d'); }
            if (s == 0 && !hasPence) sb.Append("0d");
        }
        return sb.ToString();
    }

    /// <summary>Compact HUD form, farthings dropped. 1156200 -> "£1,204 7/6"; 1155840 -> "£1,204"; 1155888 -> "£1,204 1/-"; 360 -> "7/6"; 24 -> "-/6"; 0 -> "0".</summary>
    public static string Compact(long farthings)
    {
        Split(farthings, out bool neg, out ulong p, out ulong s, out ulong d, out _);
        var sb = new StringBuilder(neg ? Minus : "");
        string sd = (s == 0 ? "-" : s.ToString()) + "/" + (d == 0 ? "-" : d.ToString());
        if (p > 0)
        {
            sb.Append('£').Append(Thousands(p));
            if (s > 0 || d > 0) sb.Append(' ').Append(sd);
        }
        else if (s > 0 || d > 0) sb.Append(sd);
        else sb.Append('0');
        return sb.ToString();
    }

    /// <summary>Map-label form: "£12.4k" from £12,400+, integer maths only (one decimal, truncated). Below £1,000 uses Compact.</summary>
    public static string MapLabel(long farthings)
    {
        Split(farthings, out bool neg, out ulong p, out _, out _, out _);
        if (p < 1000) return Compact(farthings);
        ulong tenths = p / 100; // 12,450 -> 124
        return (neg ? Minus : "") + "£" + (tenths / 10) + "." + (tenths % 10) + "k";
    }
}
