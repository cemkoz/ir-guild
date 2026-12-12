const {P,f,svg,hatch,rules,smooth,write}=require('../../dynasty/_src/lib');
const OUT=__dirname+'/../vignettes';
const I=P.ink,S=P.ink_soft;
let defs, uid;
const start=()=>{defs=[];uid=0;};
// clipped hatch: shape path d, hatch box, returns svg
function shade(d,x,y,w,h,gap=2.6,dir=1,sw=.6,col=S){ const id='h'+(uid++); defs.push(`<clipPath id="${id}"><path d="${d}"/></clipPath>`); return `<g clip-path="url(#${id})"><path d="${hatch(x,y,w,h,gap,dir)}" stroke="${col}" stroke-width="${sw}" fill="none"/></g>`; }
const poly=(pts)=>'M'+pts.map(p=>f(p[0])+','+f(p[1])).join('L')+'Z';
const rect=(x,y,w,h,fill,sw=1.1,extra='')=>`<rect x="${f(x)}" y="${f(y)}" width="${f(w)}" height="${f(h)}" fill="${fill}" stroke="${I}" stroke-width="${sw}" ${extra}/>`;
const rd=(x,y,w,h)=>`M${x},${y}H${x+w}V${y+h}H${x}Z`;
function rng(seed){ let s=seed; return ()=>{ s=(s*1664525+1013904223)%4294967296; return s/4294967296; }; }
function sky(h,col=P.sea,gap=2.8){ return `<rect width="320" height="${h}" fill="${col}"/><path d="${rules(0,1.4,320,h,gap)}" stroke="${S}" stroke-width=".35" fill="none"/>`; }
function frame(body){ return svg(320,200,`${body}<rect x="1" y="1" width="318" height="198" fill="none" stroke="${I}" stroke-width="1.6"/><rect x="3.5" y="3.5" width="313" height="193" fill="none" stroke="${I}" stroke-width=".5"/>`,defs.join('\n')); }
function cloud(x,y,s,fill=P.paper_light){ return `<path transform="translate(${x},${y}) scale(${s})" d="M0,0 C-6,0 -8,-7 -2,-9 C-2,-15 8,-16 11,-11 C14,-16 24,-14 24,-8 C30,-8 31,0 25,0 Z" fill="${fill}" stroke="${I}" stroke-width="${f(1/s)}"/>`; }
const SKIN=P.land;
// small figure (side/front, height ~30*s). kind: man|woman|child
function fig(x,y,s,o){ const {kind='man',coat=P.soot,shawl=P.madder,flip=1,lean=0,hat=true}=o; let b='';
  if(kind==='man'){
    b+=`<path d="M-4.2,-13 V0 H-0.8 V-12 M0.8,-12 V0 H4.2 V-13" fill="${P.soot}" stroke="${I}" stroke-width="1"/>`;
    b+=`<path d="M-5.6,-24 Q-6.4,-16 -5.4,-9 H5.4 Q6.4,-16 5.6,-24 Q0,-27 -5.6,-24Z" fill="${coat}" stroke="${I}" stroke-width="1"/>`;
    b+=`<path d="M3,-22 Q5,-15 3,-11" fill="none" stroke="${I}" stroke-width=".9"/>`;
    b+=`<circle cx="0.4" cy="-28" r="3.3" fill="${SKIN}" stroke="${I}" stroke-width="1"/>`;
    if(hat) b+=`<path d="M-3.8,-29 Q-3.2,-33.4 1,-33.4 Q4.2,-33 4,-29 Z" fill="${I}" stroke="${I}" stroke-width=".8"/><path d="M3.4,-29.4 H7" stroke="${I}" stroke-width="1.3"/>`;
  } else if(kind==='woman'){
    b+=`<path d="M-4.6,-21 L-8.2,-0.6 H8.2 L4.6,-21Z" fill="${coat}" stroke="${I}" stroke-width="1"/>`;
    b+=`<path d="M-5.2,-24 Q0,-27 5.2,-24 L6.8,-12 Q0,-9 -6.8,-12Z" fill="${shawl}" stroke="${I}" stroke-width="1"/>`;
    b+=`<path d="M-6,-14 Q0,-11 6,-14 M-4,-20 L-5,-13" stroke="${I}" stroke-width=".6" fill="none"/>`;
    b+=`<circle cx="0.4" cy="-28" r="3.2" fill="${SKIN}" stroke="${I}" stroke-width="1"/>`;
    b+=`<path d="M-3.6,-28 Q-4,-32.4 0.4,-32.4 Q4.4,-32 3.8,-27 Q2,-29.5 -0.4,-29.5 Q-2.6,-29.5 -3.6,-28Z" fill="${shawl}" stroke="${I}" stroke-width=".9"/>`;
  } else {
    b+=`<path d="M-2.8,-8 V0 H-0.6 V-8 M0.6,-8 V0 H2.8 V-8" fill="${P.soot}" stroke="${I}" stroke-width=".9"/>`;
    b+=`<path d="M-3.8,-16 Q-4.2,-11 -3.6,-6 H3.6 Q4.2,-11 3.8,-16 Q0,-18 -3.8,-16Z" fill="${coat}" stroke="${I}" stroke-width=".9"/><circle cx="0.3" cy="-19.4" r="2.9" fill="${SKIN}" stroke="${I}" stroke-width=".9"/><path d="M-2.8,-20 Q0,-24 3,-20Z" fill="${I}"/>`;
  }
  return `<g transform="translate(${x},${y}) scale(${f(flip*s)},${s}) skewX(${lean})">${b}</g>`; }

// =============== (a) The Cotton Famine ===============
function famine(){ start(); let b='';
  b+=sky(100);
  b+=cloud(20,34,1.1)+cloud(220,22,1.3)+cloud(120,50,0.9);
  b+=`<path d="M0,100 H320 V200 H0Z" fill="${P.land}"/>`;
  // distant terraces (left)
  let ter=''; for(let i=0;i<7;i++){ const x=i*17; ter+=`<path d="M${x},152 V112 L${x+8.5},104 L${x+17},112 V152Z" fill="${P.paper_deep}" stroke="${I}" stroke-width="1"/><path d="M${x+3},124 h4 v7 h-4z M${x+10},124 h4 v7 h-4z M${x+3},138 h4 v8 h-4z" fill="${P.soot}" stroke="none"/><path d="M${x+3},112 v-8 h3 v6" fill="${P.soot}" stroke="${I}" stroke-width=".7"/>`; }
  b+=ter;
  b+=shade('M0,152 V104 H119 V152Z',0,100,120,56,3,1,.45);
  // chimney
  b+=`<path d="M126,154 L129,26 L131,10 H141 L143,26 L146,154Z" fill="${P.umber}" stroke="${I}" stroke-width="1.6"/><path d="M130,10 H142 V15 H130Z" fill="${P.soot}" stroke="${I}" stroke-width="1.1"/>`;
  b+=shade('M126,154 L129,26 L131,10 H141 L143,26 L146,154Z',126,10,22,146,2.4,1,.6);
  b+=`<path d="M128,50 H144 M127,90 H145 M126,120 H146" stroke="${I}" stroke-width=".8"/>`;
  // mill
  const mx=150,my=52,mw=140,mh=102;
  b+=`<path d="M${mx-4},${my} L${mx+mw/2},${my-14} L${mx+mw+4},${my}Z" fill="${P.soot}" stroke="${I}" stroke-width="1.6"/>`;
  b+=`<path d="${rd(mx,my,mw,mh)}" fill="${P.umber}" stroke="${I}" stroke-width="1.8"/>`;
  // brick coursing
  b+=`<path d="${rules(mx,my+4,mw,mh,5)}" stroke="${P.soot}" stroke-width=".25" fill="none"/>`;
  b+=`<path d="M${mx},${my+20} H${mx+mw} M${mx},${my+42} H${mx+mw} M${mx},${my+64} H${mx+mw}" stroke="${I}" stroke-width=".9" />`;
  for(let r=0;r<4;r++) for(let c=0;c<10;c++){ const x=mx+7+c*13.4, y=my+4+r*22; if(r===3&&(c===4||c===5)) continue;
    b+=`<rect x="${f(x)}" y="${y}" width="7.4" height="13" fill="${P.soot}" stroke="${I}" stroke-width=".9"/><path d="M${f(x+3.7)},${y} V${y+13} M${f(x)},${y+6} H${f(x+7.4)}" stroke="${P.paper_deep}" stroke-width=".5"/>`;
    if((r*7+c)%5===2) b+=`<path d="M${f(x+1)},${y+2} l5,5 M${f(x+6)},${y+2} l-4,4" stroke="${P.paper_deep}" stroke-width=".7"/>`; }
  // ground floor shuttered windows
  for(const c of [0,1,2,3,6,7,8,9]){ const x=mx+7+c*13.4, y=my+4+3*22; b+=`<path d="M${f(x)},${y+2} h7.4 v11 h-7.4z" fill="${P.umber}" stroke="${I}" stroke-width=".9"/><path d="M${f(x)},${y+5.5} h7.4 M${f(x)},${y+9} h7.4" stroke="${I}" stroke-width=".7"/>`; }
  // stair tower
  b+=`<path d="${rd(mx+mw-2,my-22,22,mh+22)}" fill="${P.umber}" stroke="${I}" stroke-width="1.8"/><path d="M${mx+mw-5},${my-22} L${mx+mw+9},${my-36} L${mx+mw+23},${my-22}Z" fill="${P.soot}" stroke="${I}" stroke-width="1.5"/>`;
  b+=shade(rd(mx+mw-2,my-22,22,mh+22),mx+mw-2,my-22,22,mh+22,2.8,1,.6);
  b+=`<path d="M${mx+mw+6},${my-14} h8 v10 h-8z M${mx+mw+6},${my+10} h8 v10 h-8z" fill="${P.soot}" stroke="${I}" stroke-width=".9"/>`;
  b+=shade(rd(mx,my,mw,mh),mx+mw*0.62,my,mw,mh,3,1,.5);
  // stone gate piers + arch + gates
  const gx=206,gw=46;
  b+=`<path d="M${gx-8},154 V102 H${gx+gw+8} V154Z" fill="${P.paper_edge}" stroke="${I}" stroke-width="1.6"/><path d="M${gx-8},${102} H${gx+gw+8}" stroke="${I}" stroke-width="2"/>`;
  b+=`<path d="M${gx},154 V120 A${gw/2},${gw/2} 0 0 1 ${gx+gw},120 V154Z" fill="${P.soot}" stroke="${I}" stroke-width="1.5"/>`;
  b+=`<path d="M${gx-8},112 H${gx+gw+8} M${gx-8},124 H${gx} M${gx-8},136 H${gx} M${gx+gw},124 H${gx+gw+8} M${gx+gw},136 H${gx+gw+8}" stroke="${I}" stroke-width=".7"/>`;
  let bars=''; for(let x=gx+2;x<gx+gw;x+=4) bars+=`M${x},154 V${x<gx+gw/2-6||x>gx+gw/2+6?124-Math.round(Math.sqrt(Math.max(0,(gw/2)**2-(x-gx-gw/2)**2))-gw/2+gw/2-gw/2):124}`; 
  bars=''; for(let x=gx+2;x<gx+gw;x+=3.6){ const dx=x-(gx+gw/2); const top=120-Math.sqrt(Math.max(0,(gw/2)**2-dx*dx)); bars+=`M${f(x)},154 V${f(top+1)}`; }
  b+=`<path d="${bars}" stroke="${P.ink_faint}" stroke-width="1.1" fill="none"/><path d="M${gx},124 H${gx+gw} M${gx},140 H${gx+gw}" stroke="${P.ink_faint}" stroke-width="1.6"/><path d="M${gx+gw/2},100 V154" stroke="${P.paper_light}" stroke-width="1.6"/>`;
  b+=`<path d="M${gx+4},128 h13 v10 h-13z" fill="${P.paper_light}" stroke="${I}" stroke-width=".9"/><path d="M${gx+7},131 h7 M${gx+7},134 h7" stroke="${P.ink_faint}" stroke-width=".7"/>`;
  b+=`<path d="M${gx+10},141 C${gx+16},152 ${gx+30},152 ${gx+36},141" fill="none" stroke="${I}" stroke-width="2"/><path d="M${gx+10},141 C${gx+16},152 ${gx+30},152 ${gx+36},141" fill="none" stroke="${P.gilt}" stroke-width=".9" stroke-dasharray="2 1.6"/>`;
  b+=`<rect x="${gx+20}" y="147" width="6" height="6" rx="1" fill="${P.gilt}" stroke="${I}" stroke-width="1"/><path d="M${gx+21.5},147 v-2.5 a1.5,1.5 0 0 1 3,0 v2.5" fill="none" stroke="${I}" stroke-width=".9"/>`;
  b+=shade(rd(gx-8,102,gw+16,52),gx+gw/2,102,gw,52,2.6,1,.6);
  // street
  b+=`<path d="M0,154 H320" stroke="${I}" stroke-width="1.4"/>`;
  b+=`<path d="${rules(0,158,320,40,4.5)}" stroke="${P.paper_edge}" stroke-width=".7" fill="none"/>`;
  let cob=''; const r=rng(7); for(let i=0;i<70;i++){ const x=r()*320,y=158+r()*40; cob+=`M${f(x)},${f(y)}h${f(3+r()*3)}`; }
  b+=`<path d="${cob}" stroke="${S}" stroke-width=".8" fill="none"/>`;
  // lamp post
  b+=`<path d="M92,168 V112 M88,168 h8" stroke="${I}" stroke-width="2.6"/><path d="M92,168 V112" stroke="${P.soot}" stroke-width="1.2"/><path d="M86,112 L98,112 L96,102 L88,102Z" fill="${P.paper_light}" stroke="${I}" stroke-width="1.2"/><path d="M87,102 L92,97 L97,102" fill="${P.soot}" stroke="${I}" stroke-width="1"/>`;
  // queue (facing right toward gate)
  const q=[['woman',P.soot,P.madder,1.05,176],['man',P.umber,0,1.1,177],['woman',P.umber,P.prussian,1.05,174],['child',P.prussian,0,1,178],['man',P.soot,0,1.12,176],['woman',P.soot,P.umber,1.05,179],['man',P.prussian,0,1.1,174],['woman',P.umber,P.madder,1.05,177],['child',P.umber,0,1,176],['man',P.soot,0,1.1,179],['woman',P.soot,P.sap_green,1.05,175]];
  q.forEach((p,i)=>{ b+=fig(14+i*16.5,p[4]+4,p[3],{kind:p[0],coat:p[1],shawl:p[2]||P.madder,flip:1,lean:(i%3)*2+2}); });
  // man at the gate holding bars, woman reading notice
  b+=fig(196,176,1.1,{kind:'man',coat:P.umber,flip:1,lean:3});
  b+=fig(268,178,1.1,{kind:'woman',coat:P.soot,shawl:P.prussian,flip:-1,lean:2});
  b+=fig(280,181,1,{kind:'child',coat:P.madder,flip:-1,lean:0});
  b+=`<path d="M0,196 H320" stroke="${I}" stroke-width=".5"/>`;
  return frame(b); }

// =============== (b) Railway Mania ===============
function mania(){ start(); let b='';
  b+=sky(120,P.sea,2.8);
  b+=cloud(30,34,1.2)+cloud(260,40,1.0)+cloud(300,64,.7);
  // hills
  b+=`<path d="M0,110 C30,80 70,76 110,92 C150,70 200,68 240,88 C270,76 300,82 320,96 V150 H0Z" fill="${P.sap_green}" stroke="${I}" stroke-width="1.2"/>`;
  b+=shade('M0,110 C30,80 70,76 110,92 C150,70 200,68 240,88 C270,76 300,82 320,96 V150 H0Z',0,60,320,90,3.4,-1,.5);
  b+=`<path d="M0,128 C40,114 90,118 130,126 C180,116 240,116 320,124 V160 H0Z" fill="${P.land}" stroke="${I}" stroke-width="1"/>`;
  // river foreground
  b+=`<rect y="168" width="320" height="32" fill="${P.sea}"/><path d="${rules(0,170,320,30,3)}" stroke="${P.prussian}" stroke-width=".5" fill="none"/>`;
  b+=`<path d="M0,168 H320" stroke="${I}" stroke-width="1.3"/>`;
  // viaduct
  const deck=92,spring=134,pitch=44,pw=10,span=pitch-pw, R=span/2, ground=168;
  let stone=`<path d="M0,${deck} H320 V${ground} H0Z" fill="${P.paper_edge}" stroke="none"/>`;
  b+=stone;
  // arch openings (see-through)
  let openings='';
  for(let k=0;k<8;k++){ const x0=6+k*pitch+pw, x1=x0+span; openings+=`M${x0},${ground} V${spring} A${R},${R} 0 0 1 ${x1},${spring} V${ground}Z `; }
  b+=`<path d="${openings}" fill="${P.land}" stroke="${I}" stroke-width="1.6"/>`;
  // see-through landscape within arches
  b+=`<g>${[...Array(8).keys()].map(k=>{ const x0=6+k*pitch+pw; return `<path d="M${x0+1},${ground-12} C${x0+10},${ground-22} ${x0+24},${ground-20} ${x0+span-1},${ground-14} V${ground-0} H${x0+1}Z" fill="${P.sap_green}" stroke="${I}" stroke-width=".7"/>`;}).join('')}</g>`;
  // masonry coursing on spandrels & piers
  b+=`<path d="${rules(0,deck+8,320,ground-deck,6)}" stroke="${S}" stroke-width=".35" fill="none" clip-path="none"/>`;
  // redraw openings over coursing
  b+=`<path d="${openings}" fill="${P.land}" stroke="${I}" stroke-width="1.6"/>`;
  b+=`<g>${[...Array(8).keys()].map(k=>{ const x0=6+k*pitch+pw; return `<path d="M${x0+1},${ground-12} C${x0+10},${ground-22} ${x0+24},${ground-20} ${x0+span-1},${ground-14} V${ground} H${x0+1}Z" fill="${P.sap_green}" stroke="${I}" stroke-width=".7"/><path d="M${x0+span*.2},${spring-6} A${R*.8},${R*.8} 0 0 1 ${x0+span*.8},${spring-6}" fill="none" stroke="${S}" stroke-width=".0"/>`;}).join('')}</g>`;
  // voussoir ticks and shade on right of each opening
  for(let k=0;k<8;k++){ const x0=6+k*pitch+pw, x1=x0+span; let t=''; for(let i=0;i<=8;i++){ const a=Math.PI*(i/8); const cx=x0+R,cy=spring; t+=`M${f(cx-Math.cos(a)*R)},${f(cy-Math.sin(a)*R)}L${f(cx-Math.cos(a)*(R+5))},${f(cy-Math.sin(a)*(R+5))}`; }
    b+=`<path d="${t}" stroke="${I}" stroke-width=".8" fill="none"/>`;
    b+=shade(`M${x0},${ground} V${spring} A${R},${R} 0 0 1 ${x1},${spring} V${ground}Z`,x0,spring-R,span,R*2+40,2.2,1,.5);
    b+=shade(`M${x1},${ground} h${pw} V${deck+4} H${x1} Z`,x1,deck,pw,ground-deck,2.2,1,.5);
  }
  // cornice + parapet
  b+=`<path d="M0,${deck+3} H320" stroke="${I}" stroke-width="2.2"/><path d="M0,${deck+7} H320" stroke="${I}" stroke-width=".8"/>`;
  b+=`<rect x="0" y="${deck-4}" width="320" height="7" fill="${P.paper_light}" stroke="${I}" stroke-width="1.2"/>`;
  b+=`<path d="M0,${deck-4} V${deck-8} H320 V${deck-4}" fill="none" stroke="${I}" stroke-width="1.2"/>`;
  let pb=''; for(let x=4;x<320;x+=8) pb+=`M${x},${deck-8}V${deck-4}`; b+=`<path d="${pb}" stroke="${I}" stroke-width=".8"/>`;
  // rails
  const ty=deck-8;
  b+=`<path d="M0,${ty-0.5} H320" stroke="${I}" stroke-width="1.6"/>`;
  // locomotive (facing left): wheels on rail ty
  const lx=70, base=ty-3;
  const wheelf=(x,r)=>{ let sp=''; for(let i=0;i<8;i++){ const a=i*Math.PI/4; sp+=`M${x},${base-r}L${f(x+Math.cos(a)*r)},${f(base-r+Math.sin(a)*r)}`; } return `<circle cx="${x}" cy="${base-r}" r="${r}" fill="${P.paper_light}" stroke="${I}" stroke-width="1.3"/><circle cx="${x}" cy="${base-r}" r="${r-1.6}" fill="none" stroke="${I}" stroke-width=".4"/><path d="${sp}" stroke="${I}" stroke-width=".6"/><circle cx="${x}" cy="${base-r}" r="1.2" fill="${I}"/>`; };
  // tender and carriages (to the right)
  let train='';
  for(let c=0;c<3;c++){ const x=186+c*50; const col=[P.madder,P.prussian,P.madder][c];
    train+=`<path d="${rd(x,base-26,44,19)}" fill="${col}" stroke="${I}" stroke-width="1.3"/><path d="M${x-2},${base-26} H${x+46}" stroke="${I}" stroke-width="2"/><path d="${rd(x,base-33,44,7)}" fill="${P.paper_deep}" stroke="${I}" stroke-width="1"/>`;
    for(let w=0;w<3;w++) train+=`<rect x="${x+4+w*13.5}" y="${base-23}" width="9" height="9" fill="${P.paper_light}" stroke="${I}" stroke-width=".9"/><path d="M${x+8.5+w*13.5},${base-23} v9" stroke="${I}" stroke-width=".5"/>`;
    train+=`<path d="M${x+3},${base-33} h38" stroke="${I}" stroke-width=".5"/>`+shade(rd(x,base-26,44,19),x+22,base-26,26,19,2,1,.5);
    train+=`<path d="M${x},${base-7} h44 M${x+8},${base-7} v2 M${x+36},${base-7} v2" stroke="${I}" stroke-width="1.2"/>`+wheelf(x+8,3.6)+wheelf(x+36,3.6);
    if(c<2) train+=`<path d="M${x+44},${base-11} h6" stroke="${I}" stroke-width="1.6"/>`;
    }
  b+=train;
  // tender
  b+=`<path d="${rd(150,base-18,36,12)}" fill="${P.soot}" stroke="${I}" stroke-width="1.3"/><path d="M150,${base-18} h36" stroke="${I}" stroke-width="2"/><path d="M152,${base-18} q8,-6 16,0 M170,${base-18} q8,-5 14,0" fill="${P.soot}" stroke="${I}" stroke-width="1"/>`+wheelf(158,3.4)+wheelf(178,3.4);
  b+=`<path d="M146,${base-9} h6" stroke="${I}" stroke-width="1.6"/>`;
  // loco body
  b+=wheelf(120,8.6);
  b+=wheelf(100,3.6)+wheelf(86,3.6);
  b+=`<path d="${rd(86,base-24,56,12)}" fill="${P.sap_green}" stroke="${I}" stroke-width="1.5"/><path d="M82,${base-24} V${base-12} C82,${base-10} 84,${base-10} 86,${base-10}" fill="${P.sap_green}" stroke="${I}" stroke-width="1.3"/>`;
  b+=`<path d="M88,${base-20} H140 M88,${base-16} H140" stroke="${P.gilt}" stroke-width="1.1"/>`;
  b+=shade(rd(86,base-24,56,12),88,base-24,56,12,2,1,.5);
  b+=`<path d="${rd(134,base-34,18,26)}" fill="${P.sap_green}" stroke="${I}" stroke-width="1.5"/><path d="M132,${base-34} h22" stroke="${I}" stroke-width="2"/><path d="M136,${base-30} h5 v8 h-5z" fill="${P.soot}" stroke="${I}" stroke-width=".8"/>`;
  b+=shade(rd(134,base-34,18,26),134,base-34,18,26,2,1,.5);
  b+=`<path d="M82,${base-24} L86,${base-24}" stroke="${I}" stroke-width="1"/>`;
  // chimney
  b+=`<path d="M86,${base-24} L84,${base-40} L82,${base-44} H96 L94,${base-40} L92,${base-24}Z" fill="${P.soot}" stroke="${I}" stroke-width="1.4"/><path d="M82,${base-44} h14" stroke="${I}" stroke-width="2"/>`;
  b+=`<circle cx="114" cy="${base-29}" r="4.6" fill="${P.gilt}" stroke="${I}" stroke-width="1.2"/><rect x="109" y="${base-26}" width="10" height="3" fill="${P.gilt}" stroke="${I}" stroke-width=".9"/>`;
  b+=`<path d="M124,${base-24} v-5 h4 v5 M122,${base-29} h8" fill="${P.gilt}" stroke="${I}" stroke-width="1.1"/>`;
  b+=`<path d="M126,${base-8} L136,${base-4}" stroke="${I}" stroke-width="2"/><path d="M92,${base-9} h20 M92,${base-12} L120,${base-9}" stroke="${I}" stroke-width="1.2" fill="none"/>`;
  // front buffer & cowcatcher
  b+=`<path d="M82,${base-8} L74,${base-3} H82Z" fill="${P.soot}" stroke="${I}" stroke-width="1.1"/><path d="M82,${base-18} h-5" stroke="${I}" stroke-width="2.2"/>`;
  // smoke: flat blobs drifting right/up over the carriages
  b+=cloud(84,38,.9,P.paper_light)+cloud(100,31,1.2,P.paper_light)+cloud(128,28,1.45,P.paper_light)+cloud(166,27,1.5,P.paper_deep)+cloud(212,22,1.0,P.paper_deep);
  // river barge (canal age) and surveyors
  b+=`<path d="M184,178 H262 L256,186 H190Z" fill="${P.umber}" stroke="${I}" stroke-width="1.4"/><path d="M200,178 V172 H238 V178" fill="${P.soot}" stroke="${I}" stroke-width="1.2"/><path d="M207,172 v-8 h2 v8" fill="${I}"/>`;
  b+=`<path d="M190,189 q10,2 20,0 t20,0 t20,0 t14,0" stroke="${P.prussian}" stroke-width=".9" fill="none"/>`;
  // surveyors on the bank (foreground left)
  b+=`<path d="M0,168 C30,164 60,166 80,170 V200 H0Z" fill="${P.land}" stroke="${I}" stroke-width="1.2"/>`;
  b+=`<path d="${rules(0,176,78,24,5)}" stroke="${P.paper_edge}" stroke-width=".7" fill="none"/>`;
  b+=`<path d="M30,196 L38,174 M46,196 L40,174 M38,196 L38,174" stroke="${I}" stroke-width="1.5"/><rect x="33" y="166" width="10" height="8" rx="1.5" fill="${P.gilt}" stroke="${I}" stroke-width="1.1"/><path d="M43,170 h8" stroke="${I}" stroke-width="1.8"/>`;
  b+=fig(18,198,1.15,{kind:'man',coat:P.prussian,flip:1,lean:0})+fig(62,198,1.15,{kind:'man',coat:P.umber,flip:-1,lean:0});
  b+=`<path d="M60,168 v20" stroke="${I}" stroke-width="1.6" /><path d="M60,170 h6 v4 h-6z M60,176 h6 v4 h-6z" fill="${P.vermilion}" stroke="${I}" stroke-width=".8"/>`;
  // trees on the bank right
  for(const [x,y,s] of [[286,168,1],[303,170,.8],[272,171,.7]]) b+=`<path d="M${x},${y} v-${12*s}" stroke="${I}" stroke-width="${f(2.2*s)}"/><path d="M${x},${y-8*s} C${x-14*s},${y-10*s} ${x-14*s},${y-28*s} ${x},${y-28*s} C${x+14*s},${y-28*s} ${x+14*s},${y-10*s} ${x},${y-8*s}Z" fill="${P.sap_green}" stroke="${I}" stroke-width="1.1"/>`+shade(`M${x},${y-8*s} C${x-14*s},${y-10*s} ${x-14*s},${y-28*s} ${x},${y-28*s} C${x+14*s},${y-28*s} ${x+14*s},${y-10*s} ${x},${y-8*s}Z`,x-14*s,y-30*s,28*s,24*s,2.2,1,.5);
  return frame(b); }

// =============== (c) Reform agitation ===============
function reform(){ start(); let b='';
  b+=sky(130,P.sea,2.8)+cloud(24,22,1)+cloud(250,30,1.1)+cloud(20,60,.7);
  b+=`<path d="M0,128 H320 V200 H0Z" fill="${P.land}"/>`;
  // portico
  const px=64,pw=192, cols=6, cy0=50, cy1=112;
  b+=`<path d="M${px-8},${cy0-2} L${px+pw/2},10 L${px+pw+8},${cy0-2}Z" fill="${P.paper_light}" stroke="${I}" stroke-width="1.8"/><path d="M${px+6},${cy0-5} L${px+pw/2},18 L${px+pw-6},${cy0-5}Z" fill="${P.paper_deep}" stroke="${I}" stroke-width=".8"/>`;
  b+=shade(`M${px-8},${cy0-2} L${px+pw/2},10 L${px+pw+8},${cy0-2}Z`,px,8,pw,44,2.4,1,.45);
  b+=`<circle cx="${px+pw/2}" cy="34" r="7" fill="${P.gilt}" stroke="${I}" stroke-width="1.2"/><circle cx="${px+pw/2}" cy="34" r="3" fill="none" stroke="${I}" stroke-width=".8"/>`;
  b+=`<rect x="${px-10}" y="${cy0-2}" width="${pw+20}" height="9" fill="${P.paper_light}" stroke="${I}" stroke-width="1.5"/><path d="${(()=>{let d='';for(let x=px-6;x<px+pw+8;x+=6)d+=`M${x},${cy0-1}v7`;return d;})()}" stroke="${I}" stroke-width=".6"/>`;
  b+=`<rect x="${px}" y="${cy0+7}" width="${pw}" height="${cy1-cy0-7}" fill="${P.soot}" stroke="${I}" stroke-width="1.2"/>`;
  b+=`<path d="M${px+pw/2-14},${cy1} V${cy0+34} h28 V${cy1}Z" fill="${I}" stroke="${P.paper_deep}" stroke-width=".8"/>`;
  b+=`<path d="M${px+14},${cy0+24} h14 v22 h-14z M${px+pw-28},${cy0+24} h14 v22 h-14z" fill="${P.paper_deep}" stroke="${I}" stroke-width=".9"/>`;
  const sp=(pw-18)/(cols-1);
  for(let i=0;i<cols;i++){ const x=px+9+i*sp; b+=`<path d="M${x-6.5},${cy0+7} H${x+6.5} L${x+5.2},${cy1} H${x-5.2}Z" fill="${P.paper_light}" stroke="${I}" stroke-width="1.3"/><path d="M${x+2},${cy0+7} H${x+6.5} L${x+5.2},${cy1} H${x+1.2}Z" fill="${S}" stroke="none"/>`+`<path d="M${x-2},${cy0+8}V${cy1} M${x-4},${cy0+8}V${cy1}" stroke="${I}" stroke-width=".4" fill="none"/>`+`<rect x="${x-8}" y="${cy0+4}" width="16" height="4" fill="${P.paper_light}" stroke="${I}" stroke-width="1"/><rect x="${x-8}" y="${cy1}" width="16" height="4" fill="${P.paper_light}" stroke="${I}" stroke-width="1"/>`; }
  b+=`<rect x="${px-12}" y="${cy1+4}" width="${pw+24}" height="5" fill="${P.paper_edge}" stroke="${I}" stroke-width="1.2"/><rect x="${px-20}" y="${cy1+9}" width="${pw+40}" height="5" fill="${P.paper_edge}" stroke="${I}" stroke-width="1.2"/><rect x="${px-28}" y="${cy1+14}" width="${pw+56}" height="5" fill="${P.paper_edge}" stroke="${I}" stroke-width="1.2"/>`;
  b+=`<path d="M0,${cy1+19} H320" stroke="${I}" stroke-width="1.4"/>`;
  // flanking buildings
  b+=`<path d="M0,${cy1+19} V78 H${px-28} V${cy1+19}Z M${px+pw+28},${cy1+19} V70 H320 V${cy1+19}Z" fill="${P.paper_deep}" stroke="${I}" stroke-width="1.3"/>`;
  b+=shade(`M${px+pw+28},${cy1+19} V70 H320 V${cy1+19}Z`,px+pw+28,70,60,70,3,1,.4);
  for(const x of [8,26,44]) b+=`<rect x="${x}" y="88" width="9" height="14" fill="${P.soot}" stroke="${I}" stroke-width=".9"/><rect x="${x}" y="108" width="9" height="14" fill="${P.soot}" stroke="${I}" stroke-width=".9"/>`;
  for(const x of [270,288,304]) b+=`<rect x="${x}" y="80" width="9" height="14" fill="${P.soot}" stroke="${I}" stroke-width=".9"/><rect x="${x}" y="102" width="9" height="14" fill="${P.soot}" stroke="${I}" stroke-width=".9"/>`;
  // crowd
  const R=rng(11);
  const coats=[P.soot,P.umber,P.prussian,P.madder,P.soot,P.sap_green,P.umber];
  function person(x,y,s,i,raised){ const c=coats[Math.floor(R()*coats.length)]; const t=R(); let h='';
    const bw=7.2*s;
    if(raised){ h+=`<path d="M${f(x+bw*.6)},${f(y-8*s)} L${f(x+bw*1.3)},${f(y-20*s)}" stroke="${I}" stroke-width="${f(2.6*s)}"/><path d="M${f(x+bw*.6)},${f(y-8*s)} L${f(x+bw*1.3)},${f(y-20*s)}" stroke="${c}" stroke-width="${f(1.4*s)}"/><circle cx="${f(x+bw*1.3)}" cy="${f(y-21*s)}" r="${f(1.6*s)}" fill="${SKIN}" stroke="${I}" stroke-width=".7"/>`;
      if(t<.5) h+=`<path d="M${f(x+bw*1.3-3*s)},${f(y-24*s)} h${f(6*s)} M${f(x+bw*1.3-2*s)},${f(y-24*s)} v${f(-5*s)} h${f(4*s)} v${f(5*s)}" fill="${I}" stroke="${I}" stroke-width="${f(1.1*s)}"/>`; }
    h+=`<path d="M${f(x-bw)},${f(y+14*s)} V${f(y-3*s)} Q${f(x-bw)},${f(y-9*s)} ${f(x)},${f(y-9*s)} Q${f(x+bw)},${f(y-9*s)} ${f(x+bw)},${f(y-3*s)} V${f(y+14*s)}Z" fill="${c}" stroke="${I}" stroke-width="${f(1*s)}"/>`;
    h+=`<circle cx="${f(x)}" cy="${f(y-13*s)}" r="${f(3.9*s)}" fill="${t>.8?P.umber:I}" stroke="${I}" stroke-width="${f(.9*s)}"/>`;
    if(t<.3) h+=`<path d="M${f(x-4.8*s)},${f(y-15*s)} h${f(9.6*s)} M${f(x-3*s)},${f(y-15*s)} V${f(y-21*s)} H${f(x+3*s)} V${f(y-15*s)}" fill="${I}" stroke="${I}" stroke-width="${f(1.3*s)}"/>`;
    else if(t<.72) h+=`<path d="M${f(x-4*s)},${f(y-14*s)} Q${f(x)},${f(y-20*s)} ${f(x+4*s)},${f(y-14*s)}Z" fill="${I}" stroke="${I}" stroke-width=".6"/>`;
    else if(t<.85) h+=`<path d="M${f(x-4.4*s)},${f(y-12*s)} Q${f(x)},${f(y-21*s)} ${f(x+4.4*s)},${f(y-12*s)}Z" fill="${P.paper_light}" stroke="${I}" stroke-width="${f(.9*s)}"/>`;
    h+=`<path d="M${f(x+bw*.2)},${f(y-4*s)} L${f(x+bw*.9)},${f(y+10*s)}" stroke="${S}" stroke-width=".6" />`;
    return h; }
  function row(y,s,step,off,seed){ let h=''; let i=0; for(let x=off;x<340;x+=step*(0.85+R()*.3)){ h+=person(x,y,s,i,R()<.12); i++; } return h; }
  b+=row(152,.62,9,2)+row(160,.75,11,6);
  // hustings platform
  b+=`<path d="M122,156 H198 V164 H122Z" fill="${P.umber}" stroke="${I}" stroke-width="1.4"/><path d="M126,164 V176 M194,164 V176 M158,164 V176" stroke="${I}" stroke-width="1.5"/><path d="${rules(124,158,72,6,3)}" stroke="${I}" stroke-width=".4" fill="none"/>`;
  b+=`<path d="M122,148 V156 M198,148 V156 M122,149 H198" stroke="${I}" stroke-width="1.1" fill="none"/>`;
  b+=fig(160,157,1.25,{kind:'man',coat:P.prussian,flip:1,lean:0});
  b+=`<path d="M154,134 L146,122" stroke="${I}" stroke-width="2.6"/><path d="M154,134 L146,122" stroke="${P.prussian}" stroke-width="1.4"/><circle cx="145.4" cy="120.6" r="2" fill="${SKIN}" stroke="${I}" stroke-width=".8"/>`;
  b+=fig(138,157,1,{kind:'man',coat:P.umber,flip:1,lean:0})+fig(180,157,1,{kind:'woman',coat:P.soot,shawl:P.madder,flip:-1});
  // banners
  function banner(x,top,w,h,cols,emb,pole=true){ let t=`<path d="M${x},${top-4} V${top+h+60}" stroke="${I}" stroke-width="2.6"/><path d="M${x},${top-4} V${top+h+60}" stroke="${P.umber}" stroke-width="1.2"/><circle cx="${x}" cy="${top-5}" r="2.4" fill="${P.gilt}" stroke="${I}" stroke-width=".9"/>`;
    t+=`<path d="M${x},${top} H${x+w} V${top+h} Q${x+w*.75},${top+h+4} ${x+w*.5},${top+h} T${x},${top+h}Z" fill="${cols[0]}" stroke="${I}" stroke-width="1.4"/>`;
    t+=`<path d="M${x},${top+h*.62} H${x+w} V${top+h*.82} H${x}Z" fill="${cols[1]}" stroke="${I}" stroke-width=".9"/>`;
    t+=`<path d="M${x},${top+h} Q${x+w*.5},${top+h+4} ${x+w},${top+h}" fill="none" stroke="${I}" stroke-width="0"/>`;
    let fr=''; for(let i=0;i<=w;i+=3) fr+=`M${x+i},${top+h+1}v3`; t+=`<path d="${fr}" stroke="${P.gilt}" stroke-width="1.1"/>`;
    if(emb==='sun'){ let r=''; for(let i=0;i<9;i++){ const a=Math.PI+i*Math.PI/8; r+=`M${f(x+w/2+Math.cos(a)*5)},${f(top+h*.45+Math.sin(a)*5)}L${f(x+w/2+Math.cos(a)*9)},${f(top+h*.45+Math.sin(a)*9)}`; } t+=`<path d="${r}" stroke="${I}" stroke-width=".9"/><path d="M${x+w/2-5},${top+h*.45} a5,5 0 0 1 10,0Z" fill="${P.gamboge}" stroke="${I}" stroke-width=".9"/>`; }
    if(emb==='star') t+=`<path d="M${x+w/2},${top+h*.15} l3,9 l9,0 l-7,5 l3,9 l-8,-6 l-8,6 l3,-9 l-7,-5 l9,0Z" transform="translate(0,-2) scale(1)" fill="${P.gilt}" stroke="${I}" stroke-width=".8" opacity="0"/><circle cx="${x+w/2}" cy="${top+h*.35}" r="5" fill="${P.paper_light}" stroke="${I}" stroke-width=".9"/><path d="M${x+w/2-5},${top+h*.35} h10 M${x+w/2},${top+h*.35-5} v10" stroke="${I}" stroke-width=".7"/>`;
    if(emb==='hands') t+=`<path d="M${x+w/2-8},${top+h*.42} h6 l2,-3 l2,3 h6" fill="none" stroke="${I}" stroke-width="1.5"/><path d="M${x+w/2-8},${top+h*.42+3} h16" stroke="${I}" stroke-width="1"/>`;
    t+=shade(`M${x},${top} H${x+w} V${top+h} H${x}Z`,x+w*.5,top,w,h,2.4,1,.5);
    return t; }
  b+=banner(52,96,32,26,[P.madder,P.gilt],'sun')+banner(228,90,34,28,[P.prussian,P.paper_light],'hands')+banner(280,104,30,24,[P.sap_green,P.gamboge],'star');
  // long banner between two poles
  b+=`<path d="M8,110 V190 M104,114 V190" stroke="${I}" stroke-width="2.6"/><path d="M8,110 V190 M104,114 V190" stroke="${P.umber}" stroke-width="1.2"/><path d="M8,112 Q56,122 104,116 V138 Q56,144 8,134Z" fill="${P.paper_light}" stroke="${I}" stroke-width="1.5"/><path d="M8,118 Q56,127 104,121 M8,128 Q56,134 104,131" stroke="${P.vermilion}" stroke-width="1.8" fill="none"/><path d="M8,123 Q56,130 104,125" stroke="${I}" stroke-width=".5" fill="none"/>`;
  b+=`<circle cx="8" cy="108.5" r="2.4" fill="${P.gilt}" stroke="${I}" stroke-width=".9"/><circle cx="104" cy="112.5" r="2.4" fill="${P.gilt}" stroke="${I}" stroke-width=".9"/>`;
  b+=row(174,.9,12,0)+row(190,1.12,15,5);
  return frame(b); }

write(`${OUT}/vignette_cotton_famine.svg`,famine());
write(`${OUT}/vignette_railway_mania.svg`,mania());
write(`${OUT}/vignette_reform_agitation.svg`,reform());
