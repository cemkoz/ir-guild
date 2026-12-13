namespace IRGuild.Client;

// Graphics thread: read-only access the Compendium needs. Keeps Main.cs untouched.
public partial class Main
{
    /// <summary>The running game, or null on the main menu.</summary>
    public GameSession? Session => _game;
}
