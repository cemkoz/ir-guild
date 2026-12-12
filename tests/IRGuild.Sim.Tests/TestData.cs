using IRGuild.Sim.Data;

namespace IRGuild.Sim.Tests;

internal static class TestData
{
    public static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "IRGuild.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repo root (IRGuild.sln) not found.");
    }

    public static string GameDataDir => Path.Combine(RepoRoot(), "data", "game");

    private static readonly Lazy<GameData> Cached = new(() => GameData.LoadFromDirectory(GameDataDir));
    public static GameData Load() => Cached.Value;
}
