"""Tiny engraving-style SVG toolkit for the menu art (palette only, hatching, no gradients, no text).
Paths are script-relative. Used by gen_title.py and gen_cards.py."""
import math, os, random, re
HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(HERE, '../../../client/assets')
PAPER, PL, PD, PE = '#EFE6D2', '#F7F1E3', '#E2D5B8', '#C9B892'
INK, IS, IF = '#2B2420', '#5A4E44', '#8C7E6E'
PRU, SEA, VER, SAP, LAND = '#2F4F6F', '#B7C6C4', '#4F8A7B', '#6F7F3F', '#DCD0AC'
OCH, GAM, VERM, MAD, UMB, SOOT, GILT = '#C3913A', '#D9A936', '#B5432F', '#8E2F3A', '#7A5434', '#4A4440', '#B08D3C'


def f(v): return ('%.1f' % v).rstrip('0').rstrip('.')


class Svg:
    def __init__(s, w, h, seed=1):
        s.w, s.h, s.defs, s.b, s.n = w, h, [], [], 0
        s.rnd = random.Random(seed)

    def add(s, x): s.b.append(x)

    def uid(s, p='c'):
        s.n += 1; return f'{p}{s.n}'

    def pts(s, P): return ' '.join(f'{f(x)},{f(y)}' for x, y in P)

    def poly(s, P, fill=PL, stroke=INK, sw=1.2, close=True, extra=''):
        tag = 'polygon' if close else 'polyline'
        fl = fill if fill else 'none'
        s.add(f'<{tag} points="{s.pts(P)}" fill="{fl}" stroke="{stroke or "none"}" stroke-width="{sw}" {extra}/>')

    def path(s, d, fill='none', stroke=INK, sw=1.2, extra=''):
        s.add(f'<path d="{d}" fill="{fill}" stroke="{stroke or "none"}" stroke-width="{sw}" {extra}/>')

    def rect(s, x, y, w, h, fill=PL, stroke=INK, sw=1.2, extra=''):
        s.add(f'<rect x="{f(x)}" y="{f(y)}" width="{f(w)}" height="{f(h)}" fill="{fill or "none"}" stroke="{stroke or "none"}" stroke-width="{sw}" {extra}/>')

    def circ(s, x, y, r, fill=PL, stroke=INK, sw=1.2):
        s.add(f'<circle cx="{f(x)}" cy="{f(y)}" r="{f(r)}" fill="{fill or "none"}" stroke="{stroke or "none"}" stroke-width="{sw}"/>')

    def lines(s, segs, stroke=IS, sw=.7, extra=''):
        d = ''.join(f'M{f(a)},{f(b)}L{f(c)},{f(e)}' for a, b, c, e in segs)
        if d: s.add(f'<path d="{d}" stroke="{stroke}" stroke-width="{sw}" fill="none" {extra}/>')

    def clip_poly(s, P):
        i = s.uid('k'); s.defs.append(f'<clipPath id="{i}"><polygon points="{s.pts(P)}"/></clipPath>'); return i

    def hatch(s, P, ang=45, sp=4, stroke=IS, sw=.6, clip=True, jitter=0):
        """Parallel hatching clipped to polygon P. ang in degrees (0 = horizontal)."""
        xs = [p[0] for p in P]; ys = [p[1] for p in P]
        cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
        R = math.hypot(max(xs) - min(xs), max(ys) - min(ys)) / 2 + 2
        a = math.radians(ang); dx, dy = math.cos(a), math.sin(a); nx, ny = -dy, dx
        segs = []; k = -R
        while k <= R:
            j = s.rnd.uniform(-jitter, jitter) if jitter else 0
            ox, oy = cx + nx * (k + j), cy + ny * (k + j)
            segs.append((ox - dx * R, oy - dy * R, ox + dx * R, oy + dy * R)); k += sp
        d = ''.join(f'M{f(a_)},{f(b_)}L{f(c_)},{f(e_)}' for a_, b_, c_, e_ in segs)
        cid = s.clip_poly(P)
        s.add(f'<g clip-path="url(#{cid})"><path d="{d}" stroke="{stroke}" stroke-width="{sw}" fill="none"/></g>')

    def out(s):
        return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {s.w} {s.h}" width="{s.w}" height="{s.h}" '
                f'stroke-linejoin="round" stroke-linecap="round">\n<defs>{"".join(s.defs)}</defs>\n' + '\n'.join(s.b) + '\n</svg>\n')

    def embed(s, rel, x, y, w, h=None, flip=False):
        """Inline another asset (nested svg), ids prefixed to avoid clashes."""
        src = open(os.path.join(ASSETS, rel)).read()
        vb = re.search(r'viewBox="([^"]+)"', src).group(1)
        inner = src[src.index('>', src.index('<svg')) + 1: src.rindex('</svg>')]
        pre = s.uid('e') + '_'
        inner = re.sub(r'id="([^"]+)"', lambda m: f'id="{pre}{m.group(1)}"', inner)
        inner = re.sub(r'url\(#([^)]+)\)', lambda m: f'url(#{pre}{m.group(1)})', inner)
        inner = re.sub(r'href="#([^"]+)"', lambda m: f'href="#{pre}{m.group(1)}"', inner)
        vw, vh = [float(t) for t in vb.split()[2:]]
        h = h or w * vh / vw
        t = f'<g transform="translate({f(x + w)},{f(y)}) scale(-1,1)">' if flip else ''
        s.add(f'{t}<svg x="{f(x)}" y="{f(y)}" width="{f(w)}" height="{f(h)}" viewBox="{vb}" overflow="hidden">{inner}</svg>{"</g>" if flip else ""}')


def ridge(pts, step=6):
    """Smooth height profile through (x,y) knots -> dense polyline (smoothstep interpolation)."""
    out = []
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(1, int((x1 - x0) / step))
        for i in range(n):
            t = i / n; t = t * t * (3 - 2 * t)
            out.append((x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * t))
    out.append(pts[-1]); return out


def catmull(P, n=10):
    out = []
    Q = [P[0]] + list(P) + [P[-1]]
    for i in range(1, len(Q) - 2):
        p0, p1, p2, p3 = Q[i - 1], Q[i], Q[i + 1], Q[i + 2]
        for k in range(n):
            t = k / n; t2, t3 = t * t, t * t * t
            out.append(tuple(.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t2 + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t3) for j in (0, 1)))
    out.append(P[-1]); return out


def ribbon(C, w0, w1):
    """Polygon around centreline C with half-width from w0 (start) to w1 (end)."""
    L, R = [], []
    n = len(C)
    for i, (x, y) in enumerate(C):
        a = C[max(0, i - 1)]; b = C[min(n - 1, i + 1)]
        dx, dy = b[0] - a[0], b[1] - a[1]; d = math.hypot(dx, dy) or 1
        nx, ny = -dy / d, dx / d; hw = w0 + (w1 - w0) * i / (n - 1)
        L.append((x + nx * hw, y + ny * hw)); R.append((x - nx * hw, y - ny * hw))
    return L + R[::-1], L, R


def at(C, t):
    i = min(len(C) - 2, int(t * (len(C) - 1))); return C[i]
