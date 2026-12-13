# T4 — Frontier supply chains, 1870–1914 (Claude takeover, first pass)

Provenance: literature recall by Claude Research (Gemini usage ran out 2026-12-13). Dates are
standard textbook facts; shares are order-of-magnitude and flagged `L` (literature) or `P`
(placeholder). Validate against sources before using any share as a calibration moment.

Purpose: Cem's difficulty curve = ever-longer supply chains forcing adaptation to frontier tech.
Each product below lists the inputs a British firm needed by ~1910 and where they came from, so
the game can gate late-era products on imported intermediates exposed to war/tariff/price risk.

| Product (game id proposal) | Critical inputs | Origin c.1900–1914 | Chokepoint / risk | Conf. |
|---|---|---|---|---|
| Motor car (`motor_car`) | Steel, rubber tyres, petrol, magneto/electrics, machine tools | Steel UK/US/DE; rubber Brazil (Amazon wild) → Malaya plantations after ~1910; petrol US (Standard Oil), Russia (Baku), Dutch East Indies; magnetos Germany (Bosch dominant) | WWI cut Bosch magnetos (1914 shock); rubber price spike 1910 | L |
| Telephone set / exchange (`telephone`) | Copper wire, gutta-percha / rubber insulation, carbon, batteries | Copper US, Chile, Spain (Rio Tinto); gutta-percha Malaya; NTC licence (patents US Bell) | Patents (Bell/Edison) to ~1890s; Post Office licensing (Telegraph Act 1869/1899) | L |
| Synthetic dye (`aniline_dye`) | Coal tar (UK abundant), benzene, nitric/sulphuric acid, trained chemists | Coal tar UK; know-how increasingly German (BASF, Hoechst, Bayer) — ~80–90% of world dye output German by 1913 | Human-capital chokepoint (chemists), not raw material; WWI shortage | L |
| Electric lighting installation (`electric_lighting`) | Copper, carbon/tungsten filaments, glass bulbs, dynamos, coal | Copper Chile/US/Spain; tungsten filaments German/Austrian (post-1906); dynamos UK/US/DE (Siemens, GE/BTH, AEG) | Electric Lighting Act 1882 delayed private stations (municipal veto) | L |
| Steamship, triple-expansion (`steamship_steel`) | Steel plate, coal (Welsh steam), engines, Chilean nitrate cargoes as backhaul | UK domestic dominant (UK ~60% world tonnage launched 1890s) | Coal bunkering network (imperial coaling stations) | L |

## Raw-material nodes worth modelling as foreign ports/commodities
- **Rubber**: Brazil (Pará) wild rubber dominant to ~1910; Congo Free State (forced labour, Casement
  Report 1904); Malayan/Ceylon plantations overtake ~1913. Price spike 1910. (L)
- **Petroleum**: US (Pennsylvania → Texas 1901), Russia (Baku, ~half world output c.1900), Burma, Persia (APOC 1909). (L)
- **Nitrates**: Chile (after War of the Pacific 1879–84) — near-monopoly of fertiliser/explosive nitrate until Haber–Bosch (1913). (L)
- **Copper**: US (Montana, Michigan, Arizona) >50% of world by 1900; Chile; Spain. (L)
- **Jute**: Bengal → Dundee. (L)

## Design implications
1. Late-era products need 3–5 imported intermediates; each foreign node carries independent
   war/tariff/price hazards (reuse ADR-008 abroad-port machinery).
2. Some chokepoints are know-how (dyes, magnetos), not ores — use the family know-how stocks
   (ADR-013): a firm without a trained chemist can't run `aniline_dye` efficiently.
3. Counterfactual hook: a player who invests in chemists/electrical engineers early can bend the
   "British climacteric" (see debates.yaml `british_climacteric`).

## Gaps / TODO
- Quantitative import shares by input (UK trade accounts) — needs a source with tables.
- Price series for rubber, petroleum, nitrates, copper 1870–1914 (to add as series/*.yaml).
