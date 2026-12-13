"""Menu / new-game / prospectus / multiplayer mocks (HTML, 1920x1080) into client/assets/ui/. Placeholder text only.
Run: python3 tools/art/ui/mock_menu.py ; then render_mocks_menu.sh. Paths are script-relative."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mock import dec, FONTS, CSS, R  # noqa: E402

CX = '../dynasty/png/2x/crest'
EXTRA = '''
body{background:#B7C6C4}
.bg{position:absolute;inset:0;width:1920px;height:1080px}
.veil{position:absolute;inset:0;background:#EFE6D2;opacity:.62}
.disp{font-family:CaslonDisplay,Caslon,serif;font-weight:400;letter-spacing:.01em}
.dim{color:#8C7E6E}
.tagp{display:inline-block;font:500 12px Franklin;letter-spacing:.08em;text-transform:uppercase;border:1px solid #8C7E6E;color:#5A4E44;padding:2px 9px;background:#F7F1E3;white-space:nowrap}
.tagp.rec{border-color:#3A6A5D;color:#3A6A5D}
.stamp{position:absolute;border:3px double #B5432F;color:#B5432F;font:500 17px Franklin;letter-spacing:.14em;text-transform:uppercase;padding:6px 18px;transform:rotate(-4deg);background:#F7F1E3}
/* title */
#sheetm{left:72px;top:446px;width:440px;padding:10px 10px 14px}
.mi{display:flex;align-items:center;height:64px;padding:0 20px;font:400 28px Caslon;border-bottom:1px solid #C9B892;position:relative}
.mi:last-of-type{border-bottom:0}
.mi.hov{background:#F7F1E3;box-shadow:inset 4px 0 #2F4F6F}
.mi.hov .t{border-bottom:2px solid #2B2420;padding-bottom:1px}
.mi.off{color:#8C7E6E}
.mi .tagp{margin-left:auto}
.hint{margin:10px 20px 4px;font:italic 400 18px Caslon;color:#5A4E44;border-top:1px solid #C9B892;padding-top:12px}
/* wizard */
.page{position:absolute;left:96px;top:48px;width:1728px;height:984px}
.page .in{padding:30px 48px 0}
.steps{display:flex;align-items:center;gap:14px}
.st{display:flex;align-items:center;gap:10px}
.dot{width:26px;height:26px;border-radius:50%;border:2px solid #8C7E6E;font:500 14px Franklin;display:flex;align-items:center;justify-content:center;color:#8C7E6E;background:#F7F1E3}
.st.done .dot{background:#2B2420;border-color:#2B2420;color:#F7F1E3}
.st.cur .dot{background:#2F4F6F;border-color:#2B2420;color:#F7F1E3}
.st .caps{color:#8C7E6E}.st.cur .caps,.st.done .caps{color:#2B2420}
.sl{width:56px;height:1px;background:#C9B892}
h1.disp{font-size:52px;line-height:1.1;margin:18px 0 0}
.nav{position:absolute;left:48px;right:48px;bottom:30px;display:flex;align-items:center}
.nav .mid{position:absolute;left:0;right:0;display:flex;justify-content:center;gap:12px;align-items:center;pointer-events:none}
.pd{width:12px;height:12px;border-radius:50%;border:1.5px solid #5A4E44;background:#F7F1E3}.pd.on{background:#2F4F6F;border-color:#2B2420;width:14px;height:14px}.pd.dn{background:#5A4E44}
.btn.big{height:54px;padding:0 28px;font-size:20px}
.btn.dis{border-image-source:url(png/button_disabled@2x.png);color:#8C7E6E}
.card{position:relative;background:#F7F1E3;border:1px solid #8C7E6E;outline:1px solid #C9B892;outline-offset:-6px}
.card.sel{border:3px solid #2F4F6F;outline:1px solid #C9B892}
.card .chk{position:absolute;right:16px;top:14px;display:flex;align-items:center;gap:8px}
.rad{width:22px;height:22px;border-radius:50%;border:2px solid #5A4E44;background:#F7F1E3;display:inline-block;position:relative}
.rad.on{border-color:#2B2420}.rad.on:after{content:"";position:absolute;inset:4px;border-radius:50%;background:#2F4F6F}
.fig{display:flex;gap:44px;margin-top:20px}.fig div{line-height:1.25}.fig .v{font-size:24px;display:block}
.fld{border:1px solid #5A4E44;background:#F7F1E3;height:52px;display:flex;align-items:center;padding:0 16px;font:400 24px Caslon;width:360px;box-shadow:inset 0 2px 0 #E2D5B8}
.thumb{width:46px;height:46px;border:1px solid #C9B892;background:#F7F1E3;display:flex;align-items:center;justify-content:center}.thumb img{width:34px;height:34px;object-fit:contain}
.thumb.on{border:2px solid #2F4F6F;background:#EFE6D2}
.grp{display:flex;flex-direction:column;gap:8px}.grp .row{display:flex;gap:8px}
/* prospectus book */
.book{position:absolute;left:96px;top:100px;width:1728px;height:800px;background:#4A4440;border:2px solid #2B2420;padding:14px}
.pg{position:absolute;top:14px;height:770px;background:#EFE6D2;border:1px solid #C9B892}
.pg:after{content:"";position:absolute;inset:10px;border:1px solid #C9B892;pointer-events:none}
.pg.l{left:14px;width:842px}.pg.r{left:872px;width:842px}
.spine{position:absolute;left:856px;top:14px;width:16px;height:770px;background:#E2D5B8;border-left:1px solid #8C7E6E;border-right:1px solid #8C7E6E}
.lobbyrow{display:flex;align-items:center;gap:20px;height:64px;border-bottom:1px solid #C9B892;padding:0 8px}
'''


def shell(title, body):
    if 'class="box sheet page"' in body:
        body = body + BRAND
    elif 'class="book"' in body:
        body = body + BRAND.replace('right:136px;top:64px', 'right:96px;top:22px')
    return (f'<!doctype html><html><head><meta charset="utf-8"><title>{title}</title><style>{FONTS}{CSS}{EXTRA}</style></head><body>'
            f'<img class="bg" src="../menu/png/2x/title_vignette.png">{body}</body></html>')


BRAND = ('<div style="position:absolute;right:136px;top:64px;display:flex;align-items:center;gap:14px;z-index:5">'
         '<img src="../brand/png/logo_emblem@2x.png" width="56" height="56"><img src="../brand/png/logo_wordmark@2x.png" width="220"></div>')


def veil(): return '<div class="veil"></div>'


MOCKTAG = '<div class="mock" style="left:32px;top:1046px;z-index:9">Mock &mdash; placeholder text &mdash; not game data</div>'


def steps(cur):
    items = ['Scenario', 'Your house', 'Before you begin']
    out = ''
    for i, t in enumerate(items, 1):
        cls = 'done' if i < cur else 'cur' if i == cur else ''
        out += f'<div class="st {cls}"><span class="dot">{"&#10003;" if i < cur else i}</span><span class="caps">{t}</span></div>' + ('<div class="sl"></div>' if i < 3 else '')
    return f'<div class="steps">{out}</div>'


def dots(n, cur, cls='pd'):
    return ''.join(f'<span class="pd {"on" if i == cur else "dn" if i < cur else ""}"></span>' for i in range(n))


# ============================================================================ a. title
def title():
    items = [('Continue', 'hov0', ''), ('New game', 'hov', ''), ('Load game', '', ''), ('Multiplayer', 'off', '<span class="tagp">In preparation</span>'),
             ('Compendium', '', ''), ('Settings', '', ''), ('Quit', '', '')]
    ico = {'Continue': 'continue', 'New game': 'new_game', 'Load game': 'load', 'Multiplayer': 'multiplayer', 'Compendium': 'compendium', 'Settings': 'settings', 'Quit': 'quit'}
    rows = ''.join(f'<div class="mi {c if c in ("hov", "off") else ""}"><img src="png/icons/48/menu_{ico[t]}.png" width="24" height="24" style="margin-right:16px;{"opacity:.45" if c == "off" else ""}"><span class="t">{t}</span>{tag}</div>' for t, c, tag in items)
    cart = '<img src="../brand/png/logo_full@2x.png" style="position:absolute;left:580px;top:28px;width:760px">'
    word = ''
    sheet = (f'<div class="box sheet" id="sheetm">{rows}<div class="hint">Begin a new house in 1770.</div></div>')
    foot = '<div class="caps" style="position:absolute;right:32px;bottom:22px;background:#EFE6D2;border:1px solid #C9B892;padding:3px 10px">v0.1 &middot; build 0000 &middot; MOCK</div>'
    return shell('A Nation of Shopkeepers title mock', cart + word + sheet + foot + MOCKTAG.replace('left:32px;top:1046px', 'left:560px;top:1046px'))


# ============================================================================ b. new game: your house
def figs(cash, works, town):
    return (f'<div class="fig"><div><span class="caps">Cash</span><span class="n v">{cash}</span></div>'
            f'<div><span class="caps">Starting works</span><span class="n v" style="font-family:Caslon;font-weight:400;font-size:22px">{works}</span></div>'
            f'<div><span class="caps">Home town</span><span class="v" style="font-size:24px">{town}</span></div></div>')


def house():
    def card(img, name, desc, f, note, sel):
        chk = ('<div class="chk"><span class="tagp rec">Chosen</span><span class="rad on"></span></div>' if sel else '<div class="chk"><span class="rad"></span></div>')
        return (f'<div class="card{" sel" if sel else ""}" style="width:812px;height:424px;padding:22px 24px">{chk}'
                f'<div style="display:flex;gap:24px"><img src="../menu/png/2x/{img}.png" style="width:352px;height:205px;border:1px solid #2B2420;flex:none">'
                f'<div style="padding-top:6px;padding-right:110px"><div style="font:700 28px Caslon">{name}</div><div style="font-size:19px;line-height:1.4;margin-top:8px;color:#2B2420">{desc}</div></div></div>'
                f'{f}<div class="ital" style="position:absolute;left:24px;right:24px;bottom:22px;font-size:19px;border-top:1px solid #C9B892;padding-top:14px">{note}</div></div>')
    c1 = card('start_merchant', 'Merchant-manufacturer', 'A Manchester fustian merchant with ready money and no land. Free to build, but every pound is at risk.',
              figs(dec(2400000), 'None yet', 'Manchester'), 'Free to build; every pound at risk.', True)
    c2 = card('start_gentry', 'Landed gentry', 'A Warwickshire squire: little cash, but an estate farm and a coal pit near Birmingham. Asset-rich, cash-poor.',
              figs(dec(576000), 'A farm and a coal pit', 'Birmingham'), 'Safe footing, slow start; land is your capital.', False)
    th = lambda src, on=False: f'<div class="thumb{" on" if on else ""}"><img src="{CX}/{src}.png"></div>'
    crest = f'<img src="{CX}/examples/crest_ex1_cog_pale.png" style="width:96px;height:96px">'
    picker = (f'<div style="display:flex;align-items:center;gap:22px">{crest}<div class="grp"><span class="caps">Shield</span><div class="row">{th("shields/shield_english", True)}{th("shields/shield_heater")}{th("shields/shield_lozenge")}</div></div>'
              f'<div class="grp"><span class="caps">Division</span><div class="row">{th("divisions/division_per_pale", True)}{th("divisions/division_chevron")}{th("divisions/division_chief")}{th("divisions/division_quarterly")}</div></div>'
              f'<div class="grp"><span class="caps">Charge</span><div class="row">{th("charges/charge_cog", True)}{th("charges/charge_shuttle")}{th("charges/charge_anchor")}{th("charges/charge_beehive")}{th("charges/charge_wheatsheaf")}</div></div>'
              f'<div class="btn" style="align-self:flex-end;margin-left:6px">Random</div></div>')
    body = f'''{veil()}<div class="box sheet page"><div class="in">{steps(2)}
<h1 class="disp">Your house</h1><div class="ital" style="margin-top:2px">Choose how your family begins in 1770. You can read more about each start in the Compendium.</div>
<div style="display:flex;gap:28px;margin-top:22px">{c1}{c2}</div>
<div style="display:flex;gap:60px;margin-top:40px;align-items:flex-start"><div><span class="caps">House name</span><div style="display:flex;gap:12px;margin-top:6px"><div class="fld">Ashworth</div><div class="btn big" style="height:52px;padding:0 16px;font-size:18px">Suggest another</div></div></div>
<div style="flex:1"><span class="caps">Crest</span><div style="margin-top:6px">{picker}</div></div></div></div>
<div class="nav"><div class="btn big"><img src="png/icons/24/back.png" width="22">Back</div><div class="mid">{dots(3, 1)}</div><div class="btn big pri" style="margin-left:auto">Next</div></div></div>'''
    return shell('A Nation of Shopkeepers new game: your house', body + MOCKTAG)


# ============================================================================ c. before you begin
def before():
    def opt(img, t, d, sel, tag=''):
        return (f'<div class="card{" sel" if sel else ""}" style="width:520px;height:520px;padding:24px 26px">'
                f'<img src="../menu/png/2x/{img}.png" style="width:466px;height:284px;border:1px solid #2B2420;display:block">'
                f'<div style="display:flex;align-items:center;gap:14px;margin-top:22px"><span class="rad{" on" if sel else ""}"></span><span style="font:700 28px Caslon">{t}</span><span style="margin-left:auto">{tag}</span></div>'
                f'<div style="font-size:20px;line-height:1.45;margin:12px 0 0 36px;color:#2B2420">{d}</div></div>')
    cards = (opt('prospectus_house', 'Read the overview', 'A short illustrated prospectus: six pages on how a house, its works and the market fit together.', True, '<span class="tagp rec">Recommended</span>') +
             opt('prospectus_knowing', 'Guided first year', 'Dispatch letters from a senior clerk, one task at a time: open Manchester, build a mill, ship yarn. Dismiss them whenever you like.', False) +
             opt('prospectus_time', 'Straight in', 'Start paused on 1 January 1770 with no hints. The Compendium is always a click away.', False))
    body = f'''{veil()}<div class="box sheet page"><div class="in">{steps(3)}
<h1 class="disp">Before you begin</h1><div class="ital" style="margin-top:2px">House of Ashworth &middot; Merchant-manufacturer &middot; Manchester. How would you like to start?</div>
<div style="display:flex;gap:30px;margin-top:30px;justify-content:center">{cards}</div></div>
<div class="nav"><div class="btn big"><img src="png/icons/24/back.png" width="22">Back</div>
<div class="mid"><span style="display:inline-flex;align-items:center;gap:10px;font-size:18px;color:#5A4E44"><span style="width:20px;height:20px;border:2px solid #5A4E44;background:#F7F1E3;display:inline-flex;align-items:center;justify-content:center"><img src="png/icons/24/check.png" width="16"></span>Remember my choice</span></div>
<div class="btn big pri" style="margin-left:auto">Begin</div></div></div>'''
    return shell('A Nation of Shopkeepers before you begin', body + MOCKTAG)


# ============================================================================ d. prospectus
def prospectus():
    body = f'''<div class="veil" style="opacity:.8"></div><div class="book">
<div class="pg l"><div style="position:absolute;left:44px;top:44px;right:44px"><span class="caps">Prospectus &middot; page 2 of 6</span>
<div style="margin-top:22px;border:1px solid #2B2420;outline:1px solid #C9B892;outline-offset:4px"><img src="../menu/png/2x/prospectus_making.png" style="width:100%;display:block"></div>
<div class="ital" style="margin-top:26px;font-size:19px;text-align:center">Raw cotton becomes yarn; yarn becomes cloth.</div></div>
<div class="caps" style="position:absolute;left:44px;bottom:30px">2</div></div>
<div class="spine"></div>
<div class="pg r"><div style="position:absolute;left:56px;top:48px;right:56px">
<img src="png/divider_rule@2x.png" width="160" style="display:block;margin:0 0 18px">
<h1 class="disp" style="font-size:64px;line-height:1.05;margin:0">Making things</h1>
<p style="font-size:24px;line-height:1.55;margin-top:34px">Works turn inputs into outputs in batches. A spinning mill takes raw cotton and, week by week, turns out yarn; a weaving shed turns yarn into cloth. Match the stages and no works stands idle. Own an earlier stage yourself and you keep the market's margin.</p>
<div class="well" style="margin-top:40px;padding:16px 22px;display:flex;align-items:center;gap:16px;background:#E2D5B8"><img src="png/icons/48/factory.png" width="36"><div class="ital" style="font-size:19px">Try it: open the <b style="font-style:normal">Industry</b> tab on any town to see what a works needs and makes.</div></div></div>
<div class="caps" style="position:absolute;right:44px;bottom:30px">3</div></div>
<div style="position:absolute;left:0;right:0;bottom:-2px"></div></div>
<div style="position:absolute;left:96px;right:96px;top:930px;height:56px;display:flex;align-items:center"><div class="btn"><img src="png/icons/24/back.png" width="22">Back</div>
<div style="position:absolute;left:0;right:0;display:flex;justify-content:center;gap:14px;align-items:center;pointer-events:none">{dots(6, 1)}</div>
<div class="btn pri" style="margin-left:auto">Next</div><div class="btn" style="margin-left:16px">Skip overview</div></div>'''
    return shell('A Nation of Shopkeepers prospectus', body + MOCKTAG)


# ============================================================================ e. multiplayer
def multiplayer():
    def big(t, d):
        return (f'<div class="card" style="width:812px;height:210px;padding:26px 30px;background:#EFE6D2;color:#8C7E6E"><div style="font:700 30px Caslon;color:#5A4E44">{t}</div>'
                f'<div style="font-size:19px;line-height:1.45;margin-top:10px;max-width:700px">{d}</div>'
                f'<div style="position:absolute;right:28px;bottom:22px;display:flex;gap:16px;align-items:center"><span class="tagp">In preparation</span><div class="btn dis big" style="height:50px">{t.split()[0]}</div></div></div>')
    rows = ''
    for n, s, c in (('Ashworth', 'Merchant-manufacturer', 'cog_pale'), ('Corvell', 'Landed gentry', 'beehive'), ('Halden', 'Merchant-manufacturer', 'anchor_chevron'), ('Open seat', '&mdash;', '')):
        cr = f'<img src="{CX}/examples/crest_ex{ {"cog_pale": 1, "beehive": 2, "anchor_chevron": 5}.get(c, 1)}_{c}.png" style="width:44px;height:44px;opacity:.5">' if c else '<span style="width:44px;height:44px;border:1.5px dashed #8C7E6E;display:inline-block"></span>'
        ok = '<img src="png/icons/24/check.png" width="22" style="opacity:.45">' if c else ''
        rows += f'<div class="lobbyrow dim">{cr}<span style="font-size:24px;width:250px;color:#8C7E6E">{n}</span><span style="font-size:19px;flex:1;font-style:italic">{s}</span><span style="width:60px;text-align:center">{ok}</span></div>'
    body = f'''{veil()}<div class="box sheet page"><div class="in"><div style="display:flex;align-items:center;gap:24px"><span class="caps">Main menu &rsaquo; Multiplayer</span></div>
<h1 class="disp" style="margin-top:14px">Multiplayer</h1>
<div class="ital" style="margin-top:2px;max-width:1100px">Play the same economy with up to four houses. This part of the game is being built; the screens are shown so you can see where it is heading.</div>
<div class="stamp" style="right:70px;top:78px">In preparation</div>
<div style="display:flex;gap:28px;margin-top:26px">{big('Host a game', 'Choose a scenario and a seed, then invite friends. The game is lockstep and deterministic: every computer runs the same simulation from the same commands, so no server simulates the world.')}
{big('Join a game', 'Enter the address of a host and take a seat. You will see the other houses, their starts and who is ready before the first day begins.')}</div>
<div style="margin-top:30px;display:flex;gap:40px"><div style="flex:1"><div style="display:flex;align-items:baseline;gap:16px"><span class="title">Lobby</span><span class="caps">Preview</span></div>
<div style="margin-top:8px;border-top:2px solid #C9B892">{rows}</div></div>
<div style="width:500px"><div class="title">Host settings</div><div class="dim" style="margin-top:8px;line-height:2.1;font-size:19px;border-top:2px solid #C9B892;padding-top:6px">
<div style="display:flex;justify-content:space-between"><span>Scenario</span><span>1770: The age of water</span></div>
<div style="display:flex;justify-content:space-between"><span>Seed</span><span class="n">20260101</span></div>
<div style="display:flex;justify-content:space-between"><span>Speed</span><span>Vote among houses</span></div></div></div></div></div>
<div class="nav"><div class="btn big"><img src="png/icons/24/back.png" width="22">Back to menu</div></div></div>'''
    return shell('A Nation of Shopkeepers multiplayer', body + MOCKTAG)


def splash():
    return (f'<!doctype html><html><head><meta charset="utf-8"><title>splash mock</title><style>{FONTS}{CSS}body{{margin:0;background:#EFE6D2}}</style></head><body>'
        '<img src="../brand/splash.svg" style="position:absolute;left:0;top:0;width:1920px;height:1080px">'
        '<div style="position:absolute;left:580px;top:984px;width:760px;height:16px;background:#EFE6D2"></div>'
        '<div style="position:absolute;left:580px;top:984px;width:760px;height:16px;box-sizing:border-box;border:2px solid #2B2420;background:#EFE6D2;border-radius:3px"></div>'
        '<div style="position:absolute;left:583px;top:987px;width:448px;height:10px;background:#B5432F;border-radius:2px"></div>'
        '<div style="position:absolute;left:760px;width:400px;top:952px;height:28px;line-height:28px;text-align:center;font:italic 400 23px/28px Caslon;color:#2B2420;background:#EFE6D2">Posting the price-current&hellip;</div>'
        '<div style="position:absolute;left:600px;top:742px;width:720px;height:160px"><img src="../brand/loading_tips_frame.svg" style="width:720px;height:160px">'
        '<div style="position:absolute;left:32px;width:656px;top:40px;height:96px;display:flex;align-items:center;justify-content:center;text-align:center;font:400 26px Caslon;color:#2B2420">Tip: carriage by canal costs a fraction of the road.</div></div>'
        '</body></html>')


if __name__ == '__main__':
    for n, fn in (('title', title), ('newgame_house', house), ('before_you_begin', before), ('prospectus', prospectus), ('multiplayer', multiplayer), ('splash', splash)):
        open(os.path.join(R, f'_mock_menu_{n}.html'), 'w').write(fn())
    print('ok')
