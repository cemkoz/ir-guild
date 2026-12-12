#!/usr/bin/env python3
"""Reference external policy for `--agents <persona>:external=python3 playtest/policies/ranker_stub.py[+rollouts]`.

Protocol (JSON lines): the harness writes one request per review, this process answers one line.
  request:  {tick, year, month, firm:{cash, net_worth, ...}, persona:{...},
             candidates:[{id, label, kind, outlay, est_monthly_profit, est_annual_return, dominated, rollout_gain|null}]}
  response: {"choose": [id, ...]}
Swap this file for an LLM strategist or a typed judgment model (e.g. Jev): send the request as the prompt,
parse the chosen ids. Closures (kind "Close") should normally be chosen; the harness enforces cash limits.
"""
import json, sys

for line in sys.stdin:
    req = json.loads(line)
    c = [x for x in req["candidates"] if not x["dominated"]]
    closes = [x["id"] for x in c if x["kind"] == "Close"]
    key = (lambda x: x["rollout_gain"]) if c and c[0].get("rollout_gain") is not None else (lambda x: x["est_annual_return"])
    best = sorted((x for x in c if x["kind"] != "Close" and key(x) > 0), key=key, reverse=True)[:1]
    print(json.dumps({"choose": closes + [x["id"] for x in best]}), flush=True)
