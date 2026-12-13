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
