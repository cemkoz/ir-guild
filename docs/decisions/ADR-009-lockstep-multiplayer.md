# ADR-009: Lockstep multiplayer with a host-embedded relay

**Status:** accepted (2026-12-13). Scope: first playable milestone (2–4 players, no reconnect, no save/load).

## Context
The sim is a pure function of (data, seed, commands) and hashes identically on all platforms (ADR-001), so
peers only need to agree on one ordered stream of commands. Players are friends on home connections:
NAT traversal must not be our problem, and there is no server budget.

## Decision
- **Topology.** The host's game embeds the relay: a TCP listener (default port 7777). Guests connect to the host.
  Internet play uses a VPN overlay (Tailscale/ZeroTier) or a forwarded port; a standalone relay can come later
  without changing the protocol.
- **Host-serialised stream.** The host is the only clock and the only orderer. It emits a single ordered stream of
  two operations: `exec {cmd}` (the command, stamped with the host's current tick, applied via `Simulation.Execute`)
  and `step {tick}` (advance one day). Every peer, host included, applies the same stream in the same order, so
  every copy is bit-identical. Guests send `cmd` to the host; a seat may only order its own firm.
  Guest input latency is one round trip; nothing waits for the slowest guest (a lagging guest catches up, up to
  500 days per frame). This is "lockstep" in the deterministic sense; it is not the classic every-peer-acks-each-turn
  scheme, which we can add if fairness needs it.
- **Seats → firms.** Every human seat is an external firm (`Simulation(..., withPlayer: false, externalFirms)`), id
  = the player's name made unique. No seat is the single-player `"player"` firm. All seats get the host's chosen start.
- **Pause and speed** are the host's; `speed` messages let guests display it. Orders work while paused.
- **Desync detection.** Guests send `hash {tick, StateHash()}` at tick 0 (catches data/version mismatch) and every
  month start; the host compares with its own record (last 24 months) and broadcasts `desync`. The client shows
  OUT OF SYNC. Wrong protocol version is refused at `hello`.
- **Wire format.** Newline-delimited JSON (`NetMessage`), commands via the sim's polymorphic `SimCommand` JSON.
- **Code.** `src/IRGuild.Net` (no Godot, may use threads/sockets/clock; not under the banned-API analyzer), client
  lobby in `client/scripts/Multiplayer.cs`. No change to the sim contract.

## Later (not in this milestone)
Reconnect (host sends seed + command log; rejoining guest replays it to the current tick, then follows the stream),
save/load (seed + start + seats + command log), parliamentary debates (host scores speeches and broadcasts the
score as an ordinary command, so it is deterministic for guests), host migration, a standalone relay for NAT-less play.

## Consequences
- + Tiny protocol, zero sim changes, bandwidth ≈ 30 small messages/s at top speed.
- + The full command log on the host already is the replay and save file.
- − Host advantage: zero latency for the host's own orders. Acceptable among friends.
- − Host quits ⇒ match ends.

## Amendment: Great Debates (2026-12-13, with ADR-011)
- `start`/`resume` carry `Debates`; every peer builds its world with the same `interactiveDebates`. Off by default until the
  client has debate screens (`LockstepHost.StartMatch(..., debates: true)`).
- While a debate is open the host sends no steps (the sim holds the tick anyway); the debate moves only by orders.
- Pledges are sealed at the host: `debate_pledge` orders are held until every seat still due has pledged or abstained, or
  the phase timer (`DebatePhaseSeconds`, default 120 s) expires, then executed together in seat order.
- The host's timer issues `debate_advance` when a phase stalls. Guests cannot send it (no firm).
- Speech classification: the host will call a `/classify` endpoint on the relay Worker (LLM key as a Worker secret) and
  submit `debate_speech` with the returned labels, so every peer applies the same labels. Not built yet.
