using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Net;

namespace IRGuild.Client;

public partial class Main
{
    private const string TourDir = "res://assets/menu/tour/";
    private bool _menuMotion = true;
    private float _cityVolume = 0.6f;

    // The film contains only the city and its synchronised street sounds. The score
    // stays with MusicPlayer, so it can continue into the game without restarting.
    private void ShowStartScreen()
    {
        GetWindow().Title = GameTitle;
        CloseOverlay();
        _music.SetYear(0);
        _inMenu = true;
        var root = new Control { Name = "CityTour", MouseFilter = MouseFilterEnum.Stop };
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        root.AddChild(new ColorRect { Color = new Color("11202b"), AnchorRight = 1, AnchorBottom = 1 });
        var stage = new Control { MouseFilter = MouseFilterEnum.Ignore };
        root.AddChild(stage);

        TextureRect Picture(string file, float x, float y, float w, float h)
        {
            var image = new TextureRect
            {
                Texture = Tex(TourDir + file), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                MouseFilter = MouseFilterEnum.Ignore, AnchorLeft = x, AnchorTop = y,
                AnchorRight = x + w, AnchorBottom = y + h
            };
            stage.AddChild(image);
            return image;
        }

        Picture("red-bank.png", 0, 0, 1, 1);
        var film = new VideoStreamPlayer { Expand = true, Loop = true, MouseFilter = MouseFilterEnum.Ignore };
        film.SetAnchorsPreset(LayoutPreset.FullRect);
        stage.AddChild(film);
        film.Visible = false;
        if (Whistle.On) Whistle.Cover(stage);
        else Picture("masthead.png", .05f, .0695f, .35f, .35f * 431 / 896 * 16 / 9).TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;

        var ivory = new Color("fff3db");
        var gold = Whistle.On ? Whistle.Gold : new Color("ffce83");
        var items = new List<Button>();
        var build = new Label { Text = $"BUILD {Wire.Build.ToUpperInvariant()}", MouseFilter = MouseFilterEnum.Ignore };
        build.AddThemeFontOverride("font", Kit.Caps);
        build.AddThemeColorOverride("font_color", new Color("bfbaa9"));
        stage.AddChild(build);

        Button MakeButton(string text)
        {
            var b = new Button { Text = text, FocusMode = FocusModeEnum.All, Alignment = HorizontalAlignment.Left,
                MouseDefaultCursorShape = CursorShape.PointingHand, ClipText = true };
            foreach (string state in new[] { "normal", "focus", "hover", "pressed", "disabled", "hover_pressed" })
                b.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
            b.AddThemeColorOverride("font_color", ivory);
            b.AddThemeColorOverride("font_disabled_color", new Color("abaeac"));
            foreach (string state in new[] { "hover", "focus", "pressed", "hover_pressed" })
                b.AddThemeColorOverride($"font_{state}_color", gold);
            stage.AddChild(b);
            return b;
        }

        void Item(string text, string help, Action action, bool disabled = false)
        {
            var b = MakeButton(text);
            b.Disabled = disabled;
            b.AddThemeFontOverride("font", Kit.Serif);
            if (disabled)
            {
                b.FocusMode = FocusModeEnum.None;
                b.MouseDefaultCursorShape = CursorShape.Arrow;
            }
            b.Pressed += action;
            b.MouseEntered += () => { if (!disabled && _overlay == root && !Compendium.IsOpen(this)) b.GrabFocus(); };
            b.AccessibilityDescription = help;
            b.FocusEntered += b.QueueRedraw;
            b.FocusExited += b.QueueRedraw;
            b.Draw += () =>
            {
                float h = b.Size.Y, w = b.Size.X;
                if (b != items[^1]) b.DrawLine(new Vector2(-6, h), new Vector2(w, h), new Color(gold, .22f));
                if (!b.HasFocus()) return;
                var p = new Vector2(-h * .4f, h * .5f);
                var dx = Vector2.Right * h * .11f;
                var dy = Vector2.Down * h * .11f;
                b.DrawPolyline(new[] { p - dx, p - dy, p + dx, p + dy, p - dx }, gold, 1.3f, true);
                b.DrawCircle(p, h * .04f, gold);
                var end = new Vector2(w - 8, h * .5f);
                b.DrawLine(end - 5 * dx, end, gold, 1.4f, true);
                b.DrawPolyline(new[] { end - dx - dy, end, end - dx + dy }, gold, 1.4f, true);
            };
            items.Add(b);
        }

        var saves = SaveGame.List();
        var latest = saves.FirstOrDefault(x => !x.meta.IsMultiplayer);
        if (latest.meta != null)
            Item("Continue", $"{latest.meta.House}  ·  {latest.meta.Year}", () => LoadSaved(latest.Item1));
        Item("New game", "Found a new house in 1770", ShowNewGameHouse);
        Item("Load game", "Return to a saved game", ShowLoadScreen, saves.Count == 0);
        Item("Multiplayer", "Host or join a game", ShowMultiplayer);
        Item("Compendium", "Browse the reference book  ·  F1", () => Compendium.Open(this));
        Item("Settings", "Interface, sound and motion", () => ShowSettings(false));
        Item("Quit", "Close the game", () => GetTree().Quit());

        var song = MakeButton("");
        song.AddThemeFontOverride("font", Kit.Caps);
        foreach (string state in new[] { "normal", "hover", "focus", "pressed" })
            song.AddThemeStyleboxOverride(state, new StyleBoxFlat { BgColor = new Color("0a1821d9"),
                ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 6, ContentMarginBottom = 6 });
        song.Pressed += _music.TogglePause;
        song.Visible = _music.Tracks.Count > 0;
        void Sound()
        {
            bool playing = _music.On && !_music.Paused;
            film.VolumeDb = !playing || _cityVolume == 0 ? -80 : Mathf.LinearToDb(_cityVolume * _cityVolume);
            var title = _music.Current >= 0 ? MusicPlayer.Title(_music.Tracks[_music.Current]) : "Music";
            song.Text = (playing ? "Ⅱ    " : "▶    ") + title;
        }

        void SetMotion()
        {
            if (_menuMotion && film.Stream == null && ResourceLoader.Exists(TourDir + "canal.ogv"))
            {
                film.Stream = GD.Load<VideoStream>(TourDir + "canal.ogv");
                if (film.Stream != null) { film.Play(); film.Visible = true; }
            }
            film.Paused = !_menuMotion;
        }
        void ToggleMotion() { _menuMotion = !_menuMotion; SetMotion(); SaveSettings(); }
        root.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) ToggleMotion();
        };
        void Shortcut(InputEvent e)
        {
            if (_overlay != root || Compendium.IsOpen(this) || e is not InputEventKey { Pressed: true, Echo: false } k) return;
            if (k.Keycode == Key.P) ToggleMotion();
            else if (k.Keycode == Key.M) _music.TogglePause();
            else return;
            GetViewport().SetInputAsHandled();
        }
        foreach (var button in items.Append(song)) button.GuiInput += Shortcut;

        void Fit()
        {
            // Fill 16:10 and 16:9 without stretching the engraving. Take most
            // of a narrow display's crop from the right, clear of the lettering.
            float w = Mathf.Min(root.Size.X / .90f, root.Size.Y * 16 / 9), h = w * 9 / 16;
            stage.Size = new Vector2(w, h);
            float excess = Mathf.Max(0, w - root.Size.X);
            stage.Position = (root.Size - stage.Size) / 2 + new Vector2(excess * .25f, 0);
            float left = (Whistle.On ? .058f : .096f) * w;
            for (int i = 0; i < items.Count; i++)
            {
                var b = items[i];
                b.AddThemeFontSizeOverride("font_size", Mathf.Max(20, Mathf.RoundToInt(w * .0179f)));
                b.Position = new Vector2(left, Whistle.On ? h * (.385f + i*(items.Count == 7 ? .065f : .074f)) : h * (items.Count == 7 ? .395f : .434f) + i * .0386f * w);
                b.Size = Whistle.On ? new Vector2(.26f*w, h*(items.Count == 7 ? .065f : .074f)) : new Vector2(.249f * w, .0386f * w);
            }
            build.AddThemeFontSizeOverride("font_size", Mathf.Max(12, Mathf.RoundToInt(.008f * w)));
            build.Position = new Vector2(left, (Whistle.On ? .969f : .961f) * h);
            song.AddThemeFontSizeOverride("font_size", Mathf.Max(15, Mathf.RoundToInt(.011f * w)));
            song.Size = new Vector2(Mathf.Min(w * .41f, song.GetThemeFont("font").GetStringSize(song.Text, fontSize: song.GetThemeFontSize("font_size")).X + 34), .063f * h);
            song.Position = new Vector2(w * .96f - excess * .75f, h * .956f) - song.Size;
        }

        void Sync() { Sound(); Fit(); }
        // Theora can hold the last picture while the audio buffer drains. The two
        // tracks both span exactly 144 seconds. Keep the built-in loop as a fallback.
        void CheckLoop()
        {
            if (!film.Visible || film.Paused || film.StreamPosition < 144.0) return;
            film.Stop();
            film.Play();
        }
        root.Resized += Fit;
        _music.Changed += Sync;
        var tree = GetTree();
        tree.ProcessFrame += CheckLoop;
        root.TreeExiting += () =>
        {
            tree.ProcessFrame -= CheckLoop;
            _music.Changed -= Sync;
        };
        AddChild(root);
        _overlay = root;
        Sync();
        SetMotion();
        items[0].GrabFocus();
    }
}
