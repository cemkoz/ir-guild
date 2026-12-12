# 01 — Vision and Pillars

*Working codename: **IR Guild**. Status: draft for Cem's review, 2026-12-12.*

## One-sentence pitch

You found a family firm in 1770s Britain and steer it, and the dynasty after you, to 1914: you build supply chains across Birmingham, Manchester, London and the towns between, and you turn wealth into marriages, institutions and political power that shape how far reform goes and what the Empire becomes.

## Originality guardrail

We borrow **genre mechanics**: production chains, dynasties, and markets that respond to what you do. We do not borrow names, characters, art, UI layouts, building lists or progression trees from The Guild or Anno. Every building, good and event comes from the historical record, through the research team's briefs. That is also the thing that sets this game apart.

## Defining terms

- **Agent of play**: the entity the player controls. Here that is a *family* (a household, then a dynasty) and the *firms and institutions* it owns or sits in. The player is **not** a nation. This is the most consequential design choice in the document (see Tension 1).
- **Supply chain**: a directed graph G = (V, E). Nodes V are production sites, each with a recipe r: inputs → outputs at a rate set by labour, capital and technology. Edges E are transport links, each with a cost per unit and a lag that depend on the mode (road, canal, rail, sea).
- **Market**: a place where goods change hands at a price. Each town keeps its own stock of each good, and the price responds to that stock (see the model below).
- **Institution**: an organisation that outlives any one person. Examples: a bank, a joint-stock company, a learned society, a borough seat, a newspaper, a friendly society, a union.
- **Faction**: a political coalition with its own preferences. Examples: landed aristocracy, commercial and industrial bourgeoisie, radicals and working-class movements, and the Crown and Church establishment.

## The five pillars

### P1. Supply chains as economic geography (MVP core)
Each city has its historical comparative advantage:
- **Manchester**: cotton, finishing and warehousing.
- **Birmingham**: metal trades, the "toy trade", buttons, guns.
- **London**: finance, port, luxury demand, government.
- Candidate small towns (research to confirm): **Sheffield** (cutlery and crucible steel), **Leeds** (wool), **Coalbrookdale and Ironbridge** (iron), **Stoke** (pottery), **Liverpool** (port, cotton imports).

Transport is the binding constraint. Canals (from 1761, Bridgewater) and then rail (from 1830, Liverpool and Manchester Railway) change which chains are profitable. That geography is the game.

**Minimal market model** (a deliberately simple starting point; Playtest will tune it):

  p_{g,c,t} = p̄_g · (S*_{g,c} / max(S_{g,c,t}, ε))^η

Here g is the good, c the city and t the tick. S is the stock, S* the target stock, p̄_g the reference price, and η > 0 the price flexibility. Goods move between cities when the price gap exceeds the transport cost τ_{c→c'}. This gives a spatial-equilibrium flavour without a full general-equilibrium solver.

Why we keep stockpiles: Victoria 3 dropped them for robustness ([Game Developer deep dive](https://www.gamedeveloper.com/design/deep-dive-modeling-the-global-economy-in-victoria-3)). For a Guild-like game, warehouses and the timing of physical goods are part of the fun. We keep stockpiles, and we test for the failure mode Victoria 3 warned about, compounding imbalance over many ticks, with 100-year headless runs (see 04).

### P2. Family and institution building
A household with members who age, marry, inherit, quarrel and specialise: engineer, MP, banker, cleric, officer. Marriage is a contract that moves capital and connections. Firms change legal form over the period:
- partnership with unlimited liability;
- joint-stock company (restricted until the Bubble Act was repealed in 1825; general incorporation in 1844);
- limited liability (1855–56).

You can found institutions or buy into them: country banks, Lunar-Society-style philosophical clubs, Mechanics' Institutes, newspapers. The design point is that **institutions are a technology for getting past the mortality of the family**. That is the real arc of the period, from family capitalism to corporate capitalism.

### P3. Politics of class: reform, revolution, reaction
Parliament before 1832 has rotten and pocket boroughs that you can *buy*. Key fights along the timeline:
- Combination Acts (1799, repealed 1824);
- Corn Laws (1815, repealed 1846);
- Reform Act (1832);
- Factory Act (1833);
- New Poor Law (1834);
- Chartism (1838–48).

Factions have preferences over tariffs, the franchise, labour law and empire. Your interests are material: a mill owner wants cheap bread so that wages can be low, which puts you against the landed interest. So **your economic position creates your political interests**. That makes it a playable form of historical materialism, and it is also open to critique from inside the game: the player can act against their class interest and see what happens.

Revolution is a real tail risk, not a scripted event. If the franchise stays narrow, bread prices are high and repression rises, the hazard rate of unrest goes up. (Research should look at Peterloo in 1819, the Swing Riots in 1830, and 1848 on the Continent as the counterfactual.)

### P4. Technology as historically grounded diffusion
Inventions are not tech-tree unlocks. Each one has a date and an inventor, and it may come with a **patent** that slows diffusion. Watt's patent was extended in 1775 and ran to 1800, and it arguably held back the adoption of high-pressure steam. Adoption is **endogenous**: firms adopt a technique when it pays at current relative prices. This builds Allen's "high-wage, cheap-coal" explanation into the payoff function (Allen, *The British Industrial Revolution in Global Perspective*, 2009). Mokyr's competing account stresses culture and "useful knowledge" (*The Enlightened Economy*, 2009). The game can represent that through institutions such as learned societies, which raise the rate of invention. Players can **sponsor** inventors and pull inventions earlier, or later if they suppress or monopolise them. The timeline is open (see the counterfactuals section).

### P5. Empire and the international layer
You never control Britain. You influence it through lobbying, East India Company stock, shipping interests, newspapers and seats in Parliament. Exogenous shocks with endogenous responses include:
- the Revolutionary and Napoleonic Wars and the Continental System (1806);
- the American War of 1812;
- abolition (1807 trade, 1833 slavery);
- raw cotton dependence on the American South, and the Cotton Famine of 1861–65;
- the opium trade and the Opium Wars (1839–42);
- the move to free trade.

This layer is where the moral texture of the period lives: Manchester's prosperity rested on slave-grown cotton. We should **model that honestly, not hide it**. Treat this as a design-ethics decision for Cem.

## Starting backgrounds (confirmed by Cem, 2026-12-12)

The family is the unit of agency, and the player picks a starting **portfolio**. The two starts differ in assets *and* in their political interests at the start, so they pull toward different coalitions.

| | **Landed gentry** | **Merchant / manufacturer** |
|---|---|---|
| Assets | Estate land, tenant rents, **mineral rights (coal and iron under the estate)**, timber, sometimes a pocket borough | Cash, a workshop or counting-house, trade credit, warehouse, correspondents in ports |
| Constraints | Asset-rich, cash-poor, entailed land (hard to sell), social stigma against "trade" | No status. Often a Dissenter, so barred from office until the Test and Corporation Acts were repealed in 1828. No vote before 1832 unless they own the right property |
| Natural plays | Mining, canal promotion (the Duke of Bridgewater model), agricultural improvement, borough patronage, renting land to industry | Mills and workshops, trade, banking, learned societies, radical and liberal politics |
| Political default | Protection (Corn Laws), a narrow franchise | Free trade, reform |

The two meet through **marriage**: gentry status for bourgeois cash. That is historically central and gives the dynasty layer its core trade-off. A possible third, harder start: **artisan or inventor** (skill and a patent idea, little capital). The backgrounds are design levers. Playtest checks that neither strictly dominates.

## Flagship crisis: the American Civil War and the Cotton Famine (confirmed by Cem)

This is a titanic, foreseeable shock that players prepare for over a decade.
- **Build-up (1850s):** raw cotton carries an *origin* attribute from Phase 1. Lancashire's dependence on US slave-grown cotton is very high (commonly cited as around three-quarters of imports around 1860; Research to verify). Signals escalate: Kansas, John Brown, the 1860 election, secession.
- **Shock (1861–65):** the Union blockade plus Southern "King Cotton" embargo diplomacy cause a price spike and mill closures across Lancashire. Unemployment and distress follow, which feeds the politics layer.
- **Player levers:**
  - Supply-chain responses: stockpile ahead of the shock, re-tool for **Indian Surat cotton** (short staple, needs machinery changes, lower quality), and source from Egypt or Brazil.
  - Speculation: blockade-running ventures, shipbuilding. Liverpool built Confederate raiders.
  - Policy: lobby for recognition of the Confederacy or mediation, or for neutrality and the Union.
  - Domestic: relief for unemployed operatives (cotton workers' pro-Union sentiment is a real faction pressure).
- **Moral texture:** profit and politics pull against abolitionist opinion and your own workforce. This is not hidden. It is the decision.
- A **"1855 scenario start"** doubles as a test harness for this arc.

## Timeline: 1770–1914 (decided by Cem, 2026-12-12)

The game covers four eras. Each one is defined by its **frontier technologies** and by how long and fragile supply chains are.

| Era | Years | Frontier | Typical supply-chain depth | Shocks |
|---|---|---|---|---|
| I. Water and canal | 1770–1815 | Water frame, mule, Watt engine, puddling, canals | 2–3 stages, local or regional | Revolutionary and Napoleonic Wars (war demand, Continental System), 1807 slave-trade abolition |
| II. Steam and rail | 1815–1850 | High-pressure steam, power loom, railways, hot blast | 3–4 stages, national | Post-war slump, Peterloo, the 1832 Reform Act, Corn Law repeal, Chartism, 1847 crisis |
| III. Iron, ships and the world market | 1850–1880 | Bessemer steel, steamships, telegraph, Suez (1869) | 4–6 stages, global raw materials | **American Civil War and Cotton Famine**, 1866 Overend Gurney crash, the Long Depression begins in 1873 |
| IV. Second Industrial Revolution | 1880–1914 | Electricity, synthetic dyes and chemicals, the telephone (1876), the internal-combustion car (1886), oil, rubber | 6–10 stages, global, with foreign competitors | **German and US industrial rivalry**, tariffs (Germany 1879, US McKinley 1890), the Tariff Reform debate, 1913 labour unrest, the road to 1914 |

### The difficulty curve: the Red Queen of the frontier (Cem's core design)
Profit has to come from adapting to frontier technology. Formally, let F_k(t) ∈ [0,1] be the share of producers who have adopted technique k (diffusion is roughly logistic). The margin from using k decays as it spreads:

  m_k(t) = m̄_k · (1 − F_k(t))^θ,  with θ > 0.

So **rents exist only near the frontier** (Schumpeterian creative destruction). Meanwhile, frontier techniques need deeper chains. Supply-chain depth grows from about 2 stages (raw cotton to yarn) to about 10 (rubber, steel, oil, electrics, assembly, then a car), and each extra stage adds failure points and working-capital needs. Difficulty therefore rises **endogenously**, with no scripted difficulty settings. That is mechanically honest, and it reflects real British history: the "climacteric" debate is about whether Britain's early leaders were too slow to retool for the Second Industrial Revolution (Research to source both sides: e.g. McCloskey's defence of the late-Victorian entrepreneur versus the failure thesis of Landes and Elbaum–Lazonick). **Your family can relive Britain's relative decline, or beat it.**

**Pushback:** inheritance is the natural brake here. A grandson who inherits a cotton empire is the classic Buddenbrooks problem. Family traits like conservatism versus drive should affect how willing the firm is to retool. The dynasty layer and the tech curve should **interact**, not run in parallel.

## Counterfactuals: fully open (decided by Cem, 2026-12-12)

No outcome is scripted. Wars, Acts, revolutions and inventions all come from simulated mechanisms: faction power, public opinion, prices, the state of knowledge.

**How it stays "historical":** we calibrate the **mechanisms** so that, *with no player intervention*, the distribution of outcomes over many seeds is centred on what actually happened. Corn Law repeal should land around 1846 with a credible spread. Playtest checks this as a standing regression ("history baseline" runs). The player's actions then push the world off that baseline, as far as they can manage.

**Costs to be honest about:**
1. Open counterfactuals multiply the content needed. For example, what happens if Britain recognises the Confederacy, or never repeals the Corn Laws? Each branch needs mechanisms, not just text.
2. Very late events (the 1914 war, Irish Home Rule) depend on 140 years of path. The world can drift far from history, so late-era content must be generated from the state of the world, not authored for specific dates.
3. Mechanisms for exogenous foreign events (the French Revolution, the US Civil War) need a lightweight model of foreign countries. Otherwise "open" means "Britain-only open". Proposal: foreign powers get simple state machines with hazard rates that British policy can influence. The game does not simulate their full domestic politics.

## Tensions I'd push back on

1. **Scope: this is three games.** Guild (dynasty RPG), Anno (logistics city-builder) and Victoria (political and economic grand strategy) each took studios years. The fix is one unit of agency, *the family*, with everything else reached through it. Empire and politics then become *influence mechanics* (lobbying, voting, owning shares), not separate control layers. If you want to *run* the Empire, that is a different game.
2. **History versus agency.** *Decided: fully open to counterfactuals* (see the section above). What's left is how to make an open game still feel historical. The answer there is to calibrate mechanisms rather than script outcomes.
3. **Time scale.** A dynasty needs decades. A supply-chain game needs minute-to-minute decisions. Guild resolves this with ~1 year per round. I'd suggest **1 season per tick group and 1 in-game year ≈ 8–12 real minutes**, so a 1770–1914 campaign (144 years, about 5–6 generations) would take ~20–30 hours. That is too long for one sitting. Hence **scenario starts in 1770, 1815, 1855 and 1880**, with time speeding up during quiet years. These are guesses, and Playtest will tune them.
4. **Historical accuracy versus fun.** Real 1780s cotton margins were huge, then collapsed. If we model that faithfully, early play is trivially easy and late play is grim. That may be correct and interesting, but we should decide on purpose.

## Non-goals (for now)
- Rendering individual workers, and combat.
- Free-roaming character control.
- A world map beyond Britain plus abstract "overseas markets".
