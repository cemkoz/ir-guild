import math
INK="#2B2420"; SOFT="#5A4E44"; FAINT="#8C7E6E"
PAPER="#EFE6D2"; PL="#F7F1E3"; PD="#E2D5B8"
W=dict(prussian="#2F4F6F",sea="#B7C6C4",verdigris="#4F8A7B",sap="#6F7F3F",land="#DCD0AC",ochre="#C3913A",
 gamboge="#D9A936",vermilion="#B5432F",madder="#8E2F3A",umber="#7A5434",soot="#4A4440",gilt="#B08D3C")
FRAME_COL=dict(food=W['sap'],raw_material=W['umber'],intermediate=W['prussian'],consumer=W['madder'],luxury=W['gilt'],technology=W['soot'])
f=lambda v: ('%.2f'%v).rstrip('0').rstrip('.')

class Ctx:
    def __init__(s): s.n=0; s.defs=[]
ctx=Ctx()

def S(d,fill,bbox=None,k=.55,w=1.5,step=2.3,hatch=True,stroke=INK,hc=SOFT,hw=.75):
    """path with fill, outline, and 45deg hatch on lower-right band, clipped to shape"""
    out='<path d="%s" fill="%s" stroke="%s" stroke-width="%s"/>'%(d,fill,stroke,f(w))
    if hatch and bbox:
        ctx.n+=1; cid='c%d'%ctx.n
        ctx.defs.append('<clipPath id="%s"><path d="%s"/></clipPath>'%(cid,d))
        x0,y0,x1,y1=bbox; c0=x0+y0+(x1-x0+y1-y0)*k; c1=x1+y1+2
        ls=[];c=c0
        while c<c1:
            # line x+y=c, extend across bbox
            ax=min(max(c-y0,x0-2),x1+2); ay=c-ax
            bx=min(max(c-y1,x0-2),x1+2); by=c-bx
            ls.append('M%s %sL%s %s'%(f(ax),f(ay),f(bx),f(by))); c+=step
        out+='<path d="%s" clip-path="url(#%s)" fill="none" stroke="%s" stroke-width="%s"/>'%(''.join(ls),cid,hc,f(hw))
    return out
def C(cx,cy,r,fill,k=.55,**kw):
    d='M%s %sa%s %s 0 1 0 %s 0a%s %s 0 1 0 %s 0z'%(f(cx-r),f(cy),f(r),f(r),f(2*r),f(r),f(r),f(-2*r))
    return S(d,fill,(cx-r,cy-r,cx+r,cy+r),k=k,**kw)
def E(cx,cy,rx,ry,fill,k=.55,**kw):
    d='M%s %sa%s %s 0 1 0 %s 0a%s %s 0 1 0 %s 0z'%(f(cx-rx),f(cy),f(rx),f(ry),f(2*rx),f(rx),f(ry),f(-2*rx))
    return S(d,fill,(cx-rx,cy-ry,cx+rx,cy+ry),k=k,**kw)
def R(x,y,wd,h,fill,r=0,**kw):
    if r==0: d='M%s %sh%sv%sh%sz'%(f(x),f(y),f(wd),f(h),f(-wd))
    else:
        d='M%s %sh%sa%s %s 0 0 1 %s %sv%sa%s %s 0 0 1 %s %sh%sa%s %s 0 0 1 %s %sv%sa%s %s 0 0 1 %s %sz'%(
          f(x+r),f(y),f(wd-2*r),f(r),f(r),f(r),f(r),f(h-2*r),f(r),f(r),f(-r),f(r),f(-(wd-2*r)),f(r),f(r),f(-r),f(-r),f(-(h-2*r)),f(r),f(r),f(r),f(-r))
    return S(d,fill,(x,y,x+wd,y+h),**kw)
def P(pts,fill,close=True,**kw):
    d='M'+'L'.join('%s %s'%(f(a),f(b)) for a,b in pts)+('z' if close else '')
    xs=[p[0] for p in pts]; ys=[p[1] for p in pts]
    return S(d,fill,(min(xs),min(ys),max(xs),max(ys)),**kw)
def L(pts,w=1.25,c=INK,d=None):
    dd='M'+'L'.join('%s %s'%(f(a),f(b)) for a,b in pts)
    return '<path d="%s" fill="none" stroke="%s" stroke-width="%s"%s/>'%(dd,c,f(w),(' stroke-dasharray="%s"'%d if d else ''))
def PA(d,w=1.25,c=INK,fill="none"):
    return '<path d="%s" fill="%s" stroke="%s" stroke-width="%s"/>'%(d,fill,c,f(w))
def T(s,tr): return '<g transform="%s">%s</g>'%(tr,s)
def gearpath(cx,cy,ro,ri,n,tw=.38):
    pts=[]
    for i in range(n):
        a=2*math.pi*i/n; step=2*math.pi/n
        for da,r in((-.5*step*(1-0.0),ri),(-.5*step*tw,ro),(.5*step*tw,ro),(.5*step,ri)):
            pass
        for da,r in((-.5*step*.62,ri),(-.5*step*tw,ro),(.5*step*tw,ro),(.5*step*.62,ri)):
            pts.append((cx+r*math.cos(a+da),cy+r*math.sin(a+da)))
    return 'M'+'L'.join('%s %s'%(f(a),f(b)) for a,b in pts)+'z'
def GEAR(cx,cy,ro,ri,n,fill,hole=None,spokes=0):
    d=gearpath(cx,cy,ro,ri,n)
    s=S(d,fill,(cx-ro,cy-ri,cx+ro,cy+ro) if False else (cx-ro,cy-ro,cx+ro,cy+ro),k=.6,w=1.4)
    if hole: s+=C(cx,cy,hole,PAPER,hatch=False,w=1.25)
    return s

# ---------- frames ----------
def frame(cat):
    col=FRAME_COL[cat]; o=''
    if cat=='food':
        o+='<circle cx="32" cy="32" r="30.5" fill="%s" stroke="%s" stroke-width="2"/>'%(col,INK)
        inner=24
    elif cat=='raw_material':
        pts=[(32+31.6*math.cos(math.radians(22.5+45*i)),32+31.6*math.sin(math.radians(22.5+45*i))) for i in range(8)]
        o+='<path d="M%sz" fill="%s" stroke="%s" stroke-width="2" stroke-linejoin="round"/>'%('L'.join('%s %s'%(f(a),f(b)) for a,b in pts),col,INK)
        inner=24
    elif cat=='intermediate':
        o+='<circle cx="32" cy="32" r="30.5" fill="%s" stroke="%s" stroke-width="2"/>'%(col,INK)
        o+='<circle cx="32" cy="32" r="27.2" fill="none" stroke="%s" stroke-width="1"/>'%PL
        inner=23.5
    elif cat=='consumer':
        o+='<circle cx="32" cy="32" r="30.5" fill="%s" stroke="%s" stroke-width="2"/>'%(col,INK)
        for i in range(20):
            a=math.radians(18*i)
            o+='<circle cx="%s" cy="%s" r="1.55" fill="%s"/>'%(f(32+27.4*math.cos(a)),f(32+27.4*math.sin(a)),PL)
        inner=23
    elif cat=='luxury':
        n=16; R0=27.2; ra=6.1; pts=[(32+R0*math.cos(2*math.pi*i/n),32+R0*math.sin(2*math.pi*i/n)) for i in range(n+1)]
        d='M%s %s'%(f(pts[0][0]),f(pts[0][1]))
        for i in range(1,n+1): d+='A%s %s 0 0 1 %s %s'%(f(ra),f(ra),f(pts[i][0]),f(pts[i][1]))
        o+='<path d="%sz" fill="%s" stroke="%s" stroke-width="2" stroke-linejoin="round"/>'%(d,col,INK)
        inner=23
    else:
        n=14; pts=[]
        for i in range(n):
            a=2*math.pi*i/n; st=2*math.pi/n
            for da,r in((-.5*st*.66,26),(-.5*st*.36,31.4),(.5*st*.36,31.4),(.5*st*.66,26)):
                pts.append((32+r*math.cos(a+da),32+r*math.sin(a+da)))
        o+='<path d="M%sz" fill="%s" stroke="%s" stroke-width="2" stroke-linejoin="round"/>'%('L'.join('%s %s'%(f(a),f(b)) for a,b in pts),col,INK)
        inner=22.5
    o+='<circle cx="32" cy="32" r="%s" fill="%s" stroke="%s" stroke-width="1.25"/>'%(f(inner),PAPER,INK)
    return o

def svg(cat,device,title):
    ctx.defs=[]; ctx.n=0
    return None
def build(cat,devfn):
    ctx.defs=[]; ctx.n=0
    dev=devfn()
    defs='<defs>'+''.join(ctx.defs)+'</defs>' if ctx.defs else ''
    return ('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" width="64" height="64">'
      +defs+frame(cat)+'<g stroke-linecap="round" stroke-linejoin="round">'+dev+'</g></svg>\n')
def frame_svg(cat):
    return ('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" width="64" height="64">'+frame(cat)+'</svg>\n')
