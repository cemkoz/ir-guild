# UI kit (client/assets/ui)

Spec: `docs/art/ui-style-guide.md`. Tokens: `palette.json`. Asset root = `res://assets/`.
Sources are SVG in `svg/` (textures) and `svg/icons/`. PNG: `png/<name>.png` (1x) and `png/<name>@2x.png`;
icons in `png/icons/24/` and `png/icons/48/`. Previews (v2, placeholder numbers, not game data): `_mock_hud.png` (L0 Britain HUD), `_mock_ledger_screen.png` (drill-in Price-Current), `_mock_city_view.png` (L1 city chrome), `_sheet.png`.
Rebuild: `tools/art/ui/render.sh` (kit) and `tools/art/ui/render_mocks.sh` (mocks); both script-relative.

## Applying the theme
Project Settings > GUI > Theme > Custom = `res://assets/ui/irguild_theme.tres` (`gui/theme/custom` in project.godot).
Theme variations (set `theme_type_variation`): `PanelWell`, `PanelFlat` (PanelContainer); `PanelTitle`, `NumberLabel`, `CapsLabel`,
`NoteLabel`, `ProfitLabel`, `LossLabel`, `DisplayLabel` (Label); `PrimaryButton`, `DangerButton` (Button).
Default font = Libre Caslon Text 400 @18 (v2: body 18, numbers 18, panel title 24, tabs 17, caps 13, tooltip 17, min 13; Tree/ItemList rows 32 px via v_separation 8 + 24 px line; sheet content margin 24; buttons 12x8); numbers use Libre Franklin wght 500 with `tnum` via FontVariation
(`variation_opentype` key 2003265652 = 'wght', `opentype_features` key 1953396077 = 'tnum').
The .tres was written without a Godot binary to test it: open it once in the editor and fix anything it flags.
Controls mostly use StyleBoxFlat (crisp at any UI scale); `Panel`/`PanelContainer` use StyleBoxTexture `panel_sheet.png`;
`HSeparator` uses `divider_line.png`. The remaining PNG textures are provided for StyleBoxTexture use where wanted.
Import SVG icons directly (preferred) or use the PNGs. `MoneyFormat.Decimal()` is the default money call ("£1,204.38"); `MapLabel` gives "£12.4k"; `Format(farthings, CurrencyDisplay)` honours the settings toggle; `Full`/`Compact` (£ s d) are historical display mode only. `Palette.cs` and `MoneyFormat.cs` (namespace `IRGuild.Client`) are plain C# files; copy or reference from client code.
Palette.cs is generated from palette.json; keep in sync when palette changes.

## Nine-patch margins (1x px; 2x file doubles everything)
| Texture | Size | Margins L/T/R/B | Notes |
|---|---|---|---|
| panel_sheet | 64x64 | 12/12/12/12 | double rule sits in the top margin; v2 content margin 24 |
| panel_well | 32x32 | 6/6/6/6 | |
| button_normal/hover/pressed/disabled/focus | 32x32 | 6/6/6/6 | pressed: offset content 1px down in code |
| button_primary_normal/hover/pressed | 32x32 | 6/6/6/6 | |
| tab_active / tab_inactive | 48x32 | 8/8/8/0 (bottom 0, stretch only horizontally) | active has no bottom edge; overlap the sheet by 1px |
| tooltip | 32x32 | 8/8/8/8 | |
| alert_bar_profit/loss/warning/info | 24x24 | 8/8/8/8 | 4px colour bar lives in the left margin |
| scrollbar_thumb | 6x16 | 3/3/3/3 | |
| progress_bar_bg / progress_bar_fill | 16x16 | 4/4/4/4 | |
| divider_line | 32x5 | 0/0/0/0 | stretches horizontally; used by theme HSeparator |
| divider_rule | 160x9 | not a nine-patch | fixed ornament (double rule, gilt diamond); use TextureRect, stretch mode Keep Centered |

## Icons (24x24 viewBox, 1.5px ink stroke, round caps; some with palette wash fills)
money population date pause speed_1 speed_2 speed_3 alert ledger map warehouse ship wagon barge train factory family marriage
politics bank newspaper settings close back plus minus check info trend_up trend_down sort filter search lock pin.
speed_n icons are n filled chevrons; the client should draw the inactive state with `modulate` (ink_faint) rather than separate files.

## v2 disclosure pattern (see style guide section 0)
Glance = right sheet with <=5 goods + one button; Hover = tooltip (breakdown, sparkline, italic pounds-shillings-pence flavour line from `MoneyFormat.Full`);
Drill-in = full-screen ledger (`_mock_ledger_screen`). Ledger drawer is one collapsed line. City view (L1) chrome: breadcrumb with Zoom out, layer control, plot tooltip, Build sheet (building icons from `assets/buildings/png/128/`).
Mock tooltips/rows use `+` / `-` trend icons plus text colour (dear = loss_text, cheap = profit_text); never colour alone.

## Known gaps
Two-decimal pounds flatten cheap goods (raw cotton and cotton cloth are about 0.05 pounds per lb/yard): the ledger should quote such goods per 100 units or per bale, or show 3 dp; needs a sim/data decision.
Primary buttons carry no icon in the mocks (inverting coloured icons looks poor); a light-ink icon variant is not drawn.
No hover/disabled variants of icons; no danger-button texture (theme uses StyleBoxFlat); mock HUD hand-placed city nodes use `map/britain_layout.json` coordinates.
