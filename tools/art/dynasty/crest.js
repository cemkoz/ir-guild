const {P,f,svg,hatch,smooth,write}=require('./lib');
const OUT=__dirname+'/..';
const F='#FF00FF'; // sentinel fill, replaced by tincture hex
const I=P.ink, S=P.ink_soft;
const st=(w=1.6,fill=F)=>`fill="${fill}" stroke="${I}" stroke-width="${w}"`;

const SHIELDS={
  heater:'M8,8 H88 V52 C88,80 70,98 48,106 C26,98 8,80 8,52 Z',
  english:'M10,8 H86 V66 A38,38 0 0 1 10,66 Z',
  lozenge:'M48,6 L88,56 L48,106 L8,56 Z'
};
const TINCT={gules:P.madder,azure:P.prussian,vert:P.sap_green,sable:P.soot,or:P.gilt,argent:P.paper_light};
const DIV={
  plain:[], per_pale:[['M48,-4 H100 V116 H48 Z',1]], per_fess:[['M-4,56 H100 V116 H-4 Z',1]],
  per_bend:[['M-4,-4 H100 V116 Z',1]],
  quarterly:[['M48,-4 H100 V56 H48 Z',1],['M-4,56 H48 V116 H-4 Z',1]],
  chevron:[['M-4,52 L48,24 L100,52 V68 L48,40 L-4,68 Z',1]],
  chief:[['M-4,-4 H100 V30 H-4 Z',1]]
};
// charge anchor/scale per division: [x,y,scale] (charge box is 48 wide, centred)
const ANCH={plain:[48,54,1.25],per_pale:[48,54,1.15],per_fess:[48,54,1.15],per_bend:[48,54,1.15],quarterly:[48,56,0.95],chevron:[48,81,0.66],chief:[48,69,1.0]};
const ANCH_LOZ={plain:[48,56,1.05],per_pale:[48,56,0.95],per_fess:[48,56,0.95],per_bend:[48,56,0.95],quarterly:[48,56,0.8],chevron:[48,84,0.62],chief:[48,72,0.8]};

// ---------- charges (48x48 box centred on 0,0; sentinel fill) ----------
function gearPath(n,ro,ri){ let d=''; const step=2*Math.PI/n;
  for(let i=0;i<n;i++){ const a=i*step;
    const pts=[[ri,a-step*0.30],[ro,a-step*0.17],[ro,a+step*0.17],[ri,a+step*0.30]];
    pts.forEach((p,j)=>{ const x=Math.cos(p[1])*p[0], y=Math.sin(p[1])*p[0]; d+=(i===0&&j===0?'M':'L')+f(x)+','+f(y); }); }
  return d+'Z'; }
function starPath(n,ro,ri,rot=-Math.PI/2){ let d=''; for(let i=0;i<n*2;i++){ const r=i%2?ri:ro, a=rot+i*Math.PI/n; d+=(i?'L':'M')+f(Math.cos(a)*r)+','+f(Math.sin(a)*r);} return d+'Z'; }
function ring(d,w=2.8){ return `<path d="${d}" fill="none" stroke="${I}" stroke-width="${w+2.4}"/><path d="${d}" fill="none" stroke="${F}" stroke-width="${w}"/>`; }

const CHARGES={
beehive:`<path d="M-17,19 C-19,2 -13,-17 0,-19 C13,-17 19,2 17,19 Z" ${st()}/>
<path d="M-17.6,10 Q0,14 17.6,10 M-16,1 Q0,5 16,1 M-13.5,-8 Q0,-4 13.5,-8 M-9,-15 Q0,-12 9,-15" fill="none" stroke="${I}" stroke-width="1"/>
<path d="M8,-14 C13,-8 16,0 16.6,14 L17,19 H10 C12,6 11,-4 8,-14Z" fill="${S}" stroke="none" opacity="0"/>
<path d="M11,-10 L14,-3 M12.5,4 L14.5,10" stroke="${S}" stroke-width=".8" fill="none"/>
<circle cx="0" cy="-21" r="2.6" ${st(1.3)}/>
<path d="M-5.5,19 V11 A5.5,5.5 0 0 1 5.5,11 V19 Z" fill="${I}" stroke="${I}" stroke-width="1"/>
<rect x="-21" y="19" width="42" height="3.6" rx="1" ${st(1.4,P.paper_light)}/>
<g stroke="${I}" stroke-width=".9"><ellipse cx="-21" cy="-9" rx="2.8" ry="1.9" fill="${P.gamboge}"/><ellipse cx="21.5" cy="-3" rx="2.8" ry="1.9" fill="${P.gamboge}"/></g>
<path d="M-22,-13 Q-20,-15 -18.5,-12 M20,-7 Q22,-9 23.5,-6" fill="none" stroke="${I}" stroke-width=".8"/>`,
anchor:`${ring('M0,-12 V19')}${ring('M-9,-10 H9',2.6)}${ring('M-17,7 C-15,17 -7,21 0,21 C7,21 15,17 17,7',2.6)}
<circle cx="0" cy="-17" r="4.2" fill="none" stroke="${I}" stroke-width="4.6"/><circle cx="0" cy="-17" r="4.2" fill="none" stroke="${F}" stroke-width="2.2"/>
<path d="M-21,3 L-17,8.5 L-12.5,4 Z M21,3 L17,8.5 L12.5,4 Z" ${st(1.3)}/>
<path d="M-2,-12 V18" stroke="${P.paper_light}" stroke-width=".7" opacity="0"/>`,
wheatsheaf:`<path d="M-7,20 C-14,11 -18,1 -18,-7 L-11,-5 L-9,-15 L-3,-8 L0,-21 L3,-8 L9,-15 L11,-5 L18,-7 C18,1 14,11 7,20 Z" ${st()}/>
<path d="M-6,19 L-11,-2 M-3,19 L-5,-6 M0,19 V-10 M3,19 L5,-6 M6,19 L11,-2" stroke="${I}" stroke-width=".9" fill="none"/>
<g fill="${P.gamboge}" stroke="${I}" stroke-width=".9"><ellipse cx="0" cy="-17" rx="2.4" ry="5"/><ellipse cx="-8.8" cy="-12" rx="2.3" ry="4.4" transform="rotate(-18 -8.8 -12)"/><ellipse cx="8.8" cy="-12" rx="2.3" ry="4.4" transform="rotate(18 8.8 -12)"/><ellipse cx="-16" cy="-5" rx="2.2" ry="4" transform="rotate(-38 -16 -5)"/><ellipse cx="16" cy="-5" rx="2.2" ry="4" transform="rotate(38 16 -5)"/></g>
<path d="M-12,5 Q0,9.5 12,5 V10.5 Q0,15 -12,10.5 Z" fill="${S}" stroke="${I}" stroke-width="1.2"/>`,
cog:`<path d="${gearPath(10,21,15.5)}" fill-rule="evenodd" ${st()}/>
<circle r="10.5" fill="none" stroke="${I}" stroke-width="1"/><circle r="5.2" fill="${P.paper}" stroke="${I}" stroke-width="1.5"/>
<path d="M-4,-3 L4,-3 M-4,0 H4 M-4,3 H4" stroke="${S}" stroke-width=".6" opacity="0"/>
<path d="M-9,5 L-5,9 M-6,8 L-2,12 M-12,2 L-8,6" stroke="${S}" stroke-width=".8" fill="none" transform="rotate(180) translate(0,0)" opacity="0"/>
<path d="M8,7 L12,11 M5,10 L10,15 M10,3 L14,7" stroke="${S}" stroke-width=".9" fill="none"/>`,
shuttle:`<g transform="rotate(-28)"><path d="M-23,0 C-15,-8 15,-8 23,0 C15,8 -15,8 -23,0 Z" ${st()}/>
<path d="M-22,0 H-17 M17,0 H22" stroke="${I}" stroke-width="2.2"/>
<rect x="-10" y="-3.8" width="20" height="7.6" rx="3.8" fill="${P.paper_light}" stroke="${I}" stroke-width="1.3"/>
<path d="M-6,-3.6 V3.6 M-3,-3.8 V3.8 M0,-3.9 V3.9 M3,-3.8 V3.8 M6,-3.6 V3.6" stroke="${S}" stroke-width=".8"/>
<path d="M-14,4.2 Q0,7.4 14,4.2" fill="none" stroke="${S}" stroke-width=".8"/>
<path d="M23,0 C30,3 32,9 26,13" fill="none" stroke="${I}" stroke-width="1" transform="scale(.7) translate(2,-6)" opacity="0"/>
</g>`,
anvil:`<path d="M-23,-5 C-17,-5 -13,-11 -8,-11 H20 V-4 H13.5 C12,2 10,5 8,6.5 L10.5,12 H17 V19 H-15 V12 H-8.5 L-6,6.5 C-9,4 -11,0 -12.5,-2 C-17,-2 -20.5,-3 -23,-5 Z" ${st()}/>
<path d="M-8,-8.5 H18" stroke="${P.paper_light}" stroke-width="1" fill="none"/>
<path d="M-7,15.5 H15 M-3,9 L-1,6 M8,10 L10,6.5 M12,-3 L9,3" stroke="${S}" stroke-width=".9" fill="none"/>
<rect x="11" y="-9" width="3.5" height="3.2" fill="${P.paper}" stroke="${I}" stroke-width=".9"/>
<path d="M10,13.5 H16 M5,17 H16" stroke="${S}" stroke-width=".8"/>`,
ship:`<path d="M-24,5 C-22,15 -14,20 -5,20 H12 C19,20 23,14 25,5 Z" ${st()}/>
<path d="M-22,9 H23 M-18,14 H19" stroke="${S}" stroke-width=".9" fill="none"/>
<path d="M-9,5 V-22 M9,5 V-19" stroke="${I}" stroke-width="1.6"/>
<path d="M-17,-17 Q-9,-13 -1,-17 V-1 Q-9,3 -17,-1 Z" ${st(1.3,P.paper_light)}/>
<path d="M1,-14 Q9,-10 17,-14 V1 Q9,5 1,1 Z" ${st(1.3,P.paper_light)}/>
<path d="M-13,-9 Q-9,-8 -5,-9 M5,-6 Q9,-5 13,-6" stroke="${S}" stroke-width=".8" fill="none"/>
<path d="M9,-19 L18,-17 L9,-14.5" ${st(1,P.vermilion)}/>
<path d="M-24,5 L-30,-1 M-30,-1 L-9,-8" stroke="${I}" stroke-width="1.2" fill="none" opacity="0"/>
<path d="M-24,22 Q-18,19.5 -12,22 T0,22 T12,22 T24,22" fill="none" stroke="${P.prussian}" stroke-width="1.3"/>`,
key:`<path d="M0,-6 V19" stroke="${I}" stroke-width="5.8" fill="none"/><path d="M0,-6 V19" stroke="${F}" stroke-width="3.2" fill="none"/>
<path d="M0,10 H8 V14 H0 M0,15.5 H6.5 V19 H0" ${st(1.4)}/>
<circle cx="0" cy="-14.5" r="8.8" ${st()}/><circle cx="0" cy="-14.5" r="3.6" fill="${P.paper}" stroke="${I}" stroke-width="1.4"/>
<path d="M-7,-5 H7" stroke="${I}" stroke-width="2.6"/>
<path d="M4,-20 L7,-14 M2,-8 L6,-9" stroke="${S}" stroke-width=".8" fill="none" opacity="0"/>
<path d="M5,-18 Q8,-14 6,-9" stroke="${S}" stroke-width=".9" fill="none"/>`,
tower:`<path d="M-14,20 V-10 H14 V20 Z" ${st()}/>
<path d="M-17,-9 V-19 H-12 V-15 H-8 V-19 H-3 V-15 H3 V-19 H8 V-15 H12 V-19 H17 V-9 Z" ${st()}/>
<path d="M-5,20 V8 A5,5 0 0 1 5,8 V20 Z" fill="${I}" stroke="${I}" stroke-width="1"/>
<path d="M-9,-3 V-8 M9,-3 V-8" stroke="${I}" stroke-width="2.4"/>
<path d="M-14,-5 H14 M-14,4 H14 M-14,12 H14" stroke="${S}" stroke-width=".6" opacity="0"/>
<path d="M8,-6 L14,-9 M5,0 L14,-5 M5,6 L14,1 M10,12 L14,9 M10,17 L14,14 M-12,-8 H-14 M14,-12 L12,-12" stroke="${S}" stroke-width=".9" fill="none"/>
<path d="M0,-20 V-26 L7,-24 L0,-22" stroke="${I}" stroke-width="1" fill="${P.vermilion}" opacity="0"/>`,
star:`<path d="${starPath(6,22,8)}" ${st()}/>
<path d="M0,0 L0,-22 M0,0 L19,-11 M0,0 L19,11 M0,0 L0,22 M0,0 L-19,11 M0,0 L-19,-11" stroke="${I}" stroke-width=".9"/>
<path d="M2,3 L7,11 M5,2 L10,10" stroke="${S}" stroke-width=".8" opacity="0"/>`,
house_mark:`<g>${ring('M-4,19 V-16 M-12,-5 L4,-18 M-12,-5 H12 M4,8 L14,19 M-4,19 H-12',3)}
<path d="M-4,19 V-16 M-12,-5 H12" stroke="${I}" stroke-width="0" fill="none"/>
<path d="M-4,-8 L-12,-5" stroke="none"/></g>`
};
// A proper merchant's mark: staff, figure-4 head, cross-bar and tail flourish
CHARGES.house_mark=`${ring('M0,20 V-17')}${ring('M0,-17 L-12,0 H11',3)}${ring('M0,9 L9,20 M0,9 L-9,20',3)}
<circle cx="0" cy="-20" r="2.2" ${st(1.2)}/><path d="M-14,-9 Q-14,-17 -8,-19" stroke="${S}" stroke-width=".9" fill="none" opacity="0"/>`;
const CHARGE_IDS=['beehive','anchor','wheatsheaf','cog','shuttle','anvil','ship','lion','stag','key','tower','star','house_mark'];


function bumps(cx,cy,r,n,br){ let d=''; for(let i=0;i<n;i++){ const a0=i*2*Math.PI/n,a1=(i+1)*2*Math.PI/n;
  const x0=cx+Math.cos(a0)*r,y0=cy+Math.sin(a0)*r,x1=cx+Math.cos(a1)*r,y1=cy+Math.sin(a1)*r;
  d+=(i?'':`M${f(x0)},${f(y0)}`)+`A${br},${br} 0 0 1 ${f(x1)},${f(y1)}`; } return d+'Z'; }
CHARGES.lion=`${ring('M-9,9 V20',3.6)}${ring('M11,9 V20',3.6)}${ring('M16,8 L18,20',3.6)}
${ring('M-10,4 L-17,-1 L-22,-1',3.4)}
<path d="M-12,-8 C-4,-11 8,-11 16,-8 C21,-5 20,4 16,9 C8,12 -4,12 -12,9 C-15,4 -15,-4 -12,-8 Z" ${st()}/>
${ring('M19,-3 C28,-5 30,-15 25,-21 C22,-24 18,-22 20,-18',2.2)}
<path d="${bumps(19.5,-19,3.6,6,2.1)}" ${st(1.1)}/>
<path d="${bumps(-14,-13,10.5,9,4.1)}" ${st(1.4)}/>
<path d="M-15,-19 C-20,-21 -26,-19 -27,-14 L-28,-10.5 C-27,-8 -23,-8 -21,-9 C-18,-8 -14,-10 -14,-13 Z" ${st(1.4)}/>
<circle cx="-22" cy="-15" r="1.1" fill="${I}"/><path d="M-28,-12.5 H-25 M-27,-10 Q-24,-9.5 -22,-10.5" stroke="${I}" stroke-width=".9" fill="none"/>
<path d="M-12,-17 Q-9,-14 -10,-10 M-8,-15 Q-5,-12 -6,-8 M-15,-6 Q-12,-3 -11,0" stroke="${I}" stroke-width=".8" fill="none"/>
<path d="M2,-4 L6,4 M6,-5 L10,3 M10,-5 L14,2 M-2,-2 L1,4" stroke="${S}" stroke-width=".8" fill="none"/>`;
CHARGES.stag=`<path d="M-16,-21 C-15,-27 -11,-30 -6,-31 M-15,-25 L-20,-29 M-13,-27 L-14,-33 M-9,-29.5 L-7,-35" stroke="${I}" stroke-width="3.6" fill="none"/>
<path d="M-16,-21 C-15,-27 -11,-30 -6,-31 M-15,-25 L-20,-29 M-13,-27 L-14,-33 M-9,-29.5 L-7,-35" stroke="${F}" stroke-width="1.4" fill="none"/>
${ring('M-8,9 V21',2.6)}${ring('M-3,10 V21',2.6)}${ring('M10,9 L11,21',2.6)}${ring('M14,6 L17,21',2.6)}
<path d="M-12,-2 C-5,-6 8,-6 15,-3 C18,1 17,6 13,9 C6,11 -3,11 -9,10 C-13,6 -14,1 -12,-2 Z" ${st()}/>
<path d="M-12,-1 C-12,-8 -13,-13 -14,-17 L-8,-17 C-7,-12 -6,-6 -5,-3 Z" ${st()}/>
<path d="M-14,-19 C-17,-21 -21,-19 -24,-14 L-23,-11.5 C-21,-12 -19,-13 -17,-14 L-14,-17 Z" ${st(1.4)}/>
<path d="M-13,-19 L-10,-23" stroke="${I}" stroke-width="2.2"/>
<circle cx="-19" cy="-16.5" r=".9" fill="${I}"/><circle cx="-23.6" cy="-12.4" r="1.1" fill="${I}"/>
<path d="M15,-3 L19,-6 L18,0 Z" ${st(1.1)}/>
<path d="M2,-3 L6,3 M6,-4 L10,2 M10,-4 L14,1" stroke="${S}" stroke-width=".8" fill="none"/>
<g fill="${P.paper_light}" stroke="none"><circle cx="-2" cy="2" r=".9"/><circle cx="3" cy="5" r=".9"/><circle cx="-6" cy="5" r=".9"/></g>`;
for(const k in CHARGES) CHARGES[k]=CHARGES[k].split('\n').filter(l=>!/opacity="0"/.test(l)).join('\n');
const chargeSvg=(id,fill)=>CHARGES[id].split(F).join(fill);

// ---------- mantling (144x144 canvas; shield sits at translate(24,16)) ----------
function mantlingSide(c1,c2){
  const leaf=(x,y,rot,sc,c)=>`<g transform="translate(${x},${y}) rotate(${rot}) scale(${sc})"><path d="M0,0 C-9,-7 -11,-22 0,-36 C11,-22 9,-7 0,0 Z" fill="${c}" stroke="${I}" stroke-width="${f(1.5/sc)}"/><path d="M0,-3 V-30 M0,-12 L-5,-18 M0,-12 L5,-18 M0,-21 L-4,-26 M0,-21 L4,-26" stroke="${I}" stroke-width="${f(.8/sc)}" fill="none"/><path d="M4,-8 L7,-14 M5,-16 L6,-20" stroke="${S}" stroke-width="${f(.7/sc)}" fill="none"/></g>`;
  return leaf(26,56,-172,1.0,c2)+leaf(26,44,-152,1.2,c1)+leaf(27,34,-128,1.15,c2)+leaf(28,26,-100,1.0,c1)+leaf(28,24,-66,0.8,c2);
}
const mantling=(c1,c2)=>`<g transform="translate(8,0)">${mantlingSide(c1,c2)}</g><g transform="translate(144,0) scale(-1,1) translate(8,0)">${mantlingSide(c1,c2)}</g>`;

function shiftPath(d,dx,dy){ // absolute commands only
  return d.replace(/([MLHVCAZ])([^MLHVCAZ]*)/g,(m,c,a)=>{ const n=a.trim().split(/[\s,]+/).filter(x=>x!=='').map(Number);
    if(c==='Z')return 'Z'; if(c==='H')return 'H'+f(n[0]+dx); if(c==='V')return 'V'+f(n[0]+dy);
    if(c==='A')return `A${n[0]},${n[1]} ${n[2]} ${n[3]} ${n[4]} ${f(n[5]+dx)},${f(n[6]+dy)}`;
    let o=[];for(let i=0;i<n.length;i+=2)o.push(f(n[i]+dx)+','+f(n[i+1]+dy)); return c+o.join(' '); }); }
// ---------- composer ----------
function compose(spec,opt={}){
  const mant=opt.mantling!==false, id=opt.id||'c';
  const sh=SHIELDS[spec.shield||'heater'], t=spec.tinctures||['argent'];
  const c0=TINCT[t[0]], c1=TINCT[t[1]||t[0]];
  const div=spec.division||'plain';
  const lozenge=spec.shield==='lozenge';
  const [ax,ay,as]=(lozenge?ANCH_LOZ:ANCH)[div];
  const chg=spec.charge, ct=TINCT[spec.charge_tincture||'or'];
  const defs=`<clipPath id="${id}s"><path d="${sh}"/></clipPath>
<clipPath id="${id}e"><path d="${sh} M${-7+0},${-7+0}${sh.replace(/M[^A-Z]*/,'')}" clip-rule="evenodd"/></clipPath>`;
  // shade band: inside shield, outside the shield shifted up-left by 6
  const shiftD=`<path id="${id}p" d="${sh}"/>`;
  let regions=DIV[div].map(r=>`<path d="${r[0]}" fill="${c1}" stroke="${I}" stroke-width="1.4"/>`).join('');
  const body=`${mant?`<g>${mantling(c0,P.paper_light)}</g>`:''}
<g transform="translate(${mant?24:0},${mant?16:0})">
<g clip-path="url(#${id}s)"><rect x="-4" y="-4" width="104" height="120" fill="${c0}"/>${regions}</g>
${chg?`<g transform="translate(${ax},${ay}) scale(${as})">${chargeSvg(chg,ct)}</g>`:''}
<g clip-path="url(#${id}s)"><g clip-path="url(#${id}h)"><path d="${hatch(-4,-4,110,124,3.2,1)}" stroke="${S}" stroke-width=".7" fill="none"/></g></g>
<path d="${sh}" fill="none" stroke="${I}" stroke-width="2.4"/>
<path d="${sh}" fill="none" stroke="${P.gilt}" stroke-width=".8" transform="translate(48,56) scale(.93) translate(-48,-56)"/>
</g>`;
  const defs2=defs.replace(/<clipPath id="[^"]*e">[\s\S]*<\/clipPath>/,'')+
   `<clipPath id="${id}h"><path d="M-10,-10 H110 V130 H-10 Z ${sh}" clip-rule="evenodd" transform="translate(0,0)"/></clipPath>`;
  // hatch band: area outside shield shifted (-7,-7): build as evenodd of big rect & shifted shield
  const defs3=`<clipPath id="${id}s"><path d="${sh}"/></clipPath>
<clipPath id="${id}h"><path clip-rule="evenodd" d="M-10,-10 H110 V130 H-10 Z ${shiftPath(sh,-6,-6)}"/></clipPath>`;
  const w=mant?144:96,h=mant?144:112;
  return svg(w,h,body.replace(/clip-path="url\(#[^)]*h\)"/,`clip-path="url(#${id}h)"`),defs3);
}

function build(){
  // shields
  for(const [k,d] of Object.entries(SHIELDS)){
    write(`${OUT}/crest/shields/shield_${k}.svg`,svg(96,112,`<path d="${d}" fill="${P.paper_light}" stroke="${I}" stroke-width="2.4"/>`));
  }
  // division masks (black = second tincture region; clip with shield; paint tincture[1])
  for(const [k,rs] of Object.entries(DIV)){
    write(`${OUT}/crest/divisions/division_${k}.svg`,svg(96,112,rs.map(r=>`<path d="${r[0]}" fill="#000000" stroke="none"/>`).join('')||`<!-- plain: no second region -->`));
  }
  // charges
  for(const c of CHARGE_IDS){
    write(`${OUT}/crest/charges/charge_${c}.svg`,svg(64,64,`<g transform="translate(32,32)">${CHARGES[c]}</g>`).replace(/#FF00FF/g,'#FF00FF'));
    write(`${OUT}/crest/charges/_or/charge_${c}.svg`,svg(64,64,`<g transform="translate(32,32)">${chargeSvg(c,P.gilt)}</g>`));
  }
  write(`${OUT}/crest/mantling/mantling_pair.svg`,svg(144,144,mantling(P.madder,P.paper_light)));
  const ex=[
   {name:'crest_ex1_cog_pale',spec:{shield:'heater',division:'per_pale',tinctures:['azure','argent'],charge:'cog',charge_tincture:'sable'}},
   {name:'crest_ex2_beehive',spec:{shield:'english',division:'plain',tinctures:['gules'],charge:'beehive',charge_tincture:'or'}},
   {name:'crest_ex3_widow_sheaf',spec:{shield:'lozenge',division:'per_fess',tinctures:['vert','argent'],charge:'wheatsheaf',charge_tincture:'or'}},
   {name:'crest_ex4_ship_chief',spec:{shield:'heater',division:'chief',tinctures:['argent','azure'],charge:'ship',charge_tincture:'sable'}},
   {name:'crest_ex5_anchor_chevron',spec:{shield:'english',division:'chevron',tinctures:['vert','or'],charge:'anchor',charge_tincture:'argent'}},
   {name:'crest_ex6_house_mark',spec:{shield:'english',division:'plain',tinctures:['argent'],charge:'house_mark',charge_tincture:'gules'}},
   {name:'crest_ex7_lion_quarterly',spec:{shield:'heater',division:'quarterly',tinctures:['argent','gules'],charge:'lion',charge_tincture:'or'}},
   {name:'crest_ex8_stag_bend',spec:{shield:'heater',division:'per_bend',tinctures:['sable','or'],charge:'stag',charge_tincture:'argent'}}
  ];
  ex.forEach((e,i)=>{ write(`${OUT}/crest/examples/${e.name}.svg`,compose(e.spec,{id:'x'+i})); });
  write(`${OUT}/crest/examples/examples.json`,JSON.stringify(ex.map(e=>Object.assign({id:e.name},e.spec)),null,2)+'\n');
}
module.exports={compose,build,CHARGE_IDS,TINCT,SHIELDS,DIV};
if(require.main===module) build();
