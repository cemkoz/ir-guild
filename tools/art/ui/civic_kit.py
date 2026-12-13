#!/usr/bin/env python3
"""Prototype of the civic building kit (ADR-028 naming and look): an elevation built from parts, so
style (Palladian, Greek Revival, Gothic Revival, Italianate) x material (brick, stone, terracotta) x ornament (plain, columned,
towered, domed) = 48 looks from 4 bodies + 4 crowns per style + 3 palettes. Same engraved style as client/assets/buildings
(ink outlines, flat washes, right-side hatching, hatched ground line). elevation() returns an SVG string, viewBox 0 0 256 200.
Used by make_institution_mocks.py; the in-game kit will be a C# port of the same parts (drawn, not sprites)."""
INK = "#2B2420"
MAT = {  # wall, dressings (trim), coursing
    "brick": ("#B86A50", "#E8DCC0", "#8E4A36"),
    "stone": ("#DCCFAE", "#EFE6D2", "#A39684"),
    "terracotta": ("#C9774F", "#E6BE8E", "#9A5232"),
}
ROOF = {"Palladian": "#8C7E6E", "Greek Revival": "#8C7E6E", "Gothic Revival": "#5E5A58", "Italianate": "#7A5434"}
STYLES = ["Palladian", "Greek Revival", "Gothic Revival", "Italianate"]
MATERIALS = ["brick", "stone", "terracotta"]
ORNAMENTS = ["plain", "columned", "towered", "domed"]
SW = 3.0
X0, X1, TOP, GND = 40, 216, 96, 184

def _r(x, y, w, h, fill, sw=SW, extra=""):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{fill}" stroke="{INK}" stroke-width="{sw}"{extra}/>'
def _p(d, fill="none", sw=SW):
    return f'<path d="{d}" fill="{fill}" stroke="{INK}" stroke-width="{sw}" stroke-linejoin="round"/>'
def _hatch(x0, y0, x1, y1, step=6):
    lines = "".join(f'M{x0 + i} {y1}L{x0 + i + (y1 - y0)} {y0}' for i in range(-(y1 - y0), x1 - x0, step))
    cid = f"h{x0}_{y0}_{x1}_{y1}".replace(".", "_")
    return (f'<clipPath id="{cid}"><rect x="{x0}" y="{y0}" width="{x1 - x0}" height="{y1 - y0}"/></clipPath>'
            f'<path clip-path="url(#{cid})" d="{lines}" stroke="{INK}" stroke-width=".9" opacity=".55"/>')

def _window(style, cx, y, h, trim):
    w = 14
    x = cx - w / 2
    if style == "Gothic Revival":
        d = f"M{x} {y + h}V{y + 9}Q{x} {y} {cx} {y - 5}Q{x + w} {y} {x + w} {y + 9}V{y + h}z"
    elif style == "Italianate":
        d = f"M{x} {y + h}V{y + 7}A7 7 0 0 1 {x + w} {y + 7}V{y + h}z"
    else:
        d = f"M{x} {y + h}V{y}H{x + w}V{y + h}z"
    s = _p(d, "#B4C4C2", 2.2) + f'<path d="M{cx} {y + 2}V{y + h}M{x} {y + h * .5}H{x + w}" stroke="{INK}" stroke-width="1.1"/>'
    if style == "Palladian":
        s += _r(x - 2, y - 5, w + 4, 4, trim, 1.4)
    elif style == "Greek Revival":
        s += _r(x - 3, y - 6, w + 6, 5, trim, 1.6)
    return s

def _door(style, cx, trim):
    w, y = 22, GND - 38
    x = cx - w / 2
    if style == "Gothic Revival":
        d = f"M{x} {GND}V{y + 12}Q{x} {y} {cx} {y - 6}Q{x + w} {y} {x + w} {y + 12}V{GND}z"
    elif style in ("Italianate", "Palladian"):
        d = f"M{x} {GND}V{y + 11}A11 11 0 0 1 {x + w} {y + 11}V{GND}z"
    else:
        d = f"M{x} {GND}V{y}H{x + w}V{GND}z"
    return _p(d, "#7A5434", 2.4) + f'<path d="M{cx} {y + 6}V{GND}" stroke="{INK}" stroke-width="1.2"/>'

def _body(style, mat):
    wall, trim, course = MAT[mat]
    s = [_r(X0, TOP, X1 - X0, GND - TOP, wall)]
    step = 5 if mat == "brick" else 9
    s.append("".join(f'<path d="M{X0 + 1} {y}H{X1 - 1}" stroke="{course}" stroke-width=".6" opacity=".7"/>' for y in range(TOP + step, GND, step)))
    if mat == "terracotta":
        s.append(_r(X0, TOP + 40, X1 - X0, 6, trim, 1.4))
    if style == "Palladian":   # rusticated ground floor
        s.append("".join(f'<path d="M{X0} {y}H{X1}" stroke="{INK}" stroke-width="1.2"/>' for y in range(GND - 40, GND, 8)))
    bays = 7
    for i in range(bays):
        cx = X0 + (X1 - X0) * (i + .5) / bays
        s.append(_window(style, cx, TOP + 14, 26, trim))
        if i != bays // 2:
            s.append(_window(style, cx, GND - 36, 26, trim))
    s.append(_door(style, (X0 + X1) / 2, trim))
    s.append(_hatch(X1 - 14, TOP, X1, GND))
    s.append(_r(X0, TOP, X1 - X0, GND - TOP, "none"))
    return "".join(s)

def _roof(style, mat):
    wall, trim, _ = MAT[mat]
    roof = ROOF[style]
    if style == "Palladian":
        return (_r(X0 - 6, TOP - 8, X1 - X0 + 12, 8, trim) + "".join(_r(x, TOP - 20, 3, 12, trim, 1.2) for x in range(X0, X1 + 1, 9))
                + _r(X0 - 4, TOP - 22, X1 - X0 + 8, 4, trim, 1.6) + _p(f"M{(X0 + X1) / 2 - 40} {TOP - 8}L{(X0 + X1) / 2} {TOP - 34}L{(X0 + X1) / 2 + 40} {TOP - 8}z", trim))
    if style == "Greek Revival":
        return (_r(X0 - 6, TOP - 16, X1 - X0 + 12, 16, trim) + f'<path d="M{X0 - 6} {TOP - 9}H{X1 + 6}" stroke="{INK}" stroke-width="1.2"/>'
                + _r((X0 + X1) / 2 - 44, TOP - 32, 88, 16, trim))
    if style == "Gothic Revival":
        cx = (X0 + X1) / 2
        s = _p(f"M{X0 - 4} {TOP}L{X0 + 30} {TOP - 46}H{X1 - 30}L{X1 + 4} {TOP}z", roof)
        s += _p(f"M{cx - 30} {TOP}L{cx} {TOP - 50}L{cx + 30} {TOP}z", wall) + _p(f"M{cx - 30} {TOP}L{cx} {TOP - 50}L{cx + 30} {TOP}", "none", 4)
        s += "".join(_p(f"M{x - 4} {TOP}V{TOP - 14}L{x} {TOP - 26}L{x + 4} {TOP - 14}V{TOP}z", trim, 2) for x in (X0 + 2, X1 - 2))
        s += _p(f"M{cx - 8} {TOP - 8}V{TOP - 22}Q{cx} {TOP - 34} {cx + 8} {TOP - 22}V{TOP - 8}z", "#B4C4C2", 2)
        return s
    # Italianate: low hipped roof, bracketed eaves
    s = _p(f"M{X0 - 10} {TOP}L{X0 + 24} {TOP - 22}H{X1 - 24}L{X1 + 10} {TOP}z", roof)
    s += _r(X0 - 10, TOP - 4, X1 - X0 + 20, 6, trim, 1.8) + "".join(_r(x, TOP + 2, 4, 6, trim, 1) for x in range(X0 - 6, X1 + 7, 12))
    return s

def _columned(style, mat):
    wall, trim, _ = MAT[mat]
    cx = (X0 + X1) / 2
    if style == "Gothic Revival":   # arcaded porch with a gable
        s = _r(cx - 42, GND - 54, 84, 54, wall)
        for i in range(3):
            ax = cx - 42 + 6 + i * 26
            s += _p(f"M{ax} {GND}V{GND - 26}Q{ax} {GND - 40} {ax + 11} {GND - 46}Q{ax + 22} {GND - 40} {ax + 22} {GND - 26}V{GND}z", "#4A4440", 2)
        s += _p(f"M{cx - 48} {GND - 54}L{cx} {GND - 84}L{cx + 48} {GND - 54}z", trim)
        return s
    n = 6 if style == "Greek Revival" else 4
    top = TOP + 8 if style == "Greek Revival" else TOP + 4
    w = 104 if style == "Greek Revival" else 84
    s = _r(cx - w / 2 - 4, GND - 6, w + 8, 6, trim)
    for i in range(n):
        x = cx - w / 2 + i * (w - 10) / (n - 1)
        s += _r(x, top + 10, 10, GND - 6 - top - 10, trim, 2.2) + _r(x - 2, top + 6, 14, 5, trim, 1.4)
        if style == "Italianate":
            s += _r(x - 2, GND - 14, 14, 8, trim, 1.4)
    s += _r(cx - w / 2 - 6, top - 4, w + 12, 10, trim)
    rise = 18 if style == "Greek Revival" else 26
    s += _p(f"M{cx - w / 2 - 8} {top - 4}L{cx} {top - 4 - rise}L{cx + w / 2 + 8} {top - 4}z", trim)
    s += _hatch(int(cx + w / 2 - 6), int(top + 10), int(cx + w / 2 + 4), GND - 6, 5)
    return s

def _towered(style, mat):
    wall, trim, _ = MAT[mat]
    if style == "Gothic Revival":   # corner tower and spire
        x, w = X1 - 6, 30
        return (_r(x, TOP - 58, w, GND - TOP + 58, wall) + _p(f"M{x + 9} {TOP - 18}V{TOP - 36}Q{x + 15} {TOP - 46} {x + 21} {TOP - 36}V{TOP - 18}z", "#4A4440", 2)
                + "".join(_p(f"M{xx - 3} {TOP - 58}V{TOP - 66}L{xx} {TOP - 74}L{xx + 3} {TOP - 66}V{TOP - 58}z", trim, 1.6) for xx in (x + 2, x + w - 2))
                + _p(f"M{x + 2} {TOP - 58}L{x + w / 2} {TOP - 128}L{x + w - 2} {TOP - 58}z", ROOF[style]) + _hatch(x + w - 8, TOP - 58, x + w, GND))
    if style == "Italianate":       # campanile at the side
        x, w = X0 - 28, 30
        s = _r(x, TOP - 62, w, GND - TOP + 62, wall) + _r(x - 3, TOP - 66, w + 6, 6, trim, 1.8)
        s += "".join(_p(f"M{x + 6 + i * 10} {TOP - 38}V{TOP - 50}A4 4 0 0 1 {x + 14 + i * 10} {TOP - 50}V{TOP - 38}z", "#4A4440", 1.6) for i in range(2))
        s += _p(f"M{x - 5} {TOP - 66}L{x + w / 2} {TOP - 84}L{x + w + 5} {TOP - 66}z", ROOF[style])
        return s + _hatch(x + w - 8, TOP - 62, x + w, GND)
    cx = (X0 + X1) / 2    # classical clock tower and cupola, centred behind the roof
    base = TOP - (34 if style == "Palladian" else 32)
    s = _r(cx - 14, base - 40, 28, 42, trim) + f'<circle cx="{cx}" cy="{base - 22}" r="8" fill="#F7F1E3" stroke="{INK}" stroke-width="2"/>'
    s += f'<path d="M{cx} {base - 22}V{base - 28}M{cx} {base - 22}L{cx + 4} {base - 20}" stroke="{INK}" stroke-width="1.4"/>'
    s += _r(cx - 10, base - 58, 20, 18, trim) + "".join(f'<path d="M{xx} {base - 56}V{base - 42}" stroke="{INK}" stroke-width="1.4"/>' for xx in (cx - 4, cx + 4))
    s += _p(f"M{cx - 12} {base - 58}Q{cx} {base - 78} {cx + 12} {base - 58}z", ROOF[style]) + f'<path d="M{cx} {base - 68}V{base - 80}" stroke="{INK}" stroke-width="2"/>'
    return s

def _domed(style, mat):
    wall, trim, _ = MAT[mat]
    cx = (X0 + X1) / 2
    if style == "Gothic Revival":   # octagonal lantern
        b = TOP - 40
        return (_r(cx - 18, b - 30, 36, 34, trim) + "".join(_p(f"M{xx - 4} {b - 4}V{b - 18}Q{xx} {b - 26} {xx + 4} {b - 18}V{b - 4}z", "#B4C4C2", 1.4) for xx in (cx - 8, cx + 8))
                + _p(f"M{cx - 20} {b - 30}L{cx} {b - 62}L{cx + 20} {b - 30}z", ROOF[style]) + "".join(_p(f"M{xx - 3} {b - 30}V{b - 38}L{xx} {b - 44}L{xx + 3} {b - 38}V{b - 30}z", trim, 1.4) for xx in (cx - 18, cx + 18)))
    b = TOP - (34 if style == "Palladian" else 32) + 4
    s = _r(cx - 30, b - 18, 60, 18, trim) + "".join(f'<path d="M{xx} {b - 16}V{b - 2}" stroke="{INK}" stroke-width="1.2"/>' for xx in range(int(cx - 24), int(cx + 25), 8))
    domefill = "#7E9A8E" if style != "Italianate" else ROOF[style]   # copper-green dome
    s += _p(f"M{cx - 32} {b - 18}A32 30 0 0 1 {cx + 32} {b - 18}z", domefill) + "".join(f'<path d="M{cx + k} {b - 18}Q{cx + k * .6} {b - 40} {cx} {b - 48}" stroke="{INK}" stroke-width="1" fill="none"/>' for k in (-20, -8, 8, 20))
    s += _r(cx - 6, b - 60, 12, 12, trim, 1.6) + _p(f"M{cx - 7} {b - 60}Q{cx} {b - 70} {cx + 7} {b - 60}z", domefill, 1.6)
    return s

def elevation(style, mat, orn, frieze=None, ground=True):
    behind, front = "", ""
    if orn == "towered":
        behind = _towered(style, mat)
    elif orn == "domed":
        behind = _domed(style, mat)
    if orn == "columned":
        front = _columned(style, mat)
    g = ""
    if ground:
        g = (f'<path d="M6 {GND}H250" stroke="{INK}" stroke-width="3.4"/>'
             + "".join(f'<path d="M{x} {GND + 10}l7-8" stroke="{INK}" stroke-width="1.2" opacity=".6"/>' for x in range(10, 248, 11)))
    txt = ""
    if frieze:
        y, maxw = (TOP - 2 if style == "Palladian" else TOP - 6), 150
        if style in ("Italianate", "Gothic Revival"): y = TOP + 47   # a lettered band between the floors
        if orn == "columned" and style != "Gothic Revival":
            y, maxw = (TOP + 10 if style == "Greek Revival" else TOP + 6) + 1, 80
        band = f'<rect x="{128 - maxw / 2 - 4}" y="{y - 7}" width="{maxw + 8}" height="9" fill="{MAT[mat][1]}" stroke="{INK}" stroke-width="1"/>' if style in ("Italianate", "Gothic Revival") and orn != "columned" else ""
        txt = band + (f'<text x="128" y="{y}" text-anchor="middle" font-family="Franklin" font-weight="700" font-size="7" letter-spacing="1.2" fill="{INK}"'
               f' textLength="{min(maxw, 5.6 * len(frieze))}" lengthAdjust="spacingAndGlyphs">{frieze.upper()}</text>')
    # Gothic towers sit beside, classical crowns sit behind the roof line
    order = (behind + _body(style, mat) + _roof(style, mat)) if orn != "domed" or style == "Gothic Revival" else (behind + _body(style, mat) + _roof(style, mat))
    if style == "Gothic Revival" and orn == "towered":
        order = _body(style, mat) + _roof(style, mat) + behind
    if style == "Italianate" and orn == "towered":
        order = _body(style, mat) + _roof(style, mat) + behind
    return f'<svg viewBox="0 -60 256 260" xmlns="http://www.w3.org/2000/svg" stroke-linecap="round">{order}{front}{txt}{g}</svg>'
