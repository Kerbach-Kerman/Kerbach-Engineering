// Writes the manufacturer entry (AGENT) and its two logos: node agency.js GameData/KerbachEngineering [preview.png]
// Needs Playwright with Chromium. Lettering: Racing Sans One and Michroma (SIL Open Font License), in this folder.
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');

const NAME = 'Kerbach Engineering';
const WHITE = '#f4f1ea', NAVY = '#12305c';

const CFG = `// The manufacturer entry and logo shown under Filter by Manufacturer in the part catalog.
// name and title must match "manufacturer" in every part's .cfg. Written by agency.js.
AGENT
{
	name = ${NAME}
	title = ${NAME}
	description = Builders of historic aircraft engines and guns, at real size, weight and thrust.
	logoURL = KerbachEngineering/Agencies/kerbach
	logoScaledURL = KerbachEngineering/Agencies/kerbach_scaled
}
`;

// The K is one shape: its upper arm sweeps up into a wing with stepped feather tips. The cuts between feathers are background color.
const K_STEM = 'M94 120H173L147 268', K_LEG = 'L352 447H257L161 302L135 447H37Z';

const large = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 640">
<rect width="1024" height="640" fill="${NAVY}"/>
<g transform="translate(6 32)">
<path fill="${WHITE}" d="${K_STEM}C220 196 290 112 420 96C610 74 800 92 972 44C940 88 880 110 800 114L868 120C830 146 770 156 690 156L752 163C710 188 650 196 572 195L626 203C560 226 440 214 350 222C310 226 268 256 240 280${K_LEG}"/>
<path fill="${NAVY}" d="M416 134C540 118 680 122 804 113L880 111L868 121C690 137 540 130 416 134ZM392 171C500 155 600 162 694 155L766 153L752 164C610 178 500 168 392 171ZM362 206C440 190 510 199 576 196L640 199L626 204C520 214 440 204 362 206Z"/>
<text x="372" y="446" font-size="318" font-family="Racing" fill="${WHITE}" textLength="548" lengthAdjust="spacingAndGlyphs">ERBACH</text>
<rect x="84" y="497" width="330" height="10" fill="${WHITE}"/>
<text x="440" y="522" font-size="46" font-family="Michroma" fill="${WHITE}" textLength="470">ENGINEERING</text>
</g></svg>`;

// Winged K alone, for the second flag and the catalog button: with a shorter wing of fewer, thicker feathers.
const small = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 640">
<rect width="1024" height="640" fill="${NAVY}"/>
<path fill="${WHITE}" d="M235 90H375L340 322C440 200 520 110 640 92C750 76 860 84 980 40C950 110 890 156 790 166L870 178C830 232 760 250 670 254L740 268C690 320 600 306 540 316C510 322 490 336 470 350L640 570H480L345 392L318 570H165Z"/>
<path fill="${NAVY}" d="M600 200C680 172 740 174 794 165L890 160L870 180C750 206 690 200 600 200ZM530 278C590 254 640 262 674 253L760 250L740 270C650 290 590 280 530 278Z"/>
</svg>`;

// The catalog button must be a bare shape on a transparent background, with real holes between the feathers.
// With a filled background KSP shows a solid rectangle.
const icon = small.replace('viewBox="0 0 1024 640"', 'viewBox="135 32 874 546"')
  .replace(/<rect .*?\/>/, '<mask id="cut" maskUnits="userSpaceOnUse" x="0" y="0" width="1024" height="640"><rect width="1024" height="640" fill="#fff"/><path fill="#000" d="' + small.match(/<path fill="#12305c" d="(.*?)"/)[1] + '"/></mask>')
  .replace(/<path fill="#12305c".*?\/>/, '')
  .replace('<path fill="#f4f1ea"', '<path mask="url(#cut)" fill="#ffffff"');

(async () => {
  const out = path.join(process.argv[2], 'Agencies'), preview = process.argv[3];
  const face = (name, file) => `@font-face{font-family:${name};src:url(data:font/ttf;base64,${fs.readFileSync(path.join(__dirname, file)).toString('base64')})}`;
  const css = `<style>${face('Racing', 'RacingSansOne-Regular.ttf')}${face('Michroma', 'Michroma-Regular.ttf')}body{margin:0}svg{display:block}</style>`;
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
  // Two flags to pick for a save or a mission: the full logo and the winged K alone, centered. KSP lists each file separately.
  fs.mkdirSync(path.join(process.argv[2], 'Flags'), { recursive: true });
  fs.copyFileSync(path.join(out, 'kerbach.png'), path.join(process.argv[2], 'Flags', 'kerbach.png'));
  await shot(small.replace('viewBox="0 0 1024 640"', 'viewBox="60 -15 1024 640"').replace('<rect ', '<rect x="60" y="-15" '), 256, 160, path.join(process.argv[2], 'Flags', 'kerbach_k.png'));
  await shot(icon, 64, 40, path.join(out, 'kerbach_scaled.png'));
  // The parts tab made by plugin/catalog needs a square picture: the same K, centered.
  await shot(icon.replace('viewBox="135 32 874 546"', 'viewBox="120 -147 904 904"'), 64, 64, path.join(out, 'kerbach_tab.png'));
  // The five era buttons (plugin/catalog): the time in white lettering on nothing, 64 x 64.
  for (const [name, text] of [['ww1', 'WWI'], ['interwar', "'30s"], ['ww2early', "'39"], ['ww2late', "'43"], ['postwar', "'50s"]])
    await shot(`<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64"><text transform="translate(0 50) scale(1 1.45)" x="32" y="0" text-anchor="middle" font-family="Racing" font-size="34" textLength="58" lengthAdjust="spacingAndGlyphs" fill="#ffffff">${text}</text></svg>`, 64, 64, path.join(out, `era_${name}.png`));
  fs.writeFileSync(path.join(out, 'Agents.cfg'), CFG);
  if (preview) {
    const img = f => 'data:image/png;base64,' + fs.readFileSync(path.join(out, f)).toString('base64');
    await shot(`<div style="background:#777b7f;padding:20px;display:flex;gap:24px"><div style="width:640px">${large}</div>
      <div style="width:256px">${small}<br><img src="${img('kerbach.png')}"><br><br><img src="${img('kerbach_scaled.png')}"> &nbsp; <img src="${img('kerbach_scaled.png')}" width="32" height="32"></div></div>`, 960, 440, preview, 2);
  }
  await browser.close();
})();
