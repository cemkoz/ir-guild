# IR Guild — The Compendium (reference pages)

Owner: Graphics (layout). Status: v1 (2026-12-12), written in response to Cem's request for "more information
pages… one screen where you can see techs for each building and how the buildings evolve". It follows
`ui-disclosure-spec.md` (v3.1: Row → Folio → Ledger page, ≤3 figures per row) and `ui-style-guide.md` §0.
Mocks: `client/assets/ui/_mock_compendium_*.png`.

## 1. Concept

All reference pages live in one book, **the Compendium**. It is styled as a period *Dictionary of Arts and
Manufactures*: a bound volume with thumb-index tabs down the right edge. One button opens it from the top bar,
and `F1` opens it on whatever the player is looking at. It is read-only. It never commands the sim, but
every page links to the in-game place where you act, such as "Build one ↗" or "Open in market ↗".

**Every page shows only what the player knows.** Entries the player has not discovered appear as
hatched, locked rows that state the lead time and cost of the intelligence source that would reveal them,
the same convention as the commodity folio (§5 of the disclosure spec). The book becomes more complete as
the player invests in information.

## 2. Thumb-index tabs (sections)

| Tab | Page | Priority |
|---|---|---|
| **Arts** | Technology: building lineages across the eras (§3) | MVP-next, the page Cem asked for |
| **Goods** | Index of commodity folios: a row per good with price, 10-year trend and your position | MVP-next (reuses the commodity folio) |
| **Towns** | Gazetteer: a row per city with population, main trades and links, and a folio with plots, rivals and local events | MVP-next |
| **Routes** | Carriage table: modes, costs per ton-mile and how they change (turnpike → canal → rail) | Phase 2 |
| **Houses** | Rival families and firms, as far as your intelligence shows | Phase 2 |
| **Institutions** | Banks, clubs, newspapers and offices: what each gives, its cost and its eligibility | Phase 2+ |
| **Politics** | Acts, duties and franchise, in force and debated, with their economic effect | Phase 2+ |
| **Glossary** | Every term that has a dotted underline elsewhere, with its definition and formula | MVP-next (cheap) |

## 3. The Arts page (technology lineages)

### Layout
```
┌ ARTS · SPINNING ───────────────────────────────────── filter: [All] [Textiles] [Metals] [Fuel] [Transport] ┐
│ Left column: building families (row list)    │ Right: the selected family's LINEAGE                      │
│  ▸ Spinning           3 of 6 known           │  ERA I 1770–1815 │ ERA II 1815–50 │ ERA III │ ERA IV      │
│  ▸ Weaving            2 of 5                 │  ●Jenny──●Water frame──◇Mule────○Self-actor──○Ring      │
│  ▸ Iron smelting      2 of 5                 │   1764      1769          c.1779      ?            ?         │
│  ▸ Fuel & mining      2 of 4                 │  (node = a method; a line = "improves on")               │
│  ▸ Hardware & cutlery 1 of 4                 │  ── selected node's FOLIO below the strip ──             │
│  ▸ Carriage           2 of 6                 │   What it does · Numbers vs previous · Needs · Outlook   │
└───────────────────────────────────────────────────────────────────────────────────────────────────────────┘
```

- **Left: family rows.** Each building family is a row with ≤3 figures: *methods known of total*, *your best
  method in use*, and *next expected*. The verdict chip is *Up to date* / *Behind* / *New method available*.
- **Right: the lineage strip.** It runs horizontally across the four era bands (the era chrome tints
  from `client/assets/era/`). Each **node** is a method, drawn as a token with the building elevation
  inside (`client/assets/buildings/`), labelled with its name and date. Lines join a method to the
  ones it improves on. Branches are allowed, for example coke smelting → hot blast and puddling →
  Bessemer/open-hearth.
- **Node state by ink, as in the commodity folio.** *In use by you* is a solid node with a family-colour pennant.
  *Available* is solid. *Expected* is dashed, with a date range. *Rumoured* is dotted with italic type.
  *Unknown* is a hatched node with a padlock showing only the era, plus "reveal with …".
- **Selecting a node opens its folio** under the strip, with the standard four sections:
  1. *What it does*: one sentence and the per-batch flow strip (inputs → building → outputs).
  2. *Numbers vs the method it replaces*: at most 6 figures in a two-column table, each with a delta,
     for example output per worker **×3.2**, capital cost **+£900**, coal per batch **−40%**, workers per batch.
  3. *Needs*: prerequisite methods, the plot kind, and any input that changes (water → coal).
  4. *Outlook*: when it spreads (adoption % by decade, a small sparkline) and what it unlocks next.
     Every historical date shows its source on hover, citing the `data/history` series id.
- **"How the building evolves" as a picture.** Above the folio, a row of 3–5 small elevations
  shows the same building through its methods, for example a water-frame mill, then a mule mill with an
  engine house, then a ring-spinning shed with a tall chimney. This is the visual payoff Cem asked for,
  and it reuses or extends the building art set.

### Upgrade versus new building
A node marks whether the method is an **upgrade in place** of an existing works (a cost, downtime
in weeks, and the works keeps its plot) or a **new building type** that needs its own plot. This is
shown as an icon (a wrench for an upgrade, a plot outline for a new building) and repeated in the folio Needs section.

## 4. Data the page needs (for Engine and Research, as a proposal)

The sim has no technology data yet. A shape that would drive this page is sketched here; it needs an ADR
by Lead or Engine before it lands in `data/game/`:

```jsonc
// data/game/technologies.json (proposal)
{ "id": "water_frame", "family": "spinning", "name": "Water frame",
  "building": "spinning_mill", "kind": "upgrade|new_building",
  "improves": ["spinning_jenny"], "requires": [],
  "historicalIntroYear": 1769, "source": "<data/history series id or citation>",
  "effects": { "outputPerWorker": 3.0, "capitalCostFarthings": 0, "inputs": {...} },
  "calibration": "placeholder-phase0" }
```
The snapshot would also need each method's per-firm state (in use / available / expected / rumoured / unknown)
together with an expected-date range and the source that revealed it. Dates and effects come from Research (Gemini's
tech register, T3). The mocks use well-known textbook dates **as placeholders, labelled MOCK**.

### Research alignment (2026-12-12)
Research's format (`docs/research/technology-data-format.md`, Gemini T3a) maps onto this shape unchanged.
- **Deltas are computed in the client** from the two method records, not stored.
- **Contested coefficients** arrive as ranges. Show them as `1.8–2.6 lb/hr` with a small *contested* tag in
  italic `ink_soft`. Hovering the tag shows the competing sources. A delta built from a contested value also
  shows as a range.

## 5. Acceptance

1. From any building row or works folio, one click reaches its Arts lineage.
2. Each node shows its state by ink style, its date or date range, and whether it is an upgrade or a new building.
3. The node folio's Numbers section shows deltas against the method it replaces.
4. Unknown nodes show the reveal source, lead time and cost.
5. No page exceeds the v3.1 density rules.
