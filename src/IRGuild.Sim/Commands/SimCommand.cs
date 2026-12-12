using System.Text.Json.Serialization;
using IRGuild.Sim.Data;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Commands;

/// <summary>
/// Every change to the world from outside the tick pipeline (player, AI, scenario script, network)
/// is a serialisable command applied at the start of its tick. Lockstep multiplayer networks
/// commands, not state; replays and saves are seed + command log. See CONTRACT.md.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(AdjustStockCommand), "adjust_stock")]
public abstract record SimCommand(long Tick)
{
    internal abstract void Apply(GameData data, WorldState state);
}

/// <summary>Debug/scenario command: add (or remove) goods from a city's market.</summary>
public sealed record AdjustStockCommand(long Tick, string City, string Good, long Delta) : SimCommand(Tick)
{
    internal override void Apply(GameData data, WorldState state)
    {
        int ix = state.Ix(data.CityIndex(City), data.GoodIndex(Good));
        long next = state.Stock[ix] + Delta;
        state.Stock[ix] = next < 0 ? 0 : next;
    }
}
