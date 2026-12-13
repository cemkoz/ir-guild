import test from "node:test";
import assert from "node:assert/strict";
import { classify, clean, schema } from "../src/classify.js";

const req = {
  rid: 1, year: 1831, text: "Bread in Manchester is 40% dearer than in any year I recall; the mob is at the gates.",
  act: { id: "reform_act_1832", name: "Reform Act" },
  addressees: [{ id: "landed", name: "Landed" }, { id: "radicals", name: "Radicals" }],
  frames: [{ id: "bread_price", name: "Bread" }, { id: "order_stability", name: "Order" }],
  cities: ["manchester", "london"], goods: ["grain", "cloth"], acts: [{ id: "corn_laws_repeal", name: "Repeal" }],
};

test("schema carries the id lists as enums", () => {
  const s = schema(req);
  assert.deepEqual(s.properties.frames.items.enum, ["bread_price", "order_stability"]);
  assert.deepEqual(s.properties.claims.items.properties.city.enum, ["manchester", "london"]);
});

test("clean drops unknown ids and caps claims at 3", () => {
  const out = clean({
    addressees: ["landed", "landed", "king"], frames: ["bread_price", "x"], flags: ["off_topic", "rude"],
    claims: [{ kind: "bread", value: 1400 }, { kind: "price", city: "paris", good: "grain", value: 900 },
      { kind: "threat", value: 700 }, { kind: "population", city: "london", value: 1 }, { kind: "bogus", value: 1 }],
  }, req);
  assert.deepEqual(out.addressees, ["landed"]);
  assert.deepEqual(out.frames, ["bread_price"]);
  assert.deepEqual(out.flags, ["off_topic"]);
  assert.equal(out.claims.length, 3);
  assert.deepEqual(out.claims[1], { kind: "price", good: "grain", value: 900 });
});

test("no key: off, and no call", async () => {
  let called = false;
  const r = await classify({}, req, async () => { called = true; });
  assert.deepEqual(r, { error: "off" });
  assert.equal(called, false);
});

test("calls the Messages API with structured output and parses the labels", async () => {
  let sent;
  const fake = async (url, init) => {
    sent = { url, init, body: JSON.parse(init.body) };
    return new Response(JSON.stringify({ stop_reason: "end_turn", content: [
      { type: "thinking", thinking: "" },
      { type: "text", text: JSON.stringify({ addressees: ["radicals"], frames: ["bread_price"], claims: [{ kind: "bread", value: 1400 }], flags: [] }) }] }));
  };
  const r = await classify({ ANTHROPIC_API_KEY: "k" }, req, fake);
  assert.deepEqual(r.labels, { addressees: ["radicals"], frames: ["bread_price"], claims: [{ kind: "bread", value: 1400 }], flags: [] });
  assert.equal(sent.body.model, "claude-opus-5-5");
  assert.equal(sent.body.output_config.format.type, "json_schema");
  assert.equal(sent.init.headers["x-api-key"], "k");
  assert.equal(sent.body.temperature, undefined);
  assert.match(sent.body.messages[0].content, /<speech>/);
});

test("API failure and refusal degrade safely", async () => {
  assert.deepEqual(await classify({ ANTHROPIC_API_KEY: "k" }, req, async () => new Response("no", { status: 529 })), { error: "http 529" });
  const r = await classify({ ANTHROPIC_API_KEY: "k" }, req, async () => new Response(JSON.stringify({ stop_reason: "refusal", content: [] })));
  assert.deepEqual(r.labels, { addressees: [], frames: [], claims: [], flags: [] });
});
