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
    private readonly Label _info;
    public event Action? Cancelled;

    public RouteDialog(GameSession game, Action<SimCommand> submit)
    {
        _game = game;
        _submit = submit;
        AddThemeConstantOverride("separation", 10);
        AddChild(Ui.Label("New trade route", 22));
        foreach (var c in game.Data.Cities) { _from.AddItem(c.Name); _to.AddItem(c.Name); }
        foreach (var gd in game.Data.Goods) _good.AddItem(gd.Name);
        AddChild(Ui.Row(Ui.Label("From", 14), _from, Ui.Label("to", 14), _to));
        AddChild(Ui.Row(Ui.Label("Ship", 14), _qty, Ui.Label("units a month of", 14), _good));
        AddChild(_buy);
        AddChild(_sell);
        _info = Ui.Label("", 13, UiTheme.InkSoft, true);
        AddChild(_info);
        AddChild(Ui.Row(Ui.Button("Create route", Submit), Ui.Button("Cancel", () => Cancelled?.Invoke())));
        _from.ItemSelected += _ => UpdateInfo();
        _to.ItemSelected += _ => UpdateInfo();
        _good.ItemSelected += _ => UpdateInfo();
        _qty.ValueChanged += _ => UpdateInfo();
        _buy.Toggled += _ => UpdateInfo();
        _sell.Toggled += _ => UpdateInfo();
    }

    public void Reset(string fromCity)
    {
        int f = _game.Data.CityIndex(fromCity);
        _from.Selected = f;
        _to.Selected = f == 0 ? 1 : 0;
        if (_good.Selected < 0) _good.Selected = 0;
        UpdateInfo();
    }

    private (string from, string to, string good) Ids() =>
        (_game.Data.Cities[_from.Selected].Id, _game.Data.Cities[_to.Selected].Id, _game.Data.Goods[_good.Selected].Id);

    private void UpdateInfo()
    {
        if (_from.Selected < 0 || _to.Selected < 0 || _good.Selected < 0) return;
        var (from, to, good) = Ids();
        if (from == to) { _info.Text = "Pick two different towns."; return; }
        var (path, ratePerTonne) = _game.Sim.Path(_from.Selected, _to.Selected, _good.Selected);
        var gd = _game.Data.Goods[_good.Selected];
        long q = (long)_qty.Value;
        long carriage = gd.WeightTonnes.MulRound(ratePerTonne);
        string via = string.Join(" → ", path.Cities.Select(i => _game.Data.Cities[i].Name));
        var mFrom = _game.Market(from, good);
        var mTo = _game.Market(to, good);
        string text = $"Route: {via}, {Ui.Days(path.LagDays)}. Carriage {Ui.Money(carriage)} per {gd.Unit} ({Ui.Money(carriage * q)} a month).\n";
        text += mFrom.HasMarket ? $"{_game.City(from).Name} price {Ui.Money(mFrom.PriceFarthings)}. " : $"No {gd.Name.ToLowerInvariant()} market in {_game.City(from).Name}: the route only ships what's in your warehouse there. ";
        text += mTo.HasMarket ? $"{_game.City(to).Name} price {Ui.Money(mTo.PriceFarthings)}." : $"No market in {_game.City(to).Name}: goods will wait in your warehouse (e.g. for your works there).";
        if (mFrom.HasMarket && mTo.HasMarket && _buy.ButtonPressed && _sell.ButtonPressed)
        {
            long buy = _game.Sim.QuoteBuy(from, good, q), sell = _game.Sim.QuoteSell(to, good, q);
            long net = sell - buy - carriage * q;
            text += $"\nAt today's prices, a month's run would net about {(net >= 0 ? "+" : "")}{Ui.Money(net)} (prices will move as you trade).";
        }
        _info.Text = text;
    }

    private void Submit()
    {
        var (from, to, good) = Ids();
        if (from == to) return;
        _submit(new CreateRouteCommand(_game.Tick, _game.Me, from, to, good, (long)_qty.Value, _buy.ButtonPressed, _sell.ButtonPressed));
    }
}
