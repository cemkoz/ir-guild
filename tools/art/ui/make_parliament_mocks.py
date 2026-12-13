#!/usr/bin/env python3
"""Layout mocks for the Parliament tab and the Great Debate sheet (v3.1 Row -> Folio).

Reuses the house CSS and top bar from _mock_v3_commodity.html. Writes client/assets/ui/_mock_parliament_*.html;
render with: node tools/art/render.js --sheet <out.png> <page.html> 1920
All figures are MOCK placeholders; names of Acts are historical, numbers are not game data.
"""
import pathlib, re

UI = pathlib.Path(__file__).resolve().parents[3] / "client/assets/ui"
base = (UI / "_mock_v3_commodity.html").read_text()
CSS = re.search(r"<style>(.*?)</style>", base, re.S).group(1)
TOP = re.search(r'(<div id="top" class="box">.*?\n</div>)', base, re.S).group(1)
TOP = TOP.replace("Tue 12 March 1771", "Mon 6 February 1815").replace("£1,204.38", "£18,640.00")

EXTRA = """
*{font-variant-ligatures:no-common-ligatures}
.pg{padding:18px 32px 0}
.gauges{display:flex;gap:18px;margin-top:8px}
.g{flex:1;border:1px solid #C9B892;background:#F7F1E3;padding:10px 18px 12px;height:96px}
.g .v{font-size:26px;line-height:1.1}
.meter{position:relative;height:10px;background:#E2D5B8;border:1px solid #8C7E6E;margin-top:8px}
.meter b{position:absolute;left:0;top:0;bottom:0;background:#B5432F}
.meter u{position:absolute;top:-5px;bottom:-5px;border-left:2px solid #2B2420}
.seats{display:flex;height:14px;border:1px solid #2B2420;margin-top:8px}
.seats i{display:block;height:100%}
.leg{display:flex;gap:14px;font:500 12px Franklin;letter-spacing:.06em;text-transform:uppercase;color:#5A4E44;margin-top:6px}
.leg span{display:flex;align-items:center;gap:5px}.leg i{display:block;width:10px;height:10px;border:1px solid #2B2420}
.row{background:rgba(247,241,227,.55);border-bottom:1px solid #C9B892;padding:12px 18px;display:flex;align-items:center;gap:24px;height:72px}
.row.open{background:#F7F1E3;border-left:4px solid #2F4F6F;height:auto;display:block;padding:14px 22px}
.row .nm{font-size:21px;width:390px;line-height:1.15}.row .nm small{display:block;font-size:15px;color:#5A4E44;font-style:italic}
.fig{width:150px}.fig .v{font-size:19px;display:block;line-height:1.2}
.pp{position:relative;width:150px;height:10px;background:#E8C9BF;border:1px solid #8C7E6E;margin-top:7px}
.pp b{position:absolute;left:0;top:0;bottom:0;background:#4F8A7B}
.chev{margin-left:auto;color:#5A4E44;font-size:18px}
.stake{display:grid;grid-template-columns:170px 1fr 60px;align-items:center;gap:8px;font-size:16px;margin:3px 0}
.sbar{position:relative;height:10px}.sbar:before{content:"";position:absolute;left:50%;top:-3px;bottom:-3px;border-left:1px solid #2B2420}
.sbar b{position:absolute;top:0;bottom:0}
.kv{display:grid;grid-template-columns:auto auto;gap:4px 26px;font-size:16px}
.inp{display:inline-flex;align-items:center;border:1px solid #8C7E6E;background:#FBF6E8;height:40px;padding:0 12px;font:500 17px Franklin;min-width:120px}
.mini{border:1px solid #C9B892;background:#F7F1E3;padding:10px 16px;margin-bottom:8px;display:flex;align-items:center;gap:16px}
.pill{display:inline-block;border:1px solid #8C7E6E;padding:4px 12px;margin:0 6px 8px 0;background:#F7F1E3;font-size:16px}
.dim{position:absolute;inset:64px 0 0 0;background:rgba(43,36,32,.55)}
.sheetx{position:absolute;left:150px;top:96px;width:1620px;height:950px;background:#EFE6D2;border:2px solid #2B2420;outline:5px solid #4A4440;padding:22px 40px}
.sheetx:after{content:"";position:absolute;inset:8px;border:1px solid #C9B892;pointer-events:none}
.steps{display:flex;align-items:center;gap:0;margin:16px 0 18px}
.st{display:flex;align-items:center;gap:10px;font:700 18px Caslon;color:#8C7E6E}
.st i{display:flex;width:30px;height:30px;border-radius:50%;border:1.5px solid #8C7E6E;align-items:center;justify-content:center;font:500 15px Franklin;font-style:normal}
.st.done{color:#2B2420}.st.done i{background:#2B2420;color:#EFE6D2;border-color:#2B2420}
.st.now{color:#2F4F6F}.st.now i{background:#2F4F6F;color:#F7F1E3;border-color:#2F4F6F;box-shadow:0 0 0 4px #EFE6D2,0 0 0 5px #2F4F6F}
.st.now span{border-bottom:2px solid #2F4F6F}
.stl{width:90px;border-top:1.5px solid #8C7E6E;margin:0 16px}.stl.done{border-color:#2B2420}
.card{border:1px solid #C9B892;background:#F7F1E3;padding:14px 18px}
.tick{display:inline-flex;align-items:center;justify-content:center;width:20px;height:20px;border:1.5px solid #2B2420;margin-right:8px;font:700 14px Franklin;vertical-align:-3px}
.tick.on{background:#2F4F6F;color:#F7F1E3;border-color:#2F4F6F}
.claim{display:flex;align-items:center;gap:12px;border:1px solid #C9B892;background:#FBF6E8;padding:8px 12px;margin-bottom:8px;font-size:17px}
.ok{color:#3A6A5D;font:500 13px Franklin;letter-spacing:.07em;text-transform:uppercase}
.bad{color:#9E3826;font:500 13px Franklin;letter-spacing:.07em;text-transform:uppercase}
.textbox{border:1px solid #8C7E6E;background:#FBF6E8;height:150px;padding:10px 14px;font-size:17px;color:#5A4E44;font-style:italic;position:relative}
.wf{display:flex;align-items:flex-end;gap:0;height:300px;border-bottom:1.5px solid #2B2420;position:relative;margin:30px 0 0}
.wf .c{width:200px;margin-right:60px;position:relative}
.wf .c i{display:block;position:absolute;left:0;right:0;border:1.5px solid #2B2420}
.wf .lab{position:absolute;top:100%;left:0;right:0;text-align:center;font-size:16px;padding-top:6px}
"""

def page(title, body, desk=True):
    return f"""<!doctype html><html><head><meta charset="utf-8"><title>{title}</title><style>{CSS}{EXTRA}</style></head><body>
<div id="desk"></div>{TOP}{body}
<div class="mock" style="left:36px;bottom:6px">MOCK — placeholder numbers, not game data · layout for the Parliament thread</div></body></html>"""

CHIP = {"Likely": ("pf", ""), "Contested": ("mg", ""), "Unlikely": ("ls", ""), "Passed": ("pf", ""), "Lapsed": ("lk dash", "")}
def chip(v):
    cls, _ = CHIP[v]
    inner = "<i></i>" if "lk" not in cls else ""
    return f'<span class="chip {cls}">{inner}{v}</span>'

def row(name, sub, odds, pro, stance, verdict, open_html=None):
    cls = "row open" if open_html else "row"
    head = f"""<div style="display:flex;align-items:center;gap:24px">
 <div class="nm">{name}<small>{sub}</small></div>
 <div class="fig"><span class="caps">Odds this session</span><span class="n v">{odds}</span></div>
 <div class="fig"><span class="caps">For · against</span><div class="pp"><b style="width:{pro}%"></b></div><span class="n" style="font-size:14px;color:#5A4E44">{pro} · {100-pro}</span></div>
 <div class="fig"><span class="caps">Your stance</span><span class="v">{stance}</span></div>
 {chip(verdict)}<span class="chev">{'▾' if open_html else '▸'}</span></div>"""
    if not open_html:
        return f'<div class="{cls}">{head}</div>'
    return f'<div class="{cls}">{head}<div style="border-top:1px solid #C9B892;margin-top:12px;padding-top:14px">{open_html}</div></div>'

def stake(name, v, color):
    w = abs(v) * 50
    left = 50 if v >= 0 else 50 - w
    return f'<div class="stake"><span>{name}</span><div class="sbar"><b style="left:{left}%;width:{w}%;background:{color}"></b></div><span class="n" style="font-size:15px">{v:+.1f}</span></div>'

corn_folio = f"""<div style="display:grid;grid-template-columns:1.1fr 1fr 0.9fr;gap:34px">
 <div><div class="fh"><em>What it does</em></div>
  <div style="font-size:18px">Bars foreign wheat until the home price reaches <span class="n">£4.00</span> a quarter.</div>
  <div class="kv" style="margin-top:10px"><span class="caps">Grain price</span><span class="n loss">+18%</span><span class="caps">Bread index</span><span class="n loss">+11 pts</span><span class="caps">Land rents</span><span class="n profit">+9%</span><span class="caps">Your cloth demand</span><span class="n loss">−3%</span></div>
  <div class="ital" style="margin-top:10px;font-size:16px">A major Act: when it reaches division the game pauses for a <span class="gl">Great Debate</span>.</div></div>
 <div><div class="fh"><em>Who gains, who loses</em>faction stakes</div>
  {stake("Landed interest", .9, "#4F8A7B")}{stake("Crown &amp; Church", .3, "#4F8A7B")}{stake("Manufacturers", -.6, "#B5432F")}{stake("Radicals &amp; labour", -.9, "#B5432F")}
  <div class="fh" style="margin-top:12px"><em>Numbers</em></div>
  <div class="kv"><span class="caps">Odds now</span><span class="n">78%</span><span class="caps">Last session</span><span class="n">61%</span><span class="caps">Opinion</span><span class="n loss">−12 against</span></div></div>
 <div><div class="fh"><em>Act</em></div>
  <div class="seg" style="margin-bottom:10px"><div>Lobby for</div><div class="on">Lobby against</div></div>
  <div style="display:flex;align-items:center;gap:12px"><span class="inp">£ 500</span><span class="ital" style="font-size:16px">odds <span class="n">78% → 74%</span></span></div>
  <div style="display:flex;gap:10px;margin-top:12px"><div class="btn pri">Commit</div><div class="btn">Join a League</div></div>
  <div class="ital" style="font-size:15px;margin-top:8px">Money has diminishing returns; blocking in committee is cheaper than passing.</div></div>
</div>"""

gauges = """<div class="gauges">
 <div class="g"><span class="caps">Temper of the country</span><div style="display:flex;align-items:baseline;gap:10px"><span class="v">Restless</span><span class="ital">threat of disorder</span></div><div class="meter"><b style="width:62%"></b><u style="left:75%"></u></div></div>
 <div class="g"><span class="caps">Bread index</span><div style="display:flex;align-items:baseline;gap:10px"><span class="n v loss">142</span><span class="ital">trend = 100 · dear</span></div><div class="meter"><b style="width:71%;background:#D9A936"></b><u style="left:50%"></u></div></div>
 <div class="g" style="flex:1.6"><span class="caps">Seats in the Commons · 658</span><div class="seats"><i style="width:52%;background:#6F7F3F"></i><i style="width:23%;background:#2F4F6F"></i><i style="width:18%;background:#8E2F3A"></i><i style="width:7%;background:#D9A936"></i></div>
  <div class="leg"><span><i style="background:#6F7F3F"></i>Landed 52%</span><span><i style="background:#2F4F6F"></i>Commercial 23%</span><span><i style="background:#8E2F3A"></i>Crown &amp; Church 18%</span><span><i style="background:#D9A936"></i>Radical 7%</span></div></div>
 <div class="g"><span class="caps">Your influence</span><div style="display:flex;align-items:baseline;gap:10px"><span class="n v">1 seat</span><span class="ital">1 borough · JP</span></div><div class="ital" style="font-size:15px">Edward Ashworth sits for Clitheroe</div></div>
</div>"""

acts = "".join([
    row("Importation Act", "Corn Law · second reading", "78%", 64, "Against", "Likely", corn_folio),
    row("Repeal of the Property Tax", "wartime income tax · motion", "48%", 51, "For", "Contested"),
    row("Cotton Mills Regulation", "hours of children in mills", "18%", 30, "—", "Unlikely"),
    row("Usury Laws amendment", "cap on interest · lapsed 1814", "—", 0, "—", "Lapsed"),
])

side = """<div class="fh"><em>Your influence</em>seats, boroughs, places</div>
 <div class="mini"><div style="flex:1"><b>Clitheroe</b> <span class="ital">· burgage borough · 2 seats</span><div class="ital" style="font-size:15px">you hold 1 seat; patron Lord Curzon holds the other</div></div><div class="btn">Buy patronage £6,000</div></div>
 <div class="mini"><div style="flex:1"><b>Preston</b> <span class="ital">· wide franchise · contested</span><div class="ital" style="font-size:15px">election costs £2,500–£4,000 · odds 35%</div></div><div class="btn">Stand</div></div>
 <div class="mini"><div style="flex:1"><b>Justice of the Peace</b> <span class="ital">· Lancashire bench</span><div class="ital" style="font-size:15px">held by you · +standing, sways local Acts</div></div><span class="chip pf"><i></i>Held</span></div>
 <div class="fh" style="margin-top:16px"><em>Propose a bill</em>needs an MP</div>
 <div><span class="pill">Duty on a good</span><span class="pill">Regulate an industry</span><span class="pill">Company law</span><span class="pill">Local improvement</span><span class="pill">Bounty or subsidy</span></div>
 <div class="ital" style="font-size:15px">Factions react to what a bill does, not its title. New bills start with little opinion behind them.</div>
 <div class="fh" style="margin-top:16px"><em>Private Acts</em>more plots, links, incorporation</div>
 <div class="mini"><img src="../buildings/png/128/spinning_mill.png" width="54" onerror="this.style.display='none'"><div style="flex:1"><b>Manchester Improvement</b><div class="ital" style="font-size:15px">+3 riverside plots · fees £1,800 · odds 55% · opposed by rival mill owners</div></div><div class="btn">Promote</div></div>
 <div class="mini"><img src="../buildings/png/128/dock.png" width="54" onerror="this.style.display='none'"><div style="flex:1"><b>Liverpool Dock Act</b><div class="ital" style="font-size:15px">+2 wharf plots · fees £3,200 · odds 40% · opposed by the Corporation</div></div><div class="btn">Promote</div></div>"""

tab = f"""<div class="pg">
 <div class="hd"><h1>Parliament</h1><span class="ital" style="font-size:20px">Session of 1815 · sits February to July · 3 bills before the House</span>
  <div style="margin-left:auto" class="stamp">Great Debate due<small>Corn Bill · 2 weeks</small></div></div>
 {gauges}
 <div style="display:flex;gap:30px;margin-top:18px">
  <div style="width:1130px"><div class="fh"><em>Acts before the House</em>click a row for its folio</div>{acts}</div>
  <div style="flex:1">{side}</div></div></div>"""

def debate(phase, body):
    names = ["Pledge", "Speech", "Rebuttal", "Division"]
    idx = names.index(phase)
    steps = []
    for i, n in enumerate(names):
        cls = "done" if i < idx else "now" if i == idx else ""
        mark = "✓" if i < idx else str(i + 1)
        steps.append(f'<div class="st {cls}"><i>{mark}</i><span>{n}</span></div>')
        if i < 3:
            steps.append(f'<div class="stl {"done" if i < idx else ""}"></div>')
    return f"""<div class="dim"></div><div class="sheetx">
 <div style="display:flex;align-items:center;gap:18px"><div><span class="caps">The Great Debate · House of Commons</span><h1 style="font-size:40px">Importation (Corn) Bill</h1></div>
  <span class="ital" style="font-size:19px;margin-top:20px">second reading · March 1815</span>
  <div style="margin-left:auto" class="stamp">Game paused<small>all houses in session</small></div></div>
 <div class="steps">{''.join(steps)}<span class="ital" style="margin-left:auto;font-size:16px">Odds before the debate <span class="n" style="font-size:18px;font-style:normal">78%</span> aye</span></div>
 {body}</div>"""

pledge = debate("Pledge", """<div style="display:grid;grid-template-columns:1fr 1fr;gap:34px">
 <div class="card"><div class="fh"><em>Your side</em></div>
  <div class="seg"><div>Aye</div><div class="on">No</div><div>Abstain</div></div>
  <div class="fh" style="margin-top:18px"><em>What you commit</em>sealed until all have pledged</div>
  <div class="kv" style="font-size:18px;gap:12px 30px;align-items:center"><span class="caps">Money</span><span class="inp">£ 2,000</span>
   <span class="caps">Influence</span><span class="inp">12 of 20</span><span class="caps">Your MPs' votes</span><span class="inp">1 (Edward)</span></div>
  <div class="ital" style="font-size:16px;margin-top:12px">Pledges are revealed together, so nobody can outbid at the last moment.</div>
  <div style="margin-top:16px;display:flex;gap:12px"><div class="btn pri">Seal pledge</div><div class="btn">Abstain</div></div></div>
 <div class="card"><div class="fh"><em>Houses in session</em>3 of 4 sealed</div>
  <div class="mini"><b style="flex:1">House of Ashworth (you)</b><span class="ital">deciding…</span></div>
  <div class="mini"><b style="flex:1">House of Pryce</b><span class="chip pf"><i></i>Sealed</span></div>
  <div class="mini"><b style="flex:1">House of Lowther <span class="ital">· AI, landed</span></b><span class="chip pf"><i></i>Sealed</span></div>
  <div class="mini"><b style="flex:1">House of Gaskell <span class="ital">· AI, merchant</span></b><span class="chip pf"><i></i>Sealed</span></div>
  <div class="fh" style="margin-top:14px"><em>What decides it</em></div>
  <div style="font-size:17px">Historical forces set the odds; money and influence push them; a speech scales what you committed, by ×0.8 to ×1.3.</div></div></div>""")

speech = debate("Speech", """<div style="display:grid;grid-template-columns:1.25fr 1fr;gap:34px">
 <div class="card"><div class="fh"><em>Your speech</em>delivered by Edward Ashworth MP · 250 words · 4:12 left</div>
  <div class="caps" style="margin:4px 0 6px">Address</div>
  <div><span class="pill"><span class="tick on">✓</span>Manufacturers</span><span class="pill"><span class="tick on">✓</span>Radicals &amp; labour</span><span class="pill"><span class="tick">&nbsp;</span>Landed interest</span><span class="pill"><span class="tick">&nbsp;</span>Crown &amp; Church</span></div>
  <div class="caps" style="margin:8px 0 6px">Frames</div>
  <div><span class="pill"><span class="tick on">✓</span>Price of bread</span><span class="pill"><span class="tick on">✓</span>Order and stability</span><span class="pill"><span class="tick">&nbsp;</span>Free trade</span><span class="pill"><span class="tick">&nbsp;</span>National power</span><span class="pill"><span class="tick">&nbsp;</span>Rent and property</span><span class="pill"><span class="tick">&nbsp;</span>Moral reform</span></div>
  <div class="caps" style="margin:8px 0 6px">Claims · up to 3 · checked against the ledger</div>
  <div class="claim"><span style="flex:1">The bread index stands above 140.</span><span class="ok">● True · 142</span></div>
  <div class="claim"><span style="flex:1">Mill wages in Lancashire have fallen this year.</span><span class="ok">● True · −6%</span></div>
  <div class="claim" style="color:#8C7E6E"><span style="flex:1;font-style:italic">Choose a third claim…</span><span>▾</span></div>
  <div class="caps" style="margin:10px 0 6px">Or speak in your own words <span class="ital" style="text-transform:none;letter-spacing:0">(read for its addressees, frames and claims)</span></div>
  <div class="textbox">Sir, the honourable members opposite would tax the poor man's loaf to swell the rent-roll…<span style="position:absolute;right:12px;bottom:8px;font:500 13px Franklin;font-style:normal">38 / 250 words</span></div></div>
 <div><div class="card"><div class="fh"><em>The swing in this division</em></div>
  <div style="font-size:17px">The House turns on <b>county members of the landed interest</b> who fear disorder more than cheap corn.</div>
  <div class="kv" style="margin-top:10px"><span class="caps">Your multiplier so far</span><span class="n" style="font-size:22px">×1.14</span><span class="caps">Range</span><span class="n">×0.8 – ×1.3</span></div>
  <div class="ital" style="font-size:15px;margin-top:6px">Frames your side already used count for less. False claims cost you.</div></div>
  <div class="card" style="margin-top:16px"><div class="fh"><em>Speeches given</em>2 of 4</div>
  <div class="mini"><b style="flex:1">House of Pryce</b><span class="ital">rent &amp; property · national power</span></div>
  <div class="mini"><b style="flex:1">House of Lowther</b><span class="ital">rent &amp; property · order</span></div></div>
  <div style="display:flex;gap:12px;margin-top:16px"><div class="btn pri">Deliver speech</div><div class="btn">Yield the floor</div></div></div></div>""")

rebuttal = """<div class="card" style="margin-top:0"><div class="fh"><em>Rebuttal</em>one round · contest a claim or answer a faction already addressed</div>
 <div class="claim"><span style="flex:1"><b>Pryce:</b> “Foreign corn would ruin a third of English farms.”</span><span class="bad">▼ Unsupported · no ledger figure</span><div class="btn">Contest</div></div>
 <div class="claim"><span style="flex:1"><b>Lowther:</b> “Rents have fallen by a fifth since the peace.”</span><span class="ok">● True · −19%</span><div class="btn" style="opacity:.5">Contest</div></div>
 <div class="caps" style="margin:14px 0 6px">Or answer a faction already addressed</div>
 <div><span class="pill"><span class="tick on">✓</span>Landed interest</span><span class="pill"><span class="tick">&nbsp;</span>Manufacturers</span><span class="pill"><span class="tick">&nbsp;</span>Radicals &amp; labour</span></div>
 <div class="ital" style="font-size:16px">A rebuttal cannot open new fronts. A refuted false claim loses its evidence credit.</div>
 <div style="display:flex;gap:12px;margin-top:16px"><div class="btn pri">Deliver rebuttal</div><div class="btn">Pass</div></div></div>"""

division = debate("Division", f"""<div style="display:grid;grid-template-columns:1.2fr 1fr;gap:34px">
 <div class="card"><div class="fh"><em>Why the House divided as it did</em>probability of aye, built up</div>
  <div class="wf">
   <div class="c" style="height:290px"><i style="bottom:0;height:62%;background:#B7C6C4"></i><div class="lab"><b>Historical forces</b><br><span class="n">62%</span></div></div>
   <div class="c" style="height:290px"><i style="bottom:62%;height:13%;background:#6F7F3F"></i><div class="lab"><b>Money &amp; influence</b><br><span class="n profit">+13 pts</span></div></div>
   <div class="c" style="height:290px"><i style="bottom:67%;height:8%;background:#B5432F"></i><div class="lab"><b>Persuasion</b><br><span class="n loss">−8 pts</span></div></div>
   <div class="c" style="height:290px;margin-right:0"><i style="bottom:0;height:67%;background:#2F4F6F"></i><div class="lab"><b>Odds at division</b><br><span class="n">67%</span></div></div>
  </div>
  <div class="ital" style="font-size:16px;margin-top:64px">Historical forces: landed seats, opinion and the bread price. One draw from the odds decides the division.</div></div>
 <div><div class="card" style="text-align:center;padding:22px"><div class="stamp" style="font-size:22px;padding:8px 22px">The bill passes<small>Ayes 245 · Noes 77</small></div>
  <div style="font-size:17px;margin-top:12px">Foreign wheat is barred until the home price reaches <span class="n">£4.00</span> a quarter.</div></div>
  <div class="card" style="margin-top:16px"><div class="fh"><em>Each house's weight</em>committed × multiplier</div>
  <table style="width:100%;font-size:17px;border-collapse:collapse">
   <tr class="caps"><td>House</td><td>Side</td><td style="text-align:right">Committed</td><td style="text-align:right">×</td></tr>
   <tr><td>Ashworth (you)</td><td>No</td><td class="n" style="text-align:right">£2,000 · 12</td><td class="n" style="text-align:right">1.18</td></tr>
   <tr><td>Gaskell</td><td>No</td><td class="n" style="text-align:right">£800 · 4</td><td class="n" style="text-align:right">1.00</td></tr>
   <tr><td>Pryce</td><td>Aye</td><td class="n" style="text-align:right">£3,500 · 9</td><td class="n" style="text-align:right">0.94</td></tr>
   <tr><td>Lowther</td><td>Aye</td><td class="n" style="text-align:right">£5,000 · 18</td><td class="n" style="text-align:right">1.06</td></tr></table>
  <div class="ital" style="font-size:15px;margin-top:8px">AI houses argue from the menus. Abstainers count at ×1.00.</div></div>
  <div style="display:flex;gap:12px;margin-top:16px"><div class="btn pri">Return to the session</div><div class="btn">Read the debate</div></div></div></div>""")

speech_with_rebuttal = speech
pages = {
    "_mock_parliament_tab.html": page("Parliament tab mock", tab),
    "_mock_parliament_debate_pledge.html": page("Great Debate: pledge", pledge),
    "_mock_parliament_debate_speech.html": page("Great Debate: speech", speech),
    "_mock_parliament_debate_rebuttal.html": page("Great Debate: rebuttal", debate("Rebuttal", rebuttal)),
    "_mock_parliament_debate_division.html": page("Great Debate: division", division),
}
for name, html in pages.items():
    (UI / name).write_text(html)
    print("wrote", name)
