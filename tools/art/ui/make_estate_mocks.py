#!/usr/bin/env python3
"""Mocks for family country seats (Cem, 2026-12-13): each family's country estate shown on the Britain map; clicking one
opens the family in a country-house setting, every person in the room that says what they are doing (running works,
at school, out for the season, away managing, in Parliament), the dead in the gallery and daughters married out as
letters on the hall table. Data per the family thread: FamilySnapshot (House none/building/built, LandFarthings,
LandRentLastYear, Rank, Title, Seats, Magistrate, StatusTrendMilli) and PersonSnapshot (Role, Age, Education, Manages,
ApprenticeIndustry, KnowHowPermille, Traits, Eligible, Kin). The map position assumes a new FamilySnapshot.Seat
(county near the firm's town), to be added once Cem approves.
Writes client/assets/ui/_mock_estate_{map,house}.html; render: node tools/art/render.js --sheet <png> <html> 1920.
MOCK numbers and names only."""
import importlib.util, pathlib
from PIL import Image, ImageDraw
HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[2]
spec = importlib.util.spec_from_file_location("lm", HERE / "make_logistics_mocks.py")
lm = importlib.util.module_from_spec(spec); spec.loader.exec_module(lm)
UI, CSS, EXTRA, MORE, TOP = lm.UI, lm.CSS, lm.EXTRA, lm.MORE, lm.TOP
TOP = TOP.replace("YOUR FAMILY FIRM", "ASHWORTH &amp; SONS")

# Portrait crops from the widget review sheet (Portrait.cs renders these in game).
SRC = ROOT / "docs/art/reviews/2026-12-13/family-portraits.png"
OUT = UI / "_mock_estate"; OUT.mkdir(exist_ok=True); (OUT / ".gdignore").touch()
NAMES = ["father", "mother", "son21", "daughter17", "son8", "daughter6", "grandfather", "squire", "dowager"]
_im = Image.open(SRC)
for row, y in ((0, 12), (1, 224)):
    for i, n in enumerate(NAMES):
        x = int(22 + 164.4 * i)
        c = _im.crop((x, y, x + 158, y + 190)).convert("RGBA")
        for corner in ((0, 0), (157, 0), (0, 189), (157, 189), (79, 0), (79, 189)):  # paper around the oval -> transparent
            ImageDraw.floodfill(c, corner, (0, 0, 0, 0), thresh=40)
        c.save(OUT / f"{n}_{row}.png")
def P(n, row=1): return f"_mock_estate/{n}_{row}.png"

STYLE = """
.side{position:absolute;right:28px;top:84px;bottom:24px;width:560px;background:#EFE6D2;border:2px solid #2B2420;outline:5px solid #4A4440;padding:14px 22px;overflow:hidden}
.tabs{display:flex;border-bottom:1.5px solid #2B2420;margin-bottom:10px}.tabs span{padding:6px 12px;font:400 17px Caslon;color:#5A4E44}.tabs .on{color:#2B2420;border:1.5px solid #2B2420;border-bottom:none;background:#F7F1E3;margin-bottom:-1.5px}
.h1{font:700 28px Caslon}.sub{font:500 12px Franklin;letter-spacing:.08em;text-transform:uppercase;color:#5A4E44;margin:12px 0 5px}
.er{display:flex;align-items:center;gap:12px;padding:8px 10px;border-bottom:1px solid #D8CBAA;background:#FBF6E8}
.er .cr{width:34px;height:40px;flex:none}.er .nm{flex:1}.er .nm b{font:700 19px Caslon;display:block}.er .nm small{font:italic 15px Caslon;color:#5A4E44}
.er .fg{text-align:right;font:700 18px Caslon;font-variant-numeric:tabular-nums lining-nums;white-space:nowrap}.er .fg small{display:block;font:italic 13px Caslon;color:#8C7E6E}
.er.you{background:#F6EBCB;border-left:4px solid #B08D3C}
.stt{display:inline-block;font:500 11px Franklin;letter-spacing:.07em;text-transform:uppercase;padding:1px 7px;border:1px solid;margin-left:6px;vertical-align:2px}
.stt.sb{color:#346454;border-color:#346454}.stt.sbw{color:#8A6A22;border-color:#B08D3C;background:#F6EBCB}.stt.sn{color:#8C7E6E;border-color:#C9B892}
.card{position:absolute;background:#FBF6E8;border:1.5px solid #2B2420;box-shadow:5px 5px 0 rgba(43,36,32,.25);padding:12px 16px;font-size:18px;width:400px}
.kv{display:grid;grid-template-columns:auto 1fr;gap:4px 16px;align-items:baseline;font-size:17px}.kv span:nth-child(odd){color:#5A4E44;font:italic 16px Caslon}
.kv span:nth-child(even){text-align:right;font-variant-numeric:tabular-nums lining-nums}
.bar{height:8px;background:#E2D5B8;position:relative}.bar b{position:absolute;left:0;top:0;bottom:0;background:#2F4F6F}
.lnk{color:#2F4F6F;border-bottom:1.5px dotted #2F4F6F}
.chip{display:inline-block;border:1px solid #8C7E6E;background:#F7F1E3;padding:1px 9px;font:400 15px Caslon;margin:0 4px 4px 0}
"""

def crest(fill, charge_fill="#B08D3C", w=34):
    return (f'<svg viewBox="0 0 34 40" width="{w}"><path d="M2 2h30v16c0 11-8 17-15 20C10 35 2 29 2 18z" fill="{fill}" stroke="#2B2420" stroke-width="1.6"/>'
            f'<circle cx="17" cy="17" r="5.5" fill="{charge_fill}" stroke="#2B2420" stroke-width="1"/></svg>')

# ---- estate glyph on the map: house elevation in a park oval ----
def seat_glyph(x, y, s=1.0, state="built", you=False, fill="#8E2F3A"):
    park = (f'<ellipse cx="0" cy="8" rx="44" ry="20" fill="#A7B07A" fill-opacity=".55" stroke="#6F7F3F" stroke-width="1.2" stroke-dasharray="3 2"/>'
            + "".join(f'<circle cx="{dx}" cy="{dy}" r="4.5" fill="#6F7F3F" stroke="#2B2420" stroke-width=".8"/>' for dx, dy in ((-34, 6), (-26, 16), (30, 4), (36, 14), (22, 20))))
    if state == "building":
        house = ('<rect x="-20" y="-6" width="40" height="18" fill="#EFE6D2" stroke="#2B2420" stroke-width="1.4" stroke-dasharray="4 2"/>'
                 '<path d="M-24 14V-14M24 14V-14M-24 -10H24M-24 2H24M-24-10L-12 2M12 2L24-10" stroke="#7A5434" stroke-width="1.6" fill="none"/>'
                 '<rect x="-20" y="4" width="16" height="8" fill="#E8DCC0" stroke="#2B2420" stroke-width="1"/>')
    else:
        house = ('<rect x="-28" y="-2" width="12" height="14" fill="#E8DCC0" stroke="#2B2420" stroke-width="1.2"/><rect x="16" y="-2" width="12" height="14" fill="#E8DCC0" stroke="#2B2420" stroke-width="1.2"/>'
                 '<rect x="-16" y="-10" width="32" height="22" fill="#F2EAD6" stroke="#2B2420" stroke-width="1.4"/>'
                 '<path d="M-9-10L0-17L9-10z" fill="#F2EAD6" stroke="#2B2420" stroke-width="1.2"/>'
                 + "".join(f'<path d="M{dx} -10V12" stroke="#2B2420" stroke-width="1"/>' for dx in (-6, -2, 2, 6))
                 + "".join(f'<rect x="{dx}" y="-6" width="3" height="4" fill="#4A4440"/><rect x="{dx}" y="2" width="3" height="4" fill="#4A4440"/>' for dx in (-14, -11, 8, 11)))
    flag = (f'<path d="M0-17V-34" stroke="#2B2420" stroke-width="1.4"/><path d="M0-34h16l-4 5 4 5H0z" fill="{fill}" stroke="#2B2420" stroke-width="1"/>')
    ring = '<ellipse cx="0" cy="8" rx="52" ry="27" fill="none" stroke="#B08D3C" stroke-width="3"/>' if you else ""
    return f'<g transform="translate({x},{y}) scale({s})">{ring}{park}{house}{flag}</g>'

# Britain map crop (britain_layout.json projection) around the cotton and iron districts.
CX0, CY0, K = 650, 1108, 2.4
def to_scr(lon, lat=None):
    if lat is None: x, y = lon   # already in map units
    else: x = 800 + (lon + 3.5) * 0.580703 * 165; y = 1000 - (lat - 55.3) * 165
    return (x - CX0) * K, (y - CY0) * K
towns = [("Liverpool", -2.98, 53.41), ("Newcastle", -1.61, 54.97), ("Manchester", -2.24, 53.48), ("Sheffield", -1.47, 53.38), ("Birmingham", -1.90, 52.48)]
seats = [  # name, family, (x, y) in map units, state, you, colour, scale -- a county near the family's works
    ("Hatherley Park", "Ashworth", (900, 1372), "built", True, "#2F4F6F", 1.25),
    ("Brindle Hall", "Halden", (884, 1232), "built", False, "#8E2F3A", 1.0),
    ("Calder Grange", "Pickersgill", (1010, 1214), "building", False, "#6F7F3F", 1.0),
    ("Mosley Court", "Whitlow", (955, 1410), "built", False, "#7A5434", 1.0),
    ("Edgecote", "Lord Tarrant (landed)", (1060, 1372), "built", False, "#4A4440", .8),
    ("Fernhill", "Sir R. Vane, Bt (landed)", (866, 1488), "built", False, "#4A4440", .8),
]
def map_svg():
    g = []
    for nm, lo, la in towns:
        x, y = to_scr(lo, la)
        g.append(f'<g transform="translate({x:.0f},{y:.0f})"><circle r="11" fill="#9E3826" stroke="#2B2420" stroke-width="2"/><circle r="4" fill="#EFE6D2"/>'
                 f'<text x="16" y="7" font-family="CaslonDisplay" font-size="26" fill="#2B2420" stroke="#EFE6D2" stroke-width="5" paint-order="stroke">{nm}</text></g>')
    for nm, fam, xy, st, you, col, s in seats:
        x, y = to_scr(xy)
        s *= 1.3
        g.append(seat_glyph(round(x), round(y), s, st, you, col))
        lab = f'{nm}' + (' <tspan font-style="italic" font-size="15">· building</tspan>' if st == "building" else "")
        g.append(f'<text x="{x:.0f}" y="{y + 50 * s:.0f}" text-anchor="middle" font-family="Caslon" font-size="{18 if s >= 1 else 15}" font-weight="{700 if you else 400}" fill="#2B2420" stroke="#EFE6D2" stroke-width="4" paint-order="stroke">{lab}</text>')
        g.append(f'<text x="{x:.0f}" y="{y + 50 * s + 18:.0f}" text-anchor="middle" font-family="Caslon" font-style="italic" font-size="14" fill="#5A4E44" stroke="#EFE6D2" stroke-width="4" paint-order="stroke">{fam}</text>')
    return "".join(g)

hx, hy = 40, 600
map_html = f"""<!doctype html><html><head><meta charset="utf-8"><title>Country seats on the map</title><style>{CSS}{EXTRA}{MORE}{STYLE}
.mapbox{{position:absolute;left:28px;top:84px;width:1296px;height:972px;border:2px solid #2B2420;overflow:hidden;background:#B4C4C2}}
.mapbox img{{position:absolute;left:{-CX0 * K}px;top:{-CY0 * K}px;width:{1600 * K}px;height:{2000 * K}px}}
.mapbox svg{{position:absolute;left:0;top:0}}</style></head><body>
<div id="desk"></div>{TOP}
<div class="mapbox"><img src="../map/png/britain_1600.png"><svg width="1296" height="972">{map_svg()}</svg>
<div class="box" style="left:14px;top:14px;background:#EFE6D2;border:1.5px solid #2B2420;padding:8px 14px;font-size:17px">
 <b>Layer:</b> Britain · <span class="chip" style="background:#2F4F6F;color:#EFE6D2;border-color:#2B2420">Country seats ✓</span><span class="chip">Towns</span><span class="chip">Routes</span></div>
<div class="card" style="left:{hx}px;top:{hy}px">
 <div style="display:flex;gap:12px;align-items:center"><div style="flex:none;width:34px;position:static">{crest("#2F4F6F")}</div><div><div style="font:700 22px Caslon">Hatherley Park</div><div class="ital" style="font-size:15px">Cheshire · seat of the Ashworths · yours</div></div></div>
 <div class="kv" style="margin-top:8px"><span>House</span><span>built 1808</span><span>Land</span><span>£14,200 · <span class="ital" style="font-size:14px">62% settled long enough to count</span></span>
 <span>Rents</span><span class="pos">+£410 a year</span><span>Standing</span><span>Gentleman · rising <span class="pos">▲ 0.8 a year</span></span>
 <span>At home</span><span>6 of 9</span></div>
 <div style="margin-top:10px;display:flex;justify-content:space-between;align-items:center"><span class="ital" style="font-size:14px">Click to go up to the house</span><div class="btn pri" style="height:38px">Open the house ›</div></div>
</div></div>
<div class="side">
<div class="tabs"><span>Town</span><span>Firm</span><span>Markets</span><span>Rivals</span><span>Parliament</span><span class="on">Family</span></div>
<div class="h1">Country seats</div><div class="ital" style="font-size:16px">Who has a house in the country, and how far each has risen. Your rivals’ seats show how they spend their profits.</div>
<div class="sub">Manufacturing and merchant houses</div>
<div class="er you"><div class="cr">{crest("#2F4F6F")}</div><div class="nm"><b>Hatherley Park <span class="stt sb">built</span></b><small>Ashworth · you · Cheshire</small></div><div class="fg">£14,200<small>land</small></div></div>
<div class="er"><div class="cr">{crest("#8E2F3A")}</div><div class="nm"><b>Brindle Hall <span class="stt sb">built</span></b><small>Halden &amp; Sons · Lancashire · MP</small></div><div class="fg">£22,800<small>land</small></div></div>
<div class="er"><div class="cr">{crest("#6F7F3F")}</div><div class="nm"><b>Calder Grange <span class="stt sbw">building · 2 yrs</span></b><small>Pickersgill · West Riding</small></div><div class="fg">£6,100<small>land</small></div></div>
<div class="er"><div class="cr">{crest("#7A5434")}</div><div class="nm"><b>Mosley Court <span class="stt sb">built</span></b><small>Whitlow · Staffordshire · magistrate</small></div><div class="fg">£9,400<small>land</small></div></div>
<div class="er" style="opacity:.75"><div class="cr">{crest("#A39684")}</div><div class="nm"><b>No seat yet</b><small>Ridley Bros · Birmingham · saving for land?</small></div><div class="fg">£0<small>land</small></div></div>
<div class="sub">Old landed families</div>
<div class="er"><div class="cr">{crest("#4A4440")}</div><div class="nm"><b>Edgecote</b><small>Lord Tarrant · Derbyshire · peer</small></div><div class="fg">£180,000<small>land</small></div></div>
<div class="er"><div class="cr">{crest("#4A4440")}</div><div class="nm"><b>Fernhill</b><small>Sir Robert Vane, Bt · Cheshire</small></div><div class="fg">£64,000<small>land</small></div></div>
<div class="ital" style="font-size:15px;margin-top:10px">Click a seat, here or on the map, to go up to the house. A seat appears on the map when a family buys its first land; the house rises over the building years.</div>
</div>
<div class="mock" style="left:36px;bottom:2px">MOCK — placeholder names and numbers · Country seats on the Britain map (layer + list + hover card)</div></body></html>"""
(UI / "_mock_estate_map.html").write_text(map_html)

# ---- the house: a cut-away elevation, every person in the room that says what they are doing ----
W, H = 1296, 800
WALL = "#2B2420"
def room(x, y, w, h, paper, name, note=""):
    stripes = "".join(f'<path d="M{x + i} {y + 4}V{y + h - 26}" stroke="#2B2420" stroke-opacity=".07" stroke-width="5"/>' for i in range(14, w - 4, 22))
    return (f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{paper}"/>{stripes}'
            f'<rect x="{x}" y="{y + h - 22}" width="{w}" height="22" fill="#B59870" stroke="{WALL}" stroke-width="1"/>'
            + "".join(f'<path d="M{x + i} {y + h - 22}v22" stroke="#7A5434" stroke-width="1"/>' for i in range(30, w, 46))
            + f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="none" stroke="{WALL}" stroke-width="5"/>'
            f'<text x="{x + 12}" y="{y + 24}" font-family="Franklin" font-weight="600" font-size="13" letter-spacing="1.6" fill="#2B2420">{name.upper()}</text>'
            + (f'<text x="{x + 12}" y="{y + 42}" font-family="Caslon" font-style="italic" font-size="14" fill="#5A4E44">{note}</text>' if note else ""))

def fireplace(x, y):  # y = floor line
    return (f'<rect x="{x}" y="{y - 64}" width="70" height="64" fill="#E8DCC0" stroke="{WALL}" stroke-width="1.6"/><rect x="{x + 14}" y="{y - 40}" width="42" height="40" fill="#4A4440"/>'
            f'<path d="M{x + 22} {y - 4}q6-18 12-4q6-16 12 0" fill="#D9A936" stroke="#9E3826" stroke-width="1.2"/><rect x="{x - 6}" y="{y - 70}" width="82" height="8" fill="#E8DCC0" stroke="{WALL}" stroke-width="1.4"/>')
def window(x, y, w=46, h=80):
    return (f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="#C9D6D4" stroke="{WALL}" stroke-width="2"/><path d="M{x + w / 2} {y}v{h}M{x} {y + h / 3}h{w}M{x} {y + 2 * h / 3}h{w}" stroke="{WALL}" stroke-width="1.2"/>'
            f'<path d="M{x - 6} {y}q10 {h / 2} 4 {h + 6}M{x + w + 6} {y}q-10 {h / 2}-4 {h + 6}" fill="#8E2F3A" fill-opacity=".55" stroke="{WALL}" stroke-width="1"/>')
def books(x, y, w, h):
    rows = []
    for r in range(int(h // 28)):
        yy = y + r * 28; xx = x + 4; i = 0
        while xx < x + w - 8:
            bw = 6 + (i * 7) % 6; col = ["#8E2F3A", "#2F4F6F", "#6F7F3F", "#7A5434", "#B08D3C"][i % 5]
            rows.append(f'<rect x="{xx}" y="{yy + 4 + (i % 3)}" width="{bw}" height="{22 - (i % 3)}" fill="{col}" stroke="{WALL}" stroke-width=".6"/>'); xx += bw + 1; i += 1
        rows.append(f'<path d="M{x} {yy + 27}h{w}" stroke="{WALL}" stroke-width="2"/>')
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="#7A5434" fill-opacity=".25" stroke="{WALL}" stroke-width="2"/>' + "".join(rows)
def desk(x, y):
    return (f'<rect x="{x}" y="{y - 46}" width="110" height="10" fill="#7A5434" stroke="{WALL}" stroke-width="1.4"/><rect x="{x + 6}" y="{y - 36}" width="30" height="36" fill="#7A5434" fill-opacity=".7" stroke="{WALL}"/>'
            f'<rect x="{x + 74}" y="{y - 36}" width="30" height="36" fill="#7A5434" fill-opacity=".7" stroke="{WALL}"/><rect x="{x + 30}" y="{y - 60}" width="40" height="14" fill="#F7F1E3" stroke="{WALL}"/>')
def pianoforte(x, y):
    return (f'<path d="M{x} {y - 52}h120l10 12v6H{x}z" fill="#4A4440" stroke="{WALL}" stroke-width="1.4"/><rect x="{x + 6}" y="{y - 40}" width="100" height="6" fill="#F7F1E3" stroke="{WALL}" stroke-width=".8"/>'
            f'<path d="M{x + 10} {y - 34}v34M{x + 120} {y - 34}v34" stroke="{WALL}" stroke-width="3"/>')
def cradle(x, y):
    return f'<path d="M{x} {y - 30}h60q0 30-30 30t-30-30z" fill="#E8DCC0" stroke="{WALL}" stroke-width="1.4"/><path d="M{x + 4} {y}l10-8M{x + 56} {y}l-10-8" stroke="{WALL}" stroke-width="2"/><rect x="{x + 80}" y="{y - 34}" width="34" height="34" fill="#C3913A" stroke="{WALL}"/><path d="M{x + 84} {y - 30}l26 26M{x + 110} {y - 30}l-26 26" stroke="{WALL}" stroke-width=".8"/>'
def table_letters(x, y):
    return (f'<rect x="{x}" y="{y - 40}" width="100" height="8" fill="#7A5434" stroke="{WALL}" stroke-width="1.4"/><path d="M{x + 10} {y - 32}v32M{x + 90} {y - 32}v32" stroke="{WALL}" stroke-width="3"/>'
            f'<rect x="{x + 22}" y="{y - 52}" width="30" height="12" fill="#F7F1E3" stroke="{WALL}" transform="rotate(-8 {x + 37} {y - 46})"/><rect x="{x + 50}" y="{y - 50}" width="28" height="10" fill="#F7F1E3" stroke="{WALL}"/>'
            f'<circle cx="{x + 64}" cy="{y - 45}" r="3" fill="#9E3826"/>')
def stair(x, y, w, h):
    steps = "".join(f'<path d="M{x + i * w / 10} {y - i * h / 10}h{w / 10}v{-h / 10}" fill="none" stroke="{WALL}" stroke-width="1.4"/>' for i in range(10))
    return f'<path d="M{x} {y}L{x + w} {y - h}L{x + w} {y}z" fill="#E8DCC0"/>{steps}<path d="M{x} {y - 34}L{x + w} {y - h - 34}" stroke="#7A5434" stroke-width="4"/>' + "".join(
        f'<path d="M{x + i * w / 10} {y - i * h / 10 - 34}v34" stroke="#7A5434" stroke-width="1.4"/>' for i in range(1, 10))

def person(x, y, img, name, line, sel=False, dead=False, small=False):
    w = 64 if small else 84; h = w * 190 / 158
    ring = f'<rect x="{x - 8}" y="{y - 8}" width="{w + 16}" height="{h + 60}" fill="none" stroke="#2F4F6F" stroke-width="3"/>' if sel else ""
    crape = f'<path d="M{x + w - 20} {y + 2}l18 0l-8 14z" fill="#2B2420"/>' if dead else ""
    return (f'{ring}<image href="{img}" x="{x}" y="{y}" width="{w}" height="{h:.0f}"/>{crape}'
            f'<text x="{x + w / 2}" y="{y + h + 18:.0f}" text-anchor="middle" font-family="Caslon" font-weight="700" font-size="{14 if small else 16}" fill="#2B2420" stroke="#F4EEDF" stroke-width="5" paint-order="stroke">{name}</text>'
            f'<text x="{x + w / 2}" y="{y + h + 36:.0f}" text-anchor="middle" font-family="Caslon" font-style="italic" font-size="{12 if small else 14}" fill="#5A4E44" stroke="#F4EEDF" stroke-width="5" paint-order="stroke">{line}</text>')

def house_svg():
    s = [f'<rect width="{W}" height="{H}" fill="#D9E0DA"/>',  # sky
         f'<path d="M0 720 Q300 690 640 704 T{W} 700 V{H} H0z" fill="#A7B07A"/>',
         "".join(f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="#6F7F3F" stroke="{WALL}" stroke-width="1.2"/>' for cx, cy, r in ((40, 640, 46), (90, 670, 34), (1250, 630, 50), (1200, 668, 36)))]
    X0, X1 = 150, 1146
    # roof + pediment + attic
    s.append(f'<path d="M{X0 - 16} 214 L{(X0 + X1) / 2} 120 L{X1 + 16} 214z" fill="#8C7E6E" stroke="{WALL}" stroke-width="4"/>')
    s.append(f'<rect x="{X0 - 20}" y="206" width="{X1 - X0 + 40}" height="14" fill="#E8DCC0" stroke="{WALL}" stroke-width="2"/>')
    # floors
    s.append(room(X0, 220, 330, 230, "#E4D3C9", "Drawing room", "the season · callers and suitors"))
    s.append(room(X0 + 330, 220, 336, 230, "#E9E0C6", "Library and schoolroom", "lessons, apprenticeships"))
    s.append(room(X0 + 666, 220, 330, 230, "#DCE2DD", "Dowager’s rooms", "a jointure for life"))
    s.append(room(X0, 450, 300, 250, "#E5DDC6", "Study", "where the works are run from"))
    s.append(room(X0 + 300, 450, 396, 250, "#EDE5D0", "Hall and gallery", "the family’s dead · letters"))
    s.append(room(X0 + 696, 450, 300, 250, "#E6D9CB", "Dining room", "dinners buy friends"))
    # nursery in the attic gable
    s.append(f'<path d="M480 214 L648 134 L816 214z" fill="#EFE6D2" stroke="{WALL}" stroke-width="3"/><text x="648" y="207" text-anchor="middle" font-family="Franklin" font-weight="600" font-size="12" letter-spacing="1.4" fill="#2B2420">NURSERY · NED 8 · SOPHY 6</text>')
    # furniture
    s += [window(X0 + 250, 262), pianoforte(X0 + 196, 428), books(X0 + 350, 280, 120, 140), books(X0 + 560, 280, 90, 140),
          window(X0 + 922, 270), fireplace(X0 + 700, 428), desk(X0 + 160, 678), window(X0 + 232, 500),
          f'<rect x="{X0 + 150}" y="512" width="62" height="46" fill="#F7F1E3" stroke="{WALL}" stroke-width="2"/><path d="M{X0 + 156} 548l14-18 10 8 12-14 14 10" stroke="#2F4F6F" fill="none" stroke-width="1.6"/>',
          stair(X0 + 520, 678, 170, 210), table_letters(X0 + 318, 678), fireplace(X0 + 900, 678),
          f'<rect x="{X0 + 790}" y="620" width="150" height="10" fill="#7A5434" stroke="{WALL}" stroke-width="1.4"/><path d="M{X0 + 800} 630v48M{X0 + 930} 630v48" stroke="{WALL}" stroke-width="3"/>']
    # portico on the ground floor front, door
    s.append(f'<rect x="{X0 + 470}" y="600" width="46" height="100" fill="#4A4440" stroke="{WALL}" stroke-width="2"/>')
    # gallery frames (the dead)
    s.append(person(X0 + 306, 500, P("grandfather"), "Josiah, d. 1809", "founder", dead=True, small=True))
    s.append(person(X0 + 446, 500, P("dowager", 0), "Hannah, d. 1806", "", dead=True, small=True))
    s.append(f'<text x="{X0 + 318}" y="652" font-family="Caslon" font-style="italic" font-size="14" fill="#2B2420" stroke="#F4EEDF" stroke-width="5" paint-order="stroke">A letter from Eliza (Mrs Halden)</text>')
    # the living
    s.append(person(X0 + 40, 506, P("father"), "Thomas, 52", "head · runs the mill"))
    s.append(f'<text x="{X0 + 82}" y="660" text-anchor="middle" font-family="Franklin" font-weight="600" font-size="11" letter-spacing="1" fill="#346454" stroke="#F4EEDF" stroke-width="4" paint-order="stroke">MP FOR PRESTON · J.P.</text>')
    s.append(person(X0 + 26, 268, P("mother"), "Mary, 47", "wife"))
    s.append(person(X0 + 126, 296, P("daughter17"), "Charlotte, 19", "out this season", small=True))
    s.append(f'<g transform="translate({X0 + 111},{262})"><rect width="94" height="26" fill="#F6EBCB" stroke="#B08D3C"/><text x="47" y="18" text-anchor="middle" font-family="Franklin" font-weight="600" font-size="12" fill="#7A5A1A">3 SUITORS ›</text></g>')
    s.append(person(X0 + 478, 280, P("son21"), "William, 16", "at grammar school", sel=True))
    s.append(person(X0 + 790, 270, P("dowager"), "Ann, 74", "widow · £120 a year"))
    s.append(f'<image href="{P("son8")}" x="612" y="152" width="36" height="43"/><image href="{P("daughter6")}" x="650" y="152" width="36" height="43"/>')
    s.append(person(X0 + 760, 520, P("squire"), "Sir R. Vane", "a guest · Corn Bill vote", small=True))
    return f'<svg width="{W}" height="{H}" viewBox="0 0 {W} {H}" xmlns="http://www.w3.org/2000/svg">{"".join(s)}</svg>'

def kh(label, v, col="#2F4F6F"):
    return f'<div style="display:grid;grid-template-columns:150px 1fr 44px;gap:10px;align-items:center;font-size:16px;margin:3px 0"><span>{label}</span><div class="bar"><b style="width:{v / 10}%;background:{col}"></b></div><span style="text-align:right">{v // 10}</span></div>'

house_html = f"""<!doctype html><html><head><meta charset="utf-8"><title>Hatherley Park</title><style>{CSS}{EXTRA}{MORE}{STYLE}
.hbox{{position:absolute;left:28px;top:84px;width:{W}px;height:972px;border:2px solid #2B2420;overflow:hidden;background:#EFE6D2}}
.away{{position:absolute;left:0;right:0;top:{H}px;bottom:0;border-top:2px solid #2B2420;padding:10px 18px;display:flex;gap:16px;align-items:stretch}}
.aw{{display:flex;gap:12px;align-items:center;background:#FBF6E8;border:1px solid #C9B892;padding:6px 12px 6px 6px;flex:1}}.aw img{{width:62px}}.aw b{{font:700 17px Caslon;display:block}}.aw small{{font:italic 14px Caslon;color:#5A4E44;display:block;line-height:1.25}}
.hdr{{position:absolute;left:18px;top:14px;background:#EFE6D2;border:1.5px solid #2B2420;padding:8px 16px;display:flex;gap:14px;align-items:center}}
</style></head><body>
<div id="desk"></div>{TOP}
<div class="hbox">{house_svg()}
<div class="hdr">{crest("#2F4F6F", w=40)}<div><div style="font:700 26px Caslon">Hatherley Park</div><div class="ital" style="font-size:15px">Cheshire · the Ashworths · Gentleman, rising ▲</div></div>
 <div style="border-left:1px solid #C9B892;padding-left:14px;font-size:16px;line-height:1.35">Land <b>£14,200</b> · rents <span class="pos">+£410</span> a year<br>House built 1808 · household <b>£780</b> a year</div>
 <div class="btn" style="height:36px;font-size:15px">‹ Back to the map</div></div>
<div class="away"><div style="font:500 12px Franklin;letter-spacing:.08em;text-transform:uppercase;color:#5A4E44;writing-mode:vertical-rl;transform:rotate(180deg);text-align:center">Away from home</div>
 <div class="aw"><img src="{P('son21', 0)}"><div><b>Edward, 24 · eldest son</b><small>at Manchester, managing the weaving shed</small><small class="pos" style="font-style:normal">heir · cotton know-how 64</small></div></div>
 <div class="aw"><img src="{P('father', 0)}"><div><b>James Ridley, 31 · son-in-law</b><small>an engineer; manages the coal pit at Wigan</small><small>married Margaret, 1812</small></div></div>
 <div class="aw"><img src="{P('daughter17', 0)}"><div><b>Eliza Halden, 27 · married out</b><small>wife of the Halden heir, Brindle Hall</small><small>a friend in a rival house</small></div></div>
</div></div>
<div class="side">
<div class="tabs"><span>House</span><span class="on">Person</span><span>Tree</span><span>Standing</span></div>
<div style="display:flex;gap:16px;align-items:center"><img src="{P('son21')}" style="width:110px"><div><div class="h1">William Ashworth</div>
 <div class="ital" style="font-size:17px">Second son · 16 · at grammar school</div><div style="margin-top:6px"><span class="chip">Mechanical turn</span><span class="chip">Chess player</span></div></div></div>
<div class="sub">Doing now</div>
<div style="font-size:18px;line-height:1.4">In the schoolroom with a tutor; <b>apprenticed to iron</b> from next year at the Wigan pit, under his brother-in-law. Not yet of an age to marry.</div>
<div class="sub">Know-how · what he could run well</div>
{kh("Ironmaking", 220, "#7A5434")}{kh("Mining", 180, "#4A4440")}{kh("Spinning, weaving", 90)}{kh("Trade and carrying", 40)}
<div class="ital" style="font-size:14px">A manager with 50+ runs a works with little waste; below 20 he loses money to agents.</div>
<div class="sub">Next steps</div>
<div style="display:flex;flex-wrap:wrap;gap:8px"><div class="btn pri" style="height:38px;font-size:16px">Apprentice to iron · Wigan</div><div class="btn" style="height:38px;font-size:16px">Send to university · £90 a yr</div><div class="btn" style="height:38px;font-size:16px">Keep back from the market</div></div>
<div class="sub">The household this year</div>
<div class="kv"><span>At home</span><span>6 · <span class="ital">and 2 small children</span></span><span>Away</span><span>3</span><span>In Parliament</span><span>Thomas, for Preston</span><span>On the market</span><span>Charlotte · 3 suitors</span><span>Deaths since 1800</span><span>2 · <span class="lnk">see the gallery</span></span></div>
<div class="ital" style="font-size:15px;margin-top:12px">Click anyone in the house. Each room says what its people are doing; the strip below holds those away at the works or married out.</div>
</div>
<div class="mock" style="left:36px;bottom:2px">MOCK — placeholder names and numbers · Family seat: the house cut away, each person in the room for what they are doing</div></body></html>"""
(UI / "_mock_estate_house.html").write_text(house_html)
print("wrote", UI / "_mock_estate_map.html", UI / "_mock_estate_house.html")
