# Multiplayer resync: screen changes (for the client owner)

Engine side is done (ADR-009 amendment "Resync", protocol v8). Nothing here changes the sim or the wire.

## What happens now
- When a guest's world drifts from the host's (monthly hash check, or a lost step), the host rebuilds that guest's world
  from the match record: the same replay as a hot-join. Other players keep playing. Measured pause for the drifted
  player: 0.3 s after 3 years, 1.4 s after 40 years (cloud VM).
- After 3 resyncs of the same seat in one match the host gives up and flags the whole match (`net.Desync`), as before.

## Asks
1. **Banner wording** (`Main.cs` around the `OUT OF SYNC` status): `net.Desync` now means "gave up after 3 resyncs".
   Keep the red banner, but replace "Save nothing from this match; start a new one." with
   "The host's save is still good: load it and everyone rejoins." (the host's journal is authoritative).
2. **Resyncing state**: while `guest.Resyncing` is true, show a small status "Resyncing with the host…" instead of
   "OUT OF SYNC"; no modal, the game frame stays. It flips back on its own.
3. **Notices** already arrive through `Notice`: "<name>'s game drifted out of step …; it is being rebuilt from the
   host's record." and, on the drifted player's screen, "Back in step with the host." Show them in the event log as
   today; no extra UI needed.
