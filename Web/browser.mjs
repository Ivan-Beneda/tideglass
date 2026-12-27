import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdir, writeFile } from 'node:fs/promises';
import { createRequire } from 'node:module';
const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const png = require('pngjs');
import { serve } from './serve.mjs';

const external = process.env.QA_BASE?.replace(/\/$/, '');
const capture = process.env.CAPTURE;
let browser;
test.after(async () => {
  await browser?.close();
});

// Regression samples from the centre of both captions. This catches text
// disappearing into the water when the boat, sky or sea colour changes.
// A sampled frame cannot certify accessibility or measure a reader's ability.
const inspectFooter = new Set([
  'garden-blue-phone',
  'garden-summer-phone',
  'mixed-tiny',
  'phone',
  'gate-phone',
  'landscape',
  'wide',
  'linked-hint',
  'keepers-sailing',
]);
function checkFooter(name, shot, small, scale) {
  const { width: w, height: h, data } = shot;
  const linear = (byte) => {
    const c = byte / 255;
    return c < 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4);
  };
  for (const side of [-1, 1]) {
    const cx = w / 2 + side * (small ? 112 : 142) * scale;
    const cy = h - 14 * scale;
    const light = [];
    for (let x = Math.ceil(cx - 22 * scale); x < cx + 22 * scale; x++) {
      for (let y = Math.ceil(cy - 5 * scale); y < cy + 5 * scale; y++) {
        const p = (y * w + x) * 4;
        light.push(0.2126 * linear(data[p]) + 0.7152 * linear(data[p + 1]) + 0.0722 * linear(data[p + 2]));
      }
    }
    light.sort((a, b) => a - b);
    const ratio =
      (light[Math.floor(light.length * 0.95)] + 0.05) / (light[Math.floor(light.length * 0.05)] + 0.05);
    assert.ok(ratio > 5, JSON.stringify({ name, side, ratio }));
  }
}

async function appearance(play, options = {}) {
  const server = external ? null : await serve();
  const url = external ? external + '/play/tideglass/' : 'http://127.0.0.1:' + server.address().port + '/';
  // One browser process, a clean temporary storage context for every case.
  let p;
  try {
    if (!browser?.isConnected()) {
      browser = await chromium.launch({
        channel: process.env.CHANNEL || undefined,
        args: ['--enable-unsafe-swiftshader'],
      });
    }
    const errors = [];
    const width = options.width || 1200;
    p = await browser.newPage({
      viewport: { width, height: options.height || 860 },
      hasTouch: !!options.touch,
      isMobile: !!options.touch,
      deviceScaleFactor: 1,
      reducedMotion: 'reduce',
    });
    p.setDefaultTimeout(75000);
    p.setDefaultNavigationTimeout(150000);
    p.on('dialog', async (d) => {
      errors.push(d.message().slice(0, 200));
      await d.dismiss();
    });
    p.on('pageerror', (err) => errors.push(err.message));
    p.on('console', (e) => {
      if (e.type() === 'error' || /exception|unsupported shader|failed to compile/i.test(e.text()))
        errors.push(e.text().slice(0, 180));
    });
    const canvas = p.locator('#islands');
    const frame = p.locator('#app');
    const key = async (code) => {
      await p.keyboard.down(code);
      await p.waitForTimeout(230);
      await p.keyboard.up(code);
      await p.waitForTimeout(340);
    };
    async function screenshot(name) {
      const bytes = await frame.screenshot({ animations: 'disabled' });
      if (name && capture) {
        await mkdir(capture, { recursive: true });
        await writeFile(capture + '/' + name + '.png', bytes, { flag: 'wx' });
      }
      const shot = png.PNG.sync.read(bytes);
      const w = shot.width,
        h = shot.height;
      const small = w < h * 1.14;
      const scale = Math.max(
        0.12,
        Math.min(w / (small ? 376 : 748), h / (small ? 550 : 516), Math.max(1, h / 665), 3.5),
      );
      const W = w / scale,
        H = h / scale;
      // A semantic announcement isn't evidence of a working shader. Check the
      // actual surface for blank, runaway magenta and featureless frames.
      let blank = 0,
        magenta = 0,
        count = 0;
      const colours = new Set();
      for (let i = 0; i < shot.data.length; i += 4 * 43) {
        const [r, g, b] = shot.data.subarray(i, i + 3);
        if (r + g + b < 28) blank++;
        if (r > 225 && b > 225 && g < 40) magenta++;
        colours.add((r >> 4) * 256 + (g >> 4) * 16 + (b >> 4));
        count++;
      }
      assert.ok(
        blank / count < 0.16 && magenta / count < 0.002 && colours.size > 60,
        JSON.stringify({ name, blank, magenta, count, colours: colours.size }),
      );
      if (inspectFooter.has(name)) checkFooter(name, shot, small, scale);
      const margin = small ? 9 : 15;
      const spot = (x, y) => tap(x * scale, y * scale);
      const chart = () => spot(W * 0.5, 43);
      const book = () => spot(W - margin - 32, margin + 32);
      const closeChart = () => spot(W - margin - 25, margin + 24);
      const tab = (k) => {
        const width = Math.min(W - 2 * margin - 54, small ? 515 : 868) / 4;
        const x = small ? margin : (W - 4 * width - 54) * 0.5;
        return spot(x + width * (k + 0.5), margin + 31);
      };
      const isle = (i) => {
        const columns = small ? 3 : 4,
          width = Math.min(W - 2 * margin, small ? 575 : 1092);
        const top = small ? 89 : 94,
          free = H - top - (small ? 64 : 74);
        const height = Math.min(small ? 652 : 528, free);
        return spot(
          (W - width) * 0.5 + (((i % columns) + 0.5) * width) / columns,
          top + (free - height) * 0.5 + ((Math.floor(i / columns) + 0.5) * height) / (12 / columns),
        );
      };
      const pageWidth = Math.min(W - 8, small ? 505 : 713);
      const pageHeight = Math.min(H - 7, 540);
      const entry = (x, y) =>
        spot((W - pageWidth) * 0.5 + x, (H - pageHeight) * 0.5 + (y * pageHeight) / 540);
      const closeBook = () => entry(pageWidth - 49, 49);
      const choice = (k) =>
        entry(31 + (k % 3) * ((pageWidth - 67) / 3 + 2) + (pageWidth - 67) / 6, 353 + Math.floor(k / 3) * 75);
      const journal = () => entry(pageWidth / 2, 280);
      const hint = () => spot(W / 2, H - 50);
      const action = Math.min(408, W * 0.94 - 107);
      const onward = () => spot(W / 2 - action * 0.17, H - 36);
      const film = () => spot(W / 2 + action * 0.337, H - 36);
      // Independent orthographic projection. Exercise the game’s world-side
      // ray picking rather than calling a scripting entry point.
      const channel = (n, x, y, top = false) => {
        const pitch = ((top ? 86 : 57) * Math.PI) / 180,
          yaw = ((top ? 0 : 17) * Math.PI) / 180;
        const k = n * 2.06 * 0.5;
        const extent = (top ? 1 : 1.056) * k + 0.336,
          width = (top ? 1.041 : 1.304) * k + 0.223;
        const head = small ? 92 : 87,
          foot = small ? 136 : 144;
        const half = Math.max(extent / Math.max(0.416, 1 - (head + foot) / H), (width * H) / W);
        const slack = 0.5 * H * (1 - extent / half);
        const lift = Math.max(0, foot - slack) - Math.max(0, head - slack);
        const dx = (x - (n - 1) * 0.5) * 2.06,
          dz = ((n - 1) * 0.5 - y) * 2.06;
        const unit = H / (2 * half);
        return spot(
          W / 2 + unit * (dx * Math.cos(yaw) + dz * Math.sin(yaw)),
          H / 2 -
            lift -
            unit * ((dz * Math.cos(yaw) - dx * Math.sin(yaw)) * Math.sin(pitch) + 0.06 * Math.cos(pitch)),
        );
      };
      return {
        w,
        h,
        scale,
        W,
        H,
        small,
        margin,
        spot,
        chart,
        book,
        tab,
        isle,
        entry,
        closeBook,
        closeChart,
        choice,
        journal,
        hint,
        onward,
        film,
        channel,
        pageWidth,
        pageHeight,
      };
    }
    const tap = async (x, y) => {
      if (options.touch) await p.touchscreen.tap(x, y);
      else {
        await p.mouse.move(x, y);
        await p.mouse.down();
        await p.waitForTimeout(160);
        await p.mouse.up();
        // Keep the release point stable until a WebGL frame has processed it.
        await p.waitForTimeout(300);
        await p.mouse.move(3, 3);
      }
      await p.waitForTimeout(400);
    };
    if (!options.fail) {
      const query = new URLSearchParams({ lang: options.lang || 'sk' });
      if (options.tide || options.mode) query.set('mode', options.mode || 'tide');
      if (options.bay) query.set('bay', options.bay);
      await p.goto(url + '?' + query);
      await p.locator('body[data-ready=true]').waitFor({ timeout: 150000 });
      await p.waitForTimeout(540);
      const s = await screenshot(options.name);
      assert.equal(await p.locator('html').getAttribute('lang'), options.lang || 'sk');
      assert.equal(await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), true);
      await canvas.focus();
      const status = async (target) => {
        try {
          await p.waitForFunction(
            (term) => document.querySelector('#tide-status')?.textContent?.includes(term),
            target,
            { timeout: 12500 },
          );
        } catch {
          await screenshot('status-failure-' + width + '-' + Date.now());
          assert.fail(
            JSON.stringify({ target, observed: await p.locator('#tide-status').textContent(), errors }),
          );
        }
      };
      await play({ p, s, key, tap, screenshot, status, url });
      assert.deepEqual(errors, []);
    } else await play({ p, url });
  } finally {
    await p?.context().close();
    server?.closeAllConnections();
    server?.close();
  }
}

test('Windows-size WebGL canvas, solution via keyboard, undo and chart', () =>
  appearance(
    async ({ p, s, key, status, screenshot }) => {
      assert.equal(s.small, false);
      await status('Palmový ostrov.');
      await key('h');
      await status('Otoč zvýraznený ostrov.');
      await screenshot('hint-wide');
      await key('Enter');
      await status('Ťahy 1.');
      await key('z');
      await status('Ťahy 0.');
      for (let i = 1; i <= 2; ++i) {
        await key('h');
        await key('Enter');
        await status('Ťahy ' + i + '.');
      }
      await status('Hotovo.');
      await screenshot('solved');
      await key('Enter');
      await status('Záliv citrónov.');
      await screenshot('second');
      await key('l');
      await status('Mapa.');
      await screenshot('chart-wide');
      await key('ArrowDown');
      await key('Enter');
      await status('Modrá kompa.');
      await screenshot('sail');
      await s.chart();
      await status('Mapa.');
      await key('Escape');
      await status('Ťahy 0.');
      await p.setViewportSize({ width: 840, height: 385 });
      await p.waitForTimeout(780);
      const narrow = await screenshot('landscape');
      assert.equal(narrow.small, false);
    },
    { name: 'wide' },
  ));

test('Phone layout and direct selection of the last island by touch', () =>
  appearance(
    async ({ p, s, status, screenshot }) => {
      assert.equal(s.small, true);
      await s.hint();
      await status('Turn the highlighted island.');
      await screenshot('hint-phone');
      await s.chart();
      await status('Chart.');
      await screenshot('chart-phone');
      await s.isle(11);
      await status('12. Tideglass.');
      await status('Turns 0.');
      await screenshot('archipelago');
      await s.chart();
      await status('Chart.');
      await screenshot('selected-phone');
      await s.closeChart();
      await status('Turns 0.');
      await p.setViewportSize({ width: 320, height: 680 });
      await p.waitForTimeout(890);
      assert.ok((await screenshot('tiny')).small);
    },
    { width: 390, touch: true, name: 'phone', lang: 'en' },
  ));

test('High tide, turning both linked islands, undo, switching voyages and keeping history', () =>
  appearance(
    async ({ s, key, status, screenshot }) => {
      await key('h');
      await status('Dvojica A.');
      await screenshot('linked-hint');
      await key('Enter');
      await status('Hotovo.');
      await screenshot('linked-win');
      await key('z');
      await status('Ťahy 0.');
      await key('e');
      await status('Dve plytčiny.');
      await key('h');
      await key('Enter');
      await status('Ťahy 1.');
      await key('t');
      await status('Strážcovia.');
      await key('t');
      await status('Záhrady.');
      await key('t');
      await status('Ostrovy.');
      await key('Enter');
      await status('Záliv citrónov.');
      await key('t');
      await status('Príliv.');
      await screenshot('linked-chart');
      await key('Enter');
      await status('Ťahy 1.');
      await key('h');
      await key('Enter');
      await status('Hotovo.');
      await key('Enter');
      await status('Piesočný cíp.');
      await screenshot('linked-third');
      assert.ok(s.w > s.h);
    },
    { tide: true, name: 'linked', width: 1440, height: 920 },
  ));

test('Touch voyage tab, pick first island and tap its right-hand partner', () =>
  appearance(
    async ({ s, status, screenshot }) => {
      await s.chart();
      await status('Chart.');
      await s.tab(1);
      await status('High tide.');
      await screenshot('linked-portrait');
      await s.isle(0);
      await status('Twins.');
      await status('Turns 0.');
      await screenshot('linked-phone');
      await s.channel(3, 2, 0);
      await status('Solved.');
      await screenshot('linked-phone-win');
    },
    { width: 390, height: 804, touch: true, lang: 'en' },
  ));
test('Keepers, separate streams, seals and a reversible playback board', () =>
  appearance(
    async ({ key, status, screenshot, p }) => {
      await status('Two lanterns');
      await status('Motion off');
      await key('ArrowRight');
      await status('B1.');
      await key('Enter');
      await status('Turns 1.');
      await key('ArrowDown');
      await key('ArrowDown');
      await status('B3.');
      await key('Enter');
      await status('Solved.');
      await status('Beacons 2/2');
      await screenshot('keepers-win');
      await key('j');
      await status('Ship’s log.');
      await status('Our post boat casts off');
      await status('Best 2.');
      await screenshot('gold-seal');
      await key('p');
      await status('Replay. 0 of 2. Paused.');
      await key('ArrowRight');
      await status('Replay. 1 of 2.');
      await screenshot('replay-step');
      await key('ArrowRight');
      await status('Replay. 2 of 2.');
      await key('ArrowLeft');
      await status('Replay. 1 of 2.');
      await key('Escape');
      await status('Ship’s log.');
      await key('Escape');
      await status('Solved.');
      await key('z');
      await status('Turns 1.');
      await key('r');
      await status('Press reset again');
      await key('r');
      await status('Turns 0.');
      await key('j');
      await status('Best 2.');
      await key('Escape');
      await key('f');
      await status('Dva lampáše');
      assert.equal(await p.locator('html').getAttribute('lang'), 'sk');
      assert.match(await p.locator('#controls').textContent(), /Ťukni/);
    },
    { name: 'keepers', mode: 'keepers', lang: 'en', width: 1280, height: 800 },
  ));

test('Touch gate, overhead rotation, mixed water, motion preference and film controls', () =>
  appearance(
    async ({ s, status, screenshot, p }) => {
      await status('Stavidlo');
      await status('Pohyb vypnutý');
      await status('Majáky 1/2');
      await s.book();
      await status('Lodný denník.');
      await s.journal();
      await status('Mirina pošta.');
      await screenshot('keeper-mail-phone');
      await s.closeBook();
      await status('Lodný denník.');
      await s.choice(1);
      await status('Pohľad zhora.');
      await screenshot('keepers-journal-phone');
      await s.closeBook();
      await status('Šípka musí smerovať');
      await screenshot('overhead-phone');
      // C1 appears aligned, but its arrow runs backwards.
      await s.channel(4, 2, 0, true);
      await status('Ťahy 1.');
      await s.channel(4, 2, 0, true);
      await status('Hotovo.');
      await status('Majáky 2/2');
      await screenshot('keepers-phone-win');
      await s.film();
      await status('Záznam. 0 z 2.');
      await s.spot(s.W / 2 + 111, s.H - 47);
      await status('Záznam. 1 z 2.');
      await s.spot(s.W - s.margin - 29, s.margin + 28);
      await status('Hotovo.');
      await s.onward();
      await status('Suchý dok.');
      await status('Oddeľ vodu');
      await screenshot('mixed-phone');
      await p.emulateMedia({ reducedMotion: 'no-preference' });
      await status('Pohyb zapnutý');
      await p.setViewportSize({ width: 320, height: 668 });
      await p.waitForTimeout(740);
      await screenshot('mixed-tiny');
    },
    { name: 'gate-phone', mode: 'keepers', bay: 4, touch: true, width: 390, height: 804 },
  ));

test('Chart selects the last Keepers puzzle by touch, then enters the guide in landscape', () =>
  appearance(
    async ({ s, key, status, screenshot, p }) => {
      await s.chart();
      await status('Chart.');
      await s.tab(2);
      await status('Keepers.');
      await screenshot('keeper-chart-phone');
      await s.isle(11);
      await status('Home waters.');
      await status('Beacons 0/2');
      await screenshot('keeper-final-phone');
      await key('c');
      await status('Overhead view.');
      await screenshot('keeper-final-close');
      await key('h');
      await status('B1.');
      await key('Enter');
      await status('Turns 1.');
      await p.setViewportSize({ width: 840, height: 385 });
      await p.waitForTimeout(850);
      await key('j');
      await status('Ship’s log.');
      await screenshot('keeper-landscape-log');
      await key('Escape');
      await key('l');
      await status('Chart.');
      await key('t');
      await status('Gardens.');
      await key('t');
      await status('Islands.');
      await key('Escape');
      await status('Keepers.');
      await status('Turns 1.');
    },
    { name: 'tiny-first', touch: true, lang: 'en', width: 320, height: 668 },
  ));

test('Touch mail wraps across chapters and takes the boat to the selected island', () =>
  appearance(
    async ({ s, status, screenshot }) => {
      const mail = async () => {
        await s.book();
        await status('Ship’s log.');
        await s.journal();
        await status('Mira’s mail.');
      };
      await mail();
      await status('The post boat.');
      await s.entry(55, 123);
      await status('Homeward.');
      await screenshot('homeward-mail-phone');
      await s.entry(s.pageWidth / 2, 199 + 87 * 2);
      await status('Home waters.');
      await status('Flow 2 of 36.');
      await mail();
      await status('Homeward.');
      await s.entry(s.pageWidth - 55, 123);
      await status('The post boat.');
      await s.entry(s.pageWidth / 2, 199 + 87);
      await status('Headwind.');
      await status('Turns 0.');
    },
    { touch: true, mode: 'keepers', lang: 'en', width: 375, height: 812 },
  ));

test('Post boat deliveries, chart progress after reload and sound settings', () =>
  appearance(
    async ({ key, p, status, screenshot }) => {
      await status('Two lanterns.');
      await key('m');
      await status('Sound on.');
      await key('h');
      await key('Enter');
      await status('Turns 1.');
      await key('h');
      await key('Enter');
      await status('Solved.');
      await key('a');
      await status('Mira’s mail.');
      await status('Delivered 1 of 12.');
      await screenshot('keeper-mail');
      await key('ArrowRight');
      await status('The sluice.');
      await key('ArrowDown');
      await status('Dry dock.');
      await key('Enter');
      await status('Keep sun and moon water separate.');
      await key('j');
      await status('Ship’s log.');
      await key('Escape');
      await key('m');
      await status('Sound off.');
      // A fresh start chooses the first uncompleted bay in this chart.
      await p.reload();
      await p.locator('body[data-ready=true]').waitFor();
      await status('Headwind.');
      await status('Turns 0.');
      await p.locator('#islands').focus();
      await key('q');
      await status('Two lanterns.');
      await key('j');
      await status('Best 2.');
      await key('a');
      await status('Delivered 1 of 12.');
    },
    { mode: 'keepers', lang: 'en', width: 1200, height: 750 },
  ));

test('Home waters, all 48 steps of the last Keepers course, then back to the earliest missing letter', () =>
  appearance(
    async ({ key, p, status, screenshot }) => {
      await status('Domov.');
      for (let i = 1; i <= 48; i++) {
        await key('h');
        await key('Enter');
        await status('Ťahy ' + i + '.');
        if (i === 42) {
          await p.mouse.click(15, 236);
          await screenshot('keepers-sailing');
        }
      }
      await status('Hotovo.');
      await status('Majáky 2/2');
      await screenshot('homecoming');
      await key('Enter');
      await status('Dva lampáše.');
    },
    { mode: 'keepers', lang: 'sk', bay: 12, width: 1440, height: 900 },
  ));

test('Gardens, suggested move, dry run, cancellation, hint reset, replay and saved flower', () =>
  appearance(
    async ({ p, key, status, screenshot }) => {
      await status('First petal.');
      await status('Flow 1 of 9.');
      await key('h');
      await status('Red flower.');
      await status('B2.');
      await key('h');
      await status('Preview. Flow after this turn 9 of 9.');
      await status('Turns 0.');
      await screenshot('garden-preview');
      await key('Escape');
      await status('H to preview.');
      await status('Flow 1 of 9. Turns 0.');
      await key('r');
      await status('Press reset again');
      await key('r');
      await status('Tap the red flower');
      await key('h');
      await key('h');
      await status('Preview.');
      await key('Enter');
      await status('Solved. Shore poppy.');
      await status('Turns 1.');
      await screenshot('garden-solved');
      await key('a');
      await status('Herbarium. Shore poppy.');
      await status('Drawings 1 of 12.');
      await screenshot('herbarium');
      await key('ArrowLeft');
      await status('Rills.');
      await status('Water this garden');
      await key('ArrowRight');
      await status('Shore poppy.');
      await key('Escape');
      await status('Ship’s log.');
      await key('Escape');
      await status('Solved.');
      await key('r');
      await status('Turns 0.');
      await p.reload();
      await p.locator('body[data-ready=true]').waitFor();
      await p.locator('#islands').focus();
      await status('First petal.');
      await status('Turns 0.');
      await key('p');
      await status('Replay. 0 of 1.');
      await key('ArrowRight');
      await status('Replay. 1 of 1.');
      await key('Escape');
      await status('Turns 0.');
      await key('a');
      await status('Herbarium. Shore poppy.');
      await key('ArrowRight');
      await key('Enter');
      await status('Two wheels.');
    },
    { name: 'garden-first', lang: 'en', mode: 'gardens', bay: 1, width: 1440, height: 900 },
  ));

test('Resume an unfinished board, undo history, language and all local options without URL overrides', () =>
  appearance(
    async ({ p, url, s, key, status, screenshot }) => {
      await status('Two wheels.');
      await s.channel(3, 1, 0);
      await status('Turns 1.');
      await key('g');
      await status('Large type.');
      await key('c');
      await status('Overhead view.');
      await key('v');
      await status('Motion on.');
      await key('m');
      await status('Sound on.');
      await key('f');
      await status('Dve kolesá.');
      await p.waitForTimeout(1400);
      await p.goto(url);
      await p.locator('body[data-ready=true]').waitFor();
      await p.locator('#islands').focus();
      await status('Záhrady. 02. Dve kolesá.');
      await status('Ťahy 1.');
      await status('Veľké písmo. Zvuk zapnutý. Pohyb zapnutý. Pohľad zhora.');
      assert.equal(await p.locator('html').getAttribute('lang'), 'sk');
      await screenshot('garden-resumed');
      await key('z');
      await status('Ťahy 0.');
      await key('j');
      await status('Lodný denník.');
      await screenshot('garden-settings');
      await key('Escape');
      await key('m');
      await status('Zvuk vypnutý.');
    },
    { mode: 'gardens', bay: 2, lang: 'en', width: 1200, height: 750 },
  ));

test('Narrow phone, preview by touch, large type, choose drawing, diagonal drive and return to water', () =>
  appearance(
    async ({ s, status, screenshot }) => {
      await s.chart();
      await status('Mapa.');
      await s.tab(3);
      await status('Záhrady.');
      await screenshot('garden-chart-phone');
      await s.isle(0);
      await status('Prvý lupeň.');
      await s.hint();
      await status('Červený kvet.');
      await s.hint();
      await status('Skúška. Voda po ťahu 9 z 9.');
      await screenshot('garden-preview-phone');
      await s.spot(s.W / 2, s.H - 116);
      await status('Hotovo. Pobrežný mak.');
      await s.book();
      await status('Lodný denník.');
      await s.choice(2);
      await status('Veľké písmo.');
      await screenshot('garden-settings-phone');
      await s.journal();
      await status('Herbár. Pobrežný mak.');
      await screenshot('herbarium-phone');
      await s.entry(34 + (2.5 * (s.pageWidth - 68)) / 4, 95 + 80 + 38);
      await status('Štyri rohy.');
      await s.entry(s.pageWidth / 2, 450);
      await status('Modrý kvet otočí kanály v rohoch.');
      await screenshot('garden-blue-phone');
      await s.channel(5, 1, 1);
      await status('Hotovo. Hviezdny kosatec.');
      await s.onward();
      await status('Dvor orchideí.');
      await screenshot('garden-summer-phone');
    },
    { width: 320, height: 668, touch: true },
  ));

test('Orchid court, five connected gears and two turn directions by mouse', () =>
  appearance(
    async ({ s, status, screenshot }) => {
      await status('Dvor orchideí.');
      let n = 0;
      for (const [x, y] of [
        [1, 1],
        [1, 1],
        [3, 1],
        [3, 1],
        [0, 2],
        [2, 3],
        [3, 4],
      ]) {
        await s.channel(5, x, y);
        await status('Ťahy ' + ++n + '.');
        if (n === 4) await screenshot('garden-orchid');
      }
      await status('Hotovo. Prístavná orchidea.');
      await screenshot('orchid-solved');
      await s.book();
      await status('Lodný denník.');
      await status('Rekord 7.');
      await s.journal();
      await status('Herbár. Prístavná orchidea.');
      await screenshot('orchid-sketch');
      await s.closeBook();
      await s.closeBook();
      await s.chart();
      await status('Mapa.');
      await screenshot('garden-atlas');
    },
    { mode: 'gardens', bay: 8, width: 1440, height: 900, name: 'courtyard' },
  ));

test('Tidal garden, all forty moves ending at a new specimen, undo and replay', () =>
  appearance(
    async ({ key, status, screenshot }) => {
      await status('Tidal garden.');
      for (let i = 1; i <= 40; i++) {
        await key('h');
        await key('Enter');
        await status('Turns ' + i + '.');
        if (i === 32) await screenshot('garden-twelve');
      }
      await status('Solved. Tidal lotus.');
      await screenshot('garden-lotus');
      await key('z');
      await status('Turns 39.');
      await key('p');
      await status('Replay. 0 of 40.');
      await key('ArrowRight');
      await status('Replay. 1 of 40.');
      await key('Escape');
      await status('Turns 39.');
      await key('a');
      await status('Herbarium. Tidal lotus.');
      await screenshot('lotus-sketch');
    },
    { mode: 'gardens', lang: 'en', bay: 12, width: 1280, height: 800 },
  ));

// The long run uses the same browser build and keyboard that a player uses.
// Advance only after the web live region has acknowledged each command.
// Set FULL_VOYAGE=1 to include this test in addition to the shorter routes.
if (process.env.FULL_VOYAGE === '1') {
  test('Full voyage through 48 islands and a restored 12-page herbarium', () =>
    appearance(
      async ({ p, url, s, key, status, screenshot }) => {
        const charts = ['Ostrovy', 'Príliv', 'Strážcovia', 'Záhrady'];
        const lengths = [
          [2, 5, 12, 23, 23, 25, 45, 40, 42, 63, 63, 59],
          [1, 2, 9, 17, 18, 16, 38, 32, 37, 47, 53, 55],
          [2, 4, 7, 2, 8, 12, 15, 20, 24, 33, 43, 48],
          [1, 3, 6, 8, 9, 13, 1, 7, 15, 22, 30, 40],
        ];
        async function command(code, text) {
          await p.keyboard.down(code);
          try {
            await status(text);
          } finally {
            await p.keyboard.up(code);
          }
        }
        async function frame(name) {
          await p.mouse.click(4, 4);
          await p.waitForTimeout(330);
          await screenshot(name);
        }
        let count = 0;
        for (const [chart, steps] of lengths.entries()) {
          for (const [n, target] of steps.entries()) {
            const prefix = charts[chart] + '. ' + String(n + 1).padStart(2, '0') + '.';
            await status(prefix);
            await status('Ťahy 0.');
            for (let i = 1; i <= target; i++) {
              await command('h', ' H na skúšku.');
              await command('Enter', 'Ťahy ' + i + '.');
              count++;
            }
            await status('Hotovo.');
            if (n === 11) {
              await frame('finish-' + chart);
              console.log(charts[chart], 'cleared in full, total turns', count);
            }
            if (chart === 2 && n === 11) {
              await key('Enter');
              await status('Mirina pošta.');
              await status('Doručené 12 z 12.');
              await frame('letters-complete');
              await s.closeBook();
              await s.closeBook();
              await s.chart();
              await status('Mapa.');
              await s.tab(3);
              await status('Záhrady.');
              await s.isle(0);
            } else await key('Enter');
          }
        }
        assert.equal(count, 1100);
        await status('Herbár. Prílivový lotos.');
        await status('Kresby 12 z 12.');
        await frame('herbarium-complete');
        await p.goto(url + '?lang=sk&mode=gardens&bay=12');
        await p.locator('body[data-ready=true]').waitFor();
        await p.locator('#islands').focus();
        await status('Hotovo. Prílivový lotos.');
        await key('a');
        await status('Kresby 12 z 12.');
        await key('ArrowUp');
        await status('Prístavná orchidea.');
        await frame('orchid-complete');
        await key('Escape');
        await key('Escape');
        await s.chart();
        await status('Mapa.');
        await frame('gardens-complete');
        await s.tab(2);
        await status('Strážcovia.');
        await frame('keepers-complete');
        await s.isle(0);
        await status('Hotovo.');
        await key('a');
        await status('Doručené 12 z 12.');
        await frame('mail-restored');
      },
      { width: 1440, height: 900 },
    ));
}

test('Recoverable loader failure with an accessible retry', () =>
  appearance(
    async ({ p, url }) => {
      await p.route('**/Browser.loader.js', (route) => route.abort());
      await p.goto(url + '?lang=sk');
      await p.locator('body[data-ready=error]').waitFor();
      assert.equal(await p.getByRole('button', { name: 'Skúsiť znova' }).isVisible(), true);
      assert.ok(await p.locator('#controls').textContent());
    },
    { fail: true },
  ));
