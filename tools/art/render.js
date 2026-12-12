// Rasterise SVGs to PNG with the pre-installed Chromium (Playwright).
// Usage: node tools/art/render.js <out_dir> <size_px> <file.svg>...
//   Writes <out_dir>/<name>.png at size_px wide (height keeps the SVG aspect ratio).
// Usage: node tools/art/render.js --sheet <out.png> <page.html> [width]
//   Screenshots a full HTML page (contact sheets / previews) at deviceScaleFactor 2.
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');

(async () => {
  const args = process.argv.slice(2);
  const browser = await chromium.launch();
  if (args[0] === '--sheet') {
    const [, out, html, width] = args;
    const page = await browser.newPage({ viewport: { width: Number(width || 1600), height: 900 }, deviceScaleFactor: 2 });
    await page.goto('file://' + path.resolve(html));
    await page.waitForTimeout(300);
    await page.screenshot({ path: out, fullPage: true });
  } else {
    const [outDir, sizeStr, ...files] = args;
    const size = Number(sizeStr);
    fs.mkdirSync(outDir, { recursive: true });
    const page = await browser.newPage({ deviceScaleFactor: 1 });
    for (const f of files) {
      const svg = fs.readFileSync(f, 'utf8');
      const vb = /viewBox="([\d.\s-]+)"/.exec(svg);
      const [, , w, h] = vb ? vb[1].trim().split(/\s+/).map(Number) : [0, 0, 1, 1];
      const H = Math.round(size * h / w);
      await page.setViewportSize({ width: size, height: H });
      const b64 = Buffer.from(svg).toString('base64');
      await page.setContent(`<html><body style="margin:0;background:transparent"><img style="display:block;width:${size}px;height:${H}px" src="data:image/svg+xml;base64,${b64}"></body></html>`);
      await page.waitForTimeout(30);
      const out = path.join(outDir, path.basename(f).replace(/\.svg$/, '.png'));
      await page.screenshot({ path: out, omitBackground: true, clip: { x: 0, y: 0, width: size, height: H } });
    }
  }
  await browser.close();
})();
