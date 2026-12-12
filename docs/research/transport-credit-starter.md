---
title: Transport, trade capacity and credit — starter values for engine calibration
author: Research team
date: 2026-12-12
status: STARTER. Every value is either (L) literature value recalled from standard works and NOT page-verified, or (P) a placeholder order of magnitude. Gemini T9 replaces all of them with sourced YAML in data/history/series/. Do not cite these as historical in data/game; use "calibration": "placeholder-phase0" with a pointer to this file.
---

# Transport, trade capacity and credit: starter values

**Purpose.** These values let Engine wire constraints now. Cem's rule: set the constraints from
independent data (rates, capacity, times, credit), then use **price gaps only for validation**, so that
hands-off runs with optimising traders keep the historical spreads.

**Legend.** (L) = literature value recalled from the cited standard work, not page-checked; treat as
confidence low–medium. (P) = placeholder order of magnitude, no claim to be historical. `null` = no
usable value yet.

## 1. Freight rates (pence per ton-mile unless stated; c. 1770–1830 unless stated)

| Mode | Bulk (coal, grain, raw cotton) | Manufactures / "merchandise" | Status and source to verify |
|---|---|---|---|
| Packhorse | 12–24 | 18–30 | (P); Gerhold 1993 |
| Road waggon / carrier | 8–12 | 10–15 (time-sensitive goods paid premiums) | (L) Gerhold, *Road Transport before the Railways* (1993); Bogart (turnpikes lowered rates and raised speed) |
| Canal | 1.5–3 (coal often ~1–2 incl. toll) | 2–4 | (L) Hadfield; Duckham; Turnbull. Tolls were set by each canal Act, per ton-mile and by goods class |
| River navigation (Mersey–Irwell) | 1–2.5 | 2–3 | (P) |
| Coastal shipping | 0.5–1 (coal) | 1–2 | (L) Armstrong on the coastal trade; Ville. Cheapest per ton-mile but slow and seasonal |
| Railway, 1830s–40s | 1–1.5 (minerals lower, ~0.5–1 by 1850s–60s) | 2–3 | (L) Hawke 1970; rates fell further after 1850 |

Benchmarks (L, to verify):
- **Liverpool–Manchester goods (~35 miles):** the water carriers (Bridgewater; Mersey–Irwell) charged
  roughly 15s per ton before 1830; the Liverpool and Manchester Railway undercut to roughly 10s per ton,
  and the canals cut their rates in response.
- **The Bridgewater effect:** the Duke's canal is commonly credited with halving the price of coal
  delivered in Manchester (often quoted as 7d → 3½d–4d per cwt) in the 1760s.

## 2. Capacity
| Link | Value | Status |
|---|---|---|
| Bridgewater canal tonnage | null | Gemini T9 (Bridgewater Trustees' accounts; Mather, *After the Canal Duke*) |
| Mersey–Irwell Navigation tonnage | null | Gemini T9 |
| Leeds and Liverpool canal tonnage | null | Gemini T9 (company returns; Clarke) |
| Trent and Mersey canal tonnage | null | Gemini T9 |
| Liverpool and Manchester Railway goods, 1830s | null (passenger traffic was far larger than expected; goods grew more slowly) | Gemini T9 (company reports) |
| London coal imports by sea | order of 1–2 million tons/yr c. 1800–1830, rising after (L) | Gemini T9 (Mitchell, *British Historical Statistics*) |

**Engine guidance until T9 lands:** model capacity per link as boats (or waggons) × payload × trips per
month, with a hard cap and a congestion premium on the freight rate as utilisation passes ~80% (P).
Canal boats carried about 20–30 tons (L: narrow boat ~25–30 tons; Bridgewater barges larger); road
waggons about 3–8 tons with large teams (L, Gerhold).

## 3. Transit times (c. 1770–1830)
| Link | Canal / water | Road (carrier) | Rail (from 1830) | Status |
|---|---|---|---|---|
| Liverpool–Manchester | ~1–1.5 days | ~1 day | ~2 hours | (L) |
| Birmingham–Liverpool | ~4–6 days | ~2–3 days | from 1837 (Grand Junction) <1 day | (P) |
| Birmingham–London | ~5–7 days (Grand Junction canal from 1805) | ~2–3 days by fly waggon | from 1838 (London and Birmingham) <1 day | (L/P) |
| Liverpool–London coastal | ~1–3 weeks, weather-dependent | — | — | (P) |
| Sheffield–Hull/London | via the Don navigation and coastal: 1–3 weeks | ~3–4 days to London | 1840s | (P) |

## 4. Validation targets (price gaps)
These are the tests, not the inputs. All are for Gemini T9 to source; the directions are well established.
- **Coal, Newcastle pithead vs London:** the delivered London price was a multiple (often 2–4×) of the
  pithead price, made up of freight, lighterage, factors' margins and **London coal duties** (L). The
  game must reproduce a large spread here *with duties as a separate wedge*.
- **Raw cotton, Liverpool vs Manchester:** small, roughly freight plus handling (L).
- **Wheat across English counties:** dispersion fell over the period as transport improved (L:
  Granger and Elliott 1967), so target a *declining* dispersion, not a level, until T9 gives numbers.
- **Iron, Birmingham/Black Country vs London:** spread ≈ canal or road freight plus merchant margin (P).

## 5. Credit
| Item | Value | Status |
|---|---|---|
| Usury Laws | Maximum 5% per year on loans from 1714. Bills of exchange of up to 3 months exempted in 1833, extended to 12 months in 1837; the laws were repealed in 1854 | (L) standard; verify statute citations |
| Bank of England discount rate | Usually 4–5% before 1839 (bounded by the 5% usury ceiling for most of the period); 1847 peak 8%; 1857 and 1866 peaks 10% | (L) Clapham; Bank of England "Millennium of macroeconomic data" |
| Inland bill tenors | Typically 2–3 months ("usance"), up to 6 months in some trades | (L) Ashton; Pressnell, *Country Banking in the Industrial Revolution* (1956) |
| Country-bank overdraft and loan rates | At or near 5% while the usury laws bound; plus commission | (L) Pressnell 1956 |
| 1825 panic | Dozens of English banks failed (commonly cited: 6 London and 60+ country banks); the Bank of England nearly ran out of cash | (L) verify counts |
| 1847 crisis | Bank Charter Act suspended; Bank Rate 8% | (L) |
| 1866 crisis | Overend, Gurney and Co. failed; Bank Rate 10%; Bank Charter Act suspended | (L) |

**Design implication.** While the usury laws bound (to 1854, partly relaxed from 1833), the price of
credit could not rise above 5% in a crisis, so credit was **rationed by quantity** (refused
discounts, called-in loans) rather than priced. The engine should model crises as a cut in credit
availability with the rate pinned at the cap before 1833–37, and as rate spikes after the laws were
relaxed.

## Hand-off
Gemini T9 (added to the brief 2026-12-12, priority immediately after T2) supplies sourced series for
every row. The research thread audits T9 and updates this file with pointers to the YAML series ids.
