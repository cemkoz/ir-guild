"""start_merchant/start_gentry (480x280) and prospectus_* (360x220). Run: python3 gen_cards.py"""
import math, os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from objs import *
OUT = os.path.join(HERE, '../../../client/assets/menu')


def save(g, name): open(os.path.join(OUT, name), 'w').write(g.out())


def frame(g, w, h, sky=PL):
    g.rect(0, 0, w, h, sky, None)


def border(g, w, h):
    g.rect(1, 1, w - 2, h - 2, None, INK, 2)
    g.rect(5, 5, w - 10, h - 10, None, INK, .6)


def bale(g, x, y, w=26, h=16):
    g.rect(x, y - h, w, h, PD, INK, 1.0)
    g.hatch([(x + w * .6, y - h), (x + w, y - h), (x + w, y), (x + w * .6, y)], 60, 2, IS, .45)
    g.lines([(x + w * .3, y - h, x + w * .3, y), (x + w * .62, y - h, x + w * .62, y), (x, y - h * .5, x + w, y - h * .5)], INK, .8)


def cobbles(g, x0, y0, x1, y1, rnd, base=PE):
    g.rect(x0, y0, x1 - x0, y1 - y0, base, None)
    segs = []; y = y0 + 4; r = 0
    while y < y1:
        segs.append((x0, y, x1, y)); x = x0 + (r % 2) * 6
        while x < x1: segs.append((x, y, x + rnd.uniform(-1, 1), y + (4 + (y - y0) * .06))); x += 8 + (y - y0) * .14
        y += 4 + (y - y0) * .08; r += 1
    g.lines(segs, IF, .5)


def skylines(g, w, y1, rnd, y0=6):
    segs = []; y = y0
    while y < y1:
        x = rnd.uniform(-60, w); segs.append((max(0, x), y, min(w, x + rnd.uniform(80, 300)), y)); y += 8 + (y1 - y) * .0
    g.lines(segs, PRU, .35)


# ----------------------------------------------------------------------------- merchant street 480x280
def merchant():
    g = Svg(480, 280, 21); r = random.Random(4)
    frame(g, 480, 280); skylines(g, 480, 120, r)
    cloud(g, 330, 56, .6)
    # row of distant roofs / chimneys
    for i, (x, w, h) in enumerate([(0, 60, 70), (58, 52, 86), (110, 70, 64), (350, 60, 80), (408, 72, 96)]):
        P = [(x, 220 - h), (x + w, 220 - h), (x + w, 222), (x, 222)]
        g.poly(P, PD if i % 2 else PE, INK, 1.0); g.hatch(P, 0, 4, IF, .4)
        for k in range(int(w // 16)):
            for m in range(int(h // 22)): g.rect(x + 7 + k * 16, 220 - h + 9 + m * 22, 6, 9, SOOT, None)
    smoke(g, 436, 108, 4, .8); g.rect(430, 100, 8, 12, PD, INK, .8)
    # warehouse (left) and counting house (right) from the building kit
    g.embed('buildings/warehouse.svg', -6, 40, 250)
    g.embed('buildings/counting_house.svg', 232, 76, 232)
    cobbles(g, 0, 216, 480, 280, r)
    g.lines([(0, 216, 480, 216)], INK, 1.2)
    # kerb and gutter
    g.lines([(0, 244, 480, 240)], IS, .8)
    # bales, barrels, cart, figures
    for x, y in ((250, 240), (276, 240), (263, 224)): bale(g, x, y)
    for x, y in ((40, 252), (68, 252), (54, 236)): bale(g, x, y, 30, 18)
    # handcart
    g.rect(150, 238, 56, 8, UMB, INK, 1.0); g.circ(165, 252, 9, PL, INK, 1.2); g.circ(165, 252, 1.6, INK, INK)
    g.lines([(206, 242, 232, 232), (150, 242, 140, 228)], INK, 1.5)
    bale(g, 158, 238, 24, 15); bale(g, 184, 238, 22, 13)
    figure(g, 120, 258, 1.9, coat=PRU); figure(g, 330, 252, 1.7, coat=MAD); figure(g, 352, 256, 1.8, coat=SOOT)
    # lamp post
    g.lines([(318, 222, 318, 176)], INK, 2.2); g.rect(313, 166, 10, 12, PL, INK, 1.0)
    border(g, 480, 280); return g


# ----------------------------------------------------------------------------- gentry estate 480x280
def gentry():
    g = Svg(480, 280, 22); r = random.Random(5)
    frame(g, 480, 280); skylines(g, 480, 150, r)
    cloud(g, 80, 50, .7); cloud(g, 360, 40, .55)
    # far hills with pit headframe
    R = ridge([(0, 150), (90, 128), (200, 140), (320, 122), (420, 130), (480, 118)])
    g.poly(R + [(480, 190), (0, 190)], SEA, None)
    g.lines([(x, y + 3, x + 1, y + 3 + min(18, 4 + abs(R[i + 2][1] - y) * 2)) for i, (x, y) in enumerate(R[:-2]) if i % 2 == 0], IF, .5)
    g.path('M' + ' L'.join(f'{f(x)},{f(y)}' for x, y in R), 'none', INK, 1.1)
    # headframe on right hill
    hx, hy = 404, 132
    g.lines([(hx - 12, hy, hx - 2, hy - 38), (hx + 12, hy, hx + 2, hy - 38), (hx - 8, hy - 12, hx + 8, hy - 12), (hx - 5, hy - 24, hx + 5, hy - 24), (hx - 2, hy - 38, hx + 2, hy - 38)], INK, 2)
    g.circ(hx, hy - 40, 7, PL, INK, 1.4); g.circ(hx, hy - 40, 1.5, INK, INK)
    g.lines([(hx, hy - 33, hx, hy)], INK, .8); g.rect(hx + 12, hy - 10, 16, 10, SOOT, INK, 1.0); g.rect(hx + 22, hy - 24, 5, 14, PD, INK, 1.0)
    smoke(g, hx + 25, hy - 28, 4, .7)
    # lawns
    g.poly([(0, 170), (480, 164), (480, 280), (0, 280)], SAP, None)
    g.hatch([(0, 170), (480, 164), (480, 280), (0, 280)], 40, 4.2, IS, .32)
    # parkland / estate farm fields right
    for P, c in (([(300, 168), (480, 164), (480, 200), (290, 204)], LAND), ([(290, 204), (480, 200), (480, 236), (270, 240)], GAM)):
        g.poly(P, c, None); g.hatch(P, 8, 3.6, OCH if c == GAM else IF, .45)
    hedge(g, [(300, 168), (290, 204), (270, 240), (250, 280)], 7, 3.2); hedge(g, [(290, 204), (385, 202), (480, 200)], 7, 3.0)
    g.embed('buildings/farm.svg', 330, 130, 120)
    # country house
    g.embed('buildings/country_house.svg', 40, 76, 230)
    # drive and avenue
    g.poly([(150, 214), (176, 214), (260, 280), (110, 280)], PD, INK, 1.0)
    g.hatch([(150, 214), (176, 214), (260, 280), (110, 280)], 0, 3, IF, .4)
    for x, y, s in ((100, 232, 1.3), (200, 228, 1.2), (60, 250, 1.5), (258, 255, 1.6)): tree(g, x, y, s)
    for x, y in ((330, 226), (350, 232), (360, 220)): sheep(g, x, y, 1.6)
    figure(g, 162, 232, 1.5, coat=PRU)
    border(g, 480, 280); return g


# ----------------------------------------------------------------------------- prospectus 360x220
def pframe(seed):
    g = Svg(360, 220, seed); g.rect(0, 0, 360, 220, PL, None); return g


def parrow(g, x, y, w=22):
    g.lines([(x, y, x + w, y), (x + w - 6, y - 5, x + w, y), (x + w - 6, y + 5, x + w, y)], INK, 2)


def p_house():
    g = pframe(31)
    g.rect(0, 0, 360, 220, PD, None)
    for i in range(0, 360, 12): g.lines([(i, 0, i, 220)], PE, .5)
    # two portrait ovals (man, woman) + crest between, and a small child silhouette
    for x, sil in ((22, 'silhouette_man_1770'), (212, 'silhouette_woman_1770')):
        g.embed(f'dynasty/frames/{sil}.svg', x + 20, 40, 90, 112)
        g.embed('dynasty/frames/portrait_oval_copperplate_1770.svg', x, 24, 126, 157)
    g.embed('dynasty/crest/examples/crest_ex1_cog_pale.svg', 138, 54, 84, 84)
    g.lines([(120, 100, 138, 96), (222, 96, 240, 100)], GILT, 2)
    # ribbon plate under the crest
    g.path('M130,150 H230 L238,158 L230,166 H130 L122,158 Z', PL, INK, 1.3)
    g.lines([(136, 158, 224, 158)], IF, .8)
    border(g, 360, 220); return g


def p_making():
    g = pframe(32)
    g.rect(0, 150, 360, 70, PD, None); g.lines([(0, 150, 360, 150)], INK, 1.0)
    g.hatch([(0, 150), (360, 150), (360, 220), (0, 220)], 0, 5, IF, .35)
    y = 120
    seq = [('goods/raw_cotton.svg', 34), ('buildings/spinning_mill.svg', 62), ('goods/cotton_yarn.svg', 34), ('buildings/weaving_shed.svg', 62), ('goods/cotton_cloth.svg', 34)]
    x = 28
    for i, (p, w) in enumerate(seq):
        h = w * (96 / 128 if p.startswith('b') else 1)
        g.embed(p, x, y - h + (10 if p.startswith('b') else 16), w); x += w
        if i < 4: parrow(g, x + 3, y - 12, 16); x += 22
    # batch crates under the middle: dots to say "in batches"
    for k in range(5): g.rect(70 + k * 44, 172, 28, 16, PL, INK, 1.0); g.lines([(70 + k * 44, 180, 98 + k * 44, 180), (84 + k * 44, 172, 84 + k * 44, 188)], IS, .6)
    border(g, 360, 220); return g


def p_moving():
    g = pframe(33)
    g.rect(0, 0, 360, 220, LAND, None)
    # sea in the lower left corner
    sea = [(0, 150), (60, 164), (110, 200), (130, 220), (0, 220)]
    g.poly(sea, SEA, INK, 1.0); g.hatch(sea, 0, 4, PRU, .4)
    # hills hachure
    for hx, hy in ((250, 56), (300, 44), (330, 70)):
        g.path(f'M{hx - 30},{hy + 22}Q{hx},{hy - 18} {hx + 30},{hy + 22}', 'none', INK, 1.0)
        g.lines([(hx - 20 + i * 5, hy + 2 + abs(i - 4) * 1.5, hx - 18 + i * 5, hy + 20) for i in range(9)], IS, .5)
    # river (prussian) flowing to sea
    rv = catmull([(180, 0), (170, 40), (200, 80), (168, 120), (140, 160), (110, 200)], 8)
    g.path('M' + ' L'.join(f'{f(x)},{f(y)}' for x, y in rv), 'none', INK, 7); g.path('M' + ' L'.join(f'{f(x)},{f(y)}' for x, y in rv), 'none', SEA, 4.6)
    # canal (straight-ish, with lock ticks) between towns A and B
    A, B = (60, 70), (300, 150)
    cn = catmull([A, (130, 92), (200, 110), (260, 136), B], 8)
    g.path('M' + ' L'.join(f'{f(x)},{f(y)}' for x, y in cn), 'none', INK, 6.5); g.path('M' + ' L'.join(f'{f(x)},{f(y)}' for x, y in cn), 'none', SEA, 4)
    for k in (9, 24):
        x, y = cn[k]; g.lines([(x - 1, y - 6, x - 1, y + 6), (x + 3, y - 6, x + 3, y + 6)], INK, 1.2)
    # turnpike road, dashed, crossing river by a bridge
    rd = catmull([A, (110, 120), (170, 150), (230, 176), B], 8)
    g.path('M' + ' L'.join(f'{f(x)},{f(y)}' for x, y in rd), 'none', INK, 4.4); g.path('M' + ' L'.join(f'{f(x)},{f(y)}' for x, y in rd), 'none', PD, 2.6)
    g.path('M' + ' L'.join(f'{f(x)},{f(y)}' for x, y in rd), 'none', IF, .7, 'stroke-dasharray="5 4"')
    # towns
    for (x, y), s in ((A, 1.0), (B, 1.2)):
        g.circ(x, y, 11 * s, PL, INK, 1.6); g.circ(x, y, 7 * s, None, INK, .7)
        house(g, x - 3, y + 4, 10, 7, UMB, True, False); house(g, x + 4, y + 5, 8, 6, MAD, False, False)
    # barge and wagon markers
    bx, by = cn[16]
    g.poly([(bx - 14, by - 11), (bx + 14, by - 11), (bx + 10, by - 4), (bx - 10, by - 4)], UMB, INK, 1.1); g.rect(bx - 6, by - 17, 12, 6, PD, INK, .9)
    wx, wy = rd[20]
    g.rect(wx - 10, wy - 16, 20, 9, PD, INK, 1.0); g.circ(wx - 6, wy - 6, 4, PL, INK, 1.0); g.circ(wx + 6, wy - 6, 4, PL, INK, 1.0)
    # compass rose (small)
    g.circ(326, 36, 14, PL, INK, 1.2); g.poly([(326, 20), (330, 36), (326, 52), (322, 36)], INK, INK, .5); g.lines([(310, 36, 342, 36)], INK, .8)
    border(g, 360, 220); return g


def p_prices():
    g = pframe(34)
    g.rect(0, 0, 360, 220, PD, None)
    # open ledger page (left)
    g.poly([(18, 28), (160, 24), (160, 196), (18, 198)], PL, INK, 1.4)
    for i in range(11):
        y = 44 + i * 14; g.lines([(26, y, 152, y - .3)], PE, .8)
    g.lines([(100, 28, 100, 196), (130, 28, 130, 196)], MAD, .7)
    r = random.Random(3)
    for i in range(10):
        y = 40 + i * 14
        g.lines([(30, y + 6, 30 + r.uniform(22, 50), y + 6)], IS, 1.3)
        g.lines([(104, y + 6, 104 + r.uniform(8, 20), y + 6)], INK, 1.3); g.lines([(134, y + 6, 134 + r.uniform(6, 15), y + 6)], INK, 1.3)
    g.lines([(26, 36, 152, 36)], INK, 1.2)
    # chart card (right)
    g.rect(176, 28, 166, 124, PL, INK, 1.3)
    for i in range(1, 5): g.lines([(184, 28 + i * 24, 336, 28 + i * 24)], IF, .5, 'stroke-dasharray="3 4"')
    pts = [(188, 110), (206, 96), (224, 104), (242, 84), (260, 92), (278, 70), (296, 78), (314, 56), (332, 62)]
    g.poly(pts, None, MAD, 2.2, close=False)
    g.circ(332, 62, 4, MAD, INK, 1.2)
    pts2 = [(188, 128), (206, 122), (224, 126), (242, 118), (260, 122), (278, 114), (296, 118), (314, 108), (332, 112)]
    g.poly(pts2, None, PRU, 1.6, close=False, extra='stroke-dasharray="6 3"')
    g.lines([(184, 144, 336, 144), (184, 144, 184, 34)], INK, 1.2)
    # coin stack + scale
    for i in range(5): g.rect(190, 190 - i * 6, 30, 6, GILT, INK, 1.0)
    g.circ(260, 176, 12, GILT, INK, 1.2); g.circ(260, 176, 8, None, INK, .6)
    g.lines([(300, 168, 300, 196), (284, 196, 316, 196), (284, 170, 316, 170)], INK, 1.6)
    g.path('M284,170 q-6,12 0,12 q6,0 0,-12 M316,170 q-6,12 0,12 q6,0 0,-12', PL, INK, 1.2)
    border(g, 360, 220); return g


def p_knowing():
    g = pframe(35)
    g.rect(0, 0, 360, 220, PD, None)
    # newspaper (slightly rotated)
    g.add('<g transform="rotate(-5 120 110)">')
    g.rect(30, 22, 170, 176, PL, INK, 1.4)
    g.rect(40, 32, 150, 22, INK, None); g.lines([(60, 43, 170, 43)], PL, 3)
    g.lines([(40, 60, 190, 60)], INK, 1)
    r = random.Random(8)
    for c in range(3):
        x = 42 + c * 50
        g.rect(x, 66, 44, 36, PE, None); g.hatch([(x, 66), (x + 44, 66), (x + 44, 102), (x, 102)], 45, 2.4, IS, .5)
        for i in range(8): g.lines([(x, 110 + i * 10, x + 44 - r.uniform(0, 14), 110 + i * 10)], IS, 1.1)
    g.add('</g>')
    # letter with wax seal
    g.add('<g transform="rotate(7 270 120)">')
    L = [(206, 70), (336, 70), (336, 190), (206, 190)]
    g.poly(L, PL, INK, 1.4)
    g.poly([(206, 70), (271, 128), (336, 70)], PD, INK, 1.2)
    g.lines([(206, 190, 262, 136), (336, 190, 280, 136)], IF, .8)
    g.circ(271, 124, 12, MAD, INK, 1.3); g.circ(271, 124, 7, None, PL, .8)
    g.add('</g>')
    # quill
    g.path('M300,38 C320,20 346,12 352,16 C348,30 330,48 300,62 Z', PL, INK, 1.2)
    g.lines([(304, 58, 346, 20), (296, 66, 290, 74)], INK, 1)
    border(g, 360, 220); return g


def p_time():
    g = pframe(36)
    g.rect(0, 0, 360, 220, PD, None)
    # bracket clock (left)
    cx, cy, R = 108, 104, 70
    g.circ(cx, cy, R + 10, UMB, INK, 1.6); g.circ(cx, cy, R, PL, INK, 1.4); g.circ(cx, cy, R - 8, None, INK, .6)
    for i in range(12):
        a = i * math.pi / 6; r0 = R - 16 if i % 3 == 0 else R - 12
        g.lines([(cx + math.sin(a) * r0, cy - math.cos(a) * r0, cx + math.sin(a) * (R - 6), cy - math.cos(a) * (R - 6))], INK, 2.2 if i % 3 == 0 else 1.2)
    g.lines([(cx, cy, cx + math.sin(2.1) * 34, cy - math.cos(2.1) * 34)], INK, 3.4)
    g.lines([(cx, cy, cx + math.sin(.2) * 52, cy - math.cos(.2) * 52)], INK, 2.2)
    g.circ(cx, cy, 4, GILT, INK, 1.1)
    g.rect(cx - 16, cy + R + 10, 32, 12, UMB, INK, 1.2)
    # almanac page (right)
    g.poly([(204, 34), (340, 30), (342, 190), (206, 194)], PL, INK, 1.4)
    g.rect(212, 40, 122, 20, MAD, None); g.lines([(226, 50, 320, 50)], PL, 3)
    for rr_ in range(5):
        for c in range(7):
            x = 214 + c * 17; y = 70 + rr_ * 22
            g.rect(x, y, 15, 19, PL if not (rr_ == 2 and c == 3) else GAM, INK, .7)
            g.lines([(x + 3, y + 6, x + 10, y + 6)], IF, 1)
    g.circ(337, 40, 0.1, None, None)
    # sun and moon
    g.circ(172, 40, 11, GAM, INK, 1.2)
    for i in range(8):
        a = i * math.pi / 4; g.lines([(172 + math.cos(a) * 14, 40 + math.sin(a) * 14, 172 + math.cos(a) * 19, 40 + math.sin(a) * 19)], INK, 1.2)
    border(g, 360, 220); return g


if __name__ == '__main__':
    save(merchant(), 'start_merchant.svg'); save(gentry(), 'start_gentry.svg')
    for n, fn in (('house', p_house), ('making', p_making), ('moving', p_moving), ('prices', p_prices), ('knowing', p_knowing), ('time', p_time)):
        save(fn(), f'prospectus_{n}.svg')
    print('ok')
