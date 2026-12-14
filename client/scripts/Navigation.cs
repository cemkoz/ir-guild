using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>The rail opens books. The right page follows the town, works or family the player selected.</summary>
public partial class Main
{
    private const int RailWidth = 120;
    private readonly List<Button> _modeKeys = new();
    private Button _creditRisk = null!;
    private Label _netWorth = null!;
    private PanelContainer _modeStrip = null!;
    private Control _contextHeader = null!;
    private Button _contextBack = null!, _contextPlan = null!, _contextAction = null!;
    private Label _contextTitle = null!, _townPopulation = null!;
    private Control _populationBadge = null!;
    private TextureRect _townEngraving = null!;
    private string? _engravedCity;
    private int _mapMode;
    private Action? _routeReturn;

    private Control MakeRail()
    {
        var rail = new PanelContainer();
        rail.SetAnchorsPreset(LayoutPreset.LeftWide);
        rail.OffsetTop = TopBarHeight;
        rail.OffsetBottom = -StripHeight;
        rail.OffsetRight = RailWidth;
        var navy = Whistle.On ? Whistle.Black : new Color("182e3e");
        rail.AddThemeStyleboxOverride("panel", UiTheme.Box(navy, UiTheme.Gold, 1, 0, 2, 2));
        var rows = Ui.Column(1);
        rail.AddChild(rows);
        void Book(string title, string key, string icon, Action action, string tip)
        {
            var b = Ui.Button("", action, tip + "  (" + key + ")");
            b.FocusMode = FocusModeEnum.All;
            b.AccessibilityName = title;
            b.SizeFlagsVertical = SizeFlags.ExpandFill;
            b.AddThemeStyleboxOverride("normal", UiTheme.Box(navy, new Color("48545a"), 0, 0, 0, 0));
            b.AddThemeStyleboxOverride("hover", UiTheme.Box(new Color("2b506b"), UiTheme.Gold, 1, 0, 0, 0));
            b.AddThemeStyleboxOverride("pressed", b.GetThemeStylebox("hover"));
            if (Whistle.On)
            {
                b.AddThemeStyleboxOverride("hover", UiTheme.Box(new Color("33362f"), Whistle.Gold, 1, 0, 0, 0));
                b.AddThemeStyleboxOverride("pressed", b.GetThemeStylebox("hover"));
                Whistle.Hatch(b);
                b.Draw += () =>
                {
                    b.DrawLine(Vector2.Zero, new Vector2(b.Size.X, 0), new Color(Whistle.Cream,.28f));
                    if (b.IsHovered() || b.HasFocus()) b.DrawRect(new Rect2(0,0,4,b.Size.Y), Whistle.Gold);
                };
            }
            var mid = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            b.AddChild(mid);
            mid.SetAnchorsPreset(LayoutPreset.FullRect);
            var group = Ui.Column(3);
            group.MouseFilter = MouseFilterEnum.Ignore;
            mid.AddChild(group);
            var art = new TextureRect
            {
                Texture = GD.Load<Texture2D>($"res://assets/ui/png/icons/48/{icon}.png"),
                CustomMinimumSize = new Vector2(36, 36), StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore
            };
            art.Material = new ShaderMaterial { Shader = _railInk };
            group.AddChild(art);
            var text = Ui.Label(title, 11, new Color("fff0cb"));
            text.AddThemeFontOverride("font", Whistle.On ? Widgets.Kit.Serif : Widgets.Kit.Sans);
            text.AddThemeFontSizeOverride("font_size", 16);
            text.HorizontalAlignment = HorizontalAlignment.Center;
            group.AddChild(text);
            var shortcut = Ui.Caps(key, 10, Whistle.On ? Whistle.Gold : new Color("f6d58c"));
            b.AddChild(shortcut);
            shortcut.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
            shortcut.Position += new Vector2(-6, 4);
            rows.AddChild(b);
        }
        Book("Firm", "F", "factory", () => SelectPage(1), "Your works, routes and stock");
        Book("Ledger", "L", "ledger", () => ShowLedger(), "Accounts, credit and monthly results");
        Book("Prices", "M", "money", () => ShowPriceBook(), "Compare prices and plan a shipment");
        Book("Routes", "G", "barge", () => ShowLedger("routes"), "Review routes or plan a new one");
        Book("Intelligence", "I", "search", ShowInfo, "Goods, firms and dispatches");
        Book("House", "H", "family", () => { _familySeats = false; SelectPage(5); }, "Family council and country seats");
        Book("Parliament", "P", "politics", OpenParliament, "Bills, divisions and seats");
        Book("Compendium", "F1", "menu_compendium", () => Compendium.Open(this), "Rules and reference");
        return rail;
    }

    private readonly Shader _railInk = new() { Code = @"shader_type canvas_item;
        void fragment() {
            vec4 c = texture(TEXTURE, UV);
            COLOR = vec4(mix(vec3(.99,.89,.69), vec3(.64,.54,.36), c.r), c.a);
        }" };

    private Control MakeMapStrip()
    {
        _modeKeys.Clear();
        _modeStrip = new PanelContainer();
        _modeStrip.SetAnchorsPreset(LayoutPreset.TopWide);
        _modeStrip.OffsetLeft = 8;
        _modeStrip.OffsetTop = 6;
        _modeStrip.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 1, 0, 3, 3));
        var row = Ui.Row();
        row.AddThemeConstantOverride("separation", 2);
        _modeStrip.AddChild(row);
        string[] labels = { "House", "Trade", "Prices", "Resources", "Transport", "Seats", "Politics" };
        string[] tips = { "Count your works in each town", "Inbound and outbound routes", "Compare the selected good",
            "Free plots you can build on", "Connections and quickest journey", "Country seats and their owners",
            "Parliamentary seats held by houses based here" };
        for (int i = 0; i < labels.Length; i++)
        {
            int mode = i + 1;
            var b = Ui.Button($"{mode} {labels[i]}", () => SetMapMode(mode), tips[i]);
            b.AddThemeFontSizeOverride("font_size", Ui.Scale(11));
            b.AddThemeStyleboxOverride("normal", UiTheme.Box(UiTheme.Parchment, UiTheme.Rule, 0, 0, 3, 5));
            b.AddThemeStyleboxOverride("pressed", UiTheme.Box(Palette.Prussian, Palette.Prussian, 0, 0, 3, 5));
            b.AddThemeStyleboxOverride("hover_pressed", b.GetThemeStylebox("pressed"));
            b.AddThemeColorOverride("font_pressed_color", UiTheme.Parchment);
            b.AddThemeColorOverride("font_hover_pressed_color", UiTheme.Parchment);
            b.ToggleMode = true;
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _modeKeys.Add(b);
            row.AddChild(b);
        }
        return _modeStrip;
    }

    private void SetMapMode(int mode)
    {
        if (_cityView.Visible && mode != 1) LeaveCity();
        _mapMode = mode;
        _map.Lens = mode;
        _map.ShowSeats = mode == 6;
        _map.ShowLegend = mode is 2 or 5;
        _map.ShowMyRoutes = mode is 1 or 2 or 5;
        for (int i = 0; i < _modeKeys.Count; ++i) _modeKeys[i].SetPressedNoSignal(i + 1 == mode);
        if (mode != 1 || (!_cityView.Visible && !_mapClickArmed))
            _townTab = mode switch { 2 or 5 => "routes", 4 => "industry", _ => "market" };
        if (mode == 6) _familySeats = true;
        SelectPage(mode switch { 1 => 1, 3 => 2, 6 => 5, 7 => 4, _ => 0 });
    }

    private void SelectPage(int page)
    {
        if (page == 1 && _mapMode != 1) { SetMapMode(1); return; }
        ShowCardTabs();
        if (_tabs.CurrentTab == page) Refresh();
        else _tabs.CurrentTab = page;
    }

    private Control MakeContext()
    {
        _contextBack = Ui.Button("‹ Firm", () => SelectPage(_tabs.CurrentTab == 1 ? 0 : 1));
        _contextBack.FocusMode = FocusModeEnum.All;
        _contextTitle = Ui.Label("", 16, Palette.Prussian);
        _contextTitle.ClipText = true;
        _contextTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _contextPlan = Ui.Button("", () => EnterCity(_city), "Open the town plan");
        _contextPlan.Flat = true;
        _contextPlan.FocusMode = FocusModeEnum.All;
        _contextPlan.Alignment = HorizontalAlignment.Left;
        _contextPlan.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _contextPlan.MouseDefaultCursorShape = CursorShape.PointingHand;
        _contextPlan.AddThemeColorOverride("font_color", Palette.Prussian);
        _contextPlan.AddThemeFontSizeOverride("font_size", Ui.Scale(18));
        _townPopulation = Ui.Label("", 17, Palette.Prussian);
        _townPopulation.AddThemeFontOverride("font", Widgets.Kit.Bold);
        _populationBadge = Ui.Row(new TextureRect
        {
            Texture = Widgets.Kit.Icon("population"),
            CustomMinimumSize = new Vector2(24, 24), StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore
        }, _townPopulation);
        _populationBadge.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _townEngraving = new TextureRect
        {
            CustomMinimumSize = new Vector2(208, 66),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _contextAction = Ui.Button("", () =>
        {
            switch (_tabs.CurrentTab)
            {
                case 0: return; // Town actions sit with the trade controls.
                case 1: ShowLedger("works"); break;
                case 2: ShowPriceBook(_chartGood, _city); break;
                case 3: OpenInfo("houses"); break;
                case 4: OpenParliament(); break;
                case 5: ShowEstate(_game!.Snap.Families?.FirstOrDefault(f => f.Firm == _game.Me)?.Id ?? ""); break;
                default: Compendium.Open(this); break;
            }
        });
        return _contextHeader = Ui.Row(_contextBack, _contextTitle, _contextPlan, _populationBadge, _townEngraving, _contextAction);
    }

    private void SyncContext()
    {
        int t = _tabs.CurrentTab;
        bool building = _buildCard.Visible;
        const int width = CardWidth;
        _card.OffsetLeft = -width - CardMargin;
        _map.InsetRight = _cityView.InsetRight = width + 2 * CardMargin;
        _modeStrip.Visible = !_cityView.Visible && !building;
        _modeStrip.OffsetRight = -width - 2 * CardMargin - 8;
        _contextHeader.Visible = !building;
        _contextBack.Visible = t != 1 || _cityView.Visible || _mapClickArmed;
        _contextBack.Text = t == 1 ? "‹ " + _game!.City(_city).Name : "‹ Firm";
        _contextBack.TooltipText = t == 1 ? "Return to the town" : "Back to all your works and routes";
        _contextPlan.Visible = t == 0 && !_cityView.Visible && !_game!.CitySnap(_city).Abroad;
        _contextTitle.Visible = !_contextPlan.Visible;
        _contextTitle.SizeFlagsHorizontal = t == 0 ? SizeFlags.ShrinkBegin : SizeFlags.ExpandFill;
        _contextTitle.ClipText = t != 0;
        _populationBadge.Visible = t == 0;
        _cityView.ShowMapPopulation(t != 0 || building);
        _townEngraving.Visible = t == 0;
        if (t == 0)
        {
            _townPopulation.Text = Ui.Qty(_game!.CitySnap(_city).Population);
            _populationBadge.AccessibilityName = "Population " + _townPopulation.Text;
            _contextPlan.Text = _game.City(_city).Name;
            _contextPlan.AccessibilityName = "Open town plan for " + _contextPlan.Text;
            if (_engravedCity != _city)
            {
                _engravedCity = _city;
                _townEngraving.Texture = Tex($"res://assets/ui/towns/{_city}.svg");
            }
            _townEngraving.Visible = _townEngraving.Texture != null;
        }
        _contextTitle.Text = t switch
        {
            0 => _game!.City(_city).Name, 1 => "Your firm", 2 => "Market comparison", 3 => "Rival houses",
            4 => "Parliament", 5 => "Family council", _ => "Guide"
        };
        _contextAction.Text = t switch { 0 => "", 1 => "Works Ledger", 2 => "Price-Current", 3 => "Intelligence", 4 => "Commons", 5 => "Estate", _ => "Compendium" };
        _contextAction.Flat = t == 1;
        _contextAction.Visible = t != 0 && (t != 5 || _game!.Snap.Families?.Any(f => f.Firm == _game.Me) == true);
        _map.PriceGood = _chartGood;
        _map.ShowPortsOnSheet = t != 5 && _mapMode is 1 or 2 or 5;
        _map.QueueRedraw();
        _cityView.QueueRedraw();
    }

    private void OpenWorksTown(BuildingSnapshot works)
    {
        if (_game!.CitySnap(works.City).Abroad)
        {
            if (_cityView.Visible) LeaveCity();
            SelectCity(works.City);
        }
        else if (!_cityView.Visible || _city != works.City) EnterCity(works.City);
        InspectWorks(works.Id);
    }

    private void InspectWorks(long id)
    {
        var g = _game!;
        if (g.Snap.Buildings.FirstOrDefault(b => b.Id == id && b.Firm == g.Me) is not { } works) return;
        SelectWorks(id);
        if (works.City == _city && (_cityView.Visible || _tabs.CurrentTab == 0))
        {
            _townTab = "works";
            SelectPage(0);
        }
        else SelectPage(1);
    }

    private void OpenSupplyPlanner(string city, string good, long quantity) =>
        OpenRoutePlanner(null, city, good, null, quantity);

    private void BackToContext()
    {
        if (_routeDialog != null && _routeDialog.IsVisibleInTree()) { CloseRouteDialog(); return; }
        if (_overlay != null) { if (!_inMenu) CloseOverlay(); return; }
        if (_dispatches.Visible) { ToggleLedger(); return; }
        if (_dock.Visible) { ToggleDock(); return; }
        if (_hiring != null) { HiringBack(); return; }
        if (_buildCard.Visible) { ShowCardTabs(); return; }
        if ((_tabs.CurrentTab == 1 || (_tabs.CurrentTab == 0 && _townTab == "works")) && CollapseWorks()) return;
        if (_tabs.CurrentTab is not (0 or 1)) { SelectPage(1); return; }
        if (_cityView.Visible) { LeaveCity(); return; }
        if (_tabs.CurrentTab == 0 || _mapMode != 1) { SelectPage(1); return; }
        if (!_game!.GameOver) ShowPauseSheet();
    }
}
