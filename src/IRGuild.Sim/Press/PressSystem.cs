using System.Text;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Politics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Press;

/// <summary>
/// Newspapers (ADR-030): circulation, the news wire, weekly issues, paid pieces and their effects, ownership, AI houses' use of the
/// press. Player text is printed as given and never read: every effect comes from the structured choices on the piece.
/// </summary>
public static class PressSystem
{
    private static readonly Fixed Log2E = Fixed.FromDecimal(1.4426950408889634m);

    internal static void Init(GameData data, WorldState s)
    {
        if (data.Press is null) return;
        s.Press = PressState.Create(data, s.Seed, s.Firms.Count, s.CityCount, s.GoodCount);
        for (int j = 0; j < data.Press.PaperCount; j++) s.Press.Papers[j].Circulation = TargetCirculation(data, s, j);
        Array.Copy(s.PriceFarthings, s.Press.LastPrice, s.PriceFarthings.Length);
        // Stories already behind us at the start are not news: a later start does not dump decades of headlines in the first issue.
        if (data.Press.Headlines is { } hd)
            for (int i = 0; i < hd.Count; i++)
                if (Due(s, hd.Stories[i])) s.Press.StoryDone[i] = true;
    }

    // ---------------------------------------------------------------- historical headlines (ADR-036)

    /// <summary>Whether the story has fallen due: its date has come, or its game event has happened.</summary>
    private static bool Due(WorldState s, Story st) => st.Trigger is { } t ? Holds(s, t) : s.Tick >= st.Tick;

    /// <summary>Act passed, lever on, line open, or (as a trigger) the panic of that shock under way.</summary>
    private static bool Holds(WorldState s, StoryCond c) => c.Kind switch
    {
        CondKind.Act => PoliticsSystem.ActIndex(s.Politics, c.Id) is var a && a >= 0 && s.Politics.Acts[a].Stage == ActStage.Passed,
        CondKind.Lever => c.Index < s.Politics.LeverOn.Length && s.Politics.LeverOn[c.Index],
        CondKind.Line => s.Lines.Enabled && c.Index < s.Lines.Stage.Length && s.Lines.Stage[c.Index] == Lines.LineStage.Open,
        _ => s.Credit.Enabled && s.Credit.InPanic && s.Credit.PanicShock == c.Index,
    };

    /// <summary>Post every story that has fallen due since the last issue, if the world still matches it. A story whose conditions
    /// fail when due is dropped for good: the papers never print what this game contradicts, and never print it late.</summary>
    private static void FireHeadlines(GameData data, WorldState s)
    {
        if (data.Press!.Headlines is not { } hd) return;
        var done = s.Press.StoryDone;
        for (int i = 0; i < hd.Count; i++)
        {
            if (done[i]) continue;
            var st = hd.Stories[i];
            if (!Due(s, st)) continue;
            done[i] = true;
            bool ok = true;
            foreach (var c in st.Requires) if (!Holds(s, c)) ok = false;
            foreach (var c in st.Excludes) if (Holds(s, c)) ok = false;
            if (ok) Post(s, WireKind.History, -1, -1, -1, i, st.Def.Id);
        }
    }

    // ---------------------------------------------------------------- the wire

    /// <summary>Post a fact to the wire. Safe with the press off. person ≥ 0 on births, weddings and deaths opens a notice.</summary>
    internal static void Post(WorldState s, WireKind kind, int firm, int city, int good, long amount, string subject, int person = -1)
    {
        var ps = s.Press;
        if (!ps.Enabled) return;
        ps.Wire.Add(new WireItem(ps.NextSeq++, s.Tick, kind, firm, city, good, amount, subject));
        if (ps.Wire.Count > 256) ps.Wire.RemoveRange(0, ps.Wire.Count - 256);
        if (person >= 0 && firm >= 0 && kind is WireKind.Birth or WireKind.Wedding or WireKind.Death)
            ps.Notices.Add(new OpenNotice
            {
                Id = ps.NextNoticeId++, Firm = firm, Person = person, Kind = kind, Tick = s.Tick, Subject = subject,
                Used = new bool[ps.Papers.Length],
            });
    }

    // ---------------------------------------------------------------- prices, duties, circulation

    public static bool Active(GameData data, WorldState s, int paper) => s.Year(data) >= data.Press!.File.Papers[paper].Founded;

    /// <summary>Newspaper stamp per copy now, in pence.</summary>
    public static Fixed StampPence(GameData data, WorldState s)
    {
        var pd = data.Press!; var d = pd.File.Duties;
        if (LeverOn(s, pd.HighStampLever)) return PressData.Step(d.Stamp, s.Year(data));
        return LeverOn(s, pd.StampLever) ? PressData.F(d.StampLowPence) : Fixed.Zero;
    }

    /// <summary>Advertisement duty per advert or notice now, in pence.</summary>
    public static Fixed AdvertDutyPence(GameData data, WorldState s) =>
        LeverOn(s, data.Press!.AdvertLever) ? PressData.Step(data.Press.File.Duties.Advert, s.Year(data)) : Fixed.Zero;

    public static Fixed PaperDutyPence(GameData data, WorldState s) =>
        LeverOn(s, data.Press!.PaperLever) ? PressData.F(data.Press.File.Duties.PaperPence) : Fixed.Zero;

    /// <summary>A lever that the data names but Parliament lacks counts as on until the year it historically ended (no politics).</summary>
    private static bool LeverOn(WorldState s, int lever) => lever >= 0 && lever < s.Politics.LeverOn.Length && s.Politics.LeverOn[lever];

    public static Fixed CoverPence(GameData data, WorldState s, int j) => PressData.Step(data.Press!.File.Papers[j].Cover, s.Year(data));

    public static Fixed PricePence(GameData data, WorldState s, int j) => CoverPence(data, s, j) + StampPence(data, s) + PaperDutyPence(data, s);

    public static Fixed Editions(GameData data, WorldState s, int j) =>
        Dynasty.DynastyData.AtYear(data.Press!.File.Papers[j].EditionsPerWeek, s.Year(data), Fixed.One);

    public static long Reachable(GameData data, WorldState s, int j)
    {
        long r = 0;
        for (int c = 0; c < s.CityCount; c++) r = Math2.SatAdd(r, data.Press!.ReachOf(j, c, s.CityCount).MulRound(s.Population[c]));
        return r;
    }

    /// <summary>Owner's share of paid space over the kept issues.</summary>
    public static Fixed OwnedShare(GameData data, WorldState s, int j)
    {
        var p = s.Press.Papers[j];
        long own = 0, other = 0;
        for (int i = 0; i < p.OwnedSpace.Length; i++) { own += p.OwnedSpace[i]; other += p.OtherSpace[i]; }
        long total = own + other + (long)data.Press!.File.IssueBaseSpace * p.OwnedSpace.Length;
        return total <= 0 ? Fixed.Zero : Fixed.Ratio(own, total);
    }

    internal static long TargetCirculation(GameData data, WorldState s, int j)
    {
        var pd = data.Press!; var f = pd.File; var def = f.Papers[j];
        if (!Active(data, s, j)) return 0;
        Fixed lit = Dynasty.DynastyData.AtYear(f.Literacy, s.Year(data), Fixed.One);
        Fixed price = Fixed.Max(PricePence(data, s, j), Fixed.FromDecimal(0.25m));
        Fixed priceFactor = FixedMath.Pow(PressData.F(f.PriceRefPence) / price, PressData.F(f.Elasticity));
        Fixed owned = Fixed.One - PressData.F(f.OwnedPenalty) * OwnedShare(data, s, j);
        Fixed share = Dynasty.DynastyData.AtYear(def.MarketShare, s.Year(data), Fixed.One);
        Fixed k = PressData.F(def.Scale) * lit * priceFactor * owned * share;
        return Math2.MaxLong(0, k.MulRound(Reachable(data, s, j)));
    }

    /// <summary>I = C / 10,000.</summary>
    public static Fixed Influence(GameData data, WorldState s, int j) => Fixed.Ratio(s.Press.Papers[j].Circulation, data.Press!.File.InfluenceCopies);

    // ---------------------------------------------------------------- costs and acceptance

    public static long RateFor(PressData pd, PieceKind k) => Fixed.FromDecimal(k switch
    {
        PieceKind.Advert => pd.File.Rates.Advert,
        PieceKind.Notice => pd.File.Rates.Notice,
        PieceKind.Attack => pd.File.Rates.Attack,
        _ => pd.File.Rates.Campaign,
    }).MulRound(1000) / 1000;

    /// <summary>What a piece costs this firm now, duty included (the owner pays only the duty).</summary>
    public static long Cost(GameData data, WorldState s, int j, PieceKind kind, int intensity, int firm)
    {
        var pd = data.Press!;
        long duty = kind is PieceKind.Advert or PieceKind.Notice ? AdvertDutyPence(data, s).MulRound(4) : 0;
        if (s.Press.Papers[j].Owner == firm && firm >= 0) return duty;
        long space = pd.CostMul[intensity - 1].MulRound(RateFor(pd, kind) * Math2.MaxLong(1, s.Press.Papers[j].Circulation) / 1000);
        return space + duty;
    }

    /// <summary>Why the paper refuses this piece, or null. Side is ±1 for campaigns; act is a Politics.Acts index.</summary>
    public static string? Refusal(GameData data, WorldState s, int j, PieceKind kind, int firm, int target, int act, int side)
    {
        var pd = data.Press!; var p = s.Press.Papers[j];
        if (!Active(data, s, j)) return $"{pd.File.Papers[j].Name} is not yet published.";
        if (kind == PieceKind.Attack && target >= 0 && p.Owner == target && target != firm) return $"{pd.File.Papers[j].Name} will not print an attack on its proprietor.";
        if (kind == PieceKind.Campaign && act >= 0 && p.Owner != firm)
        {
            var line = LineFor(data, s, j, act);
            if (line.Raw != 0 && side != 0 && (side > 0 ? line : -line) < Fixed.FromDecimal(-0.5m))
                return $"{pd.File.Papers[j].Name} will not campaign against its party's line.";
        }
        return null;
    }

    /// <summary>The party line of the paper's party on an Act (Whig for lean &lt; 0, Tory otherwise), 0 = free vote or no parties.</summary>
    private static Fixed LineFor(GameData data, WorldState s, int j, int act)
    {
        var pol = data.Politics;
        var a = s.Politics.Acts[act];
        if (a.Def < 0 || pol.Parties.Length == 0) return Fixed.Zero;
        var line = pol.Acts[a.Def].PartyLine;
        if (line is null) return Fixed.Zero;
        string want = s.Press.Papers[j].Lean < Fixed.Zero ? "whig" : "tory";
        for (int i = 0; i < pol.Parties.Length; i++) if (pol.Parties[i].Id == want) return line[i];
        return Fixed.Zero;
    }

    /// <summary>Validate, charge and queue a piece. Returns null on success, else why not.</summary>
    internal static string? Place(GameData data, WorldState s, Firm f, PressPiece piece)
    {
        var pd = data.Press!;
        if (piece.Paper < 0 || piece.Paper >= pd.PaperCount) return "no such newspaper.";
        if (piece.Intensity is < 1 or > 3) return "intensity must be 1, 2 or 3.";
        if (Refusal(data, s, piece.Paper, piece.Kind, f.Index, piece.Target, piece.Act, piece.Side) is { } why) return why;
        long cost = Cost(data, s, piece.Paper, piece.Kind, piece.Intensity, f.Index);
        if (f.Spendable < cost) return $"not enough cash or credit ({Money.Format(cost)}).";
        f.Cash -= cost;
        if (piece.Kind == PieceKind.Advert) f.MarketFeesThisMonth += cost; else f.FamilyThisMonth += cost;
        piece.Cost = cost;
        piece.Firm = f.Index;
        piece.Headline = Clean(piece.Headline, pd.File.HeadlineMax);
        piece.Body = Clean(piece.Body, pd.File.BodyMax);
        s.Press.Pending.Add(piece);
        return null;
    }

    /// <summary>Strip control characters and cap the length. That is all the processing player text gets.</summary>
    internal static string Clean(string? text, int max)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var sb = new StringBuilder(text.Length);
        foreach (char ch in text)
        {
            if (char.IsControl(ch)) { if (ch == '\n') sb.Append(' '); continue; }
            sb.Append(ch);
        }
        string t = sb.ToString().Trim();
        if (t.Length > max) t = t.Substring(0, char.IsHighSurrogate(t[max - 1]) ? max - 1 : max);
        return t;
    }

    // ---------------------------------------------------------------- the weekly issue

    internal static void Weekly(GameData data, WorldState s)
    {
        var ps = s.Press;
        if (!ps.Enabled) return;
        var pd = data.Press!;
        while (ps.ActHeat.Count < s.Politics.Acts.Count) ps.ActHeat.Add(Fixed.Zero);
        FireHeadlines(data, s);
        for (int j = 0; j < pd.PaperCount; j++)
        {
            var p = ps.Papers[j];
            if (!Active(data, s, j)) { p.LastSeq = ps.NextSeq - 1; continue; }
            var issue = new PressIssue { Paper = j, Tick = s.Tick, Number = p.NextNumber++ };
            var perSection = new int[(int)Section.News + 1];
            foreach (var w in ps.Wire)
            {
                if (w.Seq <= p.LastSeq) continue;
                if (!InReach(data, s, j, w)) continue;
                if (w.Kind == WireKind.History)
                {
                    var st = pd.Headlines!.Stories[(int)w.Amount];
                    if (perSection[(int)st.Section] >= pd.File.MaxPerSection) continue;
                    perSection[(int)st.Section]++;
                    var (hh, hb) = RenderStory(st.Def, p.Lean);
                    issue.Items.Add(new PressItem(st.Section, "history_" + st.Def.Category, hh, hb, -1, false, -1, null));
                    continue;
                }
                var sec = SectionOf(w.Kind);
                if (perSection[(int)sec] >= pd.File.MaxPerSection) continue;
                perSection[(int)sec]++;
                var (h, b) = Render(data, s, j, KindId(w.Kind), w, null);
                issue.Items.Add(new PressItem(sec, KindId(w.Kind), h, b, -1, false, w.Firm, null));
            }
            p.LastSeq = ps.NextSeq - 1;
            long own = 0, other = 0;
            for (int i = 0; i < ps.Pending.Count; i++)
            {
                var pc = ps.Pending[i];
                if (pc.Paper != j) continue;
                Print(data, s, j, pc, issue);
                long units = pd.CostMul[pc.Intensity - 1].MulRound(1);
                if (pc.Firm == p.Owner) own += units; else other += units;
                p.PaidRevenueThisMonth += pc.Cost;
            }
            ps.Pending.RemoveAll(pc => pc.Paper == j);
            int slot = (issue.Number - 1) % p.OwnedSpace.Length;
            p.OwnedSpace[slot] = own; p.OtherSpace[slot] = other;
            p.Issues.Add(issue);
            if (p.Issues.Count > pd.File.IssuesKept) p.Issues.RemoveRange(0, p.Issues.Count - pd.File.IssuesKept);
        }
        ps.Pending.RemoveAll(pc => !Active(data, s, pc.Paper)); // cannot happen (placement checks), kept for safety
    }

    private static bool InReach(GameData data, WorldState s, int j, WireItem w)
    {
        if (w.Kind is WireKind.ActPassed or WireKind.BillPassed or WireKind.Elected or WireKind.Baronetcy or WireKind.Peerage or WireKind.History) return true;
        int city = w.City >= 0 ? w.City : w.Firm >= 0 && w.Firm < s.Firms.Count ? s.Firms[w.Firm].HomeCity : -1;
        return city >= 0 && data.Press!.ReachOf(j, city, s.CityCount) > Fixed.Zero;
    }

    private static Section SectionOf(WireKind k) => k switch
    {
        WireKind.WorksOpened or WireKind.Bankrupt or WireKind.PriceRise or WireKind.PriceFall => Section.Business,
        WireKind.ActPassed or WireKind.BillPassed or WireKind.Elected => Section.Politics,
        _ => Section.Family,
    };

    internal static string KindId(WireKind k) => k switch
    {
        WireKind.WorksOpened => "works_opened", WireKind.Bankrupt => "bankrupt", WireKind.PriceRise => "price_rise",
        WireKind.PriceFall => "price_fall", WireKind.ActPassed => "act_passed", WireKind.BillPassed => "bill_passed",
        WireKind.Elected => "elected", WireKind.Birth => "birth", WireKind.Wedding => "wedding", WireKind.Death => "death",
        WireKind.Baronetcy => "baronetcy", WireKind.History => "history", _ => "peerage",
    };

    /// <summary>The paper's version of a historical story: its party's slant where the data gives one, else the plain text.</summary>
    internal static (string Headline, string Body) RenderStory(StoryDef d, Fixed lean)
    {
        var slant = lean < Fixed.Zero ? d.Whig : d.Tory;
        return (slant?.Headline ?? d.Headline, slant?.Body ?? d.Body);
    }

    /// <summary>Print a paid piece in an issue and apply its effect (effects depend only on the structured fields).</summary>
    private static void Print(GameData data, WorldState s, int j, PressPiece pc, PressIssue issue)
    {
        var pd = data.Press!; var ps = s.Press;
        Fixed m = pd.EffectMul[pc.Intensity - 1] * Influence(data, s, j) * LettersFactor(data, s, pc.Firm);
        string author = HouseName(data, s, pc.Firm);
        switch (pc.Kind)
        {
            case PieceKind.Advert:
            {
                var a = ps.Adverts[pc.Firm];
                a[j * s.GoodCount + pc.Good] += pd.EffectMul[pc.Intensity - 1] * Influence(data, s, j);
                Add(issue, Section.Advertisements, "advert", pc, data, s, j, null);
                break;
            }
            case PieceKind.Attack:
            {
                int t = pc.Target;
                Fixed hit = PressData.F(pd.File.AttackStatus) * m / (Fixed.One + ps.Heat[t]);
                ps.Heat[t] += Fixed.One;
                ps.AttacksOn[t]++;
                Dynasty.StatusQuery.AddStatus(data, s, t, -hit, $"{author} attacked the house in {pd.File.Papers[j].Name}");
                Add(issue, Section.Correspondence, "attack", pc, data, s, j, null);
                if (s.Firms[t].IsPlayer || !s.Firms[t].IsAi)
                    s.Log(t, $"{pd.File.Papers[j].Name} prints an attack on your house, paid for by {author}.");
                break;
            }
            case PieceKind.Campaign when pc.Seat:
            {
                Fixed cap = PressData.F(pd.File.SeatChanceMax);
                ps.SeatBonus[pc.Firm] = Fixed.Min(cap, ps.SeatBonus[pc.Firm] + PressData.F(pd.File.SeatChance) * m);
                Add(issue, Section.Politics, "campaign_seat", pc, data, s, j, null);
                break;
            }
            case PieceKind.Campaign:
            {
                var a = s.Politics.Acts[pc.Act];
                Fixed d = PressData.F(pd.File.CampaignOpinion) * m / (Fixed.One + ps.ActHeat[pc.Act] / PressData.F(pd.File.ActHeatDivisor));
                ps.ActHeat[pc.Act] += Fixed.One;
                if (a.Stage is not (ActStage.Passed or ActStage.Lapsed)) a.Opinion += pc.Side > 0 ? d : -d;
                Add(issue, Section.Politics, "campaign_act", pc, data, s, j, a.Name);
                break;
            }
            case PieceKind.Notice:
            {
                var n = ps.Notices.FirstOrDefault(x => x.Id == pc.Notice);
                var fam = s.Dynasty.OfFirm(pc.Firm);
                int rank = fam is null ? 0 : fam.Title + (fam.Seats > 0 ? 1 : 0);
                Fixed gain = PressData.F(pd.File.NoticeStatus) * Influence(data, s, j) * Fixed.FromInt(1 + rank) * LettersFactor(data, s, pc.Firm);
                Dynasty.StatusQuery.AddStatus(data, s, pc.Firm, gain, $"a notice in {pd.File.Papers[j].Name}");
                string kind = n?.Kind switch { WireKind.Wedding => "notice_wedding", WireKind.Birth => "notice_birth", _ => "notice_obituary" };
                Add(issue, Section.Family, kind, pc, data, s, j, null, n?.Subject);
                break;
            }
        }
    }

    private static void Add(PressIssue issue, Section sec, string kind, PressPiece pc, GameData data, WorldState s, int j, string? act, string? subject = null)
    {
        var w = new WireItem(0, s.Tick, WireKind.WorksOpened, pc.Firm, -1, pc.Good, pc.Intensity, subject ?? "");
        var (h, b) = Render(data, s, j, kind, w, pc, act);
        issue.Items.Add(new PressItem(sec, kind, pc.Headline.Length > 0 ? pc.Headline : h, pc.Body.Length > 0 ? pc.Body : b,
            pc.Firm, true, pc.Target, act));
    }

    private static Fixed LettersFactor(GameData data, WorldState s, int firm)
    {
        var pd = data.Press!;
        if (pd.LettersTrait < 0 || data.Dynasty is null) return Fixed.One;
        var fam = s.Dynasty.OfFirm(firm);
        var head = fam is null ? null : Dynasty.Traits.HeadOf(s.Dynasty, fam);
        return head is not null && head.Has(pd.LettersTrait) ? Fixed.One + PressData.F(pd.File.LettersBonus) : Fixed.One;
    }

    /// <summary>How the papers name a house: the firm's name, or "Messrs. Surname" for a family firm without a trading name.</summary>
    public static string HouseName(GameData data, WorldState s, int firm)
    {
        if (firm < 0 || firm >= s.Firms.Count) return "";
        var f = s.Firms[firm];
        if (!f.IsAi && data.Dynasty is not null && s.Dynasty.OfFirm(firm) is { } fam)
            return "Messrs. " + Dynasty.DynastySystem.Surname(data.Dynasty, s, fam);
        return f.Name;
    }

    private static (string Headline, string Body) Render(GameData data, WorldState s, int j, string kind, WireItem w, PressPiece? pc, string? act = null)
    {
        var pd = data.Press!;
        var pair = pd.TemplateFor(kind);
        if (pair is null) return (kind, "");
        var t = s.Press.Papers[j].Lean < Fixed.Zero ? pair.Whig : pair.Tory;
        string Fill(string x)
        {
            if (x.IndexOf('{') < 0) return x;
            string good = w.Good >= 0 && w.Good < data.Goods.Count ? data.Goods[w.Good].Name.ToLowerInvariant() : "";
            string town = w.City >= 0 ? data.Cities[w.City].Name : w.Firm >= 0 && w.Firm < s.Firms.Count ? data.Cities[s.Firms[w.Firm].HomeCity].Name : "";
            string amount = w.Kind is WireKind.PriceRise or WireKind.PriceFall && pc is null ? $"{w.Amount / 10}%" : w.Kind == WireKind.WorksOpened && pc is null ? Money.Format(w.Amount) : w.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string charge = pc is not null && pc.Charge >= 0 && pc.Charge < pd.File.Charges.Count ? pd.File.Charges[pc.Charge] : "";
            return x.Replace("{house}", HouseName(data, s, w.Firm)).Replace("{town}", town).Replace("{good}", good)
                .Replace("{subject}", w.Subject).Replace("{amount}", amount).Replace("{paper}", pd.File.Papers[j].Name)
                .Replace("{target}", pc is not null && pc.Target >= 0 ? HouseName(data, s, pc.Target) : "")
                .Replace("{act}", act ?? w.Subject).Replace("{side}", pc is null ? "" : pc.Side > 0 ? "for" : "against").Replace("{charge}", charge)
                .Replace("{child}", w.Amount == 1 ? "son" : "daughter").Replace("{sovereign}", Sovereign(s.Year(data)));
        }
        static string Cap(string x) => x.Length > 0 && char.IsLower(x[0]) ? char.ToUpperInvariant(x[0]) + x[1..] : x;
        return (Cap(Fill(t.Headline)), Cap(Fill(t.Body)));
    }

    private static string Sovereign(int year) => year >= 1837 && year < 1901 ? "Her Majesty" : "His Majesty";

    // ---------------------------------------------------------------- month end and year

    internal static void MonthEnd(GameData data, WorldState s)
    {
        var ps = s.Press;
        if (!ps.Enabled) return;
        var pd = data.Press!; var f = pd.File;
        while (ps.ActHeat.Count < s.Politics.Acts.Count) ps.ActHeat.Add(Fixed.Zero);
        // Price moves: news for markets in any paper's reach.
        Fixed thr = PressData.F(f.PriceMoveNews);
        for (int c = 0; c < s.CityCount; c++)
        {
            bool reached = false;
            for (int j = 0; j < pd.PaperCount; j++) if (pd.ReachOf(j, c, s.CityCount) > Fixed.Zero) reached = true;
            for (int g = 0; g < s.GoodCount; g++)
            {
                int ix = s.Ix(c, g);
                long last = ps.LastPrice[ix], now = s.PriceFarthings[ix];
                ps.LastPrice[ix] = now;
                if (!reached || last <= 0 || !data.Cities[c].HasMarket[g] || !s.Introduced(data, g)) continue;
                long diff = now - last;
                if ((diff < 0 ? -diff : diff) < thr.MulRound(last)) continue;
                Post(s, diff > 0 ? WireKind.PriceRise : WireKind.PriceFall, -1, c, g, (diff < 0 ? -diff : diff) * 1000 / last, "");
            }
        }
        // Circulation, profit and the owner's share.
        for (int j = 0; j < pd.PaperCount; j++)
        {
            var p = ps.Papers[j];
            p.Circulation = TargetCirculation(data, s, j);
            long copyRev = 0;
            if (p.Circulation > 0)
            {
                long weekly = (Editions(data, s, j) * CoverPence(data, s, j)).MulRound(p.Circulation * 4);
                copyRev = weekly * GameClock.DaysPerMonth / GameClock.DaysPerWeek;
            }
            var def = f.Papers[j];
            long trade = copyRev + PressData.F(def.AdShare).MulRound(copyRev);
            long profit = PressData.F(def.Margin).MulRound(trade) + p.PaidRevenueThisMonth;
            p.PaidRevenueThisMonth = 0;
            p.ProfitRing[(int)(p.Months % 12)] = profit;
            p.Months++;
            if (p.Owner >= 0 && p.Owner < s.Firms.Count && !s.Firms[p.Owner].Bankrupt)
            {
                var o = s.Firms[p.Owner];
                o.Cash += profit;
                o.SalesThisMonth += profit;
            }
            else if (p.Owner >= 0) { p.Owner = -1; p.Causes.Clear(); p.Lean = pd.Lean[j]; }
            // Editorial causes press their Act every month.
            if (p.Owner >= 0)
                foreach (var (actId, side) in p.Causes)
                {
                    int a = PoliticsSystem.ActIndex(s.Politics, actId);
                    if (a < 0 || s.Politics.Acts[a].Stage is ActStage.Passed or ActStage.Lapsed) continue;
                    Fixed d = PressData.F(f.CauseOpinionPerYear) * Influence(data, s, j) / Fixed.FromInt(12);
                    s.Politics.Acts[a].Opinion += side > 0 ? d : -d;
                }
        }
        // Advert stocks decay (a quarter's loss spread over three months, compounding).
        Fixed keep = FixedMath.Pow(Fixed.One - PressData.F(f.AdvertDecayQuarter), Fixed.FromInt(1) / Fixed.FromInt(3));
        foreach (var a in ps.Adverts) for (int i = 0; i < a.Length; i++) if (a[i].Raw != 0) a[i] = a[i] * keep;
        // Notices close after the window.
        long window = (long)f.NoticeWindowMonths * GameClock.DaysPerMonth;
        ps.Notices.RemoveAll(n => s.Tick - n.Tick > window);
        Ai(data, s);
    }

    internal static void Annual(GameData data, WorldState s)
    {
        var ps = s.Press;
        if (!ps.Enabled) return;
        for (int i = 0; i < ps.Heat.Length; i++) ps.Heat[i] = ps.Heat[i] * Fixed.Half;
        for (int i = 0; i < ps.ActHeat.Count; i++) ps.ActHeat[i] = ps.ActHeat[i] * Fixed.Half;
    }

    /// <summary>Paper value: max(12 × trailing 12-month profit, floor).</summary>
    public static long Value(GameData data, WorldState s, int j)
    {
        var p = s.Press.Papers[j]; var def = data.Press!.File.Papers[j];
        long sum = 0;
        int n = (int)Math2.MinLong(12, p.Months);
        for (int i = 0; i < n; i++) sum += p.ProfitRing[i];
        long annual = n == 0 ? 0 : sum * 12 / n;
        long floor = PressData.F(def.FloorPounds).MulRound(960);
        return Math2.MaxLong(floor, PressData.F(data.Press.File.ValueMultiple).MulRound(annual));
    }

    // ---------------------------------------------------------------- effects read by other systems

    /// <summary>Brand premium on a house's own sales of a good in a town: 5% × (1 − e^(−Σ_j w_jc · A / scale)).</summary>
    internal static Fixed BrandPremium(GameData data, WorldState s, int firm, int city, int good)
    {
        var ps = s.Press;
        if (!ps.Enabled || firm < 0 || firm >= ps.Adverts.Length || !Systems.ClassDemand.HasHouseholdDemand(data, good)) return Fixed.Zero;
        var pd = data.Press!;
        Fixed x = Fixed.Zero;
        var a = ps.Adverts[firm];
        for (int j = 0; j < pd.PaperCount; j++)
        {
            Fixed st = a[j * s.GoodCount + good];
            if (st.Raw != 0) x += pd.ReachOf(j, city, s.CityCount) * st;
        }
        if (x.Raw <= 0) return Fixed.Zero;
        Fixed e = FixedMath.Exp2(-(x / PressData.F(pd.File.BrandScale)) * Log2E);
        return PressData.F(pd.File.BrandMax) * (Fixed.One - e);
    }

    /// <summary>Revenue with the brand premium added.</summary>
    internal static long WithPremium(GameData data, WorldState s, Firm f, int city, int good, long revenue)
    {
        Fixed p = BrandPremium(data, s, f.Index, city, good);
        return p.Raw == 0 ? revenue : revenue + p.MulRound(revenue);
    }

    /// <summary>Seat-chance bonus from campaigns, used once at the next session.</summary>
    internal static Fixed TakeSeatBonus(WorldState s, int firm)
    {
        var ps = s.Press;
        if (!ps.Enabled || firm >= ps.SeatBonus.Length) return Fixed.Zero;
        var b = ps.SeatBonus[firm];
        ps.SeatBonus[firm] = Fixed.Zero;
        return b;
    }

    // ---------------------------------------------------------------- AI houses

    private static void Ai(GameData data, WorldState s)
    {
        var ps = s.Press; var pd = data.Press!; var ai = pd.File.Ai;
        // Which (town, good) each house sells, for overlap.
        int n = s.Firms.Count, cg = s.CityCount * s.GoodCount;
        bool[][]? sells = null;
        for (int fi = 0; fi < n; fi++)
        {
            var f = s.Firms[fi];
            if (!f.IsAi) continue;
            Fixed uAd = ps.Rng.NextUnit(), uCamp = ps.Rng.NextUnit(), uAtt = ps.Rng.NextUnit(), uNote = ps.Rng.NextUnit(); // four draws
            if (f.Bankrupt || f.Spendable <= 0) continue;
            int best = BestPaper(data, s, f.HomeCity);
            if (best < 0) continue;
            if (uAd < PressData.F(ai.AdvertChance)) AiAdvert(data, s, f);
            if (uCamp < PressData.F(ai.CampaignChance) && pd.Faction >= 0) AiCampaign(data, s, f);
            if (uAtt < AttackChance(data, s, f))
            {
                sells ??= Sells(data, s, n, cg);
                int target = Rival(s, sells, fi, cg);
                if (target < 0) target = NextAbove(s, fi);
                if (target >= 0) AiAttack(data, s, f, target);
            }
            if (uNote < PressData.F(ai.NoticeChance))
                foreach (var no in ps.Notices)
                {
                    if (no.Firm != fi) continue;
                    int j = BestPaper(data, s, f.HomeCity);
                    if (no.Used[j]) continue;
                    if (Place(data, s, f, new PressPiece { Kind = PieceKind.Notice, Paper = j, Intensity = 1, Notice = no.Id }) is null) no.Used[j] = true;
                    break;
                }
        }
    }

    /// <summary>The active paper with the most influence in a town (reach × influence), −1 if none.</summary>
    private static int BestPaper(GameData data, WorldState s, int city)
    {
        var pd = data.Press!;
        int best = -1; Fixed bv = Fixed.Zero;
        for (int j = 0; j < pd.PaperCount; j++)
        {
            if (!Active(data, s, j)) continue;
            Fixed v = pd.ReachOf(j, city, s.CityCount) * Influence(data, s, j);
            if (best < 0 || v > bv) { best = j; bv = v; }
        }
        return best;
    }

    private static Fixed AttackChance(GameData data, WorldState s, Firm f)
    {
        var pd = data.Press!; var ai = pd.File.Ai;
        Fixed p = PressData.F(ai.AttackChance);
        string diff = data.Scenario.AiDifficulties.Length > s.AiDifficulty ? data.Scenario.AiDifficulties[s.AiDifficulty].Id : "";
        if (ai.AttackByDifficulty.TryGetValue(diff, out var dm)) p = p * PressData.F(dm);
        if (data.Dynasty is not null && s.Dynasty.OfFirm(f.Index) is { } fam && Dynasty.Traits.HeadOf(s.Dynasty, fam) is { } head)
            for (int i = 0; i < pd.AttackTraits.Length; i++) if (head.Has(pd.AttackTraits[i])) p = p * pd.AttackTraitMul[i];
        return p;
    }

    private static bool[][] Sells(GameData data, WorldState s, int n, int cg)
    {
        var r = new bool[n][];
        for (int i = 0; i < n; i++) r[i] = new bool[cg];
        foreach (var b in s.Buildings)
        {
            if (b.Firm < 0 || b.Firm >= n) continue;
            var m = Tech.Technology.Of(data, b);
            foreach (var o in data.Recipes[m.Recipe].Outputs) r[b.Firm][s.Ix(b.City, o.Good)] = true;
        }
        return r;
    }

    /// <summary>
    /// The sharpest rival: the house with the highest overlap score, 2 per (town, good) market both sell in plus 1 per good both
    /// make anywhere; ties to the lowest index; −1 if none overlaps.
    /// </summary>
    private static int Rival(WorldState s, bool[][] sells, int fi, int cg)
    {
        int goods = s.GoodCount, best = -1, bestN = 0;
        var mine = new bool[goods];
        for (int i = 0; i < cg; i++) if (sells[fi][i]) mine[i % goods] = true;
        for (int g = 0; g < sells.Length; g++)
        {
            if (g == fi || s.Firms[g].Bankrupt) continue;
            int k = 0;
            var theirs = new bool[goods];
            for (int i = 0; i < cg; i++)
            {
                if (!sells[g][i]) continue;
                theirs[i % goods] = true;
                if (sells[fi][i]) k += 2;
            }
            for (int x = 0; x < goods; x++) if (mine[x] && theirs[x]) k++;
            if (k > bestN) { best = g; bestN = k; }
        }
        return best;
    }

    /// <summary>Without a trade rival: the house just above in standing (envy of the next rung); −1 if none.</summary>
    private static int NextAbove(WorldState s, int fi)
    {
        Fixed mine = Dynasty.StatusQuery.StatusStock(s, fi);
        int best = -1; Fixed bv = Fixed.Zero;
        for (int g = 0; g < s.Firms.Count; g++)
        {
            if (g == fi || s.Firms[g].Bankrupt) continue;
            Fixed v = Dynasty.StatusQuery.StatusStock(s, g);
            if (v > mine && (best < 0 || v < bv)) { best = g; bv = v; }
        }
        return best;
    }

    private static void AiAdvert(GameData data, WorldState s, Firm f)
    {
        var pd = data.Press!;
        foreach (var b in s.Buildings)
        {
            if (b.Firm != f.Index) continue;
            var m = Tech.Technology.Of(data, b);
            foreach (var o in data.Recipes[m.Recipe].Outputs)
            {
                if (!Systems.ClassDemand.HasHouseholdDemand(data, o.Good)) continue;
                int j = BestPaper(data, s, b.City);
                if (j < 0 || pd.ReachOf(j, b.City, s.CityCount).Raw == 0) continue;
                if (s.Press.Adverts[f.Index][j * s.GoodCount + o.Good] >= PressData.F(pd.File.BrandScale)) continue;
                long cost = Cost(data, s, j, PieceKind.Advert, pd.File.Ai.Intensity, f.Index);
                if (f.Cash < cost * 10) return;
                Place(data, s, f, new PressPiece { Kind = PieceKind.Advert, Paper = j, Intensity = pd.File.Ai.Intensity, Good = o.Good });
                return;
            }
        }
    }

    private static void AiCampaign(GameData data, WorldState s, Firm f)
    {
        var pd = data.Press!;
        var acts = s.Politics.Acts;
        Fixed min = PressData.F(pd.File.Ai.CampaignMinStake);
        for (int a = 0; a < acts.Count; a++)
        {
            var act = acts[a];
            if (act.Kind != ActKind.Public || act.Stage != ActStage.Proposed || pd.Faction >= act.Stakes.Length) continue;
            Fixed st = act.Stakes[pd.Faction];
            if (st < min && st > -min) continue;
            int side = st > Fixed.Zero ? 1 : -1;
            for (int j = 0; j < pd.PaperCount; j++)
            {
                if (Refusal(data, s, j, PieceKind.Campaign, f.Index, -1, a, side) is not null) continue;
                long cost = Cost(data, s, j, PieceKind.Campaign, pd.File.Ai.Intensity, f.Index);
                if (f.Cash < cost * 10) return;
                Place(data, s, f, new PressPiece { Kind = PieceKind.Campaign, Paper = j, Intensity = pd.File.Ai.Intensity, Act = a, Side = side });
                return;
            }
            return;
        }
    }

    private static void AiAttack(GameData data, WorldState s, Firm f, int target)
    {
        var pd = data.Press!;
        int j = BestPaper(data, s, s.Firms[target].HomeCity);
        if (j < 0 || Refusal(data, s, j, PieceKind.Attack, f.Index, target, -1, 0) is not null) return;
        long cost = Cost(data, s, j, PieceKind.Attack, pd.File.Ai.Intensity, f.Index);
        if (f.Cash < cost * 10) return;
        int charge = pd.File.Charges.Count == 0 ? -1 : (int)(s.Tick / GameClock.DaysPerMonth % pd.File.Charges.Count);
        Place(data, s, f, new PressPiece { Kind = PieceKind.Attack, Paper = j, Intensity = pd.File.Ai.Intensity, Target = target, Charge = charge });
    }
}
