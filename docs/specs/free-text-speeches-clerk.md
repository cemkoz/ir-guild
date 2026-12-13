# Free-text speeches in single-player (the clerk) — client spec

**Owner of the change:** client/UI (`client/scripts/DebateOverlay.cs`). The sim and network sides are done (ADR-011 addendum: the clerk).
**Status:** a test case (Cem, 2026-12-13: "keep the free-text for now but without a claude API link"). If it plays well it may be extended.

## Goal
Let a player write their Great Debate speech in their own words in single-player too, as they already can online. A
deterministic clerk (`IRGuild.Sim.Politics.SpeechClerk`) turns the text into the same closed-list labels the menus produce
(factions addressed, lines of argument, factual claims, flags). There is no LLM and no network call.

## Behaviour
1. **Multiplayer: nothing to do.** `LockstepPeer.CanClassifySpeech` is now always true, so the existing free-text box shows, and the host's
   clerk labels each speech at once. The "clerk is weighing your speech…" line only flashes now; it can stay as is.
2. **Single-player** (`g.Net == null`): show the existing free-text box above the menus, under a heading such as "IN YOUR OWN WORDS (OPTIONAL)".
   Keep the ADDRESS / ARGUE FROM / CITE menus underneath, because they are the fallback for whatever the text leaves unclear.
   On **Deliver the speech**:
   ```csharp
   var menu = new SpeechLabels(_addr.ToArray(), _frames.ToArray(), _claims.Select(c => _claimById[c]).ToArray(), Array.Empty<string>());
   var labels = string.IsNullOrWhiteSpace(_draft) ? menu : SpeechClerk.Label(g.Sim, d.Act, _draft.Trim(), menu);
   g.Do(new DebateSpeechCommand(g.Tick, g.Me, d.Act,
        string.IsNullOrWhiteSpace(_draft) ? "menu:…" /* as today */ : LockstepPeer.SpeechHash(_draft.Trim()), labels));
   ```
   Enable the button when the draft is non-empty **or** at least one faction is ticked (today it requires a faction).
3. **Show the clerk's record** (both modes; recommended, because this is a test case and players need to see what was heard).
   After the speech, under "You have spoken", add one line built from the labels. In single-player, keep the labels passed to `g.Do`.
   In multiplayer, add `Labels` to `DebateSeatSnapshot` (sim, small, say so in a note) or read `CommandLog`. Example:
   *"The clerk records: addressed the landed interest; argued from the price of bread and from order; cited 2 figures (checked at the division)."*
   If `flags` has `manipulation`, show *"The clerk struck out an appeal to himself."* For `anachronism`, show *"Members laughed at a reference to things not yet known."*
4. Replace the footnote "Online rooms with a judge let you write the speech yourself…" with:
   *"Write freely: the clerk notes whom you address, what you argue and any figures you cite. Where your words are unclear, your ticks below are used."*

## Acceptance
- Single-player, 1815 Corn Law debate. The text "Gentlemen of the counties, hunger breeds riot" with no ticks gives the
  addressee `landed` and the frames `bread_price` and `order_stability`. M ≠ 1 when a pledge is made.
- An empty draft plus ticks gives exactly today's menu labels.
- No new network call; the client builds with `dotnet build client/IRGuildClient.csproj`.

## Data
The lexicon lives in `data/game/politics.json → speech` (schema `politics.schema.json`). Phrases are lowercase; a `stem*` phrase matches by prefix.
Tuning it needs no client change.
