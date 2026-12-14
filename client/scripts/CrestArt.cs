using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace IRGuild.Client;

/// <summary>A house's arms, as chosen on the new-game page (_mock_menu_newgame_house): shield, division, two field tinctures, a charge.</summary>
public sealed record CrestSpec(string Shield, string Division, string Field, string Second, string Charge, string ChargeTincture)
{
    public static readonly CrestSpec Default = new("heater", "per_pale", "azure", "argent", "cog", "sable");

    public string Encode() => string.Join(",", Shield, Division, Field, Second, Charge, ChargeTincture);

    public static CrestSpec? Decode(string? s)
    {
        var p = s?.Split(',');
        return p is { Length: 6 } ? new CrestSpec(p[0], p[1], p[2], p[3], p[4], p[5]) : null;
    }
}

/// <summary>
/// Draws a <see cref="CrestSpec"/> from graphics' crest kit (assets/dynasty/crest): the field and division are composed as one SVG
/// (clipped to the shield), the charge texture is blended on top. Results are cached by spec and size.
/// </summary>
public static class CrestArt
{
    public static readonly string[] Shields = { "heater", "english", "lozenge" };
    public static readonly string[] Divisions = { "per_pale", "chevron", "chief", "quarterly", "per_fess", "per_bend", "plain" };
    public static readonly string[] Charges = { "cog", "shuttle", "anchor", "beehive", "wheatsheaf", "ship", "stag", "anvil", "key", "tower", "star", "lion" };

    /// <summary>Heraldic tinctures in the house palette.</summary>
    public static readonly Dictionary<string, Color> Tinctures = new()
    {
        ["azure"] = Palette.Prussian, ["gules"] = Palette.Madder, ["vert"] = Palette.SapGreen, ["sable"] = Palette.Ink,
        ["argent"] = Palette.PaperLight, ["or"] = Palette.Gilt, ["purpure"] = new Color("6b4a6e"),
    };
    private static readonly string[] Colours = { "azure", "gules", "vert", "sable", "purpure" }, Metals = { "argent", "or" };

    // Shield and division outlines, copied from the kit's SVGs (viewBox 0 0 96 112).
    private static readonly Dictionary<string, string> ShieldPath = new()
    {
        ["heater"] = "M8,8 H88 V52 C88,80 70,98 48,106 C26,98 8,80 8,52 Z",
        ["english"] = "M10,8 H86 V66 A38,38 0 0 1 10,66 Z",
        ["lozenge"] = "M48,6 L88,56 L48,106 L8,56 Z",
    };
    private static readonly Dictionary<string, string> DivisionPath = new()
    {
        ["plain"] = "",
        ["per_pale"] = "M48,-4 H100 V116 H48 Z",
        ["per_fess"] = "M-4,56 H100 V116 H-4 Z",
        ["per_bend"] = "M-4,-4 H100 V116 Z",
        ["chevron"] = "M-4,52 L48,24 L100,52 V68 L48,40 L-4,68 Z",
        ["chief"] = "M-4,-4 H100 V30 H-4 Z",
        ["quarterly"] = "M48,-4 H100 V56 H48 Z M-4,56 H48 V116 H-4 Z",
    };

    private static readonly Dictionary<string, ImageTexture> Cache = new();

    public static CrestSpec Random(System.Random rng)
    {
        bool metalField = rng.Next(2) == 0;
        string a = metalField ? Metals[rng.Next(Metals.Length)] : Colours[rng.Next(Colours.Length)];
        string b = metalField ? Colours[rng.Next(Colours.Length)] : Metals[rng.Next(Metals.Length)];
        return new CrestSpec(Shields[rng.Next(Shields.Length)], Divisions[rng.Next(4)], a, b, Charges[rng.Next(6)], rng.Next(3) == 0 ? "or" : "sable");
    }

    private static string Hex(string tincture) => "#" + (Tinctures.TryGetValue(tincture, out var c) ? c : Palette.PaperLight).ToHtml(false);

    /// <summary>The shield with field, division and charge, <paramref name="px"/> pixels wide (height × 112/96).</summary>
    public static Texture2D Shield(CrestSpec s, int px = 96, Color? field = null)
    {
        string fill = field is Color paint ? "#" + paint.ToHtml(false) : Hex(s.Field);
        string key = s.Encode() + "@" + px + fill;
        if (Cache.TryGetValue(key, out var hit)) return hit;
        string shield = ShieldPath.TryGetValue(s.Shield, out var sp) ? sp : ShieldPath["heater"];
        string div = DivisionPath.TryGetValue(s.Division, out var dp) ? dp : "";
        string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 96 112\" width=\"96\" height=\"112\">"
            + $"<defs><clipPath id=\"c\"><path d=\"{shield}\"/></clipPath></defs>"
            + $"<path d=\"{shield}\" fill=\"{fill}\"/>"
            + (div.Length > 0 ? $"<path d=\"{div}\" fill=\"{Hex(s.Second)}\" clip-path=\"url(#c)\"/>" : "")
            + $"<path d=\"{shield}\" fill=\"none\" stroke=\"#2B2420\" stroke-width=\"2.4\" stroke-linejoin=\"round\"/></svg>";
        var img = new Image();
        float scale = px / 96f;
        img.LoadSvgFromString(svg, scale);
        img.Convert(Image.Format.Rgba8);
        string chargePath = $"res://assets/dynasty/crest/charges/charge_{s.Charge}.svg";
        if (ResourceLoader.Exists(chargePath) && GD.Load<Texture2D>(chargePath)?.GetImage() is { } ch)
        {
            ch.Convert(Image.Format.Rgba8);
            int cw = (int)Math.Round(px * 0.6);
            ch.Resize(cw, cw, Image.Interpolation.Lanczos);
            // The kit marks the charge's tincture in magenta (#FF00FF): repaint it, keeping the ink outline and anti-aliasing.
            var tint = Tinctures.TryGetValue(s.ChargeTincture, out var tc) ? tc : Palette.Ink;
            for (int y = 0; y < cw; y++)
                for (int x = 0; x < cw; x++)
                {
                    var c = ch.GetPixel(x, y);
                    float m = Math.Min(c.R, c.B) - c.G;
                    if (m <= 0.02f) continue;
                    var k = Math.Clamp(m, 0f, 1f);
                    var rgb = new Color(c.R, c.G, c.B).Lerp(tint, Math.Clamp(k * 1.15f, 0f, 1f));
                    ch.SetPixel(x, y, new Color(rgb.R, rgb.G, rgb.B, c.A));
                }
            int cy = (int)Math.Round((s.Shield == "lozenge" ? 56 : 50) * scale) - cw / 2;
            img.BlendRect(ch, new Rect2I(0, 0, cw, cw), new Vector2I((img.GetWidth() - cw) / 2, cy));
        }
        var tex = ImageTexture.CreateFromImage(img);
        Cache[key] = tex;
        return tex;
    }

    /// <summary>The arms with mantling behind, as on the new-game page.</summary>
    public static Control View(CrestSpec s, float width)
    {
        var box = new Control { CustomMinimumSize = new Vector2(width, width), MouseFilter = Control.MouseFilterEnum.Ignore };
        if (ResourceLoader.Exists("res://assets/dynasty/crest/mantling/mantling_pair.svg"))
        {
            var m = new TextureRect { Texture = GD.Load<Texture2D>("res://assets/dynasty/crest/mantling/mantling_pair.svg"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore };
            m.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            box.AddChild(m);
        }
        var sh = new TextureRect { Texture = Shield(s, 192), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore };
        sh.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        sh.OffsetLeft = width * 0.2f; sh.OffsetRight = -width * 0.2f; sh.OffsetTop = width * 0.08f; sh.OffsetBottom = -width * 0.06f;
        box.AddChild(sh);
        return box;
    }

    /// <summary>Surnames for "Suggest another" (period-plausible, invented; no real firms).</summary>
    public static readonly string[] Surnames =
    {
        "Ashworth", "Brindley", "Carrow", "Dunmore", "Elstob", "Fothergill", "Greaves", "Hartopp", "Ingleby", "Jessop", "Kenworthy", "Lathom",
        "Marsden", "Nuttall", "Ormerod", "Pilkington", "Quarmby", "Ridehalgh", "Shuttleworth", "Thwaite", "Underhill", "Varley", "Whitworth", "Yeadon",
    };

    public static string FormatInvariant(int n) => n.ToString(CultureInfo.InvariantCulture);
}
