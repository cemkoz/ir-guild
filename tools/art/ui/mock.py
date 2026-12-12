"""Builds the three v2 UI mocks (HTML) into client/assets/ui/. Numbers are placeholders, not game data.
Run: python3 tools/art/ui/mock.py ; then render with tools/art/render.js --sheet (see render_mocks.sh).
Paths are script-relative."""
import os, json, random
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../client/assets/ui')
A = os.path.join(R, '..')  # client/assets
LAYOUT = json.load(open(os.path.join(A, 'map/britain_layout.json')))
CITY = {c['id']: c for c in LAYOUT['cities'] if c.get('mvp')}


# ---------- money (Python port of MoneyFormat.cs; integer maths only) ----------
def dec(f):
    neg = f < 0; a = abs(f); p, r = divmod(a, 960); h = (r * 100 + 480) // 960
    if h == 100: p += 1; h = 0
    return ('−' if neg and (p or h) else '') + f'£{p:,}.{h:02d}'


def sd(f):  # historical flavour (Full)
    p, a = divmod(f, 960); s, a = divmod(a, 48); d, fr = divmod(a, 4)
    g = '¼½¾'[fr - 1] if fr else ''
    out = f'£{p}' if p else ''
    if s or d or fr: out += (' ' if out else '') + f'{s}s'
    if d or fr: out += f' {d}{g}d'
    return out or '0d'


def L(pounds_hundredths):  # helper: pounds*100 -> farthings (rounded)
    return (pounds_hundredths * 960 + 50) // 100


# ---------- goods (data/game/goods.json: ids, names, units, base prices in farthings) ----------
GOODS = [  # id, name, cat, unit, base farthings
    ('grain', 'Wheat', 'food', 'quarter', 2160), ('coal', 'Coal', 'raw', 'ton', 480),
    ('iron_ore', 'Iron ore', 'raw', 'ton', 240), ('pig_iron', 'Pig iron', 'int', 'ton', 5760),
    ('hardware', 'Hardware', 'con', 'cwt', 700), ('cutlery', 'Cutlery', 'con', 'gross', 960),
    ('raw_cotton', 'Raw cotton', 'raw', 'lb', 48), ('cotton_yarn', 'Cotton yarn', 'int', 'lb', 144),
    ('cotton_cloth', 'Cotton cloth', 'con', 'yard', 48)]
CAT = {'food': '#6F7F3F', 'raw': '#7A5434', 'int': '#2F4F6F', 'con': '#8E2F3A'}

FONTS = '''@font-face{font-family:"Caslon";src:url(../fonts/LibreCaslonText-Variable.ttf);font-weight:400 700}
@font-face{font-family:"Caslon";font-style:italic;src:url(../fonts/LibreCaslonText-Italic-Variable.ttf);font-weight:400 700}
@font-face{font-family:"CaslonDisplay";src:url(../fonts/LibreCaslonDisplay-Regular.ttf)}
@font-face{font-family:"Franklin";src:url(../fonts/LibreFranklin-Variable.ttf);font-weight:100 900}'''

CSS = '''
*{box-sizing:border-box;margin:0;padding:0}
html{height:1080px;overflow:hidden}
body{width:1920px;height:1080px;overflow:hidden;position:relative;background:#B7C6C4;font:400 18px/1.4 Caslon,serif;color:#2B2420}
.n,.caps{font-family:Franklin,sans-serif;font-weight:500;font-feature-settings:"tnum" 1}
.caps{font-size:13px;letter-spacing:.07em;text-transform:uppercase;color:#5A4E44}
.box{position:absolute}
.sheet{border:12px solid;border-image:url(png/panel_sheet@2x.png) 24 fill/12px}
.well{border:6px solid;border-image:url(png/panel_well@2x.png) 12 fill/6px}
.title{font:700 24px Caslon;letter-spacing:.04em;font-variant-caps:small-caps}
.ital{font-style:italic;color:#5A4E44;font-size:17px}
.profit{color:#3A6A5D}.loss{color:#9E3826}
.sep{width:1px;height:32px;background:#C9B892}
/* top bar */
#top{left:0;top:0;width:1920px;height:64px;background:#EFE6D2;border-bottom:1px solid #C9B892;display:flex;align-items:center;padding:0 32px;gap:32px}
#top:after{content:"";position:absolute;left:0;right:0;bottom:-5px;height:2px;border-top:1px solid #8C7E6E}
.fam{font:700 22px Caslon;letter-spacing:.04em;font-variant-caps:small-caps;display:flex;align-items:center;gap:12px}
.stat{display:flex;align-items:center;gap:12px}
.stat .v{font-size:26px;line-height:1.05;display:block}
.stat .caps{display:block;line-height:1.1}
.mid{position:absolute;left:0;right:0;top:0;height:64px;display:flex;align-items:center;justify-content:center;gap:28px;pointer-events:none}
.date{font:400 22px Caslon;display:flex;align-items:center;gap:10px}
.spd{display:flex;gap:6px}
.b{width:44px;height:44px;border:6px solid;border-image:url(png/button_normal@2x.png) 12 fill/6px;display:flex;align-items:center;justify-content:center}
.b img{width:24px}.b.on{border-image-source:url(png/button_pressed@2x.png)}
.sp{flex:1}
.btn{display:inline-flex;align-items:center;gap:10px;padding:0 12px;border:6px solid;border-image:url(png/button_normal@2x.png) 12 fill/6px;font:400 18px Caslon;height:46px;white-space:nowrap}
.btn img{width:24px}
.btn.pri{border-image-source:url(png/button_primary_normal@2x.png);color:#F7F1E3}
.btn.pri img{filter:grayscale(1) invert(1) brightness(1.5)}
.badge{background:#B5432F;color:#F7F1E3;font:500 13px Franklin;border-radius:10px;padding:1px 8px}
.label{position:absolute;font:400 20px Caslon;letter-spacing:.12em;text-transform:uppercase;color:#2B2420;white-space:nowrap;
 text-shadow:-3px 0 #EFE6D2,3px 0 #EFE6D2,0 -3px #EFE6D2,0 3px #EFE6D2,-2px -2px #EFE6D2,2px 2px #EFE6D2,-2px 2px #EFE6D2,2px -2px #EFE6D2}
.tag{position:absolute;font:500 14px Franklin;background:#F7F1E3;border:1px solid #2B2420;padding:1px 8px;color:#2B2420;white-space:nowrap}
.mock{position:absolute;font:500 13px Franklin;letter-spacing:.07em;color:#2F4F6F;text-transform:uppercase;background:#EFE6D2;padding:2px 8px;border:1px solid #C9B892}
.alert{display:flex;align-items:center;gap:12px;padding:0 16px 0 14px;border:8px solid;border-image:url(png/alert_bar_warning@2x.png) 16 fill/8px;height:60px;font-size:18px}
.alert img{width:24px}.alert .ts{margin-left:auto;font:500 13px Franklin;letter-spacing:.07em;color:#5A4E44}.alert b{font-weight:700}
.tabs{display:flex;gap:4px;padding-left:4px;position:relative;z-index:2;margin-bottom:-1px}
.tab{height:40px;border:8px solid;border-bottom:0;border-image:url(png/tab_inactive@2x.png) 16 16 0 16 fill/8px 8px 0 8px;padding:5px 18px 0;font:700 17px Caslon;color:#5A4E44;margin-top:4px;height:36px}
.tab.act{border-image-source:url(png/tab_active@2x.png);color:#2B2420;height:41px;margin-top:0}
.pbody{border-top:1px solid #5A4E44;position:relative;z-index:1}
.rule{display:block;margin:0 auto}
'''

MAPMARK = '''<svg width="%d" height="%d" viewBox="0 0 26 30" style="position:absolute;left:%dpx;top:%dpx"><path d="M2 2H24V15C24 22 18 26 13 28C8 26 2 22 2 15Z" fill="#8E2F3A" stroke="#2B2420" stroke-width="1.5" stroke-linejoin="round"/><path d="M13 7L16 12L13 17L10 12Z" fill="#B08D3C" stroke="#2B2420" stroke-width=".9" stroke-linejoin="round"/><path d="M6 19Q13 16 20 19" fill="none" stroke="#EFE6D2" stroke-width="1"/></svg>'''
CREST = (MAPMARK % (26, 30, 0, 0)).replace('position:absolute;left:0px;top:0px', '')


def page(title, body, extra_css=''):
    return (f'<!doctype html><html><head><meta charset="utf-8"><title>{title}</title><style>{FONTS}{CSS}{extra_css}</style></head>'
            f'<body>{body}</body></html>')


def topbar(cash=1204 * 960 + 360, date='Lady Day 1771', active_speed=1):
    spd = ''.join(f'<div class="b{" on" if i == active_speed else ""}"><img src="png/icons/48/{n}.png"></div>'
                  for i, n in enumerate(['pause', 'speed_1', 'speed_2', 'speed_3']))
    return f'''<div id="top" class="box">
 <div class="fam">{CREST}House of Ashworth</div><div class="sep"></div>
 <div class="stat"><img src="png/icons/48/money.png" width="32"><div><span class="caps">Treasury</span><span class="n v">{dec(cash)}</span></div></div>
 <div class="mid"><div class="date"><img src="png/icons/48/date.png" width="28">{date}</div><div class="spd" style="pointer-events:auto">{spd}</div></div>
 <div class="sp"></div>
 <div class="btn"><img src="png/icons/48/ledger.png">Ledger</div>
 <div class="btn"><img src="png/icons/48/alert.png">Dispatches<span class="badge">3</span></div>
 <div class="btn" style="padding:0 8px"><img src="png/icons/48/settings.png"></div>
</div>'''


def spark(vals, w, h, color='#8E2F3A', dot=True, sw=2):
    lo, hi = min(vals), max(vals); rng = (hi - lo) or 1
    pts = [(2 + i * (w - 4) / (len(vals) - 1), 3 + (h - 6) * (1 - (v - lo) / rng)) for i, v in enumerate(vals)]
    s = ' '.join(f'{x:.1f},{y:.1f}' for x, y in pts)
    d = f'<circle cx="{pts[-1][0]:.1f}" cy="{pts[-1][1]:.1f}" r="4" fill="{color}" stroke="#2B2420" stroke-width="1"/>' if dot else ''
    return (f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" style="display:block"><polyline points="{s}" fill="none" stroke="{color}" '
            f'stroke-width="{sw}" stroke-linejoin="round" stroke-linecap="round"/>{d}</svg>')


# =====================================================================================================
# 1. HUD
# =====================================================================================================
S = 1.9; MX, MY = 760, 330  # Manchester anchor in screen px
def sx(c): return (CITY[c]['x'] - CITY['manchester']['x']) * S + MX
def sy(c): return (CITY[c]['y'] - CITY['manchester']['y']) * S + MY


def hud():
    tx = MX - CITY['manchester']['x'] * S; ty = MY - CITY['manchester']['y'] * S
    P = {c: (sx(c), sy(c)) for c in CITY}
    def seg(a, b): return f'M{P[a][0]:.0f} {P[a][1]:.0f}L{P[b][0]:.0f} {P[b][1]:.0f}'
    links = (f'<g fill="none" stroke-linecap="round" stroke-linejoin="round">'
             f'<path d="{seg("manchester","sheffield")}" stroke="#2B2420" stroke-width="6"/><path d="{seg("manchester","sheffield")}" stroke="#C3913A" stroke-width="3"/>'
             f'<path d="{seg("manchester","birmingham")}" stroke="#2B2420" stroke-width="6"/><path d="{seg("manchester","birmingham")}" stroke="#C3913A" stroke-width="3"/>'
             f'<path d="{seg("birmingham","london")}" stroke="#2B2420" stroke-width="6"/><path d="{seg("birmingham","london")}" stroke="#C3913A" stroke-width="3"/>'
             f'<path d="{seg("liverpool","manchester")}" stroke="#2F4F6F" stroke-width="4.5"/></g>')
    rad = {'manchester': 14, 'liverpool': 11, 'sheffield': 11, 'birmingham': 12, 'london': 17}
    marks = ''
    for c, (x, y) in P.items():
        sel = c == 'manchester'
        marks += (f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{rad[c]}" fill="#F7F1E3" stroke="{"#2F4F6F" if sel else "#2B2420"}" stroke-width="{4 if sel else 2.5}"/>')
        if sel: marks += f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{rad[c]+8}" fill="none" stroke="#2F4F6F" stroke-width="2" stroke-dasharray="2 5"/>'
    mapsvg = f'''<svg class="box" style="left:0;top:0" width="1920" height="1080" viewBox="0 0 1920 1080">
<rect width="1920" height="1080" fill="#B7C6C4"/>
<g transform="translate({tx:.1f} {ty:.1f}) scale({S})"><image href="../map/britain.svg" x="0" y="0" width="1600" height="2000"/></g>
{links}{marks}
<path d="M{P['manchester'][0]:.0f} {P['manchester'][1]-18:.0f}V{P['manchester'][1]-50:.0f}L{P['manchester'][0]+20:.0f} {P['manchester'][1]-43:.0f}L{P['manchester'][0]:.0f} {P['manchester'][1]-36:.0f}Z" fill="#8E2F3A" stroke="#2B2420" stroke-width="1.5" stroke-linejoin="round"/>
</svg>'''
    def lab(c, name, size, dx, dy):
        return f'<div class="label" style="left:{P[c][0]+dx:.0f}px;top:{P[c][1]+dy:.0f}px;font-size:{size}px">{name}</div>'
    labels = (lab('manchester', 'Manchester', 26, 24, -34) + lab('liverpool', 'Liverpool', 22, -150, 10) + lab('sheffield', 'Sheffield', 22, -34, 18) +
              lab('birmingham', 'Birmingham', 24, 20, -12) + lab('london', 'London', 28, 28, -16))
    tags = (f'<div class="tag" style="left:{P["manchester"][0]+24:.0f}px;top:{P["manchester"][1]+6:.0f}px">£12.4k</div>'
            f'<div class="tag" style="left:{P["liverpool"][0]-56:.0f}px;top:{P["liverpool"][1]+38:.0f}px">£850</div>')

    # right sheet: 5 key goods
    rng = random.Random(11)
    key = [('grain', 2160 + 90, +3), ('coal', 455, -5), ('pig_iron', 5760 + 310, +5), ('hardware', 700 + 62, +9), ('cutlery', 960 - 70, -7)]
    gmap = {g[0]: g for g in GOODS}
    rows = ''
    for gid, price, dl in key:
        g = gmap[gid]; hov = gid == 'grain'
        cls = 'loss' if dl > 0 else 'profit'  # dear = vermilion text, cheap = green text
        arr = 'trend_up' if dl > 0 else 'trend_down'
        rows += (f'<div class="row{" hov" if hov else ""}"><img class="gi" src="../goods/png/64/{gid}.png"><div class="gn">{g[1]}<span class="ital" style="display:block;font-size:15px;line-height:1.1">per {g[3]}</span></div>'
                 f'<div class="n pr">{dec(price)}</div><div class="n dl {cls}"><img src="png/icons/24/{arr}.png" width="18">{"+" if dl>0 else "−"}{abs(dl)}%</div></div>')
    sheet = f'''<div class="box sheet" id="sheet" style="left:1456px;top:92px;width:440px">
 <div class="title" style="font-size:26px;margin:14px 0 0 12px">Manchester</div>
 <div class="ital" style="margin:0 0 12px 12px">Great town &middot; Lancashire &middot; 27,000 souls</div>
 <div class="tabs"><div class="tab act">Market</div><div class="tab">Industry</div><div class="tab">Routes</div></div>
 <div class="pbody" style="padding:12px 0 0">
  <div class="caps" style="margin:6px 12px 6px">Goods in demand</div>
  {rows}
  <div class="ital" style="margin:16px 12px 0">Wheat stands dear; barges are bringing more from Liverpool.</div>
  <div style="margin:20px 12px 8px"><div class="btn pri" style="width:100%;justify-content:center;height:52px">Open price ledger</div></div>
 </div></div>'''
    # tooltip (hover on Wheat row)
    hist = sd(2160 + 90)
    trend = [4120, 4180, 4150, 4210, 4260, 4230, 4300, 4350, 4320, 4400, 4380, 4440, 4500]
    tip = f'''<div class="box tip" style="left:1040px;top:232px;width:392px">
 <div style="display:flex;align-items:center;gap:12px"><img src="../goods/png/64/grain.png" width="40"><div><div style="font:700 18px Caslon">Wheat &middot; Manchester</div><div class="n" style="font-size:28px;line-height:1.1">{dec(2250)} <span class="ital" style="font:italic 400 17px Caslon">per quarter</span></div></div></div>
 <div class="trow"><span class="caps">National mean</span><span class="n">{dec(2180)}</span><span class="n loss">+3%</span></div>
 <div class="trow"><span class="caps">Cheapest</span><span class="n">{dec(2030)}</span><span class="ital" style="font-size:15px">Liverpool</span></div>
 <div class="trow"><span class="caps">Carriage in</span><span class="n">{dec(65)}</span><span class="ital" style="font-size:15px">by barge</span></div>
 <div class="caps" style="margin-top:12px">Last 12 months</div>{spark(trend, 352, 56)}
 <div class="ital" style="margin-top:10px;border-top:1px solid #C9B892;padding-top:8px">In the money of the day: {hist} the quarter.</div>
 <div class="notch"></div></div>'''
    alert = f'<div class="box alert" style="left:32px;top:96px;width:432px"><img src="png/icons/48/alert.png"><span><b>Barge delayed</b> at Barton lock</span><span class="ts">2 days</span></div>'
    trend2 = spark([20, 24, 22, 30, 28, 36, 34, 44], 120, 28, '#3A6A5D', sw=2)
    drawer = f'''<div class="box sheet" style="left:24px;top:1000px;width:1872px;height:68px;border-width:12px"><div style="display:flex;align-items:center;gap:24px;height:44px;margin-top:-6px;padding:0 4px">
 <img src="png/icons/48/ledger.png" width="28"><span class="title" style="font-size:20px">Price-Current</span>
 <img src="png/icons/24/back.png" width="22" style="transform:rotate(90deg);opacity:.7"><div class="sep"></div>
 <span class="caps">Cash this month</span>{trend2}<span class="n profit">+{dec(L(5813))}</span><div class="sep"></div>
 <img src="png/icons/24/barge.png" width="24"><span>40 yards of cotton cloth sold at Liverpool</span><span class="caps" style="margin-left:auto">Latest dispatch</span></div></div>'''
    zoom = '''<div class="box" style="left:32px;top:836px;display:flex;flex-direction:column;gap:6px"><div class="b" style="width:48px;height:48px"><img src="png/icons/48/plus.png"></div><div class="b" style="width:48px;height:48px"><img src="png/icons/48/minus.png"></div></div>
<div class="box caps" style="left:92px;top:848px;line-height:1.2">Layer<br><span style="font:700 20px Caslon;text-transform:none;letter-spacing:.02em;color:#2B2420">Britain</span></div>'''
    css = '''
.row{display:flex;align-items:center;gap:14px;height:68px;padding:0 12px;border-bottom:1px solid #C9B892;font-size:20px}
.row .gi{width:40px;height:40px}.row .gn{flex:1;line-height:1.15}
.row .pr{font-size:21px;width:92px;text-align:right}.row .dl{width:82px;display:flex;justify-content:flex-end;align-items:center;gap:4px;font-size:18px}
.row.hov{background:#F7F1E3;box-shadow:inset 3px 0 #2F4F6F}
.tip{background:#F7F1E3;border:1px solid #2B2420;padding:16px 20px 14px;outline:1px solid #C9B892;outline-offset:-5px}
.tip .trow{display:flex;align-items:baseline;gap:12px;margin-top:8px}.tip .trow .caps{width:130px}.tip .trow .n{font-size:18px}
.notch{position:absolute;right:-8px;top:74px;width:14px;height:14px;background:#F7F1E3;border-top:1px solid #2B2420;border-right:1px solid #2B2420;transform:rotate(45deg)}
'''
    body = (mapsvg + labels + tags + zoom + topbar() + alert + sheet + tip + drawer +
            '<div class="mock" style="left:32px;top:962px">Mock &mdash; placeholder numbers &mdash; not game data</div>')
    return page('IR Guild HUD mock v2 (placeholder numbers)', body, css)


# =====================================================================================================
# 2. Ledger screen
# =====================================================================================================
HEAT = ['#4F8A7B', '#A9C0A6', '#EFE6D2', '#E0B79C', '#B5432F']
HTXT = ['#F7F1E3', '#2B2420', '#2B2420', '#2B2420', '#F7F1E3']


def ledger():
    cities = ['Manchester', 'Liverpool', 'Birmingham', 'Sheffield', 'London']
    rnd = random.Random(5)
    # deviation per city per good (steps 0..4), plausible: coal cheap in Sheffield, etc.
    rows = ''
    for i, (gid, name, cat, unit, base) in enumerate(GOODS):
        cells = ''
        for j, c in enumerate(cities):
            step = rnd.choice([1, 2, 2, 2, 3, 3, 0, 4, 2]) if (j or i) else 3
            mult = [0.86, 0.94, 1.0, 1.08, 1.2][step]
            price = int(base * mult) if base > 100 else base + (step - 2) * 6 if base > 48 else base + (step - 2) * 6
            if gid == 'grain' and j == 0: price = 2250
            sel = (gid == 'grain' and j == 0)
            cells += f'<td class="n h{" cur" if sel else ""}" style="background:{HEAT[step]};color:{HTXT[step]}">{dec(price)}</td>'
        rows += (f'<tr{" class=hl" if gid=="grain" else ""}><td class="gn"><img src="../goods/png/64/{gid}.png" width="30">'
                 f'<span>{name}<i>per {unit}</i></span></td>{cells}</tr>')
    th = ''.join(f'<th>{c}</th>' for c in cities)
    chips = ''.join(f'<span class="chip{" on" if k==0 else ""}">{t}</span>' for k, t in enumerate(['All goods', 'Food', 'Raw materials', 'Intermediate', 'Consumer']))
    # graph: 5 cities, 3 years, wheat
    W, H = 760, 430
    lx, rx, ty, by = 70, W - 20, 20, H - 40
    rnd2 = random.Random(9)
    series = {}
    base = 2160
    for j, c in enumerate(cities):
        v = base * [1.04, 0.94, 1.08, 1.0, 1.16][j]; ys = []
        for t in range(37):
            v += (base * [1.04, 0.94, 1.08, 1.0, 1.16][j] - v) * .1 + rnd2.randint(-70, 70) + (45 if 12 < t < 26 else 0)
            ys.append(v)
        series[c] = ys
    lo = 1800; hi = 2800
    def px(t, v): return lx + (rx - lx) * t / 36, ty + (by - ty) * (1 - (v - lo) / (hi - lo))
    cols = ['#8E2F3A', '#2F4F6F', '#7A5434', '#6F7F3F', '#2B2420']; dash = ['', '9 5', '2 5', '14 4 2 4', '']
    grid = ''
    for v in (1920, 2160, 2400, 2640):
        y = px(0, v)[1]
        grid += f'<line x1="{lx}" x2="{rx}" y1="{y:.1f}" y2="{y:.1f}" stroke="#8C7E6E" stroke-width=".7" stroke-dasharray="3 4"/><text x="{lx-10}" y="{y+5:.1f}" text-anchor="end">{dec(v)}</text>'
    for t, l in ((0, '1769'), (12, 'Lady Day 1770'), (24, 'Lady Day 1771'), (36, '1772')):
        x = px(t, lo)[0]; grid += f'<text x="{x:.1f}" y="{H-12}" text-anchor="{"start" if t==0 else "middle" if t<36 else "end"}">{l}</text>'
    lines = ''
    for j, c in enumerate(cities):
        pts = ' '.join(f'{px(t, v)[0]:.1f},{px(t, v)[1]:.1f}' for t, v in enumerate(series[c]))
        lines += f'<polyline points="{pts}" fill="none" stroke="{cols[j]}" stroke-width="{3 if j==0 else 2}" stroke-linejoin="round" stroke-linecap="round" stroke-dasharray="{dash[j]}"/>'
    ex, ey = px(36, series['Manchester'][-1])
    lines += f'<circle cx="{ex:.1f}" cy="{ey:.1f}" r="5.5" fill="#8E2F3A" stroke="#2B2420" stroke-width="1.5"/>'
    legend = ''.join(f'<span style="display:inline-flex;align-items:center;gap:8px;margin-right:22px"><svg width="34" height="10"><line x1="1" x2="33" y1="5" y2="5" stroke="{cols[j]}" stroke-width="3" stroke-dasharray="{dash[j]}"/></svg>{c}</span>' for j, c in enumerate(cities))
    leg = ''.join(f'<span style="display:inline-flex;align-items:center;gap:6px;margin-right:16px"><i style="width:28px;height:14px;background:{HEAT[k]};border:1px solid #8C7E6E;display:inline-block"></i><span class="caps">{t}</span></span>'
                  for k, t in enumerate(['Cheap', '', 'Mean', '', 'Dear']))
    css = '''
body{background:#7A5434}
#desk{position:absolute;inset:0;background:#7A5434}
#desk:before{content:"";position:absolute;inset:0;background:repeating-linear-gradient(0deg,transparent 0 22px,#6C4A2E 22px 23px)}
.book{position:absolute;left:40px;top:88px;width:1840px;height:956px;background:#4A4440;border:2px solid #2B2420;padding:14px}
.page{position:absolute;top:14px;height:926px;background:#EFE6D2;border:1px solid #C9B892;padding:36px 44px}
.page.l{left:14px;width:894px}.page.r{left:932px;width:894px}
.page:after{content:"";position:absolute;inset:10px;border:1px solid #C9B892;pointer-events:none}
.spine{position:absolute;left:908px;top:14px;width:24px;height:926px;background:#E2D5B8;border-left:1px solid #8C7E6E;border-right:1px solid #8C7E6E}
.spine:after{content:"";position:absolute;left:11px;top:0;bottom:0;border-left:1px dashed #8C7E6E}
h1{font:400 44px "CaslonDisplay",Caslon;letter-spacing:.02em;line-height:1.1}
.chip{display:inline-block;padding:6px 16px;border:1px solid #5A4E44;background:#F7F1E3;font:400 17px Caslon;margin:0 8px 8px 0;border-radius:2px}
.chip.on{background:#2B2420;color:#F7F1E3}
table{border-collapse:collapse;width:100%}
thead th{background:#E2D5B8;font:500 13px Franklin;letter-spacing:.07em;text-transform:uppercase;text-align:right;height:40px;padding:0 10px;border-bottom:2px solid #2B2420}
thead th:first-child{text-align:left}
td{height:60px;padding:0 10px;border-bottom:1px solid #C9B892;background:#F7F1E3;font-size:18px}
td.n{text-align:right}
td.h{border-left:2px solid #EFE6D2;border-bottom:2px solid #EFE6D2}
td.cur{outline:3px solid #2B2420;outline-offset:-3px}
td.gn{display:flex;align-items:center;gap:12px;height:60px;border-bottom:1px solid #C9B892}td.gn span{line-height:1.1;font-size:19px}td.gn i{display:block;font-size:14px;color:#5A4E44}
tr.hl td.gn{box-shadow:inset 3px 0 #2F4F6F}
.tools{display:flex;align-items:center;gap:16px}
svg text{font:500 14px Franklin;fill:#5A4E44}
.sel{display:flex;gap:36px;margin-top:20px}.sel div{line-height:1.2}.sel .big{font-size:30px;display:block}
'''
    body = f'''<div id="desk"></div>
{topbar(date="Lady Day 1771")}
<div class="box" style="left:40px;top:76px"></div>
<div class="book"><div class="page l">
 <div style="display:flex;align-items:flex-start"><div><h1>Price-Current</h1><div class="ital" style="margin-top:2px">Prices at market, Lady Day 1771, in pounds</div></div>
 <div class="btn" style="margin-left:auto"><img src="png/icons/24/back.png" width="22" style="width:22px">Back to map</div></div>
 <img src="png/divider_rule@2x.png" width="180" style="display:block;margin:14px auto 14px">
 <div class="tools"><img src="png/icons/24/filter.png" width="24"><div>{chips}</div></div>
 <table><thead><tr><th>Good</th>{th}</tr></thead><tbody>{rows}</tbody></table>
 <div style="margin-top:20px;display:flex;align-items:center;justify-content:space-between"><div>{leg}</div><span class="ital" style="font-size:16px">Shading: distance from the national mean</span></div>
</div><div class="spine"></div><div class="page r">
 <div class="caps" style="margin-top:4px">Selected</div>
 <h1 style="font-size:40px">Wheat <span class="ital" style="font-size:22px">per quarter</span></h1>
 <div class="sel"><div><span class="caps">Manchester</span><span class="n big">{dec(2250)}</span></div><div><span class="caps">National mean</span><span class="n big">{dec(2180)}</span></div><div><span class="caps">vs mean</span><span class="n big loss">+3%</span></div></div>
 <div class="ital" style="margin-top:6px;font-size:17px">In the old reckoning: {sd(2250)} the quarter.</div>
 <img src="png/divider_rule@2x.png" width="180" style="display:block;margin:18px auto 14px">
 <div class="well" style="width:100%;padding:0;height:452px"><svg width="100%" height="440" viewBox="0 0 {W} {H}" preserveAspectRatio="none" style="display:block">{grid}{lines}</svg></div>
 <div style="margin-top:16px;font-size:17px">{legend}</div>
 <div style="margin-top:22px;display:flex;gap:16px"><div class="btn pri">Plan a shipment</div><div class="btn"><img src="png/icons/24/pin.png">Pin this good</div></div>
</div></div>
<div class="mock" style="left:40px;top:1054px;color:#EFE6D2">Mock &mdash; placeholder numbers &mdash; not game data</div>'''
    return page('IR Guild ledger screen mock v2', body, css)


# =====================================================================================================
# 3. City view (L1)
# =====================================================================================================
def cityview():
    plan = os.path.join(A, 'city/manchester/plan.svg')
    have = os.path.exists(plan)
    if have:
        planel = '<rect width="1920" height="1080" fill="#B7C6C4"/><image href="../city/manchester/plan.svg" x="8" y="76" width="1440" height="960"/><rect x="8" y="76" width="1440" height="960" fill="none" stroke="#2B2420" stroke-width="2"/>'
    else:
        planel = ('<rect x="0" y="0" width="1920" height="1080" fill="#B7C6C4"/><rect x="24" y="76" width="1408" height="920" fill="#EFE6D2" stroke="#2B2420" stroke-width="2"/><rect x="36" y="88" width="1384" height="896" fill="none" stroke="#8C7E6E" stroke-width="1"/><text x="728" y="300" text-anchor="middle" font-family="Caslon" font-size="44" font-style="italic" fill="#8C7E6E">town plan</text>')
    b = [('water_mill', 'Water mill', 'Powered by the Irwell; cheap to run', 18000),
         ('spinning_mill', 'Spinning mill', 'Turns raw cotton into yarn', 31200),
         ('weaving_shed', 'Weaving shed', 'Turns yarn into cloth', 24000),
         ('warehouse', 'Warehouse', 'Stores goods; saves carriage', 9600),
         ('hardware_workshop', 'Hardware shop', 'Buckles, buttons and nails', 12480)]
    rows = ''
    for k, (i, n, d, c) in enumerate(b):
        rows += (f'<div class="brow{" hov" if k==0 else ""}"><img src="../buildings/png/128/{i}.png"><div class="bt"><b>{n}</b><span class="ital" style="display:block;font-size:16px;line-height:1.2">{d}</span></div>'
                 f'<div class="n bc">{dec(c*960//100*100//100 if False else c*960//1000)}</div></div>')
    # costs: c is hundredths-of-pound*... recompute plainly
    rows = ''
    costs = [420 * 4, 640 * 4, 520 * 4, 190 * 4, 260 * 4]
    costs = [L(x * 100) for x in (1150, 1480, 1260, 620, 840)]
    for k, (i, n, d, _) in enumerate(b):
        rows += (f'<div class="brow{" hov" if k==0 else ""}"><img src="../buildings/png/128/{i}.png"><div class="bt"><b>{n}</b><span class="ital" style="display:block;font-size:16px;line-height:1.2">{d}</span></div>'
                 f'<div class="n bc">{dec(costs[k])}</div></div>')
    css = '''
.brow{display:flex;align-items:center;gap:14px;height:92px;padding:0 12px;border-bottom:1px solid #C9B892}
.brow img{width:88px;height:66px;object-fit:contain}.brow .bt{flex:1;line-height:1.2}.brow b{font-weight:700;font-size:19px}
.brow .bc{font-size:20px}.brow.hov{background:#F7F1E3;box-shadow:inset 3px 0 #2F4F6F}
.crumb{display:flex;align-items:center;gap:12px;font:400 22px Caslon;background:#EFE6D2;border:1px solid #2B2420;padding:0 18px 0 8px;height:52px;outline:1px solid #C9B892;outline-offset:-5px}
.crumb .up{display:flex;align-items:center;gap:8px;font-size:18px;color:#2B2420}
.crumb .sepr{color:#8C7E6E}
.tip{background:#F7F1E3;border:1px solid #2B2420;padding:14px 18px;outline:1px solid #C9B892;outline-offset:-5px}
'''
    cx, cy = 640, 560
    PS = 0.6; PX, PY = 8, 76
    poly = [(413,893),(577,893),(577,957),(413,957)] if have else None
    if have:
        pts = ' '.join(f'{PX+x*PS:.1f},{PY+y*PS:.1f}' for x, y in poly)
        cx, cy = PX + 495 * PS, PY + 925 * PS
        overlay = f'<polygon points="{pts}" fill="#F7F1E3" fill-opacity=".45" stroke="#2F4F6F" stroke-width="3" stroke-dasharray="9 6" stroke-linejoin="round"/>'
    else: overlay = (f'<path d="M{cx-70} {cy-36}L{cx+62} {cy-44}L{cx+74} {cy+38}L{cx-60} {cy+46}Z" fill="#DCD0AC" fill-opacity=".35" stroke="#2F4F6F" stroke-width="3" stroke-dasharray="9 6" stroke-linejoin="round"/>')
    body = f'''<svg class="box" style="left:0;top:0" width="1920" height="1080" viewBox="0 0 1920 1080"><rect width="1920" height="1080" fill="#B7C6C4"/>{planel}{overlay}</svg>
{topbar(date="Lady Day 1771")}
<div class="box crumb" style="left:32px;top:92px"><span class="up"><img src="png/icons/24/back.png" width="22">Zoom out</span><span class="sepr">|</span><span style="color:#5A4E44">Britain</span><span class="sepr">&rsaquo;</span><b style="font-weight:700">Manchester</b></div>
<div class="box" style="left:20px;top:812px;width:176px;height:136px;background:#EFE6D2;border:1px solid #2B2420"></div><div class="box" style="left:32px;top:824px;z-index:3;display:flex;flex-direction:column;gap:6px"><div class="b" style="width:48px;height:48px"><img src="png/icons/48/plus.png"></div><div class="b" style="width:48px;height:48px"><img src="png/icons/48/minus.png"></div></div>
<div class="box caps" style="left:92px;top:838px;line-height:1.2;z-index:3">Layer<br><span style="font:700 20px Caslon;text-transform:none;letter-spacing:.02em;color:#2B2420">City</span></div>
<div class="box tip" style="left:{cx+96}px;top:{cy-74}px;width:340px">
 <div style="font:700 18px Caslon">Vacant plot &middot; Irwell bank</div>
 <div class="n" style="font-size:26px;line-height:1.2;margin-top:2px">{dec(L(42000))}</div>
 <div class="ital" style="margin-top:2px">Suits a water-powered mill.</div></div>
<div class="box sheet" style="left:1456px;top:92px;width:440px">
 <div class="title" style="font-size:26px;margin:14px 0 0 12px">Build</div>
 <div class="ital" style="margin:0 0 12px 12px">Vacant plot &middot; Irwell bank</div>
 <div class="pbody" style="padding-top:4px">{rows}
  <div style="margin:20px 12px 8px"><div class="btn pri" style="width:100%;justify-content:center;height:52px">Place Water mill</div></div></div></div>
<div class="mock" style="left:32px;top:962px">Mock &mdash; placeholder numbers &mdash; {"town plan from city/manchester/plan.svg" if have else "town plan placeholder"}</div>'''
    return page('IR Guild city view mock v2', body, css), have


if __name__ == '__main__':
    open(os.path.join(R, '_mock_hud.html'), 'w').write(hud())
    open(os.path.join(R, '_mock_ledger_screen.html'), 'w').write(ledger())
    html, have = cityview()
    open(os.path.join(R, '_mock_city_view.html'), 'w').write(html)
    print('mocks written; plan.svg present:', have)
