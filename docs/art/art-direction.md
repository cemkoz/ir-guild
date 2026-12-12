# IR Guild — Art Direction v1

Owner: Graphics. Status: v1 (2026-12-12). Final say: Cem.

## 1. The idea in one line

**"The merchant's engraved ledger."** The game looks like the paper world its protagonists actually lived
in: copperplate-engraved trade cards, hand-tinted county maps, canal-company prospectuses, the printed
price-current, the account book. Ink line on cream paper, coloured with a small set of transparent
washes made from pigments a Georgian colourman really sold.

Why this, and not something else:
- **Original.** Comparable games go painterly-3D (sun-lit towns, saturated toy buildings) or
  parchment-fantasy. We go *documentary print culture*: flat, linear, diagrammatic. It reads as
  information first, which suits a game about prices and routes.
- **Period-true.** Every visual device has a dated British source type (see §6). Nothing is pastiche of
  a specific artist or a specific game.
- **Cheap and scalable.** Vector line + flat wash is easy for agents to produce consistently as SVG, and
  scales from the MVP schematic map to richer later-phase illustration (more hatching, vignettes)
  without a change of language.
- **The style can age with the game.** 1770 starts as copperplate and hand wash; by the 1850s the
  chrome shifts toward steel-engraving and lithographed colour; by 1900 toward chromolithograph
  and early half-tone. Same palette family, era-dependent ornament (see §5).

## 2. Rules every asset follows

| Rule | Value |
|---|---|
| Ground | Paper, never pure white. `paper` #EFE6D2. |
| Line | "Iron-gall ink" `ink` #2B2420. Never pure black. |
| Colour | Flat transparent washes from the palette below only. **No gradients, no drop shadows, no glows, no bevels, no photographic texture.** |
| Shading | Engraver's hatching: parallel 1 px lines in `ink_soft` at 45° (or following form). Cross-hatch for deep shade. |
| Stroke weights (at 64 px icon scale) | Outline 2.0, detail 1.25, hatching 0.75–1.0. Round joins and caps. Scale proportionally. |
| Light | From the upper left, always. Shade falls lower right. |
| Text in art | None. Labels are UI text so they localise and stay sharp. |
| Perspective | Icons: front elevation or ¾ "trade-card" view. Buildings: front elevation on a ground line. Map: plan view. Never isometric (keeps us away from the city-builder look). |
| Format | SVG source of truth (Godot imports SVG natively). PNG renders in `png/<size>/` for anything that needs raster. |

## 3. Palette (all values are also in `client/assets/ui/palette.json`)

Paper and ink
| Token | Hex | Use |
|---|---|---|
| `paper` | #EFE6D2 | Main ground, panels |
| `paper_light` | #F7F1E3 | Raised surfaces, input fields |
| `paper_deep` | #E2D5B8 | Recessed areas, table stripes |
| `paper_edge` | #C9B892 | Panel borders, rules |
| `ink` | #2B2420 | Lines, body text |
| `ink_soft` | #5A4E44 | Secondary text, hatching |
| `ink_faint` | #8C7E6E | Disabled, gridlines |

Washes (Georgian/Victorian pigments)
| Token | Hex | Pigment / use |
|---|---|---|
| `prussian` | #2F4F6F | Prussian blue. Water, canals, **intermediate goods**, selection |
| `sea` | #B7C6C4 | Dilute Prussian. Sea fill on map |
| `verdigris` | #4F8A7B | Copper green. Positive change, profit, growth |
| `sap_green` | #6F7F3F | Sap green. Fields, **food goods** |
| `land` | #DCD0AC | Dilute ochre. Land fill on map |
| `ochre` | #C3913A | Yellow ochre. Roads, highlights |
| `gamboge` | #D9A936 | Gamboge. Warnings, attention |
| `vermilion` | #B5432F | Vermilion. Losses, danger, unrest |
| `madder` | #8E2F3A | Madder lake. **Consumer goods**, the player's family colour default |
| `umber` | #7A5434 | Burnt umber. **Raw materials**, earth, timber |
| `soot` | #4A4440 | Lamp black wash. Smoke, coal, iron |
| `gilt` | #B08D3C | Gold leaf. Money, prestige, titles (sparingly) |

Semantic mapping (UI): profit = `verdigris`, loss = `vermilion`, warning = `gamboge`,
selection/focus = `prussian`, money = `gilt` on `ink`.

**Category coding is colour *and* shape** (colour-blind safe; red/green never the only cue):

| Category | Frame colour | Token frame shape |
|---|---|---|
| food | `sap_green` | plain circle |
| raw_material | `umber` | octagon |
| intermediate | `prussian` | circle with inner ring (double rule) |
| consumer | `madder` | beaded circle (dots around the rim) |
| luxury / colonial (later) | `gilt` | scalloped circle |
| technology (later) | `soot` | gear-toothed circle |

The goods token deliberately borrows the *form* of the 18th-century trade token (copper coin issued by
traders when royal small change ran short; Birmingham made millions in 1787–97): a roundel
with a device in the middle. It is our generic form; no specific token is copied.

## 4. Asset families (MVP first)

| Family | Path | Canvas | Spec |
|---|---|---|---|
| Goods tokens | `client/assets/goods/<good_id>.svg` | 64×64 | Roundel frame per category, device in the middle, ink + one or two washes |
| Buildings | `client/assets/buildings/<id>.svg` | 128×96 | Front elevation on a ground line, chimney smoke as hatched wisps (never grey blobs) |
| City markers | `client/assets/map/city_<tier>.svg` | 48×48 | Map-symbol style: town = circle; borough = circle + spire; great town = walled circle; metropolis = double circle with dome |
| Map | `client/assets/map/britain.svg` + `britain_layout.json` | 1600×2000 | Hand-tinted county-map look: sea `sea` with coastline water-lining (ripple lines offshore), land `land`, coast in `ink`; cartouche, compass, scale bar |
| Transport links | `client/assets/map/links.json` (+ samples) | — | road = `ochre` double line; canal/river = `prussian` solid with lock ticks; coastal sea = `prussian` dashed; rail (later) = `ink` line with cross-ties |
| UI kit | `client/assets/ui/` | — | See `ui-style-guide.md` |
| Fonts | `client/assets/fonts/` | — | Libre Caslon (Text, Display), Libre Franklin. SIL OFL. |

## 5. Era ornament (later phases)

| Era | Chrome flavour |
|---|---|
| I. Water and wool, 1770–1815 | Copperplate: thin rules, Caslon, swag-and-urn cartouches, hand-wash colour |
| II. Steam and rail, 1815–1850 | Steel engraving: finer hatching, bolder "fat-face" display titles (Caslon Display), railway-company vignettes |
| III. High Victorian, 1850–1880 | Lithograph: richer tint panels, Gothic-revival borders, more `gilt` |
| IV. Second industrial, 1880–1914 | Chromolithograph and early half-tone: dot-screen shading, sans-serif (Libre Franklin) gains prominence, poster-like colour blocks |

The palette is constant; ornament, hatching density and display typeface move. Players feel time pass
through the paper.

## 6. Reference *types* (look at the genre, copy nothing)

- 18th-c. tradesmen's cards and bill-heads (engraved shop-front vignettes).
- County maps with hand-coloured boundaries; canal and turnpike plans deposited with Parliament.
- Ordnance Survey Old Series (1801–) for map symbology restraint.
- Conder tokens (1787–97) for the roundel form.
- Ledgers and price-currents for UI tables.
- Late-Victorian railway posters (era IV only).

All historical sources are public domain, but we still **draw new**: no tracing, no scanned textures.

## 7. What we never do

Isometric toy towns; glossy bevelled buttons; parchment-with-burnt-edges fantasy; sepia photo filters;
copying any building silhouette, icon or HUD layout from another game.
