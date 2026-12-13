# Data Formats (v1)

All files are **YAML** (or JSON with the same structure), UTF-8. One file per series or entity group.

## Standard units (for `value_normalised`)
| Quantity | Unit |
|---|---|
| Money | pence (d) as a decimal number, in **nominal** terms. Also give the year so that deflation can be done later. |
| Weight | kilograms |
| Distance | kilometres |
| Time | years (decimal) or ISO dates |
| Wages | pence per week |
| Transport cost | pence per tonne-km |

Conversion reminder: £1 = 20s = 240d. 1 cwt = 112 lb = 50.80 kg. 1 long ton = 1016.05 kg.

## 1. Time series: `series/<id>.yaml`
```yaml
id: raw_cotton_imports_by_origin
title: "UK raw cotton imports by origin"
unit_source: "lb"
unit_normalised: "kg"
geography: "United Kingdom"
breakdown: [usa, india, egypt, brazil, west_indies, other]   # optional dimension
observations:
  - year: 1860
    breakdown: usa
    value: 1115890608          # as in source
    value_normalised: 506162000
    type: observed              # observed | estimate | interpolated
    confidence: high            # high | medium | low
    source: "Mitchell, British Historical Statistics (1988), Table ... p. ..."
    notes: ""
    # Optional uncertainty band (required for T10 calibration moments), in unit_normalised:
    # low: 480000000
    # high: 530000000
    # central: 506162000        # optional; defaults to value_normalised
    # band_basis: range_of_estimates   # range_of_estimates | ci90 | ci95 | plus_minus_1se | author_range | judgement
```

## 2. Goods: `goods.yaml`
```yaml
- id: raw_cotton
  name: "Raw cotton"
  category: raw_material        # raw_material | intermediate | consumer | capital | food
  qualities: [sea_island, upland, surat, egyptian]   # optional varieties with notes
  first_available: 1700
  sources: ["..."]
  notes: ""
```

## 3. Production recipes: `recipes.yaml`
These are historical input-output coefficients. The game designers turn them into mechanics later.
```yaml
- id: spinning_mule_1790
  output: {good: cotton_yarn, quantity: 1, unit: lb}
  inputs:
    - {good: raw_cotton, quantity: 1.15, unit: lb}       # waste factor
  labour: {hours: ..., skill: semi_skilled}
  capital: {description: "mule, 200 spindles", cost_d: ..., year: 1790}
  energy: {source: water | steam | manual, notes: ""}
  period: [1780, 1830]
  location_typical: [manchester, lancashire]
  type: observed | estimate
  confidence: medium
  source: "..."
```

## 4. Technologies: `technologies.yaml`
```yaml
- id: water_frame
  name: "Water frame"
  inventor: "Richard Arkwright (attribution contested: Thomas Highs)"
  invention_year: 1769
  patent: {granted: 1769, expired_or_voided: 1785, notes: "patent overturned 1785"}
  first_commercial_use: {year: 1771, place: "Cromford"}
  diffusion:                       # any adoption data available
    - {year: 1788, metric: "number of mills", value: ..., source: "..."}
  replaces: [spinning_jenny]
  requires: [water_power]
  productivity_gain: {metric: "labour hours per lb yarn", before: ..., after: ..., source: "..."}
  debates: []
  sources: ["..."]
  # Added 2026-12-12 for the game's technology lineages (optional, but fill them for every method in T3a):
  family: spinning               # building/process family
  building: "cotton spinning mill"
  kind: new_building             # upgrade (re-equip an existing building) | new_building
  era: 1                         # 1: 1770–1815, 2: 1815–1850, 3: 1850–1880, 4: 1880–1914
  method:                        # coefficients per unit of output, typical installation
    output: {good: cotton_yarn, quantity: 1, unit: lb}
    inputs:
      - {good: raw_cotton, quantity: 1.15, unit: lb}
    labour: {hours: ..., skill: semi_skilled}
    energy: {source: water, coal_per_unit: null, unit: "lb coal per lb yarn", horsepower: ...}
    capital: {cost_d: ..., year: 1790, description: "mill of N spindles"}
    year: 1790
    type: estimate
    confidence: medium
    source: "..."
  inputs_chain: [raw_cotton, water_power]
```
Give one entry per **method** (a technique that can run in a building), linked by `replaces`, so that each
family forms a lineage across the four eras. The game shows the change in labour, inputs, coal and capital
against the method replaced, so those coefficients matter more than narrative.

## 5. Events: `events.yaml`
```yaml
- id: union_blockade_1861
  name: "Union blockade of Southern ports"
  start: 1861-04-19
  end: 1865-05
  category: war | law | economic | social | diplomatic
  effects_observed:                # historical effects with data; no game numbers
    - {series: liverpool_cotton_price_middling, change: "+...%", by: 1862, source: "..."}
  precursors: [...]                # earlier events that signalled it
  british_policy_options_debated: ["recognition of the Confederacy", "mediation", "neutrality"]
  sources: ["..."]
```

## 6. Debates: `debates.yaml`
```yaml
- id: cotton_famine_causes
  question: "Was the Lancashire distress caused by the blockade, or by prior overproduction?"
  positions:
    - {view: "...", proponents: ["..."], sources: ["..."]}
    - {view: "...", proponents: ["..."], sources: ["..."]}
```
