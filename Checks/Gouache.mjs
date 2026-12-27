// Original gouache and ceramic artwork for Tideglass.
// Optional build tool, Node 24 and sharp 0.35.4. No requests or external fonts.
// node Checks/Gouache.mjs <unused folder>
import { createRequire } from 'node:module'
import { mkdir, readFile, writeFile } from 'node:fs/promises'
import path from 'node:path'
const sharp = createRequire(import.meta.url)('sharp')

function renderInk() {
  const sea = '#0c4866',
    blue = '#1b5b95',
    teal = '#158b87',
    pale = '#fff5d5',
    berry = '#cc523c',
    gold = '#de952b',
    lemon = '#ffdc73',
    cream = '#ffffef'
  const pen = (d, c = sea, w = 3, opacity = 1) =>
    `<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round" opacity="${opacity}"/>`
  const wash = (d, c = pale, s = sea, w = 0) =>
    `<path d="${d}" fill="${c}" stroke="${s}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"/>`
  const dot = (x, y, r, c = sea) => `<circle cx="${x}" cy="${y}" r="${r}" fill="${c}"/>`
  const ring = (r, c = sea, w = 2) =>
    `<circle cx="50" cy="50" r="${r}" fill="none" stroke="${c}" stroke-width="${w}"/>`
  const el = (x, y, rx, ry, c, angle = 0) =>
    `<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${ry}" fill="${c}" transform="rotate(${angle} ${x} ${y})"/>`
  const g = (x, y, inside, k = 1, angle = 0) =>
    `<g transform="translate(${x} ${y}) scale(${k}) rotate(${angle})">${inside}</g>`
  const turn = (angle, inside, x = 50, y = 50) => `<g transform="rotate(${angle} ${x} ${y})">${inside}</g>`
  const repeat = (n, fn) => Array.from({ length: n }, (_, i) => fn(i)).join('')
  const svg = (
    content,
    w,
    h,
    view = `0 0 ${w} ${h}`,
  ) => `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="${view}"><defs>
<linearGradient id="sand" x1="0" x2="0.3" y1="0" y2="1"><stop stop-color="#fffef0"/><stop offset=".7" stop-color="#ffedbd"/><stop offset="1" stop-color="#e4ba7c"/></linearGradient>
<linearGradient id="glow" x1="0" x2="0.6" y1="0" y2="1"><stop stop-color="#fff189"/><stop offset=".6" stop-color="#ffc84b"/><stop offset="1" stop-color="#f89537"/></linearGradient>
<linearGradient id="teal" x1="0" x2="0.1" y1="0" y2="1"><stop stop-color="#237d83"/><stop offset=".8" stop-color="#105174"/><stop offset="1" stop-color="#12426a"/></linearGradient>
<linearGradient id="metal" x1="0" x2="0.3" y1="0" y2="1"><stop stop-color="#ffed95"/><stop offset=".38" stop-color="#db8e26"/><stop offset=".8" stop-color="#ffe294"/><stop offset="1" stop-color="#b66b24"/></linearGradient>
<radialGradient id="cloth"><stop stop-color="#fffcdf"/><stop offset=".77" stop-color="#fff4d8"/><stop offset="1" stop-color="#f4dbae"/></radialGradient>
<radialGradient id="tides"><stop stop-color="#77cec8"/><stop offset=".66" stop-color="#49b4af"/><stop offset="1" stop-color="#298696"/></radialGradient></defs>${content}</svg>`
  const shadow = `#08364e66`,
    sand = 'url(#sand)',
    glazed = 'url(#teal)',
    sun = 'url(#glow)',
    metal = 'url(#metal)'
  const stamp = (n, inside) => g((n % 8) * 100, Math.floor(n / 8) * 100, inside)
  const motif = (c = blue) =>
    wash('M0 0 Q-9 -10 0 -18 Q10 -9 0 0', c) + pen('M0 1 Q-1 -5 -8 -9 M0 1 Q1 -5 8 -9', c, 2)
  const fan = (hot = false) => {
    const d =
      'M37 78Q23 88 19 77Q22 73 25 69Q6 63 9 50Q1 39 15 30Q15 17 30 18Q38 5 50 13Q64 5 72 19Q86 18 86 31Q98 39 91 51Q94 64 74 70L82 78Q78 88 64 78Q54 92 37 78Z'
    return (
      g(0, 5, wash(d, shadow)) +
      wash(d, hot ? sun : sand, sea, 3) +
      pen('M25 69L42 73Q51 76 74 70M38 78L41 73M64 78L61 73', gold, 2.4) +
      repeat(7, (i) =>
        turn(
          (i - 3) * 16,
          wash('M50 72Q43 43 45 26Q49 21 55 26Q57 44 50 72', i % 2 === 0 ? '#d8944259' : '#ffffff9c') +
            pen('M50 70Q48 49 50 26', i % 2 === 0 ? teal : blue, 1.9) +
            dot(50, 21, 2.1, blue),
          50,
          73,
        ),
      ) +
      dot(50, 60, 14.4, sea) +
      dot(50, 60, 11.8, pale) +
      dot(49, 60, 9.2, hot ? berry : teal) +
      dot(46, 57, 3, cream)
    )
  }
  const plate = (hot, muted = false) => {
    const r = hot ? sun : muted ? '#c3d6c6' : sand
    const body = (c) => repeat(12, (i) => turn(30 * i, dot(50, 15.5, 10.3, c))) + dot(50, 50, 37, c)
    return (
      g(0, 4.7, body(shadow)) +
      g(-2, -2, body(sea), 1.04) +
      body(r) +
      ring(36.8, hot ? berry : teal, 2.1) +
      ring(31, muted ? '#87b1aa' : gold, 1.3) +
      repeat(12, (i) => turn(30 * i, dot(50, 9.4, 1.76, hot ? sea : teal))) +
      pen('M23 30Q36 12 60 17', cream, 1.6)
    )
  }
  const rose = () =>
    repeat(8, (i) =>
      turn(
        i * 45,
        wash('M50 4L58 42L50 50Z', i % 2 ? teal : sea) +
          wash('M50 4L41 43L50 50Z', i % 2 ? lemon : cream, sea, 0.86),
      ),
    ) +
    ring(26, sea, 1.6) +
    ring(31, sea, 1.3) +
    dot(50, 50, 8, sea) +
    dot(50, 50, 5, lemon)
  const wreath = () =>
    repeat(
      2,
      (k) =>
        `<g transform="translate(${k * 100} 0) scale(${k ? -1 : 1} 1)">` +
        pen('M49 85C20 82 10 54 28 20', gold, 2.9) +
        repeat(8, (i) =>
          g(
            20 + 0.48 * (i - 3) * (i - 3),
            24 + 7.7 * i,
            el(-3, 0, 3.8, 8.4, i % 2 ? teal : blue, -34) + el(5, 2, 3.1, 7.1, i % 2 ? blue : teal, 42),
            0.82,
            11 - 5 * i,
          ),
        ) +
        `</g>`,
    ) + dot(50, 85, 5, berry)
  const mail =
    wash('M9 29L50 8L91 29V80H9Z', sand, sea, 5) +
    pen('M10 31L50 58L90 31M13 78L40 52M88 78L61 52', sea, 4) +
    dot(50, 55, 12, berry) +
    dot(50, 55, 6, lemon)
  const ribbon = (hot = false) => {
    const d = 'M24 13Q113 5 194 10Q306 4 376 14Q372 54 378 84Q312 90 200 87Q126 94 22 85Q25 51 24 13Z'
    const tail = wash('M28 34L2 24L12 54L2 76L36 79Z', hot ? berry : metal, sea, 2)
    return (
      g(0, 4, wash(d, shadow)) +
      tail +
      `<g transform="translate(400 0) scale(-1 1)">${tail}</g>` +
      wash(d, hot ? sun : sand, sea, 2.7) +
      pen('M31 19Q135 12 198 16Q309 11 369 20M29 79Q132 88 197 80Q303 84 370 78', hot ? berry : teal, 2) +
      repeat(2, (k) => g(k ? 358 : 42, 50, motif(k ? berry : blue), 0.9, k ? -90 : 90))
    )
  }
  const flourish = () =>
    repeat(
      2,
      (k) =>
        `<g transform="translate(${k * 400} 0) scale(${k ? -1 : 1} 1)">` +
        pen('M8 52C70 49 129 61 188 52M87 49C142 43 143 52 178 46', blue, 2.2) +
        repeat(6, (i) => el(164 + i * 4, 40 + i * 1.6, 2.6, 6, i % 2 ? gold : teal, -49)) +
        dot(30, 46, 3, gold) +
        `</g>`,
    ) + g(200, 62, motif(berry), 1.3)
  const boat =
    wash('M3 65Q39 76 96 61L82 77L23 80Z', berry, sea, 3) +
    pen('M46 69L43 10', sea, 3.5) +
    wash('M49 12Q74 37 86 57L50 63Z', cream, sea, 2.4) +
    wash('M39 22L41 62L13 60Z', lemon, sea, 2) +
    wash('M42 8L19 11L43 18Z', berry) +
    pen('M5 86Q39 91 91 82', pale, 4)
  function island(i) {
    const d = [
      'M9 50C6 28 27 35 33 19C40 1 77 9 82 34Q103 59 79 74C68 87 28 94 16 72Q1 68 9 50Z',
      'M13 37C7 20 34 8 53 18C87 5 101 33 86 47C103 67 65 88 38 80Q-6 81 13 37Z',
      'M8 39Q13 17 41 22Q47 5 72 15C94 24 75 37 91 46Q98 67 68 80C53 92 43 80 36 83C8 88 -4 57 8 39Z',
      'M22 18Q45 5 66 23Q87 13 89 33Q100 43 85 61C80 88 64 78 47 86Q17 88 18 72C-6 67 5 32 22 18Z',
    ][i]
    const palms = g(
      17,
      35,
      pen('M7 25Q1 11 6 0', '#734326', 3) +
        repeat(5, (k) =>
          turn(k * 72, wash('M6 0Q-7 -10 -10 -1Q-6 -4 6 0', k % 2 ? blue : '#269165', sea, 0.4), 6, 0),
        ),
      0.86,
    )
    return (
      g(0, 4, wash(d, shadow, shadow, 6)) +
      wash(d, '#fbd794', pale, 5) +
      g(4, 4, wash(d, ['#6cb276', '#53aa79', '#8cae62', '#5ea46b'][i]), 0.92) +
      g(14, 12, wash(d, '#a3c570'), 0.72) +
      g(0, 4 * i, palms) +
      g(i % 2 ? -6 : 1, 0, pen('M72 36L78 15', '#69442d', 2) + wash('M77 12L90 19L76 23Z', berry, sea, 1)) +
      dot(16, 63, 2.2, gold) +
      dot(13, 57, 2, berry)
    )
  }
  const arrow = pen('M60 18L28 50L60 82M32 50H86', sea, 8)
  const check = pen('M24 52L42 70L78 28', sea, 9)
  const petal = (diagonal) =>
    turn(
      diagonal ? 45 : 0,
      repeat(4, (k) => turn(90 * k, wash('M50 53 Q23 19 50 8 Q77 19 50 53Z', pale, sea, 2))),
    ) + dot(50, 50, 10, gold)
  const icons = [
    panLeft(),
    pen('M34 22Q70 4 83 39C95 72 57 98 29 78Q9 64 17 38M17 38L11 59M17 38L40 45', sea, 7) +
      dot(47, 51, 7, berry),
    wash('M9 18L36 10L63 21L91 12V83L63 91L36 81L9 88Z', pale, sea, 5) +
      pen('M36 11V81M63 21V91', teal, 4) +
      pen('M18 61Q26 40 39 48Q62 65 71 42', berry, 5) +
      dot(73, 35, 7, berry),
    wash('M7 19Q28 9 50 23Q72 8 93 19V84Q75 74 50 87Q28 75 7 84Z', pale, sea, 5) +
      pen('M50 23V87M18 36Q30 33 40 41M18 50Q30 46 40 53M18 64Q30 60 39 67', sea, 4) +
      wash('M65 19V55L72 47L80 54V17Z', berry),
    ...[false, true].map(
      (off) =>
        wash('M9 35H29L50 14V86L29 65H9Z', blue, sea, 4) +
        pen(off ? 'M66 37L89 64M89 37L66 64' : 'M62 35Q76 50 62 65M76 22Q98 50 76 78', off ? berry : sea, 7),
    ),
    pen('M22 22L78 78M78 22L22 78', sea, 10),
    pen('M21 39C18 8 74 5 75 36Q77 48 58 55Q48 59 48 67', sea, 10) + dot(48, 84, 6, berry),
    arrow,
    turn(180, arrow),
    wash('M28 15L86 50L28 85Z', sea, sea, 6),
    pen('M34 21V80M66 21V80', sea, 13),
    boat,
    dot(50, 50, 38, lemon) + ring(39, berry, 4) + check,
    ring(37, teal, 4) + ring(26, gold, 2),
    dot(50, 50, 21, lemon) + repeat(8, (i) => turn(i * 45, pen('M50 6V21', lemon, 6))),
  ]
  function panLeft() {
    return pen('M39 17L11 43L39 66M14 43H60Q87 43 86 82', sea, 9) + dot(86, 82, 6, berry)
  }
  let atlas = [
    fan(),
    fan(true),
    plate(false),
    plate(true),
    plate(false, true),
    dot(50, 50, 47, sand) + ring(46, sea, 2) + ring(39, gold, 1.7),
    wreath(),
    rose(),
    ...icons,
  ]
    .map((s, i) => stamp(i, s))
    .join('')
  atlas +=
    repeat(4, (i) => stamp(24 + i, island(i))) +
    stamp(28, mail) +
    stamp(
      29,
      wash('M50 6C42 23 19 49 19 62C19 106 81 106 81 62C81 48 62 27 50 6Z', teal, sea, 4) +
        pen('M33 59Q27 72 46 79', pale, 6),
    ) +
    stamp(30, petal(false)) +
    stamp(31, petal(true))
  atlas +=
    stamp(32, ribbon(false)) +
    stamp(36, ribbon(true)) +
    stamp(40, flourish()) +
    stamp(
      44,
      wash(
        'M5 34L30 28L19 20Q93 16 147 17L165 8L392 19L372 28L397 36L386 46L399 65L370 68L382 78L271 75L258 82L95 77L90 88L3 77L23 65L8 60L2 52L21 48Z',
        sand,
      ) + pen('M15 83L137 86M306 12L384 14', lemon, 2),
    )
  const stars =
    repeat(8, (i) => turn(45 * i, wash('M50 4L62 30L50 40L38 30Z', i % 2 ? lemon : berry, sea, 1.2))) +
    dot(50, 50, 27, sun) +
    ring(28, sea, 2) +
    check
  atlas +=
    stamp(48, stars) +
    stamp(49, mail) +
    stamp(50, boat) +
    stamp(51, dot(50, 50, 24, teal) + ring(36, teal, 5) + pen('M50 5V29M50 71V95M5 50H29M71 50H95', sea, 5)) +
    stamp(52, turn(180, arrow)) +
    stamp(53, ring(38, sea, 6) + pen('M50 21V50L66 64', berry, 6)) +
    stamp(
      54,
      wash('M5 50Q50 -17 95 50Q50 117 5 50Z', pale, sea, 5) +
        dot(50, 50, 21, teal) +
        dot(50, 50, 13, sea) +
        dot(44, 42, 6, cream),
    ) +
    stamp(55, check)
  atlas +=
    stamp(
      56,
      pen('M2 50Q169 47 398 50', teal, 1.85) +
        repeat(5, (i) => g(168 + 16 * i, 50, wash('M0 -7L6 0L0 7L-6 0Z', i % 2 ? gold : blue))),
    ) +
    stamp(
      60,
      wash('M2 14L64 22Q228 9 398 16L377 51L398 85Q203 76 65 87L3 80L16 49Z', glazed, sea, 3) +
        pen('M15 23Q130 30 384 23M15 73Q133 80 382 74', lemon, 2),
    )
  const chart =
    wash('M0 0H1024V1024H0Z', 'url(#tides)') +
    repeat(20, (i) =>
      g(
        -21,
        i * 55,
        pen(`M0 40${repeat(16, (k) => ` q18 ${12 * Math.cos((i + k) * 1.5)} 33 0 t33 0`)}`, pale, 1.65, 0.18),
      ),
    ) +
    repeat(15, (i) =>
      pen(`M66 851l${Math.cos(i * 0.32) * 1390} ${Math.sin(i * 0.32) * 1390}`, pale, 1.3, 0.15),
    ) +
    repeat(9, (i) =>
      g(
        66,
        851,
        `<circle cx="0" cy="0" r="${130 * i + 71}" fill="none" stroke="${pale}" stroke-width="1" opacity=".15"/>`,
      ),
    ) +
    g(5, 879, rose(), 0.72, -7) +
    g(917, 897, boat, 0.91, 4) +
    repeat(110, (i) =>
      g(
        (i * 179 + 66) % 1016,
        (i * 391 + 35) % 1012,
        pen('M0 0q8 6 16 0q8 6 16 0', cream, 2.4, 0.28),
        0.42 + (i % 4) * 0.26,
      ),
    )
  const folio =
    wash('M28 26L507 14L1000 27L1005 996L526 1007L21 994Z', shadow, shadow, 15) +
    wash('M18 14L514 8L995 15L1005 991L530 1003L19 987Z', '#784427', sea, 6) +
    wash('M23 17L505 4L1000 16L996 979L529 994L30 981Z', '#e2b475', gold, 4) +
    wash('M35 21Q244 30 506 14L990 27L985 971Q693 962 505 982L40 967Z', 'url(#cloth)', pale, 3) +
    pen('M53 37Q250 47 501 32L972 44L966 949Q699 947 507 958L57 947Z', teal, 2) +
    pen('M68 50Q262 56 504 43L957 55M71 935Q600 950 952 936', gold, 3) +
    repeat(4, (i) => g(i % 2 ? 961 : 65, i < 2 ? 52 : 934, motif(blue), 2.52, [135, 225, 45, -45][i])) +
    g(240, -24, flourish(), 1.34) +
    g(251, 873, flourish(), 1.31)
  function floraArt() {
    const vivid = [
      '#df4452',
      '#ffd474',
      '#e25d83',
      '#4299ce',
      '#de603c',
      '#ffeec4',
      '#7372c5',
      '#d25da5',
      '#fff5d8',
      '#56a6c9',
      '#ff805c',
      '#ed477a',
    ]
    const palePetal = [
      '#ff8b74',
      '#fff7cd',
      '#f39eb3',
      '#8cdeff',
      '#ff9965',
      '#ffbd5b',
      '#baa3ec',
      '#fa9ab6',
      '#f3c044',
      '#9edfd4',
      '#fcb75e',
      '#ff9fb7',
    ]
    const petals = [5, 6, 3, 5, 8, 6, 6, 5, 5, 7, 10, 12]
    function bloom(i) {
      const n = petals[i],
        c = vivid[i],
        b = palePetal[i]
      const leaves = repeat(5, (k) =>
        turn(
          k * 72 + 4 * i,
          wash('M50 68C32 45 38 22 51 3Q66 27 50 68', k % 2 === 0 ? '#37775e' : '#55964f', sea, 1) +
            pen('M50 50L51 11', '#cfdf67', 1.3),
        ),
      )
      const petalPath = [
        'M50 53Q25 37 31 16Q37 5 49 12Q62 3 68 18Q71 36 50 53Z',
        'M50 54Q26 26 49 8Q74 26 50 54Z',
        'M50 55Q19 37 26 19Q28 9 40 14L51 21Q65 7 72 16Q85 38 50 55Z',
        'M50 55C37 31 43 23 51 9C60 21 65 37 50 55Z',
      ][i % 4]
      const wings = repeat(n, (j) =>
        turn(
          (j * 360) / n + 10 + (i % 2) * 14,
          wash(petalPath, j % 2 ? c : b, sea, 1.3) +
            pen('M50 48Q45 32 50 20M50 41Q55 34 58 26', pale, 1.3, 0.77),
        ),
      )
      const core =
        dot(50, 50, 12, sea) +
        dot(50, 50, 8.4, lemon) +
        repeat(8, (j) => turn(45 * j, dot(50, 37, 2.4, gold))) +
        dot(48, 47, 3, pale)
      const inner = i === 4 || i === 7 || i === 11 ? g(18, 18, turn(18, wings), 0.64) : ''
      return g(100 * (i % 4), Math.floor(i / 4) * 100, leaves + wings + inner + core)
    }
    const brass = dot(50, 50, 47, sea) + dot(50, 50, 43, sun) + ring(36, berry, 2)
    const arrow =
      pen('M24 64C11 18 73 12 78 46', sea, 8) +
      wash('M87 31L82 64L57 43Z', sea, sea, 2) +
      dot(50, 70, 6, berry)
    const sketch =
      repeat(6, (k) => turn(k * 60, wash('M50 53Q32 17 51 10Q72 18 50 53Z', '#f7ecca', '#7b9985', 2))) +
      dot(50, 50, 11, '#7b9985') +
      dot(50, 50, 7, pale)
    const specimen =
      repeat(12, bloom) +
      g(0, 300, brass + arrow) +
      g(100, 300, turn(180, arrow)) +
      g(200, 300, sketch) +
      g(300, 300, brass + g(16, 16, check, 0.68))
    return svg(specimen, 1024, 1024, '0 0 400 400')
  }
  return [svg(atlas, 2048, 2048, '0 0 800 800'), svg(chart, 1024, 1024), svg(folio, 1024, 1024), floraArt()]
}

const folder = process.argv[2]
if (!folder) throw new Error('Provide an unused output folder')
await mkdir(folder)
const names = ['GardenInk', 'GardenAtlas', 'GardenFolio', 'GardenFlora']
for (const [i, source] of renderInk().entries()) {
  const file = path.join(folder, names[i] + '.png')
  const data = await sharp(Buffer.from(source), { limitInputPixels: 4194304 }).png().toBuffer()
  await writeFile(file, data, { flag: 'wx' })
  const image = await readFile(file)
  const info = await sharp(image).metadata()
  if (!data.equals(image) || info.width !== (i ? 1024 : 2048) || info.width !== info.height)
    throw new Error('Invalid atlas')
  console.log(names[i], info.width, info.height, data.length)
}
