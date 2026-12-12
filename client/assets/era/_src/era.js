const {P,f,svg,smooth,hatch,write}=require('../../dynasty/_src/lib');
const OUT=__dirname+'/..';
const I=P.ink,S=P.ink_soft;
const leaf=(x,y,ang,len,w,fill,sw=.9)=>`<path transform="translate(${f(x)},${f(y)}) rotate(${f(ang)})" d="M0,0 C${f(len*.3)},${-w} ${f(len*.8)},${-w} ${len},0 C${f(len*.8)},${w} ${f(len*.3)},${w} 0,0Z" fill="${fill}" stroke="${I}" stroke-width="${sw}"/><path transform="translate(${f(x)},${f(y)}) rotate(${f(ang)})" d="M2,0 H${f(len*.85)}" stroke="${I}" stroke-width=".5"/>`;
const circ=(x,y,r)=>`M${f(x-r)},${f(y)}a${r},${r} 0 1,0 ${2*r},0a${r},${r} 0 1,0 ${-2*r},0`;
function dots(x,y,w,h,pitch,r,stag=true){ let d=''; let row=0; for(let yy=y;yy<=y+h;yy+=pitch*.866,row++) for(let xx=x+(stag&&row%2?pitch/2:0);xx<=x+w;xx+=pitch) d+=circ(xx,yy,r); return d; }
function spiral(cx,cy,r0,turns,dir=1,a0=Math.PI){ const pts=[]; const n=Math.round(turns*10); for(let i=0;i<=n;i++){ const t=i/n; const a=a0+dir*t*turns*2*Math.PI; const r=r0*(1-t*0.92); pts.push([cx+Math.cos(a)*r,cy+Math.sin(a)*r]); } return smooth(pts); }
const rr=(x,y,w,h,r)=>`M${x+r},${y} H${x+w-r} A${r},${r} 0 0 1 ${x+w},${y+r} V${y+h-r} A${r},${r} 0 0 1 ${x+w-r},${y+h} H${x+r} A${r},${r} 0 0 1 ${x},${y+h-r} V${y+r} A${r},${r} 0 0 1 ${x+r},${y} Z`;
// concave-cornered rect
const nr=(x,y,w,h,c)=>`M${x+c},${y} H${x+w-c} A${c},${c} 0 0 0 ${x+w},${y+c} V${y+h-c} A${c},${c} 0 0 0 ${x+w-c},${y+h} H${x+c} A${c},${c} 0 0 0 ${x},${y+h-c} V${y+c} A${c},${c} 0 0 0 ${x+c},${y} Z`;
const corners=(W,H,inner,sc=.8)=>{ const g=`<g transform="scale(${sc})">${inner}</g>`;
  return g+`<g transform="translate(${W},0) scale(-1,1)">${g}</g><g transform="translate(0,${H}) scale(1,-1)">${g}</g><g transform="translate(${W},${H}) scale(-1,-1)">${g}</g>`; };

// ================= ERA 1: copperplate =================
const E1={
corner:`<path d="M4,63 V4 H63" fill="none" stroke="${I}" stroke-width="1.8"/><path d="M9,63 V9 H63" fill="none" stroke="${I}" stroke-width=".7"/>
${leaf(34,22,0,24,5.2,P.sap_green)}${leaf(22,34,90,24,5.2,P.sap_green)}${leaf(30,30,45,18,4.2,P.sap_green)}
<path d="${spiral(22,22,13,1.8)}" fill="none" stroke="${I}" stroke-width="1.8"/><circle cx="22" cy="22" r="3" fill="${P.gilt}" stroke="${I}" stroke-width="1"/>
<path d="M12,12 l5,5" stroke="${I}" stroke-width=".8"/>`,
strip(){ let b=''; for(let k=0;k<4;k++){ const x=8+16*k; b+=`<ellipse cx="${x}" cy="8" rx="4" ry="3.3" fill="${P.paper_light}" stroke="${I}" stroke-width="1"/><path d="M${x-1.6},6.6 q1.2,-1.6 3,-1" stroke="${S}" stroke-width=".6" fill="none"/><path d="M${x+8},4.6 V11.4 M${x+10},5 V11 M${x+6},5 V11" stroke="${I}" stroke-width="1"/>`; }
  return svg(64,16,`<path d="M0,2.2 H64 M0,13.8 H64" stroke="${I}" stroke-width="1.4"/><path d="M0,4.4 H64 M0,11.6 H64" stroke="${I}" stroke-width=".5"/>${b}`); },
cartouche(){
  const swag=(x0,x1,y,sag)=>{ const m=(x0+x1)/2; return `<path d="M${x0},${y} Q${m},${y+sag*2} ${x1},${y} L${x1},${y+7} Q${m},${y+sag*2+8} ${x0},${y+7} Z" fill="${P.prussian}" stroke="${I}" stroke-width="1.4"/><path d="M${f(x0+(x1-x0)*.25)},${y+sag*.9} l1,7 M${f(m)},${y+sag+1} v8 M${f(x0+(x1-x0)*.75)},${y+sag*.9} l-1,7" stroke="${I}" stroke-width=".7"/><path d="M${x0},${y+1} Q${m},${y+sag*2+1} ${x1},${y+1}" stroke="${P.paper_light}" stroke-width=".8" fill="none"/>`; };
  let husks=''; for(const sx of [40,440]) for(let i=0;i<5;i++){ const y=58+i*14; husks+=`<path d="M${sx},${y} c-4,3 -4,9 0,11 c4,-2 4,-8 0,-11z" fill="${P.sap_green}" stroke="${I}" stroke-width=".9"/><path d="M${sx},${y-3} v3" stroke="${I}" stroke-width=".8"/>`; }
  const urn=`<g transform="translate(240,2)"><path d="M-10,34 C-14,28 -14,22 -8,16 L-6,10 H6 L8,16 C14,22 14,28 10,34 Z" fill="${P.paper_deep}" stroke="${I}" stroke-width="1.4"/><path d="M-12,34 H12 V38 H-12 Z" fill="${P.paper_deep}" stroke="${I}" stroke-width="1.3"/><path d="M-9,8 H9 V11 H-9Z" fill="${P.paper_deep}" stroke="${I}" stroke-width="1.2"/><path d="M-3,8 C-3,2 3,2 3,8" fill="${P.gilt}" stroke="${I}" stroke-width="1.2"/><path d="M-14,16 C-20,16 -20,26 -12,26 M14,16 C20,16 20,26 12,26" fill="none" stroke="${I}" stroke-width="1.3"/><path d="M4,18 L9,30 M2,16 L7,28 M6,20 L9,26" stroke="${S}" stroke-width=".8"/></g>`;
  return svg(480,160,`<path d="${nr(50,46,380,92,10)}" fill="${P.paper_light}" stroke="${I}" stroke-width="2"/>
<path d="${nr(57,53,366,78,7)}" fill="none" stroke="${I}" stroke-width=".7"/>
<path d="${nr(61,57,358,70,5)}" fill="none" stroke="${P.paper_edge}" stroke-width="1"/>
<path d="M90,142 H390" stroke="${I}" stroke-width=".6"/>
${husks}${swag(60,226,36,8)}${swag(254,420,36,8)}
<path d="M58,36 l-7,10 M422,36 l7,10" stroke="${I}" stroke-width="1.3"/>
<g transform="translate(60,36)"><circle r="3.6" fill="${P.madder}" stroke="${I}" stroke-width="1"/></g><g transform="translate(420,36)"><circle r="3.6" fill="${P.madder}" stroke="${I}" stroke-width="1"/></g>${urn}
<path d="M100,150 H210 M270,150 H380" stroke="${I}" stroke-width=".8"/><path d="M240,145 l5,5 l-5,5 l-5,-5z" fill="${P.gilt}" stroke="${I}" stroke-width="1"/>`); },
card(){ return cardFrame({main:'#',rule:I,band:P.prussian,panel:P.paper_light,cornerInner:E1.corner,winRule:I,ornament:'lozenge',notch:10,sc:.78,bandStyle:'thin'}); }
};

// shared card builder
function cardFrame(o){
  const W=360,H=480; let b='';
  b+=`<path d="${o.notch?nr(3,3,354,474,o.notch):rr(3,3,354,474,6)}" fill="${o.panel}" stroke="${I}" stroke-width="2.2"/>`;
  b+=`<path d="${o.notch?nr(9,9,342,462,o.notch-3):rr(9,9,342,462,4)}" fill="none" stroke="${o.rule2||I}" stroke-width="${o.rule2w||.7}"/>`;
  // title band 14..40 (blank)
  if(o.bandStyle==='solid') b+=`<path d="${rr(18,16,324,22,2)}" fill="${o.band}" stroke="${I}" stroke-width="1.4"/><path d="${rr(21,19,318,16,1)}" fill="none" stroke="${o.bandLine||P.gilt}" stroke-width="1"/>`;
  else b+=`<path d="M22,27 H338" stroke="${I}" stroke-width=".7"/><path d="M22,22 H338 M22,32 H338" stroke="${I}" stroke-width="1.2"/>`;
  // vignette window 20,44 320x200
  b+=`<rect x="16" y="40" width="328" height="208" fill="none" stroke="${I}" stroke-width="2"/><rect x="20" y="44" width="320" height="200" fill="${P.paper}" stroke="${I}" stroke-width="1"/>`;
  // divider
  b+=o.divider||'';
  // text area
  b+=`<path d="${rr(22,282,316,172,3)}" fill="none" stroke="${P.paper_edge}" stroke-width="1"/>`;
  b+=o.extra||'';
  b+=corners(W,H,o.cornerInner,o.sc);
  return svg(W,H,b);
}
E1.card=()=>cardFrame({band:P.prussian,panel:P.paper_light,cornerInner:E1.corner,notch:12,sc:.8,bandStyle:'thin',
 divider:`<path d="M30,262 H150 M210,262 H330" stroke="${I}" stroke-width=".9"/><path d="M180,255 l7,7 l-7,7 l-7,-7z" fill="${P.gilt}" stroke="${I}" stroke-width="1"/><path d="M158,262 h8 M194,262 h8" stroke="${I}" stroke-width="1.5"/><path d="M30,266 H150 M210,266 H330" stroke="${I}" stroke-width=".4"/>`,
 extra:`<path d="M140,462 q20,-8 40,0 q20,-8 40,0" fill="none" stroke="${I}" stroke-width=".9"/>`});

// ================= ERA 2: steel engraving =================
const wheel=(x,y,r)=>{ let sp=''; for(let i=0;i<8;i++){ const a=i*Math.PI/4; sp+=`M${f(x+Math.cos(a)*3)},${f(y+Math.sin(a)*3)}L${f(x+Math.cos(a)*(r-3))},${f(y+Math.sin(a)*(r-3))}`; }
  return `<circle cx="${x}" cy="${y}" r="${r}" fill="${P.paper_light}" stroke="${I}" stroke-width="2"/><circle cx="${x}" cy="${y}" r="${r-3.5}" fill="none" stroke="${I}" stroke-width=".9"/><path d="${sp}" stroke="${I}" stroke-width="1.3"/><circle cx="${x}" cy="${y}" r="3.2" fill="${P.gilt}" stroke="${I}" stroke-width="1"/>`; };
const E2={
corner:`<path d="M4,63 V4 H63" fill="none" stroke="${I}" stroke-width="2.6"/><path d="M9,63 V9 H63" fill="none" stroke="${I}" stroke-width=".5"/><path d="M11,63 V11 H63" fill="none" stroke="${I}" stroke-width=".5"/>
<path d="M14,14 L44,14 C40,22 34,28 28,30 C26,36 22,42 14,44 Z" fill="${P.prussian}" stroke="${I}" stroke-width="1.4"/>
<path d="M14,14 L44,14 C40,22 34,28 28,30 C26,36 22,42 14,44 Z" fill="none" stroke="${I}" stroke-width="0"/>
<path d="${(()=>{let d='';for(let i=0;i<9;i++){const t=i/8;d+=`M14,${f(16+t*26)}L${f(44-t*28)},${f(16+t*2)}`;}return d;})()}" stroke="${P.paper}" stroke-width=".6" fill="none"/>
<circle cx="26" cy="26" r="3.2" fill="${P.gilt}" stroke="${I}" stroke-width="1"/>
<path d="M18,50 q6,-2 6,-8 M50,18 q-2,6 -8,6" fill="none" stroke="${I}" stroke-width="1.3"/>`,
strip(){ let a='',b=''; for(let x=0;x<=64;x+=2){ a+=(x?'L':'M')+x+','+f(8+4*Math.sin(x/32*2*Math.PI)); b+=(x?'L':'M')+x+','+f(8-4*Math.sin(x/32*2*Math.PI)); }
  return svg(64,16,`<path d="M0,1.2 H64 M0,14.8 H64" stroke="${I}" stroke-width="1.6"/><path d="M0,3 H64 M0,13 H64" stroke="${I}" stroke-width=".5"/><path d="${a}" fill="none" stroke="${I}" stroke-width=".9"/><path d="${b}" fill="none" stroke="${P.prussian}" stroke-width="1.3"/>`); },
cartouche(){ let g1='',g2=''; for(let x=70;x<=410;x+=2){ g1+=(x>70?'L':'M')+x+','+f(60+3*Math.sin((x-70)/20*Math.PI)); g2+=(x>70?'L':'M')+x+','+f(60-3*Math.sin((x-70)/20*Math.PI)); }
  let g3='',g4=''; for(let x=70;x<=410;x+=2){ g3+=(x>70?'L':'M')+x+','+f(122+3*Math.sin((x-70)/20*Math.PI)); g4+=(x>70?'L':'M')+x+','+f(122-3*Math.sin((x-70)/20*Math.PI)); }
  const scroll=(s)=>`<g transform="${s}"><path d="M0,0 C-20,-10 -34,-4 -32,10 C-30,22 -16,20 -18,10 C-19,4 -26,4 -26,9" fill="none" stroke="${I}" stroke-width="2.4"/><path d="M0,0 C-20,-10 -34,-4 -32,10 C-30,22 -16,20 -18,10 C-19,4 -26,4 -26,9" fill="none" stroke="${P.prussian}" stroke-width="1.2"/></g>`;
  return svg(480,160,`${wheel(30,80,22)}${wheel(450,80,22)}
<path d="M52,80 H66 M414,80 H428" stroke="${I}" stroke-width="3"/>
<path d="${rr(64,38,352,92,6)}" fill="${P.paper_light}" stroke="${I}" stroke-width="3.4"/>
<path d="${rr(70,44,340,80,3)}" fill="none" stroke="${I}" stroke-width=".6"/><path d="${rr(73,47,334,74,2)}" fill="none" stroke="${I}" stroke-width="1.1"/>
<path d="${g1}" fill="none" stroke="${I}" stroke-width=".7"/><path d="${g2}" fill="none" stroke="${P.prussian}" stroke-width="1.1"/><path d="${g3}" fill="none" stroke="${I}" stroke-width=".7"/><path d="${g4}" fill="none" stroke="${P.prussian}" stroke-width="1.1"/>
<path d="M240,26 L252,38 H228Z" fill="${P.gilt}" stroke="${I}" stroke-width="1.4"/><path d="M240,150 L252,138 H228Z" fill="${P.gilt}" stroke="${I}" stroke-width="1.4"/><circle cx="240" cy="22" r="3.4" fill="${P.paper_light}" stroke="${I}" stroke-width="1.2"/>
<path d="M78,146 H402" stroke="${I}" stroke-width=".5"/>`); },
card(){ let g='';for(let x=22;x<=338;x+=2) g+=(x>22?'L':'M')+x+','+f(262+3*Math.sin((x-22)/16*Math.PI));
 return cardFrame({band:P.prussian,panel:P.paper_light,cornerInner:E2.corner,notch:8,sc:.8,bandStyle:'solid',bandLine:P.paper,rule2w:1.2,
  divider:`<path d="${g}" fill="none" stroke="${I}" stroke-width=".8"/><path d="${g.replace(/,(\d+\.?\d*)/g,(m,y)=>','+f(524-Number(y)))}" fill="none" stroke="${P.prussian}" stroke-width="1.2"/>`,
  extra:`<path d="M30,466 H330" stroke="${I}" stroke-width=".6"/>`}); }
};

// ================= ERA 3: lithograph / Gothic revival =================
const quatrefoil=(x,y,r,fill)=>`<g transform="translate(${x},${y})"><path d="M0,${-r} C${r*.8},${-r*1.5} ${r*1.5},${-r*.8} ${r},0 C${r*1.5},${r*.8} ${r*.8},${r*1.5} 0,${r} C${-r*.8},${r*1.5} ${-r*1.5},${r*.8} ${-r},0 C${-r*1.5},${-r*.8} ${-r*.8},${-r*1.5} 0,${-r}Z" fill="${fill}" stroke="${I}" stroke-width="1.2"/><circle r="${f(r*.32)}" fill="${P.madder}" stroke="${I}" stroke-width=".8"/></g>`;
const E3={
corner:`<path d="M2,63 V2 H63 V12 H12 V63 Z" fill="${P.madder}" stroke="${I}" stroke-width="1.6"/><path d="M5,63 V5 H63 M9,63 V9 H63" stroke="${P.gilt}" stroke-width="1" fill="none"/>
<path d="M2,2 H30 L2,30Z" fill="none" stroke="none"/>${quatrefoil(24,24,9,P.gilt)}
${leaf(34,22,0,20,3.4,P.gilt)}${leaf(22,34,90,20,3.4,P.gilt)}
<path d="M44,6 v6 M56,6 v6 M6,44 h6 M6,56 h6" stroke="${I}" stroke-width="1"/>`,
strip(){ let b=''; for(let k=0;k<4;k++){ const x=k*16; b+=`<path d="M${x+2},14 V8 C${x+2},4 ${x+8},2 ${x+8},2 C${x+8},2 ${x+14},4 ${x+14},8 V14Z" fill="${P.paper_light}" stroke="${I}" stroke-width="1"/><path d="M${x+5},11 a3,3 0 0 1 3,-4 a3,3 0 0 1 3,4Z" fill="${P.gilt}" stroke="${I}" stroke-width=".7"/>`; }
  return svg(64,16,`<rect x="0" y="0" width="64" height="16" fill="${P.madder}"/>${b}<path d="M0,0.8 H64 M0,15.2 H64" stroke="${P.gilt}" stroke-width="1.4"/>`); },
cartouche(){
  const outer=`M16,132 V54 H26 V30 L30,14 L34,30 V54 H172 L240,12 L308,54 H446 V30 L450,14 L454,30 V54 H464 V132 Z`;
  const inner=`M30,126 V62 H182 L240,26 L298,62 H450 V126 Z`;
  let cro=''; for(let i=1;i<6;i++){ const t=i/6; cro+=`<circle cx="${f(172+t*68-3)}" cy="${f(54-t*42+4)}" r="2.4" fill="${P.gilt}" stroke="${I}" stroke-width=".8"/><circle cx="${f(308-t*68+3)}" cy="${f(54-t*42+4)}" r="2.4" fill="${P.gilt}" stroke="${I}" stroke-width=".8"/>`; }
  let qf=''; for(let x=40;x<=440;x+=40) qf+=quatrefoil(x,130,0,P.gilt)?'':''; 
  return svg(480,160,`<path d="${outer}" fill="${P.madder}" stroke="${I}" stroke-width="2.2"/><path d="${inner}" fill="${P.paper_light}" stroke="${I}" stroke-width="1.6"/>
<path d="M22,129 V58 H178 L240,19 L302,58 H458 V129 Z" fill="none" stroke="${P.gilt}" stroke-width="2.2"/>
<path d="${inner}" fill="none" stroke="${I}" stroke-width="1.4"/>
<path d="M36,120 V68 H186 L240,34 L294,68 H444 V120 Z" fill="none" stroke="${P.paper_edge}" stroke-width="1"/>
${cro}<circle cx="240" cy="10" r="4" fill="${P.gilt}" stroke="${I}" stroke-width="1.2"/><circle cx="30" cy="12" r="3" fill="${P.gilt}" stroke="${I}" stroke-width="1"/><circle cx="450" cy="12" r="3" fill="${P.gilt}" stroke="${I}" stroke-width="1"/>
${quatrefoil(240,48,7,P.gilt)}
${(()=>{let q='';for(const x of [60,100,140,340,380,420])q+=quatrefoil(x,124,5,P.gilt);return q;})()}
<path d="M24,132 v-70 M456,132 v-70" stroke="${P.gilt}" stroke-width="0"/>`); },
card(){ return cardFrame({band:P.madder,panel:P.paper_light,cornerInner:E3.corner,sc:.9,bandStyle:'solid',rule2:P.gilt,rule2w:2.4,
  divider:`<path d="M30,264 H330" stroke="${P.gilt}" stroke-width="2.2"/><path d="M30,264 H330" stroke="${I}" stroke-width=".6"/>${quatrefoil(180,264,6,P.gilt)}${quatrefoil(40,264,3.2,P.paper_light)}${quatrefoil(320,264,3.2,P.paper_light)}`,
  extra:`<path d="M60,466 H300" stroke="${P.gilt}" stroke-width="1.6"/>`}); }
};

// ================= ERA 4: chromolithograph / poster =================
const E4={
corner:`<path d="M2,63 V2 H63 V63 H44 A24,24 0 0 0 20,39 V63 Z" fill="none" stroke="none"/>
<path d="M2,2 H63 V16 H16 V63 H2Z" fill="${P.prussian}" stroke="${I}" stroke-width="2"/>
<path d="M19,63 V19 H63" fill="none" stroke="${P.gilt}" stroke-width="3"/><path d="M19,63 V19 H63" fill="none" stroke="${I}" stroke-width=".7"/>
<path d="${dots(20,20,40,40,5,.9).replace(/^$/,'')}" fill="none"/>
<path d="${(()=>{let d='';for(let r=0;r<2;r++)for(let c=0;c<9;c++){d+=circ(6+c*6+(r?3:0),5+r*5,1.0+c*.0);}for(let c=0;c<2;c++)for(let r=2;r<10;r++){d+=circ(5+c*5+(r%2?0:0),6+r*6,1.0);}return d;})()}" fill="${P.paper_light}" stroke="none"/>
<circle cx="30" cy="30" r="9" fill="${P.madder}" stroke="${I}" stroke-width="1.6"/><circle cx="30" cy="30" r="4" fill="${P.gamboge}" stroke="${I}" stroke-width="1"/>
`,
strip(){ let d='';for(let i=0;i<8;i++) d+=circ(4+i*8,8,1+ (i%2)*.9);
  return svg(64,16,`<rect width="64" height="16" fill="${P.paper_light}"/><rect width="64" height="4.5" fill="${P.prussian}"/><rect y="11.5" width="64" height="4.5" fill="${P.madder}"/><path d="M0,4.5 H64 M0,11.5 H64" stroke="${I}" stroke-width="1"/><path d="${d}" fill="${I}"/><path d="M0,0.5 H64 M0,15.5 H64" stroke="${I}" stroke-width="1"/>`); },
cartouche(){ 
  return svg(480,160,`<path d="${rr(40,34,400,100,20)}" fill="${P.prussian}" stroke="${I}" stroke-width="3"/>
<path d="${(()=>{let d='';for(let r=0;r<5;r++)for(let c=0;c<61;c++){const rad=[1.9,1.5,1.1,.8,.5][r];d+=circ(56+c*6+(r%2?3:0),39+r*4,rad);}return d;})()}" fill="${P.paper_light}"/>
<path d="${(()=>{let d='';for(let r=0;r<5;r++)for(let c=0;c<61;c++){const rad=[.5,.8,1.1,1.5,1.9][r];d+=circ(56+c*6+(r%2?3:0),109+r*4,rad);}return d;})()}" fill="${P.paper_light}"/>
<path d="${rr(54,54,372,52,10)}" fill="${P.gilt}" stroke="${I}" stroke-width="2"/>
<path d="${rr(60,59,360,42,6)}" fill="${P.paper_light}" stroke="${I}" stroke-width="1.4"/>
<circle cx="40" cy="84" r="24" fill="${P.madder}" stroke="${I}" stroke-width="3"/><circle cx="440" cy="84" r="24" fill="${P.madder}" stroke="${I}" stroke-width="3"/>
<circle cx="40" cy="84" r="14" fill="${P.gamboge}" stroke="${I}" stroke-width="1.6"/><circle cx="440" cy="84" r="14" fill="${P.gamboge}" stroke="${I}" stroke-width="1.6"/>
<path d="M40,76 L43,82 L50,83 L45,88 L46,95 L40,91 L34,95 L35,88 L30,83 L37,82Z" fill="${P.madder}" stroke="${I}" stroke-width="1"/><path d="M440,76 L443,82 L450,83 L445,88 L446,95 L440,91 L434,95 L435,88 L430,83 L437,82Z" fill="${P.madder}" stroke="${I}" stroke-width="1"/>
<path d="M200,22 C220,10 260,10 280,22 C262,18 218,18 200,22Z" fill="${P.gilt}" stroke="${I}" stroke-width="1.4"/><path d="M200,146 C220,158 260,158 280,146 C262,150 218,150 200,146Z" fill="${P.gilt}" stroke="${I}" stroke-width="1.4"/>`); },
card(){ let dd=''; for(let r=0;r<3;r++)for(let c=0;c<58;c++) dd+=circ(14+c*6+(r%2?3:0),6+r*3.2,[.5,.9,1.3][r]);
  return cardFrame({band:P.madder,panel:P.paper_light,cornerInner:E4.corner,sc:.8,bandStyle:'solid',rule2:P.prussian,rule2w:5,
  divider:`<rect x="22" y="258" width="316" height="8" fill="${P.gilt}" stroke="${I}" stroke-width="1.2"/><path d="M22,262 H338" stroke="${I}" stroke-width=".6"/>`,
  extra:`<rect x="22" y="460" width="316" height="8" fill="${P.madder}" stroke="${I}" stroke-width="1"/>`}); }
};

function build(){
  const eras={era1_copperplate:E1,era2_steel:E2,era3_litho:E3,era4_chromo:E4};
  for(const [n,E] of Object.entries(eras)){
    write(`${OUT}/${n}/cartouche.svg`,E.cartouche());
    write(`${OUT}/${n}/corner.svg`,svg(64,64,E.corner));
    write(`${OUT}/${n}/border_strip.svg`,E.strip());
    write(`${OUT}/${n}/event_card.svg`,E.card());
  }
}
module.exports={build}; if(require.main===module) build();
