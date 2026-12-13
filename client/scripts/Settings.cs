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
        if (cfg.Load(SettingsPath) != Error.Ok) return;
        _uiZoom = Mathf.Clamp((float)cfg.GetValue("ui", "zoom", 1f), 0.7f, 1.6f);
        _autosaveOn = (bool)cfg.GetValue("game", "autosave", true);
        if ((bool)cfg.GetValue("ui", "fullscreen", false)) GetWindow().Mode = Window.ModeEnum.Fullscreen;
    }

    private void SaveSettings()
    {
        var cfg = new ConfigFile();
        cfg.Load(SettingsPath); // keep other sections (new-game choices)
        cfg.SetValue("ui", "zoom", _uiZoom);
        cfg.SetValue("ui", "fullscreen", GetWindow().Mode == Window.ModeEnum.Fullscreen);
        cfg.SetValue("game", "autosave", _autosaveOn);
        cfg.Save(SettingsPath);
    }

    private void ShowSettings(bool inGame)
    {
        var col = Ui.Column(10);
        col.AddChild(Ui.Label("Settings", 26));

        col.AddChild(Ui.Label("INTERFACE SIZE", 12, UiTheme.InkSoft));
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

        var full = new CheckBox { Text = "Full screen (F11)", ButtonPressed = GetWindow().Mode == Window.ModeEnum.Fullscreen };
        full.Toggled += on => { GetWindow().Mode = on ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed; SaveSettings(); };
        col.AddChild(full);

        var auto = new CheckBox { Text = "Save the game automatically each January", ButtonPressed = _autosaveOn };
        auto.Toggled += on => { _autosaveOn = on; SaveSettings(); };
        col.AddChild(auto);

        var eras = new CheckBox { Text = "Towns change with the times (off keeps the 1770 look)", ButtonPressed = CityView.PeriodEditions };
        eras.Toggled += on => { CityView.PeriodEditions = on; _cityView?.QueueRedraw(); ApplyEra(force: true); };
        col.AddChild(eras);

        col.AddChild(Ui.Label("MUSIC", 12, UiTheme.InkSoft));
        col.AddChild(MusicControls());

        col.AddChild(Ui.Label("Saved games and settings are kept in " + ProjectSettings.GlobalizePath("user://"), 12, UiTheme.InkSoft, true));
        col.AddChild(Ui.Row(Ui.Button("‹ Back", () => { if (inGame) ShowPauseSheet(); else ShowStartScreen(); }, "Esc")));
        if (inGame) ShowOverlay(col, 520); else ShowMenuPage(col, 520);
    }
}
