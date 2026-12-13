# ADR-019: Chemicals, electricity, rubber and motor: goods with a start year, goods that cannot be carried

**Status:** accepted (2026-12-13). **Owner:** Engine (technology thread). Builds on ADR-012 and ADR-018. The data comes from
`tools/tech/build_chains.py` (goods2/recipes2/buildings2, the Pará port and link) and `tools/tech/build_methods.py`. Check it with
`tools/tech/chain_report.py soda,electricity,raw_rubber,motor_car /tmp/m_*.csv`.

## Problem
The frontier chains need goods that do not exist in 1770 (electricity, motor cars, vulcanised rubber), a good that cannot be carried
between towns (current), and an overseas raw material from a new port (Amazon rubber).

## Decision
**Start year.** `goods.fromYear` (0 means always). Before that year the good's markets are closed:
- no endowment output, no background industry making it, and no household demand;
- no carriers;
- firms cannot buy or sell it (the command is refused with "is not made or sold before …");
- its price stays at the reference price.

Works whose base method is not yet available were already refused (ADR-012). In the January of `fromYear`, every market for
the good opens at its target stock, as the 1770 goods did. `WorldState.Introduced(data, good)`.

**Not tradable.** `goods.tradable: false` (electricity) means `Transport.Path` is unreachable, carriers skip the good, and
`create_route` is refused ("cannot be carried between towns"). Electricity's `overhangLossPerMonth` is 0.5, the schema maximum,
because current is not stored.

**Abroad ports may leave out consumer goods.** The load check "a consumer good needs a market in every town" now applies only to
British towns. Households skip a town with no market for the good. Pará trades only raw rubber.

**Content.**

| Good | From | Works and methods |
|---|---|---|
| `soda` (£15/t) | 1770 | `alkali_works`: kelp & barilla (base) → Leblanc (rebuild 1823) → ammonia-soda (rebuild 1874) |
| `electricity` (MWh, £25) | 1882 | `power_station`: engine-driven central station (base 1882) → turbo-alternators (retrofit 1894) |
| `raw_rubber` (cwt, £15) | 1840 | new abroad port `para` (Liverpool link: sail 45 days, Booth Line steam 18 days from 1866) |
| `motor_car` (£250) | 1896 | `motor_works`: craft assembly (base 1896) → flow assembly (rebuild 1911); inputs steel, machinery, rubber, coal |

Background: alkali at Liverpool (Widnes/St Helens) and Newcastle (Tyneside); a power station in every British town; motor works at
Birmingham (Coventry) and Manchester (Trafford Park). All demand and supply trends are placeholder-phase0. Coefficients are from
the register where it has them (coal per t of soda and per MWh; Solvay's ×2 output per worker and ×0.59 cost).

## Hands-off (seeds 1–3, British output per year)
| | 1850 | 1870 | 1890 | 1900 | 1913 |
|---|---|---|---|---|---|
| soda, kt (£/t) | 20 (9.5) | 46 (6.8) | 97 (6.3) | 175 (12.7) | 229 (21) |
| electricity, GWh (£/MWh) | | | 21 (30) | 62 (30) | 282 (28) |
| motor cars (£) | | | | 2,400 (230) | 4,500 (238) |

Leblanc has 98% of soda by 1860 and Solvay 94% by 1900, whereas historically Leblanc lingered into the 1900s. Turbines have 22% of
current by 1913. UK car output in 1913 was about 34,000 (Saul 1962), or about 5,700 at the game's 1/6 scale. Rubber prices rise
toward 1913 as motor and tyre demand outruns the Amazon.

## Seams
- Client: `MapView.AbroadEdge` needs an entry for `para` (it now falls back to schematic coordinates). Market lists should grey out
  goods with `Good.FromYear` in the future.
- Not modelled: petrol and magnetos (motor inputs that were chokepoints in WWI); dyes and the chemist know-how chokepoint (T4 §2);
  bleaching powder; Malayan plantation rubber and the 1910 rubber spike; the Electric Lighting Act 1882 municipal veto (politics);
  the Alkali Act 1863.
- Every trend is placeholder. Playtest owns the refit.
