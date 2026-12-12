# Goods tokens
64x64 viewBox SVG roundels, file = good id (41 goods, see goods_manifest.json; mvp:true = the 9 in data/game/goods.json).
Frame encodes category (colour + shape): food sap_green circle; raw_material umber octagon; intermediate prussian double ring;
consumer madder beaded; luxury gilt scalloped; technology soot gear-toothed. Templates: frame_<category>.svg.
PNG renders: png/32, png/64, png/128 (transparent background). Device sits inside a ~r23 paper disc.
Category mapping for later-phase goods is a guess (see manifest) and should follow data/game/goods.json when those goods are added.
Rebuild: python3 tools/art/goods/build.py (generates all SVGs, manifest and _sheet.html). Contact sheet: _sheet.png.
