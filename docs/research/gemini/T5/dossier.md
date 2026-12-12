# Task T5 Research Dossier: British City and Town Populations, 1770–1914

*Compiled by the Gemini Research Team for the IR Guild Historical Data Atlas. Machine-readable decennial series for 25 cities and towns (`data/history/series/city_population_<id>.yaml`), national totals (`uk_national_population_1770_1911.yaml`), demographic components (`uk_urban_demographic_components_1851_1911.yaml`), and balanced historiographical debates (`data/history/debates.yaml`) reside in `data/history/`.*

---

## 1. National Scale & Urbanisation Trajectory (1770–1911)

Between 1801 and 1911, the population of **Great Britain** nearly quadrupled from **10,500,956** to **40,831,396** (`uk_national_population_1770_1911.yaml`), verified verbatim from the *Census of England and Wales, 1911: Summary Tables* (Cd. 7929, Tables 1 & 93) and *Census of Scotland, 1911* (Cd. 6097):

| Census Year | England | Wales | England & Wales | Scotland | **Great Britain** |
|---|---:|---:|---:|---:|---:|
| **1771** *(est.)* | ~6,448,000 | — | ~6,950,000 | ~1,380,000 | ~8,330,000 |
| **1801** | 8,350,859 | 541,677 | **8,892,536** | **1,608,420** | **10,500,956** |
| **1811** | 9,553,021 | 611,235 | **10,164,256** | **1,805,864** | **11,970,120** |
| **1821** | 11,281,957 | 718,279 | **12,000,236** | **2,091,521** | **14,091,757** |
| **1831** | 13,090,615 | 806,182 | **13,896,797** | **2,364,386** | **16,261,183** |
| **1841** | 15,002,250 | 911,898 | **15,914,148** | **2,620,184** | **18,534,332** |
| **1851** | 16,921,972 | 1,005,637 | **17,927,609** | **2,888,742** | **20,816,351** |
| **1861** | 18,954,534 | 1,111,690 | **20,066,224** | **3,062,294** | **23,128,518** |
| **1871** | 21,495,219 | 1,217,047 | **22,712,266** | **3,360,018** | **26,072,284** |
| **1881** | 24,614,001 | 1,360,438 | **25,974,439** | **3,735,573** | **29,710,012** |
| **1891** | 27,483,551 | 1,518,974 | **29,002,525** | **4,025,647** | **33,028,172** |
| **1901** | 30,807,310 | 1,720,533 | **32,527,843** | **4,472,103** | **36,999,946** |
| **1911** | 34,038,537 | 2,031,955 | **36,070,492** | **4,760,904** | **40,831,396** |

In **1851**, Britain became the first nation in history where more than half of the population lived in urban areas (Cheshire 1854, p. 26: towns of 20,000+ rose from 23% of Great Britain's population in 1801 to 34% in 1851; by 1911, ~78% of England & Wales lived in urban administrative districts).

---

## 2. Comparative Urban Table (25 Cities & Towns, c. 1770–1911)

All 1861–1911 English & Welsh city figures are transcribed verbatim from **Census of England and Wales, 1911: Summary Tables, Table 14 (pp. 64–65)** on consistent 1911 County Borough boundaries; 1851 figures come from **Census 1901 Summary Tables, Table XIV (pp. 102–103)**; 1801–1831 come from **HC 348 (1831)**; and Glasgow & Edinburgh come verbatim from **Census of Scotland, 1911, Vol. I, Table VI**.

| Place (`city_population_<id>`) | c. 1770s *(est.)* | 1801 | 1831 | 1851 | 1881 | 1911 | Primary Boundary Unit (1861–1911) |
|---|---:|---:|---:|---:|---:|---:|---|
| **London (Admin County)** | ~750,000 | 864,845 | 1,474,069 | 2,363,341 | 3,830,297 | **4,521,685** | Administrative County of London (117 sq mi) |
| **London (Greater London)** | — | *1,096,784* | — | 2,651,939 | 4,766,661 | **7,251,358** | City + Metropolitan Police District (693 sq mi) |
| **Manchester + Salford** | 27,246 *(1773)* | 94,876 | 237,832 | 420,718 | 689,466 | **945,690** | Manchester C.B. (714,333) + Salford C.B. (231,357) |
| **Glasgow** | ~38,000 | 77,385 | 202,426 | 344,986 | 586,816 | **784,496** | Municipal Burgh (rose to 1,008,487 in 1912) |
| **Liverpool** | 34,407 *(1773)* | 79,722 | 189,244 | 396,516 | 634,744 | **746,421** | Liverpool C.B. (1911 boundary) |
| **Birmingham** | ~36,000 *(42.5k 1778)* | 73,670 | 142,251 | 242,260 | 437,650 | **525,833** | April 1911 C.B. (Nov 1911 extension -> 840,202) |
| **Sheffield** | ~26,000 | 45,755 | 91,692 | 135,310 | 296,229 | **454,632** | Sheffield C.B. (6 townships + 1901 ext.) |
| **Leeds** | *17,117 twp (1775)* | 53,162 | 123,393 | 172,270 | 309,119 | **445,550** | Leeds C.B. (stable 11-township liberty) |
| **Bristol** | ~55,000 | 63,645 | 103,886 | 154,032 | 260,357 | **357,048** | Bristol C.B. (1911 boundary) |
| **Edinburgh** | ~58,000 | 82,560 | 161,909 | 160,302* | 228,357 | **320,318** | Municipal Burgh (*excl. Leith from 1851) |
| **Bradford** | ~4,500 | 6,393* | 23,223* | 139,929 | 240,373 | **288,458** | Bradford C.B. (*1801–41 township only) |
| **Kingston upon Hull** | ~15,000 | 34,964 | 49,461 | 87,931 | 165,974 | **277,991** | Kingston upon Hull C.B. |
| **Newcastle upon Tyne** | ~29,000 | 36,963* | 57,937* | 87,784 | 159,808 | **266,603** | Newcastle C.B. (*1801–31 incl. Gateshead) |
| **Nottingham** | ~17,000 | 28,861 | 50,680 | 98,911 | 186,575 | **259,904** | Nottingham C.B. (incl. 1877 extension) |
| **The Potteries (Stoke)** | ~15,000 | 16,414* | 37,220* | 84,027 | 157,886 | **234,534** | Stoke-on-Trent C.B. (Six Towns federated 1910; *1801–41 parish) |
| **Portsmouth** | ~20,000 | 33,226 | 50,389 | 72,126 | 128,579 | **231,141** | Portsmouth C.B. (excl. Gosport) |
| **Leicester** | ~11,000 | 16,953 | 40,512 | 63,487 | 136,593 | **227,222** | Leicester C.B. |
| **Cardiff** | ~1,500 | 1,870 | 6,187 | 20,258 | 82,761 | **182,259** | Cardiff C.B. (97× growth 1801–1911!) |
| **Bolton** | 5,339 *(1773)* | 17,416 | 41,195 | 77,806 | 129,447 | **180,851** | Bolton C.B. (incl. 1898 extension) |
| **Sunderland** | ~14,000 | 12,412* | 17,060* | 64,720 | 116,578 | **151,159** | Sunderland C.B. (*1801–41 parish only) |
| **Oldham** | ~5,000 | 12,024 | 32,381 | 52,820 | 111,343 | **147,483** | Oldham C.B. (stable township boundary) |
| **Norwich** | ~38,000 | 36,832 | 61,116 | 68,713 | 89,525 | **121,478** | Norwich C.B. (slow relative growth) |
| **Preston** | ~6,000 | 11,887 | 33,112 | 70,309 | 96,537 | **117,088** | Preston C.B. |
| **Plymouth** | ~25,000 | 43,194* | 75,534* | 52,922 | 76,502 | **112,030** | Plymouth C.B. (*1801–41 incl. Devonport; 1911 comb. 193,708) |
| **Merthyr Tydfil** | ~2,000 | 7,705 | 22,083 | 46,963 | 49,664 | **80,990** | Merthyr Tydfil Parish / C.B. |
| **Coalbrookdale (Madeley)** | ~3,200 | 4,758 | 5,822 | 8,525 | 9,212 | **8,129** | Madeley Civil Parish (peaked 1871 at 9,475) |

---

## 3. Classic Boundary Traps Documented

1. **London (`city_population_london.yaml`):** Three radically different series must never be conflated:
   - *City of London* (1.1 sq mi): fell **-87%** from `156,859` (1801) to `19,657` (1911) as banks/warehouses displaced residents.
   - *Administrative County of London* (117 sq mi): peaked in 1901 at `4,536,267` and declined slightly to `4,521,685` in 1911 as inner districts shed net migrants (`-553,466` in 1901–11).
   - *Greater London* (693 sq mi, City + Police District): continued booming to **`7,251,358`** in 1911 as Outer Ring suburbs (West Ham `289,030`, Croydon `169,551`, Tottenham `137,418`, Willesden `154,214`) absorbed metropolitan spillover.
2. **Manchester & Salford (`city_population_manchester.yaml`):** Economically a single conurbation across the narrow River Irwell, but administratively two separate County Boroughs. Using Manchester C.B. alone omits 231,357 Salford residents in 1911; our file provides `manchester_and_salford` alongside separate `manchester_cb` and `salford_cb`.
3. **Birmingham 1911 Timing Trap:** The April 1911 Census enumerated Birmingham at `525,833`; just seven months later (9 November 1911), the Greater Birmingham extension annexed Aston Manor (`75,029`), Handsworth (`68,610`), King's Norton (`81,153`), Erdington, and Yardley, lifting Birmingham overnight to `~840,202`.
4. **The Potteries (`city_population_potteries.yaml`):** Six distinct North Staffordshire towns (Hanley, Burslem, Tunstall, Longton, Fenton, Stoke-upon-Trent) were only federated into one County Borough on 31 March 1910.
5. **Glasgow 1912 Extension & Edinburgh/Leith:** Glasgow's 1911 Municipal Burgh (`784,496`) excluded Govan and Partick (annexed 1912 -> `1,008,487`); Edinburgh (`320,318`) excluded Leith (`80,488`) until 1920.

---

## 4. Demographic Components (Births, Deaths, Net Migration)

From `uk_urban_demographic_components_1851_1911.yaml` (official Registrar-General counts in 1901 Table XVII & 1911 Table 25, plus Victorian benchmarks from Cairncross 1949, Lawton 1968, Woods 2000):

- **Mid-Victorian Inflow Phase (1841–1881):** London gained ~`+190,000` net migrants in 1851–61, `+120,000` in 1861–71, and `+108,000` in 1871–81 (~`+1.25 million` net migrants into Greater London across 1841–1911; Cairncross 1949). Liverpool and Manchester relied heavily on net in-migration (especially from Ireland, Wales, and rural Lancashire) because high core urban mortality depressed natural increase—inner Liverpool Parish experienced near-zero or negative natural increase during the 1840s–60s (`~33–40` crude deaths per 1,000).
- **Late-Victorian Suburbanisation & Emigration Shift (1891–1911):**
  - **Inner London County:** `1891–1901` births `1,329,428` − deaths `838,454` = NI `+490,974`, net migration **`-181,746`** (while outer counties Middlesex/Essex/Surrey gained **`+404,606`** net migrants!). By `1901–1911`, Inner London's net migration plunged to **`-553,466`**, turning total County population growth negative (`-14,504`).
  - **Lancashire Registration County:** `1891–1901` births `1,315,276` − deaths `878,859` = NI `+436,417`, net migration **`+40,951`**; by `1901–1911`, births `1,299,454` − deaths `814,692` = NI `+484,762`, net migration flipped to **`-97,191`** during the Edwardian overseas emigration wave (England & Wales national net migration fell from `-68,330` in 1891–1901 to `-502,219` in 1901–1911).

---

## 5. Historiographical Debates & Design Hooks

Both requested debates (`urban_penalty_and_mortality` and `pre_1801_urban_population_estimates`) are recorded with balanced positions in `data/history/debates.yaml`.

### Design Hooks for Simulation Growth & Land Pressure
1. **Three Distinct Urban Growth Archetypes:** (a) *Explosive resource/port booms* (Cardiff `97×`, Bradford `45×`, Merthyr Tydfil `10.5×`, Glasgow `10.1×`, Manchester+Salford `10.0×`, Liverpool `9.4×` from 1801–1911); (b) *Old regional capitals overtaken* (Norwich `3.3×`, Bristol `5.6×`); (c) *Early industrial pioneers peaking and stagnating* (Coalbrookdale/Madeley peaking at `9,475` in 1871 and declining to `8,129` by 1911; Merthyr dipping `-5.6%` in 1871–81 during the wrought-iron-to-steel transition).
2. **Core Hollowing vs. Suburban Spillover:** Modeling city plots should reflect inner-core commercial displacement (City of London `-87%` residential population) and suburban land-pressure spillover once inner districts hit high density after ~1880.
3. **The Urban Penalty Feedback Loop:** Unchecked rapid industrial growth without sanitary investment raises local mortality and slows natural increase (forcing firms to rely on higher-wage in-migration until municipal public-health improvements take hold after the 1870s).
