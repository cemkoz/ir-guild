#!/usr/bin/env python3 -I
"""Generate city plans. Usage: python3 -I run.py [liverpool sheffield london]   (default: the three newer cities).
Writes plan.svg + plots.json. sim_id/sim_kind: from spec plot key 'sim' (kind override) else terrain mapping
waterside->riverside, canal->wharf, street->town, edge->field. Fixtures and 'unavailable' plots get null.
Legacy cities (manchester, birmingham) keep the sim_ids already present in their plots.json."""
import os, sys, json, importlib
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import city_lib
from city_lib import SIZE
ROOT = os.path.join(HERE, '..', '..', '..', 'client', 'assets', 'city')
MAP = {'waterside': 'riverside', 'canal': 'wharf', 'street': 'town', 'edge': 'field'}
for name in (sys.argv[1:] or ['liverpool', 'sheffield', 'london']):
    m = importlib.import_module(name); spec = m.SPEC
    svg, geo, nb, nf = city_lib.build(spec)
    d = os.path.join(ROOT, name); os.makedirs(d, exist_ok=True)
    open(os.path.join(d, 'plan.svg'), 'w').write(svg)
    old = {}
    if name in ('manchester', 'birmingham') and os.path.exists(os.path.join(d, 'plots.json')):
        od = json.load(open(os.path.join(d, 'plots.json'))); old = {p['id']: p for p in od['plots']}
    out = []; counters = {}
    for p in spec['plots']:
        w, h, sc = SIZE[p['size']]
        cx, cy = p['cx'], p['cy']
        poly = [[cx - w/2, cy - h/2], [cx + w/2, cy - h/2], [cx + w/2, cy + h/2], [cx - w/2, cy + h/2]]
        fs = (w/64*0.95) if (p['building'] or '').startswith('filler') else sc
        r = dict(id=p['id'], kind=p['kind'], polygon=poly, anchor=[cx, cy + h/2 - 6], size=p['size'], terrain=p['terrain'],
                 initial_state=p['initial_state'], building=p['building'], draw_scale=round(fs,3), notes=p['notes'])
        if old:
            r['sim_id'] = old.get(p['id'], {}).get('sim_id'); r['sim_kind'] = old.get(p['id'], {}).get('sim_kind')
        elif p['kind'] == 'fixture' or p['initial_state'] == 'unavailable':
            r['sim_id'] = None; r['sim_kind'] = None
        else:
            k = p.get('sim') or MAP[p['terrain']]
            counters[k] = counters.get(k, 0) + 1
            r['sim_id'] = f'{k}-{counters[k]}'; r['sim_kind'] = k
        out.append(r)
        rect = p['_rect']
        if rect.intersects(geo['water']): print(name, p['id'], 'overlaps WATER')
        if rect.intersects(geo['streets']) and p['kind'] != 'fixture': print(name, p['id'], 'overlaps STREET')
        if rect.intersects(geo['blocks']): print(name, p['id'], 'overlaps BLOCKS')
        if not geo['frame'].buffer(-30).contains(rect): print(name, p['id'], 'near frame')
    for i, a in enumerate(spec['plots']):
        for b in spec['plots'][i+1:]:
            if a['_rect'].buffer(4).intersects(b['_rect']): print(name, a['id'], 'x', b['id'])
    if not old:
        counts = dict(sorted(counters.items()))
        want = getattr(m, 'COUNTS', None)
        assert want is not None and counts == want, f'{name}: sim counts {counts} != required {want}'
        print(name, 'sim_plot_counts OK', counts)
    else:
        counts = od['sim_plot_counts']
    top = dict(city=name, width=spec['W'], height=spec['H'], plots=out, props=spec.get('props', []), sim_plot_counts=counts)
    if spec.get('notes'): top['notes'] = spec['notes']
    json.dump(top, open(os.path.join(d, 'plots.json'), 'w'), indent=1)
    print(name, 'blocks', nb, 'fields', nf, 'bytes', len(svg))
