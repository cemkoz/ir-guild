# t2-frame: persistent frame, right card, Price-Current strip/dock, Dispatches/notices + GLOBAL NAVIGATION

Paths relative to `/mnt/project-files/gui-audit/teams/t2-frame/`. Baselines: merchant start, `--demo --advance 14` (1 Mar 1771) unless noted.
Scores 1–5: H hierarchy · PD progressive disclosure · G glanceability · I icons over text · A consistent affordances · T tooltip depth · C clicks.
Overflow: `--overflow` passes (merchant m14, gentry m125) but does NOT visit the Growth tab, an open works folio, Family › Country seats, or the dock (not a ScrollContainer), and the dock does overlap.
Headline numbers: 22 visible entry points (7 card tabs, 4 town sub-tabs, 2 family sub-tabs, 6 top-bar buttons, 3 strip controls). Parliament has 3; Intelligence has 0 (I key only). Card is 704 px = 37% of width, permanently.

## Top bar
baseline: baseline/frame-town-market.png, hover-treasury.png, frame-gentry.png, frame-bankrupt-1772.png · always on (`--mouse 380,35 --frames 30` for Treasury tooltip)
Scores: H 3 · PD 2 · G 3 · I 2 · A 3 · T 2 · C 4. Clicks: pause 1 (Space 0) · Ledger 1 (L) · Intelligence: no button.
Problems:
- House always reads "YOUR FAMILY FIRM" with placeholder seal (both starts), while Family tab shows real name and arms.
- Net worth (the win condition) only inside the Treasury tooltip.
- Overdraft countdown not in the bar; bankruptcy after 6 months shown only in the bottom ticker; bar just shows red −£553.13.
- ~600 px of 6 text buttons (Ledger · Parliament · Dispatches · Compendium · ♪ · ⚙); ♪ takes top-level space; Intelligence, Price-Current, Logistics map have no button.
- Tooltip repeats visible text; no breakdown, no countdown. "▾" step-clock menu unlabelled.
Alternatives: A — real house name/arms, NET WORTH figure, red alert pill "Overdrawn · 2 of 6 mo", ♪ into ⚙, add Intelligence/Price-Current buttons with icons. B — slim 56 px bar of figures only: house · Treasury · last month · net worth | date · speed | alert pills (Vic3) · ⚙; books move to a left rail. C — 48 px bar with breadcrumb (Britain › Lancashire › Manchester), EU4 round alert icons under the bar.
Recommend: B · mock: mocks/frame-B.png · Impact/effort: High / S (Main.cs BuildTopBar, Refresh; Notices.cs)

## Right card: frame and tab strip
baseline: baseline/frame-town-market.png, card-town-view.png · `--tab city|firm|markets|rivals|parliament|family|guide`
Scores: H 2 · PD 2 · G 2 · I 1 · A 2 · T 1 · C 3. Clicks: Firm → a town's market → back = 3 (map click forces the Town tab, Main.cs:623).
Problems:
- 7 text tabs mix context (Town), own state (Firm, Family) and global books (Markets, Rivals, Parliament, Guide); no icons or badges.
- Duplicated homes: Parliament (card tab, House screen P, bill notice opens card tab — Notices.cs:66); Country seats (map toggle + Family sub-tab); Dispatches (popup + Intelligence).
- 680 px card always open; hides east coast; Hamburg/Bombay/Canton labels butt against it.
- In town view the card doesn't change; stale hint "Click a town on the map to open it."
- Three chevrons (▶ rows, › works rows/links, ▾ open row); three button styles (full-width gold, chip, flat link).
Alternatives: A — 3 tabs (Town · Firm · House) with icons and badges; Markets → Price-Current, Rivals → Intelligence, Parliament → House screen, Guide → Compendium. B — no global tabs: contextual card stack for whatever you clicked (town, works, house, route, bill) with breadcrumb and Esc; nothing selected → Outliner (Vic3); books on a left icon rail. C — no persistent card: floating windows anchored to the clicked object (Anno 1800, CK3), pinnable.
Recommend: B · mocks: mocks/frame-B.png, mocks/frame-B-home.png · High / L (Main.cs StartGame/AddTab/Refresh, new Rail and Outliner)

## Town card › Market
baseline: baseline/frame-town-market.png · click a town; `--tab city`
Scores: H 3 · PD 3 · G 3 · I 3 · A 3 · T 3 · C 5. Clicks: buy a lot 2; change lot size +2.
Problems: red bordered "▼ DEAR" chips on market prices (breaks colour rule and v3.1 no-border chips); 24 Buy/Sell buttons for 12 goods, greyed Sell ≈ enabled; ~90 px rows, 8 goods before scroll; lot-size control far from Buy; permanent instruction text; headers/figures misaligned; long good names wrap.
Alternatives: A — drop chips, show ×1.15 in ink, Buy/Sell on hover, lot size beside Buy. B — lean 60 px rows (icon · name · price · ×normal · yours), opened row (folio) holds Buy/Sell/Lot/History. C — Prices map mode (EU4).
Recommend: B · mock: mocks/frame-B.png · Med / M

## Town card › Industry
baseline: baseline/card-town-industry.png · `--tab city --towntab industry`
Scores: H 3 · PD 3 · G 3 · I 3 · A 4 · T 3 · C 4. Build here = 4 clicks, described only in prose.
Problems: output as sentence ("Made 8,000 of 8,000 yard…"); pale WORKING caps far right; "To build, click the town on the map again" instead of a button; vague "Plots, local trade, banks and carriage ›".
Alternatives: A — figure column + "Build here" button. B — one line per works + vacant-plots summary + Build here. C — Anno production-chain overlay on plan.
Recommend: B · mock: mocks/card-town-B.png (left) · Med / S

## Town card › Routes
baseline: baseline/card-town-routes.png · `--tab city --towntab routes`
Scores: H 3 · PD 2 · G 3 · I 2 · A 3 · T 2 · C 4.
Problems: 4 figures/row against 3-figure rule; ~118 px rows; BUSY 0–6% everywhere (noise); mode takes a whole line; full-width gold "+ New trade route…".
Alternatives: A — drop BUSY. B — one-line rows + "Ship from Manchester ›" prefilling the planner. C — row hover highlights link on map (OpenTTD).
Recommend: B · mock: mocks/card-town-B.png (middle) · Med / S

## Town card › Growth
baseline: baseline/card-town-growth.png · `--tab city --towntab growth`
Scores: H 2 · PD 2 · G 2 · I 2 · A 3 · T 2 · C 4. Give = 3 clicks.
Problems: page of ~13 px italic prose in 3 columns; headline pull ×1.01 buried; unlabelled population bar; Give £1,000/£5,000 greyed without reason; overflow check skips it.
Alternatives: A — explanations into tooltips. B — pull as headline, 3 term rows, labelled pop bar, next-plots table, Give buttons. C — ghost plots with thresholds on the plan.
Recommend: B · mock: mocks/card-town-B.png (right) · Med / S (TownGrowth.cs)

## Firm tab (accounts, works, routes, warehouses)
baseline: baseline/card-firm.png, card-firm-works-open.png, frame-bankrupt-1772.png · `--tab firm [--works 0]`
Scores: H 3 · PD 4 · G 3 · I 3 · A 2 · T 3 · C 3. Open works 2 · toggle input buying 3 · sell a warehouse 2 (no confirmation).
Problems: 3 row designs on one page; instruction text twice; credit (decides bankruptcy) is a sentence, no bar; "+ New trade route" above accounts; one-click "Sell all here (£833.42)"; duplicates 4 of 6 Ledger sections.
Alternatives: A — one row component, credit bar, no instructions. B — Outliner: last month (3 figures), credit bar, one line each for works/routes/warehouses, watched bills and goods, "Ledger ›". C — collapsible always-visible Vic3 outliner column.
Recommend: B · mock: mocks/frame-B-home.png · High / M (Main.cs RefreshFirm, WorksPanel.cs)

## Markets tab
baseline: baseline/card-markets.png · `--tab markets`
Scores: H 2 · PD 3 · G 2 · I 3 · A 3 · T 2 · C 4.
Problems: 6 almost flat lines on a £0 axis; key cut off ("Newcastle upon T"); 3-line explanation; SPREAD wraps and layout jumps; coloured GAP/WIDE GAP chips on market data; duplicates Price-Current.
Alternatives: A — fix axis. B — delete tab; spreads → dock page, chart → Prices book. C — Prices map mode with cheap→dear arrows.
Recommend: B · mock: mocks/strip-dock-B.png · Med / S

## Rivals tab
baseline: baseline/card-rivals.png · `--tab rivals`
Scores: H 3 · PD 3 · G 3 · I 2 · A 3 · T 3 · C 4.
Problems: rivals' LAST MONTH in green/red; "You" last in gold; no crests; 3-line rows; 5-line chart needs colour key; duplicates Intel › Houses.
Alternatives: A — ink figures, crests, end-labelled lines. B — delete tab; rival context card from crest/works/link; full table in Intel › Houses. C — EU4 ledger of houses with map hover.
Recommend: B · mock: mocks/card-relocated-B.png (left) · Med / S

## Parliament tab (card)
baseline: baseline/card-parliament.png · `--tab parliament`
Scores: H 2 · PD 3 · G 2 · I 2 · A 3 · T 3 · C 3. Lobby = 3.
Problems: 10 issues as wrapped text with mixed ●/○; 3 prose paragraphs; "Spend per order" shown with no bills; duplicates ParliamentScreen.
Alternatives: A — remove tab. B — remove tab; alert pill opens a bill card (chance · stake · For/Against); House stays on the rail. C — EU4 alert icons + Politics map mode.
Recommend: B · mock: mocks/card-relocated-B.png (middle) · Med / S

## Family tab (card; full screens = t5)
baseline: baseline/card-family.png, frame-gentry.png · `--tab family`, `--seats`
Scores: H 3 · PD 3 · G 3 · I 3 · A 3 · T 3 · C 3. Family decision = 4.
Problems: full-width "Go up to the house ›" above the family's name; 3-line know-how paragraph; CHARACTER line cut off; seats both sub-tab and map toggle; family name never reaches top bar.
Alternatives: A — summary tab, button at bottom. B — House rail book as the one home, family lines in the Outliner. C — CK3 portrait strip.
Recommend: B · mock: mocks/frame-C.png (Outliner family lines) · Med / M

## Guide tab
baseline: baseline/card-guide.png · `--tab guide`
Scores: H 2 · PD 1 · G 1 · I 1 · A 3 · T 1 · C 4.
Problems: 600+ words, no links; names UI that no longer exists; premium tab slot for something read once.
Alternatives: A — Compendium chapter 1. B — A + tutorial letters + term links. C — contextual "?" lenses.
Recommend: B · Low / S

## Bottom Price-Current strip and dock
baseline: baseline/strip-dock.png (`--dock --pin cotton_cloth`), frame-town-market.png
Scores: H 3 · PD 3 · G 3 · I 2 · A 2 · T 2 · C 3. Dock 1 (18 px "↑"); Price-Current 1 (flat label).
Problems: "NET WORTH, 2 YEARS" sits beside −£115.03 (last month's profit); ticker is the only place OVERDRAWN shows; dock: long names run under % column, consignments cut off; pinned chart 4 unlabelled lines; % changes ~12 px.
Alternatives: A — fix label, column widths + ellipsis, end-label lines. B — strip = pinned-goods ticker; dispatches → pills/toasts; dock gains "Best spreads" page, full width. C — no strip; pinned prices in Outliner.
Recommend: B · mock: mocks/strip-dock-B.png · Med / S (Main.cs BuildPriceCurrent, Dock.cs)

## Dispatches log, notices, alert surfacing
baseline: baseline/notice-popup.png (`--notices`), year-in-review.png (`--advance 12`), dispatches-info.png (`--info dispatches`). Popup has no CLI flag; reviewed from code (Main.cs:336-346, RefreshLog 765-800).
Scores: H 2 · PD 3 · G 2 · I 1 · A 3 · T 2 · C 3.
Problems: 24 notices queue, each pauses the game even for minor news; bill notice opens card tab not the House; popup unfiltered, own vs rival news only grey vs darker grey; its "Close" calls ToggleLedger; no alert surface for overdrawn, credit exhausted, idle works, bills, lost cargo; Year in Review reads "worth −£1,017 more", "Standing: None, slipping".
Alternatives: A — filter chips; only Acts, bankruptcy and Year in Review pause. B — Vic3 alert pills that open the fixing card, CK3 non-pausing toasts, filtered Dispatches dropdown (Yours/Rivals/Trade/Nation). C — EU4 alert icons + CK3 message-settings page.
Recommend: B · mock: mocks/frame-B-home.png · High / M (Notices.cs, Main.cs RefreshLog)

## Cross-cutting and navigation
| | A: Fewer tabs | B: Rail + contextual card + Outliner (rec.) | C: Map-first desk |
|---|---|---|---|
| Pattern | today trimmed | Vic3 left book buttons + right context panel + outliner + top alerts | CK3/EU4 bottom-left buttons, Anno/CK3 object windows, EU4 alerts, map modes |
| Books | top-bar buttons | left rail: Ledger L · Prices M · Routes G · Intel I · House H · Parlt P · Compendium F1 | bottom-left desk |
| Right | card: Town · Firm · House | one contextual card; Esc → Outliner | Outliner + map modes |
| Bottom | strip + dock | pinned ticker + dock | toasts |
| Mock | — | mocks/frame-B.png, frame-B-home.png | mocks/frame-C.png |
| Effort | S–M | L, staged | L+ |
Stages for B: B1 (S) top-bar figures + pills, house name, no colour on market/rival data, strip label + dock columns, bill notice → House. B2 (M) rail; delete Markets, Rivals, Parliament, Guide tabs. B3 (L) Outliner, contextual stack, toasts.
Where screens live under B: Town tab → town context card; Firm → Outliner + Ledger; Markets → Prices + dock spreads; Rivals → rival card + Intel › Houses; Parliament → P + bill card; Family/seats → House (H); Guide → Compendium + letters; Intelligence → I; Price-Current → M; Logistics/Warehouse/Selling desk → G (today 3 deep inside Ledger); Estate → H; Dispatches → pill dropdown + Intel; Notices → toasts; Music → ⚙.
Clicks (today / A / B / C): buy a lot 2/2/2/3 · last month + cause 1–2/1/0–1/0–1 · adjust works 3/3/2/2 · new route ~6/~6/4–5/4 · build 4 (hidden)/4/4 (visible)/3 · news 1/1/0–1/0–1 · lobby 3/3/2/2 · family decision 4/3/3/3 · Logistics map 3/1/1/1 · Intelligence key-only/1/1/1.
Shared components: one Row widget (3 figures, one chevron › / ▾, 60–72 px, borderless icon+word chip); one button hierarchy (primary/secondary/link; retire full-width gold bars); AlertPill + Toast (severity, pause rule, target card); ContextCard shell (breadcrumb, title, sub-tabs with counts, Esc); one Book shell for Ledger/Intel/Parliament/Prices/Compendium; Chart with end labels, player line bold/gilt, others ink; colour rule as code (Ui.ProfitColor only for player figures, lint); extend `--overflow` to Growth, open folios, seats, dock, label clipping.
Note: bill figures in mocks ("Corn protection 62%", "Your trade −£12/mo") are illustrative, not sim output.
