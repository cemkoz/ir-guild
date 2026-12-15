using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using IRGuild.Client.Widgets;
using IRGuild.Sim;
using IRGuild.Sim.Commands;

namespace IRGuild.Client;

/// <summary>
/// Civic institutions (ADR-028), to the mocks Cem approved (graphics/institutions/institutions-town-mock-v3-dropdown.png,
/// institutions-found-mock.png): service gauges at the top of town card › Growth (one opens in place: what serves it, what
/// it does, what to found next), the town's institutions with patron actions, Found tiles, and the Found… sheet with the
/// name and look picker drawn by graphics' CivicArt.
/// </summary>
public partial class Main
{
    private string? _civicService = "learning";   // the open service gauge

    private static Color ServiceColour(string id) => id switch
    {
        "health" => Palette.Umber, "streets" => Palette.InkSoft, "culture" => Palette.Ochre, _ => Palette.Prussian,
    };

    private static string CivPct(long permille) => $"{permille / 10m:0.#}%";

    /// <summary>Services, institutions and Found tiles at the top of the Growth tab.</summary>
    private void CivicSection(CitySnapshot c, CivicSnapshot civ)
    {
        var g = _game!;
        _cityBody.AddChild(Kit.Label("SERVICES", Kit.Caps, 14, Palette.InkSoft));
        foreach (var s in civ.Services)
        {
            bool open = _civicService == s.Id;
            var box = new PanelContainer();
            var sb = new StyleBoxFlat { BgColor = open ? Palette.PaperLight : Palette.Paper, BorderColor = open ? Palette.Prussian : Palette.PaperDeep };
            sb.SetBorderWidthAll(open ? 2 : 1);
            sb.SetContentMarginAll(Kit.Px(10));
            box.AddThemeStyleboxOverride("panel", sb);
            var col = new VBoxContainer();
            col.AddThemeConstantOverride("separation", Kit.Px(4));
            box.AddChild(col);

            var head = new HBoxContainer();
            var name = new LinkButton { Text = s.Name + (open ? " ▾" : " ›"), Underline = LinkButton.UnderlineMode.Never };
            name.AddThemeFontOverride("font", Kit.Serif);
            name.AddThemeFontSizeOverride("font_size", Kit.Px(20));
            name.AddThemeColorOverride("font_color", Palette.Ink);
            string sid = s.Id;
            name.Pressed += () => { _civicService = open ? null : sid; Refresh(); };
            head.AddChild(name);
            head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            head.AddChild(Kit.Label(CivPct(s.CoveragePermille), Kit.Bold, 20, Palette.Ink));
            col.AddChild(head);
            col.AddChild(Gauge(s.CoveragePermille / 1000f, ServiceColour(s.Id), 8));

            if (open) ServiceDetail(c, civ, s, col);
            _cityBody.AddChild(box);
        }

        // Institutions.
        var ih = new HBoxContainer();
        ih.AddChild(Kit.Label("INSTITUTIONS", Kit.Caps, 14, Palette.InkSoft));
        ih.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        ih.AddChild(Kit.Label($"SITES {civ.SitesUsed} OF {civ.Sites}", Kit.Caps, 14, Palette.InkSoft));
        _cityBody.AddChild(new Control { CustomMinimumSize = new Vector2(0, Kit.Px(6)) });
        _cityBody.AddChild(ih);
        if (civ.Institutions.Count == 0)
            _cityBody.AddChild(Kit.Label("No institutions yet.", Kit.Serif, 17, Palette.InkSoft, true));
        foreach (var i in civ.Institutions) InstitutionRow(c, i);

        if (civ.SitesUsed < civ.Sites && civ.Found.OrderBy(o => o.Locked != null).ThenBy(o => o.Capital).FirstOrDefault() is { } first)
            _cityBody.AddChild(Ui.Button("Found an institution ›", () => ShowFoundSheet(c.Id, first)));
        else _cityBody.AddChild(Ui.Label(civ.SitesUsed >= civ.Sites ? "Every civic site is occupied." : "No institutions available to found.", 14, Palette.InkSoft, true));
        _cityBody.AddChild(Ui.Spacer(h: 8));
    }

    private static Control Gauge(float frac, Color colour, float h)
    {
        var bar = new Control { CustomMinimumSize = new Vector2(0, Kit.Px(h)) };
        bar.Draw += () =>
        {
            bar.DrawRect(new Rect2(0, 0, bar.Size.X, bar.Size.Y), Palette.PaperDeep);
            bar.DrawRect(new Rect2(0, 0, bar.Size.X * Mathf.Clamp(frac, 0, 1), bar.Size.Y), colour);
        };
        return bar;
    }

    private void ServiceDetail(CitySnapshot c, CivicSnapshot civ, ServiceSnapshot s, VBoxContainer col)
    {
        var g = _game!;
        var hd = new HBoxContainer();
        hd.AddChild(Kit.Label("WHAT SERVES IT", Kit.Caps, 14, Palette.InkSoft));
        hd.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        hd.AddChild(Kit.Label("PEOPLE SERVED", Kit.Caps, 14, Palette.InkSoft));
        col.AddChild(hd);
        long covered = s.CoveragePermille * c.Population / 1000;
        foreach (var i in civ.Institutions.Where(i => i.Service == s.Id))
            Line(i.Name + (i.Patron == g.Me ? "  ⚑" : ""), $"{Ui.Qty(i.Capacity)} × quality {CivPct(i.QualityPermille)}", i.Served);
        if (s.FundServed > 0) Line("The improvement fund", "paving, water, lighting", s.FundServed);
        long background = Math.Max(0, covered - civ.Institutions.Where(i => i.Service == s.Id).Sum(i => i.Served) - s.FundServed);
        if (background > 0) Line("Local provision", s.Id == "health" ? "dispensaries, charities" : "the vestry, subscriptions", background);
        var tot = new HBoxContainer();
        tot.AddChild(Kit.Label($"Residents served out of {Ui.Qty(c.Population)}", Kit.Serif, 17, Palette.InkSoft));
        tot.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        tot.AddChild(Kit.Label($"{Ui.Qty(covered)} · {CivPct(s.CoveragePermille)}", Kit.Bold, 17, Palette.Ink));
        col.AddChild(tot);

        col.AddChild(Kit.Label("WHAT IT DOES", Kit.Caps, 14, Palette.InkSoft));
        if (s.Id == "learning")
        {
            void Effect(string sentence) => col.AddChild(Kit.Label(sentence, Kit.Serif, 18, Palette.Ink, true));
            if (civ.WageFactorPermille != 1000)
                Effect($"The mechanics’ institute cuts local wage bills by {CivPct(1000 - civ.WageFactorPermille)}.");
            if (civ.RetrofitFactorPermille != 1000)
                Effect($"The university college cuts re-equipment costs by {CivPct(1000 - civ.RetrofitFactorPermille)}.");
            if (civ.LearnFactorPermille != 1000)
                Effect($"Local families learn their trade {civ.LearnFactorPermille / 1000m:0.###} times as fast with the university college.");
        }
        col.AddChild(Kit.Label(s.Id == "health"
            ? "Share of people drawn by the works who stay here"
            : "Attraction to residents", Kit.Serif, 17, Palette.Ink, true));
        float lo = s.EffectMinPermille, hi = Math.Max(s.EffectMaxPermille, s.EffectMinPermille + 1);
        float at = (s.EffectPermille - lo) / (hi - lo);
        var scale = new Control { CustomMinimumSize = new Vector2(0, Kit.Px(44)) };
        scale.Draw += () =>
        {
            float w = scale.Size.X, y = Kit.Px(20);
            scale.DrawRect(new Rect2(0, y, w, Kit.Px(6)), Palette.PaperDeep);
            scale.DrawRect(new Rect2(0, y, w * Mathf.Clamp(at, 0, 1), Kit.Px(6)), new Color(ServiceColour(s.Id), 0.45f));
            float x = w * Mathf.Clamp(at, 0, 1);
            scale.DrawLine(new Vector2(x, y - Kit.Px(6)), new Vector2(x, y + Kit.Px(12)), Palette.Ink, 2);
            var f = Kit.Bold; int fs = Kit.Px(14);
            string now = Times(s.EffectPermille);
            float tw = f.GetStringSize(now, HorizontalAlignment.Left, -1, fs).X;
            scale.DrawString(f, new Vector2(Mathf.Clamp(x - tw / 2, 0, w - tw), y - Kit.Px(8)), now, HorizontalAlignment.Left, -1, fs, Palette.Ink);
            var fi = Kit.Italic; int fs2 = Kit.Px(15);
            scale.DrawString(fi, new Vector2(0, y + Kit.Px(22)), Times(s.EffectMinPermille) + " none", HorizontalAlignment.Left, -1, fs2, Palette.InkSoft);
            string r = Times(s.EffectMaxPermille) + " all";
            scale.DrawString(fi, new Vector2(w - fi.GetStringSize(r, HorizontalAlignment.Left, -1, fs2).X, y + Kit.Px(22)), r, HorizontalAlignment.Left, -1, fs2, Palette.InkSoft);
        };
        col.AddChild(scale);

        // The cheapest thing you could found for it.
        var next = civ.Found.Where(o => o.Service == s.Id && o.Locked == null).OrderBy(o => o.Capital).FirstOrDefault();
        if (next != null && civ.SitesUsed < civ.Sites && s.CoveragePermille < 1000)
        {
            long more = Math.Min(next.Capacity, Math.Max(0, c.Population - covered));
            long newCov = c.Population > 0 ? Math.Min(1000, (covered + more) * 1000 / c.Population) : 1000;
            long newEff = (long)(s.EffectMinPermille + (s.EffectMaxPermille - s.EffectMinPermille) * newCov / 1000.0);
            var tip = new PanelContainer();
            var tsb = new StyleBoxFlat { BgColor = new Color("F6EBC8"), BorderColor = Palette.Ochre, BorderWidthLeft = 3 };
            tsb.SetContentMarginAll(Kit.Px(8));
            tip.AddThemeStyleboxOverride("panel", tsb);
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", Kit.Px(10));
            var txt = Kit.Label($"{("aeiouAEIOU".Contains(next.Name[0]) ? "An" : "A")} {next.Name.ToLowerInvariant()} would serve {Ui.Qty(more)} more: {s.Name} {CivPct(newCov)}, {(s.Id == "health" ? "works keep" : "pull")} {Times(newEff)}.",
                Kit.Serif, 17, Palette.Ink, true);
            txt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(txt);
            string city = c.Id;
            row.AddChild(Ui.Button($"Found… {Ui.Money(next.Capital)}", () => ShowFoundSheet(city, next)));
            tip.AddChild(row);
            col.AddChild(tip);
        }

        void Line(string who, string how, long n)
        {
            var r = new HBoxContainer();
            r.AddThemeConstantOverride("separation", Kit.Px(8));
            var a = Kit.Label(who, Kit.Serif, 18, Palette.Ink);
            a.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            a.ClipText = true;
            r.AddChild(a);
            r.AddChild(Kit.Label(how, Kit.Italic, 16, Palette.InkSoft));
            var v = Kit.Label(Ui.Qty(n), Kit.Bold, 18, Palette.Ink);
            v.CustomMinimumSize = new Vector2(Kit.Px(70), 0);
            v.HorizontalAlignment = HorizontalAlignment.Right;
            r.AddChild(v);
            col.AddChild(r);
        }
    }

    private static string CivicPatron(GameSession game, InstitutionSnapshot i) =>
        i.Patron == null ? "Public subscription" : i.Patron == game.Me ? "Your house"
            : game.Snap.Firms.FirstOrDefault(f => f.Id == i.Patron)?.Name ?? i.Patron;

    private void InstitutionRow(CitySnapshot c, InstitutionSnapshot i)
    {
        var g = _game!;
        var row = Ui.Row();
        row.AddChild(new CivicElevation { Look = new CivicLook(i.Style, i.Material, i.Ornament),
            CustomMinimumSize = new Vector2(58, 48), MouseFilter = MouseFilterEnum.Ignore });
        var text = Ui.Column(1);
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        text.AddChild(Kit.Label(i.Name, Kit.Bold, 19, Palette.Ink, true));
        text.AddChild(Kit.Label($"{CivicPatron(g, i)} · {i.Founded}", Kit.Sans, 15, Palette.InkSoft, true));
        row.AddChild(text);
        if (i.Patron != null && HouseColours.Arms(g, i.Patron) is { } arms)
            row.AddChild(new TextureRect { Texture = arms, CustomMinimumSize = new Vector2(28, 32),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
        else if (i.Patron == g.Me) row.AddChild(Kit.Label("⚑", Kit.Bold, 20, Palette.Madder));
        int filled = (int)Math.Round(i.QualityPermille / 200.0);
        var pips = new Control { CustomMinimumSize = new Vector2(76, 16), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        pips.Draw += () =>
        {
            for (int k = 0; k < 5; k++)
            {
                float x = 7 + k * 15;
                var diamond = new[] { new Vector2(x, 2), new Vector2(x + 6, 8), new Vector2(x, 14), new Vector2(x - 6, 8) };
                if (k < filled) pips.DrawColoredPolygon(diamond, Palette.Ochre);
                else pips.DrawPolyline(diamond.Append(diamond[0]).ToArray(), Palette.InkSoft, 1);
            }
        };
        row.AddChild(pips);
        row.AddChild(Kit.Label("›", Kit.Bold, 21, Palette.InkSoft));

        var action = new Button { Flat = true, TooltipText = $"{i.Name} · Quality {CivPct(i.QualityPermille)}" +
            (i.Funded ? "" : " · Unpaid last month, quality falling"), MouseDefaultCursorShape = CursorShape.PointingHand };
        row.MouseFilter = MouseFilterEnum.Ignore;
        foreach (Control child in row.GetChildren()) child.MouseFilter = MouseFilterEnum.Ignore;
        foreach (Control child in text.GetChildren()) child.MouseFilter = MouseFilterEnum.Ignore;
        row.SetAnchorsPreset(LayoutPreset.FullRect);
        action.AddChild(row);
        void Resize() => action.CustomMinimumSize = new Vector2(0, row.GetCombinedMinimumSize().Y);
        row.MinimumSizeChanged += Resize;
        Resize();
        action.Pressed += () => ShowInstitution(c.Id, i.Id);
        _cityBody.AddChild(action);
    }

    private void OnCivicClicked(int index)
    {
        if (_game == null || _overlay != null) return;
        var cityId = _cityView.City;
        var civic = _game.CitySnap(cityId).Growth?.Civic;
        if (civic == null || index < 0 || index >= civic.Sites) return;
        _townTab = "growth";
        SelectCity(cityId);
        var institution = civic.Institutions.Where(i => i.Patron != null).OrderBy(i => i.Id).ElementAtOrDefault(index);
        if (institution != null) ShowInstitution(cityId, institution.Id);
        else if (civic.Found.OrderBy(o => o.Locked != null).ThenBy(o => o.Capital).FirstOrDefault() is { } option)
            ShowFoundSheet(cityId, option);
    }
}
