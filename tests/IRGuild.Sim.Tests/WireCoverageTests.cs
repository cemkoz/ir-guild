using System.Text.Json;
using IRGuild.Net;
using IRGuild.Sim.Commands;

namespace IRGuild.Sim.Tests;

/// <summary>Every command can cross the wire and still do exactly the same thing on the other side.</summary>
public class WireCoverageTests
{
    private static readonly JsonSerializerOptions Full = new() { WriteIndented = false };

    [Fact]
    public void Every_concrete_command_is_registered_for_the_wire()
    {
        var missing = CommandFuzzer.Concrete.Except(CommandFuzzer.Registered).Select(t => t.Name).ToList();
        Assert.True(missing.Count == 0, "Not network-serialisable (add a JsonDerivedType on SimCommand): " + string.Join(", ", missing));
    }

    /// <summary>Encode with the wire options (defaults omitted), decode, and compare every property: catches lost fields and
    /// constructor defaults that differ from the type default (a false/0 that is dropped and comes back as true/1).</summary>
    [Fact]
    public void Every_command_round_trips_with_random_and_default_values()
    {
        var data = TestData.Load();
        var sim = new Simulation(data, 3, data.Scenario.StartOptions[0].Id, withPlayer: false, externalFirms: new List<string> { "Cem", "Ada" });
        var fz = new CommandFuzzer(1);
        fz.Observe(sim);
        var bad = new List<string>();
        foreach (var t in CommandFuzzer.Registered)
        {
            var ctor = t.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
            var defaults = (SimCommand)ctor.Invoke(ctor.GetParameters().Select(p => p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null).ToArray());
            foreach (var cmd in Enumerable.Range(0, 20).Select(_ => fz.Make(t, "Cem", new[] { "Cem", "Ada" })).Append(defaults))
            {
                var back = Wire.Decode(Wire.Encode(new NetMessage { T = "exec", Cmd = cmd }))?.Cmd;
                string a = JsonSerializer.Serialize<SimCommand>(cmd, Full), b = back is null ? "null" : JsonSerializer.Serialize<SimCommand>(back, Full);
                if (a != b) { bad.Add($"{t.Name}: {a} → {b}"); break; }
            }
        }
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }
}
