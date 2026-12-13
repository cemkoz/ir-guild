# ADR-007: Transport eras, freight classes and shared link capacity

Status: accepted (2026-12-12). Cem: "constraints on trade and transport capacity in line with history … the game's
constraints/production technologies should roughly produce the real-life historical equilibrium." Method (coordinator):
set constraints from independent data (freight rates, capacity, transit times); use regional price gaps as validation only.
Inputs: `docs/research/transport-credit-starter.md` (values marked (L) literature, (P) placeholder). Gemini T9 will supply
sourced series; until then every link carries `calibration: placeholder-phase0`.

## Model
- **Eras.** Each link (`links.json`) lists eras `{fromYear, mode, miles, lagDays, capacityTonnesPerMonth}`; the current era is
  the latest with `fromYear ≤ year`, set at load and each January (`WorldState.LinkEra`, hashed). A change is logged as news.
  Opening years follow the standard chronology: Trent & Mersey 1777, Oxford canal 1790, Grand Junction 1805, Liverpool &
  Manchester Railway 1830, Grand Junction Railway 1837, London & Birmingham 1838, North Midland 1840, Woodhead 1845.
  Later these become investable (canal/railway companies, private Acts), so the schedule is a hands-off default, not a rail.
- **Freight.** Per tonne = miles × rate(mode, class) + terminal charge(mode), from `economy.transportModes`. Classes: bulk
  (raw materials, food, pig iron) and merchandise (`goods.freightClass`). Rates in farthings/ton-mile: road 40/50, canal 8/12,
  river 7/10, coastal 3/6, rail 5/10; terminal 0/240/240/480/192. Check: Liverpool–Manchester merchandise by water
  35 × 10 + 240 = 590 f ≈ 12s/ton (benchmark ~15s); by rail 542 f ≈ 11s (benchmark ~10s).
- **Lag in days**, not months (shipments arrive `tick + lagDays`).
- **Shared capacity.** Each link carries at most a quarter of its monthly capacity per week (`WorldState.LinkTonnesThisWeek`,
  hashed, reset each week), shared by firm routes (run first) and background carriers, both directions. Above
  `congestionThreshold` (0.8) utilisation the rate rises linearly to (1 + congestionPremium) at full use. Firm routes ship no
  more than the space left on every link of their path.
- **Paths** are cheapest uncongested routes per freight class, derived from current eras (cached, not hashed).
  `GameData.Paths` is gone; use `Transport.Path(data, state, from, to, good)` or `Simulation.Path`.
- Snapshot: `RouteSnapshot.LagDays` (was `LagMonths`); new `WorldSnapshot.Links` (`LinkSnapshot`: mode, miles, lag,
  capacity, tonnes this week, freight by class, congestion, next era).

## First results (seed 42, 80 years, AI only)
Prices stay inside the freight band and gaps shrink as canals and railways open:
hardware London/Birmingham 1.58 (1770s) → 1.33 (1800s) → 1.23 (1840s); pig iron Sheffield/Birmingham 1.64 → 1.75 → 1.23;
raw cotton Manchester/Liverpool 1.06–1.08 throughout. Monthly |Δln p| p90 0.006; 0/31 markets flagged.

## Background carriers as a PI controller
Carriers keep a standing weekly flow per link, direction and good (`WorldState.CarrierFlow`, hashed) and adjust it each week by
`traderShareOfStockPerMonth × q*` (q* signed: a gap below carriage + margin winds the flow down). The proportional-only rule of
ADR-005 left a standing error wherever the destination consumes steadily during a long voyage (London coal sat ~20% above the
arbitrage bound); the integral term removes it. Monthly |Δln p| p90 0.012; 0/36 markets flagged.

## Newcastle and sea coal
Newcastle upon Tyne is a node (Great Northern Coalfield, 20,000 t/month placeholder). London's local coal endowment is removed,
so its coal comes by collier (300 sea miles, 10–14 days; fleet capacity rising 1800 and 1830). Seed 42: London coal 1,970 f
(≈41s/ton) in the 1770s against Newcastle 396 f, ratio 5.0 (the historical 2–4× London/pithead spread included duties,
which are not yet modelled, so the freight-only ratio should come down once supply calibration is fixed).
Open issue: pithead prices drift down over the decades (Newcastle 396 → 82 f by the 1840s; Birmingham similar) because the
coal supply trend outruns demand. Coal demand from steam power and iron is missing; research and playtest to calibrate.
Parallel modes on one pair (sea and rail Tyne–London after 1844) need multi-link pairs; not yet supported, so that link stays sea.

## Known gaps for validation
- London coal duties (a separate wedge; tie-in with Acts).
- Capacities are placeholders until canal and railway tonnages land (T9).
- Validation needs the playtest probe: equilibrium gaps per link and good with and without an optimising trader bot.
