// Writes the manufacturer entry (AGENT) and its two logos: node agency.js GameData/KerbachEngineering [preview.png]
// Needs Playwright with Chromium. Lettering: Holtwood One SC (SIL Open Font License), in this folder.
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');

const NAME = 'Kerbach Engineering', FOUNDED = '1903';
const CREAM = '#efe2c0', NAVY = '#1f2f45', OXBLOOD = '#6e1f1d', BRASS = '#c0913c', LIGHT = '#e6c478', DARK = '#5b3f17';
const INK = '#2b1c12', SKIN = '#8fb648', SHADE = '#6f9434', LEATHER = '#7b4a27', LEATHER2 = '#5a3318';

const CFG = `// The manufacturer entry and logo shown under Filter by Manufacturer in the part catalog.
// name and title must match "manufacturer" in every part's .cfg. Written by agency.js.
AGENT
{
	name = ${NAME}
	title = ${NAME}
	description = Founded in ${FOUNDED} by a kerbal with a pair of goggles, a fine moustache and no fear of heights. Builders of historic aircraft engines and guns, at real size, weight and thrust.
	logoURL = KerbachEngineering/Agencies/kerbach
	logoScaledURL = KerbachEngineering/Agencies/kerbach_scaled
}
`;

const text = (x, y, size, s, fill, extra = '') =>
  `<text x="${x}" y="${y}" font-size="${size}" fill="${fill}" text-anchor="middle" ${extra}>${s}</text>`;

// Plate with corners cut in, like an engraved label.
function plate(w, h, m, c, fill, stroke, sw) {
  return `<path d="M${m + c} ${m}H${w - m - c}A${c} ${c} 0 0 0 ${w - m} ${m + c}V${h - m - c}A${c} ${c} 0 0 0 ${w - m - c} ${h - m}H${m + c}A${c} ${c} 0 0 0 ${m} ${h - m - c}V${m + c}A${c} ${c} 0 0 0 ${m + c} ${m}Z" fill="${fill}" stroke="${stroke}" stroke-width="${sw}"/>`;
}

// Right wing: three rows of feathers, longest at the back. The left one is its mirror image.
function wing() {
  let s = '';
  for (const [n, len, y0, dy, h, fill] of [[6, 330, 214, 27, 34, BRASS], [5, 235, 210, 24, 30, LIGHT], [3, 150, 208, 24, 30, BRASS]])
    for (let i = n - 1; i >= 0; i--) {
      const L = len * (1 - i * 0.115), y = y0 + i * dy, x = 600, rise = 46 * (L / 330);
      s += `<path d="M${x} ${y}C${x + L * 0.4} ${y - 8} ${x + L * 0.75} ${y - rise * 0.6} ${x + L} ${y - rise}C${x + L * 0.97} ${y + h * 0.35} ${x + L * 0.6} ${y + h} ${x} ${y + h}Z" fill="${fill}" stroke="${DARK}" stroke-width="5" stroke-linejoin="round"/>`;
    }
  return s;
}

// The founder: leather flying cap, goggles pushed up, handlebar moustache, stiff collar and bow tie.
const founder = `
<path d="M400 440C410 372 450 352 512 352S614 372 624 440Z" fill="${INK}"/>
<path d="M462 350L512 402L562 350L556 420H468Z" fill="${CREAM}"/>
<path d="M512 392L468 372V414ZM512 392L556 372V414Z" fill="${OXBLOOD}" stroke="${INK}" stroke-width="4"/>
<path d="M418 262C414 180 452 146 512 146S610 180 606 262C606 336 566 372 512 372S418 336 418 262Z" fill="${SKIN}" stroke="${INK}" stroke-width="6"/>
<path d="M430 300C444 350 478 366 512 366S580 350 594 300C590 350 556 372 512 372S434 350 430 300Z" fill="${SHADE}"/>
<path d="M404 330C392 280 396 236 408 206C424 150 464 128 512 128S600 150 616 206C628 236 632 280 620 330C604 338 594 330 592 316C598 280 600 250 590 226C560 214 464 214 434 226C424 250 426 280 432 316C430 330 420 338 404 330Z" fill="${LEATHER}" stroke="${INK}" stroke-width="6" stroke-linejoin="round"/>
<path d="M512 130V214" stroke="${LEATHER2}" stroke-width="6"/>
<path d="M404 190C440 172 584 172 620 190" stroke="${INK}" stroke-width="16" fill="none"/>
${[466, 558].map(x => `<circle cx="${x}" cy="184" r="36" fill="${BRASS}" stroke="${INK}" stroke-width="6"/><circle cx="${x}" cy="184" r="23" fill="#a9c7c9" stroke="${INK}" stroke-width="4"/><path d="M${x - 13} 186A14 14 0 0 1 ${x + 2} 171" stroke="#fff" stroke-width="6" fill="none"/>`).join('')}
${[474, 550].map(x => `<circle cx="${x}" cy="264" r="31" fill="#fff" stroke="${INK}" stroke-width="5"/><circle cx="${x + (x < 512 ? 5 : -5)}" cy="266" r="11" fill="${INK}"/>`).join('')}
<path d="M512 306C492 296 466 304 450 318C438 328 424 324 422 308C408 330 424 350 450 346C478 344 498 336 512 322C526 336 546 344 574 346C600 350 616 330 602 308C600 324 586 328 574 318C558 304 532 296 512 306Z" fill="${INK}"/>
<path d="M494 346Q512 356 530 346" stroke="${INK}" stroke-width="6" fill="none" stroke-linecap="round"/>`;

const large = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 640">
<defs><radialGradient id="age" r=".75"><stop offset=".55" stop-color="${CREAM}"/><stop offset="1" stop-color="#d3b983"/></radialGradient></defs>
${plate(1024, 640, 6, 52, 'url(#age)', OXBLOOD, 12)}${plate(1024, 640, 26, 46, 'none', BRASS, 6)}
${wing()}<g transform="translate(1024 0) scale(-1 1)">${wing()}</g>
<circle cx="512" cy="262" r="176" fill="${BRASS}" stroke="${DARK}" stroke-width="5"/><circle cx="512" cy="262" r="156" fill="${NAVY}" stroke="${DARK}" stroke-width="5"/>
<clipPath id="in"><path d="M300 0H724V262H668A156 156 0 0 1 356 262H300Z"/></clipPath><g clip-path="url(#in)">${founder}</g>
${text(206, 116, 46, 'EST.', OXBLOOD)}${text(818, 116, 46, FOUNDED, OXBLOOD)}
<path d="M60 426L128 470L60 540H190V426ZM964 426L896 470L964 540H834V426Z" fill="#4b1312" stroke="${INK}" stroke-width="5" stroke-linejoin="round"/>
<path d="M120 404Q512 440 904 404V514Q512 550 120 514Z" fill="${OXBLOOD}" stroke="${INK}" stroke-width="6" stroke-linejoin="round"/>
<path id="arc" d="M120 494Q512 530 904 494" fill="none"/>
<text font-size="86" fill="${CREAM}" text-anchor="middle" letter-spacing="5"><textPath href="#arc" startOffset="50%">KERBACH</textPath></text>
${text(512, 596, 46, 'ENGINEERING', NAVY, 'letter-spacing="8"')}
</svg>`;

// Catalog button: letters over a wooden propeller, because the crest is unreadable at this size.
const small = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 160">
${plate(256, 160, 5, 18, OXBLOOD, BRASS, 10)}
${text(128, 99, 88, 'KE', CREAM)}
<path d="M128 125C104 108 60 108 34 122C60 138 104 138 128 125C152 142 196 142 222 128C196 112 152 112 128 125Z" fill="${LIGHT}"/>
<circle cx="128" cy="125" r="11" fill="${CREAM}" stroke="${OXBLOOD}" stroke-width="5"/>
</svg>`;

(async () => {
  const out = path.join(process.argv[2], 'Agencies'), preview = process.argv[3];
  const font = fs.readFileSync(path.join(__dirname, 'HoltwoodOneSC-Regular.ttf')).toString('base64');
  const css = `<style>@font-face{font-family:H;src:url(data:font/ttf;base64,${font})}body{margin:0}svg{display:block;font-family:H}</style>`;
  fs.mkdirSync(out, { recursive: true });
  const browser = await chromium.launch();
  async function shot(html, width, height, file, deviceScaleFactor = 1) {
    const page = await browser.newPage({ viewport: { width, height }, deviceScaleFactor });
    await page.setContent(css + html);
    await page.evaluate(() => document.fonts.ready);
    await page.screenshot({ path: file, omitBackground: true });
    await page.close();
  }
  await shot(large, 256, 160, path.join(out, 'kerbach.png'));
  // Same picture as a flag to pick for a save or a mission.
  fs.mkdirSync(path.join(process.argv[2], 'Flags'), { recursive: true });
  fs.copyFileSync(path.join(out, 'kerbach.png'), path.join(process.argv[2], 'Flags', 'kerbach.png'));
  await shot(small, 64, 40, path.join(out, 'kerbach_scaled.png'));
  fs.writeFileSync(path.join(out, 'Agents.cfg'), CFG);
  if (preview) {
    const img = f => 'data:image/png;base64,' + fs.readFileSync(path.join(out, f)).toString('base64');
    await shot(`<div style="background:#777b7f;padding:20px;display:flex;gap:24px"><div style="width:640px">${large}</div>
      <div style="width:256px">${small}<br><img src="${img('kerbach.png')}"><br><br><img src="${img('kerbach_scaled.png')}"> &nbsp; <img src="${img('kerbach_scaled.png')}" width="32" height="32"></div></div>`, 960, 440, preview, 2);
  }
  await browser.close();
})();
