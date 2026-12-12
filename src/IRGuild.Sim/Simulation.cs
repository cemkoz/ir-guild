using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Hashing;
using IRGuild.Sim.Systems;
using IRGuild.Sim.World;

namespace IRGuild.Sim;

/// <summary>
/// Entry point for clients (Godot, CLI, tests, bots). Clients only (a) enqueue commands and
/// (b) read snapshots. They never mutate WorldState directly. 1 tick = 1 month.
/// </summary>
public sealed class Simulation
{
    public const int TicksPerYear = 12;
    public const string PlayerFirmId = Scenario.PlayerFirmId;

    private readonly List<(long seq, SimCommand cmd)> _pending = new();
    private long _seq;

    public GameData Data { get; }
    internal WorldState State { get; }
    public string? StartOptionId { get; }

    /// <param name="startOption">Player start (e.g. "merchant", "gentry"). Null = the scenario's first option.
    /// Ignored when the data has no scenario (no firms at all).</param>
    /// <param name="withPlayer">False runs only AI firms (for headless balance runs).</param>
    public Simulation(GameData data, ulong seed, string? startOption = null, bool withPlayer = true)
    {
        Data = data;
        State = new WorldState(data, seed);
        var scen = data.Scenario;
        if (withPlayer && scen.StartOptions.Length > 0)
        {
            var opt = startOption is null ? scen.StartOptions[0]
                : scen.StartOptions.FirstOrDefault(o => o.Id == startOption)
                  ?? throw new ArgumentException($"Unknown start option '{startOption}'.", nameof(startOption));
            StartOptionId = opt.Id;
            var player = AddFirm(PlayerFirmId, "Your family firm", true, opt.HomeCity, opt.Cash);
            foreach (var (city, type) in opt.Buildings) FirmActions.Build(data, State, player, city, type, out _, free: true);
        }
        foreach (var ai in scen.AiFirms.OrderBy(a => a.Id, StringComparer.Ordinal))
            AddFirm(ai.Id, ai.Name, false, ai.HomeCity, ai.Cash);
        EconomySystems.Prices(data, State); // initial prices from initial stocks
    }

    private Simulation(Simulation o)
    {
        Data = o.Data;
        State = o.State.Clone();
        StartOptionId = o.StartOptionId;
        _pending.AddRange(o._pending);
        _seq = o._seq;
    }

    /// <summary>
    /// Deterministic fork: an independent simulation whose future, given the same commands, is identical
    /// to this one's (same hash at every tick). Pending commands are copied. Cost is O(state), no replay.
    /// For rollout/MCTS planners and "what-if" previews.
    /// </summary>
    public Simulation Clone() => new(this);

    private Firm AddFirm(string id, string name, bool isPlayer, int home, long cash)
    {
        var f = new Firm
        {
            Index = State.Firms.Count, Id = id, Name = name, IsPlayer = isPlayer, HomeCity = home,
            Inventory = new long[State.CityCount * State.GoodCount],
        };
        f.Cash = cash;
        State.Firms.Add(f);
        return f;
    }

    public long Tick => State.Tick;

    /// <summary>Queue a command. Commands for past ticks are rejected; same-tick order is enqueue order.</summary>
    public void Enqueue(SimCommand cmd)
    {
        if (cmd.Tick < State.Tick)
            throw new InvalidOperationException($"Command for tick {cmd.Tick} arrived at tick {State.Tick}.");
        _pending.Add((_seq++, cmd));
    }

    public void Step()
    {
        FirmSystems.ResetMonth(State);
        ApplyDueCommands();
        if (State.Month == 0) EconomySystems.Annual(Data, State);
        EconomySystems.Arrivals(Data, State);
        EconomySystems.Endowments(Data, State);
        EconomySystems.Industries(Data, State);
        FirmSystems.Buildings(Data, State);
        FirmSystems.Routes(Data, State);
        EconomySystems.Households(Data, State);
        EconomySystems.Trade(Data, State);
        AiSystem.Run(Data, State);
        EconomySystems.Prices(Data, State);
        FirmSystems.Accounts(Data, State);
        State.Tick++;
    }

    public void RunTicks(long ticks)
    {
        for (long i = 0; i < ticks; i++) Step();
    }

    public string StateHash() => StateHasher.Hash(State);

    public WorldSnapshot Snapshot() => WorldSnapshot.From(Data, State);

    /// <summary>Planning helper for clients: what buying qty now would cost (no state change).</summary>
    public long QuoteBuy(string city, string good, long qty)
    {
        int c = Data.CityIndex(city), g = Data.GoodIndex(good);
        qty = Math2.MinLong(Math2.MaxLong(qty, 0), State.Stock[State.Ix(c, g)]);
        return Data.Cities[c].HasMarket[g] ? Markets.BuyCost(Data, State, c, g, qty) : 0;
    }

    /// <summary>Planning helper for clients: what selling qty now would raise (no state change).</summary>
    public long QuoteSell(string city, string good, long qty)
    {
        int c = Data.CityIndex(city), g = Data.GoodIndex(good);
        return Data.Cities[c].HasMarket[g] ? Markets.SaleRevenue(Data, State, c, g, qty) : 0;
    }

    private void ApplyDueCommands()
    {
        if (_pending.Count == 0) return;
        var due = _pending.Where(p => p.cmd.Tick == State.Tick).OrderBy(p => p.seq).ToList();
        foreach (var (_, cmd) in due) cmd.Apply(Data, State);
        _pending.RemoveAll(p => p.cmd.Tick == State.Tick);
    }
}
