# ADR-032: Class-income household demand

Status: accepted (2026-12-14). Cem approved the goods-catalogue plan, waves 1–2 with both mechanics ("Waves 1-2 only for now").
Plan: /mnt/project-files/goods/goods-catalogue-proposal.md (Claude Doc "Broader goods catalogue: proposal").

## Problem
Household demand was one rate per good: `q = a_g · N_c · (p̄/p)^ε_g · T_g(t)`. Every good had the same income elasticity (zero), so all
growth in demand sat in the trend residual `T_g`, towns differed only by size, and rising real wages after 1820 could not pull
comforts (sugar, soap, earthenware) ahead of necessities. The broader catalogue needs goods whose demand comes from particular
classes and grows with their incomes.

## Decision
Three classes k ∈ {labouring, middling, upper} in `data/game/classes.json`. For town c and good g listed under `demand`:

`D_gc = N_c · Σ_k s_kc(t) · a_gk · (y_kc(t) / y_kc(1770))^η_gk · (p̄_g / p_gc)^ε_g · T_g(t) / 1000`

- `s_kc(t)`: class shares, piecewise linear between anchor years; a `default` entry and per-town overrides.
- `y_kc`: labouring = the town's wage level (ADR-017, real) over its 1770 level, so player pay premiums and adaptive wages move local
  demand; middling and upper = national real-income indices. Bounded to [0.2, 10].
- `a_gk`: units a month per 1,000 people of the class at 1770 income and base price; `η_gk`: Engel elasticity.
- Goods not listed keep `householdDemandPer1000PerMonth` (bit-identical: a test checks the state hash with and without the file).
  Existing goods move over only when their trends are refitted, so incomes and trends do not double count.
- `ClassDemand.HasHouseholdDemand` replaces `HouseholdDemandPer1000PerMonth > 0` checks (press adverts). The towns' provisions basket
  keeps the single rates (basket goods are all legacy).

## Determinism
Derived from data, year and the hashed wage state at the moment of use; no new state. One `FixedMath.Pow` per class with η ≠ 0.

## Calibration
Shares and income indices are placeholder recall (social tables of Massie, Colquhoun, Baxter, Bowley as revised by Lindert & Williamson;
GDP per head after Broadberry et al. 2015). Research sources them into `data/history` before wave 1 is calibrated. Per-head anchors for
the new goods (beer, sugar, tea, soap, earthenware) come from the same request. Playtest refits `T_g` for any good moved to classes.

## Consequences
Demand for comforts grows endogenously with incomes and differs by town (London middling-heavy, factory towns labouring-heavy). Clients
can show who buys a good later (snapshot field deferred until a screen asks for it).
