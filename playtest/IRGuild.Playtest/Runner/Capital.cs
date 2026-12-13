using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Playtest.Runner;

/// <summary>A works' capital per level: its method's build cost (ADR-012: type base x capitalPerOutput x scale), not the type's base.</summary>
public static class Capital
{
    public static double PerLevel(GameData data, BuildingSnapshot b)
    {
        int t = data.BuildingTypeIndex(b.Type);
        if (string.IsNullOrEmpty(b.Method)) return data.BuildingTypes[t].BuildCostFarthings;
        return data.Technology.Methods[data.Technology.MethodIndex(b.Method)].BuildCostPerLevel;
    }
}
