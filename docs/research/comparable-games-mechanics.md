---
title: How comparable games structure supply chains, markets and dynasties
author: Research team
date: 2026-12-12
status: brief v1
scope: mechanics only (originality guardrail: no names, building lists, tech trees or data are taken from any game)
---

# How comparable games structure supply chains, markets and dynasties

## Question
How do the closest comparable games build (a) production chains, (b) price formation, (c) logistics,
(d) firms and competition, (e) dynasty and succession, and (f) time scale? Where did each fail? What
should IR Guild take, change or avoid in Phases 1–2?

## Definitions used below
- **Recipe**: a map from an input vector x ∈ ℝ₊ⁿ to an output vector y ∈ ℝ₊ᵐ per unit of time, given labour L
  and capital K. A **fixed-ratio** (Leontief) recipe has y = min_i(x_i / a_i) with no substitution.
- **Technique / method**: one of several recipes for the same building slot (e.g. hand, water or steam power).
- **Stock-based price**: price is a function of the physical inventory S in a market. Our Phase 0 rule is
  p = p̄ · (S*/max(S, ε))^η (vision doc, P1).
- **Flow-based price**: price is a function of the *flows* of buy orders B and sell orders A in the
  current period, with no inventory.
- **Needs tier**: a demand class that consumes a fixed basket and "upgrades" when the basket is satisfied.
- **Dynasty currency**: a stock of value that belongs to the family line, not to the character alive now.
- **Cobweb dynamics**: producers set capacity at t from the price at t−k, so supply oscillates around equilibrium.

## Sources and their limits
Primary design sources are developer diaries (Paradox for Victoria 3 and Crusader Kings III; Ubisoft
Blue Byte's Anno Union blog), developer interviews (Soren Johnson on Offworld Trading Company) and the
Patrician III manual. Secondary sources are trade-press reviews (PC Gamer, Worthplaying, GameWatcher)
and aggregated player reviews (GOG, Gamebrain, Steam). **Flags:**
1. Player-forum material is used only for *reception* and *failure modes*, marked "[player]".
2. Some mechanics are described from the research team's direct knowledge of the games, where no
   primary text could be retrieved. These are marked "[play]" and should be treated as unverified.
3. The Game Developer deep dive on Victoria 3's economy (cited in our vision doc) could not be fetched
   from this environment (host not on the network allowlist), so its specific claims are not re-checked here.
4. Perspective balance: sources are mainly developers (who defend their choices) and players (who
   complain). There is almost no academic game-studies literature on these specific mechanics; we found
   none on Guild or Capitalism Lab.

## Findings

### 1. Production chains

| Game | Structure | Substitution | Depth growth | What creates the puzzle |
|---|---|---|---|---|
| Anno 1800 | Fixed-ratio buildings, each needing a workforce of a given tier; e.g. a farm needs 20 workers, a steelworks 200 ([PC Gamer](https://www.pcgamer.com/anno-1800-tips-guide/)). Workforce type is tied to the building category, not interchangeable across tiers ([Anno Union](https://anno-union.com/?p=9807)) | None within a building | Each population tier demands goods from deeper chains | Matching ratios and workforce per island |
| Victoria 3 | Building = slot with several **production-method categories** (base, refining, automation, ownership); one active per category; upgrades carry trade-offs such as needing scarcer inputs ([DD #5](https://forum.paradoxplaza.com/forum/threads/victoria-3-dev-diary-5-production-methods.1480760), [GameWatcher](https://gamewatcher.com/news/victoria-3-dev-diary-5-buildings-production-methods)) | Between methods, chosen by player or owners | Automation methods swap labour for industrial goods, so later methods deepen chains | Relative prices of labour vs inputs |
| Factorio | Fixed recipes with craft times; ratios are worked out by the player or calculators ([player](https://steamcommunity.com/app/427520/discussions/0/412448158158426881)) | None | Research needs ever-deeper "science" intermediates | Throughput bottlenecks, spatial layout |
| Guild 2/3 | Workshops by profession; workshop upgrades add products; hired workers with skills ([Worthplaying](https://worthplaying.com/article/2006/12/3/reviews/38183)) [play] | Few | Shallow, 1–3 stages | Mostly sales and intrigue, not chain design |
| Capitalism Lab | Firms build units (purchase → manufacture → sales/advertising) inside each building; product **quality** and **brand** matter, plus shipping cost and wages ([vendor](https://www.capitalismlab.com/?p=9537), [Wikipedia](https://en.wikipedia.com/wiki/Capitalism_Plus)) | Through quality of inputs | Multi-stage farming → manufacturing → retail | Quality-cost trade-off vs AI rivals |
| Victoria 2 | Raw-resource producers need no inputs; factories built by capitalist pops buy inputs from a world market ([Giant Bomb](https://giantbomb.com/wiki/Games/Victoria_II), [Paradox DD #4](https://forum.paradoxplaza.com/forum/threads/dev-diary-4-the-economic-system-and-why-it-may-seem-a-little-similar.447243/post-10475703)) | None | Tech unlocks factory types | Mostly hands-off for the player |

**Takeaway.** Two families of design exist. *Ratio puzzles* (Anno, Factorio) are fun because the player
sees and fixes a bottleneck, but they have no prices, so they cannot express our central historical
mechanism, adoption by relative prices (Allen 2009). *Method choice* (Victoria 3) does express it,
because a method is adopted when it pays at current prices. IR Guild needs both: method choice for the
history, and visible bottlenecks for the fun.

### 2. Price formation

- **Victoria 3 (flow-based, no stockpiles).** Every good has a base price, "the price it would fetch given
  ideal market conditions"; the market price moves up with excess buy orders and down with excess sell
  orders; a state's orders are scaled by its **market access**, which depends on infrastructure
  ([DD #9](https://forum.paradoxplaza.com/forum/threads/victoria-3-dev-diary-9-national-markets.1484917/),
  [GameWatcher](https://www.gamewatcher.com/victoria-3-dev-diary-9-national-markets-open-economic-model)).
  The community wiki documents a band of 25%–175% of base price; we could not confirm this in the
  diary [play]. Price is therefore p = p̄ · f((B−A)/min(B,A)), bounded, with no memory.
- **Victoria 2 (world market with stockpiles).** Player accounts describe cascades where one country's
  large artisan sector absorbs inputs first and bankrupts others [player:
  [alternatehistory.com](https://www.alternatehistory.com/forum/threads/victoria-ii.160516/page-338)].
  This is the compounding-imbalance failure our vision doc already flags.
- **Patrician III (town stocks, bid-ask spread).** Each town holds stock; buy and sell prices differ, and
  the manual advises keeping a gap of about 10% to avoid shortages; a developer says shortages hit town
  happiness more than price ([Steam thread incl. developer reply](https://steamcommunity.com/app/33570/discussions/0/135507855755812062)).
  A reviewer complains prices do not track local supply (a fish-producing town priced higher than a
  non-producer) [player: [GOG](https://www.gog.com/game/patrician_3)].
- **Offworld Trading Company (price impact).** Buying raises the price, selling lowers it; the whole game
  "zoomed in" on Age of Empires' market building ([PC Gamer](https://www.pcgamer.com/offworld-trading-company-is-an-economic-rts-from-the-designer-of-civ-4),
  [Shacknews](https://www.shacknews.com/article/93533/offworld-trading-company-taking-stock-in-space)).
- **Anno 1800.** No price formation: goods sell to traders at fixed prices and income comes from
  residents ([PC Gamer](https://www.pcgamer.com/anno-1800-tips-guide/)).

**Critiques of the most "economic" model (Victoria 3).** A player critique argues goods behave as
perfect substitutes in pop consumption and that there is no business cycle [player:
[Paradox forum](https://admin-forum.paradoxplaza.com/forum/threads/the-fundamentally-broken-economics-of-victoria-3.1733170/post-30254086)].
A defence holds that the game deliberately takes a historical-materialist view, so a labour-value flavour
is a design choice, not an error [player, secondhand claim of a GDC talk; unverified]. Neither side cites
economists; this debate is under-sourced.

### 3. Logistics
- **Anno**: ships on player-defined trade routes between islands; workforce is per island
  ([Anno Union](https://anno-union.com/?p=9807)). Distance costs time, not money.
- **Patrician**: convoys on automated routes with buy/sell rules per town [play].
- **Victoria 3**: logistics fully abstracted into market access and infrastructure (DD #9 above).
- **Factorio**: logistics *is* the game; player discussion notes robot logistics scale worse than belts
  ([FFF #224 thread](https://forums.factorio.com/viewtopic.php?p=330968)) [player].

### 4. Firms, competition and goals
- **Capitalism Lab**: up to ~30 AI competitors, stock issuance and takeovers; reviewers praise depth and
  aggressive AI but note "no real end goal" and lag with many competitors
  ([Metacritic user review](https://www.metacritic.com/game/capitalism-ii/), [vendor testimonials](https://www.capitalismlab.com/?p=625)) [player].
- **Offworld Trading Company**: no combat; the game ends when one player buys out all of a rival's
  shares (PC Gamer above). Interaction comes from markets, auctions, black market and sabotage.
- **Victoria 3**: private investment by owner pops through an investment pool; players report the pool
  sitting idle ("No potential Private Constructions to invest in") and the construction sector being the
  binding growth constraint ([Steam](https://steamcommunity.com/app/529340/discussions/0/4408544110648460046)) [player].

### 5. Dynasty and succession
- **Guild 2**: you play one character; marriage via courtship (a few gifts and compliments can lead to a
  proposal within a day, but the wedding itself is harder); heirs continue the dynasty; titles, offices,
  bribery, blackmail and assassination; achievements give XP for character feats
  ([Worthplaying](https://worthplaying.com/article/2006/12/3/reviews/38183), [Darkzero](https://darkzero.co.uk/?p=1192)).
  Reception is mixed (audience score ≈65%, 394 reviews), with complaints about bugs, AI pathfinding and UI
  ([Gamebrain](https://gamebrain.co/game/the-guild-2)) [player].
- **Guild 3**: same pillars in real-time 3D; complaints of "soooo much micro management" and rival
  dynasties attacking without consequence; some players value the added automation; ≈62% audience score
  ([GOG](https://gog.com/game/the_guild_3), [Gamebrain](https://gamebrain.co/game/the-guild-3)) [player].
- **Crusader Kings III**: you play the dynasty through its current head. **Renown** is a dynasty-level
  currency that accrues to the dynasty head and buys **legacies**, permanent modifiers for all members,
  in tiers costing about 1,000–5,000 renown; cadet **houses** branch off and their heads can legitimise
  or disinherit ([Prima](https://primagames.com/gaming/crusader-kings-iii-dynasty-legacy-houses-cadet-branches),
  [GameWatcher](https://www.gamewatcher.com/news/crusader-kings-3-dynasty-legacy),
  [PC Gamer](https://www.pcgamer.com/crusader-kings-3-is-taking-the-grand-strategy-series-deeper-into-rpg-territory)).
  The design point: a dynasty currency gives "some permanence in this otherwise very wild world".

### 6. Time scale
Guild runs real time inside rounds, with each round advancing the calendar (the years-per-round
setting is configurable) [play]. Anno and Factorio are continuous real time with no ageing. Paradox
games run daily ticks with speed control, and CK3 handles a lifetime in hours by making most days empty.

## Design hooks for IR Guild (recommendations)

**R1. Keep stockpiles, but fix the Phase 0 instability with two borrowed devices.** (a) Tie target stock
to throughput: S*_{g,c,t} = κ · Q̄_{g,c,t}, where Q̄ is a trailing 12-month average of local consumption
plus outbound shipments and κ ≈ 2–3 months of cover. Thin markets (cutlery in London) then get small S*
*and* small swings in S/S*, which attacks the CV problem in `docs/handoff/latest.md` at its source.
(b) Add a Patrician-style bid-ask spread s (≈5–10%): buy at p(1+s/2), sell at p(1−s/2). This
damps arbitrage ping-pong between two cities when |p_c − p_{c'}| < τ + s. Keep the Victoria-3-style band
(our floor/ceiling factors) only as a safety net, and count clamp hits as a failure metric (already done).

**R2. Model technology as method choice in a slot, not as unlock-and-replace.** A building (mill, forge)
has method categories: *power* (hand / water / steam), *process* (e.g. jenny / water frame / mule), later
*organisation* (partnership / joint-stock). Each method is a recipe. Firms (AI and, by default, the player's
managers) pick the method maximising π = p·y − w·L − Σp_i x_i − r·K at current prices. This is Allen's
relative-price adoption, built directly into the payoff. Patents restrict the method set for non-licensees.
The Red Queen margin m_k(t) = m̄_k(1−F_k)^θ then emerges from prices instead of being imposed.

**R3. Make bottlenecks visible, Factorio-style, but in money.** For every firm the UI should name the
*binding constraint* (input X short in city Y, labour, transport capacity, cash) and its shadow price.
In a Leontief chain with capacities c_j, output is min_j c_j/a_j; reporting arg min and the marginal value
of relaxing it is the whole puzzle loop, without Anno's hidden fixed ratios.

**R4. Demand from household classes with price-responsive budgets, not binary needs tiers.** Anno's
"basket satisfied → upgrade" is legible but has no price elasticity. Use a Stone–Geary / linear
expenditure system per class h: e_{h,g} = p_g γ_{h,g} + β_{h,g}(I_h − Σ_k p_k γ_{h,k}). Subsistence γ
(bread, fuel, cloth) gives Engel's law and lets bread prices squeeze industrial demand, which is the
mechanism behind Corn Law politics (P3). Keep "tiers" only as UI groupings.

**R5. Dynasty: Guild's playable heir plus CK3's dynasty-level capital, minus the murder loop.** Track two
stocks: the *firm's* balance sheet and the *family's* **standing** (connections, reputation, status), the
latter surviving death the way renown does. Marriage is a contract that moves capital and standing
between families, priced by both. Heir traits are partly heritable and partly shaped by education
choices; one trait, *drive vs conservatism*, enters the method-switch decision in R2 as an adoption cost,
so the Buddenbrooks problem and the climacteric debate meet in one parameter. Avoid Guild-style
assassination and harassment loops, which generate most of that series' "no consequences" complaints.
Gate inheritance rules by legal and social form (entail and strict settlement for gentry; partible
inheritance and partnerships dissolving on death for merchants).

**R6. Bound micromanagement with an annual family council.** Monthly economic ticks continue with
speed control, but dynastic decisions (marriages, education, succession planning, major investment)
come up at one annual decision point, plus interrupts for deaths and crises. This answers the Guild 3
complaint directly.

**R7. Give the game an end state.** Capitalism Lab's "no end goal" complaint and OTC's buyout victory
point the same way. Score the dynasty in 1914 (or at scenario end) on wealth, standing and political
influence, with scenario goals in between. For multiplayer, hostile takeover becomes possible only once
the legal forms allow it (joint-stock after 1825/1844, limited liability 1855–56), so the period's
institutions set the rules of competition.

**R8. Let AI investment cycle, but bounded.** Victoria 3's idle investment pool and Victoria 2's
capitalist cascades are two failure modes. Give AI firms adaptive expectations
p^e_t = p^e_{t−1} + λ(p_{t−1} − p^e_{t−1}) and a build lag of 6–18 months. That produces cobweb booms
and busts, which are historical (cotton overbuilding, the 1825 and 1836–37 crises), while λ and the lag
cap their amplitude. Playtest should measure the cycle period and amplitude across seeds.

## Anachronism and originality warnings
- Do not borrow any game's building list, goods list, worker-tier names or tech tree; take goods and
  methods from the Gemini atlas (T2, T3) only.
- Anno's island and needs structure invites "colonies as supply depots"; our empire layer is
  influence-only (vision doc, Tension 1).
- Joint-stock takeovers before 1825 are anachronistic; partnerships dominated 1770–1844.
- "Brand" in the Capitalism Lab sense fits the 1770s for some goods (Wedgwood is the classic case) but
  not for bulk yarn or pig iron. Apply quality and brand only to consumer goods.

## Open debates
1. **Stocks vs flows.** Victoria 3 dropped stockpiles for robustness; Patrician kept them and players
   value trade timing. We keep stocks (vision doc) and rely on R1 for stability. This is a bet; if the
   1,000-seed gate fails after R1, a flow model with a small inventory buffer is the fallback.
2. **Abstraction vs puzzle.** Paradox's abstracted logistics scale to a world; Anno/Factorio's explicit
   logistics are the fun. Our city-node network with carriers is in between, which is right for 5–10
   cities but needs re-checking if the map grows.
3. **Which economics the game embodies.** Players read Victoria 3 as Marxian in its social layer and
   neoclassical in its market layer. IR Guild's P3 ("your economic position creates your political
   interests") is materialist too, while R2 and R4 are marginalist. That mixture is defensible, but it
   is a choice for Cem, not a neutral default.

## Appendix: game-by-game profiles

Each profile: core loop → production → prices and markets → people and dynasty → what players praise →
what players and critics complain about → lesson for IR Guild. "[play]" marks description from the
research team's knowledge of the game where no primary text was retrieved.

### The Guild 2 (4HEAD, 2006) and The Guild 3 (GolemLabs/Purple Lamp, 2022)
- **Core loop.** Play one head of household in a late-medieval town; earn money in a trade, climb titles
  and offices, marry, raise heirs, keep the dynasty alive across generations
  ([MobyGames](https://www.mobygames.com/game/29467), [Worthplaying](https://worthplaying.com/article/2006/12/3/reviews/38183)).
- **Production.** Workshops belong to a profession class; you buy or build them, hire workers, upgrade
  the building to unlock more products, and sell at the town market or your own stall [play]. Chains are
  short (1–3 stages) and inputs are mostly bought locally.
- **Prices.** Town markets hold stock; prices rise as stock falls [play].
- **People and dynasty.** Courtship builds favour toward a marriage; children become playable heirs when
  you die; titles unlock offices; offices are won in council votes and give legal powers (trials, fines);
  rivals can be bribed, blackmailed, sued or assassinated; achievements give XP to spend on character
  talents (Worthplaying; [Darkzero](https://darkzero.co.uk/?p=1192)).
- **Time.** Real time within rounds; each round advances the calendar, so characters age quickly enough
  to see several generations [play].
- **Praise.** Novel mix of business, intrigue and life sim; depth of business and political play
  ([Gamebrain](https://gamebrain.co/game/the-guild-2)) [player].
- **Complaints.** Bugs, AI pathfinding, clunky UI (Guild 2); micromanagement and complex menus, rival
  dynasties attacking without consequence (Guild 3) ([GOG](https://gog.com/game/the_guild_3),
  [Gamebrain](https://gamebrain.co/game/the-guild-3)) [player].
- **Lesson.** The dynasty-as-player idea works and is the hook. The failures are execution: too many
  per-character actions, and intrigue that is cheap to do and cheap to suffer. → R5, R6.

### Anno 1800 (Ubisoft Blue Byte, 2019)
- **Core loop.** Settle islands, house a population that climbs through tiers, satisfy each tier's needs
  with production chains, expand to new islands and a second region for goods that cannot grow at home,
  connect them by ship routes ([GameWatcher review](https://gamewatcher.com/reviews/anno-1800-review/13117)).
- **Production.** Fixed-ratio buildings in a catchment around a warehouse; each building needs a set
  workforce of a specific tier (farm 20, steelworks 200)
  ([PC Gamer](https://www.pcgamer.com/anno-1800-tips-guide/), [Anno Union](https://anno-union.com/?p=9807)).
  Players read output rates and compute building ratios ([Steam](https://steamcommunity.com/app/916440/discussions/0/3824173836663093507)) [player].
- **Prices.** None in the economic sense: income is mainly residents' taxes; goods sell to traders at
  set prices (PC Gamer). You can push a tier's workload up, at the cost of happiness and riots (PC Gamer).
- **People.** No individuals or dynasty; population is a stock per tier per island.
- **Praise.** Legible, satisfying chain-building; visual density that tracks the economy.
- **Complaints** [play]: late-game logistics busywork across many islands; little economic surprise once
  ratios are solved.
- **Lesson.** Make chains legible and visible (ratios, bottlenecks, smoke and density on the map), but
  add prices so the solved puzzle keeps moving. → R3, R4.

### Victoria 3 (Paradox, 2022)
- **Core loop.** Run a country 1836–1936: build buildings, pass laws, manage interest groups, trade and
  fight diplomatic plays ([DD #57](https://www.paradoxinteractive.com/games/victoria-3/news/dev-diary-57-the-journey-so-far)).
- **Production.** Buildings in states, each with production-method groups (base, refining, automation,
  ownership); methods trade labour for inputs or switch outputs
  ([DD #5](https://forum.paradoxplaza.com/forum/threads/victoria-3-dev-diary-5-production-methods.1480760)).
  Buildings need pops as workers; wages must cover workers' needs; owners take profits to reinvest or
  consume (DD #57).
- **Prices.** National markets; flow-based price from buy vs sell orders around a base price; state
  orders scaled by market access from infrastructure; no stockpiles
  ([DD #9](https://forum.paradoxplaza.com/forum/threads/victoria-3-dev-diary-9-national-markets.1484917/)).
- **People.** Pops (aggregates by job, culture, religion, location) with standard of living, politics
  through interest groups ([DD #13](https://forum.paradoxplaza.com/forum/threads/victoria-3-dev-diary-13-standard-of-living.1489327/)).
  No dynasty; characters are interest-group leaders.
- **Praise** [play]: the most serious attempt at a period economy in a game; methods make technology an
  economic choice.
- **Complaints** [player]: construction sector as the single growth lever; idle private investment pool
  ([Steam](https://steamcommunity.com/app/529340/discussions/0/4408544110648460046)); goods act as perfect
  substitutes, no business cycle ([Paradox forum](https://admin-forum.paradoxplaza.com/forum/threads/the-fundamentally-broken-economics-of-victoria-3.1733170/post-30254086)).
- **Lesson.** Take production methods and market access; keep our stocks and let investment cycle.
  → R1, R2, R8.

### Victoria 2 (Paradox, 2010)
- **Production.** Raw-resource producers need no inputs; capitalist pops build factories according to
  profitability; factories buy inputs from a world market and sell output there
  ([Giant Bomb](https://giantbomb.com/wiki/Games/Victoria_II)).
- **Design rationale.** Pops need money so they can be taxed, hence a full economy
  ([DD #4](https://forum.paradoxplaza.com/forum/threads/dev-diary-4-the-economic-system-and-why-it-may-seem-a-little-similar.447243/post-10475703)).
- **Complaints** [player]: early-mover artisans or factories absorb inputs and bankrupt others; a fixed
  money stock ([alternatehistory.com](https://www.alternatehistory.com/forum/threads/victoria-ii.160516/page-338)).
- **Lesson.** A single world stockpile with priority ordering creates winner-take-all cascades; our
  per-city stocks plus R1 avoid that.

### Factorio (Wube, 2020)
- **Core loop.** Mine, craft, automate; research needs ever-deeper intermediates; defend against
  biters. Production is fixed-recipe with craft times; throughput is set by machine counts, belts and
  inserters ([Steam](https://steamcommunity.com/app/427520/discussions/0/2802882333585163765)) [player].
- **Prices.** None.
- **Lesson.** Depth of chain as the difficulty curve is exactly our Red Queen idea; the fun is spotting
  and fixing the bottleneck. Factorio's multiplayer is deterministic lockstep [play], the same scheme as
  our ADR-001.

### Capitalism Lab (Enlight, 2012–)
- **Core loop.** Found a company in a multi-city economy; build farms, factories, retail; compete with up
  to ~30 AI firms; issue shares, take over rivals
  ([vendor](https://www.capitalismlab.com/?p=9537), [Wikipedia](https://en.wikipedia.com/wiki/Capitalism_Plus)).
- **Production.** Each building is a small grid of units (purchasing, manufacturing, sales, advertising,
  training) linked by the player [play]; products have quality and brand, which drive retail demand.
- **Complaints** [player]: no end goal; lag with many competitors
  ([Metacritic](https://www.metacritic.com/game/capitalism-ii/)).
- **Lesson.** Quality and brand are a cheap way to make two firms' outputs differ; unit-grid layouts are
  micromanagement we do not need. End goals matter. → R7.

### Patrician III (Ascaron, 2003)
- **Core loop.** Hanseatic merchant: trade between towns by ship, build production, rise in town and
  league politics [play].
- **Prices.** Town stocks with separate buy and sell prices; the manual advises a ≈10% gap; shortages hit
  happiness more than price ([Steam, incl. developer reply](https://steamcommunity.com/app/33570/discussions/0/135507855755812062)).
- **Complaints** [player]: prices sometimes ignore local supply ([GOG](https://www.gog.com/game/patrician_3)).
- **Lesson.** Closest relative of our market model; the spread is a cheap stabiliser. → R1.

### Offworld Trading Company (Mohawk, 2016)
- **Core loop.** Economic RTS with no combat; produce, buy low, sell high; prices move with each trade;
  win by buying out rivals' shares; interaction via auctions, black market and sabotage
  ([PC Gamer](https://www.pcgamer.com/offworld-trading-company-is-an-economic-rts-from-the-designer-of-civ-4),
  [Shacknews](https://www.shacknews.com/article/93533/offworld-trading-company-taking-stock-in-space)).
- **Lesson.** A pure-economic multiplayer game can work if markets carry the interaction and there is a
  clear win condition. → R7, Phase 7.

### Crusader Kings III (Paradox, 2020)
- **Core loop.** Play a dynasty through its current head across centuries; marriage, inheritance laws
  and traits drive everything.
- **Dynasty.** Renown accrues to the dynasty head and buys legacies (permanent dynasty-wide modifiers,
  ≈1,000–5,000 renown per tier); cadet houses branch off; house heads can legitimise or disinherit
  ([Prima](https://primagames.com/gaming/crusader-kings-iii-dynasty-legacy-houses-cadet-branches),
  [GameWatcher](https://www.gamewatcher.com/news/crusader-kings-3-dynasty-legacy)).
- **Lesson.** A dynasty-level stock that survives death makes succession a setback rather than a reset.
  → R5.
