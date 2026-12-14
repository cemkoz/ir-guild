using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Client.Widgets;

namespace IRGuild.Client;

public partial class Main
{
    private sealed record WorksWarning(string Reason, string Detail, string? ActionText = null, Action? Open = null);

    private static Control WarningSlip(WorksWarning warning)
    {
        var panel = new PanelContainer();
        var edge = UiTheme.Box(new Color("f2dfb5"), new Color("9b6323"), 1, 0, 11, 8);
        edge.BorderWidthLeft = 5;
        panel.AddThemeStyleboxOverride("panel", edge);
        var text = Ui.Column(3);
        text.AddChild(Kit.Label("Warning · " + warning.Reason, Kit.Bold, 19, new Color("653910"), true));
        text.AddChild(Ui.Label(warning.Detail, 14, Palette.Ink, true));
        var row = Ui.Row(text);
        if (warning.Open != null && warning.ActionText != null)
        {
            var action = WorksAction(warning.ActionText + " ›", warning.Open, primary: true);
            action.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(action);
        }
        panel.AddChild(row);
        return panel;
    }

    // Suggest a reachable domestic market. The player still chooses the route and confirms it.
    private void PlanOutlet(string city, string good, long monthly, Action? onReturn = null)
    {
        var g = _game!;
        string? destination = null;
        long best = long.MaxValue;
        foreach (var c in g.Snap.Cities.Where(c => !c.Abroad && c.Id != city && g.Market(c.Id, good).HasMarket))
        {
            var (path, freight) = g.Sim.Path(g.Data.CityIndex(city), g.Data.CityIndex(c.Id), g.Data.GoodIndex(good));
            if (!path.Reachable || g.Sim.PathRisk(path).ClosedBecause != null || freight >= best) continue;
            best = freight;
            destination = c.Id;
        }
        OpenRoutePlanner(city, destination, good, onReturn, Math.Max(1, monthly), fromStock: true);
    }

    private bool HasOutlet(string city, int good)
    {
        var g = _game!;
        string id = g.Data.Goods[good].Id;
        return g.Snap.Routes.Any(r => r.Firm == g.Me && r.From == city && r.Good == id && r.Enabled && r.ClosedBecause == null)
            || g.Snap.Buildings.Any(w => w.Firm == g.Me && w.City == city && w.StaffPercent > 0
                && RecipeOf(w).Inputs.Any(i => i.Good == good));
    }

    // On-offer stock is already out of the warehouse. Both quantities belong to the
    // house in this town, so don't attribute a particular sale to one building.
    private IEnumerable<WorksWarning> WorksWarnings(BuildingSnapshot b)
    {
        var g = _game!;
        var recipe = RecipeOf(b);
        var town = g.City(b.City).Name;
        if (b.StaffPercent > 0 && b.Status == "NoCash")
            yield return new("Production stopped", "The last shift ran out of spending power. Check cash and credit before ordering more materials.",
                "Credit", () => ShowLedger("loans"));
        if (b.StaffPercent > 0 && b.Status == "NoInputs")
        {
            foreach (var input in recipe.Inputs)
            {
                var good = g.Data.Goods[input.Good];
                long held = g.Holding(b.City, good.Id);
                if (held >= input.Quantity) continue;
                var market = g.Market(b.City, good.Id);
                var status = !market.HasMarket ? $"No local market for {good.Name.ToLowerInvariant()}."
                    : !b.AutoBuyInputs ? "Local buying is off."
                    : market.Stock == 0 ? "The local market is empty." : "Check the local price and available credit.";
                long qty = Math.Max(input.Quantity, StaffedCapacity(b, b.StaffPercent)*input.Quantity - held);
                yield return new($"No production · short of {good.Name.ToLowerInvariant()}",
                    $"{status} The last shift made nothing. Wages still accrue.",
                    "Plan supply", () => OpenSupplyPlanner(b.City, good.Id, qty));
                break;
            }
        }

        foreach (var output in recipe.Outputs)
        {
            var good = g.Data.Goods[output.Good];
            var market = g.Market(b.City, good.Id);
            var offer = g.Player.OnOffer?.FirstOrDefault(o => o.City == b.City && o.Good == good.Id);
            long stored = g.Holding(b.City, good.Id);
            var name = good.Name.ToLowerInvariant();
            if (offer is { Quantity: > 0 })
            {
                bool below = offer.FloorFarthings > 0 && market.PriceFarthings < offer.FloorFarthings;
                bool slow = market.OnOfferTotal > market.AbsorptionPerWeek * GameClock.WeeksPerMonth;
                if (below || slow || market.AbsorptionPerWeek == 0)
                {
                    var why = below ? "The posted price is below your minimum."
                        : market.AbsorptionPerWeek == 0 ? "No weekly sales expected at the four-week average."
                        : $"At the four-week average, sellers share about {Ui.Qty(market.AbsorptionPerWeek)} {good.Unit} a week.";
                    yield return new($"{good.Name} · {(below || market.AbsorptionPerWeek == 0 ? "sales held" : "slow sales")}",
                        $"Your house has {Ui.Qty(offer.Quantity)} {good.Unit} unsold in {town}. {why}",
                        "Selling desk", () => OpenSellingDesk(good.Id));
                }
            }
            if (stored <= 0 || HasOutlet(b.City, output.Good)) continue;
            if (!market.HasMarket)
                yield return new($"No local buyers for {name}",
                    $"{Ui.Qty(stored)} {good.Unit} unsold in your {town} warehouse. Ship to another town or use it here.",
                    "Plan route", () => PlanOutlet(b.City, good.Id, Math.Max(stored, StaffedCapacity(b, b.StaffPercent)*output.Quantity)));
            else if (!b.AutoSellOutputs && !g.Snap.Buildings.Any(w => w.Firm == g.Me && w.City == b.City && w.AutoSellOutputs
                    && RecipeOf(w).Outputs.Any(o => o.Good == output.Good))
                && g.Player.Orders?.Any(o => o.Enabled && o.City == b.City && o.Good == good.Id && o.Kind is "offer" or "keep") != true)
                yield return new($"Local selling off · {name}",
                    $"{Ui.Qty(stored)} {good.Unit} in store. Tick “Sell output here” to offer spare stock each week, or arrange a shipment.",
                    "Warehouse", () => OpenWarehouse(b.City));
        }
    }

    // Notify on a transition, not every weekly refresh while stock waits for a buyer.
    private HashSet<(long, string)> _activeWorksWarnings = new();

    private void CheckWorksWarnings(GameSession g)
    {
        var current = new HashSet<(long, string)>();
        foreach (var b in g.Snap.Buildings.Where(b => b.Firm == g.Me))
        {
            foreach (var risk in WorksWarnings(b))
            {
                var key = (b.Id, risk.Reason);
                if (!current.Add(key) || _activeWorksWarnings.Contains(key)) continue;
                string subject = $"{g.City(b.City).Name} · {BuildingName(b.Type)}";
                _clientDispatches.Add((g.Tick, $"[url=works:{b.Id}]Warning · {risk.Reason} · {subject} ›[/url]"));
            }
        }
        _activeWorksWarnings = current;
        if (_clientDispatches.Count > 100) _clientDispatches.RemoveRange(0, _clientDispatches.Count - 100);
    }
}
