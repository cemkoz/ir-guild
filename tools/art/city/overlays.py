#!/usr/bin/env python3 -I
"""Plot-state style samples (176x96, plot rect 160x80 at 8,8). Writes client/assets/city/overlays/*.svg"""
import os
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', '..', 'client', 'assets', 'city', 'overlays'); os.makedirs(OUT, exist_ok=True)
INK, SOFT, FAINT, PRUS, MAD, SOOT, GAMB, PL = "#2B2420", "#5A4E44", "#8C7E6E", "#2F4F6F", "#8E2F3A", "#4A4440", "#D9A936", "#F7F1E3"
R = 'x="8" y="8" width="160" height="80"'
HDR = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 176 96" width="176" height="96" stroke-linecap="round" stroke-linejoin="round">\n'
def flag(col):
    return (f'<g transform="translate(138,52) scale(1.7) translate(-6,-31)"><line x1="6" y1="31" x2="6" y2="3" stroke="{INK}" stroke-width="1.8"/>'
            f'<circle cx="6" cy="2.6" r="1.6" fill="#B08D3C" stroke="{INK}" stroke-width="1"/>'
            f'<polygon points="7,5 22,8 17,12 22,16 7,18" fill="{col}" stroke="{INK}" stroke-width="1.2"/></g>')
def ticks(col, w=3):
    d = ""
    for (x, y, dx, dy) in ((3, 3, 1, 1), (173, 3, -1, 1), (173, 93, -1, -1), (3, 93, 1, -1)):
        d += f"M{x},{y+dy*12} L{x},{y} L{x+dx*12},{y} "
    return f'<path d="{d}" fill="none" stroke="{col}" stroke-width="{w}"/>'
S = {
 'plot_vacant': f'<rect {R} fill="{GAMB}" fill-opacity=".20" stroke="{INK}" stroke-width="1.6" stroke-dasharray="7 5"/>',
 'plot_hover': f'<rect {R} fill="{PL}" fill-opacity=".25" stroke="{INK}" stroke-width="2"/>',
 'plot_selected': f'<rect {R} fill="{PRUS}" fill-opacity=".14" stroke="{PRUS}" stroke-width="2.4"/>' + ticks(PRUS),
 'plot_owned': f'<rect {R} fill="{MAD}" fill-opacity=".10" stroke="{MAD}" stroke-width="1.4"/>' + flag(MAD),
 'plot_rival': f'<rect {R} fill="{SOOT}" fill-opacity=".10" stroke="{SOOT}" stroke-width="2"/>' + flag(SOOT),
 'plot_unavailable': (f'<clipPath id="c"><rect {R}/></clipPath><rect {R} fill="{FAINT}" fill-opacity=".12"/>'
     '<path clip-path="url(#c)" d="' + "".join(f"M{k},88 L{k+80},8 " for k in range(-72, 170, 9)) + f'" stroke="{SOFT}" stroke-width="1" fill="none"/>'
     f'<rect {R} fill="none" stroke="{FAINT}" stroke-width="1.2"/>'),
}
for k, v in S.items():
    open(os.path.join(OUT, k + '.svg'), 'w').write(HDR + v + '\n</svg>\n')
print('overlays ok')
