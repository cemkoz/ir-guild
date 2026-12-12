#!/usr/bin/env python3 -I
"""Generate client/assets/map/{britain.svg, britain_land_only.svg, britain_layout.json}.
Run: python3 -I tools/art/make_map.py <land10.geojson> <out_dir>
Natural Earth 1:10m land (public domain). Input is treated as untrusted data (json only)."""
import json, math, random, sys
from shapely.geometry import shape, box, Polygon, MultiPolygon, LineString, Point
from shapely.ops import unary_union

SRC, OUT = sys.argv[1], sys.argv[2]
INK, INK_SOFT, PAPER, PAPER_L, EDGE = "#2B2420", "#5A4E44", "#EFE6D2", "#F7F1E3", "#C9B892"
SEA, LAND, PRUS, MAD, GILT, VERM = "#B7C6C4", "#DCD0AC", "#2F4F6F", "#8E2F3A", "#B08D3C", "#B5432F"
W, H = 1600, 2000
FR = 52  # inner frame inset
LON0, LAT0, LATC, S = -3.5, 54.5, 55.3, 165.0   # S = px per degree of latitude
KX = math.cos(math.radians(LAT0))

def proj(lon, lat):
    return (W / 2 + (lon - LON0) * KX * S, H / 2 - (lat - LATC) * S)

# ---- land -------------------------------------------------------------
d = json.load(open(SRC))
clip = box(-11.2, 49.2, 6.0, 61.3)
parts = []
for f in d["features"]:
    g = shape(f["geometry"]).intersection(clip)
    if not g.is_empty:
        parts.append(g)
land_ll = unary_union(parts)
polys = []
for p in (land_ll.geoms if hasattr(land_ll, "geoms") else [land_ll]):
    if isinstance(p, MultiPolygon):
        polys += list(p.geoms)
    elif isinstance(p, Polygon):
        polys.append(p)
def pp(poly):
    return Polygon([proj(*c) for c in poly.exterior.coords], [[proj(*c) for c in r.coords] for r in poly.interiors])
land = unary_union([pp(p) for p in polys])
land = land.intersection(box(FR, FR, W - FR, H - FR)).simplify(0.9, preserve_topology=True)
geoms = list(land.geoms) if hasattr(land, "geoms") else [land]
geoms = [g for g in geoms if g.area > 14]          # drop specks
land = unary_union(geoms)
frame = box(FR, FR, W - FR, H - FR)

def ring_d(coords, close=True):
    pts = list(coords)
    s = "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts)
    return s + ("Z" if close else "")
def poly_d(g):
    out = [ring_d(g.exterior.coords)]
    out += [ring_d(r.coords) for r in g.interiors]
    return " ".join(out)
land_d = " ".join(poly_d(g) for g in geoms)

# ---- water-lining -----------------------------------------------------
lining = []
for dist, op, wd in [(7, .70, 1.1), (15, .52, 1.0), (25, .38, .9), (37, .24, .9)]:
    b = land.buffer(dist, resolution=4, join_style=1).simplify(1.2)
    b = b.intersection(frame.buffer(-4))
    bg = list(b.geoms) if hasattr(b, "geoms") else [b]
    dd = []
    for g in bg:
        if g.geom_type != "Polygon" or g.area < 400: continue
        for r in [g.exterior] + list(g.interiors):
            ls = r.intersection(frame.buffer(-6))     # keep only rings inside the frame
            segs = list(ls.geoms) if hasattr(ls, "geoms") else [ls]
            for s in segs:
                if s.geom_type == "LineString" and s.length > 25:
                    dd.append(ring_d(s.coords, False))
    lining.append((op, wd, " ".join(dd)))

# ---- relief hachures --------------------------------------------------
random.seed(1770)
ridges = [
 [(-2.35,55.0),(-2.2,54.7),(-2.3,54.5),(-2.1,54.2),(-2.1,53.9),(-1.95,53.6),(-1.85,53.3),(-1.8,53.1)],
 [(-3.2,54.6),(-3.0,54.45),(-3.1,54.35)],
 [(-4.1,53.1),(-3.9,53.05)],
 [(-3.95,52.95),(-3.8,52.7),(-3.6,52.4),(-3.5,52.1),(-3.6,51.9)],
 [(-3.6,51.88),(-3.2,51.88),(-2.9,51.9)],
 [(-4.4,55.2),(-3.6,55.4),(-3.0,55.4),(-2.4,55.45)],
 [(-5.2,57.0),(-4.6,56.7),(-4.0,56.8),(-3.5,56.95),(-3.1,57.05)],
 [(-4.9,56.4),(-4.2,56.55),(-3.7,56.7)],
 [(-5.0,57.5),(-4.8,58.0),(-4.6,58.3)],
 [(-4.0,50.6),(-3.9,50.55)], [(-3.8,51.15),(-3.5,51.15)], [(-2.2,51.85),(-2.0,52.1)],
 [(-0.9,54.4),(-0.8,54.3)], [(-6.35,53.15),(-6.3,52.95)], [(-6.0,54.15),(-5.95,54.1)],
 [(-9.7,52.0),(-9.2,51.95)], [(-9.8,53.55),(-9.5,53.55)], [(-8.1,54.9),(-8.3,54.8)],
 [(-6.1,54.95),(-6.15,54.75)], [(-3.7,50.45),(-3.6,50.45)],
]
rel = []
for rg in ridges:
    pts = [proj(*c) for c in rg]
    ls = LineString(pts)
    n = max(2, int(ls.length / 6))
    for i in range(n + 1):
        t = i / n
        c = ls.interpolate(t, normalized=True); c2 = ls.interpolate(min(1, t + .01), normalized=True)
        c1 = ls.interpolate(max(0, t - .01), normalized=True)
        dx, dy = c2.x - c1.x, c2.y - c1.y; l = math.hypot(dx, dy) or 1
        nx, ny = -dy / l, dx / l
        for side in (-1, 1):
            for k in range(2):
                off = random.uniform(0, 7) + k * 5
                ln = random.uniform(8, 14) - k * 2
                x0 = c.x + nx * side * off * .3 + random.uniform(-3, 3)
                y0 = c.y + ny * side * off * .3 + random.uniform(-3, 3)
                x1, y1 = x0 + nx * side * ln, y0 + ny * side * ln
                if land.buffer(-4).contains(Point(x0, y0)) and land.buffer(-4).contains(Point(x1, y1)):
                    rel.append(f"M{x0:.1f},{y0:.1f}L{x1:.1f},{y1:.1f}")
relief_d = "".join(rel)

# ---- ornaments --------------------------------------------------------
def cartouche(cx, cy, rx, ry):
    o = []
    # laurel leaves around a rope oval
    n = 30
    for i in range(n):
        a = 2 * math.pi * i / n
        x, y = cx + (rx + 14) * math.cos(a), cy + (ry + 14) * math.sin(a)
        rot = math.degrees(a) + 90
        for s, off in ((1, 6), (-1, -6)):
            o.append(f'<ellipse cx="0" cy="{-off*1.0:.0f}" rx="3.2" ry="8" transform="translate({x:.1f},{y:.1f}) rotate({rot + s*40:.0f})" fill="#6F7F3F" stroke="{INK}" stroke-width="1"/>')
    o.append(f'<ellipse cx="{cx}" cy="{cy}" rx="{rx+14}" ry="{ry+14}" fill="none" stroke="{INK}" stroke-width="1.5"/>')
    # rope: thick ochre ellipse crossed with dashes
    o.append(f'<ellipse cx="{cx}" cy="{cy}" rx="{rx+4}" ry="{ry+4}" fill="{PAPER_L}" stroke="{INK}" stroke-width="2"/>')
    o.append(f'<ellipse cx="{cx}" cy="{cy}" rx="{rx-3}" ry="{ry-3}" fill="none" stroke="#C3913A" stroke-width="7"/>')
    o.append(f'<ellipse cx="{cx}" cy="{cy}" rx="{rx-3}" ry="{ry-3}" fill="none" stroke="{INK}" stroke-width="7" stroke-dasharray="1.4 5.6" opacity=".8"/>')
    o.append(f'<ellipse cx="{cx}" cy="{cy}" rx="{rx+1}" ry="{ry+1}" fill="none" stroke="{INK}" stroke-width="1.2"/>')
    o.append(f'<ellipse cx="{cx}" cy="{cy}" rx="{rx-7}" ry="{ry-7}" fill="{PAPER_L}" stroke="{INK}" stroke-width="1.2"/>')
    o.append(f'<ellipse cx="{cx}" cy="{cy}" rx="{rx-13}" ry="{ry-13}" fill="none" stroke="{INK_SOFT}" stroke-width=".8"/>')
    # ribbon bow at bottom
    by = cy + ry + 14
    o.append(f'<path d="M{cx-4},{by} q-26,-12 -40,6 q12,2 22,8 q-16,4 -26,16 q22,-4 36,-10 M{cx+4},{by} q26,-12 40,6 q-12,2 -22,8 q16,4 26,16 q-22,-4 -36,-10" fill="{MAD}" stroke="{INK}" stroke-width="1.2" stroke-linejoin="round"/>')
    o.append(f'<circle cx="{cx}" cy="{by+2}" r="6" fill="{MAD}" stroke="{INK}" stroke-width="1.5"/>')
    return f'<g id="cartouche">' + "".join(o) + "</g>"

def compass(cx, cy, R):
    o = [f'<circle cx="{cx}" cy="{cy}" r="{R*1.12:.0f}" fill="{PAPER_L}" fill-opacity=".55" stroke="{INK}" stroke-width="1.5"/>',
         f'<circle cx="{cx}" cy="{cy}" r="{R*1.04:.0f}" fill="none" stroke="{INK}" stroke-width=".8"/>']
    for i in range(32):                           # degree ticks
        a = math.radians(i * 11.25); r1 = R * 1.04; r2 = R * (1.12 if i % 4 == 0 else 1.08)
        o.append(f'<line x1="{cx+r1*math.sin(a):.1f}" y1="{cy-r1*math.cos(a):.1f}" x2="{cx+r2*math.sin(a):.1f}" y2="{cy-r2*math.cos(a):.1f}" stroke="{INK}" stroke-width="1" stroke-linecap="round"/>')
    def star(rad, wid, ang, wash):
        a = math.radians(ang); s, c = math.sin(a), math.cos(a)
        tip = (cx + rad * s, cy - rad * c); w = wid
        l = (cx - w * c, cy - w * s); r = (cx + w * c, cy + w * s)
        left = f'M{cx},{cy} L{l[0]:.1f},{l[1]:.1f} L{tip[0]:.1f},{tip[1]:.1f}Z'
        right = f'M{cx},{cy} L{r[0]:.1f},{r[1]:.1f} L{tip[0]:.1f},{tip[1]:.1f}Z'
        return (f'<path d="{left}" fill="{PAPER_L}" stroke="{INK}" stroke-width="1.2" stroke-linejoin="round"/>'
                f'<path d="{right}" fill="{wash}" stroke="{INK}" stroke-width="1.2" stroke-linejoin="round"/>')
    for ang in (45, 135, 225, 315):
        o.append(star(R * .62, R * .09, ang, INK_SOFT))
    for ang in (0, 90, 180, 270):
        o.append(star(R * (1.0 if ang == 0 else .88), R * .13, ang, MAD if ang == 0 else INK))
    o.append(f'<circle cx="{cx}" cy="{cy}" r="{R*.1:.1f}" fill="{PAPER_L}" stroke="{INK}" stroke-width="1.5"/>')
    # fleur-like finial on north
    fy = cy - R * 1.0
    o.append(f'<path d="M{cx},{fy-2:.1f} q-9,-6 -6,-16 q5,5 6,9 q1,-4 6,-9 q3,10 -6,16Z" transform="translate(0,-4)" fill="{INK}" stroke="{INK}" stroke-width="1" stroke-linejoin="round"/>')
    return '<g id="compass_rose">' + "".join(o) + "</g>"

def scalebar(x, y, n=5, bw=47.7, h=9):
    o = []
    for i in range(n):
        o.append(f'<rect x="{x+i*bw:.1f}" y="{y}" width="{bw}" height="{h}" fill="{INK if i%2==0 else PAPER_L}" stroke="{INK}" stroke-width="1.2"/>')
    for i in range(n + 1):
        o.append(f'<line x1="{x+i*bw:.1f}" y1="{y-6}" x2="{x+i*bw:.1f}" y2="{y}" stroke="{INK}" stroke-width="1.2" stroke-linecap="round"/>')
    o.append(f'<line x1="{x}" y1="{y+h+5}" x2="{x+n*bw:.1f}" y2="{y+h+5}" stroke="{INK_SOFT}" stroke-width=".8"/>')
    return '<g id="scale_bar">' + "".join(o) + "</g>"

def border():
    o = [f'<rect x="{FR-18}" y="{FR-18}" width="{W-2*FR+36}" height="{H-2*FR+36}" fill="none" stroke="{INK}" stroke-width="3.5"/>',
         f'<rect x="{FR-8}" y="{FR-8}" width="{W-2*FR+16}" height="{H-2*FR+16}" fill="none" stroke="{INK}" stroke-width="1"/>',
         f'<rect x="{FR}" y="{FR}" width="{W-2*FR}" height="{H-2*FR}" fill="none" stroke="{INK}" stroke-width="1.5"/>']
    # alternating-tick graticule bar inside the frame (every degree-ish)
    step = S * KX
    x = FR
    k = 0
    while x < W - FR - 1:
        nx = min(x + step / 2, W - FR)
        o.append(f'<rect x="{x:.1f}" y="{FR-8}" width="{nx-x:.1f}" height="8" fill="{INK if k%2==0 else PAPER}" stroke="{INK}" stroke-width=".8"/>')
        o.append(f'<rect x="{x:.1f}" y="{H-FR}" width="{nx-x:.1f}" height="8" fill="{INK if k%2==1 else PAPER}" stroke="{INK}" stroke-width=".8"/>')
        x = nx; k += 1
    y = FR; k = 0
    while y < H - FR - 1:
        ny = min(y + S / 2, H - FR)
        o.append(f'<rect x="{FR-8}" y="{y:.1f}" width="8" height="{ny-y:.1f}" fill="{INK if k%2==0 else PAPER}" stroke="{INK}" stroke-width=".8"/>')
        o.append(f'<rect x="{W-FR}" y="{y:.1f}" width="8" height="{ny-y:.1f}" fill="{INK if k%2==1 else PAPER}" stroke="{INK}" stroke-width=".8"/>')
        y = ny; k += 1
    return '<g id="frame">' + "".join(o) + "</g>"

# ---- assemble ---------------------------------------------------------
def build(full):
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}">']
    if full:
        s.append(f'<g id="sea"><rect id="sea-fill" x="0" y="0" width="{W}" height="{H}" fill="{SEA}"/></g>')
        s.append('<g id="water_lining" fill="none" stroke="#2F4F6F" stroke-linecap="round" stroke-linejoin="round">')
        for op, wd, dd in lining:
            s.append(f'<path d="{dd}" stroke-opacity="{op}" stroke-width="{wd}"/>')
        s.append('</g>')
    s.append('<g id="land">')
    s.append(f'<path id="land-fill" d="{land_d}" fill="{LAND}" fill-rule="evenodd"/>')
    if full:
        s.append(f'<path id="relief" d="{relief_d}" fill="none" stroke="{INK_SOFT}" stroke-width=".85" stroke-linecap="round" stroke-opacity=".85"/>')
    s.append(f'<path id="coastline" d="{land_d}" fill="none" stroke="{INK}" stroke-width="1.5" stroke-linejoin="round" stroke-linecap="round"/>')
    s.append('</g>')
    if full:
        s.append(border())
        s.append(cartouche(1340, 330, 150, 105))
        s.append(compass(260, 1760, 100))
        s.append(scalebar(150, 1900))
    s.append('</svg>')
    return "\n".join(s)

open(f"{OUT}/britain.svg", "w").write(build(True))
open(f"{OUT}/britain_land_only.svg", "w").write(build(False))

# ---- layout json ------------------------------------------------------
C = [  # id, name, lat, lon, tier
("london","London",51.507,-0.128,"metropolis"),
("manchester","Manchester",53.483,-2.244,"great_town"),("birmingham","Birmingham",52.480,-1.898,"great_town"),
("liverpool","Liverpool",53.408,-2.992,"great_town"),("sheffield","Sheffield",53.381,-1.470,"great_town"),
("bristol","Bristol",51.454,-2.588,"great_town"),("newcastle","Newcastle upon Tyne",54.978,-1.617,"great_town"),
("leeds","Leeds",53.800,-1.549,"great_town"),("glasgow","Glasgow",55.864,-4.252,"great_town"),
("edinburgh","Edinburgh",55.953,-3.188,"great_town"),("dublin","Dublin",53.349,-6.260,"great_town"),
("hull","Kingston upon Hull",53.744,-0.336,"borough"),("norwich","Norwich",52.629,1.293,"borough"),
("nottingham","Nottingham",52.954,-1.150,"borough"),("leicester","Leicester",52.637,-1.131,"borough"),
("stoke","Stoke (the Potteries)",53.003,-2.179,"borough"),("bradford","Bradford",53.795,-1.759,"borough"),
("plymouth","Plymouth",50.372,-4.143,"borough"),("portsmouth","Portsmouth",50.819,-1.088,"borough"),
("dundee","Dundee",56.462,-2.971,"borough"),("aberdeen","Aberdeen",57.149,-2.094,"borough"),
("belfast","Belfast",54.597,-5.930,"borough"),("cork","Cork",51.898,-8.470,"borough"),
("bath","Bath",51.381,-2.360,"borough"),("york","York",53.959,-1.082,"borough"),
("merthyr_tydfil","Merthyr Tydfil",51.748,-3.378,"town"),("swansea","Swansea",51.621,-3.944,"town"),
("cardiff","Cardiff",51.481,-3.179,"town"),("coalbrookdale","Coalbrookdale",52.628,-2.485,"town"),
("halifax","Halifax",53.722,-1.863,"town"),("oldham","Oldham",53.541,-2.111,"town"),
("preston","Preston",53.763,-2.703,"town"),("derby","Derby",52.923,-1.476,"town"),
("wolverhampton","Wolverhampton",52.587,-2.129,"town"),("carlisle","Carlisle",54.892,-2.933,"town"),
]
cities = []
for i, n, la, lo, t in C:
    x, y = proj(lo, la)
    cities.append(dict(id=i, name=n, lat=la, lon=lo, x=round(x, 1), y=round(y, 1), tier=t, mvp=i in ("london","manchester","birmingham","liverpool","sheffield")))
lay = dict(
  viewBox=[0, 0, W, H],
  projection=dict(type="equirectangular_cos_lat0", lon0=LON0, lat0=LAT0, lat_center_y=LATC, px_per_degree_lat=S,
    note="x = 800 + (lon-lon0)*cos(lat0)*S ; y = 1000 - (lat-lat_center_y)*S. lat_center_y (55.3) only shifts y so Scilly..Shetland fit; cos uses lat0 (54.5).",
    cos_lat0=round(KX, 6)),
  function="x = 800 + (lon + 3.5) * 0.580703 * 165 ; y = 1000 - (lat - 55.3) * 165",
  inner_frame_inset=FR,
  scale_bar=dict(x=150, y=1900, blocks=5, block_px=47.7, total_miles=100, note="no numbers; client may label"),
  title_slot=dict(cx=1340, cy=330, rx=137, ry=92, note="cartouche interior, client draws title here"),
  marker_tiers=dict(metropolis="city_metropolis.svg", great_town="city_great_town.svg", borough="city_borough.svg", town="city_town.svg"),
  cities=cities)
json.dump(lay, open(f"{OUT}/britain_layout.json", "w"), indent=1)
print("ok", len(land_d), len(relief_d), [len(l[2]) for l in lining])
