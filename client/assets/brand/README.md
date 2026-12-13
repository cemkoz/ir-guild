# Brand kit: A Nation of Shopkeepers

Subtitle: "Industry and Dynasty, 1770-1914". Concept: a shopfront fascia board (double rule, notched corners,
corner bosses) crowned by a beaded madder roundel. The roundel shows a balance (trade) whose pillar is a
factory chimney (industry) under a coronet (dynasty). All lettering is converted to paths (Libre Caslon Display,
Caslon Text Italic, Libre Franklin), so no font is needed to render. Text-in-art is allowed here only (logo).

Regenerate: `python3 tools/art/brand/gen_brand.py && gen_icon.py && gen_splash.py && gen_menu_icons.py && render_all.py`
(needs fonttools, uharfbuzz, Pillow, Chromium via tools/art/render.js).

| File | Size | Use |
|---|---|---|
| logo_full.svg / png/logo_full(@2x).png | 1600x700 | Title screen, splash, store page, on paper or any light ground |
| logo_light.svg | 1600x700 | Same, for dark grounds (ink, soot, map at night, video) |
| logo_wordmark.svg | 1600x520 | No frame: headers, credits, small placements next to other chrome |
| logo_emblem.svg | 200x200 | Square mark: avatars, save slots, watermark, loading spinner centre |
| icon.svg (>=48 px), icon_small.svg (<=32 px) | 64x64 | App icon. png/icon_{16..1024}.png; sizes 16/24/32 are rendered from icon_small (no beads, no chains) |
| icon.png (256), icon.ico | | Godot `application/config/icon`, Windows exe (16,24,32,48,64,128,256) |
| splash.svg | 1920x1080 | Boot/loading screen. Loading bar slot: x 580..1340, y 984..1000 (fill drawn is a 38% placeholder; the client should draw its own fill). Caption space: y 900..970 centred |
| loading_tips_frame.svg | 900x200 | Card behind rotating tips; text area inside x 40..860, y 50..170 |
| ui/svg/icons/menu_*.svg (+ png/icons/24, 48) | 24x24 | continue, new_game, load, multiplayer, compendium, settings, quit |

## Rules
- Minimum sizes: logo_full 320 px wide (below that use wordmark or emblem); wordmark 200 px wide (the subtitle is
  unreadable below ~360 px wide: drop it by using the emblem); emblem 32 px; app icon 16 px (icon_small).
- Clear space: half the emblem diameter (about 0.5 x emblem height) on every side; for the wordmark, the height of the "N" of NATION.
- On paper (#EFE6D2 / paper_light): logo_full or wordmark. On ink/soot/dark photography or darkened map: logo_light.
  Never place logo_full on mid-tone or busy art; put it on a paper panel.
- Do not recolour, stretch, add shadows or glows, retype the title, or set the subtitle in another face. The subtitle
  may be omitted only by using logo_wordmark-free variants (emblem). Translations of the subtitle are UI text, not the logo.
- Colours are palette tokens only (ink, paper_light, madder, gilt, umber, ochre).
- Known limit: the chimney reads as a brick pillar at small sizes; there is no smoke plume (it would collide with the beam).
