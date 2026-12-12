#!/usr/bin/env python3 -I
"""Write city markers, link samples and decor symbols into client/assets/map/. Usage: make_symbols.py <out_dir>"""
import math, sys
OUT = sys.argv[1]
INK, SOFT, PAPER, PL, EDGE = "#2B2420", "#5A4E44", "#EFE6D2", "#F7F1E3", "#C9B892"
PRUS, MAD, GILT, OCH, SAP, UMB, LAND, SOOT, VERM = "#2F4F6F", "#8E2F3A", "#B08D3C", "#C3913A", "#6F7F3F", "#7A5434", "#DCD0AC", "#4A4440", "#B5432F"
def w(name, vb, body, size=None):
    W, H = vb
    open(f"{OUT}/{name}.svg", "w").write(
      f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{size[0] if size else W}" height="{size[1] if size else H}" '
      f'fill="none" stroke="{INK}" stroke-linecap="round" stroke-linejoin="round">\n{body}\n</svg>\n')
def hatch(x0, x1, y0, y1, step, dx, col=SOFT, sw=.8, op=1):
    return "".join(f'<line x1="{x:.1f}" y1="{y1}" x2="{x+dx:.1f}" y2="{y0}" stroke="{col}" stroke-width="{sw}" stroke-opacity="{op}"/>' for x in [x0 + i * step for i in range(int((x1 - x0) / step) + 1)])

# ---- city markers (48x48) --------------------------------------------
w("city_town", (48, 48),
  f'<circle cx="24" cy="24" r="9" fill="{PL}" stroke-width="2.4"/><circle cx="24" cy="24" r="3" fill="{INK}" stroke="none"/>')
w("city_borough", (48, 48),
  f'<circle cx="24" cy="24" r="13" fill="{PL}" stroke-width="2.4"/>'
  f'<path d="M24,11.5 L27.6,22 L20.4,22Z" fill="{MAD}" stroke-width="1.5"/>'
  f'<rect x="21" y="22" width="6" height="10" fill="{PL}" stroke-width="1.5"/>'
  f'<path d="M24,6.5 V11.5 M22.2,8.6 H25.8" stroke-width="1.3"/>'
  f'<path d="M25.2,23 V31 M26.4,23 V31" stroke="{SOFT}" stroke-width=".8"/>'
  f'<path d="M23,26 V28.5" stroke-width="1.5"/>')
tw = ""
for ang in (45, 135, 225, 315):
    x = 24 + 17 * math.sin(math.radians(ang)); y = 24 - 17 * math.cos(math.radians(ang))
    tw += (f'<circle cx="{x:.1f}" cy="{y:.1f}" r="4.6" fill="{EDGE}" stroke-width="1.6"/><circle cx="{x:.1f}" cy="{y:.1f}" r="1.6" fill="{INK}" stroke="none"/>')
w("city_great_town", (48, 48),
  f'<circle cx="24" cy="24" r="17" fill="{PL}" stroke-width="2.4"/>' + tw + f'<circle cx="24" cy="24" r="12" fill="none" stroke-width="1"/>'
  f'<rect x="17.5" y="22" width="13" height="8.5" fill="{PL}" stroke-width="1.5"/>'
  f'<path d="M17.5,22 V18.5 H20 V20 H22.5 V18.5 H25.5 V20 H28 V18.5 H30.5 V22" fill="{PL}" stroke-width="1.5"/>'
  f'<path d="M22.2,30.5 V26.5 a1.8,1.8 0 0 1 3.6,0 V30.5" fill="{INK}" stroke-width="1"/>')
w("city_metropolis", (48, 48),
  f'<circle cx="24" cy="24" r="21" fill="{PL}" stroke-width="2.4"/><circle cx="24" cy="24" r="17.4" stroke-width="1.2"/>'
  f'<path d="M12,33 H36" stroke-width="1.8"/>'
  f'<rect x="14" y="27" width="20" height="6" fill="{PL}" stroke-width="1.4"/>'
  f'<path d="M16,27 a8,8.5 0 0 1 16,0Z" fill="{GILT}" stroke-width="1.6"/>'
  f'<path d="M24,18.5 V14 M22.2,15.6 H25.8" stroke-width="1.5"/><rect x="22.5" y="16.5" width="3" height="2.2" fill="{PL}" stroke-width="1.1"/>'
  f'<path d="M20,27 V33 M24,27 V33 M28,27 V33" stroke="{SOFT}" stroke-width=".9"/>'
  f'<path d="M12.5,28 V33 M35.5,28 V33" stroke-width="1.2" stroke="{SOFT}"/>')
w("city_ring_selected", (48, 48), f'<circle cx="24" cy="24" r="21.5" stroke="{PRUS}" stroke-width="2"/>')
w("city_ring_hover", (48, 48), f'<circle cx="24" cy="24" r="21.5" stroke="{INK}" stroke-width="1.5"/>')

# ---- link samples (200x40) --------------------------------------------
w("link_road", (200, 40), f'<path d="M6,20 H194" stroke="{OCH}" stroke-width="5"/><path d="M6,20 H194" stroke="{PL}" stroke-width="1.8"/>')
ticks = "".join(f'<path d="M{x},14 V26" stroke="{PRUS}" stroke-width="1.6"/>' for x in range(18, 196, 24))
w("link_canal", (200, 40), f'<path d="M6,20 H194" stroke="{PRUS}" stroke-width="3"/>{ticks}')
w("link_coastal_sea", (200, 40), f'<path d="M6,20 H194" stroke="{PRUS}" stroke-width="2" stroke-dasharray="10 6"/>')
ties = "".join(f'<path d="M{x},14 V26" stroke="{INK}" stroke-width="1.6"/>' for x in range(10, 196, 8))
w("link_rail", (200, 40), f'{ties}<path d="M6,20 H194" stroke="{INK}" stroke-width="3"/>')

# ---- decor (32x32) -----------------------------------------------------
w("region_hatch_pattern", (32, 32),
  f'<rect x="1.5" y="1.5" width="29" height="29" fill="{LAND}" stroke-width="1.5" stroke-dasharray="5 2.5 1 2.5"/>'
  f'<g clip-path="url(#c)"><defs><clipPath id="c"><rect x="2" y="2" width="28" height="28"/></clipPath></defs>'
  f'{hatch(-30, 40, 2, 30, 3.2, 28)}</g>'
  f'<rect x="4" y="4" width="24" height="24" fill="none" stroke="{SOFT}" stroke-width=".6" stroke-dasharray="1 2"/>')
hach = ""
for i, x in enumerate(range(6, 28, 4)):
    ln = 16 - abs(x - 16) * .8
    hach += f'<path d="M{x},{26 - ln*.0:.0f} V{26 - ln:.0f}" stroke-width=".9"/>'
w("hills_hachure", (32, 32),
  f'<path d="M3,22 Q9,9 16,8 Q23,9 29,22" fill="{LAND}" stroke-width="1.6"/>'
  + "".join(f'<path d="M{x},{y0} L{x-1.5+ (x-16)*.05:.1f},{y1}" stroke="{SOFT}" stroke-width=".9"/>' for x, y0, y1 in
            [(9,15,21),(11.5,12.5,22),(14,10.5,23),(16,9.5,24),(18.5,10.5,23),(21,12.5,22),(23.5,15,21),(26,18,22),(6,18,22)]) +
  f'<path d="M7,26 H25" stroke-width="1.2" stroke-opacity=".6"/>')
def tree(x, y, r=5):
    return (f'<path d="M{x},{y+r+3} V{y+r-1}" stroke-width="1.5"/><circle cx="{x}" cy="{y}" r="{r}" fill="{SAP}" stroke-width="1.5"/>'
            f'<path d="M{x-r*.5:.1f},{y+r*.5:.1f} Q{x},{y+r*.9:.1f} {x+r*.6:.1f},{y-r*.1:.1f}" stroke="{SOFT}" stroke-width=".8"/>')
w("woodland", (32, 32), tree(9, 20, 5) + tree(22, 21, 5.5) + tree(15.5, 10, 5.5) + f'<path d="M3,29 H29" stroke-width="1" stroke-opacity=".6"/>')
w("canal_lock", (32, 32),
  f'<path d="M2,12 H9 M23,12 H30 M2,20 H9 M23,20 H30" stroke="{PRUS}" stroke-width="2"/>'
  f'<rect x="9" y="9" width="14" height="14" fill="{PRUS}" fill-opacity=".25" stroke-width="1.8"/>'
  f'<path d="M9,9 L13,16 L9,23 M23,9 L19,16 L23,23" stroke-width="1.6"/>'
  f'<path d="M16,4 V9 M16,23 V28" stroke-width="1.4"/><path d="M13.5,4 H18.5 M13.5,28 H18.5" stroke-width="1.4"/>')
w("port", (32, 32),
  f'<circle cx="16" cy="7" r="3.2" stroke-width="1.8" fill="{PL}"/><path d="M16,10.2 V26" stroke-width="2"/>'
  f'<path d="M10.5,14 H21.5" stroke-width="1.8"/><path d="M5,18 Q6,27 16,27 Q26,27 27,18" stroke-width="2"/>'
  f'<path d="M5,18 L8.5,19.8 M27,18 L23.5,19.8" stroke-width="1.8"/><path d="M3,29.5 Q6,28 9,29.5 T15,29.5 T21,29.5 T27,29.5" stroke="{PRUS}" stroke-width="1" />')
w("rail_junction", (32, 32),
  "".join(f'<path d="M{x},16.5 V23.5" stroke-width="1.2"/>' for x in (6, 11)) +
  "".join(f'<path d="M{x},{y}" stroke-width="1.2"/>' for x, y in []) +
  "".join(f'<path d="M{x},16.5 V23.5" stroke-width="1.2"/>' for x in (16, 21, 26)) +
  f'<path d="M3,20 H29" stroke-width="3"/>'
  f'<path d="M12,20 C19,20 20,10 27,7" stroke-width="3"/>'
  "".join(f'<path d="M{x-1.6:.1f},{y+1.2:.1f} L{x+1.6:.1f},{y-1.2:.1f}" stroke-width="1.2"/>' for x, y in [(17.3, 17.1), (21.4, 11.8), (25.6, 8.2)]) +
  f'<circle cx="8" cy="9" r="2.4" fill="{VERM}" stroke-width="1.3"/><path d="M8,11.4 V15" stroke-width="1.3"/>')
