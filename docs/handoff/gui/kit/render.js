// node render.js in.html out.png [width height]  -> screenshot at 1920x1080 (deviceScaleFactor 1)
const {chromium}=require('playwright');(async()=>{const [i,o,w,h]=process.argv.slice(2);
const b=await chromium.launch();const p=await b.newPage({viewport:{width:+(w||1920),height:+(h||1080)}});
await p.goto('file://'+require('path').resolve(i));await p.waitForTimeout(300);await p.screenshot({path:o});await b.close();})();
