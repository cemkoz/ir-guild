set -e
# Regenerate the UI kit textures/icons. Usage: tools/art/ui/render.sh   (script-relative, no absolute paths)
HERE="$(cd "$(dirname "$0")" && pwd)"
R="$HERE/../../../client/assets/ui"
RJ="$HERE/../render.js"
TMP="$(mktemp -d)"
python3 "$HERE/gen.py"
rm -rf "$R/png"; mkdir -p "$R/png/icons"
RJ="$RJ" R="$R" TMP="$TMP" python3 - <<'PY'
import re,glob,collections,subprocess,os,shutil
R=os.environ['R'];RJ=os.environ['RJ'];TMP=os.environ['TMP']
g=collections.defaultdict(list)
for f in sorted(glob.glob(R+'/svg/*.svg')):
    w=int(re.search(r'viewBox="0 0 (\d+) ',open(f).read()).group(1)); g[w].append(f)
for w,fs in g.items():
    for k,sz in ((1,w),(2,2*w)):
        d=f'{TMP}/out{k}'; shutil.rmtree(d,ignore_errors=True)
        subprocess.check_call(['node',RJ,d,str(sz)]+fs)
        for f in fs:
            n=os.path.basename(f)[:-4]
            shutil.move(f'{d}/{n}.png',f'{R}/png/{n}'+('' if k==1 else '@2x')+'.png')
for s in (24,48):
    d=f'{TMP}/i{s}'; shutil.rmtree(d,ignore_errors=True)
    fs=sorted(glob.glob(R+'/svg/icons/*.svg'))
    subprocess.check_call(['node',RJ,d,str(s)]+fs)
    os.makedirs(f'{R}/png/icons/{s}',exist_ok=True)
    for f in glob.glob(d+'/*.png'): shutil.move(f,f'{R}/png/icons/{s}/')
PY
python3 "$HERE/theme.py"; python3 "$HERE/sheet.py"; python3 "$HERE/mock.py"
rm -rf "$TMP"
