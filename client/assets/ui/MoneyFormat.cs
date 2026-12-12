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

    /// <summary>HISTORICAL DISPLAY MODE ONLY (settings: Currency = Historical, and the italic flavour line in tooltips). Full form with quarter glyphs (zero parts omitted below the leading unit).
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

    /// <summary>HISTORICAL DISPLAY MODE ONLY. Compact HUD form, farthings dropped. 1156200 -> "£1,204 7/6"; 1155840 -> "£1,204"; 1155888 -> "£1,204 1/-"; 360 -> "7/6"; 24 -> "-/6"; 0 -> "0".</summary>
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

    // ---- v2: decimal pounds (default) ----

    /// <summary>Settings toggle: Decimal (default) or Historical (pounds, shillings, pence).</summary>
    public enum CurrencyDisplay { Decimal, Historical }

    /// <summary>Single entry point for UI code; honours the player's Currency setting. Historical uses <see cref="Compact"/>.</summary>
    public static string Format(long farthings, CurrencyDisplay mode) =>
        mode == CurrencyDisplay.Historical ? Compact(farthings) : Decimal(farthings);

    /// <summary>DEFAULT display. Pounds with two decimals and thousands commas; integer maths only, rounded half-up to
    /// the hundredth of a pound (960 farthings = 100 hundredths).
    /// Negatives use U+2212 and no sign is shown when the amount rounds to zero.
    /// Examples: 1156200 -> "£1,204.38"; 960 -> "£1.00"; 0 -> "£0.00"; 5 -> "£0.01"; 4 -> "£0.00"; 9 -> "£0.01";
    /// -9408 -> "−£9.80"; 959 -> "£1.00"; 1155840 -> "£1,204.00"; 960000000 -> "£1,000,000.00".</summary>
    public static string Decimal(long farthings)
    {
        bool neg = farthings < 0;
        ulong a = neg ? (ulong)(-(farthings + 1)) + 1UL : (ulong)farthings;
        ulong pounds = a / FarthingsPerPound;
        ulong hundredths = ((a % FarthingsPerPound) * 100 + 480) / FarthingsPerPound; // 0..100, half-up
        if (hundredths == 100) { pounds++; hundredths = 0; }
        string sign = neg && (pounds > 0 || hundredths > 0) ? Minus : "";
        return sign + "£" + Thousands(pounds) + "." + (hundredths < 10 ? "0" : "") + hundredths;
    }

    /// <summary>Compact form for map labels. Whole pounds below £1,000 (half-up), then one decimal, truncated.
    /// Examples: 816000 -> "£850"; 0 -> "£0"; 11904000 -> "£12.4k"; 960000 -> "£1.0k"; 959000 -> "£999"; 1152000000 -> "£1.2m";
    /// -11904000 -> "−£12.4k".</summary>
    public static string MapLabel(long farthings)
    {
        bool neg = farthings < 0;
        ulong a = neg ? (ulong)(-(farthings + 1)) + 1UL : (ulong)farthings;
        ulong rp = a / FarthingsPerPound + ((a % FarthingsPerPound) * 2 >= FarthingsPerPound ? 1UL : 0UL); // whole pounds, half-up
        string sign = neg && rp > 0 ? Minus : "";
        if (rp < 1000) return sign + "£" + rp;
        if (rp < 1_000_000) { ulong t = rp / 100; return sign + "£" + (t / 10) + "." + (t % 10) + "k"; }
        ulong m = rp / 100_000; return sign + "£" + (m / 10) + "." + (m % 10) + "m";
    }
}
