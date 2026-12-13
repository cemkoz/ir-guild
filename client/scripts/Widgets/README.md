# Widgets: the v3.1 mocks as drop-in Controls

Graphics owns this folder. Screens (Info/, Main, Ledger…) construct these and feed them plain records; they never
reach into the sim. Every drawn widget derives from `MockControl`: it paints in **mock pixels** (the CSS px of
`client/assets/ui/_mock_v3_*.html` at 1920×1080) and is scaled by `Kit.U` (= 1/1.2, because the project's base
viewport is 1600×900). The result is pixel-identical to the mocks at 1080p. Set sizes with `MinMock`, not
`CustomMinimumSize`. For text around the widgets use `Kit.Label(text, Kit.Serif|Bold|Italic|Sans|Caps|Display, mockPx, color)`.

| Widget | Mock | Constructor / data |
|---|---|---|
| `FieldHead` | `.fh` section label + rule | `new FieldHead("Price, ten years", "monthly · band shows P10–P90")` |
| `BandChart` | commodity "Price, ten years"; Price-Current chart | `XLabels` (string? per x; null = no tick), `Series.Add(new ChartSeries(name, double?[] , color, Kit.Dash.Solid))`, optional `BandLow/BandHigh`, `Events.Add(new ChartEvent(index, "label"))`, `Format`, `ShowToday`, `Legend` (auto with 2+ series), `MinMock = new(1040, 252)` |
| `OutlookTimeline` | commodity "Outlook" | `FromYear, ToYear, Today, KnownUntil, BeyondNote`, `Items.Add(new OutlookItem(start, end?, title, note, Certainty))` |
| `TrendCard` | "Secular trends" | `new TrendCard(Certainty, title, "+18%/dec", note, rising: true)` |
| `LockedTrendCard` | "More trends unknown" | `new LockedTrendCard(title, body)` |
| `ChainStrip` | "Supply chain" | `new ChainStrip(new[] { new ChainStage(goodId, name, price, note, highlight) })`, event `StageClicked(goodId)` |
| `IntelSourceCard` | "Intelligence sources" | `new IntelSourceCard(icon48, name, owned, "Lead +6 months", "£12/yr", what, subscribe?)` |
| `PostedStamp` | "Price-current posted" | `new PostedStamp("Price-current posted", "1 March 1771")` |
| `VerdictPill` | build list / Works verdict | `new VerdictPill(Verdict.Profitable)`; `VerdictPill.FromProfit(profit, scale)` |
| `UtilBar` | Works "Utilisation" | `new UtilBar(0.92f)` |
| `RangeBar` | build list profit range | `new RangeBar(min, max, lo, hi, mark?, width)` |
| `FlowDiagram` | build folio "What it does" | `new FlowDiagram(inputs: FlowToken(goodId, "120 lb")[], buildingType, name, outputs)` |
| `SourcingBar` | Works "Input sourcing" | `new SourcingBar(0.35f, "35% · 168 lb", "65% · 312 lb")` |
| `CostBreakdownCard` | Works "Own-supply saving" (all-in cost) | `new CostBreakdownCard(title, "to date £84.20", explanation, rows (label, amount)[], "Total", total)` |

Preview against the mocks:
`godot --path client --resolution 1920x1080 res://scripts/Widgets/WidgetPreview.tscn -- --page commodity|works --shot /tmp/w.png`

## Era kits (EraKit.cs)
`EraKit.For(year)` → kit for era I–IV (boundaries 1815 / 1848 / 1880; era I always when `CityView.PeriodEditions` is off):
`Panel()` stylebox, `DrawCorners(ci, rect)`, `RuleControl()` under headings, `TitleFont`/`TitleCaps` for screen titles,
`Accent` for sub-heads. `EraPanel` is a PanelContainer that dresses itself. Preview: `--page era`.

## Portraits and family tree (Portrait.cs, FamilyTree.cs)
`new Portrait(new PortraitSpec(person.Id, person.Male, person.Age, snap.Year, family.Class, person.Traits, deceased), width)`:
an engraved profile bust in the period oval frame. Face seeded by id (stable for life); hair, dress and lines follow
age, sex, era, class and traits (old_fashioned and over-60s dress one era back; dandy; sickly; robust).
`PortraitArt.Draw(ci, rect, spec)` draws into any control. `FamilyTree { Nodes = TreeNode[] }`: generations as rows,
partners beside (`PartnerOf`), head gilt-ruled, `PersonClicked(id)`. Previews: `--page portraits`, `--page tree`.

## Country seat (EstateHouse.cs)
Mock `_mock_estate_house.png` (approved 2026-12-13). `EstateHouse.Build(model, onPerson, actions)` → whole house screen body:
cut-away house (rooms by what people do), "away" strip, person folio. `EstateHouse.FromFamily(familySnapshot, year,
industryNames, worksName, seatName, county)` places the family in rooms (head → study with office badge; managers and
sons-in-law → away; widows → dowager's rooms; under-10s → nursery; marriageable → drawing room with a suitors tag;
schooling/apprentices → library; the dead (Kin) → hall gallery; daughters married out → away + a letter on the hall
table). `actions(personId)` returns `EstateAction(label, run, primary)` buttons; the screen owns the commands.
House state "building" draws scaffolding; "none" shows the town house note. Preview: `--page estate`.
Map glyph: `EstateHouse.DrawSeat(ci, pos, scale, familyColour, houseState, yours)` (house in its park, family pennant,
scaffolding while building, gilt ring when yours). Preview: `--page civic` (bottom-right cell).

## Civic buildings (CivicArt.cs)
Kit approved 2026-12-13 (`_mock_institutions_kit.png`, prototype `tools/art/ui/civic_kit.py`). `CivicArt.Draw(ci, rect,
new CivicLook(style, material, ornament), frieze?)` draws an institution's elevation from parts (4 styles × 3 materials ×
4 ornaments); ids match loosely ("gothic_revival" = "Gothic Revival"). `CivicElevation { Look, Frieze }` is the control
for the look picker tiles and live preview. `CivicArt.OrnamentStep(ornament)` = 0..3 (+15% capital each). Preview: `--page civic`.
