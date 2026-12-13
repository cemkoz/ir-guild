import os, sys, random, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from brand_lib import *
OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "client", "assets", "brand"))
I, IS, PL, PD = P["ink"], P["ink_soft"], P["paper_light"], P["paper_deep"]
LAND, SOOT = "#DCD0AC", P["soot"]
rnd = random.Random(1770)
clip_n = [0]

def sign(x, y, kind):
    """Hanging sign on a bracket; (x,y) = wall attach point; sign hangs right."""
    o = f'<path d="M{x} {y}h26M{x} {y+14}L{x+22} {y}" fill="none" stroke="{I}" stroke-width="1.6"/>'
    sx, sy = x + 22, y + 2
    o += f'<path d="M{sx} {sy}v6" stroke="{I}" stroke-width="1.2"/>'
    cy = sy + 20
    if kind == "balls":
        o += f'<g fill="{P["gilt"]}" stroke="{I}" stroke-width="1.3"><circle cx="{sx-6}" cy="{cy+4}" r="5.5"/><circle cx="{sx+6}" cy="{cy+4}" r="5.5"/><circle cx="{sx}" cy="{cy-6}" r="5.5"/></g>'
    elif kind == "loaf":
        o += f'<path d="M{sx-10} {cy+9}V{cy}Q{sx-10} {cy-9} {sx} {cy-9}Q{sx+10} {cy-9} {sx+10} {cy}V{cy+9}Z" fill="{P["ochre"]}" stroke="{I}" stroke-width="1.4"/><path d="M{sx-5} {cy-5}l3 5M{sx} {cy-6}l3 5M{sx+5} {cy-5}l3 5" stroke="{I}" stroke-width="1"/>'
    elif kind == "key":
        o += f'<g fill="none" stroke="{I}" stroke-width="1.5"><circle cx="{sx}" cy="{cy-7}" r="5" fill="{P["gilt"]}"/><path d="M{sx} {cy-2}V{cy+12}M{sx} {cy+8}h6M{sx} {cy+12}h4"/></g>'
    elif kind == "hat":
        o += f'<path d="M{sx-12} {cy+8}H{sx+12}M{sx-8} {cy+8}V{cy-8}H{sx+8}V{cy+8}" fill="{SOOT}" stroke="{I}" stroke-width="1.4"/><path d="M{sx-8} {cy+4}H{sx+8}" stroke="{P["madder"]}" stroke-width="2.5"/>'
    elif kind == "pot":
        o += f'<g stroke="{I}" stroke-width="1.4"><path d="M{sx-9} {cy+6}Q{sx-11} {cy-5} {sx} {cy-5}Q{sx+11} {cy-5} {sx+9} {cy+6}Z" fill="{P["prussian"]}"/><path d="M{sx+9} {cy-1}Q{sx+16} {cy-3} {sx+13} {cy+4}" fill="none"/><path d="M{sx-8} {cy-1}L{sx-14} {cy-6}" fill="none"/><path d="M{sx-3} {cy-5}h6" /></g>'
    elif kind == "specs":
        o += f'<g fill="{PL}" stroke="{I}" stroke-width="1.5"><circle cx="{sx-6.5}" cy="{cy}" r="5"/><circle cx="{sx+6.5}" cy="{cy}" r="5"/><path d="M{sx-1.5} {cy}h3" fill="none"/></g>'
    elif kind == "cloth":
        o += f'<g stroke="{I}" stroke-width="1.4"><rect x="{sx-10}" y="{cy-7}" width="20" height="14" rx="2" fill="{P["verdigris"]}"/><path d="M{sx-10} {cy}H{sx+10}M{sx-3} {cy-7}V{cy+7}" fill="none" stroke="{PL}" stroke-width="1"/></g>'
    # board outline for non-shaped signs
    return f'<g transform="translate({x} {y}) scale(1.45) translate({-x} {-y})">{o}</g>'

KINDS = ["balls", "loaf", "key", "hat", "pot", "specs", "cloth"]
FASCIA = [P["madder"], P["prussian"], P["sap"], P["umber"], P["soot"], P["madder"], P["verdigris"]]

def shop(x, base, w, h, k, i):
    """Front elevation of a shop on a ground line at y=base. h = total height."""
    wall = [PD, LAND, P["paper_edge"], PD, LAND][i % 5]
    top = base - h
    cid = f"cl{i}"
    o = f'<clipPath id="{cid}"><rect x="{x+w-16}" y="{top}" width="16" height="{h}"/></clipPath>'
    # roof / parapet
    if i % 3 == 0:  # gable end
        o += f'<path d="M{x-4} {top}L{x+w/2} {top-w*0.28}L{x+w+4} {top}Z" fill="{SOOT}" stroke="{I}" stroke-width="2"/>'
        o += f'<path d="M{x+w*0.7} {top-w*0.2}v-26h12v30" fill="{P["umber"]}" stroke="{I}" stroke-width="1.8"/><path d="M{x+w*0.7-2} {top-w*0.2-26}h16" stroke="{I}" stroke-width="2"/>'
    else:           # parapet + chimney stacks
        o += f'<rect x="{x-3}" y="{top-9}" width="{w+6}" height="9" fill="{PD}" stroke="{I}" stroke-width="2"/>'
        o += f'<path d="M{x+w*0.25} {top-9}v-24h13v24M{x+w*0.65} {top-9}v-30h13v30" fill="{P["umber"]}" stroke="{I}" stroke-width="1.8"/><path d="M{x+w*0.25-2} {top-33}h17M{x+w*0.65-2} {top-39}h17" stroke="{I}" stroke-width="2"/>'
    o += f'<rect x="{x}" y="{top}" width="{w}" height="{h}" fill="{wall}" stroke="{I}" stroke-width="2.4"/>'
    # shade strip right
    o += f'<g clip-path="url(#{cid})">' + hatch(x + w - 16, top, x + w + 40, base, 4.5, IS, 0.8) + '</g>'
    # upper windows
    fl = h - 62
    nwin = max(2, int(w // 52))
    rows = max(1, int(fl // 62))
    ww = 24; gapx = (w - nwin * ww) / (nwin + 1)
    for r in range(rows):
        wy = top + 14 + r * 58
        for n in range(nwin):
            wx = x + gapx + n * (ww + gapx)
            if wy + 40 > base - 56: continue
            o += f'<g><rect x="{wx:.1f}" y="{wy}" width="{ww}" height="38" fill="{PL}" stroke="{I}" stroke-width="1.8"/><path d="M{wx+ww/2:.1f} {wy}v38M{wx:.1f} {wy+13}h{ww}M{wx:.1f} {wy+26}h{ww}" stroke="{I}" stroke-width="0.9"/><path d="M{wx-3:.1f} {wy+38}h{ww+6}" stroke="{I}" stroke-width="2.2"/></g>'
    # fascia
    fy = base - 62
    o += f'<rect x="{x+3}" y="{fy}" width="{w-6}" height="14" fill="{FASCIA[(i+k)%7]}" stroke="{I}" stroke-width="1.6"/>'
    o += f'<path d="M{x+3} {fy+3}H{x+w-3}" stroke="{P["gilt"]}" stroke-width="1"/>'
    # shop window (bow) and door
    dw = 18
    left_door = (i % 2 == 0)
    dx = x + 8 if left_door else x + w - 8 - dw
    wx0 = x + 8 + (dw + 6 if left_door else 0)
    wx1 = x + w - 8 - (0 if left_door else dw + 6)
    o += f'<rect x="{wx0}" y="{fy+20}" width="{wx1-wx0}" height="{base-fy-20-6}" fill="{PL}" stroke="{I}" stroke-width="1.8"/>'
    n = max(2, int((wx1 - wx0) // 16))
    for q in range(1, n):
        o += f'<path d="M{wx0+q*(wx1-wx0)/n:.1f} {fy+20}V{base-6}" stroke="{I}" stroke-width="0.9"/>'
    o += f'<path d="M{wx0} {fy+30}H{wx1}" stroke="{I}" stroke-width="0.9"/>'
    # goods on sill hint
    o += f'<rect x="{wx0+3}" y="{base-18}" width="{(wx1-wx0)*0.35:.1f}" height="9" fill="{FASCIA[(i+k+2)%7]}" stroke="{I}" stroke-width="1"/>'
    o += f'<path d="M{dx} {base}V{fy+22}Q{dx+dw/2} {fy+16} {dx+dw} {fy+22}V{base}Z" fill="{P["umber"]}" stroke="{I}" stroke-width="1.8"/><circle cx="{dx + (dw-4 if left_door else 4)}" cy="{base-18}" r="1.4" fill="{P["gilt"]}"/>'
    # hanging sign on side facing the street centre
    o += sign(x + w, fy - 54 if h > 160 else fy - 30, KINDS[k % 7]) if False else ""
    o += sign(x + w - 2 if i % 2 else x + w - 2, fy - 46, KINDS[k % 7]) if (i % 2 == 0) else sign(x + w * 0.32, fy - 8 - 0, KINDS[k % 7]) if False else ""
    return o

def street(x0, x1, base):
    o = []
    x = x0; i = 0; signs = []
    kinds = [0, 1, 2, 3, 4, 5, 6, 3, 1, 5, 0, 2]
    heights = [206, 172, 222, 188, 168, 214, 184, 206, 176, 218, 170, 200]
    widths = [136, 120, 150, 126, 142, 118, 148, 124, 138, 130, 120, 140]
    while x < x1 - 100 and i < 12:
        w = widths[i]
        if x + w > x1: break
        o.append(shop(x, base, w, heights[i], kinds[i], i))
        # sign every shop, bracket on the right-hand wall edge pointing out over the street
        signs.append(sign_at(x, w, base, kinds[i], i))
        x += w + 2
        i += 1
    return "\n".join(o + signs), x

def sign_at(x, w, base, k, i):
    fy = base - 62
    return sign(x + w - 14, fy - 40 if i % 2 else fy - 78, KINDS[k % 7])

def splash():
    W, H = 1920, 1080
    logo = logo_full()
    inner = re.search(r'<g stroke-linecap="round" stroke-linejoin="round">(.*)</g>\s*</svg>', logo, re.S).group(1)
    sc = 0.76
    body = [f'<rect width="{W}" height="{H}" fill="{P["paper"]}"/>']
    # paper-edge double rule frame of the sheet
    body.append(f'<rect x="28" y="28" width="{W-56}" height="{H-56}" fill="none" stroke="{P["paper_edge"]}" stroke-width="2"/><rect x="40" y="40" width="{W-80}" height="{H-80}" fill="none" stroke="{P["paper_edge"]}" stroke-width="1"/>')
    body.append(f'<g transform="translate({(W-1600*sc)/2} 46) scale({sc})">{inner}</g>')
    # street band
    base = 928
    st, xe = street(164, 1792, base)
    body.append(f'<g id="street">{st}</g>')
    # ground + cobbles
    body.append(f'<path d="M96 {base}H1824" stroke="{I}" stroke-width="3"/><path d="M96 {base+9}H1824" stroke="{I}" stroke-width="1"/>')
    cob = "".join(f"M{x} {base+17}h{rnd.choice((14, 18, 22))}" for x in range(100, 1820, 34))
    body.append(f'<path d="{cob}" stroke="{IS}" stroke-width="1.2"/>')
    # loading bar: thin ink frame, ink fill slot (empty). Leave caption space above.
    bx, by, bw, bh = (W - 760) / 2, 984, 760, 16
    body.append(f'<g id="loadbar"><rect x="{bx}" y="{by}" width="{bw}" height="{bh}" rx="2" fill="{PL}" stroke="{I}" stroke-width="2"/>'
                f'<rect x="{bx+4}" y="{by+4}" width="{bw*0.38:.0f}" height="{bh-8}" fill="{I}"/>'
                f'<path d="M{bx} {by-5}v-4M{bx+bw} {by-5}v-4" stroke="{I}" stroke-width="1.5"/></g>')
    return svg(W, H, "\n".join(body), "A Nation of Shopkeepers: splash")

def tips_frame():
    W, H = 900, 200
    o = [f'<path d="{concave_rect(6, 6, W-6, H-6, 18)}" fill="{PL}" stroke="{I}" stroke-width="3"/>',
         f'<path d="{concave_rect(16, 16, W-16, H-16, 10)}" fill="none" stroke="{I}" stroke-width="1"/>',
         flourish(W/2, 32, 70, DARK_THEME, 1.2).replace('r="3"', 'r="2.2"'),
         f'<path d="M{W/2-60} {H-30}h120" stroke="{P["paper_edge"]}" stroke-width="1.2"/>']
    for (px, py) in [(6, 6), (W-6, 6), (6, H-6), (W-6, H-6)]:
        o.append(f'<circle cx="{px}" cy="{py}" r="6" fill="{P["madder"]}" stroke="{I}" stroke-width="1.6"/>')
    return svg(W, H, "\n".join(o), "loading tips card frame")

if __name__ == "__main__":
    open(os.path.join(OUT, "splash.svg"), "w").write(splash())
    open(os.path.join(OUT, "loading_tips_frame.svg"), "w").write(tips_frame())
