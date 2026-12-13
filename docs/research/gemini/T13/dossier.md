# T13 Research Dossier: British Credit Panics — 1825, 1847, 1857, and 1866

**Task:** Batch 2 — `T13` (Credit panics: 1825, 1847, 1857, 1866)
**Date:** 2026-12-13
**Author:** Gemini Research Team
**Branch:** `gemini/T13`

---

## 1. Executive Summary & Stress-Test Calibration for the Engine

British credit panics in 1825, 1847, 1857, and 1866 provide four complete historical stress tests for the game's banking, trade-bill, and Bank Rate mechanics. Every quantitative balance-sheet, interest-rate, bankruptcy, and macro-recovery figure below is taken directly from primary Bank of England and Board of Trade records cached and verified in this task:

| Panic | Trigger & Epicentre | Bank / Finance Failures | Peak Bank Rate & Regime | BoE Reserve Trough & Discount Surge | Bank Charter Act 1844 Suspension | Commercial Bankruptcies | Output & Price Recovery |
|---|---|---|---|---|---|---|---|
| **1825** | Latin American bond/mining bubble burst; **Pole, Thornton & Co.** collapsed **13 Dec 1825** (clearing agent for **44** country banks) | **76** English banks (**6** London + **~70** country; 36 in Dec 1825 alone) | **5.0%** (strictly capped by Usury Act → severe quantity rationing) | Bullion fell **£13.86m** (Feb 1824) → **£2.58m** (Feb 1826; **£1.261m** intraday 31 Dec 1825); Other Securities jumped **2.25×** (£5.37m → £12.09m) | Pre-1844 Act (no fiduciary cap; Bank finally lent freely 14–17 Dec + found £1 notes) | Monthly *London Gazette* jumped **6.9×**: `52` (Sep 1825) → **`360`** (Feb 1826 peak) | Real GDP **`-5.34%`** (1826) → **`+7.70%`** (1827, **~12–18 mo**); GRS wholesale prices `-20.2%`; Hayek equities `-61.1%` |
| **1847** | Railway Mania capital calls + 1846 harvest/Irish Famine gold drain + summer 1847 grain crash | **~11** banks (Royal Bank of Liverpool, Knapp & Co. Abingdon, Cockburns Whitehall) + **~£15m** mercantile liabilities | **8.0%** (25 Oct 1847; Apr 1847 private bills hit **10–12%** during quantity rationing) | Banking Dept reserve plunged to **£1.995m** (23 Oct; notes-only **£1.176m**) & **£1.606m** (30 Oct); Discounts peaked **£15.66m** (2 Oct) | **1st suspension** (**25 Oct 1847**, min 8% Bank Rate); statutory fiduciary limit **not breached** | Monthly *Gazette* rose `129` (Jan 1847) → `260` (Nov 1847) → **`286`** (Mar 1848 peak) | Real GDP **`-1.40%`** (1847) → **`+3.03%`** (1848, **~12 mo**); Sauerbeck prices `-26.4%`; Hayek equities `-35.4%` |
| **1857** | US railway bust (Ohio Life 24 Aug 1857) transmitted via Anglo-American bills of exchange | **4** systemic joint-stock banks (Western Bank of Scotland £8.9m, Liverpool Borough Bank £5m, Northumberland & Durham £3m, City of Glasgow temp) + Sanderson & Co. (£5.3m) | **10.0%** (12 Nov 1857; 5 hikes in 5 weeks: 5.5%→6→7→8→9→10%) | Reserve plunged **£6.72m** (5 Sep) → **£1.462m** (11 Nov; intraday **£384k** on 12 Nov); Discounts surged **2.36×** (**£8.97m → £21.19m**) | **2nd suspension** (**12 Nov 1857**, min 10%); **ONLY 19th-c. breach** of fiduciary limit (**+£928k** max excess 20 Nov; Indemnity Act 21 Vict. c. 1) | England & Wales bankrupts **1,520** (£8.22m debts) in 1858 vs **1,054** (£3.65m) in 1859 | Real GDP **`-0.43%`** (1858) → **`+4.30%`** (1859, **~12 mo**); Sauerbeck prices `-15.4%` (10 mo); Acheson equities `-6.3%` (recovered in **7 mo**!) |
| **1866** | **Overend, Gurney & Co. Ltd** suspended **10 May 1866** (**£11.0m** net / **£18.7m** gross liabilities) → **Black Friday (11 May)** | **~12** major banks/finance houses (**~£36m** bank liabilities; ~£50m+ incl. Peto & Betts railway contractors £4m) | **10.0%** held for **96 days** (12 May – 16 Aug 1866); prime bills averaged **9.60%** in Jun | Reserve collapsed **£5.812m** (9 May) → **£1.203m** (16 May) → **£0.860m** (30 May); Discounts more than doubled **£11.53m → £24.070m** | **3rd suspension** (night of **11 May 1866**, min 10%); Bank lent £12.2m in 5 days **without breaching** fiduciary limit | **~8,126** bankruptcies (+ ~5,458 private deeds) in 1866 (*note Bankruptcy Act 1861 structural break*) | 2-year growth recession (**`+1.15%`** 1866, **`+0.57%`** 1867 → **`+3.93%`** 1868, **~24 mo**); Hayek equities `-27.9%`; Sauerbeck prices `-8.0%` |

---

## 2. Weekly Bank of England Anatomy of the 1847, 1857, and 1866 Panics

Extracted directly from **Bank of England, *A Millennium of Macroeconomic Data for the UK* (v3.1, 2017)**, Sheets `D1. Official Interest Rates`, `W1. Issue Department`, and `W2. Banking Department` (recorded in `uk_credit_panics_boe_balance_sheet_1825_1866.yaml` and `uk_bank_rate_and_usury_cap_1770_1914.yaml`):

### Key Weekly Inflection Points
1. **1847 Panic (Aug–Dec 1847):**
   - `1847-08-07`: Bank Rate `5.5%`, Bullion `£8.635m`, Reserve `£4.564m`, Discounts & Advances `£10.957m`.
   - `1847-10-02`: Bank Rate raised to `6.0%`, Discounts peak at **`£15.663m`**, Reserve falls to `£3.853m`.
   - `1847-10-23`: Acute panic week — Reserve drops to **`£1.995m`** (notes-only reserve **`£1.176m`**), Bullion troughs at **`£7.865m`**.
   - **25 Oct 1847:** Treasury letter suspends 1844 Act (min Bank Rate **8.0%**). By `1847-10-30`, Reserve hits its weekly print trough (**`£1.606m`**), then recovers rapidly to **`£8.414m`** by Christmas (`1847-12-25`, Bank Rate cut to `5.0%`).
2. **1857 Panic (Sep 1857–Jan 1858):**
   - `1857-09-05`: Bank Rate `5.5%`, Bullion `£10.836m`, Reserve `£6.719m`, Discounts `£8.969m`.
   - Rapid Bank Rate escalation: `6%` (8 Oct) → `7%` (15 Oct) → `8%` (19 Oct) → `9%` (5 Nov) → **`10%`** (12 Nov).
   - `1857-11-11`: Reserve crashes to **`£1.462m`** (intraday 12 Nov notes-only reserve hit **`£384,114`**), Discounts leap to `£15.947m`.
   - **12 Nov 1857:** Second Treasury suspension letter. By `1857-11-18`, Bullion hits **`£6.080m`** and Notes in Circulation jump to `£21.406m` (breaching statutory fiduciary ceiling by max **`£928,000`** on 20 Nov); Discounts peak at **`£21.185m`** on `1857-11-25` (**2.36×** September level!). By `1858-01-27`, Reserve is rebuilt to **`£10.209m`** and Bank Rate is back down to `5.0%` (`4.0%` next day).
3. **1866 Overend Gurney Panic (Apr–Sep 1866):**
   - `1866-05-02`: Bank Rate `6.0%`, Bullion `£12.712m`, Reserve `£5.636m`, Discounts `£11.087m`.
   - `1866-05-09` (day before Overend fails): Bank Rate `8.0%`, Reserve `£5.812m`, Discounts `£11.530m`.
   - **10–11 May 1866 (Black Friday):** Overend, Gurney suspends; Bank Rate jumps to `9%` (11 May) and **`10%`** (12 May); third Act suspension authorised night of 11 May.
   - `1866-05-16` (first return post-Black Friday): **In a single week**, Reserve collapses **-79%** (`£5.812m → £1.203m`), Discounts **nearly double** (`£11.530m → £21.597m`, +£10.07m), and Notes in Circulation jump **+£3.78m** (`£22.344m → £26.121m`).
   - `1866-05-30`: Reserve hits cycle trough **`£0.860m`** while Discounts & Advances peak at **`£24.070m`** (Total Other Securities `£33.447m`). Because continental markets distrusted sterling, Bank Rate had to remain pinned at **`10%` for 96 consecutive days** until `1866-08-16`!

---

## 3. Mechanism Evidence: Trade-Bill Exposure & Contagion Channels

### A. Official Court of Bankruptcy Cause & Sector Breakdown (1858 vs 1859)
Directly transcribed from **Board of Trade, *Miscellaneous Statistics of the United Kingdom*, Part III (1861), Table No. 17 ("Civil Justice — Courts of Bankruptcy, England and Wales"), p. 121**:

| Metric / Occupational Class | 1858 (Post-1857 Panic Peak) | 1859 (Normalised Post-Panic) | Panic Elasticity (1858 vs 1859) | Interpretation for Game Credit Model |
|---|---:|---:|---:|---|
| Total adjudicated bankrupts (E&W) | **1,520** | 1,054 | **+44.2%** | Total examined debts jumped **+125%** (`£8.22m` vs `£3.65m`) |
| **Manufacturers** (heavy bill drawers/discounters) | **247** | 126 | **+96.0%** | **Highest crisis vulnerability** — nearly doubled when discount market froze |
| **Brokers, Ship & Bill Brokers, Bankers** | **55** (3 bankers + 52 brokers) | 37 (2 + 35) | **+48.6%** | Direct credit-intermediation casualties |
| **Merchants, Agents, Factors, Warehousemen** | **231** | 159 | **+45.3%** | Heavily exposed to international & domestic 2–6 month bills |
| **Tradesmen, Shopkeepers, Dealers** (cash/book credit) | **551** | 467 | **+18.0%** | **3× to 5× lower crisis sensitivity** than bill-dependent manufacturers/merchants |
| **Cause: Interest, Discounts, Accommodation Bills, Suretyship** | **145** (`11.8%` of 1,231; **`15.9%`** in London) | 124 (`14.0%` of 887) | Direct bill-financing cause | Pure financing/accommodation-bill failures |
| **Cause: Reckless Speculations / Excessive Trading** | **457** (`37.1%`) | 295 (`33.3%`) | **+54.9%** | Combined credit/bill/overtrading share = **`48.9%`** of all adjudicated failures |

**Calibration Rule for Engine:** During a credit panic when Bank Rate hits `8%–10%` or bill discounting freezes, firms relying on trade-bill discounting / short-term rolling credit (manufacturers, wholesale merchants, brokers) should experience **`2×–5×` higher exit/failure probability** than cash-funded or book-credit domestic firms!

### B. 1825 Pole, Thornton & Co. Network Contagion
- **Pole, Thornton, Free, Down & Scott** was a premier London private clearing bank holding accounts and correspondent reserves for **44 provincial country banks** (Pressnell 1956, p. 489; Clapham 1944, Vol. II, p. 100; Neal 1998, p. 62).
- After receiving a secret £300,000 Bank of England loan on Monday 5 December 1825, Pole, Thornton nonetheless exhausted its liquid assets and **stopped payment on Tuesday 13 December 1825**.
- Five more London banks immediately followed (Williams, Burgess & Co.; Everett, Walker & Co.; Sikes, Snaith & Co.; Wentworth, Chaloner & Rishworth; Stirling & Hodsoll), severing country-bank correspondent liquidity and triggering **~70 country bank failures** (36 in December 1825 alone).
- Because the **Usury Act (12 Anne st. 2 c. 16)** capped Bank Rate at **5%**, the Bank of England could not ration credit by price; initial quantity rationing brought Britain "within twenty-four hours of a state of barter" (Huskisson / Bagehot) before the Bank reversed course on 14–17 December and lent aggressively on all sound bills and Exchequer stock.

### C. 1866 Overend, Gurney & Co. Liabilities & Contagion List
- **Overend, Gurney & Co. Ltd** ("the bankers' bank" of Lombard Street) converted to limited liability in July 1865 while concealing ~£4.2m of bad/illiquid loans to shipping lines, ironworks (Millwall Iron Works), and railway contractors.
- On **9 May 1866**, the Bank of England inspected its books, judged it insolvent, and refused a bailout; Overend suspended at 3:30 pm on **10 May 1866** with **~£11.0m net creditor liabilities** (**£18.7m gross** including re-discounted bills and endorsements; King 1936, pp. 242–255; Turner 2014, pp. 81–86).
- **Major 1866 Contagion Casualties:**
  1. *Precursor:* Barned's Banking Co. (Liverpool, 18 Apr, £3.5m liabilities)
  2. *Black Friday (11 May):* **English Joint Stock Bank**, **Imperial Mercantile Credit Association**, **Peto & Betts** (giant railway contractors, £4m liabilities)
  3. *Mid–Late May:* **Consolidated Discount Co.**, **Bank of London** (22 May), **Consolidated Bank** (28 May — felled by attempting to absorb Bank of London; reopened June), **European Bank**, **Hallett, Ommanney & Co.**, **Puget, Bainbridge & Co.**
  4. *June overseas contagion:* **Agra & Masterman's Bank** (6 June, £15m deposits/acceptances — major Anglo-Indian exchange bank), **Commercial Bank Corporation of India & the East**, **New Zealand Banking Corporation**.

---

## 4. Events & Historiographical Debates Added

- **`data/history/events.yaml` (+4 events):** `panic_1825_pole_thornton`, `panic_1847_railway_and_grain`, `panic_1857_atlantic_credit_crisis`, and `panic_1866_overend_gurney`.
- **`data/history/debates.yaml` (+2 debates):**
  1. `bagehot_lender_of_last_resort_vs_moral_hazard` (Bagehot 1873 / Thornton 1802 / Flandreau & Ugolini vs Thomson Hankey 1867 moral-hazard critique vs Clapham/Turner 1890 Baring syndicate synthesis).
  2. `currency_school_vs_banking_school` (Lord Overstone, Torrens, Norman & Peel's Bank Charter Act 1844 rigid gold-backing rule vs Thomas Tooke, John Fullarton & James Wilson's endogenous-credit / Law-of-Reflux Banking School).

---

## 5. Known Gaps & Caveats
1. **Monthly *London Gazette* bankruptcies post-1852:** Silberling's NBER series (`M09042GBM155NNBR`) ends in Dec 1852. For 1857–1866 we provide the exact official annual Judicial Bankruptcy returns (1858–1859 from Board of Trade *Miscellaneous Statistics* Part III p. 121) and Lester (1995) annual benchmarks (`1857`, `1866`), explicitly flagging the **Bankruptcy Act 1861** structural break (which admitted non-traders and voluntary debtor petitions, lifting annual England & Wales totals from ~1,500 to ~8,100).
2. **Pre-1844 weekly BoE returns:** Weekly Issue/Banking Department returns began only under the Bank Charter Act 1844 (7 Sept 1844). For the 1825 panic we therefore use BoE Millennium Sheet `A23` annual February balance sheets plus the exact 31 Dec 1825 bullion trough (`£1.261m`) and Sheet `M9` monthly Overend Gurney 3-month prime bill rates.
