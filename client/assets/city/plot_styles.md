# Plot state styles (draw procedurally on any polygon)

Samples: `overlays/plot_*.svg` (176x96, plot rect 160x80). The client draws these in Godot with `Polygon2D` (fill) + `Line2D` (outline, `closed = true`, joint/cap = round) on each plot polygon from `plots.json`.
All colours are `client/assets/ui/palette.json` tokens. Widths are in plan units (the plan is 2400x1600); divide by camera zoom if you want constant on-screen width.

| State | Fill (Polygon2D) | Outline (Line2D) | Extras |
|---|---|---|---|
| vacant (for sale) | gamboge `#D9A936` alpha 0.20 | ink `#2B2420`, 1.6, dashed 7 on / 5 off | price on hover (UI tooltip) |
| hover | paper_light `#F7F1E3` alpha 0.25 | ink, 2.0, solid | tooltip |
| selected | prussian `#2F4F6F` alpha 0.14 | prussian, 2.4, solid | 4 corner ticks, 12 long, 3 wide, prussian, set 5 outside the bbox corners (L-shapes pointing inward) |
| owned (you) | family colour (default madder `#8E2F3A`) alpha 0.10 | family colour, 1.4, solid | pennant `buildings/player_flag.svg` at 1.7x, pole foot at (bbox.max_x - 10, bbox.max_y - 2); tint the flag cloth with the family colour |
| rival | soot `#4A4440` alpha 0.10 | soot, 2.0, solid | same pennant in soot (rival family colour later) |
| unavailable | ink_faint `#8C7E6E` alpha 0.12 | ink_faint, 1.2, solid | 45 degree hatch, ink_soft `#5A4E44`, 1.0 wide, 9 apart, clipped to polygon |
| under construction | as owned | as owned | draw `buildings/construction_scaffold.svg` instead of the building (same scale/anchor as the building); keep the pennant |

Godot notes
- Dashed outline: Godot's `Line2D` has no dash; build it from segments (walk the polygon perimeter, emit 7-unit segments every 12 units), or use a `CanvasItem` `draw_dashed_line`.
- Hatching: either a shader-free `_draw()` loop of lines clipped by the polygon (`Geometry2D.clip_polyline_with_polygon`) or a pre-baked `Polygon2D.texture` repeat.
- Draw order (back to front): `plan.svg` -> state overlays -> elevations and props sorted by anchor y -> pennants -> hover/selected on top.
- The vacant wash is deliberately light so the plan ground shows through; the plan already leaves bare land in every plot footprint (and 44 units to the north for the building to rise into).
- Do not animate with glows or pulses; selection is a crisp prussian outline (a 0.15 s alpha fade is fine).
