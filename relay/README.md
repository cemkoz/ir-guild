# IR Guild multiplayer relay (Cloudflare Workers)

Room-code relay for lockstep multiplayer (ADR-010). One Durable Object per room; host and guests connect by WebSocket.
The relay never reads game messages, so it needs no change when the game protocol changes.

- Local: `npm ci && npx wrangler dev` → `http://127.0.0.1:8787` (run the game with `-- --relay http://127.0.0.1:8787`).
- Deploy: automatic on pushes to `main` that touch `relay/` (`.github/workflows/relay.yml`), using repo secrets
  `CLOUDFLARE_API_TOKEN` ("Edit Cloudflare Workers" template) and `CLOUDFLARE_ACCOUNT_ID`. Or by hand: `npx wrangler deploy`.
- Live: https://relay.cemkozanoglu.com and https://irguild-relay.cemkozanoglu03.workers.dev (health: /health). The game's built-in relay URL is `Relay.DefaultUrl` in `src/IRGuild.Net/Relay.cs`. A `relay.txt` next to `IRGuild.exe`
  overrides it.
- Cost: Workers + SQLite-backed Durable Objects fit the free plan for a handful of friends' games.
