# client/assets — IR Guild art

Godot resource root: `res://assets/` (this folder). Spec: `docs/art/art-direction.md`, `docs/art/ui-style-guide.md`.
SVG is the source of truth (Godot imports SVG natively); PNG renders sit in each `png/` folder.
`_sheet.png` / `_preview.png` / `_mock_hud.png` are review contact sheets, not runtime assets.

| Folder | What | MVP entry points |
|---|---|---|
| `ui/` | Palette tokens, Godot theme, nine-patches, 35 UI icons, `Palette.cs`, `MoneyFormat.cs`, mock HUD | `ui/irguild_theme.tres`, `ui/palette.json`, `ui/Palette.cs`, `ui/MoneyFormat.cs` |
| `fonts/` | Libre Caslon Text/Display, Libre Franklin (SIL OFL, licences included) | used by the theme |
| `map/` | Britain base map (Natural Earth, public domain), city layout, city markers, link styles, decor | `map/britain.svg`, `map/britain_layout.json`, `map/links_style.md` |
| `goods/` | 41 goods tokens (9 MVP) + 6 category frames | `goods/goods_manifest.json` |
| `buildings/` | 31 building elevations (11 MVP) + scaffold + owner flag | `buildings/buildings_manifest.json` |
| `dynasty/` | Crest kit, portrait frames, silhouettes, family-tree frames (Phase 2+) | `dynasty/README.md` |
| `era/` | Era chrome ×4 and event vignettes (Phase 2+) | `era/README.md` |

Generators: `tools/art/` (`render.js` rasterises SVG → PNG with the pre-installed Chromium).
Untested in Godot: the theme `.tres`, `clipPath` hatching in SVG import, `Palette.cs`/`MoneyFormat.cs` compile.
First Godot open should confirm those (see each README's "known weaknesses").
