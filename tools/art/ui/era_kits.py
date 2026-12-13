#!/usr/bin/env python3 -I
"""Era UI kits (docs/art/art-direction.md §5): a corner ornament (64×64, top-left; mirror for the others) and a
section rule (480×18) per era. Palette constant; ornament and weight move. Writes client/assets/ui/era/."""
import os, math
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'client', 'assets', 'ui', 'era')
INK, SOFT, FAINT, GILT, MAD, PRUS, PL, PD = "#2B2420", "#5A4E44", "#8C7E6E", "#B08D3C", "#8E2F3A", "#2F4F6F", "#F7F1E3", "#E2D5B8"
def svg(w, h, body): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}" fill="none" stroke-linecap="round" stroke-linejoin="round">{body}</svg>\n'

# I. Copperplate 1770-1815: hairline double rule, swag with a small urn
c1 = (f'<path d="M4 60 V4 H60" stroke="{INK}" stroke-width="1.2"/><path d="M9 60 V9 H60" stroke="{SOFT}" stroke-width=".6"/>'
      f'<path d="M9 30 Q20 30 22 22 Q30 20 30 9" stroke="{INK}" stroke-width=".9"/>'
      f'<path d="M14 26 q4 -2 5 -7 q5 -1 7 -5" stroke="{SOFT}" stroke-width=".6"/>'
      f'<circle cx="15.5" cy="15.5" r="2.4" fill="{GILT}" stroke="{INK}" stroke-width=".7"/>')
r1 = (f'<path d="M4 8.5 H214 M266 8.5 H476" stroke="{INK}" stroke-width=".9"/><path d="M4 11 H214 M266 11 H476" stroke="{FAINT}" stroke-width=".5"/>'
      f'<path d="M222 9.5 q9 -9 18 0 q9 -9 18 0" stroke="{INK}" stroke-width=".9"/>'
      f'<path d="M236 13 h8 l-1.5 -5 q0 -3 -2.5 -3 q-2.5 0 -2.5 3z" fill="{GILT}" stroke="{INK}" stroke-width=".7"/>')
# II. Steel engraving 1815-1850: thick-thin (Oxford) rule, fan corner with fine rays
rays = "".join(f'<path d="M8 8 L{8+40*math.cos(math.radians(a)):.1f} {8+40*math.sin(math.radians(a)):.1f}" stroke="{SOFT}" stroke-width=".45"/>' for a in range(8, 84, 6))
c2 = (f'<path d="M3 62 V3 H62" stroke="{INK}" stroke-width="3"/><path d="M8 62 V8 H62" stroke="{INK}" stroke-width=".7"/>'
      f'{rays}<path d="M8 36 A28 28 0 0 0 36 8" stroke="{INK}" stroke-width="1"/><path d="M8 40 A32 32 0 0 0 40 8" stroke="{SOFT}" stroke-width=".5"/>'
      f'<circle cx="13" cy="13" r="3" fill="{INK}"/>')
r2 = (f'<rect x="4" y="5" width="472" height="3.2" fill="{INK}"/><path d="M4 11.5 H476" stroke="{INK}" stroke-width=".7"/>'
      f'<rect x="224" y="2" width="32" height="13" fill="{PL}" stroke="{INK}" stroke-width=".9"/><circle cx="240" cy="8.5" r="3" fill="{INK}"/>'
      f'<circle cx="230" cy="8.5" r="1.3" fill="{INK}"/><circle cx="250" cy="8.5" r="1.3" fill="{INK}"/>')
# III. High Victorian lithograph 1850-1880: Gothic trefoil corner in gilt, quatrefoil chain rule
def tref(cx, cy, r): return "".join(f'<circle cx="{cx+r*math.cos(math.radians(a)):.1f}" cy="{cy+r*math.sin(math.radians(a)):.1f}" r="{r:.1f}" stroke="{INK}" stroke-width=".9" fill="{GILT}" fill-opacity=".55"/>' for a in (-90, 30, 150))
c3 = (f'<rect x="3" y="3" width="22" height="22" fill="{MAD}" fill-opacity=".85" stroke="{INK}" stroke-width="1.2"/>'
      f'<path d="M25 6 H62 M6 25 V62" stroke="{INK}" stroke-width="2.2"/><path d="M25 10.5 H62 M10.5 25 V62" stroke="{GILT}" stroke-width="2"/>'
      f'<path d="M25 14 H62 M14 25 V62" stroke="{INK}" stroke-width=".6"/>{tref(14, 14.5, 4)}<circle cx="14" cy="14.5" r="1.6" fill="{INK}"/>')
qf = "".join(f'<g transform="translate({x} 9)">' + "".join(f'<circle cx="{3.2*math.cos(math.radians(a)):.1f}" cy="{3.2*math.sin(math.radians(a)):.1f}" r="3.2" stroke="{INK}" stroke-width=".7" fill="{GILT}" fill-opacity=".45"/>' for a in (0, 90, 180, 270)) + '</g>' for x in range(196, 290, 22))
r3 = (f'<path d="M4 4.5 H476 M4 13.5 H476" stroke="{INK}" stroke-width="1"/><path d="M4 9 H180 M300 9 H476" stroke="{GILT}" stroke-width="3"/>{qf}')
# IV. Chromolithograph / poster 1880-1914: solid block corner with dot screen, bold band rule
dots = "".join(f'<circle cx="{x}" cy="{y}" r="{max(.3, 1.5 - (x + y) / 60):.2f}" fill="{INK}"/>' for x in range(28, 62, 4) for y in range(28, 62, 4) if x + y < 80)
c4 = (f'<path d="M2 2 H62 V14 H14 V62 H2 Z" fill="{PRUS}" stroke="{INK}" stroke-width="1"/>'
      f'<path d="M18 62 V18 H62" stroke="{INK}" stroke-width="1.4"/>{dots}<rect x="5" y="5" width="6" height="6" fill="{GILT}"/>')
r4 = (f'<rect x="4" y="3" width="472" height="7" fill="{PRUS}"/><rect x="4" y="12.5" width="472" height="1.6" fill="{MAD}"/>'
      + "".join(f'<rect x="{x}" y="4.5" width="4" height="4" fill="{GILT}"/>' for x in range(220, 262, 8)))
os.makedirs(OUT, exist_ok=True)
for i, (c, r) in enumerate(((c1, r1), (c2, r2), (c3, r3), (c4, r4)), 1):
    open(os.path.join(OUT, f'era{i}_corner.svg'), 'w').write(svg(64, 64, c))
    open(os.path.join(OUT, f'era{i}_rule.svg'), 'w').write(svg(480, 18, r))
print('wrote', OUT)
