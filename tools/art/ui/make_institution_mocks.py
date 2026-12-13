#!/usr/bin/env python3
"""Mocks for civic institutions (ADR-028, town-growth thread; Cem 2026-12-13: fund hospitals, universities, museums, societies;
name them and choose how they look). Three pages, 1920x1080, MOCK numbers only:
  _mock_institutions_town.html   town card > Growth > Institutions (service bars, institutions, Found... rows, civic sites),
                                 with a founded institution standing on a civic site of the town plan
  _mock_institutions_found.html  the Found... folio: name field, look picker (style / material / ornament, each with its cost
                                 and date locks), live elevation preview with the name on the frieze, cost and effect
  _mock_institutions_kit.html    the civic building kit: 4 styles x 4 ornaments, and the 3 materials (parts, not 48 drawings)
Render: node tools/art/render.js --sheet <png> <html> 1920."""
import importlib.util, pathlib, sys
HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import civic_kit as K
spec = importlib.util.spec_from_file_location("lm", HERE / "make_logistics_mocks.py")
lm = importlib.util.module_from_spec(spec); spec.loader.exec_module(lm)
UI, CSS, EXTRA, MORE, TOP = lm.UI, lm.CSS, lm.EXTRA, lm.MORE, lm.TOP
TOP = TOP.replace("Thu 4 May 1815", "Mon 6 July 1835").replace("YOUR FAMILY FIRM", "ASHWORTH &amp; SONS").replace("£6,412.50", "£48,210.00")

STYLE = """
.side{position:absolute;right:28px;top:84px;bottom:24px;width:680px;background:#EFE6D2;border:2px solid #2B2420;outline:5px solid #4A4440;padding:14px 22px;overflow:hidden}
.tabs{display:flex;border-bottom:1.5px solid #2B2420;margin-bottom:10px}.tabs span{padding:6px 14px;font:400 18px Caslon;color:#5A4E44}.tabs .on{color:#2B2420;border:1.5px solid #2B2420;border-bottom:none;background:#F7F1E3;margin-bottom:-1.5px}
.h1{font:700 26px Caslon}.sub{font:500 12px Franklin;letter-spacing:.08em;text-transform:uppercase;color:#5A4E44;margin:12px 0 6px;display:flex;justify-content:space-between}
.svc{display:grid;grid-template-columns:110px 1fr 54px;gap:6px 12px;align-items:center;font-size:18px}
.svc .bar{height:12px;background:#E2D5B8;border:1px solid #8C7E6E;position:relative}.svc .bar b{position:absolute;left:0;top:0;bottom:0}
.svc .pc{text-align:right;font-variant-numeric:tabular-nums lining-nums;font-weight:700}
.svc .nt{grid-column:2/4;font:italic 15px Caslon;color:#5A4E44;margin:-4px 0 4px}
.ir{display:flex;align-items:center;gap:12px;padding:7px 10px;border-bottom:1px solid #D8CBAA;background:#FBF6E8}
.ir .el{width:74px;height:60px;flex:none}.ir .el svg{width:74px;height:75px;margin-top:-14px}
.ir .nm{flex:1;min-width:0}.ir .nm b{font:700 18px Caslon;display:block;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}.ir .nm small{font:italic 14px Caslon;color:#5A4E44}
.ir .q{width:70px}.ir .q .bar{height:6px;background:#E2D5B8;position:relative}.ir .q .bar b{position:absolute;left:0;top:0;bottom:0;background:#346454}.ir .q small{font:italic 12px Caslon;color:#8C7E6E}
.ir .fg{width:110px;text-align:right;font:700 17px Caslon;font-variant-numeric:tabular-nums lining-nums;white-space:nowrap}.ir .fg small{display:block;font:italic 12px Caslon;color:#8C7E6E}
.ir.you{border-left:4px solid #8E2F3A}
.fr{display:flex;align-items:center;gap:12px;padding:6px 10px;border-bottom:1px solid #E2D5B8;font-size:17px}
.fr .ic{width:26px;height:26px;flex:none;border:1.5px solid #2B2420;border-radius:50%}.fr b{font:700 17px Caslon}
.fr .ef{flex:1;font:italic 14px Caslon;color:#5A4E44}.fr .co{width:118px;text-align:right;font-variant-numeric:tabular-nums lining-nums;white-space:nowrap}
.fr.lock{color:#8C7E6E}.fr.lock b{color:#8C7E6E}.lk{font:500 11px Franklin;letter-spacing:.06em;text-transform:uppercase;color:#8A6A22;border:1px solid #B08D3C;background:#F6EBCB;padding:1px 6px;white-space:nowrap}
.sites{display:flex;gap:6px}.sites i{width:22px;height:16px;border:1.5px solid #2B2420;display:inline-block}.sites i.u{background:#8E2F3A}.sites i.f{border-style:dashed}
.lnk{color:#2F4F6F;border-bottom:1.5px dotted #2F4F6F}
"""
SVC_COL = {"Health": "#9E3826", "Streets": "#7A5434", "Culture": "#C3913A", "Learning": "#2F4F6F"}

def el(style, mat, orn, frieze=None):
    return K.elevation(style, mat, orn, frieze)

def svc(name, pct, note):
    return (f'<span>{name}</span><div class="bar"><b style="width:{pct}%;background:{SVC_COL[name]}"></b></div><span class="pc">{pct}%</span>'
            f'<span class="nt">{note}</span>')

def inst(style, mat, orn, name, sub, q, fig, figsub, you=False):
    return (f'<div class="ir{" you" if you else ""}"><div class="el">{el(style, mat, orn)}</div><div class="nm"><b>{name}</b><small>{sub}</small></div>'
            f'<div class="q"><div class="bar"><b style="width:{q}%"></b></div><small>quality {q}%</small></div><div class="fg">{fig}<small>{figsub}</small></div><div style="color:#2F4F6F;font-weight:700">›</div></div>')

def found(name, svc_, cost, upkeep, cap, effect, lock=None):
    c = SVC_COL[svc_]
    lk = f'<span class="lk">{lock}</span>' if lock else ""
    return (f'<div class="fr{" lock" if lock else ""}"><span class="ic" style="background:{c}{"55" if lock else ""}"></span><div style="width:200px"><b>{name}</b><br>'
            f'<span style="font:italic 13px Caslon;color:#8C7E6E">{svc_} · serves {cap}</span></div><div class="ef">{effect} {lk}</div>'
            f'<div class="co"><b>£{cost}</b><br><span style="font:italic 13px Caslon;color:#8C7E6E">£{upkeep} a year</span></div></div>')

side_town = f"""<div class="side">
<div class="tabs"><span>Market</span><span>Industry</span><span>Routes</span><span class="on">Growth</span></div>
<div style="display:flex;justify-content:space-between;align-items:baseline"><div class="h1">Manchester</div><div class="ital" style="font-size:16px">182,400 souls · growing 2.4% a year · <span class="lnk">population and growth ›</span></div></div>
<div class="sub"><span>Services · share of the town served</span><span>town pull ×1.06</span></div>
<div class="svc">{svc("Health", 38, "Works here keep ×0.81 of the people they draw (×0.60 with none, ×1.15 with all). Most of the boom dies or leaves.")}
{svc("Streets", 64, "Paving, lighting, drains: +10% pull")}{svc("Culture", 0, "None yet: a park comes from about 1840")}{svc("Learning", 45, "Lit. and Phil. members’ houses get new methods a year early")}</div>
<div class="sub"><span>Institutions in Manchester · 3</span><span style="display:flex;gap:10px;align-items:center">Civic sites 3 of 4 used <span class="sites"><i class="u"></i><i class="u"></i><i class="u"></i><i class="f"></i></span></span></div>
{inst("Palladian", "stone", "columned", "The Ashworth Infirmary", "Health · patron: you · endowed, pays itself 6 more years", 92, "£1,500", "upkeep a year", True)}
{inst("Greek Revival", "stone", "plain", "Manchester Lit. and Phil.", "Learning · public subscription, 1781", 80, "£1,000", "upkeep a year")}
{inst("Palladian", "brick", "towered", "Police and Improvement Commission", "Streets · town rates", 70, "£2,000", "upkeep a year")}
<div class="sub"><span>Found an institution · £ to found · upkeep</span><span>you name it and choose its look</span></div>
{found("Fever hospital", "Health", "15,000", "1,200", "30,000", "Halves the toll of epidemic years.")}
{found("Waterworks company", "Health", "120,000", "6,000", "150,000", "Clean water for the whole town; a private company until 1848.")}
{found("Mechanics’ institute", "Learning", "15,000", "1,200", "30,000", "Works here use 3% less labour at full Learning.")}
{found("Park", "Culture", "40,000", "1,500", "60,000", "Pull for the town; a quiet word with the Tory bench.", "from about 1840")}
{found("Public library", "Culture", "30,000", "2,500", "50,000", "Pull; status.", "needs the Public Libraries Act")}
{found("University college", "Learning", "250,000", "15,000", "200,000", "Family know-how learned twice as fast here.", "from 1851")}
<div class="ital" style="font-size:14px;margin-top:6px">Mostly a gift: the profit back to your works covers under a third of the cost. The rest is standing, and your name on the front.</div>
</div>"""

def plan_overlay():
    # one civic site used by the player's infirmary (drawn larger), one free site dashed, on fixture-like spots
    sprite = el("Palladian", "stone", "columned", "Ashworth Infirmary").replace('<svg viewBox', '<svg width="180" height="183" viewBox')
    return f"""
<div class="box" style="left:520px;top:360px;width:180px">{sprite}</div>
<div class="box" style="left:640px;top:350px"><svg width="40" height="40"><path d="M6 4V36" stroke="#2B2420" stroke-width="2"/><path d="M6 4h26l-7 7 7 7H6z" fill="#8E2F3A" stroke="#2B2420" stroke-width="1.4"/></svg></div>
<div class="box" style="left:500px;top:556px;background:#FBF6E8;border:1.5px solid #2B2420;padding:4px 10px;font:700 16px Caslon;white-space:nowrap">The Ashworth Infirmary <span class="ital" style="font-size:13px">· yours · 1829</span></div>
<div class="box" style="left:930px;top:640px;width:150px;height:86px;border:2.5px dashed #2B2420;background:rgba(239,230,210,.75);display:flex;flex-direction:column;align-items:center;justify-content:center">
 <svg width="40" height="28" viewBox="0 0 40 28"><path d="M4 12L20 3L36 12z" fill="#E8DCC0" stroke="#2B2420" stroke-width="1.6"/><path d="M8 12v12M16 12v12M24 12v12M32 12v12M3 25h34" stroke="#2B2420" stroke-width="2"/></svg>
 <span style="font:500 11px Franklin;letter-spacing:.08em;text-transform:uppercase">Civic site · free</span><span class="lnk" style="font-size:14px">Found here ›</span></div>"""

town_html = f"""<!doctype html><html><head><meta charset="utf-8"><title>Institutions</title><style>{CSS}{EXTRA}{MORE}{STYLE}
.mapbg{{position:absolute;left:28px;top:84px;right:740px;bottom:24px;border:2px solid #2B2420;overflow:hidden;background:#E9DFC6}}
.mapbg img{{width:100%;height:100%;object-fit:cover;opacity:.92}}</style></head><body>
<div id="desk"></div>{TOP}<div class="mapbg"><img src="../city/manchester/plan_1835.svg"></div>{plan_overlay()}{side_town}
<div class="mock" style="left:36px;bottom:2px">MOCK — placeholder numbers · Town card › Growth › Institutions, and a founded institution on a civic site</div></body></html>"""
(UI / "_mock_institutions_town.html").write_text(town_html)

# ---- the Found... folio ----
NAME = "The Ashworth Mechanics’ Institute"
CHOSEN = ("Gothic Revival", "brick", "towered")
def tile(content, label, sub, on=False, lock=None):
    st = "border:3px solid #2F4F6F;background:#E4EAEC" if on else "border:1.5px solid #8C7E6E;background:#FBF6E8"
    op = "opacity:.45;" if lock else ""
    return (f'<div style="{st};width:150px;padding:4px 6px 6px;text-align:center;position:relative"><div style="{op}height:100px;overflow:hidden">{content}</div>'
            f'<div style="font:700 15px Caslon;white-space:nowrap">{label}</div><div style="font:italic 13px Caslon;color:{"#8A6A22" if lock else "#5A4E44"}">{lock or sub}</div></div>')
def mini(style, mat, orn):
    return el(style, mat, orn).replace('<svg viewBox', '<svg width="138" height="140" style="margin-top:-30px" viewBox')
def swatch(mat, on=False, lock=None):
    w, t, c = K.MAT[mat]
    sw = (f'<svg width="110" height="70"><rect x="2" y="2" width="106" height="66" fill="{w}" stroke="#2B2420" stroke-width="2"/>'
          + "".join(f'<path d="M3 {y}H107" stroke="{c}" stroke-width="1"/>' for y in range(8, 68, 6 if mat == "brick" else 11))
          + (f'<rect x="2" y="30" width="106" height="8" fill="{t}" stroke="#2B2420" stroke-width="1"/>' if mat == "terracotta" else "") + '</svg>')
    return tile(f'<div style="padding-top:14px">{sw}</div>', mat.capitalize(), "no extra cost", on, lock)

base = 15000
orn_cost = {o: int(base * .15 * i) for i, o in enumerate(K.ORNAMENTS)}
style_row = "".join(tile(mini(s, "brick" if s == "Gothic Revival" else "stone", "plain"), s, "no extra cost", s == CHOSEN[0], "from about 1845" if s == "Italianate" else None) for s in K.STYLES)
mat_row = "".join(swatch(m, m == CHOSEN[1], "from 1860" if m == "terracotta" else None) for m in K.MATERIALS)
orn_row = "".join(tile(mini(CHOSEN[0], CHOSEN[1], o), o.capitalize(), "+£0" if o == "plain" else f"+£{orn_cost[o]:,} · +{15 * K.ORNAMENTS.index(o)}%", o == CHOSEN[2]) for o in K.ORNAMENTS)
preview = el(*CHOSEN, frieze="Ashworth Mechanics' Institute").replace('<svg viewBox', '<svg width="440" height="447" viewBox')
total = base + orn_cost[CHOSEN[2]]

found_html = f"""<!doctype html><html><head><meta charset="utf-8"><title>Found an institution</title><style>{CSS}{EXTRA}{MORE}{STYLE}
.mapbg{{position:absolute;left:28px;top:84px;right:28px;bottom:24px;border:2px solid #2B2420;overflow:hidden;background:#E9DFC6}}
.mapbg img{{width:100%;height:100%;object-fit:cover;opacity:.5;filter:grayscale(.4)}}
.folio{{position:absolute;left:150px;top:118px;width:1620px;height:900px;background:#EFE6D2;border:2px solid #2B2420;outline:6px solid #4A4440;box-shadow:10px 10px 0 rgba(43,36,32,.3);padding:22px 30px}}
.lab{{font:500 12px Franklin;letter-spacing:.08em;text-transform:uppercase;color:#5A4E44;margin:14px 0 6px}}
.row{{display:flex;gap:12px}}
.field{{border:2px solid #2F4F6F;background:#FBF6E8;padding:8px 14px;font:400 24px Caslon;width:760px;display:flex;justify-content:space-between;align-items:center}}
.kv{{display:grid;grid-template-columns:auto 1fr;gap:6px 18px;font-size:18px}}.kv span:nth-child(odd){{font:italic 16px Caslon;color:#5A4E44}}.kv span:nth-child(even){{text-align:right;font-variant-numeric:tabular-nums lining-nums}}
</style></head><body>
<div id="desk"></div>{TOP}<div class="mapbg"><img src="../city/manchester/plan_1835.svg"></div>
<div class="folio">
<div style="display:flex;justify-content:space-between;align-items:baseline"><div><span style="font:700 32px Caslon">Found a mechanics’ institute</span> <span class="ital" style="font-size:18px">· Manchester · on the free civic site by St Ann’s</span></div><span style="font:700 22px Franklin;color:#5A4E44">✕</span></div>
<div style="display:flex;gap:36px;margin-top:6px">
<div style="width:820px">
 <div class="lab">Its name · on the front of the building</div>
 <div class="field"><span>{NAME}<span style="border-left:2px solid #2B2420;margin-left:2px"></span></span><span class="ital" style="font-size:14px">33 of 40</span></div>
 <div class="lab">Style</div><div class="row">{style_row}</div>
 <div class="lab">Material</div><div class="row">{mat_row}</div>
 <div class="lab">Ornament · each step adds 15% to the cost and to the prestige</div><div class="row">{orn_row}</div>
</div>
<div style="width:690px">
 <div class="lab">As it will stand</div>
 <div style="border:1.5px solid #8C7E6E;background:#E4E9E2;height:450px;overflow:hidden;display:flex;justify-content:center"><div style="margin-top:0">{preview}</div></div>
 <div class="kv" style="margin-top:14px"><span>To found</span><span>£{base:,} <span class="ital" style="font-size:14px">+ towered £{orn_cost[CHOSEN[2]]:,}</span> = <b>£{total:,}</b></span>
 <span>Upkeep</span><span>£1,200 a year · <span class="lnk">endow it</span> or pay each January</span>
 <span>Serves</span><span>30,000 people · Learning 45% → 61%</span>
 <span>Effect</span><span>Works in Manchester use 3% less labour at full Learning</span>
 <span>Standing</span><span class="pos">+1.8 once, +0.1 a year while it bears your name</span></div>
 <div class="ital" style="font-size:14px;margin-top:8px">Rename it whenever you like. Refacing in another style costs 10% and once a decade.</div>
 <div style="display:flex;gap:12px;justify-content:flex-end;margin-top:14px"><div class="btn">Cancel</div><div class="btn pri">Found it · £{total:,}</div></div>
</div></div></div>
<div class="mock" style="left:36px;bottom:2px">MOCK — placeholder numbers · Found… folio: name, look picker (style, material, ornament), live preview</div></body></html>"""
(UI / "_mock_institutions_found.html").write_text(found_html)

# ---- the kit sheet ----
cells = "".join(f'<div class="c"><div class="t">{s} · {o}</div>{el(s, "brick" if s == "Gothic Revival" else "stone", o)}</div>' for s in K.STYLES for o in K.ORNAMENTS)
mats = "".join(f'<div class="c"><div class="t">Italianate · plain · {m}</div>{el("Italianate", m, "plain")}</div>' for m in K.MATERIALS)
kit_html = f"""<!doctype html><html><head><meta charset="utf-8"><title>Civic kit</title><style>{CSS}
body{{background:#EFE6D2}}.g{{position:absolute;left:30px;top:108px;display:grid;grid-template-columns:repeat(5,360px);gap:6px 10px}}
.c{{border:1px solid #C9B892;background:#F4EEDF;height:224px;overflow:hidden}}.c svg{{width:240px;height:244px;margin:-34px 0 0 60px}}.t{{font:500 13px Franklin;letter-spacing:.06em;text-transform:uppercase;padding:6px 10px;color:#5A4E44}}
</style></head><body>
<div class="box" style="left:30px;top:24px"><div style="font:700 34px Caslon">Civic buildings: built from parts</div>
<div class="ital" style="font-size:18px">4 styles × 4 ornaments are drawn as a body, a roof and a crown or porch; the 3 materials are palettes. 48 looks from about 20 parts, drawn in code like the plot marks, so every look also works small on the town plan.</div></div>
<div class="g">{"".join(cells.split('</div><div class="c">')[0:0])}{cells.replace('<div class="c">', '<div class="c">', -1)}</div>
<div class="mock" style="left:36px;bottom:2px">MOCK — kit prototype (tools/art/ui/civic_kit.py) · columns: plain, columned, towered, domed · rows: Palladian, Greek Revival, Gothic Revival, Italianate</div></body></html>"""
# 4 ornaments per row + a fifth column for the material swatches
grid = ""
for i, s in enumerate(K.STYLES):
    grid += "".join(f'<div class="c"><div class="t">{s} · {o}</div>{el(s, "brick" if s == "Gothic Revival" else "stone", o)}</div>' for o in K.ORNAMENTS)
    if i < 3:
        m = K.MATERIALS[i]
        grid += f'<div class="c"><div class="t">material: {m}</div>{el("Italianate", m, "plain")}</div>'
    else:
        grid += '<div class="c" style="border:none;background:none"></div>'
kit_html = kit_html.split('<div class="g">')[0] + f'<div class="g">{grid}</div>' + '<div class="mock"' + kit_html.split('<div class="mock"')[1]
(UI / "_mock_institutions_kit.html").write_text(kit_html)
print("wrote 3 mocks")

# ---- v2 of the town tab (Cem 2026-12-13: "very text dense"): gauges, icon rows, type tiles; explanations on hover ----
ICON = {  # small engraved glyphs per service
    "Health": '<path d="M9 4h6v5h5v6h-5v5H9v-5H4V9h5z" fill="#F7F1E3" stroke="#2B2420" stroke-width="1.4"/>',
    "Streets": '<path d="M12 21V8M8 8h8l-2-4h-4z" stroke="#2B2420" stroke-width="1.6" fill="#F7F1E3"/><circle cx="12" cy="11" r="2" fill="#D9A936"/>',
    "Culture": '<path d="M4 9l8-5 8 5zM6 10v8M10 10v8M14 10v8M18 10v8M4 19h16" stroke="#2B2420" stroke-width="1.5" fill="#F7F1E3"/>',
    "Learning": '<path d="M3 6c3-1 6-1 9 1c3-2 6-2 9-1v12c-3-1-6-1-9 1c-3-2-6-2-9-1z M12 7v12" stroke="#2B2420" stroke-width="1.5" fill="#F7F1E3"/>',
}
def ico(svc_, size=44):
    return (f'<svg width="{size}" height="{size}" viewBox="-4 -4 32 32"><circle cx="12" cy="12" r="15" fill="{SVC_COL[svc_]}" stroke="#2B2420" stroke-width="1.6"/>{ICON[svc_]}</svg>')
def gauge(svc_, pct, badge=""):
    return (f'<div class="gg"><div style="display:flex;align-items:center;gap:10px">{ico(svc_)}<div style="flex:1"><div style="display:flex;justify-content:space-between;align-items:baseline">'
            f'<span style="font:400 19px Caslon">{svc_}</span><span style="font:700 26px Caslon">{pct}%</span></div>'
            f'<div class="gbar"><b style="width:{pct}%;background:{SVC_COL[svc_]}"></b></div></div></div>{badge}</div>')
def irow(style, mat, orn, name, svc_, q, you=False):
    flag = '<svg width="18" height="22"><path d="M3 2V21" stroke="#2B2420" stroke-width="1.6"/><path d="M3 2h13l-4 4 4 4H3z" fill="#8E2F3A" stroke="#2B2420"/></svg>' if you else ""
    pips = "".join(f'<i style="background:{"#346454" if k < round(q / 20) else "#E2D5B8"}"></i>' for k in range(5))
    return (f'<div class="ir2"><div class="el">{el(style, mat, orn)}</div>{ico(svc_, 26)}<b>{name}</b>{flag}<span class="pp">{pips}</span><span style="color:#2F4F6F;font-weight:700">›</span></div>')
def ttile(svc_, name, cost, lock=False):
    return (f'<div class="tt{" lk2" if lock else ""}">{ico(svc_, 34)}<div><b>{name}</b><span>{"🔒 " if lock else ""}£{cost}</span></div></div>')

STYLE2 = """
.gg{background:#FBF6E8;border:1px solid #C9B892;padding:10px 12px;position:relative}
.gbar{height:10px;background:#E2D5B8;border:1px solid #8C7E6E;position:relative;margin-top:4px}.gbar b{position:absolute;left:0;top:0;bottom:0}
.bdg{display:inline-block;margin-top:8px;font:500 12px Franklin;letter-spacing:.06em;text-transform:uppercase;color:#9E3826;border:1.5px solid #9E3826;background:#F6E2DA;padding:2px 8px}
.ir2{display:flex;align-items:center;gap:12px;padding:6px 10px;border-bottom:1px solid #D8CBAA;background:#FBF6E8}
.ir2 .el{width:64px;height:50px;flex:none;overflow:hidden}.ir2 .el svg{width:64px;height:65px;margin-top:-12px}
.ir2 b{font:700 19px Caslon;flex:1;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.pp{display:flex;gap:3px}.pp i{width:12px;height:12px;border:1px solid #2B2420;display:inline-block}
.tt{display:flex;gap:10px;align-items:center;border:1px solid #C9B892;background:#FBF6E8;padding:8px 10px}.tt b{display:block;font:700 17px Caslon;white-space:nowrap}.tt span{font:400 16px Caslon;color:#5A4E44}
.tt.lk2{opacity:.5}
.hov{position:absolute;background:#FBF6E8;border:1.5px solid #2B2420;box-shadow:5px 5px 0 rgba(43,36,32,.25);padding:10px 14px;font-size:16px;line-height:1.35;width:330px;z-index:4}
"""
side_v2 = f"""<div class="side">
<div class="tabs"><span>Market</span><span>Industry</span><span>Routes</span><span class="on">Growth</span></div>
<div style="display:flex;justify-content:space-between;align-items:baseline"><div class="h1">Manchester</div><div style="font:400 19px Caslon">182,400 <span class="pos">▲ 2.4%</span></div></div>
<div class="sub"><span>Services</span></div>
<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px">
{gauge("Health", 38, '<span class="bdg">Works keep ×0.81</span>')}{gauge("Streets", 64)}{gauge("Culture", 0)}{gauge("Learning", 45)}
</div>
<div class="sub" style="margin-top:16px"><span>Institutions</span><span style="display:flex;gap:8px;align-items:center">Sites <span class="sites"><i class="u"></i><i class="u"></i><i class="u"></i><i class="f"></i></span> 3 of 4</span></div>
{irow("Palladian", "stone", "columned", "The Ashworth Infirmary", "Health", 92, True)}
{irow("Greek Revival", "stone", "plain", "Manchester Lit. and Phil.", "Learning", 80)}
{irow("Palladian", "brick", "towered", "Improvement Commission", "Streets", 70)}
<div class="sub" style="margin-top:16px"><span>Found</span></div>
<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:8px">
{ttile("Health", "Fever hospital", "15,000")}{ttile("Health", "Waterworks", "120,000")}{ttile("Learning", "Mechanics’ inst.", "15,000")}
{ttile("Culture", "Park", "40,000", True)}{ttile("Culture", "Library", "30,000", True)}{ttile("Learning", "University", "250,000", True)}
</div>
</div>
<div class="hov" style="left:868px;top:212px"><b>Health 38%</b><br>Infirmaries and clean water. Works here keep <b>×0.81</b> of the people they draw: ×0.60 with none, ×1.15 with all. The rest die or leave.</div>"""
town2 = f"""<!doctype html><html><head><meta charset="utf-8"><title>Institutions v2</title><style>{CSS}{EXTRA}{MORE}{STYLE}{STYLE2}
.mapbg{{position:absolute;left:28px;top:84px;right:740px;bottom:24px;border:2px solid #2B2420;overflow:hidden;background:#E9DFC6}}
.mapbg img{{width:100%;height:100%;object-fit:cover;opacity:.92}}</style></head><body>
<div id="desk"></div>{TOP}<div class="mapbg"><img src="../city/manchester/plan_1835.svg"></div>{plan_overlay()}{side_v2}
<div class="mock" style="left:36px;bottom:2px">MOCK v2 — placeholder numbers · Town card › Growth: gauges, icon rows, type tiles; explanations on hover (shown on Health)</div></body></html>"""
(UI / "_mock_institutions_town_v2.html").write_text(town2)
print("wrote v2")

# ---- v3: a service gauge opens in place (Cem 2026-12-13: "build dropdowns into the different services ... inputs/effects") ----
def scale_bar(lo, hi, val, lo_l, hi_l):
    pos = (val - lo) / (hi - lo) * 100
    return (f'<div style="position:relative;height:34px;margin:26px 8px 6px"><div style="position:absolute;left:0;right:0;top:12px;height:8px;background:linear-gradient(90deg,#E8C9BE,#CFE0D6);border:1px solid #8C7E6E"></div>'
            f'<div style="position:absolute;left:{pos}%;top:2px;width:3px;height:28px;background:#2B2420;margin-left:-1px"></div>'
            f'<div style="position:absolute;left:{pos}%;top:-16px;transform:translateX(-50%);font:700 16px Caslon">×{val:.2f}</div>'
            f'<div style="position:absolute;left:0;top:24px;font:italic 13px Caslon;color:#5A4E44">{lo_l}</div><div style="position:absolute;right:0;top:24px;font:italic 13px Caslon;color:#5A4E44">{hi_l}</div></div>')
def inrow(icon, name, calc, served, you=False):
    return (f'<div style="display:grid;grid-template-columns:30px 1fr 150px 86px;gap:8px;align-items:center;padding:4px 0;border-bottom:1px dotted #C9B892;font-size:16px">'
            f'{icon}<span>{name}{" <span style=\"color:#8E2F3A\">⚑</span>" if you else ""}</span><span class="ital" style="font-size:14px;text-align:right">{calc}</span><b style="text-align:right">{served}</b></div>')
health_open = f"""<div class="gg" style="grid-column:1/3;border:2px solid #2F4F6F">
<div style="display:flex;align-items:center;gap:10px">{ico("Health")}<div style="flex:1"><div style="display:flex;justify-content:space-between;align-items:baseline">
<span style="font:400 19px Caslon">Health <span style="color:#2F4F6F;font-weight:700">▾</span></span><span style="font:700 26px Caslon">38%</span></div>
<div class="gbar"><b style="width:38%;background:#9E3826"></b></div></div></div>
<div class="sub" style="margin-top:10px"><span>What serves it</span><span>people served</span></div>
{inrow('<span class="el" style="width:30px">' + el("Palladian", "stone", "columned").replace('<svg viewBox', '<svg width="30" height="31" viewBox') + '</span>', "The Ashworth Infirmary", "40,000 × quality 92%", "36,800", True)}
{inrow(ico("Health", 24), "Background provision", "dispensaries, charities", "32,500")}
<div style="display:grid;grid-template-columns:1fr 160px;font-size:16px;padding:4px 0"><span class="ital">served of 182,400 people</span><b style="text-align:right">69,300 · 38%</b></div>
<div class="sub" style="margin-top:6px"><span>What it does</span></div>
<div style="font-size:16px">Works here keep this share of the people they draw:</div>
{scale_bar(0.60, 1.15, 0.81, "×0.60 none", "×1.15 all")}
<div style="display:flex;gap:10px;align-items:center;margin-top:10px;background:#F6EBCB;border-left:3px solid #B08D3C;padding:6px 10px;font-size:16px">
<span style="flex:1">A <b>fever hospital</b> would serve 30,000 more: Health <b>54%</b>, works keep <b>×0.90</b>.</span><div class="btn" style="height:34px;font-size:15px">Found… £15,000</div></div>
</div>"""
side_v3 = side_v2.replace(gauge("Health", 38, '<span class="bdg">Works keep ×0.81</span>'), health_open)
side_v3 = side_v3.replace('<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px">', '<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:10px">', 1)
side_v3 = side_v3.replace('grid-column:1/3', 'grid-column:1/4')
side_v3 = side_v3.split('<div class="hov"')[0]
# a narrower gauge for the three closed ones: name and % stacked
for svc_, pct in (("Streets", 64), ("Culture", 0), ("Learning", 45)):
    side_v3 = side_v3.replace(gauge(svc_, pct), f'<div class="gg" style="padding:8px 10px"><div style="display:flex;align-items:center;gap:8px">{ico(svc_, 34)}<span style="font:400 17px Caslon;flex:1">{svc_} <span style="color:#2F4F6F">›</span></span><b style="font:700 20px Caslon">{pct}%</b></div><div class="gbar"><b style="width:{pct}%;background:{SVC_COL[svc_]}"></b></div></div>')
# keep the panel within the page: drop the Found tiles' second row (locked types stay on the Found… folio)
town3 = town2.replace(side_v2, side_v3).replace("MOCK v2", "MOCK v3").replace("explanations on hover (shown on Health)", "a gauge opens in place: inputs and effects (Health shown)")
town3 = town3.split('<div class="hov"')[0] + '<div class="mock"' + town3.split('<div class="mock"')[1] if '<div class="hov"' in town3 else town3
(UI / "_mock_institutions_town_v3.html").write_text(town3)
print("wrote v3")
