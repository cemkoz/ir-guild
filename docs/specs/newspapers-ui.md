# Newspapers (ADR-030): client spec for the GUI team

The sim side is built by the newspapers thread. Two papers: The Manchester Guardian (Whig, 1821) and The Times (Tory; in game from 1770, ahistorically). This file lists what the client needs to show and send. Layout and style are the
GUI team's call. Cem approves screen mocks before implementation.

## Data (`WorldSnapshot.Press`, additive)
- `Papers[]` — `Id`, `Masthead`, `City`, `Founded` (year), `Active` (bool), `Lean` (−1 Liberal … +1 Tory), `Owner` (firm id or null),
  `Circulation` (copies per issue), `CoverPence`, `StampPence`, `Value` (farthings, sale price), `Causes[]` (owner's editorial causes:
  act id, side).
- `Issues[]` — the last 12 per paper: `Paper`, `Tick`, `Number`, `Sections[]` (`Business`, `Politics`, `Family`, `Advertisements`,
  `Correspondence`, `News` (ADR-037: historical headlines, item kind `history_<category>`)). Each section holds `Items[]`: `Kind`, `Headline`, `Body`, `Author` (firm id or null for news), `Paid` (bool),
  `Target` (firm id, for attacks), `Act` (for campaigns).
- `Quotes` (player only):
  - `Cost[paper][intensity]` in farthings, advert duty included;
  - `Accepts[paper]` per piece kind: true, or the reason it is refused;
  - `Notices[]`: family events still open for a notice (person, kind, deadline).
- `Intelligence` (owners only): rival houses in arrears (months beyond their credit line, debt/assets) and this year's harvest
  and supply shocks once drawn (from July).
- `Pending[]`: the player's pieces queued for the next issue (cancel not supported in v1).

## Commands (JSON names; firm = me)
| Command | Fields |
|---|---|
| `place_advert` | paper, good, intensity 1–3 |
| `print_attack` | paper, targetFirm, charge (`insolvency`/`cruelty`/`corruption`/`scandal`/`incompetence`), intensity, headline ≤80, text ≤600 |
| `print_campaign` | paper, kind `act`/`seat`, act?, side `pro`/`con`, intensity, headline ≤80, text ≤600 |
| `place_notice` | paper, kind `wedding`/`birth`/`obituary`, personId, text ≤600 |
| `buy_newspaper` / `sell_newspaper` | paper |
| `set_editorial_line` | paper, lean −1…1, causes [{act, side}] ≤2 (owner only) |

Rejections show in Events. The sim prints the player's text verbatim. Empty text gets a template.

## Screens Cem asked for (in words; mock first)
1. **The paper itself.** A readable front page for each masthead and week, with sections, headlines and paid pieces marked
   ("Advertisement", "Communicated"). Flip back through the last 12 issues. A new-issue notice in Dispatches when your house is
   named.
2. **Write a piece.** One composer for attack, campaign and notice:
   - **Structured choices:** paper, target or Act, charge (a label only) or side, and intensity, with cost and acceptance shown
     live. Effects depend only on these choices; the text has no effect (Cem: the writing is for fun).
   - **Text:** a headline field and a body box with character counters. A preview of the piece in the paper's type shows exactly
     what will print.
3. **Adverts.** Pick a good and a paper, and see the brand premium now and after the purchase.
4. **Owning.** For each paper, show the price and a buy button (greyed with the reason when you can't afford it). Once owned:
   - an editorial-line slider and two cause pickers;
   - the owner's intelligence;
   - circulation and profit history, with the readership penalty for owner copy explained.
5. **Taxes on knowledge.** The stamp, advert and paper duties in force, as a line on the paper's page. The repeal Acts already appear
   in Parliament.

## Acceptance
- What the player typed is what the issue shows, byte for byte, on every multiplayer peer.
- The composer never offers a piece the sim will reject, without saying why.

## Notes for the client team
- The sim's rules changed (new Acts, levers, the press), so bump `SaveGame.RulesVersion`: older saves will not replay to the same state.
- News items carry `Kind` (works_opened, bankrupt, price_rise, price_fall, act_passed, bill_passed, elected, birth, wedding, death,
  baronetcy, peerage; paid: advert, attack, campaign_act, campaign_seat, notice_wedding, notice_birth, notice_obituary) for icons.
- Quick probe of what the sim prints: `irguild-sim press-report --seeds 1` (sample issue at the end).
