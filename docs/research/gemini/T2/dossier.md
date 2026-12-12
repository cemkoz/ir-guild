# Task T2 Research Dossier: Britain's Economic Base, 1770–1800

*Compiled by the Gemini Research Team for the IR Guild Historical Data Atlas. All figures cite primary or standard scholarly sources; machine-readable series reside in `data/history/goods.yaml`, `data/history/recipes.yaml`, `data/history/events.yaml`, and `data/history/series/uk_*_1770_1800.yaml` / `uk_city_populations_1770_1831.yaml`.*

---

## 1. Structural Overview of the 1770–1800 British Economy

Between 1770 and 1800, Britain transitioned from an organic, wood-and-water commercial economy into a coal-and-canal industrial core anchored by five distinct urban poles: **London**, **Manchester**, **Birmingham**, **Liverpool**, and **Sheffield**. Three structural gradients define this era and explain why industrial firms located where they did:

1. **The Energy Gradient (`uk_coal_prices_by_city_1770_1800.yaml`):**
   Canal-connected coalfield cities enjoyed extraordinarily cheap thermal energy—**5s 10d/ton** (`68.9 d/tonne`) in Manchester via the Bridgewater Canal (Aikin 1795, p. 115), **~7s/ton** (`82.7 d/tonne`) in Birmingham after the 1769 Birmingham Canal (Flinn 1984), and **~5s 6d/ton** in Sheffield—while **London** paid **24s–37s/ton** (`289–443 d/tonne`, 3.5–4.5× higher) because Tyne sea-coal bore 350 miles of coastal freight plus heavy Crown and municipal duties.
2. **The Transport Revolution (`uk_transport_costs_by_mode_1770_1800.yaml`, `uk_corridor_freight_rates_1770_1800.yaml`):**
   Moving bulk freight by **packhorse** (~16 d/ton-mile = `9.79 d/tonne-km`) or **turnpike road wagon** (~9.5–10.5 d/ton-mile = `5.8–6.4 d/tonne-km`) restricted heavy industry to waterways. Opening the **Bridgewater (1761/1776)**, **Birmingham (1769)**, **Trent & Mersey (1777)**, and **Leeds & Liverpool (1774+)** canals slashed inland bulk rates by **60–85%** down to **2.5–3.0 d/ton-mile** (`1.53–1.83 d/tonne-km`), while **coastal shipping** moved Newcastle coal and Liverpool/Hull goods for **~0.42 d/ton-mile** (`0.26 d/tonne-km`).
3. **The Wage & Productivity Gradient (`uk_wages_by_occupation_and_city_1770_1800.yaml`, `uk_cotton_and_yarn_prices_1770_1800.yaml`):**
   London led in general unskilled wages (~12s/week in 1770 → 15s/week in 1800; Allen 2001), whereas northern textile towns started lower in 1770 (Manchester men 7s 1d/week, women 5s 4d/week; Arthur Young 1770, Vol. IV, p. 304) before surging rapidly during the 1780s–90s cotton and metal booms (skilled Sheffield cutlers & Wolverhampton hardware men 15s–30s/week in 1796; Eden 1797; Manchester adult male mule spinners ~20s–24s/week; Bowley 1900). Meanwhile, mechanisation collapsed fine **No. 100s mule cotton yarn** from **38s/lb (456d)** in 1786 to **9s 5d/lb (113d)** in 1800 (-75% in 14 years; Mann 1860, p. 95).

---

## 2. Supply Chains, Goods, and Historical Production Recipes

`data/history/goods.yaml` defines **29 goods** across all 9 requested chains (cotton textiles, wool textiles, coal/iron/steel, metalware/"toys", cutlery, pottery, beer, and grain/bread), and `data/history/recipes.yaml` documents **22 sourced input-output recipes**. Key quantitative calibration anchors for Phase 1 simulation mechanics:

| Chain | Key Production Step | Historical Input-Output Coefficient | Primary Source |
|---|---|---|---|
| **Iron** | Cold-blast coke pig iron (`smelt_pig_iron_coke_1785`) | `3.0 t` raw ironstone + `4.5 t` raw coal (`~2.25 t` coke + engine coal) + `0.75 t` limestone → `1.0 t` pig iron | Hyde (1977) Ch. 2–4; Allen (2009) Ch. 9; Scrivenor (1854) |
| **Iron** | Cort puddling & rolling (`refine_bar_iron_puddling_1790`) | `1.35 t` pig iron (`27 cwt`) + `2.5 t` coal → `1.0 t` bar iron | Hyde (1977) Ch. 5; Scrivenor (1854) pp. 119–126 |
| **Steel** | Huntsman crucible steel (`make_crucible_steel_1780`) | `1.05 t` Swedish bar iron + `0.15 t` charcoal + `3.0 t` coke → `1.0 t` cast steel | Barraclough (1984) Vols. 1–2; Ashton (1924) |
| **Cotton** | Spinning (jenny / water frame / mule) | `1.12–1.18 lb` raw cotton → `1.0 lb` yarn (11–15% waste depending on count) | Baines (1835); Fitton & Wadsworth (1958); Allen (2009) Ch. 8 |
| **Cotton** | Handloom calico weaving (`weave_cotton_handloom_1785`) | `5.0 lb` yarn → `28 yards` (~4.5 lb) calico piece (`~5.6 yd/lb`) | Bythell (1969) Ch. 2; Baines (1835) |
| **Pottery** | Staffordshire creamware (`manufacture_earthenware_1785`) | `1.4 t` ball/china clay + `0.35 t` calcined flint + `3.5 t` coal → `1.0 t` packed ware | Weatherill (1971); McKendrick (1970) |
| **Beer** | London porter brewing (`brew_porter_london_1785`) | `0.333 qr` malt (`3 barrels/qr`) + `2.5 lb` hops + `0.05 t` coal → `1 barrel` (36 gal) porter | Mathias (1959) pp. 42, 389–416 |
| **Grain/Bread** | Milling & Assize baking (`mill_wheat_flour_1780`, `bake_bread_london_1780`) | `0.78 qr` wheat → `1 sack` (280 lb) flour → `80` quartern loaves (`4 lb 5.5 oz` each) | Petersen (1995); Assize of Bread Act (1758) & 1815 Report |

### Price Benchmarks Summary (1770–1800)
- **Wheat (`uk_wheat_price_1770_1800.yaml`):** Averaged `45s–52s/quarter` (`540–624 d/qr`, ~2,160–2,496 farthings — confirming Phase 0's placeholder `2,160 farthings` was right on the 1770s order of magnitude!) during peacetime 1770–1794, before spiking to `72s 11d` (1795), `76s 3d` (1796), and `110s 5d` (`1,325d`, 1800 famine crisis; Mann 1860, p. 95).
- **English Pig Iron (`uk_iron_and_metal_prices_1770_1800.yaml`):** `£4.5–£6.75/long ton` (`1,063–1,594 d/tonne`, ~4,250–6,375 farthings/tonne — Phase 0's `5,760 farthings` = `£6/ton` matches 1782–1793 closely!) in 1782–1800 (Tooke 1838, Vol. II, p. 406). Imported Russian bar iron traded at `£12.75–£22.25/ton` in bond plus `56s–75s/ton` customs duty.
- **Raw Cotton (`uk_cotton_and_yarn_prices_1770_1800.yaml`):** West Indies/Surinam cotton traded at `16–32 d/lb` in 1782–1800 (Tooke p. 401); Brazilian Pernambuco at `18–42 d/lb` (1788–1800); American Upland entered in 1793 at `17 d/lb`, rising to `38 d/lb` in 1799 (Mann p. 95).

---

## 3. Transport Costs, Travel Times, and Canal Milestones

### Freight Cost Hierarchy (1770–1800)
| Mode | Typical Cost (Source Unit) | Normalised (`d/tonne-km`) | Typical Load & Speed | Primary Source |
|---|---:|---:|---|---|
| **Packhorse** | ~16 d/ton-mile | `9.79` | 100–150 kg/horse; ~15–20 mi/day | Jackman (1916) Vol. I; Pawson (1977) |
| **Road Wagon (Turnpike)** | 9.5–10.5 d/ton-mile | `5.81–6.42` | 4–6 tons; ~25–30 mi/day (winter +25–33% cost) | Jackman (1916) Vol. II App. 7–8 pp. 724, 729; Bogart (2005) |
| **Canal Narrowboat / Barge** | 2.5–3.0 d/ton-mile | `1.53–1.83` | 20–50 tons/horse; ~20–25 mi/day (fly-boats faster) | Jackman (1916) Vol. II App. 8 pp. 724, 727–729 |
| **River Navigation** | 2.0–2.5 d/ton-mile | `1.22–1.53` | 30–80 tons; downstream ~25% cheaper than upstream | Jackman (1916) Vol. II App. 8 pp. 725–728 (Allnutt / Mavor) |
| **Coastal Shipping** | ~0.42 d/ton-mile | `0.26` | 150–300 tons; ~10–14 days Tyne–London (weather-bound) | Flinn (1984) Vol. 2; Willan (1938) |

### Key Inter-City Corridor Benchmarks (`uk_corridor_freight_rates_1770_1800.yaml`)
- **Liverpool ↔ Manchester (~35 mi):** Road `40s/ton` (`472 d/tonne`, 1.5–2 days) → Mersey & Irwell river `12s/ton` → **Bridgewater Canal (1776) `6s/ton`** (`70.9 d/tonne`, 12–24 hrs).
- **Liverpool ↔ Birmingham (~95 road mi / ~110 canal mi):** Road `£5/ton` (`1,181 d/tonne`, 3.5–4 days) → **Canal (post-1777) `£1 10s/ton`** (`354 d/tonne`, 4–5 days; -70%).
- **Manchester ↔ Birmingham (~85 road mi / ~116 canal mi):** Road `£4/ton` (`945 d/tonne`, 3–3.5 days) → **Canal (post-1777) `£1 10s/ton`** (`354 d/tonne`, 4–5 days; -62.5%).
- **Birmingham ↔ London (~110 road mi / ~143–160 water mi):** Road wagon `£5/ton` (`1,181 d/tonne`, ~4 days) → **Oxford Canal + Thames (1790) `£2 10s 8d/ton`** (`598 d/tonne`, 5–6 days; -49%).
- **Manchester ↔ London (~186 road mi):** Road wagon `~£8/ton` (`~1,890 d/tonne`, 7–8 days; passenger coach 2–3 days in 1760–72) → **Canal (1790s) `~£3 10s/ton`** (`~827 d/tonne`, 5–10 days).
- **Sheffield ↔ London:** River Don Navigation (Tinsley wharf, 1751) to Hull + East Coast coaster `~35s/ton` (`~413 d/tonne`, 10–16 days); urgent high-value cutlery by road wagon `~£6–£7/ton` (5–6 days).

### Key Canal Opening Dates (also in `data/history/events.yaml`)
- **Bridgewater Canal:** Worsley–Manchester opened **17 July 1761**; Runcorn–Manchester extension opened **March 1776** (Act 1759/1762).
- **Birmingham Canal Navigations:** Wednesbury–Birmingham opened **6 November 1769**; Autherley Junction (Staffordshire & Worcestershire Canal) opened **September 1772** (Act Feb 1768).
- **Trent and Mersey (Grand Trunk) Canal:** Act **14 May 1766**; fully completed with Harecastle Tunnel **May 1777**.
- **Leeds and Liverpool Canal:** Act **19 May 1770**; initial sections (Skipton–Bingley & Liverpool–Wigan) opened **1774**; full trans-Pennine completion **October 1816**.

---

## 4. City Profiles (1770–1831)

Population series in `data/history/series/uk_city_populations_1770_1831.yaml` (1801–1831 verbatim from Parliamentary Papers HC 348, 1831; 1773 Manchester & Liverpool verbatim from Aikin 1795; 1770 London, Birmingham, Sheffield from Wrigley 1985 & Chalklin 1974):

| City | c. 1770 / 1773 | 1801 Census | 1831 Census | 1801–31 Growth | Core Industries (1770–1800) | Key Institutions |
|---|---:|---:|---:|---:|---|---|
| **London** (Metropolis) | ~750,000 *(est. 1770)* | **864,845** *(~959k wider)* | **1,474,069** *(1.78m 8-mi)* | +70.4% | Finance, overseas & coastal shipping, porter brewing (Whitbread, Thrale/Barclay Perkins, Truman), silk weaving (Spitalfields), shipbuilding (Thames), luxury trades, printing | **Bank of England** (1694), **Royal Exchange**, **Lloyd's of London** (Coffee House / 1771 committee), **London Stock Exchange** (Jonathan's / 1773), **East India Company**, **Society of Arts** (1754), **Corn Exchange** (Mark Lane, 1750) |
| **Manchester** (with Salford & Suburbs) | **27,246** *(1773 enum.; parish 42,937)* | **94,876** *(twp 70,409)* | **237,832** *(twp 142,026)* | +150.7% | Cotton spinning (jenny, water frame, Crompton mule, Arkwright/steam mills from 1783–90), fustian/calico/muslin handloom weaving, calico printing, textile machine-making, merchant warehousing | **Manchester Exchange** (1729, rebuilt 1806–09), **Manchester Literary and Philosophical Society** (founded 1781), **Byrom, Allen, Sedgwick & Place Bank** (1771), **Heywood Brothers Bank** (1788), **Manchester Commercial Society** (1794) |
| **Birmingham** (with Suburbs) | ~36,000 *(est. 1770)* | **73,670** | **142,251** | +93.1% | Metalware & "toys" (buttons, buckles, snuff-boxes, trinkets), brassfounding, gun-making, japanning, steam engines (Boulton & Watt Soho Manufactory, 1775+), Black Country iron/nails/locks hinterland | **Lunar Society of Birmingham** (c. 1765–1813; Boulton, Watt, Wedgwood, Priestley, Darwin), **Taylor & Lloyds Bank** (1765, ancestor of Lloyds Bank), **Birmingham Assay Office** (1773), **Birmingham Commercial Committee** (1783), **Soho Manufactory** (1765) |
| **Liverpool** (with Toxteth Park) | **34,407** *(1773 enum.)* | **79,722** *(boro 77,653)* | **189,244** *(boro 165,175)* | +137.4% | Atlantic entrepôt trade (raw cotton, sugar, tobacco, timber, salt, transatlantic slave trade until 1807 abolition), wet-dock engineering (Old Dock 1715, Salthouse 1753, George's 1771, King's 1788), shipbuilding, rope-making, sugar refining, pottery | **Liverpool Exchange / Town Hall** (Cotton brokers & West India Association), **Arthur Heywood, Sons & Co. Bank** (1773), **Leyland & Bullins Bank** (1807; earlier Clarke's Bank 1774), **Liverpool Chamber of Commerce** (1774), **Liverpool Corporation Dock Trustees** |
| **Sheffield** (Parish, 6 townships) | ~26,000 *(est. 1770)* | **45,755** *(twp 31,314)* | **91,692** *(twp 59,011)* | +100.4% | Cutlery (table knives, penknives, razors, scissors), edge tools (files, saws, scythes), Sheffield silver-plate (Thomas Boulsover 1743), blister & Huntsman crucible cast steel | **Company of Cutlers in Hallamshire** (incorporated 1624; controlled apprenticeships & trade marks until 1814), **Sheffield Assay Office** (1773), **Roebuck & Shore / Parker, Shore & Co. Bank** (c. 1770–74), **Walkers of Masbrough** (nearby Rotherham ironworks) |

---

## 5. Design Hooks (Historical Calibration Notes for Phase 1–2)

1. **Coalfield vs. Metropolitan Energy Wedge:** London's 3.5–4.5× higher coal price naturally concentrates energy-intensive industries (blast furnaces, puddling forges, pottery kilns, steam spinning) in the Midlands, Lancashire, and Yorkshire, while keeping high-value commercial, brewing (massive local demand), and financial firms in London.
2. **Canal Opening Shocks as Playable Infrastructure Events:** Opening the Bridgewater (1776 Runcorn), Trent & Mersey (1777), and Oxford–Thames (1790) canals cuts inter-city transport costs by 50–75% overnight—shifting competitive advantage from coastal/local workshops to inland industrial regions and creating boom-and-bust shocks for existing road-wagon arbitrageurs.
3. **1786–1800 Yarn Price Collapse & Weaver Windfall:** As mule and water-frame productivity slashed cotton yarn prices by 75% (`38s` → `9s 5d` for 100s mule), weaving became the bottleneck—briefly tripling Lancashire handloom weaver wages (from `7s 1d` in 1770 to `15s–20s+` in the 1790s) before power looms arrived in the 1810s–30s.
4. **Wartime Harvest & Freight Shocks (1793–1800):** The French Revolutionary Wars doubled wheat (`41s 9d` in 1792 → `110s 5d` in 1800), spiked Kent hops (from `55s` to `350s/cwt`), and inflated London sea-coal and Baltic bar-iron prices—creating severe margin squeezes for urban brewers, bakers, and metalworkers who fail to hold buffer stocks or pivot to British puddled bar iron.
5. **Workshop Flexibility vs. Factory Fixed Capital:** Contrast Birmingham/Sheffield low-capital artisan workshops (`£30–£100`, high skilled-labour share, resilient in downturns) against Arkwright water mills (`£4,000`), coke blast furnaces (`£3,000`), and London porter breweries (`£50,000+`, huge fixed capital requiring continuous throughput).
