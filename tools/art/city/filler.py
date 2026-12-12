#!/usr/bin/env python3 -I
"""Town filler elevations (64x48) and street furniture. Writes client/assets/city/filler/*.svg"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'buildings'))
from lib import *
OUT = os.path.join(HERE, '..', '..', '..', 'client', 'assets', 'city', 'filler')
os.makedirs(OUT, exist_ok=True)
G = 44  # ground line

def ground(s, x1=2, x2=62):
    s.l(x1, G, x2, G, 1.2)
    x = x1 + 2
    while x < x2 - 1:
        s.l(x, G + 1.2, x - 1.4, G + 2.8, .4, SOFT); x += 3
    return s

def terrace_row():
    s = S(64, 48)
    n = 5; x0 = 4; w = 11.2
    s.r(x0, 20, n * w, 24, BRICK, 1.2)
    for yy in range(23, 43, 3): s.l(x0 + .6, yy, x0 + n * w - .6, yy, FAINT, .25)
    s.p([(x0 - 1.5, 20), (x0 + 1, 13), (x0 + n * w - 1, 13), (x0 + n * w + 1.5, 20)], SLATE, 1.2)
    s.hr(x0 + n * w - 7, 20, 7, 24, step=1.8, sw=.4)
    for i in range(n):
        x = x0 + i * w
        if i: s.l(x, 20, x, 44, .7)
        s.r(x + 1.8, 24, 3.2, 4.4, GLASS, .6); s.r(x + 6.2, 24, 3.2, 4.4, GLASS, .6)
        s.r(x + 6.0, 33, 3.6, 11, TIMBER, .7); s.r(x + 1.6, 34, 3.2, 4, GLASS, .6)
        if i % 2 == 0 or i == 4:
            s.r(x + 3.2, 8.5, 3.2, 5, BRICK, .8); s.r(x + 2.7, 7, 4.2, 1.6, STONE2, .6)
    ground(s=s, x1=2, x2=62) if False else None
    ground(s)
    return s

def church():
    s = S(64, 48)
    # nave
    s.r(16, 26, 42, 18, STONE, 1.2)
    s.hr(50, 26, 8, 18, step=1.8, sw=.4)
    s.p([(14, 26), (37, 17), (60, 26)], SLATE, 1.2)
    for x in (22, 31, 40, 49): s.arch(x, 30, 4, 10, GLASS, .7)
    s.l(16, 26, 58, 26, .6)
    # tower
    s.r(3, 16, 14, 28, STONE, 1.2)
    s.hr(12, 16, 5, 28, step=1.8, sw=.4)
    s.p([(2, 16), (10, 3), (18, 16)], SLATE, 1.2)
    s.l(10, 3, 10, .6, .9); s.l(8.6, 1.8, 11.4, 1.8, .7)
    s.r(6.5, 19, 7, 8, IRON, .7); s.l(10, 19, 10, 27, .5)
    s.c(10, 31, 2.2, PAPERF, .7); s.l(10, 31, 10, 29.6, .4); s.l(10, 31, 11.2, 31, .4)
    s.arch(7.6, 35, 4.8, 9, TIMBER, .7)
    ground(s)
    return s

def market_hall():
    s = S(64, 48)
    s.r(6, 20, 52, 24, STONE, 1.2)
    s.hr(50, 20, 8, 24, step=1.8, sw=.4)
    s.p([(3, 20), (13, 11), (51, 11), (61, 20)], SLATE, 1.2)
    # cupola
    s.r(27, 6, 10, 5, STONE2, .9); s.p([(26, 6), (32, 1.6), (38, 6)], SLATE, .9); s.l(32, 1.6, 32, .3, .6)
    for i in range(6):
        x = 9 + i * 8
        s.arch(x, 28, 5.4, 16, IRON, .8)
    s.l(6, 26, 58, 26, .6)
    ground(s)
    return s

def chapel():
    s = S(64, 48)
    s.r(14, 22, 36, 22, BRICK, 1.2)
    for yy in range(25, 43, 3): s.l(14.6, yy, 49.4, yy, FAINT, .25)
    s.hr(43, 22, 7, 22, step=1.8, sw=.4)
    s.p([(11, 22), (32, 9), (53, 22)], SLATE, 1.2)
    s.p([(20, 22), (32, 14.5), (44, 22)], STONE2, .8)   # pediment
    s.c(32, 19, 1.8, GLASS, .6)
    s.arch(18, 27, 5, 11, GLASS, .7); s.arch(41, 27, 5, 11, GLASS, .7)
    s.arch(28.2, 32, 7.6, 12, TIMBER, .8); s.l(32, 34, 32, 44, .5)
    ground(s)
    return s

def tree():
    s = S(24, 32)
    s.l(12, 30, 12, 18, 1.2); s.l(9, 30.5, 15, 30.5, .8)
    s.c(12, 12, 9.5, GREEN, 1.1)
    s.d("M16 5.5 Q21 10 19 16 M13 8 Q17.5 12 16 18 M18 4.5 Q22 8 21.5 11", None, .5, SOFT)
    return s

def lamp():
    s = S(16, 32)
    s.l(8, 31, 8, 11, 1.3); s.l(5.5, 31, 10.5, 31, .9)
    s.r(6.4, 26, 3.2, 1.6, SLATE, .5)
    s.p([(5.2, 11), (10.8, 11), (9.6, 4.5), (6.4, 4.5)], FIRE, .9)
    s.p([(4.6, 4.5), (8, 1.4), (11.4, 4.5)], SLATE, .8)
    s.l(8, 11, 8, 4.5, .4)
    return s

def cart():
    s = S(32, 24)
    s.p([(5, 8), (26, 8), (24, 15), (7, 15)], TIMBER, 1)
    for x in (10, 15, 20): s.l(x, 8.4, x, 14.6, .4)
    s.p([(7, 8), (24, 8), (22, 5), (9, 5)], ("#C3913A", .65), .8)  # load of hay/sacks
    s.l(26, 12, 31, 9, .9); s.l(5, 12, 1.5, 14, .7)
    s.c(11, 17.5, 4.4, None, 1); s.c(11, 17.5, 1, TIMBER, .6)
    s.c(22, 17.5, 4.4, None, 1); s.c(22, 17.5, 1, TIMBER, .6)
    for cx in (11, 22):
        s.l(cx - 4.2, 17.5, cx + 4.2, 17.5, .4); s.l(cx, 13.3, cx, 21.7, .4)
    s.l(2, 22, 30, 22, .8)
    return s

for name, f in dict(terrace_row=terrace_row, church=church, market_hall=market_hall, chapel=chapel,
                    tree=tree, lamp=lamp, cart=cart).items():
    open(os.path.join(OUT, name + '.svg'), 'w').write(f().svg())
print('filler ok')
