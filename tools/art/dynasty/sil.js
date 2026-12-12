const {P,f,svg,smooth,write}=require('./lib');
const {ell}=require('./frames');
const OUT=__dirname+'/..';
const I=P.ink;
const frameSvg=(id,inner)=>svg(160,200,`<path d="${ell(80,100,60,80)}" fill="${P.paper_light}"/>
<g clip-path="url(#${id})">${inner}</g>
<path d="${ell(80,100,57.5,77.5)}" fill="none" stroke="${P.gilt}" stroke-width=".9"/>
<path d="${ell(80,100,60,80)}" fill="none" stroke="${I}" stroke-width="1.4"/>`,`<clipPath id="${id}"><path d="${ell(80,100,60,80)}"/></clipPath>`);
const fill=`fill="${I}" stroke="${I}" stroke-width="1.2"`;
const hl=(d,w=.8)=>`<path d="${d}" stroke="${P.paper_edge}" stroke-width="${w}" fill="none"/>`;
const sm=(pts,close=true)=>smooth(pts)+(close?'Z':'');

// male profile (facing left) from hairline down to throat; dy shifts
function maleFace(dy=0){ return [[60,50],[57,62],[56,70],[57,74],[49,84],[55,87],[54,91],[56,94],[54,97],[57,101],[54,107],[58,113],[68,115]].map(p=>[p[0],p[1]+dy]); }
function femFace(dy=0){ return [[61,62],[58,72],[57,77],[58,80],[52,89],[57,91],[56,95],[57,97],[56,100],[58,103],[56,108],[60,113],[70,115]].map(p=>[p[0],p[1]+dy]); }
const L=(pts)=>pts.map(p=>`L${f(p[0])},${f(p[1])}`).join('');

function man1770(){
  const face=maleFace();
  // head with powdered hair, queue and ribbon
  const head=`M${face[0]} `+ // start hairline
   smooth(face.slice(0,8)).replace(/^M[^C]*/,'')+smooth(face.slice(7,13)).replace(/^M[^C]*/,'')+
   `C74,118 88,118 98,112 C104,106 108,96 108,84 C110,66 104,46 88,38 C74,32 62,40 60,50 Z`;
  const queue=`M100,100 C108,108 118,122 124,142 L116,144 L110,128 C104,118 98,112 96,104Z`;
  const neck=`M68,108 L100,104 L104,150 L64,150 Z`;
  const body=`M10,200 L14,176 C20,156 42,146 66,142 L98,138 C124,142 140,154 148,178 L152,200 Z`;
  return frameSvg('m70',`<path d="${body}" ${fill}/><path d="${neck}" ${fill}/><path d="${queue}" ${fill}/><path d="${head}" ${fill}/>
<path d="M98,108 C106,100 112,92 108,84" fill="none" stroke="${I}" stroke-width="0"/>
${hl('M64,46 C74,38 90,40 100,52 M68,50 C78,44 90,46 98,58 M72,58 C82,52 94,56 100,68')}
<path d="M100,92 C94,90 90,96 92,102 C96,106 102,102 100,92Z M98,96 C96,96 95,99 97,101" fill="none" stroke="${P.paper_edge}" stroke-width=".9"/>
<path d="M110,132 L120,128 M112,138 L122,134" stroke="${P.gilt}" stroke-width="1.6" fill="none"/>
${hl('M72,140 C70,152 74,160 72,170 M80,142 C80,156 84,162 82,172')}
<path d="M66,138 C70,146 78,150 90,148" fill="none" stroke="${P.paper_light}" stroke-width="2.2"/>`);
}
function woman1770(){
  const face=femFace();
  const head=`M${face[0]} ${smooth(face.slice(0,8)).replace(/^M[^C]*/,'')}${smooth(face.slice(7,13)).replace(/^M[^C]*/,'')} C74,118 86,118 94,112 C102,104 108,96 110,84 C118,76 120,56 112,40 C106,24 84,16 72,28 C62,38 60,52 61,62 Z`;
  const curl=`<circle cx="104" cy="108" r="6.5" ${fill}/><path d="M100,112 C98,124 96,128 100,134 C106,128 108,120 106,112Z" ${fill}/>`;
  const neck=`M70,108 L96,104 L96,146 L66,146 Z`;
  const body=`M8,200 L12,178 C18,160 40,150 64,146 L96,144 C122,148 142,158 150,180 L154,200 Z`;
  return frameSvg('w70',`<path d="${body}" ${fill}/><path d="${neck}" ${fill}/>${curl}<path d="${head}" ${fill}/>
<path d="M86,26 C98,20 108,28 110,38" fill="none" stroke="${P.madder}" stroke-width="3.2"/>
${hl('M66,50 C72,36 86,28 98,32 M64,58 C70,44 86,36 104,44 M68,66 C78,52 94,52 108,60 M92,28 C96,34 100,40 104,50')}
<path d="M68,128 C76,134 88,134 96,128" fill="none" stroke="${P.paper_light}" stroke-width="2.4"/>
<path d="M30,172 C50,160 70,158 80,164 C90,158 112,160 132,172" fill="none" stroke="${P.paper_edge}" stroke-width="1"/>
<path d="M44,182 C62,168 74,168 80,172 C86,168 98,168 118,182" fill="none" stroke="${P.paper_edge}" stroke-width=".8"/>`);
}
function man1850(){
  const dy=16, face=maleFace(dy);
  const head=`M${face[0]} ${smooth(face.slice(0,8)).replace(/^M[^C]*/,'')}${smooth(face.slice(7,13)).replace(/^M[^C]*/,'')} C74,134 88,134 98,128 C104,120 108,108 108,96 C108,80 100,66 84,64 C72,62 62,64 60,66 Z`;
  const whisk=`M98,88 C90,92 84,100 80,112 C78,120 72,126 68,128 L82,130 C94,122 102,110 102,92Z`;
  const hat=`M64,68 L66,42 C66,36 68,33 72,32 L102,32 C106,33 108,36 108,42 L108,68 Z`;
  const brim=`M52,70 C54,66 58,65 64,66 L110,66 C118,64 124,64 126,68 C124,73 118,73 110,72 L62,72 C56,74 52,74 52,70Z`;
  const neck=`M70,124 L104,120 L106,166 L66,166 Z`;
  const body=`M6,200 L12,184 C20,168 42,160 66,156 L100,152 C128,156 144,168 152,186 L156,200 Z`;
  return frameSvg('m85',`<path d="${body}" ${fill}/><path d="${neck}" ${fill}/><path d="${head}" ${fill}/><path d="${whisk}" ${fill}/><path d="${hat}" ${fill}/><path d="${brim}" ${fill}/>
<path d="M66,62 L108,62" stroke="${P.paper_edge}" stroke-width="2.4"/>
<path d="M72,38 C71,46 70,54 70,60 M78,36 C78,44 77,52 77,60" stroke="${P.paper_edge}" stroke-width=".9" fill="none"/>
<path d="M66,160 L80,184 L96,156" fill="none" stroke="${P.paper_light}" stroke-width="2.2"/><path d="M84,166 L84,174 M80,168 L88,168" stroke="${P.paper_edge}" stroke-width="1.6"/>
<path d="M70,136 C72,148 74,156 78,160" stroke="${P.paper_light}" stroke-width="2.4" fill="none"/>
<path d="M86,98 C82,106 80,116 76,122 M90,96 C88,104 86,114 82,122" stroke="${P.paper_edge}" stroke-width=".8" fill="none"/>`);
}
function woman1850(){
  const dy=4, face=femFace(dy);
  const head=`M${face[0]} ${smooth(face.slice(0,8)).replace(/^M[^C]*/,'')}${smooth(face.slice(7,13)).replace(/^M[^C]*/,'')} C74,122 86,122 94,116 C102,110 108,100 108,88 C110,70 104,52 90,46 C76,40 62,46 60,58 Z`;
  const bun=`<circle cx="106" cy="104" r="12" ${fill}/><path d="M100,112 C98,124 106,130 114,126 C112,116 110,112 108,108Z" ${fill}/>`;
  const ringl=`<circle cx="92" cy="96" r="4.6" ${fill}/><circle cx="90" cy="105" r="4.6" ${fill}/><circle cx="91" cy="114" r="4.2" ${fill}/>`;
  const neck=`M70,114 L98,110 L98,150 L68,150 Z`;
  const body=`M10,200 L22,184 C32,168 48,158 68,152 L100,148 C122,152 136,164 144,184 L152,200 Z`;
  return frameSvg('w85',`<path d="${body}" ${fill}/><path d="${neck}" ${fill}/>${bun}<path d="${head}" ${fill}/>${ringl}
${hl('M64,56 C72,46 88,44 98,54 M62,64 C70,52 88,50 100,62 M66,72 C74,60 90,60 102,70')}
<path d="M110,100 C106,96 102,100 104,106 M108,106 C112,110 112,116 108,120" fill="none" stroke="${P.paper_edge}" stroke-width=".9"/>
<path d="M64,156 C72,166 84,170 96,160 M60,162 C70,176 90,180 104,166" fill="none" stroke="${P.paper_light}" stroke-width="2.2"/>
<path d="M82,146 C82,150 82,154 82,158" stroke="${P.paper_edge}" stroke-width="1.2" fill="none"/><circle cx="82" cy="164" r="2.2" fill="${P.gilt}"/>`);
}
function build(){
  write(`${OUT}/frames/silhouette_man_1770.svg`,man1770());
  write(`${OUT}/frames/silhouette_woman_1770.svg`,woman1770());
  write(`${OUT}/frames/silhouette_man_1850.svg`,man1850());
  write(`${OUT}/frames/silhouette_woman_1850.svg`,woman1850());
}
module.exports={build}; if(require.main===module) build();
