INK="#2B2420"; SOFT="#5A4E44"; FAINT="#8C7E6E"
PAPER="#EFE6D2"; PL="#F7F1E3"; PD="#E2D5B8"
BRICK=("#8E2F3A",.5); BRICK2=("#8E2F3A",.38); STONE=("#DCD0AC",1); STONE2=("#E2D5B8",1)
SLATE=("#4A4440",1); TILE=("#B5432F",.6); TIMBER=("#7A5434",.75); WATER=("#2F4F6F",.5)
GLASS=("#B7C6C4",1); THATCH=("#C3913A",.65); GREEN=("#6F7F3F",.65); GILT=("#B08D3C",1)
FIRE=("#D9A936",1); MADDER=("#8E2F3A",1); IRON=("#4A4440",.8); PAPERF=(PL,1); VERM=("#B5432F",.85)
OCHRE=("#C3913A",.8); VERD=("#4F8A7B",.6); PRUS=("#2F4F6F",.8)

class S:
    def __init__(s, w=128, h=96): s.o=[]; s.n=0; s.w=w; s.h=h
    def add(s,x): s.o.append(x); return s
    def fa(s,f):
        if f is None: return 'fill="none"'
        if isinstance(f,str): f=(f,1)
        c,o=f
        return f'fill="{c}"'+(f' fill-opacity="{o}"' if o<1 else '')
    def r(s,x,y,w,h,f=None,sw=1.6,rx=0):
        if sw==0 or w<=0.2 or h<=0.2: return s
        return s.add(f'<rect x="{x}" y="{y}" width="{w}" height="{h}"'+(f' rx="{rx}"' if rx else '')+f' {s.fa(f)} stroke="{INK}" stroke-width="{sw}"/>')
    def p(s,pts,f=None,sw=1.6,close=True):
        d=" ".join(f"{a},{b}" for a,b in pts)
        t="polygon" if close else "polyline"
        return s.add(f'<{t} points="{d}" {s.fa(f)} stroke="{INK}" stroke-width="{sw}"/>')
    def l(s,x1,y1,x2,y2,sw=1,c=INK):
        if sw==0 or (x1==x2 and y1==y2): return s
        return s.add(f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{c}" stroke-width="{sw}"/>')
    def c(s,cx,cy,r,f=None,sw=1.4):
        return s.add(f'<circle cx="{cx}" cy="{cy}" r="{r}" {s.fa(f)} stroke="{INK}" stroke-width="{sw}"/>')
    def d(s,d,f=None,sw=1.4,c=INK):
        return s.add(f'<path d="{d}" {s.fa(f)} stroke="{c}" stroke-width="{sw}"/>')
    def hatch(s,pts,step=2.8,ang=45,sw=.6):
        s.n+=1; cid=f"h{s.n}"
        xs=[a for a,b in pts]; ys=[b for a,b in pts]
        x0,x1,y0,y1=min(xs),max(xs),min(ys),max(ys)
        d=" ".join(f"{a},{b}" for a,b in pts)
        lines=[]
        if ang==0:
            y=y0+step
            while y<y1: lines.append(f"M{x0} {y:.1f}H{x1}"); y+=step
        elif ang==90:
            x=x0+step
            while x<x1: lines.append(f"M{x:.1f} {y0}V{y1}"); x+=step
        else:
            k=x0+y0
            cc=k+step
            while cc<x1+y1:
                lines.append(f"M{max(x0,cc-y1):.1f} {min(y1,cc-max(x0,cc-y1)):.1f}L{min(x1,cc-y0):.1f} {max(y0,cc-min(x1,cc-y0)):.1f}"); cc+=step
        s.add(f'<clipPath id="{cid}"><polygon points="{d}"/></clipPath><path clip-path="url(#{cid})" d="{"".join(lines)}" fill="none" stroke="{SOFT}" stroke-width="{sw}"/>')
        return s
    def hr(s,x,y,w,h,**k): return s.hatch([(x,y),(x+w,y),(x+w,y+h),(x,y+h)],**k)
    # --- architecture
    def wall(s,x,y,w,h,f=BRICK,shade=6,courses=True):
        s.r(x,y,w,h,f)
        if courses and f in (BRICK,BRICK2):
            yy=y+4
            while yy<y+h-1: s.add(f'<line x1="{x+1}" y1="{yy}" x2="{x+w-1}" y2="{yy}" stroke="{FAINT}" stroke-width=".35"/>'); yy+=4
        if shade: s.hr(x+w-shade,y,shade,h)
        return s
    def eave(s,x,y,w): return s.hr(x,y,w,3,ang=0,step=1.4)
    def gable(s,x,y,w,rh,f=SLATE,o=2.5,shade=True):
        s.p([(x-o,y),(x+w/2,y-rh),(x+w+o,y)],f)
        if shade: s.hatch([(x+w/2,y-rh),(x+w+o,y),(x+w/2,y)],step=2.4,sw=.55) if f!=SLATE else None
        return s
    def hip(s,x,y,w,rh,f=SLATE,inset=10,o=2.5):
        s.p([(x-o,y),(x+inset,y-rh),(x+w-inset,y-rh),(x+w+o,y)],f)
        if f!=SLATE: s.hatch([(x+w-inset-8,y-rh),(x+w-inset,y-rh),(x+w+o,y),(x+w-inset-14,y)],step=2.4,sw=.55)
        return s
    def lean(s,x,y,w,rh,f=SLATE,side='r',o=2):
        s.p([(x-o,y),(x-o,y-rh),(x+w+o,y)] if side=='r' else [(x-o,y),(x+w+o,y-rh),(x+w+o,y)],f); return s
    def win(s,x,y,w,h,cols=2,rows=2,f=GLASS):
        s.r(x,y,w,h,f,1)
        for i in range(1,cols): s.l(x+w*i/cols,y,x+w*i/cols,y+h,.6)
        for j in range(1,rows): s.l(x,y+h*j/rows,x+w,y+h*j/rows,.6)
        return s
    def dark(s,x,y,w,h,rx=0): return s.r(x,y,w,h,IRON,1,rx)
    def wins(s,x0,y0,cols,rows,dx,dy,w,h,**k):
        for j in range(rows):
            for i in range(cols): s.win(x0+i*dx,y0+j*dy,w,h,**k)
        return s
    def arch(s,x,y,w,h,f=IRON,sw=1.2):
        r=w/2
        return s.d(f"M{x} {y+h}V{y+r}A{r} {r} 0 0 1 {x+w} {y+r}V{y+h}Z",f,sw)
    def door(s,x,y,w,h,f=TIMBER):
        s.r(x,y,w,h,f,1.2); s.l(x+w/2,y,x+w/2,y+h,.6); s.c(x+w*.35,y+h*.55,.6,GILT,.4); return s
    def chim(s,x,y,w,h,f=BRICK,pots=True):
        s.r(x,y,w,h,f,1.3); s.r(x-1,y-2.5,w+2,2.5,STONE2,1)
        s.hr(x+w*.6,y,w*.4,h,step=2.2,sw=.5)
        return s
    def smoke(s,x,y,h=26,k=1,n=3):
        # hatched curling wisps rising from (x,y)
        for i in range(n):
            o=i*1.7*k; sw=.9-i*.18
            d=f"M{x+o:.1f} {y}"
            yy=y; dx=3.2*k
            for seg in range(int(h//7)):
                d+=f"c{-dx*1.2:.1f} -2 {dx*1.6:.1f} -4 {dx*.2:.1f} -7"
                dx=-dx*1.15
            s.add(f'<path d="{d}" fill="none" stroke="{SOFT}" stroke-width="{max(sw,.35):.2f}" stroke-linecap="round" stroke-dasharray="{5-i} 1.6"/>')
        return s
    def flame(s,x,y,sc=1):
        s.d(f"M{x} {y}c{-4*sc} {-3*sc} {-2*sc} {-8*sc} {0} {-12*sc}c{1*sc} {3*sc} {5*sc} {4*sc} {4*sc} {12*sc}z",FIRE,1)
        s.d(f"M{x+1.2*sc} {y}c{-1.5*sc} {-2*sc} {-.6*sc} {-5*sc} {.8*sc} {-6*sc}c{.6*sc} {2*sc} {2*sc} {3*sc} {.8*sc} {6*sc}z",VERM,.7)
        return s
    def ground(s,x1=4,x2=124,y=84):
        s.l(x1,y,x2,y,1.6)
        x=x1+3
        while x<x2-2: s.l(x,y+2.2,x-2.5,y+5,.5,SOFT); x+=4.2
        return s
    def water(s,x1,x2,y1,y2):
        s.r(x1,y1,x2-x1,y2-y1,WATER,1.2)
        yy=y1+3
        while yy<y2-1: s.l(x1+3,yy,x2-3,yy,.4,SOFT); yy+=3.2
        return s
    def wheel(s,cx,cy,r,spokes=8,paddles=True):
        s.c(cx,cy,r,None,1.5); s.c(cx,cy,r-3.2,None,1)
        import math
        for i in range(spokes):
            a=math.pi*2*i/spokes
            s.l(cx,cy,round(cx+(r-3)*math.cos(a),1),round(cy+(r-3)*math.sin(a),1),.8)
            if paddles:
                a2=a+math.pi/spokes
                s.l(round(cx+(r-3.2)*math.cos(a2),1),round(cy+(r-3.2)*math.sin(a2),1),round(cx+(r+1.6)*math.cos(a2),1),round(cy+(r+1.6)*math.sin(a2),1),1)
        s.c(cx,cy,2,TIMBER,1)
        return s
    def tree(s,x,y,r=8):
        s.l(x,y,x,y-r*.9,1.4); s.c(x,y-r*1.4,r,GREEN,1.2); s.hatch([(x+r*.1,y-r*1.4-r*.9),(x+r*.9,y-r*1.4),(x+r*.5,y-r*1.4+r*.9),(x,y-r*.5)],step=2.4,sw=.5)
        return s
    def svg(s):
        return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {s.w} {s.h}" width="{s.w}" height="{s.h}" '
                f'stroke-linecap="round" stroke-linejoin="round">\n'+"\n".join(s.o)+"\n</svg>\n")
