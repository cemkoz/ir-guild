# t5-dynasty: Family, seats, estate, Parliament, Rivals

Base state: `--start merchant|gentry --demo --advance 14` (1 March 1771). Mocks are 1920x1080 and their HTML sits next to each PNG in `mocks/`. Parliament mocks show an illustrative 1799/1815 session, because the demo firm goes bankrupt in 1772 and no bills appear before then.

**Top numbers**
- The player's position is shown 3 different ways, and the numbers disagree:
  - "Standing: 41st of 60" on the Family tab
  - "Standing 32%" on Parliament
  - "Status 5.5" in the Family folio
  - Year-in-Review even prints "Standing: None, slipping."
- The family members, the core content of the Family tab, start at y=860 of 1080. All you see above the fold is the header, 5 paragraphs and a 7-bar know-how grid, 5 of whose bars are empty.
- Nested RichText use across the 7 dynasty/parliament files: 2 call sites in total (both in ParliamentPanel). FamilyCouncil, EstateScreen, DebateOverlay, EstateHouse and FamilyTree have none. Everything uses plain `TooltipText`, and the 7 files carry 42 labels at ≤13 px.
- Parliament screen: about 45% of the sheet (the right half below "Levers in force") is blank. The debate modal leaves about 45% of its own box blank and hides the chamber.

---

## Family tab (Your family / council)
baseline: `baseline/family-tab.png`, `baseline/family-tab-gentry.png`, `baseline/family-estate-folio.png` · how to open: `--tab family` (`--open family:estate` opens the folio; member folios are below the fold and cannot be screenshotted without scrolling)
Scores: H 2 · PD 3 · G 2 · I 2 · A 3 · T 3 · C 2. Clicks: propose a match = tab + scroll + expand member + scroll + Propose = **3 clicks + 2 scrolls**. Appoint a son = 3 + scroll. Buy land = tab + expand + Buy = 3.
Problems:
- The header has 4 text lines plus a "Go up to the house ›" bar and a "Family tree" button. The folio row carries 5 figures, then come a know-how paragraph (3 lines) and a 7-bar grid in which 5 bars are grey/empty. The first member row starts at y≈860.
- Standing is gold text ("41st of 60"), Status is a red number with ▼, and Credit ×0.93 is red. That is three encodings of one idea. Cem's rule allows colour for the player's own results, but these are not P&L.
- Folio "Offices and honours" is a 4-line paragraph ("Magistrate: no (needs land worth £3,333 … Baronetcies and peerages are rare…)"). It should be a progress ladder.
- No "needs you" surface: a marriageable child shows only a MARRIAGEABLE badge on a row below the fold. The January market auto-opens the tab but does not scroll to that child.
- "Your family / Country seats" is a sub-toggle inside the tab, and the map also has a "Country seats ✓" toggle. These are two different controls with similar names.
- Each paragraph ("Know-how is learned by running works…", "A son-in-law can run a works…") is always visible. This is tooltip/Compendium material.
Alternatives:
- **A (conservative):** Move members up under the header and collapse know-how into a "Family knows: Spinning 83 · Trade 81" line. Fold the paragraphs into tooltips.
- **B:** Lean "House card". Header = crest + 4 chips (Rank, Status, Credit, Seats). A pinned "Needs you" strip lists pending decisions (Vic3 outliner "attention" pattern). Member rows: portrait · name · age · role tag · best-trade chip. A row dropdown holds the suitor table with match bars. Rank links to Society.
- **C (ambitious):** A full-screen "House" screen (below) replaces the tab content, and the tab keeps only the B card.
Recommend: **B**. It cuts 2 scrolls and 5 paragraphs, keeps the Row → Folio → Ledger pattern, and puts decisions first. · mock: `mocks/family-tab-B.png`
Impact/effort: High impact, M effort (FamilyCouncil.Build, Folio rows).

## Family tree (drill-in window) and the "House" screen
baseline: `baseline/widget-tree.png` (WidgetPreview `--page tree`; the in-game window has no CLI flag) · how to open: Family tab → "Family tree" (Godot `Window` 1240x760, exclusive)
Scores: H 3 · PD 2 · G 3 · I 4 · A 2 · T 1 · C 3. Clicks: tree → a member's card = 3 (tab, Family tree, portrait). The click closes the window and the card opens below the fold.
Problems:
- It is a separate OS-style `Window` with a title bar, unlike every other sheet in the game, which use the umber-framed sheet.
- The tree uses about 55% of the canvas width and the right 40% is empty. Nodes have no badges (heir, suitors, runs works), so the tree is decoration, not a working view.
- Clicking a portrait closes the tree; there is no side card (CK3 shows the character window beside the tree).
- No tooltips on nodes, and no in-laws' houses or crests.
Alternatives:
- **A:** Render the tree in the standard sheet frame with a right-hand member card, and add badges (HEIR, 3 SUITORS, runs X).
- **B:** Make the tree a tab of the estate/house sheet.
- **C (ambitious): one "House" screen (CK3 character window + dynasty view + Guild 2 family/offices).** Four sub-tabs: Family | Society & seats | Offices & Parliament | The house (dollhouse). Family view: neighbourhood standing ladder ("38 Garside 6.1 … 41 You 5.5▼ … 42 Corvell"), ladder of honours (Trade › Land › J.P. › M.P. › Baronet), purse, know-how on the left; three-generation tree in the centre; CK3-style character card on the right with numbered decisions (Works, Succession, Ambitions); January suitors under the tree.
Recommend: **C**. It merges 4 disconnected surfaces (Family tab body, tree window, seats list, estate) and makes standing a goal you can see. · mock: `mocks/house-screen-C.png`
Impact/effort: High impact, L effort (new screen; reuses FamilyTree, Portrait, EstateHouse widgets).

## Country seats list
baseline: `baseline/seats-list.png` · how to open: `--seats` (Family tab → "Country seats"), or the map's "Country seats ✓" toggle plus a click on a seat icon
Scores: H 2 · PD 2 · G 2 · I 2 · A 3 · T 1 · C 2. Clicks: find your own rank = impossible here (no ranks shown). Visit a rival's house = 3.
Problems:
- Four of the first five rows say "No seat yet / £0 land", including your own. The list leads with empty data.
- A "LAND ONLY" tag is repeated on 12 of 12 visible landed rows. It should be an icon or a column.
- The colour bars on the left are unexplained (house colour? interest?).
- Two hard groups ("Manufacturing and merchant houses" / "Old landed families") hide the one thing players care about: who ranks above me.
- Halden shows "Cranmere Grange, LAND ONLY, £40". Its house sheet says "No country seat yet · the town house". Mixed messages.
Alternatives:
- **A:** Hide empty "No seat yet" rows behind a "5 houses without a seat" line, and turn the tag into an icon.
- **B: Society ladder.** One ranked list with filter chips (All / Rivals / With a seat / Near me ±5). You are pinned and highlighted, rows have ⌂/▭ icons, neutral land values and a ⋯ fold for the middle (CK3 dynasty-ranking pattern).
- **C:** Fold it into the House screen's "Society & seats" tab, plus a map lens for seats.
Recommend: **B** now, with C as the final destination. · mock: `mocks/seats-B.png`
Impact/effort: Med impact, S effort (EstateScreen.cs seat list).

## Estate house sheet (dollhouse)
baseline: `baseline/estate-mine.png` (gentry), `baseline/estate-mine-merchant.png`, `baseline/estate-rival-halden.png` · how to open: `--estate mine|<firmId>`, Family tab → "Go up to the house ›", or a map seat icon
Scores: H 3 · PD 2 · G 4 · I 4 · A 2 · T 1 · C 2. Clicks: act on Harriet's suitors = portrait (1) → "In the family council ›" (2) → find her in the list + scroll + expand (3) → Propose (4) = **4 clicks + scroll on 2 screens**.
Problems:
- The dollhouse itself is the best dynasty glance in the game: rooms convey role in under 2 s. But the right card is 11–13 px type ("DOING NOW", "KNOW-HOW · WHAT THEY COULD RUN WELL"), far below the other sheets.
- The card's only action is "In the family council ›", which leaves the screen. "3 SUITORS ›" in the drawing room also leads away.
- Layout bugs:
  - The "Wholesale trade and carrying" label overlaps its bar.
  - In the merchant variant, "NURSERY · ELIZABETH · BENJAMIN · FRANCES" overruns the gable and overlaps the portraits.
- Data leaks: the subtitle reads "the Ashworths · None" and "Derbyshire · the Haldens · None" (a null office or title printed as "None").
- About 35% of the sheet is empty: the right column below y=400 and the band below the house. Land, rents and household are 13 px text in the header.
- No visible selection state other than a thin blue frame on the head; non-head portraits show no hover.
Alternatives:
- **A:** Fix the bugs and raise the card to 18–22 px.
- **B:** Keep the dollhouse and make the card actionable: a CK3-style card with traits, suitors and Propose buttons, plus a portrait strip ("elsewhere in the house") to switch person. Header chips (Rank, Land, Rents, Household, J.P.) and estate actions (Buy land ▾, Good works ▾, Build a wing). Room outline marks the selection, and rooms light up when someone needs you (Guild 2 house interior).
- **C:** It becomes the "The house" tab of the House screen.
Recommend: **B**. It takes 4 clicks down to 2, all on one screen, and keeps the strongest art piece. · mock: `mocks/estate-B.png`
Impact/effort: High impact, M effort (EstateScreen.cs, Widgets/EstateHouse.cs card).

## Parliament: card tab
baseline: `baseline/parliament-tab.png`, `baseline/parliament-tab-private-act.png`, `baseline/parliament-tab-influence.png` · how to open: `--tab parliament` (`--open parliament-private:new`, `--open parliament-influence:influence`)
Scores: H 2 · PD 3 · G 2 · I 2 · A 2 · T 2 · C 3. Clicks: back a bill = tab + amount picker + expand + side = 4. Buy a borough = tab + expand "Your family's interest" + Buy = 3.
Problems:
- **The sidebar scrolls sideways** when the "Your family's interest" folio is open: a horizontal scrollbar appears at y≈998 (`parliament-tab-influence.png`). This breaks Cem's hard rule.
- "Levers in force" is a run-on bullet paragraph with ●/○ semantics explained nowhere ("● Catholic disabilities ● Closed borough corporations ○ Corn protection ●…").
- "A pound of influence buys 100%" and "Quiet 1.6%" are figures without a reference. "Spend per order £500" shows even when "No bills are before the House."
- Every section opens with a 2-line explanation ("More land needs an Act: enclosure, improvement and dock Acts. Each one…").
- Standing appears as "32%" here but as "41st of 60" on the Family tab.
Alternatives:
- **A:** Fix the overflow, hide the amount picker when there are no bills, and fold the levers list into a "8 levers in force" link.
- **B:** Glance chips (Session, Temper, Bread, Your seats), one faction bar, order-paper rows with odds bars and a stance/£ dropdown (Vic3 law row), and a "Your levers" list with one row per lever and its price.
- **C:** The tab becomes the sidebar of the Parliament map lens (below).
Recommend: **B**. · mock: `mocks/parliament-tab-B.png`
Impact/effort: High impact, M effort (ParliamentPanel.cs).

## Parliament: full screen
baseline: `baseline/parliament-screen.png` · how to open: `--parliament`, top-bar "Parliament", or P
Scores: H 2 · PD 3 · G 3 · I 3 · A 2 · T 2 · C 3. Clicks: buy a borough = P + "Seats and boroughs" + Buy = 3. Back a bill = P + bill + side = 3.
Problems:
- The right half below "Levers in force" is empty, about 45% of the sheet. With no bills the order paper shows three columns of "none" plus a sentence.
- The chamber's centre (table, mace) is about 25% of the chamber box and carries no information. Your seats ("◯ You 0") are not findable.
- Colour clash: party labels use red (Tory) and blue (Whig), and the same red and blue mean Crown & Church and Commerce interests. "Rivals 0" is also red. The note "Colour = interest; bench = party" admits the problem.
- The legend repeats per bench ("Landed 218 · Crown & Church 106 · Commerce 25" / "Landed 117 · Commerce 59…").
- Bill rows (seen in the 1813 archive shot) are 0%-odds boxes, with no stage or who-supports display.
Alternatives:
- **A:** Fill the empty right column with "Your interest" and "Lately decided". Ring your seats in gilt. Use neutral ink for party labels.
- **B:** Replace the chamber table with an Ayes/Noes forecast bar for the selected bill. Add Vic3 interest-group cards (seats · mood · wants), a temper row, and an order paper with a Vic3 law-enactment stage track (Introduced › 2nd reading › Committee › Division › Lords), faction support chips, odds, and Aye/No buttons. "Your interest" becomes a priced 2x2 grid.
- **C (ambitious): Parliament as a map lens** (EU4/Vic3 map mode). Boroughs are dots coloured by interest, with your seats gilt-ringed, "£5k" tags on boroughs for sale, a grievance wash by region, a "how this bill splits the country" mode, and unrepresented towns (Manchester before 1832) as hollow rings. The sidebar holds the order paper and the full screen stays for debates.
Recommend: **B** for the screen and **C** as the default entry point (P toggles the lens; "Open the House ›" goes to B). · mocks: `mocks/parliament-screen-B.png`, `mocks/parliament-lens-C.png`
Impact/effort: High impact, M (B) / L (C, touches MapView; coordinate with t1).

## Great Debate overlay
baseline: `baseline/debate-overlay-pledge-1813-archive.png` (archived shot from /mnt/project-files/parliament/; this cannot be reproduced headless because debates need seats, and the demo firm is bankrupt by 1772) · how to open: automatic when a major Act reaches division with seated houses
Scores: H 3 · PD 3 · G 2 · I 2 · A 3 · T 2 · C 3. Clicks: pledge = side ▾ + amount ▾ + Seal = 3–5.
Problems:
- A centred modal of about 790x650 covers the chamber and order paper, and the lower ~45% of the modal is blank.
- The stepper "● Pledge — ○ Speech — ○ Rebuttal — ○ Division" is 14 px text. Members are plain text lines ("you — considering"), with no portraits and no seat counts.
- "Chance the Ayes carry it now: 76%" is not tied to any visual that moves as pledges and speeches land.
- The speech phase is 3 checkbox flows plus 2 explanatory paragraphs (from code), all inside the same modal.
Alternatives:
- **A:** Enlarge the stepper, add member portraits and seats, and shrink the modal to its content.
- **B:** Dock the debate as a bottom drawer over the Parliament screen. The chamber's Ayes/Noes bar stays visible and moves live. The bill header has faction chips and big phase tabs. The pledge uses Aye/No/Abstain toggles and a money slider with the odds delta. Member cards show portrait, seats and a sealed ✉ that flips at division. Speeches appear as quotes with effects.
- **C:** Stage the debate in the chamber art itself: the speaker stands at the despatch box and benches light up as blocs move (Guild 2 council-vote staging).
Recommend: **B**. · mock: `mocks/debate-B.png`
Impact/effort: Med impact, M effort (DebateOverlay.cs, ParliamentScreen.cs).

## Rivals tab (dynasty-shaped view of AI houses)
baseline: `baseline/rivals-tab.png` · how to open: `--tab rivals`
Scores: H 3 · PD 3 · G 3 · I 2 · A 4 · T 2 · C 4. Clicks: a rival's detail = 2. A rival's family or house = not reachable (go to Family → Country seats → find the row = 4).
Problems:
- **Colour rule broken:** rival profits are green/red ("+£161.55", "−£0.853"), and the chart uses 5 saturated series.
- A formatting bug: "−£0.853" has 3 decimals. The other rows have 2, and "£3,917" has none.
- "You" is the last row, below rivals with lower worth. Your own line is gold in the chart but not emphasised.
- Rivals are firms only: no crest, standing, seat, heir or seats in the Commons. The dynasty layer (marriage targets, grudges, Parliament allies) is invisible where you study rivals.
Alternatives:
- **A:** Neutral ink for rivals and gilt plus P&L colour for you only. Pin You first. Add rank and seat columns, and give each rival dropdown "visit their house" and "Intelligence ›" links.
- **B:** Add an "Houses" dropdown per rival: head, heir and marriageable children (as suitors for your children), seats and votes, grudges.
- **C:** Rivals become the "Society" tab of the House screen, merged with the seats ladder.
Recommend: **A** (S effort, fixes a rule violation). · mock: `mocks/rivals-A.png`
Impact/effort: Med impact, S effort (Main.RefreshRivals). Coordinate with t2 (card shell) and t3 (Intelligence).

---

## Cross-cutting and navigation
- **Navigation model:** Three objects (House, Parliament, Map) get three layers, all following Cem's "Row → Folio → Ledger" pattern:
  - The sidebar tab is the glance card.
  - "Open ›" goes to the full-screen sheet.
  - A map lens gives the spatial view.
  - Proposal: rename the "Family" tab to **"House"** and give it the hotkey H, mirroring Parliament = P. Each full screen gets sub-tabs, not separate windows. The Godot `Window` used for the family tree should go; use the standard umber sheet everywhere.
- **One standing metric:** Pick rank-of-N (for example "41 / 60 ▼2") as the player-facing figure everywhere: the Family header, Parliament "Your interest", Year-in-Review, the Rivals column and the top bar. Status points (5.5) and percentile (32%) belong in tooltips only. Year-in-Review "Standing: None, slipping" is a bug; owner t6, the cause is in the dynasty snapshot text.
- **Move out of my screens:**
  - Explanatory paragraphs (know-how, sons-in-law, private Acts, debate rules) go to RichText tooltips and the Compendium glossary. Today none of these screens use nested RichText terms ("Frontier", "Status", "Pocket borough", "Places" should be hyperlinked terms).
  - The 7-bar family know-how grid moves to the member card and the Ledger.
- **Move into my screens:** Rival houses' family data (from Rivals); the "Country seats ✓" map toggle becomes the Seats mode of a map lens system shared with t1 (lenses: Trade / Seats / Parliament / Grievance).
- **Shared components to build once:**
  - (1) **Person row** (portrait · name · age · role tag · one chip · chevron), used in Family, estate, debate members, suitors, sons-in-law and rival heirs.
  - (2) **Glance chip** (caps key + number), for header strips in House, Parliament and Estate.
  - (3) **Odds/stage row** (title · stage track · odds bar · stance buttons), for bills, private Acts, elections and possibly tech adoption.
  - (4) **Ranked ladder with "you" pinned**, for society, rivals and Parliament seats.
  - (5) **Character card** (portrait 120 px, trait chips, numbered decisions), for the estate sheet, House screen and tree.
  - (6) **Map lens legend box**, shared with t1.
- **Rule checks:**
  - The sidebar must never scroll horizontally. This currently fails in the Parliament influence folio.
  - Colour only for own results. This fails in the Rivals rows and chart; Family Status/Credit use red/green for non-P&L figures; party vs interest colours clash.
  - "None" printed into the estate subtitles.
