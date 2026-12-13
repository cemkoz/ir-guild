#!/usr/bin/env python3 -I
"""Place each town's growth plots (ADR-026: plots that open as the town grows) on its plan.
Usage: python3 -I growth_plots.py <towns.json>  ->  writes growth_plots.json beside this file.

Each growth plot gets a sim id from data/game/towns.json (growthPlots, in opening order) and is placed where its kind
belongs: riverside on a river bank, wharf by a canal, basin or quay (else a river), town on a street frontage inside the
town, field on open ground outside it. Plots opening earlier sit nearer the centre. Placements avoid water, streets,
base blocks, existing plots, keep-outs, yards, the railway corridors of every era and the park. Once placed, the plots
join the spec (see run.spec_of), so the base plan and every era edition keep their ground clear.
Deterministic: candidates on a 16 px grid, scored, first best wins."""
import os, sys, json, math, importlib
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import city_lib
from city_lib import SIZE, spline
from shapely.geometry import LineString, Polygon, box
from shapely.ops import unary_union
from shapely.prepared import prep

TERRAIN = {"riverside": "waterside", "wharf": "canal", "town": "street", "field": "edge"}
SIZE_OF = {"riverside": "medium", "wharf": "medium", "town": "medium", "field": "large"}

def lines(parts):
    return unary_union([LineString(spline(pts, 8)).buffer(w / 2) for pts, w in parts]) if parts else Polygon()

def place(name, growth):
    spec = importlib.import_module(name).SPEC
    svg, geo, _, _ = city_lib.build(spec)                       # base plan: water, streets, blocks, reserved
    _, g95, _, _ = city_lib.build(spec, 1895, False)            # latest water (docks dug later)
    geo["water"] = g95["water"]
    rails = []
    if spec.get("rails"):
        _, g2, _, _ = city_lib.build(spec, 1895, True); rails.append(g2["rail"])
    park = Polygon(spec["park"]["poly"]) if spec.get("park") else Polygon()
    river = lines(spec.get("rivers", []))
    canal = unary_union([lines(spec.get("canals", []))] + [Polygon(b) for b in spec.get("basins", [])] + [Polygon(q) for q in spec.get("quays", [])]
                        + [Polygon(d["poly"]) for d in spec.get("docks", [])])
    W, H = spec["W"], spec["H"]
    ell = spec["town"]
    def inside(x, y): return min(((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 for cx, cy, rx, ry in ell)
    feet = unary_union([p["_rect"].buffer(30) for p in spec["plots"]])
    soft = unary_union([geo["water"].buffer(6), geo["streets"].buffer(4), feet, park.buffer(10)] + [r.buffer(10) for r in rails]
                       + [Polygon(k).buffer(6) for k in spec.get("keepouts", [])])
    hard = unary_union([soft, geo["reserved"].buffer(6), geo["blocks"].buffer(4)])   # last resort may clear base blocks (they regenerate around the plot)
    frame = geo["frame"].buffer(-60)
    cx0, cy0 = ell[0][0], ell[0][1]
    out, taken = [], []
    for i, gp in enumerate(growth):
        kind = gp["kind"]; size = SIZE_OF[kind]; w, h, _ = SIZE[size]
        blocked_h = prep(unary_union([hard] + taken)); blocked_s = prep(unary_union([soft] + taken))
        best = None
        # widen step by step: town ring (lim), distance to water (dmax), then allow clearing base blocks and keep-outs
        for lim, dmax, clear in ((1.15, 30, False), (1.6, 30, False), (2.5, 30, False), (99, 30, True), (99, 80, False), (99, 80, True), (99, 130, True)):
          if best is not None: break
          blocked = blocked_s if clear else blocked_h
          for y in range(40, H - 40, 16):
              for x in range(40, W - 40, 16):
                  r = box(x - w / 2, y - h / 2, x + w / 2, y + h / 2)
                  if not frame.contains(r): continue
                  s = inside(x, y)
                  if kind == "riverside":
                      rv = river if lim < 99 or canal.is_empty else river.union(canal)   # last resort: a dock or basin side
                      d = r.distance(rv)
                      if d > dmax or rv.is_empty: continue
                      sc = s + d / 20     # hug the water first
                  elif kind == "wharf":
                      tgt = canal if (not canal.is_empty and lim < 2.5) else canal.union(river)
                      d = r.distance(tgt)
                      if d > dmax: continue
                      sc = s + d / 20     # hug the water first
                  elif kind == "town":
                      d = r.distance(geo["streets"])
                      if d > 22 or s > lim: continue
                      sc = s + d / 300
                  else:  # field: open ground just beyond the town
                      if s < 1.25: continue
                      sc = s
                  if blocked.intersects(r): continue
                  key = (round(sc, 4), y, x)
                  if best is None or key < best[0]: best = (key, x, y, r)
        if best is None:
            # wharf with no canal room: fall back to a river bank
            raise SystemExit(f"{name}: no room for {gp['plot']} ({kind})")
        _, x, y, r = best
        taken.append(r.buffer(30))
        out.append(dict(id=f"growth_{gp['plot']}", sim_id=gp["plot"], cx=x, cy=y, size=size, terrain=TERRAIN[kind],
                        initial_state="growth", notes=f"Opens as the town grows (about {gp['population']:,} people).", building=None, kind="plot"))
        print(name, gp["plot"], kind, x, y)
    return out

if __name__ == "__main__":
    towns = json.load(open(sys.argv[1]))
    towns = towns if isinstance(towns, list) else towns.get("towns", towns)
    res = {}
    for t in towns:
        if t.get("growthPlots"):
            res[t["city"]] = place(t["city"], t["growthPlots"])
    json.dump(res, open(os.path.join(HERE, "growth_plots.json"), "w"), indent=1)
