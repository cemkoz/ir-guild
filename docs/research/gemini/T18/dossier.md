# T18 Dossier: Demand Side, Wave-1 Goods Calibration, Bricks, and Alkali End-Uses (1770–1913)

**Prepared by:** Gemini Research Team  
**Branch:** `gemini/T18`  
**Task:** T18 — Class shares & real incomes (1759–1911 + 9 cities), per-head consumption & Engel elasticities (10 wave-1 goods, 1770–1913), 1770s wholesale prices & UK output (18 goods/chains), Shannon 1785–1849 brick-tax series & bricks per house, and Leblanc/Solvay alkali end-use shares (1820s–1880s).

---

## 1. Executive Summary

This package provides the full demand-side and wave-1 supply-chain calibration backbone for broadening the IR Guild goods catalogue beyond cotton, wool, iron, and coal into consumer staples, colonial groceries, building materials, and heavy chemicals:

1. **Three-Class Income Distribution & Regional Demand Geography (`uk_class_incomes_and_shares_1759_1911.yaml`, `uk_city_class_structure_proxies_1801_1911.yaml`):**
   - Harmonising Massie (1759), Colquhoun (1801 & 1812), Baxter (1867), and Bowley (1911) via Lindert & Williamson (1982, 1983) and deflating with Bank of England Millennium `A47` CPI (`1913 = 100`) shows Britain's classic Kuznets-curve arc: **upper-class income share** rose from **24%** (1759) to **35%** (1867, when the top 5% captured ~46% of national income) before easing to **31%** (1911), while real labouring-family income nearly tripled from **£36.8** (1759, 1913 £) to **£115.9** (1911) — with almost all working-class real-income growth concentrated *after* 1820–1850.
   - Across our 9 benchmark cities, **London** (`~5.5–6.0%` upper, `~31–33%` middling, mean family income `~1.4×` GB) and **Bristol** (`~3.5%` upper, `~27%` middling) stood sharply apart from industrial manufacturing towns (**Manchester, Leeds, Birmingham**: `~73–79%` labouring) and heavy-industry/pottery concentrations (**Sheffield, Newcastle, Glasgow, Potteries**: `~78–86%` labouring, with Stoke-on-Trent at `~0.86×` GB mean income).
2. **Per-Head Consumption & the "British Food Puzzle" (`uk_per_capita_consumption_1770_1913.yaml`, `moment_consumption_income_elasticities.yaml`):**
   - Verbatim official Board of Trade Statistical Abstracts (Nos. 17, 37, 49, 62) and Porter (1851) excise returns document extraordinary post-1840 mass-consumption take-offs once tariffs and excises were cut or repealed:
     - **Sugar:** `12.0 lb/head` (1770) → `15.28 lb` (1840 tariff spike, when Porter p. 545 noted the top 20% kept `40 lb/head` while the bottom 80% collapsed to `9.1 lb/head`!) → `62.67 lb` (1875, post-1874 repeal) → `83.10 lb` refined-equiv. (1913).
     - **Tea:** `1.05 lb` legal / `~1.6 lb` incl. smuggled (1770) → `1.37 lb` (1841) → `4.44 lb` (1875) → `6.68 lb` (1913).
     - **Soap:** `3.8 lb` (1770) → `4.84 lb` (1801) → `9.71 lb` (1849, doubling after 1833 duty cut & Leblanc soda) → `18.0 lb` (1913).
     - **Paper:** `1.2 lb` (1770) → `1.92 lb` (1803) → `3.63 lb` (1841) → `7.6 lb` (1861 repeal) → `48.0 lb` (1913, esparto & wood-pulp boom).
     - **Beer:** `~29 gal` (1770 GB) → depressed to `~20–22 gal` (1801–1841) → Victorian real-wage peak **`34.0 gal/head` (1875)** → `27.50 gal` (1913).
   - Engel elasticities (Clark, Huberman & Lindert 1995 *EcHR*; Horrell 1996 *JEH*; Mokyr 1988 *JEH*; Prest 1954) cleanly separate low-elasticity grain/bread (`0.30`) from medium-elasticity staples-in-transition (`tea 0.78`, `soap 0.75`, `tobacco 0.85`, `sugar 0.87`, `meat 0.87`) and luxury/durable manufactures (`woollen cloth 1.25`, `earthenware 1.35`, `glass 1.45`, `paper 1.50`), with commercial beer exhibiting an extreme `3.03` elasticity among the 1790s rural poor (`~0.95` urban aggregate).
3. **1770s Wave-1 Goods Baseline & Fiscal Tax Wedges (`uk_1770s_wave1_goods_prices_and_output.yaml`):**
   - Covers all 18 requested goods/chains (`wool`, `woollen cloth`, `barley`, `malt`, `hops`, `beer`, `salt`, `sulphuric acid`, `soap`, `tallow`, `hides/leather`, `glass`, `earthenware`, `bricks`, `Baltic timber`, `raw/refined sugar`, `tea`, `tobacco`, `linen rags`, `paper`).
   - **Critical Excise/Customs Tax Wedges in the 1770s:** Several goods carried huge fiscal wedges that must be separated from producer costs: Cheshire **salt** was `~14s/ton` ex-works vs. `£6 13s 4d/ton` domestic excise (`~£7.4/ton` duty-paid, rising to `£30/ton` by 1805!); **tea** carried `~119%` duty before Pitt's 1784 Commutation Act (fueling massive smuggling); **Virginia tobacco** traded at `~3.5d/lb` in bond (`>80%` re-exported via Glasgow/London) vs. `16–24d/lb` duty-paid; and **glass** excise kept UK per-head consumption stagnant (`2.23 lb` in 1801 falling to `1.63 lb` in 1833!) until Peel's 1845 repeal.
4. **Bricks & Construction Cycles (`uk_brick_production_and_bricks_per_house_1784_1850.yaml`):**
   - Complete 65-year verbatim England & Wales brick excise series (`1785–1849`) from H. A. Shannon (1934 *Economica*) via NBER Macrohistory / FRED (`A02072GB37000A390NNBR`), capturing the full industrial building cycle from **`463.1m`** (1785) through the **`1,948.8m`** (1825 boom) and **`2,193.8m`** (1847 Railway Mania viaduct/urban peak) surges before repeal in 1850.
   - Paired with dwelling benchmarks: `~16,000` bricks per working-class terraced cottage, `~28,000` national average (`20k–35k` range), `~42,000` middling 3-storey terrace, and `~95,000` large urban townhouse/villa (plus Scotland's `~2.5%` share of GB brick output due to stone construction).
5. **Alkali End-Use Shares & Export Outlet (`uk_alkali_end_use_shares_1820_1885.yaml`):**
   - Solves the "alkali glut" calibration question directly: domestically, **soap (`52% → 35%`)**, **textiles/bleaching (`15% → 28% → 23%`)**, **glass (`26% → 18%`)**, and **paper (`3% → 17%`)** absorbed British Leblanc/Solvay output — **AND overseas exports (especially to the USA)** absorbed **`20%` (1845) → `38%` (1865) → `42%` (1885)** of total UK alkali output (`15k → 85k → 260k → 520k` tons soda-ash equivalent) as soda-ash prices fell from `£20/ton` (1825) to `£4.8/ton` (1885).

---

## 2. Deliverables Summary

| File | Scope | Observations |
|---|---|---:|
| `data/history/series/uk_class_incomes_and_shares_1759_1911.yaml` | National 3-class shares, nominal & real 1913 £ family incomes (1759, 1801, 1812, 1867, 1911) + Broadberry GDP/head (1759–1913) | 88 |
| `data/history/series/uk_city_class_structure_proxies_1801_1911.yaml` | 9 cities (London, Manchester, Birmingham, Sheffield, Newcastle, Leeds, Potteries, Glasgow, Bristol) × 1831/1851/1911 proxies | 108 |
| `data/history/series/uk_per_capita_consumption_1770_1913.yaml` | 10 consumer goods per-head annual consumption (1770–1913; Porter 1851 + BoT SA Nos. 17/37/49/62 + 1907 Census) | 127 |
| `data/history/series/moment_consumption_income_elasticities.yaml` | Engel / income elasticities for all 10 wave-1 goods + bread/grain anchor | 12 |
| `data/history/series/uk_1770s_wave1_goods_prices_and_output.yaml` | 1770s benchmark prices & GB output/imports for all 18 wave-1 goods/chains | 40 |
| `data/history/series/uk_brick_production_and_bricks_per_house_1784_1850.yaml` | Verbatim 1785–1849 Shannon/FRED annual brick-tax series (65 yrs) + 4 bricks-per-house tiers + Scotland ratio | 70 |
| `data/history/series/uk_alkali_end_use_shares_1820_1885.yaml` | Domestic end-use shares (soap/glass/textiles/paper/other = 1.000), export share, total output & soda-ash prices (1825–1885) | 32 |
| **Total** | **7 validated series files** | **477** |

---

## 3. Design Hooks (for Game Design / Economy Calibration — NOT encoded in data)

- **Three-Class Stone-Geary Demand per Town:** Seed each city's demand from `uk_city_class_structure_proxies` × `uk_class_incomes_and_shares` × `moment_consumption_income_elasticities`: London's 38% upper+middling share naturally creates Britain's premier market for glass, earthenware, tea, fine woollens, and refined sugar, while Stoke/Sheffield/Newcastle lean heavily toward beer, coarse woollens, bread, and soap.
- **Excise Repeal Shocks (1825–1874) as Demand Multipliers:** Modelling historical excise cuts/repeals (Salt 1825, Beer 1830, Soap 1833/1853, Paper 1836/1861, Glass 1845, Bricks 1850, Sugar 1845–1874) naturally reproduces the historical 2×–5× jumps in domestic per-head consumption without artificial demand boosts.
- **Solving the Alkali Glut Historically:** Pair domestic soap, glass, textile-bleaching, and esparto-paper buyers with an **export outlet** (~20–42% of UK output from 1845–1885) to prevent domestic overproduction while making US tariff shocks (1890s McKinley/Dingley) and the Solvay ammonia-soda price war (`£8.5 → £4.8/ton`) bite meaningfully.
- **Brick Demand Linked to Town Growth & Railway Works:** Use `~28,000` bricks per new dwelling (scaled by class mix) plus railway/factory civil-works demand to reproduce the 1825 (`1.95bn`) and 1847 (`2.19bn`) brick booms.

---

## 4. Primary & Secondary Bibliography

- Ashworth, W. J. (2003). *Customs and Excise: Trade, Production, and Consumption in England, 1640–1845*. Oxford University Press.
- Bank of England (2017). *A Millennium of Macroeconomic Data for the UK* (v3.1), sheets A18, A21, A38, A47.
- Barker, T. C. (1951). "Lancashire Coal, Cheshire Salt and the Rise of Liverpool." *Trans. Hist. Soc. Lancs & Cheshire*, 103.
- Barker, T. C. (1977). *The Glassmakers: Pilkington, 1826–1976*. Weidenfeld & Nicolson.
- Baxter, R. D. (1868). *National Income: The United Kingdom*. Macmillan.
- Beveridge, W. (1939). *Prices and Wages in England from the Twelfth to the Nineteenth Century*. Longmans.
- Board of Trade (1870, 1890, 1902, 1915). *Statistical Abstract for the United Kingdom*, Nos. 17, 37, 49, 62; *First Census of Production of the United Kingdom (1907)* [Cd. 6320].
- Bowley, A. L. (1919). *The Division of the Product of Industry*; (1920) *The Change in the Distribution of the National Income, 1880–1913*.
- Broadberry, S., Campbell, B. M. S., Klein, A., Overton, M., & van Leeuwen, B. (2015). *British Economic Growth, 1270–1870*. Cambridge University Press.
- Burnett, J. (1986). *A Social History of Housing, 1815–1985*. Methuen.
- Clark, G., Huberman, M., & Lindert, P. H. (1995). "A British Food Puzzle, 1770–1850." *Economic History Review*, 48(2), 215–237.
- Clark, G. (2004). "The Price History of English Agriculture, 1209–1914." *Research in Economic History*, 22, 41–123.
- Clow, A., & Clow, N. L. (1952). *The Chemical Revolution*. Batchworth Press.
- Coleman, D. C. (1958). *The British Paper Industry, 1495–1860*. Clarendon Press.
- Colquhoun, P. (1806). *A Treatise on Indigence*; (1814) *A Treatise on the Wealth, Power, and Resources of the British Empire*.
- Crafts, N. F. R. (1985). *British Economic Growth during the Industrial Revolution*. Clarendon Press.
- Davis, R. (1962). "English Foreign Trade, 1700–1774." *Economic History Review*, 15(2), 285–303.
- Deane, P. (1957). "The Output of the British Woollen Industry in the Eighteenth Century." *Journal of Economic History*, 17(2), 207–223.
- Deerr, N. (1949–50). *The History of Sugar* (2 vols.). Chapman & Hall.
- Haber, L. F. (1958). *The Chemical Industry during the Nineteenth Century*. Clarendon Press.
- Hardie, D. W. F. (1950). *A History of the Chemical Industry in Widnes*. Imperial Chemical Industries.
- Horrell, S. (1996). "Home Demand and British Industrialization." *Journal of Economic History*, 56(3), 561–604.
- Jenkins, D. T., & Ponting, K. G. (1982). *The British Wool Textile Industry, 1770–1914*. Heinemann.
- Lindert, P. H., & Trace, K. (1971). "Yardsticks for Victorian Entrepreneurs." In McCloskey (ed.), *Essays on a Mature Economy: Britain after 1840*, pp. 239–274.
- Lindert, P. H., & Williamson, J. G. (1982). "Revising England's Social Tables 1688–1812." *Explorations in Economic History*, 19(4), 385–408.
- Lindert, P. H., & Williamson, J. G. (1983). "Reinterpreting Britain's Social Tables, 1688–1913." *Explorations in Economic History*, 20(1), 94–109.
- Mathias, P. (1959). *The Brewing Industry in England, 1700–1830*. Cambridge University Press.
- Mitchell, B. R. (1988). *British Historical Statistics*. Cambridge University Press.
- Mokyr, J. (1988). "Is There Still Life in the Pessimist Case? Consumption during the Industrial Revolution, 1790–1850." *Journal of Economic History*, 48(1), 69–92.
- Musson, A. E. (1965). *Enterprise in Soap and Chemicals: Joseph Crosfield & Sons, 1815–1965*. Manchester University Press.
- Nash, R. C. (1982). "The English and Scottish Tobacco Trades in the Seventeenth and Eighteenth Centuries." *Economic History Review*, 35(3), 354–372.
- Oddy, D. J. (1990). "Food, Drink and Nutrition." In Thompson (ed.), *Cambridge Social History of Britain*, vol. 2.
- Parry Lewis, J. (1965). *Building Cycles and Britain's Growth*. Macmillan.
- Perren, R. (1978). *The Meat Trade in Britain, 1840–1914*. Routledge.
- Porter, G. R. (1851). *The Progress of the Nation* (new ed.). John Murray.
- Prest, A. R. (1954). *Consumers' Expenditure in the United Kingdom, 1900–1919*. Cambridge University Press.
- Shannon, H. A. (1934). "Bricks — A Trade Index, 1785–1849." *Economica*, N.S. 1(3), 300–318 (NBER/FRED `A02072GB37000A390NNBR`).
- Tooke, T. (1838). *A History of Prices*, Vol. II, Appendix Tables of Prices. Longman.
- Warren, K. (1980). *Chemical Foundations: The Alkali Industry in Britain to 1926*. Clarendon Press.
- Weatherill, L. (1971). *The Pottery Trade and North Staffordshire, 1660–1760*; (1988) *Consumer Behaviour and Material Culture in Britain*.
- Wilson, C. (1954). *The History of Unilever*, Vol. I. Cassell.
- Wilson, G. B. (1940). *Alcohol and the Nation*. Nicholson & Watson.
