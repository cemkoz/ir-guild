#!/usr/bin/env python3
"""Mocks for the logistics redesign (docs: /mnt/project-files/logistics/logistics-design.md, "Screens"; asked by the
trade-route thread, 2026-12-13): 1 Warehouse, 2 Order builder, 3 Route planner with destination mode, 4 Selling desk,
5 Logistics map. Same ledger style as the Route planner v2 (make_route_planner.py), 1920x1080.
Writes client/assets/ui/_mock_logistics_{warehouse,order,route,selling,map}.html;
render: node tools/art/render.js --sheet <png> <html> 1920. MOCK numbers only."""
import importlib.util, pathlib, re
HERE = pathlib.Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("rp", HERE / "make_route_planner.py")
rp = importlib.util.module_from_spec(spec); spec.loader.exec_module(rp)   # also rewrites _mock_route_planner.html (idempotent)
UI, CSS, EXTRA, TOP = rp.UI, rp.CSS, rp.EXTRA, rp.TOP
INK, SOFT, FAINT, EDGE, PRU, VERD, VERM, GILT = rp.INK, rp.SOFT, rp.FAINT, rp.EDGE, rp.PRU, rp.VERD, rp.VERM, rp.GILT

MORE = """
.slot{color:#2F4F6F;border-bottom:2px solid #2F4F6F;font-weight:700;white-space:nowrap}
.sent{font:400 21px Caslon;line-height:1.35}
.ord{display:flex;align-items:center;gap:16px;padding:10px 14px;border-bottom:1px solid #D8CBAA;background:#FBF6E8}
.ord .h{color:#8C7E6E;font:700 18px Franklin;letter-spacing:-2px;cursor:grab}
.ord .no{font:700 15px Franklin;color:#EFE6D2;background:#2B2420;border-radius:50%;width:24px;height:24px;display:flex;align-items:center;justify-content:center;flex:none}
.ord .lw{margin-left:auto;text-align:right;font:500 13px Franklin;letter-spacing:.06em;text-transform:uppercase;color:#5A4E44;white-space:nowrap}
.ord .lw b{display:block;font:700 18px Caslon;letter-spacing:0;text-transform:none;color:#2B2420}
.ord.off{background:#EFE6D2}.ord.off .sent{color:#8C7E6E}.ord.off .slot{color:#8C7E6E;border-color:#8C7E6E}
.sw{width:42px;height:22px;border-radius:11px;background:#2F4F6F;position:relative;flex:none}.sw:after{content:"";position:absolute;right:3px;top:3px;width:16px;height:16px;border-radius:50%;background:#EFE6D2}
.sw.off{background:#C9B892}.sw.off:after{right:auto;left:3px}
.own{display:inline-block;background:#F6EBCB;border-left:3px solid #B08D3C;padding:1px 8px;font:500 12px Franklin;letter-spacing:.05em;text-transform:uppercase;color:#7A5A1A}
.capbar{position:relative;width:260px;height:14px;background:#E2D5B8;border:1px solid #8C7E6E}.capbar b{position:absolute;left:0;top:0;bottom:0;background:#7A5434}
.pill{display:inline-flex;align-items:center;gap:8px;border:2px solid #2F4F6F;background:#FBF6E8;padding:2px 12px;color:#2F4F6F;font-weight:700;white-space:nowrap;line-height:1.25}
.pill:after{content:"▾";font-size:.7em}
.dd{position:absolute;background:#FBF6E8;border:1.5px solid #2B2420;box-shadow:4px 4px 0 rgba(43,36,32,.25);font-size:19px;width:470px}
.dd div{padding:9px 14px;border-bottom:1px solid #E2D5B8;display:flex;justify-content:space-between}.dd .on{background:#E4EAEC}
.dd small{font:italic 15px Caslon;color:#5A4E44}
.seg{display:inline-flex;border:1.5px solid #2B2420}.seg span{padding:6px 16px;font:400 19px Caslon;background:#FBF6E8;border-right:1px solid #C9B892;white-space:nowrap}
.seg span:last-child{border-right:none}.seg .on{background:#2F4F6F;color:#EFE6D2}
.slider{position:relative;height:40px;width:100%}
.slider .str{position:absolute;left:0;right:0;top:18px;height:5px;background:#E2D5B8;border:1px solid #8C7E6E}
.slider .sfl{position:absolute;top:18px;height:5px;background:#9E3826;opacity:.35}
.slider .skn{position:absolute;top:8px;width:16px;height:24px;background:#2F4F6F;border:1.5px solid #2B2420;margin-left:-8px}
.slider .snow{position:absolute;top:2px;height:36px;border-left:2px solid #2B2420}
.slider .slb{position:absolute;top:-16px;font:500 12px Franklin;letter-spacing:.05em;text-transform:uppercase;color:#5A4E44;white-space:nowrap;transform:translateX(-50%)}
.kv{display:grid;grid-template-columns:auto 1fr;gap:10px 22px;align-items:baseline}
.card{border:1px solid #C9B892;background:#F7F1E3;padding:12px 18px}
.held{color:#9E3826;font:700 15px Franklin;letter-spacing:.05em;text-transform:uppercase}
"""

def page(title, body, note):
    return f"""<!doctype html><html><head><meta charset="utf-8"><title>{title}</title><style>{CSS}{EXTRA}{MORE}</style></head><body>
<div id="desk"></div>{TOP}<div class="pg">{body}</div>
<div class="mock" style="left:36px;bottom:2px">MOCK — placeholder numbers, not game data · {note}</div></body></html>"""

def head(title, sub, right='<div class="btn">‹ Back to the map</div>'):
    return (f'<div class="hd" style="height:52px"><h1 style="font-size:40px">{title}</h1><span class="ital" style="font-size:20px">{sub}</span>'
            f'<div style="margin-left:auto;display:flex;gap:14px;align-items:center">{right}</div></div>')

def gd(icon, name, unit):
    return f'<span class="gd"><img src="../goods/png/64/{icon}.png">{name}<span class="ital" style="font:italic 15px Caslon;color:#8C7E6E">/ {unit}</span></span>'

S = lambda t: f'<span class="slot">{t}</span>'

ORDERS = [  # (sentence, last week, on)
    (f'{S("Keep")} {S("cotton yarn")} for my works here {S("2 weeks’ use")} <span class="ital">≈ 2,400 lb</span>', ("reserved", "2,400 lb"), True),
    (f'{S("Send")} any surplus {S("cotton yarn")} over {S("1,000 lb")} to {S("Liverpool")} → {S("on offer there")}, no lower than {S("£0.12/lb")}', ("sent", "1,200 lb"), True),
    (f'{S("Offer")} {S("cotton cloth")} surplus over {S("0")} here, no lower than {S("£0.11/yd")}', ("sold", "1,480 yd"), True),
    (f'{S("Keep")} {S("raw cotton")} for my works here {S("2 weeks’ use")} <span class="ital">≈ 2,400 lb</span>', ("reserved", "2,400 lb"), True),
    (f'{S("Buy")} {S("coal")} up to {S("40 ton")}, no dearer than {S("£0.55/ton")}', ("bought", "—"), False),
]

def orders_list(highlight=None):
    o = []
    for i, (t, (k, v), on) in enumerate(ORDERS, 1):
        cls = "ord" + ("" if on else " off")
        style = ' style="outline:2.5px solid #2F4F6F;outline-offset:-2px;background:#E4EAEC"' if highlight == i else ""
        o.append(f'<div class="{cls}"{style}><span class="h">⋮⋮</span><span class="no">{i}</span><span class="sent">{t}</span>'
                 f'<span class="lw">last week<b>{k} {v}</b></span><span class="sw{"" if on else " off"}"></span></div>')
    return "".join(o)

# ── 1 Warehouse ──────────────────────────────────────────────────────────
WROWS = [  # icon, name, unit, on hand, make/use, reserved, on offer, afloat, cover
    ("cotton_yarn", "Cotton yarn", "lb", "3,900", ('make 1,200 / wk', 'use 1,200 / wk'), "2,400", "—", "→ 1,000 to Liverpool", "3.3 wk"),
    ("cotton_cloth", "Cotton cloth", "yd", "9,200", ('make 1,600 / wk', None), "—", "2,000", "—", "—"),
    ("raw_cotton", "Raw cotton", "lb", "5,200", (None, 'use 1,200 / wk'), "2,400", "—", "← 4,800 from Liverpool, 2 days", "4.3 wk"),
    ("coal", "Coal", "ton", "31", (None, 'use 9 / wk'), "—", "—", "—", "3.4 wk"),
]

def wtable():
    head_ = ('<tr><th>Good</th><th>On hand</th><th>Your works</th><th><span class="term">Reserved</span></th><th><span class="term">On offer</span></th>'
             '<th><span class="term">Afloat</span></th><th><span class="term">Weeks of cover</span></th></tr>')
    rows = []
    for icon, n, u, oh, (mk, us), res, off, af, cov in WROWS:
        works = " · ".join(x for x in (mk, us) if x)
        low = cov != "—" and float(cov.split()[0]) < 2
        rows.append(f'<tr><td>{gd(icon, n, u)}</td><td style="font-size:22px"><b>{oh}</b></td><td><span class="own">{works}</span></td>'
                    f'<td>{res}</td><td>{off}</td><td class="ital" style="font-size:17px">{af}</td><td{" class=neg" if low else ""}>{cov}</td></tr>')
    return f'<table class="lg">{head_}{"".join(rows)}</table>'

warehouse = page("Warehouse", head("Manchester warehouse", "Your goods here wait for your orders. Nothing sells unless an order says so.",
    '<div style="text-align:right"><span class="lbl">Space</span><div class="capbar"><b style="width:52%"></b></div>'
    '<div class="ital" style="font-size:15px">62 of 120 ton · upkeep £0.40 a month</div></div><div class="btn">‹ Back to the town</div>') + f"""
<div style="margin-top:14px">{wtable()}</div>
<div class="fh" style="margin-top:22px"><em>Standing orders</em>run every week, top to bottom · each sees only what the ones above left · drag to reorder</div>
<div style="border:1px solid #C9B892">{orders_list()}</div>
<div style="display:flex;align-items:center;gap:20px;margin-top:14px">
 <div class="btn pri">+ New order</div>
 <div class="sent" style="font-size:19px;color:#5A4E44"><span class="caps" style="display:inline;margin-right:8px">Last week</span>
 made 1,200 lb yarn and 1,600 yd cloth · kept 2,400 lb yarn · <b style="color:#2B2420">sent 1,200 lb to Liverpool</b> · offered 2,000 yd here · <b style="color:#346454">sold 1,480 yd for £179</b></div></div>
""", "Warehouse screen (logistics redesign 1/5)")

# ── 2 Order builder ──────────────────────────────────────────────────────
dropdown = """<div class="dd" style="left:1034px;top:168px">
 <div><span>Liverpool</span><small>canal · 2 days · £0.014/lb · price £0.131</small></div>
 <div class="on"><span><b>Liverpool</b></span><small>canal · 2 days · £0.014/lb · price £0.131 ✓</small></div>
 <div><span>Birmingham</span><small>canal · 5 days · £0.031/lb · price £0.124</small></div>
 <div><span>London</span><small>road · 6 days · £0.052/lb · price £0.139</small></div>
 <div><span>Sheffield</span><small>road · 3 days · £0.040/lb · price £0.118</small></div></div>"""
dropdown = dropdown.replace('<div><span>Liverpool</span><small>canal · 2 days · £0.014/lb · price £0.131</small></div>\n ', '')

def flow_preview():
    # last month, week by week: surplus → sent → sold / left on offer
    w, h = 820, 330
    o = [f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" xmlns="http://www.w3.org/2000/svg" font-family="Caslon">']
    o.append(f'<line x1="50" y1="290" x2="{w-10}" y2="290" stroke="{INK}" stroke-width="1.5"/>')
    data = [(1400, 400, 0.131), (1700, 700, 0.129), (1500, 500, 0.127), (1800, 800, 0.126)]
    for i, (sent, sold_left, price) in enumerate(data):
        x = 90 + i * 190
        sh = sent / 2000 * 240; so = (sent - sold_left) / 2000 * 240
        o.append(f'<rect x="{x}" y="{290-sh}" width="54" height="{sh}" fill="{PRU}" fill-opacity=".85"/>')
        o.append(f'<rect x="{x+62}" y="{290-so}" width="54" height="{so}" fill="{VERD}"/>')
        o.append(f'<text x="{x+58}" y="312" font-size="16" text-anchor="middle" fill="{SOFT}">week {i+1}</text>')
        o.append(f'<text x="{x+27}" y="{284-sh}" font-size="15" text-anchor="middle" fill="{INK}">{sent:,}</text>')
        o.append(f'<text x="{x+89}" y="{284-so}" font-size="15" text-anchor="middle" fill="{INK}">£{price:.3f}</text>')
    o.append(f'<rect x="560" y="10" width="14" height="14" fill="{PRU}"/><text x="580" y="22" font-size="16" fill="{INK}">sent (lb)</text>'
             f'<rect x="660" y="10" width="14" height="14" fill="{VERD}"/><text x="680" y="22" font-size="16" fill="{INK}">sold there, at</text>')
    o.append("</svg>")
    return "".join(o)

order = page("Order builder", head("New standing order", "Manchester warehouse · runs every week until you stop it",
    '<div class="btn">Cancel</div>') + f"""
<div style="margin:34px 0 0;font:400 36px Caslon;line-height:2.0">
 <span class="pill">Send</span> any surplus of <span class="pill">Cotton yarn</span> over <span class="pill">1,000 lb</span>
 to <span class="pill" style="background:#E4EAEC">Liverpool</span><br>and <span class="pill">put it on offer there</span>, no lower than <span class="pill">£0.12 / lb</span>
 <span class="ital" style="font-size:22px">· at most <span class="pill" style="font-size:22px">no limit</span> a month</span></div>
<div class="ital" style="font-size:18px;margin-top:4px">Runs as order 2 of 5, after “Keep cotton yarn for my works here”, so your own looms are fed first.</div>
{dropdown}
<div style="display:flex;gap:40px;margin-top:120px">
 <div style="width:860px"><div class="fh"><em>If this order had run last month</em>Manchester → Liverpool</div>{flow_preview()}</div>
 <div style="flex:1"><div class="fh"><em>Last month, in short</em></div>
  <div class="kv" style="font-size:21px">
   <span class="caps">Surplus</span><span>6,400 lb over your 1,000 lb floor</span>
   <span class="caps">Sent</span><span><b>6,400 lb</b> in 4 loads · carriage £90</span>
   <span class="caps">Sold there</span><span><b>4,000 lb</b> at £0.128 average</span>
   <span class="caps">Still on offer</span><span>2,400 lb · about 2 weeks more</span>
   <span class="caps">Net</span><span class="pos" style="font-size:30px">+£422 <span class="ital" style="font-size:17px">vs selling it all in Manchester: +£61</span></span></div>
  <div style="display:flex;gap:14px;margin-top:22px"><div class="cta" style="font-size:22px;padding:12px 28px">Save order ›</div></div></div>
</div>""", "Order builder (logistics redesign 2/5) · the destination slot is open")

# ── 3 Route planner with destination mode ────────────────────────────────
rph = (UI / "_mock_route_planner.html").read_text()
mode = ('<div><span class="lbl">At Manchester</span><div class="seg"><span>To my warehouse</span><span class="on">Put on offer</span></div>'
        '<div style="margin-top:6px;font-size:18px">no lower than <span class="pill" style="font-size:18px">£0.36 / lb</span></div></div>'
        '<div><span class="lbl">At Liverpool</span><span class="tog on"><i></i>Buy if short, no dearer than <span class="slot">£0.31</span></span></div>')
rph = re.sub(r'<div><span class="lbl">Orders</span>.*?</div>\n', mode + "\n", rph, flags=re.S)
rph = rph.replace('<div><span class="lbl">Risk</span>', '<div style="display:none"><span class="lbl">Risk</span>')
rph = rph.replace('A standing order to carry goods between two towns, every trip, until you stop it',
                  'Makes a standing order: <b style="font-style:normal;color:#2F4F6F">Send 4,800 lb raw cotton a month, Liverpool → Manchester</b>')
rph = rph.replace("Create route ›", "Save as order ›")
rph = rph.replace('<span class="step"><b>4</b>Load and go</span>', '<span class="step"><b>4</b>Load and where it goes</span>')
rph = rph.replace("Route planner for the trade-route thread", "Route planner with destination mode (logistics redesign 3/5)")
rph = re.sub(r'<div class="hov".*?</div>', '', rph, count=1, flags=re.S)
rph = rph.replace("</style>", MORE + "</style>", 1)
rph = re.sub(r'<div><span class="lbl">News</span>.*?</div></div>', '', rph, count=1, flags=re.S)
route = rph

# ── 4 Selling desk ───────────────────────────────────────────────────────
def slider(lo, hi, now, mn, fmt="£{:.3f}"):
    p = lambda v: (v - lo) / (hi - lo) * 100
    return (f'<div class="slider"><div class="str"></div><div class="sfl" style="left:0;width:{p(mn):.1f}%"></div>'
            f'<div class="snow" style="left:{p(now):.1f}%"></div><span class="slb" style="left:{p(now):.1f}%">price now {fmt.format(now)}</span>'
            f'<div class="skn" style="left:{p(mn):.1f}%"></div><span class="slb" style="left:{p(mn):.1f}%;top:40px;color:#2F4F6F">your floor {fmt.format(mn)}</span></div>')

SROWS = [  # town, offer, absorb/wk, share, weeks, now, floor, held?
    ("Manchester", 2000, 2600, 38, 0.8, 0.121, 0.110, False),
    ("Liverpool", 4000, 900, 70, 4.4, 0.118, 0.120, True),
    ("London", 3000, 4200, 12, 0.7, 0.139, 0.120, False),
]

def srows():
    o = ['<tr><th>Town</th><th>On offer</th><th><span class="term">Market takes</span></th><th><span class="term">Your share</span></th>'
         '<th>To clear</th><th style="width:420px;text-align:center">Lowest you’ll take</th><th>Cash now</th></tr>']
    for t, off, ab, sh, wk, now, fl, held in SROWS:
        clear = '<span class="held">Held · price under your floor</span>' if held else f'about <b>{wk:.0f}</b> wk' if wk >= 1 else 'this week'
        cash = off * now * 0.85
        o.append(f'<tr><td style="font:700 21px Caslon">{t}</td><td style="font-size:22px"><b>{off:,}</b> yd</td><td>{ab:,} yd / wk</td><td>{sh}%</td>'
                 f'<td>{clear}</td><td style="padding:18px 26px 22px">{slider(0.09, 0.15, now, fl)}</td>'
                 f'<td><div class="btn" style="height:40px;font-size:16px">Sell now −15% · £{cash:,.0f}</div></td></tr>')
    return f'<table class="lg">{"".join(o)}</table>'

def weeks_chart():
    w, h = 1180, 190
    o = [f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" xmlns="http://www.w3.org/2000/svg" font-family="Caslon">']
    o.append(f'<line x1="40" y1="160" x2="{w}" y2="160" stroke="{INK}" stroke-width="1.5"/>')
    left = [9000, 5900, 3900, 2600, 1700, 1100, 700]
    prices = [0.124, 0.123, 0.122, 0.122, 0.121, 0.121, 0.120]
    for i, v in enumerate(left):
        x = 70 + i * 160; hh = v / 9000 * 120
        o.append(f'<rect x="{x}" y="{160-hh}" width="90" height="{hh}" fill="{PRU}" fill-opacity="{.85 - i*.08:.2f}"/>')
        o.append(f'<text x="{x+45}" y="{152-hh}" font-size="16" text-anchor="middle" fill="{INK}">{v:,}</text>')
        o.append(f'<text x="{x+45}" y="180" font-size="16" text-anchor="middle" fill="{SOFT}">{"now" if i == 0 else f"wk {i}"}</text>')
    pts = " ".join(f"{70 + i*160 + 45},{40 + (0.124 - p) * 9000:.1f}" for i, p in enumerate(prices))
    o.append(f'<polyline points="{pts}" fill="none" stroke="{VERM}" stroke-width="2"/>')
    o.append(f'<text x="{w-10}" y="20" font-size="16" fill="{VERM}" text-anchor="end">Manchester price as your cloth sells: £0.124 → £0.120</text>')
    o.append("</svg>")
    return "".join(o)

selling = page("Selling desk", head("Selling desk", "What you have on offer, and how fast each market will take it",
    '<div class="seg"><span class="on">Cotton cloth</span><span>Cotton yarn</span><span>All goods</span></div><div class="btn">‹ Back</div>') + f"""
<div style="display:flex;gap:40px;align-items:flex-end;margin:12px 0 10px">
 <div style="display:flex;align-items:center;gap:14px"><img src="../goods/png/64/cotton_cloth.png" width="64"><div><div style="font:700 30px Caslon">Cotton cloth</div>
 <div class="own">you make 6,400 yd a month · Manchester</div></div></div>
 <div><span class="lbl">On offer</span><div style="font:700 30px Caslon">9,000 yd <span class="ital" style="font-size:18px">≈ £1,130 at today’s prices</span></div></div>
 <div><span class="lbl">Clears in</span><div style="font:700 30px Caslon">about 4 weeks</div></div>
 <div><span class="lbl">Sell it all now</span><div style="font:700 30px Caslon;color:#9E3826">£960 <span class="ital" style="font-size:18px">dealers pay 15% under</span></div></div>
</div>
{srows()}
<div class="fh" style="margin-top:18px"><em>Left on offer, week by week</em>at today’s floors · all towns</div>{weeks_chart()}
<div class="ital" style="font-size:16px">Each market takes about half its usual weekly trade from newcomers; sellers share that pro rata. Lower your floor to sell faster; the price falls as you sell.</div>
""", "Selling desk (logistics redesign 4/5)")

# ── 5 Logistics map ──────────────────────────────────────────────────────
def lmap(w=1240, h=820):
    vx, vy, vw, vh = 744, 1214, 392, 260
    T = {"Liverpool": (848.7, 1312.2), "Manchester": (920.3, 1299.8), "Birmingham": (953.5, 1465.3), "Sheffield": (994.5, 1316.6), "Leeds": (986.9, 1247.5)}
    o = [f'<svg width="{w}" height="{h}" viewBox="{vx} {vy} {vw} {vh}" xmlns="http://www.w3.org/2000/svg" font-family="Caslon" style="display:block;border:2px solid {INK}">']
    o.append('<image href="../map/britain_1815.svg" x="0" y="0" width="1600" height="2000"/>')
    o.append(f'<rect x="{vx}" y="{vy}" width="{vw}" height="{vh}" fill="#EFE6D2" fill-opacity=".35"/>')
    o.append(f'<defs><marker id="ah" viewBox="0 0 10 10" refX="7" refY="5" markerWidth="3.2" markerHeight="3.2" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="{PRU}"/></marker>'
             f'<marker id="ahr" viewBox="0 0 10 10" refX="7" refY="5" markerWidth="3.2" markerHeight="3.2" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="{VERM}"/></marker></defs>')
    def arrow(a, b, width, label, bend=8, col=PRU, dash="", mk="ah", lab_dy=-3):
        (x1, y1), (x2, y2) = T[a], T[b]
        mx, my = (x1 + x2) / 2, (y1 + y2) / 2
        dx, dy = x2 - x1, y2 - y1; l = (dx * dx + dy * dy) ** .5
        nx, ny = -dy / l * bend, dx / l * bend
        sx, sy = x1 + dx / l * 7, y1 + dy / l * 7; ex, ey = x2 - dx / l * 9, y2 - dy / l * 9
        o.append(f'<path d="M{sx},{sy} Q{mx+nx},{my+ny} {ex},{ey}" fill="none" stroke="#EFE6D2" stroke-width="{width+1.6}" stroke-linecap="round"/>')
        o.append(f'<path d="M{sx},{sy} Q{mx+nx},{my+ny} {ex},{ey}" fill="none" stroke="{col}" stroke-width="{width}" stroke-dasharray="{dash}" marker-end="url(#{mk})"/>')
        o.append(f'<text x="{mx+nx}" y="{my+ny+lab_dy}" font-size="6.4" text-anchor="middle" fill="{col}" font-weight="700" stroke="#EFE6D2" stroke-width="1.6" paint-order="stroke">{label}</text>')
    arrow("Liverpool", "Manchester", 2.6, "raw cotton 4,800 lb", bend=11, lab_dy=9)
    arrow("Manchester", "Liverpool", 1.2, "yarn 4,800 lb · on offer", bend=11, lab_dy=-4)
    arrow("Manchester", "Birmingham", 1.0, "cloth 2,000 yd · on offer", bend=-10)
    arrow("Sheffield", "Manchester", 1.6, "coal 36 ton", bend=6, lab_dy=10)
    arrow("Manchester", "Leeds", 1.0, "cloth · floor £0.13 not met", bend=-6, col=VERM, dash="2 1.4", mk="ahr")
    for n, (x, y) in T.items():
        wh = n in ("Liverpool", "Manchester")
        if wh:
            o.append(f'<rect x="{x-5.5}" y="{y-5.5}" width="11" height="11" fill="{GILT}" stroke="{INK}" stroke-width="1.1"/><rect x="{x-3}" y="{y-1}" width="6" height="4.2" fill="{INK}"/>')
        else:
            o.append(f'<circle cx="{x}" cy="{y}" r="4" fill="#EFE6D2" stroke="{INK}" stroke-width="1.1"/>')
        lx, ly, an = (x - 9, y + 15, "end") if n == "Liverpool" else (x + 8, y - 7, "start")
        o.append(f'<text x="{lx}" y="{ly}" font-size="{10 if wh else 8}" font-weight="700" fill="{INK}" text-anchor="{an}" stroke="#EFE6D2" stroke-width="2" paint-order="stroke">{n}</text>')
    o.append(f'<g transform="translate({vx+6},{vy+vh-30})"><rect width="118" height="25" fill="#FBF6E8" stroke="{INK}" stroke-width=".6"/>'
             f'<rect x="4" y="4" width="6" height="6" fill="{GILT}" stroke="{INK}" stroke-width=".6"/><text x="14" y="9.5" font-size="5" fill="{INK}">your warehouse</text>'
             f'<circle cx="7" cy="17" r="2.6" fill="#EFE6D2" stroke="{INK}" stroke-width=".6"/><text x="14" y="19" font-size="5" fill="{INK}">market only</text>'
             f'<line x1="68" y1="7" x2="80" y2="7" stroke="{PRU}" stroke-width="1.6"/><text x="83" y="9" font-size="5" fill="{INK}">a month</text>'
             f'<line x1="68" y1="17" x2="80" y2="17" stroke="{VERM}" stroke-width="1" stroke-dasharray="2 1.4"/><text x="83" y="19" font-size="5" fill="{INK}">blocked</text></g>')
    o.append("</svg>")
    return "".join(o)

lmap_page = page("Logistics", head("Logistics", "Every standing order as a flow, a month at a time · click an arrow to open its order",
    '<div class="seg"><span class="on">This month</span><span>Last month</span></div><div class="btn">‹ Ledger</div>') + f"""
<div style="display:flex;gap:30px;margin-top:12px"><div>{lmap()}</div>
<div style="flex:1"><div class="fh"><em>Needs you</em></div>
 <div class="card" style="border-left:4px solid #B5432F;font-size:19px;line-height:1.35"><b>Cloth to Leeds is stuck.</b> Leeds pays £0.118; your floor is £0.13. 1,200 yd waiting there for 3 weeks.<div style="display:flex;gap:10px;margin-top:10px"><div class="btn" style="height:40px;font-size:16px">Lower floor</div><div class="btn" style="height:40px;font-size:16px">Bring it home</div></div></div>
 <div class="card" style="border-left:4px solid #D9A936;font-size:19px;line-height:1.35;margin-top:12px"><b>Liverpool warehouse 94% full.</b> Storage over 120 ton costs double.<div style="display:flex;gap:10px;margin-top:10px"><div class="btn" style="height:40px;font-size:16px">Enlarge · £60</div></div></div>
 <div class="fh" style="margin-top:22px"><em>This month</em></div>
 <div class="kv" style="font-size:20px"><span class="caps">Moved</span><span>9,600 lb · 2,000 yd · 36 ton</span><span class="caps">Carriage</span><span>£164</span>
 <span class="caps">Sold</span><span class="pos">£1,486</span><span class="caps">On offer</span><span>9,000 yd · 2,400 lb</span></div></div></div>
""", "Logistics map (logistics redesign 5/5)")

for name, html in (("warehouse", warehouse), ("order", order), ("route", route), ("selling", selling), ("map", lmap_page)):
    (UI / f"_mock_logistics_{name}.html").write_text(html)
    print("wrote", UI / f"_mock_logistics_{name}.html")
