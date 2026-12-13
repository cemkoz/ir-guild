#!/usr/bin/env python3 -I
"""Era editions of the Britain map (same boundaries as the UI kits, EraKit.cs): britain_1815/1848/1880.svg from
britain.svg (the 1770 copperplate edition). Coast, relief and layout are unchanged; the title cartouche, frame weight
and sea tint change. The client draws the title inside layout title_slot (ellipse rx 137, ry 92 at 1340,330), so
each cartouche keeps a clear paper field at least that big."""
import math, os, re
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'client', 'assets', 'map')
INK, SOFT, PL, GILT, MAD, PRUS, SEA = "#2B2420", "#5A4E44", "#F7F1E3", "#B08D3C", "#8E2F3A", "#2F4F6F", "#B7C6C4"
CX, CY, RX, RY = 1340, 330, 150, 105
x0, y0, x1, y1 = CX - RX - 10, CY - RY - 4, CX + RX + 10, CY + RY + 4

def steel():   # 1815-1847: rectangular tablet, thick-thin rule, fan corners
    o = [f'<rect x="{x0-10}" y="{y0-10}" width="{x1-x0+20}" height="{y1-y0+20}" fill="{PL}" stroke="{INK}" stroke-width="5"/>',
         f'<rect x="{x0-2}" y="{y0-2}" width="{x1-x0+4}" height="{y1-y0+4}" fill="none" stroke="{INK}" stroke-width="1.2"/>']
    for (cx, cy, a0) in ((x0, y0, 0), (x1, y0, 90), (x1, y1, 180), (x0, y1, 270)):
        for k in range(0, 91, 9):
            a = math.radians(a0 + k)
            o.append(f'<line x1="{cx}" y1="{cy}" x2="{cx+34*math.cos(a):.1f}" y2="{cy+34*math.sin(a):.1f}" stroke="{SOFT}" stroke-width=".7"/>')
        o.append(f'<circle cx="{cx}" cy="{cy}" r="5" fill="{INK}"/>')
    return o

def victorian():   # 1848-1879: gilt and madder Gothic frame with quatrefoil corners
    o = [f'<rect x="{x0-16}" y="{y0-16}" width="{x1-x0+32}" height="{y1-y0+32}" fill="{MAD}" stroke="{INK}" stroke-width="2"/>',
         f'<rect x="{x0-9}" y="{y0-9}" width="{x1-x0+18}" height="{y1-y0+18}" fill="none" stroke="{GILT}" stroke-width="5"/>',
         f'<path d="M{x0},{y1} V{y0+40} Q{x0},{y0} {CX},{y0-2} Q{x1},{y0} {x1},{y0+40} V{y1} Z" fill="{PL}" stroke="{INK}" stroke-width="1.6"/>']
    for (cx, cy) in ((x0-12, y0-12), (x1+12, y0-12), (x1+12, y1+12), (x0-12, y1+12)):
        for a in (0, 90, 180, 270):
            o.append(f'<circle cx="{cx+7*math.cos(math.radians(a)):.1f}" cy="{cy+7*math.sin(math.radians(a)):.1f}" r="7" fill="{GILT}" stroke="{INK}" stroke-width="1"/>')
        o.append(f'<circle cx="{cx}" cy="{cy}" r="3" fill="{INK}"/>')
    return o

def poster():   # 1880-: flat Prussian block, dot-screen band, gilt squares
    o = [f'<rect x="{x0-14}" y="{y0-14}" width="{x1-x0+28}" height="{y1-y0+28}" fill="{PRUS}" stroke="{INK}" stroke-width="1.5"/>',
         f'<rect x="{x0}" y="{y0}" width="{x1-x0}" height="{y1-y0}" fill="{PL}" stroke="{INK}" stroke-width="1.5"/>']
    for x in range(x0 + 8, x1 - 4, 9):
        o.append(f'<circle cx="{x}" cy="{y1-10}" r="1.6" fill="{PRUS}"/>')
    for (cx, cy) in ((x0-7, y0-7), (x1+7, y0-7), (x1+7, y1+7), (x0-7, y1+7)):
        o.append(f'<rect x="{cx-5}" y="{cy-5}" width="10" height="10" fill="{GILT}"/>')
    return o

EDITIONS = {1815: (steel, 5.0, INK, "#B4C4C2"), 1848: (victorian, 4.5, MAD, "#AEC0BF"), 1880: (poster, 6.0, PRUS, "#B0C6CA")}
base = open(os.path.join(D, 'britain.svg')).read()
for era, (cart, fw, fc, sea) in EDITIONS.items():
    s = re.sub(r'<g id="cartouche">.*?</g>', '<g id="cartouche">' + "".join(cart()) + '</g>', base, count=1, flags=re.S)
    s = s.replace(f'fill="{SEA}"/></g>', f'fill="{sea}"/></g>', 1)
    s = re.sub(r'(<g id="frame"><rect [^>]*?)stroke="#2B2420" stroke-width="3.5"', rf'\1stroke="{fc}" stroke-width="{fw}"', s, count=1)
    open(os.path.join(D, f'britain_{era}.svg'), 'w').write(s)
    print('britain', era, len(s) // 1024, 'kB')
