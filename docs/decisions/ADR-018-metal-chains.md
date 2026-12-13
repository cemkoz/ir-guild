# ADR-018: Bar iron, steel and engineering — longer metal chains on technology vintages

**Status:** accepted (2026-12-13). **Owner:** Engine (technology thread). Builds on ADR-012.
Generators: `tools/tech/build_chains.py` (goods, recipes, works types, towns, trends) and `tools/tech/build_methods.py` (methods).
Check: `tools/tech/chain_report.py` (output and prices vs `uk_output_benchmarks_1770_1913`) and `tools/tech/diffusion_report.py`.

## Problem
The iron economy stopped at pig iron, which went straight into hardware and cutlery. Pig iron had no growth source (output
×50 1770–1913 hands-off against ×320 historically), and the Era II–IV chains (steel, engineering) had nowhere to attach.
The difficulty curve needs chains that lengthen as technique changes.

## Decision
**Goods.** `bar_iron` (£18/t), `steel` (£40/t, the 1770 blister/crucible mix), `machinery` (£40/t, category `capital`). Each has
final demand in every town (exports abroad). For capital goods, that final demand stands for mill-builders, railways and
export houses. Hamburg supplies Baltic bar iron (450 t/month), about two-thirds of British use in 1770 (Hyde 1977).

**Works and methods** (type figures are the 1770 average, ADR-012):

| Type | Methods (kind, from) |
|---|---|
| `iron_forge` | charcoal finery (cottage, bg-only), potting & stamping (base), Cort puddling (rebuild 1784, 10s/t licence to 1789), wet puddling (retrofit 1830) |
| `steelworks` | cementation & crucible (base), Bessemer (rebuild 1858, licence to 1870), open hearth (rebuild 1869), Gilchrist–Thomas basic (retrofit 1879) |
| `engineering_works` | millwrights (base), machine-tool shop (retrofit 1800), standard-parts shop on steel (retrofit 1855) |

**Methods may change input goods.** ADR-012 required every method to use its type's input goods in order. Now only the outputs
must match. A Bessemer shop takes pig iron where a crucible shop took bar iron, and an 1855 machine shop takes steel for wrought
iron. Background industry uses the union of the type's input goods (`TechnologyData.InputGoods[type]`, `MethodInputs[method]`),
weighted by the national method mix. So Sheffield's demand moves from bar iron to pig iron as converters spread. Loading
rejects a town industry whose methods need a good the town does not trade.

**Fractional final demand.** `householdDemandPer1000PerMonth` is a decimal (`Fixed`), because steel's 1770 demand is 0.04 t per
1,000 people a month. Integer values give bit-identical results, and the quality-gate hash was unchanged before the new data.

**Output counter.** `WorldState.Produced[city·goods+good]` is cumulative units made by background producers and works. It is hashed
and cloned, and exposed as `MarketSnapshot.Produced` and in the CLI `--metrics` column `produced_cumulative`.

**Geography.** Birmingham stands for the Black Country, Shropshire and South Wales: forges, engineering and some bulk steel.
Sheffield holds steel. Newcastle stands for Teesside: Cleveland ironstone and furnaces from 1851, and bulk steel. Manchester,
London and Newcastle get pig-iron markets for their engineering. 1770 Birmingham smelting rises 450 → 650 t/month (ore 1150 → 1650,
coal 3400 → 4200), so forge pig comes on top of what hardware and cutlery already took.

**Supply residuals.** Trends for the iron districts (pig iron, ore, Birmingham coal: +3%/yr to 1830, +1.5% to 1870, −1.5% after;
Cleveland +11%/yr 1851–75; forges +3% to 1870, then −2%; steel towns +1.8% to 1855, 0 to 1880, +9.5% after; engineering +2.5%).
These are the growth that town growth and technique leave unexplained, the same approach as ADR-012's textile residuals.
Demand trends: bar iron +2.5% (1785–1872) then −4% (steel replaces iron), steel +2.5% then +4% from 1858, machinery +3%.
All are placeholder-phase0 except where a calibration string names a series. Playtest owns refitting them.

## Calibration (hands-off, seeds 1–3; game iron scale = UK/6)
| | 1788 | 1830 | 1850 | 1870 | 1880 | 1900 | 1913 |
|---|---|---|---|---|---|---|---|
| pig iron, sim kt | 18 | 133 | 413 | 924 | 1,286 | 1,716 | 2,229 |
| pig iron, UK/6 | 11 | 113 | 375 | 993 | 1,292 | 1,493 | 1,710 |
| steel, sim kt | | | 30 | 82 | 271 | 655 | 1,141 |
| steel, UK/6 | | | ~8 | 40 | 217 | 817 | 1,277 |

Prices: steel £36 (1775) → £9 (1880), against history's "~£50 → ~£7 by 1875" (Burn 1940). Pig iron £8–9 before 1810, then £3.5–5.
Bar iron £22 → £5. Diffusion anchors (added to `diffusion_report.py`): Bessemer 80% of steel 1880 (sim 0.80); puddled ≥80% of bar
iron by 1805 (sim 1.00); finery 50% of bar 1788 (sim 0.71, too slow to fade). Open hearth reaches 75% of steel by 1913.
RMSE over all 12 anchors 0.072. Hardware and cutlery output stay at or above the pre-chain baseline.

## Seams
- Pig iron overshoots after 1890 (+15–30%). Steel arrives early in the 1870s (Bessemer's output share jumps because one converter
  shop out-produces twenty crucible shops).
- Hardware and cutlery still take pig iron; historically they took bar iron and steel. Changing their recipes is a separate step.
- Machinery is final demand only. Using it as an input to building works (a capital-goods loop) is a candidate for later.
- AI houses (`AiSystem`) evaluate types by their base figures. The new types are open to them like any other.
- Client: the three works types need art and a build-card entry (graphics/engine threads).
- Next: chemicals (alkali, dyes), electricity, rubber and motor (ADR-019), which also needs per-good introduction years and
  non-tradable goods.
