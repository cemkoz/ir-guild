import os, json
import os; R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../../client/assets/ui')
S=R+'/svg'; SI=S+'/icons'
os.makedirs(SI,exist_ok=True)
P=json.load(open(R+'/palette.json'))
C={}
C.update(P['paper']);C.update(P['wash']);C.update(P['text_on_paper'] and {k:v for k,v in P['text_on_paper'].items() if k!='_note'})
globals().update(C)
def svg(w,h,body,crisp=True):
    sr=' shape-rendering="crispEdges"' if crisp else ''
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}"{sr}>\n{body}\n</svg>\n'
def w(name,txt,d=S): open(f'{d}/{name}.svg','w').write(txt)
def rect(x,y,wd,h,fill='none',stroke=None,rx=0,sw=1):
    s=f' stroke="{stroke}" stroke-width="{sw}"' if stroke else ''
    return f'<rect x="{x}" y="{y}" width="{wd}" height="{h}" rx="{rx}" fill="{fill}"{s}/>'
def line(x1,y1,x2,y2,c,sw=1): return f'<path d="M{x1} {y1}H{x2}V{y2}" stroke="{c}" stroke-width="{sw}" fill="none"/>' if False else f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{c}" stroke-width="{sw}"/>'
T={}
# panel_sheet 64x64 margin 12
T['panel_sheet']=(64,64,rect(.5,.5,63,63,paper,paper_edge,1)+line(7,5.5,57,5.5,ink_faint)+line(7,8.5,57,8.5,ink_faint)+rect(1.5,1.5,61,61,'none',paper_light,0.5))
T['panel_well']=(32,32,rect(.5,.5,31,31,paper_deep,paper_edge,1)+line(1,1.5,31,1.5,paper_edge)+line(1.5,1,1.5,31,paper_edge))
def btn(fill,stroke,sw=1,extra=''):
    return (32,32,rect(.5+(sw-1)/2,.5+(sw-1)/2,31-(sw-1),31-(sw-1),fill,stroke,2,sw)+extra)
T['button_normal']=btn(paper_light,ink_soft)
T['button_hover']=btn(paper,ink)
T['button_pressed']=btn(paper_deep,ink,1,line(2,2.5,30,2.5,paper_edge)+line(2.5,2,2.5,30,paper_edge))
T['button_disabled']=btn(paper,paper_edge)
T['button_focus']=(32,32,rect(1,1,30,30,paper_light,prussian,2,2)+rect(3.5,3.5,25,25,'none',ink_soft,1,1))
T['button_primary_normal']=btn(ink,ink,1,rect(2.5,2.5,27,27,'none',ink_soft,1,1))
T['button_primary_hover']=btn(ink_soft,ink,1,rect(2.5,2.5,27,27,'none',ink_faint,1,1))
T['button_primary_pressed']=btn(soot,ink,1,line(2,2.5,30,2.5,ink)+line(2.5,2,2.5,30,ink))
def tab(active):
    pts='0.5,32 0.5,4.5 4.5,0.5 43.5,0.5 47.5,4.5 47.5,32'
    if active:
        return (48,32,f'<polygon points="{pts}" fill="{paper}" stroke="none"/><polyline points="{pts}" fill="none" stroke="{ink_soft}" stroke-width="1"/>'+line(2.5,3.5,2.5,32,paper_light)+f'<rect x="1" y="31" width="46" height="1.5" fill="{paper}" stroke="none"/>')
    return (48,32,f'<polygon points="0.5,32 0.5,6.5 4.5,2.5 43.5,2.5 47.5,6.5 47.5,32" fill="{paper_deep}"/><polyline points="0.5,32 0.5,6.5 4.5,2.5 43.5,2.5 47.5,6.5 47.5,32" fill="none" stroke="{paper_edge}" stroke-width="1"/>'+line(0,31.5,48,31.5,ink_faint))
T['tab_active']=tab(1); T['tab_inactive']=tab(0)
T['tooltip']=(32,32,rect(.5,.5,31,31,paper_light,ink,1)+rect(2.5,2.5,27,27,'none',paper_edge,0.5,1))
def alert(c): return (24,24,rect(.5,.5,23,23,paper_light,paper_edge,1)+f'<rect x="0" y="0" width="4" height="24" fill="{c}"/>'+line(4.5,0,4.5,24,ink_soft,1))
for k,c in dict(profit=verdigris,loss=vermilion,warning=gamboge,info=prussian).items(): T['alert_bar_'+k]=alert(c)
T['scrollbar_thumb']=(6,16,rect(0,0,6,16,paper_edge,ink_faint,3,1) if False else f'<rect x="0.5" y="0.5" width="5" height="15" rx="2.5" fill="{paper_edge}" stroke="{ink_faint}" stroke-width="1"/>')
T['progress_bar_bg']=(16,16,rect(.5,.5,15,15,paper_deep,ink_soft,1)+line(1,1.5,15,1.5,paper_edge))
hat=''.join(f'<line x1="{x}" y1="16" x2="{x+16}" y2="0" stroke="{ink}" stroke-width="0.75"/>' for x in range(-12,16,4))
T['progress_bar_fill']=(16,16,rect(.5,.5,15,15,prussian,ink,1)+line(1,1.5,15,1.5,sea))
T['divider_line']=(32,5,line(0,1.5,32,1.5,ink_soft,1)+line(0,3.5,32,3.5,ink_faint,1))
for k,(a,b,body) in T.items(): w(k,svg(a,b,body))
# ornamental rule 160x9
cx=80
orn=(f'<g fill="none" stroke-width="1">'
 f'<line x1="2" y1="3.5" x2="68" y2="3.5" stroke="{ink_soft}"/><line x1="2" y1="5.5" x2="68" y2="5.5" stroke="{ink_faint}"/>'
 f'<line x1="92" y1="3.5" x2="158" y2="3.5" stroke="{ink_soft}"/><line x1="92" y1="5.5" x2="158" y2="5.5" stroke="{ink_faint}"/></g>'
 f'<path d="M80 .5 L85.5 4.5 L80 8.5 L74.5 4.5Z" fill="{gilt}" stroke="{ink}" stroke-width="0.75" stroke-linejoin="round"/>'
 f'<circle cx="70.5" cy="4.5" r="1.2" fill="{ink}"/><circle cx="89.5" cy="4.5" r="1.2" fill="{ink}"/>')
w('divider_rule',svg(160,9,orn,False))

# ---- icons ----
st=f'fill="none" stroke="{ink}" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"'
def ic(body): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" width="24" height="24">\n<g {st}>\n{body}\n</g>\n</svg>\n'
def f(c): return f'fill="{c}"'
I={}
I['money']=f'<circle cx="12" cy="12" r="9" {f(gilt)}/><circle cx="12" cy="12" r="6.6" stroke-width="0.75"/><path d="M14.8 9C14.8 6.6 9.6 6.4 9.6 9.6V16M7.8 16H15.6M8 12.2H13"/>'
I['population']=f'<circle cx="12" cy="8" r="3" {f(paper_light)}/><path d="M6.5 19.5V17A5.5 4 0 0 1 17.5 17V19.5Z" {f(paper_light)}/><path d="M5.5 10.2A2.4 2.4 0 1 1 8 5.8M3 17.5V16A3.5 3 0 0 1 6 13.5M18.5 10.2A2.4 2.4 0 1 0 16 5.8M21 17.5V16A3.5 3 0 0 0 18 13.5" stroke-width="1.25"/>'
I['date']=f'<rect x="4" y="5" width="16" height="15" rx="1.5" {f(paper_light)}/><path d="M4 9.5H20M8 3V7M16 3V7"/><path d="M8 13H8.1M12 13H12.1M16 13H16.1M8 16.5H8.1M12 16.5H12.1" stroke-width="2"/>'
I['pause']=f'<rect x="6" y="5" width="4" height="14" rx="1" {f(ink)}/><rect x="14" y="5" width="4" height="14" rx="1" {f(ink)}/>'
def tri(x,wd,hh=7): return f'<path d="M{x} {12-hh}L{x+wd} 12L{x} {12+hh}Z" {f(ink)}/>'
I['speed_1']=tri(8,9,7)
I['speed_2']=tri(5,7,6)+tri(13,7,6)
I['speed_3']=tri(3,5.5,5)+tri(9.2,5.5,5)+tri(15.4,5.5,5)
I['alert']=f'<path d="M12 3.5L21.5 20H2.5Z" {f(gamboge)}/><path d="M12 9.5V14.5"/><path d="M12 17.2H12.1" stroke-width="2"/>'
I['ledger']=f'<path d="M6 3.5H19V20.5H6A2 2 0 0 1 4 18.5V5.5A2 2 0 0 1 6 3.5Z" {f(madder)}/><path d="M8.5 3.5V20.5"/><rect x="11" y="6.5" width="5.5" height="4" {f(paper_light)} stroke-width="1"/><path d="M11 14H16.5M11 16.5H16.5" stroke-width="1"/>'
I['map']=f'<path d="M3 6L9 4L15 6L21 4V18L15 20L9 18L3 20Z" {f(land)}/><path d="M9 4V18M15 6V20"/><path d="M5.5 14L7 12M11 13L13 10L17.5 12" stroke-width="1" stroke-dasharray="1.5 2"/>'
I['warehouse']=f'<path d="M3 10L12 4L21 10V20H3Z" {f(umber)}/><path d="M3 10L12 4L21 10"/><rect x="8.5" y="12.5" width="7" height="7.5" {f(paper_light)}/><path d="M8.5 12.5L15.5 20M15.5 12.5L8.5 20" stroke-width="0.9"/>'
I['ship']=f'<path d="M12 3.5V15M12 4.5L18.5 13.5H12M11 7L6 13.5H11" {f(paper_light)}/><path d="M3 15H21L18 19H6Z" {f(prussian)}/><path d="M3 21.5Q5 20.2 7 21.5T11 21.5T15 21.5T19 21.5T21 21.5" stroke-width="1"/>'
I['wagon']=f'<path d="M4 7.5H16V14.5H4Z" {f(ochre)}/><path d="M4 7.5A6 3.5 0 0 1 16 7.5" stroke-width="1"/><path d="M16 12H21.5M3 14.5H17"/><circle cx="7.5" cy="17" r="3" {f(paper_light)}/><circle cx="14" cy="17" r="3" {f(paper_light)}/><path d="M7.5 17H7.6M14 17H14.1" stroke-width="1.5"/>'
I['barge']=f'<path d="M2.5 14H21.5L19.5 18.2H4.5Z" {f(prussian)}/><path d="M6 14V9.5H12V14M9 9.5V7" /><path d="M16 14V5.5L21.5 11" stroke-width="1.25"/><path d="M2.5 21.5Q4.5 20.2 6.5 21.5T10.5 21.5T14.5 21.5T18.5 21.5T21.5 21.5" stroke-width="1"/>'
I['train']=f'<path d="M4 10.5H15V16.5H4Z" {f(soot)}/><path d="M15 7.5H20.5V16.5H15Z" {f(paper_light)}/><path d="M6.5 10.5V6.5H9.5L10.5 5H5.5ZM6 4.5H10M17 7.5V5.5H19.5V7.5" stroke-width="1.25"/><circle cx="7" cy="18" r="2.2" {f(paper_light)}/><circle cx="12" cy="18" r="2.2" {f(paper_light)}/><circle cx="18" cy="18" r="2.2" {f(paper_light)}/><path d="M2.5 21H21.5" stroke-width="1"/>'
I['factory']=f'<path d="M3 20.5V11L8 8V11L13 8V11L18 8V20.5Z" {f(umber)}/><path d="M18 20.5V4H21.5V20.5" {f(soot)}/><path d="M7 15.5H8M12 15.5H13M7 18H8M12 18H13" stroke-width="1.25"/><path d="M19.8 2.5Q21.5 1.5 21.5 .8" stroke-width="1" /><path d="M2 20.5H22" stroke-width="1"/>'
I['family']=f'<circle cx="8" cy="6.5" r="2.7" {f(paper_light)}/><path d="M3.5 20V14.5A4.5 4 0 0 1 12.5 14.5V20Z" {f(madder)}/><circle cx="17" cy="11.5" r="2.1" {f(paper_light)}/><path d="M13.8 20V16.7A3.2 3 0 0 1 20.2 16.7V20Z" {f(prussian)}/>'
I['marriage']=f'<circle cx="8.8" cy="14" r="5" /><circle cx="15.2" cy="14" r="5" stroke="{gilt}"/><path d="M10 4.5L12 2.5L14 4.5L12 8L10 4.5Z" {f(paper_light)} stroke-width="1.1"/>'
I['politics']=f'<path d="M2.5 9.5L12 4L21.5 9.5Z" {f(paper_light)}/><path d="M5.5 11.5V17.5M10 11.5V17.5M14 11.5V17.5M18.5 11.5V17.5"/><path d="M3 20H21M4.5 17.5H19.5" />'
I['bank']=f'<rect x="3.5" y="9" width="17" height="11.5" rx="1.2" {f(umber)}/><path d="M3.5 13H20.5M3.5 9C3.5 5.5 20.5 5.5 20.5 9" {f(umber)}/><rect x="10" y="11.2" width="4" height="4.6" rx="1" {f(gilt)} stroke-width="1.2"/><path d="M6.2 9V20.5M17.8 9V20.5" stroke-width="1"/>'
I['newspaper']=f'<path d="M4 4.5H17V19.5H6A2 2 0 0 1 4 17.5Z" {f(paper_light)}/><path d="M17 8.5H20.5V17.5A2 2 0 0 1 18.5 19.5H17"/><rect x="6.5" y="6.8" width="8" height="3" {f(ink)} stroke-width="1"/><path d="M6.5 12.5H14.5M6.5 15H14.5M6.5 17.5H11" stroke-width="1"/>'
import math
teeth=''.join(f'<path d="M{12+6.2*math.cos(a*math.pi/4):.2f} {12+6.2*math.sin(a*math.pi/4):.2f}L{12+9*math.cos(a*math.pi/4):.2f} {12+9*math.sin(a*math.pi/4):.2f}" stroke-width="3"/>' for a in range(8))
I['settings']=teeth+f'<circle cx="12" cy="12" r="6.2" {f(paper_light)}/><circle cx="12" cy="12" r="2.4"/>'
I['close']='<path d="M6 6L18 18M18 6L6 18" stroke-width="2"/>'
I['back']='<path d="M20 12H5M11 5.5L4.5 12L11 18.5" stroke-width="2"/>'
I['plus']='<path d="M12 5V19M5 12H19" stroke-width="2"/>'
I['minus']='<path d="M5 12H19" stroke-width="2"/>'
I['check']=f'<path d="M4.5 12.5L9.8 18L19.5 6" stroke="{verdigris}" stroke-width="2.4"/>'
I['info']=f'<circle cx="12" cy="12" r="9" {f(paper_light)}/><path d="M12 11V17"/><path d="M12 7.6H12.1" stroke-width="2.2"/>'
I['trend_up']=f'<path d="M3 17L9 11L13 15L21 6.5" stroke="{verdigris}" stroke-width="2"/><path d="M15.5 6.5H21V12" stroke="{verdigris}" stroke-width="2"/>'
I['trend_down']=f'<path d="M3 7L9 13L13 9L21 17.5" stroke="{vermilion}" stroke-width="2"/><path d="M15.5 17.5H21V12" stroke="{vermilion}" stroke-width="2"/>'
I['sort']='<path d="M8 20V4M4.5 7.5L8 4L11.5 7.5M16 4V20M12.5 16.5L16 20L19.5 16.5"/>'
I['filter']=f'<path d="M3.5 5H20.5L14 12.5V19.5L10 17.5V12.5Z" {f(paper_light)}/>'
I['search']=f'<circle cx="10.5" cy="10.5" r="6.2" {f(paper_light)}/><path d="M15.2 15.2L20.5 20.5" stroke-width="2.2"/>'
I['lock']=f'<path d="M7.5 10.5V7.5A4.5 4.5 0 0 1 16.5 7.5V10.5"/><rect x="5" y="10.5" width="14" height="10" rx="1.5" {f(gilt)}/><path d="M12 14.5V16.8" stroke-width="1.75"/>'
I['pin']=f'<path d="M12 21.5V14" stroke-width="1.5"/><path d="M7.5 3.5H16.5L15.5 9.5L18 14H6L8.5 9.5Z" {f(vermilion)}/>'
for k,b in I.items(): w(k,ic(b),SI)
print(len(T)+1,'textures',len(I),'icons')
