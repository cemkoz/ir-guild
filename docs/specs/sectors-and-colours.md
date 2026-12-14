# Sectors and one colour scheme for goods and works: client spec

Cem (2026-12-14): "For all goods, you should find categories, same for buildings, and consistent colour schemes across them."

**Rule.** Every good and every works type belongs to one **sector**. The sector gives the list group and the **colour**; the good's existing
`category` (food, raw_material, intermediate, consumer, capital) stays the icon's **frame shape** (style guide: circle, octagon, double ring,
beaded, gear). A works type wears its main output's sector colour, so a Spinning mill, cotton yarn and cotton cloth are all indigo.

**Data** (sim side merged with this spec)
- `data/game/sectors.json` → `GameData.Sectors` (`Sector`: `Id, Name, Colour "#RRGGBB", Pigment`), in display order.
- `Good.Sector`, `BuildingType.Sector` (GameData); `GoodSnapshot.Sector` (WorldSnapshot.Goods).

| Order | Sector id | Name | Colour | Pigment | Goods now (+ planned waves 1–2) |
|---|---|---|---|---|---|
| 1 | farm_food | Farm & food | `#6F7F3F` | sap green | grain (+ barley, hops, meat, hides, tallow, raw_wool*) |
| 2 | drink_groceries | Drink, groceries & tobacco | `#7A2E4A` | claret | (+ beer, raw_sugar, sugar, tea, tobacco_leaf, tobacco) |
| 3 | textiles | Textiles & clothing | `#3F4E7C` | indigo | raw_cotton, cotton_yarn, cotton_cloth (+ woollen_cloth, printed_cloth) |
| 4 | fuel | Coal & oil | `#4A4440` | soot | coal, petroleum |
| 5 | iron_steel | Iron & steel | `#5E6A72` | gunmetal | iron_ore, pig_iron, bar_iron, steel |
| 6 | metalwares | Hardware & cutlery | `#C3913A` | ochre | hardware, cutlery |
| 7 | chemicals | Chemicals & rubber | `#7A5C8E` | mauve | soda, dyestuff, raw_rubber (+ salt, sulphuric_acid, soap) |
| 8 | building | Brick, glass, pottery & timber | `#A86A4A` | terracotta | (+ bricks, glass, earthenware, timber) |
| 9 | paper_leather | Paper & leather | `#7A5434` | umber | (+ rags, paper, leather) |
| 10 | engineering | Engineering & motors | `#2F4F6F` | Prussian blue | machinery, magneto, motor_car |
| 11 | utilities | Power & telephones | `#D9A936` | gamboge | electricity, telephony |

\* raw_wool is a farm product but sits under textiles, so the wool chain reads as one colour; the data will say `textiles`.

Works types today: farm → farm_food; coal_pit → fuel; iron_mine, blast_furnace, iron_forge, steelworks → iron_steel;
hardware_workshop, cutlery_workshop → metalwares; spinning_mill, weaving_shed → textiles; alkali_works, dye_works → chemicals;
engineering_works, magneto_works, motor_works → engineering; power_station, telephone_exchange → utilities.

**Use in the client**
1. Every goods or works list (market board, price current, build list, warehouse, order/route builders, Industry card, Compendium)
   groups by sector in the order above, with a small swatch and the sector name as a collapsible header. Within a sector, raw before
   intermediate before consumer.
2. Icons: sector colour as the wash inside the category frame. Price-graph series lines take the sector colour; two goods of one sector
   on one graph are told apart by dash pattern (solid, dashed, dotted), not by a new colour.
3. Works on the town plan and build list: the plot's building badge takes the sector colour; the madder swallowtail stays the house's
   ownership mark.
4. Reserved colours stay reserved: verdigris/vermilion (profit/loss), madder (player), gilt (money). No sector uses them.
5. Combine with goods visibility (`goods-visibility-ui.md`): a sector header with no visible goods is hidden.

**Acceptance**
- Each of the 11 swatches passes 3:1 contrast against paper `#EFE6D2` with ink text legible on a 25% tint (check and adjust lightness
  only, keeping the hue, if any fails; tell the goods thread which values changed so the data follows).
- Screens show one colour per sector everywhere: a screenshot set (market board, build list, price graph, town plan) in the PR.
- No hard-coded goods-to-colour tables in client/: colours come from `GameData.Sectors`.
