using System;
using System.Collections.Generic;
using System.Linq;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;

namespace IRGuild.Client;

/// <summary>Owns the Simulation for one game, the latest snapshot, and client-side price history for charts.</summary>
public sealed class GameSession
{
    public const int EndYear = 1914;
    public Simulation Sim { get; }
    public GameData Data => Sim.Data;
    public WorldSnapshot Snap { get; private set; }
    public string StartOption { get; }
    public ulong Seed { get; }
    public event Action? Changed;

    /// <summary>Monthly price history per "city/good" (and net worth per firm id), oldest first.</summary>
    public readonly Dictionary<string, List<long>> PriceHistory = new();
    public readonly Dictionary<string, List<long>> NetWorthHistory = new();

    public GameSession(string startOption, ulong seed)
    {
        StartOption = startOption;
        Seed = seed;
        Sim = new Simulation(GameData.LoadEmbedded(), seed, startOption);
        Snap = Sim.Snapshot();
        Record();
    }

    public FirmSnapshot Player => Snap.Player!;
    public bool GameOver => Player.Bankrupt || Snap.Year >= EndYear;

    /// <summary>True when the last advance crossed into a new week (panels refresh then; the top bar and map every day).</summary>
    public bool NewWeek { get; private set; } = true;

    /// <summary>Advance one day.</summary>
    public void Advance() => AdvanceDays(1);

    public void AdvanceDays(int days)
    {
        if (GameOver) return;
        for (int i = 0; i < days; i++)
        {
            Sim.Step();
            if (GameClock.IsMonthStart(Sim.Tick)) { Snap = Sim.Snapshot(); Record(); }
        }
        Snap = Sim.Snapshot();
        NewWeek = days >= GameClock.DaysPerWeek || GameClock.IsWeekStart(Sim.Tick);
        Changed?.Invoke();
    }

    public void AdvanceMonth()
    {
        if (GameOver) return;
        AdvanceDays((int)(GameClock.NextMonthStart(Sim.Tick + 1) - Sim.Tick));
    }

    /// <summary>Apply the player's order immediately (between months).</summary>
    public void Do(SimCommand cmd)
    {
        Sim.Execute(cmd);
        Snap = Sim.Snapshot();
        NewWeek = true;
        Changed?.Invoke();
    }

    public long Tick => Snap.Tick;
    public string Me => Simulation.PlayerFirmId;

    public Good Good(string id) => Data.Goods[Data.GoodIndex(id)];
    public City City(string id) => Data.Cities[Data.CityIndex(id)];
    public CitySnapshot CitySnap(string id) => Snap.Cities.First(c => c.Id == id);
    public MarketSnapshot Market(string city, string good) => CitySnap(city).Markets.First(m => m.Good == good);

    public long Holding(string city, string good) =>
        Player.Inventory.Where(i => i.City == city && i.Good == good).Sum(i => i.Quantity);

    private void Record()
    {
        foreach (var c in Snap.Cities)
            foreach (var m in c.Markets)
            {
                string key = c.Id + "/" + m.Good;
                if (!PriceHistory.TryGetValue(key, out var list)) PriceHistory[key] = list = new List<long>();
                list.Add(m.PriceFarthings);
            }
        foreach (var f in Snap.Firms)
        {
            if (!NetWorthHistory.TryGetValue(f.Id, out var list)) NetWorthHistory[f.Id] = list = new List<long>();
            list.Add(f.NetWorth);
        }
    }
}
