# era/ — era chrome and event vignettes (Phase 2+)

Per era folder (`era1_copperplate`, `era2_steel`, `era3_litho`, `era4_chromo`): `cartouche.svg` 480x160 (no text; clear text panel roughly x 60-420, y 50-125), `corner.svg` 64x64 (top-left orientation; mirror with scale(-1,1)/(1,-1) for other corners), `border_strip.svg` 64x16 (tiles seamlessly horizontally), `event_card.svg` 360x480 (no text).
Event card layout: title band y 16-38, vignette window x20 y44 320x200 (exactly a vignette's size, window filled `paper`), divider ~y262, text panel y282-454.
Era flavour per art-direction section 5: 1 copperplate (swag and urn, bead-and-reel, hand wash), 2 steel (guilloche, railway-wheel finials, fine rules), 3 litho (Gothic gable, trefoil arcade, gilt and madder tint), 4 chromo (dot-screen halftone, bold colour bands, roundels).

`vignettes/` 320x200 finished illustrations: `vignette_cotton_famine`, `vignette_railway_mania`, `vignette_reform_agitation` (no readable text; banners are blank cloth with emblems).
PNGs in `png/1x`, `png/2x` (per-era subfolders); contact sheet `_sheet.png`. `_src/` has the generator scripts (build-time only).
