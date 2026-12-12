# IR Guild — UI v3.1: "Row, then folio" (information design)

> v3.1 (Cem: "still a smidge too dense"). Overrides below: **rows carry at most 3 figures** (the
> 4th moves into the folio); row height 72 px (was ~56), 12 px between rows; folio padding 32,
> 24 px between sections, body line height 1.45; descriptor line only on hover/selected rows;
> verdict chip is icon + word only (no border box); sheet width 600 px. One idea per line in folios:
> no inline parentheticals, ranges go on their own line under the figure.

Owner: Graphics. Status: v3 (2026-12-12), written in response to Cem's playtest notes. It extends
`ui-style-guide.md`: v2 §0 still governs sizes and money, and this file governs how information is
organised. Mocks are in `client/assets/ui/_mock_v3_*.png`.

## 1. The problem Cem named

Both too little and too much at once. The build list showed every building but nothing about any of
them: no workforce, no definition of a "batch", no future techs. The fix is not fewer things on
screen. It is **every option visible, each with only its decision-relevant figures, and the full
detail one click away in place.**

## 2. The pattern: Row → Folio → Ledger page

Every list in the game, whether buildings, goods, works, routes, rivals or family members, uses the
same three depths:

| Depth | Trigger | Shows | Rule |
|---|---|---|---|
| **Row** | always | icon · name · **2–3 salient figures** · a verdict chip · chevron ▸ | The figures are fixed per list type (§4) so the player learns where to look. Every option is listed, including locked ones. |
| **Folio** (inline expansion) | click the row or ▸ | The full detail in fixed sections: *What it does · Numbers · Needs · Outlook*. | Opens **in place**, pushing the rows below it down. Only one folio is open per list; opening another closes the first. Keyboard: ↑↓ to move, → to open, ← to close. |
| **Ledger page** | "Open full page ↗" in the folio | A full-screen page with history charts and sortable tables | For deep dives only. The map screen never carries a full table. |

Plus **glossary hovers**: any game term such as *batch*, *carriage*, *own-supply saving* or *base
supply* is set with a dotted underline. Hovering it shows a one-line definition plus the number
behind it. Example: "*Batch*: one production run. A spinning mill turns 120 lb raw cotton into
100 lb yarn per batch, 4 batches a week at full staff."

### Row anatomy (all lists)
```
[icon 40] Name                      fig1      fig2      fig3     [verdict]  ▸
          one-line descriptor (italic, ink_soft)
```
- Figures are right-aligned with tabular figures in Libre Franklin 18. Each column header is a caps label 13.
- **Verdict chip** is a single word with a colour and a shape: *Profitable* (verdigris ●),
  *Marginal* (gamboge ◆), *Loss-making* (vermilion ▼), *Locked* (ink_faint padlock),
  *Unavailable here* (hatched). It answers "is this worth a look?" at a glance.
- **Locked future options are listed too**, greyed, with what unlocks them and an *expected*
  date, which is only as precise as the player's intelligence allows (§5). This is how future techs become visible.

### Folio anatomy (all lists)
A `paper_light` card with 24 px padding, containing up to four sections, always in this order and
each optional:
1. **What it does**: a two-line plain-English description and a flow strip
   `inputs → [works] → outputs` with goods tokens and quantities **per batch**, plus batches per week.
2. **Numbers**: a small two-column table of cost, workforce (number × weekly wage), capacity,
   running cost, projected profit per month **as a range** (low–high from the last 12 months of
   prices), and payback in years.
3. **Needs**: the plot kind, inputs and where they would come from. Each input is flagged *own supply*
   (your works), *market here* or *must be carried from X*, together with the own-supply saving (§6).
4. **Outlook**: upgrades and techs relevant to this item (dated by intelligence quality), plus
   the commodity trends that move its profit, each linking to the commodity folio.

## 3. Projected profit must be honest

Show **ranges, not points**: `£38–£61 / month` (P10–P90 over the last 12 months of prices,
holding your current sourcing). Draw the range as a short horizontal bar under the figure. A wide
bar means a risky investment. That makes Cem's "which investments actually work" visible even before
the sim's prices settle down.

## 4. Screen-by-screen salient figures

| List | Row figures (in order) | Verdict basis | Folio extras |
|---|---|---|---|
| City › **Build** | Cost · Profit/month (range) · Payback (years) | projected profit at today's prices | Per-batch flow strip, wage bill, plot fit, own-supply map, locked upgrades |
| City › **Market** | Price · 12-month change · Your share of trade | price vs national mean | Base supply and demand volumes, your dent in %, link to commodity folio |
| Firm › **Works** | Profit last month · Utilisation % · Stock days | last 3 months' profit | Monthly P&L, input sourcing split (own vs market), own-supply saving to date |
| Firm › **Routes** | Goods/month · Margin per ton · Lag | margin after carriage | Shipments in transit, capacity used, alternative modes |
| **Markets** (national) | Best buy → best sell city · Spread · Trend | spread after carriage | City-by-city table (this is the one place a grid appears) |
| **Rivals** | Net worth · Main trade · Trend | threat to your markets | Their works list (as far as your intelligence shows), their known contracts |

## 5. Commodity folio (new ledger page per good)

Opened from any good's token, anywhere. It is **the centrepiece of the information economy** Cem wants.

```
┌ COTTON YARN ─────────────────────────────── [token] ── price £4.21 / 10 lb  ▲3% yr ┐
│ NATIONAL BOOK            base supply 410k lb/mo · base demand 395k · your share 2.1% │
├──────────────────────────────────────────────┬───────────────────────────────────────┤
│ PRICE, 10 YEARS (monthly) with P10–P90 band   │ SECULAR TRENDS  (moving the base)     │
│ ───────/\──────/‾‾‾\────                      │ ▲ Water-frame mills spread  +18%/dec  │
│                                               │   supply · in effect since 1771       │
│                                               │ ▲ Population growth  +9%/dec  demand  │
│                                               │ ◇ Mule spinning   likely c.1780–84    │
│                                               │   source: Liverpool merchant house    │
│                                               │ ? ░░░░░░░░░░░  unknown, needs a       │
│                                               │   London newspaper subscription       │
├──────────────────────────────────────────────┴───────────────────────────────────────┤
│ OUTLOOK  ──1771────1772────1773────1774──▶  (dated events, solid = confirmed,         │
│          dashed = likely, dotted = rumour; greyed future beyond your intelligence)  │
├──────────────────────────────────────────────────────────────────────────────────────┤
│ SUPPLY CHAIN  raw cotton ─▶ [yarn] ─▶ cotton cloth    your capacity at each stage     │
│ INTELLIGENCE SOURCES  Merchant house ✓ (+6 mo) · Newspaper ✗ (+12 mo, £40/yr) · MP ✗ │
└──────────────────────────────────────────────────────────────────────────────────────┘
```

**Confidence is drawn in ink, like a period map's surveyed and conjectural lines.** *Confirmed*
uses solid ink and upright type. *Likely* uses a dashed line and upright type. *Rumour* uses a dotted
line and italic type. *Unknown* is a hatched bar with a lock and **what would reveal it, at what lead time,
for what cost**. This turns information into a visible, priced investment (merchant houses,
newspapers, political connections). Every forecast row names its source.

Trend magnitudes are given in **% per decade**. A secular trend is slow by design, and per-month numbers
would make it look like noise.

## 6. Vertical integration: show the saving

Wherever an input appears (build folio, works folio, commodity supply chain), show the
**own-supply saving** next to it:

`Coal  2 t/batch   market £0.47/t · own pit £0.31/t → saving £0.16/t (34%)`

The saving is whatever the sim models: broker's commission, the buy/sell spread, carriage, and
reliability. The UI shows it as one figure with a glossary hover that breaks it down. On the
Britain map, a player's integrated chains are drawn as a thin `madder` thread linking their own works.
The Engine thread defines the actual mechanism. This spec only fixes how it is shown.

## 7. Pacing cues (supporting daily ticks)

- The date shows the day: `Tue 12 March 1771`. Speeds are *Pause · Day · Week · Month* per second
  (labels, not ▸▸▸).
- Prices are visibly **posted monthly**: a small "Price-current posted" stamp appears on the 1st, and
  price figures tick only then. Between postings, show sales and stock moving daily so the world
  feels alive but stable.
- No more than one dispatch toast at a time. Further dispatches queue in the Dispatches drawer and
  are never stacked on the map.

## 8. Acceptance (Graphics checks screenshots against these)

1. Every list shows every option, including locked ones, at row depth with ≤3 figures.
2. Any row expands in place in ≤1 click and shows the four sections in order.
3. Every jargon term in the UI has a glossary hover.
4. Every profit projection is a range.
5. Every forecast shows its confidence style and its source. Every hidden forecast shows the cost to reveal it.
6. No full table on the map screen.
