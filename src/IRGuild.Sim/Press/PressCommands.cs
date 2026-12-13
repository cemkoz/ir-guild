using IRGuild.Sim.Commands;
using IRGuild.Sim.Data;
using IRGuild.Sim.Numerics;
using IRGuild.Sim.Politics;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Press;

// Newspapers (ADR-030). Paid pieces are charged now and printed in the next weekly issue; effects apply when printed and depend only
// on the structured fields. Headline and Text are printed as written (capped, control characters stripped) and never read.

public abstract record PressCommand(long Tick, string Firm) : SimCommand(Tick)
{
    internal sealed override void Apply(GameData data, WorldState s)
    {
        var f = s.Firms.FirstOrDefault(x => x.Id == Firm);
        if (data.Press is null || !s.Press.Enabled) { Reject(s, f, "there are no newspapers in this scenario."); return; }
        if (f is null || f.Bankrupt) { Reject(s, f, "unknown or bankrupt firm."); return; }
        var err = Run(data, s, f);
        if (err != null) Reject(s, f, err);
    }

    internal abstract string? Run(GameData data, WorldState s, Firm f);

    private protected static int PaperOf(GameData data, string id, out string? err)
    {
        int j = data.Press!.PaperIndex(id);
        err = j < 0 ? $"no newspaper '{id}'." : null;
        return j;
    }

    private protected static int SideOf(string side) => side switch { "pro" or "aye" or "for" => 1, "con" or "no" or "against" => -1, _ => 0 };
}

/// <summary>An advert for a consumer good: builds the house's brand premium on its own sales in the paper's reach.</summary>
public sealed record PlaceAdvertCommand(long Tick, string Firm, string Paper, string Good, int Intensity, string? Headline = null, string? Text = null)
    : PressCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        int j = PaperOf(data, Paper, out var err); if (j < 0) return err;
        int g = -1; for (int i = 0; i < data.Goods.Count; i++) if (data.Goods[i].Id == Good) g = i;
        if (g < 0) return $"unknown good '{Good}'.";
        if (data.Goods[g].HouseholdDemandPer1000PerMonth.Raw <= 0) return $"nobody buys {data.Goods[g].Name.ToLowerInvariant()} from a newspaper advertisement.";
        return PressSystem.Place(data, s, f, new PressPiece { Kind = PieceKind.Advert, Paper = j, Intensity = Intensity, Good = g, Headline = Headline ?? "", Body = Text ?? "" });
    }
}

/// <summary>An attack on a rival house. Charge (an id from newspapers.json charges) only picks the label and template.</summary>
public sealed record PrintAttackCommand(long Tick, string Firm, string Paper, string Target, string Charge, int Intensity, string? Headline = null, string? Text = null)
    : PressCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        int j = PaperOf(data, Paper, out var err); if (j < 0) return err;
        var t = s.Firms.FirstOrDefault(x => x.Id == Target);
        if (t is null || t.Bankrupt) return "unknown or bankrupt house.";
        if (t.Index == f.Index) return "a house does not attack itself in print.";
        int charge = data.Press!.File.Charges.IndexOf(Charge);
        return PressSystem.Place(data, s, f, new PressPiece
        {
            Kind = PieceKind.Attack, Paper = j, Intensity = Intensity, Target = t.Index, Charge = charge, Headline = Headline ?? "", Body = Text ?? "",
        });
    }
}

/// <summary>A political campaign: Kind "act" (Act id, Side pro/con) moves the Act's opinion; Kind "seat" helps the house's own candidate.</summary>
public sealed record PrintCampaignCommand(long Tick, string Firm, string Paper, string Kind, string? Act, string? Side, int Intensity,
    string? Headline = null, string? Text = null) : PressCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        int j = PaperOf(data, Paper, out var err); if (j < 0) return err;
        if (!data.Politics.Enabled) return "there is no Parliament in this scenario.";
        if (Kind == "seat")
        {
            if (!s.Politics.StandingForSeat[f.Index]) return "your house is not standing for a seat; stand first.";
            return PressSystem.Place(data, s, f, new PressPiece { Kind = PieceKind.Campaign, Seat = true, Paper = j, Intensity = Intensity, Side = 1, Headline = Headline ?? "", Body = Text ?? "" });
        }
        if (Kind != "act") return "kind must be \"act\" or \"seat\".";
        int side = SideOf(Side ?? "");
        if (side == 0) return "side must be \"pro\" or \"con\".";
        int a = PoliticsSystem.ActIndex(s.Politics, Act ?? "");
        if (a < 0) return $"no Act '{Act}'.";
        if (s.Politics.Acts[a].Stage is ActStage.Passed or ActStage.Lapsed) return $"the {s.Politics.Acts[a].Name} is settled.";
        return PressSystem.Place(data, s, f, new PressPiece { Kind = PieceKind.Campaign, Paper = j, Intensity = Intensity, Act = a, Side = side, Headline = Headline ?? "", Body = Text ?? "" });
    }
}

/// <summary>A wedding, birth or death notice for an open family event (see the snapshot's open notices). Adds standing.</summary>
public sealed record PlaceNoticeCommand(long Tick, string Firm, string Paper, long Notice, string? Text = null) : PressCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        int j = PaperOf(data, Paper, out var err); if (j < 0) return err;
        var n = s.Press.Notices.FirstOrDefault(x => x.Id == Notice);
        if (n is null || n.Firm != f.Index) return "no open family event for a notice (they close after three months).";
        if (n.Used[j]) return "a notice has already been placed in that paper.";
        var r = PressSystem.Place(data, s, f, new PressPiece { Kind = PieceKind.Notice, Paper = j, Intensity = 1, Notice = n.Id, Body = Text ?? "" });
        if (r is null) n.Used[j] = true;
        return r;
    }
}

/// <summary>Buy a newspaper from its proprietors at its value. Only an unowned paper can be bought.</summary>
public sealed record BuyNewspaperCommand(long Tick, string Firm, string Paper) : PressCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        int j = PaperOf(data, Paper, out var err); if (j < 0) return err;
        var p = s.Press.Papers[j];
        string name = data.Press!.File.Papers[j].Name;
        if (!PressSystem.Active(data, s, j)) return $"{name} is not yet published.";
        if (p.Owner == f.Index) return $"your house already owns {name}.";
        if (p.Owner >= 0) return $"{name} belongs to {s.Firms[p.Owner].Name}.";
        long price = PressSystem.Value(data, s, j);
        if (f.Spendable < price) return $"not enough cash or credit to buy {name} ({Money.Format(price)}).";
        f.Cash -= price;
        f.InvestmentThisMonth += price;
        p.Owner = f.Index;
        s.Log(f.Index, $"{f.Name} buys {name} for {Money.Format(price)}.");
        return null;
    }
}

/// <summary>Sell an owned newspaper back to the proprietors at its value. The paper returns to its old line.</summary>
public sealed record SellNewspaperCommand(long Tick, string Firm, string Paper) : PressCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        int j = PaperOf(data, Paper, out var err); if (j < 0) return err;
        var p = s.Press.Papers[j];
        if (p.Owner != f.Index) return "your house does not own that paper.";
        long price = PressSystem.Value(data, s, j);
        f.Cash += price;
        p.Owner = -1; p.Causes.Clear(); p.Lean = data.Press!.Lean[j];
        s.Log(f.Index, $"{f.Name} sells {data.Press.File.Papers[j].Name} for {Money.Format(price)}.");
        return null;
    }
}

/// <summary>An owner sets the paper's lean (−1000 Whig … +1000 Tory, per mille) and up to two causes ("act_id:pro" or "act_id:con").</summary>
public sealed record SetEditorialLineCommand(long Tick, string Firm, string Paper, int LeanPermille, string[]? Causes = null) : PressCommand(Tick, Firm)
{
    internal override string? Run(GameData data, WorldState s, Firm f)
    {
        int j = PaperOf(data, Paper, out var err); if (j < 0) return err;
        var p = s.Press.Papers[j];
        if (p.Owner != f.Index) return "only the proprietor sets the editorial line.";
        if (LeanPermille is < -1000 or > 1000) return "lean must be between -1000 and 1000.";
        var causes = new List<(string, int)>();
        foreach (var c in Causes ?? Array.Empty<string>())
        {
            int k = c.LastIndexOf(':');
            if (k <= 0) return $"cause '{c}' must be \"act:pro\" or \"act:con\".";
            string act = c.Substring(0, k);
            int side = SideOf(c.Substring(k + 1));
            if (side == 0 || PoliticsSystem.ActIndex(s.Politics, act) < 0) return $"cause '{c}' names no Act or side.";
            causes.Add((act, side));
        }
        if (causes.Count > 2) return "at most two causes.";
        p.Lean = Fixed.Ratio(LeanPermille, 1000);
        p.Causes = causes;
        return null;
    }
}
