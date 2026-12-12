namespace IRGuild.Sim;

/// <summary>Pre-decimal British money. 1 farthing = ¼d; 12d = 1s; 20s = £1 (960 farthings).</summary>
public static class Money
{
    public const long FarthingsPerPenny = 4;
    public const long FarthingsPerShilling = 48;
    public const long FarthingsPerPound = 960;

    /// <summary>£1,234 5s 6d style. Pence are rounded down; farthings are dropped.</summary>
    public static string Format(long farthings)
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
