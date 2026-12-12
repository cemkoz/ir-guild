# Link drawing (procedural, Line2D)

Links are drawn by the client from `britain_layout.json` city x,y (viewBox px). Colours: palette.json `link_mode`.
Draw order: sea, road, canal, rail, then city markers on top. Round joins/caps, antialiased.

| mode (data/game/links.json) | Draw | Sample |
|---|---|---|
| road | Line2D ochre #C3913A width 5, then Line2D paper_light #F7F1E3 width 1.8 on the same points (reads as a double line) | link_road.svg |
| river_canal | Line2D prussian #2F4F6F width 3; lock ticks: every 24 px of path length, perpendicular segment 12 px long (6 each side), prussian width 1.6 | link_canal.svg |
| coastal_sea | Line2D prussian width 2 dashed: 10 px on, 6 px off (Godot: draw_dashed_line or walk the polyline). Route via sea waypoints, not the straight chord (see _preview: Liverpool-London goes round Land's End) | link_coastal_sea.svg |
| rail (later) | Line2D ink #2B2420 width 3; cross-ties every 8 px, perpendicular 12 px long, ink width 1.6 | link_rail.svg |

Scale: widths above are in the 1600x2000 map space. If the map camera zooms, keep them in map space (they scale with the map) or clamp min 1.5 px on screen.
Highlight a selected link by drawing a wider prussian line at 25% alpha under it (or ink for hover); never glow.
Sample strips are 200x40, line at y=20.
