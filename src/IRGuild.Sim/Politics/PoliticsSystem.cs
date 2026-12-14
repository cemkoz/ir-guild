using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Politics;

/// <summary>
/// Parliament: public Acts with a per-session passage hazard, lobbying contests, boroughs, places, player bills, private
/// Acts, grievance and Reform, and Great Debates. Design: docs/research/parliament-acts-mechanic.md, status-mechanic.md;
/// engineering: ADR-011. Runs at month end (before accounts); the session is evaluated at the end of data.SessionMonth.
/// </summary>
public static class PoliticsSystem
{
    private static readonly Fixed Log2E = Fixed.FromDecimal(1.4426950408889634m);
    private static readonly Fixed Thirty = Fixed.FromInt(30);

    /// <summary>σ(x) = 1/(1+e^-x), integer-only.</summary>
    public static Fixed Logistic(Fixed x)
    {
        x = Fixed.Clamp(x, -Thirty, Thirty);
        return Fixed.One / (Fixed.One + FixedMath.Exp2(-(x * Log2E)));
    }

    internal static bool Paused(WorldState s) => s.Politics.Debate != null;

    internal static Fixed Pounds(long farthings) => Fixed.Ratio(farthings, Money.FarthingsPerPound);

    // ---------------------------------------------------------------- monthly

    internal static void MonthEnd(GameData data, WorldState s)
    {
        var p = data.Politics;
        if (!p.Enabled) return;
        var ps = s.Politics;
        UpdateBread(data, s);
        MonthlyFlows(data, s);
        if (p.Ai is { } ai && s.Month == ai.ProposeMonth) AiPolitics.Propose(data, s, s.Year(data));
        if (s.Month == p.SessionMonth) Session(data, s, s.Year(data));
        for (int f = 0; f < ps.FirmCount; f++)
        {
            ps.SpendLastMonth[f] = ps.SpendThisMonth[f]; ps.SpendThisMonth[f] = 0;
            ps.IncomeLastMonth[f] = ps.IncomeThisMonth[f]; ps.IncomeThisMonth[f] = 0;
        }
    }

    private static void UpdateBread(GameData data, WorldState s)
    {
        var p = data.Politics; var ps = s.Politics;
        if (p.BreadCity < 0 || p.BreadGood < 0) return;
        Fixed price = Fixed.FromInt(s.PriceFarthings[s.Ix(p.BreadCity, p.BreadGood)]);
        if (ps.BreadEma.Raw == 0) ps.BreadEma = price;
        // Trailing mean over BreadMemory years (monthly EMA).
        Fixed k = Fixed.One / (p.BreadMemory * Fixed.FromInt(12));
        ps.BreadEma += (price - ps.BreadEma) * k;
        ps.BreadExcess = ps.BreadEma.Raw == 0 ? Fixed.Zero : Fixed.Max(Fixed.Zero, price / ps.BreadEma - Fixed.One);
    }

    /// <summary>Recurring effects of passed Acts and held places: bounties, duty rents, regulation, burdens, salaries.</summary>
    private static void MonthlyFlows(GameData data, WorldState s)
    {
        var p = data.Politics; var ps = s.Politics;
        // Places (sinecures): salary while the lever stands.
        if (ps.LeverOn[p.PlaceLever])
            for (int f = 0; f < ps.FirmCount; f++)
                if (ps.Places[f] > 0 && !s.Firms[f].Bankrupt) Pay(ps, s.Firms[f], ps.Places[f] * p.Places.SalaryPerYearFarthings / 12);

        // Producer rent per good: duties in force (until import duties are wired into trade, the domestic producer's
        // gain is paid directly; see ADR-011) plus bounties from player bills.
        var rent = (int[])ps.DutyPermille.Clone();
        var regulation = new int[data.BuildingTypes.Count];
        foreach (var a in ps.Acts)
        {
            if (a.Stage != ActStage.Passed) continue;
            if (a.Def >= 0)
            {
                var e = p.Acts[a.Def].Effects;
                foreach (var b in e.RegulatedBuildings) regulation[b] = (int)long.Max(regulation[b], e.RegulationPermille);
            }
            switch (a.Template)
            {
                case BillTemplate.Bounty: rent[a.Good] += a.Permille; break;
                case BillTemplate.Regulation: regulation[a.BuildingType] = (int)long.Max(regulation[a.BuildingType], a.Permille); break;
                case BillTemplate.Burden:
                    var t = s.Firms[a.TargetFirm];
                    if (!t.Bankrupt && t.LastMonth.Sales > 0)
                    {
                        long levy = t.LastMonth.Sales * a.Permille / 1000;
                        t.Cash -= levy; t.ProductionCostsThisMonth += levy;
                    }
                    break;
            }
        }
        foreach (var b in s.Buildings)
        {
            var f = s.Firms[b.Firm];
            if (f.Bankrupt) continue;
            var bt = data.BuildingTypes[b.Type];
            if (regulation[b.Type] > 0)
            {
                long levy = Systems.WageSystem.Monthly(data, s, b.City, bt) * b.Level * regulation[b.Type] / 1000;
                f.Cash -= levy; f.WagesThisMonth += levy;
            }
            if (b.BatchesLastMonth <= 0) continue;
            foreach (var o in data.Recipes[bt.Recipe].Outputs)
            {
                if (rent[o.Good] <= 0) continue;
                long price = data.Cities[b.City].HasMarket[o.Good] ? s.PriceFarthings[s.Ix(b.City, o.Good)] : data.Goods[o.Good].BasePriceFarthings;
                Pay(ps, f, b.BatchesLastMonth * o.Quantity * price * rent[o.Good] / 1000);
            }
        }
    }

    private static void Pay(PoliticsState ps, Firm f, long amount)
    {
        if (amount <= 0) return;
        f.Cash += amount;
        ps.IncomeThisMonth[f.Index] += amount;
    }

    internal static void Spend(PoliticsState ps, Firm f, long amount)
    {
        f.Cash -= amount;
        ps.SpendThisMonth[f.Index] += amount;
    }

    // ---------------------------------------------------------------- the session

    internal static void Session(GameData data, WorldState s, int year)
    {
        var p = data.Politics; var ps = s.Politics;
        UpdateGrievance(data, ps, year);

        // Proposals and opinion.
        foreach (var a in ps.Acts)
        {
            if (a.Stage is ActStage.Passed or ActStage.Lapsed) continue;
            if (a.Def >= 0)
            {
                var def = p.Acts[a.Def];
                if (a.Stage == ActStage.Dormant && year >= def.ProposedFrom && RequirementsMet(p, ps, def)) { a.Stage = ActStage.Proposed; a.ProposedYear = year; }
                a.Opinion = (Fixed.One - p.OpinionDecay) * a.Opinion + (year >= def.AgitationFrom ? a.OpinionInflow : Fixed.Zero);
            }
            else a.Opinion = (Fixed.One - p.OpinionDecay) * a.Opinion + a.OpinionInflow;
        }
        for (int li = 0; li < ps.Leagues.Count; li++)
        {
            var l = ps.Leagues[li];
            var a = ps.Acts[l.Act];
            if (a.Stage is ActStage.Passed or ActStage.Lapsed) continue;
            int n = 0; foreach (var m in l.Members) if (m) n++;
            a.Opinion += p.LeagueOpinionPerMember * Fixed.FromInt(n) * Fixed.FromInt(l.Side);
        }

        AiPolitics.Lobby(data, s);
        bool seatsExist = HumanSeats(s).Length > 0;
        for (int i = 0; i < ps.Acts.Count; i++)
        {
            var a = ps.Acts[i];
            if (a.Stage != ActStage.Proposed) continue;
            if (ps.Debate?.Act == i || ps.DebateQueue.Contains(i)) continue;
            Fixed gate = a.Rng.NextUnit(), draw = a.Rng.NextUnit(); // always two draws per proposed Act per session
            if (a.Def >= 0 && !RequirementsMet(p, ps, p.Acts[a.Def])) continue;
            var (hist, contest) = Logit(data, s, a, year, null);
            Fixed L = hist + contest;
            a.LastContestPermille = (ContestShare(data, s, a, null)).MulRound(1000);
            bool pass;
            if (a.Major)
            {
                Fixed q = Logistic(L + p.DivisionGateOffset);
                Fixed pd = Logistic(L + p.DivisionOffset);
                a.LastProbabilityPermille = (q * pd).MulRound(1000);
                if (gate >= q) { a.Sessions++; ClearEfforts(a); LapseIfStale(data, s, a); continue; }
                if (ps.InteractiveDebates && seatsExist)
                {
                    a.PendingDraw = draw;
                    ps.DebateQueue.Add(i);
                    continue;
                }
                pass = draw < pd;
                s.Log(-1, $"Division on the {a.Name}: {(pass ? "carried" : "defeated")} ({pd.MulRound(100)}% expected).");
            }
            else
            {
                Fixed pr = Logistic(L);
                a.LastProbabilityPermille = pr.MulRound(1000);
                pass = gate < pr;
            }
            if (pass) Pass(data, s, a, year);
            else Fail(data, s, a);
        }

        Seats(data, s, year);
        Unrest(data, s, year);
        for (int k = 0; k < ps.FrameUses.Length; k++) ps.FrameUses[k] /= 2;
        for (int f = 0; f < ps.FirmCount; f++) ps.Notoriety[f] = ps.Notoriety[f] * Fixed.FromDecimal(0.8m);
        OpenNextDebate(data, s);
    }

    internal static bool RequirementsMet(PoliticsData p, PoliticsState ps, ActDef def)
    {
        foreach (var r in def.Requires) if (ps.Acts[r].Stage != ActStage.Passed) return false;
        return true;
    }

    private static void Fail(GameData data, WorldState s, ActState a)
    {
        a.Sessions++;
        ClearEfforts(a);
        if (a.Kind == ActKind.Private && a.Sessions >= data.Politics.PrivateMaxSessions)
        {
            a.Stage = ActStage.Lapsed;
            if (a.Line >= 0) Lines.LineSystem.Lapsed(data, s, a.Line);
            s.Log(a.Promoter, $"The private bill for {a.Name} has lapsed.");
        }
        else if (!LapseIfStale(data, s, a) && a.Kind != ActKind.Public && a.Promoter >= 0)
            s.Log(a.Promoter, $"Your bill, the {a.Name}, failed this session. {data.Politics.BillMaxSessions - (a.Sessions - a.StartSessions)} more before it lapses.");
    }

    /// <summary>
    /// A family's bill lapses after <see cref="PoliticsData.BillMaxSessions"/> failed sessions; a register Act a family brought in
    /// early falls back into the register (it returns by itself in its historical window). True if it lapsed.
    /// </summary>
    private static bool LapseIfStale(GameData data, WorldState s, ActState a)
    {
        var p = data.Politics;
        if (a.Stage != ActStage.Proposed || a.Promoter < 0 || a.Kind == ActKind.Private) return false;
        if (a.Sessions - a.StartSessions < p.BillMaxSessions) return false;
        if (a.Kind == ActKind.Bill)
        {
            a.Stage = ActStage.Lapsed;
            s.Log(a.Promoter, $"The {a.Name} has lapsed after {p.BillMaxSessions} sessions.");
        }
        else
        {
            s.Log(a.Promoter, $"The {a.Name}, brought in early by {s.Firms[a.Promoter].Name}, has lapsed after {p.BillMaxSessions} sessions and returns to the register.");
            a.Stage = ActStage.Dormant;
            a.Promoter = -1;
        }
        return true;
    }

    private static void ClearEfforts(ActState a)
    {
        Array.Clear(a.EffortPro); Array.Clear(a.EffortCon); Array.Clear(a.Stance);
    }

    /// <summary>Historical forces logit and the lobbying contest term θ(S − ½). <paramref name="m"/> = per-firm persuasion multipliers (null = 1).</summary>
    internal static (Fixed Historical, Fixed Contest) Logit(GameData data, WorldState s, ActState a, int year, Fixed[]? m)
    {
        var p = data.Politics; var ps = s.Politics;
        Fixed hist = a.Alpha + p.Gamma * a.Opinion;
        Fixed pressure = Fixed.Zero;
        for (int f = 0; f < p.Factions.Length; f++) pressure += ps.FactionSeats[f] * InterestLean(p, a, f);
        hist += p.Beta * pressure;
        if (a.Def >= 0)
        {
            var def = p.Acts[a.Def];
            hist += p.BreadWeight * def.BreadTrigger * ps.BreadExcess + p.ThreatWeight * def.ThreatTrigger * ps.Threat;
        }
        else if (a.Kind == ActKind.Private && a.Line < 0)
        {
            long total = 0, taken = 0;
            int n = Systems.FirmActions.PlotCount(data, s, a.City);
            for (int q = 0; q < n; q++)
            {
                if (Systems.FirmActions.PlotKindIndex(data, s, a.City, q) != a.PlotKind || !Systems.TownSystem.PlotOpen(data, s, a.City, q)) continue;
                total++;
                if (Systems.FirmActions.PlotTaken(s, a.City, q)) taken++;
            }
            hist += p.PrivateScarcityWeight * (total == 0 ? Fixed.One : Fixed.Ratio(taken, total));
        }
        Fixed share = ContestShare(data, s, a, m);
        return (hist, p.Theta * (share - Fixed.Half));
    }

    /// <summary>First year the firm may bring in another bill (private Acts are not counted).</summary>
    internal static int NextBillYear(GameData data, WorldState s, int firm)
    {
        int last = s.Politics.LastBillYear[firm];
        return last == int.MinValue ? int.MinValue : last + data.Politics.BillCooldownYears;
    }

    /// <summary>The party line if this is a party question (register Acts only), else null.</summary>
    internal static Fixed[]? PartyLineOf(PoliticsData p, ActState a) =>
        p.Parties.Length > 0 && a.Def >= 0 ? p.Acts[a.Def].PartyLine : null;

    /// <summary>
    /// Lean of the bloc (interest f, party q) on an Act: its interest's stake, pulled toward the party line on a party
    /// question: (1−c)·stake + c·line. On a free vote every bloc of an interest leans as the interest does.
    /// </summary>
    internal static Fixed BlocLean(PoliticsData p, ActState a, int f, int q)
    {
        var line = PartyLineOf(p, a);
        if (line is null) return a.Stakes[f];
        return (Fixed.One - p.PartyCohesion) * a.Stakes[f] + p.PartyCohesion * line[q];
    }

    /// <summary>Seat-weighted lean of a whole interest across its party blocs (= its stake on a free vote).</summary>
    internal static Fixed InterestLean(PoliticsData p, ActState a, int f)
    {
        if (PartyLineOf(p, a) is null) return a.Stakes[f];
        Fixed l = Fixed.Zero;
        for (int q = 0; q < p.Parties.Length; q++) l += p.Factions[f].PartyShare[q] * BlocLean(p, a, f, q);
        return l;
    }

    /// <summary>Tullock share S = (B_pro + x_pro)^r / [(B_pro + x_pro)^r + (B_con + x_con)^r], blocking cheaper by BlockAdvantage.</summary>
    internal static Fixed ContestShare(GameData data, WorldState s, ActState a, Fixed[]? m)
    {
        var p = data.Politics; var ps = s.Politics;
        Fixed bp = Fixed.Zero, bc = Fixed.Zero;
        if (a.Kind != ActKind.Private)
            for (int f = 0; f < p.Factions.Length; f++)
            {
                Fixed w = ps.FactionSeats[f] * p.Factions[f].Organisation;
                if (PartyLineOf(p, a) is null) { if (a.Stakes[f] > Fixed.Zero) bp += w * a.Stakes[f]; else bc -= w * a.Stakes[f]; continue; }
                for (int q = 0; q < p.Parties.Length; q++)   // on a party question each bloc organises on its own lean
                {
                    Fixed l = BlocLean(p, a, f, q), wq = w * p.Factions[f].PartyShare[q];
                    if (l > Fixed.Zero) bp += wq * l; else bc -= wq * l;
                }
            }
        bp = bp * p.BaseOrganisedPounds;
        bc = bc * p.BaseOrganisedPounds;
        int actIx = ps.Acts.IndexOf(a);
        for (int f = 0; f < ps.FirmCount; f++)
        {
            Fixed mult = m is null ? Fixed.One : m[f];
            int seats = ps.Boroughs[f] + ps.Seats[f];
            Fixed seatEffort = p.BoroughSeatEffortPounds * Fixed.FromInt(seats);
            Fixed pro = a.EffortPro[f] + (a.Stance[f] > 0 ? seatEffort : Fixed.Zero);
            Fixed con = a.EffortCon[f] + (a.Stance[f] < 0 ? seatEffort : Fixed.Zero);
            foreach (var l in ps.Leagues)
                if (l.Act == actIx && l.Members[f])
                {
                    if (l.Side > 0) pro = pro * p.LeagueMemberMult; else con = con * p.LeagueMemberMult;
                }
            bp += pro * mult;
            bc += con * mult;
        }
        bc = bc * p.BlockAdvantage;
        if (bp.Raw <= 0 && bc.Raw <= 0) return Fixed.Half;
        Fixed x = bp.Raw > 0 ? FixedMath.Pow(bp, p.TullockR) : Fixed.Zero;
        Fixed y = bc.Raw > 0 ? FixedMath.Pow(bc, p.TullockR) : Fixed.Zero;
        return x / (x + y);
    }

    internal static void Pass(GameData data, WorldState s, ActState a, int year)
    {
        var p = data.Politics; var ps = s.Politics;
        a.Stage = ActStage.Passed;
        a.PassedYear = year;
        ClearEfforts(a);
        switch (a.Kind)
        {
            case ActKind.Public:
            {
                var e = p.Acts[a.Def].Effects;
                foreach (var l in e.LeversOff) SetLever(data, s, l, false);
                foreach (var l in e.LeversOn) SetLever(data, s, l, true);
                bool shift = false;
                for (int f = 0; f < p.Factions.Length; f++) if (e.SeatShift[f].Raw != 0) { ps.FactionSeats[f] += e.SeatShift[f]; shift = true; }
                if (shift) PoliticsState.Normalise(ps.FactionSeats);
                ps.MoneyEffort = ps.MoneyEffort * e.MoneyEffortMultiplier;
                for (int g = 0; g < p.Groups.Length; g++) ps.Grievance[g] = Fixed.Max(Fixed.Zero, ps.Grievance[g] + e.GrievanceShift[g]);
                foreach (var (good, permille) in e.Duties) ps.DutyPermille[good] = permille;
                s.Log(-1, $"Parliament has passed the {a.Name} ({year}).");
                Press.PressSystem.Post(s, Press.WireKind.ActPassed, -1, -1, -1, year, a.Name);
                break;
            }
            case ActKind.Bill:
                if (a.Template == BillTemplate.Duty) ps.DutyPermille[a.Good] = (int)long.Max(ps.DutyPermille[a.Good], a.Permille);
                if (a.Template == BillTemplate.Burden && a.TargetFirm >= 0)
                {
                    int ix = a.TargetFirm * ps.FirmCount + a.Promoter;
                    ps.Hostility[ix] += Fixed.One;
                    ps.Notoriety[a.Promoter] += Fixed.FromInt(2);
                    s.Log(a.TargetFirm, $"Parliament has passed the {a.Name}, a burden on {s.Firms[a.TargetFirm].Name} promoted by {s.Firms[a.Promoter].Name}.");
                }
                else if (a.Template is BillTemplate.Bounty or BillTemplate.Duty) ps.Notoriety[a.Promoter] += Fixed.One;
                s.Log(a.Promoter, $"Parliament has passed {s.Firms[a.Promoter].Name}'s bill, the {a.Name} ({year}).");
                Press.PressSystem.Post(s, Press.WireKind.BillPassed, a.Promoter, -1, -1, year, a.Name);
                break;
            case ActKind.Private when a.Line >= 0:
                Lines.LineSystem.Authorise(data, s, a.Line);
                break;
            case ActKind.Private:
                ps.ExtraPlots.Add(new ExtraPlot(a.City, a.PlotKind, a.Promoter));
                s.Log(a.Promoter, $"Royal assent for {a.Name}: a new {GameData.PlotKindNames[a.PlotKind]} plot in {data.Cities[a.City].Name} is yours to build on.");
                break;
        }
    }

    private static void SetLever(GameData data, WorldState s, int lever, bool on)
    {
        var p = data.Politics; var ps = s.Politics;
        if (ps.LeverOn[lever] == on) return;
        ps.LeverOn[lever] = on;
        if (!on && lever == p.BoroughLever)
        {
            for (int f = 0; f < ps.FirmCount; f++)
                if (ps.Boroughs[f] > 0) { ps.Boroughs[f] = 0; StatusBridge.SeatsChanged(s, f); s.Log(f, "Reform has disfranchised your pocket boroughs."); }
        }
        if (!on && lever == p.PlaceLever)
            for (int f = 0; f < ps.FirmCount; f++)
                if (ps.Places[f] > 0) { ps.Places[f] = 0; s.Log(f, "Your places have been abolished."); }
    }

    // ---------------------------------------------------------------- grievance, threat, unrest

    internal static void UpdateGrievance(GameData data, PoliticsState ps, int year)
    {
        var p = data.Politics;
        for (int g = 0; g < p.Groups.Length; g++)
        {
            Fixed v = p.GrievancePersistence * ps.Grievance[g] + p.BreadSensitivity * ps.BreadExcess * p.Groups[g].BreadIncidence;
            for (int l = 0; l < p.Levers.Length; l++)
            {
                if (!ps.LeverOn[l]) continue;
                Fixed usage = Fixed.One;
                if (l == p.BoroughLever && p.Boroughs.Count > 0) usage += Fixed.Ratio(ps.BoroughsSold, p.Boroughs.Count);
                if (l == p.PlaceLever && p.Places.Count > 0) usage += Fixed.Ratio(ps.PlacesTaken, p.Places.Count);
                v += p.Levers[l].Visibility * p.Levers[l].Incidence[g] * usage;
            }
            foreach (var a in ps.Acts)
                if (a.Stage == ActStage.Passed && a.Template is BillTemplate.Bounty or BillTemplate.Duty && a.Good >= 0 && p.GoodFaction[a.Good] == p.LandedFaction)
                    v += p.ConsumerStake * Fixed.Ratio(a.Permille, 1000) * p.Groups[g].BreadIncidence;
            ps.Grievance[g] = v;
        }
        Fixed sum = Fixed.Zero;
        for (int g = 0; g < p.Groups.Length; g++) sum += p.Groups[g].Weight * ps.Grievance[g];
        ps.Threat = Logistic(p.ThreatKappa * (sum - p.ThreatMidpoint));
    }

    private static void Unrest(GameData data, WorldState s, int year)
    {
        var p = data.Politics; var ps = s.Politics;
        Fixed riot = ps.UnrestRng.NextUnit(), rev = ps.UnrestRng.NextUnit(); // fixed two draws per session
        if (riot < p.RiotScale * ps.Threat)
        {
            int target = -1; Fixed best = Fixed.Zero;
            for (int f = 0; f < s.Firms.Count; f++)
            {
                if (s.Firms[f].Bankrupt) continue;
                long n = 0; foreach (var b in s.Buildings) if (b.Firm == f) n++;
                Fixed score = ps.Notoriety[f] + Fixed.FromDecimal(0.1m) * Fixed.FromInt(n);
                if (target < 0 || score > best) { target = f; best = score; }
            }
            if (target >= 0)
            {
                var t = s.Firms[target];
                long damage = PlantValue(data, s, target) * p.RiotDamagePermille / 1000;
                t.Cash -= damage; t.ProductionCostsThisMonth += damage;
                ps.Notoriety[target] = ps.Notoriety[target] / Fixed.FromInt(2);
                s.Log(target, $"Rioters have attacked {t.Name}'s works, doing {Money.Format(damage)} of damage.");
            }
            else s.Log(-1, "Riots in the manufacturing districts.");
        }
        Fixed t2 = ps.Threat * ps.Threat;
        if (!ps.Revolution && rev < p.RevolutionScale * t2 * t2)
        {
            ps.Revolution = true;
            for (int l = 0; l < p.Levers.Length; l++) SetLever(data, s, l, false);
            if (p.RadicalFaction >= 0) { ps.FactionSeats[p.RadicalFaction] += Fixed.FromDecimal(0.25m); PoliticsState.Normalise(ps.FactionSeats); }
            for (int f = 0; f < s.Firms.Count; f++)
            {
                var firm = s.Firms[f];
                if (firm.Bankrupt || firm.Cash <= 0 || StatusBridge.Sigma(data, s, f) < Fixed.FromDecimal(0.75m)) continue;
                long take = firm.Cash * p.RevolutionExpropriationPermille / 1000;
                firm.Cash -= take;
                s.Log(f, $"Revolution: the new government has expropriated {Money.Format(take)} from {firm.Name}.");
            }
            for (int g = 0; g < p.Groups.Length; g++) ps.Grievance[g] = ps.Grievance[g] * Fixed.FromDecimal(0.3m);
            s.Log(-1, $"Revolution in {year}: the old order has fallen.");
        }
    }

    internal static long PlantValue(GameData data, WorldState s, int firm)
    {
        long plant = 0;
        foreach (var b in s.Buildings)
            if (b.Firm == firm)
                for (int l = 1; l <= b.Level; l++) plant += data.BuildingTypes[b.Type].BuildCostFarthings * l / 2;
        return plant;
    }

    private static void Seats(GameData data, WorldState s, int year)
    {
        var p = data.Politics; var ps = s.Politics;
        for (int f = 0; f < ps.FirmCount; f++)
        {
            Fixed u = ps.SeatRng.NextUnit(); // one draw per firm per session
            bool changed = false;
            if (ps.Seats[f] > 0 && year >= ps.SeatExpiryYear[f]) { ps.Seats[f] = 0; changed = true; s.Log(f, "Parliament has been dissolved; your family's seat is lost until you stand again."); }
            if (ps.StandingForSeat[f])
            {
                ps.StandingForSeat[f] = false;
                Fixed chance = Fixed.Clamp(p.SeatBaseChance + p.SeatSigmaWeight * StatusBridge.Sigma(data, s, f) + Press.PressSystem.TakeSeatBonus(s, f),
                    Fixed.Zero, Fixed.FromDecimal(0.95m)); // + press campaigns (ADR-030)
                if (u < chance && ps.Seats[f] < p.Seats.MaxSeatsPerFamily)
                {
                    ps.Seats[f]++; ps.SeatExpiryYear[f] = year + 7; changed = true;
                    s.Log(f, $"{s.Firms[f].Name}'s candidate has been returned to Parliament.");
                    Press.PressSystem.Post(s, Press.WireKind.Elected, f, -1, -1, year, s.Firms[f].Name);
                }
                else s.Log(f, $"{s.Firms[f].Name}'s candidate lost the election.");
            }
            if (changed) StatusBridge.SeatsChanged(s, f);
        }
    }

    // ---------------------------------------------------------------- Great Debates

    internal static int[] HumanSeats(WorldState s)
    {
        var seats = new List<int>();
        foreach (var f in s.Firms) if (!f.IsAi && !f.Bankrupt) seats.Add(f.Index);
        return seats.ToArray();
    }

    private static void OpenNextDebate(GameData data, WorldState s)
    {
        var ps = s.Politics;
        if (ps.Debate != null || ps.DebateQueue.Count == 0) return;
        int act = ps.DebateQueue[0];
        ps.DebateQueue.RemoveAt(0);
        var seats = HumanSeats(s);
        if (seats.Length == 0) { Resolve(data, s, act, null); OpenNextDebate(data, s); return; }
        ps.Debate = new Debate
        {
            Act = act, Phase = DebatePhase.Pledge, Seats = seats, Bids = seats.Select(_ => new SeatSpeech()).ToArray(),
            Draw = ps.Acts[act].PendingDraw, OpenedTick = s.Tick,
        };
        s.Log(-1, $"Great Debate: the {ps.Acts[act].Name} comes to a division. The country waits on Parliament.");
    }

    internal static int SeatOf(Debate d, int firm) => Array.IndexOf(d.Seats, firm);

    /// <summary>Move the open debate on one phase, and resolve it after the rebuttals.</summary>
    internal static void Advance(GameData data, WorldState s)
    {
        var ps = s.Politics; var d = ps.Debate!;
        switch (d.Phase)
        {
            case DebatePhase.Pledge: d.Phase = DebatePhase.Speech; break;
            case DebatePhase.Speech:
                bool anySpoke = d.Bids.Any(b => b.Spoke);
                if (anySpoke) d.Phase = DebatePhase.Rebuttal; else Close(data, s);
                break;
            case DebatePhase.Rebuttal: Close(data, s); break;
        }
    }

    internal static void AutoAdvance(GameData data, WorldState s)
    {
        var d = s.Politics.Debate;
        if (d is null) return;
        bool done = d.Phase switch
        {
            DebatePhase.Pledge => d.Bids.All(b => b.Pledged),
            DebatePhase.Speech => d.Bids.All(b => b.Spoke || b.Abstained),
            _ => d.Bids.All(b => b.Rebutted || b.Abstained || !b.Spoke),
        };
        if (done) { Advance(data, s); AutoAdvance(data, s); }
    }

    private static void Close(GameData data, WorldState s)
    {
        var ps = s.Politics; var d = ps.Debate!;
        var p = data.Politics;
        var m = Enumerable.Repeat(Fixed.One, ps.FirmCount).ToArray();
        for (int i = 0; i < d.Seats.Length; i++)
        {
            m[d.Seats[i]] = Persuasion.Multiplier(data, s, d, i);
            // A born orator carries a speech further (dynasty trait, via StatusQuery). Only when they spoke.
            if (d.Bids[i].Speech != null && !d.Bids[i].Abstained) m[d.Seats[i]] *= Dynasty.StatusQuery.Oratory(data, s, d.Seats[i]);
        }
        // Frame uses feed diminishing returns in later debates.
        for (int i = 0; i < d.Seats.Length; i++)
            if (d.Bids[i].Speech is { } sp && !d.Bids[i].Abstained)
                foreach (var fr in sp.Frames) { int k = p.FrameIndex(fr); if (k >= 0) ps.FrameUses[d.Seats[i] * p.Frames.Length + k]++; }
        ps.Debate = null;
        Resolve(data, s, d.Act, m, d);
        OpenNextDebate(data, s);
    }

    private static void Resolve(GameData data, WorldState s, int act, Fixed[]? m, Debate? d = null)
    {
        var p = data.Politics; var ps = s.Politics;
        var a = ps.Acts[act];
        int year = s.Year(data);
        var (hist, resources) = Logit(data, s, a, year, null);
        var (_, contest) = Logit(data, s, a, year, m);
        Fixed pd = Logistic(hist + contest + p.DivisionOffset);
        bool pass = a.PendingDraw < pd;
        var seats = d?.Seats ?? Array.Empty<int>();
        ps.LastDivision = new DivisionResult(act, year, pass, pd.MulRound(1000), hist + p.DivisionOffset, resources, contest - resources,
            seats.Select(f => (m?[f] ?? Fixed.One).MulRound(1000)).ToArray(), seats);
        a.LastProbabilityPermille = pd.MulRound(1000);
        s.Log(-1, $"Division on the {a.Name}: {(pass ? "the Ayes have it" : "the Noes have it")} ({pd.MulRound(100)}% expected).");
        a.PendingDraw = Fixed.Zero;
        if (pass) Pass(data, s, a, year); else Fail(data, s, a);
    }

    // ---------------------------------------------------------------- helpers for commands

    /// <summary>Effort in pounds that spending <paramref name="farthings"/> buys this firm now (money conversion × status multiplier).</summary>
    internal static Fixed EffortFor(GameData data, WorldState s, int firm, long farthings) =>
        Pounds(farthings) * s.Politics.MoneyEffort * (Fixed.One + data.Politics.StatusEffortWeight * StatusBridge.Sigma(data, s, firm));

    internal static long BoroughPrice(GameData data, WorldState s)
    {
        var p = data.Politics;
        Fixed growth = Fixed.One;
        for (int i = 0; i < s.Politics.BoroughsSold; i++) growth = growth * (Fixed.One + p.BoroughPriceGrowth);
        return growth.MulRound(p.Boroughs.PriceFarthings);
    }

    internal static int ActIndex(PoliticsState ps, string id)
    {
        for (int i = 0; i < ps.Acts.Count; i++) if (ps.Acts[i].Id == id) return i;
        return -1;
    }
}
