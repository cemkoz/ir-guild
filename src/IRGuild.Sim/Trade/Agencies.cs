using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Trade;

/// <summary>
/// Overseas agencies (ADR-024). A firm buys, sells and runs routes at a port abroad only through its own agent there: a
/// one-off fee to open, a monthly upkeep while it stands. Background carriers are unaffected. Home towns need none.
/// </summary>
public static class Agencies
{
    /// <summary>Whether the firm may trade at this city: always at home towns; abroad only with an agency.</summary>
    public static bool MayTrade(GameData data, Firm f, int city) => !data.Cities[city].Abroad || f.Agencies[city];

    /// <summary>
    /// The agent's commission on a purchase or sale of this value at this city (zero at home), charged in cash and booked
    /// with carriage as trade overhead. Returns the commission.
    /// </summary>
    public static long Commission(GameData data, Firm f, int city, long value)
    {
        Fixed rate = data.Cities[city].AgencyCommission;
        if (value <= 0 || rate <= Fixed.Zero) return 0;
        long c = rate.MulRound(value);
        f.Cash -= c;
        f.CarriageThisMonth += c;
        return c;
    }

    internal static void Open(GameData data, WorldState s, Firm f, int city)
    {
        f.Agencies[city] = true;
        f.Cash -= data.Economy.AgencyFeeFarthings;
        f.InvestmentThisMonth += data.Economy.AgencyFeeFarthings;
        s.Log(f.Index, $"{f.Name} opens an agency at {data.Cities[city].Name}.");
    }

    internal static void Close(GameData data, WorldState s, Firm f, int city)
    {
        f.Agencies[city] = false;
        s.Routes.RemoveAll(r => r.Firm == f.Index && (r.From == city || r.To == city));
        s.Log(f.Index, $"{f.Name} closes its agency at {data.Cities[city].Name}; its routes there end.");
    }

    /// <summary>Month end, in each firm's accounts: every standing agency costs its upkeep (booked with carriage: trade overhead).</summary>
    internal static void Upkeep(GameData data, Firm f)
    {
        long upkeep = data.Economy.AgencyUpkeepPerMonthFarthings;
        if (upkeep <= 0) return;
        int n = 0;
        foreach (var a in f.Agencies) if (a) n++;
        f.Cash -= n * upkeep;
        f.CarriageThisMonth += n * upkeep;
    }
}

/// <summary>Engage an agent at a port abroad: pay the fee; from then on the firm may buy, sell and run routes there.</summary>
public sealed record OpenAgencyCommand(long Tick, string Firm, string Port) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null || f.Bankrupt || !TryIndex(() => data.CityIndex(Port), out int c)) { Reject(s, f, "unknown firm or port."); return; }
        if (!data.Cities[c].Abroad) { Reject(s, f, $"{data.Cities[c].Name} is at home: no agency is needed."); return; }
        if (f.Agencies[c]) { Reject(s, f, $"you already have an agency at {data.Cities[c].Name}."); return; }
        if (f.Spendable < data.Economy.AgencyFeeFarthings) { Reject(s, f, "not enough cash or credit to engage an agent."); return; }
        Agencies.Open(data, s, f, c);
    }
}

/// <summary>Close an agency: the upkeep stops and the firm's routes to or from that port end. Goods in its warehouse there stay.</summary>
public sealed record CloseAgencyCommand(long Tick, string Firm, string Port) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState s)
    {
        var f = FindFirm(s, Firm);
        if (f is null || !TryIndex(() => data.CityIndex(Port), out int c) || !f.Agencies[c]) { Reject(s, f, "no such agency."); return; }
        Agencies.Close(data, s, f, c);
    }
}
