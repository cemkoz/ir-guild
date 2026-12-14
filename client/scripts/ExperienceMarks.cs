using System;
using Godot;

namespace IRGuild.Client;

public partial class Main
{
    private static Control TierMark(int tier)
    {
        var mark = Ui.Label(tier switch { 3 => "III", 2 => "II", _ => "I" }, 13);
        mark.HorizontalAlignment = HorizontalAlignment.Center;
        mark.VerticalAlignment = VerticalAlignment.Center;
        mark.CustomMinimumSize = new Vector2(33, 28);
        mark.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        mark.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        mark.MouseFilter = MouseFilterEnum.Pass;
        mark.TooltipText = tier switch { 3 => "III · Great works", 2 => "II · Works", _ => "I · Workshop and pit" };
        mark.AddThemeStyleboxOverride("normal", UiTheme.Box(Palette.PaperLight, Palette.Umber, 1, 0, 2, 0));
        if (tier == 3) mark.Draw += () => mark.DrawRect(new Rect2(3, 3, mark.Size.X - 6, mark.Size.Y - 6), Palette.Umber, false);
        return mark;
    }

    /// <summary>Own knowledge in ink, related experience in stripes. A capped marker shows the practice limit.</summary>
    private Control KnowBar(long own, long spill, long maximum = 1000, long ceiling = 0)
    {
        var bar = new Control
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(70, 19), MouseFilter = MouseFilterEnum.Pass
        };
        var rules = _game!.Data.Dynasty!;
        long second = IRGuild.Sim.Dynasty.Experience.Threshold(rules, 2).MulRound(1000);
        long top = IRGuild.Sim.Dynasty.Experience.Threshold(rules, 3).MulRound(1000);
        bar.Draw += () =>
        {
            float At(long amount) => MathF.Round((bar.Size.X - 2) * Math.Clamp(amount / (float)Math.Max(1, maximum), 0, 1)) + 1;
            float start = At(own), end = At(own + spill);
            bar.DrawRect(new Rect2(0, 4, bar.Size.X, 11), Palette.PaperDeep);
            if (start > 1) bar.DrawRect(new Rect2(1, 4, start - 1, 11), Palette.Prussian);
            if (end > start)
            {
                bar.DrawRect(new Rect2(start, 4, end - start, 11), new Color("b6c8bf"));
                for (float x = start - 8; x < end; x += 5)
                {
                    float a = Math.Max(x, start), b = Math.Min(x + 8, end);
                    bar.DrawLine(new(a, 14 - (a - x)), new(b, 14 - (b - x)), Palette.Prussian, 1, true);
                }
            }
            bar.DrawRect(new Rect2(0, 4, bar.Size.X, 11), Palette.PaperEdge, false);
            if (second <= maximum) bar.DrawLine(new(At(second), 1), new(At(second), 18), Palette.Ink, 1.5f);
            if (top <= maximum) bar.DrawLine(new(At(top), 1), new(At(top), 18), Palette.Ink, 1.5f);
            if (ceiling > 0 && ceiling <= maximum)
            {
                var x = Math.Clamp(At(ceiling), 5, bar.Size.X - 5);
                bar.DrawRect(new Rect2(x - 4, 3, 8, 13), Palette.PaperLight);
                for (int y = 5; y <= 15; y += 3)
                    bar.DrawLine(new(x - 4, y + 1), new(x + 4, y - 2), Palette.Umber, 1, true);
                bar.DrawColoredPolygon(new Vector2[] { new(x - 5, 0), new(x + 5, 0), new(x, 6) }, Palette.Umber);
            }
        };
        return bar;
    }
}
