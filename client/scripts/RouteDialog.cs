using System;
using System.Linq;
using Godot;
using IRGuild.Sim.Commands;

namespace IRGuild.Client;

/// <summary>Form for a new standing trade route.</summary>
public partial class RouteDialog : VBoxContainer
{
    private readonly GameSession _game;
    private readonly Action<SimCommand> _submit;
    private readonly OptionButton _from = new(), _to = new(), _good = new();
    private readonly SpinBox _qty = new() { MinValue = 1, MaxValue = 1_000_000, Step = 1, Value = 100, CustomMinimumSize = new Vector2(140, 0) };
    private readonly CheckBox _buy = new() { Text = "Buy the goods at the origin market (if your warehouse there runs short)", ButtonPressed = true };
    private readonly CheckBox _sell = new() { Text = "Sell them on arrival", ButtonPressed = true };
    private readonly CheckBox _insure = new() { Text = "Insure each cargo at Lloyd's (premium = risk × 1.3; repaid in full if lost)", ButtonPressed = false };
    private readonly CheckBox _abroad = new() { Text = "Include ports where you keep an agency" };
    private int[] _cities = Array.Empty<int>();   // OptionButton item → Data.Cities index
    private readonly Label _info;
    public event Action? Cancelled;

    public RouteDialog(GameSession game, Action<SimCommand> submit)
    {
        _game = game;
        _submit = submit;
        AddThemeConstantOverride("separation", 10);
        AddChild(Ui.Label("New trade route", 22));
        _abroad.ButtonPressed = game.OverseasOpen;
        _abroad.Visible = game.OverseasOpen;   // no agencies: nothing abroad to route to (open one in Intelligence › Overseas)
        FillCities();
        foreach (var gd in game.Data.Goods)
        {
            _good.AddItem(gd.Name + (!gd.Tradable ? " (not carried)" : gd.FromYear > game.Snap.Year ? $" (from {gd.FromYear})" : ""));
            _good.SetItemDisabled(_good.ItemCount - 1, !gd.Tradable || gd.FromYear > game.Snap.Year);
        }
        AddChild(Ui.Row(Ui.Label("From", 14), _from, Ui.Label("to", 14), _to));
        AddChild(_abroad);
        AddChild(Ui.Row(Ui.Label("Ship", 14), _qty, Ui.Label("units a month of", 14), _good));
        AddChild(_buy);
        AddChild(_sell);
        AddChild(_insure);
        _info = Ui.Label("", 13, UiTheme.InkSoft, true);
        AddChild(_info);
        AddChild(Ui.Row(Ui.Button("Create route", Submit), Ui.Button("Cancel", () => Cancelled?.Invoke())));
        _abroad.Toggled += _ =>
        {
            string f = _game.Data.Cities[FromIx].Id, t = _game.Data.Cities[ToIx].Id;
            FillCities();
            Select(_from, f);
            Select(_to, t);
            UpdateInfo();
        };
        _from.ItemSelected += _ => UpdateInfo();
        _to.ItemSelected += _ => UpdateInfo();
        _good.ItemSelected += _ => UpdateInfo();
        _qty.ValueChanged += _ => UpdateInfo();
        _buy.Toggled += _ => UpdateInfo();
        _sell.Toggled += _ => UpdateInfo();
        _insure.Toggled += _ => UpdateInfo();
    }

    private int FromIx => _cities[Math.Max(0, _from.Selected)];
    private int ToIx => _cities[Math.Max(0, _to.Selected)];

    private void FillCities()
    {
        _cities = Enumerable.Range(0, _game.Data.Cities.Count).Where(i => !_game.Data.Cities[i].Abroad || (_abroad.ButtonPressed && _game.HasAgency(_game.Data.Cities[i].Id))).ToArray();
        _from.Clear(); _to.Clear();
        foreach (int i in _cities) { var c = _game.Data.Cities[i]; _from.AddItem(c.Abroad ? $"{c.Name} (abroad)" : c.Name); _to.AddItem(c.Abroad ? $"{c.Name} (abroad)" : c.Name); }
    }

    /// <summary>Selects a town by id; if it is now hidden, the first item.</summary>
    private void Select(OptionButton b, string id)
    {
        int ix = Array.IndexOf(_cities, _game.Data.CityIndex(id));
        b.Selected = ix >= 0 ? ix : 0;
    }

    public void Reset(string fromCity)
    {
        if (_game.City(fromCity).Abroad && !_abroad.ButtonPressed) { _abroad.SetPressedNoSignal(true); FillCities(); }
        int f = Array.IndexOf(_cities, _game.Data.CityIndex(fromCity));
        _from.Selected = Math.Max(0, f);
        _to.Selected = f == 0 ? 1 : 0;
        if (_good.Selected < 0) _good.Selected = 0;
        UpdateInfo();
    }

    private (string from, string to, string good) Ids() =>
        (_game.Data.Cities[FromIx].Id, _game.Data.Cities[ToIx].Id, _game.Data.Goods[_good.Selected].Id);

    private void UpdateInfo()
    {
        if (_from.Selected < 0 || _to.Selected < 0 || _good.Selected < 0) return;
        var (from, to, good) = Ids();
        if (from == to) { _info.Text = "Pick two different towns."; return; }
        var (path, ratePerTonne) = _game.Sim.Path(FromIx, ToIx, _good.Selected);
        var gd = _game.Data.Goods[_good.Selected];
        long q = (long)_qty.Value;
        long carriage = gd.WeightTonnes.MulRound(ratePerTonne);
        if (!path.Reachable) { _info.Text = "No way to ship this between those two towns."; return; }
        string via = string.Join(" → ", path.Cities.Select(i => _game.Data.Cities[i].Name));
        var mFrom = _game.Market(from, good);
        var mTo = _game.Market(to, good);
        string text = $"Route: {via}, {Ui.Days(path.LagDays)}. Carriage {Ui.Money(carriage)} per {gd.Unit} ({Ui.Money(carriage * q)} a month).\n";
        text += mFrom.HasMarket ? $"{_game.City(from).Name} price {Ui.UnitPrice(mFrom.PriceFarthings, gd)}. " : $"No {gd.Name.ToLowerInvariant()} market in {_game.City(from).Name}: the route only ships what's in your warehouse there. ";
        text += mTo.HasMarket ? $"{_game.City(to).Name} price {Ui.UnitPrice(mTo.PriceFarthings, gd)}." : $"No market in {_game.City(to).Name}: goods will wait in your warehouse (e.g. for your works there).";
        var (lossPermille, closedBy) = _game.Sim.PathRisk(path);
        if (closedBy != null) text += $"\nClosed to private traders: {closedBy}. The route will wait until it opens.";
        if (lossPermille > 0) text += $"\nAbout {lossPermille / 10.0:0.#}% of cargoes on this voyage are lost to wreck, capture or blockade.";
        _insure.Visible = lossPermille > 0;
        if (mFrom.HasMarket && mTo.HasMarket && _buy.ButtonPressed && _sell.ButtonPressed)
        {
            long buy = _game.Sim.QuoteBuy(from, good, q), sell = _game.Sim.QuoteSell(to, good, q);
            long risk = buy * lossPermille / 1000;
            long net = sell - buy - carriage * q - (_insure.ButtonPressed && lossPermille > 0 ? risk * 13 / 10 : risk * sell / Math.Max(1, buy));
            text += $"\nAt today's prices, a month's run would net about {(net >= 0 ? "+" : "")}{Ui.Money(net)} (prices will move as you trade).";
        }
        _info.Text = text;
    }

    private void Submit()
    {
        var (from, to, good) = Ids();
        if (from == to) return;
        _submit(new CreateRouteCommand(_game.Tick, _game.Me, from, to, good, (long)_qty.Value, _buy.ButtonPressed, _sell.ButtonPressed, _insure.ButtonPressed && _insure.Visible));
    }
}
