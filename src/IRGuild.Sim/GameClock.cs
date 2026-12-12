namespace IRGuild.Sim;

/// <summary>
/// The game clock (ADR-004). One tick is one day. A month is exactly four weeks (28 days), so production
/// (weekly) and prices and accounts (monthly) line up; a year is 12 such months (336 days).
/// </summary>
public static class GameClock
{
    public const int DaysPerWeek = 7;
    public const int WeeksPerMonth = 4;
    public const int DaysPerMonth = DaysPerWeek * WeeksPerMonth;
    public const int MonthsPerYear = 12;
    public const int DaysPerYear = DaysPerMonth * MonthsPerYear;

    public static long MonthIndex(long tick) => tick / DaysPerMonth;
    public static int MonthOfYear(long tick) => (int)(tick / DaysPerMonth % MonthsPerYear);
    public static int DayOfMonth(long tick) => (int)(tick % DaysPerMonth);
    public static int DayOfWeek(long tick) => (int)(tick % DaysPerWeek);
    public static int WeekOfMonth(long tick) => DayOfMonth(tick) / DaysPerWeek;
    public static bool IsWeekStart(long tick) => tick % DaysPerWeek == 0;
    public static bool IsMonthStart(long tick) => tick % DaysPerMonth == 0;
    public static bool IsMonthEnd(long tick) => tick % DaysPerMonth == DaysPerMonth - 1;
    /// <summary>First tick of the next month (tick itself if it already starts one).</summary>
    public static long NextMonthStart(long tick) => (tick + DaysPerMonth - 1) / DaysPerMonth * DaysPerMonth;

    /// <summary>
    /// Part <paramref name="part"/> (0-based) of <paramref name="parts"/> equal slices of a whole-number amount.
    /// The slices always sum exactly to the total: total·(part+1)/parts − total·part/parts.
    /// </summary>
    public static long Slice(long total, int part, int parts) => total * (part + 1) / parts - total * part / parts;
}
