# City layer (L1): pictorial town plans

Spec: `docs/art/ui-style-guide.md` section 0 (Zoom layers). A city is an engraved street plan seen from above, with buildings drawn as small upright elevations standing on their plots (period bird's-eye town-plan convention; not isometric, not 3D). Same world as `map/britain.svg`: same paper, ink, washes, frame and compass idiom.

## Contents
| Path | What |
|---|---|
| `manchester/plan.svg` | 2400x1600. Manchester c.1780 (stylised, not traced): Irwell, Irk, Medlock, Bridgewater basin at Castlefield, Market Place, church, radiating roads, fields |
| `manchester/plots.json` | 26 buildable plots + 5 decorative fixtures, plus `props` (street furniture placements) |
| `birmingham/plan.svg`, `plots.json` | 2400x1600. Birmingham c.1780, lower fidelity: no river, canal basin, many small workshops. 15 plots + 3 fixtures |
| `liverpool/` | 2400x1600, c.1780. Mersey along the west edge, three enclosed wet docks (George's, Old, Salthouse) with entrance cuts and swing bridges, ropewalks, town rising inland. sim counts: town 6, riverside 2, wharf 6, field 3, pithead 2 (coal pits) |
| `sheffield/` | 2400x1600, c.1780. Hilly (contour lines), Don and Sheaf confluence at Lady's Bridge, weirs, mill goits and wheel pits, steep hedged fields, collieries to the east. town 6, riverside 6, field 3, pithead 3 |
| `london/` | 2400x1600, c.1780. CROPPED City district: Thames on the south edge with the legal quays and two watergates, London Bridge approach, dense blocks, a domed cathedral and a moated fortress precinct drawn in plan (decor only, no plot), roads out N and E to fields. town 12, riverside 6, wharf 6, field 4, pithead 2 (= brick-fields / clay pits, not coal; see `notes` in its plots.json) |
| `newcastle/` | 2400x1600, c.1780. Tyne along the south edge (Gateshead as a decorative sliver), paved quayside with nine coal staithes (jetties + chutes), colliers and keels, multi-arch bridge with houses, castle keep + church precinct + town wall as decor, three timber waggonways from pits to the staithes. sim counts: pithead 6 (edge_1..6), wharf 4 (quay_1..4), town 4, riverside 2, field 2; plus one `unavailable` plot (`moor`, Town Moor) |
| `overlays/plot_*.svg` | Plot-state style samples; how to draw them on arbitrary polygons: `plot_styles.md` |
| `filler/` | `terrace_row`, `church`, `market_hall`, `chapel` (64x48 elevations, ground line y=44) and `tree` (24x32), `lamp` (16x32), `cart` (32x24) |
| `_preview.png` / `.html` | Composed Manchester preview (plan + elevations + every plot state + legend). Birmingham: `birmingham/_preview.png` |

## Coordinates and scale
- All coordinates are plan units = pixels of `plan.svg` at 1x (viewBox = `width`/`height` in plots.json). North is up.
- Plot `size` -> footprint (w x h) -> building draw scale (buildings are 128x96 canvases, ground line at y=84, centre x=64):

| size | footprint | draw_scale | building width at 1x |
|---|---|---|---|
| small | 112 x 56 | 0.875 | 112 px |
| medium | 144 x 60 | 1.125 | 144 px |
| large | 180 x 68 | 1.4 | 180 px |

- `anchor` = centre of the building's ground line (footprint bottom - 6). Place a building sprite with its (64, 84) pixel at `anchor`, scaled by `draw_scale`. The elevation rises up to ~96*scale above the anchor; the plan keeps bare ground there.
- Fixtures with `building: "filler/<id>"` use the 64x48 filler (ground line y=44, centre x=32) at `draw_scale` (= footprint w/64*0.95). Other `building` values are ids in `client/assets/buildings/`.
- Sort all elevations and props by anchor y (painter's order). Props (`tree`, `lamp`, `cart`) have their ground point at the bottom centre: tree (12,31), lamp (8,31), cart (16,22).
- Zoom: L0 -> L1 cross-fade centred on the city marker; the plan is its own coordinate space (not geo-registered to the Britain map).

## plots.json
```
{city, width, height, plots:[{id, kind: plot|fixture, polygon:[[x,y]x4], anchor:[x,y], size, terrain: waterside|canal|street|edge,
  initial_state: vacant|existing|unavailable, building: null|"<building_id>"|"filler/<id>", draw_scale, notes}], props:[{asset,x,y,s}]}
```
- `kind: fixture` = decorative town landmark, never buyable. `existing` plots with a real building id are the starting NPC works.
- Terrain tags drive gameplay: `waterside` = water-power eligible (river/brook), `canal` = canal basin quays, `street` = road frontage, `edge` = open ground at the town edge (cheap, far from market).
- Plot ids are stable keys the sim can reference; the sim owns the real state (owner, price, building). `initial_state` is only a seed. Client never mutates it.

## Authoring a new city (template)
1. Copy `tools/art/city/birmingham.py` -> `<city>.py`. Set `SPEC`: `rivers` (centreline, width), `canals`, `basins` (polygons), `streets` (centreline, width; >=22 gets an ochre dashed centre), `places` (paved squares), `yards`, `town` (ellipses `cx,cy,rx,ry` that bound the built-up area; blocks thin out toward the edge, fields start outside), `plots` (centre cx,cy + size), `props`, `seed`.
2. `python3 -I tools/art/city/run.py <city>` writes `plan.svg` and `plots.json` and prints validation warnings: a plot overlapping water, street or another plot, or too near the frame. Fix by moving the plot or the street (market-hall fixtures sitting inside a Market Place are expected).
3. `python3 -I tools/art/city/preview.py` and render `_preview.html` with `node tools/art/render.js --sheet ... 2400`; LOOK at it.
4. Required SVG group ids in `plan.svg` (stable for the client to restyle/toggle): `ground` (land, fields, hedges), `water`, `streets`, `blocks`, `decor` (yards, trees), `frame` (neatline, compass_rose, scale_bar). No text, no filters/gradients, palette hexes only. Keep the plan under ~0.6 MB.
5. Rules for a believable plan: rivers get ink banks + prussian water-lining inside; roads are paper_light channels with ink edges; keep each plot's footprint free of streets and 44 units of bare ground to its north; waterside plots within 10-30 units of the bank, canal plots on a basin quay; at least one market place and one church as fixtures.

Generators: `tools/art/city/{city_lib,manchester,birmingham,run,preview,filler,overlays}.py` (deterministic: seeded).


## Sim plot ids (ADR-003)
Each buildable plot carries `sim_id` (`<kind>-<n>`, n from 1) and `sim_kind` (riverside | wharf | town | field | pithead),
matching `CitySnapshot.Plots[].Id/Kind`. Fixtures and `unavailable` plots have `sim_id: null` (art only).
`sim_plot_counts` at the top level is what the sim's city data must declare for a city that has a plan.
Mapping from art terrain: waterside→riverside, canal→wharf, street→town, edge→field (two edge plots per city are pithead).

## Cities (all with plan.svg, plots.json, _preview.png)
manchester, birmingham, liverpool, sheffield, london, newcastle. Newer four are generated by `tools/art/city/{liverpool,sheffield,london,newcastle}.py` via `python3 -I tools/art/city/run.py [city]` (asserts `sim_plot_counts`, derives `sim_id` from terrain: waterside->riverside, canal->wharf, street->town, edge->field; a plot spec key `sim` overrides, used for pitheads) and `preview.py [city]` (writes `_preview_<city>.html`; render with `node tools/art/render.js --sheet`). Shared decor helpers: `tools/art/city/extras.py`. plots.json of the newer cities may carry a top-level `notes` string.

## Era editions (2026-12-13)
`plan.svg` is the 1770 edition. `plan_<era>.svg` (1815, 1835, 1848, 1871, 1895) and `plan_<era>_rail.svg` are later
editions from `python3 -I tools/art/city/run.py --eras <town>`: same plots and sim ids, the base town kept, growth
(terrace grids, mills with chimneys, soot), a park from the spec's `park`, trams from 1871, and the spec's `rails`
(with stations) in the `_rail` variants. CityView (`client/scripts/CityEditions.cs`) shows the newest edition at or
before the game year, the rail variant only when the town has a working rail link, and cross-fades on change.
Edition textures import lossy (compress/mode=1, quality 0.8): about 0.6 MB each instead of 1.4 MB.
Headless check: `--view town --city manchester --edition 1871_rail`.
