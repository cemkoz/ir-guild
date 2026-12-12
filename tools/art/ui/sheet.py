import glob,os
import os
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../../client/assets/ui')
icons=sorted(os.path.basename(f)[:-4] for f in glob.glob(R+'/svg/icons/*.svg'))
tx={ 'panel_sheet':12,'panel_well':6,'button_normal':6,'button_hover':6,'button_pressed':6,'button_disabled':6,'button_focus':6,'button_primary_normal':6,'button_primary_hover':6,'button_primary_pressed':6,'tooltip':8,'alert_bar_profit':8,'alert_bar_loss':8,'alert_bar_warning':8,'alert_bar_info':8,'progress_bar_bg':4,'progress_bar_fill':4}
h='<html><body style="margin:20px;background:#EFE6D2;font:12px sans-serif;color:#2B2420"><h3>Nine-patches (CSS border-image, 2x assets)</h3><div style="display:flex;flex-wrap:wrap;gap:16px">'
for n,m in tx.items():
    h+=f'<div><div style="width:160px;height:70px;box-sizing:border-box;border:{m}px solid;border-image:url(png/{n}@2x.png) {2*m} fill/{m}px"></div>{n}</div>'
for n,w_,hh,m in (('tab_active',120,48,8),('tab_inactive',120,48,8)):
    h+=f'<div><div style="width:{w_}px;height:{hh}px;box-sizing:border-box;border:{m}px solid;border-image:url(png/{n}@2x.png) {2*m} fill/{m}px"></div>{n}</div>'
h+='<div><div style="width:6px;height:60px;background:url(png/scrollbar_thumb@2x.png);background-size:6px 16px"></div>scrollbar</div>'
h+='<div><img src="png/divider_rule.png" width=160><br><img src="png/divider_rule@2x.png" width=320><br>divider_rule</div><div><div style="width:200px;height:5px;border-image:url(png/divider_line@2x.png) 0 fill/0;background:url(png/divider_line.png) repeat-x"></div>divider_line</div></div>'
h+='<h3>Icons 24 / 32 / 48 (px)</h3><div style="display:flex;flex-wrap:wrap;gap:10px">'
for i in icons:
    h+=f'<div style="width:96px;text-align:center"><img src="png/icons/24/{i}.png" width=24><img src="png/icons/48/{i}.png" width=32><img src="png/icons/48/{i}.png" width=48><br>{i}</div>'
h+='</div><h3>Icons big (svg 96)</h3><div style="display:flex;flex-wrap:wrap;gap:8px">'
for i in icons: h+=f'<img src="svg/icons/{i}.svg" width=96 style="background:#F7F1E3">'
h+='</div></body></html>'
open(R+'/_sheet.html','w').write(h)
