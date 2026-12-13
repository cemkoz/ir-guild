# A Nation of Shopkeepers — Title, main menu and game start

> Title chosen by Cem (2026-12-13): **A Nation of Shopkeepers — Industry and Dynasty, 1770–1914**. Brand kit: `client/assets/brand/` (logo variants, app icon + .ico, splash, menu icons; usage rules in its README).

Owner: Graphics (layout and art). Status: v1 (2026-12-12), written in response to Cem's request for "a proper
menu screen and an option for a tutorial/game overview before beginning… scaffolded singleplayer/
multiplayer options". It follows `ui-style-guide.md` §0 and the v3.1 density rules. The client code belongs to
the client thread. Art: `client/assets/menu/`. Mocks: `client/assets/ui/_mock_menu_*.png`.

## 1. Flow

```
Title / Main menu
 ├─ New game ─▶ 1 Scenario ─▶ 2 Your house ─▶ 3 Before you begin ─▶ game (paused)
 ├─ Continue        (only when a save exists; loads the latest)
 ├─ Load game ─▶ save list (row: house · date in game · net worth · saved at)
 ├─ Multiplayer ─▶ Host / Join / Lobby        (scaffold: visible, marked "In preparation")
 ├─ Compendium      (the reference book, read-only, no game needed)
 ├─ Settings ─▶ Display · Interface · Audio · Currency (Decimal/Historical)
 └─ Quit
```
Esc in game opens the same menu as a **pause sheet** with *Resume · Save · Load · Settings · Compendium ·
Main menu · Quit*.

## 2. Title / main menu

- **Full-bleed engraved landscape** (`menu/title_vignette.svg`, 1920×1080, original art). It shows a
  Pennine valley c.1780: a water-powered mill on a river, a canal with a horse-drawn boat, a turnpike with a
  wagon, a distant town with smoke, and fields with hedges. It uses the palette and hatching, with no
  text. A slow parallax drift of a few pixels is optional.
- **Title cartouche** centred on the upper third, using the era-I cartouche from `era/`. The wordmark is set
  in Libre Caslon Display, with a small italic subtitle: *A dynasty of industry, 1770–1914*.
- **Menu column** at the lower left: a sheet of paper 420 px wide, with menu items as large Caslon
  entries (26 px), 64 px apart. Hover shows an ink rule underneath and a one-line italic hint in the
  footer, for example "Begin a new house in 1770". Disabled items use `ink_faint`, with a small tag such
  as *In preparation*.
- The footer shows the version, build and a "MOCK" or seed label in debug builds only.

## 3. New game wizard (three pages, a book spread, Back/Next at the bottom)

**1 · Scenario.** Rows with at most 3 figures each: *Start year · Difficulty · Length*. A folio
holds a two-sentence pitch and the eras covered. The MVP has *1770: The age of water* only. Later starts
(1815, 1855, 1880) are listed as locked rows marked *In preparation*.
A **seed** field and an **Options** folio (AI rivals 0–4, starting difficulty, price shocks on/off) are collapsed by default.

**2 · Your house.** Two large cards side by side, one for each start in `data/game/scenario.json`:
*Merchant-manufacturer* and *Landed gentry*. Each card has a vignette, the description from the data, three
figures (*Cash · Starting works · Home town*), and a one-line playstyle note, for example "Free to build; every
pound at risk." Below the cards: the house name (text field, default from a list of period surnames) and
a crest picker (the shield, division, tinctures and charge from `dynasty/crest/`, with a *Random* button).

**3 · Before you begin.** This is the tutorial choice Cem asked for, as three option cards:
| Option | What happens |
|---|---|
| **Read the overview** *(recommended for first play)* | Opens a 6-page illustrated *Prospectus* (§4), then starts the game |
| **Guided first year** | The game starts with a sequence of dispatch letters from a "senior clerk", each with one task (open Manchester, build a mill, ship yarn…) that is ticked off when done; it can be dismissed at any time |
| **Straight in** | Starts paused at 1 January 1770 |
The choice is remembered for later games. The overview stays available from the Compendium (Glossary → *Prospectus*).

## 4. The Prospectus (game overview)

A short illustrated booklet in the style of a company prospectus, 6 spreads with Back/Next and a
progress dot row. Each spread has one vignette (reusing the era and building art), a heading, and **at most
60 words**:
1. *Your house*: you play a family, not a firm. Cash, works and reputation pass down the line.
2. *Making things*: works turn inputs into outputs in batches. Show a flow strip.
3. *Moving things*: carriage by road, river, canal and coast, with cost and time. Show a map snippet.
4. *Prices*: prices are posted monthly. Buy where goods are cheap and sell where they're dear. The ledger and the commodity pages help.
5. *Knowing first*: information is an asset, from merchant houses, newspapers and friends in Parliament.
6. *Time*: days, weeks and months, and the speed controls. "The game starts paused."

## 5. Multiplayer scaffold

The screens are visible, so the shape of the feature is clear, but the actions are disabled and tagged *In preparation*.
- **Multiplayer** has two big cards: *Host a game* and *Join a game*. Each carries a short explanation that the game
  is lockstep and deterministic, with commands shared and no server simulation. Both are disabled.
- A **Lobby** mock (for later): up to 4 houses as rows (crest · name · start · ready ✓), a host-settings folio
  (scenario, seed, speed vote), and a chat column. It is not wired up.
- Engine note: this fits ADR-001, which says the command log is what gets networked. No contract change is needed for the scaffold.

## 6. Acceptance

1. The client launches to the title and main menu, not to the old start screen. CLI flags such as `--start` still bypass the menu for headless runs.
2. New game passes through the 3 wizard pages. Back works on every page.
3. "Before you begin" offers the 3 options, and "Read the overview" shows the 6 Prospectus pages.
4. Multiplayer is visible, and its disabled actions are tagged *In preparation*.
5. Esc in game opens the pause sheet.
