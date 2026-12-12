# IR Guild — UI Style Guide v1

Companion to `art-direction.md`. Tokens: `client/assets/ui/palette.json`. Kit: `client/assets/ui/`.
Godot theme: `client/assets/ui/irguild_theme.tres` (paths assume the asset root is `res://assets/`).

## 1. Principle

The UI is **the counting-house desk**: the map is the table, panels are sheets of paper laid on it,
numbers live in ruled ledger tables. Information density is a feature: Cem's players read prices.
Chrome is thin; content is large.

## 2. Typography

| Role | Face | Size (px @1080p) | Notes |
|---|---|---|---|
| Display / era titles | Libre Caslon Display | 40–64 | Title screens, year banner, event headlines only |
| Panel title | Libre Caslon Text, wght 700, small caps where supported | 20 | Letter-spacing +4% |
| Body | Libre Caslon Text, wght 400 | 16 | Line height 1.35 |
| Italic notes / flavour | Libre Caslon Text Italic | 15 | Historical notes, tooltips' second line |
| **Numbers, tables, HUD values** | Libre Franklin, wght 500, **tabular figures** (`tnum`) | 14–16 | Right-aligned in columns; sans is period-plausible (grotesques from 1816) and far more legible for figures |
| Small labels, axis ticks | Libre Franklin, wght 500, all caps, +6% tracking | 11–12 | Minimum 11 px |

Money is always **£ s d**: `£1,204 7s 6d`; compact HUD form `£1,204 7/6`; under £1 `7s 6d`;
thousands `£12.4k` only on map labels. Negative = vermilion with a leading minus, never brackets.
Dates: `Lady Day 1771`, `Michaelmas 1771` for quarters, `March 1771` for months.

## 3. Layout (1920×1080 reference, scales to 1280×720 minimum)

```
┌──────────────────────────────────────────────────────────────────────────┐
│ TOP BAR 48px: family crest · name │ £ cash │ date + speed ▸▸ │ alerts    │
├──────────────────────────────────────────────────────────────┬───────────┤
│                                                              │ RIGHT     │
│                         MAP (fills)                          │ SHEET     │
│                                                              │ 400px     │
│                                                              │ city /    │
│                                                              │ building  │
│                                                              │ details   │
├──────────────────────────────────────────────────────────────┴───────────┤
│ LEDGER DRAWER 220px (collapsible): price table · shipments · price graph │
└──────────────────────────────────────────────────────────────────────────┘
```

- 8 px base grid. Panel padding 16. Gutter between panels 8.
- The right sheet slides in on selection and has a tab strip (Market · Industry · Routes).
- The ledger drawer is the "price-current": rows = goods, columns = cities, cells coloured by
  deviation from the national mean (verdigris cheap → paper → vermilion dear, 5 steps).

## 4. Components

| Component | Spec |
|---|---|
| **Sheet (panel)** | `paper` fill, 1 px `paper_edge` border, a 3 px inset double rule in `ink_faint` at the title. No rounded corners >2 px. Nine-patch `panel_sheet.png` (margins 12). |
| **Recessed well** | `paper_deep`, 1 px inner rule `paper_edge`. For lists and graphs. |
| **Button** | `paper_light` fill, 1 px `ink_soft` border, text `ink`. Hover: border `ink`, fill `paper`. Pressed: fill `paper_deep`, 1 px offset down. Disabled: text `ink_faint`, border `paper_edge`. Focus: 2 px `prussian` outline. Primary button: `ink` fill, `paper_light` text. Danger: `vermilion` text and border. |
| **Tab** | Index-card tab: top corners clipped 4 px; active tab merges into the sheet (no bottom border). |
| **Ledger table** | Header row: Franklin caps 11 px on `paper_deep`, rule below `ink` 1.5 px. Rows 24 px, zebra `paper` / `paper_light`, hairline `paper_edge` rules. Numbers right-aligned, tabular. Column for £ split into £ │ s │ d like an account book on wide tables. |
| **Price graph** | Well background, gridlines `ink_faint` 0.5 px dashed, series lines 2 px in goods-category colour, current value dot + label. No area fills. Axis labels Franklin 11 px. |
| **Tooltip** | `paper_light`, 1 px `ink` border, 8 px padding; first line Caslon 15 bold, second line italic `ink_soft`. |
| **Alert / dispatch** | Left 4 px bar in semantic colour; icon; one-line headline; timestamp in Franklin caps. |
| **Speed control** | Three ▸ glyphs drawn as ink chevrons; active ones filled `ink`. Pause = two ink bars. |
| **Scrollbar** | 6 px `paper_edge` thumb on transparent track; no arrows. |
| **Map labels** | City names Caslon caps, size by tier (metropolis 22, great town 18, borough 15, town 13), `ink` with a 3 px `paper` halo. |

## 5. Interaction colour

Selection = `prussian` (2 px outline on map, 2 px left bar in lists). Hover on map = `ink` outline.
Player-owned things = family colour (default `madder`) as a small flag/pennant, never a full recolour.

## 6. Accessibility

- Body text contrast ink/paper ≈ 12:1; `ink_soft`/paper ≈ 6.5:1; never put `ink_faint` text on
  content (it is for disabled only).
- Washes are for fills and lines. **Profit/loss as text** use `profit_text` #3A6A5D (5.0:1) and
  `loss_text` #9E3826 (5.6:1); raw `verdigris`/`vermilion` fail 4.5:1 on paper.
- Category and link modes are coded by shape as well as colour.
- UI scale setting 80–150 %. Minimum text 11 px at 100 %.
