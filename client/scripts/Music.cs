using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace IRGuild.Client;

/// <summary>
/// The soundtrack: every .ogg/.mp3/.wav under res://assets/music/ (sorted by file name), played in order or shuffled,
/// one after another. Settings live in user://settings.cfg [music] (on, volume 0–1, shuffle, track).
/// </summary>
public partial class MusicPlayer : Node
{
    private const string Dir = "res://assets/music";
    private const string Cfg = "user://settings.cfg";
    private readonly AudioStreamPlayer _player = new() { Bus = "Master" };
    private readonly Random _rng = new();
    public IReadOnlyList<string> Tracks { get; private set; } = Array.Empty<string>();
    public int Current { get; private set; } = -1;
    public bool On { get; private set; } = true;
    public bool Shuffle { get; private set; }
    public float Volume { get; private set; } = 0.6f;
    public bool Paused => _player.StreamPaused;
    public event Action? Changed;

    /// <summary>"03 - The Mill at Dawn.ogg" → "The Mill at Dawn".</summary>
    public static string Title(string path)
    {
        string name = path.GetFile().GetBaseName();
        int i = 0;
        while (i < name.Length && (char.IsDigit(name[i]) || name[i] is ' ' or '-' or '_' or '.')) i++;
        name = (i < name.Length ? name[i..] : name).Replace('_', ' ').Trim();
        return name.Length == 0 ? path.GetFile().GetBaseName() : char.ToUpperInvariant(name[0]) + name[1..];
    }

    public override void _Ready()
    {
        AddChild(_player);
        _player.Finished += Next;
        Tracks = Scan();
        var cfg = new ConfigFile();
        if (cfg.Load(Cfg) == Error.Ok)
        {
            On = (bool)cfg.GetValue("music", "on", true);
            Volume = Mathf.Clamp((float)cfg.GetValue("music", "volume", 0.6f), 0f, 1f);
            Shuffle = (bool)cfg.GetValue("music", "shuffle", false);
            Current = Array.IndexOf(Tracks.ToArray(), (string)cfg.GetValue("music", "track", ""));
        }
        ApplyVolume();
        if (On && Tracks.Count > 0) Play(Current >= 0 ? Current : Shuffle ? _rng.Next(Tracks.Count) : 0);
    }

    private static List<string> Scan()
    {
        var list = new List<string>();
        using var d = DirAccess.Open(Dir);
        if (d is null) return list;
        foreach (var f in d.GetFiles())
        {
            // In an exported game the audio sits behind "<name>.import" remaps; load by the original name.
            string n = f.EndsWith(".import", StringComparison.Ordinal) ? f[..^7] : f;
            string ext = n.GetExtension().ToLowerInvariant();
            if (ext is "ogg" or "mp3" or "wav" && !list.Contains($"{Dir}/{n}")) list.Add($"{Dir}/{n}");
        }
        list.Sort(StringComparer.OrdinalIgnoreCase);
        return list;
    }

    public void Play(int i)
    {
        if (Tracks.Count == 0) return;
        Current = ((i % Tracks.Count) + Tracks.Count) % Tracks.Count;
        if (GD.Load<AudioStream>(Tracks[Current]) is not { } s) return;
        if (s is AudioStreamOggVorbis ogg) ogg.Loop = false;
        else if (s is AudioStreamMP3 mp3) mp3.Loop = false;
        _player.Stream = s;
        _player.StreamPaused = false;
        if (On) _player.Play();
        Save();
        Changed?.Invoke();
    }

    public void Next()
    {
        if (Tracks.Count == 0) return;
        if (Shuffle && Tracks.Count > 1)
        {
            int n;
            do n = _rng.Next(Tracks.Count); while (n == Current);
            Play(n);
        }
        else Play(Current + 1);
    }

    public void Previous() => Play(Current - 1);

    public void TogglePause()
    {
        if (!On) { SetOn(true); return; }
        if (!_player.Playing && !_player.StreamPaused) { Play(Math.Max(0, Current)); return; }
        _player.StreamPaused = !_player.StreamPaused;
        Changed?.Invoke();
    }

    public void SetOn(bool on)
    {
        On = on;
        if (!on) _player.Stop();
        else if (Tracks.Count > 0) Play(Math.Max(0, Current));
        Save();
        Changed?.Invoke();
    }

    public void SetVolume(float v) { Volume = Mathf.Clamp(v, 0f, 1f); ApplyVolume(); Save(); }
    public void SetShuffle(bool on) { Shuffle = on; Save(); Changed?.Invoke(); }

    // Perceptual curve: linear slider → dB; 0 = silent.
    private void ApplyVolume() => _player.VolumeDb = Volume <= 0.001f ? -80f : Mathf.LinearToDb(Volume * Volume);

    private void Save()
    {
        var cfg = new ConfigFile();
        cfg.Load(Cfg);
        cfg.SetValue("music", "on", On);
        cfg.SetValue("music", "volume", Volume);
        cfg.SetValue("music", "shuffle", Shuffle);
        cfg.SetValue("music", "track", Current >= 0 && Current < Tracks.Count ? Tracks[Current] : "");
        cfg.Save(Cfg);
    }
}

/// <summary>Music controls: the ♪ button on the top bar opens a small panel; Settings shows the same controls.</summary>
public partial class Main
{
    private MusicPlayer _music = null!;
    private PanelContainer? _musicPanel;

    private void StartMusic()
    {
        _music = new MusicPlayer { Name = "Music" };
        AddChild(_music);
    }

    /// <summary>Now playing, play/pause, previous/next, track list, volume, shuffle, on/off.</summary>
    private Control MusicControls()
    {
        var m = _music;
        var col = Ui.Column(8);
        if (m.Tracks.Count == 0)
        {
            col.AddChild(Ui.Label("No music installed.", 14, UiTheme.InkSoft, true));
            return col;
        }
        var now = Ui.Label("", 16, UiTheme.Ink, true);
        var tracks = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var t in m.Tracks) tracks.AddItem(MusicPlayer.Title(t));
        tracks.ItemSelected += i => m.Play((int)i);
        var play = Ui.Button("", m.TogglePause, "Play / pause");
        var on = new CheckBox { Text = "Music on", ButtonPressed = m.On };
        on.Toggled += m.SetOn;
        var shuffle = new CheckBox { Text = "Shuffle", ButtonPressed = m.Shuffle };
        shuffle.Toggled += m.SetShuffle;
        var vol = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.01, Value = m.Volume, CustomMinimumSize = new Vector2(220, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        vol.ValueChanged += v => m.SetVolume((float)v);

        void Sync()
        {
            if (!GodotObject.IsInstanceValid(now)) { m.Changed -= Sync; return; }
            now.Text = m.On && m.Current >= 0 ? (m.Paused ? "Paused: " : "Now playing: ") + MusicPlayer.Title(m.Tracks[m.Current]) : "Music off";
            if (m.Current >= 0) tracks.Select(m.Current);
            play.Text = m.On && !m.Paused ? "❚❚" : "▶";
            on.SetPressedNoSignal(m.On);
            shuffle.SetPressedNoSignal(m.Shuffle);
        }
        m.Changed += Sync;
        Sync();

        col.AddChild(now);
        col.AddChild(Ui.Row(Ui.Button("⏮", m.Previous, "Previous track"), play, Ui.Button("⏭", m.Next, "Next track"), tracks));
        col.AddChild(Ui.Row(Ui.Label("Volume", 14), vol));
        col.AddChild(Ui.Row(on, shuffle));
        return col;
    }

    private void ToggleMusicPanel()
    {
        if (_musicPanel != null && IsInstanceValid(_musicPanel)) { _musicPanel.QueueFree(); _musicPanel = null; return; }
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 2, 14, 12));
        p.SetAnchorsPreset(LayoutPreset.TopRight);
        p.OffsetTop = TopBarHeight + 6;
        p.OffsetRight = -12;
        p.OffsetLeft = -12 - 480;
        p.GrowHorizontal = GrowDirection.Begin;
        var col = Ui.Column(8);
        var head = Ui.Row(Ui.Label("Music", 20), new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }, Ui.Button("✕", ToggleMusicPanel, "Close"));
        col.AddChild(head);
        col.AddChild(MusicControls());
        p.AddChild(col);
        AddChild(p);
        _musicPanel = p;
    }
}
