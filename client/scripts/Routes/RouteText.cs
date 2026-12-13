using System.Text.RegularExpressions;
using Godot;

namespace IRGuild.Client.Routes;

/// <summary>
/// Text for the route planner, written in the shared hover-term markup ([good:id|text], [town:id], [term:key]).
/// Until the shared component (client/scripts/RichText, Rich.Label) is on main this renders plain labels; the swap is
/// this one method.
/// </summary>
public static class RouteText
{
    private static readonly Regex Tag = new(@"\[(good|town|term|house|act|method):([^\]|]+)(?:\|([^\]]+))?\]", RegexOptions.Compiled);

    public static Control Label(GameSession g, string markup, int size = 15, Color? color = null, bool wrap = false) =>
        Ui.Label(Plain(g, markup), size, color, wrap);

    public static string Plain(GameSession g, string markup) => Tag.Replace(markup, m =>
        m.Groups[3].Success ? m.Groups[3].Value : m.Groups[1].Value switch
        {
            "good" => g.Good(m.Groups[2].Value).Name,
            "town" => g.City(m.Groups[2].Value).Name,
            _ => m.Groups[2].Value,
        });
}
