#!/usr/bin/env python3 -I
"""Compose client/assets/city/_preview.html: plan.svg + building elevations + plot-state overlays (what the client will do)."""
import os, sys, json
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, '..', '..', '..', 'client', 'assets', 'city')
INK, SOFT, FAINT, PRUS, MAD, SOOT, GAMB, PL = "#2B2420", "#5A4E44", "#8C7E6E", "#2F4F6F", "#8E2F3A", "#4A4440", "#D9A936", "#F7F1E3"

# demo: plot id -> (state, building)
DEMO = {
 'liverpool': {
  'dock_1': ('owned', 'warehouse'), 'dock_3': ('selected', None), 'dock_4': ('rival', 'warehouse'), 'dock_5': ('hover', None),
  'shore_1': ('owned', 'shipyard'), 'shore_2': ('construction', None), 'street_1': ('owned', 'counting_house'),
  'street_2': ('rival', 'hardware_workshop'), 'street_3': ('owned', 'terraced_housing'), 'edge_4': ('owned', 'colliery'),
  'edge_1': ('owned', 'farm'), 'dock_6': ('rival', 'warehouse'),
 },
 'sheffield': {
  'riv_1': ('owned', 'cutlers_workshop'), 'riv_2': ('selected', None), 'riv_3': ('rival', 'water_mill'), 'riv_4': ('construction', None),
  'riv_5': ('owned', 'water_mill'), 'riv_6': ('hover', None), 'street_1': ('owned', 'cutlers_workshop'), 'street_2': ('rival', 'hardware_workshop'),
  'edge_4': ('owned', 'colliery'), 'edge_5': ('rival', 'colliery'), 'edge_1': ('owned', 'farm'),
 },
 'london': {
  'wharf_1': ('owned', 'warehouse'), 'wharf_2': ('rival', 'warehouse'), 'wharf_3': ('selected', None), 'wharf_4': ('owned', 'dock'),
  'wharf_5': ('construction', None), 'shore_1': ('owned', 'shipyard'), 'shore_2': ('rival', 'brewery'), 'shore_3': ('hover', None),
  'street_1': ('owned', 'counting_house'), 'street_2': ('rival', 'bank'), 'street_3': ('owned', 'exchange'), 'street_4': ('owned', 'newspaper_office'),
  'edge_5': ('owned', 'pottery_kiln'), 'edge_1': ('owned', 'farm'),
 },
 'newcastle': {
  'quay_1': ('owned', 'warehouse'), 'quay_2': ('rival', 'warehouse'), 'quay_3': ('selected', None), 'quay_4': ('hover', None),
  'shore_1': ('owned', 'shipyard'), 'shore_2': ('construction', None), 'street_1': ('owned', 'counting_house'), 'street_2': ('rival', 'hardware_workshop'),
  'edge_1': ('owned', 'colliery'), 'edge_2': ('rival', 'colliery'), 'edge_5': ('owned', 'colliery'), 'edge_7': ('owned', 'farm'),
 },
 'manchester': {
  'irwell_east_2': ('owned', 'spinning_mill'),
  'irk_1': ('construction', None),
  'canal_1': ('rival', 'warehouse'),
  'canal_3': ('selected', None),
  'canal_4': ('owned', 'counting_house'),
  'street_2': ('hover', None),
  'street_5': ('owned', 'weaving_shed'),
  'street_4': ('owned', 'hardware_workshop'),
  'irk_2': ('rival', 'cutlers_workshop'),
  'edge_1': ('owned', 'farm'),
  'edge_4': ('owned', 'colliery'),
  'irwell_east_1': ('owned', 'water_mill'),
  'street_1': ('rival', 'counting_house'),
 },
 'birmingham': {
  'canal_1': ('owned', 'warehouse'), 'canal_2': ('rival', 'warehouse'), 'canal_3': ('selected', None),
  'street_1': ('owned', 'hardware_workshop'), 'street_2': ('rival', 'cutlers_workshop'), 'street_3': ('construction', None),
  'street_4': ('hover', None), 'street_6': ('owned', 'counting_house'),
 }}

def overlay(p, state):
    pts = " ".join(f"{x},{y}" for x, y in p['polygon'])
    xs = [x for x, y in p['polygon']]; ys = [y for x, y in p['polygon']]
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    o = []
    if state == 'vacant':
        o.append(f'<polygon points="{pts}" fill="{GAMB}" fill-opacity=".20" stroke="{INK}" stroke-width="1.6" stroke-dasharray="7 5"/>')
    elif state == 'hover':
        o.append(f'<polygon points="{pts}" fill="{PL}" fill-opacity=".25" stroke="{INK}" stroke-width="2"/>')
    elif state == 'selected':
        o.append(f'<polygon points="{pts}" fill="{PRUS}" fill-opacity=".14" stroke="{PRUS}" stroke-width="2.4"/>')
        t = 12
        for (cx, cy, dx, dy) in ((x0, y0, 1, 1), (x1, y0, -1, 1), (x1, y1, -1, -1), (x0, y1, 1, -1)):
            o.append(f'<path d="M{cx-dx*5},{cy-dy*5+dy*t} L{cx-dx*5},{cy-dy*5} L{cx-dx*5+dx*t},{cy-dy*5}" fill="none" stroke="{PRUS}" stroke-width="3"/>')
    elif state in ('owned', 'construction'):
        o.append(f'<polygon points="{pts}" fill="{MAD}" fill-opacity=".10" stroke="{MAD}" stroke-width="1.4"/>')
    elif state == 'rival':
        o.append(f'<polygon points="{pts}" fill="{SOOT}" fill-opacity=".10" stroke="{SOOT}" stroke-width="2"/>')
    elif state == 'unavailable':
        o.append(f'<clipPath id="c_{p["id"]}"><polygon points="{pts}"/></clipPath>')
        h = []; k = x0 - (y1 - y0)
        while k < x1: h.append(f"M{k:.0f},{y1} L{k+(y1-y0):.0f},{y0}"); k += 9
        o.append(f'<polygon points="{pts}" fill="{FAINT}" fill-opacity=".12"/><path clip-path="url(#c_{p["id"]})" d="{"".join(h)}" stroke="{SOFT}" stroke-width="1" fill="none"/>'
                 f'<polygon points="{pts}" fill="none" stroke="{FAINT}" stroke-width="1.2"/>')
    return "".join(o)

def build(city):
    d = json.load(open(os.path.join(ROOT, city, 'plots.json')))
    demo = DEMO.get(city, {})
    under, over, items = [], [], []
    for p in d['plots']:
        st = p['initial_state']; b = p['building']
        if p['id'] in demo: st, b = demo[p['id']]
        if st == 'existing': st = 'fixture'
        if st in ('vacant', 'unavailable', 'selected', 'hover'): under.append(overlay(p, st))
        elif st in ('owned', 'rival', 'construction'): under.append(overlay(p, st))
        ax, ay = p['anchor']; sc = p['draw_scale']
        if b:
            if b.startswith('filler/'):
                items.append((ay, f'<image href="{b}.svg" x="{ax-32*sc:.1f}" y="{ay-44*sc:.1f}" width="{64*sc:.1f}" height="{48*sc:.1f}"/>'))
            else:
                items.append((ay, f'<image href="../buildings/{b}.svg" x="{ax-64*sc:.1f}" y="{ay-84*sc:.1f}" width="{128*sc:.1f}" height="{96*sc:.1f}"/>'))
        if st == 'construction':
            items.append((ay + .1, f'<image href="../buildings/construction_scaffold.svg" x="{ax-64*sc:.1f}" y="{ay-84*sc:.1f}" width="{128*sc:.1f}" height="{96*sc:.1f}"/>'))
        if st in ('owned', 'construction'):
            xs = [x for x, y in p['polygon']]; ys = [y for x, y in p['polygon']]
            fx, fy = max(xs) - 10, max(ys) - 2
            items.append((fy + 1, f'<image href="../buildings/player_flag.svg" x="{fx-6*1.7:.1f}" y="{fy-31*1.7:.1f}" width="{24*1.7:.1f}" height="{32*1.7:.1f}"/>'))
        if st == 'rival':
            xs = [x for x, y in p['polygon']]; ys = [y for x, y in p['polygon']]
            fx, fy = max(xs) - 10, max(ys) - 2
            fl = open(os.path.join(ROOT, '..', 'buildings', 'player_flag.svg')).read().replace('#8E2F3A', SOOT)
            items.append((fy + 1, f'<g transform="translate({fx-6*1.7:.1f},{fy-31*1.7:.1f}) scale(1.7)">' + fl.split('>', 1)[1].rsplit('</svg>', 1)[0].replace('id="h1"', 'id="h1r"').replace('url(#h1)', 'url(#h1r)') + '</g>'))
    for pr in d.get('props', []):
        w, h, gy = {'tree': (24, 32, 31), 'lamp': (16, 32, 31), 'cart': (32, 24, 22)}[pr['asset'].split('/')[1]]
        s = pr['s']
        items.append((pr['y'], f'<image href="{pr["asset"]}.svg" x="{pr["x"]-w/2*s:.1f}" y="{pr["y"]-gy*s:.1f}" width="{w*s:.1f}" height="{h*s:.1f}"/>'))
    items.sort(key=lambda t: t[0])
    W, H = d['width'], d['height']
    return (f'<div class="plan" style="width:{W}px;height:{H}px"><img src="{city}/plan.svg" width="{W}" height="{H}">'
            f'<svg viewBox="0 0 {W} {H}" width="{W}" height="{H}" stroke-linecap="round" stroke-linejoin="round">{"".join(under)}{"".join(i for _, i in items)}</svg></div>')

LEG = [('plot_vacant', 'Vacant, for sale'), ('plot_hover', 'Hover'), ('plot_selected', 'Selected'), ('plot_owned', 'Yours (pennant)'),
       ('plot_rival', 'Rival'), ('plot_unavailable', 'Unavailable')]
def legend():
    cells = "".join(f'<div class="lg"><img src="overlays/{k}.svg" width="176" height="96"><span>{t}</span></div>' for k, t in LEG)
    cells += '<div class="lg"><img src="../buildings/construction_scaffold.svg" width="128" height="96"><span>Under construction</span></div>'
    cells += '<div class="lg"><img src="filler/tree.svg" width="36"><img src="filler/lamp.svg" width="24"><img src="filler/cart.svg" width="48"><span>Street furniture</span></div>'
    return '<div class="legend">' + cells + '</div>'
CSS = ('<style>body{margin:0;background:#EFE6D2;font-family:"Libre Franklin",Arial,sans-serif}.plan{position:relative}.plan svg,.plan img{position:absolute;left:0;top:0}'
       '.legend{display:flex;gap:36px;padding:28px 60px;align-items:flex-end;flex-wrap:wrap;border-top:3px double #2B2420}'
       '.lg{display:flex;flex-direction:column;align-items:center;gap:6px;font-size:16px;color:#2B2420;letter-spacing:.04em}.lg img{display:inline-block}</style>')
for city in (sys.argv[1:] or ['liverpool', 'sheffield', 'london']):
    if not os.path.exists(os.path.join(ROOT, city, 'plots.json')): continue
    name = {'manchester': '_preview.html'}.get(city, f'_preview_{city}.html')
    open(os.path.join(ROOT, name), 'w').write('<!doctype html><meta charset="utf-8">' + CSS + '<body>' + build(city) + legend() + '</body>')
print('preview ok')
