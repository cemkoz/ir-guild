#!/usr/bin/env python3
"""Mock for the redesigned works panel (Your firm › Works), asked by Cem 2026-12-13: lean rows with icons for the works,
its inputs and outputs; a dropdown on each row for what's going on in more detail; the Ledger stays the optional deep view
with full accounts and history. The 'Buy inputs here / Sell output here' toggles give way to the logistics redesign's
standing orders. Writes client/assets/ui/_mock_works_panel.html; render: node tools/art/render.js --sheet <png> <html> 1920."""
import importlib.util, pathlib
HERE = pathlib.Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("lm", HERE / "make_logistics_mocks.py")
lm = importlib.util.module_from_spec(spec); spec.loader.exec_module(lm)
UI, CSS, EXTRA, MORE, TOP = lm.UI, lm.CSS, lm.EXTRA, lm.MORE, lm.TOP

PANEL = """
.side{position:absolute;right:28px;top:84px;bottom:24px;width:700px;background:#EFE6D2;border:2px solid #2B2420;outline:5px solid #4A4440;padding:14px 22px;overflow:hidden}
.tabs{display:flex;gap:0;border-bottom:1.5px solid #2B2420;margin-bottom:10px}.tabs span{padding:6px 14px;font:400 18px Caslon;color:#5A4E44}.tabs .on{color:#2B2420;border:1.5px solid #2B2420;border-bottom:none;background:#F7F1E3;margin-bottom:-1.5px}
.wk{border:1px solid #C9B892;background:#FBF6E8;margin-bottom:8px}
.wr{display:flex;align-items:center;gap:12px;padding:8px 12px}
.wr .bi{width:58px;height:58px;flex:none;display:flex;align-items:flex-end;justify-content:center}.wr .bi img{max-width:58px;max-height:58px}
.wn{flex:1;min-width:0}.wn b{font:700 20px Caslon;display:block;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}.wn small{font:italic 15px Caslon;color:#5A4E44}
.chain{display:flex;align-items:center;gap:4px}.chain img{width:30px}.chain .ar{font:700 18px Franklin;color:#8C7E6E;margin:0 3px}
.chain .x{position:relative}.chain .x:after{content:"";position:absolute;left:-2px;right:-2px;top:50%;border-top:2.5px solid #9E3826;transform:rotate(-35deg)}
.pf{width:92px;text-align:right;font:700 21px Caslon;font-variant-numeric:tabular-nums lining-nums}
.chev{font:700 18px Franklin;color:#2F4F6F;width:20px;text-align:center}
.st{display:inline-block;font:500 11px Franklin;letter-spacing:.07em;text-transform:uppercase;padding:1px 7px;border:1px solid;margin-left:6px;vertical-align:2px}
.st.ok{color:#346454;border-color:#346454}.st.bad{color:#9E3826;border-color:#9E3826;background:#F6E2DA}.st.warn{color:#8A6A22;border-color:#B08D3C;background:#F6EBCB}
.util{height:6px;background:#E2D5B8;margin:0 12px 8px 82px;position:relative}.util b{position:absolute;left:0;top:0;bottom:0;background:#6F7F3F}
.det{border-top:1px dashed #C9B892;padding:10px 14px 12px 16px;background:#F7F1E3}
.why{border-left:4px solid #9E3826;background:#F6E2DA;padding:8px 12px;font-size:17px;line-height:1.3;margin-bottom:10px}
.io{display:grid;grid-template-columns:34px 1fr auto;gap:6px 10px;align-items:center;font-size:17px}.io img{width:30px}
.io .q{font-variant-numeric:tabular-nums;text-align:right;white-space:nowrap}
.sub{font:500 12px Franklin;letter-spacing:.08em;text-transform:uppercase;color:#5A4E44;margin:10px 0 4px}
.acts{display:flex;gap:8px;flex-wrap:wrap;margin-top:10px}.acts .btn{height:38px;font-size:16px}
.lnk{color:#2F4F6F;border-bottom:1.5px dotted #2F4F6F}
.ttl{display:flex;justify-content:space-between;align-items:baseline;margin:4px 0 8px}
"""

def g(x): return f'<img src="../goods/png/64/{x}.png">'
def b(x): return f'<img src="../buildings/{x}.svg">'

def row(bld, name, town, status, ins, outs, profit, util, open_=False, det=""):
    chain = "".join(f'<span class="{"x" if bad else ""}">{g(i)}</span>' for i, bad in ins) + '<span class="ar">→</span>' + "".join(g(o) for o in outs)
    pc = "pos" if profit > 0 else ("neg" if profit < 0 else "")
    ptxt = f'{"+" if profit > 0 else "−" if profit < 0 else "±"}£{abs(profit):,}'
    return (f'<div class="wk"{" style=\"border:2px solid #2F4F6F\"" if open_ else ""}><div class="wr"><div class="bi">{b(bld)}</div>'
            f'<div class="wn"><b>{name}{status}</b><small>{town}</small></div><div class="chain">{chain}</div>'
            f'<div class="pf {pc}">{ptxt}<div style="font:italic 13px Caslon;color:#8C7E6E">a month</div></div><div class="chev">{"▾" if open_ else "›"}</div></div>'
            f'<div class="util"><b style="width:{util}%"></b></div>{det}</div>')

furnace_det = f"""<div class="det">
 <div class="why"><b>Idle all last month: no iron ore.</b> Newcastle has none on sale, and you have no mine or order bringing it in.
 <div class="acts" style="margin-top:8px"><div class="btn pri">Bring ore from Middlesbrough ›</div><div class="btn">Find ore ›</div></div></div>
 <div class="sub">Takes in, each month at full work</div>
 <div class="io">{g("iron_ore")}<span>Iron ore <span class="st bad">none here</span></span><span class="q">80 ton · <span class="neg">0 in store</span></span>
  {g("coal")}<span>Coal <span class="ital" style="font-size:15px">· bought here, under “Buy up to 60 ton”</span></span><span class="q">60 ton · 44 in store</span></div>
 <div class="sub">Makes</div>
 <div class="io">{g("pig_iron")}<span>Pig iron <span class="ital" style="font-size:15px">· <span class="lnk">on offer here</span>, no lower than £3.10</span></span><span class="q"><b>0</b> of 40 ton</span></div>
 <div class="sub">This works</div>
 <div style="font-size:17px;line-height:1.4">Cold-blast coke furnace <span class="ital" style="font-size:15px">since 1709</span> · <span class="lnk">hot blast</span> known from 1828 · wages £18 a month, paid while idle</div>
 <div class="acts"><div class="btn">Orders for this works ›</div><div class="btn">Expand · £1,500</div><div class="btn">Sell works</div><div style="margin-left:auto;align-self:center" class="lnk">Full accounts in the Ledger ›</div></div>
</div>"""

side = f"""<div class="side">
<div class="tabs"><span>Town</span><span class="on">Firm</span><span>Markets</span><span>Rivals</span><span>Parliament</span><span>Family</span></div>
<div class="ttl"><span style="font:700 26px Caslon">Your works <span class="ital" style="font-size:17px">· 4 · span of control 4 of 4</span></span><span class="pos" style="font:700 22px Caslon">+£96 <span class="ital" style="font-size:15px">a month</span></span></div>
{row("spinning_mill", "Spinning mill", "Manchester · riverside", '<span class="st ok">working</span>', [("raw_cotton", False)], ["cotton_yarn"], 142, 92)}
{row("weaving_shed", "Weaving shed", "Manchester · town", '<span class="st warn">short of yarn</span>', [("cotton_yarn", False)], ["cotton_cloth"], 38, 61)}
{row("blast_furnace", "Coke blast furnace", "Newcastle upon Tyne · pit-head", '<span class="st bad">idle</span>', [("iron_ore", True), ("coal", False)], ["pig_iron"], -18, 0, True, furnace_det)}
{row("colliery", "Coal pit", "Newcastle upon Tyne · pit-head", '<span class="st ok">working</span>', [], ["coal"], -66 + 0, 100)}
<div class="ital" style="font-size:15px;margin-top:6px">Click a row for what’s going on. Every figure and its history is in the Ledger.</div>
</div>"""

html = f"""<!doctype html><html><head><meta charset="utf-8"><title>Works panel</title><style>{CSS}{EXTRA}{MORE}{PANEL}
.mapbg{{position:absolute;left:28px;top:84px;right:760px;bottom:24px;border:2px solid #2B2420;overflow:hidden;background:#E9DFC6}}
.mapbg img{{width:100%;height:100%;object-fit:cover;opacity:.9}}</style></head><body>
<div id="desk"></div>{TOP}<div class="mapbg"><img src="../city/newcastle/plan_1815.svg"></div>{side}
<div class="mock" style="left:36px;bottom:2px">MOCK — placeholder numbers, not game data · Works panel redesign (lean rows + dropdown; Ledger for full detail)</div></body></html>"""
(UI / "_mock_works_panel.html").write_text(html)
print("wrote", UI / "_mock_works_panel.html")
