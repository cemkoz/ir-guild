using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using IRGuild.Sim;
using IRGuild.Sim.Commands;

namespace IRGuild.Client;

/// <summary>
/// The Ledger's Loans section (ADR-014): rows for the money market, trade credit, each contract, each bank within reach,
/// and the mortgage and partner offers; the folio of the selected row shows its terms and the actions it allows.
/// </summary>
public partial class Main
{
    private bool _billRenew = true;

    private static string Pct(long permille) =>
        (permille / 10.0).ToString(permille % 10 == 0 ? "0" : "0.0", CultureInfo.InvariantCulture) + "%";

    private string TickDate(long tick)
    {
        var d = _game!.Data;
        int year = d.Economy.StartYear + (int)(tick / GameClock.DaysPerYear);
        int month = (int)(tick % GameClock.DaysPerYear / GameClock.DaysPerMonth);
        return $"{Ui.MonthName(month)} {year}";
    }

    private static string KindName(string kind) => kind switch
    {
        "bill" => "Bill of exchange", "overdraft" => "Overdraft", "mortgage" => "Mortgage", _ => "Partner's capital",
    };

    private Control LedgerLoans(VBoxContainer list)
    {
        var g = _game!;
        var c = g.Snap.Credit;
        if (c is null) return EmptyFolio("No banks", "No lenders available.");
        var offers = c.OffersFor(g.Me);
        var mine = c.Loans.Where(l => l.Firm == g.Me).ToList();
        var fc = c.Firms.First(f => f.Firm == g.Me);
        var widths = new float[] { 110, 90 };

        var cond = c.Conditions;
        list.AddChild(LedgerRow("mkt", null, cond.Panic ? "Money market: PANIC" : "Money market",
            cond.Panic ? cond.PanicLabel ?? "" : cond.UsuryCapPermille is { } cap ? $"Usury laws: no more than {Pct(cap)}" : "Usury laws repealed",
            new (string, Color?)[] { ($"Bank Rate {Pct(cond.BankRatePermille)}", cond.Panic ? Palette.Umber : null), (cond.Panic ? $"{cond.AvailabilityPermille / 10}% lent" : "", Palette.Umber) }, widths));
        list.AddChild(LedgerRow("tc", null, "Trade credit", "Your suppliers' book credit, about two months of purchases",
            new (string, Color?)[] { (Ui.Money(fc.TradeCreditLimit), null), (fc.TradeCreditUsed > 0 ? "−" + Ui.Money(fc.TradeCreditUsed) : "unused", fc.TradeCreditUsed > 0 ? UiTheme.Bad : UiTheme.InkSoft) }, widths));

        list.AddChild(LedgerColumnHeads("YOUR CONTRACTS", widths, "AMOUNT", "DUE"));
        if (mine.Count == 0) list.AddChild(Ui.Label("No outstanding contracts.", 13, UiTheme.InkSoft, true));
        foreach (var l in mine)
            list.AddChild(LedgerRow("loan" + l.Id.ToString(CultureInfo.InvariantCulture), null, KindName(l.Kind), l.Lender + (l.Kind == "partner" ? $" · {Pct(l.ProfitSharePermille)} of profit" : $" · {Pct(l.RatePermille)}"),
                new (string, Color?)[] { (Ui.Money(l.Principal), null), (l.DueTick >= 0 && l.Kind != "overdraft" ? TickDate(l.DueTick) : l.Kind == "overdraft" ? "yearly" : "–", l.Notice ? UiTheme.Bad : null) }, widths));

        list.AddChild(LedgerColumnHeads("BANKS WITHIN REACH", widths, "OVERDRAFT", "BILLS"));
        foreach (var o in offers?.Banks ?? Array.Empty<BankOfferSnapshot>())
        {
            var b = c.Banks.First(x => x.Id == o.Bank);
            list.AddChild(LedgerRow("bank" + b.Id, null, b.Name, $"{g.City(b.City).Name} · " + (o.HasAccount ? $"your account {o.RelationshipMonths} months" : "no account"),
                new (string, Color?)[] { (o.OverdraftLimit > 0 ? Ui.Money(o.OverdraftLimit) : "–", null), (o.BillFace > 0 ? Ui.Money(o.BillFace) : "–", null) }, widths));
        }
        list.AddChild(LedgerColumnHeads("OTHER LENDERS", widths, "UP TO", ""));
        long bestMortgage = offers?.Mortgages.Max(m => m.MaxPrincipal) ?? 0;
        list.AddChild(LedgerRow("mortgage", null, "Mortgage land or works", "From an attorney's client, 5 to 20 years",
            new (string, Color?)[] { (bestMortgage > 0 ? Ui.Money(bestMortgage) : "–", null), ("", null) }, widths));
        long bestPartner = Math.Max(offers?.KinCapital ?? 0, offers?.SleepingCapital ?? 0);
        list.AddChild(LedgerRow("partner", null, "Take a partner", "In-laws or a sleeping partner, for a share of profit",
            new (string, Color?)[] { (bestPartner > 0 ? Ui.Money(bestPartner) : "–", null), ("", null) }, widths));

        _ledgerRow ??= "mkt";
        if (_ledgerRow == "tc") return TradeCreditFolio(fc);
        if (_ledgerRow.StartsWith("loan", StringComparison.Ordinal))
        {
            var l = mine.FirstOrDefault(x => "loan" + x.Id.ToString(CultureInfo.InvariantCulture) == _ledgerRow);
            if (l != null) return LoanFolio(l);
        }
        if (_ledgerRow.StartsWith("bank", StringComparison.Ordinal) && offers != null)
        {
            var o = offers.Banks.FirstOrDefault(x => "bank" + x.Bank == _ledgerRow);
            if (o != null) return BankFolio(c.Banks.First(b => b.Id == o.Bank), o, offers);
        }
        if (_ledgerRow == "mortgage" && offers != null) return MortgageFolio(offers);
        if (_ledgerRow == "partner" && offers != null) return PartnerFolio(offers);
        _ledgerRow = "mkt";
        return MoneyMarketFolio(c);
    }

    private static VBoxContainer FolioHead(string kicker, string title, string text)
    {
        var col = Ui.Column(14);
        col.AddChild(Ui.Label(kicker, 12, UiTheme.InkSoft));
        col.AddChild(Ui.Label(title, 30, UiTheme.Ink, true));
        if (text != "") col.AddChild(Ui.Label(text, 15, UiTheme.InkSoft, true));
        return col;
    }

    private static HBoxContainer Figs(params (string label, string value, Color color)[] figs)
    {
        var row = Ui.Row();
        row.AddThemeConstantOverride("separation", 36);
        foreach (var (l, v, c) in figs) row.AddChild(LedgerFig(l, v, c));
        return row;
    }

    private Control MoneyMarketFolio(CreditSnapshot c)
    {
        var k = c.Conditions;
        string regime = k.UsuryCapPermille is { } cap
            ? $"The usury laws forbid interest above {Pct(cap)}{(k.BillsExempt ? " (short bills are now exempt)" : "")}. When money is short, bankers cannot charge more, so they lend less: lines are cut and bills refused."
            : "The usury laws are repealed. When money is short, Bank Rate rises and credit gets dearer rather than vanishing.";
        var col = FolioHead("LOANS", k.Panic ? "Panic in the money market" : "The money market",
            (k.Panic ? $"{k.PanicLabel}. For about {k.PanicMonthsLeft} more month(s) bankers lend only {k.AvailabilityPermille / 10}% of what they normally would, renewals are uncertain, and weak banks may stop payment. " : "")
            + regime);
        col.AddChild(Figs(("BANK RATE", Pct(k.BankRatePermille), UiTheme.Ink), ("OVERDRAFT", Pct(k.OverdraftRatePermille), UiTheme.Ink),
            ("BILLS", Pct(k.BillRatePermille), UiTheme.Ink), ("MORTGAGE", Pct(k.MortgageRatePermille), UiTheme.Ink)));
        if (k.ShadowRatePermille > k.OverdraftRatePermille)
            col.AddChild(Ui.Label($"Without the cap, money would cost {Pct(k.ShadowRatePermille)}.", 14, Palette.Umber, true));
        int alive = c.Banks.Count(b => !b.Failed), failed = c.Banks.Count(b => b.Failed);
        col.AddChild(Ui.Label($"{alive} banks open across the country{(failed > 0 ? $", {failed} have failed since 1770" : "")}. "
            + (k.LastPanicYear > 0 ? $"Last panic: {k.LastPanicYear}, when {k.LastPanicBankFailures} of {k.LastPanicBanksAtStart} banks stopped payment." : "No panic yet."), 14, UiTheme.InkSoft, true));
        col.AddChild(Ui.Label("Every contract has a fixed cost to arrange. Credit is limited by your banks' size, your account's age, your family's standing and what you can pledge.", 13, UiTheme.InkSoft, true));
        return col;
    }

    private Control TradeCreditFolio(FirmCreditSnapshot fc)
    {
        var col = FolioHead("LOANS", "Trade credit",
            "Suppliers let you pay for goods some weeks after delivery. It needs no contract and grows with what you buy, but it is dear: you forgo the discount for prompt payment. "
            + "You draw on it when your cash runs below zero beyond your overdrafts. In a panic suppliers shorten their terms.");
        var me = _game!.Player;
        long gap = -me.Cash - me.CreditLimit;
        int limit = _game.Data.Scenario.BankruptcyMonths;
        col.AddChild(Figs(("TREASURY", Ui.Money(me.Cash), UiTheme.Ink), ("TOTAL CREDIT", Ui.Money(me.CreditLimit), UiTheme.Ink),
            (gap > 0 ? "EXCESS" : "HEADROOM", Ui.Money(Math.Abs(gap)), gap > 0 ? UiTheme.Bad : Palette.Prussian)));
        col.AddChild(Ui.Label(gap > 0
            ? $"Beyond the limit for {me.MonthsInDebt} of {limit} monthly checks. Raise {Ui.Money(gap)} by the next check to reset the count. At {limit} the house goes bankrupt."
            : $"Within the limit. The counter resets at the next monthly check. Bankruptcy follows {limit} consecutive checks beyond credit.",
            14, gap > 0 ? UiTheme.Bad : UiTheme.InkSoft, true));
        col.AddChild(Figs(("LIMIT", Ui.Money(fc.TradeCreditLimit), UiTheme.Ink), ("USED", Ui.Money(fc.TradeCreditUsed), fc.TradeCreditUsed > 0 ? UiTheme.Bad : UiTheme.Ink),
            ("COST", Pct(_game!.Snap.Credit!.Conditions.TradeCreditCostPermille) + " a year", UiTheme.Ink)));
        col.AddChild(Figs(("DEBT / ASSETS", Pct(fc.DebtToAssetsPermille), UiTheme.Ink),
            ("OVERDRAWN", Ui.Money(fc.Overdrawn), UiTheme.Ink), ("BILLS", Ui.Money(fc.Bills), UiTheme.Ink),
            ("MORTGAGES", Ui.Money(fc.Mortgages), UiTheme.Ink)));
        return col;
    }

    private Control LoanFolio(LoanSnapshot l)
    {
        var g = _game!;
        string text = l.Kind switch
        {
            "bill" => $"A {l.TenorMonths}-month bill discounted with {l.Lender}. You had the money at once, less the discount; the full face is due {TickDate(l.DueTick)}."
                + (l.Renew ? " You have asked the bank to renew it: it will, unless it fails, your sales shrink, or a panic makes it refuse." : " It will be paid off from cash."),
            "overdraft" => $"A line at {l.Lender}: draw on it by letting cash run below zero. Interest on what you draw, commission yearly on the limit, reviewed {TickDate(l.DueTick)}."
                + (l.Available < l.Principal ? $" The panic has cut it to {Ui.Money(l.Available)}." : ""),
            "mortgage" => $"Borrowed on {(l.CollateralLand ? "the family's land" : "a works")} from {l.Lender}. Interest monthly; the principal is due {TickDate(l.DueTick)} and is usually renewed, but not in a panic. "
                + "Fall behind for three months and the lender forecloses.",
            _ => $"{l.Lender} put in capital for {Pct(l.ProfitSharePermille)} of every month's operating profit, for as long as it stays in."
                + (l.Notice ? $" Your partner has given notice: the capital is due {TickDate(l.DueTick)}." : " You may buy them out at par."),
        };
        var col = FolioHead("CONTRACT", KindName(l.Kind), text);
        col.AddChild(Figs((l.Kind == "overdraft" ? "LIMIT" : l.Kind == "partner" ? "CAPITAL" : "AMOUNT", Ui.Money(l.Principal), UiTheme.Ink),
            (l.Kind == "partner" ? "SHARE" : "RATE", l.Kind == "partner" ? Pct(l.ProfitSharePermille) : Pct(l.RatePermille), UiTheme.Ink),
            ("FEES PAID", Ui.Money(l.FeesPaid), UiTheme.Ink), (l.Kind == "partner" ? "PROFIT PAID" : "INTEREST PAID", Ui.Money(l.InterestPaid), UiTheme.Ink)));
        var acts = Ui.Row();
        if (l.Kind == "bill")
            acts.AddChild(Ui.Button(l.Renew ? "Do not renew" : "Ask to renew", () => g.Do(new SetBillRenewalCommand(g.Tick, g.Me, l.Id, !l.Renew))));
        string repay = l.Kind switch { "overdraft" => "Close the overdraft", "partner" => $"Buy out ({Ui.Money(l.Principal)})", _ => $"Repay now ({Ui.Money(l.Principal)})" };
        acts.AddChild(Ui.Button(repay, () => g.Do(new RepayLoanCommand(g.Tick, g.Me, l.Id)), null,
            l.Kind != "overdraft" && g.Player.Cash + g.Player.CreditLimit < l.Principal));
        col.AddChild(acts);
        return col;
    }

    private Control BankFolio(BankSnapshot b, BankOfferSnapshot o, CreditOffersSnapshot offers)
    {
        var g = _game!;
        var col = FolioHead("BANK", b.Name,
            $"{(b.Kind == "joint_stock" ? "A joint-stock bank" : "A private bank")} of {g.City(b.City).Name}, founded {b.FoundedYear}. "
            + $"It can lend about {Ui.Money(b.Capacity)} in all and has {Ui.Money(b.Lent)} out. It will not lend any one house more than a fraction of that.");
        if (!o.HasAccount)
        {
            col.AddChild(Ui.Label("You keep no account here. Opening one is free, but bankers lend only to customers they have known for a year.", 15, UiTheme.InkSoft, true));
            col.AddChild(Ui.Button("Open an account", () => g.Do(new OpenAccountCommand(g.Tick, g.Me, b.Id))));
            return col;
        }
        col.AddChild(Ui.Label($"Your account: {o.RelationshipMonths} months.", 15, UiTheme.Ink));
        var mineHere = g.Snap.Credit!.Loans.FirstOrDefault(l => l.Firm == g.Me && l.Bank == b.Id && l.Kind == "overdraft");
        col.AddChild(Ui.Heading("Overdraft"));
        if (o.OverdraftLimit > 0)
            col.AddChild(Ui.Button(mineHere is null ? $"Arrange an overdraft of {Ui.Money(o.OverdraftLimit)} (fee {Ui.Money(o.OverdraftFee)})" : $"Re-arrange your line at {Ui.Money(o.OverdraftLimit)} (fee {Ui.Money(o.OverdraftFee)})",
                () => g.Do(new ArrangeOverdraftCommand(g.Tick, g.Me, b.Id)), "Secured on your works and stock, scaled by your family's standing. Reviewed yearly for a commission.",
                g.Player.Cash + g.Player.CreditLimit < o.OverdraftFee));
        else col.AddChild(Ui.Label("No overdraft: " + o.OverdraftWhyNot + ".", 14, UiTheme.InkSoft, true));
        col.AddChild(Ui.Heading("Discount a bill"));
        if (o.BillFace > 0)
        {
            col.AddChild(Ui.Label($"Draw a bill on your customers for up to {Ui.Money(o.BillFace)} (about two months of sales). You get the money now less the discount and a fee of {Ui.Money(offers.BillFeeFarthings)} plus {offers.BillFeeBasisPoints / 100.0:0.##}%; the face is due at the end of the term.", 14, UiTheme.InkSoft, true));
            var row = Ui.Row();
            foreach (int tenor in offers.BillTenors)
                foreach (long amount in new[] { o.BillFace / 2 / 960 * 960, o.BillFace / 960 * 960 }.Distinct().Where(a => a > 0))
                    row.AddChild(Ui.Button($"{Ui.Money(amount)}, {tenor} months", () => g.Do(new DiscountBillCommand(g.Tick, g.Me, b.Id, amount, tenor, _billRenew))));
            col.AddChild(row);
            var renew = new CheckBox { Text = "Ask the bank to renew it when due", ButtonPressed = _billRenew };
            renew.Toggled += on => _billRenew = on;
            col.AddChild(renew);
        }
        else col.AddChild(Ui.Label("No bills: " + o.BillWhyNot + ".", 14, UiTheme.InkSoft, true));
        return col;
    }

    private Control MortgageFolio(CreditOffersSnapshot offers)
    {
        var g = _game!;
        var col = FolioHead("LOANS", "Mortgages",
            "Raise long money on property from an attorney's client. Land carries two-thirds of its value, a works a little over half its written-down value. "
            + "The attorney's fee is large, so mortgage seldom and for real sums. Interest is monthly, capped by the usury laws until 1854.");
        foreach (var m in offers.Mortgages)
        {
            col.AddChild(Ui.Heading(m.Label));
            if (m.MaxPrincipal <= 0) { col.AddChild(Ui.Label(m.WhyNot ?? "", 14, UiTheme.InkSoft, true)); continue; }
            col.AddChild(Ui.Label($"Up to {Ui.Money(m.MaxPrincipal)}; fee {Ui.Money(m.Fee)} on the full sum.", 14, UiTheme.InkSoft));
            var row = Ui.Row();
            foreach (int years in offers.MortgageTerms)
            {
                long amount = m.MaxPrincipal;
                long? bid = m.Building;
                row.AddChild(Ui.Button($"{Ui.Money(amount)} for {years} years", () => g.Do(new TakeMortgageCommand(g.Tick, g.Me, bid, amount, years))));
            }
            col.AddChild(row);
        }
        return col;
    }

    private Control PartnerFolio(CreditOffersSnapshot o)
    {
        var g = _game!;
        var col = FolioHead("LOANS", "Partners",
            $"Capital without interest: a partner takes a share of every month's operating profit instead, until bought out. The deed costs {Ui.Money(o.PartnerFee)}. "
            + "Kin by marriage are patient; a sleeping partner may take fright in a panic and give notice.");
        col.AddChild(Ui.Heading("Your in-laws"));
        if (o.KinCapital > 0)
            col.AddChild(Ui.Button($"Take {Ui.Money(o.KinCapital)} for {Pct(o.KinSharePermille)} of profit", () => g.Do(new TakePartnerCommand(g.Tick, g.Me, o.KinCapital, true))));
        else col.AddChild(Ui.Label(o.KinWhyNot ?? "", 14, UiTheme.InkSoft, true));
        col.AddChild(Ui.Heading("A sleeping partner"));
        if (o.SleepingCapital > 0)
        {
            var row = Ui.Row();
            foreach (long amount in new[] { o.SleepingCapital / 2 / 960 * 960, o.SleepingCapital / 960 * 960 }.Distinct().Where(a => a > 0))
                row.AddChild(Ui.Button($"Take {Ui.Money(amount)}", () => g.Do(new TakePartnerCommand(g.Tick, g.Me, amount, false))));
            col.AddChild(row);
            col.AddChild(Ui.Label($"The full sum would take {Pct(o.SleepingSharePermille)} of profit; half, a little under half that.", 13, UiTheme.InkSoft, true));
        }
        else col.AddChild(Ui.Label(o.SleepingWhyNot ?? "", 14, UiTheme.InkSoft, true));
        return col;
    }
}
