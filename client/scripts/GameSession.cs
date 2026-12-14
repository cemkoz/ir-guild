using System;
using System.Collections.Generic;
using System.Linq;
using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Net;

namespace IRGuild.Client;

/// <summary>Owns the Simulation for one game, the latest snapshot, and client-side price history for charts.</summary>
public sealed class GameSession
{
    public const int EndYear = 1914;
    // A guest swaps in the host's replayed world when resync completes.
    private readonly Simulation? _singlePlayer;
    public Simulation Sim
    {
        get => Net?.Sim ?? _singlePlayer ?? throw new InvalidOperationException("Match not started.");
        private init => _singlePlayer = value;
    }
    public GameData Data => Sim.Data;
    public WorldSnapshot Snap { get; private set; }
    public string StartOption { get; }
    /// <summary>The single-player house's chosen surname and arms (new-game page; client-only, kept in the save). Null in multiplayer and older saves.</summary>
    public string? HouseName { get; set; }
    public CrestSpec? Crest { get; set; }
    /// <summary>Top-bar name: "House of Ashworth", else the firm's name.</summary>
    public string HouseTitle => HouseName is { Length: > 0 } h ? "House of " + h : Player.Name;
    public ulong Seed { get; }
    public event Action? Changed;

    /// <summary>Monthly price history per "city/good" (and net worth per firm id), oldest first.</summary>
    public readonly Dictionary<string, List<long>> PriceHistory = new();
    public readonly Dictionary<string, List<long>> CirculationHistory = new();
    public readonly Dictionary<string, List<long>> NetWorthHistory = new();
    /// <summary>Your house's accounts at each month start (the month just closed), oldest first: feeds the Ledger.</summary>
    public readonly List<(int Year, int Month, FirmSnapshot Accounts)> MyMonths = new();

    /// <param name="aiHouses">Rival AI houses (ADR-015); null = the scenario default.</param>
    public GameSession(string startOption, ulong seed, int? aiHouses = null, string? aiDifficulty = null)
    {
        Seed = seed;
        Sim = new Simulation(GameData.LoadEmbedded(), seed, startOption, interactiveDebates: true, aiHouses: aiHouses, aiDifficulty: aiDifficulty); // Great Debates pause the game (ADR-011)
        StartOption = Sim.StartOptionId ?? startOption;
        Me = Simulation.PlayerFirmId;
        Snap = Sim.Snapshot();
        Record();
    }

    /// <summary>A multiplayer game: the lockstep peer owns the clock (host) or follows it (guest). See ADR-009.</summary>
    public GameSession(LockstepPeer net)
    {
        Net = net;
        StartOption = net.StartOption ?? "";
        Seed = net.Seed;
        if (!net.Started) throw new InvalidOperationException("Match not started.");
        Me = net.MyFirm ?? throw new InvalidOperationException("No seat.");
        net.Stepped += () => { if (GameClock.IsMonthStart(Sim.Tick)) { Snap = Sim.Snapshot(); Record(); } };
        net.Notice += s => NetLog.Add(s);
        Snap = Sim.Snapshot();
        Record();
    }

    /// <summary>Null in single player.</summary>
    public LockstepPeer? Net { get; }
    public bool IsGuest => Net is { IsHost: false };
    public bool Resyncing => Net is LockstepGuest { Resyncing: true, Disconnected: false };
    /// <summary>Joins, leaves, chat and sync warnings, oldest first.</summary>
    public readonly List<string> NetLog = new();
    private SectorGuide? _sectors;
    internal SectorGuide Sectors => _sectors ??= new(Data);
    internal readonly HashSet<GoodsView> ExpandedGoods = new();

    /// <summary>Apply whatever the network delivered since last frame. True when the world changed.</summary>
    public bool PumpNet()
    {
        if (Net is null) return false;
        long t = Sim.Tick; int n = Sim.CommandLog.Count, logs = NetLog.Count;
        bool wasResyncing = Resyncing;
        Net.Poll();
        // A journal chunk can change the status without advancing time, even when paused.
        bool statusChanged = wasResyncing != Resyncing || logs != NetLog.Count;
        if (t == Sim.Tick && n == Sim.CommandLog.Count && !statusChanged) return false;
        Snap = Sim.Snapshot();
        NewWeek = statusChanged || Sim.Tick / GameClock.DaysPerWeek != t / GameClock.DaysPerWeek || n != Sim.CommandLog.Count || t == Sim.Tick;
        Changed?.Invoke();
        return true;
    }

    public FirmSnapshot Player => Snap.Firms.First(f => f.Id == Me);
    public bool IsMe(FirmSnapshot f) => f.Id == Me;
    public bool GameOver => (Net is null && Player.Bankrupt) || Snap.Year >= EndYear;

    /// <summary>True when the last advance crossed into a new week (panels refresh then; the top bar and map every day).</summary>
    public bool NewWeek { get; private set; } = true;

    /// <summary>Advance one day.</summary>
    public void Advance() => AdvanceDays(1);

    public void AdvanceDays(int days)
    {
        if (GameOver) return;
        if (IsGuest) return; // the host owns the clock
        for (int i = 0; i < days; i++)
        {
            if (Sim.DebateOpen) break;
            if (Net is LockstepHost host) { host.StepOnce(); continue; }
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
        if (Net != null) { Net.Submit(cmd); if (Net.IsHost) PumpNet(); return; }
        Sim.Execute(cmd);
        Snap = Sim.Snapshot();
        NewWeek = true;
        Changed?.Invoke();
    }

    /// <summary>
    /// Rebuild a saved game by replaying its command log (ADR-001: same seed, start and commands give the same
    /// state). Returns false if the replay's state hash differs from the one saved, e.g. after a rules change.
    /// </summary>
    public bool Replay(IReadOnlyList<SimCommand> commands, long tick, string hash)
    {
        int i = 0, guard = 0;
        while (true)
        {
            while (i < commands.Count && commands[i].Tick == Sim.Tick) Sim.Execute(commands[i++]);
            if (Sim.Tick >= tick && i >= commands.Count) break;
            long before = Sim.Tick;
            Sim.Step();
            if (Sim.Tick == before) { if (++guard > 64) break; } else guard = 0; // a debate waiting on a vote the log lacks
            if (GameClock.IsMonthStart(Sim.Tick)) { Snap = Sim.Snapshot(); Record(); }
        }
        Snap = Sim.Snapshot();
        NewWeek = true;
        return hash == "" || Sim.StateHash() == hash;
    }

    public long Tick => Snap.Tick;
    public string Me { get; }

    public Good Good(string id) => Data.Goods[Data.GoodIndex(id)];
    /// <summary>False for a good whose markets open later (ADR-019 fromYear): lists leave it out until then.</summary>
    public bool Known(Good gd) => gd.FromYear <= Snap.Year;

    /// <summary>Whether this house trades overseas (Cem: ports abroad stay out of the price and route screens until you
    /// engage with them): it holds an agency at some port abroad (ADR-024). Ports are still listed in Intelligence › Overseas,
    /// where agencies are opened.</summary>
    public bool OverseasOpen => Player.Agencies is { Count: > 0 };

    /// <summary>A port abroad where this house has an agency; home towns always count.</summary>
    public bool HasAgency(string city) => !City(city).Abroad || (Player.Agencies?.Contains(city) ?? false);
    public bool Known(string id) => Known(Good(id));

    /// <summary>Whether a works type can be built now (Cem: no electric power stations in 1770). With technology data: some
    /// method for it is available to players. Without: every good it makes is already known.</summary>
    public IRGuild.Sim.Dynasty.ExperienceSnapshot? Experience => Snap.Experience?.FirstOrDefault(x => x.Firm == Me);
    public IRGuild.Sim.Dynasty.BuildGateSnapshot? BuildGate(string type) =>
        Experience?.Build.FirstOrDefault(x => x.BuildingType == type);

    public bool WorksAvailable(IRGuild.Sim.Data.BuildingType bt)
    {
        var techs = (Snap.Technologies ?? Array.Empty<TechnologySnapshot>()).Where(t => t.BuildingType == bt.Id).ToList();
        if (techs.Count > 0) return techs.Any(t => t.Available && !t.BackgroundOnly && !t.Obsolete);
        return Data.Recipes[bt.Recipe].Outputs.All(o => Known(Data.Goods[o.Good]));
    }
    public City City(string id) => Data.Cities[Data.CityIndex(id)];
    public CitySnapshot CitySnap(string id) => Snap.Cities.First(c => c.Id == id);
    public MarketSnapshot Market(string city, string good) => CitySnap(city).Markets.First(m => m.Good == good);

    public long Holding(string city, string good) =>
        Player.Inventory.Where(i => i.City == city && i.Good == good).Sum(i => i.Quantity);

    // The snapshot's Produced counter is cumulative. Keep two month boundaries so
    // a new campaign or a mid-month multiplayer join never reports a partial month.
    private readonly Dictionary<(string city, string good), long> _priorProduction = new();
    private readonly Dictionary<(string city, string good), (long Town, long Own)> _output = new();
    public (long Town, long Own)? OutputLastMonth(string city, string good)
        => _output.TryGetValue((city, good), out var result) ? result : null;

    private void Record()
    {
        if (Snap.Press != null)
            foreach (var p in Snap.Press.Papers.Where(p => p.Active))
            {
                if (!CirculationHistory.TryGetValue(p.Id, out var counts)) CirculationHistory[p.Id] = counts = new();
                counts.Add(p.Circulation);
            }
        bool monthStart = GameClock.IsMonthStart(Snap.Tick);
        foreach (var c in Snap.Cities)
        {
            var flows = Routes.RoutePlan.OwnFlows(this, c.Id);
            foreach (var m in c.Markets)
            {
                var pair = (c.Id, m.Good);
                if (monthStart)
                {
                    if (_priorProduction.TryGetValue(pair, out long before))
                        _output[pair] = (m.Produced - before, flows.GetValueOrDefault(m.Good).Made);
                    _priorProduction[pair] = m.Produced;
                }
                string key = c.Id + "/" + m.Good;
                if (!PriceHistory.TryGetValue(key, out var list)) PriceHistory[key] = list = new List<long>();
                list.Add(m.PriceFarthings);
            }
        }
        foreach (var f in Snap.Firms)
        {
            if (!NetWorthHistory.TryGetValue(f.Id, out var list)) NetWorthHistory[f.Id] = list = new List<long>();
            list.Add(f.NetWorth);
        }
        if (Snap.Firms.FirstOrDefault(f => f.Id == Me) is { } me) MyMonths.Add((Snap.Year, Snap.Month, me));
    }
}
