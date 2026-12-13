#!/usr/bin/env python3
"""Mocks for the full-screen Parliament view (asked by the Parliament thread, 2026-12-13): the chamber with every seat,
the order paper as a bill ladder, petitions, the country's temper, your interest; and the Great Debate in the chamber.
Reuses the house CSS/top bar from _mock_v3_commodity.html. Writes client/assets/ui/_mock_parliament_screen{,_debate}.html;
render: node tools/art/render.js --sheet <png> <html> 1920. MOCK numbers only."""
import math, pathlib, random, re
UI = pathlib.Path(__file__).resolve().parents[3] / "client/assets/ui"
base = (UI / "_mock_v3_commodity.html").read_text()
CSS = re.search(r"<style>(.*?)</style>", base, re.S).group(1)
TOP = re.search(r'(<div id="top" class="box">.*?\n</div>)', base, re.S).group(1)
TOP = TOP.replace("Tue 12 March 1771", "Mon 6 March 1815").replace("£1,204.38", "£18,640.00")
INK, SOFT, FAINT, PL, PD, EDGE = "#2B2420", "#5A4E44", "#8C7E6E", "#F7F1E3", "#E2D5B8", "#C9B892"
LAND, MAN, CROWN, RAD, GILT, VERM, VERD = "#6F7F3F", "#2F4F6F", "#8E2F3A", "#D9A936", "#B08D3C", "#B5432F", "#4F8A7B"
BENCH = "#7F9A6A"   # Commons green, as a wash
# Tory interests in warm inks, Whig interests in cool ones
T_COURT, T_LAND, T_MERC = "#8E2F3A", "#7A5434", "#C3913A"
W_GRAND, W_MAN, W_RAD = "#4F8A7B", "#2F4F6F", "#D9A936"

EXTRA = """
*{font-variant-ligatures:no-common-ligatures}
.pg{position:absolute;left:28px;top:84px;right:28px;bottom:24px;background:#EFE6D2;border:2px solid #2B2420;outline:5px solid #4A4440;padding:16px 30px}
.pg:after{content:"";position:absolute;inset:7px;border:1px solid #C9B892;pointer-events:none}
.cols{display:flex;gap:30px}
.card{border:1px solid #C9B892;background:#F7F1E3;padding:12px 18px}
.big{font-size:28px;line-height:1.1}
.meter{position:relative;height:12px;background:#E2D5B8;border:1px solid #8C7E6E;margin-top:8px}
.meter b{position:absolute;left:0;top:0;bottom:0}
.meter u{position:absolute;top:-5px;bottom:-5px;border-left:2px solid #2B2420}
.ladder{display:grid;grid-template-columns:1fr 1fr 1fr;gap:0;border-top:1.5px solid #2B2420}
.ladder .h{font:500 13px Franklin;letter-spacing:.09em;text-transform:uppercase;color:#5A4E44;padding:8px 10px;border-bottom:1px solid #C9B892}
.ladder .h b{font:700 17px Caslon;letter-spacing:0;text-transform:none;color:#2B2420;display:block}
.lane{border-right:1px dashed #C9B892;padding:8px 8px 4px;min-height:340px}
.lane:last-child{border-right:none}
.bill{background:#FBF6E8;border:1px solid #C9B892;border-left:4px solid #8C7E6E;padding:8px 12px 10px;margin-bottom:10px}
.bill.major{border-left-color:#B5432F}.bill.yours{border-left-color:#B08D3C}
.bill .t{font-size:19px;line-height:1.15}.bill .t small{display:block;font-size:14px;color:#5A4E44;font-style:italic}
.odds{display:flex;align-items:center;gap:10px;margin-top:6px}
.ob{position:relative;flex:1;height:12px;background:#E8C9BF;border:1px solid #8C7E6E}.ob b{position:absolute;left:0;top:0;bottom:0;background:#4F8A7B}
.money{display:flex;justify-content:space-between;font:500 14px Franklin;color:#5A4E44;margin-top:4px}
.lev{display:inline-flex;align-items:center;gap:8px;border:1px solid #8C7E6E;background:#FBF6E8;padding:5px 12px;margin:0 8px 8px 0;font-size:17px}
.lev i{width:12px;height:12px;border-radius:50%;border:1.5px solid #2B2420;display:block}.lev.on i{background:#2F4F6F;border-color:#2F4F6F}
.gr{display:grid;grid-template-columns:150px 1fr 50px;gap:8px;align-items:center;font-size:16px;margin:4px 0}
.gr .m{height:10px;background:#E2D5B8;border:1px solid #8C7E6E;position:relative}.gr .m b{position:absolute;left:0;top:0;bottom:0;background:#B5432F}
.kv{display:grid;grid-template-columns:auto 1fr;gap:6px 18px;font-size:18px;align-items:baseline}
.dim{position:absolute;left:0;right:0;top:0;bottom:0;background:rgba(43,36,32,.35)}
.speech{position:absolute;left:58px;right:58px;bottom:44px;height:330px;background:#EFE6D2;border:2px solid #2B2420;outline:5px solid #4A4440;padding:18px 34px}
"""

def chamber(w=1080, h=430, seats=658, debate=False):
    """Commons from above: Speaker's chair on the left, table in the middle, benches either side, bar of the House right."""
    o = [f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" xmlns="http://www.w3.org/2000/svg" font-family="Caslon">']
    o.append(f'<rect x="1" y="1" width="{w-2}" height="{h-2}" fill="#E9DFC6" stroke="{INK}" stroke-width="2"/>')
    o.append(f'<rect x="7" y="7" width="{w-14}" height="{h-14}" fill="none" stroke="{EDGE}"/>')
    # floor hatching
    for x in range(20, w - 10, 9): o.append(f'<line x1="{x}" y1="14" x2="{x-14}" y2="{h-14}" stroke="{EDGE}" stroke-width=".6" opacity=".5"/>')
    cy = h / 2
    x0, x1 = 150, w - 120
    rows, gap = 5, 16
    # benches: 5 tiers each side, stepped back from the floor
    per_side = seats // 2
    cols = math.ceil(per_side / rows)
    dx = (x1 - x0) / cols
    random.seed(4)
    # Tory government (top) and Whig opposition (bottom), each split into interests that vote differently bill by bill
    top = [CROWN] * 113 + [LAND] * 222 + [MAN] * 45            # Tory: 380
    bottom = [MAN] * 106 + [RAD] * 46 + [LAND] * 120 + [CROWN] * 6   # Whig and the Radical wing: 278
    cols = math.ceil(len(top) / rows); dx = (x1 - x0) / cols
    yours = {(1, 3, 11), (1, 4, 11)}
    rivals = {(0, 2, 30), (0, 3, 30), (1, 2, 40)}
    for side, people in ((0, top), (1, bottom)):
        for r in range(rows):
            yb = cy - 46 - gap - r * 22 if side == 0 else cy + 46 + gap + r * 22
            o.append(f'<rect x="{x0-8}" y="{yb-9}" width="{x1-x0+16}" height="18" fill="{BENCH}" fill-opacity=".45" stroke="{INK}" stroke-width=".8"/>')
        k = 0
        for c in range(cols):
            for r in range(rows):
                if k >= len(people): break
                x = x0 + c * dx + dx / 2
                y = cy - 46 - gap - r * 22 if side == 0 else cy + 46 + gap + r * 22
                col = people[k]; k += 1
                o.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="5.6" fill="{col}" stroke="{INK}" stroke-width=".7"/>')
                if (side, r, c) in yours: o.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="9.5" fill="none" stroke="{GILT}" stroke-width="3"/>')
                if (side, r, c) in rivals: o.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="9" fill="none" stroke="{VERM}" stroke-width="2" stroke-dasharray="3 2"/>')
    # table, mace, despatch boxes
    o.append(f'<rect x="{x0+40}" y="{cy-26}" width="300" height="52" fill="#9C7B4F" fill-opacity=".55" stroke="{INK}" stroke-width="1.5"/>')
    o.append(f'<line x1="{x0+120}" y1="{cy}" x2="{x0+250}" y2="{cy}" stroke="{GILT}" stroke-width="5"/><circle cx="{x0+256}" cy="{cy}" r="7" fill="{GILT}" stroke="{INK}"/>')
    for yy in (cy - 20, cy + 12): o.append(f'<rect x="{x0+290}" y="{yy}" width="26" height="8" fill="{SOFT}" stroke="{INK}" stroke-width=".8"/>')
    # sword lines
    for yy in (cy - 46, cy + 46): o.append(f'<line x1="{x0}" y1="{yy}" x2="{x1}" y2="{yy}" stroke="{VERM}" stroke-width="1.6" stroke-dasharray="10 5"/>')
    # Speaker's chair
    o.append(f'<path d="M40,{cy-46} h70 v92 h-70 z" fill="#8E6A3E" fill-opacity=".6" stroke="{INK}" stroke-width="1.5"/>')
    o.append(f'<path d="M52,{cy-58} q23,-22 46,0" fill="{GILT}" stroke="{INK}"/><circle cx="92" cy="{cy}" r="11" fill="{PL}" stroke="{INK}" stroke-width="1.5"/>')
    o.append(f'<text x="75" y="{cy+66}" font-size="15" text-anchor="middle" fill="{SOFT}" font-style="italic">Speaker</text>')
    # bar of the House
    o.append(f'<line x1="{x1+40}" y1="{cy-70}" x2="{x1+40}" y2="{cy+70}" stroke="{INK}" stroke-width="3"/>')
    o.append(f'<text x="{x1+60}" y="{cy+4}" font-size="15" fill="{SOFT}" font-style="italic" transform="rotate(90 {x1+60} {cy})" text-anchor="middle">Bar of the House</text>')
    o.append(f'<text x="{(x0+x1)/2}" y="28" font-size="20" text-anchor="middle" fill="{T_COURT}" font-weight="700" letter-spacing="3">TORY <tspan font-weight="400" letter-spacing="0" fill="{INK}" font-style="italic">· Government benches · 380</tspan></text>')
    o.append(f'<text x="{(x0+x1)/2}" y="{h-12}" font-size="20" text-anchor="middle" fill="{W_MAN}" font-weight="700" letter-spacing="3">WHIG <tspan font-weight="400" letter-spacing="0" fill="{INK}" font-style="italic">· Opposition benches · 278</tspan></text>')
    if debate:
        def figure(x, y, col, flip=1, label="", lab_up=True):
            s = [f'<g transform="translate({x},{y})">',
                 f'<ellipse cx="0" cy="10" rx="16" ry="6" fill="{INK}" opacity=".25"/>',
                 f'<path d="M-9,8 L-7,-18 Q0,-26 7,-18 L9,8 Z" fill="{col}" stroke="{INK}" stroke-width="1.4"/>',
                 f'<circle cx="0" cy="-30" r="8" fill="{PL}" stroke="{INK}" stroke-width="1.4"/>',
                 f'<path d="M{6*flip},-16 L{20*flip},{-34} " stroke="{INK}" stroke-width="3" stroke-linecap="round"/>', '</g>']
            if label:
                ty = y - 72 if lab_up else y + 50
                s.append(f'<g><rect x="{x-140}" y="{ty-22}" width="280" height="34" fill="{PL}" stroke="{INK}" stroke-width="1.4"/>'
                         f'<text x="{x}" y="{ty}" font-size="16" text-anchor="middle" fill="{INK}">{label}</text></g>')
            return "".join(s)
        o.append(figure(x0 + 300, cy - 34, LAND, 1, "Mr Lowther (Tory, landed) · for", True))
        o.append(figure(x0 + 300, cy + 40, MAN, 1, "Ashworth (Whig, commerce) · you", False))
        o.append(f'<circle cx="{x0+300}" cy="{cy+10}" r="40" fill="none" stroke="{GILT}" stroke-width="2.5" stroke-dasharray="5 4"/>')
    o.append('</svg>')
    return "".join(o)

LEG = f"""<div style="display:flex;gap:16px;align-items:center;font:500 14px Franklin;letter-spacing:.05em;text-transform:uppercase;color:#5A4E44;margin-top:8px;flex-wrap:wrap">
<b style="color:{T_COURT};font:700 16px Caslon;letter-spacing:.12em">TORY 380</b><span style="display:flex;gap:6px;align-items:center"><i style="width:12px;height:12px;border-radius:50%;background:{LAND};border:1px solid #2B2420"></i>Landed 222</span><span style="display:flex;gap:6px;align-items:center"><i style="width:12px;height:12px;border-radius:50%;background:{CROWN};border:1px solid #2B2420"></i>Crown &amp; Church 113</span><span style="display:flex;gap:6px;align-items:center"><i style="width:12px;height:12px;border-radius:50%;background:{MAN};border:1px solid #2B2420"></i>Commerce 45</span>
<div style="flex-basis:100%;height:0"></div><b style="color:{W_MAN};font:700 16px Caslon;letter-spacing:.12em">WHIG 278</b><span style="display:flex;gap:6px;align-items:center"><i style="width:12px;height:12px;border-radius:50%;background:{LAND};border:1px solid #2B2420"></i>Landed 120</span><span style="display:flex;gap:6px;align-items:center"><i style="width:12px;height:12px;border-radius:50%;background:{MAN};border:1px solid #2B2420"></i>Commerce 106</span><span style="display:flex;gap:6px;align-items:center"><i style="width:12px;height:12px;border-radius:50%;background:{RAD};border:1px solid #2B2420"></i>Radicals 46</span><span style="display:flex;gap:6px;align-items:center"><i style="width:12px;height:12px;border-radius:50%;background:{CROWN};border:1px solid #2B2420"></i>Crown 6</span>
<span style="display:flex;gap:6px;align-items:center;margin-left:auto"><i style="width:14px;height:14px;border-radius:50%;border:3px solid {GILT}"></i>You 2</span>
<span style="display:flex;gap:6px;align-items:center"><i style="width:14px;height:14px;border-radius:50%;border:2px dashed {VERM}"></i>Rivals 3</span></div>
<div class="ital" style="font-size:15px;margin-top:2px">Colour = interest; bench = party. The same interest sits on both sides.</div>"""

def split_card():
    groups = [("Tory", "Landed", LAND, 97), ("Whig", "Landed", LAND, 95), ("Tory", "Crown &amp; Church", CROWN, 86),
              ("Tory", "Commerce", MAN, 22), ("Whig", "Commerce", MAN, 9), ("Whig", "Radicals", RAD, 3)]
    rows = "".join(f'<div class="gr" style="grid-template-columns:44px 190px 1fr 56px"><span class="caps" style="color:{T_COURT if p == "Tory" else W_MAN}">{p}</span>'
                   f'<span><i style="display:inline-block;width:11px;height:11px;border-radius:50%;background:{c};border:1px solid #2B2420;margin-right:6px"></i>{n}</span>'
                   f'<div class="m" style="background:#E8C9BF"><b style="width:{v}%;background:#4F8A7B"></b></div><span class="n">{v}%</span></div>' for p, n, c, v in groups)
    return f'''<div class="card" style="margin-top:12px"><div class="fh"><em>How they split · Corn Bill</em>expected ayes · <span style="color:#9E3826">not a party question</span></div>{rows}
<div class="ital" style="font-size:16px;margin-top:6px">No whip on corn: landed men vote their rents whichever bench they sit on. On a party question such as Reform, the whip splits Tory landed from Whig landed.</div></div>'''

def bill(name, sub, odds, mfor, magainst, cls=""):
    return f"""<div class="bill {cls}"><div class="t">{name}<small>{sub}</small></div>
<div class="odds"><span class="caps" style="width:70px">Odds</span><div class="ob"><b style="width:{odds}%"></b></div><span class="n" style="font-size:20px;width:52px;text-align:right">{odds}%</span></div>
<div class="money"><span>For £{mfor:,}</span><span>Against £{magainst:,}</span></div></div>"""

ladder = f"""<div class="fh"><em>Order paper</em>session of 1815 · bills by stage · click one for its folio</div>
<div class="ladder">
 <div class="h"><b>First reading</b>brought in</div><div class="h"><b>Committee</b>clauses and amendments</div><div class="h"><b>Division</b>the vote</div>
 <div class="lane">{bill("Cotton Mills Regulation", "children's hours · public bill", 18, 400, 3200)}{bill("Usury Laws Amendment", "cap on interest · public bill", 34, 1200, 900)}</div>
 <div class="lane">{bill("Repeal of the Property Tax", "wartime income tax · motion", 48, 2600, 2400)}{bill("Manchester Improvement", "your petition · private Act · +3 plots", 55, 1800, 700, "yours")}</div>
 <div class="lane">{bill("Importation (Corn) Bill", "major Act · Great Debate due in 2 weeks", 78, 9400, 3100, "major")}</div>
</div>
{split_card()}"""

temper = f"""<div class="card" style="flex:1.25"><div class="fh"><em>Temper of the country</em></div>
 <div style="display:flex;gap:26px">
  <div style="flex:1"><span class="caps">Threat of disorder</span><div class="big">Restless</div><div class="meter"><b style="width:62%;background:{VERM}"></b><u style="left:75%"></u></div><div class="ital" style="font-size:15px">riots likely past the mark</div></div>
  <div style="flex:1"><span class="caps">Bread index</span><div class="big n" style="color:#9E3826">142</div><div class="meter"><b style="width:71%;background:{RAD}"></b><u style="left:50%"></u></div><div class="ital" style="font-size:15px">100 = normal · dear</div></div></div>
 <div class="caps" style="margin-top:10px">Grievances</div>
 <div class="gr"><span>Labourers</span><div class="m"><b style="width:72%"></b></div><span class="n">72</span></div>
 <div class="gr"><span>Manufacturers</span><div class="m"><b style="width:48%"></b></div><span class="n">48</span></div>
 <div class="gr"><span>Dissenters</span><div class="m"><b style="width:35%"></b></div><span class="n">35</span></div>
 <div class="caps" style="margin:8px 0 6px">Levers in force</div>
 <span class="lev on"><i></i>Corn Laws</span><span class="lev on"><i></i>Combination Acts</span><span class="lev"><i></i>Factory Acts</span><span class="lev on"><i></i>Usury cap</span></div>"""

interest = """<div class="card" style="flex:1"><div class="fh"><em>Your interest</em></div>
 <div class="kv"><span class="caps">Seats</span><span><b>2</b> <span class="ital">· Edward Ashworth (Clitheroe), J. Pike (Preston, your man)</span></span>
 <span class="caps">Boroughs</span><span>Clitheroe <span class="ital">· patron</span></span>
 <span class="caps">Places</span><span>Justice of the Peace <span class="ital">· Lancashire</span></span>
 <span class="caps">Standing</span><span class="n">612</span>
 <span class="caps">Leagues</span><span>Anti-Corn Law <span class="ital">· with Pryce, Gaskell</span></span></div>
 <div style="display:flex;gap:10px;margin-top:12px"><div class="btn pri">Propose a bill</div><div class="btn">Petition for a private Act</div></div></div>"""

def page(body, title="Parliament"):
    return f"""<!doctype html><html><head><meta charset="utf-8"><title>{title}</title><style>{CSS}{EXTRA}</style></head><body>
<div id="desk"></div>{TOP}{body}
<div class="mock" style="left:36px;bottom:2px">MOCK — placeholder numbers, not game data · full-screen Parliament for the Parliament thread</div></body></html>"""

head = """<div class="hd" style="height:52px"><h1 style="font-size:40px">Parliament</h1><span class="ital" style="font-size:20px">House of Commons · session of 1815 · 658 members · sits February to July</span>
 <div style="margin-left:auto;display:flex;gap:14px;align-items:center"><div class="stamp">Great Debate due<small>Corn Bill · 2 weeks</small></div><div class="btn">‹ Back to the map</div></div></div>"""

screen = page(f"""<div class="pg">{head}
<div class="cols" style="margin-top:8px">
 <div style="width:1080px">{chamber()}{LEG}<div class="cols" style="margin-top:12px;gap:18px">{temper}{interest}</div></div>
 <div style="flex:1">{ladder}</div></div></div>""")

debate_body = f"""<div class="pg">{head.replace('Great Debate due<small>Corn Bill · 2 weeks</small>', 'Game paused<small>Great Debate in session</small>')}
<div class="cols" style="margin-top:8px"><div style="width:1080px">{chamber(debate=True)}{LEG}</div>
<div style="flex:1"><div class="fh"><em>The Great Debate</em>Importation (Corn) Bill · second reading</div>
 <div style="display:flex;gap:0;margin:8px 0 14px;font:700 18px Caslon"><span style="color:#2B2420">✓ Pledge</span><span style="margin:0 14px;color:#8C7E6E">—</span><span style="color:#2F4F6F;border-bottom:2px solid #2F4F6F">2 Speeches</span><span style="margin:0 14px;color:#8C7E6E">—</span><span style="color:#8C7E6E">3 Rebuttal</span><span style="margin:0 14px;color:#8C7E6E">—</span><span style="color:#8C7E6E">4 Division</span></div>
 <div class="card"><span class="caps">On their feet</span><div style="font-size:20px;margin-top:4px"><b>Mr Lowther</b> for the Bill, then <b>Edward Ashworth MP</b> (you) against.</div>
 <div class="ital" style="font-size:16px;margin-top:6px">Speakers stand at the despatch boxes; the gilt ring marks who has the floor.</div></div>
 <div class="card" style="margin-top:12px"><span class="caps">Odds before the debate</span><div class="odds"><div class="ob"><b style="width:78%"></b></div><span class="n" style="font-size:22px">78% aye</span></div>
 <div class="ital" style="font-size:16px;margin-top:4px">Pledged: for £9,400 · against £3,100 · your speech can scale your pledge ×0.8 to ×1.3</div></div></div></div>
<div class="speech"><div class="fh"><em>Your speech</em>Edward Ashworth MP · 250 words · 3:40 left</div>
 <div style="display:flex;gap:28px"><div style="flex:1;border:1px solid #8C7E6E;background:#FBF6E8;height:220px;padding:12px 16px;font-size:19px;line-height:1.4">Sir, the honourable member asks the House to keep bread dear so that rents may be kept high. Every loom in Lancashire pays that rent twice: once in the price of the loaf, and again in the markets abroad that will not buy our cloth while we will not buy their corn…</div>
 <div style="width:420px"><span class="caps">What the House hears</span><div class="gr"><span>Evidence</span><div class="m"><b style="width:70%;background:#4F8A7B"></b></div><span class="n">7</span></div><div class="gr"><span>Interest named</span><div class="m"><b style="width:85%;background:#4F8A7B"></b></div><span class="n">9</span></div><div class="gr"><span>Temper</span><div class="m"><b style="width:40%;background:#4F8A7B"></b></div><span class="n">4</span></div>
 <div style="display:flex;gap:10px;margin-top:16px"><div class="btn pri">Deliver</div><div class="btn">Yield the floor</div></div></div></div></div>"""
debate = page(debate_body, "Parliament — Great Debate")

(UI / "_mock_parliament_screen.html").write_text(screen)
(UI / "_mock_parliament_screen_debate.html").write_text(debate)
print("wrote", UI / "_mock_parliament_screen.html", UI / "_mock_parliament_screen_debate.html")
