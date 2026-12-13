"""Shared pieces for the brand kit: palette, themes, emblem, frame, lockups. Pure SVG strings."""
import textpath as T

P = dict(paper="#EFE6D2", paper_light="#F7F1E3", paper_deep="#E2D5B8", paper_edge="#C9B892",
         ink="#2B2420", ink_soft="#5A4E44", ink_faint="#8C7E6E", prussian="#2F4F6F", sap="#6F7F3F",
         ochre="#C3913A", gamboge="#D9A936", vermilion="#B5432F", madder="#8E2F3A", umber="#7A5434",
         soot="#4A4440", gilt="#B08D3C", verdigris="#4F8A7B")

DARK_THEME = dict(line=P["ink"], soft=P["ink_soft"], ground=P["paper_light"], deep=P["paper_deep"], bead=P["paper_light"],
                  madder=P["madder"], gilt=P["gilt"], umber=P["umber"], ochre=P["ochre"])
LIGHT_THEME = dict(line=P["paper"], soft=P["paper_edge"], ground=P["ink"], deep=P["soot"], bead=P["paper"],
                   madder="#A8404B", gilt="#C9A64E", umber="#9A6E44", ochre="#D3A24A")

def svg(w, h, body, title=None, defs=""):
    t = f"<title>{title}</title>" if title else ""
    d = f"<defs>{defs}</defs>" if defs else ""
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}">{t}{d}\n'
            f'<g stroke-linecap="round" stroke-linejoin="round">\n{body}\n</g>\n</svg>\n')

def hatch(x0, y0, x1, y1, gap, color, w=0.8, clip_poly=None, id_=None):
    """45-degree hatching lines clipped by a clipPath id (caller defines)."""
    out = []
    n = int((x1 - x0 + y1 - y0) / gap)
    for i in range(n + 1):
        d = i * gap
        out.append(f"M{x0 + d:.1f} {y0}L{x0 + d - (y1 - y0):.1f} {y1}")
    return f'<path d="{"".join(out)}" stroke="{color}" stroke-width="{w}" fill="none"/>'

def emblem(cx, cy, r, th=DARK_THEME, uid="e"):
    """Roundel emblem: beaded madder ring; balance scale whose pillar is a chimney, coronet finial.
    Designed in a 200x200 box, centre (100,100), outer radius 94."""
    s = r / 94.0
    L, S = th["line"], th["soft"]
    beads = "".join(f'<circle cx="{100 + 88 * __import__("math").cos(i * 6.2831853 / 28):.2f}" cy="{100 + 88 * __import__("math").sin(i * 6.2831853 / 28):.2f}" r="2.1"/>' for i in range(28))
    g = f'''<g transform="translate({cx - 100 * s:.2f} {cy - 100 * s:.2f}) scale({s:.4f})">
<clipPath id="{uid}c"><circle cx="100" cy="100" r="80"/></clipPath>
<circle cx="100" cy="100" r="94" fill="{th['madder']}" stroke="{L}" stroke-width="3"/>
<g fill="{th['bead']}">{beads}</g>
<circle cx="100" cy="100" r="81" fill="{th['ground']}" stroke="{L}" stroke-width="2"/>
<g clip-path="url(#{uid}c)" fill="none" stroke="{L}" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
<path d="M20 160H180" stroke-width="1.2" stroke="{S}"/>
<path d="M38 166H162M56 172H144" stroke-width="0.9" stroke="{S}"/>
<!-- chains -->
<path d="M47 76L30 118M47 76L68 118M153 76L132 118M153 76L170 118" stroke-width="1.2"/>
<!-- beam -->
<path d="M42 73Q70 66 100 70Q130 66 158 73Q130 74 100 76Q70 74 42 73Z" fill="{th['gilt']}"/>
<circle cx="47" cy="75" r="3" fill="{th['gilt']}" stroke-width="1.2"/><circle cx="153" cy="75" r="3" fill="{th['gilt']}" stroke-width="1.2"/>
<!-- pans -->
<path d="M26 118H72Q70 135 49 135Q28 135 26 118Z" fill="{th['ochre']}"/>
<path d="M128 118H174Q172 135 151 135Q130 135 128 118Z" fill="{th['ochre']}"/>
<!-- bale -->
<rect x="38" y="103" width="22" height="15" rx="1.5" fill="{th['umber']}" stroke-width="1.5"/>
<path d="M38 110.5H60M49 103V118" stroke-width="1"/>
<!-- coins -->
<ellipse cx="151" cy="115" rx="10" ry="3" fill="{th['gilt']}" stroke-width="1.2"/>
<ellipse cx="151" cy="110.5" rx="10" ry="3" fill="{th['gilt']}" stroke-width="1.2"/>
<ellipse cx="151" cy="106" rx="10" ry="3" fill="{th['gilt']}" stroke-width="1.2"/>
<!-- chimney -->
<path d="M93 82L86 152H114L107 82Z" fill="{th['umber']}" stroke-width="2"/>
<path d="M89.6 100H110.4M88.3 118H111.7M87.2 136H112.8" stroke-width="1"/>
<path d="M103 84L108.5 150M106.5 84L111.5 150" stroke="{S}" stroke-width="0.9"/>
<path d="M91 77H109V83H91Z" fill="{th['umber']}" stroke-width="1.6"/>
<path d="M76 152H124V162H76Z" fill="{th['deep']}" stroke-width="1.8"/>
<circle cx="100" cy="72" r="5.5" fill="{th['gilt']}" stroke-width="1.6"/>
<!-- coronet -->
<path d="M100 66V60" stroke-width="2"/>
<path d="M80 60L78 42L88 50L100 36L112 50L122 42L120 60Z" fill="{th['gilt']}" stroke-width="1.8"/>
<path d="M80 54H120" stroke-width="1.2"/>
<g fill="{th['bead']}" stroke-width="1.2"><circle cx="78" cy="40" r="3"/><circle cx="100" cy="34" r="3.4"/><circle cx="122" cy="40" r="3"/></g>
</g></g>'''
    return g

def concave_rect(x, y, x2, y2, c):
    return (f"M{x + c} {y}H{x2 - c}A{c} {c} 0 0 0 {x2} {y + c}V{y2 - c}A{c} {c} 0 0 0 {x2 - c} {y2}"
            f"H{x + c}A{c} {c} 0 0 0 {x} {y2 - c}V{y + c}A{c} {c} 0 0 0 {x + c} {y}Z")

def flourish(cx, y, half, th, w=1.4):
    """Ruled divider with central lozenge and little end curls."""
    L = th["line"]
    return (f'<g fill="none" stroke="{L}" stroke-width="{w}">'
            f'<path d="M{cx - half} {y}H{cx - 22}M{cx + 22} {y}H{cx + half}"/>'
            f'<path d="M{cx - half} {y - 3}H{cx - 40}M{cx + 40} {y - 3}H{cx + half}" stroke-width="0.8"/>'
            f'<path d="M{cx - half} {y + 3}H{cx - 40}M{cx + 40} {y + 3}H{cx + half}" stroke-width="0.8"/>'
            f'<path d="M{cx - 18} {y}L{cx} {y - 8}L{cx + 18} {y}L{cx} {y + 8}Z" fill="{th["madder"]}"/>'
            f'<circle cx="{cx - half}" cy="{y}" r="3" fill="{L}"/><circle cx="{cx + half}" cy="{y}" r="3" fill="{L}"/></g>')

def wordmark_body(th, ox=0, oy=0, W=1600, with_sub=True):
    """Text block, centred on x = ox + W/2. Returns (svg, height used) ; baselines relative to oy."""
    L, M = th["line"], th["madder"]
    cx = ox + W / 2
    out = []
    nat = 124; shp = 188
    wn = T.width("NATION", nat, "display", 0.04)
    ya = oy + 0
    # NATION row
    out.append(f'<path fill="{L}" d="{T.path("NATION", cx, ya, nat, "display", 0.04, "middle")}"/>')
    gap = 54
    out.append(f'<path fill="{M}" d="{T.path("A", cx - wn / 2 - gap, ya, 100, "italic", 0, "end", {"salt": True, "kern": True})}"/>')
    out.append(f'<path fill="{M}" d="{T.path("OF", cx + wn / 2 + gap, ya, 100, "italic", 0.04, "start")}"/>')
    # SHOPKEEPERS
    ys = ya + 158
    out.append(f'<path fill="{L}" d="{T.path("SHOPKEEPERS", cx, ys, shp, "display", 0.03, "middle")}"/>')
    h = ys - oy
    if with_sub:
        yf = ys + 46
        out.append(flourish(cx, yf, 520, th))
        out.append(f'<path fill="{th["soft"]}" d="{T.path("INDUSTRY AND DYNASTY, 1770–1914", cx, yf + 56, 33, "franklin", 0.30, "middle")}"/>')
        h = yf + 56 - oy
    return "\n".join(out), h

def logo_full(th=DARK_THEME, board=True):
    W, H = 1600, 700
    L = th["line"]
    parts = []
    x1, y1, x2, y2 = 26, 134, 1574, 678
    if board:
        parts.append(f'<path d="{concave_rect(x1, y1, x2, y2, 30)}" fill="{th["ground"]}" stroke="{L}" stroke-width="6"/>')
        parts.append(f'<path d="{concave_rect(x1 + 16, y1 + 16, x2 - 16, y2 - 16, 18)}" fill="none" stroke="{L}" stroke-width="1.6"/>')
        parts.append(f'<path d="{concave_rect(x1 + 22, y1 + 22, x2 - 22, y2 - 22, 14)}" fill="none" stroke="{th["gilt"]}" stroke-width="1"/>')
        for (px, py) in [(x1, y1), (x2, y1), (x1, y2), (x2, y2)]:
            parts.append(f'<circle cx="{px}" cy="{py}" r="13" fill="{th["madder"]}" stroke="{L}" stroke-width="2.5"/><circle cx="{px}" cy="{py}" r="4.5" fill="{th["gilt"]}" stroke="{L}" stroke-width="1.2"/>')
        # side ornaments: little fleuron rows
        for sx in (x1 + 70, x2 - 70):
            parts.append(f'<g fill="{th["madder"]}" stroke="{L}" stroke-width="1.2"><path d="M{sx} 330l12 14l-12 14l-12 -14z"/><path d="M{sx} 450l12 14l-12 14l-12 -14z"/></g>')
            parts.append(f'<path d="M{sx} 358V450" stroke="{L}" stroke-width="1.2"/><circle cx="{sx}" cy="404" r="4.5" fill="{th["gilt"]}" stroke="{L}" stroke-width="1.2"/>')
    parts.append(emblem(800, 134, 112, th, "lf"))
    body, _ = wordmark_body(th, 0, 370, W)
    parts.append(body)
    return svg(W, H, "\n".join(parts), "A Nation of Shopkeepers: logo")

def logo_wordmark(th=DARK_THEME):
    W, H = 1600, 520
    body, h = wordmark_body(th, 0, 140, W)
    return svg(W, H, body, "A Nation of Shopkeepers: wordmark")

def logo_emblem(th=DARK_THEME):
    return svg(200, 200, emblem(100, 100, 94, th, "le"), "A Nation of Shopkeepers: emblem")
