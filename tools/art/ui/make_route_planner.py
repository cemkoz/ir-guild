#!/usr/bin/env python3
"""Mock for the full-screen Route planner (asked by the trade-route thread, 2026-12-13), replacing the small New trade route
form. Left: the map, origin then destination, the path in ink with mode glyphs and days. Right: every tradable good for the
pair as a ledger, sorted by profit per trip; click a row to pick it. Footer: quantity, Buy/Sell/Insure, risk, news age, one
big profit figure, Create route. Reuses the house CSS/top bar from _mock_v3_commodity.html.
Writes client/assets/ui/_mock_route_planner.html; render: node tools/art/render.js --sheet <png> <html> 1920. MOCK numbers."""
import pathlib, re
UI = pathlib.Path(__file__).resolve().parents[3] / "client/assets/ui"
base = (UI / "_mock_v3_commodity.html").read_text()
CSS = re.search(r"<style>(.*?)</style>", base, re.S).group(1)
TOP = re.search(r'(<div id="top" class="box">.*?\n</div>)', base, re.S).group(1)
TOP = TOP.replace("Tue 12 March 1771", "Thu 4 May 1815").replace("£1,204.38", "£6,412.50")
INK, SOFT, FAINT, EDGE, PRU, VERD, VERM, GILT, GAM = "#2B2420", "#5A4E44", "#8C7E6E", "#C9B892", "#2F4F6F", "#4F8A7B", "#B5432F", "#B08D3C", "#D9A936"

EXTRA = """
*{font-variant-ligatures:no-common-ligatures}
.pg{position:absolute;left:28px;top:84px;right:28px;bottom:24px;background:#EFE6D2;border:2px solid #2B2420;outline:5px solid #4A4440;padding:16px 30px}
.pg:after{content:"";position:absolute;inset:7px;border:1px solid #C9B892;pointer-events:none}
.term{color:#2F4F6F;border-bottom:1.5px dotted #2F4F6F;cursor:help}
.step{display:inline-flex;align-items:center;gap:10px;font:700 18px Caslon;color:#8C7E6E}
.step b{width:28px;height:28px;border-radius:50%;border:2px solid #8C7E6E;display:inline-flex;align-items:center;justify-content:center;font:700 16px Franklin}
.step.done{color:#2B2420}.step.done b{background:#2B2420;border-color:#2B2420;color:#EFE6D2}
.step.now{color:#2F4F6F}.step.now b{border-color:#2F4F6F;color:#2F4F6F}
table.lg{width:100%;border-collapse:collapse;font-size:19px}
table.lg th{font:500 13px Franklin;letter-spacing:.09em;text-transform:uppercase;color:#5A4E44;text-align:right;padding:6px 7px;border-bottom:1.5px solid #2B2420;white-space:nowrap}
table.lg th:first-child{text-align:left}
table.lg td{padding:9px 7px;border-bottom:1px solid #D8CBAA;text-align:right;font-variant-numeric:tabular-nums lining-nums;white-space:nowrap}
table.lg td:first-child{text-align:left}
table.lg tr.pick td{background:#E4EAEC;border-top:2px solid #2F4F6F;border-bottom:2px solid #2F4F6F}
table.lg tr.pick td:first-child{border-left:2px solid #2F4F6F}table.lg tr.pick td:last-child{border-right:2px solid #2F4F6F}
table.lg tr.lossrow td{color:#8C7E6E}
.gd{display:flex;align-items:center;gap:10px;font:700 20px Caslon}.gd img{width:34px}
.own{display:inline-block;white-space:nowrap;margin:3px 0 0 44px;background:#F6EBCB;border-left:3px solid #B08D3C;padding:1px 8px;font:500 12px Franklin;letter-spacing:.05em;text-transform:uppercase;color:#7A5A1A}
.pos{color:#346454;font-weight:700}.neg{color:#9E3826}
.cap{display:inline-block;width:64px;height:10px;background:#E2D5B8;border:1px solid #8C7E6E;position:relative;vertical-align:middle}
.cap b{position:absolute;left:0;top:0;bottom:0;background:#6F7F3F}
.foot{position:absolute;left:30px;right:30px;bottom:18px;height:118px;border-top:2px solid #2B2420;display:flex;align-items:center;gap:34px;padding-top:6px}
.qty{display:flex;align-items:center;border:1.5px solid #2B2420;background:#FBF6E8}
.qty span{font:700 26px Franklin;width:44px;text-align:center;color:#2B2420}
.qty b{font:700 26px Caslon;padding:4px 22px;border-left:1px solid #C9B892;border-right:1px solid #C9B892;font-variant-numeric:tabular-nums}
.tog{display:inline-flex;align-items:center;gap:8px;font-size:20px;margin-right:16px}
.tog i{width:20px;height:20px;border:2px solid #2B2420;display:inline-block;position:relative}
.tog.on i{background:#2F4F6F;border-color:#2F4F6F}
.tog.on i:after{content:"";position:absolute;left:5px;top:1px;width:6px;height:11px;border:solid #EFE6D2;border-width:0 3px 3px 0;transform:rotate(45deg)}
.lbl{font:500 13px Franklin;letter-spacing:.09em;text-transform:uppercase;color:#5A4E44;display:block;margin-bottom:6px}
.bigp{font:700 46px Caslon;color:#346454;line-height:1;font-variant-numeric:lining-nums}
.bigp small{font:italic 20px Caslon;color:#5A4E44}
.cta{white-space:nowrap;background:#2F4F6F;color:#EFE6D2;font:700 24px Caslon;padding:16px 34px;border:2px solid #2B2420;box-shadow:3px 3px 0 #2B2420}
.hov{position:absolute;background:#FBF6E8;border:1.5px solid #2B2420;box-shadow:4px 4px 0 rgba(43,36,32,.25);padding:12px 16px;font-size:17px;line-height:1.35;width:330px}
.hov h4{margin:0 0 4px;font:700 19px Caslon}
"""

def map_panel(w=740, h=610):
    # crop of the Britain plate around Lancashire/Cheshire/the Midlands (layout coordinates, britain_layout.json)
    vx, vy, vw, vh = 806, 1222, 216, 178
    LIV, MAN, BHM, SHF, PRE = (848.7, 1312.2), (920.3, 1299.8), (953.5, 1465.3), (994.5, 1316.6), (876.4, 1253.6)
    o = [f'<svg width="{w}" height="{h}" viewBox="{vx} {vy} {vw} {vh}" xmlns="http://www.w3.org/2000/svg" font-family="Caslon" style="display:block;border:2px solid {INK};background:#B7C6C4">']
    o.append(f'<image href="../map/britain_1815.svg" x="0" y="0" width="1600" height="2000"/>')
    # other towns: faint, clickable
    for (x, y), n in ((BHM, "Birmingham"), (SHF, "Sheffield"), (PRE, "Preston")):
        o.append(f'<circle cx="{x}" cy="{y}" r="3.2" fill="#EFE6D2" stroke="{INK}" stroke-width=".9"/><text x="{x+5}" y="{y+1.6}" font-size="6.2" fill="{SOFT}">{n}</text>')
    # chosen: Mersey & Irwell / Bridgewater canal, in ink with a casing
    path = f"M{LIV[0]},{LIV[1]} C862,1322 880,1318 892,1312 S910,1306 {MAN[0]},{MAN[1]}"
    o.append(f'<path d="{path}" fill="none" stroke="#EFE6D2" stroke-width="5.2" stroke-linecap="round"/>')
    o.append(f'<path d="{path}" fill="none" stroke="{PRU}" stroke-width="2.6" stroke-linecap="round"/>')
    o.append(f'<path d="{path}" fill="none" stroke="#EFE6D2" stroke-width=".7" stroke-dasharray="2 3"/>')
    # mode glyph (lock gates) and day plate at mid-route
    mx, my = 884, 1316.5
    o.append(f'<g transform="translate({mx},{my})"><circle r="6.2" fill="#EFE6D2" stroke="{PRU}" stroke-width="1.2"/>'
             f'<path d="M-3.4,-3 L-3.4,3 M3.4,-3 L3.4,3 M-3.4,-1 L0,1.2 L3.4,-1" fill="none" stroke="{PRU}" stroke-width="1.1"/></g>')
    o.append(f'<g transform="translate({mx-27},{my-21})"><rect width="50" height="13" fill="{PRU}"/><text x="25" y="9.2" font-size="7.2" fill="#EFE6D2" text-anchor="middle" font-weight="700">Canal · 2 days</text></g>')
    # arrow head at destination
    o.append(f'<path d="M{MAN[0]-8},{MAN[1]-3.4} L{MAN[0]-3},{MAN[1]+0.2} L{MAN[0]-8.2},{MAN[1]+3.6}" fill="none" stroke="{PRU}" stroke-width="1.6" stroke-linejoin="round"/>')
    # origin / destination markers
    for (x, y), lab, sub, col, dx in ((LIV, "Liverpool", "BUY HERE", GILT, -2), (MAN, "Manchester", "SELL HERE", VERD, 2)):
        o.append(f'<circle cx="{x}" cy="{y}" r="5.6" fill="{col}" stroke="{INK}" stroke-width="1.3"/><circle cx="{x}" cy="{y}" r="8.6" fill="none" stroke="{INK}" stroke-width=".8"/>')
        anchor = "start"
        tx, y = (x - 6, y + 21) if dx < 0 else (x + 11, y)
        o.append(f'<text x="{tx}" y="{y-1}" font-size="9.2" font-weight="700" fill="{INK}" text-anchor="{anchor}">{lab}</text>'
                 f'<text x="{tx}" y="{y+6.4}" font-size="5" letter-spacing=".6" fill="{SOFT}" text-anchor="{anchor}" font-family="Franklin">{sub}</text>')
    # the house's own works: gilt plates under its towns
    for (x, y), lines in ((LIV, ["Your works", "6,400 yd cloth a month"]), (MAN, ["Your works", "1,200 lb yarn a month", "use 4,800 lb cotton"])):
        bx, by = (x - 6, y + 27) if x < 880 else (x + 11, y - 38)
        hh = 4 + 6.2 * len(lines)
        o.append(f'<rect x="{bx}" y="{by}" width="58" height="{hh}" fill="#F6EBCB" stroke="{GILT}" stroke-width="1"/><rect x="{bx}" y="{by}" width="2.4" height="{hh}" fill="{GILT}"/>')
        for i, t in enumerate(lines):
            st = 'font-family="Franklin" font-size="4.2" letter-spacing=".5" fill="#8A6A22"' if i == 0 else f'font-size="5.4" fill="{INK}" font-weight="700"'
            o.append(f'<text x="{bx+5}" y="{by+5.6+6.2*i}" {st}>{t.upper() if i == 0 else t}</text>')
    o.append("</svg>")
    return "".join(o)

ROWS = [  # good, icon, buy there, sell here, carriage, stock/capacity, pick?
    ("Raw cotton", "raw_cotton", "lb", 0.290, 0.372, 0.014, 0.58, True),
    ("Cotton cloth", "cotton_cloth", "yd", 0.118, 0.124, 0.003, 0.80, False),
    ("Sugar", "sugar", "cwt", 2.10, 2.46, 0.14, 0.40, False),
    ("Timber", "timber", "load", 3.40, 3.82, 0.29, 0.55, False),
    ("Salt", "salt", "bushel", 0.090, 0.112, 0.012, 0.90, False),
    ("Tea", "tea", "lb", 0.310, 0.322, 0.004, 0.18, False),
    ("Tobacco", "tobacco", "lb", 0.122, 0.124, 0.004, 0.30, False),
    ("Wool", "wool", "lb", 0.081, 0.078, 0.004, 0.25, False),
]
LOAD = {"Raw cotton": 4800, "Cotton cloth": 6400, "Sugar": 60, "Timber": 40, "Salt": 900, "Tea": 2000, "Tobacco": 3000, "Wool": 3000}

def money(x, d=2):
    return f"£{x:,.{d}f}"

OWN = {"Cotton cloth": "you make 6,400 yd a month here", "Raw cotton": "your mill here uses 4,800 lb a month"}

def table():
    rows = []
    for name, icon, unit, buy, sell, carr, cap, pick in sorted(ROWS, key=lambda r: (r[0] not in OWN, -(r[4] - r[3] - r[5]) * LOAD[r[0]])):
        deliv = buy + carr; marg = sell - deliv; month = marg * LOAD[name]
        cls = "pick" if pick else ("lossrow" if marg <= 0 else "")
        sign = "pos" if marg > 0 else "neg"
        rows.append(f'<tr class="{cls}"><td><span class="gd"><img src="../goods/png/64/{icon}.png">{name}<span class="ital" style="font:italic 15px Caslon;color:#8C7E6E">/ {unit}</span></span>'
                    + (f'<div class="own">{OWN[name]}</div>' if name in OWN else '') + '</td>'
                    f'<td>{money(buy, 3)}</td><td>{money(sell, 3)}</td><td>{money(carr, 3)}</td><td>{money(deliv, 3)}</td>'
                    f'<td class="{sign}">{"+" if marg > 0 else "−"}{money(abs(marg), 3)}</td>'
                    f'<td class="{sign}" style="font-size:22px">{"+" if month > 0 else "−"}{money(abs(month), 0)}</td>'
                    f'<td><span class="cap"><b style="width:{cap*100:.0f}%"></b></span></td></tr>')
    head = ('<tr><th>Good</th><th>Buy there</th><th>Sell here</th><th><span class="term">Carriage</span></th>'
            '<th><span class="term">Delivered</span></th><th>Margin</th><th>Per month</th><th><span class="term">Stock</span></th></tr>')
    return f'<table class="lg">{head}{"".join(rows)}</table>'

steps = ('<div style="display:flex;gap:26px;align-items:center;margin:2px 0 12px">'
         '<span class="step done"><b>1</b>From Liverpool</span><span style="color:#8C7E6E">—</span>'
         '<span class="step done"><b>2</b>To Manchester</span><span style="color:#8C7E6E">—</span>'
         '<span class="step now"><b>3</b>Pick a good</span><span style="color:#8C7E6E">—</span>'
         '<span class="step"><b>4</b>Load and go</span></div>')

modes = ('<div style="display:flex;gap:12px;margin-top:12px;align-items:center"><span class="lbl" style="margin:0">Way</span>'
         '<span class="chip" style="border:2px solid #2F4F6F;height:32px;font-size:15px">Canal · 2 days · £0.014/lb</span>'
         '</div><div class="ital" style="font-size:17px;margin-top:8px">Click a town for the origin, then the destination. Ports abroad show where you keep an <span class="term">agency</span>.</div>')

hover = ('<div class="hov" style="left:1420px;top:560px"><h4>Delivered cost</h4>What a pound of cotton costs you on the Manchester quay: '
         'the Liverpool price <b>£0.290</b> plus canal carriage and tolls <b>£0.014</b>. Sell above <b>£0.304</b> and the trip pays.</div>')

foot = f"""<div class="foot">
 <div><span class="lbl">Load each month</span><div class="qty"><span>−</span><b>4,800 lb</b><span>+</span></div><div style="font:500 13px Franklin;letter-spacing:.06em;text-transform:uppercase;color:#7A5A1A;margin-top:5px">= your mill's use</div></div>
 <div><span class="lbl">Orders</span><span class="tog on"><i></i>Buy there</span><span class="tog on"><i></i>Sell here</span><span class="tog"><i></i><span class="term">Insure</span></span></div>
 <div><span class="lbl">Risk</span><div style="font:700 26px Caslon;white-space:nowrap">1% <span class="ital" style="font:italic 16px Caslon;color:#5A4E44">loss</span></div></div>
 <div><span class="lbl">News</span><div style="font:700 22px Caslon;color:#8E5A1A">prices 2 days old</div><div class="ital" style="font-size:15px">by the canal packet</div></div>
 <div style="margin-left:auto;text-align:right"><div class="bigp">+£326 <small>a month</small></div><div class="ital" style="font-size:16px;color:#5A4E44">one load · 58% of stock there</div></div>
 <div class="cta">Create route ›</div>
</div>"""

body = f"""<div class="pg">
<div class="hd" style="height:52px"><h1 style="font-size:40px">Route planner</h1><span class="ital" style="font-size:20px">A standing order to carry goods between two towns, every trip, until you stop it</span>
 <div style="margin-left:auto"><div class="btn">‹ Back to the map</div></div></div>
{steps}
<div style="display:flex;gap:30px">
 <div style="width:740px">{map_panel()}{modes}</div>
 <div style="flex:1"><div class="fh"><em>What pays on this road</em>Liverpool → Manchester · best first · click a row to pick</div>{table()}
  <div class="ital" style="font-size:16px;margin-top:8px;color:#5A4E44">Your own goods first (gilt tags). Greyed goods lose money here.</div></div>
</div>
{hover}{foot}
</div>"""

html = f"""<!doctype html><html><head><meta charset="utf-8"><title>Route planner</title><style>{CSS}{EXTRA}</style></head><body>
<div id="desk"></div>{TOP}{body}
<div class="mock" style="left:36px;bottom:2px">MOCK — placeholder numbers, not game data · Route planner for the trade-route thread</div></body></html>"""
(UI / "_mock_route_planner.html").write_text(html)
print("wrote", UI / "_mock_route_planner.html")
