# Institutions UI: remaining gaps (ADR-028)

Status, 2026-12-13. PR 187 (build-109) built most of the approved mocks:
- the Growth tab's four service gauges, each opening in place with its inputs, effect scale and next step;
- institution rows with quality pips, the patron flag and a folio offering endow, patronage, rename and restyle;
- the Found sheet with name, style, material and ornament, a live CivicElevation and costs.

The mocks are in `/mnt/project-files/graphics/institutions/`. The sim side is complete (PRs 186 and 195). These are the only gaps left.

## 1. Draw institutions on the town plan (largest gap)
`CityView` draws nothing for institutions.
- Draw each house-founded institution with `CivicArt.Draw(ci, rect, new CivicLook(style, material, ornament), frieze: name)` on a civic
  site of the town plan. Add the madder swallowtail if it is the player's (graphics' house-ownership mark).
- Draw free civic sites as dashed "Civic site · Found here ›" boxes, as in institutions-town-mock-v2.png, that open the Found sheet.
- Site positions are not in the data yet. Graphics needs to add `civicSites` (4 at the start, plus 1 for each growth plot) to
  `client/assets/city/<town>/plots.json`. Fill them in order of `InstitutionSnapshot.Id` among institutions with `Patron != null`.
  Public (background) institutions are not drawn, or are drawn small at fixture spots if graphics wants that.

## 2. Show Learning effects in the Learning dropdown (phase 2, PR 195)
The sim now exposes these on `CivicSnapshot`. Under "What it does", add one line each, shown only when the value differs from 1000:
- `WageFactorPermille`: "Works here pay x% less in wages (mechanics' institute)".
- `RetrofitFactorPermille`: "Re-equipping works here costs x% less (university college)".
- `LearnFactorPermille`: "Families based here learn their trade ×N faster (university college)".
- `EarlyMethodsYears`, on a Literary and Philosophical Society's folio: "Its patron may adopt new methods N year(s) early".

## 3. Restyle should allow material too
The institution folio offers new styles only. `RestyleInstitutionCommand(tick, firm, id, style?, material?)` also takes a material
(terracotta from 1860). Offer the material choices next to the styles; one refacing changes either or both. Ornament is fixed at
founding.

## 4. Wording
- The patronage checkbox reads "Pay its upkeep each January". Upkeep is paid **monthly** (a twelfth each month), so make it "Pay its upkeep".
- AI-founded institutions already show the AI house as patron. Nothing to do.
