"""Shared pictorial-town-plan generator. Palette-only washes, ink line, no gradients/filters/text.
A city spec (dict) -> plan.svg string + shapely geometry for plot validation."""
import math, random
from shapely.geometry import Polygon, LineString, Point, box, MultiPolygon
from shapely.ops import unary_union
from shapely.prepared import prep
from shapely.strtree import STRtree
from shapely import affinity

INK, SOFT, FAINT = "#2B2420", "#5A4E44", "#8C7E6E"
PAPER, PL, PD, PEDGE = "#EFE6D2", "#F7F1E3", "#E2D5B8", "#C9B892"
SEA, LAND, PRUS, SAP, OCHRE, GAMB = "#B7C6C4", "#DCD0AC", "#2F4F6F", "#6F7F3F", "#C3913A", "#D9A936"
VERM, MAD, UMBER, SOOT, GILT, VERD = "#B5432F", "#8E2F3A", "#7A5434", "#4A4440", "#B08D3C", "#4F8A7B"

def spline(pts, n=10):
    """Catmull-Rom through pts."""
    if len(pts) < 3: return list(pts)
    P = [pts[0]] + list(pts) + [pts[-1]]
    out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]
        for k in range(n):
            t = k / n; t2 = t * t; t3 = t2 * t
            out.append(tuple(.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t2 + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t3) for j in (0, 1)))
    out.append(pts[-1])
    return out

def polys(g):
    if g.is_empty: return []
    if isinstance(g, Polygon): return [g]
    return [p for x in getattr(g, 'geoms', []) for p in polys(x)]

def ring_d(coords):
    c = list(coords)
    return "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in c[:-1]) + "Z"

def poly_d(g):
    return "".join(ring_d(p.exterior.coords) + "".join(ring_d(r.coords) for r in p.interiors) for p in polys(g))

def lines_d(g):
    out = []
    def rec(x):
        if x.is_empty: return
        if hasattr(x, 'geoms'):
            for y in x.geoms: rec(y)
        elif x.geom_type == 'LineString':
            out.append("M" + " L".join(f"{a:.1f},{b:.1f}" for a, b in x.coords))
    rec(g); return "".join(out)

def boundary_d(g):
    return lines_d(g.boundary)

def rect_poly(cx, cy, w, h):
    return box(cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2)

SIZE = {  # plot footprint (w, h) and building draw scale (building canvas 128 wide)
    "small": (112, 56, 0.875), "medium": (144, 60, 1.125), "large": (180, 68, 1.4)}

# Era editions (docs: "Towns and interface that change by era"). The 1770 layout is the base; later
# editions keep every base street, plot and block (unless a railway cuts through) and add growth around it.
# grow: town-ellipse scale; roof: cumulative thresholds brick/brick2/tile/slate (rest thatch); soot: wash over town.
ERA = {
    1770: dict(grow=1.00, roof=(.42, .68, .84, .94), soot=0.00, mills=0, smoke=False, park=False, trams=0),
    1815: dict(grow=1.22, roof=(.45, .72, .84, .96), soot=0.04, mills=7, smoke=False, park=False, trams=0),
    1835: dict(grow=1.40, roof=(.44, .70, .78, .98), soot=0.07, mills=11, smoke=True, park=False, trams=0),
    1848: dict(grow=1.58, roof=(.40, .64, .70, .995), soot=0.10, mills=15, smoke=True, park=True, trams=0),
    1871: dict(grow=1.80, roof=(.36, .58, .62, 1.0), soot=0.12, mills=18, smoke=True, park=True, trams=1),
    1895: dict(grow=2.00, roof=(.34, .54, .58, 1.0), soot=0.12, mills=20, smoke=True, park=True, trams=2),
}
EDITIONS = tuple(ERA)

def build(spec, era=1770, rail=False):
    W, H, FR = spec["W"], spec["H"], spec.get("FR", 48)
    rnd = random.Random(spec["seed"])
    frame = box(FR, FR, W - FR, H - FR)
    # ---- geometry
    water_parts, canal_parts = [], []
    for pts, w in spec.get("rivers", []):
        water_parts.append(LineString(spline(pts)).buffer(w / 2, cap_style=1, join_style=1))
    for pts, w in spec.get("canals", []):
        g = LineString(spline(pts)).buffer(w / 2, cap_style=2, join_style=1)
        water_parts.append(g); canal_parts.append(g)
    for poly in spec.get("basins", []):
        g = Polygon(poly); water_parts.append(g); canal_parts.append(g)
    # enclosed docks (spec key docks=[dict(name, from, poly, cut=[pts], cut_w)]): water from their year on; ground kept
    # clear of base blocks in every edition so the dock can be dug without moving the old town
    dock_geoms = []
    for dk in spec.get("docks", []):
        g = Polygon(dk["poly"])
        if dk.get("cut"): g = g.union(LineString(dk["cut"]).buffer(dk.get("cut_w", 22) / 2, cap_style=2))
        dock_geoms.append(g)
        if dk["from"] <= era: water_parts.append(g); canal_parts.append(g)
    water = unary_union(water_parts).intersection(frame)
    canal = unary_union(canal_parts) if canal_parts else Polygon()
    street_parts = []
    streets = []
    for pts, w in spec["streets"]:
        sp = spline(pts, 8)
        streets.append((sp, w))
        street_parts.append(LineString(sp).buffer(w / 2, cap_style=2, join_style=1))
    places = [Polygon(p) for p in spec.get("places", [])]
    street_union = unary_union(street_parts + places).intersection(frame)
    # plots / fixtures footprints
    foot = []
    for p in spec["plots"]:
        w, h, sc = SIZE[p["size"]]
        p["_rect"] = rect_poly(p["cx"], p["cy"], w, h)
        p["_scale"] = sc
        foot.append(p["_rect"].buffer(5).union(box(p["cx"] - w / 2 - 4, p["cy"] - h / 2 - 22, p["cx"] + w / 2 + 4, p["cy"])))
    reserved = unary_union(foot + [Polygon(y) for y in spec.get("yards", [])] + [Polygon(k) for k in spec.get("keepouts", [])] + [g.buffer(8) for g in dock_geoms])
    ellipses = spec["town"]
    def score(x, y):
        return min(((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 for cx, cy, rx, ry in ellipses)
    # ---- blocks
    avoid = prep(unary_union([water.buffer(5), street_union.buffer(1.5), reserved]))
    placed, tree_geoms = [], []
    blocks = []
    def try_block(c, t, n, ln, dp, row, sf=None, rg=None, lim=None, av=None, grid=None, gap=1.8):
        ux, uy = t; vx, vy = n
        a, b = ln / 2, dp / 2
        pts = [(c[0] + sx * ux * a + sy * vx * b, c[1] + sx * uy * a + sy * vy * b) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        pg = Polygon(pts)
        if not frame.buffer(-6).contains(pg): return False
        if (sf or score)(*c) > (lim or {0: 1.0, 1: .6, 2: .8})[row] + (rg or rnd).uniform(-.08, .08): return False
        if (av or avoid).intersects(pg): return False
        g = pg.buffer(gap)
        if grid is None:
            for q in placed:
                if q.intersects(g): return False
        else:
            if any(q.intersects(g) for q in grid.near(g)): return False
            grid.add(pg)
        placed.append(pg)
        blocks.append((c, (ux, uy), (vx, vy), a, b))
        return True
    for sp, w in streets:
        if w < 12: continue
        ls = LineString(sp)
        L = ls.length
        for side in (-1, 1):
            for row, extra in ((0, 0), (1, 1), (1, 2)):
                s = rnd.uniform(0, 20)
                while s < L - 10:
                    p = ls.interpolate(s); p2 = ls.interpolate(min(L, s + 6)); p1 = ls.interpolate(max(0, s - 6))
                    tx, ty = p2.x - p1.x, p2.y - p1.y
                    d = math.hypot(tx, ty) or 1; tx, ty = tx / d, ty / d
                    nx, ny = -ty * side, tx * side
                    core = score(p.x, p.y) < .5
                    ln = rnd.uniform(24, 56) if core else rnd.uniform(26, 44)
                    dp = rnd.uniform(22, 30) if core else rnd.uniform(26, 36)
                    off = w / 2 + 4 + dp / 2 + (extra * (dp + 6))
                    # recompute centre at mid of block length
                    pm = ls.interpolate(min(L, s + ln / 2))
                    c = (pm.x + nx * off, pm.y + ny * off)
                    ok = try_block(c, (tx, ty), (nx, ny), ln, dp, row)
                    s += ln + (rnd.uniform(1.5, 4) if ok else rnd.uniform(10, 18))
    # infill: back-land blocks following the nearest street's direction
    sl = [(LineString(sp), w) for sp, w in streets]
    for passn in range(5):
        gy = FR + 10 + passn * 6
        while gy < H - FR - 10:
            gx = FR + 10 + passn * 7
            while gx < W - FR - 10:
                x, y = gx + rnd.uniform(-10, 10), gy + rnd.uniform(-10, 10)
                gx += 26
                if score(x, y) > .8: continue
                pt = Point(x, y)
                best = min(sl, key=lambda lw: lw[0].distance(pt))
                ls, w = best
                if ls.distance(pt) < w / 2 + 12: continue
                d = ls.project(pt); p1 = ls.interpolate(max(0, d - 5)); p2 = ls.interpolate(min(ls.length, d + 5))
                tx, ty = p2.x - p1.x, p2.y - p1.y; dd = math.hypot(tx, ty) or 1; tx, ty = tx / dd, ty / dd
                if rnd.random() < .18: tx, ty = -ty, tx
                try_block((x, y), (tx, ty), (-ty, tx), rnd.uniform(24, 48), rnd.uniform(18, 26), 2)
            gy += 26
    block_union = unary_union(placed) if placed else Polygon()
    E = ERA[era]
    street_base = street_union
    G = grow(spec, era, rail, E, frame, water, street_union, reserved, block_union, placed, blocks, try_block, score, streets)
    street_union = G["streets"]
    block_union = unary_union(placed) if placed else Polygon()
    # ---- fields (outside town; subtract everything built)
    fields = []
    fa = math.radians(spec.get("field_angle", 14))
    cells = []
    gx = -200
    cosf, sinf = math.cos(fa), math.sin(fa)
    rows = []
    y = -300
    while y < H + 300:
        hgt = rnd.uniform(130, 230)
        x = -400
        while x < W + 400:
            wd = rnd.uniform(160, 300)
            cells.append(affinity.rotate(box(x, y, x + wd, y + hgt), spec.get("field_angle", 14), origin=(0, 0)).buffer(-3.2, join_style=2))
            x += wd
        y += hgt
    built = unary_union([water.buffer(9), street_union.buffer(3.5), reserved.buffer(2), block_union.buffer(7), G["built"]])
    for ci, cell in enumerate(cells):
        c = cell.centroid
        if score(c.x, c.y) < spec.get("field_min_score", 0.9) and not cell.intersection(frame).area < 1: 
            # inside the town: only allow if far from blocks anyway (handled by subtraction)
            pass
        g = cell.intersection(frame.buffer(-2)).difference(built)
        for p in polys(g):
            p = p.buffer(-2.5, join_style=2).buffer(2.5, join_style=2)
            if p.area < 2600 or p.minimum_rotated_rectangle.length < 1: continue
            if score(p.centroid.x, p.centroid.y) < .6: continue
            fields.append((p, ci, len(fields)))
    park = G["park"]
    # ---- compose svg
    o = []
    o.append(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}" stroke-linecap="round" stroke-linejoin="round">')
    o.append(f'<g id="ground"><rect id="land-fill" x="0" y="0" width="{W}" height="{H}" fill="{LAND}"/>')
    tg = unary_union([affinity.scale(Point(cx, cy).buffer(1, 48), rx, ry) for cx, cy, rx, ry in ellipses]).buffer(-60).buffer(40).intersection(frame)
    o.append(f'<path id="town-ground" d="{poly_d(tg)}" fill="{PD}" fill-opacity=".55"/>')
    if era > 1770:
        o.append(f'<path id="suburb-ground" d="{poly_d(G["zone"].buffer(-40).buffer(20).difference(tg))}" fill="{PD}" fill-opacity=".38"/>')
    for ex in spec.get("ground_extras", []):
        o.append(ex)
    wash = [(SAP, .20), (SAP, .30), (OCHRE, .14), (SAP, .14), (PD, .6)]
    furrow_d = []
    hedge_d = []
    for p, ci, _ in fields:
        fr = random.Random(f"{spec['seed']}:field:{ci}")
        col, op = wash[fr.randrange(len(wash))]
        o.append(f'<path d="{poly_d(p)}" fill="{col}" fill-opacity="{op}" fill-rule="evenodd"/>')
        hedge_d.append(boundary_d(p))
        if (col, op) in ((OCHRE, .14), (PD, .6)) or fr.random() < .15:
            ang = fr.choice([0, 90, 25, -30]) + spec.get("field_angle", 14)
            inner = p.buffer(-5)
            if inner.is_empty: continue
            minx, miny, maxx, maxy = inner.bounds
            cx, cy = (minx + maxx) / 2, (miny + maxy) / 2
            R = max(maxx - minx, maxy - miny)
            segs = []
            k = -R
            while k < R:
                ln = LineString([(cx - R, cy + k), (cx + R, cy + k)])
                ln = affinity.rotate(ln, ang, origin=(cx, cy))
                segs.append(ln.intersection(inner)); k += 8
            furrow_d.append(lines_d(unary_union(segs)))
    o.append(f'<path id="furrows" d="{"".join(furrow_d)}" fill="none" stroke="{SOFT}" stroke-width=".5" stroke-opacity=".4"/>')
    hd = "".join(hedge_d)
    o.append(f'<path id="hedges" d="{hd}" fill="none" stroke="{SOFT}" stroke-width=".8"/>')
    o.append(f'<path id="hedge-dots" d="{hd}" fill="none" stroke="{SAP}" stroke-opacity=".8" stroke-width="3.4" stroke-dasharray="0.1 7"/>')
    if park is not None:
        o.extend(park_svg(park, random.Random(f"{spec['seed']}:park")))
    o.append('</g>')
    # water
    o.append('<g id="water">')
    if not canal.is_empty:
        o.append(f'<path id="towpath" d="{poly_d(canal.buffer(7, cap_style=2).difference(canal).intersection(frame))}" fill="{PL}" stroke="{FAINT}" stroke-width=".8"/>')
    o.append(f'<path id="water-fill" d="{poly_d(water)}" fill="{SEA}" fill-rule="evenodd"/>')
    for k, (dd, op, sw) in enumerate(((5, .75, 1.1), (10, .5, .9), (15, .35, .7))):
        inner = water.buffer(-dd, join_style=1)
        if not inner.is_empty:
            o.append(f'<path d="{boundary_d(inner)}" fill="none" stroke="{PRUS}" stroke-opacity="{op}" stroke-width="{sw}"/>')
    o.append(f'<path id="water-edge" d="{boundary_d(water)}" fill="none" stroke="{INK}" stroke-width="1.6"/>')
    # flow ticks along rivers
    flow = []
    for pts, w in spec.get("rivers", []):
        ls = LineString(spline(pts)); s = 40
        while s < ls.length - 20:
            p = ls.interpolate(s); q = ls.interpolate(s + 10)
            tx, ty = q.x - p.x, q.y - p.y; d = math.hypot(tx, ty) or 1; tx, ty = tx / d, ty / d
            flow.append(f"M{p.x - tx*5 - ty*4:.1f},{p.y - ty*5 + tx*4:.1f} L{p.x:.1f},{p.y:.1f} L{p.x - tx*5 + ty*4:.1f},{p.y - ty*5 - tx*4:.1f}")
            s += rnd.uniform(70, 110)
    o.append(f'<path id="flow" d="{"".join(flow)}" fill="none" stroke="{PRUS}" stroke-opacity=".75" stroke-width="1"/>')
    for q in spec.get("quays", []):
        pass
    o.append('</g>')
    # streets
    o.append('<g id="streets">')
    for q in spec.get("quays", []):
        o.append(f'<path d="{poly_d(Polygon(q))}" fill="{PL}" stroke="{INK}" stroke-width="1.2"/>')
    o.append(f'<path id="street-fill" d="{poly_d(street_union)}" fill="{PL}" stroke="{INK}" stroke-width="1.4" fill-rule="evenodd"/>')
    bridges = street_union.intersection(water.buffer(2.5))
    o.append(f'<path id="bridges" d="{poly_d(bridges)}" fill="{PL}" stroke="{INK}" stroke-width="2.4" fill-rule="evenodd"/>')
    # bridge ribs
    ribs = []
    for b in polys(bridges):
        if b.area < 150: continue
        mrr = b.minimum_rotated_rectangle
        cs = list(mrr.exterior.coords)[:4]
        e = [(cs[i], cs[(i + 1) % 4]) for i in range(4)]
        e.sort(key=lambda s: math.hypot(s[1][0] - s[0][0], s[1][1] - s[0][1]))
        # short edges a, b; draw 3 cross-ribs between the long edges
        la, lb = e[1], e[3]
        for t in (.2, .5, .8):
            p1 = (la[0][0] + (la[1][0] - la[0][0]) * t, la[0][1] + (la[1][1] - la[0][1]) * t)
            p2 = (lb[1][0] + (lb[0][0] - lb[1][0]) * t, lb[1][1] + (lb[0][1] - lb[1][1]) * t)
            ribs.append(f"M{p1[0]:.1f},{p1[1]:.1f} L{p2[0]:.1f},{p2[1]:.1f}")
    o.append(f'<path id="bridge-ribs" d="{"".join(ribs)}" fill="none" stroke="{SOFT}" stroke-width=".8"/>')
    # ochre centre dashes on main roads (echoes the road links on the Britain map)
    cd = []
    for sp, w in streets:
        if w >= 22:
            cd.append("M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in sp))
    clip_cd = unary_union([LineString(spline(p, 8)) for p, w in streets if w >= 22]).difference(water.buffer(4))
    o.append(f'<path id="road-centre" d="{lines_d(clip_cd)}" fill="none" stroke="{OCHRE}" stroke-opacity=".8" stroke-width="1.4" stroke-dasharray="9 7"/>')
    for pg in places:
        o.append(f'<path d="{poly_d(pg)}" fill="none" stroke="{INK}" stroke-width="1.4"/>')
        minx, miny, maxx, maxy = pg.bounds
        segs = []
        k = minx - (maxy - miny)
        while k < maxx:
            segs.append(LineString([(k, maxy), (k + (maxy - miny), miny)]).intersection(pg.buffer(-5))); k += 10
        o.append(f'<path d="{lines_d(unary_union(segs))}" fill="none" stroke="{FAINT}" stroke-width=".5" stroke-opacity=".7"/>')
    o.append('</g>')
    # blocks
    cls = {k: [] for k in ("brick", "brick2", "tile", "slate", "thatch")}
    ridge, hatch = [], []
    t1, t2, t3, t4 = E["roof"]
    for c, u, v, a, b in blocks:
        r = random.Random(f"{spec['seed']}:roof:{c[0]:.0f}:{c[1]:.0f}").random()
        k = "brick" if r < t1 else "brick2" if r < t2 else "tile" if r < t3 else "slate" if r < t4 else "thatch"
        pts = [(c[0] + sx * u[0] * a + sy * v[0] * b, c[1] + sx * u[1] * a + sy * v[1] * b) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        cls[k].append("M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts) + "Z")
        ridge.append(f"M{c[0]-u[0]*a:.1f},{c[1]-u[1]*a:.1f} L{c[0]+u[0]*a:.1f},{c[1]+u[1]*a:.1f}")
        sd = 1 if (v[0] + v[1]) > 0 else -1     # shade falls to lower right
        for f in (.42, .75):
            ox, oy = v[0] * sd * b * f, v[1] * sd * b * f
            hatch.append(f"M{c[0]-u[0]*a*.88+ox:.1f},{c[1]-u[1]*a*.88+oy:.1f} L{c[0]+u[0]*a*.88+ox:.1f},{c[1]+u[1]*a*.88+oy:.1f}")
    o.append('<g id="blocks">')
    fills = {"brick": (MAD, .32), "brick2": (MAD, .22), "tile": (VERM, .32), "slate": (SOOT, .42), "thatch": (OCHRE, .42)}
    for k, (col, op) in fills.items():
        o.append(f'<path id="roofs-{k}" d="{"".join(cls[k])}" fill="{col}" fill-opacity="{op}" stroke="{INK}" stroke-width=".8"/>')
    o.append(f'<path id="roof-ridges" d="{"".join(ridge)}" fill="none" stroke="{INK}" stroke-opacity=".8" stroke-width=".8"/>')
    o.append(f'<path id="roof-hatching" d="{"".join(hatch)}" fill="none" stroke="{SOFT}" stroke-width=".55"/>')
    o.append('</g>')
    o.extend(G["svg"])
    # decor: yards, trees, boats, market cross, stone walls
    o.append('<g id="decor">')
    for y in spec.get("yards", []):
        yp = Polygon(y)
        o.append(f'<path d="{poly_d(yp)}" fill="{SAP}" fill-opacity=".28" stroke="{INK}" stroke-width="1.3"/>')
    trees = []
    def tree(x, y, r):
        trees.append((x, y, r))
    for y in spec.get("yards", []):
        yp = Polygon(y); minx, miny, maxx, maxy = yp.bounds
        n = 0
        for _ in range(60):
            x, yy = rnd.uniform(minx, maxx), rnd.uniform(miny, maxy)
            if yp.buffer(-8).contains(Point(x, yy)) and not reserved.difference(unary_union([Polygon(q) for q in spec.get("yards", [])])).buffer(2).contains(Point(x, yy)) and n < 5:
                tree(x, yy, rnd.uniform(5, 7)); n += 1
    for p, ci, pi in fields:
        fr = random.Random(f"{spec['seed']}:trees:{ci}")
        if fr.random() < .55:
            ip = p.buffer(-8)
            if ip.is_empty: continue
            minx, miny, maxx, maxy = ip.bounds
            for _ in range(fr.randint(1, 3)):
                x, y = fr.uniform(minx, maxx), fr.uniform(miny, maxy)
                if ip.contains(Point(x, y)): tree(x, y, fr.uniform(5, 8))
    # waterside willows
    for pts, w in spec.get("rivers", []):
        ls = LineString(spline(pts)); s = rnd.uniform(20, 60)
        while s < ls.length:
            p = ls.interpolate(s)
            side = rnd.choice((-1, 1)); q = ls.interpolate(min(ls.length, s + 4))
            tx, ty = q.x - p.x, q.y - p.y; d = math.hypot(tx, ty) or 1
            x, y = p.x - ty / d * side * (w / 2 + 9), p.y + tx / d * side * (w / 2 + 9)
            pt = Point(x, y); rr = rnd.uniform(4.5, 6.5)
            if frame.buffer(-10).contains(pt) and not reserved.buffer(8).contains(pt) and not street_union.buffer(5).contains(pt) and not block_union.buffer(3).contains(pt):
                tree(x, y, rr)
            s += rnd.uniform(40, 90)
    # drop trees that fall on built things
    keep = []
    for x, y, r in trees:
        pt = Point(x, y)
        if frame.buffer(-8).contains(pt) and not water.buffer(r).contains(pt) and not street_union.buffer(r).contains(pt) and not block_union.buffer(r).contains(pt) and not (reserved.contains(pt) and not any(Polygon(yy).contains(pt) for yy in spec.get("yards", []))):
            keep.append((x, y, r))
    tc = "".join(f"M{x+r:.1f},{y:.1f} A{r:.1f},{r:.1f} 0 1 0 {x-r:.1f},{y:.1f} A{r:.1f},{r:.1f} 0 1 0 {x+r:.1f},{y:.1f}Z" for x, y, r in keep)
    th = "".join(f"M{x+r*.15:.1f},{y+r*.8:.1f} Q{x+r*.9:.1f},{y+r*.6:.1f} {x+r*.85:.1f},{y-r*.2:.1f} M{x+r*.0:.1f},{y+r*.55:.1f} Q{x+r*.55:.1f},{y+r*.4:.1f} {x+r*.6:.1f},{y-r*.1:.1f}" for x, y, r in keep)
    o.append(f'<path id="tree-canopies" d="{tc}" fill="{SAP}" fill-opacity=".72" stroke="{INK}" stroke-width="1"/>')
    o.append(f'<path id="tree-hatching" d="{th}" fill="none" stroke="{SOFT}" stroke-width=".6"/>')
    for ex in spec.get("extras", []):
        o.append(ex)
    o.append('</g>')
    o.append(frame_svg(W, H, FR, spec.get("compass", (W - 160, H - 170, 70)), spec.get("scalebar", (W - 520, H - 110))))
    o.append('</svg>')
    geo = dict(water=water, streets=street_union, blocks=block_union, reserved=reserved, frame=frame, rail=G["rail"])
    return "\n".join(o), geo, len(blocks), len(fields)

class Grid:
    """Spatial hash for growth blocks (thousands of them; the base pass's linear scan would be quadratic)."""
    def __init__(self, cell=80): self.c, self.d = cell, {}
    def _keys(self, g):
        x0, y0, x1, y1 = g.bounds; c = self.c
        return [(i, j) for i in range(int(x0 // c), int(x1 // c) + 1) for j in range(int(y0 // c), int(y1 // c) + 1)]
    def add(self, g):
        for k in self._keys(g): self.d.setdefault(k, []).append(g)
    def near(self, g):
        seen = {}
        for k in self._keys(g):
            for q in self.d.get(k, ()): seen[id(q)] = q
        return seen.values()

def grow(spec, era, rail, E, frame, water, streets0, reserved, blocks0, placed, blocks, try_block, score, streets):
    """Era growth: railway corridors (cutting through base blocks), a terrace grid in the widened town ellipses,
    terrace and back-land blocks, waterside mills with chimneys, trams. Uses its own RNG so the base never shifts."""
    out = dict(streets=streets0, built=Polygon(), zone=Polygon(), rail=Polygon(), svg=[], park=None)
    if era <= 1770: return out
    W, H = spec["W"], spec["H"]
    rg = random.Random(spec["seed"] * 31 + era)
    gf = E["grow"]
    big = [(cx, cy, rx * gf, ry * gf) for cx, cy, rx, ry in spec["town"]]
    def score2(x, y): return min(((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 for cx, cy, rx, ry in big)
    zone = unary_union([affinity.scale(Point(cx, cy).buffer(1, 64), rx, ry) for cx, cy, rx, ry in big]).intersection(frame)
    out["zone"] = zone
    svg = out["svg"]
    # ---- railways: corridor, demolition, viaducts, stations
    lines, stations = [], []
    if rail:
        for r in spec.get("rails", []):
            if r["from"] > era: continue
            lines.append(LineString(spline(r["path"], 8)))
            stations.append(Polygon(r["station"]))
    corridor = Polygon()
    if lines:
        corridor = unary_union([l.buffer(10, cap_style=2) for l in lines] + [st.buffer(6) for st in stations]).intersection(frame)
        keep = [(pg, b) for pg, b in zip(placed, blocks) if not pg.intersects(corridor)]
        placed[:] = [k[0] for k in keep]; blocks[:] = [k[1] for k in keep]
        out["rail"] = corridor
    pk = spec.get("park")
    if pk and pk["from"] <= era:
        out["park"] = Polygon(pk["poly"])
        corridor = unary_union([corridor, out["park"].buffer(6)])
    # ---- terrace grid in the growth ring
    core = unary_union([affinity.scale(Point(cx, cy).buffer(1, 48), rx * .9, ry * .9) for cx, cy, rx, ry in spec["town"]])
    base_blocks = unary_union(placed) if placed else Polygon()
    blockers = unary_union([water.buffer(16), reserved.buffer(12), base_blocks.buffer(8), streets0.buffer(4), corridor.buffer(8), core])
    ang = math.radians(spec.get("grid_angle", spec.get("field_angle", 14)))
    ux, uy = math.cos(ang), math.sin(ang); vx, vy = -uy, ux
    R = max(W, H) * 1.2; cx0, cy0 = W / 2, H / 2
    sp_ = spec.get("grid_spacing", 82)
    gl = []
    k = -R + rg.uniform(0, sp_)
    while k < R:
        ln = LineString([(cx0 - ux * R + vx * k, cy0 - uy * R + vy * k), (cx0 + ux * R + vx * k, cy0 + uy * R + vy * k)])
        g = ln.intersection(zone.buffer(-24)).difference(blockers)
        gl += [x for x in getattr(g, 'geoms', [g]) if not x.is_empty and x.length > 110]
        k += sp_
    k = -R + rg.uniform(0, 200)
    while k < R:   # cross streets, sparser
        ln = LineString([(cx0 - vx * R + ux * k, cy0 - vy * R + uy * k), (cx0 + vx * R + ux * k, cy0 + vy * R + uy * k)])
        g = ln.intersection(zone.buffer(-24)).difference(blockers)
        gl += [x for x in getattr(g, 'geoms', [g]) if not x.is_empty and x.length > 150]
        k += rg.uniform(190, 260)
    gw = 10
    gpoly = unary_union([l.buffer(gw / 2, cap_style=2) for l in gl]) if gl else Polygon()
    st_all = unary_union([streets0, gpoly]).intersection(frame)
    out["streets"] = st_all
    # ---- growth blocks
    grid = Grid()
    for pg in placed: grid.add(pg)
    av2 = prep(unary_union([water.buffer(5), st_all.buffer(1.5), reserved, corridor.buffer(3)]))
    lim = {0: 1.0, 1: .9, 2: .95}
    n0 = len(blocks)
    def along(ls, w, rows, terrace):
        L = ls.length
        for side in (-1, 1):
            for row, extra in rows:
                s = rg.uniform(0, 14)
                while s < L - 8:
                    p1 = ls.interpolate(max(0, s - 6)); p2 = ls.interpolate(min(L, s + 6))
                    tx, ty = p2.x - p1.x, p2.y - p1.y; d = math.hypot(tx, ty) or 1; tx, ty = tx / d, ty / d
                    nx, ny = -ty * side, tx * side
                    ln = rg.uniform(40, 78) if terrace else rg.uniform(26, 46)
                    dp = rg.uniform(13, 17) if terrace else rg.uniform(22, 30)
                    off = w / 2 + 3 + dp / 2 + extra * (dp + (1 if terrace else 6))
                    pm = ls.interpolate(min(L, s + ln / 2))
                    ok = try_block((pm.x + nx * off, pm.y + ny * off), (tx, ty), (nx, ny), ln, dp, row,
                                   sf=score2, rg=rg, lim=lim, av=av2, grid=grid, gap=1.2 if terrace else 1.8)
                    s += ln + (rg.uniform(1, 3) if ok else rg.uniform(8, 14))
    for l in gl: along(l, gw, ((0, 0), (1, 1)), True)          # back-to-back terraces
    for sp, w in streets:
        if w >= 12: along(LineString(sp), w, ((0, 0), (1, 1)), False)
    # waterside mills (big blocks with a chimney)
    mills = []
    mill_av = prep(unary_union([water.buffer(4), st_all.buffer(2), reserved.buffer(4), corridor.buffer(4)]))
    wl = [(LineString(spline(p)), w) for p, w in spec.get("rivers", []) + spec.get("canals", [])]
    tries = 0
    while len(mills) < E["mills"] and tries < 900 and wl:
        tries += 1
        ls, w = wl[rg.randrange(len(wl))]
        s = rg.uniform(0, ls.length); side = rg.choice((-1, 1))
        p1 = ls.interpolate(max(0, s - 8)); p2 = ls.interpolate(min(ls.length, s + 8))
        tx, ty = p2.x - p1.x, p2.y - p1.y; d = math.hypot(tx, ty) or 1; tx, ty = tx / d, ty / d
        nx, ny = -ty * side, tx * side
        ln, dp = rg.uniform(58, 84), rg.uniform(26, 34)
        p = ls.interpolate(s); off = w / 2 + 12 + dp / 2
        c = (p.x + nx * off, p.y + ny * off)
        if score2(*c) > 1.05: continue
        a, b = ln / 2, dp / 2
        pg = Polygon([(c[0] + sx * tx * a + sy * nx * b, c[1] + sx * ty * a + sy * ny * b) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        if not frame.buffer(-8).contains(pg) or mill_av.intersects(pg): continue
        g = pg.buffer(3)
        if any(q.intersects(g) for q in grid.near(g)): continue
        grid.add(pg); placed.append(pg)
        mills.append((c, (tx, ty), (nx, ny), a, b))
    # back-land infill inside the grown town
    for passn in range(3):
        gy = spec.get("FR", 48) + 10 + passn * 9
        while gy < H - 60:
            gx = spec.get("FR", 48) + 10 + passn * 11
            while gx < W - 60:
                x, y = gx + rg.uniform(-10, 10), gy + rg.uniform(-10, 10); gx += 30
                if score2(x, y) > .85 or (score(x, y) < .5 and era < 1835): continue
                rot = rg.random() < .5
                t = (ux, uy) if not rot else (vx, vy); n = (-t[1], t[0])
                try_block((x, y), t, n, rg.uniform(30, 60), rg.uniform(14, 18), 2, sf=score2, rg=rg, lim=lim, av=av2, grid=grid, gap=1.4)
            gy += 30
    newb = unary_union(placed) if placed else Polygon()
    out["built"] = unary_union([gpoly.buffer(3.5), newb.buffer(7), corridor.buffer(4)])
    # ---- svg: mills, soot, railway, stations, trams (drawn above blocks)
    if mills:
        md, rd, ch, sm = [], [], [], []
        for c, u, v, a, b in mills:
            pts = [(c[0] + sx * u[0] * a + sy * v[0] * b, c[1] + sx * u[1] * a + sy * v[1] * b) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            md.append("M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts) + "Z")
            for f in (-.5, 0, .5):   # north-light roof ridges across the short axis
                rd.append(f"M{c[0]+u[0]*a*f*1.6-v[0]*b*.9:.1f},{c[1]+u[1]*a*f*1.6-v[1]*b*.9:.1f} L{c[0]+u[0]*a*f*1.6+v[0]*b*.9:.1f},{c[1]+u[1]*a*f*1.6+v[1]*b*.9:.1f}")
            hx, hy = c[0] + u[0] * (a + 9), c[1] + u[1] * (a + 9)
            ch.append(f"M{hx+4.5:.1f},{hy:.1f} A4.5,4.5 0 1 0 {hx-4.5:.1f},{hy:.1f} A4.5,4.5 0 1 0 {hx+4.5:.1f},{hy:.1f}Z")
            if E["smoke"]:
                for i, (dx, dy, r) in enumerate(((7, -7, 5), (17, -13, 7), (30, -17, 9))):
                    sm.append(f"M{hx+dx+r:.1f},{hy+dy:.1f} A{r},{r} 0 1 0 {hx+dx-r:.1f},{hy+dy:.1f} A{r},{r} 0 1 0 {hx+dx+r:.1f},{hy+dy:.1f}Z")
        svg.append('<g id="mills">')
        svg.append(f'<path d="{"".join(md)}" fill="{SOOT}" fill-opacity=".5" stroke="{INK}" stroke-width="1.3"/>')
        svg.append(f'<path d="{"".join(rd)}" fill="none" stroke="{INK}" stroke-width=".8"/>')
        svg.append(f'<path d="{"".join(ch)}" fill="{INK}" stroke="{INK}" stroke-width="1"/>')
        if sm: svg.append(f'<path id="smoke" d="{"".join(sm)}" fill="{SOOT}" fill-opacity=".16" stroke="{SOOT}" stroke-opacity=".3" stroke-width=".8"/>')
        svg.append('</g>')
    if E["soot"] > 0:
        svg.append(f'<path id="soot" d="{poly_d(zone.buffer(-30))}" fill="{SOOT}" fill-opacity="{E["soot"]:.2f}"/>')
    if lines:
        ld = "".join(lines_d(l.intersection(frame)) for l in lines)
        bed = unary_union([l.buffer(7, cap_style=2) for l in lines]).intersection(frame)
        svg.append('<g id="railway">')
        svg.append(f'<path d="{poly_d(bed)}" fill="{PL}" stroke="{SOFT}" stroke-width=".8"/>')
        via = bed.intersection(water.buffer(6))
        if not via.is_empty:
            svg.append(f'<path id="viaducts" d="{poly_d(via.buffer(2, cap_style=2))}" fill="{PL}" stroke="{INK}" stroke-width="2.2"/>')
        svg.append(f'<path d="{ld}" fill="none" stroke="{INK}" stroke-width="5" stroke-linecap="butt"/>')
        svg.append(f'<path d="{ld}" fill="none" stroke="{PL}" stroke-width="2.6" stroke-dasharray="11 11" stroke-linecap="butt"/>')
        for st in stations:
            mrr = st.minimum_rotated_rectangle; cs = list(mrr.exterior.coords)[:4]
            e = sorted([(cs[i], cs[(i + 1) % 4]) for i in range(4)], key=lambda q: -math.hypot(q[1][0] - q[0][0], q[1][1] - q[0][1]))
            (a0, a1), (b0, b1) = e[0], e[1]
            gl_d = []
            for t in [i / 9 for i in range(1, 9)]:
                p = (a0[0] + (a1[0] - a0[0]) * t, a0[1] + (a1[1] - a0[1]) * t)
                q = (b1[0] + (b0[0] - b1[0]) * t, b1[1] + (b0[1] - b1[1]) * t)
                gl_d.append(f"M{p[0]:.1f},{p[1]:.1f} L{q[0]:.1f},{q[1]:.1f}")
            svg.append(f'<path d="{poly_d(st)}" fill="{PRUS}" fill-opacity=".28" stroke="{INK}" stroke-width="2"/>')
            svg.append(f'<path d="{"".join(gl_d)}" fill="none" stroke="{INK}" stroke-opacity=".7" stroke-width=".8"/>')
        svg.append('</g>')
    if E["trams"]:
        td, pd = [], []
        for sp, w in streets:
            if w < 22: continue
            ls = LineString(sp)
            for off in (-3, 3):
                g = ls.parallel_offset(off, 'left' if off > 0 else 'right', join_style=2)
                td.append(lines_d(g.intersection(zone).difference(water.buffer(4))))
            if E["trams"] > 1:
                s = 15
                while s < ls.length:
                    p = ls.interpolate(s)
                    if zone.contains(p) and not water.buffer(6).contains(p): pd.append(f"M{p.x:.1f},{p.y:.1f} l0.1,0")
                    s += 34
        svg.append(f'<path id="tramlines" d="{"".join(td)}" fill="none" stroke="{INK}" stroke-opacity=".75" stroke-width=".7"/>')
        if pd: svg.append(f'<path id="tram-poles" d="{"".join(pd)}" fill="none" stroke="{INK}" stroke-width="3.2"/>')
    return out

def park_svg(p, rg):
    """A public park (from 1848): railed boundary, serpentine walks, a pond, trees, bandstand."""
    o = ['<g id="park">']
    inner = p.buffer(-6)
    o.append(f'<path d="{poly_d(p)}" fill="{SAP}" fill-opacity=".36" stroke="{INK}" stroke-width="1.2"/>')
    o.append(f'<path d="{boundary_d(inner)}" fill="none" stroke="{INK}" stroke-width="1" stroke-dasharray="2 3"/>')
    walk = inner.buffer(-16, join_style=1)
    if not walk.is_empty:
        o.append(f'<path d="{boundary_d(walk)}" fill="none" stroke="{PL}" stroke-width="4"/>')
        o.append(f'<path d="{boundary_d(walk)}" fill="none" stroke="{SOFT}" stroke-width=".6"/>')
    c = p.centroid
    minx, miny, maxx, maxy = p.bounds
    rx, ry = (maxx - minx) * .14, (maxy - miny) * .12
    pond = affinity.scale(Point(c.x + rx * .6, c.y).buffer(1, 32), rx, ry).intersection(inner.buffer(-30))
    if not pond.is_empty:
        o.append(f'<path d="{poly_d(pond)}" fill="{SEA}" stroke="{INK}" stroke-width="1.2"/>')
    bx, by = c.x - rx * .9, c.y + ry * .3
    o.append(f'<circle cx="{bx:.1f}" cy="{by:.1f}" r="7" fill="{PL}" stroke="{INK}" stroke-width="1.2"/><circle cx="{bx:.1f}" cy="{by:.1f}" r="2.5" fill="{MAD}"/>')
    tr = []
    for _ in range(80):
        x, y = rg.uniform(minx, maxx), rg.uniform(miny, maxy)
        pt = Point(x, y)
        if inner.buffer(-10).contains(pt) and (pond.is_empty or not pond.buffer(8).contains(pt)) and pt.distance(Point(bx, by)) > 16 and len(tr) < 22:
            r = rg.uniform(5, 8)
            tr.append(f"M{x+r:.1f},{y:.1f} A{r:.1f},{r:.1f} 0 1 0 {x-r:.1f},{y:.1f} A{r:.1f},{r:.1f} 0 1 0 {x+r:.1f},{y:.1f}Z")
    o.append(f'<path d="{"".join(tr)}" fill="{SAP}" fill-opacity=".8" stroke="{INK}" stroke-width="1"/>')
    o.append('</g>')
    return o

def frame_svg(W, H, FR, comp, sb):
    o = ['<g id="frame">']
    o.append(f'<rect x="{FR-18}" y="{FR-18}" width="{W-2*FR+36}" height="{H-2*FR+36}" fill="none" stroke="{INK}" stroke-width="3.5"/>')
    o.append(f'<rect x="{FR-8}" y="{FR-8}" width="{W-2*FR+16}" height="{H-2*FR+16}" fill="none" stroke="{INK}" stroke-width="1"/>')
    o.append(f'<rect x="{FR}" y="{FR}" width="{W-2*FR}" height="{H-2*FR}" fill="none" stroke="{INK}" stroke-width="1.5"/>')
    step = 30
    x, k = FR, 0
    while x < W - FR - 1:
        nx = min(x + step, W - FR)
        o.append(f'<rect x="{x}" y="{FR-8}" width="{nx-x}" height="8" fill="{INK if k%2==0 else PAPER}" stroke="{INK}" stroke-width=".8"/>')
        o.append(f'<rect x="{x}" y="{H-FR}" width="{nx-x}" height="8" fill="{INK if k%2==1 else PAPER}" stroke="{INK}" stroke-width=".8"/>')
        x = nx; k += 1
    y, k = FR, 0
    while y < H - FR - 1:
        ny = min(y + step, H - FR)
        o.append(f'<rect x="{FR-8}" y="{y}" width="8" height="{ny-y}" fill="{INK if k%2==0 else PAPER}" stroke="{INK}" stroke-width=".8"/>')
        o.append(f'<rect x="{W-FR}" y="{y}" width="8" height="{ny-y}" fill="{INK if k%2==1 else PAPER}" stroke="{INK}" stroke-width=".8"/>')
        y = ny; k += 1
    cx, cy, R = comp
    o.append(f'<g id="compass_rose"><circle cx="{cx}" cy="{cy}" r="{R*1.12:.0f}" fill="{PL}" fill-opacity=".8" stroke="{INK}" stroke-width="1.5"/><circle cx="{cx}" cy="{cy}" r="{R*1.04:.0f}" fill="none" stroke="{INK}" stroke-width=".8"/>')
    for i in range(32):
        a = math.radians(i * 11.25); r1 = R * 1.04; r2 = R * (1.12 if i % 4 == 0 else 1.08)
        o.append(f'<line x1="{cx+r1*math.sin(a):.1f}" y1="{cy-r1*math.cos(a):.1f}" x2="{cx+r2*math.sin(a):.1f}" y2="{cy-r2*math.cos(a):.1f}" stroke="{INK}" stroke-width="1"/>')
    def star(rad, wid, ang, wash):
        a = math.radians(ang); s, c = math.sin(a), math.cos(a)
        tip = (cx + rad * s, cy - rad * c); l = (cx - wid * c, cy - wid * s); r = (cx + wid * c, cy + wid * s)
        return (f'<path d="M{cx},{cy} L{l[0]:.1f},{l[1]:.1f} L{tip[0]:.1f},{tip[1]:.1f}Z" fill="{PL}" stroke="{INK}" stroke-width="1.2"/>'
                f'<path d="M{cx},{cy} L{r[0]:.1f},{r[1]:.1f} L{tip[0]:.1f},{tip[1]:.1f}Z" fill="{wash}" stroke="{INK}" stroke-width="1.2"/>')
    for ang in (45, 135, 225, 315): o.append(star(R * .62, R * .09, ang, SOFT))
    for ang in (0, 90, 180, 270): o.append(star(R * (1.0 if ang == 0 else .88), R * .13, ang, MAD if ang == 0 else INK))
    o.append(f'<circle cx="{cx}" cy="{cy}" r="{R*.1:.1f}" fill="{PL}" stroke="{INK}" stroke-width="1.5"/>')
    fy = cy - R * 1.0
    o.append(f'<path d="M{cx},{fy-2:.1f} q-9,-6 -6,-16 q5,5 6,9 q1,-4 6,-9 q3,10 -6,16Z" transform="translate(0,-4)" fill="{INK}" stroke="{INK}" stroke-width="1"/></g>')
    x0, y0 = sb; bw = 40
    o.append('<g id="scale_bar">')
    for i in range(5):
        o.append(f'<rect x="{x0+i*bw}" y="{y0}" width="{bw}" height="9" fill="{INK if i%2==0 else PL}" stroke="{INK}" stroke-width="1.2"/>')
    for i in range(6):
        o.append(f'<line x1="{x0+i*bw}" y1="{y0-6}" x2="{x0+i*bw}" y2="{y0}" stroke="{INK}" stroke-width="1.2"/>')
    o.append(f'<line x1="{x0}" y1="{y0+14}" x2="{x0+5*bw}" y2="{y0+14}" stroke="{SOFT}" stroke-width=".8"/></g>')
    o.append('</g>')
    return "\n".join(o)
