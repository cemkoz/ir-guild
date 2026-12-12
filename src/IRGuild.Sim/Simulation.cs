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

    private readonly List<(long seq, SimCommand cmd)> _pending = new();
    private long _seq;

    public GameData Data { get; }
    internal WorldState State { get; }

    public Simulation(GameData data, ulong seed)
    {
        Data = data;
        State = new WorldState(data, seed);
        EconomySystems.Prices(data, State); // initial prices from initial stocks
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
        ApplyDueCommands();
        if (State.Month == 0) EconomySystems.Annual(Data, State);
        EconomySystems.Arrivals(State);
        EconomySystems.Endowments(Data, State);
        EconomySystems.Industries(Data, State);
        EconomySystems.Households(Data, State);
        EconomySystems.Trade(Data, State);
        EconomySystems.Prices(Data, State);
        State.Tick++;
    }

    public void RunTicks(long ticks)
    {
        for (long i = 0; i < ticks; i++) Step();
    }

    public string StateHash() => StateHasher.Hash(State);

    public WorldSnapshot Snapshot() => WorldSnapshot.From(Data, State);

    private void ApplyDueCommands()
    {
        if (_pending.Count == 0) return;
        var due = _pending.Where(p => p.cmd.Tick == State.Tick).OrderBy(p => p.seq).ToList();
        foreach (var (_, cmd) in due) cmd.Apply(Data, State);
        _pending.RemoveAll(p => p.cmd.Tick == State.Tick);
    }
}
