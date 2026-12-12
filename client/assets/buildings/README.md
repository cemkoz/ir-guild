# Buildings

Front elevations on a ground line, canvas 128x96 (flag 24x32), transparent background, palette-only washes.
Source of truth: `<id>.svg`; PNGs in `png/128/` and `png/256/`; index in `buildings_manifest.json`
(`id, file, mvp, recipe_id_or_null, era`).

- MVP (12): blast_furnace, hardware_workshop, cutlers_workshop, spinning_mill, weaving_shed, farm, colliery, iron_mine, warehouse, counting_house, dock, import_house.
- Later (20): water_mill, steam_mill, puddling_forge, foundry, bessemer_works, pottery_kiln, brewery, glassworks, chemical_works, gasworks, railway_station, railway_works, bank, exchange, newspaper_office, mechanics_institute, shipyard, telegraph_office, terraced_housing, country_house.
- Overlays: `construction_scaffold.svg` (128x96, draw over a building), `player_flag.svg` (24x32; pole foot at x=6,y=31; place at a building's roof ridge).
- Recipe map: smelt_pig_iron->blast_furnace, forge_hardware->hardware_workshop, forge_cutlery->cutlers_workshop, spin_yarn->spinning_mill, weave_cloth->weaving_shed.
- Art uses clipPath for hatching (no filters/gradients). Dock and warehouse include water below the ground line (y up to 92).
