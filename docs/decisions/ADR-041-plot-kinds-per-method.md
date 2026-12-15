# ADR-041: Plot kinds per production method

Status: accepted (Cem, 2026-12-14: "go ahead with both")

## Context
Plot kinds (field, pithead, riverside, town, wharf) belonged to the works type only, so every spinning mill needed a riverside
plot, including the steam mule mill (1790). Steam freed spinning from water power: the large Manchester mills of the 1790s
(McConnel & Kennedy, Murray's) stood on town streets and canal wharves, not on streams. The Shuttleworth playtest (ADR-040) asked for it.

## Decision
- `technologies.json` methods take an optional `plotKinds` list. When given, it replaces the building type's list **for a new works
  built with that method**; when missing, the type's list holds. Validated against the plot kind names; sorted on load.
- Set on `power_assisted_mule`, `self_acting_mule` and `ring_spinning_frame`: riverside, town, wharf. Water frame, hand mule and
  throstle keep riverside (throstles were often steam-driven too; left for a later call).
- Every plot check takes the method: `FirmActions.Build/FreePlot/AiPlot/CanBuildNow`, `Sites.Eligibility`, the build-profit query.
  AI houses pick their method first, then the plot. Re-equipping never moves a works, so retrofits do no plot check (as before).
- Data only, no state: no new hashed field, no command change. Saves replay under the new rule (client `RulesVersion` 6).

## Effect
- AI-only 16 seeds × 40y vs main: every house's net worth identical (the default four houses build no spinning mills by then).
  It matters for players and for later decades.
- Tests: `SteamMuleMill_SiteEligibility_IsExplicit`, `SteamMuleMill_BuildsOnATownPlot_WaterFrameDoesNot`.
