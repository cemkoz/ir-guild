# ADR-037: Historical headlines in the newspapers

**Status:** proposed (2026-12-14), awaiting Cem's OK. **Owner:** Engine / Research (headlines thread). Builds on ADR-030 (newspapers).

## Problem
Cem (2026-12-14) wants the papers to carry the big stories that gripped Britain 1770–1914 as flavour: wars, Peterloo, Reform,
Chartism, the Corn Laws, the Crimea, the Mutiny, the Cotton Famine; trials, murders, disasters and royal scandals; science,
technology, sport and the arts. The game is counterfactual, so a paper must never print an outcome this world contradicts, and
stories that already have a sim counterpart (Acts, panics, lines) must hang off that counterpart rather than a calendar date.

## Decision
- **Data:** `data/game/headlines.json` (schema `data/schemas/game/headlines.schema.json`), 393 stories. Each has an id, a category
  (17: war, politics, unrest, economy, empire, crime, scandal, disaster, royal, science, technology, exploration, sport, arts,
  religion, society, health), a plain headline (≤80) and body (≤600), and optional `whig` and `tory` overrides.
- **Two kinds of story:**
  - `date` ("YYYY-MM-DD" or "YYYY-MM"): fixed colour, falls due on the day the news reached the British papers (foreign news
    carries its real lag: Trafalgar on 6 Nov 1805, Balaclava on 14 Nov 1854). Calendar days scale onto the 28-day game month.
  - `on`: set off by a game event, whenever it happens here. `act:<id>` when the Act passes, `line:<id>` when the canal or
    railway opens, `panic:<year>` when the credit panic of that `lenders.json` shock year begins. These carry no year in the text.
- **Conditions:** `requires` (all must hold) and `excludes` (none may hold) over `act:<id>` passed, `lever:<id>` on, `line:<id>`
  open. They are checked once, when the story falls due. If they fail, the story is **dropped for good**: never printed late,
  never printed against the world. Examples: Peterloo, the Bristol riots and the Days of May are excluded once the 1832 Reform
  Act has passed; the Anti-Corn Law League requires the corn-protection lever and is excluded by repeal; the Andover workhouse
  scandal requires the New Poor Law; the Lords' rejection of the People's Budget requires the Lords' veto lever.
- **No duplication:** Acts already print from the wire (`act_passed`), so their stories here are reactions (illuminations for
  Reform, the League dissolving, board schools), set off by the same Act.
- **Printing:** at each weekly issue, due stories post a `History` wire item (kind 12, Amount = story index, Subject = id). Every
  paper in print carries it, nationally, in its lean's version. Section: politics and unrest → `Politics`, economy → `Business`,
  everything else → a new `News` section (Section = 5; named so as not to clash with owners' `Intelligence`). Item kind is `history_<category>`. The per-section cap of 6 applies.
- **Start:** stories already due when a game starts are marked done at init, so a later start does not dump decades of news.
- **Before 1785:** Cem (2026-12-14) moved the Times to 1770, ahistorically, so the 1770–84 stories (Boston, Gordon Riots, Yorktown,
  Lunardi) print in the Times. Before 1821 the Times is the only paper, so they appear only in their Tory version.

## Determinism
No RNG. Stories are processed in file order (date order, then event stories). New state: `PressState.StoryDone` (bool per
story), cloned and hashed. Adding or reordering stories changes the hash of a replay (as any data change does), not other streams.

## Contract
Additive: `PressItemSnapshot.Section` can be `"News"`, `Kind` can be `history_<category>`. The client (ChatGPT) should
show the News section and may icon by category. Saves replay commands against data, so the client should bump
`SaveGame.RulesVersion`.

## Calibration
`literature-recall-2026-12`: dates and figures from standard histories, recalled. A 1770–1914 hands-off run (seed 42) printed 388
of 393 stories (the 6 pre-1785 ones then posted to no paper; the Times now runs from 1770). It dropped three dated stories the world contradicted: the Clare election
and the Wellington–Winchilsea duel (Catholic emancipation had passed in 1826) and the war on the unstamped (the stamp was cut in
1835). Two panic stories never fired because those panics never came. Research or Gemini should audit dates against `data/history`.
