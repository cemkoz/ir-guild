namespace IRGuild.Sim;

/// <summary>
/// Money is stored as pre-decimal farthings (1 farthing = ¼d; 12d = 1s; 20s = £1 = 960 farthings),
/// but shown to players in decimal pounds. <see cref="FormatLsd"/> keeps the period style for flavour text.
/// </summary>
public static class Money
{
    public const long FarthingsPerPenny = 4;
    public const long FarthingsPerShilling = 48;
    public const long FarthingsPerPound = 960;

    /// <summary>
    /// Decimal pounds, rounded half away from zero: £12,345 (≥ £1,000), £12.34 or £700 (≥ £1), £0.075 (below £1, so cheap
    /// unit prices stay readable).
    /// </summary>
    public static string Format(long farthings)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        string sign = farthings < 0 ? "-" : "";
        long f = farthings < 0 ? -farthings : farthings;
        if (f == 0) return "£0";
        if (f >= 1000 * FarthingsPerPound)
            return sign + "£" + ((f + FarthingsPerPound / 2) / FarthingsPerPound).ToString("N0", inv);
        if (f >= FarthingsPerPound)
        {
            long hundredths = (f * 100 + FarthingsPerPound / 2) / FarthingsPerPound;
            if (hundredths >= 100_000) return sign + "£" + (hundredths / 100).ToString("N0", inv);
            if (hundredths % 100 == 0) return sign + "£" + (hundredths / 100).ToString(inv);
            return $"{sign}£{hundredths / 100}.{hundredths % 100:D2}";
        }
        long thousandths = (f * 1000 + FarthingsPerPound / 2) / FarthingsPerPound;
        if (thousandths >= 1000) return $"{sign}£1";
        return $"{sign}£0.{thousandths:D3}";
    }

    /// <summary>£1,234 5s 6d style. Pence are rounded down; farthings are dropped.</summary>
    public static string FormatLsd(long farthings)
    {
        string sign = farthings < 0 ? "-" : "";
        long f = farthings < 0 ? -farthings : farthings;
        long pounds = f / FarthingsPerPound;
        long shillings = f % FarthingsPerPound / FarthingsPerShilling;
        long pence = f % FarthingsPerShilling / FarthingsPerPenny;
        if (pounds > 0 && shillings == 0 && pence == 0) return sign + "£" + pounds.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        if (pounds >= 1000) return sign + "£" + pounds.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        if (pounds > 0) return $"{sign}£{pounds} {shillings}s {pence}d";
        if (shillings > 0) return $"{sign}{shillings}s {pence}d";
        long rem = f % FarthingsPerPenny;
        return rem == 0 || pence > 0 ? $"{sign}{pence}d" : $"{sign}{pence}{(rem == 2 ? "½" : rem == 1 ? "¼" : "¾")}d";
    }
}
