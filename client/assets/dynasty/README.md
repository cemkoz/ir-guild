# dynasty/ — crest kit, portrait frames, silhouettes, tree nodes (Phase 2+)

All SVG hand-readable, palette-only, no text. PNGs: `png/1x/` and `png/2x/` (same sub-structure). Contact sheet: `_sheet.png`.
`tools/art/dynasty/*.js` are the build scripts that emit the SVGs (node; `node crest.js && node frames.js && node sil.js`). Not needed at runtime.

## Crest kit (`crest/`)
| Dir | Content | Canvas |
|---|---|---|
| `shields/` | `shield_heater`, `shield_english` (rounded), `shield_lozenge` (women/widows). Outline + paper fill. | 96x112 |
| `divisions/` | `division_{plain,per_pale,per_fess,per_bend,quarterly,chevron,chief}`: black shapes = region painted with `tinctures[1]` (clip to shield). `plain` is empty. | 96x112 |
| `charges/` | 13 charges, master files use sentinel fill `#FF00FF` for the tincture: beehive, anchor, wheatsheaf, cog, shuttle, anvil, ship, lion (passant), stag, key, tower, star, house_mark (merchant's mark for manufacturer families). | 64x64, origin at centre |
| `charges/_or/` | same, pre-filled gilt (these are what the PNGs are rendered from) | 64x64 |
| `mantling/` | `mantling_pair.svg` leaf mantling (tinctures[0] + paper_light) | 144x144 |
| `examples/` | 8 composed crests + `examples.json` (specs) | 144x144 |

Tinctures: gules=madder #8E2F3A, azure=prussian #2F4F6F, vert=sap_green #6F7F3F, sable=soot #4A4440, or=gilt #B08D3C, argent=paper_light #F7F1E3.

### Composition order (bottom to top)
1. mantling (optional; shield then sits at translate(24,16) in a 144x144 canvas, else 96x112)
2. field: shield path filled `tinctures[0]` (clip = shield)
3. division mask(s) filled `tinctures[1]` with 1.4 ink edge, clipped to shield
4. charge, filled `charge_tincture` (replace `#FF00FF`), placed per anchor table, ink outline already in the charge
5. engraver's shade: 45 degree hatching (ink_soft 0.7) on the lower-right rim (light from upper left)
6. shield outline ink 2.4 + gilt hairline inset

Charge anchor (x,y,scale in shield space; lozenge uses smaller scales): plain 48,54,1.25; per_pale/fess/bend 48,54,1.15; quarterly 48,56,0.95; chevron 48,81,0.66 (below the band); chief 48,69,1.0. See `tools/art/dynasty/crest.js` (`ANCH`, `ANCH_LOZ`, `compose()`) for the reference implementation, including the hatch clip.

```json
{"shield":"heater","division":"per_pale","tinctures":["azure","argent"],"charge":"cog","charge_tincture":"sable"}
```
Note: charge on a same-coloured field is the caller's job to avoid (rule of tincture: metal on colour, colour on metal).

## Frames (`frames/`)
- `portrait_oval_{copperplate_1770,steel_1830,litho_1860,chromo_1900}`: 160x200, opening is TRANSPARENT (ellipse centre 80,100 radii 60x80). Draw the portrait under it.
- `silhouette_{man,woman}_{1770,1850}`: 160x200, shade cut-paper profiles on a paper_light oval, already clipped to the 60x80 opening; put an oval frame over them.
- `tree/node_{member,head,deceased,married_in}`: 120x60 nodes (head = gilt double rule, deceased = mourning border + cross, married_in = cut corners + dashed rule).
- `tree/conn_*`: 16x16 tileable connectors (v, h, elbow_dr/dl, tee_down/up; `_adopted` = dashed ink_soft). `conn_spouse_h` (double rule), `conn_spouse_knot` (32x16, interlinked gilt rings), `conn_spouse_divorced`.
Connector rules: descent = single 1.8 ink line, parent->children via tee_down then h then elbow/v drops; spouses joined by double rule (knot at the midpoint); adoption dashed; divorce slash in vermilion (only place red is used for state).
