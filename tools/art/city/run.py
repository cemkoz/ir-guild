#!/usr/bin/env python3 -I
"""Generate city plans. Usage: python3 -I run.py [manchester birmingham]"""
import os, sys, json, importlib
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import city_lib
from city_lib import SIZE
from shapely.geometry import Polygon
ROOT = os.path.join(HERE, '..', '..', '..', 'client', 'assets', 'city')
for name in (sys.argv[1:] or ['manchester', 'birmingham']):
    m = importlib.import_module(name); spec = m.SPEC
    svg, geo, nb, nf = city_lib.build(spec)
    d = os.path.join(ROOT, name); os.makedirs(d, exist_ok=True)
    open(os.path.join(d, 'plan.svg'), 'w').write(svg)
    out = []
    for p in spec['plots']:
        w, h, sc = SIZE[p['size']]
        cx, cy = p['cx'], p['cy']
        poly = [[cx - w/2, cy - h/2], [cx + w/2, cy - h/2], [cx + w/2, cy + h/2], [cx - w/2, cy + h/2]]
        fs = (w/64*0.95) if (p['building'] or '').startswith('filler') else sc
        r = dict(id=p['id'], kind=p['kind'], polygon=poly, anchor=[cx, cy + h/2 - 6], size=p['size'], terrain=p['terrain'],
                 initial_state=p['initial_state'], building=p['building'], draw_scale=round(fs,3), notes=p['notes'])
        out.append(r)
        # validation
        rect = p['_rect']
        if rect.intersects(geo['water']): print(name, p['id'], 'overlaps WATER')
        if rect.intersects(geo['streets']): print(name, p['id'], 'overlaps STREET')
        if rect.intersects(geo['blocks']): print(name, p['id'], 'overlaps BLOCKS')
        if not geo['frame'].buffer(-30).contains(rect): print(name, p['id'], 'near frame')
    for i, a in enumerate(spec['plots']):
        for b in spec['plots'][i+1:]:
            if a['_rect'].buffer(4).intersects(b['_rect']): print(name, a['id'], 'x', b['id'])
    json.dump(dict(city=name, width=spec['W'], height=spec['H'], plots=out, props=spec.get('props', [])), open(os.path.join(d, 'plots.json'), 'w'), indent=1)
    print(name, 'blocks', nb, 'fields', nf, 'bytes', len(svg))
