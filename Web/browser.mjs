import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdir, writeFile } from 'node:fs/promises';
import { chromium } from 'playwright';
import png from 'pngjs';
import { serve } from './serve.mjs';

const external = process.env.QA_BASE?.replace(/\/$/, '');
const capture = process.env.CAPTURE;
async function appearance(play, options = {}) {
  const server = external ? null : await serve();
  const url = external
    ? external + '/play/tideglass/'
    : 'http://127.0.0.1:' + server.address().port + '/';
  const browser = await chromium.launch({
    channel: process.env.CHANNEL || undefined,
    args: ['--enable-unsafe-swiftshader'],
  });
  try {
    const errors = [];
    const width = options.width || 1200;
    const p = await browser.newPage({
      viewport: { width, height: options.height || 860 },
      hasTouch: !!options.touch,
      isMobile: !!options.touch,
      deviceScaleFactor: 1,
      reducedMotion: 'reduce',
    });
    p.setDefaultTimeout(75000);
    p.on('dialog', async (d) => {
      errors.push(d.message().slice(0, 200));
      await d.dismiss();
    });
    p.on('pageerror', (err) => errors.push(err.message));
    p.on('console', (e) => {
      if (
        e.type() === 'error' ||
        /exception|unsupported shader|failed to compile/i.test(e.text())
      )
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
        await writeFile(capture + '/' + name + '.png', bytes);
      }
      const shot = png.PNG.sync.read(bytes);
      const w = shot.width,
        h = shot.height;
      const small = w < h * 1.1;
      const scale = Math.max(
        0.12,
        Math.min(w / (small ? 376 : 700), h / (small ? 528 : 510), Math.max(1, h / 608), 3.5)
      );
      const px = (x, y) => {
        const offset = (Math.floor(y) * w + Math.floor(x)) * 4;
        return Array.from(shot.data.subarray(offset, offset + 3));
      };
      const amber = ([r, g, b]) => r > 219 && g > 130 && g < 246 && b < 180;
      const navy = ([r, g, b]) => b < 166 && r < 95 && g < 145 && b >= g;
      // Keep pixel probes inside the flat-colour part of the actual button.
      const margin = small ? 9 : 16;
      const heading = px((margin + 27) * scale, (margin + 14) * scale);
      // The centre may be a selected island. Probe the quiet area of the chart header instead.
      const panelWidth = Math.min(small ? 560 : 814, w / scale - 2 * margin);
      const panelHeight = Math.min(small ? 716 : 524, h / scale - 2 * margin);
      const chartPixel = px(
        w * 0.5 + (panelWidth * 0.5 - 72) * scale,
        h * 0.5 - (panelHeight * 0.5 - 15) * scale
      );
      const dock = px(
        w * 0.5 - ((small ? Math.min(448, w / scale - 18) : 492) / 6 - 15) * scale,
        h - (margin + 40) * scale
      );
      const next = px(w * 0.5 - 106 * scale, h * 0.5 + 53 * scale);
      return { w, h, scale, margin, heading, chartPixel, dock, next, amber, navy, small, px };
    }
    const until = async (purpose, fn, name) => {
      let sample;
      for (let i = 0; i < 24; i++) {
        sample = await screenshot();
        if (fn(sample)) {
          if (name) await screenshot(name);
          return sample;
        }
        await p.waitForTimeout(320);
      }
      await screenshot('failure-' + width);
      assert.fail(purpose + ' ' + JSON.stringify(sample));
    };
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
      await p.goto(url + '?lang=' + (options.lang || 'sk') + (options.tide ? '&mode=tide' : ''));
      await p.locator('body[data-ready=true]').waitFor();
      const s = await until('first island', (v) => v.amber(v.heading), options.name);
      assert.equal(await p.locator('html').getAttribute('lang'), options.lang || 'sk');
      assert.equal(
        await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1),
        true
      );
      await canvas.focus();
      await play({ p, s, key, until, tap, screenshot });
      assert.deepEqual(errors, []);
    } else await play({ p, url });
  } finally {
    await browser.close();
    server?.closeAllConnections();
    server?.close();
  }
}

test('Windows-size WebGL canvas, solution via keyboard, undo and chart', () =>
  appearance(
    async ({ p, s, key, until, tap, screenshot }) => {
      assert.equal(s.small, false);
      await key('h');
      await until('hint', (v) => v.amber(v.dock), 'hint-wide');
      await key('Enter');
      await until('first turn', (v) => v.navy(v.dock));
      await key('z');
      await key('h');
      await key('Enter');
      await key('h');
      await key('Enter');
      await until('solved', (v) => v.amber(v.next), 'solved');
      await key('Enter');
      await until('next island', (v) => !v.amber(v.next) && v.amber(v.heading), 'second');
      await key('l');
      await until('chart', (v) => v.navy(v.chartPixel) && !v.amber(v.heading), 'chart-wide');
      await key('ArrowDown');
      await key('Enter');
      await until('sail to a different island', (v) => v.amber(v.heading), 'sail');
      await tap(92 * s.scale, 39 * s.scale);
      await until('chart via pointer', (v) => v.navy(v.chartPixel) && !v.amber(v.heading));
      await key('Escape');
      await until('close chart with no move', (v) => v.amber(v.heading));
      await p.setViewportSize({ width: 840, height: 385 });
      await p.waitForTimeout(780);
      const narrow = await screenshot('landscape');
      assert.ok(narrow.amber(narrow.heading));
    },
    { name: 'wide' }
  ));

test('Phone layout and direct selection of the last island by touch', () =>
  appearance(
    async ({ p, s, until, tap, screenshot }) => {
      assert.equal(s.small, true);
      await tap(s.w * 0.5, s.h - (s.margin + 27) * s.scale);
      await until('tap hint', (v) => v.amber(v.dock), 'hint-phone');
      await tap(69 * s.scale, 29 * s.scale);
      await until(
        'phone chart',
        (v) => v.navy(v.chartPixel) && !v.amber(v.heading),
        'chart-phone'
      );
      const chartH = Math.min(716, s.h / s.scale - 18);
      await tap(
        s.w * 0.74,
        s.h * 0.5 + (76 + ((chartH - 111) * 5.5) / 6 - chartH / 2) * s.scale
      );
      await until('return', (v) => v.amber(v.heading) && !v.amber(v.dock), 'archipelago');
      await tap(70 * s.scale, 25 * s.scale);
      await until(
        'last island in focus',
        (v) => v.navy(v.chartPixel) && !v.amber(v.heading),
        'selected-phone'
      );
      await tap(s.w - 39 * s.scale, (s.h - chartH * s.scale) / 2 + 33 * s.scale);
      await until('leave chart', (v) => v.amber(v.heading));
      await p.setViewportSize({ width: 320, height: 680 });
      await p.waitForTimeout(890);
      const tiny = await screenshot('tiny');
      assert.ok(tiny.amber(tiny.heading));
    },
    { width: 390, touch: true, name: 'phone', lang: 'en' }
  ));

test('High tide, turning both linked islands, undo, switching voyages and keeping history', () =>
  appearance(
    async ({ s, key, until, screenshot }) => {
      await key('h');
      await until('two markers', (v) => v.amber(v.dock), 'linked-hint');
      await key('Enter');
      await until('paired one-turn solution', (v) => v.amber(v.next), 'linked-win');
      await key('z');
      await until('reverse the pair', (v) => !v.amber(v.next) && v.amber(v.heading));
      await key('e');
      await key('h');
      await key('Enter');
      await until('second board needs two turns', (v) => !v.amber(v.next) && v.navy(v.dock));
      await key('t');
      await until('chart on other voyage', (v) => v.navy(v.chartPixel) && !v.amber(v.heading));
      await key('Enter');
      await until('original voyage', (v) => v.amber(v.heading));
      await key('t');
      await until('changed chart', (v) => !v.amber(v.heading) && v.navy(v.chartPixel), 'linked-chart');
      await key('Enter');
      await until('resumed', (v) => v.amber(v.heading));
      await key('h');
      await key('Enter');
      await until('second board kept first turn', (v) => v.amber(v.next));
      await key('Enter');
      await until('third board', (v) => !v.amber(v.next) && v.amber(v.heading));
      await screenshot('linked-third');
      assert.ok(s.w > s.h);
    },
    { tide: true, name: 'linked', width: 1440, height: 920 }
  ));

test('Touch voyage tab, pick first island and tap its right-hand partner', () =>
  appearance(
    async ({ s, tap, until, screenshot }) => {
      await tap(69 * s.scale, 29 * s.scale);
      await until('chart', (v) => !v.amber(v.heading) && v.navy(v.chartPixel));
      const h = Math.min(716, s.h / s.scale - 18);
      const top = (s.h - h * s.scale) / 2;
      await tap(s.w * 0.6, top + 36 * s.scale);
      await screenshot('linked-portrait');
      await tap(s.w * 0.25, top + (76 + (h - 111) / 12) * s.scale);
      await until('Twins', (v) => v.amber(v.heading), 'linked-phone');
      // Orthographic +54 degree pitch and -22 yaw. Hit the channel on tile 2.
      const k = 3 * 2.06 * 0.5;
      const ortho = Math.max(k * 1.41 + 1.06, (k * 1.43 + 0.59) * s.h / s.w);
      const pixel = s.h / (ortho * 2);
      const angle = 22 * Math.PI / 180;
      const pitch = 54 * Math.PI / 180;
      await tap(
        s.w / 2 + pixel * 2.06 * (Math.cos(angle) + Math.sin(angle)),
        s.h / 2 - pixel * (2.06 * (Math.cos(angle) - Math.sin(angle)) * Math.sin(pitch) + .13 * Math.cos(pitch))
      );
      await until('a single touch turns both', (v) => v.amber(v.next), 'linked-phone-win');
    },
    { width: 390, height: 804, touch: true, lang: 'en' }
  ));

test('Recoverable loader failure with an accessible retry', () =>
  appearance(
    async ({ p, url }) => {
      await p.route('**/Browser.loader.js', (route) => route.abort());
      await p.goto(url + '?lang=sk');
      await p.locator('body[data-ready=error]').waitFor();
      assert.equal(await p.getByRole('button', { name: 'Skúsiť znova' }).isVisible(), true);
      assert.ok(await p.locator('#controls').textContent());
    },
    { fail: true }
  ));
