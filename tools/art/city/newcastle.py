"""Newcastle upon Tyne c.1780, stylised (not traced). Tyne along the south edge (Gateshead as a sliver on the far bank), paved quayside
with coal staithes (timber jetties with chutes), colliers and keels, medieval multi-arch bridge with houses, castle keep and church
precinct as decor, town wall with gates, steep town rising north, timber waggonways from pits down to the staithes."""
import math, random
from shapely.geometry import LineString, Polygon, Point, box
from shapely.ops import unary_union
from shapely import affinity
from manchester import P
import extras as X
from city_lib import (spline, poly_d, lines_d, INK, SOFT, FAINT, PL, PD, SEA, PRUS, SAP, MAD, VERM, OCHRE, SOOT, UMBER)

W, H = 2400, 1600
COUNTS = dict(field=2, pithead=6, riverside=2, town=4, wharf=4)
rnd = random.Random(1784)

# ---------------------------------------------------------------- the river
RIV = [(-60,1430),(300,1410),(700,1425),(1000,1420),(1400,1405),(1800,1385),(2100,1365),(2460,1335)]
RW = 170
RP = LineString(spline(RIV)).buffer(RW/2, cap_style=1, join_style=1)
def _ys(x):
    g = LineString([(x, 0), (x, 1600)]).intersection(RP).bounds
    return g[1], g[3]
def bank(x): return _ys(x)[0]          # north (Newcastle) bank
def sbank(x): return _ys(x)[1]         # south (Gateshead) bank
def close_y(x): return bank(x) - 86

# ---------------------------------------------------------------- paved quay
QW = 72
_half = Polygon(spline(RIV) + [(2460, 0), (-60, 0)])
_q = RP.buffer(QW).difference(RP).intersection(_half).intersection(box(440, 0, 1900, 1600))
QUAY = max(list(_q.geoms) if hasattr(_q, 'geoms') else [_q], key=lambda g: g.area)
QUAY_PTS = [tuple(c) for c in list(QUAY.exterior.coords)[:-1]]

# ---------------------------------------------------------------- streets
def along(f, x0, x1, step=150):
    xs = list(range(x0, x1, step)) + [x1]
    return [(x, f(x)) for x in xs]
BR = 1000
STREETS = [
  (along(close_y, 410, 1900), 16),                                                           # the Close / Sandgate
  ([(BR, bank(BR) - 80), (BR, 1580)], 14),                                                   # bridge road
  ([(BR, 1262), (990, 1150), (960, 1000), (940, 850), (920, 700), (900, 570), (880, 400), (860, 40)], 24),   # the Side, Pilgrim-ward great north road
  ([(940, 850), (700, 880), (520, 880), (300, 900), (48, 920)], 24),                         # Westgate road
  ([(1200, 1240), (1200, 1100), (1230, 950), (1290, 800), (1340, 640), (1360, 420), (1380, 40)], 22),  # Pilgrim Street
  ([(905, 625), (1100, 640), (1340, 630), (1600, 650), (1900, 710), (2380, 820)], 22),       # Gallowgate / Shields road
  ([(520, close_y(520)), (525, 1080)], 12), ([(600, close_y(600)), (610, 1100)], 12),        # chares
  ([(1100, close_y(1100)), (1090, 1180)], 10),
  ([(1450, close_y(1450)), (1440, 1100), (1430, 1040)], 12), ([(1700, close_y(1700)), (1690, 1100)], 12),
  ([(520, 760), (700, 770), (905, 760)], 12),
  ([(1290, 800), (1450, 830), (1600, 900)], 12),
  ([(1230, 950), (1100, 960), (990, 960)], 12),
  ([(860, 40 + 0), (860, 40)], 12) if False else ([(300, 900), (310, 1100), (360, 1230)], 12),
  ([(1440, 1100), (1580, 1130), (1700, 1180)], 12),
  (along(lambda x: sbank(x) + 22, 60, 2340, 200), 12),                                      # Gateshead high street
]
STREETS = [s for s in STREETS if s]
_sp = unary_union([LineString(spline(p, 8)).buffer(w / 2 + 3) for p, w in STREETS])

# ---------------------------------------------------------------- the town wall
WALL = [(415, close_y(415)), (405, 1060), (445, 880), (560, 720), (780, 612), (1010, 580), (1260, 600), (1450, 660),
        (1570, 790), (1610, 980), (1590, 1130), (1565, close_y(1565))]
WALL_LS = LineString(spline(WALL, 10))
def wall_svg():
    band = WALL_LS.buffer(3.4, cap_style=2).difference(_sp)
    o = [f'<path d="{poly_d(band)}" fill="{PD}" stroke="{INK}" stroke-width="1.1"/>']
    s = 40
    while s < WALL_LS.length - 20:
        p = WALL_LS.interpolate(s)
        o.append(f'<circle cx="{p.x:.1f}" cy="{p.y:.1f}" r="6" fill="{PL}" stroke="{INK}" stroke-width="1.4"/><circle cx="{p.x:.1f}" cy="{p.y:.1f}" r="2.3" fill="none" stroke="{SOFT}" stroke-width=".6"/>')
        s += 82
    for pts, w in STREETS:
        if w < 20: continue
        ix = LineString(spline(pts, 8)).intersection(WALL_LS)
        for pt in ([ix] if ix.geom_type == 'Point' else list(getattr(ix, 'geoms', []))):
            if pt.geom_type != 'Point': continue
            d = WALL_LS.project(pt); a = WALL_LS.interpolate(max(0, d - 5)); b = WALL_LS.interpolate(min(WALL_LS.length, d + 5))
            tx, ty = b.x - a.x, b.y - a.y; n = math.hypot(tx, ty) or 1; tx, ty = tx / n, ty / n
            for sgn in (-1, 1):
                gx, gy = pt.x + tx * sgn * (w / 2 + 8), pt.y + ty * sgn * (w / 2 + 8)
                o.append(f'<rect x="{gx-6:.1f}" y="{gy-6:.1f}" width="12" height="12" fill="{PL}" stroke="{INK}" stroke-width="1.6"/><path d="M{gx-3:.1f},{gy:.1f} L{gx+3:.1f},{gy:.1f}" stroke="{SOFT}" stroke-width=".7"/>')
    # end towers at the Close
    for p in (WALL[0], WALL[-1]):
        o.append(f'<circle cx="{p[0]}" cy="{p[1]:.1f}" r="8" fill="{PL}" stroke="{INK}" stroke-width="1.6"/>')
    return '<g id="town-wall">' + "".join(o) + '</g>'

# ---------------------------------------------------------------- waggonways
ROUTES = {
  'W': [(300,140),(305,330),(315,620),(325,900),(340,1100),(355,1230),(360,bank(360)-14)],
  'N': [(1440,260),(1560,420),(1760,700),(1860,900),(1960,1100),(1990,1150)],
  'E': [(2150,100),(2130,400),(2080,700),(2030,950),(2000,1140),(1990,bank(1990)-16)],
}
RLS = {k: LineString(spline(v, 10)) for k, v in ROUTES.items()}
def rails(pts, gap=2.6, tie=5.2, smooth=True):
    ls = LineString(spline(pts, 10) if smooth else pts)
    L = ls.length; s = 0; Lp, Rp, ties = [], [], []
    while s <= L:
        p = ls.interpolate(s); q = ls.interpolate(min(L, s + 1.5)); r = ls.interpolate(max(0, s - 1.5))
        tx, ty = q.x - r.x, q.y - r.y; n = math.hypot(tx, ty) or 1; nx, ny = -ty / n, tx / n
        Lp.append((p.x + nx * gap, p.y + ny * gap)); Rp.append((p.x - nx * gap, p.y - ny * gap))
        if int(s / tie) != int((s - 2.5) / tie) or s == 0:
            ties.append(f"M{p.x+nx*(gap+2.4):.1f},{p.y+ny*(gap+2.4):.1f} L{p.x-nx*(gap+2.4):.1f},{p.y-ny*(gap+2.4):.1f}")
        s += 2.5
    f = lambda a: "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in a)
    return (f'<path d="{"".join(ties)}" stroke="{SOFT}" stroke-width="1.7" fill="none"/>'
            f'<path d="{f(Lp)}{f(Rp)}" stroke="{INK}" stroke-width="1.3" fill="none"/>')
def keep_of(ls, r): return [tuple(c) for c in list(ls.buffer(r, cap_style=1).exterior.coords)[:-1]]

# pit plots (id, x, y) and decorative pits
PITS = [("edge_pit1",210,250), ("edge_pit2",190,700), ("edge_pit3",190,1000), ("edge_pit4",1220,200), ("edge_pit5",1700,430), ("edge_pit6",2240,600)]
DPITS = [(520,150),(700,330),(120,470),(480,560),(1850,200),(2000,330),(1880,520),(2290,820)]
def pit(x, y):
    hp = Polygon([(x+8,y+2),(x+28,y-2),(x+36,y+8),(x+26,y+16),(x+8,y+14)])
    o = [f'<path d="{poly_d(hp)}" fill="{PD}" stroke="{INK}" stroke-width="1"/>', X.hatch(hp, 3.5, 60, .5)]
    o.append(f'<circle cx="{x}" cy="{y}" r="11" fill="none" stroke="{SOFT}" stroke-width=".8" stroke-dasharray="3 2"/>')
    o.append(f'<path d="M{x-8},{y} L{x+8},{y} M{x},{y-8} L{x},{y+8}" stroke="{INK}" stroke-width="1.2"/>')
    o.append(f'<circle cx="{x}" cy="{y}" r="2.6" fill="{INK}"/>')
    o.append(f'<rect x="{x-24}" y="{y-6}" width="11" height="9" fill="{PL}" stroke="{INK}" stroke-width="1.2"/><path d="M{x-24},{y-2} L{x-13},{y-2}" stroke="{SOFT}" stroke-width=".6"/>')
    return "".join(o)
def spur(x, y):
    best = min(RLS.items(), key=lambda kv: kv[1].distance(Point(x, y)))[1]
    d = best.project(Point(x, y)); p = best.interpolate(d)
    return rails([(x, y), (p.x, p.y)], 2.2, 5, smooth=False)

# ---------------------------------------------------------------- river craft, staithes, bridge
def keel(x, y, ang=0, s=1.0):
    L, B = 26 * s, 7 * s
    hull = f'M{-L/2:.1f},0 L{-L*.38:.1f},{-B/2:.1f} L{L*.38:.1f},{-B/2:.1f} L{L/2:.1f},0 L{L*.38:.1f},{B/2:.1f} L{-L*.38:.1f},{B/2:.1f}Z'
    return (f'<g transform="translate({x:.1f},{y:.1f}) rotate({ang})"><path d="{hull}" fill="{PL}" stroke="{INK}" stroke-width="1.1"/>'
            f'<ellipse cx="0" cy="0" rx="{L*.28:.1f}" ry="{B*.28:.1f}" fill="{SOOT}" fill-opacity=".75" stroke="{INK}" stroke-width=".6"/>'
            f'<path d="M{-L*.5:.1f},{-B*.9:.1f} L{-L*.3:.1f},{-B*.3:.1f} M{L*.5:.1f},{B*.9:.1f} L{L*.3:.1f},{B*.3:.1f}" stroke="{SOFT}" stroke-width=".6"/></g>')
def staithe(x):
    b = bank(x); y1 = b + 66; o = []
    o.append(f'<rect x="{x-7}" y="{b-6:.1f}" width="14" height="{y1-b+6:.1f}" fill="{PL}" stroke="{INK}" stroke-width="1.3"/>')
    o.append('<path d="' + "".join(f"M{x-7},{b-4+k*6:.1f} L{x+7},{b-4+k*6:.1f}" for k in range(0, int((y1 - b) / 6) + 1)) + f'" stroke="{SOFT}" stroke-width=".5" fill="none"/>')
    o.append(f'<path d="M{x-2.6},{b-30:.1f} L{x-2.6},{y1-8:.1f} M{x+2.6},{b-30:.1f} L{x+2.6},{y1-8:.1f}" stroke="{INK}" stroke-width=".9"/>')
    o.append(f'<rect x="{x-9}" y="{b-4:.1f}" width="18" height="13" fill="{PD}" stroke="{INK}" stroke-width="1.2"/><path d="M{x-9},{b-4:.1f} L{x+9},{b+9:.1f} M{x+9},{b-4:.1f} L{x-9},{b+9:.1f}" stroke="{SOFT}" stroke-width=".6"/>')
    o.append(f'<path d="M{x+7},{y1-14:.1f} L{x+19},{y1-2:.1f} L{x+19},{y1+5:.1f} L{x+7},{y1-6:.1f}Z M{x-7},{y1-14:.1f} L{x-19},{y1-2:.1f} L{x-19},{y1+5:.1f} L{x-7},{y1-6:.1f}Z" fill="{PL}" stroke="{INK}" stroke-width="1.2"/>')
    o.append("".join(f'<circle cx="{sx}" cy="{yy:.1f}" r="1.5" fill="{INK}"/>' for yy in (b + 10, b + 26, b + 42, b + 58) for sx in (x - 9, x + 9)))
    return "".join(o)

def bridge():
    n, s = bank(BR), sbank(BR); o = []
    top, bot = n + 2, s - 2
    N = 8; ys = [top + (bot - top) * (i + .5) / N for i in range(N)]
    for y in ys:
        o.append(f'<path d="M{BR-30},{y:.1f} L{BR-22},{y-5:.1f} L{BR+22},{y-5:.1f} L{BR+22},{y+5:.1f} L{BR-22},{y+5:.1f}Z" fill="{PD}" stroke="{INK}" stroke-width="1.2"/>')
    o.append(f'<rect x="{BR-16}" y="{n-8:.1f}" width="32" height="{s-n+16:.1f}" fill="{PL}" stroke="{INK}" stroke-width="1.8"/>')
    k = 0
    for i in range(N + 1):
        ya = top + (bot - top) * i / N + 4; yb = top + (bot - top) * (i + 1) / N - 4
        if i == N // 2: continue
        if yb - ya < 6: continue
        for sx in (BR - 16, BR + 5):
            col, op = (MAD, .32) if (k % 3) else (VERM, .32); k += 1
            o.append(f'<rect x="{sx+1}" y="{ya:.1f}" width="10" height="{yb-ya:.1f}" fill="{col}" fill-opacity="{op}" stroke="{INK}" stroke-width=".8"/><path d="M{sx+6},{ya:.1f} L{sx+6},{yb:.1f}" stroke="{INK}" stroke-width=".7"/>')
    ym = (n + s) / 2
    o.append(f'<rect x="{BR-17}" y="{ym-9:.1f}" width="34" height="18" fill="{PD}" stroke="{INK}" stroke-width="1.8"/>')
    o.append(f'<path d="M{BR-9},{ym-9:.1f} L{BR-9},{ym+9:.1f} M{BR+9},{ym-9:.1f} L{BR+9},{ym+9:.1f}" stroke="{SOFT}" stroke-width=".7"/><rect x="{BR-5}" y="{ym-5:.1f}" width="10" height="10" fill="{PL}" stroke="{INK}" stroke-width="1.2"/>')
    o.append(f'<circle cx="{BR-17}" cy="{ym-9:.1f}" r="3" fill="{PL}" stroke="{INK}" stroke-width="1.2"/><circle cx="{BR+17}" cy="{ym-9:.1f}" r="3" fill="{PL}" stroke="{INK}" stroke-width="1.2"/>')
    return '<g id="tyne-bridge">' + "".join(o) + '</g>'

def castle(cx, cy):
    bail = Polygon([(cx-90,cy-50),(cx+60,cy-62),(cx+98,cy-20),(cx+90,cy+50),(cx-80,cy+58),(cx-102,cy)])
    ditch = bail.buffer(15, join_style=1)
    o = [f'<path d="{poly_d(ditch)}" fill="{PD}" stroke="{INK}" stroke-width="1.3"/>', X.hatch(ditch.difference(bail.buffer(3)), 3.5, 75, .55),
         f'<path d="{poly_d(bail)}" fill="{PL}" stroke="{INK}" stroke-width="2.6"/>', X.hatch(bail.buffer(-9), 9, 45, .45, SOFT, .5)]
    for x, y in list(bail.exterior.coords)[:-1]:
        o.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="8" fill="{PL}" stroke="{INK}" stroke-width="1.8"/>')
    kx, ky = cx + 30, cy - 4
    o.append(f'<rect x="{kx-20}" y="{ky-17}" width="40" height="34" fill="{PD}" stroke="{INK}" stroke-width="2.4"/>')
    o.append(f'<rect x="{kx-12}" y="{ky-9}" width="24" height="18" fill="{PL}" stroke="{INK}" stroke-width="1.2"/><path d="M{kx-20},{ky+17} L{kx+20},{ky+17} L{kx+20},{ky+10} L{kx-20},{ky+10}Z" fill="{SOFT}" fill-opacity=".35"/>')
    for sx, sy in ((-1,-1),(1,-1),(1,1),(-1,1)):
        o.append(f'<rect x="{kx+sx*20-5:.1f}" y="{ky+sy*17-5:.1f}" width="10" height="10" fill="{PL}" stroke="{INK}" stroke-width="1.6"/>')
    o.append(f'<rect x="{cx-70}" y="{cy-4}" width="14" height="22" fill="{PL}" stroke="{INK}" stroke-width="1.4"/><rect x="{cx-60}" y="{cy+22}" width="26" height="12" fill="{PL}" stroke="{INK}" stroke-width="1.2"/>')
    o.append(f'<rect x="{cx-30}" y="{cy-76}" width="26" height="16" fill="{PL}" stroke="{INK}" stroke-width="1.8"/><path d="M{cx-17},{cy-76} L{cx-17},{cy-60}" stroke="{SOFT}" stroke-width=".7"/>')
    return '<g id="castle-keep">' + "".join(o) + '</g>', [tuple(c) for c in list(ditch.buffer(18).exterior.coords)[:-1]]

def church(cx, cy):
    def R(x0, y0, x1, y1): return box(cx + x0, cy + y0, cx + x1, cy + y1)
    body = unary_union([R(-48, -9, 40, 9), R(-9, -28, 9, 28), R(40, -7, 54, 7)])
    o = [f'<path d="{poly_d(body)}" fill="{PD}" stroke="{INK}" stroke-width="1.8"/>', X.hatch(body, 3.5, 45, .5),
         f'<path d="{poly_d(R(-44,-5,36,5))}" fill="none" stroke="{SOFT}" stroke-width=".6"/>']
    t = R(-68, -11, -46, 11)
    o.append(f'<path d="{poly_d(t)}" fill="{PL}" stroke="{INK}" stroke-width="2.2"/><path d="M{cx-68},{cy-11} L{cx-46},{cy+11} M{cx-46},{cy-11} L{cx-68},{cy+11}" stroke="{SOFT}" stroke-width=".7"/>')
    for ax, ay in ((-68,-11),(-46,-11),(-68,11),(-46,11)):
        o.append(f'<rect x="{cx+ax-2.5}" y="{cy+ay-2.5}" width="5" height="5" fill="{PL}" stroke="{INK}" stroke-width="1"/>')
    o.append(f'<circle cx="{cx+4}" cy="{cy}" r="6" fill="{PL}" stroke="{INK}" stroke-width="1.3"/>')
    return '<g id="church-precinct">' + "".join(o) + '</g>'

def houses(x0, x1, off, hgt=12, fits=1544):
    """Manual rows of roofs along the south bank (Gateshead sliver)."""
    cls = {}
    x = x0
    while x < x1:
        w = rnd.uniform(14, 28); yc = sbank(x + w / 2) + off
        if yc + hgt > fits: x += w + 3; continue
        k = rnd.choice([(MAD, .32), (MAD, .22), (VERM, .32), (SOOT, .42), (OCHRE, .42)])
        cls.setdefault(k, []).append((x, yc, w)); x += w + rnd.uniform(1.5, 4)
    out = []
    for (col, op), lst in cls.items():
        d = "".join(f"M{x:.1f},{y:.1f} h{w:.1f} v{hgt} h{-w:.1f}Z" for x, y, w in lst)
        out.append(f'<path d="{d}" fill="{col}" fill-opacity="{op}" stroke="{INK}" stroke-width=".8"/>')
    rd = "".join(f"M{x:.1f},{y+hgt/2:.1f} h{w:.1f}" for lst in cls.values() for x, y, w in lst)
    out.append(f'<path d="{rd}" stroke="{INK}" stroke-width=".7" stroke-opacity=".8" fill="none"/>')
    return "".join(out)

def glasshouse(x, y):
    return (f'<circle cx="{x}" cy="{y}" r="10" fill="{PD}" stroke="{INK}" stroke-width="1.4"/><circle cx="{x}" cy="{y}" r="5.5" fill="{PL}" stroke="{INK}" stroke-width="1"/>'
            f'<circle cx="{x}" cy="{y}" r="1.8" fill="{INK}"/>')

# ---------------------------------------------------------------- assemble extras
STAITHES = [330, 390, 480, 700, 1130, 1450, 1870, 1960, 2020]
cst, cst_keep = castle(770, 1030)
ex = []
ex.append(wall_svg())
for k, v in ROUTES.items(): ex.append(rails(v))
# branches at the end of the W and E routes: hook onto the staithes
ex.append(rails([(360, bank(360)-14), (342, bank(342)-6), (332, bank(332)-4)], smooth=False))
ex.append(rails([(360, bank(360)-14), (380, bank(380)-6), (390, bank(390)-4)], smooth=False))
ex.append(rails([(1990, bank(1990)-16), (1972, bank(1972)-6), (1962, bank(1962)-4)], smooth=False))
ex.append(rails([(1990, bank(1990)-16), (2010, bank(2010)-6), (2020, bank(2020)-4)], smooth=False))
for x in (480, 700, 1130, 1450, 1870):   # short quay-side rail stubs (coal brought by cart and tub)
    ex.append(rails([(x, bank(x)-38), (x, bank(x)-4)], smooth=False))
for (_, x, y) in PITS: ex.append(spur(x, y + 40))
for (x, y) in DPITS: ex.append(pit(x, y)); ex.append(spur(x, y + 10))
for (_, x, y) in PITS: ex.append(pit(x + 100 if x < 1000 else x - 100 if x > 2000 else x + 100, y + 70) if False else "")
ex.append(X.hachures([(60,bank(60)-62),(250,bank(250)-62),(400,bank(400)-70)], 1, 9, 12, .6))
ex.append(X.hachures([(1930,bank(1930)-80),(2100,bank(2100)-80),(2330,bank(2330)-80)], 1, 12, 12, .6))
ex.append(cst); ex.append(church(1110, 790)); ex.append(bridge())
def quay_detail():
    o = [X.hatch(QUAY.buffer(-5), 7, 0, .45, FAINT, .8)]
    for x in range(470, 1900, 44):
        b = bank(x); o.append(f'<circle cx="{x}" cy="{b-5:.1f}" r="2.2" fill="{INK}"/>')
    for x, k in ((620, 0), (770, 1), (1010, 2), (1190, 0), (1330, 1), (1580, 2), (1790, 0)):
        b = bank(x) - 14
        if k == 0: o.append(f'<ellipse cx="{x}" cy="{b:.1f}" rx="13" ry="6" fill="{SOOT}" fill-opacity=".7" stroke="{INK}" stroke-width=".9"/>')
        elif k == 1: o += [f'<rect x="{x+i*9-14}" y="{b-5:.1f}" width="8" height="8" fill="{UMBER}" fill-opacity=".45" stroke="{INK}" stroke-width=".8"/>' for i in range(3)]
        else: o += [f'<ellipse cx="{x+i*10-10}" cy="{b:.1f}" rx="4" ry="6" fill="{PD}" stroke="{INK}" stroke-width=".9"/><path d="M{x+i*10-14},{b-2:.1f} L{x+i*10-6},{b-2:.1f}" stroke="{SOFT}" stroke-width=".5"/>' for i in range(3)]
    return "".join(o)
ex.append(quay_detail())
for x in STAITHES: ex.append(staithe(x))
# colliers moored alongside the staithes (brigs), keels working between ships and jetties
for x in (330, 480, 700, 1130, 1450, 1870, 1960, 2020):
    sgn = 1 if x % 20 == 0 else -1
    ex.append(X.ship(x + sgn * 40, bank(x) + 46 + (x % 7), 90, 1.75))
for x in (390, 700, 1450, 1960, 2020):
    ex.append(X.ship(x - 28 if x % 20 else x + 28, bank(x) + 30, 90, 1.1)) if False else None
for (x, dy, a, s) in [(250,0,6,1.2),(600,10,176,1.3),(800,-5,4,1.15),(1250,0,180,1.25),(1600,8,3,1.2),(2150,0,-5,1.3),(900,22,175,1.1),(1700,12,178,1.2)]:
    ex.append(X.ship(x, (bank(x) + sbank(x)) / 2 + dy, a, s * 1.35))
for (x, dy, a) in [(560,-8,12),(620,18,-8),(760,12,5),(1220,-10,20),(1300,16,-14),(1520,-6,8),(1800,12,-5),(1930,22,15),(2100,-4,0),(430,24,0)]:
    ex.append(keel(x, bank(x) + 48 + dy, a, 1.35))
# Gateshead sliver
ex.append(houses(52, 2340, 4, 11)); ex.append(houses(52, 2340, 33, 12))
for x in (320, 1540): ex.append(glasshouse(x, int(sbank(x) + 14)))
ex = [e for e in ex if e]

GS_KEEP = [tuple(c) for c in list(LineString(spline([(x, sbank(x) + 22) for x in range(60, 2341, 200)], 8)).buffer(34, cap_style=2).exterior.coords)[:-1]]
KEEP = [QUAY_PTS, cst_keep, GS_KEEP, keep_of(WALL_LS, 9)]
KEEP += [keep_of(RLS[k], 12) for k in RLS]

SPEC = dict(
  W=W, H=H, seed=1786, field_angle=-12, field_min_score=.9,
  rivers=[(RIV, RW),
          ([(1830,300),(1840,700),(1800,1000),(1805,1200),(1795,1340)], 12)],        # the Ouseburn
  canals=[], basins=[],
  quays=[QUAY_PTS],
  streets=STREETS,
  places=[ [(1040,1150),(1140,1150),(1140,1200),(1040,1200)] ] if False else [],
  yards=[ [(1030,730),(1190,730),(1190,850),(1030,850)] ],                          # St Nicholas churchyard
  keepouts=KEEP,
  town=[(1000,960,640,380),(1750,1150,300,130),(380,1170,120,130)],
  compass=(2270,230,70), scalebar=(1500,95),
  ground_extras=[
    X.hachures([(410,close_y(430)-40),(700,close_y(700)-40),(1000,close_y(1000)-40),(1300,close_y(1300)-40),(1560,close_y(1560)-40)], 1, 70, 14, .8),
    X.hachures([(420,1040),(700,975),(960,1000),(1200,1010),(1580,1060)], 1, 55, 12, .7),
    X.hachures([(460,860),(700,740),(920,720),(1200,700),(1440,730)], 1, 45, 11, .6),
    X.contour([(100,380),(200,330),(330,380),(300,520),(160,560)], 3, 22),
    X.contour([(1800,180),(1950,130),(2050,200),(1980,300),(1820,290)], 3, 20),
  ],
  extras=ex,
  props=[dict(asset="filler/cart", x=620, y=int(close_y(620))+22, s=1.0), dict(asset="filler/cart", x=1330, y=int(close_y(1330))+24, s=1.0),
         dict(asset="filler/lamp", x=1030, y=int(close_y(1030))-12, s=1.0), dict(asset="filler/cart", x=790, y=int(bank(790))-12, s=1.0),
         dict(asset="filler/tree", x=250, y=900, s=1.1), dict(asset="filler/tree", x=1700, y=300, s=1.2), dict(asset="filler/tree", x=800, y=470, s=1.0)],
  park=dict(name="Leazes Park", **{"from": 1848}, poly=[(1500,150),(1700,140),(1720,280),(1510,290)]),
  rails=[
    dict(name="Central", **{"from": 1839}, path=[(40,1150),(250,1150),(430,1152)],
         station=[(420,1130),(640,1130),(640,1175),(420,1175)]),
  ],
  plots=[
    P("fx_market_hall",1090,1185,"small","street","existing","The Guildhall and Sandhill market by the bridge foot.","filler/market_hall","fixture"),
    P("fx_chapel",500,975,"small","street","existing","Dissenters' meeting house.","filler/chapel","fixture"),
    P("fx_terrace_a",1470,880,"medium","street","existing","Terraced cottages, upper town.","filler/terrace_row","fixture"),
    # quay and staithes (wharf)
    P("quay_1",560,int(bank(560))-35,"small","canal","vacant","Quay west of the Close chares; keelmen's staithe alongside."),
    P("quay_2",850,int(bank(850))-35,"small","canal","existing","Merchant's warehouse on the quay.","warehouse"),
    P("quay_3",1250,int(bank(1250))-35,"small","canal","vacant","Sandhill quay, east of the bridge."),
    P("quay_4",1700,int(bank(1700))-35,"small","canal","vacant","Sandgate staithes, by the Ouseburn mouth."),
    # shipyards on the open banks
    P("shore_1",190,int(bank(190))-50,"medium","waterside","vacant","Skinner Burn shore, below the west staithes; shipwrights' ground."),
    P("shore_2",2230,int(bank(2230))-50,"medium","waterside","vacant","Ouseburn shore, east; shipyards and a ropery."),
    # town
    P("street_1",870,1180,"medium","street","vacant","Under the castle mount, off the Side."),
    P("street_2",700,820,"medium","street","vacant","Westgate frontage."),
    P("street_3",1440,1000,"medium","street","vacant","Pilgrim Street, upper side."),
    P("street_4",1420,765,"medium","street","vacant","Backland, upper Pilgrim Street."),
    # pits (pithead) along the waggonways, then fields
    P("edge_1",210,250,"medium","edge","vacant","Coal pit, west moor; waggonway to the Skinner Burn staithes.","colliery"),
    P("edge_2",190,700,"medium","edge","vacant","Pit on the west road, Benwell side."),
    P("edge_3",190,1000,"medium","edge","vacant","Pit above Skinner Burn; short waggonway."),
    P("edge_4",1220,200,"medium","edge","vacant","Pit on the town-moor side, Jesmond way."),
    P("edge_5",1700,430,"medium","edge","vacant","Pit on the east way, wagons to the Sandgate staithes."),
    P("edge_6",2240,600,"medium","edge","vacant","Pit towards Byker; long waggonway to the river."),
    P("edge_7",700,170,"large","edge","vacant","Enclosed fields north-west."),
    P("edge_8",2200,900,"large","edge","vacant","Fields beyond the Ouseburn."),
    P("moor",1000,300,"large","edge","unavailable","Town Moor; common pasture of the freemen, not for sale."),
  ],
  notes="Newcastle upon Tyne c.1780. Stylised, not traced. pithead plots (edge_1..edge_6) are coal pits on timber waggonways; wharf plots are on the paved quayside beside coal staithes; plot edge 'moor' is common land (unavailable, sim_id null). Gateshead on the south bank is a decorative sliver.",
)
for p in SPEC["plots"]:
    if p["id"] in ("edge_1","edge_2","edge_3","edge_4","edge_5","edge_6"): p["sim"] = "pithead"
