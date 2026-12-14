// Generated from palette.json. Edit palette.json and regenerate; do not hand-edit values.
using Godot;

namespace IRGuild.Client;

/// <summary>Palette tokens (docs/art/ui-style-guide.md, art-direction.md section 3).</summary>
public static class Palette
{
    public static readonly Color Paper = Whistle.On ? new Color("ECE1C6") : new Color(0xEFE6D2FFu); // #EFE6D2
    public static readonly Color PaperLight = Whistle.On ? new Color("F6EDD6") : new Color(0xF7F1E3FFu); // #F7F1E3
    public static readonly Color PaperDeep = Whistle.On ? new Color("D6C6A4") : new Color(0xE2D5B8FFu); // #E2D5B8
    public static readonly Color PaperEdge = Whistle.On ? new Color("B2A180") : new Color(0xC9B892FFu); // #C9B892
    public static readonly Color Ink = Whistle.On ? new Color("1F1C17") : new Color(0x2B2420FFu); // #2B2420
    public static readonly Color InkSoft = Whistle.On ? new Color("504738") : new Color(0x5A4E44FFu); // #5A4E44
    public static readonly Color InkFaint = Whistle.On ? new Color("76684D") : new Color(0x8C7E6EFFu); // #8C7E6E
    public static readonly Color Prussian = Whistle.On ? new Color("174253") : new Color(0x2F4F6FFFu); // #2F4F6F
    public static readonly Color Sea = new Color(0xB7C6C4FFu); // #B7C6C4
    public static readonly Color Verdigris = new Color(0x4F8A7BFFu); // #4F8A7B
    public static readonly Color SapGreen = new Color(0x6F7F3FFFu); // #6F7F3F
    public static readonly Color Land = new Color(0xDCD0ACFFu); // #DCD0AC
    public static readonly Color Ochre = new Color(0xC3913AFFu); // #C3913A
    public static readonly Color Gamboge = new Color(0xD9A936FFu); // #D9A936
    public static readonly Color Vermilion = new Color(0xB5432FFFu); // #B5432F
    public static readonly Color Madder = new Color(0x8E2F3AFFu); // #8E2F3A
    public static readonly Color Umber = new Color(0x7A5434FFu); // #7A5434
    public static readonly Color Soot = new Color(0x4A4440FFu); // #4A4440
    public static readonly Color Gilt = new Color(0xB08D3CFFu); // #B08D3C
    public static readonly Color ProfitText = Whistle.On ? new Color("155638") : new Color(0x346454FFu); // #346454
    public static readonly Color LossText = Whistle.On ? new Color("9A2714") : new Color(0x9E3826FFu); // #9E3826

    // Semantic aliases
    public static readonly Color Text = Ink;
    public static readonly Color TextSecondary = InkSoft;
    public static readonly Color TextDisabled = InkFaint;
    public static readonly Color Profit = Verdigris;
    public static readonly Color Loss = Vermilion;
    public static readonly Color Warning = Gamboge;
    public static readonly Color Selection = Prussian;
    public static readonly Color Money = Gilt;
    public static readonly Color PlayerDefault = Madder;
}
