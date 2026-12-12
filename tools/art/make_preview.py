#!/usr/bin/env python3 -I
"""Write _preview.html and _sheet.html in the map folder. Usage: make_preview.py <map_dir>"""
import json, sys, math
D = sys.argv[1]
lay = json.load(open(f"{D}/britain_layout.json"))
C = {c["id"]: c for c in lay["cities"]}
INK, PRUS, OCH, PL = "#2B2420", "#2F4F6F", "#C3913A", "#F7F1E3"
links = [("liverpool","manchester","canal"),("manchester","sheffield","road"),("birmingham","london","road"),("birmingham","liverpool","road"),("birmingham","sheffield","road"),("liverpool","london","sea"),("manchester","london","road")]
def seapath(a, b):  # coastal route: bow out via the Irish Sea/Cornwall is the client's job; preview just curves
    return None
o = []
for a, b, m in links:
    A, B = C[a], C[b]; ax, ay, bx, by = A["x"], A["y"], B["x"], B["y"]
    if m == "sea":  # liverpool -> london by sea: out of the Mersey, round Land's End and up the Channel (hand waypoints in lon/lat)
        pts = [(ax, ay)] + [(800 + (lo + 3.5) * 0.580703 * 165, 1000 - (la - 55.3) * 165) for lo, la in [(-3.4, 53.6), (-4.7, 53.7), (-5.3, 53.0), (-5.9, 52.0), (-5.6, 51.2), (-6.3, 50.0), (-5.2, 49.7), (-3.5, 49.9), (-1.3, 50.4), (0.3, 50.5), (1.6, 51.2), (1.8, 51.5), (1.1, 51.55)]] + [(bx, by)]
    else:
        pts = [(ax, ay), (bx, by)]
    d = "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts)
    if m == "road":
        o.append(f'<path d="{d}" stroke="{OCH}" stroke-width="5" fill="none" stroke-linecap="round"/><path d="{d}" stroke="{PL}" stroke-width="1.8" fill="none" stroke-linecap="round"/>')
    elif m == "canal":
        o.append(f'<path d="{d}" stroke="{PRUS}" stroke-width="3" fill="none" stroke-linecap="round"/><path d="{d}" stroke="{PRUS}" stroke-width="12" stroke-dasharray="1.6 22.4" fill="none"/>')
    else:
        o.append(f'<path d="{d}" stroke="{PRUS}" stroke-width="2" stroke-dasharray="10 6" fill="none" stroke-linecap="round" stroke-linejoin="round"/>')
for c in lay["cities"]:
    if c["mvp"]:
        o.append(f'<image href="city_{c["tier"]}.svg" x="{c["x"]-30}" y="{c["y"]-30}" width="60" height="60"/>')
    else:
        o.append(f'<image href="city_{c["tier"]}.svg" x="{c["x"]-20}" y="{c["y"]-20}" width="40" height="40" opacity=".0"/>')
lab = "".join(f'<circle cx="{c["x"]}" cy="{c["y"]}" r="3" fill="#B5432F"/>' for c in lay["cities"] if not c["mvp"])
vb = '{} {} {} {}'.format(*lay["viewBox"])
open(f"{D}/_preview.html", "w").write(f'''<!doctype html><html><body style="margin:0;background:#EFE6D2"><svg xmlns="http://www.w3.org/2000/svg" viewBox="{vb}" width="1000" height="1250" style="display:block">
<image href="britain.svg" x="0" y="0" width="1600" height="2000"/>{lab}{"".join(o)}</svg></body></html>''')
# contact sheet
items = [("city_town",48),("city_borough",48),("city_great_town",48),("city_metropolis",48),("city_ring_selected",48),("city_ring_hover",48),
         ("hills_hachure",32),("woodland",32),("canal_lock",32),("port",32),("rail_junction",32),("region_hatch_pattern",32)]
cells = ""
for n, s in items:
    cells += f'<div class="c"><img src="{n}.svg" width="{s*3}" height="{s*3}"><img src="{n}.svg" width="{s}" height="{s}" style="margin-left:14px"><br>{n}</div>'
lk = "".join(f'<div class="c"><img src="{n}.svg" width="400" height="80"><br>{n}</div>' for n in ("link_road","link_canal","link_coastal_sea","link_rail"))
mk = "".join(f'<img src="city_{t}.svg" width="48" style="background:#DCD0AC;margin:4px">' for t in ("town","borough","great_town","metropolis"))
mk += "".join(f'<img src="city_{t}.svg" width="32" style="background:#DCD0AC;margin:4px">' for t in ("town","borough","great_town","metropolis"))
open(f"{D}/_sheet.html", "w").write(f'''<!doctype html><html><body style="margin:0;padding:20px;background:#EFE6D2;font:12px sans-serif;width:1360px">
<style>.c{{display:inline-block;margin:10px;text-align:center;vertical-align:top}}</style>{cells}<div>{mk}</div><div>{lk}</div>
<div><img src="britain.svg" width="400" style="margin:10px"></div></body></html>''')
