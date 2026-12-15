using Godot;
using System;
using IRGuild.Client.Widgets;

namespace IRGuild.Client;

internal static class Whistle
{
    public static readonly bool On = Array.IndexOf(OS.GetCmdlineUserArgs(), "--letterpress") < 0;
    public static readonly Color Black = new("171c1b"), Cream = new("f9efd3"), Gold = new("f6b445"), Brass = new("524634");
    public static void ButtonFace(Button tab)
    {
        if (!On) return;
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed" })
        {
            bool down = state.Contains("pressed");
            var box = UiTheme.Box(down ? Black : state == "hover" ? Palette.PaperLight : Palette.Paper, down ? Black : Brass, 0, 0, 7, 4);
            box.BorderWidthRight = 1;
            box.BorderWidthBottom = 2;
            tab.AddThemeStyleboxOverride(state, box);
            tab.AddThemeColorOverride(state == "normal" ? "font_color" : "font_" + state + "_color", down ? Cream : Palette.Ink);
        }
    }

    public static void Rule(Control area, bool bottom)
    {
        if (!On) return;
        area.Draw += () => {
            float y = bottom ? area.Size.Y - 1 : 1;
            area.DrawLine(new Vector2(0,y),new Vector2(area.Size.X,y), Black, 2);
            y += bottom ? -3 : 3;
            area.DrawLine(new Vector2(0,y),new Vector2(area.Size.X,y), Brass, 1);
        };
    }

    public static void Hatch(Control area)
    {
        area.Draw += () => {
            float w = area.Size.X, h = area.Size.Y;
            for(float x=0; x<w+h*.4f; x+=3.5f)
            {
                float y0 = Mathf.Max(0,(x-w)*2.5f), y1 = Mathf.Min(h,x*2.5f);
                if(y1>y0) area.DrawLine(new Vector2(x-.4f*y0,y0),new Vector2(x-.4f*y1,y1),new Color(Cream,.065f),.8f);
            }
        };
    }

    public static void Cover(Control stage)
    {
        var panel = new ColorRect { Color = Black, MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorRight = .358f, AnchorBottom = 1 };
        stage.AddChild(panel);
        Hatch(panel);
        var seal = new TextureRect { Texture = GD.Load<Texture2D>("res://assets/brand/icon.svg"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorTop = .042f, AnchorBottom = .135f, AnchorRight = 1 };
        panel.AddChild(seal);
        var mills = new TextureRect { Texture = GD.Load<Texture2D>("res://assets/menu/tour/first-whistle.svg"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore, AnchorLeft=.085f, AnchorTop=.848f, AnchorRight=.915f, AnchorBottom=.96f };
        panel.AddChild(mills);
        panel.Draw += () => {
            float w=panel.Size.X, h=panel.Size.Y;
            if (h<1) return;
            int size = Mathf.RoundToInt(h*.057f);
            panel.DrawString(Kit.Bold,new Vector2(0,h*.206f),"A Nation of",HorizontalAlignment.Center,w,size,Cream);
            panel.DrawString(Kit.Bold,new Vector2(0,h*.272f),"Shopkeepers",HorizontalAlignment.Center,w,size,Cream);
            panel.DrawString(Kit.Caps,new Vector2(0,h*.323f),"INDUSTRY AND DYNASTY · 1770–1914",HorizontalAlignment.Center,w,Mathf.RoundToInt(h*.016f),Gold);
            foreach (int x in new[]{1,5}) panel.DrawLine(new Vector2(w-x,0),new Vector2(w-x,h),new Color("dbbe82"),1.2f);
            foreach (int dy in new[]{0,4}) panel.DrawLine(new Vector2(w*.1f,h*.372f+dy),new Vector2(w*.90f,h*.372f+dy),new Color(Gold,.85f),1.2f);
        };
        panel.Resized += panel.QueueRedraw;
    }
}