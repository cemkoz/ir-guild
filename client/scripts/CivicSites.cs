using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim;

namespace IRGuild.Client;

/// <summary>Independent civic parcels. The simulation assigns no land id, so patrons take
/// sites in foundation order. Public subscriptions never displace a house.</summary>
public partial class CityView
{
    public event Action<int>? CivicClicked;
    private readonly List<Vector2> _civicSites = new();
    private int _hoverCivic = -1;
    private bool _showCivicSites;
    public bool ShowCivicSites
    {
        get => _showCivicSites;
        set
        {
            if (value == _showCivicSites) return;
            _showCivicSites = value;
            _hoverCivic = -1;
            QueueRedraw();
        }
    }

    private static Rect2 CivicBounds(Vector2 centre) => new(centre.X - 92, centre.Y - 60, 184, 120);

    private static Rect2 CivicPlate(Rect2 r)
    {
        float w = Math.Max(r.Size.X, 60);
        float h = Math.Clamp((int)(r.Size.X / 7), 12, 19) * 2.8f;
        return new Rect2(r.GetCenter() - new Vector2(w, h) / 2, new Vector2(w, h));
    }

    private int CivicAt(Vector2 screen)
    {
        if (_game == null || City == "" || _previewPlot != null || _game.CitySnap(City).Growth?.Civic is not { } civ) return -1;
        int count = ShowCivicSites ? civ.Sites : civ.SitesUsed;
        for (int k = 0; k < Math.Min(count, _civicSites.Count); k++)
        {
            var r = ToScreen(CivicBounds(_civicSites[k]));
            if ((k >= civ.SitesUsed ? CivicPlate(r) : r).HasPoint(screen)) return k;
        }
        return -1;
    }

    private void DrawCivicSites(CitySnapshot snap)
    {
        if (snap.Growth?.Civic is not { } civ) return;
        var houses = civ.Institutions.Where(i => i.Patron != null).OrderBy(i => i.Id).ToArray();
        int count = ShowCivicSites && _previewPlot == null ? civ.Sites : houses.Length;
        var visible = new Rect2(Vector2.Zero, Area);
        for (int k = 0; k < Math.Min(count, _civicSites.Count); k++)
        {
            var r = ToScreen(CivicBounds(_civicSites[k]));
            if (!visible.Intersects(r)) continue;
            bool hover = k == _hoverCivic && !_dragging;
            var font = Kit.Bold;
            int fs = Math.Clamp((int)(r.Size.X / 7), 12, 19);
            if (k >= houses.Length)
            {
                var plate = CivicPlate(r);
                DrawRect(plate, new Color(Palette.PaperLight, hover ? 1f : .91f));
                DashedRect(plate, hover ? Palette.Prussian : Palette.Umber, hover ? 2 : 1.25f);
                string upper = r.Size.X > 75 ? "CIVIC SITE" : "CIVIC";
                DrawString(Kit.Sans, new Vector2(plate.Position.X, plate.GetCenter().Y - 2), upper, HorizontalAlignment.Center, plate.Size.X, 12, Palette.InkSoft);
                string lower = font.GetStringSize("Found here ›", HorizontalAlignment.Left, -1, fs).X < plate.Size.X - 4 ? "Found here ›" : "Found ›";
                DrawString(font, new Vector2(plate.Position.X, plate.GetCenter().Y + fs), lower, HorizontalAlignment.Center, plate.Size.X, fs, Palette.Prussian);
                continue;
            }

            var house = houses[k];
            var look = new CivicLook(house.Style, house.Material, house.Ornament);
            float side = r.Size.X * .98f;
            var art = new Rect2(r.GetCenter().X - side / 2, r.End.Y - side * .94f, side, side);
            if (hover) DrawRect(r, new Color(Palette.PaperLight, .42f));
            CivicArt.Draw(this, art, look, frieze: house.Name.ToUpperInvariant());
            bool mine = house.Patron == _game!.Me;
            var paint = HouseColours.For(_game, house.Patron);
            if (mine || paint != null)
                DrawPennant(new Vector2(r.End.X - 5, r.End.Y - side * .75f), 20, mine, paint ?? Palette.Madder);

            if (!ShowCivicSites && !hover) continue;
            string text = house.Name;
            if (text.StartsWith("The ", StringComparison.OrdinalIgnoreCase)) text = text[4..];
            float width = hover ? Area.X - 24 : r.Size.X + 12;
            var size = font.GetStringSize(text, HorizontalAlignment.Left, -1, fs);
            if (size.X > width - 8)
            {
                text = house.TypeName;
                size = font.GetStringSize(text, HorizontalAlignment.Left, -1, fs);
                if (size.X > width - 8) continue;
            }
            var tag = new Rect2(r.GetCenter().X - size.X / 2 - 4, r.End.Y, size.X + 8, size.Y + 2);
            tag.Position = new Vector2(Mathf.Clamp(tag.Position.X, 2, Area.X - tag.Size.X - 2), tag.Position.Y);
            DrawRect(tag, hover ? Palette.Prussian : Palette.PaperLight);
            DrawRect(tag, Palette.Ink, false, 1);
            DrawString(font, tag.Position + new Vector2(4, font.GetAscent(fs) + 1), text, HorizontalAlignment.Left, -1, fs,
                hover ? Palette.PaperLight : Palette.Ink);
        }
    }
}
