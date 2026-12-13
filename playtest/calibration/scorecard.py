#!/usr/bin/env python3
"""Calibration scorecard: simulated moments vs data/history moment_* series.

Usage: scorecard.py SIM_DIR [--lineup none] [--md]
SIM_DIR holds gaps.csv (irguild-playtest gaps), sectors.csv and works.csv (irguild-playtest sectors).
Each target observation gets sigma = (high-low)/4 (bands read as ~±2σ, per research), the simulated value is the
median across seeds of the annual mean in a ±2-year window around the target year, and z = (sim-target)/sigma.
Objective J = Σ z² over matched moments (the SMM criterion with a diagonal weight).
Moments with no simulated counterpart yet are listed as unmatched.
"""
import argparse, os, sys
import numpy as np, pandas as pd, yaml

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SERIES = os.path.join(ROOT, 'data', 'history', 'series')

# breakdown -> (good, dest city, origin city): moment = price_dest / price_origin - 1
GAPS = {
    'coal_london_ex_duty_over_newcastle_fob': ('coal', 'london', 'newcastle'),
    'raw_cotton_manchester_over_liverpool': ('raw_cotton', 'manchester', 'liverpool'),
    'grey_cloth_london_over_manchester': ('cotton_cloth', 'london', 'manchester'),
    'pig_iron_london_over_midlands_works': ('pig_iron', 'london', 'birmingham'),
    'cotton_liverpool_over_new_orleans': ('raw_cotton', 'liverpool', 'us_south'),
}
DOMESTIC = {'birmingham', 'liverpool', 'london', 'manchester', 'newcastle', 'sheffield'}
# breakdown -> building types whose pooled return on works capital stands in (gross of interest)
PROFIT = {
    'cotton_spinning_frontier_firm': ['spinning_mill'],
    'cotton_spinning_established_firm': ['spinning_mill'],
    'iron_works_frontier': ['blast_furnace'],
    'iron_works_mature': ['blast_furnace'],
    'coal_mining': ['coal_pit'],
    'economy_wide_net_profit_rate': None,  # all types pooled
}


def load(name):
    with open(os.path.join(SERIES, name + '.yaml')) as f:
        return yaml.safe_load(f)['observations']


def city_prices(g):
    a = g[['lineup', 'seed', 'year', 'good', 'city_a', 'price_a']].rename(columns={'city_a': 'city', 'price_a': 'p'})
    b = g[['lineup', 'seed', 'year', 'good', 'city_b', 'price_b']].rename(columns={'city_b': 'city', 'price_b': 'p'})
    return pd.concat([a, b]).drop_duplicates(['lineup', 'seed', 'year', 'good', 'city'])


def window(df, year, w=2):
    return df[(df.year >= year - w) & (df.year <= year + w)]


def conversion(name, default):
    """Capacity-to-employment conversions research added to moment_firm_size_distribution (PR 64), else defaults."""
    for o in load('moment_firm_size_distribution'):
        if o['breakdown'] == name: return o['value']
    return default


WEEKS_PER_MONTH = 4


def labour_productivity():
    """Relative labour productivity per method (ADR-012 technologies.json), {} without methods."""
    p = os.path.join(ROOT, 'data', 'game', 'technologies.json')
    if not os.path.exists(p): return {}
    import json
    with open(p) as f: d = json.load(f)
    return {m['id']: float(m.get('labourProductivity', 1)) for t in d.get('types', []) for m in t['methods']}


def firm_size_rows(w, unmatched):
    """Employees inferred from output: spinning yarn lb/week ÷ lb per worker-week. Research's 52 lb is the self-acting
    mule (c.1840); other methods scale by their relative labour productivity in technologies.json."""
    lb_sa = conversion('spinning_yarn_lb_per_worker_week', 52)
    lp = labour_productivity()
    lp_sa = lp.get('self_acting_mule', 1.0)
    def lb_per_worker(method): return lb_sa * lp.get(method, lp_sa) / lp_sa if lp else lb_sa
    out = []
    for o in load('moment_firm_size_distribution'):
        b, y = o['breakdown'], o['year']
        x = window(w, y, 2)
        spin = x[x.type == 'spinning_mill']
        if b.startswith('cotton_') or b == 'manchester_median_textile_firm_employees':
            if spin.empty: unmatched.add(b + ' (no mills in sim)'); continue
            spin = spin.assign(emp=spin.output_month / WEEKS_PER_MONTH / spin.get('method', pd.Series('', index=spin.index)).map(lb_per_worker))
            firms = spin.groupby(['seed', 'year', 'firm']).emp.sum().reset_index()
            if b == 'cotton_mean_employees_per_factory': v = spin.groupby('seed').emp.mean().median()
            elif b == 'cotton_mean_employees_per_firm_lancashire': v = firms.groupby('seed').emp.mean().median()
            elif b == 'cotton_share_of_firms_under_100_employees': v = firms.groupby('seed').emp.apply(lambda e: (e < 100).mean()).median()
            elif b == 'cotton_share_of_workers_in_firms_500_plus': v = firms.groupby('seed').emp.apply(lambda e: e[e >= 500].sum() / max(e.sum(), 1e-9)).median()
            elif b == 'manchester_median_textile_firm_employees': v = firms.groupby('seed').emp.median().median()
            else: unmatched.add(b); continue
        elif b == 'coal_mean_output_per_colliery_long_tons':
            c = x[x.type == 'coal_pit']
            if c.empty: unmatched.add(b + ' (no pits in sim)'); continue
            v = (c.output_month * 12).groupby(c.seed).mean().median()  # coal unit = 1,016 kg = 1 long ton
        else:
            unmatched.add(b); continue
        out.append(('firm_size', b, o, v))
    return out


def failure_rows(w, unmatched):
    """Works-level exit (a cotton works alive at end of year t and gone at t+1) and 5-year survival of entrants."""
    out = []
    cot = w[w.type.isin(['spinning_mill', 'weaving_shed'])]
    alive = cot.groupby(['seed', 'year']).id.apply(set)
    for o in load('moment_business_failures'):
        b, y = o['breakdown'], o['year']
        if b == 'cotton_firm_annual_exit_rate':
            r = []
            for (seed, yr), ids in alive.items():
                if y - 5 <= yr <= y + 5 and (seed, yr + 1) in alive and ids:
                    r.append((seed, len(ids - alive[(seed, yr + 1)]) / len(ids)))
            if not r: unmatched.add(b); continue
            v = pd.DataFrame(r, columns=['seed', 'e']).groupby('seed').e.mean().median()
        elif b == 'cotton_firm_5yr_survival_new_entrants':
            r = []
            for seed in cot.seed.unique():
                for yr in range(y - 5, y + 6):
                    if (seed, yr - 1) not in alive or (seed, yr) not in alive or (seed, yr + 5) not in alive: continue
                    new = alive[(seed, yr)] - alive[(seed, yr - 1)]
                    if new: r.append((seed, len(new & alive[(seed, yr + 5)]) / len(new)))
            if not r: unmatched.add(b + ' (no entrants)'); continue
            v = pd.DataFrame(r, columns=['seed', 's']).groupby('seed').s.mean().median()
        else:
            unmatched.add(b); continue
        out.append(('failures', b, o, v))
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('sim_dir'); ap.add_argument('--lineup', default='none'); ap.add_argument('--md', action='store_true')
    a = ap.parse_args()
    rows, unmatched = [], set()

    gp = os.path.join(a.sim_dir, 'gaps.csv')
    if os.path.exists(gp):
        g = pd.read_csv(gp, keep_default_na=False)
        g = g[g.lineup == a.lineup]
        cp = city_prices(g).pivot_table(index=['seed', 'year', 'good'], columns='city', values='p').reset_index()
        for o in load('moment_regional_price_gaps'):
            b = o['breakdown']
            if b in GAPS:
                good, dst, org = GAPS[b]
                x = window(cp[cp.good == good], o['year'])
                if x.empty or dst not in x or org not in x: unmatched.add(b); continue
                sim = (x[dst] / x[org] - 1).groupby(x.seed).mean().median()
            elif b == 'wheat_inter_county_iqr_over_mean':
                x = window(cp[cp.good == 'grain'], o['year'])
                if x.empty: unmatched.add(b); continue
                cols = [c for c in x.columns if c in DOMESTIC]
                v = x[cols]
                sim = ((v.quantile(.75, axis=1) - v.quantile(.25, axis=1)) / v.mean(axis=1)).groupby(x.seed).mean().median()
            else:
                unmatched.add(b); continue
            rows.append(('price_gaps', b, o, sim))

    sp = os.path.join(a.sim_dir, 'sectors.csv')
    if os.path.exists(sp):
        s = pd.read_csv(sp, keep_default_na=False)
        s = s[s.lineup == ('handsoff' if a.lineup == 'none' else a.lineup)]
        for o in load('moment_profit_rates_by_sector'):
            b = o['breakdown']
            if b not in PROFIT: unmatched.add(b); continue
            x = window(s, o['year'], 5)
            if PROFIT[b]: x = x[x.type.isin(PROFIT[b])]
            if x.empty: unmatched.add(b + ' (no works in sim)'); continue
            per = x.groupby('seed')[['profit_gbp', 'capital_gbp']].sum()
            rows.append(('profit_rate_pct', b, o, 100 * (per.profit_gbp / per.capital_gbp).median()))

    wp = os.path.join(a.sim_dir, 'works.csv')
    if os.path.exists(wp):
        w = pd.read_csv(wp, keep_default_na=False)
        w = w[w.lineup == ('handsoff' if a.lineup == 'none' else a.lineup)]
        rows += firm_size_rows(w, unmatched)
        rows += failure_rows(w, unmatched)
    else:
        for name in ('moment_firm_size_distribution', 'moment_business_failures'):
            for o in load(name): unmatched.add(o['breakdown'])

    out = []
    for fam, b, o, sim in rows:
        lo, hi, t = o.get('low'), o.get('high'), o['value']
        sd = (hi - lo) / 4 if lo is not None and hi is not None else abs(t) * 0.25
        z = (sim - t) / sd if sd else np.nan
        out.append(dict(family=fam, moment=b, year=o['year'], target=t, low=lo, high=hi, sim=round(float(sim), 3), z=round(float(z), 2)))
    df = pd.DataFrame(out)
    J = float((df.z ** 2).sum())
    print(df.to_markdown(index=False) if a.md else df.to_string(index=False))
    print(f'\nJ = Σz² = {J:.1f} over {len(df)} moments; |z|>2 on {int((df.z.abs() > 2).sum())}')
    print('by family:', (df.assign(z2=df.z ** 2).groupby(['family', 'moment']).z2.sum().round(1)).to_dict())
    print('unmatched (no sim counterpart yet):', sorted(unmatched))


if __name__ == '__main__':
    sys.exit(main())
