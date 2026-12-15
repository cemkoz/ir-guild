using Godot;
using IRGuild.Net;

namespace IRGuild.Client;

/// <summary>Seat paints and arms are presentation only. Keep solo and AI houses on their usual marks.</summary>
public static class HouseColours
{
    public static Color Paint(string? colour) => colour switch
    {
        "madder" => new Color("A23B2C"),
        "prussian" => new Color("1F3B5A"),
        "sap" => new Color("5B7A2E"),
        "gamboge" => new Color("D9A21B"),
        "umber" => new Color("6B4A2B"),
        "viridian" => new Color("2F7A68"),
        "indigo" => new Color("3A3F7A"),
        "rose" => new Color("C2667A"),
        _ => UiTheme.Rival,
    };

    private static LobbySeat? Seat(GameSession game, string? firm)
    {
        if (game.Net is not { } peer || firm == null) return null;
        for (int i = 0; i < peer.Seats.Count; i++)
            if (peer.Seats[i].FirmId == firm) return peer.Seats[i];
        return null;
    }

    // Pre-lobby saves may lack the colour field.
    private static Color Field(LobbySeat seat) => Paint(seat.Colour ?? Wire.HouseColours[seat.Seat % Wire.HouseColours.Length]);

    public static Color? For(GameSession game, string? firm) => Seat(game, firm) is { } seat ? Field(seat) : null;
    public static Texture2D? Arms(GameSession game, string firm) => Seat(game, firm) is { } seat ? Arms(seat) : null;

    // A distinct charge per seat keeps houses legible when hues are hard to distinguish.
    public static Texture2D Arms(LobbySeat seat)
    {
        string charge = seat.Seat switch { 0 => "cog", 1 => "anchor", 2 => "beehive", _ => "star" };
        return CrestArt.Shield(new CrestSpec("heater", "plain", "argent", "argent", charge, "argent"), 96, Field(seat));
    }

    public static TextureRect Badge(LobbySeat seat, int height, bool mine) => new()
    {
        Texture = Arms(seat), CustomMinimumSize = new Vector2(height * .9f, height),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        TooltipText = seat.FirmId + (seat.Name == seat.FirmId ? "" : " · " + seat.Name)
            + (seat.Seat == 0 ? " · host" : "") + (mine ? " · you" : ""),
    };
}
