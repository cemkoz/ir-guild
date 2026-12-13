# Client review vs mocks — 2026-12-13 (build at d78c15a)

Screenshots: `--start merchant --demo --advance 3`, 1920×1080, downscaled to 1280. Files: menu, city, town, firm, markets.

## P1 — calm / density (Cem: "a smidge too dense")
1. **Event log** permanently eats ~180 px at the bottom. Mock: one-line ledger drawer (latest entry + count), expands on click.
2. **Top bar**: 3 money figures + 6 buttons. Mock: house name · one Treasury figure (hover → cash/credit/net worth) · segmented Pause·Day·Week·Month · step menu.
3. **City › Market**: 7 rows × 6 cols + 14 buy/sell buttons. Use `Folio.AddRow`: token icon, short name, price, trend chip; Buy/Sell live inside the folio.
4. **Markets tab**: horizontally scrolling grid of × multipliers. Mock: one row per good — best buy town → best sell town, spread %, 10-yr trend chip; folio holds the per-town table.
5. **Price chart** y-axis £0.050–0.054 magnifies noise into volatility. Start at 0 or plot % vs 12-month mean.
6. **Goods token icons** (`assets/goods/*.svg`) missing everywhere; long names wrap. Needs a short-name field (Engine/data).

## P2 — style
7. City markers are red dots with boxed labels. Use `assets/map/city_*.svg` tier markers; Caslon small caps label on a paper halo, no box.
8. Prices show 3 decimals (£0.505/ton). Decide a display unit per good (per cwt / per 100 yd / per ton) so figures read as £x.xx.
9. Town view: right sheet should switch to the plot/Build panel when a plot is selected.

## Menu
10. Matches the art well. Missing: Continue, Compendium, Settings; Load greyed (stub OK).

## P3 — not built yet
11. Compendium (F1) — **built** (this PR): `client/scripts/Compendium/*.cs`, entry `Compendium.Open(Main host, string? page)`; screenshots `compendium_*.png`. Engine wires it to F1, the top bar and the menu.
12. Commodity folio (trend %/decade, forecast confidence styles, hatched unknowns) — `ui-disclosure-spec.md` §commodity.

Owner split: Engine takes 1–10 (Main.cs, MainMenu.cs, RouteDialog.cs); Graphics takes 11 and art fixes.
