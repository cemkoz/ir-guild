import sys,glob,os
D='/home/user/ir-guild/client/assets/buildings/'
fs=sorted(glob.glob(D+'*.svg'))
only=sys.argv[1:]
h='<html><body style="background:#EFE6D2;font:12px sans-serif;margin:10px"><div style="display:flex;flex-wrap:wrap;gap:10px">'
for f in fs:
    n=os.path.basename(f)[:-4]
    if only and n not in only: continue
    h+=f'<div style="width:300px;text-align:center"><img src="{os.path.basename(f)}" width="288"><br><img src="{os.path.basename(f)}" width="48"> <img src="{os.path.basename(f)}" width="32"> {n}</div>'
h+='</div></body></html>'
open(D+'_sheet.html','w').write(h)
