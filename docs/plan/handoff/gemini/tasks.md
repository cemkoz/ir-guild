# Task Packages

**Status 2026-12-13:** Gemini's usage ran out. Claude Research has taken over the queue in this order: T3b (done in first pass: 37 Era III–IV and new-family methods in `data/history/technologies.yaml`, provenance in `notes`) → T7 (done in first pass: `data/history/acts.yaml`, 82 public Acts; private Act counts and costs series; 3 debates. TODO: annual turnpike, improvement and estate Act counts 1770–1914; Villiers division numbers) → T10 (done in first pass: `moment_regional_price_gaps`, `moment_profit_rates_by_sector`, `moment_firm_size_distribution`, `moment_business_failures`, all with low/high bands. TODO: Silberling/NBER bankruptcy series, blocked by network allowlist) → T8 (done in first pass: see docs/research/claude-takeover/T8-dossier.md) → T11 (done in first pass: peerage, MPs by interest, Old Corruption and franchise, unrest series; 2 debates) → T6 (done in first pass: output benchmarks 1770–1913, supply-shift evidence, demand drivers, international competition 1870–1913; 4 debates) → T4 (done in first pass: docs/research/claude-takeover/T4-supply-chains.md, 6 events, 2 Acts. TODO: input price series for rubber, petroleum, nitrates, copper). **Gemini resumed 2026-12-13: T12–T17 done and merged. Next: T18 (end of this file).**

Do them in priority order. Each task ends with a `HANDOFF.md` (see README §5).

---

## T1. Cotton and the American Civil War dossier (priority 1)

**Why:** this is the game's flagship crisis. Players see it coming over the 1850s, then respond through supply-chain rerouting, stockpiling, speculation and political lobbying.

**Deliverables**
1. **Series** (annual unless noted), 1815–1875:
   - UK raw cotton imports by origin: USA, India, Egypt, Brazil, West Indies, other.
   - Liverpool raw cotton price, by grade: American middling and Surat. Monthly for 1860–1866 if available.
   - UK cotton yarn and piece-goods exports, by volume and value.
   - UK raw cotton stocks held in ports and warehouses, 1858–1866.
   - Lancashire cotton employment and short-time working, 1860–1866, including the numbers on poor relief or relief committees.
   - Spindles and looms in operation, UK, 1830–1875.
2. **Events**, with dates and precursors:
   - the secession crisis;
   - the blockade;
   - Confederate "King Cotton" embargo diplomacy;
   - the Trent Affair;
   - the Emancipation Proclamation;
   - the Lancashire workers' address to Lincoln (1862–63) and his reply;
   - the Laird rams and Alabama affair;
   - the Cotton Supply Association;
   - the Union and Mitchell Relief Fund, and the Public Works (Manufacturing Districts) Act 1863.
3. **Substitution:** how Surat (Indian) cotton differed technically (staple length, required machinery adjustments, waste rates, productivity penalty), and how fast Indian and Egyptian supply responded.
4. **Political map:** which British interests favoured recognition, mediation or neutrality: shipping, Liverpool merchants, mill owners, operatives, the aristocracy, the Cabinet (Palmerston, Russell, Gladstone's 1862 Newcastle speech). Include sources from different historiographical positions.
5. **Debates:** the overproduction thesis versus the blockade thesis for the Famine; how pro-Union Lancashire workers really were (a revisionist literature exists).
6. **Design hooks:** 5–10 ideas for decisions players could face, phrased as historical dilemmas.

---

## T2. Phase 1 economic base data, 1770–1800 (priority 2)

**Why:** this calibrates the MVP supply-chain game.

**Deliverables**
1. **Goods list** (about 20–30): raw materials, intermediates and finished goods for these chains: cotton textiles, wool textiles, iron (pig, bar, wrought), coal, metalware and "toys" (buttons, buckles), cutlery, pottery, beer, grain and bread.
2. **Recipes:** input-output coefficients for each production step, with labour, capital cost and energy source.
3. **Prices** by city where possible (London, Manchester, Birmingham, Liverpool, Sheffield), and otherwise national. Cover key goods, 1770–1800.
4. **Wages:** by occupation and city (spinners, weavers, colliers, labourers, smiths, potters).
5. **Transport:** cost per tonne-km by mode (packhorse, road wagon, canal, coastal shipping), and travel times between the cities above. Include the opening dates of key canals (Bridgewater, Trent and Mersey, Birmingham Canal Navigations, Leeds and Liverpool).
6. **City profiles:** population around 1770, 1801 and 1831; main industries; key institutions (banks, societies, exchanges).

---

## T3. Technology and invention register, 1760–1914 (T3a delivered and merged 2026-12-13; **T3b is now priority 1, before T7 and T10**: the Creative Director's current focus is technology)

**T3b scope now:** every family in Eras III–IV (1850–1914), plus Era I–II families not yet covered (transport, chemicals, farming, communications), with the same `method` coefficients and full `inputs_chain`. Use `docs/research/technology-starter/technologies.starter.json` as the checklist of methods to source or correct. Every L/P value there is a claim to verify.

**T3a (done) (needed now by the game's technology pages):** method lineages with coefficients for the core families, Eras I–II (1770–1850): spinning (hand wheel → jenny → water frame → mule → self-acting mule; throstle; ring from the later eras as a pointer), weaving (handloom → power loom), ironmaking (charcoal → coke smelting; finery → puddling; cold → hot blast), power (water wheel → Newcomen → Watt → high-pressure steam), coal mining (pumping and winding), pottery, and metal trades (forge, rolling and slitting, steam stamping). Use the extended `technologies.yaml` format in schemas.md §4 (`family`, `kind`, `era`, `method` coefficients). **Then T3b:** the rest of the register below.

**Deliverables**
- About 80–100 technologies (including electricity generation and distribution, the telephone, synthetic dyes, the Solvay process, internal-combustion engines, motor cars, pneumatic tyres, oil refining).
- For each, list the **full input chain** (which goods it needs), because the game's difficulty curve is supply-chain depth.
- (Earlier scope:) About 40–60 technologies in the `technologies.yaml` format. Cover textiles, power (water and steam, including Watt, Trevithick and high-pressure steam), iron and steel (puddling, hot blast, Bessemer), transport (canals, rail, steamships), chemicals (bleaching, alkali), and communications (telegraph).
- For each: patent history, diffusion data where it exists, the productivity gain, and contested attributions.
- `debates` entries covering: Allen's high-wage, cheap-energy thesis; Mokyr's "industrial Enlightenment"; and the patent-system debate (did Watt's 1775 extension delay diffusion? Boldrin and Levine versus defenders).

---

## T4. Second Industrial Revolution and foreign competition, 1870–1914 (priority 4)

**Deliverables**
1. **Series:** UK, German and US output of steel, coal, chemicals and electricity, 1870–1913. Export shares of manufactures by country. Tariff levels by country.
2. **Supply chains** for 5 emblematic products of around 1900: a motor car, a telephone set, a synthetic dye, an electric lighting installation, and a steamship. Give stage by stage, with the origin of each input (e.g. Malayan or Congo rubber, US oil, Chilean nitrates).
3. **Events:** the Long Depression, the German tariff of 1879, the McKinley Tariff, the Tariff Reform campaign (Chamberlain, 1903), the Merchandise Marks Act 1887 ("Made in Germany"), the 1910–14 labour unrest, and the Anglo-German naval race.
4. **Debates:** the British "climacteric" and entrepreneurial failure (Landes; Elbaum and Lazonick) versus the defence (McCloskey; Sandberg); and Britain's capital exports versus domestic investment.

---

## T5. City and town populations, 1770–1914 (priority 2: do alongside T2; added 2026-12-12)

**Why:** cities in the game grow over time, and their growth drives demand, labour supply and land pressure. The simulation needs a population path for every city it models, so that hands-off runs track history.

**Deliverables**
1. **Series** `city_population_<id>.yaml`, one per place: decennial census values 1801–1911 (England and Wales, and Scotland), plus the best available estimates for 1770–1800 (e.g. Liverpool's 1773 and Manchester's 1773–74 local counts; Birmingham's 1778 survey; London bills of mortality–based estimates). Mark pre-1801 values `type: estimate` and state the method.
2. **Places:** London, Manchester, Birmingham, Liverpool, Sheffield, Leeds, the Potteries (Stoke and the six towns), Coalbrookdale/Ironbridge (or Madeley parish), Bristol, Glasgow, Newcastle, Bradford, Nottingham, Leicester, Hull, Bolton, Oldham, Preston, Merthyr Tydfil and Norwich. Add others in the top 20 by population in 1801, 1851 or 1911.
3. **Boundary notes:** for every place, state the unit (township, parish, borough, municipal borough, registration district or conurbation) and when the boundary changed. Manchester-with-Salford and "London" (City, the metropolis, the County of London, Greater London) are the classic traps. Where a consistent-boundary series exists (e.g. Law 1967; Robson 1973; Wrigley 2011, *The Early English Censuses*), prefer it, and give both if they differ.
4. **Components where available:** births, deaths and net migration for at least London, Manchester and Liverpool for some decades (Wrigley and Schofield; Registrar General's Annual Reports from 1837).
5. **National totals** for England and Wales and for Scotland, for scale.
6. **Debates:** the urban penalty and urban mortality (Szreter and Mooney versus Woods), and how far pre-1801 urban estimates can be trusted.

---

## T6. Secular supply and demand trends per good, 1770–1914 (priority 3: after T2; added 2026-12-12)

**Why:** each good in the game gets a commodity panel showing its long-run output, consumption and price, and the simulation should reproduce these trends when no one intervenes. Technology-driven supply shifts and income-driven demand shifts need to be separable.

**Deliverables**
1. **Goods:** every good in the T2 list, plus the T3 and T4 goods for later eras (steel, chemicals, oil, rubber, electricity). For each good, give annual series where they exist, and decadal benchmarks otherwise:
   - UK output (quantity);
   - UK consumption (output + imports − exports; per head where population is known);
   - price (nominal; give a deflator series once, e.g. a cost-of-living index with its source);
   - imports and exports where relevant.
2. **Technology-driven supply shifts:** for each good, the dated innovations that shifted its supply curve (link to T3 ids), with evidence of the size of the shift, e.g. the fall in real price or labour hours per unit (Harley; Crafts; Clark; Allen).
3. **Demand drivers:** income elasticities or expenditure shares by class where the literature has them (e.g. Feinstein; Horrell; Clark; Engel-curve studies from household budgets), and any evidence of price elasticities.
4. **Standard references to mine:** Mitchell, *British Historical Statistics* (1988); Deane and Cole, *British Economic Growth 1688–1959* (1967); Feinstein's national-income work; Crafts and Harley's industrial output indices; Broadberry et al., *British Economic Growth 1270–1870* (2015); the Bank of England "A millennium of macroeconomic data" dataset.
5. **Debates:** the Crafts–Harley slow-growth view versus earlier fast-growth accounts (Deane and Cole); and optimists versus pessimists on living standards (Lindert and Williamson; Feinstein; Allen; Humphries).

---

## T7. Register of economically relevant Acts of Parliament, 1770–1914 (priority 2: alongside T2 and T5; added 2026-12-12)

**Why:** in the game, Acts pass at a natural rate, and players can hasten them, block them or propose their own. The passage rate must be calibrated so that hands-off runs reproduce history on average. That needs the full legislative history of each Act, not just the year it passed, plus the volume of private Acts.

**Deliverables**
1. **Public Acts register** `acts.yaml`, about 60–100 entries. Minimum coverage:
   - trade and tariffs: the Corn Laws (1773, 1791, 1804, 1815, 1828 sliding scale, 1842, repeal 1846); the Navigation Acts and their repeal (1849); Huskisson's tariff reforms (1820s); Peel's budgets (1842, 1845); the Cobden–Chevalier Treaty (1860);
   - labour: the Combination Acts (1799, 1800, repeal 1824, 1825 amendment); the Factory Acts (1802, 1819, 1833, 1844, 1847, 1850, 1878); the Mines Act 1842; the Master and Servant Acts and the 1875 labour law reforms; the Trade Union Act 1871;
   - money and banking: the Bank Restriction (1797) and resumption (1819–21); the Country Bankers Act 1826; the Bank Charter Act 1844;
   - company law: the Bubble Act repeal 1825; the Joint Stock Companies Act 1844; the Limited Liability Act 1855; the Joint Stock Companies Act 1856; the Companies Act 1862;
   - franchise and representation: the Reform Acts (1832, 1867, 1884) and the Redistribution Act 1885; the Ballot Act 1872; the Municipal Corporations Act 1835;
   - poor law and social policy: the New Poor Law 1834; the Public Health Acts (1848, 1875);
   - transport and land: the General Enclosure Acts (1801, 1836, 1845); the Railway Regulation Acts (1840, 1844 "Gladstone's Act"); the Railway Clauses Consolidation Act 1845;
   - religion and office: the repeal of the Test and Corporation Acts 1828; Catholic Emancipation 1829 (because it changes who can hold office and sit in Parliament).
2. **For each Act:** id; the date it was first proposed (bill, motion or petition campaign); every failed attempt with its date and the stage it died at (first reading, committee, Commons vote, Lords); the date of passage and of royal assent; the vote margins where recorded; the main sponsors and opponents (people, interests and organisations, e.g. the Anti-Corn Law League, the General Chamber of Manufacturers, the landed interest, the railway interest); the triggering conditions historians cite (prices, crises, unrest, elections); the documented economic effects, with sources; and later amendments or repeal.
3. **Private Act volumes:** annual counts 1770–1914, by type: enclosure, canal and navigation, turnpike, railway, improvement and police, estate, and company or incorporation. Give success rates where available (bills introduced vs Acts passed, e.g. Hoppit's failed-legislation data to 1800; the railway bills of 1844–47). Give the typical cost of obtaining an Act (parliamentary fees, counsel, surveys, compensation) for at least canals, railways and enclosure, by decade.
4. **Lobbying spend:** documented examples of money spent to pass or block legislation, e.g. the Anti-Corn Law League's funds, the railway companies' parliamentary costs, and the cost of borough patronage before 1832.
5. **Debates:** interests versus ideas in Corn Law repeal (Schonhardt-Bailey 2006 versus Howe, Hilton, and Irwin's studies of voting); "Old Corruption" and the unreformed Parliament (Rubinstein; Harling); and whether Parliament was responsive to economic demand (Bogart and Richardson 2011, and Hoppit's patterns of legislation).

---

## T8. Marriage, family and demography of propertied families, 1770–1914 (priority 3: after T2, T5, T7; added 2026-12-12)

**Why:** the game has a marriage market. Marriages move capital (portions, jointures), status, religious networks and the family's **know-how** (sons-in-law with skills can become managers). The matching parameters will be estimated from historical match counts, so we need *tables*, not just anecdotes.

**Deliverables**
1. **Sorting tables (counts):** who married whom, by rank or occupation of the groom, the bride and their fathers (peerage, baronetage and gentry, clergy and professions, merchants and bankers, manufacturers, others), by decade where possible. Sources to mine: Stone and Stone, *An Open Elite?* (1984); Hollingsworth's peerage demography; Thompson (2001); Burke's and Debrett's-based studies; Davidoff and Hall (1987) for middle-class Birmingham and Essex.
2. **Religious endogamy:** marriage-within-denomination rates for Quakers, Unitarians and other Dissenters; Quaker disownment for "marrying out" (rules and the 1859 change); documented intermarrying business dynasties (Darby, Lloyd, Barclay, Gurney, Galton, Wedgwood–Darwin, Rathbone, Greg).
3. **Settlements:** typical portion sizes by rank and decade, jointure-to-portion ratios, pin money; how strict settlement and entail worked and how often estates were resettled (Habakkuk 1994; Bonfield 1983; Spring; English and Saville).
4. **Cross-class and international marriage:** counts of peers and baronets marrying daughters of business families; the American heiresses ("dollar princesses") c. 1870–1914 with counts and the sums involved (Montgomery 1989; MacColl and Wallace).
5. **Sons-in-law in business:** documented cases of sons-in-law becoming partners or managers (e.g. Richard Reynolds at Coalbrookdale), and any systematic evidence on in-law vs hired managers.
6. **Demography by class:** age at first marriage (men and women), age gap, marital fertility, child and adult mortality, share never marrying, remarriage, for the elite and the middle class, 1770–1914 (Wrigley and Schofield 1981; Wrigley et al. 1997; Hollingsworth; Woods; Szreter on fertility decline).
7. **Law:** Marriage Act 1753 (consent), Matrimonial Causes Act 1857, Married Women's Property Acts 1870 and 1882, Deceased Wife's Sister's Marriage Act 1907, and divorce by private Act before 1857 (counts). Add these to the T7 Acts register too.
8. **Debates:** an open elite? (Stone and Stone vs Perkin; Thompson); companionate marriage (Stone 1977 vs Macfarlane, Houlbrooke); separate spheres (Davidoff and Hall vs Vickery 1998 and research on women in business); coverture in practice (Erickson 1993; Staves).

---

## T9. Transport and trade capacity, regional price gaps and trade credit, 1770–1914 (priority 1b: do immediately after T2; added 2026-12-12)

**Why:** the engine calibrates transport and trading constraints so that, with profit-maximising traders in the game, **historical regional price gaps persist**. A hands-off run must roughly reproduce the observed spatial equilibrium. That needs independent data on *capacity* and *price gaps*, not just unit costs (T2 item 5 has unit costs and travel times for 1770–1800; T9 extends to 1914 and adds capacity, gaps and credit).

**Deliverables**
1. **Freight rates by mode and decade, 1770–1914:** packhorse, road wagon and carrier, canal, river navigation, coastal shipping, railway. Give pence per ton-mile (normalised to pence per tonne-km), with tolls and duties separated where possible. Sources to mine: Gerhold (*Road Transport before the Railways*, 1993; "The growth of the London carrying trade"); Bogart on turnpike trusts; Turnbull (*Traffic and Transport: Pickfords*); Hadfield and Duckham for canals; Hawke (*Railways and Economic Growth in England and Wales*, 1970); Bagwell; Armstrong on the coastal trade.
2. **Capacity and volumes:** tonnage carried on major canals (company returns); number of boats and carriers' wagons and services per week on key routes (Gerhold's carrier counts); London coal imports by sea (tons per year); railway goods ton-miles once they exist; port tonnage cleared (Liverpool, London, Bristol, Hull, Glasgow). Also the bottlenecks: lock throughput, seasonal closures (frost, drought), and road capacity before and after turnpikes.
3. **Regional price gaps:** the same good priced in several places at the same time, so the game can target spatial spreads. Priorities:
   - coal: pithead (Newcastle, Wigan, the Black Country) vs London and Manchester delivered prices, with the London coal duties shown separately;
   - wheat and bread: by county or region (Granger and Elliott 1967; the London Gazette returns; Clark's series);
   - pig and bar iron: ironworks vs Birmingham and London;
   - raw cotton: Liverpool vs Manchester;
   - one manufactured good, such as cotton cloth or nails, at production centre vs London.
   Show how the gaps narrowed as canals and then railways opened (the convergence evidence).
4. **Travel and delivery times** by mode and decade for the game's city pairs, extending T2 to 1914.
5. **Trade credit:** typical terms (bills of exchange tenors, e.g. 2–6 months; book credit), discount rates and Bank Rate; country bank note issue; and the **usury laws** (the 5% cap until 1854), which bound interest on loans and shaped credit through bills. Credit crises (1793, 1797, 1825, 1847, 1857, 1866) with failure counts.
6. **Debates:** social savings from railways (Hawke vs Fogel-style counterfactuals); how much canals vs roads integrated markets (Bogart; Turnbull); and whether pre-railway transport was a binding constraint (Gerhold's revisionism).
7. **International trade, light layer (added 2026-12-12 at Engine's request).** The game models foreign markets as abstract ports (America, Europe, India, China) with exogenous trend prices, so it needs only these:
   - **Voyage times, sail vs steam, by decade:** Liverpool–New Orleans, Liverpool–Charleston, Liverpool–New York; London–Hamburg; London–Bombay and London–Canton, via the Cape and then via Suez (from 1869). Give mean and spread (days), with seasonality where known.
   - **Ocean freight and risk:** freight per ton (or cotton freight in d/lb) on the same routes; Lloyd's hull and cargo insurance premia in peace vs war years (e.g. 1790s, 1803–15, 1812–15 Atlantic); loss rates (ships lost as a share of sailings or tonnage).
   - **Price gaps for validation:** New Orleans vs Liverpool middling upland cotton; Surat vs upland in Liverpool (especially 1861–65); British cotton piece goods in Calcutta (or Bombay) vs Manchester.
   - **Export volumes for scaling:** UK cotton piece-goods exports by destination (US, Europe, India, China, other) at decade points, in yards and £.
   - **Exact dates (day where known):** end of the EIC India trade monopoly (Charter Act 1813) and China monopoly (Charter Act 1833, effective 1834); Berlin and Milan Decrees (Continental System, 1806–14); US Embargo Act (1807–09) and Non-Intercourse Act; War of 1812 (dates of war and peace); Union blockade (proclaimed 19 April 1861) to its end; Navigation Acts repeal (1849).
   Put these in `data/history/series/` and `events.yaml` like the rest of T9, with route ids like `liverpool-new_orleans`.

## T10. Calibration moments: profit rates, firm sizes, survival and failures, 1770–1914 (priority 2: after T9; added 2026-12-12)

**Why:** Playtest calibrates the game by simulated method of moments. Bots play, simulated moments are compared to these targets, and a parameter search closes the gap. Every series needs a citation **and an uncertainty band** (`low`/`high` or a stated SE). Flag thin or contested series and give each side's estimate.

**Deliverables**
1. **Profit rates by sector and decade:** cotton spinning, weaving (hand vs power), iron, coal, merchant trade, and banking where available; frontier vs mature sectors. Sources: Allen (2009, "Engels' pause"; the profit share series); Feinstein; Chapman; Honeyman; Brown (1990s firm accounts); Crouzet (*Capital Formation*). Note any gross/net and before/after-interest differences.
2. **Firm-size distribution:** cotton by employment (1833 Factory Commission, 1838 and 1841 factory returns; Gatrell 1977; Lloyd-Jones & Le Roux); iron by furnaces and output per works (Riden; Hyde); coal by colliery output. Give shares by size bin, not just means.
3. **Firm survival and exit:** entry and exit rates where known (Honeyman on Lancashire spinners; Hudson on West Riding wool). Bankruptcy counts by year from the *London Gazette* (Hoppit 1987, *Risk and Failure*, 1700–1800; Duffy; Marriner), especially around 1793, 1797, 1810, 1825–26, 1837–42, 1847, 1857 and 1866.
4. **Regional price gaps by link, good and decade (1770s, 1800s, 1840s):** cross-reference T9 item 3. Same deliverable; give it the uncertainty band here.

Write series under `data/history/series/` with ids prefixed `moment_`. Each observation gives `low` and `high` (in `unit_normalised`), `band_basis` (`range_of_estimates`, `ci90`, `ci95`, `plus_minus_1se`, `author_range` or `judgement`), and optionally `central` (schemas.md §1). Where estimates disagree, use `range_of_estimates` and name each side in `notes`.

## T11. Status, peerage and Old Corruption, 1770–1914 (priority 3: after T7; added 2026-12-12)

**Why:** feeds `docs/research/status-mechanic.md` (status stock, capture actions, Reform levers).

**Deliverables**
1. **Peerage and baronetcy creations per decade**, by the recipient family's origin (land, law, army/navy, commerce, industry). Sources: Cannon (*Aristocratic Century*); Beckett (*The Aristocracy in England*); Thompson; Pumphrey (1959).
2. **Land purchases by new wealth:** the share of estates bought by merchants and manufacturers; examples with dates and acreage. Stone & Stone (*An Open Elite?*) vs F.M.L. Thompson; Rubinstein on wealth-holders.
3. **MPs by interest, 1790–1900:** land, commerce, industry, law, military (Thorne, *History of Parliament*; Judd; Aydelotte for 1841–47).
4. **Old Corruption:** cost of sinecures and pensions over time; the number of pocket/nomination boroughs pre-1832; the electorate before and after 1832, 1867 and 1884 (Rubinstein 1983; Harling 1996; O'Gorman).
5. **Unrest series:** incidents per year for food riots, Luddism, Swing (Hobsbawm & Rudé; Aidt & Franck 2015 data), Chartist petitions and signatures, to calibrate grievance.
6. **Debates:** threat vs voluntary franchise extension (Acemoglu–Robinson vs Lizzeri–Persico); the open vs closed elite (Stone vs Thompson vs Rubinstein); the gentrification thesis (Wiener vs critics).

---

# Batch 2 (added 2026-12-13, after Gemini's limit reset)

**Order:** T12 → T13 → T14 → T15 → T16. Same formats as before (`data/history/series/*.yaml` with `low`/`high`/`band_basis`, `acts.yaml`, `events.yaml`, `debates.yaml`). Branch per task: `gemini/T12` etc. Every value needs a page-level citation.

## T12. Verify Claude's literature-recall data (priority 1)

**Why:** while Gemini was out, Claude Research filled T3b–T11 and several calibration series from memory. Each such value says "(L)" or "literature recall" in `source`/`notes`. Playtest is calibrating the game to these numbers now, so errors propagate.

**Deliverables (in this order):**
1. First `uk_colliery_capital_and_royalties_1790_1913` (capital per annual ton, royalty share), then `moment_profit_rates_by_sector`; then `uk_nominal_wages_by_region_1770_1914`, `uk_cost_of_living_1770_1913` (Feinstein 1998 table values; Feinstein 1991 / Bowley after 1850), `uk_fixed_capital_by_sector_1770_1913`, `uk_colliery_capital_and_royalties_1790_1913`, `uk_establishment_size_1790_1851`, `uk_wage_effects_of_policy_1825_1912`.
2. The T10 moments: `moment_profit_rates_by_sector`, `moment_firm_size_distribution`, `moment_business_failures` (add the Silberling/NBER bankruptcy series we could not reach), `moment_regional_price_gaps`.
3. T3b methods in `data/history/technologies.yaml` whose notes say "claude-T3b" (Eras III–IV).
For each value: replace with the sourced figure (keep the id/breakdown), set `type: observed` where it is, tighten the band if the source allows, and write in `notes` what changed. Do not delete breakdowns; flag any you think are wrong in HANDOFF.md.

## T12b. Playtest's priority additions (do right after T12 item 1)
1. **Cotton yarn and grey cloth prices, annual 1780–1860** (e.g. 40s twist per lb; printing cloth per piece/yard). Sources: Ellison; Harley (1998); Sandberg; Mitchell. Needed to refit supply trends: in-game spinning/weaving returns stay 200–450% because prices fall too little.
2. **Retained share of profits in family firms, 1780–1880** (literature suggests 60–80%). Crouzet, *Capital Formation in the Industrial Revolution*; Pollard; firm histories (McConnel & Kennedy, Greg, Boulton & Watt, Crawshay).
3. **Concentration anchor:** largest firm's share of output or capital in cotton, coal and iron c.1840 and c.1870 (e.g. Dowlais, Cyfarthfa/Crawshay in iron; Lambton, Londonderry in coal; Horrocks, McConnel in cotton), plus top-5 shares where known.

## T12c. Tech thread's priority additions (after T12b)
1. **Named lines** (feeds `data/game/lines.json`): Act year, opening year, authorised and actual capital, length, for Trent & Mersey, Oxford Canal, Grand Junction Canal, Liverpool & Manchester, Grand Junction Railway, London & Birmingham, Birmingham & Derby Junction / North Midland, Sheffield–Manchester (Woodhead), York & North Midland. Plus **railway ordinary dividend rate, annual 1840–1900** (game currently assumes ~8%).
2. **Telegraph and submarine cable opening dates by route** (London–Manchester/Liverpool/Birmingham/Glasgow, Dover–Calais 1851, transatlantic 1858/1866, Bombay 1870, China/Hong Kong 1871, Brazil/Pará 1873-74); feeds `links.json` `telegraphYear`.
3. **Cost of a merchant's correspondent or agency abroad c.1800** at New York, Bombay, Canton, Hamburg, Pará: set-up cost, commission rates (typically 2.5–5%), annual salary/expenses of a resident partner or agent (Chapman, *Merchant Enterprise in Britain*; Checkland; Buck). Game uses £300 + £5/month.
4. Then T12 item 3 (T3b verification). T15 item 1 is now a check only (game gives ~5.0k cars in 1913 vs a 5.7k benchmark).

## T13. Credit panics: 1825, 1847, 1857, 1866 (priority 2)

**Why:** the credit system (country banks, bills, Bank Rate) is in the game; panics are its stress tests.
1. Per panic: bank failures (country banks, London houses, joint-stock) with dates; Bank Rate path by week; bill discounts and Bank of England reserve; suspension of the Bank Charter Act (1847, 1857, 1866); commercial failures per month (Gazette bankruptcies).
2. Mechanism evidence: share of failures among firms with bill exposure vs not; recovery time of output and prices.
3. Overend Gurney (1866): liabilities, contagion list. 1825: Pole, Thornton & Co. and the ~70 country banks that failed.
4. Events + debates: Bagehot's lender of last resort vs moral hazard; Currency vs Banking School.
Extends `uk_credit_crises_bank_failures_1791_1890.yaml` and `uk_bank_rate_and_usury_cap_1770_1914.yaml`.

## T14. Canals, turnpikes and railways as investment projects (priority 3)

**Why:** players can promote these as joint projects that need a private Act and subscribed capital.
1. Annual counts of canal, turnpike and railway Acts 1770–1914 (also fills the T7 TODO).
2. Per mania (canal 1791–94, railway 1836–37 and 1844–47): authorised capital, paid-up capital, mileage authorised vs built, the share of projects abandoned, Act cost (parliamentary fees and legal costs per mile).
3. Returns: canal share dividends and prices (e.g. Ward 1974); railway dividends 1840–1914; construction cost per mile over time.
4. Who subscribed: landed vs commercial vs local share of subscribers (Ward; Reed; Broadbridge).

## T15. Motor cars and late-era inputs, 1896–1914 (priority 3)

**Why:** the game's late frontier. It currently makes about 2,600 cars a year against roughly 5,700 historically (this figure needs checking).
1. UK motor vehicle output per year 1896–1914 (cars, commercial), firms in operation, employment, imports (largely French/US), and prices of a typical car.
2. Inputs: price series 1870–1914 for raw rubber (Pará, plantation), crude petroleum/kerosene in London, Chilean nitrate, copper; plus UK import volumes.
3. Diffusion: cars registered 1904–1914 (Motor Car Act 1903 registrations).
See `docs/research/claude-takeover/T4-supply-chains.md` for context.

## T16. Savings outlets: Consols, land and rents (priority 4)

**Why:** gives a non-industrial alternative return for family wealth. Lower priority (the Creative Director is not designing this yet), but the data is cheap.
1. Consols yield, annual 1770–1914 (Homer & Sylla; Mitchell).
2. Agricultural land price (years' purchase) and rent per acre, 1770–1914 (Clark 2002; Thompson; Offer).
3. Urban ground rents and house rents, if available.

## T17. Historical industrial and commercial dynasties, 1770–1914 (priority: after T16; requested by the Creative Director 2026-12-13)

**Why:** a "rival houses of history" feature: the player's house wealth is benchmarked against the leading real families of each era ("are you keeping up with the Peels in 1810, the Guests in 1850, the Wills in 1900?"). Also calibrates AI houses and the dynasty layer (decline across generations, gentrification, marriage alliances).

**Deliverables**
1. `data/history/dynasties.yaml` (propose a schema in `data/schemas/history/dynasties.schema.json`): one record per family, ~40 families covering cotton (Arkwright, Peel, Strutt, Greg, Horrocks, Fielden, Ashworth), iron/steel/engineering (Darby, Crawshay, Guest, Wilkinson, Boulton, Armstrong, Vickers, Brown), coal (Lambton/Durham, Londonderry, Fitzwilliam), pottery (Wedgwood), brewing (Whitbread, Guinness, Bass, Allsopp), chemicals (Brunner, Mond, Tennant), textiles/thread (Coats, Salt, Lister), consumer goods (Wills, Lever, Cadbury, Rowntree), banking/merchants (Baring, Rothschild, Gurney, Overend, Rathbone, Jardine/Matheson). For each: founder and generations with dates; sector and seat (city); **wealth at peak and at each death of head (probate value, Rubinstein; with year)**; firm capital/output where known; political power (MPs, baronetcies/peerages with year, offices); marriages that mattered; land purchases (acres, year); fate (expanded / gentrified out / failed, with year and cause).
2. Series `uk_leading_family_wealth_by_era`: for each decade 1770–1910, wealth of the 1st, 5th and 10th richest *business* families (probate or estimate, £ current), plus the top landed fortune for comparison (Rubinstein's top wealth-holders; Thompson; Beckett). This is the benchmark table for the in-game comparison.
3. Moments for the dynasty layer: share of founder firms surviving to 3rd generation; share of 2nd/3rd generation heirs who left business for land/politics (Rubinstein; Crouzet *The First Industrialists*; Nicholas 1999 on gentrification); average years from founding to baronetcy/peerage.
Sources: Rubinstein, *Men of Property* (1981) and "British millionaires 1809–1949"; Crouzet (1985); ODNB entries; Thorne/History of Parliament; Chapman on merchant banks; company histories. Bands where estimates differ.

## T18. Demand side and wave-1 goods calibration, 1770–1911 (priority 1 now; requested 2026-12-14 for the goods catalogue)

**Why:** the goods catalogue is being broadened (new goods: beer, sugar, tea, tobacco, soap, glass, earthenware, bricks, paper, alkali, ...). Demand needs class incomes and per-head consumption; supply chains need 1770s prices and outputs. Branch `gemini/T18` (split into T18a/b/c if large). Bands and page citations as before.

1. **Class shares and real incomes** (labouring / middling / upper), benchmark years 1759, 1801, 1867, 1911 at least: share of families and of income, mean income per family. Nation plus, where any evidence exists, London, Manchester, Birmingham, Sheffield, Newcastle, Leeds, the Potteries, Glasgow, Bristol (occupational structure from censuses is acceptable as a proxy; say so). Sources: Massie (1759), Colquhoun (1801/1812), Baxter (1867), Bowley; Lindert & Williamson (1982, 1983) social tables; Broadberry et al. *British Economic Growth 1270–1870* for GDP per head.
2. **Per-head consumption and income elasticities** for beer, sugar, tea, tobacco, soap, earthenware, glass, meat, woollen cloth, paper: annual or benchmark series 1770–1913 (excise-based where possible: Mitchell; Clark, Huberman & Lindert 1995 on the consumption puzzle; Mokyr 1988 on sugar/tea; Horrell 1996 on household budgets) and any Engel/income elasticity estimates (Clark–Huberman–Lindert; Deaton-style budget studies; Crafts).
3. **1770s prices and UK output** for: wool and woollens, barley and malt, hops, beer, salt, sulphuric acid, soap, tallow, hides and leather, glass, earthenware, bricks, Baltic timber, raw and refined sugar, tea, tobacco, rags and paper. Excise returns are the main source for malt, hops, beer, salt, soap, glass, bricks, paper, candles (Mitchell; Ashworth *Customs and Excise* 2003). Plus **bricks per house** and the **brick-tax series 1784–1850** (Shannon 1934 brick production; Mitchell).
4. **Alkali end-use shares** (soap, glass, textiles/bleaching, paper) 1820s–1880s (Warren, *Chemical Foundations*; Hardie; Clow & Clow; Lindert & Trace 1971 on Leblanc).
