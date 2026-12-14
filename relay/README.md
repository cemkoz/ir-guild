# IR Guild multiplayer relay (Cloudflare Workers)

Room-code relay for lockstep multiplayer (ADR-010). One Durable Object per room; host and guests connect by WebSocket.
The relay never reads game messages, so it needs no change when the game protocol changes.
Debate speeches are labelled inside the game by its clerk (ADR-011 addendum); the relay calls no outside service
and needs no API key. (The LLM speech classifier, ADR-010 amendment 2, was removed on 2026-12-13.)

- Local: `npm ci && npx wrangler dev` → `http://127.0.0.1:8787` (run the game with `-- --relay http://127.0.0.1:8787`).
- Deploy: automatic on pushes to `main` that touch `relay/` (`.github/workflows/relay.yml`), using repo secrets
  `CLOUDFLARE_API_TOKEN` ("Edit Cloudflare Workers" template) and `CLOUDFLARE_ACCOUNT_ID`. Or by hand: `npx wrangler deploy`.
- Live: https://relay.cemkozanoglu.com and https://irguild-relay.cemkozanoglu03.workers.dev (health: /health). The game's built-in relay URL is `Relay.DefaultUrl` in `src/IRGuild.Net/Relay.cs`. A `relay.txt` next to `IRGuild.exe`
  overrides it.
- Cost: Workers + SQLite-backed Durable Objects fit the free plan for a handful of friends' games.
- Speech classifier: off unless the Worker has the secret `ANTHROPIC_API_KEY` (set from the repo secret of the same
  name by the deploy job). Model `claude-opus-5-5` at low effort with JSON-schema output; ≤150 speeches per room,
  ≤1500 per UTC day overall (`CLASSIFY_DAILY_CAP` var). Unit tests: `npm test`.
