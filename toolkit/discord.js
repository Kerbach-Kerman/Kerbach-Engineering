// Pictures for the Discord server: node discord.js OUT_FOLDER   (needs Playwright with Chromium)
// The invite window covers the middle of the invite background, so only nose and tail need to show there.
// Icon 1024x1024 (Discord cuts it to a circle or rounded square), banner and invite background 1920x1080, event cover 1600x640.
// The banner keeps its top quarter plain because Discord writes the server name there.
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
const WHITE = '#f4f1ea', NAVY = '#12305c', out = process.argv[2];

// The K of agency.js for a square: same stem and leg, but the wing is shortened and swept up so that the K can be larger inside a circle.
const SHORT = 0.66, UP = 0.34, X0 = 340;
const bend = d => d.replace(/(-?[\d.]+) (-?[\d.]+)/g, (_, x, y) => { x = +x; y = +y; return `${(X0 + (x - X0) * SHORT).toFixed(1)} ${(y - (x - X0) * SHORT * UP).toFixed(1)}`; });
const WING = bend('C440 200 520 110 640 92C750 76 860 84 980 40C950 110 890 156 790 166L870 178C830 232 760 250 670 254L740 268C690 320 600 306 540 316C510 322 490 336 470 350');
const CUTS = bend('M585 206C680 170 740 172 794 163L892 158L870 181C750 210 690 206 585 206ZM512 285C590 254 640 262 674 251L762 248L740 271C650 296 590 287 512 285Z');
const K = `<path fill="${WHITE}" d="M235 90H375L340 322${WING}L620 570H466L345 392L318 570H165Z"/><path fill="${NAVY}" d="${CUTS}"/>`;

// Full logo, copied from agency.js without its background: the holes between the feathers are real.
const src = fs.readFileSync(path.join(__dirname, 'agency.js'), 'utf8');
const stem = src.match(/K_STEM = '(.*?)'/)[1], leg = src.match(/K_LEG = '(.*?)'/)[1];
const wing = src.match(/\$\{K_STEM\}(.*?)\$\{K_LEG\}/)[1], cuts = src.match(/<path fill="\$\{NAVY\}" d="(M416.*?)"/)[1];
const logo = (x, y, w) => `<svg style="position:absolute;left:${x}px;top:${y}px" width="${w}" height="${w * 490 / 950}" viewBox="30 38 950 490">
<mask id="c" maskUnits="userSpaceOnUse" x="0" y="0" width="1024" height="640"><rect width="1024" height="640" fill="#fff"/><path fill="#000" d="${cuts}"/></mask>
<path mask="url(#c)" fill="${WHITE}" d="${stem}${wing}${leg}"/><text x="372" y="446" font-size="318" font-family="Racing" fill="${WHITE}" textLength="548" lengthAdjust="spacingAndGlyphs">ERBACH</text>
<rect x="84" y="497" width="330" height="10" fill="${WHITE}"/><text x="440" y="522" font-size="46" font-family="Michroma" fill="${WHITE}" textLength="470">ENGINEERING</text></svg>`;

const b64 = f => fs.readFileSync(path.join(__dirname, f)).toString('base64');
const PLANE = 'data:image/jpeg;base64,' + b64('../docs/showcase/banner.jpg');
// The front page's aircraft render: its sky is a plain vertical gradient, so it can go on past the picture's edges.
const scene = (w, h, x, y, s, extra) => `<div style="position:relative;overflow:hidden;width:${w}px;height:${h}px">
<canvas data-x="${x}" data-y="${y}" data-s="${s}" ${extra ? 'data-shade="1"' : ''} width="${w}" height="${h}" style="position:absolute;left:0;top:0"></canvas>${extra}</div>`;

(async () => {
  fs.mkdirSync(out, { recursive: true });
  const face = (n, f) => `@font-face{font-family:${n};src:url(data:font/ttf;base64,${b64(f)})}`;
  const css = `<style>${face('Racing', 'RacingSansOne-Regular.ttf')}${face('Michroma', 'Michroma-Regular.ttf')}body{margin:0}svg{display:block}</style>`;
  const browser = await chromium.launch();
  async function shot(html, width, height, file) {
    const page = await browser.newPage({ viewport: { width, height } });
    await page.setContent(css + html);
    await page.evaluate(async src => {
      await document.fonts.ready;
      const c = document.querySelector('canvas'); if (!c) return;
      const img = new Image(); img.src = src; await img.decode();
      const g = c.getContext('2d'), x = +c.dataset.x, y = +c.dataset.y, s = +c.dataset.s, W = 1158, X = 640, H = img.height;
      g.imageSmoothingQuality = 'high';
      // Sky: the outermost pixels of the render go on past its edges, so no seam shows.
      // soft(): a row averaged down to 24 pixels, or its noise would be drawn out into streaks.
      const soft = row => { const n = new OffscreenCanvas(24, 1), q = n.getContext('2d'); q.imageSmoothingQuality = 'high'; q.drawImage(img, 0, row, img.width, 4, 0, 0, 24, 1); return n; };
      const w = W * s, h = H * s, R = c.width - x - w, B = c.height - y - h, cols = [[X, 1, 0, x + 1], [X, W, x, w], [X + W - 1, 1, x + w - 1, R + 1]];
      for (const [sx, sw, dx, dw] of cols) if (dw > 0) {
        if (y > 0) g.drawImage(soft(0), sx * 24 / img.width, 0, sw * 24 / img.width, 1, dx, 0, dw, y + 1);
        if (B > 0) g.drawImage(soft(H - 4), sx * 24 / img.width, 0, sw * 24 / img.width, 1, dx, y + h - 1, dw, B + 1);
        g.drawImage(img, sx, 0, sw, H, dx, y, dw, h);
      }
      // Navy from the left, so that the white logo stands out.
      if (c.dataset.shade) {
        const f = g.createLinearGradient(0, 0, c.width * 0.5, 0);
        f.addColorStop(0, 'rgba(18,48,92,.88)'); f.addColorStop(0.6, 'rgba(18,48,92,.6)'); f.addColorStop(1, 'rgba(18,48,92,0)');
        g.fillStyle = f; g.fillRect(0, 0, c.width, c.height);
      }
    }, PLANE);
    await page.screenshot({ path: path.join(out, file) });
    await page.close();
  }
  await shot(`<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024"><rect width="1024" height="1024" fill="${NAVY}"/><g transform="translate(512 512) scale(0.98) translate(-463.5 -233.4)">${K}</g></svg>`, 1024, 1024, 'discord_icon.png');
  await shot(scene(1920, 1080, 700, 230, 1.06, logo(70, 690, 630)), 1920, 1080, 'discord_banner.png');
  await shot(scene(1920, 1080, 60, 30, 1.58, ''), 1920, 1080, 'discord_invite_background.png');
  await shot(scene(1600, 640, 655, 45, 0.82, logo(70, 190, 560)), 1600, 640, 'discord_event_cover.png');
  await browser.close();
})();
