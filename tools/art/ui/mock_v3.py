"""Builds the three v3 UI mocks ("Row, then folio"; docs/art/ui-disclosure-spec.md) into client/assets/ui/.
All numbers are MOCK placeholders, not game data. Paths are script-relative.
Run: python3 tools/art/ui/mock_v3.py ; render with render_mocks_v3.sh"""
import os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mock import dec, L, FONTS, CSS, CREST, A, R, page  # noqa: E402

CHEV = '<svg class="chev" width="16" height="16" viewBox="0 0 16 16"><path d="M5 2L11 8L5 14" fill="none" stroke="#2B2420" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>'
CHEV_D = '<svg class="chev" width="16" height="16" viewBox="0 0 16 16"><path d="M2 5L8 11L14 5" fill="none" stroke="#2B2420" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>'
EXT = '<svg width="14" height="14" viewBox="0 0 14 14" style="vertical-align:-1px"><path d="M4 3H11V10M11 3L3 11" fill="none" stroke="#2F4F6F" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>'
ARROW = '<svg width="44" height="20" viewBox="0 0 44 20"><path d="M2 10H38M31 3L39 10L31 17" fill="none" stroke="#2B2420" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/></svg>'


def m0(x):  # whole pounds with true minus
    return ('−' if x < 0 else '') + f'£{abs(x):,}'


CSS3 = '''
.vc{display:flex;align-items:center;gap:8px;font:500 13px Franklin;letter-spacing:.07em;text-transform:uppercase;color:#2B2420}
.vc i.s{display:block;flex:none}.pfi{width:10px;height:10px;border-radius:50%;background:#4F8A7B;border:1px solid #2B2420}
.mgi{width:9px;height:9px;background:#D9A936;transform:rotate(45deg);border:1px solid #2B2420;margin:0 1px}
.lsi{width:12px;height:10px;background:#B5432F;clip-path:polygon(0 0,100% 0,50% 100%)}
body{background:#B7C6C4}
.ital{font-style:italic;color:#5A4E44}
.tip{background:#F7F1E3;border:1px solid #2B2420;padding:14px 18px;outline:1px solid #C9B892;outline-offset:-5px;z-index:20}
.tip .tt{font:700 18px Caslon}.tip .tn{font:500 16px Franklin}
.notch{position:absolute;width:14px;height:14px;background:#F7F1E3;transform:rotate(45deg)}
.gl{border-bottom:2px dotted #2F4F6F;cursor:help;white-space:nowrap}
.gl.open{background:#F7F1E3;box-shadow:0 0 0 3px #F7F1E3,0 0 0 4px #2F4F6F}
/* verdict chips: shape + colour */
.chip{display:inline-flex;align-items:center;gap:7px;border:1px solid #5A4E44;background:#F7F1E3;padding:2px 10px 2px 8px;font:500 13px Franklin;letter-spacing:.07em;text-transform:uppercase;color:#2B2420;white-space:nowrap;line-height:1.3;height:26px}
.chip i{display:block;flex:none}
.pf i{width:10px;height:10px;border-radius:50%;background:#4F8A7B;border:1px solid #2B2420}
.mg i{width:9px;height:9px;background:#D9A936;transform:rotate(45deg);border:1px solid #2B2420}
.ls i{width:12px;height:10px;background:#B5432F;clip-path:polygon(0 0,100% 0,50% 100%)}
.lk{border-style:dashed;border-color:#8C7E6E;color:#5A4E44}.lk img{width:15px;opacity:.75}
.lk.dot{border-style:dotted;border-width:2px;font-style:italic}
.lk.dash{border-style:dashed}
/* range bar */
.rbar{position:relative;height:8px;width:100px;background:#E2D5B8;border:1px solid #8C7E6E;margin-top:3px}
.rbar b{position:absolute;top:-1px;bottom:-1px;border:1px solid #2B2420}
.rbar u{position:absolute;top:-4px;bottom:-4px;width:0;border-left:1px solid #2B2420}
/* section heading inside folio */
.fh{display:flex;align-items:center;gap:12px;font:500 13px Franklin;letter-spacing:.09em;text-transform:uppercase;color:#5A4E44;margin:0 0 6px}
.fh:after{content:"";flex:1;border-top:1px solid #C9B892}
.fh em{font:700 13px Caslon;font-style:normal;color:#2B2420;letter-spacing:0}
.lnk{color:#2F4F6F;border-bottom:1px solid #2F4F6F;white-space:nowrap}
.hatch{background:repeating-linear-gradient(135deg,transparent 0 5px,#C9B892 5px 6px),#EFE6D2}
.stamp{display:inline-block;border:3px double #B5432F;color:#B5432F;padding:3px 12px 2px;font:700 14px Caslon;letter-spacing:.14em;text-transform:uppercase;transform:rotate(-3deg);line-height:1.2;text-align:center}
.stamp small{display:block;font:500 12px Franklin;letter-spacing:.1em}
.seg{display:flex}.seg div{height:44px;display:flex;align-items:center;padding:0 16px;margin-left:-2px;border:6px solid;border-image:url(png/button_normal@2x.png) 12 fill/6px;font:400 17px Caslon;color:#5A4E44}
.seg div.on{border-image-source:url(png/button_pressed@2x.png);color:#2B2420;font-weight:700}
'''

POSTPLACE = '''<script>
function place(tipId, targetId, side, dx, dy){
  var t=document.getElementById(tipId), g=document.getElementById(targetId), r=g.getBoundingClientRect();
  var n=t.querySelector('.notch');
  if(side=='left'){ t.style.left=(r.left-t.offsetWidth-22+(dx||0))+'px'; t.style.top=(r.top+r.height/2-34+(dy||0))+'px';
    n.style.right='-8px'; n.style.top='27px'; n.style.borderTop='1px solid #2B2420'; n.style.borderRight='1px solid #2B2420'; }
  else if(side=='above'){ t.style.left=(r.left+r.width/2-60+(dx||0))+'px'; t.style.top=(r.top-t.offsetHeight-18+(dy||0))+'px';
    n.style.left='54px'; n.style.bottom='-8px'; n.style.borderRight='1px solid #2B2420'; n.style.borderBottom='1px solid #2B2420'; }
  else { t.style.left=(r.left+(dx||0))+'px'; t.style.top=(r.bottom+16+(dy||0))+'px';
    n.style.left='24px'; n.style.top='-8px'; n.style.borderLeft='1px solid #2B2420'; n.style.borderTop='1px solid #2B2420'; }
}
</script>'''


def topbar(cash=1204 * 960 + 360, date='Tue 12 March 1771', active=1):
    labels = ['Pause', 'Day', 'Week', 'Month']
    seg = ''.join(f'<div class="{"on" if i == active else ""}">{n}</div>' for i, n in enumerate(labels))
    return f'''<div id="top" class="box">
 <div class="fam">{CREST}House of Ashworth</div><div class="sep"></div>
 <div class="stat"><img src="png/icons/48/money.png" width="32"><div><span class="caps">Treasury</span><span class="n v">{dec(cash)}</span></div></div>
 <div class="mid"><div class="date"><img src="png/icons/48/date.png" width="28">{date}</div><div class="seg" style="pointer-events:auto">{seg}</div></div>
 <div class="sp"></div>
 <div class="btn"><img src="png/icons/48/ledger.png">Ledger</div>
 <div class="btn"><img src="png/icons/48/alert.png">Dispatches<span class="badge">3</span></div>
 <div class="btn" style="padding:0 8px"><img src="png/icons/48/settings.png"></div>
</div>'''


def chip(kind, text):
    if kind == 'pf': return f'<span class="chip pf"><i></i>{text}</span>'
    if kind == 'mg': return f'<span class="chip mg"><i></i>{text}</span>'
    if kind == 'ls': return f'<span class="chip ls"><i></i>{text}</span>'
    if kind == 'lock': return f'<span class="chip lk"><img src="png/icons/24/lock.png">{text}</span>'
    if kind == 'dash': return f'<span class="chip lk dash"><img src="png/icons/24/lock.png">{text}</span>'
    return f'<span class="chip lk dot"><img src="png/icons/24/lock.png">{text}</span>'


AX_LO, AX_HI = -20, 80  # range-bar axis, pounds per month


def rbar(lo, hi, col):
    w = 100
    x0 = (lo - AX_LO) / (AX_HI - AX_LO) * w; x1 = (hi - AX_LO) / (AX_HI - AX_LO) * w; z = (0 - AX_LO) / (AX_HI - AX_LO) * w
    mid = (x0 + x1) / 2
    return (f'<div class="rbar"><u style="left:{z:.0f}px"></u><b style="left:{x0:.1f}px;width:{max(x1 - x0, 3):.1f}px;background:{col}"></b></div>')


# =====================================================================================================
# 1. Build list (L1 city view, right sheet scrolls)
# =====================================================================================================
def build_list(scroll=0):
    plan_ok = os.path.exists(os.path.join(A, 'city/manchester/plan.svg'))
    PS = 0.6; PX, PY = 8, 76
    poly = [(413, 893), (577, 893), (577, 957), (413, 957)]
    pts = ' '.join(f'{PX + x * PS:.1f},{PY + y * PS:.1f}' for x, y in poly)
    cx, cy = PX + 495 * PS, PY + 925 * PS
    svg = f'''<svg class="box" style="left:0;top:0" width="1920" height="1080" viewBox="0 0 1920 1080"><defs><clipPath id="mc"><rect x="8" y="76" width="1288" height="988"/></clipPath></defs>
<rect width="1920" height="1080" fill="#B7C6C4"/><g clip-path="url(#mc)"><image href="../city/manchester/plan.svg" x="8" y="76" width="1440" height="960"/>
<polygon points="{pts}" fill="#F7F1E3" fill-opacity=".55" stroke="#2F4F6F" stroke-width="3.5" stroke-linejoin="round"/>
<polygon points="{pts}" fill="none" stroke="#F7F1E3" stroke-width="1.2" stroke-dasharray="9 6" stroke-linejoin="round"/></g>
<rect x="8" y="76" width="1288" height="988" fill="none" stroke="#2B2420" stroke-width="2"/></svg>
<img class="box" src="../buildings/png/256/spinning_mill.png" style="left:{cx - 76:.0f}px;top:{cy - 102:.0f}px;width:152px;opacity:.82">'''

    def fig(lab, val, w, extra=''):
        return f'<div style="width:{w}px"><span class="caps" style="display:block;font-size:12px">{lab}</span><span class="n" style="font-size:18px;display:block;white-space:nowrap">{val}</span>{extra}</div>'

    def vchip(kind, text):
        shp = {'pf': '<i class="s pfi"></i>', 'mg': '<i class="s mgi"></i>', 'ls': '<i class="s lsi"></i>'}[kind]
        return f'<span class="vc">{shp}{text}</span>'

    def row(bid, name, desc, cost, lo, hi, pay, kind, vtext, col, expanded=False, folio=''):
        profit = fig('Profit / mo', f'{m0(lo)}–{m0(hi)}' if lo >= 0 else f'{m0(lo)} to {m0(hi)}', 126, rbar(lo, hi, col))
        figs = fig('Cost', m0(cost // 960), 72) + profit + fig('Payback', pay, 58)
        cl = ' open' if expanded else ''
        d = f'<div class="ital bd">{desc}</div>' if expanded else ''
        return f'''<div class="brow{cl}"><div class="bhead"><img class="bi" src="../buildings/png/128/{bid}.png">
 <div class="bname"><b>{name}</b>{vchip(kind, vtext)}</div><div class="figs">{figs}</div>{CHEV_D if expanded else CHEV}</div>{d}{folio}</div>'''

    def locked(bid, name, kind, ctext, line, dash=''):
        return f'''<div class="brow lockrow"><div class="bhead"><img class="bi" src="../buildings/png/128/{bid}.png" style="filter:grayscale(1);opacity:.5">
 <div class="bname"><b style="color:#5A4E44">{name}</b><span class="vc" style="color:#5A4E44"><img src="png/icons/24/lock.png" width="15" style="opacity:.75">{ctext}</span></div>
 <div class="lline {dash}">{line}</div>{CHEV}</div></div>'''

    tok = lambda g, q: f'<div class="tok"><img src="../goods/png/64/{g}.png"><span class="n">{q}</span></div>'
    folio = f'''<div class="folio">
 <div class="fh"><em>1</em>What it does</div>
 <div>Spins raw cotton into yarn on water-driven frames.</div>
 <div class="flow">{tok('raw_cotton', '120 lb')}{ARROW}<div class="mill"><img src="../buildings/png/128/spinning_mill.png"><span class="caps" style="font-size:12px">Spinning mill</span></div>{ARROW}{tok('cotton_yarn', '100 lb')}</div>
 <div class="ital" style="font-size:17px;margin-top:8px">Per <span class="gl open" id="gbatch">batch</span>. Four a week at full staff.</div>
 <div class="fh" style="margin-top:24px"><em>2</em>Numbers</div>
 <div class="ntab">
  <div><span class="caps">Cost</span><span class="n">{dec(L(148000))}</span></div>
  <div><span class="caps">Workers</span><span class="n">24 hands</span><span class="sub">{dec(L(35))} a week each</span></div>
  <div><span class="caps">Capacity</span><span class="n">400 lb yarn a week</span></div>
  <div><span class="caps">Running cost</span><span class="n">{dec(L(1050))} a week</span></div>
  <div><span class="caps">Profit a month</span><span class="n">£38–£61</span><span class="sub">last 12 months of prices</span></div>
  <div><span class="caps">Payback</span><span class="n">2.5 years</span><span class="sub">range 2.0–3.2</span></div></div>
 <div class="fh" style="margin-top:24px"><em>3</em>Needs</div>
 <div class="need"><img src="png/icons/24/check.png" width="20"><span>Riverside plot</span></div>
 <div class="need"><img src="../goods/png/64/raw_cotton.png" width="28"><span>Raw cotton, bought on the market</span></div>
 <div class="need sav"><span style="width:20px;text-align:center;color:#8E2F3A">⊕</span><span><span class="gl">Own-supply saving</span>: <b class="n">£0.03 a lb</b>, 10% under market</span></div>
 <div class="fh" style="margin-top:24px"><em>4</em>Outlook</div>
 <div class="out"><svg width="40" height="12"><path d="M2 6H38" stroke="#2B2420" stroke-width="2.5" stroke-dasharray="8 5" stroke-linecap="round"/></svg><span><b>Mule spinning</b>, likely c.1780–84</span></div>
 <div class="out"><img src="png/icons/24/trend_up.png" width="20" style="margin:0 10px 0 2px"><span class="lnk">Cotton yarn supply +18% a decade</span></div>
 <div style="margin-top:18px;text-align:right"><span class="lnk" style="font-size:18px">Open full page</span> {EXT}</div>
</div>'''

    rows = (row('water_mill', 'Water mill', 'Powered by the Irwell; cheap to run', L(115000), 28, 52, '2.4 yr', 'pf', 'Profitable', '#4F8A7B') +
            row('spinning_mill', 'Spinning mill', 'Turns raw cotton into yarn', L(148000), 38, 61, '2.5 yr', 'pf', 'Profitable', '#4F8A7B', True, folio) +
            row('weaving_shed', 'Weaving shed', 'Turns yarn into cloth', L(126000), 9, 44, '4.0 yr', 'mg', 'Marginal', '#D9A936') +
            row('cutlers_workshop', 'Cutlery works', 'Knives and forks', L(84000), -6, 21, '9.3 yr', 'mg', 'Marginal', '#D9A936') +
            row('warehouse', 'Warehouse', 'Stores goods', L(62000), -14, -3, 'none', 'ls', 'Loss-making', '#B5432F') +
            locked('steam_mill', 'Steam mill', 'lock', 'Locked', 'Expected c.1785–90<br>needs rotative engine', '') +
            locked('spinning_mill', 'Mule spinning', 'dash', 'Likely', 'Expected c.1780–84<br>needs Spinning mill', 'dashed'))

    css = '''
.brow{border-bottom:1px solid #C9B892;padding:8px 6px 8px 10px;margin-bottom:12px;min-height:72px;box-sizing:border-box}
.brow.open{background:#F7F1E3;box-shadow:inset 3px 0 #2F4F6F;border-bottom:1px solid #2B2420;border-top:1px solid #C9B892}
.bhead{display:flex;gap:14px;align-items:center;min-height:56px}.bi{width:48px;height:44px;object-fit:contain;flex:none}
.bname{flex:1;min-width:0;display:flex;flex-direction:column;gap:5px}.bname b{font-size:20px;font-weight:700;line-height:1.1}
.vc{display:flex;align-items:center;gap:8px;font:500 13px Franklin;letter-spacing:.07em;text-transform:uppercase;color:#2B2420}
.vc i.s{display:block;flex:none}.pfi{width:10px;height:10px;border-radius:50%;background:#4F8A7B;border:1px solid #2B2420}
.mgi{width:9px;height:9px;background:#D9A936;transform:rotate(45deg);border:1px solid #2B2420;margin:0 1px}
.lsi{width:12px;height:10px;background:#B5432F;clip-path:polygon(0 0,100% 0,50% 100%)}
.bd{font-size:17px;line-height:1.45;margin:4px 0 0 68px}.figs{display:flex;gap:8px}
.lline{font:500 16px Franklin;color:#5A4E44;line-height:1.35;width:270px}
.lockrow{background:repeating-linear-gradient(135deg,transparent 0 6px,#E2D5B8 6px 7px)}
.folio{margin:20px 4px 6px 4px;padding:32px;font-size:19px;line-height:1.45;background:#FBF7EC;border:1px solid #C9B892}
.flow{display:flex;align-items:center;gap:6px;margin:12px 0 0;padding:8px 8px;border:1px solid #C9B892;background:#EFE6D2}
.tok{display:flex;flex-direction:column;align-items:center;width:70px}.tok img{width:42px;height:42px}.tok .n{font-size:16px}
.mill{display:flex;flex-direction:column;align-items:center;width:92px}.mill img{width:56px;height:46px;object-fit:contain}
.ntab{display:grid;grid-template-columns:1fr 1fr;column-gap:24px;row-gap:12px}
.ntab>div{display:flex;flex-direction:column;border-bottom:1px solid #C9B892;padding-bottom:8px;min-height:62px}
.ntab .n{font-size:19px}.ntab .sub{font:italic 400 16px Caslon;color:#5A4E44;line-height:1.3}
.need{display:flex;align-items:center;gap:10px;min-height:36px;font-size:19px}.need b{font-weight:700}
.need.sav{align-items:flex-start;border-top:1px dashed #8C7E6E;padding-top:10px;margin-top:8px}
.out{display:flex;align-items:center;gap:12px;min-height:36px;font-size:19px}
#scr{position:relative;flex:1;overflow:hidden;border-top:1px solid #5A4E44}
#scr{position:relative;flex:1;overflow:hidden;border-top:1px solid #5A4E44}
#sbar{position:absolute;right:3px;width:12px;background:#E2D5B8;border:1px solid #8C7E6E}
#sbar i{position:absolute;left:0;right:0;background:#8C7E6E;border-radius:4px;border:1px solid #5A4E44}
'''
    sheet = f'''<div class="box sheet" style="left:1312px;top:84px;width:600px;height:984px;display:flex;flex-direction:column">
 <div style="padding:6px 8px 0"><div class="title" style="font-size:26px">Build on riverside-2</div>
 <div class="ital" style="margin:0 0 6px">Vacant plot &middot; Irwell bank &middot; 5 to build, 2 not yet available</div></div>
 <div id="scr"><div id="inner" style="padding:12px 26px 12px 8px">{rows}</div><div id="sbar"><i></i></div></div>
 <div style="padding:10px 8px 2px;border-top:1px solid #C9B892"><div class="btn pri" style="width:100%;justify-content:center;height:48px">Place Spinning mill &nbsp;{dec(L(148000))}</div></div></div>'''
    tip = '''<div class="box tip" id="tipb" style="width:380px"><div class="tt">Batch</div>
 <div style="margin-top:4px;line-height:1.35">One production run. A spinning mill turns <b>120 lb</b> of raw cotton into <b>100 lb</b> of yarn per batch, and manages <b>4 batches a week</b> at full staff.</div><div class="notch"></div></div>'''
    crumb = '<div class="box crumb" style="left:20px;top:92px;z-index:3"><span class="up"><img src="png/icons/24/back.png" width="22">Zoom out</span><span class="sepr">|</span><span style="color:#5A4E44">Britain</span><span class="sepr">&rsaquo;</span><b style="font-weight:700">Manchester</b></div>'
    zoom = '''<div class="box" style="left:20px;top:906px;width:176px;height:136px;background:#EFE6D2;border:1px solid #2B2420"></div><div class="box" style="left:32px;top:918px;z-index:3;display:flex;flex-direction:column;gap:6px"><div class="b" style="width:48px;height:48px"><img src="png/icons/48/plus.png"></div><div class="b" style="width:48px;height:48px"><img src="png/icons/48/minus.png"></div></div>
<div class="box caps" style="left:92px;top:932px;line-height:1.2;z-index:3">Layer<br><span style="font:700 20px Caslon;text-transform:none;letter-spacing:.02em;color:#2B2420">City</span></div>'''
    cr = '''.crumb{display:flex;align-items:center;gap:12px;font:400 22px Caslon;background:#EFE6D2;border:1px solid #2B2420;padding:0 18px 0 8px;height:52px;outline:1px solid #C9B892;outline-offset:-5px}
.crumb .up{display:flex;align-items:center;gap:8px;font-size:18px}.crumb .sepr{color:#8C7E6E}'''
    js = f'''<script>
document.fonts.ready.then(function(){{
 var sc=document.getElementById('scr'), inn=document.getElementById('inner');
 var max=inn.scrollHeight-sc.clientHeight; var s={scroll}; if(s>max)s=max; inn.style.marginTop=(-s)+'px';
 var bar=document.getElementById('sbar'); var th=Math.max(40,sc.clientHeight*sc.clientHeight/inn.scrollHeight);
 bar.style.top='6px'; bar.style.bottom='6px'; var i=bar.querySelector('i'); i.style.height=th+'px'; i.style.top=((bar.clientHeight-th)*(max?s/max:0))+'px';
 if(!document.getElementById('tipb'))return;var t=document.getElementById('tipb'),g=document.getElementById('gbatch'),r=g.getBoundingClientRect();t.style.left='900px';t.style.top=(r.top-24)+'px';var n=t.querySelector('.notch');n.style.right='-8px';n.style.top='20px';n.style.borderTop='1px solid #2B2420';n.style.borderRight='1px solid #2B2420';var ld=document.createElement('div');ld.style.cssText='position:absolute;border-top:2px dotted #2F4F6F;z-index:19;left:'+(900+t.offsetWidth+8)+'px;top:'+(r.top-24+27)+'px;width:'+(r.left-(900+t.offsetWidth+8)-2)+'px';document.body.appendChild(ld);
}});</script>'''
    if scroll: tip = ''
    body = svg + topbar() + crumb + zoom + sheet + tip + (
        '<div class="mock" style="left:32px;top:1034px;z-index:3">Mock &mdash; placeholder numbers &mdash; not game data</div>') + POSTPLACE + js
    return page('IR Guild v3 build list mock', body, CSS3 + cr + css)


# =====================================================================================================
# 2. Commodity folio: Cotton yarn
# =====================================================================================================
def commodity():
    rnd = random.Random(21)
    N = 123  # monthly points Mar 1761 .. Mar 1771 (inclusive)
    W, H = 1040, 236; lx, rx, ty, by = 66, W - 24, 14, H - 34
    lo, hi = 3.0, 7.0
    ser = []; v = 6.2
    for t in range(N):
        target = 6.3 - 2.1 * (t / (N - 1)) ** 1.3
        v += (target - v) * .25 + rnd.uniform(-.10, .10)
        ser.append(v)
    ser[-1] = 4.21
    band = [(.30 + .18 * rnd.random() + (.15 if t > 96 else 0)) for t in range(N)]

    def px(t, val): return lx + (rx - lx) * t / (N - 1), ty + (by - ty) * (1 - (val - lo) / (hi - lo))
    up = [px(t, ser[t] + band[t]) for t in range(N)]; dn = [px(t, ser[t] - band[t]) for t in range(N)]
    poly = ' '.join(f'{x:.1f},{y:.1f}' for x, y in up + dn[::-1])
    line = ' '.join(f'{x:.1f},{y:.1f}' for x, y in [px(t, ser[t]) for t in range(N)])
    grid = ''
    for g in (3, 4, 5, 6, 7):
        y = px(0, g)[1]
        grid += f'<line x1="{lx}" x2="{rx}" y1="{y:.1f}" y2="{y:.1f}" stroke="#8C7E6E" stroke-width=".8" stroke-dasharray="3 4"/><text x="{lx - 10}" y="{y + 5:.1f}" text-anchor="end" class="ax">£{g}.00</text>'
    for yr in range(1761, 1772):
        t = (yr - 1761) * 12 + (10 if yr > 1761 else 0) - (10 if yr > 1761 else 0)
        t = 0 if yr == 1761 else (yr - 1761) * 12 - 2  # Jan of yr; series starts Mar 1761
        x = px(t, lo)[0]
        grid += f'<line x1="{x:.1f}" x2="{x:.1f}" y1="{by}" y2="{by + 6}" stroke="#5A4E44"/><text x="{x:.1f}" y="{H - 8}" text-anchor="{"start" if yr == 1761 else "middle"}" class="ax">{yr}</text>'
    # event marker: 1769
    xe = px((1769 - 1761) * 12 - 2 + 3, lo)[0]
    grid += (f'<line x1="{xe:.1f}" x2="{xe:.1f}" y1="{ty}" y2="{by}" stroke="#2F4F6F" stroke-width="1.3" stroke-dasharray="1 5" stroke-linecap="round"/>'
             f'<text x="{xe - 8:.1f}" y="{ty + 14}" text-anchor="end" class="ev">Water-frame mills begin</text>')
    ex, ey = px(N - 1, 4.21)
    chart = f'''<svg width="{W}" height="{H}" viewBox="0 0 {W} {H}" style="display:block">{grid}
<polygon points="{poly}" fill="#B7C6C4" fill-opacity=".85"/>
<polyline points="{line}" fill="none" stroke="#2F4F6F" stroke-width="2.6" stroke-linejoin="round" stroke-linecap="round"/>
<circle cx="{ex:.1f}" cy="{ey:.1f}" r="6" fill="#2F4F6F" stroke="#2B2420" stroke-width="1.5"/>
<text x="{ex - 14:.1f}" y="{ey - 34:.1f}" text-anchor="end" class="cur">£4.21 today</text></svg>'''

    def trend(style, glyph, title, mag, sub, tag, italic=False):
        bl = {'solid': 'solid', 'dash': 'dashed', 'dot': 'dotted'}[style]
        it = 'font-style:italic;' if italic else ''
        return f'''<div class="tr" style="border-left:3px {bl} #2B2420;{it}"><div class="tg">{glyph}</div><div style="flex:1;min-width:0">
 <div style="display:flex;align-items:baseline;gap:10px"><b style="font-size:19px;{it}">{title}</b><span style="flex:1"></span><span class="n" style="font-size:18px;font-style:normal">{mag}</span></div>
 <div style="display:flex;gap:10px;font-size:16px;line-height:1.3"><span class="ital">{sub}</span></div></div></div>'''

    gu = '<svg width="22" height="22" viewBox="0 0 22 22"><path d="M11 3L19 15H3Z" fill="#4F8A7B" stroke="#2B2420" stroke-width="1.6" stroke-linejoin="round"/></svg>'
    gd = '<svg width="22" height="22" viewBox="0 0 22 22"><path d="M11 3L19 11L11 19L3 11Z" fill="#F7F1E3" stroke="#2B2420" stroke-width="1.6" stroke-dasharray="3.5 2.5" stroke-linejoin="round"/></svg>'
    gq = '<svg width="22" height="22" viewBox="0 0 22 22"><circle cx="11" cy="11" r="8" fill="#F7F1E3" stroke="#2B2420" stroke-width="1.8" stroke-dasharray="1 3.6" stroke-linecap="round"/></svg>'
    trends = (trend('solid', gu, 'Water-frame mills spread', '+18%/dec', 'supply &middot; in effect since 1769 &middot; <span class="cf">Confirmed</span>', '') +
              trend('dash', gd, 'Mule spinning', '+25%/dec', 'supply &middot; likely c.1780–84 &middot; source: Liverpool merchant house', '') +
              trend('dot', gq, 'Rotative steam drive', '+10%/dec?', 'supply &middot; rumour c.1785–90 &middot; source: coffee-house talk', '', True))
    locked = '''<div class="tr hatch" style="border:1px dashed #8C7E6E;padding:12px 14px;gap:14px;margin-bottom:0"><img src="png/icons/24/lock.png" width="26" style="opacity:.7">
 <div style="flex:1"><div style="font-size:18px;color:#5A4E44"><b>More trends unknown</b></div>
 <div style="font-size:16px;line-height:1.3;color:#2B2420">reveal with <span class="gl">London newspaper</span> subscription &middot; <b>+12 months lead</b> &middot; <span class="n" style="font-size:15px">£40/yr</span></div></div></div>'''

    # outlook timeline
    TW, TH = 1760, 166; tx0, tx1 = 130, TW - 20; y0 = 1771.0; y1 = 1779.0
    def X(yr): return tx0 + (tx1 - tx0) * (yr - y0) / (y1 - y0)
    hz = X(1776.0)
    t = f'<rect x="{hz:.1f}" y="30" width="{tx1 - hz:.1f}" height="{TH - 52}" fill="#E2D5B8" opacity=".9"/>'
    t += f'<rect x="{hz:.1f}" y="30" width="{tx1 - hz:.1f}" height="{TH - 52}" fill="url(#hat)"/>'
    t += f'<text x="{(hz + tx1) / 2:.1f}" y="{TH - 84}" text-anchor="middle" class="gr">Beyond your intelligence</text>'
    t += f'<text x="{(hz + tx1) / 2:.1f}" y="{TH - 60}" text-anchor="middle" class="gr2">a London newspaper would extend this by 12 months</text>'
    ax = TH - 34
    t += f'<line x1="{tx0}" x2="{tx1}" y1="{ax}" y2="{ax}" stroke="#2B2420" stroke-width="1.5"/>'
    for yr in range(1771, 1780):
        t += f'<line x1="{X(yr):.1f}" x2="{X(yr):.1f}" y1="{ax - 5}" y2="{ax + 5}" stroke="#2B2420" stroke-width="1.5"/><text x="{X(yr):.1f}" y="{ax + 24}" text-anchor="middle" class="ax">{yr}</text>'
    # hz mark
    t += f'<line x1="{hz:.1f}" x2="{hz:.1f}" y1="30" y2="{ax}" stroke="#8C7E6E" stroke-width="1.3"/>'
    # today
    tdx = X(1771 + 2.4 / 12 + .35 / 12)
    t += f'<line x1="{tdx:.1f}" x2="{tdx:.1f}" y1="30" y2="{ax}" stroke="#B5432F" stroke-width="2"/><path d="M{tdx - 6:.1f} {ax}L{tdx + 6:.1f} {ax}L{tdx:.1f} {ax - 9}Z" fill="#B5432F"/><text x="{tdx:.1f}" y="22" text-anchor="middle" class="ax" style="fill:#9E3826">Today</text>'

    def ev(a, b, style, y, label, sub, italic=False):
        dash = {'solid': '', 'dash': '9 6', 'dot': '1 6'}[style]
        w = 3.2 if style != 'dot' else 3.6
        xa, xb = X(a), X(b)
        it = ' style="font-style:italic"' if italic else ''
        s = f'<line x1="{xa:.1f}" x2="{max(xb, xa + 2):.1f}" y1="{y}" y2="{y}" stroke="#2B2420" stroke-width="{w}" stroke-dasharray="{dash}" stroke-linecap="round"/>'
        s += f'<line x1="{xa:.1f}" x2="{xa:.1f}" y1="{y}" y2="{ax}" stroke="#2B2420" stroke-width="1.4" stroke-dasharray="{dash if style != "solid" else ""}" stroke-linecap="round"/>'
        s += f'<circle cx="{xa:.1f}" cy="{y}" r="5.5" fill="{"#2B2420" if style == "solid" else "#F7F1E3"}" stroke="#2B2420" stroke-width="1.6"/>'
        s += f'<text x="{xa + 12:.1f}" y="{y - 24}" class="evl"{it}>{label}</text><text x="{xa + 12:.1f}" y="{y - 6}" class="evs"{it}>{sub}</text>'
        return s
    t += ev(1771.45, 1771.45, 'solid', 74, 'Canal opens: carriage −12%', 'Jun 1771 &middot; confirmed')
    t += ev(1771.78, 1772.2, 'solid', 124, 'Poor harvest: demand −4%', 'Oct 1771–Mar 1772 &middot; confirmed')
    t += ev(1773.0, 1773.5, 'dash', 74, 'Credit squeeze: demand −6%', 'early 1773 &middot; likely &middot; Liverpool merchant house')
    t += ev(1774.3, 1774.3, 'dot', 124, 'Cotton duty debated: demand −3%?', 'c.1774 &middot; rumour &middot; coffee-house talk', True)
    tl = f'''<svg width="{TW}" height="{TH}" viewBox="0 0 {TW} {TH}" style="display:block"><defs><pattern id="hat" width="8" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><line x1="0" y1="0" x2="0" y2="8" stroke="#C9B892" stroke-width="1.3"/></pattern></defs>{t}</svg>'''

    tokc = lambda g, nm, line1, line2, hl=False: f'''<div class="sc{" hl" if hl else ""}"><img src="../goods/png/64/{g}.png" width="58"><div><div style="font:700 19px Caslon">{nm}</div><div class="n" style="font-size:15px">{line1}</div><div class="ital" style="font-size:16px;line-height:1.25">{line2}</div></div></div>'''
    chain = (tokc('raw_cotton', 'Raw cotton', '£0.29 / lb', 'You buy on the market; no own supply') + ARROW +
             tokc('cotton_yarn', 'Cotton yarn', '£0.42 / lb', 'Your capacity <b style="font-style:normal;color:#2B2420">400 lb/wk</b> &middot; 1 Spinning mill', True) + ARROW +
             tokc('cotton_cloth', 'Cotton cloth', '£0.12 / yd', 'Your capacity <b style="font-style:normal;color:#2B2420">320 yd/wk</b> &middot; 1 Weaving shed'))

    def src(icon, name, owned, lead, cost, note):
        st = ('<span class="chip pf"><i></i>Owned</span>' if owned else '<span class="chip lk dash" style="border-style:solid;border-color:#5A4E44;color:#2B2420"><i style="width:10px;height:10px;border:2px solid #5A4E44;border-radius:50%"></i>Not owned</span>')
        btn = '' if owned else '<div class="btn" style="height:40px;font-size:17px;margin-left:auto">Subscribe</div>'
        return f'''<div class="is{" own" if owned else ""}"><img src="png/icons/48/{icon}.png" width="38"><div style="flex:1"><div style="display:flex;align-items:center;gap:10px"><b style="font-size:19px">{name}</b>{st}</div>
 <div style="font-size:16px;line-height:1.3"><span class="n" style="font-size:16px">Lead +{lead}</span> &middot; <span class="n" style="font-size:16px">{cost}</span> &middot; <span class="ital">{note}</span></div></div>{btn}</div>'''
    srcs = (src('bank', 'Liverpool merchant house', True, '6 months', '£12/yr', 'demand shocks') +
            src('newspaper', 'London newspaper', False, '12 months', '£40/yr', 'trends early') +
            src('politics', 'Your MP', False, '18 months', '£120/yr', 'tariffs'))

    css = '''
body{background:#7A5434}
#desk{position:absolute;inset:0;background:#7A5434}
#desk:before{content:"";position:absolute;inset:0;background:repeating-linear-gradient(0deg,transparent 0 22px,#6C4A2E 22px 23px)}
.pg{position:absolute;left:36px;top:76px;width:1848px;height:990px;background:#EFE6D2;border:2px solid #2B2420;outline:5px solid #4A4440;padding:18px 32px 0}
.pg:after{content:"";position:absolute;inset:8px;border:1px solid #C9B892;pointer-events:none}
h1{font:400 46px "CaslonDisplay",Caslon;letter-spacing:.02em;line-height:1}
.hd{display:flex;align-items:center;gap:20px;height:64px}
.book{display:flex;align-items:center;gap:26px;height:44px;border-top:1px solid #2B2420;border-bottom:1px solid #C9B892;background:#E2D5B8;padding:0 14px;margin-top:6px;font-size:17px}
.book .k{display:flex;align-items:baseline;gap:8px}
svg text.ax{font:500 14px Franklin;fill:#5A4E44}svg text.ev{font:italic 400 15px Caslon;fill:#2F4F6F}svg text.cur{font:500 17px Franklin;fill:#2B2420}
svg text.gr{font:italic 400 20px Caslon;fill:#5A4E44}svg text.gr2{font:400 15px Caslon;fill:#5A4E44;font-style:italic}
svg text.evl{font:700 17px Caslon;fill:#2B2420}svg text.evs{font:400 15px Caslon;fill:#5A4E44;font-style:italic}
.tr{display:flex;align-items:center;gap:12px;padding:8px 10px 8px 14px;margin-bottom:12px;background:#F7F1E3;min-height:68px}
.tr .cf{font:500 12px Franklin;text-transform:uppercase;letter-spacing:.08em;color:#2B2420;font-style:normal}
.tg{width:26px;display:flex;justify-content:center}
.sc{display:flex;align-items:center;gap:14px;border:1px solid #C9B892;background:#F7F1E3;padding:10px 22px;flex:1;height:88px}
.sc.hl{border:2px solid #2F4F6F}
.is{display:flex;align-items:center;gap:16px;flex:1;border:1px solid #C9B892;background:#F7F1E3;padding:12px 20px;height:84px}
.is.own{border:1px solid #2B2420;outline:1px solid #C9B892;outline-offset:-5px}
.sh{margin:0 0 6px}
'''
    body = f'''<div id="desk"></div>{topbar(date='Tue 12 March 1771')}
<div class="pg">
 <div class="hd"><h1>Cotton yarn</h1><img src="../goods/png/64/cotton_yarn.png" width="58">
  <div style="margin-left:8px"><span class="n" style="font-size:34px">£4.21</span> <span class="ital" style="font-size:19px">per 10 lb</span>
   <span class="n loss" style="margin-left:14px;font-size:20px"><img src="png/icons/24/trend_up.png" width="20" style="vertical-align:-3px"> 3% on the year</span></div>
  <div class="stamp" style="margin-left:18px">Price-current posted<small>1 March 1771</small></div>
  <div style="margin-left:auto" class="btn"><img src="png/icons/24/back.png" width="22">Back</div></div>
 <div class="book"><span class="caps" style="color:#2B2420">National book</span><span class="sep" style="height:22px"></span>
  <span class="k"><span class="ital">base supply</span><span class="n">410k lb/mo</span></span>
  <span class="k"><span class="ital">base demand</span><span class="n">395k lb/mo</span></span>
  <span class="k"><span class="ital">your share</span><span class="n">2.1%</span></span>
  <span class="ital" style="margin-left:auto;font-size:16px">A <span class="gl">base</span> moves only with the slow trends listed below.</span></div>
 <div style="display:flex;gap:36px;margin-top:20px">
  <div style="width:1040px"><div class="fh sh"><em>Price, ten years</em>monthly &middot; band shows P10–P90</div>
   <div class="well" style="padding:0;width:1040px;height:252px;overflow:hidden">{chart}</div></div>
  <div style="flex:1"><div class="fh sh"><em>Secular trends</em>moving the base</div>{trends}{locked}</div></div>
 <div class="fh sh" style="margin-top:22px"><em>Outlook</em><span style="text-transform:none;letter-spacing:0;font:italic 400 15px Caslon">solid = confirmed &middot; dashed = likely &middot; dotted = rumour</span></div>
 <div class="well" style="padding:0;height:178px;overflow:hidden">{tl}</div>
 <div class="fh sh" style="margin-top:22px"><em>Supply chain</em>your capacity at each stage</div>
 <div style="display:flex;align-items:center;gap:12px">{chain}</div>
 <div class="fh sh" style="margin-top:22px"><em>Intelligence sources</em>what you pay to know earlier</div>
 <div style="display:flex;gap:20px">{srcs}</div>
</div>
<div class="mock" style="left:46px;top:1058px;z-index:5">Mock &mdash; placeholder numbers &mdash; not game data</div>'''
    css += '.loss{color:#9E3826}'
    return page('IR Guild v3 commodity mock', body, CSS3 + css)


# =====================================================================================================
# 3. Firm > Works
# =====================================================================================================
def firm_works():
    def vrow(bid, name, place, desc, profit, util, workers, stock, kind, vtext, expanded=False, folio='', sel=False):
        pc = 'profit' if profit >= 0 else 'loss'
        sign = '+' if profit >= 0 else '−'
        ucol = '#4F8A7B' if util >= 70 else ('#D9A936' if util >= 50 else '#B5432F')
        return f'''<div class="wrow{" open" if expanded else ""}{" hov" if sel else ""}"><div class="wh"><img src="../buildings/png/128/{bid}.png" class="wi">
 <div style="flex:1;min-width:0"><div style="font-size:21px"><b>{name}</b> <span style="color:#5A4E44">&middot; {place}</span></div><div class="ital" style="font-size:16px">{desc}</div></div>
 <div class="c" style="width:190px"><span class="n {pc}" style="font-size:20px">{sign}{dec(abs(profit))}</span></div>
 <div class="c" style="width:150px"><span class="n" style="font-size:19px">{util}%</span><div class="ub"><b style="width:{util}%;background:{ucol}"></b></div></div>
 <div class="c" style="width:100px"><span class="n" style="font-size:19px">{stock}</span></div>
 <div style="width:150px"><span class="vc"><i class="s {kind}i"></i>{vtext}</span></div>{CHEV_D if expanded else CHEV}</div>{folio}</div>'''

    pl = [('Sales', 88.20, 92.80, 96.40), ('Wages', -21.00, -21.00, -21.00), ('Pumping and upkeep', -38.50, -38.50, -38.50), ('Carriage to market', -24.10, -25.20, -26.40)]
    tot = [round(sum(r[i] for r in pl), 2) for i in (1, 2, 3)]
    def cell(v, bold=False):
        s = ('−' if v < 0 else '') + f'£{abs(v):,.2f}'
        return f'<td class="n{" profit" if bold and v > 0 else ""}{" loss" if v < 0 and bold else ""}" style="{"font-weight:700;" if bold else ""}">{s}</td>'
    prow = ''.join(f'<tr><td>{r[0]}</td>{cell(r[1])}{cell(r[2])}{cell(r[3])}</tr>' for r in pl)
    prow += f'<tr class="tot"><td><b>Profit</b></td>{cell(tot[0], True)}{cell(tot[1], True)}{cell(tot[2], True)}</tr>'
    folio = f'''<div class="wf"><div style="display:flex;gap:56px">
  <div style="width:600px"><div class="fh"><em>Monthly accounts</em>last three months</div>
   <table class="pl"><thead><tr><th></th><th>Dec 1770</th><th>Jan 1771</th><th>Feb 1771</th></tr></thead><tbody>{prow}</tbody></table></div>
  <div style="flex:1"><div class="fh"><em>This pit</em></div>
   <div class="need2"><span class="caps">Output</span><span class="n">210 t coal / month</span></div>
   <div class="need2"><span class="caps">Pumping</span><span class="n">Newcomen engine, 1</span></div>
   <div class="need2"><span class="caps">Sold to</span><span class="n">Manchester market</span></div>
   <div class="ital" style="font-size:16px;margin-top:8px;line-height:1.3">Carriage eats a quarter of sales; a canal wharf would cut it.</div>
   <div style="text-align:right;margin-top:10px"><span class="lnk" style="font-size:16px">Open full page</span> {EXT}</div></div></div></div>'''
    rows = (vrow('spinning_mill', 'Spinning mill', 'Manchester', 'Raw cotton in, yarn out', L(5840), 92, '24', '6', 'pf', 'Profitable', sel=True) +
            vrow('weaving_shed', 'Weaving shed', 'Manchester', 'Yarn in, cloth out', L(2110), 78, '18', '11', 'pf', 'Profitable') +
            vrow('colliery', 'Coal pit', 'Wigan', 'Coal for sale and for your own works', L(1050), 64, '16', '14', 'mg', 'Marginal', True, folio) +
            vrow('warehouse', 'Warehouse', 'Liverpool', 'Stores cotton at the quay', -L(450), 41, '4', '23', 'ls', 'Loss-making'))

    sav = '''<div class="tip" id="tips" style="position:absolute;width:420px"><div class="tt">Own-supply saving <span class="ital" style="font:italic 400 16px Caslon">to date £84.20</span></div>
 <div style="font-size:16px;line-height:1.35;margin:4px 0 8px">What you did not pay by taking raw cotton from your Liverpool warehouse instead of buying through a broker.</div>
 <table class="bd2"><tr><td>Broker's commission</td><td class="n">£31.40</td></tr><tr><td>Buy / sell spread</td><td class="n">£38.10</td></tr><tr><td>Carriage</td><td class="n">£14.70</td></tr>
 <tr class="t"><td><b>Total</b></td><td class="n"><b>£84.20</b></td></tr></table><div class="notch"></div></div>'''
    chainpanel = f'''<div class="well" style="padding:14px 22px;width:100%;margin-bottom:28px"><div class="caps">Your chain</div>
  <div style="display:flex;align-items:center;gap:8px;margin-top:8px;font-size:17px"><img src="../buildings/png/128/warehouse.png" width="44" style="height:38px;object-fit:contain"><svg width="34" height="10"><path d="M1 5H33" stroke="#8E2F3A" stroke-width="2.5" stroke-linecap="round"/></svg><img src="../buildings/png/128/spinning_mill.png" width="44" style="height:38px;object-fit:contain"><svg width="34" height="10"><path d="M1 5H33" stroke="#8E2F3A" stroke-width="2.5" stroke-linecap="round"/></svg><img src="../buildings/png/128/weaving_shed.png" width="44" style="height:38px;object-fit:contain"></div>
  <div class="ital" style="font-size:16px;margin-top:6px">Drawn as a madder thread on the Britain map.</div></div>'''
    srcpanel_a = f'''<div class="well" style="padding:20px 22px 20px;width:100%"><div style="display:flex;align-items:center;gap:12px"><img src="../buildings/png/128/spinning_mill.png" width="56" style="height:46px;object-fit:contain"><div><div class="caps">Input sourcing &middot; row under the pointer</div><b style="font-size:21px">Spinning mill, Manchester</b></div></div>
 <div style="display:flex;align-items:center;gap:10px;margin-top:16px"><img src="../goods/png/64/raw_cotton.png" width="34"><b style="font-size:19px">Raw cotton</b><span class="ital" style="margin-left:auto;font-size:16px">480 lb / week</span></div>
 <div class="split"><b style="width:35%;background:#8E2F3A"></b><b style="width:65%;background:#B7C6C4"></b></div>
 <div style="display:flex;justify-content:space-between;margin-top:6px;font-size:17px"><span><span class="sw" style="background:#8E2F3A"></span><b>Own supply</b> <span class="n" style="font-size:16px">35% &middot; 168 lb</span></span><span><span class="sw" style="background:#B7C6C4"></span>Market <span class="n" style="font-size:16px">65% &middot; 312 lb</span></span></div>
 <div class="ital" style="font-size:16px;margin-top:6px;line-height:1.3">Own supply is bought at your Liverpool quay and carried up by canal.</div>
 <div style="border-top:1px solid #C9B892;margin-top:16px;padding-top:12px;display:flex;align-items:baseline;gap:12px"><span id="gsav" class="gl open" style="font-size:19px">own-supply saving</span><span class="ital" style="font-size:16px">to date</span><span class="n" style="font-size:28px;margin-left:auto;color:#3A6A5D">£84.20</span></div></div>'''
    srcpanel = chainpanel + srcpanel_a

    css = '''
body{background:#7A5434}
#desk{position:absolute;inset:0;background:#7A5434}
#desk:before{content:"";position:absolute;inset:0;background:repeating-linear-gradient(0deg,transparent 0 22px,#6C4A2E 22px 23px)}
.pg{position:absolute;left:36px;top:84px;width:1848px;height:962px;background:#EFE6D2;border:2px solid #2B2420;outline:5px solid #4A4440;padding:24px 40px 0}
.pg:after{content:"";position:absolute;inset:8px;border:1px solid #C9B892;pointer-events:none}
h1{font:400 44px "CaslonDisplay",Caslon;letter-spacing:.02em;line-height:1}
.wrow{border-bottom:1px solid #C9B892;background:#F7F1E3}
.wrow.hov{background:#F2EAD6;box-shadow:inset 3px 0 #8C7E6E}
.wrow.open{box-shadow:inset 3px 0 #2F4F6F;border-bottom:1px solid #2B2420;border-top:1px solid #C9B892}
.wh{display:flex;align-items:center;gap:24px;height:100px;padding:0 20px 0 18px}
.wi{width:74px;height:62px;object-fit:contain}
.c{text-align:right}.ub{height:7px;width:86px;margin:3px 0 0 auto;background:#E2D5B8;border:1px solid #8C7E6E}.ub b{display:block;height:100%}
.cols{display:flex;align-items:center;gap:24px;height:40px;padding:0 20px 0 116px;background:#E2D5B8;border-bottom:2px solid #2B2420}
.cols .caps{text-align:right}
.wf{padding:26px 40px 28px 116px;background:#F7F1E3}
table.pl{border-collapse:collapse;width:100%;font-size:18px}
table.pl th{font:500 13px Franklin;letter-spacing:.07em;text-transform:uppercase;color:#5A4E44;text-align:right;height:30px;border-bottom:1px solid #2B2420;padding:0 10px}
table.pl td{height:40px;padding:0 10px;border-bottom:1px solid #C9B892}table.pl td.n{text-align:right;font-size:18px}
table.pl tr.tot td{border-top:2px solid #2B2420;border-bottom:0;background:#EFE6D2}
.profit{color:#3A6A5D}.loss{color:#9E3826}
.need2{display:flex;justify-content:space-between;align-items:baseline;border-bottom:1px solid #C9B892;height:42px;padding-top:6px}.need2 .n{font-size:17px}
.split{display:flex;height:22px;margin-top:8px;border:1px solid #2B2420}.split b{display:block;height:100%}
.sw{display:inline-block;width:14px;height:14px;border:1px solid #2B2420;margin-right:7px;vertical-align:-1px}
table.bd2{width:100%;border-collapse:collapse;font-size:17px}table.bd2 td{height:30px;border-bottom:1px solid #C9B892}table.bd2 td.n{text-align:right;font-size:17px}
table.bd2 tr.t td{border-top:2px solid #2B2420;border-bottom:0}
'''
    cols = '''<div class="cols"><span class="caps" style="flex:1;text-align:left">Works</span><span class="caps" style="width:190px;white-space:nowrap;text-align:right">Profit last month</span><span class="caps" style="width:150px;text-align:right">Utilisation</span>
<span class="caps" style="width:100px;text-align:right">Stock days</span><span class="caps" style="width:150px;text-align:left">Verdict</span><span style="width:16px"></span></div>'''
    tabs = '<div class="tabs"><div class="tab act">Works</div><div class="tab">Routes</div><div class="tab">Accounts</div><div class="tab">Family</div></div>'
    js = '''<script>document.fonts.ready.then(function(){place('tips','gsav','below',0,0);});</script>'''
    body = f'''<div id="desk"></div>{topbar(date='Tue 12 March 1771')}
<div class="pg">
 <div style="display:flex;align-items:center;gap:20px;height:60px"><div><div class="caps">Your firm</div><h1>Works</h1></div>
  <div class="ital" style="margin-left:10px;font-size:18px">4 works &middot; 62 hands &middot; profit last month <b class="n profit" style="font-style:normal">+£94.80</b></div>
  <div class="stamp" style="margin-left:auto;margin-right:10px">Price-current posted<small>1 March 1771</small></div>
  <div class="btn"><img src="png/icons/24/back.png" width="22">Back to map</div></div>
 <div style="margin-top:14px">{tabs}<div class="pbody" style="border-top:1px solid #5A4E44;margin-top:0"></div></div>
 <div style="display:flex;gap:36px;margin-top:22px;align-items:flex-start">
  <div style="width:1190px;border:1px solid #5A4E44">{cols}{rows}
</div>
  <div style="flex:1">{srcpanel}</div></div>
</div>
{sav}<div class="mock" style="left:46px;top:1056px;z-index:5">Mock &mdash; placeholder numbers &mdash; not game data</div>{POSTPLACE}{js}'''
    return page('IR Guild v3 firm works mock', body, CSS3 + css)


if __name__ == '__main__':
    open(os.path.join(R, '_mock_v3_build_list.html'), 'w').write(build_list(0))
    open(os.path.join(R, '_mock_v3_build_list_scrolled.html'), 'w').write(build_list(10000))
    open(os.path.join(R, '_mock_v3_commodity.html'), 'w').write(commodity())
    open(os.path.join(R, '_mock_v3_firm_works.html'), 'w').write(firm_works())
    print('v3 mocks written')
