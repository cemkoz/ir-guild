using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;

namespace IRGuild.Client;

public partial class MapView
{
    // Control points in the national engraving’s 1600 × 2000 coordinate system.
    private static readonly Dictionary<(string,string),Vector2[]> Bends = new()
    {
        [("sheffield","london")] = new Vector2[]{new(1009,1301),new(1022,1294),new(1037,1283),new(1052,1279),new(1067,1272),new(1075,1267),new(1093,1264),new(1112,1267),new(1128,1275),new(1144,1290),new(1159,1305),new(1172,1327),new(1185,1355),new(1201,1367),new(1221,1376),new(1256,1381),new(1291,1388),new(1309,1417),new(1311,1456),new(1308,1493),new(1293,1524),new(1271,1554),new(1250,1598),new(1227,1614),new(1198,1625),new(1167,1631),new(1143,1623)},
        [("liverpool","manchester")] = new Vector2[]{new(863,1317),new(868,1315),new(874,1316),new(880,1319),new(891,1314),new(896,1314),new(902,1309),new(908,1307)},
        [("manchester","sheffield")] = new Vector2[]{new(933,1302),new(937,1305),new(944,1303),new(952,1305),new(962,1310),new(974,1310),new(982,1315)},
        [("manchester","birmingham")] = new Vector2[]{new(919,1314),new(911,1328),new(914,1340),new(909,1353),new(910,1360),new(916,1371),new(919,1391),new(931,1412),new(931,1427),new(941,1448)},
        [("newcastle","sheffield")] = new Vector2[]{new(976,1076),new(983,1089),new(978,1112),new(989,1130),new(989,1151),new(978,1175),new(975,1194),new(979,1213),new(977,1232),new(987,1245),new(984,1265),new(989,1278),new(987,1292)},
        [("liverpool","birmingham")] = new Vector2[]{new(859,1323),new(868,1342),new(863,1354),new(865,1363),new(876,1373),new(883,1389),new(902,1411),new(910,1431),new(927,1443),new(934,1454)},
        [("birmingham","sheffield")] = new Vector2[]{new(960,1440),new(964,1433),new(962,1423),new(973,1410),new(976,1399),new(987,1390),new(989,1372),new(994,1361),new(991,1344)},
        [("manchester","london")] = new Vector2[]{new(929,1310),new(931,1327),new(941,1343),new(943,1357),new(954,1371),new(961,1374),new(969,1386),new(985,1392),new(1001,1413),new(1013,1421),new(1019,1435),new(1017,1452),new(1025,1463),new(1033,1484),new(1047,1498),new(1053,1512),new(1064,1522),new(1069,1541),new(1080,1550),new(1084,1564),new(1101,1586),new(1110,1610)},
        [("birmingham","london")] = new Vector2[]{new(972,1473),new(982,1485),new(997,1492),new(1009,1508),new(1013,1521),new(1028,1531),new(1040,1556),new(1058,1565),new(1065,1582),new(1098,1602)}
    };
    private static Vector2[] RoundCorners(Vector2[] p)
    {
        for (int n=0;n<2 && p.Length>2;n++) {
            var pts=new List<Vector2>{p[0]};
            for(int i=1;i<p.Length;i++) {
                pts.Add(p[i-1].Lerp(p[i],.23f));
                pts.Add(p[i-1].Lerp(p[i],.77f));
            }
            pts.Add(p[^1]);p=pts.ToArray();
        }
        return p;
    }
    // These are projected screen coordinates. Invalidate on every redraw so
    // zoom, pan and a new rail connection affect routes and moving cargo together.
    private readonly Dictionary<(string, string), Vector2[]> _courses = new();
    private readonly List<(Vector2 point, string good)> _cargo = new();
    private readonly List<Rect2> _reserved = new();

    private Vector2[] Course(string a, string b)
    {
        if (_courses.TryGetValue((a, b), out var path)) return path;
        if (_courses.TryGetValue((b, a), out var reverse)) return _courses[(a, b)] = reverse.Reverse().ToArray();
        var link = _game!.Snap.Links?.FirstOrDefault(l =>
            (l.CityA == a && l.CityB == b) || (l.CityA == b && l.CityB == a));
        if (link?.Mode == "rail") path = new[] { CityPos(a), CityPos(b) };
        else if (Bends.TryGetValue((a, b), out var p))
            path = RoundCorners(p.Select(ToScreen).Prepend(CityPos(a)).Append(CityPos(b)).ToArray());
        else if (Bends.TryGetValue((b, a), out var q))
            path = RoundCorners(q.Reverse().Select(ToScreen).Prepend(CityPos(a)).Append(CityPos(b)).ToArray());
        else path = RoundCorners(LanePoints(a, b));
        return _courses[(a, b)] = path;
    }

    private void DrawHouseRoute(string[] towns, string good)
    {
        if (towns.Length < 2) return;
        var line = new List<Vector2> { CityPos(towns[0]) };
        for (int i = 1; i < towns.Length; i++)
            line.AddRange(Course(towns[i-1], towns[i]).Skip(1));
        var path = line.ToArray();
        DrawPolyline(path, new Color("1d3040", .88f), 7.4f, true);
        DrawPolyline(path, new Color("976927", .92f), 5, true);
        DrawPolyline(path, new Color("ffcf76"), 3.2f, true);
        var pt = AlongPath(line, .5f);
        var dir = (AlongPath(line, .52f) - AlongPath(line, .48f)).Normalized();
        var n = dir.Orthogonal();
        if (dir.LengthSquared() > .5f)
            DrawColoredPolygon(new[]{pt+8*dir, pt-7*dir+n*6, pt-4*dir, pt-7*dir-n*6}, Palette.Prussian);
        if (Lens == 2) _cargo.Add((pt, good));
    }

    private void DrawCargoMarks()
    {
        var safe = new Rect2(12, 74, Area.X - 24, Area.Y - 124);
        foreach (var (pt, good) in _cargo)
        {
            var name = _game!.Good(good).Name;
            int fs = Ui.Scale(13);
            float width = Mathf.Max(50, Kit.Italic.GetStringSize(name, HorizontalAlignment.Left, -1, fs).X+8);
            foreach (var offset in new Vector2[] { new(-14,62), new(-49,36), new(49,36), new(0,-65), new(76,-26), new(-76,-26), new(-10,100), new(10,-100) })
            {
                var pos = pt + offset;
                var box = new Rect2(pos-new Vector2(width/2,23), new Vector2(width,52+fs));
                if (!safe.Encloses(box) || _reserved.Any(r => r.Intersects(box))) continue;
                _reserved.Add(box);
                DrawLine(pt, pos, Palette.Umber, 1.2f, true);
                DrawCircle(pos, 20, Palette.PaperLight);
                DrawArc(pos, 20, 0, Mathf.Tau, 48, Palette.Prussian, 1.6f, true);
                Kit.Picture(this, Kit.GoodIcon(good), new Rect2(pos-Vector2.One*16, Vector2.One*32));
                var at = pos+new Vector2(-width/2, 24+fs);
                DrawStringOutline(Kit.Italic, at, name, HorizontalAlignment.Center, width, fs, 5, Palette.PaperLight);
                DrawString(Kit.Italic, at, name, HorizontalAlignment.Center, width, fs, Palette.Ink);
                break;
            }
        }
    }

    private void NameWater(string text,Vector2 world,float a)
    {
        var pos=ToScreen(world);
        var f=Kit.Italic;
        int fs=Ui.Scale(14);
        float width=f.GetStringSize(text,HorizontalAlignment.Left,-1,fs).X;
        if(pos.X<width/2+12||pos.X>Area.X-width/2-12||pos.Y<90||pos.Y>Area.Y-70)return;
        DrawSetTransform(pos,a);
        DrawString(f,new Vector2(-width/2,0),text,HorizontalAlignment.Left,-1,fs,new Color("f1e3c1",.84f));
        DrawSetTransform(Vector2.Zero);
    }
    private void Water()
    {
        NameWater("I r i s h   S e a",new Vector2(737,1229),-.18f);
        NameWater("N o r t h   S e a",new Vector2(1110,1099),.09f);
        // Artistic river strokes in the engraving, separate from the transport network.
        void Stream(params Vector2[] p) {
            var v=RoundCorners(p.Select(ToScreen).ToArray());
            DrawPolyline(v,new Color("f1dfba",.65f),4f,true);
            DrawPolyline(v,new Color("305469",.9f),1.8f,true);
        }
        Stream(new(954,1584),new(972,1582),new(986,1587),new(994,1583),new(1002,1594),new(1010,1601),new(1006,1611),new(1015,1617),new(1024,1628),new(1036,1630),new(1046,1638),new(1062,1632),new(1073,1638),new(1090,1624),new(1099,1622),new(1104,1628),new(1112,1625),new(1123,1626),new(1144,1622),new(1151,1626),new(1164,1620),new(1180,1625),new(1198,1623));
        Stream(new(933,1375),new(941,1387),new(944,1401),new(961,1405),new(967,1411),new(981,1409),new(987,1398),new(999,1399),new(1007,1392),new(1023,1390),new(1035,1378),new(1046,1359),new(1045,1340),new(1053,1325),new(1050,1314),new(1056,1302));
        Stream(new(989,1194),new(994,1211),new(1004,1226),new(1006,1246),new(1015,1258),new(1016,1271),new(1024,1277),new(1027,1290),new(1039,1298),new(1051,1298),new(1064,1304),new(1078,1302),new(1099,1300),new(1110,1290));
    }
}
