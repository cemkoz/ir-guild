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
GROWTH = json.load(open(os.path.join(HERE, 'growth_plots.json'))) if os.path.exists(os.path.join(HERE, 'growth_plots.json')) else {}

def spec_of(name):
    """The town spec plus its growth plots (ADR-026, placed by growth_plots.py), so every edition keeps their ground clear."""
    spec = importlib.import_module(name).SPEC
    have = {p['id'] for p in spec['plots']}
    spec['plots'] = spec['plots'] + [dict(g) for g in GROWTH.get(name, []) if g['id'] not in have]
    return spec
def editions(name):
    """Era editions beside plan.svg (the 1770 edition): plan_<era>.svg, plus plan_<era>_rail.svg when the spec has a
    railway open by that era. The client picks the newest edition <= the game year (rail only with a sim rail link)."""
    spec = spec_of(name)
    d = os.path.join(ROOT, name)
    for era in city_lib.EDITIONS[1:]:
        for rail in (False, True):
            if rail and not any(r['from'] <= era for r in spec.get('rails', [])): continue
            svg, geo, nb, nf = city_lib.build(spec, era, rail)
            bad = [p['id'] for p in spec['plots'] if p['kind'] != 'fixture' and (p['_rect'].intersects(geo['rail']) or p['_rect'].intersects(geo['water']))]
            assert not bad, f'{name} {era} rail={rail}: plots hit by growth/rail {bad}'
            fn = f'plan_{era}{"_rail" if rail else ""}.svg'
            open(os.path.join(d, fn), 'w').write(svg)
            print(name, fn, 'blocks', nb, 'fields', nf, 'kB', len(svg) // 1024)

args = sys.argv[1:]
if args and args[0] == '--eras':
    for name in args[1:]: editions(name)
    sys.exit(0)
for name in (args or ['liverpool', 'sheffield', 'london']):
    m = importlib.import_module(name); spec = spec_of(name)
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
        if p.get('sim_id'):   # growth plot: id fixed by data/game/towns.json, not counted in sim_plot_counts
            r['sim_id'] = p['sim_id']; r['sim_kind'] = p['sim_id'].rsplit('-', 1)[0]
        elif old:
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
