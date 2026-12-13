import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from brand_lib import *
OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "client", "assets", "brand"))
pl, m, g, i = P["paper_light"], P["madder"], P["gilt"], P["ink"]
ICON = f'''<circle cx="32" cy="32" r="30" fill="{m}" stroke="{i}" stroke-width="3"/>
<circle cx="32" cy="32" r="25.5" fill="none" stroke="{pl}" stroke-width="1.6" stroke-dasharray="0.1 4.4"/>
<g stroke="{i}" stroke-width="2" fill="{pl}">
<path d="M14 24H50" stroke-width="3.2" fill="none"/>
<path d="M28.6 25.5L26 46H38L35.4 25.5Z"/>
<path d="M22 46H42V50H22Z" stroke-width="1.6"/><path d="M27.3 31H36.7M26.6 37H37.4" stroke-width="1" fill="none"/>
<path d="M14 25L10 38M14 25L22 38M50 25L42 38M50 25L54 38" fill="none" stroke-width="1.6" stroke="{pl}"/>
<path d="M8.5 38H23.5Q22.5 45 16 45Q9.5 45 8.5 38Z" fill="{g}"/>
<path d="M40.5 38H55.5Q54.5 45 48 45Q41.5 45 40.5 38Z" fill="{g}"/>
<circle cx="32" cy="24" r="3.4" fill="{g}"/>
<path d="M25.5 16L25 9.5L29 12.5L32 8L35 12.5L39 9.5L38.5 16Z" fill="{g}" stroke-width="1.6"/>
</g>'''
SMALL = f'''<circle cx="32" cy="32" r="30" fill="{m}" stroke="{i}" stroke-width="4"/>
<g stroke="{i}" stroke-width="3" fill="{pl}">
<path d="M13 25L9 40M13 25L21 40M51 25L43 40M51 25L55 40" fill="none" stroke="{pl}" stroke-width="2.6"/>
<path d="M12 25H52" stroke-width="7" fill="none"/><path d="M12 25H52" stroke="{pl}" stroke-width="3.2" fill="none"/>
<path d="M27.5 26L24 49H40L36.5 26Z"/>
<path d="M6.5 40H24.5Q23.5 48.5 15.5 48.5Q7.5 48.5 6.5 40Z" fill="{g}"/>
<path d="M39.5 40H57.5Q56.5 48.5 48.5 48.5Q40.5 48.5 39.5 40Z" fill="{g}"/>
<path d="M24 12L22.5 21H41.5L40 12L36 15.5L32 10L28 15.5Z" fill="{g}" stroke-width="2.4"/>
</g>'''
if __name__ == "__main__":
    open(os.path.join(OUT, "icon.svg"), "w").write(svg(64, 64, ICON, "A Nation of Shopkeepers: app icon"))
    open(os.path.join(OUT, "icon_small.svg"), "w").write(svg(64, 64, SMALL, "app icon, small sizes"))
