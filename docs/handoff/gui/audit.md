# GUI audit — handoff (2026-12-13)

Handoff of the GUI review that was running when Cem moved graphics/GUI work to ChatGPT. The audit was **stopped
part-way**: three of six review teams finished, three left screenshots (and t3 two mocks) but no written findings.
Nothing here has been implemented and **nothing is approved**.

## Rules from Cem that bind any GUI work
- **Show Cem every screen/menu redesign mock and get his approval before implementing it.**
- He is open to ambitious changes: the map, the tab layout, the navigation. No new game features until the GUI overhaul is done.
- Less text, fewer subtitles; bigger readable type (current UI scale 1.25×, 12 px floor).
- Lean rows with a dropdown for detail; the Ledger is the optional deep view ("Row → Folio → Ledger page", `docs/art/ui-disclosure-spec.md`).
- The sidebar must never scroll sideways.
- Colour only for the player's own results (green/red profit); market data and rivals in neutral ink.
- Keep the "merchant's engraved ledger" art direction (`docs/art/`). Money in decimal pounds.
- Rich text exists: coloured hyperlinked terms and nested lockable tooltips (`client/scripts/RichText/`).

## Where things are
| | Repo (compressed JPEGs) | Full-res PNGs (Cem's project files) |
|---|---|---|
| Team reports | `docs/handoff/gui/<team>/report.md` | `/mnt/project-files/gui-audit/teams/<team>/report.md` |
| Baseline screenshots of build-109 | `docs/handoff/gui/<team>/baseline/*.jpg` (960 px) | `…/teams/<team>/baseline/*.png` (1920×1080) |
| Proposed mocks | `docs/handoff/gui/<team>/mocks/*.jpg` + `.html` source | `…/teams/<team>/mocks/*.png` |
| Kit | `docs/handoff/gui/kit/` (team brief, mock CSS, render + screenshot scripts) | `/mnt/project-files/gui-audit/kit/` |

Mock HTML links `file:///mnt/project-files/gui-audit/kit/mockkit.css`; point it at `kit/mockkit.css` to re-render
(`node kit/render.js in.html out.png`, needs Playwright). Screenshots: `kit/shot.sh OUT.png <client args>` after building
the client (`client/`, .NET 10, Godot 4.8 mono, xvfb, one `--import` pass first).

Scores are 1–5 (5 best) on: **H** information hierarchy · **PD** progressive disclosure · **G** glanceability ·
**I** icons over text · **A** consistent affordances · **T** tooltip depth · **C** clicks to common actions.

## Team status
| Team | Screens | Status |
|---|---|---|
| t1-map | Britain map, town plan, layered zoom, map modes | **Done**: report, 13 baselines, 5 mocks |
| t2-frame | Top bar, right card and all its tabs, Price-Current strip/dock, Dispatches/notices, **global navigation** | **Done**: report, 19 baselines, 6 mocks |
| t5-dynasty | Family tab/tree, country seats, estate, Parliament tab/screen/debate, Rivals | **Done**: report, 16 baselines, 10 mocks |
| t3-ledger | Ledger (all sections), Intelligence book, Price-Current book, Compendium | Partial: 35 baselines, mocks `ledger-B`, `intelligence-B`; **no report** |
| t4-build | Build list/folio, works panel, route planner, logistics screens, Found | Partial: 23 baselines; **no report, no mocks** |
| t6-menus | Title/new game/MP/load/settings, popups, Year in Review, tutorial, tooltips, notifications | Partial: 18 baselines; **no report, no mocks** |

## Scores at a glance (finished teams)
| Screen | H | PD | G | I | A | T | C | Recommend |
|---|---|---|---|---|---|---|---|---|
| Britain map | 3 | 2 | 2 | 3 | 2 | 2 | 2 | B: map-mode lens bar |
| Town plan | 3 | 3 | 3 | 4 | 3 | 3 | 3 | B: ownership marks, filter bar, breadcrumb |
| Map ↔ town ↔ works zoom | 3 | 3 | 2 | 3 | 2 | 2 | 2 | B: real scroll zoom + cross-fade |
| Map overlays | 2 | 1 | 1 | 2 | 2 | 1 | – | lenses 1–3 first |
| Top bar | 3 | 2 | 3 | 2 | 3 | 2 | 4 | B: figures + alert pills only |
| Right card frame/tabs | 2 | 2 | 2 | 1 | 2 | 1 | 3 | B: rail + contextual card + Outliner |
| Town › Market | 3 | 3 | 3 | 3 | 3 | 3 | 5 | B: lean 60 px rows |
| Town › Industry | 3 | 3 | 3 | 3 | 4 | 3 | 4 | B |
| Town › Routes | 3 | 2 | 3 | 2 | 3 | 2 | 4 | B |
| Town › Growth | 2 | 2 | 2 | 2 | 3 | 2 | 4 | B |
| Firm tab | 3 | 4 | 3 | 3 | 2 | 3 | 3 | B: becomes the Outliner |
| Markets tab | 2 | 3 | 2 | 3 | 3 | 2 | 4 | B: delete (→ Prices book, dock) |
| Rivals tab | 3 | 3 | 3 | 2 | 3–4 | 2–3 | 4 | t2: delete → Intel; t5: A (fix colours) as first step |
| Parliament tab | 2 | 3 | 2 | 2 | 2–3 | 2–3 | 3 | B |
| Family tab | 2–3 | 3 | 2–3 | 2–3 | 3 | 3 | 2–3 | B, then House screen (C) |
| Guide tab | 2 | 1 | 1 | 1 | 3 | 1 | 4 | move to Compendium |
| Strip + dock | 3 | 3 | 3 | 2 | 2 | 2 | 3 | B: pinned-goods ticker |
| Dispatches/notices | 2 | 3 | 2 | 1 | 3 | 2 | 3 | B: pills + toasts |
| Family tree / House screen | 3 | 2 | 3 | 4 | 2 | 1 | 3 | C: one House screen |
| Country seats list | 2 | 2 | 2 | 2 | 3 | 1 | 2 | B |
| Estate sheet | 3 | 2 | 4 | 4 | 2 | 1 | 2 | B |
| Parliament screen | 2 | 3 | 3 | 3 | 2 | 2 | 3 | B + Politics lens (C) |
| Great Debate overlay | 3 | 3 | 2 | 2 | 3 | 2 | 3 | B |

Full problem lists, alternatives A/B/C and mock paths for each row are in the team reports.

## Proposed overall direction (not approved)
**Navigation model (t2 option B, consistent with t1 and t5):** the map is the desk; three nouns.
1. **Layer**: Britain → town plan → works, by scroll zoom with a cross-fade and a breadcrumb as the back path (Guild 2).
2. **Lens**: map modes on keys 1–7 — House · Trade flows · Prices · Resources · Transport · Seats · Politics (EU4/Vic3 map modes, OpenTTD cargo overlay). The Logistics map and route planner become the Trade lens.
3. **Card**: the right card shows only what is selected (town, works, route, house, bill); with nothing selected it shows an **Outliner** (Vic3) that replaces the Firm tab.
- **Books** on a left icon rail with hotkeys: Ledger L · Prices M · Routes G · Intelligence I · House H · Parliament P · Compendium F1. Markets, Rivals, Parliament, Guide card tabs are deleted; Family becomes the House book.
- **Top bar**: house name + arms, Treasury, last month, net worth, date/speed, **alert pills** (Overdrawn 2 of 6 mo, Bill before the House, idle works). ♪ moves into ⚙.
- **Notifications**: only Acts, bankruptcy and Year in Review pause; the rest are non-pausing toasts (CK3) and a filtered Dispatches dropdown.
- Staging: **B1 (S)** top-bar figures/pills, house name, colour-rule fixes, strip label, dock columns · **B2 (M)** rail, delete 4 tabs, lenses 1–3 · **B3 (L)** Outliner, contextual card stack, toasts, real zoom.
- Mocks: `t2-frame/mocks/frame-B`, `frame-B-home`, `frame-C`; `t1-map/mocks/map-B-lens-house`, `map-B-lens-prices`, `map-C-continuous-zoom`, `town-B`, `town-C`; `t5-dynasty/mocks/house-screen-C`, `parliament-lens-C`.

## Highest-impact fixes, ranked
1. **Alert pills + net worth in the top bar.** Bankruptcy is announced only in the bottom ticker; net worth (the win condition) is only in a tooltip; the bar says "YOUR FAMILY FIRM" for every house. High / S.
2. **Colour rule violations.** Red "DEAR" and "GAP" chips on market prices, green/red rivals' profits (Rivals tab, town-plan hover card), red/green Family status. High / S.
3. **Make your own business visible.** Madder ownership marks on map and plan, prussian selection ring, town chip rows; today own vs rival works are near-identical. High / S–M.
4. **Rail of books + contextual card + Outliner** (22 entry points today; Parliament has 3, Intelligence none; Logistics 3 deep inside the Ledger). High / L, staged.
5. **Map lenses 1–3** (House, Trade flows, Prices). High / M.
6. **One standing metric** (rank of N) everywhere: today "41st of 60", "Standing 32%", "Status 5.5" and "Standing: None" disagree. Med / S.
7. **Notices stop pausing for minor news** (24 queued pause the game). High / M.
8. **Enter a town in one obvious action** (hidden `_mapClickArmed` flag, Main.cs:316; wrong hint text). Med / S.
9. **Family tab: decisions above the fold** (members start at y = 860 of 1080 under 5 paragraphs). Med / S.
10. **Shared components**: one Row widget (≤3 figures, one chevron, 60–72 px), one button hierarchy, AlertPill/Toast, ContextCard shell, Book shell, Person row, ranked ladder with "you" pinned, end-labelled charts, colour rule enforced in `Ui.ProfitColor`.

## Not done (for whoever picks this up)
- **t3 Ledger/Intelligence/Price-Current/Compendium**: write scores, problems and alternatives from the 35 baselines. Open question: are these four books, or should they merge into one Book shell with a left index (and Price-Current fold into the commodity page)? Draft mocks: `t3-ledger/mocks/ledger-B`, `intelligence-B`.
- **t4 build/works/logistics**: audit from the 23 baselines; count clicks for the core loop (find opportunity → plot → build → inputs → ship → sell) against Anno 1800, OpenTTD orders, Vic3 production methods. t1's `town-C` (build-first placement + production-chain lines) is a candidate ambitious direction.
- **t6 menus/popups/tooltips**: audit from the 18 baselines; decide the notification policy (what pauses, what toasts).
- Verify the navigation model with Cem, then the graphics side makes polished mocks for approval, then implement in stages.
- Test-harness gaps found: `--overflow` skips the Growth tab, open folios, Family › Country seats and the dock; `--demo --advance` goes bankrupt by 1772 so no mid-century baselines; the Dispatches popup has no CLI flag.
- Mock figures for bills ("Corn protection 62 %", 1799/1815 sessions) are illustrative, not sim output.
