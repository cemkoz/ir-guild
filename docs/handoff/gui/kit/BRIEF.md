# GUI audit — shared brief for every review team

Game: "A Nation of Shopkeepers" (repo /home/user/ir-guild, client = Godot 4.8 C# in client/, UI built in code in client/scripts/).
Creative Director Cem has frozen new features to overhaul the GUI. He welcomes ambitious changes (change the map, redo the tab
layout, restructure navigation). HARD RULE: nothing gets implemented now — this is audit + proposals + mocks only.
DO NOT edit, commit or push anything in /home/user/ir-guild. Read-only. Scratch in /tmp/<your-team-id>/.

## Known Cem preferences (treat as constraints)
- Less text, fewer subtitles; bigger readable type (current UI scale 1.25x, 12px floor).
- Lean rows with a dropdown for detail; the Ledger is the optional deep view ("Row -> Folio -> Ledger page", docs/art/ui-disclosure-spec.md).
- Sidebar/right card must never scroll sideways.
- Colour only for the player's own results (green/red profit); market prices in neutral ink.
- Victoria-style rich text already exists: coloured hyperlinked terms, nested lockable tooltips (client/scripts/RichText/).
- Keep the "merchant's engraved ledger" art direction (docs/art/art-direction.md, ui-style-guide.md). Money in decimal pounds.
- He likes Guild-2-style layered zoom: Britain map -> town plan -> plot/works.

## Principles to score (1–5 each, 5 = excellent) for every screen
1 Information hierarchy  2 Progressive disclosure (row->dropdown->Ledger)  3 Glanceability (state readable in <2 s)
4 Icons over text  5 Consistent affordances (what is clickable looks clickable, same control = same look)
6 Tooltip depth (nested, useful, not duplicating visible text)  7 Clicks to common actions (count them)
Reference games to borrow PATTERNS from (not art): Victoria 3, EU4/CK3, Anno 1800, OpenTTD, The Guild 2. Cite the specific
pattern (e.g. "Vic3 outliner pinned on the left", "Anno 1800 production-chain overlay", "CK3 ruler designer stacked cards").
Light web search is fine for reference patterns.

## Tools
- Screenshot the real client: `/mnt/project-files/gui-audit/kit/shot.sh OUT.png <client args>` (≈5 s, 1920x1080, already built
  and imported; do NOT rebuild unless you must, and never run `--import`). Client args are parsed in client/scripts/Main.cs
  (`_args`), plus partials (Main.Info.cs, Main.Logistics.cs, Main.Compendium.cs, MenuSheets.cs ...). Read them to find how to
  open each screen. Useful: --start merchant|gentry --demo --advance N (use N not a multiple of 12, e.g. 14, or the
  Year-in-Review popup covers the screen; or screenshot it deliberately) --tab city|firm|markets|rivals|parliament|family|guide
  --city ID --view town --plot X --works N|idle --ledger --info --pricebook --pin GOOD --dock --menu house|begin|mp
  --parliament --estate mine --seats --logistics --warehouse --order --selling --route from:to:good --build city:type
  --found city:type --compendium X --tip a,b@x,y --mouse x,y --overflow --era N --guided --letter N. Verify each in code.
- Look at a PNG with the Read tool. Existing approved/earlier mocks for context (read-only): /mnt/project-files/graphics/,
  /mnt/project-files/art-preview/, /mnt/project-files/logistics/, /mnt/project-files/route-planner/, /mnt/project-files/parliament/.
- Mocks: write HTML using `<link rel=stylesheet href="file:///mnt/project-files/gui-audit/kit/mockkit.css">` (ledger palette,
  Caslon/Franklin fonts, .sheet .num .caps .btn .link .profit .loss .annot classes) and render with
  `node /mnt/project-files/gui-audit/kit/render.js in.html out.png`. 1920x1080. Wireframe-plus fidelity: real layout, real
  type sizes, plausible game numbers, palette colours; no need for engraved art (grey/paper boxes with a label are fine for
  map art; you may also embed a baseline screenshot as a background <img> and overlay your redesign on it). Use .annot
  call-outs sparingly to explain changes. Look at each rendered PNG yourself and fix overlaps before delivering.

## Shared folder rules (/mnt/project-files is a network mount)
Always put a trailing slash on directory paths, never search/find across the whole /mnt/project-files/, write only inside
your own team folder /mnt/project-files/gui-audit/teams/<team-id>/, and re-read a file ~10 s after writing it to confirm.

## Deliverables (in /mnt/project-files/gui-audit/teams/<team-id>/)
- baseline/<screen>.png — a screenshot of EVERY screen/state you own (include sub-tabs, dropdowns open, hover tooltips where relevant).
- mocks/<screen>-<alt>.png — an "after" mock for the RECOMMENDED alternative of every screen, plus a mock for the most
  ambitious alternative of your 1–2 most important screens. Keep the HTML sources next to them.
- report.md, with this exact structure:
  ## <Screen name>
  baseline: <path>  ·  how to open: <args/clicks>
  Scores: H x · PD x · G x · I x · A x · T x · C x  (one line), then clicks for the 2–3 commonest actions
  Problems: max 6 bullets, specific (cite what you saw)
  Alternatives: A (conservative) / B / C (ambitious) — 2–4 lines each, naming the reference-game pattern borrowed
  Recommend: letter + one-line why · mock: <path>
  Impact/effort: High/Med/Low impact, S/M/L effort (client code touched)
  Then a final section "## Cross-cutting and navigation" with your view on: global navigation model, what should move
  out of / into your screens, components that should be shared across the game.
Be concise and analytical: Cem likes short, sharp reports, numbers first. Your final message to the lead: 10–15 lines
summarising top findings, the 3 highest-impact changes, and any navigation proposal, with paths.
