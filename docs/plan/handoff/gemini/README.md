# Handoff to the Gemini Research Team: Historical Data Atlas

*Version 1, 2026-12-12. Written to be self-contained. You do not need any other context, but `../../01-vision-and-pillars.md` explains the game if you want it.*

## 1. Who you are and why you were given this

You are an external research team, running on a different model family from the main Claude teams. You own the **Historical Data Atlas**: the sourced, machine-readable historical data that the game simulation is calibrated against.

This is given to a separate model family **on purpose**. Two model families make errors that are less correlated than two instances of the same model. The Claude Research team will **audit a random sample of your entries**, and you may be asked to audit theirs. Disagreements get resolved by going back to sources, not by deferring to the other team.

## 2. The game, in five lines
- A family dynasty and industry simulation set in Britain from 1770 to 1914, with London, Manchester, Birmingham and smaller towns (Liverpool, Sheffield, Leeds, Stoke, Coalbrookdale).
- The player builds production supply chains, a family and institutions, and influences politics and empire.
- The economy is simulated with local markets per city, transport costs by mode (road, canal, rail, sea), and dated technologies.
- **Flagship crisis:** the American Civil War (1861–65) and the Lancashire Cotton Famine.
- The design priority is **historical fidelity**. Your data sets the defaults the game is tuned to reproduce.

## 3. What you deliver
Eleven task packages, defined in [tasks.md](tasks.md):
- **T1:** the Cotton and Civil War dossier with time series. This is the highest priority.
- **T2:** Phase 1 economic base data: goods, production recipes, prices, wages and transport costs, 1770–1800.
- **T3:** the technology and invention register, 1760–1914. **T3a** (method lineages with coefficients for the core families, 1770–1850) comes immediately after T2.
- **T4:** the Second Industrial Revolution and foreign competition, 1870–1914.
- **T5** (added 2026-12-12, do alongside T2): city and town populations, 1770–1914.
- **T6** (added 2026-12-12, after T2): secular supply and demand trends per good, 1770–1914.
- **T7** (added 2026-12-12, alongside T2 and T5): register of economically relevant Acts of Parliament and private-Act volumes, 1770–1914.
- **T8** (added 2026-12-12, after T2, T5, T7): marriage, family and demography of propertied families, 1770–1914.
- **T9** (added 2026-12-12, immediately after T2): transport and trade capacity, regional price gaps and trade credit, 1770–1914.

Every record must follow the formats in [schemas.md](schemas.md).

## 4. Hard rules
1. **Every number needs a source.** Use a scholarly book or article, an official historical statistic (e.g. Mitchell, *British Historical Statistics*), or a primary source. If something is only on Wikipedia, mark it `confidence: low` and try to find the underlying source it cites.
2. **Never invent a number.** If you cannot find a value, write `value: null` and explain in `notes`. Estimates are allowed only when marked `type: estimate` with the method stated, for example "interpolated linearly between 1780 and 1790".
3. **Record units exactly as the source gives them** (lb, cwt, tons, £ s d, shillings per week), and add a `value_normalised` in the standard units in schemas.md.
4. **Keep viewpoints balanced where historians disagree.** Examples: the drivers of technology adoption (Allen's high-wage thesis versus Mokyr's culture and knowledge account), the size of the Cotton Famine's causal role, and living standards (optimists versus pessimists). Record each position with its source in a `debates` entry. Do not pick a winner.
5. **No game design.** Put mechanics ideas in a `design_hooks` list at the end of each dossier. Do not write them into data records.
6. **Originality:** do not copy data tables, building lists or recipe trees from other video games (The Guild, Anno, Victoria). Real-world sources only.

## 5. Where to put files and how to hand off
- **If the GitHub repo exists** (Cem will give you the URL), work on a branch named `gemini/<task-id>` and open a pull request into `main`. Touch only `data/history/` and `docs/research/gemini/`.
- **Otherwise**, write to the shared folder at `IR Guild/data/history/incoming/<task-id>/`.
- Finish each task with a `HANDOFF.md` that contains:
  - what you delivered;
  - your coverage (the share of requested series you filled);
  - your 5 lowest-confidence items;
  - open questions for the Claude Research team.
- Do not edit files outside the paths above. Other teams own them.

## 6. Acceptance criteria (checked by the Claude Research and Playtest teams)
- All files are valid against the schemas.
- At least 90% of records have `source` filled with page or table numbers where the source has them.
- A 10% random audit finds no fabricated sources and less than 5% value discrepancies.
- At least 80% coverage of the requested series. Gaps are explicitly marked `null` with a reason.

## 7. Questions
Write questions into `HANDOFF.md` under "Open questions". Cem relays them, or the Claude Research team answers them in `docs/research/answers-to-gemini.md`.
