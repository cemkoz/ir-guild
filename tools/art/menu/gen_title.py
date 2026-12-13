"""title_vignette.svg 1920x1080: Pennine valley c.1780. Run: python3 gen_title.py  (writes client/assets/menu/)."""
import math, random, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from objs import *

W, H = 1920, 1080
g = Svg(W, H, seed=7)
rnd = random.Random(11)
YH = 468


def interp(pts, x):
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        if x0 <= x <= x1:
            t = (x - x0) / (x1 - x0); t = t * t * (3 - 2 * t); return y0 + (y1 - y0) * t
    return pts[-1][1]


def D(C): return 'M' + ' L'.join(f'{f(x)},{f(y)}' for x, y in C)


def hachure(P_top, lo=.12, maxlen=46, step=6, col=IS, sw=.6, jit=1.5):
    """Short strokes hanging from a crest; longer where the slope falls away to the right (shade side)."""
    segs = []
    for i in range(2, len(P_top) - 2):
        x, y = P_top[i]
        sl = (P_top[i + 2][1] - P_top[i - 2][1]) / max(1, (P_top[i + 2][0] - P_top[i - 2][0]))
        if sl > lo:
            L = min(maxlen, 5 + sl * 40 + rnd.uniform(0, 8)); segs.append((x, y + 3, x + sl * 3 + rnd.uniform(-jit, jit), y + 3 + L))
        elif sl < -lo * 2.5:
            L = min(maxlen * .35, 3 + abs(sl) * 9); segs.append((x, y + 3, x, y + 3 + L))
    g.lines(segs, col, sw)


def contours(top, dys, xs, col=IS):
    for dy in dys:
        g.path(D([(x, interp(top, x) + dy) for x in xs]), 'none', col, .45, 'stroke-dasharray="16 7 5 7"')


def wall(pts):
    C = catmull(pts, 8)
    g.path(D(C), 'none', IS, 1.8); g.path(D(C), 'none', PD, .9)


# ---------------------------------------------------------------- 1 sky
g.rect(0, 0, W, YH + 40, PL, None)
segs = []; y = 30.0
while y < YH + 20:
    sp = 5 + 36 * max(0, 1 - y / YH) ** 2.4
    if y < 300:
        x = rnd.uniform(-200, W); ln = rnd.uniform(150, 700) * (1 + y / 150)
        segs.append((max(0, x), y, min(W, x + ln), y))
        x = rnd.uniform(-200, W); segs.append((max(0, x), y + sp * .5, min(W, x + ln * .6), y + sp * .5))
    else: segs.append((rnd.uniform(-30, 20), y, W + 20, y))
    y += sp
g.lines(segs, PRU, .34)
cloud(g, 110, 190, 1.35); cloud(g, 1560, 140, 1.15); cloud(g, 1770, 270, .8); cloud(g, 400, 330, .75)
for bx_, by_, bs_ in ((1400, 250, 1.0), (1440, 232, .8), (1470, 262, .9), (560, 230, .8), (610, 215, .7)):
    g.path(f'M{bx_ - 9 * bs_},{by_ + 2 * bs_}q{4.5 * bs_},{-7 * bs_} {9 * bs_},{0}q{4.5 * bs_},{-7 * bs_} {9 * bs_},{2 * bs_}', 'none', INK, 1.2)
cloud(g, 1120, 388, .55); cloud(g, 260, 60, .7)

# ---------------------------------------------------------------- 2 far hills (sea wash)
RA = ridge([(0, 424), (160, 398), (340, 412), (560, 432), (800, 448), (1040, 440), (1250, 414), (1440, 392), (1620, 372), (1780, 386), (1920, 366)])
g.poly(RA + [(W, 520), (0, 520)], SEA, None)
hachure(RA, lo=.04, maxlen=26, col=IF, sw=.55)
g.path(D(RA), 'none', INK, 1.1)
for dy in (14, 28):
    g.path(D([(x, y + dy) for x, y in RA[::3]]), 'none', IF, .45, 'stroke-dasharray="14 9 3 9"')

# ---------------------------------------------------------------- 3 ground + procedural field patchwork
g.poly([(0, YH + 8), (W, YH + 8), (W, H), (0, H)], LAND, None)


def PM(u, v):
    sc = .16 + 1.3 * v
    return 960 + u * 330 * sc + 34 * sc * math.sin(5.1 * v + u * .8) + 60 * sc * math.sin(2.3 * v + u * 1.7), YH + 612 * v ** 1.38 + 16 * sc * math.sin(u * 1.1 + 3 * v)


vedges = [0, .05, .11, .19, .29, .41, .55, .71, .88, 1.1]
cells = []
for r in range(len(vedges) - 1):
    ue = [-3.6 + rnd.uniform(0, .6)]
    while ue[-1] < 3.8: ue.append(ue[-1] + rnd.uniform(.9, 1.9))
    for c in range(len(ue) - 1): cells.append((ue[c], ue[c + 1], vedges[r], vedges[r + 1]))
kinds = [('meadow', SAP, 3), ('meadow2', LAND, 4), ('crop', PD, 2), ('plough', LAND, 3), ('meadow3', SAP, 2), ('pasture', '#8A9650', 0), ('hay', PD, 2)]
wsum = sum(k[2] for k in kinds)


def pick():
    t = rnd.uniform(0, wsum)
    for k in kinds:
        t -= k[2]
        if t <= 0: return k
    return kinds[0]


def edge(u0, v0, u1, v1, n=6): return [PM(u0 + (u1 - u0) * i / n, v0 + (v1 - v0) * i / n) for i in range(n + 1)]


for (ua, ub, va, vb) in cells:
    kn = pick()
    top = edge(ua, va, ub, va); bot = edge(ua, vb, ub, vb)
    P = top + bot[::-1]
    if min(p[0] for p in P) > W + 60 or max(p[0] for p in P) < -60: continue
    g.poly(P, kn[1], None)
    vm = (va + vb) / 2; sc = .16 + 1.3 * vm
    if kn[0] in ('plough', 'crop', 'hay'):
        nl = max(3, int((5 + 22 * vm) * (2 if kn[0] == 'crop' else 1))); segs = []
        for i in range(1, nl):
            t = i / nl; a = PM(ua, va + (vb - va) * t); b = PM(ub, va + (vb - va) * t); segs.append((a[0], a[1], b[0], b[1]))
        g.lines(segs, IF if kn[0] != 'crop' else OCH, .4 + .2 * sc)
    elif False: pass
    else:
        if kn[1] == SAP and vm > .1: g.hatch(P, 38 + 20 * (ua > 0), 3.6 - 1.2 * vm, IS, .32)
        tf = []
        for i in range(int(2 + 200 * (ub - ua) * sc * (vb - va))):
            x, y = PM(rnd.uniform(ua, ub), rnd.uniform(va, vb))
            tf += [(x - 2.2 * sc, y, x, y - 3.6 * sc), (x, y - 3.6 * sc, x + 2.2 * sc, y)]
        g.lines(tf, IS if kn[1] == SAP else IF, .5)
    hr = .8 + 3.0 * vm ** .8
    for e in (top, bot, [top[0], bot[0]], [top[-1], bot[-1]]):
        if rnd.random() < .78:
            if vm < .12: g.path(D(e), 'none', IS, .8)
            else: hedge(g, e, step=hr * 2.3, r=hr)

# ---------------------------------------------------------------- 4 hills
LB = ridge([(-20, 372), (110, 336), (290, 322), (460, 352), (610, 410), (760, 478), (900, 540)])
FL = list(zip([900, 760, 600, 440, 280, 120, -20], [540, 560, 578, 596, 612, 628, 640]))
g.poly(LB + FL, LAND, None)
g.poly([(x, y) for x, y in zip([-20, 110, 290, 440, 600, 760, 900], [470, 440, 428, 450, 500, 530, 540])] + FL, SAP, None)
g.hatch(LB[40:] + [(900, 560), (400, 600)], 68, 4.4, IS, .38)
hachure(LB, lo=.03, maxlen=70, col=INK, sw=.55)
contours(LB, range(26, 190, 26), [x for x, _ in LB if x < 880][::3])
g.path(D(LB), 'none', INK, 1.4)
wall([(30, 470), (180, 452), (360, 468), (560, 520)]); wall([(10, 560), (200, 548), (420, 566), (700, 548)])
for sx_, sy_ in ((250, 430), (290, 440), (330, 428), (520, 500), (480, 508), (140, 520)): sheep(g, sx_, sy_, 1.2)
g.path(D(FL), 'none', INK, 1.0)

RB = ridge([(1300, 478), (1420, 420), (1560, 362), (1700, 336), (1820, 326), (1940, 338)])
FR = [(1940, 586), (1780, 560), (1620, 536), (1470, 520), (1360, 512), (1300, 504)]
g.poly(RB + FR, LAND, None)
g.hatch(RB[14:] + [(1940, 586), (1500, 520)], 68, 4.4, IS, .36)
g.poly([(1300, 504), (1360, 512), (1470, 520), (1620, 536), (1780, 560), (1940, 586), (1940, 520), (1780, 480), (1600, 452), (1450, 450), (1330, 470)], SAP, None)
hachure(RB, lo=.02, maxlen=80, col=INK, sw=.55)
contours(RB, range(24, 150, 24), [x for x, _ in RB][::3])
g.path(D(RB), 'none', INK, 1.4)
for ws in ([(1330, 506), (1420, 468), (1560, 452), (1700, 470), (1900, 500)], [(1500, 520), (1560, 470), (1640, 450)], [(1700, 535), (1730, 480), (1790, 440), (1900, 420)]): wall(ws)
for sx_, sy_ in ((1520, 482), (1550, 490), (1760, 505), (1800, 512), (1650, 470)): sheep(g, sx_, sy_, 1.0)
g.path(D(FR), 'none', INK, 1.0)

# ---------------------------------------------------------------- 5 distant town with smoke
tw = [(1385, 552, 'c'), (1420, 548, 'c'), (1455, 556, 'g'), (1490, 550, 'c'), (1600, 556, 'c'), (1640, 552, 'g'), (1675, 558, 'c'),
      (1715, 554, 'c'), (1752, 560, 'g'), (1400, 574, 'c'), (1440, 580, 'g'), (1475, 576, 'c'), (1510, 582, 'c'), (1590, 584, 'g'),
      (1630, 580, 'c'), (1668, 586, 'c'), (1706, 582, 'g'), (1745, 588, 'c'), (1790, 566, 'c')]
tw.sort(key=lambda t: t[1])
for x, y, k in tw:
    house(g, x, y, 1.3 * (24 + (x * 7 % 9)), 1.3 * (14 + (x % 5)), roof=[UMB, SOOT, MAD, UMB][int(x) % 4], gable=(k == 'g'), wall=[PL, PD, PL][int(x) % 3])
church(g, 1545, 556, 1.6)
g.rect(1766, 520, 7, 36, PD, INK, .8); g.hatch([(1770, 520), (1773, 520), (1773, 556), (1770, 556)], 60, 1.6, IS, .4)
smoke(g, 1770, 514, 6, 1.0, 1.0); smoke(g, 1428, 536, 3, .7, 1.1); smoke(g, 1650, 539, 3, .7, 1.0)
for x in (1560, 1580, 1330, 1370): tree(g, x, 560 + (x % 3) * 4, .8)


# ---------------------------------------------------------------- 5b rolling knolls (break up the plain, give relief)
def knoll(cx, cy_, rx, ry, fill=SAP, walls=2, trees=6, sheepn=3, seed=1):
    rr_ = random.Random(seed)
    top = [(cx - rx + 2 * rx * i / 60, cy_ - ry * math.sqrt(max(0, 1 - ((2 * i / 60 - 1)) ** 2)) * (1 + .07 * math.sin(i * .5))) for i in range(61)]
    g.poly(top + [(cx + rx, cy_ + 400), (cx - rx, cy_ + 400)], fill, None)
    g.hatch(top[24:] + [(cx + rx, cy_ + 60), (cx + rx * .1, cy_ + 60)], 70, 4.2, IS, .38)
    hachure(top, lo=.06, maxlen=60, col=INK, sw=.5)
    for k in range(1, 5):
        g.path(D([(x, y + k * ry * .22 * (1 - abs((x - cx) / rx) ** 2)) for x, y in top[4:-4:2]]), 'none', IS, .45, 'stroke-dasharray="14 6 4 6"')
    g.path(D(top), 'none', INK, 1.3)
    for w in range(walls):
        yy = cy_ - ry * (.62 - .3 * w)
        wall([(cx - rx * (.7 - .2 * w), yy + 40 + w * 20), (cx - rx * .2, yy), (cx + rx * .3, yy + 10), (cx + rx * .8, yy + 70 + w * 20)])
    for i in range(sheepn): sheep(g, cx + rr_.uniform(-rx * .4, rx * .4), cy_ - ry * rr_.uniform(.2, .55), 1.3)
    for i in range(trees):
        x = cx + rr_.uniform(-rx * .8, rx * .8); y = cy_ - ry * rr_.uniform(.0, .45) * (1 - abs((x - cx) / rx) ** 2) * 1.0
        tree(g, x, y + 20, rr_.uniform(.9, 1.5))


knoll(210, 1020, 400, 270, seed=3, trees=4, fill=SAP)
knoll(1790, 905, 360, 200, seed=5, trees=5, sheepn=4, fill=LAND)
# woodland in the middle distance
for i in range(26):
    tree(g, 880 + rnd.uniform(0, 190), 538 + rnd.uniform(-8, 26), .5 + rnd.random() * .15)
for i in range(18):
    tree(g, 1480 + rnd.uniform(0, 140), 660 + rnd.uniform(-10, 40), .75 + rnd.random() * .2)

# ---------------------------------------------------------------- 6 canal
CK = [(-20, 692), (200, 674), (420, 657), (640, 641), (850, 623), (1000, 606), (1100, 592)]
cy = lambda x: interp(CK, x)
cxs = list(range(-20, 1101, 12))
cc = [(x, cy(x)) for x in cxs]
poly_c, cl, cr = ribbon(cc, 15, 8)
tp, _, _ = ribbon([(x, cy(x) + 20 - x * .004) for x in cxs], 4.2, 2.4)
g.poly(tp, PE, IF, .7)
hedge(g, [(x, cy(x) + 36 - x * .006) for x in cxs], step=7, r=3.2)
hedge(g, [(x, cy(x) - 17 + x * .004) for x in cxs], step=7, r=3.0)
g.poly(poly_c, SEA, INK, 1.3)
g.hatch(poly_c, 0, 3.2, PRU, .4)
bx, by = 1100, 592
g.poly([(bx - 8, by - 9), (bx + 46, by - 12), (bx + 52, by + 10), (bx - 8, by + 9)], SEA, INK, 1.2)
g.embed('buildings/warehouse.svg', bx + 34, by - 66, 84)
for i in range(3): g.rect(bx + 62 + i * 8, by + 8 - i * 4, 8, 6, PD, INK, .7)

# ---------------------------------------------------------------- 7 river
RK = [(1170, 478), (1215, 520), (1180, 565), (1230, 615), (1300, 665), (1330, 735), (1334, 795), (1385, 870), (1470, 940), (1545, 1010), (1590, 1100)]
rc = catmull(RK, 12)
poly_r, rl, rr = ribbon(rc, 1.5, 46)
g.poly(poly_r, SEA, INK, 1.4)
g.hatch(poly_r, 0, 4.0, PRU, .4)
g.path(D(rl), 'none', INK, 1.4); g.path(D(rr), 'none', INK, 1.4)
for i in range(6, len(rc) - 4, 5):
    x, y = rc[i]; hw = 1.5 + 44.5 * i / (len(rc) - 1)
    if hw > 8: g.lines([(x - hw * .5, y, x - hw * .1, y), (x + hw * .1, y + 5, x + hw * .45, y + 5)], PL, 1.0)
for i in range(8, len(rl), 8): tree(g, rl[i][0] - 12, rl[i][1] + 6, .6 + .6 * i / len(rl))
g.lines([(1300, 782, 1360, 784), (1300, 786, 1360, 788), (1302, 790, 1359, 791)], PL, 1.4)
g.lines([(1300, 778, 1360, 780)], INK, 1.8)

# ---------------------------------------------------------------- 8 turnpike
RD = [(560, 1100), (640, 1010), (740, 950), (860, 912), (980, 890), (1050, 842), (1074, 774), (1108, 716), (1170, 676), (1255, 656)]
rdc = catmull(RD, 12)
rp, rll, rrr = ribbon(rdc, 16, 4)
g.poly(rp, PD, INK, 1.2)
g.hatch(rp, 0, 3, IF, .35)
g.path(D(rdc), 'none', IF, .6, 'stroke-dasharray="4 6"')
hedge(g, [(x, y - 4) for x, y in rll[6:-6]], step=8, r=3.6)
rp2, _, _ = ribbon(catmull([(1255, 656), (1345, 640), (1430, 606), (1500, 575), (1540, 562)], 10), 4.0, 2.2)
g.poly(rp2, PD, INK, 1.0)
bridge(g, 1306, 640, 74, 24, 2)

# ---------------------------------------------------------------- 9 water mill
mx, my = 1215, 846
g.add(f'<g transform="translate({mx},{my}) scale(1.32) translate({-mx},{-my})">')
body = [(mx - 66, my - 84), (mx + 66, my - 84), (mx + 66, my), (mx - 66, my)]
g.poly(body, PD, INK, 1.6)
g.hatch(body, 0, 5, IF, .45)
g.hatch([(mx + 36, my - 84), (mx + 66, my - 84), (mx + 66, my), (mx + 36, my)], 62, 2.2, IS, .5)
roof = [(mx - 74, my - 83), (mx - 28, my - 130), (mx + 28, my - 130), (mx + 74, my - 83)]
g.poly(roof, SOOT, INK, 1.6); g.hatch(roof, 0, 3, INK, .45)
for r_ in range(3):
    for c_ in range(5):
        wx = mx - 52 + c_ * 26; wyy = my - 72 + r_ * 22
        g.rect(wx - 4, wyy, 8, 12, SOOT, INK, .8); g.lines([(wx, wyy, wx, wyy + 12)], PD, .6)
g.rect(mx - 12, my - 24, 24, 24, UMB, INK, 1.0); g.lines([(mx, my - 24, mx, my)], INK, .8)
g.rect(mx - 6, my - 146, 12, 18, PD, INK, 1.0); g.poly([(mx - 8, my - 146), (mx, my - 156), (mx + 8, my - 146)], SOOT, INK, 1.0)
g.lines([(mx + 30, my - 130, mx + 30, my - 142), (mx + 30, my - 142, mx + 46, my - 142), (mx + 46, my - 142, mx + 46, my - 132)], INK, 1.8)
wx_, wy_, wr = mx + 92, 826, 40
g.circ(wx_, wy_, wr, UMB, INK, 1.6); g.circ(wx_, wy_, wr - 7, PD, INK, 1.0)
g.lines([(wx_ + math.cos(a) * (wr - 7), wy_ + math.sin(a) * (wr - 7), wx_ - math.cos(a) * (wr - 7), wy_ - math.sin(a) * (wr - 7)) for a in [k * math.pi / 8 for k in range(8)]], INK, 1.3)
g.lines([(wx_ + math.cos(a) * (wr - 7), wy_ + math.sin(a) * (wr - 7), wx_ + math.cos(a) * (wr + 1), wy_ + math.sin(a) * (wr + 1)) for a in [k * math.pi / 8 + .2 for k in range(16)]], INK, 2.6)
g.circ(wx_, wy_, 5, INK, INK, 1)
g.rect(wx_ - 34, wy_ - wr - 9, 44, 6, UMB, INK, 1.0); g.lines([(wx_ - 30, wy_ - wr - 6, wx_ + 6, wy_ - wr - 6)], PRU, 1.4)
g.lines([(wx_ - 30, wy_ - wr - 3, wx_ - 30, wy_ - wr + 16)], INK, 1.6)
g.lines([(wx_ + 6, wy_ - wr - 3, wx_ + 8, wy_ - wr + 8), (wx_ + 10, wy_ - wr - 3, wx_ + 13, wy_ - wr + 6)], PRU, 1.2)
g.path(f'M{wx_ - 44},{wy_ + 30}q22,14 50,14', 'none', PL, 1.4)
g.rect(mx - 96, my - 12, 26, 12, PD, INK, .9); g.hatch([(mx - 96, my - 12), (mx - 70, my - 12), (mx - 70, my), (mx - 96, my)], 60, 2.4, IS, .4)
figure(g, mx - 52, my + 14, .9, coat=MAD)
tree(g, mx - 110, my + 8, 1.3); tree(g, 1100, 880, 1.2)
g.lines([(mx - 70, my + 3, mx + 70, my + 3)], IS, 1.2)
g.add('</g>')

# ---------------------------------------------------------------- 10 boat, horse, wagon
bxx = 740; byy = cy(bxx) + 1.5
narrowboat(g, bxx, byy, 1.25, 1)
hx = 940; hy = cy(hx) + 25 - hx * .004
g.path(f'M{f(bxx + 36 * 1.25)},{f(byy - 28 * 1.25)}Q{f((bxx + hx) / 2)},{f(hy - 14)} {f(hx + 12)},{f(hy - 31 * 1.0)}', 'none', INK, .9)
horse(g, hx, hy, 1.0, 1, UMB)
figure(g, hx - 34, hy, 1.1, coat=PRU)
wagon(g, 800, 932, 1.6, 1, sl=.2)

# ---------------------------------------------------------------- 11 trees, foreground
for x, y, s in [(560, 606, .55), (590, 612, .5), (640, 618, .5), (980, 600, .5), (1040, 592, .45), (940, 700, .8), (990, 720, .85), (1030, 700, .7), (780, 790, 1.1), (650, 830, 1.4)]: tree(g, x, y, s)
for x, y, s, k in [(1800, 1010, 2.6, 'round'), (1700, 1040, 2.2, 'round'), (1880, 930, 2.0, 'tall'), (1620, 1070, 1.9, 'round')]: tree(g, x, y, s, SAP, k)
hedge(g, [(1400, 1060), (1500, 1058), (1640, 1066)], step=11, r=6)
tf = []
for i in range(120):
    x = rnd.uniform(0, W); y = rnd.uniform(1000, 1075); s_ = rnd.uniform(.9, 1.6)
    tf += [(x - 3 * s_, y, x - .5 * s_, y - 6 * s_), (x, y, x, y - 7 * s_), (x + 3 * s_, y, x + .5 * s_, y - 6 * s_)]
g.lines(tf, IS, .7)
for x, y, s in [(70, 1000, 1.8), (300, 1040, 1.5), (470, 1055, 1.3)]: tree(g, x, y, s)

out = os.path.join(HERE, '../../../client/assets/menu/title_vignette.svg')
open(out, 'w').write(g.out())
print('ok', len(g.b), 'elements', os.path.getsize(out) // 1024, 'KB')
