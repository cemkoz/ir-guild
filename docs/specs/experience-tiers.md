# Experience tiers: client spec (ADR-036)

For the client owner (ChatGPT). Sim side is done; this lists what to show. Data: `WorldSnapshot.Experience` (one entry per non-AI house;
pick the local seat's by `Firm`), `BuildingType.Tier`, `Dynasty.Industries`. Know-how is per mille; show it as 0.00–1.00.

## 1. Build list (and plot hover)
- A tier badge on every works type: I, II or III (Roman numerals, engraved style; III gets the double rule).
- `Build[type]`: when `Ok` is false the entry is locked (greyed, padlock) and the tooltip shows `Reason` verbatim.
  Under it put a bar from 0 to `NeedPermille`, with the family's own know-how plus `SpilloverPermille` in a lighter shade.
- When `Ok` is true and `Via == "expert"`: "Your hired manager will run it" (expert id `UsesExpert`). When it is "related": "Opened by
  related experience".
- For tier III: "Top-tier managers: `TopTierUsed` of `TopTierSlots` in use" (plus any unplaced experts).
- Don't hide locked works: the lock is the lesson. Do hide works whose goods are not yet active (existing goods-visibility rule).

## 2. Family tab: know-how panel
- One row per industry with works (`Industries`, `Works > 0` or `OwnPermille > 0` first):
  - a bar with tick marks at the three thresholds (0.30 and 0.60; 0 is the origin);
  - a hatched cap at `PracticeCeilingPermille` labelled "your works can teach up to …";
  - the spillover segment named by `SpilloverFrom`.
- A text line: "Learning `LearnRatePermille`/yr of the gap from `Works` works". Hint when at the ceiling: "Build a higher-tier works to
  learn more".
- Member cards already show per-person know-how. Mark people who qualify as top-tier managers (k ≥ 0.60) with a small star.

## 3. Hire a manager (new panel; from the town card and from a locked build entry)
- `Pool` rows for the town: industry, tier, know-how, salary per month, `Available`.
  - Button "Hire" sends `hire_expert {city, industry, tier}`.
  - Empty state: "Nobody in {town} has run such works yet. Someone must pioneer the trade here first."
- `Experts` list (Firm tab, under managers): town, industry, know-how, salary, the works he runs or "waiting for a works", year hired.
  - Buttons: "Put in charge of…" (`place_expert`, works in his industry) and "Let go" (`release_expert`).
- Salaries appear in the works' Wages line (or the firm's wages while unplaced); there is no new ledger line.

## 4. New-game expertise picker (docs/specs/custom-start-ui.md)
Next to the expertise choice, list what it opens on day one ("Iron and steel 0.70: blast furnaces; steelworks, two of them").
Read it from `Build` of a preview snapshot, or compute it from thresholds in `dynasty.json → knowHow.tierThresholds`.

## Copy
- Tier names: I "Workshop and pit", II "Works", III "Great works".
- Tooltips quote the sim's `Reason`. Don't paraphrase the numbers.
