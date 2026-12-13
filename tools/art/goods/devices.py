from lib import *
import math
Wc=W
D={}   # id -> (category, mvp, fn)
def dev(id,cat,mvp=False):
    def deco(fn): D[id]=(cat,mvp,fn); return fn
    return deco

def ear(x,y,a,fill=Wc['gamboge'],ln=11):
    s=E(0,-ln/2,3.1,ln/2,fill,k=.5,w=1.2,step=2)
    for i in range(3): s+=L([(-2.3,-2.5-i*3),(0,-1-i*3),(2.3,-2.5-i*3)],.8,INK)
    return T(s,'translate(%s %s) rotate(%s)'%(x,y,a))

@dev('grain','food',True)
def _():
    s=''
    stems=[(21,27,-34),(43,27,34),(26,24,-16),(38,24,16),(32,23,0)]
    for x,y,a in stems: s+=L([(32,39),(x,y)],1.4)
    for x,y,a in stems: s+=ear(x,y,a)
    s+=S('M32 37L20.5 50Q32 53 43.5 50Z',Wc['ochre'],(20,37,44,52),k=.4,w=1.5)
    for x in (25,29,35,39): s+=L([(32,38.5),(x,50.5)],.8,SOFT)
    s+=S('M26 36.5Q32 34.5 38 36.5L37.5 40.5Q32 42 26.5 40.5Z',Wc['umber'],(26,35,38,41),k=.5,w=1.3,step=1.8)
    return s

@dev('coal','raw_material',True)
def _():
    s=L([(11,49.5),(53,49.5)],1,SOFT)
    s+=S('M12 49L14 38L21 32.5L29 34.5L33 42L31 49Z',Wc['soot'],(12,32,33,49),k=.45)
    s+=S('M28 49L30 34L35 25L44 22.5L50.5 30L52 40L48.5 49Z',Wc['soot'],(28,22,52,49),k=.45)
    s+=S('M14 38L21 32.5L24.5 36.5L17.5 42Z',FAINT,(14,32,25,42),hatch=False,w=1)
    s+=S('M30 34L35 25L43.5 22.5L41 30.5L34 33.5Z',FAINT,(30,22,44,34),hatch=False,w=1)
    s+=L([(41,31),(44,40),(50.5,30)],1,PAPER)+L([(44,40),(48.5,49)],1,PAPER)
    s+=S('M21 49L23 42.5L29 41.5L34 45.5L33 49Z',Wc['soot'],(21,41,34,49),k=.5)
    s+=L([(23,42.5),(25,46),(33,45.5)],1,PAPER)
    return s

@dev('iron_ore','raw_material',True)
def _():
    s=L([(11,49.5),(53,49.5)],1,SOFT)
    s+=S('M12 49Q9.5 40 16 35Q24 30 30.5 36Q35 43 31 49Z',Wc['umber'],(10,31,34,49),k=.45)
    s+=S('M27 49Q25 34 33 27Q42 21 48.5 27.5Q54 37 49.5 49Z',Wc['umber'],(25,21,54,49),k=.45)
    for a,b in(((17,38),(21,36)),((20,43),(26,40)),((36,33),(42,30)),((38,41),(46,37)),((42,46),(47,43))):
        s+=L([a,b],2.3,Wc['vermilion'])
    s+=L([(16,38),(20,34.5)],1.6,Wc['ochre'])+L([(32,30),(37,25.5)],1.6,Wc['ochre'])
    s+=PA('M22 47a2 2 0 1 0 .1 0M44 32.5a1.6 1.6 0 1 0 .1 0',1)
    s+=PA('M28 49Q31 43 28 38',1)+PA('M40 24.5L39 29',1)
    return s

@dev('pig_iron','intermediate',True)
def _():
    s=L([(10,50.5),(54,50.5)],1,SOFT)
    def bar(x,y,w):  # front face + top face, pig with rounded ends
        o=P([(x+3,y-4.5),(x+w+3,y-4.5),(x+w,y),(x,y)],FAINT,hatch=False,w=1.3)
        o+=R(x,y,w,9,Wc['soot'],r=2,k=.35,w=1.5,step=2)
        o+=L([(x+3,y+3.5),(x+3,y+3.5)],1.3,PAPER)
        return o
    s+=bar(11,41,20)+bar(33,41,20)
    s+=bar(22,28.5,20)
    s+=bar(11,32,0.01) if False else ''
    # sand ground hatch / ochre pad
    s+=L([(14,45),(15.5,43.5)],.9,PAPER)+L([(36,45),(37.5,43.5)],.9,PAPER)+L([(25,32.5),(26.5,31)],.9,PAPER)
    return s

@dev('hardware','consumer',True)
def _():
    s=''
    # buckle
    s+=R(11,13,24,17,FAINT,r=4,k=.5,w=1.6)
    s+=R(15.5,17,15,9,PAPER,r=2,hatch=False,w=1.3)
    s+=L([(23,13.5),(23,29.5)],2.4,INK)+L([(23,15),(23,28)],1,FAINT)
    s+=L([(11.5,21.5),(7.5,21.5),(7.5,25)],1.4)
    # buttons
    for cx,cy in((44.5,19),(44.5,34)):
        s+=C(cx,cy,6.3,Wc['ochre'],k=.5,w=1.5)
        s+=C(cx,cy,3.6,Wc['ochre'],hatch=False,w=1)
        s+=L([(cx-1.2,cy),(cx+1.2,cy)],1.6)+L([(cx,cy-1.2),(cx,cy+1.2)],1.6)
    # nails
    for i,(x,y) in enumerate(((13,38),(13,44),(13,50))):
        s+=L([(x+3,y),(x+22-i*2,y)],1.6)+L([(x+22-i*2,y),(x+24-i*2,y+.5)],1.2)
        s+=E(x+1.5,y,2.2,3,FAINT,hatch=False,w=1.4)
    s+=L([(37,40),(51,40)],1.4)
    return s

@dev('cutlery','consumer',True)
def _():
    def knife():
        o=S('M0 12Q1 5 4 3Q6.5 14 5.6 26L0 26Z',FAINT,(0,3,6,26),k=.3,w=1.5,step=2)
        o+=R(-1,26,7.5,4,Wc['ochre'],r=1,hatch=False,w=1.3)
        o+=R(0,30,5.5,17,Wc['umber'],r=2.2,k=.3,w=1.5,step=2)
        o+=L([(1.5,18),(1.5,9)],1,PAPER)
        return o
    def fork():
        o='M-5.5 3L-5.5 15Q-5.5 21 0 22Q5.5 21 5.5 15L5.5 3L3.4 3L3.4 14L1.1 14L1.1 3L-1.1 3L-1.1 14L-3.4 14L-3.4 3Z'
        s=S(o,FAINT,(-5.5,3,5.5,22),k=.3,w=1.5,step=2)
        s+=S('M-1.8 22L1.8 22L1.6 29L-1.6 29Z',FAINT,(-2,22,2,29),hatch=False,w=1.4)
        s+=R(-2.7,29,5.4,18,Wc['umber'],r=2.2,k=.3,w=1.5,step=2)
        return s
    return T(fork(),'translate(23 6) rotate(-9 0 40)')+T(knife(),'translate(41 5) rotate(9 0 40)')

@dev('raw_cotton','raw_material',True)
def _():
    s=''
    # leaf behind
    cs=[(23,28,7.5),(32,23,8.5),(41,28,7.5),(27,35,7),(37,35,7)]
    for x,y,r in cs: s+='<circle cx="%s" cy="%s" r="%s" fill="none" stroke="%s" stroke-width="3.4"/>'%(x,y,r,INK)
    for x,y,r in cs: s+='<circle cx="%s" cy="%s" r="%s" fill="%s"/>'%(x,y,r,PL)
    s+=PA('M20 33Q22 30 24 33M30 27Q32 24 35 27M38 32Q41 29 43 33M29 38Q32 36 35 38',.8,SOFT)
    # shade lower right
    s+=PA('M36 41Q42 40 45 34',.8,SOFT)+PA('M34 42Q40 42.5 44 37',.8,SOFT)+PA('M43 30Q47 28 47 24',.8,SOFT)
    s+=C(29,30,1.1,Wc['umber'],hatch=False,w=.8)+C(35,29,1.1,Wc['umber'],hatch=False,w=.8)
    # husk
    s+=S('M18 38L25 40.5L32 46L39 40.5L46 38L43 47Q38 51 32 51Q26 51 21 47Z',Wc['umber'],(18,38,46,51),k=.4,w=1.6,step=1.9)
    s+=S('M32 46L28 52L32 51L36 52Z',Wc['umber'],hatch=False,w=1.2)
    s+=L([(25,40.5),(24,47)],1,PAPER)+L([(39,40.5),(40.5,47)],1,PAPER)
    return s

@dev('cotton_yarn','intermediate',True)
def _():
    s=''
    # peg
    s+=R(29.4,45,5.2,6.5,Wc['umber'],r=1,hatch=False,w=1.4)
    # cop
    d='M23.5 47Q22 38 26 28Q29 18 32 11Q35 18 38 28Q42 38 40.5 47Q32 50 23.5 47Z'
    s+=S(d,Wc['land'],(22,11,41,50),k=.5,w=1.7,step=2)
    # winding lines (follow form)
    for y,w in((20,4),(25,6),(30,7.5),(35,8.5),(40,9),(44.5,9.2)):
        s+=PA('M%s %sQ32 %s %s %s'%(f(32-w),y+1.5,y-1.5+3,f(32+w),y+1.5),.8,SOFT)
    s+=PA('M28 22Q27 34 25 45M36 22Q37 34 39 45',.8,Wc['prussian'])
    # loose thread
    s+=PA('M32 11Q40 8 46 14Q50 20 44 22',1.2,INK)
    return s

def bolt(pattern):
    s=''
    s+=P([(15,26),(21,21),(49,21),(43,26)],PL,hatch=False,w=1.5)
    s+=R(15,26,28,7,PL,hatch=False,w=1.5)
    s+=R(15,33,28,7,PL,hatch=False,w=1.5)
    s+=R(15,40,28,7,PL,hatch=False,w=1.5)
    s+=S('M43 26L49 21L49 42L43 47Z',PD,(43,21,49,47),k=.2,w=1.5,step=1.8)
    return s
@dev('cotton_cloth','consumer',True)
def _():
    s=bolt(0)
    for y in (29.5,36.5,43.5):
        for x in (19,25,31,37):
            xx=x+(3 if y==36.5 else 0)
            s+=C(xx,y,1.5,Wc['madder'],hatch=False,w=.5)+L([(xx,y-3),(xx,y-1.8)],.8,Wc['sap'])+L([(xx,y+1.8),(xx,y+3)],.8,Wc['sap'])
    for x in (21,27,33,39):
        s+=L([(x,23.8),(x+1.6,23.8)],1.4,Wc['madder'])
    s+=L([(43,26),(43,47)],1.2)+PA('M15 33.5q-1.5 .0 0 0',1)
    s+=L([(44.5,27.5),(48,23.5)],.8,SOFT)+L([(44.5,32),(48,28)],.8,SOFT)+L([(44.5,36.5),(48,32.5)],.8,SOFT)
    return s

# ---------------- PRIORITY 2 ----------------
@dev('wool','raw_material')
def _():
    s=''
    cs=[(22,30,7),(31,24,8),(41,28,7.5),(25,38,7.5),(35,38,8),(44,37,6)]
    for x,y,r in cs: s+='<circle cx="%s" cy="%s" r="%s" fill="none" stroke="%s" stroke-width="3.4"/>'%(x,y,r,INK)
    for x,y,r in cs: s+='<circle cx="%s" cy="%s" r="%s" fill="%s"/>'%(x,y,r,Wc['land'])
    for x,y in((22,30),(31,24),(41,28),(25,38),(35,38)):
        s+=PA('M%s %sa3 3 0 1 1 3 3a1.6 1.6 0 1 1 -1.5 -1.5'%(x-3,y-1),.9,SOFT)
    s+=PA('M38 44Q45 44 48 38',.8,SOFT)+PA('M30 45.5Q38 47 44 42',.8,SOFT)
    return s

@dev('woollen_cloth','consumer')
def _():
    s=''
    s+=S('M17 26L47 26L47 45L17 45Z',Wc['prussian'],(17,26,47,45),k=.5,w=1.6,hatch=False)
    s+=E(17,35.5,5.5,9.5,Wc['prussian'],hatch=False,w=1.6)
    s+=E(17,35.5,2.8,5,PL,hatch=False,w=1.2)
    s+=PA('M17 35.5m-1 0a1 1 0 1 0 2 0',1)
    s+=S('M17 26Q23 22 30 25Q38 22 47 26L47 45Q38 47 30 45Q23 47 17 45Z',PD,hatch=False,w=0) if False else ''
    # twill
    for i in range(-2,8):
        x=24+i*3.6
        s+=L([(x,45),(x+8,26)],.8,PAPER)
    # re-cover: clip twill to cloth rect by redrawing edges
    s+=PA('M17 26L47 26L47 45L17 45',1.6)
    s+=E(47,35.5,0,0,PL,hatch=False,w=0) if False else ''
    s+=R(44,26,3,19,Wc['madder'],hatch=False,w=1.2)
    s+=L([(24,29),(24,29)],1)
    return s

@dev('flax','raw_material')
def _():
    s=''
    ends=[(20,16),(26,13),(32,12),(38,13),(44,16)]
    for x,y in ends: s+=L([(32,40),(x,y)],1.3)
    for x,y in ends:
        s+=C(x,y,2.6,Wc['prussian'],hatch=False,w=1.2)+C(x,y,.9,Wc['gamboge'],hatch=False,w=.6)
        s+=C(x+(x-32)*.15+ (2 if x<32 else -2),y+7,2.2,Wc['prussian'],hatch=False,w=1.1) if x!=32 else ''
    s+=S('M32 38L21 51Q32 53 43 51Z',Wc['land'],(21,38,43,52),k=.4,w=1.5)
    for x in (25,29,35,39): s+=L([(32,39),(x,51)],.8,SOFT)
    s+=S('M26 37Q32 35 38 37L37.5 41Q32 43 26.5 41Z',Wc['sap'],(26,36,38,42),k=.5,w=1.3,step=1.8)
    return s

@dev('linen','consumer')
def _():
    s=bolt(0)
    for y in (26,33,40):
        s+=L([(15,y+3.5),(43,y+3.5)],.8,SOFT,'1.5 1.5')
    for x in (20,26,32,38):
        s+=L([(x,28),(x,31)],0.0001,INK)
    for y in (29,36,43):
        s+=L([(15,y),(43,y)],1.4,Wc['prussian'])
    for y in (31,38,45):
        s+=L([(15,y),(43,y)],.7,Wc['prussian'])
    s+=L([(21,23.5),(47,23.5)],1.4,Wc['prussian'])
    s+=L([(43,26),(43,47)],1.2)
    s+=L([(44.5,27.5),(48,23.5)],.8,SOFT)+L([(44.5,32),(48,28)],.8,SOFT)+L([(44.5,36.5),(48,32.5)],.8,SOFT)
    return s

@dev('timber','raw_material')
def _():
    s=''
    def log(cx,cy,r):
        o=C(cx,cy,r,Wc['umber'],k=.5,w=1.6)
        o+=C(cx,cy,r-2.6,Wc['land'],hatch=False,w=1)
        o+=C(cx,cy,r-5.2,Wc['land'],hatch=False,w=.9) if r>8 else ''
        o+=C(cx,cy,1,Wc['umber'],hatch=False,w=.6)
        o+=L([(cx,cy),(cx+r-3,cy-1)],.7,SOFT)
        return o
    s+=log(23,40,9.5)+log(41,40,9.5)+log(32,26,9.5)
    return s

@dev('bricks','intermediate')
def _():
    s=''
    rows=[(40,[14,28,42]),(32,[7,21,35,49]),(24,[14,28,42])]
    for y,xs in rows:
        for x in xs:
            x0=max(x,13); x1=min(x+14,51)
            pass
    def brick(x,y,w=14,h=8):
        return R(x,y,w,h,Wc['vermilion'],r=1,k=.45,w=1.5,step=2)
    s+=brick(12,38)+brick(26,38)+brick(40,38)
    s+=brick(19,30)+brick(33,30)
    s+=brick(26,22)
    s+=L([(15,41),(18,41)],.9,PL)+L([(29,33),(32,33)],.9,PL)+L([(29,25),(32,25)],.9,PL)
    s+=L([(12,47),(54,47)],0.0001,INK)
    return s

@dev('wrought_iron','intermediate')
def _():
    s=''
    def bar(y):
        return R(10,y,38,6,FAINT,r=2,k=.4,w=1.5,step=2)
    body=bar(23)+bar(29.5)+bar(36)+bar(42.5)
    s+=T(body,'rotate(-22 32 36)')
    # binding
    s+=T(R(28,20,5,32,Wc['prussian'],hatch=False,w=1.4),'rotate(-22 32 36)')
    s+=T(R(14,20,3.5,32,Wc['umber'],hatch=False,w=0.001) if False else '','')
    return s

@dev('bar_iron','intermediate')
def _():
    # A stacked pile of flat merchant bars, two courses crosswise, with the ironmaster's stamp.
    s=''
    for y in (40,33.5):
        s+=R(12,y,40,5.5,FAINT,r=1.5,k=.4,w=1.5,step=2)
    for x in (18,29,40):
        s+=R(x,20,6,13,FAINT,r=1.5,k=.4,w=1.5,step=2)
    s+=PA('M28 44.2h8',1.1,Wc['prussian'])
    s+=L([(12,47),(52,47)],0.0001,INK)
    return s

@dev('steel','intermediate')
def _():
    s=''
    s+=S('M22 28L42 28L39 49Q32 51 25 49Z',Wc['umber'],(22,28,42,50),k=.4,w=1.6,step=2)
    s+=R(20,25,24,4.5,Wc['umber'],r=1.5,hatch=False,w=1.5)
    s+=PA('M24 28Q32 33 40 28Q32 22 24 28',1.2,INK,Wc['gamboge'])
    for x,y,a,b in((28,22,26,16),(33,21,33,13),(38,22,41,16),(24.5,25,20,21),(42,25,46,21)):
        s+=L([(x,y),(a,b)],1.3,Wc['gamboge'])
    s+=L([(27,36),(27,44)],.9,Wc['ochre'])
    return s

@dev('machinery','technology')
def _():
    s=''
    s+=GEAR(26,35,14,10.5,10,FAINT,hole=3.5)
    for a in range(0,360,90):
        s+=L([(26,35),(26+7*math.cos(math.radians(a+20)),35+7*math.sin(math.radians(a+20)))],1.4)
    s+=GEAR(43,22,8.5,6.3,8,Wc['ochre'],hole=2.2)
    s+=L([(36,44),(50,52)],0.001)
    # lever
    s+=S('M32 50L50 38L52 41L34 53Z',Wc['umber'],(32,38,52,53),k=.4,w=1.4,hatch=False)
    s+=C(51,39.5,3.2,Wc['soot'],hatch=False,w=1.4)
    return s

@dev('steam_engine','technology')
def _():
    s=''
    s+=L([(10,50),(54,50)],1.5)
    s+=R(11,36,14,14,FAINT,r=1,k=.4,w=1.5)  # cylinder
    s+=L([(18,36),(18,22)],1.8)
    s+=C(18,22,1.8,INK,hatch=False,w=1)
    # pillar
    s+=P([(32,50),(36,26),(40,50)],FAINT,k=.5,w=1.5)
    s+=PA('M33.5 45L38.5 45',1,INK)
    # beam
    s+=T(S('M15 24L49 24L52 27L49 30L15 30L12 27Z',Wc['umber'],(12,24,52,30),k=.5,w=1.5,step=2),'rotate(-9 36 27)')
    s+=C(36,27,2,PL,hatch=False,w=1.3)
    # flywheel
    s+=C(48,40,9.5,FAINT,hatch=False,w=1.6)+C(48,40,7.2,PAPER,hatch=False,w=1)
    for a in range(0,180,45): s+=L([(48-7*math.cos(math.radians(a)),40-7*math.sin(math.radians(a))),(48+7*math.cos(math.radians(a)),40+7*math.sin(math.radians(a)))],1.1)
    s+=C(48,40,1.8,INK,hatch=False,w=1)
    s+=L([(46.5,24),(50,34)],1.3)
    return s

@dev('rails','intermediate')
def _():
    s=''
    for i in range(5):
        y=18+i*7.5; x=13+i*3.5
        s+=P([(x,y+3),(x+3,y),(53-i*1.5+2,y),(50-i*1.5-2,y+3)],Wc['umber'],hatch=False,w=1.3) if False else ''
    # sleepers in perspective (trapezoid view)
    for y,w0 in((48,25),(41,22),(34,19),(27,16),(20,13)):
        s+=R(32-w0,y,2*w0,3.4,Wc['umber'],r=1,hatch=False,w=1.3)
    # rails converging
    s+=S('M22 51L28 15L31.5 15L28.5 51Z',FAINT,(22,15,31,51),k=.4,w=1.5,step=2)
    s+=S('M35.5 51L32.5 15L36 15L42 51Z',FAINT,(32,15,42,51),k=.4,w=1.5,step=2)
    return s

@dev('pottery','consumer')
def _():
    s=''
    s+=S('M21 22Q21 16 28 15L38 15Q44 16 43 22L41 44Q40 49 32 49Q24 49 23 44Z',Wc['land'],(21,15,44,49),k=.45,w=1.7,step=2)
    s+=PA('M24 21L40 21',1.2)
    s+=S('M21 20Q15 17 17 22Q19 24 22 22Z',Wc['land'],hatch=False,w=1.4) if False else ''
    s+=PA('M41 21Q50 19 49 28Q48 37 40.5 38',1.9,INK)
    s+=PA('M41 22.5Q47 21.5 46.5 28Q46 34 40.5 35.5',1.9,Wc['land'])
    s+=PA('M22.5 28Q32 31 41.5 28',1.4,Wc['prussian'])+PA('M22.8 31.5Q32 34.5 41.2 31.5',1.4,Wc['prussian'])
    s+=PA('M30 15Q32 12 34 15',1.3)
    for x in (27,32,37): s+=C(x,39,1.4,Wc['prussian'],hatch=False,w=.5)
    s+=PA('M18 22Q21 24 24 22',1.3)
    return s

@dev('beer','consumer')
def _():
    s=''
    s+=S('M19 21L19 46Q19 49 22 49L38 49Q41 49 41 46L41 21Z',Wc['ochre'],(19,21,41,49),k=.45,w=1.7,step=2)
    s+=PA('M41 25Q50 24 50 32Q50 41 41 41',2.2,INK)
    s+=PA('M41 26.5Q47.5 26 47.5 32Q47.5 39 41 39.5',1.6,Wc['ochre'])
    s+=PA('M19 34L41 34',1.1,INK)+PA('M19 40L41 40',1.1,INK)
    # foam
    for x,y,r in((22,19,4.2),(29,16,5),(36,18,4.6),(40,21,3.2)):
        s+='<circle cx="%s" cy="%s" r="%s" fill="none" stroke="%s" stroke-width="3.2"/>'%(x,y,r,INK)
    for x,y,r in((22,19,4.2),(29,16,5),(36,18,4.6),(40,21,3.2)):
        s+='<circle cx="%s" cy="%s" r="%s" fill="%s"/>'%(x,y,r,PL)
    s+=PA('M20 22L40 22',.8,SOFT)
    s+=L([(24,28),(24,31)],1.1,PL)
    return s

@dev('malt','intermediate')
def _():
    s=''
    def barley(x,y,a):
        o=L([(0,33),(0,0)],1.4)
        for i in range(6):
            yy=-1+i*3.4
            o+=E(-2.1,yy+2,1.8,2.4,Wc['ochre'],hatch=False,w=1)+E(2.1,yy+2,1.8,2.4,Wc['ochre'],hatch=False,w=1)
            o+=L([(-2.6,yy+1),(-6.2,yy-9)],.8,INK)+L([(2.6,yy+1),(6.2,yy-9)],.8,INK)
        return T(o,'translate(%s %s) rotate(%s)'%(x,y,a))
    # sack
    s+=barley(22,19,-14)+barley(42,19,14)
    s+=S('M20 37Q17 44 20 50Q32 53 44 50Q47 44 44 37Q40 33 32 33Q24 33 20 37Z',Wc['land'],(17,33,47,52),k=.4,w=1.6,step=2)
    s+=S('M25 33Q32 36 39 33L38 30Q32 32 26 30Z',Wc['land'],hatch=False,w=1.4)
    s+=L([(23,40),(25,47)],.8,SOFT)+L([(31,39),(32,48)],.8,SOFT)
    s+=L([(27,34),(37,34)],1.7,Wc['umber'])
    return s

@dev('sugar','luxury')
def _():
    s=''
    s+=S('M32 11Q34 11 35 14L47 48Q32 53 17 48L29 14Q30 11 32 11Z',PL,(17,11,47,52),k=.45,w=1.7,step=2)
    s+=S('M22.5 33L41.5 33L47 48Q32 53 17 48Z',Wc['prussian'],(17,33,47,52),k=.5,w=1.5,step=2)
    s+=PA('M22 34Q32 38 42 34',1,PL)
    s+=PA('M26 21L28.5 14',1,SOFT)
    s+=PA('M25 28Q32 30 34 28',.8,SOFT)
    return s

@dev('tea','luxury')
def _():
    s=''
    s+=P([(14,25),(20,19),(50,19),(44,25)],Wc['umber'],k=.9,w=1.5)
    s+=R(14,25,30,25,Wc['umber'],k=.4,w=1.6,step=2)
    s+=S('M44 25L50 19L50 44L44 50Z',Wc['umber'],(44,19,50,50),k=.1,w=1.5,step=1.8)
    s+=R(20,30,18,13,PL,hatch=False,w=1.2)
    s+=PA('M24 38Q29 31 34 34Q30 40 24 38',1,Wc['sap'],Wc['sap'])+L([(24,38),(33,34)],.8,PL)
    s+=PA('M22 32L22 41',.001)
    for y in (22.5,): s+=L([(17,y),(47,y)],.8,SOFT) if False else ''
    s+=L([(14,28),(44,28)],.9,INK)+L([(14,47),(44,47)],.9,INK)
    return s

@dev('tobacco','luxury')
def _():
    s=''
    # leaf
    s+=S('M12 44Q13 25 30 14Q33 30 25 43Q19 48 12 44Z',Wc['umber'],(12,14,33,47),k=.45,w=1.6,step=2)
    s+=L([(14,43),(28,19)],1.1,Wc['ochre'])+L([(20,35),(25,36)],.9,Wc['ochre'])+L([(18,38),(14,34)],.9,Wc['ochre'])+L([(23,29),(29,29)],.9,Wc['ochre'])
    # pipe
    s+=PA('M27 47Q36 51 49 40L52 37',3.4,INK)
    s+=PA('M27 47Q36 51 49 40L52 37',1.6,PL)
    s+=S('M24 33L35 33Q37 33 36.5 36L35 46Q33.5 50 29.5 50Q25 50 24 46Z',PL,(24,33,37,50),k=.4,w=1.6,step=1.9)
    s+=E(29.5,33.2,5.7,1.8,Wc['soot'],hatch=False,w=1.4)
    s+=PA('M30 28Q26 24 30 20Q34 16 31 12',1,SOFT)+PA('M36 29Q33 25 37 21',1,SOFT)
    return s

@dev('salt','raw_material')
def _():
    s=''
    def cube(x,y,a=9):
        o=P([(x,y),(x+a*.55,y-a*.5),(x+a*1.55,y-a*.5),(x+a,y)],PL,hatch=False,w=1.4)
        o+=R(x,y,a,a,PL,hatch=False,w=1.4)
        o+=S('M%s %sL%s %sL%s %sL%s %sZ'%(x+a,y,x+a*1.55,y-a*.5,x+a*1.55,y+a*.5,x+a,y+a),Wc['sea'],(x+a,y-a*.5,x+a*1.55,y+a),k=.2,w=1.4,step=1.8)
        return o
    s+=cube(13,41)+cube(27,41,10)+cube(41,41,8)
    s+=cube(20,31)+cube(34,31,9)
    s+=cube(27,21,9)
    s+=L([(28,23),(30,23)],.0001)
    s+=L([(14,43),(16,43)],1,SOFT)
    return s

@dev('glass','consumer')
def _():
    s=''
    s+=S('M28 11L36 11L36 15L38 19L38 25Q47 31 46 42Q45 50 32 50Q19 50 18 42Q17 31 26 25L26 19L28 15Z',Wc['sea'],(17,11,47,50),k=.5,w=1.7,step=2)
    s+=S('M29 6.5L35 6.5L35 11L29 11Z',Wc['sea'],hatch=False,w=1.4) if False else ''
    s+=E(32,10,5,2.2,Wc['sea'],hatch=False,w=1.4)
    s+=PA('M23 39Q22 32 27 29',1.8,PL)+PA('M29 14L29 21',1.2,PL)
    s+=PA('M25 33L39 33',1)+PA('M20 40Q32 44 44 40',1)
    s+=PA('M22 43Q32 47 43 43',.8,SOFT)
    return s

@dev('soda_alkali','intermediate')
def _():
    s=''
    s+=S('M27 12L37 12L37 18Q50 24 50 37Q50 49 32 50Q14 49 14 37Q14 24 27 18Z',Wc['verdigris'],(14,12,50,50),k=.5,w=1.7,step=2)
    s+=R(26,8,12,5,Wc['umber'],r=1.3,hatch=False,w=1.4)
    # wicker basket
    s+=S('M16 36L48 36L45 51L19 51Z',Wc['ochre'],(16,36,48,51),k=.5,w=1.6,step=2)
    for x in (22,28,34,40): s+=L([(x,36.5),(x-.5,50.5)],.8,INK)
    for y in (41,46): s+=L([(17.5,y),(46.5,y)],.8,INK)
    s+=PA('M21 25Q24 21 29 20',1.5,PL)
    return s

@dev('paper','intermediate')
def _():
    s=''
    s+=P([(14,50),(14,38),(44,38),(44,50)],PL,hatch=False,w=1.4) if False else ''
    s+=P([(12,45),(18,40),(50,40),(44,45)],PL,hatch=False,w=1.4)
    s+=P([(12,45),(44,45),(44,50),(12,50)],PL,k=.2,w=1.5)
    s+=S('M44 45L50 40L50 45L44 50Z',PD,(44,40,50,50),k=.1,w=1.4,step=1.8)
    for y in (47.2,): s+=L([(14,y),(42,y)],.8,SOFT)
    # curled top sheet
    s+=S('M14 38L14 22Q22 17 34 20L48 24L48 40L44 38Z',PL,(14,17,48,40),hatch=False,w=1.6) if False else ''
    s+=S('M14 40L14 26L40 26L44 22L44 36L40 40Z',PL,(14,22,44,40),k=.7,w=1.6,step=2)
    s+=PA('M14 26Q15 18 24 19L44 22',1.6)
    s+=PA('M14 26Q22 23 40 26',1.2)
    s+=L([(19,31),(36,31)],.9,SOFT)+L([(19,34.5),(34,34.5)],.9,SOFT)
    s+=C(40,12,0.01,PL,hatch=False,w=0)
    s+=S('M44 22L50 16L50 30L44 36Z',PD,(44,16,50,36),k=.1,w=1.4,step=1.8) if False else ''
    return s

@dev('newspapers','consumer')
def _():
    s=''
    s+=P([(15,48),(15,16),(46,16),(46,48)],PL,k=.6,w=1.7,step=2)
    s+=P([(20,52),(20,48),(51,48),(51,21),(46,21)],PD,hatch=False,w=1.2) if False else ''
    s+=L([(20,19.5),(41,19.5)],3.2,INK)
    s+=PA('M18 23.5L43 23.5',.9,INK)
    s+=R(18,26,9,8,PD,hatch=False,w=1)+L([(19,33),(26,27)],.8,SOFT)
    for x in (30,38):
        for y in (27,30,33,36,39,42,45):
            s+=L([(x,y),(x+6.5,y)],.8,SOFT)
    for y in (37,40,43,46):
        s+=L([(18,y),(27,y)],.8,SOFT)
    s+=L([(28.3,25.5),(28.3,46.5)],.7,INK)
    return s

@dev('gas','technology')
def _():
    s=''
    s+=R(29.5,34,5,17,Wc['soot'],r=1,k=.2,w=1.5,step=1.8)
    s+=R(26,49,12,3,Wc['soot'],r=1,hatch=False,w=1.4)
    s+=P([(24,34),(40,34),(37,38),(27,38)],Wc['soot'],hatch=False,w=1.4)
    s+=P([(26,34),(25,18),(39,18),(38,34)],Wc['sea'],k=.6,w=1.6)
    s+=PA('M32 33Q26 28 31 22Q32 25 34 22Q38 28 32 33',1.2,INK,Wc['gamboge'])
    s+=P([(22,18),(32,10),(42,18)],Wc['soot'],k=.6,w=1.5)
    s+=C(32,9.5,1.5,Wc['soot'],hatch=False,w=1.2)
    s+=L([(28,19),(28,32)],1,PL)
    return s

@dev('telegraph','technology')
def _():
    s=''
    s+=R(29.6,14,4.8,38,Wc['umber'],r=1,k=.3,w=1.5,step=1.8)
    s+=R(18,19,28,3.4,Wc['umber'],r=1,hatch=False,w=1.5)
    for x in (22,32,42):
        s+=S('M%s 19L%s 14L%s 14L%s 19Z'%(x-3,x-2.2,x+2.2,x+3),Wc['sea'],(x-3,14,x+3,19),hatch=False,w=1.4)
        s+=L([(x-2,12.5),(x+2,12.5)],1.4)
    # wires swag
    s+=PA('M22 12.5Q10 18 8 30',1.1)+PA('M42 12.5Q54 18 56 30',1.1)+PA('M32 12.5Q32 12.5 32 12.5',.5)
    s+=PA('M12 41L52 41',.001)
    s+=PA('M24 46L40 46',1.2)
    return s

@dev('bicycle','technology')
def _():
    s=''
    s+=C(25,39,12,PAPER,hatch=False,w=1.8)+C(25,39,9.8,PAPER,hatch=False,w=.9)
    for a in range(0,360,40):
        s+=L([(25,39),(25+10*math.cos(math.radians(a)),39+10*math.sin(math.radians(a)))],.6,SOFT)
    s+=C(25,39,2,INK,hatch=False,w=1)
    s+=C(47,46,5.5,PAPER,hatch=False,w=1.6)+C(47,46,1.2,INK,hatch=False,w=1)
    s+=PA('M25 39Q35 32 36 25',1.8)+PA('M25 39Q40 46 47 46',1.8)
    s+=PA('M36 25L39 22',1.8)+PA('M26 29L31 26',.001)
    s+=R(36,21,9,3,Wc['madder'],r=1.5,hatch=False,w=1.4) if False else ''
    s+=S('M39 22Q44 20 47 24Q42 26 38 25Z',Wc['umber'],hatch=False,w=1.4)
    s+=PA('M24 28L24 22L19 20',1.8)+PA('M24 28L25 27',.001)
    s+=PA('M25 27L25 39',1.6)
    return s

@dev('motor_car','technology')
def _():
    s=''
    s+=L([(8,50),(56,50)],.001)
    s+=S('M10 40L11 32L21 32L24 24L40 24L43 32L50 33L54 37L54 44L10 44Z',Wc['vermilion'],(10,24,54,44),k=.55,w=1.6,step=2)
    s+=S('M25 32L26 26L32 26L32 32Z',PL,hatch=False,w=1.2)+S('M35 32L35 26L39 26L41 32Z',PL,hatch=False,w=1.2)
    s+=L([(10,38),(50,38)],.9,INK)
    s+=C(47,34.5,2.2,Wc['gamboge'],hatch=False,w=1.2)
    for x in (22,43):
        s+=C(x,45,7.2,PAPER,hatch=False,w=1.8)+C(x,45,2,INK,hatch=False,w=1)
        for a in range(0,360,45): s+=L([(x,45),(x+6.3*math.cos(math.radians(a)),45+6.3*math.sin(math.radians(a)))],.8,SOFT)
    return s

@dev('telephone','technology')
def _():
    s=''
    s+=S('M18 51L18 46Q22 43 32 43Q42 43 46 46L46 51Z',Wc['soot'],(18,43,46,51),k=.5,w=1.6,step=2)
    s+=R(30,24,4.2,20,Wc['soot'],r=1,hatch=False,w=1.4)
    s+=S('M22 18Q22 13 29 13L36 13Q42 13 42 18Q42 22 36 22L29 22Q22 22 22 18Z',Wc['soot'],(22,13,42,22),k=.5,w=1.5,hatch=False)
    s+=C(32,17,3.3,PAPER,hatch=False,w=1.2)
    s+=L([(32,22),(32,27)],1.8)
    s+=PA('M36 31L44 28Q47 27 47 31L47 36Q47 39 44 38L36 36',1.5,INK,Wc['umber'])
    s+=PA('M47 33Q52 35 52 41Q52 47 46 46',1.1)
    return s

@dev('petroleum','raw_material')
def _():
    s=''
    s+=S('M18 18Q14 32 18 46Q32 51 46 46Q50 32 46 18Q32 14 18 18Z',Wc['umber'],(14,14,50,51),k=.5,w=1.7,step=2)
    s+=PA('M16.5 25Q32 29 47.5 25',2.2,Wc['soot'])+PA('M16.5 39Q32 43.5 47.5 39',2.2,Wc['soot'])
    s+=PA('M16.5 25Q32 29 47.5 25',.7,INK)+PA('M16.5 39Q32 43.5 47.5 39',.7,INK)
    s+=C(32,31.5,3,Wc['soot'],hatch=False,w=1.2)
    s+=L([(23,19),(21.5,35)],.9,Wc['ochre'])
    s+=PA('M32 7Q35 11 35 13Q35 15 32 15Q29 15 29 13Q29 11 32 7Z',1.2,INK,Wc['soot'])
    return s

@dev('rubber','raw_material')
def _():
    s=''
    s+=S('M27 50L28 20L36 20L37 50Z',Wc['umber'],(27,20,37,50),k=.4,w=1.6,step=2)
    for y in (26,32,38):
        s+=PA('M28 %s L32 %s L36 %s'%(y,y+3,y),1.1,PL)
    s+=L([(32,29),(32,43)],1,PL)
    s+=PA('M37 41Q43 41 43 46L37 47Z',1.3,INK,Wc['soot'])
    s+=PA('M36 43L38 42',.001)
    s+=PA('M32 43Q33 46 36 47',.9,PL)
    for cx,cy,rx,ry,a in((20,18,9,4.5,-25),(43,17,9,4.5,25),(32,12,8,4,0)):
        s+=T(E(0,0,rx,ry,Wc['sap'],k=.5,w=1.4,step=2)+L([(-rx,0),(rx,0)],.8,INK),'translate(%s %s) rotate(%s)'%(cx,cy,a))
    return s

@dev('jute','raw_material')
def _():
    s=''
    s+=S('M13 24L41 24L51 18L51 40L41 46L13 46Z',Wc['ochre'],(13,18,51,46),k=.55,w=1.6,step=2)
    s+=S('M13 24L23 18L51 18L41 24Z',Wc['land'],hatch=False,w=1.5)
    s+=L([(41,24),(41,46)],1.4)
    for y in (29,34,39,44):
        s+=L([(14,y),(40,y)],.7,SOFT)
    for x in (18,24,30,36):
        s+=L([(x,25),(x,45)],.7,SOFT)
    for x in (20,30):
        s+=L([(x,24),(x,46)],2.2,Wc['umber'])+L([(x,24),(x+10,18)],2.2,Wc['umber'])
    s+=L([(41,29),(51,23)],.7,SOFT)+L([(41,35),(51,29)],.7,SOFT)
    return s

@dev('guano','raw_material')
def _():
    s=''
    s+=S('M9 50Q14 36 24 33Q32 29 40 33Q50 37 55 50Z',Wc['land'],(9,29,55,50),k=.4,w=1.7,step=2)
    s+=PA('M18 46Q24 40 30 43M32 40Q38 36 44 41M26 37Q32 34 36 37',.9,SOFT)
    # seabird on top
    s+=S('M21 32Q20 24 27 21Q33 20 38 24L45 21L41 27Q42 33 36 33Z',PL,(20,20,45,34),k=.5,w=1.5,step=1.9)
    s+=C(26,19,3.4,PL,hatch=False,w=1.4)+L([(22.8,18.5),(18,20)],1.6,Wc['gamboge'])+C(26.3,18.6,.6,INK,hatch=False,w=.5)
    s+=PA('M27 26Q33 28 38 25',.9,SOFT)
    s+=L([(29,33),(29,36)],1.2)+L([(34,33),(34,36)],1.2)
    return s

@dev('gold','luxury')
def _():
    s=''
    s+=L([(10,50.5),(54,50.5)],1,SOFT)
    def ing(x,y,w,h=8):
        return S('M%s %sL%s %sL%s %sL%s %sZ'%(x+2,y,x+w-2,y,x+w,y+h,x,y+h),Wc['gilt'],(x,y,x+w,y+h),k=.5,w=1.6,step=1.9)+L([(x+4,y+2.4),(x+w-5,y+2.4)],1,PL)
    s+=ing(11,41,22)+ing(35,41,16)
    s+=ing(18,32,22)
    s+=C(44,31,6.5,Wc['gilt'],k=.5,w=1.6)+C(44,31,4.3,Wc['gilt'],hatch=False,w=.9)
    s+=L([(41,29),(43,27.5)],1,PL)
    return s

# ---- revisions after review ----
@dev('raw_cotton','raw_material',True)
def _():
    s=''
    cs=[(22,29,7.5),(32,23,8.5),(42,29,7.5),(27,35,7.5),(37,35,7.5)]
    for x,y,r in cs: s+='<circle cx="%s" cy="%s" r="%s" fill="none" stroke="%s" stroke-width="3.4"/>'%(x,y,r,INK)
    for x,y,r in cs: s+='<circle cx="%s" cy="%s" r="%s" fill="%s"/>'%(x,y,r,PL)
    s+=PA('M19 33Q21 36 25 35',.8,SOFT)+PA('M30 27Q33 30 37 28',.8,SOFT)
    s+=PA('M36 42Q43 41 46 35',.8,SOFT)+PA('M33 43.5Q41 44.5 45 38.5',.8,SOFT)+PA('M44 31Q48 29 49 25',.8,SOFT)
    # husk: four pointed bracts
    s+=S('M16 38Q21 40 24 43L21 50Q17 45 16 38Z',Wc['umber'],(16,38,24,50),k=.3,w=1.5,step=1.9)
    s+=S('M48 38Q43 40 40 43L43 50Q47 45 48 38Z',Wc['umber'],(40,38,48,50),k=.3,w=1.5,step=1.9)
    s+=S('M22 41L32 46L42 41L40 50Q32 53 24 50Z',Wc['umber'],(22,41,42,53),k=.4,w=1.6,step=1.9)
    s+=L([(32,46),(32,51)],.9,PL)
    return s

@dev('rails','intermediate')
def _():
    s=''
    for i in range(6):
        x=12+i*8.6
        s+=R(x,20,4.6,24,Wc['umber'],r=1,k=.4,w=1.4,step=1.9)
    s+=R(8,24,48,4,FAINT,r=1.5,k=.4,w=1.5,step=1.9)
    s+=R(8,36,48,4,FAINT,r=1.5,k=.4,w=1.5,step=1.9)
    s+=L([(10,25.2),(54,25.2)],.8,PL)+L([(10,37.2),(54,37.2)],.8,PL)
    return T(s,'rotate(-24 32 32)')

@dev('paper','intermediate')
def _():
    s=''
    s+=P([(14,29),(22,22),(50,22),(42,29)],PL,hatch=False,w=1.5)
    s+=R(14,29,28,18,PL,k=.5,w=1.6,step=2)
    for y in range(32,47,3): s+=L([(15,y),(41,y)],.8,SOFT)
    s+=S('M42 29L50 22L50 40L42 47Z',PD,(42,22,50,47),k=.1,w=1.5,step=1.8)
    for y in range(33,46,3): s+=L([(43,y-1),(49,y-7)],.7,SOFT)
    s+=L([(24,24.5),(46,24.5)],.8,SOFT)
    s+=R(26,29,5,18,Wc['prussian'],hatch=False,w=1.3)
    return s

import re
_src=open(__file__).read()
