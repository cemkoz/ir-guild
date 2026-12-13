# t1-map: Britain map, town plan, layered zoom, map modes

Paths relative to `/mnt/project-files/gui-audit/teams/t1-map/`. Baselines via `kit/shot.sh` at 1920x1080; mock HTML beside PNGs in `mocks/`. Code checked: `client/scripts/MapView.cs`, `MapSeats.cs`, `CityView.cs`, `CityPlotMarks.cs`, `Main.cs` (311-323, 618-675).
Scores 1–5: H hierarchy · PD progressive disclosure · G glanceability · I icons over text · A consistent affordances · T tooltip depth · C clicks.

## Britain map (L0)
baseline: baseline/map-merchant-1771.png, map-gentry-manchester-selected.png, map-1795-seat-label-collision.png · open: `--start merchant --demo --advance 14`; `--city X` selects a town
Scores: H 3 · PD 2 · G 2 · I 3 · A 2 · T 2 · C 2. Clicks: open a town's plan = 2 (no cue the second click opens it); see own flows = Ledger → Logistics map, 2+, modal copy of the map; toggle seats = 1.
Problems:
- Your own business is invisible at a glance: "1 yours · 2 rival works" only on hover/selection, 12 px (MapView.cs:353). No marks for your works, warehouses or stock.
- Gold means three things: turnpike roads, your routes (7 px gold band, not in legend) and your cargo dots. Style guide says yours = madder, selection = prussian.
- No zoom: pan only, clamped ±30%; wheel-up is treated as a click on a town (MapView.cs:243). The specified L0→L1 cross-fade zoom was never built. Tiered label sizes (22/18/15/13) not applied; every name 17 px.
- Lancashire cluster (Liverpool, Manchester, Sheffield) within 215 px while ~45% of canvas is sea, Wales and six overseas cartouches. Seat labels collide (Lyncombe Court / Cranmere Grange, 1795).
- Only overlay controls: a fixed 4-row legend (omits routes, rail, seats, warehouses) and a lone "Country seats ✓" toggle, which also appears irrelevantly in the Route planner and Logistics maps.
- Overseas cartouches show only a name: no price, travel time or agency.
Alternatives:
- A (conservative): tier-sized labels; own items in madder; always-on chip row per town (your works + last month's profit, ▣ warehouse, ◆ rival count); Vic3-style town hover card ("click = card, double-click = plan"); pull seat labels apart.
- B (recommended, lens bar): EU4/Vic3 map-mode bar, keys 1–7: House · Trade flows · Prices · Resources · Transport · Seats · Politics, each with its own short legend; logistics flows move onto the main map. Prices lens = one good (picker or pinned from Price-Current) as neutral-ink columns/plates (Vic3 market map mode). Resources lens = deposit roundels per town (Anno fertility icons).
- C (ambitious): one continuous camera Britain → county → town → plot (Guild 2 / Anno 1800); town plan blooms where the marker was, neighbours and cargo stay in view, lenses keep working.
Recommend: B with A's fixes inside it — biggest glanceability gain at moderate cost; replaces three bespoke map screens with one overlay system; C can build on it. · mocks: mocks/map-B-lens-house.png, mocks/map-B-lens-prices.png
Impact/effort: High / M (MapView draw passes per lens, LensBar widget, Logistics overlay rehosted; no sim change)

## Town plan (L1)
baseline: baseline/town-manchester.png, town-manchester-hover-vacant.png (rival), town-manchester-hover-vacant-town.png, town-manchester-plot-own.png, town-manchester-buildlist-vacant.png, town-manchester-preview.png, town-newcastle-pithead-hover.png, town-manchester-1795.png · open: `--city manchester --view town [--hover town-2] [--plot town-2|mine] [--open build:spinning_mill --preview riverside-4:spinning_mill]`
Scores: H 3 · PD 3 · G 3 · I 4 · A 3 · T 3 · C 3. Clicks: build on a plot from the Britain map = 5 (town, town again, plot, expand row, Place), 3 from inside the plan; manage own works = 1; back to Britain = 1 / Esc / scroll out.
Problems:
- Own vs rival works look alike at 1x: 0.28 gold wash + ~8 px pennant (CityView.cs:470). With the works card open, own weaving shed could not be found on the plan.
- Clicked plot not highlighted while its card is open (only preview mode rings it). Card title shows raw id "BUILD ON TOWN-2".
- Build list on a town plot: 12 rows, 7 greyed "OTHER PLOT" works that cannot be built there.
- Hover card colours a rival's profit green ("Spinning mill · Halden & Sons +£100.68") — breaks colour-for-own-results rule.
- Plot key always covers plan's top-right corner while an 80 px band under the plan is empty; zoom box covers bottom-left.
- "Town / Streets / Plots" zoom label is cosmetic (only scale changes, max 3x); bottom-left box spends ~200×100 px on "LAYER / right-drag to pan". Pit-head mineral roundels ~10 px, unreadable.
Alternatives:
- A (conservative): ring own works in madder with a profit chip; rivals get soot ◆ + house initial, neutral profit text; prussian ring on selected plot; readable plot names ("Town plot 2 · Deansgate"); list only works that fit, plus "6 need other ground ›".
- B (recommended): A + key becomes a filter bar in the free band under the plan ("Show: All · Town 4 · Riverside 8 … · Yours 1 · Rivals 5"; clicking a kind dims the rest, like Anno's build-menu highlight); zoom moves into a breadcrumb ("‹ Britain › Manchester · 31k · 20/23 free · − +"); leader line from selected plot to its card.
- C (ambitious, build-first placement + chain lines): pick a works first; every plot it fits lights up with its estimate, rest dims (Anno/Cities placement); Anno 1800 production-chain lines show input sources and which of your works the output feeds ("yarn 450 lb/wk → your shed, needs 2,000").
Recommend: B — fixes ownership, selection and noisy list at lowest cost; C after the lens work. · mock: mocks/town-B.png (ambitious: mocks/town-C.png)
Impact/effort: High / S–M (CityView chrome, CityPlotMarks key, hover-card colour rule, build-list filter in Main.OnPlotClicked/BuildList)

## Layered zoom and navigation (map ↔ town ↔ plot/works)
baseline: map-merchant-1771.png → town-manchester.png → town-manchester-plot-own.png · open: click town, click again; click plot; Esc or "Zoom out"
Scores: H 3 · PD 3 · G 2 · I 3 · A 2 · T 2 · C 2. Clicks: map → plan 2; plan → works card 1; works → Ledger page 1; plan → map 1.
Problems:
- Two clicks to enter, governed by hidden flag `_mapClickArmed` (Main.cs:316); at start Manchester is preselected but not armed, so first click does nothing visible.
- Wrong hints: card says "Click a town on the map to open it." when it is open; another hint ("click the town on the map again…") sits deep in the card.
- Map ↔ plan is a screen swap (0.22 s fade+scale): no zoom continuity, no neighbours; scroll-out leaves the plan but scroll-in doesn't enter it.
- L2 (works) is only a right-card swap; nothing on the plan marks which building the card belongs to.
Alternatives:
- A: single click selects + hover card; double-click or scroll-in enters; breadcrumb is the one back affordance on every layer; highlight the works the card belongs to.
- B (recommended): A + real L0 scroll zoom with cross-fade into L1 past a threshold (as style guide specifies); zoom rail naming the layer, click-to-snap.
- C (ambitious): single continuous map; town plans drawn in place at county zoom; L2 a works vignette rising from its plot (Guild 2).
Recommend: B — delivers the specified Guild-2 feel without new art; C long-term. · mocks: mocks/map-C-continuous-zoom.png (zoom rail + breadcrumb), hover card in mocks/map-B-lens-house.png, breadcrumb in mocks/town-B.png
Impact/effort: High / M for B (MapView zoom transform, Main enter/leave), L for C (plan rendering inside MapView, LOD)

## Map overlays and modes
baseline: map-merchant-1771.png, map-logistics-overlay-ref.png (flows exist only on a separate modal map), map-route-planner.png · open: `--logistics`, `--route manchester:london`
Scores: H 2 · PD 1 · G 1 · I 2 · A 2 · T 1 · C: logistics 2+ clicks, modal; no prices/resources/politics view.
Problems:
- Only overlay = seats on/off. Flows, warehouses, "needs you" only in Logistics modal; buy/sell ends only in Route planner; each a separate MapView instance with its own legend.
- No price-geography view though prices are the core of the game. Deposits only on town pit-heads.
- Rail/canal eras change the network but there's no Transport view (capacity, £/ton, days per link).
Lens set (recommended):
| Key | Lens | Shows | Borrowed pattern |
|---|---|---|---|
| 1 | House (default) | your works, warehouses, orders, cargo in madder | Vic3 "my buildings" |
| 2 | Trade flows | all cargo by good, width = volume, rivals in soot | OpenTTD cargo-flow overlay |
| 3 | Prices | one good, neutral ink columns + ▲%, cheapest/dearest tags | Vic3 market map mode |
| 4 | Resources | deposit roundels, unused pit-heads | Anno fertility icons |
| 5 | Transport | links by mode, days and £/ton; era upgrades | OpenTTD transport overlay |
| 6 | Seats | country seats, standing, rents | CK3 realm map |
| 7 | Politics | boroughs, votes, reform pressure | EU4 diplomatic mode |
Recommend: ship lenses 1–3 first; Logistics and Route planner then become the Trade lens with a side sheet. · mocks: mocks/map-B-lens-house.png, mocks/map-B-lens-prices.png
Impact/effort: High / M (1–3), M (4–7)

## Cross-cutting and navigation
- Model: one world map with three nouns — layer (zoom), lens (what the map shows), card (what is selected). Breadcrumb = back path everywhere; number keys switch lenses; scroll moves between layers. Right-card tabs should follow the selection, not act as global navigation (pick a town → town card; pin a good → Prices lens).
- Move out: "Trade in lots of 100" control and map hint text in the town card; fixed legend (into lenses); seat toggle in Route planner/Logistics maps.
- Move in: Logistics flows and "needs you" → Trade lens; Route planner's BUY HERE/SELL HERE ends and gilt "Your works" plate reused on the main map; Parliament/borough data → Politics lens; seats → Seats lens.
- Shared components: ownership mark (madder pennant/ring = yours; soot ◆ + initial = rival) on map, plan, lists, Ledger; chip (icon + number, Franklin 15–16 px); selection ring (prussian 2–5 px) with leader to card; hover card (plan paper card, lockable via RichText); lens legend box; breadcrumb incl. zoom.
- Colour rule fixes: plan hover card for rivals (CityView.DrawHoverCard uses Good/Bad for every firm) and the map's gold.
- Also seen: `--demo --advance` firms go bankrupt by 1772; red OVERDRAWN strip and dispatch popups cover the map. Build list shows double minus ("-£1,770 left").
- Harness caveats: no 1850s baseline possible (demo bankruptcy); 1795 shots used `--start gentry` without `--demo`. `--plot` needs sim ids (riverside-N, town-N). Clicking a rival's plot does nothing.
