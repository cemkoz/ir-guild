"""Small engraved objects. All take an Svg and a position (base point) and scale."""
import math
from lib import *


def cloud(g, x, y, s=1.0, base=PL):
    bumps = [(0, 0, 26), (30, -10, 34), (66, -4, 28), (96, 4, 22), (-26, 6, 20)]
    for dx, dy, r in bumps:
        g.circ(x + dx * s, y + dy * s, r * s, base, INK, 1.0)
    # flat underside + re-cover inner outlines
    g.rect(x - 48 * s, y + 8 * s, 168 * s, 14 * s, base, None)
    for dx, dy, r in bumps:
        g.circ(x + dx * s, y + dy * s, r * s - 1.2, base, None)
    g.path(f'M{f(x - 44 * s)},{f(y + 22 * s)}H{f(x + 116 * s)}', 'none', INK, 1.0)
    for i in range(6):
        yy = y + (11 + i * 2.2) * s
        g.lines([(x - 40 * s + i * 7 * s, yy, x + 112 * s - i * 9 * s, yy)], IF, .55)


def smoke(g, x, y, n=5, s=1.0, drift=1.0):
    for i in range(n):
        r = (3.5 + i * 1.7) * s
        g.circ(x + i * 8 * s * drift, y - i * 10 * s, r, PL, IS, .8)


def tree(g, x, y, s=1.0, fill=SAP, kind='round'):
    g.lines([(x, y, x, y - 12 * s)], INK, 2.2 * s)
    if kind == 'tall':
        P = [(x - 6 * s, y - 8 * s), (x - 8 * s, y - 24 * s), (x - 3 * s, y - 40 * s), (x, y - 46 * s), (x + 4 * s, y - 38 * s), (x + 8 * s, y - 22 * s), (x + 6 * s, y - 8 * s)]
        g.poly(P, fill, INK, 1.0)
        g.hatch(P, 70, 3 * s + .5, IS, .5)
        return
    cs = [(-8, -20, 9), (6, -24, 10), (0, -32, 9), (-11, -30, 8), (10, -14, 8), (-3, -14, 9)]
    for dx, dy, r in cs: g.circ(x + dx * s, y + dy * s, r * s, fill, INK, .9)
    for dx, dy, r in cs: g.circ(x + dx * s, y + dy * s, r * s - 1, fill, None)
    for dx, dy, r in cs[:3]: g.path(f'M{f(x + (dx - r * .5) * s)},{f(y + (dy + r * .6) * s)}q{f(r * .5 * s)},{f(r * .5 * s)} {f(r * s)},0', 'none', INK, .7)
    segs = [(x + (-4 + i * 3.4) * s, y + (-10 - i * .3) * s, x + (-1 + i * 3.4) * s, y + (-4) * s) for i in range(4)]
    g.lines(segs, IS, .6)


def hedge(g, C, step=8, r=3.2, fill=SAP):
    """Hedge along polyline C: one outline chain + one fill chain (round-capped dashes make scallops)."""
    d = 'M' + ' L'.join(f'{f(x)},{f(y - r * .6)}' for x, y in C)
    dash = f'stroke-dasharray="0.01 {f(max(step, r * 1.3))}"'
    g.add(f'<path d="{d}" fill="none" stroke="{INK}" stroke-width="{f(2 * r + 1.5)}" {dash}/>')
    g.add(f'<path d="{d}" fill="none" stroke="{fill}" stroke-width="{f(2 * r)}" {dash}/>')


def house(g, x, y, w=24, h=14, roof=UMB, gable=False, chim=True, wall=PL):
    """Cottage elevation, base centre (x,y)."""
    hr = h * .55
    g.rect(x - w / 2, y - h, w, h, wall, INK, .9)
    if gable:
        P = [(x - w / 2 - 1, y - h), (x, y - h - hr * 1.4), (x + w / 2 + 1, y - h)]
    else:
        P = [(x - w / 2 - 1.5, y - h + .5), (x - w / 2 + 3, y - h - hr), (x + w / 2 - 3, y - h - hr), (x + w / 2 + 1.5, y - h + .5)]
    g.poly(P, roof, INK, .9)
    g.hatch(P, 0, 2.4, INK, .4)
    g.hatch([(x + w * .18, y - h), (x + w / 2, y - h), (x + w / 2, y), (x + w * .18, y)], 60, 2, IS, .4)
    n = max(1, int(w // 9))
    for i in range(n):
        wx = x - w / 2 + (i + .5) * w / n
        g.rect(wx - 1.4, y - h * .72, 2.8, h * .34, SOOT, None)
    if chim: g.rect(x + w * .22, y - h - hr - 4, 3, 6, PD, INK, .6)


def church(g, x, y, s=1.0):
    g.rect(x - 22 * s, y - 14 * s, 44 * s, 14 * s, PL, INK, .9)
    P = [(x - 23 * s, y - 14 * s), (x - 19 * s, y - 20 * s), (x + 19 * s, y - 20 * s), (x + 23 * s, y - 14 * s)]
    g.poly(P, SOOT, INK, .9)
    g.rect(x + 12 * s, y - 34 * s, 11 * s, 34 * s, PD, INK, .9)
    g.poly([(x + 11 * s, y - 34 * s), (x + 17.5 * s, y - 56 * s), (x + 24 * s, y - 34 * s)], SOOT, INK, .9)
    g.rect(x + 15.5 * s, y - 30 * s, 4 * s, 7 * s, SOOT, None)
    g.hatch([(x + 18 * s, y - 34 * s), (x + 23 * s, y - 34 * s), (x + 23 * s, y), (x + 18 * s, y)], 60, 2, IS, .4)
    for i in range(3): g.path(f'M{f(x + (-16 + i * 9) * s)},{f(y - 2 * s)}v{f(-7 * s)}a{f(2 * s)},{f(2 * s)} 0 0 1 {f(4 * s)},0v{f(7 * s)}', SOOT, None)


def horse(g, x, y, s=1.0, d=1, col=UMB):
    """Side-on horse walking; (x,y) = ground under the belly centre; d = +1 facing right."""
    def P(*v): return ' '.join(f'{f(x + d * v[i] * s)},{f(y + v[i + 1] * s)}' for i in range(0, len(v), 2))
    legs = [(-12, -17, -14, -1), (-7, -17, -4, -1), (9, -17, 6, -1), (13, -19, 17, -1)]
    for a, b, c, e in legs:
        g.lines([(x + d * a * s, y + b * s, x + d * c * s, y + e * s)], INK, 3.0 * s + .6)
    for a, b, c, e in legs:
        g.lines([(x + d * a * s, y + b * s, x + d * c * s, y + e * s)], col, 2.0 * s)
    for a, b, c, e in legs: g.lines([(x + d * c * s, y + e * s, x + d * (c + .5) * s, y + 1.6 * s)], INK, 3.0 * s)
    g.path(f'M{P(-16, -27)}C{P(-24, -24, -22, -10, -19, -4)}', 'none', INK, 1.5 * s)  # tail
    body = (f'M{P(-16, -27)}C{P(-12, -31, 4, -32, 12, -29)}'
            f'L{P(19, -43)}L{P(21, -46)}L{P(22.5, -43)}L{P(32, -35)}C{P(33, -33, 31, -31, 29, -32)}'
            f'L{P(21, -33)}L{P(16, -22)}C{P(10, -16, -8, -15, -14, -20)}C{P(-17, -23, -17, -25, -16, -27)}Z')
    g.path(body, col, INK, .9)
    g.path(f'M{P(14, -29)}L{P(20, -42)}', 'none', INK, 1.4 * s)  # mane
    g.path(f'M{P(15, -33)}q{f(d * 5 * s)},{f(7 * s)} {f(d * 3 * s)},{f(13 * s)}', 'none', INK, .9 * s + .4)  # collar
    g.lines([(x + d * -8 * s, y - 24 * s, x + d * 8 * s, y - 22 * s)], IS, .5)


def figure(g, x, y, s=1.0, coat=PRU, d=1, hat=True):
    g.lines([(x - 1.5 * s, y, x - 1.5 * s, y - 7 * s), (x + 1.5 * s, y, x + 1.5 * s, y - 7 * s)], INK, 1.8 * s)
    g.poly([(x - 3.5 * s, y - 6 * s), (x - 2.5 * s, y - 17 * s), (x + 2.5 * s, y - 17 * s), (x + 3.5 * s, y - 6 * s)], coat, INK, .7)
    g.circ(x, y - 20 * s, 2.5 * s, PD, INK, .7)
    if hat: g.rect(x - 2.3 * s, y - 26 * s, 4.6 * s, 4 * s, INK, None)


def narrowboat(g, x, y, s=1.0, d=1):
    """Horse-drawn narrow boat; (x,y) waterline centre. Length 120*s."""
    def X(v): return x + d * v * s
    hull = [(X(-60), y - 6 * s), (X(60), y - 6 * s), (X(66), y - 9 * s), (X(66), y - 4 * s), (X(56), y + 4 * s), (X(-52), y + 4 * s), (X(-60), y)]
    g.poly([(X(-62), y - 10 * s), (X(66), y - 10 * s), (X(56), y + 5 * s), (X(-54), y + 5 * s)], UMB, INK, 1.1)
    g.hatch([(X(-62), y - 10 * s), (X(66), y - 10 * s), (X(56), y + 5 * s), (X(-54), y + 5 * s)], 0, 2.2, INK, .4)
    g.lines([(X(-60), y - 5 * s, X(62), y - 5 * s)], OCH, 1.6 * s)
    # cargo: tarpaulined load
    cp = [(X(-14), y - 10 * s), (X(-12), y - 19 * s), (X(46), y - 19 * s), (X(48), y - 10 * s)]
    g.poly(cp, PD, INK, 1.0)
    g.hatch(cp, 80, 3, IS, .5)
    g.lines([(X(6), y - 19 * s, X(6), y - 10 * s), (X(28), y - 19 * s, X(28), y - 10 * s)], INK, .8)
    # cabin
    g.poly([(X(-56), y - 10 * s), (X(-56), y - 24 * s), (X(-26), y - 24 * s), (X(-24), y - 10 * s)], MAD, INK, 1.0)
    g.rect(X(-58) if d > 0 else X(-24), y - 26 * s, 34 * s, 3 * s, SOOT, INK, .8)
    g.rect(X(-46) - (4 * s if d < 0 else 0), y - 20 * s, 5 * s, 5 * s, PL, INK, .6)
    g.lines([(X(-30), y - 24 * s, X(-30), y - 32 * s)], INK, 1.6 * s)
    g.lines([(X(-31), y - 32 * s, X(-29), y - 32 * s)], INK, 1.8 * s)
    figure(g, X(-66), y - 4 * s, .55 * s, coat=SOOT, hat=True)
    # tow mast + wake
    g.lines([(X(36), y - 19 * s, X(36), y - 28 * s)], INK, 1.0)
    for i in range(4):
        yy = y + (7 + i * 3) * s
        g.lines([(X(-50 + i * 6), yy, X(52 - i * 5), yy)], PRU, .7)


def wagon(g, x, y, s=1.0, d=1, sl=0.0):
    """Covered carrier's wagon + tandem pair; (x,y) = ground line under wagon centre; wagon 80*s long."""
    def X(v): return x + d * v * s
    # wheels
    for cx, r in ((-22, 15), (26, 12)):
        wx, wy = X(cx), y - r * s
        g.circ(wx, wy, r * s, PL, INK, 1.3)
        g.circ(wx, wy, r * s - 2.4 * s, None, INK, .7)
        g.lines([(wx + math.cos(a) * (r * s - 2.4 * s), wy + math.sin(a) * (r * s - 2.4 * s), wx - math.cos(a) * (r * s - 2.4 * s), wy - math.sin(a) * (r * s - 2.4 * s)) for a in (0, .52, 1.05, 1.57, 2.1, 2.62)], INK, .6)
        g.circ(wx, wy, 2 * s, UMB, INK, .7)
    bed = [(X(-38), y - 30 * s), (X(40), y - 30 * s), (X(38), y - 20 * s), (X(-36), y - 20 * s)]
    g.poly(bed, UMB, INK, 1.1)
    g.hatch(bed, 0, 2.2, INK, .4)
    g.lines([(X(-38), y - 30 * s, X(40), y - 30 * s)], INK, 1.8)
    # tilt (canvas cover)
    t = f'M{f(X(-34))},{f(y - 30 * s)}C{f(X(-36))},{f(y - 66 * s)} {f(X(34))},{f(y - 68 * s)} {f(X(36))},{f(y - 30 * s)}Z'
    g.path(t, PD, INK, 1.2)
    cid = g.uid('k'); g.defs.append(f'<clipPath id="{cid}"><path d="{t}"/></clipPath>')
    segs = ''.join(f'M{f(X(-36 + i * 6))},{f(y - 70 * s)}L{f(X(-36 + i * 6 + (2 if d > 0 else -2)))},{f(y - 30 * s)}' for i in range(13))
    g.add(f'<g clip-path="url(#{cid})"><path d="{segs}" stroke="{IS}" stroke-width=".5" fill="none"/></g>')
    g.lines([(X(-34), y - 44 * s, X(30), y - 44 * s)], IF, .5)
    figure(g, X(46), y - 18 * s, .55 * s, coat=MAD, d=d)
    # shafts and two horses in tandem
    g.lines([(X(40), y - 24 * s, X(100), y - 22 * s - sl * 100 * s)], INK, 1.4)
    horse(g, X(64), y - sl * 64 * s, .95 * s, d, UMB)
    horse(g, X(100), y - sl * 100 * s, .95 * s, d, SOOT)


def bridge(g, x, y, w=110, h=26, arches=2):
    """Stone bridge elevation across a river running behind it; (x,y) = deck centre-line, base at y+h."""
    deck = [(x - w / 2 - 14, y), (x + w / 2 + 14, y), (x + w / 2 + 10, y + h), (x - w / 2 - 10, y + h)]
    g.poly(deck, PD, INK, 1.3)
    g.hatch(deck, 0, 4, IF, .45)
    g.hatch([(x, y), (x + w / 2 + 14, y), (x + w / 2 + 10, y + h), (x, y + h)], 60, 2.4, IS, .5)
    seg = w / arches
    for i in range(arches):
        x0 = x - w / 2 + i * seg + 7
        g.path(f'M{f(x0)},{f(y + h)}V{f(y + h - 7)}A{f(seg / 2 - 7)},{f(h * .66)} 0 0 1 {f(x0 + seg - 14)},{f(y + h - 7)}V{f(y + h)}Z', SEA, INK, 1.0)
        g.path(f'M{f(x0 + 3)},{f(y + h - 7)}A{f(seg / 2 - 10)},{f(h * .5)} 0 0 1 {f(x0 + seg - 17)},{f(y + h - 7)}', 'none', IS, .6)
    g.rect(x - w / 2 - 14, y - 3, w + 28, 3.5, PE, INK, 1.0)
    g.lines([(x - w / 2 - 14 + i * 7, y - 3, x - w / 2 - 14 + i * 7, y) for i in range(int((w + 28) / 7) + 1)], INK, .5)


def sheep(g, x, y, s=1.0):
    g.circ(x, y - 3 * s, 3.4 * s, PL, INK, .6)
    g.circ(x + 3.6 * s, y - 3.6 * s, 1.5 * s, SOOT, INK, .4)
    g.lines([(x - 1.5 * s, y - 1 * s, x - 1.5 * s, y + .5 * s), (x + 1.5 * s, y - 1 * s, x + 1.5 * s, y + .5 * s)], INK, .6)
