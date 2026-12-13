# ADR-010: Hosted relay with room codes on Cloudflare Workers

**Status:** accepted (2026-12-13). Extends ADR-009; the lockstep protocol is unchanged.

## Context
ADR-009 makes the host's game the server, which needs Tailscale or a forwarded port for internet play. Cem has a
Cloudflare account. We want "click Host, read out a code, friends type it" with no router or VPN setup.

## Decision
- `relay/`: a Cloudflare Worker with one Durable Object (`Room`, SQLite-backed so it runs on the free plan) per room.
  `GET /host` (WebSocket) allocates a code such as `MILL-4821`; `GET /join/<code>` joins it. Max 7 guests per room.
- The relay is a dumb pipe. Guest frames are ADR-009 protocol lines. The host's single socket is multiplexed with
  envelopes: relay→host `{"ev":"room"|"open"|"msg"|"close","id","data"}`, host→relay `{"to":id,"data"}` or `{"kick":id}`.
  All lockstep logic (ordering, seats, desync checks) stays in the host's game.
- `IRGuild.Net`: `Connection` becomes abstract with `TcpConnection`, `RelayGuestConnection` and the host-side virtual
  guests of `RelayHostLink`. An online host also keeps the TCP listener when the port is free, so LAN/IP joins still work.
  `LockstepGuest.Connect` treats `WORD-1234` as a room code, anything else as an address.
- Relay URL: `Relay.DefaultUrl` in the build; overridable by `--relay URL` or `relay.txt` beside the executable.
- Deployment: `.github/workflows/relay.yml` tests the relay end to end with `wrangler dev` on PRs and deploys on main
  with repo secrets (scoped "Edit Cloudflare Workers" token + account id). The token never leaves GitHub secrets.

## Consequences
- + No setup for players; works through any NAT that allows outbound HTTPS.
- + Free tier; relay code independent of the game protocol.
- − Extra latency: one hop via the nearest Cloudflare edge (tens of ms; fine at our tick rates).
- − Room state is in memory: if Cloudflare evicts the object the room closes and players see "Lost the connection".
  Reconnect (ADR-009 later list) will cover it.

## Amendments (2026-12-13, after the first evening of play)
- **Deploys drop rooms.** A Worker deploy restarts every Durable Object, which closed a live game. The deploy job now runs
  only on `relay/src/**` or `relay/wrangler.toml` changes, and first waits (up to ~5 h) while `GET /status` reports active
  rooms. `/status` returns counts only (`{"rooms","players"}`), from a `Registry` Durable Object the rooms report to.
- **Bundled sends.** The host flushes each guest at most every 100 ms in one frame (protocol v3); 15 s heartbeats keep
  paused games' sockets open. Client frame rate capped at 60.
- **Hot-join.** The host keeps a journal of its operation stream (orders and runs of steps). A player joining a running
  game takes back the seat with their name, or an idle one, and replays the journal to the present (`resume`).
  New seats can't be added mid-game (sim firms are fixed at start).

## Amendment 2 (2026-12-13): speech classifier on the relay — SUPERSEDED the same day
**Superseded** by ADR-011 addendum "the clerk". The relay no longer classifies speeches or holds an API key, and the host labels speeches itself. Kept for the record:

Great Debates (ADR-011 §3b) score speeches from closed-list labels. Free-text speeches need an LLM to produce them, and the
key must not ship in the game. So the relay labels speeches for the room's host:
- Guest → host `{"t":"speech","text":…}`; the host broadcasts `said` (everyone sees the text), sends the relay
  `{"classify":{rid,text,year,act,addressees,frames,cities,goods,acts}}`, and on `{"ev":"labels",rid,labels|error}` submits
  `DebateSpeechCommand(firm, act, sha256(text), labels)` through the normal sealed/stamped path. Error or 25 s timeout →
  `SpeechLabels.Empty`. The labels, not the text, enter the deterministic sim, so every copy stays in sync.
- Only hosts of open rooms can ask (bounded spend); caps: 150 per room, 1500 per UTC day. Text ≤2000 chars; the speech is
  wrapped as untrusted data; output constrained by a JSON schema whose enums are the request's id lists; ids re-checked
  on the relay and again by the sim.
- The room frame carries `classify:true` when the key is set; the host tells guests in `welcome` (protocol v4). Without it,
  or for LAN/IP hosts, players use the menu speeches.
- Rebuttals stay menu-only for now.
