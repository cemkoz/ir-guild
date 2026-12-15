using Godot;

namespace IRGuild.Client;

/// <summary>Player settings (user://settings.cfg): interface size, full screen, autosave, pause on dispatches.</summary>
public partial class Main
{
    private const string SettingsPath = "user://settings.cfg";
    private bool _autosaveOn = true;

    private void LoadSettings()
    {
        LoadBeginChoice();
        var cfg = new ConfigFile();
        cfg.Load(SettingsPath); // First launch uses the defaults below.
        _uiZoom = Mathf.Clamp((float)cfg.GetValue("ui", "zoom", 1f), 0.7f, 1.6f);
        _autosaveOn = (bool)cfg.GetValue("game", "autosave", true);
        _menuMotion = (bool)cfg.GetValue("menu", "motion", true);
        _cityVolume = Mathf.Clamp((float)cfg.GetValue("menu", "city_volume", .6f), 0f, 1f);
        // Presentation uses the monitor's native size. Leave explicit launch sizes,
        // embedded editor sessions and screenshot captures in their requested window.
        var args = OS.GetCmdlineArgs();
        bool fixedWindow = System.Array.Exists(args, arg => arg is "--windowed" or "-w" or "--resolution"
            or "--maximized" or "-m" or "--wid" or "--headless");
        if (!fixedWindow && DisplayServer.GetName() != "headless" && !Engine.IsEmbeddedInEditor()
            && (bool)cfg.GetValue("ui", "fullscreen", true))
            GetWindow().Mode = Window.ModeEnum.Fullscreen;
    }

    private void SaveSettings()
    {
        var cfg = new ConfigFile();
        cfg.Load(SettingsPath); // keep other sections (new-game choices)
        cfg.SetValue("ui", "zoom", _uiZoom);
        cfg.SetValue("ui", "fullscreen", GetWindow().Mode == Window.ModeEnum.Fullscreen);
        cfg.SetValue("game", "autosave", _autosaveOn);
        cfg.SetValue("menu", "motion", _menuMotion);
        cfg.SetValue("menu", "city_volume", _cityVolume);
        cfg.Save(SettingsPath);
    }

    private void ShowSettings(bool inGame)
    {
        var col = Ui.Column(10);
        col.AddChild(Ui.Label("Settings", 26));

        col.AddChild(Ui.Caps("Interface size"));
        var size = Ui.Label($"{Mathf.RoundToInt(_uiZoom * 100)}%", 18);
        size.CustomMinimumSize = new Vector2(70, 0);
        size.HorizontalAlignment = HorizontalAlignment.Center;
        void Zoom(float d)
        {
            _uiZoom = d == 0 ? 1f : Mathf.Clamp(_uiZoom + d, 0.7f, 1.6f);
            ApplyUiScale();
            SaveSettings();
            ShowSettings(inGame);
        }
        col.AddChild(Ui.Row(Ui.Button("−", () => Zoom(-0.1f), "Smaller (Ctrl −)"), size, Ui.Button("+", () => Zoom(0.1f), "Larger (Ctrl +)"),
            Ui.Button("Reset", () => Zoom(0), "100% (Ctrl 0)")));

        var full = new CheckBox { Text = "Full screen · F11", ButtonPressed = GetWindow().Mode == Window.ModeEnum.Fullscreen };
        full.Toggled += on => { GetWindow().Mode = on ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed; SaveSettings(); };
        col.AddChild(full);

        var auto = new CheckBox { Text = "Autosave each January", ButtonPressed = _autosaveOn };
        auto.Toggled += on => { _autosaveOn = on; SaveSettings(); };
        col.AddChild(auto);

        var eras = new CheckBox { Text = "Update town plans by era", TooltipText = "Switch off to keep the 1770 plans.", ButtonPressed = CityView.PeriodEditions };
        eras.Toggled += on => { CityView.PeriodEditions = on; _cityView?.QueueRedraw(); ApplyEra(force: true); };
        col.AddChild(eras);

        col.AddChild(Ui.Caps("Sound"));
        col.AddChild(MusicControls());
        if (!inGame)
        {
            var motion = new CheckBox { Text = "Animate title · P", ButtonPressed = _menuMotion };
            motion.Toggled += on => { _menuMotion = on; SaveSettings(); };
            var volume = new HSlider { MinValue = 0, MaxValue = 1, Step = .01, Value = _cityVolume,
                SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = "City sounds play while the title is moving and sound is on." };
            volume.ValueChanged += v => { _cityVolume = (float)v; SaveSettings(); };
            col.AddChild(Ui.Row(motion, Ui.Label("City sounds", 14), volume));
        }

        col.AddChild(Ui.Label("Save folder  " + ProjectSettings.GlobalizePath("user://"), 12, UiTheme.InkSoft, true));
        col.AddChild(Ui.Row(Ui.Button("‹ Back", () => { if (inGame) ShowPauseSheet(); else ShowStartScreen(); }, "Esc")));
        if (inGame) ShowOverlay(col, 520); else ShowMenuPage(col, 520);
    }
}
