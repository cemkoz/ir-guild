"""Plan-view decorations shared by the newer city specs (ships, contours, weirs, wheels, ropewalks, cathedral, fortress). Palette only."""
import math, random
from shapely.geometry import Polygon, LineString, Point
from shapely.ops import unary_union
from city_lib import INK, SOFT, FAINT, PL, PD, SEA, PRUS, SAP, MAD, OCHRE, spline, poly_d, lines_d

def hatch(poly, step=6, ang=45, w=.6, col=SOFT, op=1.0):
    """Diagonal engraver's hatching clipped to a shapely polygon."""
    minx, miny, maxx, maxy = poly.bounds
    R = max(maxx - minx, maxy - miny) * 1.5; cx, cy = (minx + maxx) / 2, (miny + maxy) / 2
    a = math.radians(ang); segs = []; k = -R
    while k < R:
        x0, y0 = cx - R * math.cos(a) - k * math.sin(a), cy - R * math.sin(a) + k * math.cos(a)
        x1, y1 = cx + R * math.cos(a) - k * math.sin(a), cy + R * math.sin(a) + k * math.cos(a)
        segs.append(LineString([(x0, y0), (x1, y1)]).intersection(poly)); k += step
    return f'<path d="{lines_d(unary_union(segs))}" fill="none" stroke="{col}" stroke-width="{w}" stroke-opacity="{op}"/>'

def ship(x, y, ang=0, s=1.0, sails=True):
    """Small sailing vessel in plan: hull, deck line, mast and yards."""
    L = 38 * s; B = 9 * s
    hull = f'M{-L/2:.1f},0 Q{-L*.15:.1f},{-B:.1f} {L/2:.1f},0 Q{-L*.15:.1f},{B:.1f} {-L/2:.1f},0Z'
    o = f'<g transform="translate({x},{y}) rotate({ang})"><path d="{hull}" fill="{PL}" stroke="{INK}" stroke-width="1.1"/>'
    o += f'<path d="M{-L*.4:.1f},0 L{L*.42:.1f},0" stroke="{SOFT}" stroke-width=".6"/>'
    if sails:
        for mx in (-.12, .12):
            o += f'<path d="M{mx*L:.1f},{-B*1.7:.1f} L{mx*L:.1f},{B*1.7:.1f}" stroke="{INK}" stroke-width="1.2"/>'
    return o + '</g>'

def contour(pts, n=1, gap=14, op=.8):
    """Closed hill contour(s): the loop and concentric shrunk copies (shapely buffer)."""
    base = Polygon(spline(list(pts) + [pts[0], pts[1], pts[2]], 8)[8:-1] if len(pts) > 3 else pts).buffer(0)
    out = []
    for i in range(n):
        g = base.buffer(-gap * i)
        if g.is_empty: break
        out.append(f'<path d="{poly_d(g)}" fill="none" stroke="{SOFT}" stroke-opacity="{op}" stroke-width=".7"/>')
    return "".join(out)

def hachures(pts, side=1, n=20, ln=9, op=.45):
    """Short slope ticks hanging off a spline line (steep ground)."""
    ls = LineString(spline(pts, 10)); d = []
    for i in range(n):
        s = ls.length * (i + .5) / n; p = ls.interpolate(s); q = ls.interpolate(min(ls.length, s + 3))
        tx, ty = q.x - p.x, q.y - p.y; dd = math.hypot(tx, ty) or 1; nx, ny = -ty / dd * side, tx / dd * side
        l = ln * (.6 + .4 * ((i * 7) % 3) / 2)
        d.append(f"M{p.x:.1f},{p.y:.1f} L{p.x+nx*l:.1f},{p.y+ny*l:.1f}")
    return f'<path d="{"".join(d)}" fill="none" stroke="{SOFT}" stroke-opacity="{op}" stroke-width=".7"/>'

def weir(x, y, ang, w, s=1.0):
    """Weir across a river: an ink bar at angle `ang` (deg, along the bar) with fall ticks downstream."""
    a = math.radians(ang); ux, uy = math.cos(a), math.sin(a); nx, ny = -uy, ux
    x0, y0, x1, y1 = x - ux * w / 2, y - uy * w / 2, x + ux * w / 2, y + uy * w / 2
    d = f"M{x0:.1f},{y0:.1f} L{x1:.1f},{y1:.1f}"
    k = 5
    t = []
    for i in range(k + 1):
        px, py = x0 + (x1 - x0) * i / k, y0 + (y1 - y0) * i / k
        t.append(f"M{px:.1f},{py:.1f} L{px+nx*7:.1f},{py+ny*7:.1f}")
    return (f'<path d="{d}" stroke="{INK}" stroke-width="3.2" fill="none"/><path d="{d}" stroke="{PL}" stroke-width="1.2" fill="none"/>'
            f'<path d="{"".join(t)}" stroke="{PRUS}" stroke-width=".9" fill="none"/>')

def wheel(x, y, r=7):
    """Water wheel seen from above: a paddle drum in a small pit."""
    sp = "".join(f"M{x-r:.1f},{y+i:.1f} L{x+r:.1f},{y+i:.1f}" for i in (-3, 0, 3))
    return (f'<rect x="{x-r-2:.1f}" y="{y-r:.1f}" width="{2*r+4}" height="{2*r}" fill="{PL}" stroke="{INK}" stroke-width="1.2"/>'
            f'<rect x="{x-r:.1f}" y="{y-r+2:.1f}" width="{2*r}" height="{2*r-4}" fill="{SEA}" stroke="{INK}" stroke-width=".8"/>'
            f'<path d="{sp}" stroke="{INK}" stroke-width="1" fill="none"/>')

def ropewalk(x0, y0, x1, y1, w=9):
    """Long narrow shed with a track line; returns (svg, keepout polygon)."""
    dx, dy = x1 - x0, y1 - y0; L = math.hypot(dx, dy); nx, ny = -dy / L * w / 2, dx / L * w / 2
    pts = [(x0 + nx, y0 + ny), (x1 + nx, y1 + ny), (x1 - nx, y1 - ny), (x0 - nx, y0 - ny)]
    svg = (f'<path d="{poly_d(Polygon(pts))}" fill="{PL}" stroke="{INK}" stroke-width="1.2"/>'
           f'<path d="M{x0:.1f},{y0:.1f} L{x1:.1f},{y1:.1f}" stroke="{SOFT}" stroke-width=".7" stroke-dasharray="6 4"/>')
    kp = Polygon(pts).buffer(14).exterior.coords
    return svg, [tuple(c) for c in list(kp)[:-1]]

def cathedral(cx, cy, s=1.0):
    """Original domed cathedral, plan only: cruciform footprint, octagonal-ringed dome, twin western towers, portico."""
    def R(x0, y0, x1, y1): return Polygon([(cx + x0 * s, cy + y0 * s), (cx + x1 * s, cy + y0 * s), (cx + x1 * s, cy + y1 * s), (cx + x0 * s, cy + y1 * s)])
    body = unary_union([R(-100, -22, 96, 22), R(-26, -62, 26, 62), R(96, -14, 110, 14)])
    o = [f'<path d="{poly_d(body)}" fill="{PD}" stroke="{INK}" stroke-width="2"/>', hatch(body, 5, 45, .55)]
    # aisle line and window ticks
    o.append(f'<path d="{poly_d(R(-96,-17,92,17))}" fill="none" stroke="{SOFT}" stroke-width=".7"/>')
    # western towers + portico
    for ty in (-30, 30):
        t = R(-122, ty - 12, -98, ty + 12); o.append(f'<path d="{poly_d(t)}" fill="{PL}" stroke="{INK}" stroke-width="1.8"/>')
        o.append(f'<path d="{poly_d(R(-117,ty-7,-103,ty+7))}" fill="none" stroke="{SOFT}" stroke-width=".7"/>')
    por = R(-134, -16, -122, 16); o.append(f'<path d="{poly_d(por)}" fill="{PL}" stroke="{INK}" stroke-width="1.4"/>')
    o.append("".join(f'<circle cx="{cx-134*s:.1f}" cy="{cy+k*s:.1f}" r="1.5" fill="{INK}"/>' for k in (-12, -6, 0, 6, 12)))
    # dome: stepped rings, ribs, lantern
    r = 30 * s
    o.append(f'<circle cx="{cx}" cy="{cy}" r="{r*1.08:.1f}" fill="{PL}" stroke="{INK}" stroke-width="2"/>')
    o.append(f'<circle cx="{cx}" cy="{cy}" r="{r*.78:.1f}" fill="none" stroke="{INK}" stroke-width="1.2"/>')
    o.append(f'<circle cx="{cx}" cy="{cy}" r="{r*.42:.1f}" fill="{PL}" stroke="{INK}" stroke-width="1.2"/>')
    rib = "".join(f"M{cx+r*.42*math.cos(a):.1f},{cy+r*.42*math.sin(a):.1f} L{cx+r*1.08*math.cos(a):.1f},{cy+r*1.08*math.sin(a):.1f}" for a in (i * math.pi / 12 for i in range(24)))
    o.append(f'<path d="{rib}" stroke="{SOFT}" stroke-width=".6" fill="none"/>')
    # shade on lower-right half of dome
    o.append(f'<path d="M{cx+r*1.08*math.cos(-.78):.1f},{cy+r*1.08*math.sin(-.78):.1f} A{r*1.08:.1f},{r*1.08:.1f} 0 0 1 {cx+r*1.08*math.cos(2.36):.1f},{cy+r*1.08*math.sin(2.36):.1f}" fill="none" stroke="{INK}" stroke-width="3"/>')
    o.append(f'<circle cx="{cx}" cy="{cy}" r="{r*.14:.1f}" fill="{INK}"/>')
    kp = body.buffer(12 * s).union(Point(cx, cy).buffer(r * 1.3)).union(R(-146, -40, -90, 40)).convex_hull
    return '<g id="cathedral">' + "".join(o) + '</g>', [tuple(c) for c in list(kp.exterior.coords)[:-1]]

def fortress(cx, cy, s=1.0):
    """Original royal fortress precinct: moat, hatched outer ward, inner wall with round towers, central keep. Returns (svg, keepout)."""
    rnd = random.Random(7)
    outer = Polygon([(cx - 150 * s, cy - 92 * s), (cx - 20 * s, cy - 104 * s), (cx + 140 * s, cy - 96 * s), (cx + 152 * s, cy + 70 * s), (cx + 20 * s, cy + 98 * s), (cx - 148 * s, cy + 90 * s)])
    moat = outer.buffer(16 * s, join_style=1)
    inner = Polygon([(cx - 84 * s, cy - 56 * s), (cx + 82 * s, cy - 58 * s), (cx + 86 * s, cy + 44 * s), (cx - 82 * s, cy + 46 * s)])
    o = [f'<path d="{poly_d(moat)}" fill="{SEA}" stroke="{INK}" stroke-width="1.6"/>',
         f'<path d="{poly_d(moat.buffer(-5))}" fill="none" stroke="{PRUS}" stroke-opacity=".6" stroke-width=".8"/>',
         f'<path d="{poly_d(outer)}" fill="{PD}" stroke="{INK}" stroke-width="2.4"/>', hatch(outer.difference(inner.buffer(4)), 5, 45, .55),
         f'<path d="{poly_d(inner)}" fill="{PL}" stroke="{INK}" stroke-width="2.4"/>', hatch(inner.buffer(-10).difference(Polygon([(cx-30*s,cy-24*s),(cx+30*s,cy-24*s),(cx+30*s,cy+14*s),(cx-30*s,cy+14*s)]).buffer(8)), 8, 45, .5, SOFT, .6)]
    for (x, y) in list(outer.exterior.coords)[:-1] + list(inner.exterior.coords)[:-1]:
        o.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{7*s:.1f}" fill="{PL}" stroke="{INK}" stroke-width="1.8"/>')
    keep = Polygon([(cx - 30 * s, cy - 24 * s), (cx + 30 * s, cy - 24 * s), (cx + 30 * s, cy + 14 * s), (cx - 30 * s, cy + 14 * s)])
    o.append(f'<path d="{poly_d(keep)}" fill="{PL}" stroke="{INK}" stroke-width="2.2"/>')
    for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        o.append(f'<rect x="{cx+sx*30*s-6*s:.1f}" y="{cy+(sy*19*s-5*s) + (-5*s if sy<0 else 0):.1f}" width="{12*s:.1f}" height="{12*s:.1f}" fill="{PL}" stroke="{INK}" stroke-width="1.6"/>')
    o.append(f'<rect x="{cx-18*s:.1f}" y="{cy-14*s:.1f}" width="{36*s:.1f}" height="{20*s:.1f}" fill="none" stroke="{SOFT}" stroke-width=".7"/>')
    return '<g id="fortress">' + "".join(o) + '</g>', [tuple(c) for c in list(moat.buffer(8).exterior.coords)[:-1]]

def claypit(cx, cy, r=36, n=3):
    """Brick-field: irregular pits with spoil heaps and drying hacks."""
    rnd = random.Random(int(cx + cy)); o = []
    for i in range(n):
        x, y = cx + rnd.uniform(-r, r) * .8, cy + rnd.uniform(-r, r) * .4; rx, ry = rnd.uniform(14, 22), rnd.uniform(8, 13)
        o.append(f'<ellipse cx="{x:.1f}" cy="{y:.1f}" rx="{rx:.1f}" ry="{ry:.1f}" fill="{SEA}" fill-opacity=".8" stroke="{INK}" stroke-width="1.2"/>'
                 f'<ellipse cx="{x+3:.1f}" cy="{y+3:.1f}" rx="{rx+5:.1f}" ry="{ry+4:.1f}" fill="none" stroke="{SOFT}" stroke-width=".6" stroke-dasharray="3 2"/>')
    for i in range(6):
        x = cx - r + i * 14; o.append(f'<rect x="{x:.1f}" y="{cy+r*.55:.1f}" width="10" height="4" fill="{MAD}" fill-opacity=".4" stroke="{INK}" stroke-width=".7"/>')
    return "".join(o)
