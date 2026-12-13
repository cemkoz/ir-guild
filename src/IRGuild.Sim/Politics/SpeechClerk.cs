using IRGuild.Sim.Data;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Politics;

/// <summary>
/// The clerk of the House: turns a free-text speech into closed-list <see cref="SpeechLabels"/> with a phrase lexicon
/// (data/game/politics.json → speech). No model, no network: the same text and world give the same labels on every
/// machine. Scoring stays in <see cref="Persuasion"/>; the clerk only reports what the speech does.
/// <para>A test case (Cem, 2026-12-13): free text without an LLM. Known limits: no negation of appeals ("I do not
/// address the landed interest" still addresses them), digits only for figures, no threat claims.</para>
/// </summary>
public static class SpeechClerk
{
    public const int MaxChars = 2000;

    /// <summary>Label a speech against a running game (what clients and the multiplayer host call).</summary>
    public static SpeechLabels Label(Simulation sim, string actId, string text, SpeechLabels? menu = null) =>
        Label(sim.Data, sim.State, actId, text, menu);

    /// <summary>
    /// Label <paramref name="text"/> for a debate on <paramref name="actId"/>. Where the text names no faction or no line of
    /// argument, the <paramref name="menu"/> choice for that part is used instead (ambiguous text falls back to the menus).
    /// </summary>
    internal static SpeechLabels Label(GameData data, WorldState s, string actId, string text, SpeechLabels? menu = null)
    {
        var p = data.Politics;
        var lex = p.Speech;
        if (text.Length > MaxChars) text = text[..MaxChars];
        if (lex is null || text.Trim().Length == 0) return menu ?? SpeechLabels.Empty;
        int year = s.Year(data);
        var words = Tokenise(text);

        // Addressees: every faction whose phrases occur, in data order.
        var addressees = new List<string>();
        foreach (var f in p.Factions)
            if (lex.Addressees.TryGetValue(f.Id, out var ph) && Count(words, ph) > 0) addressees.Add(f.Id);

        // Frames: the MaxFrames most-used lines of argument (ties in data order). Frames not yet available still count, so
        // Persuasion marks them as anachronisms.
        var hits = new List<(int Hits, int Index)>();
        foreach (var fr in p.Frames)
            if (lex.Frames.TryGetValue(fr.Id, out var ph) && Count(words, ph) is var n && n > 0) hits.Add((n, fr.Index));
        hits.Sort((a, b) => a.Hits != b.Hits ? b.Hits.CompareTo(a.Hits) : a.Index.CompareTo(b.Index));
        var frames = new List<string>();
        for (int i = 0; i < hits.Count && i < lex.MaxFrames; i++) frames.Add(p.Frames[hits[i].Index].Id);

        var flags = new List<string>();
        if (Count(words, lex.Manipulation) > 0) flags.Add("manipulation");
        foreach (var a in lex.Anachronisms)
            if (a.FromYear > year && Count(words, new List<string> { a.Phrase }) > 0) { flags.Add("anachronism"); break; }

        var claims = Claims(data, s, lex, actId, text);
        if (addressees.Count == 0 && frames.Count == 0 && claims.Count == 0 && !flags.Contains("manipulation")) flags.Add("off_topic");

        if (menu != null)
        {
            if (addressees.Count == 0) addressees.AddRange(menu.Addressees);
            if (frames.Count == 0) frames.AddRange(menu.Frames);
            if (claims.Count == 0) claims.AddRange(menu.Claims);
            if (addressees.Count > 0 || frames.Count > 0) flags.Remove("off_topic");
        }
        return new SpeechLabels(addressees.ToArray(), frames.ToArray(), claims.ToArray(), flags.ToArray());
    }

    // ── text ──

    /// <summary>Lowercase words; digits with thousands commas joined; "£" and "%" are words of their own.</summary>
    internal static List<string> Tokenise(string text)
    {
        var w = new List<string>();
        var cur = new System.Text.StringBuilder();
        void Flush() { if (cur.Length > 0) { w.Add(cur.ToString()); cur.Clear(); } }
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == ',' && cur.Length > 0 && IsDigit(cur[cur.Length - 1]) && i + 1 < text.Length && IsDigit(text[i + 1])) continue;
            if (c is >= 'A' and <= 'Z') c = (char)(c + 32);
            bool letter = c is >= 'a' and <= 'z' || IsDigit(c) || c == '\'';
            if (letter && cur.Length > 0 && IsDigit(cur[cur.Length - 1]) != IsDigit(c) && c != '\'') Flush(); // "6d" → "6", "d"
            if (letter) { if (c != '\'') cur.Append(c); continue; }
            Flush();
            if (c is '£' or '%') w.Add(c.ToString());
            else if (c is '.' or '!' or '?' or ';' && !(c == '.' && i + 1 < text.Length && IsDigit(text[i + 1]))) w.Add(".");
        }
        Flush();
        return w;
    }

    private static bool IsDigit(char c) => c is >= '0' and <= '9';

    /// <summary>Occurrences of any phrase in the word list (phrases are space-separated words; "stem*" matches by prefix).</summary>
    internal static int Count(List<string> words, IEnumerable<string> phrases)
    {
        int n = 0;
        foreach (var phrase in phrases)
        {
            var pw = phrase.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (pw.Length == 0) continue;
            for (int i = 0; i + pw.Length <= words.Count; i++)
            {
                bool ok = true;
                for (int j = 0; j < pw.Length && ok; j++) ok = WordMatches(words[i + j], pw[j]);
                if (ok) n++;
            }
        }
        return n;
    }

    private static bool WordMatches(string word, string pat) =>
        pat.EndsWith('*') ? word.StartsWith(pat[..^1], StringComparison.Ordinal) : string.Equals(word, pat, StringComparison.Ordinal);

    // ── claims ──

    private static List<Claim> Claims(GameData data, WorldState s, SpeechLexiconFile lex, string actId, string text)
    {
        var p = data.Politics;
        var claims = new List<Claim>();
        var all = Tokenise(text);
        var sentences = new List<List<string>>();
        var cur = new List<string>();
        foreach (var w in all) { if (w == ".") { if (cur.Count > 0) sentences.Add(cur); cur = new List<string>(); } else cur.Add(w); }
        if (cur.Count > 0) sentences.Add(cur);

        var popWords = lex.PopulationWords ?? new List<string> { "people", "souls", "inhabitants" };
        var dearer = lex.Dearer ?? new List<string> { "dearer", "higher", "above", "more" };
        var cheaper = lex.Cheaper ?? new List<string> { "cheaper", "lower", "below", "less" };
        var passedWords = lex.Passed ?? new List<string> { "passed", "carried" };
        var negations = lex.Negations ?? new List<string> { "not", "never", "yet" };

        foreach (var sw in sentences)
        {
            if (claims.Count >= p.MaxClaims) break;
            int city = Find(sw, data.Cities.Select(c => (c.Index, c.Name, c.Id)));
            int good = Find(sw, data.Goods.Select(g => (g.Index, g.Name, g.Id)));
            bool bread = Count(sw, new[] { "bread", "loaf", "loaves" }) > 0;

            // Bread index: "bread is 30% dearer" → 1300 permille of normal.
            if (bread && Percent(sw) is { } pct)
            {
                int dir = Count(sw, dearer) > 0 ? 1 : Count(sw, cheaper) > 0 ? -1 : 0;
                if (dir != 0) { claims.Add(new Claim("bread", Value: 1000 + dir * pct * 10)); continue; }
            }
            // Price: a sum of money in a sentence naming a good (and a city; bread grain defaults to the bread city).
            if (good >= 0 && Money(sw) is { } money)
            {
                int c = city >= 0 ? city : good == p.BreadGood ? p.BreadCity : -1;
                if (c >= 0) { claims.Add(new Claim("price", City: data.Cities[c].Id, Good: data.Goods[good].Id, Value: money)); continue; }
            }
            // Population: "Manchester has 180,000 souls".
            if (city >= 0 && Population(sw, popWords) is { } pop)
            {
                claims.Add(new Claim("population", City: data.Cities[city].Id, Value: pop));
                continue;
            }
            // An Act passed or not: names an Act and says passed / carried.
            if (Count(sw, passedWords) > 0)
            {
                foreach (var a in p.Acts)
                {
                    if (a.Id == actId || !NamesAct(sw, a.Name)) continue;
                    claims.Add(new Claim("act_passed", Act: a.Id, Value: Count(sw, negations) > 0 ? 0 : 1));
                    break;
                }
            }
        }
        return claims;
    }

    /// <summary>Index of the first item whose name (or id with underscores as spaces) occurs in the sentence; -1 if none.</summary>
    private static int Find(List<string> sw, IEnumerable<(int Index, string Name, string Id)> items)
    {
        foreach (var (i, name, id) in items)
        {
            var n = string.Join(' ', Tokenise(name).Where(x => x != "."));
            if (n.Length > 0 && Count(sw, new[] { n }) > 0) return i;
            if (Count(sw, new[] { id.Replace('_', ' ') }) > 0) return i;
        }
        return -1;
    }

    private static bool NamesAct(List<string> sw, string name)
    {
        // "Importation Act (Corn Law)": either the title or the bracketed common name.
        int b = name.IndexOf('(');
        var parts = b < 0 ? new[] { name } : new[] { name[..b], name[(b + 1)..].TrimEnd(')') };
        foreach (var part in parts)
        {
            var n = string.Join(' ', Tokenise(part).Where(x => x != "."));
            if (n.Length > 3 && Count(sw, new[] { n }) > 0) return true;
        }
        return false;
    }

    private static long? Num(string w)
    {
        if (w.Length == 0 || w.Length > 12) return null;
        long v = 0;
        foreach (char c in w) { if (!IsDigit(c)) return null; v = v * 10 + (c - '0'); }
        return v;
    }

    private static long? Percent(List<string> sw)
    {
        for (int i = 0; i + 1 < sw.Count; i++)
            if (Num(sw[i]) is { } n && (sw[i + 1] == "%" || (sw[i + 1] == "per" && i + 2 < sw.Count && sw[i + 2] == "cent") || sw[i + 1] == "percent"))
                return n;
        // "a third dearer", "half again"
        for (int i = 0; i < sw.Count; i++)
        {
            if (sw[i] == "third" || sw[i] == "thirds") return i > 0 && sw[i - 1] == "two" ? 67 : 33;
            if (sw[i] == "quarter") return 25;
            if (sw[i] == "half") return 50;
            if (sw[i] == "double" || sw[i] == "doubled" || sw[i] == "twice") return 100;
        }
        return null;
    }

    /// <summary>A sum of money in farthings: "£3", "£1 2s 6d", "12s", "12 shillings", "9d", "9 pence".</summary>
    private static long? Money(List<string> sw)
    {
        long total = 0; bool any = false;
        for (int i = 0; i < sw.Count; i++)
        {
            if (sw[i] == "£" && i + 1 < sw.Count && Num(sw[i + 1]) is { } pounds) { total += pounds * 960; any = true; i++; continue; }
            if (Num(sw[i]) is not { } n || i + 1 >= sw.Count) continue;
            string u = sw[i + 1];
            if (u is "s" or "shilling" or "shillings") { total += n * 48; any = true; i++; }
            else if (u is "d" or "pence" or "penny" or "pennies") { total += n * 4; any = true; i++; }
            else if (u is "pounds" or "pound" or "l") { total += n * 960; any = true; i++; }
        }
        return any ? total : null;
    }

    private static long? Population(List<string> sw, List<string> popWords)
    {
        for (int i = 0; i < sw.Count; i++)
        {
            if (Num(sw[i]) is not { } n) continue;
            int j = i + 1;
            if (j < sw.Count && sw[j] == "thousand") { n *= 1000; j++; }
            else if (j < sw.Count && sw[j] == "million") { n *= 1_000_000; j++; }
            for (int k = j; k < sw.Count && k <= j + 1; k++)
                if (popWords.Any(pw => WordMatches(sw[k], pw))) return n;
        }
        return null;
    }
}
