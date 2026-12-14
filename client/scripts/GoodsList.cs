using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Data;

namespace IRGuild.Client;

internal enum GoodsView { Town, Markets, PriceBook, Intelligence, Overseas, Compendium, Orders, Routes, Bills }

/// <summary>Decide visibility from the latest snapshot, keeping only disclosure preferences across refreshes.</summary>
internal sealed class GoodsList
{
    private readonly GameSession _game;
    private readonly GoodsView _view;
    public List<Good> Items { get; } = new();
    public int Hidden { get; }
    public bool Expanded => _game.ExpandedGoods.Contains(_view);
    public string ToggleText => Expanded ? "Hide dormant goods" : $"Show all goods ({Hidden} more)";

    public GoodsList(GameSession game, GoodsView view, string? town = null,
        Func<Good, bool>? include = null, bool allowStorage = false, string? destination = null)
    {
        _game = game;
        _view = view;
        foreach (var gd in game.Data.Goods)
        {
            if (include != null && !include(gd)) continue;
            if (game.Snap.Goods[gd.Index].Status == GoodStatus.NotYet) continue;
            var status = town == null ? game.Snap.Goods[gd.Index].Status : game.Market(town, gd.Id).Status;
            if (destination != null)
            {
                // A trade needs two active quotes. A house can still move its own stock between warehouses.
                var there = game.Market(destination, gd.Id).Status;
                if (there == GoodStatus.NotYet) continue;
                if (there == GoodStatus.Closed || (there == GoodStatus.Dormant && status == GoodStatus.Active)) status = there;
            }
            if (status == GoodStatus.NotYet) continue;
            bool own = game.Player.GoodsInPlay.Contains(gd.Id);
            // Stocks can be kept or carried even where the dealers have no market.
            if (status == GoodStatus.Closed && !(allowStorage && own)) continue;
            if (status == GoodStatus.Dormant && !own)
            {
                Hidden++;
                if (!Expanded) continue;
            }
            Items.Add(gd);
        }
    }

    public void Toggle()
    {
        if (!_game.ExpandedGoods.Add(_view)) _game.ExpandedGoods.Remove(_view);
    }

    public void AddToggle(Container parent, Action refresh)
    {
        if (Hidden == 0) return;
        var button = Ui.Button(ToggleText, () => { Toggle(); refresh(); });
        button.Flat = true;
        button.FocusMode = Control.FocusModeEnum.All;
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        button.AddThemeFontSizeOverride("font_size", Ui.Scale(13));
        parent.AddChild(button);
    }
}
