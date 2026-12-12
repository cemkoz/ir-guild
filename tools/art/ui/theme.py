import json
R='/home/user/ir-guild/client/assets/ui'
P=json.load(open(R+'/palette.json'))
H={}
for g in ('paper','wash'):H.update(P[g])
H.update({k:v for k,v in P['text_on_paper'].items() if k!='_note'})
def col(n,a=1):
    h=H[n].lstrip('#'); r,g,b=[int(h[i:i+2],16)/255 for i in (0,2,4)]
    return f'Color({r:.4f}, {g:.4f}, {b:.4f}, {a})'
sub=[];n=[0]
def add(typ,props):
    n[0]+=1; i=f'{typ}_{n[0]}'
    sub.append((typ,i,props)); return f'SubResource("{i}")'
def flat(bg,bc=None,bw=1,rad=0,m=(8,6,8,6),extra='',bws=None):
    p=[f'bg_color = {col(bg) if bg else "Color(0, 0, 0, 0)"}']
    if bc:
        ws=bws or (bw,bw,bw,bw)
        p+= [f'border_width_{s} = {v}' for s,v in zip(('left','top','right','bottom'),ws)]+[f'border_color = {col(bc)}']
    if rad: p+=[f'corner_radius_{s} = {rad}' for s in ('top_left','top_right','bottom_right','bottom_left')]
    for s,v in zip(('left','top','right','bottom'),m): p.append(f'content_margin_{s} = {v}')
    if extra:p.append(extra)
    return add('StyleBoxFlat',p)
def tex(name,mg,cm):
    p=[f'texture = ExtResource("{name}")']
    for s in('left','top','right','bottom'): p.append(f'texture_margin_{s} = {mg}')
    for s,v in zip(('left','top','right','bottom'),cm): p.append(f'content_margin_{s} = {v}')
    return add('StyleBoxTexture',p)
ext=[('FontFile','res://assets/fonts/LibreCaslonText-Variable.ttf','caslon'),('FontFile','res://assets/fonts/LibreCaslonText-Italic-Variable.ttf','caslon_i'),('FontFile','res://assets/fonts/LibreCaslonDisplay-Regular.ttf','display'),('FontFile','res://assets/fonts/LibreFranklin-Variable.ttf','franklin'),('Texture2D','res://assets/ui/png/panel_sheet.png','tex_sheet'),('Texture2D','res://assets/ui/png/divider_line.png','tex_rule')]
WGHT=2003265652; TNUM=1953396077
def fv(base,w=None,feat=None,spacing=0):
    p=[f'base_font = ExtResource("{base}")']
    if w: p.append(f'variation_opentype = {{\n{WGHT}: {w}\n}}')
    if feat: p.append(f'opentype_features = {{\n{TNUM}: 1\n}}')
    if spacing: p.append(f'spacing_glyph = {spacing}')
    return add('FontVariation',p)
f_body=fv('caslon',400); f_bold=fv('caslon',700,spacing=1); f_ital=fv('caslon_i',400)
f_num=fv('franklin',500,True); f_cap=fv('franklin',500,True,1)
T=[]  # theme entries
def t(s): T.append(s)
def colr(ty,name,c): t(f'{ty}/colors/{name} = {col(c)}')
def sty(ty,name,ref): t(f'{ty}/styles/{name} = {ref}')
def fnt(ty,name,ref,size=None):
    t(f'{ty}/fonts/{name} = {ref}')
    if size:t(f'{ty}/font_sizes/{name}_size = {size}')
t(f'default_font = {f_body}'); t('default_font_size = 16')
sheet=tex('tex_sheet',12,(16,16,16,16))
sty('Panel','panel',sheet); sty('PanelContainer','panel',sheet)
# variations
t('PanelWell/base_type = &"PanelContainer"'); sty('PanelWell','panel',flat('paper_deep','paper_edge',1,0,(8,8,8,8)))
t('PanelFlat/base_type = &"PanelContainer"'); sty('PanelFlat','panel',flat('paper','paper_edge',1,0,(16,16,16,16)))
# Label
colr('Label','font_color','ink')
for v,(fn,sz,c) in {'PanelTitle':(f_bold,20,'ink'),'NumberLabel':(f_num,15,'ink'),'CapsLabel':(f_cap,11,'ink_soft'),'NoteLabel':(f_ital,15,'ink_soft'),'ProfitLabel':(f_num,15,'profit_text'),'LossLabel':(f_num,15,'loss_text')}.items():
    t(f'{v}/base_type = &"Label"'); fnt(v,'font',fn,sz); colr(v,'font_color',c)
t('DisplayLabel/base_type = &"Label"'); fnt('DisplayLabel','font','ExtResource("display")',40)
# Button
bn=flat('paper_light','ink_soft',1,2,(12,6,12,6)); bh=flat('paper','ink',1,2,(12,6,12,6))
bp=flat('paper_deep','ink',1,2,(12,7,12,5)); bd=flat('paper','paper_edge',1,2,(12,6,12,6))
bf=flat(None,'prussian',2,2,(12,6,12,6))
for nm,ref in (('normal',bn),('hover',bh),('pressed',bp),('disabled',bd),('focus',bf)): sty('Button',nm,ref)
for nm,c in (('font_color','ink'),('font_hover_color','ink'),('font_pressed_color','ink'),('font_focus_color','ink'),('font_disabled_color','ink_faint')): colr('Button',nm,c)
fnt('Button','font',f_body,16)
t('PrimaryButton/base_type = &"Button"')
sty('PrimaryButton','normal',flat('ink','ink',1,2,(12,6,12,6))); sty('PrimaryButton','hover',flat('ink_soft','ink',1,2,(12,6,12,6)))
sty('PrimaryButton','pressed',flat('soot','ink',1,2,(12,7,12,5))); sty('PrimaryButton','disabled',flat('ink_faint','ink_faint',1,2,(12,6,12,6))); sty('PrimaryButton','focus',bf)
for nm in ('font_color','font_hover_color','font_pressed_color','font_focus_color'): colr('PrimaryButton',nm,'paper_light')
colr('PrimaryButton','font_disabled_color','paper')
t('DangerButton/base_type = &"Button"')
sty('DangerButton','normal',flat('paper_light','vermilion',1,2,(12,6,12,6))); sty('DangerButton','hover',flat('paper','loss_text',1,2,(12,6,12,6))); sty('DangerButton','pressed',flat('paper_deep','loss_text',1,2,(12,7,12,5)))
for nm in ('font_color','font_hover_color','font_pressed_color','font_focus_color'): colr('DangerButton',nm,'loss_text')
# LineEdit
sty('LineEdit','normal',flat('paper_light','ink_soft',1,0,(8,5,8,5))); sty('LineEdit','focus',flat('paper_light','prussian',2,0,(8,5,8,5))); sty('LineEdit','read_only',flat('paper_deep','paper_edge',1,0,(8,5,8,5)))
for nm,c in (('font_color','ink'),('font_placeholder_color','ink_faint'),('caret_color','ink'),('selection_color','sea'),('font_selected_color','ink'),('font_uneditable_color','ink_soft')): colr('LineEdit',nm,c)
fnt('LineEdit','font',f_num,15)
# Tabs
tab_act=flat('paper','ink_soft',1,0,(14,6,14,6),'expand_margin_bottom = 1.0',bws=(1,1,1,0))
tab_in=flat('paper_deep','paper_edge',1,0,(14,5,14,5))
tab_hv=flat('paper_light','ink_soft',1,0,(14,5,14,5))
for ty in ('TabContainer','TabBar'):
    sty(ty,'tab_selected',tab_act); sty(ty,'tab_unselected',tab_in); sty(ty,'tab_hovered',tab_hv); sty(ty,'tab_disabled',tab_in); sty(ty,'tab_focus',bf)
    colr(ty,'font_selected_color','ink'); colr(ty,'font_unselected_color','ink_soft'); colr(ty,'font_hovered_color','ink'); colr(ty,'font_disabled_color','ink_faint')
    fnt(ty,'font',f_bold,15)
sty('TabContainer','panel',flat('paper',None,0,0,(16,12,16,12)))
# Tree / ItemList
well=flat('paper_deep','paper_edge',1,0,(4,4,4,4))
sel=flat('sea','prussian',0,0,(4,2,4,2),bws=(2,0,0,0))
for ty in ('Tree','ItemList'):
    sty(ty,'panel',well); sty(ty,'focus',flat(None,'prussian',2,0,(0,0,0,0)))
    colr(ty,'font_color','ink'); colr(ty,'font_selected_color','ink'); colr(ty,'guide_color','paper_edge'); fnt(ty,'font',f_num,15)
sty('Tree','selected',sel); sty('Tree','selected_focus',sel); sty('Tree','cursor',sel); sty('Tree','cursor_unfocused',sel)
sty('Tree','title_button_normal',flat('paper_deep','ink',1,0,(8,4,8,4),bws=(0,0,0,2)))
sty('Tree','title_button_hover',flat('paper_light','ink',1,0,(8,4,8,4),bws=(0,0,0,2)))
sty('Tree','title_button_pressed',flat('paper_deep','ink',1,0,(8,4,8,4),bws=(0,0,0,2)))
colr('Tree','title_button_color','ink_soft'); colr('Tree','relationship_line_color','paper_edge')
t('Tree/constants/v_separation = 4')
sty('ItemList','selected',sel); sty('ItemList','selected_focus',sel); sty('ItemList','cursor',sel); sty('ItemList','cursor_unfocused',sel)
t('ItemList/constants/v_separation = 4')
# Scrollbars
for ty in ('HScrollBar','VScrollBar'):
    sty(ty,'scroll',flat(None,None,0,0,(0,0,0,0))); sty(ty,'scroll_focus',flat(None,None,0,0,(0,0,0,0)))
    sty(ty,'grabber',flat('paper_edge','ink_faint',1,3,(0,0,0,0))); sty(ty,'grabber_highlight',flat('ink_faint','ink_soft',1,3,(0,0,0,0))); sty(ty,'grabber_pressed',flat('ink_soft','ink',1,3,(0,0,0,0)))
for ty,(a,b) in (('VScrollBar',(8,0)),('HScrollBar',(0,8))): pass
# ProgressBar
sty('ProgressBar','background',flat('paper_deep','ink_soft',1,0,(0,0,0,0))); sty('ProgressBar','fill',flat('prussian','ink',1,0,(0,0,0,0)))
colr('ProgressBar','font_color','ink'); fnt('ProgressBar','font',f_num,12)
t('ProgressBar/constants/outline_size = 0')
# Tooltip
sty('TooltipPanel','panel',flat('paper_light','ink',1,0,(8,8,8,8))); colr('TooltipLabel','font_color','ink'); fnt('TooltipLabel','font',f_body,15)
t('TooltipLabel/constants/outline_size = 0')
# HSeparator
sty('HSeparator','separator',tex('tex_rule',0,(0,0,0,0)).replace('','')); 
t('HSeparator/constants/separation = 5')
# fix rule patch: no margins -> horizontal stretch
out=['; IR Guild theme. Generated by a script from palette.json; edit via regeneration or by hand with care.','; See README.md "Applying the theme". Not tested in a Godot binary at authoring time.','']
out.append(f'[gd_resource type="Theme" load_steps={len(ext)+len(sub)+1} format=3]\n')
for ty,p,i in ext: out.append(f'[ext_resource type="{ty}" path="{p}" id="{i}"]')
out.append('')
for ty,i,props in sub:
    out.append(f'[sub_resource type="{ty}" id="{i}"]'); out+=props; out.append('')
out.append('[resource]'); out+=T
open(R+'/irguild_theme.tres','w').write('\n'.join(out)+'\n')
