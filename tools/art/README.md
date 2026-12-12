# tools/art — art generators

- `render.js` — SVG → PNG and HTML page screenshots via Playwright Chromium. See header comment.
- `make_map.py`, `make_symbols.py`, `make_preview.py` — map (needs `pip install shapely`; input: Natural Earth `ne_10m_land.geojson`). Run with `python3 -I`.
- `goods/` — `python3 tools/art/goods/build.py` regenerates goods SVGs + manifest.
- `buildings/` — `python3 tools/art/buildings/build.py mvp p2 extra`.
- `ui/` — `gen.py` (textures, icons), `theme.py`, `mock.py`, `sheet.py`.
- `dynasty/` — node scripts for crests, frames, silhouettes.

Some scripts still carry absolute `/home/user/ir-guild` or `/tmp` paths from the session that made them; fix on first reuse.
