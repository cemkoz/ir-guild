"""Convert text to SVG path data (no fonts needed at render time). Script-relative."""
import os, tempfile
from fontTools.ttLib import TTFont
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.varLib import instancer
import uharfbuzz as hb

HERE = os.path.dirname(os.path.abspath(__file__))
FONTS = os.path.normpath(os.path.join(HERE, "..", "..", "..", "client", "assets", "fonts"))
_cache = {}

def _load(name, wght=None):
    key = (name, wght)
    if key in _cache:
        return _cache[key]
    path = os.path.join(FONTS, name)
    tt = TTFont(path)
    if wght is not None and "fvar" in tt:
        tt = instancer.instantiateVariableFont(tt, {"wght": wght})
        tmp = os.path.join(tempfile.gettempdir(), f"brand_{wght}_{name}")
        tt.save(tmp)
        path = tmp
        tt = TTFont(path)
    blob = hb.Blob.from_file_path(path)
    hbfont = hb.Font(hb.Face(blob))
    _cache[key] = (tt, hbfont, tt["head"].unitsPerEm)
    return _cache[key]

FACES = {
    "display": ("LibreCaslonDisplay-Regular.ttf", None),
    "italic": ("LibreCaslonText-Italic-Variable.ttf", 400),
    "text": ("LibreCaslonText-Variable.ttf", 400),
    "textbold": ("LibreCaslonText-Variable.ttf", 700),
    "franklin": ("LibreFranklin-Variable.ttf", 500),
}

def shape(text, face, features=None):
    tt, hbf, upm = _load(*FACES[face])
    buf = hb.Buffer(); buf.add_str(text); buf.guess_segment_properties()
    hb.shape(hbf, buf, features or {"kern": True, "liga": False})
    order = tt.getGlyphOrder()
    return [(order[i.codepoint], p.x_advance, p.x_offset, p.y_offset) for i, p in zip(buf.glyph_infos, buf.glyph_positions)], tt, upm

def width(text, size, face, track=0.0, features=None):
    gl, tt, upm = shape(text, face, features)
    return sum(g[1] for g in gl) * size / upm + track * size * (len(gl) - 1)

def path(text, x, y, size, face, track=0.0, anchor="start", features=None):
    """Return SVG path 'd' with baseline at y. track in em. anchor start|middle|end."""
    gl, tt, upm = shape(text, face, features)
    s = size / upm
    w = sum(g[1] for g in gl) * s + track * size * (len(gl) - 1)
    if anchor == "middle": x -= w / 2
    elif anchor == "end": x -= w
    gs = tt.getGlyphSet()
    pen = SVGPathPen(gs, ntos=lambda v: ("%.2f" % v).rstrip("0").rstrip("."))
    cx = x
    for name, adv, xo, yo in gl:
        tp = TransformPen(pen, (s, 0, 0, -s, cx + xo * s, y - yo * s))
        gs[name].draw(tp)
        cx += adv * s + track * size
    return pen.getCommands()

def cap_height(face, size):
    tt, _, upm = _load(*FACES[face])
    return (getattr(tt["OS/2"], "sCapHeight", 0.7 * upm) or 0.7 * upm) * size / upm
