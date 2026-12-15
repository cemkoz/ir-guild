using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace IRGuild.Client;

/// <summary>
/// The soundtrack: every .ogg/.mp3/.wav under res://assets/music/ (sorted by file name), played in order or shuffled.
/// The cues are seamless loops (cue sheet): each plays its loop <see cref="Repeats"/> times, then crossfades
/// (<see cref="CrossfadeSec"/>) into the next; the first entry fades in. Two players make the crossfade.
/// Settings live in user://settings.cfg [music] (on, volume 0–1, shuffle, track).
/// </summary>
public partial class MusicPlayer : Node
{
    private const string Dir = "res://assets/music";
    private const string Cfg = "user://settings.cfg";
    private const float FadeInSec = 2f, CrossfadeSec = 2.5f;
    private const int Repeats = 2;
    private readonly AudioStreamPlayer[] _p = { new() { Bus = "Master" }, new() { Bus = "Master" } };
    private readonly float[] _fade = { 0f, 0f };
    private readonly Tween?[] _tween = new Tween?[2];
    private int _active;          // index into _p of the player now carrying the cue
    private int _year, _pending = -1;
    private double _heard, _due;  // seconds of the current cue heard, and when to move on
    private readonly Random _rng = new();
    public IReadOnlyList<string> Tracks { get; private set; } = Array.Empty<string>();
    public int Current { get; private set; } = -1;
    public bool On { get; private set; } = true;
    public bool Shuffle { get; private set; }
    public float Volume { get; private set; } = 0.6f;
    public bool Paused => _p[_active].StreamPaused;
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
        foreach (var p in _p) AddChild(p);
        Tracks = Scan();
        var cfg = new ConfigFile();
        if (cfg.Load(Cfg) == Error.Ok)
        {
            On = (bool)cfg.GetValue("music", "on", true);
            Volume = Mathf.Clamp((float)cfg.GetValue("music", "volume", 0.6f), 0f, 1f);
            Shuffle = (bool)cfg.GetValue("music", "shuffle", false);
            Current = Array.IndexOf(Tracks.ToArray(), (string)cfg.GetValue("music", "track", ""));
        }
        // The title has its own first cue, even after a campaign saved a
        // different song. Shuffle applies once that cue has finished.
        int opener = Tracks.ToList().FindIndex(path => Title(path) == Opening(0));
        if (opener >= 0) Current = opener;
        ApplyVolume();
        if (On && Tracks.Count > 0) Play(Current >= 0 ? Current : Shuffle ? _rng.Next(Tracks.Count) : 0);
    }

    public override void _Process(double delta)
    {
        var a = _p[_active];
        if (!On || !a.Playing || a.StreamPaused || _due <= 0) return;
        _heard += delta;
        if (_heard >= _due) AdvanceScore();
    }

    public override void _ExitTree()
    {
        foreach (var tween in _tween) tween?.Kill();
        foreach (var player in _p) { player.Stop(); player.Stream = null; }
    }

    // The calendar is local presentation only. The three visual era changes are
    // 1815, 1848 and 1880. Between them we also mark historical turning points.
    // Compare periods instead of testing exact dates so loading a save works.
    private static string Opening(int year) => year switch
    {
        0 => "Forty Yards of Cloth (Night Shift)",
        < 1789 => "The Drapers Garden",
        < 1815 => "The Tricolour Post",
        < 1829 => "Barges on the Irwell",
        < 1838 => "Rainhill in Steam",
        < 1848 => "Six Points at Dawn",
        < 1870 => "Forty Yards of Cloth",
        < 1880 => "A Thousand Dynamos",
        _ => "Forty Yards of Cloth (Night Shift)"
    };

    public void SetYear(int year)
    {
        if (year == _year) return;
        var before = Opening(_year);
        _year = year;
        var cue = Opening(year);
        if (before == cue) return;
        _pending = -1;
        for (int i = 0; i < Tracks.Count; i++)
        {
            if (Title(Tracks[i]) != cue || i == Current) continue;
            if (On && !Paused) Play(i);
            else _pending = i;
            break;
        }
    }

    // Manual previous, next and direct selection always expose the whole album.
    private bool InPeriod(string path) => _year == 0 || Title(path) switch
    {
        "The Drapers Garden" => _year < 1815,
        "The Tricolour Post" => _year is >= 1789 and < 1815,
        "Rainhill in Steam" => _year >= 1829,
        "Six Points at Dawn" => _year is >= 1838 and < 1848,
        "A Thousand Dynamos" => _year >= 1870,
        _ => true
    };

    private void AdvanceScore()
    {
        var choices = Enumerable.Range(1, Tracks.Count).Select(n => (Current + n) % Tracks.Count)
            .Where(i => i != Current && InPeriod(Tracks[i])).ToArray();
        if (choices.Length == 0) { _heard = 0; return; }
        Play(choices[Shuffle ? _rng.Next(choices.Length) : 0]);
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
        _pending = -1;
        Current = ((i % Tracks.Count) + Tracks.Count) % Tracks.Count;
        if (GD.Load<AudioStream>(Tracks[Current]) is not { } s) return;
        if (s is AudioStreamOggVorbis ogg) ogg.Loop = true;
        else if (s is AudioStreamMP3 mp3) mp3.Loop = true;
        else if (s is AudioStreamWav wav) wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        double len = s.GetLength();
        _heard = 0;
        _due = len > CrossfadeSec * 2 ? len * Repeats - CrossfadeSec : 0;
        if (On)
        {
            var old = _p[_active];
            bool crossfade = old.Playing && !old.StreamPaused;
            if (crossfade) { FadeTo(_active, 0f, CrossfadeSec, stop: true); _active = 1 - _active; }
            else old.Stop();
            var p = _p[_active];
            p.Stream = s;
            p.StreamPaused = false;
            _fade[_active] = 0f;
            ApplyVolume();
            p.Play();
            FadeTo(_active, 1f, crossfade ? CrossfadeSec : FadeInSec, stop: false);
        }
        else _p[_active].Stream = s;
        Save();
        Changed?.Invoke();
    }

    private void FadeTo(int ix, float to, float sec, bool stop)
    {
        _tween[ix]?.Kill();
        var t = CreateTween();
        t.TweenMethod(Callable.From<float>(v => { _fade[ix] = v; ApplyVolume(); }), _fade[ix], to, sec);
        if (stop) t.TweenCallback(Callable.From(() => _p[ix].Stop()));
        _tween[ix] = t;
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
        if (_pending >= 0)
        {
            foreach (var p in _p) p.Stop();
            Play(_pending);
            return;
        }
        var a = _p[_active];
        if (!a.Playing && !a.StreamPaused) { Play(Math.Max(0, Current)); return; }
        bool pause = !a.StreamPaused;
        foreach (var p in _p) if (p.Playing || p.StreamPaused) p.StreamPaused = pause;
        Changed?.Invoke();
    }

    public void SetOn(bool on)
    {
        On = on;
        if (!on) foreach (var p in _p) p.Stop();
        else if (Tracks.Count > 0) Play(_pending >= 0 ? _pending : Math.Max(0, Current));
        Save();
        Changed?.Invoke();
    }

    public void SetVolume(float v) { Volume = Mathf.Clamp(v, 0f, 1f); ApplyVolume(); Save(); }
    public void SetShuffle(bool on) { Shuffle = on; Save(); Changed?.Invoke(); }

    // Perceptual curve: linear slider → dB, times each player's fade; 0 = silent.
    private void ApplyVolume()
    {
        for (int i = 0; i < 2; i++)
        {
            float g = Volume * Volume * _fade[i];
            _p[i].VolumeDb = g <= 0.00001f ? -80f : Mathf.LinearToDb(g);
        }
    }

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
