const {P,f,svg,smooth,write}=require('./lib');
const OUT=__dirname+'/..';
const I=P.ink,S=P.ink_soft;
const ell=(cx,cy,rx,ry)=>`M${f(cx-rx)},${cy} A${rx},${ry} 0 1 0 ${f(cx+rx)},${cy} A${rx},${ry} 0 1 0 ${f(cx-rx)},${cy} Z`;
const pt=(rx,ry,deg)=>[80+rx*Math.cos(deg*Math.PI/180),100+ry*Math.sin(deg*Math.PI/180)];
const OPEN={rx:60,ry:80};
// ---- era variants of the oval portrait frame (160x200; opening is transparent) ----
function leafAt(x,y,ang,len,w,fill){ return `<path transform="translate(${f(x)},${f(y)}) rotate(${f(ang)})" d="M0,0 C${len*.3},${-w} ${len*.8},${-w} ${len},0 C${len*.8},${w} ${len*.3},${w} 0,0Z" fill="${fill}" stroke="${I}" stroke-width=".9"/>`; }
function frame1(){ // copperplate 1770: thin rules, ribbon bow, laurel
  let laurel='';
  for(const side of [1,-1]) for(let i=0;i<9;i++){ const th=90+side*(8+i*9.5); const [x,y]=pt(69,89,th);
    const tang=th+side*90; laurel+=leafAt(x,y,tang+side*-25,13,3.4,P.sap_green)+leafAt(x,y,tang+side*25+180,0.01,0.01,'none'); }
  // alternate outward leaves
  for(const side of [1,-1]) for(let i=0;i<8;i++){ const th=90+side*(12+i*9.5); const [x,y]=pt(66,86,th); laurel+=leafAt(x,y,th+side*40,11,3,P.sap_green); }
  const bow=`<g><path d="M80,13 C68,0 50,2 53,12 C56,22 70,19 80,13Z M80,13 C92,0 110,2 107,12 C104,22 90,19 80,13Z" fill="${P.madder}" stroke="${I}" stroke-width="1.4"/>
<path d="M80,13 C74,24 66,30 60,38 L66,36 L68,44 C72,34 78,28 80,13Z M80,13 C86,24 94,30 100,38 L94,36 L92,44 C88,34 82,28 80,13Z" fill="${P.madder}" stroke="${I}" stroke-width="1.2"/>
<path d="M62,6 C66,10 72,11 76,12 M98,6 C94,10 88,11 84,12" stroke="${I}" stroke-width=".7" fill="none"/><ellipse cx="80" cy="13" rx="5" ry="4.2" fill="${P.madder}" stroke="${I}" stroke-width="1.3"/></g>`;
  return svg(160,200,`<path d="${ell(80,100,76,96)} ${ell(80,100,OPEN.rx,OPEN.ry)}" fill-rule="evenodd" fill="${P.paper_light}" stroke="none"/>
<path d="${ell(80,100,76,96)}" fill="none" stroke="${I}" stroke-width="1.8"/>
<path d="${ell(80,100,72,92)}" fill="none" stroke="${I}" stroke-width=".7"/>
<path d="${ell(80,100,66,86)}" fill="none" stroke="${P.gilt}" stroke-width="2.2"/>
<path d="${ell(80,100,66,86)}" fill="none" stroke="${I}" stroke-width=".6" stroke-dasharray="1 3.2"/>
<path d="${ell(80,100,OPEN.rx,OPEN.ry)}" fill="none" stroke="${I}" stroke-width="1.6"/>
${laurel}${bow}`);
}
function frame2(){ // steel engraving 1830: fine engine-turned ring
  let ticks=''; for(let a=0;a<360;a+=3){ const [x1,y1]=pt(63,83,a),[x2,y2]=pt(72,92,a); ticks+=`M${f(x1)},${f(y1)}L${f(x2)},${f(y2)}`; }
  let rosettes=''; for(const a of [0,90,180,270]){ const [x,y]=pt(68,88,a); rosettes+=`<circle cx="${f(x)}" cy="${f(y)}" r="6.5" fill="${P.paper_light}" stroke="${I}" stroke-width="1.4"/><circle cx="${f(x)}" cy="${f(y)}" r="3" fill="${P.gilt}" stroke="${I}" stroke-width=".9"/>`; }
  let petals=''; for(let i=-2;i<=2;i++){ petals+=`<path transform="translate(80,15) rotate(${i*24})" d="M0,0 C-4,-5 -3,-10 0,-14 C3,-10 4,-5 0,0Z" fill="${P.prussian}" stroke="${I}" stroke-width=".9"/>`; }
  return svg(160,200,`<path d="${ell(80,100,77,97)} ${ell(80,100,OPEN.rx,OPEN.ry)}" fill-rule="evenodd" fill="${P.paper_light}"/>
<path d="${ticks}" stroke="${S}" stroke-width=".6" fill="none"/>
<path d="${ell(80,100,77,97)}" fill="none" stroke="${I}" stroke-width="2"/>
<path d="${ell(80,100,73.5,93.5)}" fill="none" stroke="${I}" stroke-width=".6"/>
<path d="${ell(80,100,72,92)}" fill="none" stroke="${I}" stroke-width="1"/>
<path d="${ell(80,100,63,83)}" fill="none" stroke="${I}" stroke-width="1"/>
<path d="${ell(80,100,61.5,81.5)}" fill="none" stroke="${I}" stroke-width=".6"/>
<path d="${ell(80,100,OPEN.rx,OPEN.ry)}" fill="none" stroke="${I}" stroke-width="1.6"/>
${rosettes}<g transform="translate(0,-2)">${petals}</g>`);
}
function frame3(){ // lithograph 1860: Gothic-revival tinted bands, gilt, quatrefoil bosses, crocketed finial
  let dots=''; for(let a=0;a<360;a+=10){ const [x,y]=pt(67,87,a); dots+=`<circle cx="${f(x)}" cy="${f(y)}" r="1.6" fill="${P.paper_light}"/>`; }
  const quat=(x,y)=>`<g transform="translate(${x},${y})"><path d="M0,-9 C6,-14 14,-8 9,0 C14,8 6,14 0,9 C-6,14 -14,8 -9,0 C-14,-8 -6,-14 0,-9Z" fill="${P.gilt}" stroke="${I}" stroke-width="1.3"/><circle r="3.6" fill="${P.madder}" stroke="${I}" stroke-width="1"/></g>`;
  const [ex,ey]=pt(67,87,0),[wx,wy]=pt(67,87,180),[sx,sy]=pt(67,87,90);
  const fin=`<path d="M80,3 L86,13 L83,13 L88,22 L73,22 L77,13 L74,13 Z" fill="${P.gilt}" stroke="${I}" stroke-width="1.3"/><path d="M80,3 V22" stroke="${I}" stroke-width=".7"/><circle cx="80" cy="3" r="2" fill="${P.madder}" stroke="${I}" stroke-width="1"/>
<path d="M72,22 C60,18 62,8 56,10 M88,22 C100,18 98,8 104,10" fill="none" stroke="${I}" stroke-width="1.2"/><path d="M56,10 l-4,3 M104,10 l4,3" stroke="${I}" stroke-width="1.2"/>`;
  return svg(160,200,`<path d="${ell(80,100,77,97)} ${ell(80,100,OPEN.rx,OPEN.ry)}" fill-rule="evenodd" fill="${P.madder}"/>
<path d="${ell(80,100,77,97)} ${ell(80,100,72,92)}" fill-rule="evenodd" fill="${P.gilt}"/>
<path d="${ell(80,100,62.5,82.5)} ${ell(80,100,OPEN.rx,OPEN.ry)}" fill-rule="evenodd" fill="${P.gilt}"/>
${dots}
<path d="${ell(80,100,77,97)}" fill="none" stroke="${I}" stroke-width="2"/>
<path d="${ell(80,100,72,92)}" fill="none" stroke="${I}" stroke-width="1.1"/>
<path d="${ell(80,100,62.5,82.5)}" fill="none" stroke="${I}" stroke-width="1.1"/>
<path d="${ell(80,100,OPEN.rx,OPEN.ry)}" fill="none" stroke="${I}" stroke-width="1.8"/>
${quat(ex,ey)}${quat(wx,wy)}${quat(sx,sy+1)}${fin}`);
}
function frame4(){ // chromolithograph 1900: bold colour blocks, dot-screen, ribbon
  let dots=''; for(let r=0;r<3;r++){ for(let a=0;a<360;a+=(r%2?4:4)){ const rr=r; const [x,y]=pt(69.5+rr*2.3-2.3,89.5+rr*2.3-2.3,a+(r%2)*2); dots+=`<circle cx="${f(x)}" cy="${f(y)}" r="${[0.7,1.0,1.35][r]}" fill="${P.paper_light}"/>`; } }
  let ros=''; for(const a of [45,135,225,315]){ const [x,y]=pt(66,86,a); ros+=`<circle cx="${f(x)}" cy="${f(y)}" r="5.5" fill="${P.gamboge}" stroke="${I}" stroke-width="1.3"/><circle cx="${f(x)}" cy="${f(y)}" r="2" fill="${P.madder}"/>`; }
  return svg(160,200,`<path d="${ell(80,100,78,98)} ${ell(80,100,OPEN.rx,OPEN.ry)}" fill-rule="evenodd" fill="${P.prussian}"/>
<path d="${ell(80,100,68,88)} ${ell(80,100,63,83)}" fill-rule="evenodd" fill="${P.paper_light}"/>
<path d="${ell(80,100,63,83)} ${ell(80,100,OPEN.rx,OPEN.ry)}" fill-rule="evenodd" fill="${P.gilt}"/>
${dots}
<path d="${ell(80,100,78,98)}" fill="none" stroke="${I}" stroke-width="2.4"/>
<path d="${ell(80,100,68,88)}" fill="none" stroke="${I}" stroke-width="1.2"/>
<path d="${ell(80,100,63,83)}" fill="none" stroke="${I}" stroke-width="1.2"/>
<path d="${ell(80,100,OPEN.rx,OPEN.ry)}" fill="none" stroke="${I}" stroke-width="2"/>
${ros}
<g><path d="M40,180 Q60,172 80,176 Q100,172 120,180 L124,190 Q100,184 80,187 Q60,184 36,190Z" fill="${P.madder}" stroke="${I}" stroke-width="1.6"/><path d="M52,178 Q80,172 108,178 M50,187 Q80,181 110,187" stroke="${P.gilt}" stroke-width="1.2" fill="none"/></g>`);
}

// ---- family-tree node frames 120x60 ----
function node(kind){
  const rr=(x,y,w,h,r)=>`M${x+r},${y} H${x+w-r} A${r},${r} 0 0 1 ${x+w},${y+r} V${y+h-r} A${r},${r} 0 0 1 ${x+w-r},${y+h} H${x+r} A${r},${r} 0 0 1 ${x},${y+h-r} V${y+r} A${r},${r} 0 0 1 ${x+r},${y} Z`;
  const cut=(x,y,w,h,c)=>`M${x+c},${y} H${x+w-c} L${x+w},${y+c} V${y+h-c} L${x+w-c},${y+h} H${x+c} L${x},${y+h-c} V${y+c} Z`;
  if(kind==='member') return svg(120,60,`<path d="${rr(2,2,116,56,5)}" fill="${P.paper_light}" stroke="${I}" stroke-width="1.8"/><path d="${rr(6,6,108,48,3)}" fill="none" stroke="${P.paper_edge}" stroke-width="1"/>`);
  if(kind==='head') return svg(120,60,`<path d="${rr(2,2,116,56,5)}" fill="${P.paper_light}" stroke="${I}" stroke-width="1.8"/><path d="${rr(5,5,110,50,3)}" fill="none" stroke="${P.gilt}" stroke-width="3"/><path d="${rr(8,8,104,44,2)}" fill="none" stroke="${I}" stroke-width=".8"/><path d="M60,0 l4,5 h-8z" fill="${P.gilt}" stroke="${I}" stroke-width="1"/>`);
  if(kind==='deceased') return svg(120,60,`<path d="${rr(2,2,116,56,3)}" fill="${P.paper_deep}" stroke="${I}" stroke-width="1.6"/><path d="${rr(2,2,116,56,3)} ${rr(7,7,106,46,1)}" fill-rule="evenodd" fill="${P.soot}" stroke="none"/><path d="${rr(7,7,106,46,1)}" fill="none" stroke="${I}" stroke-width="1"/><path d="M110,12 v10 M107,15 h6" stroke="${P.paper_light}" stroke-width="1.4" fill="none"/>`);
  if(kind==='married_in') return svg(120,60,`<path d="${cut(2,2,116,56,9)}" fill="${P.paper_light}" stroke="${I}" stroke-width="1.8"/><path d="${cut(6,6,108,48,6)}" fill="none" stroke="${P.paper_edge}" stroke-width="1" stroke-dasharray="4 2.5"/>`);
}
// ---- connector tiles 16x16 ----
function conn(name,d,opt={}){ const w=opt.w||1.8, c=opt.c||I, da=opt.dash?` stroke-dasharray="${opt.dash}"`:'';
  write(`${OUT}/frames/tree/conn_${name}.svg`,svg(opt.W||16,16,`<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}"${da}/>`)); }
function buildConnectors(){
  conn('v','M8,0 V16'); conn('h','M0,8 H16'); conn('elbow_dr','M16,8 H8 V16'); conn('elbow_dl','M0,8 H8 V16');
  conn('tee_down','M0,8 H16 M8,8 V16'); conn('tee_up','M0,8 H16 M8,8 V0');
  conn('v_adopted','M8,0 V16',{dash:'4 3',c:S}); conn('h_adopted','M0,8 H16',{dash:'4 3',c:S});
  conn('spouse_h','M0,6.2 H16 M0,9.8 H16',{w:1.3});
  write(`${OUT}/frames/tree/conn_spouse_knot.svg`,svg(32,16,`<path d="M0,6.2 H8 M24,6.2 H32 M0,9.8 H8 M24,9.8 H32" stroke="${I}" stroke-width="1.3" fill="none"/><circle cx="13" cy="8" r="5" fill="none" stroke="${P.gilt}" stroke-width="2.2"/><circle cx="19" cy="8" r="5" fill="none" stroke="${P.gilt}" stroke-width="2.2"/><circle cx="13" cy="8" r="5" fill="none" stroke="${I}" stroke-width=".7"/><circle cx="19" cy="8" r="5" fill="none" stroke="${I}" stroke-width=".7"/>`));
  write(`${OUT}/frames/tree/conn_spouse_divorced.svg`,svg(32,16,`<path d="M0,6.2 H12 M20,6.2 H32 M0,9.8 H12 M20,9.8 H32" stroke="${I}" stroke-width="1.3" fill="none"/><path d="M13,3 L19,13 M17,3 L23,13" stroke="${P.vermilion}" stroke-width="0" fill="none"/><path d="M12,3 L20,13" stroke="${P.vermilion}" stroke-width="1.8"/>`));
}
function build(){
  [['copperplate_1770',frame1],['steel_1830',frame2],['litho_1860',frame3],['chromo_1900',frame4]].forEach(([n,fn])=>write(`${OUT}/frames/portrait_oval_${n}.svg`,fn()));
  ['member','head','deceased','married_in'].forEach(k=>write(`${OUT}/frames/tree/node_${k}.svg`,node(k)));
  buildConnectors();
}
module.exports={build,ell};
if(require.main===module) build();
