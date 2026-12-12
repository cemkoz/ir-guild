"""Compendium mocks (docs/art/ui-compendium-spec.md): Arts page (Spinning) + opening spread.
All dates / numbers are MOCK placeholders, not game data. Script-relative paths.
Run: python3 tools/art/ui/mock_compendium.py ; render with render_mocks_compendium.sh"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mock import dec, L, CREST, A, R, page, spark  # noqa: E402
from mock_v3 import CSS3, POSTPLACE, topbar, chip, CHEV, EXT, ARROW  # noqa: E402

WRENCH = '<svg width="22" height="22" viewBox="0 0 22 22" style="vertical-align:-5px"><path d="M14.5 2.5a5 5 0 0 0-4.6 6.9L3 16.3a2 2 0 0 0 2.8 2.8l6.9-6.9a5 5 0 0 0 6.9-4.6l-3.2 3.2-3-.7-.7-3z" fill="#EFE6D2" stroke="#2B2420" stroke-width="1.5" stroke-linejoin="round"/></svg>'
PLOT = '<svg width="22" height="22" viewBox="0 0 22 22" style="vertical-align:-5px"><rect x="3" y="4" width="16" height="14" fill="none" stroke="#2B2420" stroke-width="1.5" stroke-dasharray="3 2.5"/></svg>'
PENNANT = '<svg width="20" height="26" viewBox="0 0 20 26"><path d="M4 25V2" stroke="#2B2420" stroke-width="1.6" stroke-linecap="round"/><path d="M5 3L18 6L14 10L18 14L5 16Z" fill="#8E2F3A" stroke="#2B2420" stroke-width="1.2" stroke-linejoin="round"/></svg>'
LOCK = '<img src="png/icons/24/lock.png" width="18" style="vertical-align:-3px;opacity:.8">'

CSS_C = '''
body{background:#7A5434;font-variant-ligatures:none;font-feature-settings:"liga" 0,"dlig" 0,"hlig" 0,"calt" 0}
#desk{position:absolute;inset:0;background:#7A5434}
#desk:before{content:"";position:absolute;inset:0;background:repeating-linear-gradient(0deg,transparent 0 22px,#6C4A2E 22px 23px)}
.book{position:absolute;left:36px;top:76px;width:1720px;height:976px;background:#EFE6D2;border:2px solid #2B2420;outline:5px solid #4A4440}
.book:after{content:"";position:absolute;inset:8px;border:1px solid #C9B892;pointer-events:none}
.corner{position:absolute;width:56px;height:56px;z-index:2}
.thumbs{position:absolute;left:1722px;top:150px;width:150px;z-index:3}
.thumb{height:52px;margin-bottom:10px;margin-left:0;width:124px;background:#E2D5B8;border:2px solid #2B2420;border-left:0;border-radius:0 8px 8px 0;display:flex;align-items:center;padding-left:14px;font:700 17px Caslon;color:#5A4E44;box-shadow:2px 0 0 #4A4440}
.thumb.act{width:112px;background:#EFE6D2;color:#2B2420;margin-left:-5px;padding-left:19px;border-left:0;box-shadow:none;width:140px;border-color:#2B2420}
.thumb .ct{margin-left:auto;margin-right:12px;font:500 12px Franklin;color:#8C7E6E}
h1{font:400 44px "CaslonDisplay",Caslon;letter-spacing:.02em;line-height:1}
.fam{display:block}
.frow{position:relative;height:100px;background:#F7F1E3;border:1px solid #C9B892;margin-bottom:20px;padding:12px 18px 0 18px}
.frow.sel{background:#F7F1E3;border:1px solid #2B2420;box-shadow:inset 4px 0 #2F4F6F;margin-right:-1px}
.frow .top{display:flex;align-items:center;gap:14px;height:36px}
.frow .top img{width:50px;height:38px;object-fit:contain}
.frow .nm{font:700 20px Caslon}
.frow .chip{margin-left:auto;border:0;background:none;padding:0}
.figs{display:flex;gap:26px;margin-top:8px;padding-left:64px}
.figs div{white-space:nowrap}.figs .caps{display:block;font-size:12px;line-height:1.1}.figs .n{font-size:17px;line-height:1.3}
.sec{font:500 13px Franklin;letter-spacing:.09em;text-transform:uppercase;color:#5A4E44;margin:0 0 10px;display:flex;align-items:center;gap:12px}
.sec:after{content:"";flex:1;border-top:1px solid #C9B892}
.sec em{font:700 13px Caslon;font-style:normal;color:#2B2420;letter-spacing:0;text-transform:none;font-size:15px}
.ev{display:flex;align-items:center;gap:18px}
.ev .it{display:flex;align-items:flex-end;gap:12px;padding:8px 12px 8px 10px;border:1px solid transparent;width:330px;height:104px}
.ev .it img{width:104px;height:78px;object-fit:contain;object-position:bottom}
.ev .it .cap{padding-bottom:4px}.ev .it .cap b{font:700 18px Caslon;display:block}
.ev .it .cap img{width:18px;height:auto;opacity:.8}
.ev .it.cur{border:1px solid #C9B892;background:#F7F1E3}
.ev .it.sel{border:2px solid #2F4F6F;background:#F7F1E3}
.ev .it.ghost img{opacity:.35}.ev .it.ghost{border:1px dashed #8C7E6E}
.lin{position:relative;height:246px;border:1px solid #5A4E44;background:#F7F1E3;overflow:hidden}
.band{position:absolute;top:0;bottom:0;border-right:1px solid #C9B892}
.band .bl{position:absolute;left:12px;top:8px}
.band .bl b{font:700 15px Caslon;color:#2B2420;margin-right:8px;letter-spacing:.04em}
.node{position:absolute;top:44px;width:124px;text-align:center}
.tok{position:relative;width:100px;height:84px;margin:0 auto;border:2px solid #2B2420;background:#F7F1E3;display:flex;align-items:flex-end;justify-content:center;padding-bottom:4px}
.tok img{width:90px;height:66px;object-fit:contain;object-position:bottom}
.tok.dash{border-style:dashed;border-color:#5A4E44}.tok.dash img{opacity:.75}
.tok.dot{border:2px dotted #5A4E44}.tok.dot img{opacity:.35}
.tok.unk{border-color:#8C7E6E;background:repeating-linear-gradient(135deg,transparent 0 5px,#C9B892 5px 6px),#EFE6D2}
.tok.unk .lk{position:absolute;left:50%;top:50%;transform:translate(-50%,-50%);background:#EFE6D2;border:1px solid #8C7E6E;padding:6px 7px 3px}
.tok.sel{border:3px solid #2F4F6F;outline:2px solid #F7F1E3;box-shadow:0 0 0 4px #2F4F6F33}
.tok .pn{position:absolute;left:-12px;top:-12px}
.tok .kind{position:absolute;right:-9px;top:-9px;background:#F7F1E3;border:1px solid #2B2420;border-radius:50%;width:26px;height:26px;display:flex;align-items:center;justify-content:center}
.node .nm{font:700 16px Caslon;margin-top:8px;line-height:1.15}
.node .dt{font:500 14px Franklin;color:#5A4E44;margin-top:2px;cursor:help}
.node .dt.hv{border-bottom:2px dotted #2F4F6F;display:inline-block;color:#2B2420}
.node .st{font:500 12px Franklin;letter-spacing:.07em;text-transform:uppercase;color:#5A4E44;margin-top:3px}
.folio{position:relative;margin-top:22px;border:1px solid #2B2420;background:#F7F1E3;padding:28px 38px 26px;display:flex;gap:56px;box-shadow:inset 3px 0 #2F4F6F}
.folio>div{flex:1}
.fnum{display:grid;grid-template-columns:1fr 1fr;gap:8px 28px}
.fnum .c{border-bottom:1px solid #C9B892;padding-bottom:6px}
.fnum .caps{display:block;font-size:12px}.fnum .n{font-size:19px}
.dl{font:500 14px Franklin;margin-left:8px}
.dl.up{color:#3A6A5D}.dl.dn{color:#9E3826}.dl.ne{color:#5A4E44}
.need{display:flex;gap:12px;align-items:baseline;border-bottom:1px solid #C9B892;height:38px;padding-top:6px;font-size:17px}
.need .caps{width:104px;flex:none}
.flow{display:flex;align-items:center;gap:10px;margin-top:12px}
.flow .g{display:flex;align-items:center;gap:8px;font:500 15px Franklin}
.flow .g img{width:34px}
.seg2{display:flex;margin-bottom:0}.seg2 span{padding:0 14px;height:34px;display:flex;align-items:center;font:400 16px Caslon;color:#5A4E44;border:1px solid #8C7E6E;margin-left:-1px}
.seg2 span.on{background:#E2D5B8;color:#2B2420;font-weight:700;border-color:#2B2420}
.tipp{position:absolute;z-index:30}
'''


def figs(items):
    return '<div class="figs">' + ''.join(f'<div><span class="caps">{a}</span><span class="n">{b}</span></div>' for a, b in items) + '</div>'


def frow(img, name, chiptxt, kind, items, sel=False):
    return (f'<div class="frow{" sel" if sel else ""}"><div class="top"><img src="../buildings/png/128/{img}.png"><span class="nm">{name}</span>'
            f'{chip(kind, chiptxt)}</div>{figs(items)}</div>')


TABS = ['Arts', 'Goods', 'Towns', 'Routes', 'Houses', 'Institutions', 'Politics', 'Glossary']


def thumbs(active):
    out = ''
    for t in TABS:
        out += f'<div class="thumb{" act" if t == active else ""}" style="position:relative">{t}</div>'
    return f'<div class="thumbs">{out}</div>'


def corners():
    c = '../era/png/2x/era1_copperplate/corner.png'
    return (f'<img class="corner" src="{c}" style="left:10px;top:10px"><img class="corner" src="{c}" style="right:10px;top:10px;transform:scaleX(-1)">'
            '')


MOCKTAG = '<div class="mock" style="left:46px;top:1056px;z-index:5">Mock &mdash; placeholder dates and numbers &mdash; not game data</div>'


# =====================================================================================================
def arts():
    fam = (frow('spinning_mill', 'Spinning', 'Up to date', 'pf', [('Known', '3 of 6'), ('In use', 'Water frame'), ('Next', 'c.1779')], True) +
           frow('weaving_shed', 'Weaving', 'New method available', 'mg', [('Known', '2 of 5'), ('In use', 'Hand loom'), ('Next', 'Available')]) +
           frow('blast_furnace', 'Iron smelting', 'Behind', 'ls', [('Known', '2 of 5'), ('In use', 'Charcoal'), ('Next', 'Available')]) +
           frow('colliery', 'Fuel &amp; mining', 'Up to date', 'pf', [('Known', '2 of 4'), ('In use', 'Newcomen'), ('Next', 'c.1790')]) +
           frow('hardware_workshop', 'Hardware &amp; cutlery', 'Up to date', 'pf', [('Known', '1 of 4'), ('In use', 'Forge'), ('Next', 'Unknown')]) +
           frow('dock', 'Carriage', 'Behind', 'ls', [('Known', '2 of 6'), ('In use', 'Turnpike'), ('Next', 'c.1777')]))

    ev_items = [
        ('spinning_mill', 'Era I', 'Water frame', '1769 &middot; in use by you', ' cur', ''),
        ('spinning_mill_mule', 'Era II', 'Mule mill', 'c.1779 &middot; with engine house', ' sel', ''),
        ('spinning_mill_ring', 'Era IV', 'Ring shed', 'Revealed later', ' ghost', LOCK + ' ')]
    ev = ''
    for i, (img, e, nm, sub, cl, lk) in enumerate(ev_items):
        if i: ev += '<svg width="30" height="16" viewBox="0 0 30 16"><path d="M2 8H25M19 2L26 8L19 14" fill="none" stroke="#5A4E44" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>'
        ev += (f'<div class="it{cl}"><img src="../buildings/png/256/{img}.png"><div class="cap"><span class="caps">{e}</span>'
               f'<b>{nm}</b><span class="ital" style="font-size:15px">{lk}{sub}</span></div></div>')

    # lineage geometry (px inside a 1134-wide strip)
    bands = [(0, 560, 'I', '1770&ndash;1815', '#C3913A', .10), (560, 220, 'II', '1815&ndash;50', '#2F4F6F', .08),
             (780, 170, 'III', '1850&ndash;80', '#8E2F3A', .07), (950, 184, 'IV', '1880&ndash;1914', '#4F8A7B', .10)]
    bh = ''.join(f'<div class="band" style="left:{x}px;width:{w}px;background:{c}{int(a*255):02x}"><div class="bl"><b>Era {r}</b><span class="caps">{yrs}</span></div></div>'
                 for x, w, r, yrs, c, a in bands)
    nodes = [  # cx, img, name, date, state, extra
        (70, 'terraced_housing', 'Hand wheel', 'before 1770', 'avail', 'Available', 'plot'),
        (198, 'hardware_workshop', 'Spinning jenny', '1764', 'avail', 'Available', 'plot'),
        (326, 'spinning_mill', 'Water frame', '1769', 'use', 'In use', 'wrench'),
        (454, 'spinning_mill_mule', 'Mule', 'c.1779', 'dash', 'Expected', 'wrench'),
        (670, 'spinning_mill_mule', 'Self-acting mule', 'c.1820s?', 'dot', 'Rumoured', 'wrench'),
        (1042, 'spinning_mill_ring', 'Ring spinning', '', 'unk', 'Unknown', 'plot')]
    nh = ''
    for cx, img, nm, dt, stt, lab, kind in nodes:
        cls = {'avail': '', 'use': '', 'dash': ' dash', 'dot': ' dot', 'unk': ' unk'}[stt]
        if nm == 'Mule': cls += ' sel'
        ic = WRENCH if kind == 'wrench' else PLOT
        inner = (f'<img src="../buildings/png/128/{img}.png">' if stt != 'unk' else '') if stt != 'unk' else f'<div class="lk">{LOCK}</div>'
        pn = f'<span class="pn">{PENNANT}</span>' if stt == 'use' else ''
        kd = '' if stt == 'unk' else f'<span class="kind">{ic.replace("width=\"22\" height=\"22\"", "width=\"16\" height=\"16\"").replace("vertical-align:-5px", "")}</span>'
        if stt == 'unk':
            dt_h = '<div class="dt" style="font-style:italic">Era IV</div>'
            nm_h = 'Unknown method'
        else:
            hv = ' hv' if nm == 'Mule' else ''
            ds = ' style="font-style:italic"' if stt == 'dot' else ''
            dt_h = f'<div class="dt{hv}" id="{"mdate" if nm == "Mule" else ""}"{ds}>{dt}</div>'
            nm_h = nm
        nh += (f'<div class="node" style="left:{cx - 62}px"><div class="tok{cls}">{pn}{kd}{inner}</div>'
               f'<div class="nm"{" style=\"font-style:italic\"" if stt == "dot" else ""}>{nm_h}</div>{dt_h}<div class="st">{lab if stt != "unk" else "Reveal with a newspaper"}</div></div>')
    # edges (improves on). node token mid y = 44+42 = 86
    def ln(x1, x2, dash='', col='#2B2420'):
        return f'<path d="M{x1} 86H{x2}" stroke="{col}" stroke-width="2" fill="none" {dash} stroke-linecap="round"/>'
    edges = (ln(118, 120) + ln(116, 122) + ln(228, 232) + ln(340, 344) + '')
    svg = f'''<svg style="position:absolute;left:0;top:0" width="1134" height="246" viewBox="0 0 1134 246" fill="none">
 <path d="M118 86H122M230 86H232M342 86H344" stroke="#2B2420" stroke-width="2"/>
 <path d="M458 86H519" stroke="#5A4E44" stroke-width="2" stroke-dasharray="6 5" stroke-linecap="round"/>
 <path d="M630 86H690" stroke="#8C7E6E" stroke-width="2" stroke-dasharray="2 6" stroke-linecap="round"/>
 <path d="M630 86H690" stroke="none"/>
 <path d="M736 86H964" stroke="#8C7E6E" stroke-width="2" stroke-dasharray="2 6" stroke-linecap="round" opacity="0"/>
 <path d="M174 140Q286 196 398 140" stroke="#5A4E44" stroke-width="1.6" stroke-dasharray="6 5" stroke-linecap="round"/>
</svg>'''
    # simpler explicit connectors between token edges (token width 104 -> edge +-52)
    conn = ''
    pts = [(70, 198, 'solid'), (198, 326, 'solid'), (326, 454, 'solid'), (454, 670, 'dash'), (670, 1042, 'dot')]
    for a, b, k in pts:
        x1, x2 = a + 56, b - 58
        d = {'solid': '', 'dash': 'stroke-dasharray="6 5"', 'dot': 'stroke-dasharray="2 6" opacity=".8"'}[k]
        col = '#2B2420' if k == 'solid' else '#5A4E44'
        conn += f'<path d="M{x1} 86H{x2 - 6}" stroke="{col}" stroke-width="2" {d} stroke-linecap="round"/><path d="M{x2 - 12} 80L{x2 - 4} 86L{x2 - 12} 92" stroke="{col}" stroke-width="2" fill="none" stroke-linecap="round" stroke-linejoin="round"/>'
    svg = f'<svg style="position:absolute;left:0;top:0;pointer-events:none" width="1134" height="246" viewBox="0 0 1134 246">{conn}</svg>'
    # Era III 'nothing known' note
    note = '<div class="ital" style="position:absolute;left:782px;top:92px;width:166px;font-size:15px;text-align:center;line-height:1.3">No new method known for this era</div>'

    # numbers
    def cell(lab, val, dl, cls):
        return f'<div class="c"><span class="caps">{lab}</span><span class="n">{val}</span><span class="dl {cls}">{dl}</span></div>'
    nums = ''.join([cell('Output per worker', '2.1 lb / hr', '&times;2.5', 'up'), cell('Yarn quality', 'Fine', '+1 grade', 'up'),
                    cell('Capital cost', dec(L(142000)), '+' + dec(L(42000)), 'dn'), cell('Power per batch', '2.4 t coal', '+35%', 'dn'),
                    cell('Workers per batch', '9', '&minus;3', 'up'), cell('Upkeep per week', dec(L(1240)), '+' + dec(L(310)), 'dn')])
    spk = spark([2, 10, 28, 55, 74, 86], 230, 44, '#2F4F6F')
    folio = f'''<div class="folio" id="folio">
 <div>
  <div class="sec"><em>What it does</em></div>
  <div style="font-size:18px;line-height:1.45">Draws and twists several threads at once on a moving carriage, spinning finer yarn than the frame can.</div>
  <div class="flow"><div class="g"><img src="../goods/png/64/raw_cotton.png">Raw cotton</div>{ARROW.replace('width="44"', 'width="30"')}
   <img src="../buildings/png/128/spinning_mill_mule.png" width="64" style="height:48px;object-fit:contain">{ARROW.replace('width="44"', 'width="30"')}
   <div class="g"><img src="../goods/png/64/cotton_yarn.png">Fine yarn</div></div>
  <div class="sec" style="margin-top:22px"><em>Needs</em></div>
  <div class="need"><span class="caps">Requires</span><span>Water frame, in use</span></div>
  <div class="need" style="border:0"><span class="caps">Upgrade</span><span>{WRENCH} In place &middot; 6 weeks downtime</span></div>
 </div>
 <div>
  <div class="sec"><em>Against the Water frame</em></div>
  <div class="fnum">{nums}</div>
  <div class="sec" style="margin-top:16px"><em>Outlook</em>share of mills using it</div>
  <div style="display:flex;gap:28px;align-items:center"><div>{spk}<div style="display:flex;justify-content:space-between;width:230px" class="caps"><span>1780</span><span>1830</span></div></div>
   <div style="font-size:17px;line-height:1.4">Spreads fast through the 1790s.<br><span class="caps">Unlocks</span> <span class="lnk">Self-acting mule</span></div></div>
 </div>
</div>'''

    tip = '''<div class="tip" id="tipd" style="position:absolute;width:300px;padding:12px 16px"><div class="tt" style="font-size:17px">c.1779 &middot; Crompton's mule</div>
 <div style="font-size:15px;margin-top:2px" class="ital">Source: MOCK placeholder. Series id to come from the Research tech register.</div><div class="notch"></div></div>'''

    filt = '<div class="seg2">' + ''.join(f'<span class="{"on" if i == 0 else ""}">{t}</span>' for i, t in enumerate(['All', 'Textiles', 'Metals', 'Fuel', 'Transport'])) + '</div>'
    body = f'''<div id="desk"></div>{topbar(date='Tue 12 March 1771')}
<div class="book">{corners()}
 <div style="position:absolute;left:60px;right:60px;top:34px;display:flex;align-items:center;height:56px">
  <div><div class="caps">Compendium &middot; Arts</div><h1 style="margin-top:2px">Spinning</h1></div>
  <div style="margin-left:auto;display:flex;align-items:center;gap:22px"><span class="ital" style="font-size:16px">Press F1 anywhere to open this book</span>{filt}</div></div>
 <div style="position:absolute;left:60px;top:110px;width:470px"><div class="sec"><em>Families of works</em></div>{fam}</div>
 <div style="position:absolute;left:570px;top:110px;width:1134px">
  <div class="sec"><em>How the mill changes</em>same works, three methods</div><div class="ev">{ev}</div>
  <div class="sec" style="margin-top:24px"><em>Lineage</em>a line means &ldquo;improves on&rdquo;</div>
  <div class="lin" id="lin">{bh}{svg}{note}{nh}</div>
  {folio}
 </div>
 {thumbs('Arts')}
</div>
{tip}{MOCKTAG}{POSTPLACE}
<script>document.fonts.ready.then(function(){{place('tipd','mdate','below',-170,10);document.querySelector('#tipd .notch').style.left='226px';}});</script>'''
    # thumbs are children of .book; fix: thumbs sit at right edge
    return page('IR Guild Compendium Arts mock', body, CSS3 + CSS_C)


# =====================================================================================================
def index():
    secs = [('Arts', 'Methods and the works that use them', '14 of 31 entries known', '3 new'),
            ('Goods', 'Every commodity, its price and trend', '9 of 9 goods listed', ''),
            ('Towns', 'A gazetteer of the places you trade with', '5 of 12 towns visited', ''),
            ('Routes', 'Roads, canals and rails, and their cost', '4 of 9 routes known', ''),
            ('Houses', 'Rival families and firms', '2 of 7 houses known', ''),
            ('Institutions', 'Banks, clubs, newspapers and offices', '3 of 11 entries known', ''),
            ('Politics', 'Acts, duties and the franchise', '6 of 14 acts known', '1 debated'),
            ('Glossary', 'Terms and how they are worked out', '27 terms', '')]
    rows = ''
    for i, (n, d, a, b) in enumerate(secs, 1):
        bb = f'<span class="n" style="color:#2F4F6F;font-size:16px;white-space:nowrap">{b}</span>' if b else ''
        rows += (f'<div class="ix"><span class="n" style="width:36px;color:#8C7E6E;font-size:17px">{i}</span>'
                 f'<div style="flex:1"><b style="font:700 22px Caslon">{n}</b><div class="ital" style="font-size:16px">{d}</div></div>'
                 f'<div style="text-align:right"><span class="n" style="font-size:17px">{a}</span><br>{bb}</div></div>')
    rec = [('Mule spinning, c.1779', 'Merchant house report, Lady Day 1771'), ('Turnpike toll rise to Sheffield', 'Local newspaper, 2 March 1771'),
           ('Coke-fired smelting at scale', 'Political friend at Birmingham, Feb 1771')]
    rv = ''.join(f'<div style="display:flex;align-items:center;gap:14px;border-bottom:1px solid #C9B892;height:62px"><span style="width:10px;height:10px;transform:rotate(45deg);background:#D9A936;border:1px solid #2B2420;flex:none"></span>'
                 f'<div><div style="font-size:19px">{t}</div><div class="caps" style="font-size:12px">Source &middot; {s}</div></div></div>' for t, s in rec)
    css = '''
.ix{display:flex;align-items:center;gap:12px;height:88px;border-bottom:1px dotted #8C7E6E}
.ix:hover{background:#F7F1E3}
.sp2{position:absolute;left:50%;top:0;bottom:0;width:0;border-left:1px solid #2B2420}
.gut{position:absolute;left:calc(50% - 26px);top:0;bottom:0;width:26px;background:repeating-linear-gradient(135deg,transparent 0 5px,#C9B892 5px 6px)}
.gut2{position:absolute;left:50%;top:0;bottom:0;width:26px;background:repeating-linear-gradient(45deg,transparent 0 5px,#C9B892 5px 6px)}
'''
    body = f'''<div id="desk"></div>{topbar(date='Tue 12 March 1771')}
<div class="book"><div class="gut"></div><div class="gut2"></div><div class="sp2"></div>{corners()}
 <div style="position:absolute;left:96px;top:110px;width:690px">
  <div class="caps" style="text-align:center">House of Ashworth &middot; Volume I</div>
  <h1 style="font-size:64px;text-align:center;margin-top:16px;line-height:1.05">The Compendium</h1>
  <div class="ital" style="text-align:center;font-size:21px;margin-top:10px">of Arts, Trades and Manufactures</div>
  <svg width="690" height="22" style="display:block;margin:26px 0"><path d="M0 11H300M390 11H690" stroke="#8C7E6E"/><path d="M345 3L353 11L345 19L337 11Z" fill="#B08D3C" stroke="#2B2420" stroke-width="1.2"/></svg>
  <div class="ital" style="font-size:21px;line-height:1.6;text-align:center;padding:0 24px">&ldquo;Read here what the trade has learned, and what it only whispers. The book is as full as your intelligence: pay for news, and its blank pages fill.&rdquo;</div>
  <div style="margin-top:64px"><div class="sec"><em>Recently revealed</em></div>{rv}</div>
 </div>
 <div style="position:absolute;left:940px;top:110px;width:690px">
  <div class="sec"><em>Contents</em></div>{rows}
  <div class="ital" style="margin-top:18px;font-size:16px;text-align:center">Open a section from the tabs at the edge, or press F1 anywhere.</div>
 </div>
 {thumbs('')}
</div>{MOCKTAG}'''
    return page('IR Guild Compendium index mock', body, CSS3 + CSS_C + css)


if __name__ == '__main__':
    open(os.path.join(R, '_mock_compendium_arts.html'), 'w').write(arts())
    open(os.path.join(R, '_mock_compendium_index.html'), 'w').write(index())
    print('compendium mocks written')
