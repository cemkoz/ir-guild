import os,random
R='/home/user/ir-guild/client/assets/ui'
def money(f):
    neg=f<0;a=abs(f);p,a=divmod(a,960);s,a=divmod(a,48);d,fr=divmod(a,4)
    g='¼½¾'[fr-1] if fr else ''
    out=(f'£{p:,}'+(f' {s}s' if s or d or fr else '')+(f' {d}{g}d' if d or fr else '')) if p else ((f'{s}s' if s else '')+((' ' if s else '')+f'{d}{g}d' if d or fr else '')) or '0d'
    return ('−' if neg else '')+out
def parts(f):
    p,a=divmod(f,960);s,a=divmod(a,48);d,fr=divmod(a,4)
    return p,s,d,('¼½¾'[fr-1] if fr else '')
def compact(f):
    p,a=divmod(f,960);s,a=divmod(a,48);d,_=divmod(a,4)
    sd=f'{s or "-"}/{d or "-"}'
    return (f'£{p:,}'+(f' {sd}' if s or d else '')) if p else sd
goods=[('Grain','food',2*960+14*48+2*4+1,-3),('Coal','raw',14*48+4,5),('Iron ore','raw',1*960+6*48+3*4,2),('Pig iron','int',5*960+2*48+8*4+2,-1),('Hardware','con',9*960+11*48+4,4),('Cutlery','con',12*960+3*48+9*4,-6),('Raw cotton','raw',2*960+3*48+6*4+3,8),('Cotton yarn','int',4*960+16*48+1*4,-2),('Cotton cloth','con',7*960+4*48+10*4+2,1)]
cats={'food':('#6F7F3F','circle'),'raw':('#7A5434','oct'),'int':('#2F4F6F','ring'),'con':('#8E2F3A','bead')}
def glyph(c):
    col,sh=cats[c]
    s={'circle':f'<circle cx="8" cy="8" r="5.5" fill="{col}"/>','oct':f'<path d="M5 2.5h6l2.5 2.5v6L11 13.5H5L2.5 11V5Z" fill="{col}"/>','ring':f'<circle cx="8" cy="8" r="6" fill="{col}"/><circle cx="8" cy="8" r="3" fill="#EFE6D2" stroke="#2B2420" stroke-width=".6"/>','bead':f'<circle cx="8" cy="8" r="4.5" fill="{col}"/>'+''.join(f'<circle cx="{8+6.3*__import__("math").cos(i*.785):.2f}" cy="{8+6.3*__import__("math").sin(i*.785):.2f}" r="1.1" fill="{col}"/>' for i in range(8))}[sh]
    return f'<svg width="16" height="16" viewBox="0 0 16 16">{s}</svg>'
rows=''
for i,(n,c,f,dl) in enumerate(goods):
    p,s,d,g=parts(f)
    cls='profit' if dl<0 else 'loss'
    arrow='trend_down' if dl<0 else 'trend_up'
    rows+=f'<tr class="{"z" if i%2 else ""}"><td class="gn">{glyph(c)}<span>{n}</span></td><td class="n">£{p}</td><td class="n">{s}s</td><td class="n">{d}{g}d</td><td class="n {cls}">{"+" if dl>0 else "−"}{abs(dl)}%</td><td class="ic"><img src="png/icons/24/{arrow}.png" width=16></td></tr>'
cities=['Manchester','Liverpool','Birmingham','Sheffield','London']
rnd=random.Random(7)
heat=['#4F8A7B','#A9C0A6','#EFE6D2','#E0B79C','#B5432F']
htxt=['#F7F1E3','#2B2420','#2B2420','#2B2420','#F7F1E3']
drows=''
for i,(n,c,f,dl) in enumerate(goods):
    cells=''
    for j,ct in enumerate(cities):
        dv=rnd.choice([0,1,1,2,2,2,3,3,4]) if j else 2
        pf=int(f*(1+(dv-2)*.12))
        cells+=f'<td class="n h" style="background:{heat[dv]};color:{htxt[dv]}">{compact(pf)}</td>'
    drows+=f'<tr><td class="gn">{glyph(c)}<span>{n}</span></td>{cells}</tr>'
dh=''.join(f'<th>{c}</th>' for c in cities)
# graph
ys=[70,66,68,60,57,59,52,48,53,47,44,46,40,38,41,36]
pts=' '.join(f'{40+i*22.4:.1f},{y+18}' for i,y in enumerate(ys))
pts2=' '.join(f'{40+i*22.4:.1f},{y+34+(i%3)*2-(i//3)}' for i,y in enumerate(ys))
grid=''.join(f'<line x1="40" x2="376" y1="{y}" y2="{y}" stroke="#8C7E6E" stroke-width=".5" stroke-dasharray="3 3"/><text x="34" y="{y+4}" text-anchor="end">{l}</text>' for y,l in ((24,'£9'),(54,'£8'),(84,'£7'),(114,'£6')))
months=''.join(f'<text x="{40+i*67.2:.1f}" y="140" text-anchor="middle">{m}</text>' for i,m in enumerate(['1769','LADY D.','MIDS.','1770','LADY D.']))
html=f'''<!doctype html><html><head><meta charset="utf-8"><title>IR Guild HUD mock (placeholder numbers)</title><style>
@font-face{{font-family:"Caslon";src:url(../fonts/LibreCaslonText-Variable.ttf);font-weight:400 700}}
@font-face{{font-family:"Caslon";font-style:italic;src:url(../fonts/LibreCaslonText-Italic-Variable.ttf);font-weight:400 700}}
@font-face{{font-family:"CaslonDisplay";src:url(../fonts/LibreCaslonDisplay-Regular.ttf)}}
@font-face{{font-family:"Franklin";src:url(../fonts/LibreFranklin-Variable.ttf);font-weight:100 900}}
*{{box-sizing:border-box;margin:0;padding:0}}
html{{height:1080px;overflow:hidden}}body{{width:1920px;height:1080px;overflow:hidden;position:relative;background:#B7C6C4;font:400 16px/1.35 Caslon,serif;color:#2B2420}}
.num,.n,th,.caps{{font-family:Franklin,sans-serif;font-weight:500;font-feature-settings:"tnum" 1}}
#map{{position:absolute;inset:0}}
.box{{position:absolute}}
.sheet{{border:12px solid;border-image:url(png/panel_sheet@2x.png) 24 fill/12px}}
.well{{border:6px solid;border-image:url(png/panel_well@2x.png) 12 fill/6px}}
#top{{left:0;top:0;width:1920px;height:48px;background:#EFE6D2;border-bottom:1px solid #C9B892;display:flex;align-items:center;padding:0 16px;gap:24px;box-shadow:none}}
#top:after{{content:"";position:absolute;left:0;right:0;bottom:-4px;height:2px;border-top:1px solid #8C7E6E}}
.crest{{display:flex;align-items:center;gap:10px}}
.fam{{font:700 19px Caslon;letter-spacing:.04em;font-variant-caps:small-caps}}
.sep{{width:1px;height:28px;background:#C9B892}}
.stat{{display:flex;align-items:center;gap:8px;font-size:16px}}
.stat .lbl{{font-size:11px;letter-spacing:.06em;color:#5A4E44}}
.cash{{font-size:18px}}
.gilt{{color:#2B2420}}
.date{{font:400 18px Caslon}}
.spd{{display:flex;gap:4px;align-items:center}}
.spd .b{{width:30px;height:30px;border:6px solid;border-image:url(png/button_normal@2x.png) 12 fill/6px;display:flex;align-items:center;justify-content:center;padding:0}}
.spd .b img{{width:20px}}
.spd .on{{border-image-source:url(png/button_pressed@2x.png)}}
.spacer{{flex:1}}
.btn{{display:inline-flex;align-items:center;gap:6px;padding:4px 12px;border:6px solid;border-image:url(png/button_normal@2x.png) 12 fill/6px;font:400 15px Caslon;height:36px;margin:-2px 0}}
.btn.pri{{border-image-source:url(png/button_primary_normal@2x.png);color:#F7F1E3}}
.btn img{{width:18px}}
.badge{{background:#B5432F;color:#F7F1E3;font:500 11px Franklin;border-radius:8px;padding:0 6px;margin-left:2px}}
/* sheet */
#sheet{{left:1504px;top:60px;width:408px;height:776px;padding:8px 8px 8px}}
#sheet h1{{font:700 20px Caslon;letter-spacing:.04em;font-variant-caps:small-caps;margin-top:12px;padding:0 8px}}
#sheet .sub{{font:italic 400 15px Caslon;color:#5A4E44;padding:0 8px 6px}}
.tabs{{display:flex;gap:2px;margin:4px 0 0;padding-left:4px;position:relative;z-index:2}}
.tab{{width:104px;height:34px;border:8px solid;border-bottom:0;border-image:url(png/tab_inactive@2x.png) 16 16 0 16 fill/8px 8px 0 8px;text-align:center;font:700 14px/18px Caslon;color:#5A4E44;padding-top:3px;margin-top:2px;height:32px}}
.tab.act{{border-image-source:url(png/tab_active@2x.png);color:#2B2420;height:35px;margin-top:0;margin-bottom:-1px;margin-top:-1px}}
.body{{border-top:1px solid #5A4E44;padding:12px 4px 0;height:610px;position:relative;z-index:1}}
.kpis{{display:flex;gap:0;margin-bottom:10px}}
.kpi{{flex:1;padding:0 8px;border-left:1px solid #C9B892}}.kpi:first-child{{border-left:0;padding-left:4px}}
.kpi .caps{{font-size:11px;letter-spacing:.06em;color:#5A4E44;text-transform:uppercase;display:block}}
.kpi .v{{font:500 18px Franklin;font-feature-settings:"tnum" 1}}
table{{border-collapse:collapse;width:100%}}
thead th{{background:#E2D5B8;font-size:11px;letter-spacing:.06em;text-transform:uppercase;text-align:right;white-space:nowrap;padding:0 8px;height:26px;border-bottom:1.5px solid #2B2420;color:#2B2420}}
thead th:first-child{{text-align:left}}
td{{height:24px;padding:0 8px;border-bottom:1px solid #C9B892;background:#EFE6D2;font-size:14px}}
tr.z td{{background:#F7F1E3}}
td.n{{text-align:right;font-size:14px}}
td.ic{{width:26px;padding:0 4px 0 0;text-align:center}} td.ic img{{vertical-align:middle}}
td.gn{{font:400 15px Caslon;white-space:nowrap}} td.gn svg{{vertical-align:-3px;margin-right:8px}}
.profit{{color:#3A6A5D}}.loss{{color:#9E3826}}
.lw td:nth-child(2),.lw td:nth-child(3){{border-right:1px dotted #C9B892}}
.note{{font:italic 400 15px Caslon;color:#5A4E44;margin-top:10px;padding:0 4px}}
.rule{{display:block;margin:12px auto 6px}}
.alert{{height:48px;display:flex;align-items:center;gap:10px;padding:0 12px 0 14px;border:8px solid;border-image:url(png/alert_bar_loss@2x.png) 16 fill/8px;font-size:15px;position:relative}}
.alert img{{width:20px}}.alert .ts{{margin-left:auto;font:500 11px Franklin;letter-spacing:.06em;color:#5A4E44}}
.alert b{{font-weight:700}}
/* drawer */
#drawer{{left:8px;top:848px;width:1904px;height:224px;padding:0}}
#drawer .in{{display:flex;gap:16px;height:200px;overflow:hidden;padding:6px 4px 0}}
.dhead{{font:700 15px Caslon;letter-spacing:.04em;font-variant-caps:small-caps;margin-bottom:4px;display:flex;align-items:center;gap:8px}}
.dhead img{{width:18px}}
.col{{display:flex;flex-direction:column}}
#pc table td,#pc table th{{height:16px;font-size:12px;padding:0 6px;line-height:15px}} #pc td.gn{{font-size:12.5px}} #pc td.gn svg{{width:12px;height:12px;vertical-align:-2px;margin-right:6px}} #pc thead th{{height:18px;font-size:10.5px}}
td.h{{border-bottom:1px solid #EFE6D2;border-left:1px solid #EFE6D2}}
.legend{{display:flex;align-items:center;gap:4px;font:500 10.5px Franklin;letter-spacing:.06em;color:#5A4E44;margin-top:4px}}.legend i{{width:22px;height:8px;display:inline-block;border:1px solid #8C7E6E}}
.ship{{font-size:13.5px}} .ship div{{display:flex;align-items:center;gap:8px;height:27px;border-bottom:1px solid #C9B892;white-space:nowrap}}
.ship img{{width:18px}} .ship .n{{margin-left:auto;font-size:12px}}
.label{{position:absolute;font:400 15px Caslon;letter-spacing:.12em;text-transform:uppercase;text-shadow:-3px 0 #EFE6D2,3px 0 #EFE6D2,0 -3px #EFE6D2,0 3px #EFE6D2,-2px -2px #EFE6D2,2px 2px #EFE6D2,-2px 2px #EFE6D2,2px -2px #EFE6D2;color:#2B2420;white-space:nowrap}}
.mock{{position:absolute;left:16px;top:820px;font:500 11px Franklin;letter-spacing:.06em;color:#2F4F6F}}
</style></head><body>
<svg id="map" width="1920" height="1080" viewBox="0 0 1920 1080">
<rect width="1920" height="1080" fill="#B7C6C4"/>
<clipPath id="mc"><rect x="0" y="49" width="1496" height="797"/></clipPath><g clip-path="url(#mc)"><g transform="translate(-270 -1055) scale(1.15)">
<image href="../map/britain.svg" x="0" y="0" width="1600" height="2000"/>
<g fill="none" stroke-linecap="round" stroke-linejoin="round" transform="translate(0 0)">
<g stroke="#2B2420" stroke-width="3.6"><path d="M920 1300L994 1317"/><path d="M920 1300L849 1312"/><path d="M920 1300L953 1465L1123 1626"/></g>
<g stroke="#C3913A" stroke-width="2"><path d="M920 1300L994 1317"/><path d="M920 1300L953 1465L1123 1626"/></g>
<path d="M920 1300L849 1312" stroke="#2F4F6F" stroke-width="2.6"/>
<path d="M849 1312L953 1465" stroke="#2F4F6F" stroke-width="1.8" stroke-dasharray="9 6"/>
<path d="M994 1317L1123 1626" stroke="#2B2420" stroke-width="2.4" stroke-dasharray="1 8"/>
</g>
<g stroke="#2B2420" stroke-width="2" fill="#F7F1E3"><circle cx="920" cy="1300" r="10" stroke="#2F4F6F" stroke-width="3"/><circle cx="849" cy="1312" r="7.5"/><circle cx="994" cy="1317" r="7"/><circle cx="953" cy="1465" r="8"/><circle cx="1123" cy="1626" r="12"/></g>
<path d="M920 1290V1268L936 1273L920 1279Z" fill="#8E2F3A" stroke="#2B2420" stroke-width="1.2"/>
</g></g></svg>
<div class="label" style="left:800px;top:402px;font-size:19px">Manchester</div>
<div class="label" style="left:600px;top:470px;font-size:16px">Liverpool</div>
<div class="label" style="left:884px;top:468px;font-size:16px">Sheffield</div>
<div class="label" style="left:842px;top:620px;font-size:19px">Birmingham</div>
<div class="label" style="left:1040px;top:802px;font-size:23px">London</div>
<div class="mock">MOCK — PLACEHOLDER NUMBERS — NOT GAME DATA</div>

<div id="top" class="box">
 <div class="crest"><svg width="26" height="30" viewBox="0 0 26 30"><path d="M2 2H24V15C24 22 18 26 13 28C8 26 2 22 2 15Z" fill="#8E2F3A" stroke="#2B2420" stroke-width="1.5" stroke-linejoin="round"/><path d="M13 7L16 12L13 17L10 12Z" fill="#B08D3C" stroke="#2B2420" stroke-width=".9" stroke-linejoin="round"/><path d="M6 19Q13 16 20 19" fill="none" stroke="#EFE6D2" stroke-width="1"/></svg><div><div class="fam">House of Ashworth</div></div></div>
 <div class="sep"></div>
 <div class="stat"><img src="png/icons/48/money.png" width="24"><div><div class="lbl caps">TREASURY</div><div class="n cash" style="margin-top:-3px">{compact(1204*960+7*48+6*4)}</div></div></div>
 <div class="stat"><img src="png/icons/48/population.png" width="24"><div><div class="lbl caps">HOUSEHOLD</div><div class="n" style="margin-top:-3px;font-size:15px">7 · 2 heirs</div></div></div>
 <div class="spacer"></div>
 <div class="stat"><img src="png/icons/48/date.png" width="24"><span class="date">Lady Day 1771</span></div>
 <div class="spd"><div class="b"><img src="png/icons/48/pause.png"></div><div class="b on"><img src="png/icons/48/speed_1.png"></div><div class="b"><img src="png/icons/48/speed_2.png"></div><div class="b"><img src="png/icons/48/speed_3.png"></div></div>
 <div class="spacer"></div>
 <div class="btn"><img src="png/icons/48/ledger.png">Ledger</div><div class="btn"><img src="png/icons/48/newspaper.png">Gazette</div>
 <div class="btn"><img src="png/icons/48/alert.png">Dispatches<span class="badge">3</span></div>
 <div class="btn"><img src="png/icons/48/settings.png"></div>
</div>

<div id="sheet" class="box sheet">
 <h1>Manchester</h1>
 <div class="sub">Great town · Lancashire · pop. 27,000</div>
 <div class="tabs"><div class="tab act">Market</div><div class="tab">Industry</div><div class="tab">Routes</div></div>
 <div class="body">
  <div class="kpis"><div class="kpi"><span class="caps">Treasury here</span><span class="v">£312 4/-</span></div><div class="kpi"><span class="caps">Demand</span><span class="v profit">+4%</span></div><div class="kpi"><span class="caps">Wharfage</span><span class="v">2/6</span></div></div>
  <table><thead><tr><th>Good</th><th>£</th><th>s</th><th>d</th><th>vs mean</th><th></th></tr></thead><tbody class="lw">{rows}</tbody></table>
  <img class="rule" src="png/divider_rule@2x.png" width="160">
  <div class="note">Cotton cloth stands dear while yarn is cheap at the mills. Carriage from Liverpool by canal is quoted at 2s 3d the ton.</div>
  <div class="dhead" style="margin-top:14px;padding:0 4px">Recent trades</div><div class="ship" style="padding:0 4px"><div><img src="png/icons/48/barge.png"><span>Sold cotton cloth, 40 pieces</span><span class="n profit">+£58 2/6</span></div><div><img src="png/icons/48/wagon.png"><span>Bought coal, 14 tons</span><span class="n loss">−£9 16/-</span></div></div><div style="display:flex;gap:8px;margin-top:14px"><div class="btn pri"><img src="png/icons/48/ship.png" style="filter:invert(1)">Ship goods</div><div class="btn"><img src="png/icons/48/pin.png">Pin to ledger</div></div>
 </div>
</div>

<div id="drawer" class="box sheet"><div class="in">
 <div class="col" id="pc" style="width:700px"><div class="dhead"><img src="png/icons/48/ledger.png">Price-Current</div>
  <div style="overflow:hidden"><table><thead><tr><th>Good</th>{dh}</tr></thead><tbody>{drows}</tbody></table></div></div>
 <div class="col" style="width:420px"><div class="dhead"><img src="png/icons/48/wagon.png">Shipments</div>
  <div class="ship"><div><img src="png/icons/48/wagon.png"><span>Coal · Sheffield → Manchester</span><span class="n">14 t</span></div><div><img src="png/icons/48/barge.png"><span>Raw cotton · Liverpool → Manchester</span><span class="n">30 bales</span></div><div><img src="png/icons/48/ship.png"><span>Hardware · London → Liverpool</span><span class="n">8 casks</span></div><div><img src="png/icons/48/wagon.png"><span>Grain · Leeds → Manchester</span><span class="n">22 qr</span></div></div>
  <div class="alert" style="margin-top:6px;height:40px;font-size:14px;border-image-source:url(png/alert_bar_warning@2x.png)"><img src="png/icons/48/alert.png"><span><b>Barge delayed</b> at Barton lock</span><span class="ts">2 DAYS</span></div></div>
 <div class="col" style="flex:1"><div class="dhead"><img src="png/icons/48/trend_up.png">Cotton cloth · Manchester <span style="font:italic 400 13px Caslon;color:#5A4E44;letter-spacing:0">· mock series</span></div>
  <div class="well" style="width:100%;height:150px;padding:0;border-width:6px"><svg width="100%" height="138" viewBox="0 0 400 150" preserveAspectRatio="none" style="display:block;font:500 10.5px Franklin;fill:#5A4E44">
  {grid}{months}<polyline points="{pts}" fill="none" stroke="#8E2F3A" stroke-width="2" stroke-linejoin="round" stroke-linecap="round"/><polyline points="{pts2}" fill="none" stroke="#2F4F6F" stroke-width="2" stroke-linejoin="round" stroke-linecap="round" stroke-dasharray="1 0"/>
  <circle cx="{40+15*22.4:.1f}" cy="{ys[-1]+18}" r="4" fill="#8E2F3A" stroke="#2B2420"/><text x="{40+15*22.4-6:.1f}" y="{ys[-1]+10}" text-anchor="end" fill="#2B2420" style="font-size:11px">£7 4s 10d</text></svg></div></div>
</div></div>
</body></html>'''
open(R+'/_mock_hud.html','w').write(html)
