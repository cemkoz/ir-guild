// IR Guild multiplayer relay: one Durable Object per room, WebSockets only (ADR-010).
// The relay is dumb: it never parses game messages. The host's game runs the lockstep logic.
//   Host:  GET /host            (WebSocket) → first frame {"ev":"room","code":"MILL-4821"}
//          relay → host: {"ev":"open","id":N} | {"ev":"msg","id":N,"data":"<line>"} | {"ev":"close","id":N}
//          host → relay: {"to":N,"data":"<line>"}   (to 0 = every guest)
//   Guest: GET /join/MILL-4821  (WebSocket) → text frames are protocol lines both ways
//   GET /health → "ok"
//   GET /status → {"rooms":N,"players":M}  (counts only; rooms seen in the last 3 minutes)
//   Speeches: host → relay {"classify":{rid,text,year,act,addressees,frames,cities,goods,acts}}
//             relay → host {"ev":"labels","rid":N,"labels":{...}} | {"ev":"labels","rid":N,"error":"..."}
//   The room frame says {"classify":true} when the Worker has an ANTHROPIC_API_KEY secret.

import { classify } from "./classify.js";

const WORDS = ["MILL", "LOOM", "KILN", "COKE", "SPINDLE", "FORGE", "CANAL", "WHARF", "MINE", "SHED", "MULE", "JENNY",
  "ANVIL", "BOBBIN", "SHUTTLE", "PIT", "LOCK", "QUAY", "DOCK", "FOUNDRY"];
const MAX_GUESTS = 7;
const MAX_FRAME = 256 * 1024;
const ROOM_SPEECHES = 150;          // per room, lifetime
const DAILY_SPEECHES = 1500;        // all rooms, per UTC day (override with the CLASSIFY_DAILY_CAP var)

function newCode() {
  const r = new Uint32Array(2);
  crypto.getRandomValues(r);
  return `${WORDS[r[0] % WORDS.length]}-${String(1000 + (r[1] % 9000))}`;
}

function normalise(code) {
  return String(code || "").trim().toUpperCase().replace(/\s+/g, "-");
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    const parts = url.pathname.split("/").filter(Boolean);
    if (parts[0] === "health") return new Response("ok");
    if (parts[0] === "status") {
      const reg = env.REGISTRY.get(env.REGISTRY.idFromName("registry"));
      return reg.fetch("https://registry/status");
    }
    if (request.headers.get("Upgrade") !== "websocket")
      return new Response("IR Guild relay. Connect with the game.", { status: 426 });

    if (parts[0] === "host") {
      for (let i = 0; i < 8; i++) {
        const code = newCode();
        const stub = env.ROOMS.get(env.ROOMS.idFromName(code));
        const res = await stub.fetch(new Request(`https://room/host?code=${code}`, request));
        if (res.status !== 409) return res;
      }
      return new Response("No free room code", { status: 503 });
    }
    if (parts[0] === "join" && parts[1]) {
      const code = normalise(parts[1]);
      const stub = env.ROOMS.get(env.ROOMS.idFromName(code));
      return stub.fetch(new Request(`https://room/join?code=${code}`, request));
    }
    return new Response("Not found", { status: 404 });
  },
};

const ROOM_TTL_MS = 3 * 60 * 1000;

// Counts live rooms for /status and for the deploy job (which waits while anyone is playing).
export class Registry {
  constructor(state) { this.storage = state.storage; }

  async fetch(request) {
    const url = new URL(request.url);
    if (url.pathname === "/spend") {
      // One classification against today's cap. Returns 429 once it is used up.
      const { cap } = await request.json();
      const key = "spend:" + new Date().toISOString().slice(0, 10);
      const used = (await this.storage.get(key)) || 0;
      if (used >= cap) return new Response("cap", { status: 429 });
      await this.storage.put(key, used + 1);
      return new Response("ok");
    }
    if (url.pathname === "/set") {
      const { code, players } = await request.json();
      if (players > 0) await this.storage.put(code, { players, at: Date.now() });
      else await this.storage.delete(code);
      return new Response("ok");
    }
    const now = Date.now();
    let rooms = 0, players = 0;
    for (const [code, v] of await this.storage.list()) {
      if (code.startsWith("spend:")) continue;
      if (now - v.at > ROOM_TTL_MS) { await this.storage.delete(code); continue; }
      rooms++; players += v.players;
    }
    return Response.json({ rooms, players });
  }
}

export class Room {
  constructor(state, env) {
    this.state = state;
    this.env = env;
    this.reported = 0;
    this.host = null;
    this.guests = new Map(); // id -> WebSocket
    this.nextId = 1;
    this.code = "";
    this.speeches = 0;
  }

  async fetch(request) {
    const url = new URL(request.url);
    const role = url.pathname.slice(1);
    if (role === "host") {
      if (this.host) return new Response("Room taken", { status: 409 });
      this.code = url.searchParams.get("code");
      const [client, server] = Object.values(new WebSocketPair());
      server.accept();
      this.host = server;
      server.send(JSON.stringify({ ev: "room", code: this.code, classify: !!this.env.ANTHROPIC_API_KEY }));
      this.report(true);
      server.addEventListener("message", (e) => this.fromHost(e.data));
      const bye = () => this.closeRoom();
      server.addEventListener("close", bye);
      server.addEventListener("error", bye);
      return new Response(null, { status: 101, webSocket: client });
    }
    if (role === "join") {
      if (!this.host) return new Response("No such room", { status: 404 });
      if (this.guests.size >= MAX_GUESTS) return new Response("Room full", { status: 403 });
      const [client, server] = Object.values(new WebSocketPair());
      server.accept();
      const id = this.nextId++;
      this.guests.set(id, server);
      this.toHost({ ev: "open", id });
      this.report(true);
      server.addEventListener("message", (e) => {
        if (typeof e.data !== "string" || e.data.length > MAX_FRAME) return;
        this.toHost({ ev: "msg", id, data: e.data });
      });
      const bye = () => {
        if (!this.guests.delete(id)) return;
        this.toHost({ ev: "close", id });
        this.report(true);
      };
      server.addEventListener("close", bye);
      server.addEventListener("error", bye);
      return new Response(null, { status: 101, webSocket: client });
    }
    return new Response("Not found", { status: 404 });
  }

  toHost(obj) {
    try { this.host?.send(JSON.stringify(obj)); } catch { this.closeRoom(); }
  }

  // Tell the registry how many are playing: on every change, and at most once a minute otherwise (host heartbeats).
  report(force) {
    const now = Date.now();
    if (!force && now - this.reported < 60 * 1000) return;
    this.reported = now;
    const players = this.host ? 1 + this.guests.size : 0;
    const reg = this.env.REGISTRY.get(this.env.REGISTRY.idFromName("registry"));
    this.state.waitUntil(reg.fetch("https://registry/set", {
      method: "POST", body: JSON.stringify({ code: this.code, players }),
    }).catch(() => { }));
  }

  fromHost(raw) {
    if (typeof raw !== "string" || raw.length > MAX_FRAME) return;
    this.report(false);
    let m;
    try { m = JSON.parse(raw); } catch { return; }
    if (typeof m.data !== "string") {
      if (m.kick) this.kick(m.kick);
      if (m.classify && typeof m.classify === "object") this.state.waitUntil(this.classify(m.classify));
      return;
    }
    const targets = m.to ? [this.guests.get(m.to)] : [...this.guests.values()];
    for (const ws of targets) { try { ws?.send(m.data); } catch { /* closed; its close event cleans up */ } }
  }

  async classify(req) {
    const rid = req.rid;
    let out;
    if (!this.env.ANTHROPIC_API_KEY) out = { error: "off" };
    else if (++this.speeches > ROOM_SPEECHES) out = { error: "room cap" };
    else {
      const reg = this.env.REGISTRY.get(this.env.REGISTRY.idFromName("registry"));
      const cap = Number(this.env.CLASSIFY_DAILY_CAP) || DAILY_SPEECHES;
      const ok = await reg.fetch("https://registry/spend", { method: "POST", body: JSON.stringify({ cap }) }).then((r) => r.ok, () => false);
      out = ok ? await classify(this.env, req) : { error: "daily cap" };
    }
    this.toHost({ ev: "labels", rid, ...out });
  }

  kick(id) {
    const ws = this.guests.get(id);
    this.guests.delete(id);
    try { ws?.close(1000, "Removed by host"); } catch { }
  }

  closeRoom() {
    const host = this.host;
    this.host = null;
    if (host) this.report(true);
    for (const ws of this.guests.values()) { try { ws.close(1001, "Host left"); } catch { } }
    this.guests.clear();
    try { host?.close(1001, "Room closed"); } catch { }
  }
}
