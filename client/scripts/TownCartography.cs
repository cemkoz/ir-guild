using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim;
using System.Collections.Generic;
using System.Linq;

namespace IRGuild.Client;

public partial class CityView
{
    private bool FitsPreview(string kind)
    {
        if (_game == null || _previewType == null || _previewPlot == null) return false;
        var type = _game.Data.BuildingTypes.FirstOrDefault(t => t.Id == _previewType);
        return type != null && type.FitsPlot(kind);
    }

    private void DrawWorksMarks(Font font, CitySnapshot snap)
    {
        if (ShowCivicSites) return;
        var reserved = new List<Rect2>();
        foreach (var plot in snap.Plots)
            if (plot.Building != null && _anchor.TryGetValue(plot.Id, out var a))
                reserved.Add(ToScreen(new Rect2(a.anchor - new Vector2(64, 84)*a.scale, new Vector2(128,84)*a.scale)));
        foreach (var point in _civicSites.Take(snap.Growth?.Civic?.SitesUsed ?? 0))
            reserved.Add(ToScreen(CivicBounds(point)));
        var safe = new Rect2(10, 78, Area.X-20, Area.Y-90);
        foreach (var plot in snap.Plots)
        {
            if (plot.Building is not long id || !_anchor.TryGetValue(plot.Id, out var a)) continue;
            var b = _game!.Snap.Buildings.FirstOrDefault(x => x.Id == id);
            if (b == null || b.Firm != _game.Me) continue;
            var center = ToScreen(a.anchor);
            float scale = Xf().s * a.scale;
            var corners = new Rect2(center - new Vector2(69*scale, 59*scale), new Vector2(138*scale, 68*scale));
            foreach (var x in new[]{-1,1}) foreach (var y in new[]{-1,1})
            {
                var c = corners.GetCenter() + new Vector2(x,y)*corners.Size*.5f;
                var line = new[]{c-new Vector2(10*x,0), c, c-new Vector2(0,9*y)};
                DrawPolyline(line, Palette.PaperLight, 5, true);
                DrawPolyline(line, Palette.Prussian, 2.5f, true);
            }
            if (_previewPlot != null || _hover == plot.Id) continue;
            var title = _game.Data.BuildingTypes[_game.Data.BuildingTypeIndex(b.Type)].Name;
            var detail = b.StaffPercent < 100 ? $"{b.StaffPercent}% staffed" : "";
            float height = detail.Length == 0 ? 30 : 49;
            float width = Mathf.Max(Kit.Bold.GetStringSize(title, HorizontalAlignment.Left,-1,18).X,
                font.GetStringSize(detail, HorizontalAlignment.Left,-1,15).X) + 30;
            var stem = center + new Vector2(0,-84*scale-32);
            var plate = new Rect2(stem-new Vector2(width/2,height), new Vector2(width,height));
            if (!safe.Encloses(plate) || reserved.Any(r => r.Intersects(plate))) continue;
            reserved.Add(plate.Grow(4));
            DrawRect(plate, Whistle.On ? Whistle.Black : new Color("142f43"));
            DrawRect(plate, new Color("ddb775"), false, 1.8f);
            DrawLine(stem, stem+new Vector2(0,17), Palette.Prussian, 1.5f, true);
            DrawString(Kit.Bold, plate.Position+new Vector2(0,20), title, HorizontalAlignment.Center, width,18,Whistle.On ? Whistle.Gold : new Color("ffe4aa"));
            if (detail.Length > 0)
                DrawString(font, plate.Position+new Vector2(0,39), detail, HorizontalAlignment.Center, width,15,Palette.PaperLight);
        }
        PlotStrip(font, snap);
    }
    private void PlotStrip(Font font, CitySnapshot snap)
    {
        var kinds = new[] { "town", "riverside", "wharf", "field", "pithead" };
        string[] names = {"Street", "Riverside", "Wharf", "Field", "Pit-head"};
        var totals=kinds.Select(k=>snap.Plots.Count(p=>p.Kind==k && p.Building==null)).ToArray();
        int fs=Ui.Scale(13);
        float start=Area.X-18;
        var positions=new List<(Vector2 c,string st,string k,bool bold)>();
        for(int i=4;i>=0;i--){
            var st=names[i]+"  "+totals[i];
            float w=font.GetStringSize(st,HorizontalAlignment.Left,-1,fs).X+53;
            start-=w;
            positions.Add((new Vector2(start+20,43),st,kinds[i],FitsPreview(kinds[i])));
        }
        var bar=new Rect2(start-8,18,Area.X-start-7,50);
        if (bar.Position.X < _townPlate.GetRect().End.X + 10) { DrawPlotKey(font, snap); return; }
        DrawRect(bar,new Color("e5d1a7"));
        DrawRect(bar,Palette.Ink,false,1.25f);
        DrawRect(bar.Grow(-4),Palette.PaperEdge,false,1);
        foreach(var p in positions)
        {
            DrawKindBadge(p.c,12,p.k,false);
            DrawString(p.bold ? Kit.Bold:font,p.c+new Vector2(18,5),p.st,HorizontalAlignment.Left,-1,fs,p.bold?Palette.Prussian:Palette.Ink);
        }
    }
}
