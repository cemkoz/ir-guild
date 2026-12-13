using System.Collections.Generic;
using Godot;

namespace IRGuild.Client;

/// <summary>Headless screenshot harness for the Compendium (graphics review only; not part of the game flow).
/// godot --path client res://scripts/Compendium/CompendiumPreview.tscn -- --start merchant --demo --advance 3
///   --compendium arts:spinning --shot /tmp/c.png [--year-months N]</summary>
public partial class CompendiumPreview : Node
{
    private readonly Dictionary<string, string> _args = new();
    private Main _main = null!;
    private int _frames;

    public override void _Ready()
    {
        var a = OS.GetCmdlineUserArgs();
        for (int i = 0; i < a.Length; i++)
            if (a[i].StartsWith("--")) _args[a[i][2..]] = i + 1 < a.Length && !a[i + 1].StartsWith("--") ? a[++i] : "true";
        _main = GD.Load<PackedScene>("res://Main.tscn").Instantiate<Main>();
        AddChild(_main);
    }

    public override void _Process(double delta)
    {
        _frames++;
        if (_frames == 3)
        {
            if (_args.TryGetValue("months", out var m) && _main.Session is { } g)
                for (int i = 0; i < int.Parse(m); i++) g.AdvanceMonth();
            Compendium.Open(_main, _args.GetValueOrDefault("compendium", "arts"));
        }
        if (_frames == 10 && _args.TryGetValue("shot", out var path))
        {
            GetViewport().GetTexture().GetImage().SavePng(path);
            GetTree().Quit();
        }
    }
}
