# ADR-028: Civic institutions

**Status:** accepted, phase 1 built (2026-12-13). **Owner:** Engine (town-growth thread). Builds on ADR-026 (town growth), ADR-011 (Acts), ADR-012
(technology), ADR-013 (status, know-how). New screens go to a mock for Cem's approval before the client is built.

## Problem
Cem (2026-12-13): "we'll also be building more detailed town-interaction mechanisms where you can fund hospitals, universities, museums,
scientific societies and so on, which should require some rebalancing of the weight on the industrial buildout." He also said to keep the
AI-driven variety in hands-off towns.

Today civic investment is a single undifferentiated fund (`fund_town`, up to +30% pull). Works dominate growth: one level of a steel shop
draws about 5,000 people. A town is only as big as its industry, and philanthropy buys status at a flat rate.

## Idea in one line
Industry brings people, and institutions decide whether they stay, stay healthy and become productive. The model makes the two
**complements**: the Victorian "urban penalty" (Szreter & Mooney 1998; Williamson 1990) turns a works boom without sanitation and
hospitals into a death rate that eats the growth.

## Model
Institutions fall into four **services**: Health, Streets, Learning and Culture. Each institution has a **capacity** (people served)
and a **quality** in [0, 1]. Quality falls 5% a year when the institution goes unfunded, and recovers when it is funded. A town's
coverage of service k is

```
cov_k = min(1, Σ_institutions of k (capacity × quality) / P)
```

It dilutes as the town grows, so a growing town has to keep building.

The ADR-026 target becomes

```
P* = U · (B(t) + μ · h · Σ works' labour bill · (1 + premium)^ηw)
h  = h0 + (h1 − h0) · cov_health                      urban penalty on the works term (h0 = 0.6, h1 = 1.15)
U  = wage^ηw · provisions^ηπ · (1 + αs·cov_streets) · (1 + αc·cov_culture) · (1 + αl·cov_learning)
```

- **h (health)** multiplies only the **works** term. Industrial immigrants die or leave where there is no infirmary or clean water.
  Base population B(t) already embodies the historical health level, so hands-off is unaffected by construction (see Calibration).
- **Streets** replaces the old fund: paving, lighting and improvement commissioners, αs = 0.15.
- **Culture** (museum, library, park, assembly rooms, αc = 0.10) and **Learning** (mechanics' institute, university, αl = 0.10) add pull.
- **Rebalance:** μ goes from 30 to 20 people per £ of labour bill. A works boom with full health coverage then gives 20 × 1.15 = 23
  (about today's weight). Without it, it gives 12. Civic and industrial investment have about equal marginal weight in a mid-sized town.

## Institutions (data, `data/game/institutions.json`)
Each type has a service, capital cost, annual upkeep, capacity, a `fromYear`, and optionally an Act that must have passed (municipal
powers, ADR-011). Sources go in the data file. The figures below are game-design placeholders sized to the ADR-026 scale.

| Type | Service | From | Needs Act | Capital / upkeep | Capacity | Extra effect |
|---|---|---|---|---|---|---|
| Voluntary infirmary | Health | 1770 | none | £20k / £1.5k | 40k | |
| Fever hospital | Health | 1796 | none | £15k / £1.2k | 30k | halves the death-rate hit of epidemic years (later) |
| Waterworks | Health | 1810 | Public Health 1848 for municipal ones; private companies earlier | £120k / £6k | 150k | |
| Improvement commission | Streets | 1770 | a local improvement Act (private Act, ADR-011) | £20k / £2k | 50k | |
| Park | Culture | 1840 | none | £40k / £1.5k | 60k | |
| Public library | Culture | 1850 | Public Libraries Act | £30k / £2.5k | 50k | |
| Museum and art gallery | Culture | 1845 | Museums Act | £80k / £4k | 80k | large status |
| Literary and philosophical society | Learning | 1781 | none | £10k / £1k | 30k | members' houses get new methods 1 year early, like Innovator (PR 142) |
| Mechanics' institute | Learning | 1823 | none | £15k / £1.2k | 30k | local works −3% labour per batch at full Learning coverage |
| University college | Learning | 1851 | none | £250k / £15k | 200k | doubles family know-how learning in town; local tech diffusion +25% |

**Mostly consumption (Cem, 2026-12-13):** "they should be pretty expensive despite the benefits, so mostly consumption spending for the
players." Prices are about 4–5× the first draft. Acceptance: for a house that owns works in the town, the present value of the extra
profit from an institution's growth effects (more demand, labour and plots, at the house's discount rate) is **under 30% of its
cost**. Status, the name and the look are the rest of the return. `towns-stress` gains a check that reports this ratio per type.

**Hands-off:** historical institutions appear as background ("public subscription"), each when its town first reaches the
population at which the historical one was founded, not on a date. Examples: Manchester Lit and Phil 1781, Royal Institution
Liverpool 1814, Owens College 1851, Mason College 1875. The background path of coverage is therefore endogenous to town size, and a
player who founds early gets ahead of it.

## Commands and state
- `found_institution {firm, city, type, name?, look?}` pays capital, adds an institution with the firm as patron, and takes a **civic
  site**. The default name is "The <House> <Type>".
- **Naming and look (Cem, 2026-12-13):** you can name your institution and customise how it looks.
  - `rename_institution {firm, institutionId, name}`: the patron only, 40 characters at most.
  - `restyle_institution {firm, institutionId, look}`: the patron only. It costs 10% of capital (refacing) and can be used once a
    decade.
  - `look` is `{style, material, ornament}`. **Style** is one of Palladian, Greek Revival, Gothic Revival or Italianate, each available
    from the year it became fashionable (Gothic Revival civic buildings from about 1835, Italianate from about 1845). **Material** is
    brick, stone or terracotta (terracotta from 1860). **Ornament** is plain, columned, towered or domed; each step up adds 15% to
    capital and gives more prestige.
  - Look and name are hashed state, so every multiplayer peer sees the same building. Their only sim effect is prestige from ornament.
    The client draws the elevation from these parts, and the graphics thread owns the sprite kit.
- `endow_institution {firm, institutionId, farthings}` adds to its endowment. Upkeep is paid from the endowment first, then by the
  patron each January if `patronPays`. With neither, quality decays.
- `set_patronage {firm, institutionId, pays}` sets `patronPays`.
- `fund_town` stays as a gift to the town's improvement commission, an existing Streets institution or the commission created by the
  first gift.
- **Civic sites:** each town has its own pool (4 at the start, plus 1 per growth-plot threshold). They are separate from industrial
  plots, so civic investment does not crowd out works. The client draws them on the town plan's fixture spots (church, market hall).
- **Status:** founding earns `philanthropy rate × prestige(type)` once, plus a small yearly amount while the institution is funded and
  bears the house's name. Museums and universities carry the most prestige, streets the least.
- State lives in `WorldState.Towns.Institutions` (hashed). `CitySnapshot.Growth` gains `Coverage{Health, Streets, Culture, Learning}`
  and `HealthFactor`, and `Institutions[]` lists id, type, patron, quality, capacity and endowment.

## Calibration
Refit B(t) by `towns-calibrate` with background institutions on, then re-run `towns-stress`. The stress players add an
"industry only" variant (no civic spending) and a "civic only" variant. Targets:
- hands-off median within ±10% of the census;
- an industry-only boom reaches about 60% of the town an industry-plus-health boom reaches.

## Mock for Cem (before the client is built)
The town card's Growth tab gets an **Institutions** section with four service bars (coverage), the list of institutions (patron, quality
and upkeep) and a "Found…" folio for each available type (cost, upkeep and effects in one sentence). The "Found…" folio and each institution's own folio have a name field and a look picker (style, material and ornament, with a live
elevation preview and the cost of each choice). The graphics thread draws the mock.

## Open
- Epidemics (cholera 1832, 1849, 1866) as events whose death toll falls with health coverage.
- AI houses founding institutions (status-seeking AI).
- Whether Learning should feed the Parliament module (an educated electorate and reform pressure).

## Phase 1 as built (2026-12-13)
- Cem approved the mocks: the Found folio, the look kit, the v2 Growth tab (four gauges, icon rows, type tiles, hover cards) and
  dropdowns on each service gauge showing inputs and effects (`CitySnapshot.Growth.Civic`: Services[], Institutions[], Found[]).
- `data/game/institutions.json` plus its schema. Capacities were cut to roughly 0.4× the table above (infirmary 15k, waterworks 60k,
  university 60k) so that hands-off health coverage falls as towns grow and the urban penalty bites. 64 historical background
  institutions use literature-recall founding years (to be verified by Research).
- Commands: `found_institution`, `endow_institution`, `set_patronage`, `rename_institution`, `restyle_institution`. Ornament is
  fixed at founding because it sets the capital; restyling changes only style and material.
- Capital, upkeep and endowments are family spending (`FamilyThisMonth`), not firm investment.
- Upkeep is paid monthly: from the endowment first, then by the patron. Unfunded quality falls 5% a year and recovers 20% a year.
- Status: philanthropy rate × capital/£1000 × prestige at founding, then 5% of that each January while the institution is funded at
  quality ≥ 0.5.
- μ went from 30 to 20; `towns-calibrate` was re-fitted (16 seeds, worst gap 8.2%).
- `irguild-sim towns-civic --seeds N --town ID` runs the complement check and payoff ÷ cost per type (first run in Newcastle before
  the capacity cut: worst 26%).
- Still open: epidemics, Act gating (`needsAct` is supported, but no type uses it yet). Phase 2 below.

## Phase 2 as built (2026-12-13; sim only, client UI goes to the GUI team)
Learning effects. An institution needs quality of at least 0.5 to have any effect.
- **Mechanics' institute:** local works' wage bill × (1 − 0.03 × learning coverage).
- **University college:**
  - re-equipping local works costs × (1 − 0.25 × learning coverage);
  - families whose home town has one learn know-how × (1 + learning coverage).
- **Lit and Phil:** its patron may adopt new methods `litAndPhilEarlyYears` (1) early. This stacks with Innovator.

**AI founding.** Each January, an AI house founds an institution in its home town when its cash is at least 20 × the institution's capital, at most once in 15 years. It picks the service with the lowest coverage and the cheapest type of it that is open. In a hands-off run AI houses found 3–6 institutions by 1911, mostly Lit and Phils and improvement commissions.

**Recalibration.** Base paths were re-fitted on 16 seeds; the worst hands-off gap is 3.9%.
