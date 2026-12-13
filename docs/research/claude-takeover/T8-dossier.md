---
title: T8 dossier — marriage, family and demography (Claude Research takeover)
date: 2026-12-13
provenance: Claude Research after Gemini usage ran out. Literature recall unless marked VERIFIED.
---

# T8: marriage, family and demography of propertied families

## Data delivered
| File | Content |
|---|---|
| `data/history/series/moment_elite_marriage_sorting.yaml` | Peers' sons' brides by origin (peerage vs business) by period; American heiresses (102 married British peers or their sons, 1870–1914, VERIFIED as reported); gentry and middle-class within-group shares. Choo–Siow targets. |
| `data/history/series/uk_demography_by_class_1750_1911.yaml` | Age at first marriage (national and ducal: VERIFIED, men ~29 and women ~24 from the 18th century), never-married shares, ~1 in 6 ducal marriages childless (VERIFIED), fertility class gradient in 1911 (professional 2.8 vs miners 4.3), peerage life expectancy, infant mortality, remarriage. |
| `data/history/series/uk_marriage_settlements_1770_1880.yaml` | Portions by rank, jointure ≈ 10% of portion a year, pin money, share of estates under strict settlement, divorces by private Act (≈325 before 1857). |
| `data/history/acts.yaml` | Added: Marriage Act 1753, Matrimonial Causes Act 1857, Married Women's Property Acts 1870 and 1882, Deceased Wife's Sister's Marriage Act 1907. |
| `data/history/debates.yaml` | open_elite, companionate_marriage, separate_spheres, coverture_in_practice. |

## Religious endogamy (T8 item 2)
- **Quakers.** Marrying out ("before a priest") led to disownment until the London Yearly Meeting relaxed the rule in 1859, effective 1860. Disownment for exogamy is a main cause of Quaker membership decline, from about 20,000 in 1800 to about 14,000 by the 1860s (L).
  - Game hook: parameter *d* (religious endogamy) in marriage-market-mechanic.md is large for Quakers before 1860 and falls after.
  - Network payoff: a credit and trust network among Quaker banks and ironmasters.
- **Unitarians and other Dissenters.** Endogamy was strong but not enforced by expulsion. Elite Unitarian networks included Liverpool (Rathbone, Holt), Manchester (Greg, Philips, Potter) and Birmingham (Kenrick, Chamberlain–Nettlefold).
- **Documented intermarrying dynasties**
  - Darby–Reynolds–Rathbone at Coalbrookdale.
  - Lloyd–Galton–Barclay–Gurney in Quaker banking. Samuel Galton Jr. married Lucy Barclay. Barclays was formed in 1896 from a merger of Quaker family banks.
  - Wedgwood–Darwin. Susannah Wedgwood married Robert Darwin in 1796, and Emma Wedgwood married Charles Darwin in 1839.
  - Greg–Lightbody. Samuel Greg married Hannah Lightbody in 1789, a Liverpool Unitarian merchant family.
  - Chamberlain–Nettlefold in screws (1854).

## Sons-in-law in business (T8 item 5)
| Case | What happened | Game reading |
|---|---|---|
| **Richard Ford** at Coalbrookdale | Married Mary Darby, Abraham Darby I's daughter. Managed the works after Darby's death in 1717 while the heir was a minor. | Son-in-law as regent manager |
| **Richard Reynolds** at Coalbrookdale | Married Hannah Darby (1757). Ran the works 1763–68 until Abraham Darby III came of age, and later ran the Ketley works. | λ high (0.6–0.8): kin trust plus own know-how |
| **Matthew Boulton** | Married Mary Robinson (1749) and then her sister Anne (1760). The Robinson fortunes financed Soho. | Marriage as a capital channel (portion, b·σw) |
| **Wedgwood–Darwin** | Capital and scientific networks; Josiah II's sons-in-law did not manage the potworks. | Status and know-how, not management |
| **Quaker banks** | Partners recruited through marriage (Gurney, Barclay, Lloyd). | Partner capital plus trust; agency cost low |

There is no systematic quantitative study of in-law vs hired managers for this period that I can cite. The best indirect evidence is the prevalence of family partnerships in Rose (1986) and Colli (2003), and the high share of firms whose partners were kin. Treat λ for sons-in-law (0.4–0.8) as a design parameter, calibrated through playtest, not estimated.

## Gaps (TODO if a human or Gemini resumes)
- The full sorting matrix by decade from Thomas (1972) and from Stone & Stone's county samples. Values here are period averages with wide bands.
- Quaker endogamy rates (share marrying within the Society), from Vann & Eversley, *Friends in Life and Death* (1992).
