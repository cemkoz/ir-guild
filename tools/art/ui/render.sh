set -e
R=/home/user/ir-guild/client/assets/ui
python3 /tmp/uigen/gen.py
cd $R
rm -rf png; mkdir -p png/icons
RJ=/home/user/ir-guild/tools/art/render.js
# textures: 1x and 2x by native width; one call per width group
python3 - <<'PY'
import re,glob,collections,subprocess,os,shutil
R='/home/user/ir-guild/client/assets/ui'
g=collections.defaultdict(list)
for f in sorted(glob.glob(R+'/svg/*.svg')):
    w=int(re.search(r'viewBox="0 0 (\d+) ',open(f).read()).group(1)); g[w].append(f)
for w,fs in g.items():
    for k,sz in ((1,w),(2,2*w)):
        d=f'/tmp/uigen/out{k}'; shutil.rmtree(d,ignore_errors=True)
        subprocess.check_call(['node','/home/user/ir-guild/tools/art/render.js',d,str(sz)]+fs)
        for f in fs:
            n=os.path.basename(f)[:-4]
            shutil.move(f'{d}/{n}.png',f'{R}/png/{n}'+('' if k==1 else '@2x')+'.png')
for s in (24,48):
    d=f'/tmp/uigen/i{s}'; shutil.rmtree(d,ignore_errors=True)
    fs=sorted(glob.glob(R+'/svg/icons/*.svg'))
    subprocess.check_call(['node','/home/user/ir-guild/tools/art/render.js',d,str(s)]+fs)
    os.makedirs(f'{R}/png/icons/{s}',exist_ok=True)
    for f in glob.glob(d+'/*.png'): shutil.move(f,f'{R}/png/icons/{s}/')
PY
