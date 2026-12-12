// Shared helpers for the dynasty/era art generators (build-time only; output is hand-readable SVG).
const fs = require('fs'), path = require('path');
const P = {
  paper:'#EFE6D2', paper_light:'#F7F1E3', paper_deep:'#E2D5B8', paper_edge:'#C9B892',
  ink:'#2B2420', ink_soft:'#5A4E44', ink_faint:'#8C7E6E',
  prussian:'#2F4F6F', sea:'#B7C6C4', verdigris:'#4F8A7B', sap_green:'#6F7F3F', land:'#DCD0AC',
  ochre:'#C3913A', gamboge:'#D9A936', vermilion:'#B5432F', madder:'#8E2F3A', umber:'#7A5434',
  soot:'#4A4440', gilt:'#B08D3C'
};
const f = n => (Math.round(n*100)/100).toString();
const svg = (w,h,body,defs='') => `<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}" stroke-linejoin="round" stroke-linecap="round">\n${defs?`<defs>\n${defs}\n</defs>\n`:''}${body}\n</svg>\n`;
// diagonal hatching lines covering a box. dir=1: "/" ; dir=-1: "\"
function hatch(x,y,w,h,gap,dir=1){
  let d=''; const n=Math.ceil((w+h)/gap);
  for(let i=0;i<=n;i++){ const o=i*gap;
    if(dir===1) d+=`M${f(x+o)},${f(y)}L${f(x+o-h)},${f(y+h)}`; else d+=`M${f(x+w-o)},${f(y)}L${f(x+w-o+h)},${f(y+h)}`; }
  return d;
}
// Horizontal ruled lines
function rules(x,y,w,h,gap){ let d=''; for(let yy=y;yy<=y+h;yy+=gap) d+=`M${f(x)},${f(yy)}H${f(x+w)}`; return d; }
// Catmull-Rom through points -> cubic path (open). pts=[[x,y],...]
function smooth(pts,t=0.5,move=true){
  let d=move?`M${f(pts[0][0])},${f(pts[0][1])}`:'';
  for(let i=0;i<pts.length-1;i++){
    const p0=pts[Math.max(i-1,0)],p1=pts[i],p2=pts[i+1],p3=pts[Math.min(i+2,pts.length-1)];
    const c1=[p1[0]+(p2[0]-p0[0])*t/3*1, p1[1]+(p2[1]-p0[1])*t/3*1];
    const c2=[p2[0]-(p3[0]-p1[0])*t/3*1, p2[1]-(p3[1]-p1[1])*t/3*1];
    d+=`C${f(c1[0])},${f(c1[1])} ${f(c2[0])},${f(c2[1])} ${f(p2[0])},${f(p2[1])}`;
  }
  return d;
}
function write(file,content){ fs.mkdirSync(path.dirname(file),{recursive:true}); fs.writeFileSync(file,content); }
module.exports={P,f,svg,hatch,rules,smooth,write};
