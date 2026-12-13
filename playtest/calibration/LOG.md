# Calibration log (playtest-owned data/game values)

Each entry: what changed, the independent source, and the scorecard before/after
(`irguild-playtest gaps 8 131 D && irguild-playtest sectors 8 131 D && python3 playtest/calibration/scorecard.py D`, hands-off).

## 2026-12-13 — coal freight and trends, cotton trends
- **economy.json `coastal_sea`**: bulk 3→1 farthing/ton-mile, merchandise 6→4, terminal 480→120. Tyne–London collier freight
  becomes 420 farthings (8.75s)/t. Source: `uk_freight_rates_by_mode_1770_1914` coastal bulk coal, 8–11s/t peacetime 1780,
  7–8s 1833 (the old 1,380 farthings = 29s was about 3× history). Not fitted to the price gaps (they are validation).
- **goods.json coal trends**: supply 2%→0.8%/yr to 1850, then 1.3%; new industrial demand trends of 1.3%/yr and 1.8%/yr.
  Source: `uk_output_benchmarks_1770_1913` coal output 8.8 Mt (1775) → 50 Mt (1850) → 287 Mt (1913), net of the
  population-driven endowment growth, with demand set so real prices stay roughly flat (Newcastle f.o.b. 10–13s, 1801–1840).
- **links.json newcastle–london**: capacity eras of 450k t/month (1855) and 650k (1870), as a proxy for seaborne plus rail coal into London
  (`uk_london_coal_imports_and_port_clearances_1770_1913`). Later eras are held back until the engine bounds stock growth (overflow).
- **goods.json cotton trends**: mechanised_spinning and power_weaving go to 4.1%/yr for 1775–1860, then −1%/yr for 1861–1913
  (lancashire_maturity). Source: `uk_output_benchmarks_1770_1913` raw cotton consumption ×270 by 1860 and ×540 by 1913,
  against Manchester's 2.5%/yr growth factor. The old 6%/5.5% gave ×4,900 background capacity by 1890.

Scorecard J: 1,179,142 → 6,899 (52 moments).
- Coal London/Newcastle gap: 8.6–19.6 → 0.70–0.73 flat (target 0.3–1.8). The wartime highs and post-1846 lows need a falling-freight mode or a war multiplier (engine).
- Spinning established-firm profit: 2.7%/−1.8% → 8.7%/8.9% (target 12%/10%).
- New misses to watch: the coal-mining works return is now 96%, and the economy-wide rate is 55–80%.
