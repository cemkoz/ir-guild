using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Godot;
using IRGuild.Client.Widgets;

namespace IRGuild.Client;

/// <summary>
/// Rich, linked text (Victoria-style): game terms are coloured by kind, hover shows a tooltip (Tips), click opens
/// the Compendium entry, or for goods the trends page.
///
/// Markup, in any string passed to <see cref="Label"/>:
///   [good:cotton_yarn]          the good's name, linked     [good:cotton_yarn|yarn]   custom text
///   [town:manchester]           [term:carriage]  (glossary term, any case)          [house:&lt;firm id&gt;]
///   [act:&lt;act id&gt;]              [method:&lt;technology id&gt;]   [arts:&lt;arts id&gt;]       [pricebook:&lt;good&gt;|text]
/// Anything else is BBCode ([b], [i], [color=…]) and passes through.
///
/// Link inks and type sizes: graphics spec 2026-12-13 (thread "Design the game's visual style").
/// </summary>
public static class Rich
{
    public enum Kind { Good, Town, Term, House, Act, Method, Arts, PriceBook }

    private static readonly Regex Link = new(@"\[(good|town|term|house|act|method|arts|pricebook):([^\]|]+)(?:\|([^\]]*))?\]", RegexOptions.Compiled);

    /// <summary>Folio body size at the 1600×900 base (spec floor 17 px); Ui.Scale applies on top.</summary>
    public const int Body = 17;

    public static readonly Color ActInk = new("3A6A5D");

    public static Color Ink(Kind k) => k switch
    {
        Kind.Good or Kind.PriceBook => Palette.Prussian,
        Kind.Term => Palette.Madder,
        Kind.Town => Palette.Umber,
        Kind.Act => ActInk,
        Kind.Method or Kind.Arts => Palette.InkSoft,
        _ => Palette.Ink,
    };

    public static Kind KindOf(string key) => key.Split(':', 2)[0] switch
    {
        "good" => Kind.Good, "town" => Kind.Town, "term" => Kind.Term, "house" => Kind.House, "act" => Kind.Act,
        "method" => Kind.Method, "arts" => Kind.Arts, _ => Kind.PriceBook,
    };

    /// <summary>Resolves a link's default text (the good's or town's name) when the markup gives none.</summary>
    public static Func<string, string?>? NameOf;

    /// <summary>A rich label. <paramref name="markup"/> may hold links and BBCode. Wraps to its container's width.</summary>
    public static RichLabel Label(string markup, int size = Body, Color? color = null)
    {
        var l = new RichLabel();
        l.AddThemeFontSizeOverride("normal_font_size", Ui.Scale(size));
        l.AddThemeFontSizeOverride("bold_font_size", Ui.Scale(size));
        l.AddThemeFontSizeOverride("italics_font_size", Ui.Scale(size));
        l.AddThemeFontOverride("bold_font", Kit.Bold);
        l.AddThemeFontOverride("italics_font", Kit.Italic);
        l.AddThemeColorOverride("default_color", color ?? UiTheme.Ink);
        l.AddThemeConstantOverride("line_separation", Ui.Scale(size) * 35 / 100 - 2);
        l.SetMarkup(markup);
        return l;
    }

    /// <summary>Plain text with every known good, town and glossary term linked at its first mention.</summary>
    public static string Auto(string plain)
    {
        var dict = Terms();
        if (dict.Count == 0 || plain.Length == 0) return Escape(plain);
        var sb = new StringBuilder();
        var seen = new HashSet<string>();
        int i = 0;
        foreach (Match m in AutoRegex!.Matches(plain))
        {
            if (!dict.TryGetValue(m.Value.ToLowerInvariant(), out var key) || !seen.Add(key)) continue;
            sb.Append(Escape(plain[i..m.Index]));
            sb.Append('[').Append(key).Append('|').Append(m.Value).Append(']');
            i = m.Index + m.Length;
        }
        sb.Append(Escape(plain[i..]));
        return sb.ToString();
    }

    /// <summary>Escapes '[' so plain text can't open a BBCode tag.</summary>
    public static string Escape(string s) => s.Replace("[", "[lb]");

    // ---- Auto-link dictionary (rebuilt when the provider says the data changed) ----
    private static Dictionary<string, string>? _terms;
    private static Regex? AutoRegex;
    /// <summary>Supplies (lower-case name → link key) pairs: goods, towns, glossary terms.</summary>
    public static Func<IEnumerable<(string name, string key)>>? TermSource;

    /// <summary>The object the term list was built for (the running game); a new one rebuilds the list.</summary>
    public static Func<object?>? TermOwner;
    private static object? _termsFor;

    public static void ResetTerms() { _terms = null; AutoRegex = null; }

    private static Dictionary<string, string> Terms()
    {
        var owner = TermOwner?.Invoke();
        if (_terms != null && ReferenceEquals(owner, _termsFor)) return _terms;
        _termsFor = owner;
        _terms = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, key) in TermSource?.Invoke() ?? Array.Empty<(string, string)>())
            if (name.Length >= 3) _terms.TryAdd(name.ToLowerInvariant(), key);
        var alts = _terms.Keys.OrderByDescending(k => k.Length).Select(Regex.Escape);
        AutoRegex = new Regex(@"\b(?:" + string.Join("|", alts) + @")\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (_terms.Count == 0) AutoRegex = new Regex("(?!)");
        return _terms;
    }

    /// <summary>Appends <paramref name="markup"/> to <paramref name="l"/>: links via PushMeta, the rest as BBCode.</summary>
    internal static void Append(RichTextLabel l, string markup)
    {
        int i = 0;
        foreach (Match m in Link.Matches(markup))
        {
            if (m.Index > i) l.AppendText(markup[i..m.Index]);
            string key = m.Groups[1].Value + ":" + m.Groups[2].Value;
            string text = m.Groups[3].Success && m.Groups[3].Value != "" ? m.Groups[3].Value : NameOf?.Invoke(key) ?? m.Groups[2].Value.Replace('_', ' ');
            var kind = KindOf(key);
            var ink = Ink(kind);
            l.PushColor(ink);
            if (kind is Kind.Method or Kind.Arts) l.PushItalics();
            // A faint rule always (the spec's dotted 60% rule; Godot draws it solid), and the full-ink rule on hover.
            l.PushUnderline(new Color(ink, 0.6f));
            l.PushMeta(key, RichTextLabel.MetaUnderline.OnHover);
            l.AddText(text);
            l.Pop(); l.Pop();
            if (kind is Kind.Method or Kind.Arts) l.Pop();
            l.Pop();
            i = m.Index + m.Length;
        }
        if (i < markup.Length) l.AppendText(markup[i..]);
    }
}

/// <summary>
/// A RichTextLabel whose links open tooltips (Tips) on hover and follow on click. Depth is the tooltip level the
/// label sits in (0 = the main UI, n = inside the n-th tooltip), so links inside a tooltip open the next one.
/// </summary>
public partial class RichLabel : RichTextLabel
{
    public int Depth { get; set; }
    private string _markup = "";

    public RichLabel()
    {
        BbcodeEnabled = true;
        FitContent = true;
        ScrollActive = false;
        AutowrapMode = TextServer.AutowrapMode.WordSmart;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MetaUnderlined = true;
        SelectionEnabled = false;
        MouseFilter = MouseFilterEnum.Pass;
        MetaHoverStarted += m => Tips.HoverLink(this, m.AsString());
        MetaHoverEnded += m => Tips.LeaveLink(this, m.AsString());
        MetaClicked += m => Tips.Follow(m.AsString());
    }

    public string Markup => _markup;

    public void SetMarkup(string markup)
    {
        _markup = markup;
        Clear();
        Rich.Append(this, markup);
    }
}
