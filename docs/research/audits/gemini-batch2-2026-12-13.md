# Audit: Gemini batch 2 (2026-12-13)

Method: each branch test-merged onto current main, `validate_data.py` (0 errors on all six), full internal checks on every changed series (duplicate keys, values inside bands, lost breakdowns, source present), and a seeded 10% sample (`random.Random(20261212)`) checked for plausibility. Plausibility level only: the primary sources can't be fetched from here.

| Branch | SHA | Content | Result |
|---|---|---|---|
| T12-part2 | 37abd81 | Silberling bankruptcies 1790–1852 (126 obs), T10 moments re-verified, all 37 T3b methods re-sourced (no ids removed), 1775 CoL note | PASS |
| T12b | caa47b9 | Yarn (30s twist, 40s, 100s mule) and grey printing cloth prices 1779–1860 (Mann, Baines, Neild), retained profit share, concentration (largest iron firm ~5% of output in 1840) | PASS |
| T12c | c9da349 | 9 named lines (Act/opening/capital), railway dividends 1840–1900, telegraph and cable dates, agency costs | PASS. **Flag for Engine:** ordinary railway dividends are 3–4.5% (e.g. 1855 3.4%, 1864 4.1%, 1900 3.3%), not the ~8% the game assumes |
| T13 | d997f56 | Weekly BoE returns and Bank Rate in panic windows, monthly bankruptcies, failures, 3 events, debates | PASS. Non-blocking: weekly and monthly rows repeat (year, breakdown) and keep the date only in `notes`. Schema now has an optional `date` field (this PR); please backfill it |
| T14 | 5fdaae9 | Annual railway Acts (Porter 1851), turnpike and enclosure Acts by decade, mania metrics, railway capital per mile and returns 1900–14, subscribers | PASS |
| T15 | 7d5f261 | Motor output and registrations 1896–1914 (corrects the 5.7k 1913 benchmark to ~34k), car imports and prices, rubber, oil, nitrate and copper prices and imports 1870–1914 | PASS. **Flag for Engine/Tech:** the car output target changes by ~6× |

Spot checks: 100s yarn fell from 228d/lb (1795) to 45d (1838), and 40s from 30d (1812) to 10d (1844), consistent with Baines and Ellison. The nitrate price of 8.14 s/cwt equals £8.14/ton, so the conversion is correct. Railway net receipts are 4.0–4.3% of paid-up capital in the 1880s, consistent with the dividends.
