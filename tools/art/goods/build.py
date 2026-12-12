import os,sys,json
sys.path.insert(0,os.path.dirname(__file__))
from lib import *
from devices import D
out=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../../client/assets/goods')
for c in FRAME_COL: open(os.path.join(out,'frame_%s.svg'%c),'w').write(frame_svg(c))
man=[]
for id,(cat,mvp,fn) in D.items():
    open(os.path.join(out,id+'.svg'),'w').write(build(cat,fn))
    man.append(dict(id=id,category=cat,file=id+'.svg',mvp=mvp))
man.sort(key=lambda m:(not m['mvp']))
json.dump(man,open(os.path.join(out,'goods_manifest.json'),'w'),indent=1)
# sheet
h='<html><body style="margin:0;background:#EFE6D2;font:11px sans-serif;color:#2B2420"><div style="display:flex;flex-wrap:wrap;gap:6px;padding:10px;width:1380px">'
for m in man:
    h+='<div style="width:150px;text-align:center"><img src="%s" width="128" height="128"><br><img src="%s" width="32" height="32"> <img src="%s" width="48" height="48"><br>%s (%s)</div>'%(m['file'],m['file'],m['file'],m['id'],m['category'])
h+='</div></body></html>'
open(os.path.join(out,'_sheet.html'),'w').write(h)
print(len(man))
