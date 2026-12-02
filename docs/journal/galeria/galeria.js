/* Galería de ideas · Magic Mirror — JS vanilla, sin dependencias. */
(function () {
'use strict';

const ART = '../../kiosk-unity/Assets/MM/Resources/Art/';
const BITS = ['#F5A99F', '#A8DADC', '#FCE7A2', '#CDB8E8', '#B9E3C6', '#FBD3DC'];

/* ---------- grano de papel (feTurbulence → data URI) ---------- */
const GRAIN_SVG = "<svg xmlns='http://www.w3.org/2000/svg' width='140' height='140'>" +
  "<filter id='a' color-interpolation-filters='sRGB'><feTurbulence type='fractalNoise' baseFrequency='.9' numOctaves='3' seed='3' stitchTiles='stitch'/>" +
  "<feColorMatrix values='0 0 0 0 .36  0 0 0 0 .26  0 0 0 0 .18  3.4 0 0 0 -1.95'/></filter>" +
  "<filter id='b' color-interpolation-filters='sRGB'><feTurbulence type='fractalNoise' baseFrequency='.55' numOctaves='2' seed='9' stitchTiles='stitch'/>" +
  "<feColorMatrix values='0 0 0 0 1  0 0 0 0 1  0 0 0 0 1  0 3.2 0 0 -1.8'/></filter>" +
  "<rect width='140' height='140' filter='url(#a)' opacity='.2'/><rect width='140' height='140' filter='url(#b)' opacity='.28'/></svg>";
const GRAIN_URI = 'data:image/svg+xml,' + encodeURIComponent(GRAIN_SVG);
document.documentElement.style.setProperty('--grain', 'url("' + GRAIN_URI + '")');
(function addPattern() {
  const defs = document.querySelector('#defs defs');
  const ns = 'http://www.w3.org/2000/svg';
  const p = document.createElementNS(ns, 'pattern');
  p.setAttribute('id', 'grainP'); p.setAttribute('patternUnits', 'userSpaceOnUse');
  p.setAttribute('width', '140'); p.setAttribute('height', '140');
  const im = document.createElementNS(ns, 'image');
  im.setAttribute('href', GRAIN_URI); im.setAttribute('width', '140'); im.setAttribute('height', '140');
  p.appendChild(im); defs.appendChild(p);
})();

/* ---------- utilidades ---------- */
function rng(seed) {
  let a = (seed * 2654435761) >>> 0;
  return function () {
    a = (a + 0x6D2B79F5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}
const f1 = (p) => p[0].toFixed(1) + ',' + p[1].toFixed(1);
const mid = (a, b) => [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2];
const rand = (a, b) => a + Math.random() * (b - a);

function edgePts(w, y0, amp, n, seed, steps) {
  const r = rng(seed), p1 = r() * 6.283, p2 = r() * 6.283, pts = [];
  steps = steps || 30;
  for (let i = 0; i <= steps; i++) {
    const x = w * i / steps, t = x / w * 6.283;
    pts.push([x, y0 + amp * (0.7 * Math.sin(p1 + t * n) + 0.3 * Math.sin(p2 + t * n * 2.7))]);
  }
  return pts;
}
function smoothOpen(pts, start) {
  let d = (start || 'M') + f1(pts[0]);
  for (let i = 1; i < pts.length - 1; i++) d += 'Q' + f1(pts[i]) + ' ' + f1(mid(pts[i], pts[i + 1]));
  return d + 'L' + f1(pts[pts.length - 1]);
}
/* forma con borde ondulado arriba (o abajo si flip, o ambos si band) */
function wavePath(w, h, amp, n, seed, o) {
  o = o || {};
  if (o.band) {
    const top = edgePts(w, amp + 1, amp, n, seed);
    const bot = edgePts(w, h - amp - 1, amp, n * 1.1, seed + 7).reverse();
    return smoothOpen(top) + smoothOpen(bot, 'L') + 'Z';
  }
  let pts = edgePts(w, amp + 1, amp, n, seed);
  if (o.flip) { pts = pts.map(p => [p[0], h - p[1]]); return smoothOpen(pts) + 'L' + w + ',0L0,0Z'; }
  return smoothOpen(pts) + 'L' + w + ',' + h + 'L0,' + h + 'Z';
}
function blobPath(cx, cy, rx, ry, amp, lobes, seed, steps) {
  const r = rng(seed), p1 = r() * 6.283, p2 = r() * 6.283, pts = [];
  steps = steps || 72;
  for (let i = 0; i < steps; i++) {
    const a = i / steps * 6.283;
    const k = 1 + amp * (0.7 * Math.sin(p1 + a * lobes) + 0.3 * Math.sin(p2 + a * (lobes * 2 + 1)));
    pts.push([cx + Math.cos(a) * rx * k, cy + Math.sin(a) * ry * k]);
  }
  let d = 'M' + f1(mid(pts[steps - 1], pts[0]));
  for (let i = 0; i < steps; i++) d += 'Q' + f1(pts[i]) + ' ' + f1(mid(pts[i], pts[(i + 1) % steps]));
  return d + 'Z';
}
/* capa de papel: SVG con color + grano, sombra por CSS (.pl) */
function layer(color, o) {
  const w = o.w || 270, h = o.h || 100;
  const d = o.d || wavePath(w, h, o.amp == null ? 8 : o.amp, o.n || 2, o.seed || 1, o);
  return '<svg class="pl ' + (o.cls || '') + '" viewBox="0 0 ' + w + ' ' + h + '" preserveAspectRatio="none" style="width:' + w + 'px;height:' + h + 'px;' + (o.style || '') + '">' +
    '<path d="' + d + '" fill="' + color + '"' + (o.rule ? ' fill-rule="evenodd"' : '') + '/>' +
    '<path d="' + d + '" fill="url(#grainP)"' + (o.rule ? ' fill-rule="evenodd"' : '') + '/></svg>';
}
const art = (n, cls, style) => '<img class="art ' + (cls || '') + '" src="' + ART + n + '.png" alt="" draggable="false" style="' + (style || '') + '">';

const IC = {
  hand: '<path d="M8 13V6a1.5 1.5 0 0 1 3 0v5M11 11V4.5a1.5 1.5 0 0 1 3 0V11M14 11V5.5a1.5 1.5 0 0 1 3 0V12M17 9.5a1.5 1.5 0 0 1 3 0V15a6 6 0 0 1-6 6h-1.2a6 6 0 0 1-4.7-2.3L4.4 14.8a1.6 1.6 0 0 1 2.5-2L8 14"/>',
  check: '<path d="M5 12.5l4.5 4.5L19 7.5"/>',
  x: '<path d="M6.5 6.5l11 11M17.5 6.5l-11 11"/>',
  redo: '<path d="M4.5 12a7.5 7.5 0 1 0 2.2-5.3M4.5 4.5v4h4"/>',
  left: '<path d="M14.5 5.5L8 12l6.5 6.5"/>',
  right: '<path d="M9.5 5.5L16 12l-6.5 6.5"/>',
  down: '<path d="M6 9l6 6 6-6"/>',
  play: '<path d="M8.5 5.8v12.4L18.5 12z" fill="currentColor"/>',
  cam: '<path d="M4 8.5h3l1.8-2.5h6.4L17 8.5h3V19H4z"/><circle cx="12" cy="13.5" r="3.4"/>',
  ship: '<path d="M3.5 15.5h17L18 20H6zM12 3.5v12M12 5l5.5 8.5H12M12 7l-4.5 6.5H12"/>',
  star: '<path d="M12 3.8l2.5 5.2 5.6.7-4.1 3.9 1 5.6L12 16.5l-5 2.7 1-5.6-4.1-3.9 5.6-.7z"/>',
  heart: '<path d="M12 20s-7-4.4-7-10a4 4 0 0 1 7-2.6A4 4 0 0 1 19 10c0 5.6-7 10-7 10z" fill="currentColor"/>',
  phone: '<rect x="7" y="3" width="10" height="18" rx="2.2"/><path d="M11 18h2"/>',
  steps: '<path d="M8 21c-2 0-2.6-2.4-2.3-4.4.4-2.4 3.7-2.6 4-.2.3 2.2-.1 4.6-1.7 4.6zM16 13c-2 0-2.6-2.4-2.3-4.4.4-2.4 3.7-2.6 4-.2.3 2.2-.1 4.6-1.7 4.6z"/>',
  person: '<circle cx="12" cy="6.5" r="3"/><path d="M6 21v-3.5a6 6 0 0 1 12 0V21"/>'
};
function ICON(n, s, sw) {
  s = s || 22;
  return '<svg class="ico" viewBox="0 0 24 24" width="' + s + '" height="' + s + '" fill="none" stroke="currentColor" stroke-width="' + (sw || 2.2) + '" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + IC[n] + '</svg>';
}

const BODY_D = 'M135,132C114,132 101,149 101,171C101,190 110,204 123,211L123,228C90,233 62,248 52,285L40,480L230,480L218,285C208,248 180,233 147,228L147,211C160,204 169,190 169,171C169,149 156,132 135,132Z';
const ARM = '<g class="armg"><path d="M197,262C201,257 219,257 223,263L231,404C231,413 203,413 201,404Z" fill="url(#pg)"/><ellipse cx="216" cy="414" rx="15" ry="17" fill="url(#pg)"/></g>';
function personSVG(o) {
  o = o || {};
  return '<div class="pw"' + (o.style ? ' style="' + o.style + '"' : '') + '><svg class="person" viewBox="' + (o.vb || '0 0 270 480') + '" preserveAspectRatio="xMidYMid slice"' + (o.css ? ' style="' + o.css + '"' : '') + '>' + (o.arm ? ARM : '') + '<path d="' + BODY_D + '" fill="url(#pg)"/></svg></div>';
}
const cam = (o) => '<div class="cam"></div>' + ((o && o.noPerson) ? '' : personSVG(o));

const CLOUD_D = 'M48,108C20,108 8,86 22,72C10,54 28,34 50,40C56,18 86,8 106,22C120,6 156,8 166,32C190,28 210,46 202,66C218,76 212,104 186,108Z';
function cloudBox(t, s, style, cls, extra) {
  return '<div class="cloud ' + (cls || '') + '" style="' + (style || '') + '"><svg viewBox="0 0 220 120" preserveAspectRatio="none">' +
    '<path d="' + CLOUD_D + '" fill="#fff" fill-opacity=".94"/><path d="' + CLOUD_D + '" fill="url(#grainP)"/></svg>' +
    '<div class="ct"><b>' + t + '</b>' + (s ? '<span>' + s + '</span>' : '') + (extra || '') + '</div></div>';
}

const WING = 'M30,15C24,3 8,-1 3,6C-1,12 6,18 30,18C14,20 6,25 9,31C12,36 25,29 30,20Z';
function bfly(c1, c2, cls, style) {
  const w = (flip) => '<svg class="w ' + (flip ? 'wr' : 'wl') + '" viewBox="0 0 30 34"><g' + (flip ? ' transform="translate(30 0) scale(-1 1)"' : '') + '>' +
    '<path d="' + WING + '" fill="' + c1 + '" stroke="#fff" stroke-width="1.4" stroke-linejoin="round"/>' +
    '<circle cx="12" cy="9" r="3" fill="' + c2 + '"/><circle cx="15" cy="26" r="2.2" fill="' + c2 + '"/></g></svg>';
  return '<div class="bf ' + (cls || '') + '" style="' + (style || '') + '"><div class="bfi">' + w(0) + w(1) + '<i class="bb"></i></div></div>';
}
function flowerSVG(c, cc) {
  let p = '';
  for (let i = 0; i < 5; i++) p += '<ellipse cx="20" cy="9" rx="7" ry="10" transform="rotate(' + (i * 72) + ' 20 20)" fill="' + c + '"/>';
  return '<g stroke="#fff" stroke-width="1.1">' + p + '</g><circle cx="20" cy="20" r="6" fill="' + (cc || '#FCE7A2') + '" stroke="#fff" stroke-width="1.1"/>';
}

const IGUANA = '<svg class="igu" viewBox="0 0 122 58" preserveAspectRatio="xMidYMax meet"><g stroke="#fff" stroke-width=".8" stroke-linejoin="round">' +
  '<polygon points="0,40 30,30 28,41" fill="#B4E3BB"/><polygon points="28,41 30,30 50,28" fill="#9ED8A8"/>' +
  '<polygon points="28,41 50,28 48,42" fill="#86C995"/><polygon points="50,28 70,18 75,40" fill="#B4E3BB"/>' +
  '<polygon points="50,28 75,40 48,42" fill="#7DBF8C"/><polygon points="70,18 95,20 75,40" fill="#9ED8A8"/>' +
  '<polygon points="75,40 95,20 98,40" fill="#B4E3BB"/><polygon points="95,20 112,22 98,40" fill="#9ED8A8"/>' +
  '<polygon points="112,22 121,31 98,40" fill="#C6EBCB"/><polygon points="98,40 108,36 104,47" fill="#F5A99F"/>' +
  '<polygon points="60,23 64,12 68,21" fill="#6FB784"/><polygon points="71,19 75,9 79,18" fill="#6FB784"/>' +
  '<polygon points="83,19 87,10 91,19" fill="#6FB784"/><polygon points="54,41 61,41 51,56 45,56" fill="#7DBF8C"/>' +
  '<polygon points="80,40 87,40 93,56 86,56" fill="#7DBF8C"/></g><circle cx="107" cy="27" r="1.8" fill="#2C3442"/></svg>';
const DOLL = '<div class="doll">' + art('skirt', '', 'bottom:0;height:46%') + art('blouse', '', 'bottom:40%;height:40%') + art('headwrap', '', 'bottom:76%;height:24%') + '</div>';

function holdRing(size, stroke) {
  const r = (size - stroke) / 2 - 1, C = (2 * Math.PI * r).toFixed(1), c = size / 2;
  return '<svg class="ring" viewBox="0 0 ' + size + ' ' + size + '" style="--C:' + C + '"><circle cx="' + c + '" cy="' + c + '" r="' + r + '" class="rb" stroke-width="' + stroke + '"/>' +
    '<circle cx="' + c + '" cy="' + c + '" r="' + r + '" class="rp" stroke-width="' + stroke + '" stroke-dasharray="' + C + '" stroke-dashoffset="' + C + '" transform="rotate(-90 ' + c + ' ' + c + ')"/></svg>';
}
function ringSet(el, p, ms) {
  const rp = el.querySelector('.rp'); const C = +rp.getAttribute('stroke-dasharray');
  if (ms != null) rp.style.transition = 'stroke-dashoffset ' + ms + 'ms linear';
  rp.style.strokeDashoffset = (C * (1 - p)).toFixed(1);
}
function burst(m, x, y, colors, n, spread) {
  n = n || 12; spread = spread || 70;
  for (let i = 0; i < n; i++) {
    const s = document.createElement('i');
    const a = Math.random() * Math.PI * 2, d = spread * (0.5 + Math.random() * 0.7);
    s.className = 'bit';
    s.style.cssText = 'left:' + x + 'px;top:' + y + 'px;background:' + colors[i % colors.length] + ';--dx:' + (Math.cos(a) * d).toFixed(1) + 'px;--dy:' + (Math.sin(a) * d - 22).toFixed(1) + 'px;--r:' + rand(-300, 300).toFixed(0) + 'deg;width:' + rand(6, 11).toFixed(1) + 'px;height:' + rand(4, 8).toFixed(1) + 'px';
    m.appendChild(s);
    setTimeout(() => s.remove(), 1150);
  }
}
const reflow = (el) => void el.offsetWidth;

/* ---------- contexto por maqueta: timers que se pausan fuera de pantalla ---------- */
class Ctx {
  constructor(item) { this.item = item; this.ids = []; this.last = -1e9; this.dead = false; }
  get live() { return !this.dead && !this.item.classList.contains('off') && !document.body.classList.contains('still'); }
  after(ms, fn) { const id = setTimeout(() => { if (!this.dead) fn(); }, ms); this.ids.push(id); return id; }
  every(ms, fn) { const id = setInterval(() => { if (this.live) fn(); }, ms); this.ids.push(id); return id; }
  loop(total, steps) { const run = () => steps.forEach(s => this.after(s[0], s[1])); run(); this.every(total, run); }
  touch() { this.last = performance.now(); }
  idle(ms) { return performance.now() - this.last > ms; }
  auto(ms, fn) { this.every(ms, () => { if (this.idle(ms)) fn(); }); }
  clear() { this.dead = true; this.ids.forEach(id => { clearTimeout(id); clearInterval(id); }); }
}

/* botón de mantener presionado (toque o demo automática) */
function makeHold(btn, ctx, ms, onDone) {
  const rp = btn.querySelector('.rp'); const C = +rp.getAttribute('stroke-dasharray');
  let start = 0, raf = 0, busy = false;
  const set = (p) => { rp.style.strokeDashoffset = (C * (1 - p)).toFixed(1); };
  const tick = (t) => {
    if (ctx.dead) return;
    const p = Math.min(1, (t - start) / ms); set(p);
    if (p >= 1) {
      raf = 0; busy = true; btn.classList.remove('pressing'); btn.classList.add('done');
      if (onDone) onDone();
      ctx.after(1500, () => {
        btn.classList.remove('done'); rp.style.transition = 'stroke-dashoffset .3s'; set(0);
        ctx.after(330, () => { rp.style.transition = ''; busy = false; });
      });
      return;
    }
    raf = requestAnimationFrame(tick);
  };
  const down = (e) => {
    if (busy || raf) return;
    if (e) { e.preventDefault(); ctx.touch(); }
    btn.classList.add('pressing'); rp.style.transition = 'none'; start = performance.now(); raf = requestAnimationFrame(tick);
  };
  const up = () => {
    if (busy || !raf) return;
    cancelAnimationFrame(raf); raf = 0; btn.classList.remove('pressing');
    rp.style.transition = 'stroke-dashoffset .35s ease'; set(0);
  };
  btn.addEventListener('pointerdown', down);
  ['pointerup', 'pointerleave', 'pointercancel'].forEach(ev => btn.addEventListener(ev, up));
  return { auto: () => down(null) };
}
/* arrastre horizontal (swipe) */
function onSwipe(el, ctx, cb, onMove) {
  let x0 = null, id = null;
  el.addEventListener('pointerdown', (e) => { if (e.target.closest('button,.choose,.arrow')) return; x0 = e.clientX; id = e.pointerId; ctx.touch(); try { el.setPointerCapture(id); } catch (_) {} });
  el.addEventListener('pointermove', (e) => { if (x0 != null && onMove) onMove(e.clientX - x0); });
  const end = (e) => { if (x0 == null) return; const dx = e.clientX - x0; x0 = null; if (onMove) onMove(null, dx); if (Math.abs(dx) > 40) cb(dx < 0 ? 1 : -1); };
  el.addEventListener('pointerup', end); el.addEventListener('pointercancel', end);
}

/* =========================================================
   CONSTRUCTORES DE MAQUETAS
   ========================================================= */
const B = {};

/* ---------- A. Lenguaje visual ---------- */
const PALS = {
  A1: { name: 'Brisa del Caribe', c: [['Agua', '#A8DADC'], ['Mar', '#7EC4CF'], ['Coral', '#F5A99F'], ['Arena', '#F7E6C4'], ['Menta', '#B9E3C6'], ['Lavanda', '#CDB8E8'], ['Tinta', '#2F3A4A']] },
  A2: { name: 'Atardecer en la muralla', c: [['Cielo', '#CFE3F2'], ['Rosa', '#F6B5C6'], ['Durazno', '#FFC9A9'], ['Mantequilla', '#FBE3A3'], ['Terracota', '#E8A48E'], ['Lila', '#D8C5F0'], ['Tinta', '#4A3142']] },
  A3: { name: 'Jardín de coral', c: [['Laguna', '#A0D8E3'], ['Profundo', '#7BB6D6'], ['Anémona', '#F7B7A3'], ['Espuma', '#FFF1D6'], ['Alga', '#B5E3CB'], ['Coral rosa', '#FFD3DF'], ['Tinta', '#1E3A4C']] }
};
function paletteScene(m, p) {
  const c = p.c.map(x => x[1]);
  m.innerHTML = cam() +
    '<div class="sun" style="background-color:' + c[3] + '"></div>' +
    layer(c[0], { w: 310, h: 130, amp: 10, n: 1.5, seed: 11, flip: true, cls: 'drift', style: 'left:-20px;top:-34px' }) +
    layer(c[5], { w: 310, h: 210, amp: 12, n: 1.7, seed: 3, cls: 'drift d2', style: 'left:-20px;bottom:-12px' }) +
    layer(c[1], { w: 310, h: 162, amp: 11, n: 2.2, seed: 5, cls: 'drift d3', style: 'left:-20px;bottom:-12px' }) +
    layer(c[2], { w: 310, h: 114, amp: 10, n: 2.6, seed: 8, cls: 'drift', style: 'left:-20px;bottom:-12px' }) +
    layer(c[4], { w: 310, h: 70, amp: 8, n: 3, seed: 13, cls: 'drift d2', style: 'left:-20px;bottom:-12px' }) +
    bfly(c[2], c[3], 'hover', 'left:40px;top:236px') + bfly(c[5], c[4], 'hover h2', 'left:196px;top:206px') +
    cloudBox(p.name, 'paleta pastel', '--ink2:' + c[6]);
}
B.A1 = (m) => paletteScene(m, PALS.A1);
B.A2 = (m) => paletteScene(m, PALS.A2);
B.A3 = (m) => paletteScene(m, PALS.A3);
const swatches = (k) => '<div class="sw">' + PALS[k].c.map(x => '<div style="background:' + x[1] + (x[0] === 'Tinta' ? ';color:#fff' : '') + '">' + x[0] + '<small>' + x[1] + '</small></div>').join('') + '</div>';

B.A4 = (m) => {
  m.innerHTML = cam() +
    layer('#F7E6C4', { w: 310, h: 90, amp: 8, n: 2.5, seed: 4, cls: 'drift', style: 'left:-20px;bottom:-10px' }) +
    '<div class="chip glass a4chip">' + ICON('ship', 14) + '<span>1741</span></div>' +
    cloudBox('<span class="serif">Viaje a 1741</span>', 'Toca para empezar', 'top:44px') +
    '<div class="subs"><p>Marzo de 1741. Una enorme flota<br>inglesa llega a la bahía.</p></div>';
};
B.A5 = (m) => {
  const L = [['#CDB8E8', 200, 1.6, 3], ['#A8DADC', 150, 2.1, 5], ['#F5A99F', 104, 2.6, 8], ['#F7E6C4', 62, 3, 13]];
  const half = (flat) => '<div class="half ' + (flat ? 'flat l' : 'r') + '">' +
    L.map((x, i) => layer(x[0], { w: 310, h: x[1], amp: 10, n: x[2], seed: x[3], cls: 'par p' + i, style: 'left:-20px;bottom:-12px' })).join('') +
    art('flowers', 'fl') + '</div>';
  m.innerHTML = cam() + half(true) + half(false) + '<div class="divider"></div><div class="lab l">plano</div><div class="lab r">papel</div>';
};
B.A6 = (m) => {
  m.innerHTML = cam() + '<div class="blobs"><i style="background-color:#F5A99F"></i><i style="background-color:#7EC4CF"></i><i style="background-color:#FCE7A2"></i><i style="background-color:#CDB8E8"></i></div>' +
    bfly('#F5A99F', '#FCE7A2', 'hover', 'left:120px;top:200px') +
    '<div class="gp real"><span class="cost alto">caro</span><div class="gt">' + ICON('play', 20) + '</div><small>blur real</small></div>' +
    '<div class="gp fake glass"><i class="sheen"></i><span class="cost bajo">barato</span><div class="gt">' + ICON('play', 20) + '</div><small>vidrio falso</small></div>';
};

/* ---------- B. Botones y gestos ---------- */
B.B1 = (m, c) => {
  m.innerHTML = cam() + '<div class="hold glass">' + holdRing(84, 5) + '<span class="ic">' + ICON('hand', 30) + '</span><span class="ok">' + ICON('check', 34, 2.8) + '</span></div><div class="ghost-f" style="left:118px;top:378px"></div>';
  const b = m.querySelector('.hold'), g = m.querySelector('.ghost-f');
  const h = makeHold(b, c, 1300, () => burst(m, 135, 392, BITS, 14, 80));
  c.auto(5200, () => { g.classList.add('on'); h.auto(); c.after(1500, () => g.classList.remove('on')); });
};
B.B2 = (m, c) => {
  const cards = [['drum', '#FBD3DC'], ['galleon', '#CFEDEE'], ['blouse', '#E7DCF6']];
  m.innerHTML = cam() + '<div class="deck">' + cards.map(x => '<div class="card paper" style="--pc:' + x[1] + '">' + art(x[0]) + '</div>').join('') + '</div>' +
    '<div class="sw-hint">' + ICON('left', 16, 2.6) + '<i></i>' + ICON('right', 16, 2.6) + '</div>';
  const deck = m.querySelector('.deck');
  const order = () => [...deck.children].reverse().forEach((el, i) => el.style.setProperty('--k', i));
  order();
  const fling = (s) => {
    const el = deck.lastElementChild; el.classList.remove('drag');
    el.style.transform = 'translateX(' + (s * 250) + 'px) rotate(' + (s * 26) + 'deg)';
    c.after(330, () => { el.style.transition = 'none'; el.style.transform = ''; deck.prepend(el); order(); reflow(el); el.style.transition = ''; });
  };
  let x0 = null, dx = 0;
  deck.addEventListener('pointerdown', (e) => { x0 = e.clientX; dx = 0; c.touch(); try { deck.setPointerCapture(e.pointerId); } catch (_) {} deck.lastElementChild.classList.add('drag'); });
  deck.addEventListener('pointermove', (e) => { if (x0 == null) return; dx = e.clientX - x0; deck.lastElementChild.style.transform = 'translateX(' + dx + 'px) rotate(' + (dx / 10) + 'deg)'; });
  const end = () => { if (x0 == null) return; x0 = null; const el = deck.lastElementChild; if (Math.abs(dx) > 55) fling(Math.sign(dx)); else { el.classList.remove('drag'); el.style.transform = ''; } };
  deck.addEventListener('pointerup', end); deck.addEventListener('pointercancel', end);
  c.auto(4200, () => {
    const el = deck.lastElementChild; el.style.transform = 'translateX(-24px) rotate(-3deg)';
    c.after(380, () => fling(-1));
  });
};
B.B3 = (m, c) => {
  m.innerHTML = cam() + '<div class="bubw"><div class="bub"><span>' + ICON('play', 34) + '</span></div></div>';
  const b = m.querySelector('.bub');
  const pop = () => { if (b.classList.contains('popped')) return; b.classList.add('popped'); burst(m, 135, 383, BITS, 16, 86); c.after(1300, () => b.classList.remove('popped')); };
  b.addEventListener('pointerdown', () => { c.touch(); pop(); });
  c.auto(4600, pop);
};
B.B4 = (m, c) => {
  m.innerHTML = cam({ arm: true }) + '<div class="chip glass hint">' + ICON('hand', 16) + ICON('down', 12, 2.6).replace('class="ico"', 'class="ico" style="transform:rotate(180deg)"') + '</div>' +
    '<div class="hi glass">' + holdRing(56, 4) + '<span class="ic">' + ICON('hand', 22) + '</span><span class="ok">' + ICON('check', 26, 2.8) + '</span></div>';
  const pw = m.querySelector('.pw'), hi = m.querySelector('.hi');
  c.loop(6600, [
    [0, () => { pw.classList.remove('up'); hi.classList.remove('on', 'done'); ringSet(hi, 0, 0); }],
    [700, () => pw.classList.add('up')],
    [1350, () => hi.classList.add('on')],
    [1500, () => ringSet(hi, 1, 1200)],
    [2750, () => { hi.classList.add('done'); burst(m, 235, 120, BITS, 10, 50); }],
    [4400, () => { pw.classList.remove('up'); hi.classList.remove('on'); }]
  ]);
};
B.B5 = (m, c) => {
  const T = [['drum', '#F5A99F'], ['galleon', '#A8DADC'], ['blouse', '#CDB8E8']];
  m.innerHTML = cam() + T.map((x, i) => '<button class="tab paper" style="--pc:' + x[1] + ';top:' + (150 + i * 74) + 'px" aria-label="pestaña">' + art(x[0]) + '</button>').join('') +
    '<div class="ribbon paper" style="--pc:#FCE7A2"><b>ES</b></div>';
  const tabs = [...m.querySelectorAll('.tab')], rib = m.querySelector('.ribbon');
  let cur = 0;
  const sel = (i) => { cur = i; tabs.forEach((t, k) => t.classList.toggle('sel', k === i)); };
  tabs.forEach((t, i) => t.addEventListener('click', () => { c.touch(); sel(i); }));
  rib.addEventListener('click', () => { c.touch(); const b = rib.querySelector('b'); b.textContent = b.textContent === 'ES' ? 'EN' : 'ES'; });
  sel(0);
  c.auto(2800, () => sel((cur + 1) % 3));
};
B.B6 = (m, c) => {
  m.innerHTML = cam() +
    layer('#CDB8E8', { w: 310, h: 150, amp: 10, n: 2, seed: 61, cls: 'drift', style: 'left:-20px;bottom:-10px' }) +
    layer('#F5A99F', { w: 310, h: 96, amp: 9, n: 2.6, seed: 62, cls: 'drift d2', style: 'left:-20px;bottom:-10px' }) +
    '<button class="gb pill glass"><i class="sheen"></i>' + ICON('play', 26) + '</button>' +
    '<div class="row">' + ['redo', 'check', 'x'].map(n => '<button class="gb glass"><i class="sheen"></i>' + ICON(n, 22, 2.6) + '</button>').join('') + '</div>';
  const rip = (b, x, y) => { const r = document.createElement('span'); r.className = 'rip'; r.style.left = x + 'px'; r.style.top = y + 'px'; b.appendChild(r); setTimeout(() => r.remove(), 650); };
  m.querySelectorAll('.gb').forEach(b => b.addEventListener('pointerdown', (e) => { c.touch(); const rc = b.getBoundingClientRect(); rip(b, e.clientX - rc.left, e.clientY - rc.top); }));
  const all = [...m.querySelectorAll('.gb')];
  c.auto(3000, () => { const b = all[Math.floor(Math.random() * all.length)]; rip(b, b.offsetWidth / 2, b.offsetHeight / 2); b.style.transform = 'scale(.92)'; c.after(180, () => { b.style.transform = ''; }); });
};
B.B7 = (m, c) => {
  m.innerHTML = cam() + '<div class="tgt glass">' + holdRing(66, 4) + '<span class="ic">' + ICON('star', 26) + '</span><span class="ok">' + ICON('check', 28, 2.8) + '</span></div>' +
    '<div class="cur">' + ICON('hand', 20) + '</div>';
  const cu = m.querySelector('.cur'), t = m.querySelector('.tgt');
  const at = (x, y) => { cu.style.transform = 'translate(' + x + 'px,' + y + 'px)'; };
  c.loop(6800, [
    [0, () => { cu.style.transition = 'none'; at(64, 420); cu.style.opacity = 0; t.classList.remove('hov', 'done'); ringSet(t, 0, 0); reflow(cu); cu.style.transition = ''; }],
    [200, () => { cu.style.opacity = 1; }],
    [500, () => at(110, 300)],
    [1400, () => at(219, 137)],
    [2300, () => { t.classList.add('hov'); ringSet(t, 1, 1000); }],
    [3350, () => { t.classList.add('done'); burst(m, 219, 137, BITS, 12, 60); }],
    [4800, () => { cu.style.opacity = 0; t.classList.remove('hov'); }]
  ]);
};

/* ---------- C. Atracción ---------- */
B.C1 = (m, c) => {
  const R = [['#FFE3B8', 1.0, 6, 1], ['#F7C6C0', 1.09, 7, 2], ['#BFE6EA', 1.18, 6, 3], ['#9FD6DE', 1.28, 8, 4], ['#7FC3D3', 1.4, 7, 5]];
  let rings = '';
  R.forEach((r, i) => {
    const d = 'M-450,-500H720V1000H-450Z' + blobPath(135, 250, 98 * r[1], 168 * r[1], 0.07, r[2], r[3] * 17);
    rings += '<div class="rw" style="--i:' + i + '"><svg viewBox="0 0 270 480"><path d="' + d + '" fill="' + r[0] + '" fill-rule="evenodd"/><path d="' + d + '" fill="url(#grainP)" fill-rule="evenodd"/></svg></div>';
  });
  const weed = (x, h, col, del, flip) => '<svg class="weed" viewBox="0 0 30 140" style="left:' + x + 'px;width:' + (h * 0.21) + 'px;height:' + h + 'px;animation-delay:' + del + 's' + (flip ? ';scale:-1 1' : '') + '"><path d="M14,140C-2,104 22,82 7,52C-1,32 11,13 15,0C24,20 27,40 21,61C31,86 25,112 22,140Z" fill="' + col + '" stroke="#fff" stroke-width="1.2"/></svg>';
  const fish = '<svg class="fish" viewBox="0 0 44 24"><g stroke="#fff" stroke-width=".8" stroke-linejoin="round"><polygon points="0,4 10,12 0,20" fill="#F5A99F"/><polygon points="10,12 24,2 30,12" fill="#FCE7A2"/><polygon points="10,12 30,12 24,22" fill="#F7C98F"/><polygon points="24,2 44,12 30,12" fill="#FFE3B8"/><polygon points="30,12 44,12 24,22" fill="#FCD79A"/></g><circle cx="36" cy="10" r="1.6" fill="#2C3442"/></svg>';
  let bub = '';
  for (let i = 0; i < 7; i++) { const s = rand(6, 14); bub += '<i class="bubl" style="left:' + rand(10, 250).toFixed(0) + 'px;width:' + s + 'px;height:' + s + 'px;animation-delay:' + (-i * 0.9).toFixed(1) + 's;animation-duration:' + rand(5, 8).toFixed(1) + 's"></i>'; }
  m.innerHTML = cam() + rings + fish + bub +
    weed(4, 130, '#B5E3CB', 0) + weed(26, 96, '#9FD6DE', -1.2) + weed(232, 120, '#B5E3CB', -.6, true) + weed(212, 84, '#F7C6C0', -2) +
    '<div class="invite glass">' + ICON('hand', 20) + 'Acércate</div>';
  m.classList.add('empty');
  c.loop(11000, [[0, () => m.classList.add('empty')], [3200, () => m.classList.remove('empty')], [9000, () => m.classList.add('empty')]]);
};
B.C2 = (m, c) => {
  m.innerHTML = cam() +
    '<div class="pup" style="left:8px">' + '<img src="' + ART + 'palm.png" alt="" class="art" style="position:static">' + '</div>' +
    '<div class="pup" style="right:8px;animation-delay:-1.4s">' + '<img src="' + ART + 'palm.png" alt="" class="art" style="position:static;transform:scaleX(-1)">' + '</div>' +
    '<div class="sunhang"><i></i></div>' +
    '<div class="cur l"></div><div class="cur r"></div>' +
    '<div class="val">' + layer('#F5A99F', { w: 290, h: 74, amp: 7, n: 6, seed: 21, flip: true, style: 'left:-10px;top:0' }) + art('garland', 'gar') + '</div>' +
    layer('#F7E6C4', { w: 300, h: 56, amp: 3, n: 1, seed: 23, cls: 'floor', style: 'left:-15px;bottom:-6px' }) +
    '<div class="tap glass">' + ICON('hand', 26) + '</div>';
  const tap = m.querySelector('.tap');
  c.loop(9200, [
    [0, () => m.classList.remove('open')],
    [2100, () => { tap.classList.add('tapped'); burst(m, 135, 254, BITS, 8, 40); }],
    [2400, () => { tap.classList.remove('tapped'); m.classList.add('open'); }],
    [7800, () => m.classList.remove('open')]
  ]);
};
B.C3 = (m, c) => {
  const F = [[8, 54, 110, '#F6B5C6'], [56, 40, 74, '#FCE7A2'], [96, 46, 128, '#CDB8E8'], [150, 40, 86, '#F5A99F'], [190, 52, 118, '#FFD3DF'], [232, 36, 70, '#A8DADC']];
  let fl = '';
  F.forEach((x, i) => {
    const [l, s, h, col] = x;
    fl += '<div class="fl" style="--i:' + i + ';left:' + l + 'px;width:' + s + 'px;height:' + h + 'px"><svg viewBox="0 0 ' + s + ' ' + h + '">' +
      '<path d="M' + (s / 2) + ',' + h + 'C' + (s / 2 - 6) + ',' + (h * .6) + ' ' + (s / 2 + 6) + ',' + (h * .4) + ' ' + (s / 2) + ',' + (s * .7) + '" stroke="#8CCB9C" stroke-width="3" fill="none"/>' +
      '<path d="M' + (s / 2) + ',' + (h * .72) + 'c-14,-4 -20,-16 -16,-24c10,2 16,12 16,24z" fill="#B5E3CB" stroke="#fff"/>' +
      '<g class="head"><svg x="0" y="0" width="' + s + '" height="' + s + '" viewBox="0 0 40 40" overflow="visible">' + flowerSVG(col) + '</svg></g></svg></div>';
  });
  let bf = '';
  const cols = [['#F6B5C6', '#FCE7A2'], ['#A8DADC', '#FFF1D6'], ['#CDB8E8', '#FBD3DC'], ['#FCE7A2', '#F5A99F'], ['#B9E3C6', '#FFF1D6'], ['#F5A99F', '#FCE7A2'], ['#FBD3DC', '#CDB8E8']];
  cols.forEach((cc, i) => { bf += bfly(cc[0], cc[1], 'wait', 'left:' + (30 + i * 32) + 'px;top:' + (360 + (i % 2) * 20) + 'px;--tx:' + rand(-60, 60).toFixed(0) + 'px;--ty:' + rand(-330, -220).toFixed(0) + 'px;--wx:' + rand(-30, 30).toFixed(0) + 'px;--rot:' + rand(-20, 20).toFixed(0) + 'deg;--dl:' + (i * 0.16).toFixed(2) + 's;--dur:' + rand(4, 5.5).toFixed(1) + 's'); });
  m.innerHTML = cam() +
    '<div class="grd">' + layer('#B5E3CB', { w: 310, h: 120, amp: 10, n: 2, seed: 31, style: 'left:-20px;bottom:-12px' }) + fl +
    layer('#9ED8B4', { w: 310, h: 60, amp: 8, n: 3, seed: 32, style: 'left:-20px;bottom:-12px' }) + '</div>' + bf +
    '<div class="invite glass">' + ICON('hand', 20) + 'Toca</div>';
  const bfs = [...m.querySelectorAll('.bf')];
  c.loop(11000, [
    [0, () => { m.classList.remove('open'); bfs.forEach(b => { b.classList.remove('go'); b.classList.add('wait'); }); }],
    [400, () => m.classList.add('open')],
    [1700, () => bfs.forEach(b => { b.classList.remove('wait'); b.classList.add('go'); })]
  ]);
};
B.C4 = (m, c) => {
  const fac = (side, col) => '<div class="fac ' + side + '">' + art('balcony', '', 'top:20px') +
    '<div class="bou" style="left:' + (side === 'l' ? 70 : 20) + 'px;top:24px"></div>' +
    '<div class="win" style="top:190px"></div><div class="bou" style="left:' + (side === 'l' ? 18 : 78) + 'px;top:182px"></div></div>';
  m.innerHTML = cam() + '<div class="street">' + fac('l') + fac('r') + '</div>' + art('garland', 'gar') +
    layer('#E9DCC8', { w: 310, h: 70, amp: 5, n: 4, seed: 41, cls: 'floor', style: 'left:-20px;bottom:-10px' }) +
    '<div class="invite glass">' + ICON('hand', 20) + 'Acércate</div>';
  c.loop(9000, [[0, () => m.classList.remove('open')], [500, () => m.classList.add('open')], [7800, () => m.classList.remove('open')]]);
};

/* ---------- D. Elegir experiencia ---------- */
const EXP = [
  { t: 'Fiesta del Caribe', d: 'Baila con la iguana entre tambores y palmeras.', bc: '#F2A99E' },
  { t: 'Viaje a 1741', d: 'Mira llegar los galeones al castillo de San Felipe.', bc: '#8FCAD3' },
  { t: 'Traje de época', d: 'Viste un traje colonial que se mueve contigo.', bc: '#C4AEE3' }
];
const pop = (inner, l, b, w, h, i, cls) => '<div class="pop ' + (cls || '') + '" style="left:' + l + 'px;bottom:' + b + 'px;width:' + w + 'px;height:' + h + 'px;--i:' + i + '">' + inner + '</div>';
const POPS = [
  () => pop(art('palm'), 6, 88, 56, 96, 0) + pop(art('flowers'), 176, 92, 64, 50, 1) + pop(IGUANA, 74, 40, 104, 50, 2) + pop(art('drum'), 194, 26, 40, 56, 3) + pop(art('maracas'), 16, 22, 42, 50, 4),
  () => pop(art('castle'), 80, 96, 96, 58, 0) + pop(art('cloud'), 12, 104, 56, 30, 1, 'stick') + pop(art('galleon'), 14, 34, 92, 82, 2) + pop(art('cannon'), 168, 30, 66, 40, 3) + pop(art('wave'), 110, 14, 120, 30, 4),
  () => pop(art('garland'), 20, 112, 210, 34, 0) + pop(DOLL, 84, 30, 82, 112, 1) + pop(art('hat'), 10, 30, 70, 44, 2) + pop(art('flowers'), 180, 34, 60, 48, 3) + pop(art('sleeve'), 186, 92, 34, 48, 4)
];
const dotsHTML = (n, k) => '<span class="dots">' + Array.from({ length: n }, (_, i) => '<i' + (i === k ? ' class="on"' : '') + '></i>').join('') + '</span>';

B.D1 = (m, c) => {
  m.innerHTML = cam() + cloudBox(EXP[0].t, EXP[0].d, '', '', dotsHTML(3, 0)) +
    '<button class="arrow l glass" aria-label="anterior">' + ICON('left', 18, 2.6) + '</button><button class="arrow r glass" aria-label="siguiente">' + ICON('right', 18, 2.6) + '</button>' +
    '<div class="stage"><div class="book" style="--bc:' + EXP[0].bc + '"><div class="cover"></div><div class="pg l"><i class="print"></i></div><div class="pg r"><i class="print"></i></div><div class="pops">' + POPS[0]() + '</div><div class="leaf"></div></div></div>' +
    '<div class="choose glass">' + holdRing(48, 4) + '<span class="ic">' + ICON('hand', 20) + '</span><span class="ok">' + ICON('check', 24, 2.8) + '</span></div>';
  const book = m.querySelector('.book'), pops = m.querySelector('.pops'), leaf = m.querySelector('.leaf'), cloud = m.querySelector('.cloud');
  let k = 0, busy = false;
  c.after(250, () => book.classList.add('open'));
  const go = (dir) => {
    if (busy) return; busy = true;
    const nk = (k + dir + 3) % 3;
    book.classList.remove('open');
    cloud.classList.add('swap');
    c.after(280, () => { leaf.className = 'leaf' + (dir < 0 ? ' back' : ''); leaf.style.transition = 'none'; reflow(leaf); leaf.style.transition = ''; leaf.classList.add('go'); });
    c.after(640, () => {
      k = nk; pops.innerHTML = POPS[k](); book.style.setProperty('--bc', EXP[k].bc);
      cloud.querySelector('.ct').innerHTML = '<b>' + EXP[k].t + '</b><span>' + EXP[k].d + '</span>' + dotsHTML(3, k);
      cloud.classList.remove('swap');
    });
    c.after(1010, () => { leaf.style.transition = 'none'; leaf.className = 'leaf'; reflow(leaf); leaf.style.transition = ''; reflow(pops); book.classList.add('open'); });
    c.after(1500, () => { busy = false; });
  };
  m.querySelector('.arrow.l').addEventListener('click', () => { c.touch(); go(-1); });
  m.querySelector('.arrow.r').addEventListener('click', () => { c.touch(); go(1); });
  onSwipe(m.querySelector('.stage'), c, go);
  makeHold(m.querySelector('.choose'), c, 1200, () => { burst(m, 135, 400, BITS, 16, 90); book.classList.add('yay'); c.after(700, () => book.classList.remove('yay')); });
  c.auto(5600, () => go(1));
};

const LAY = [
  [{ c: '#B9E3C6', h: 64, b: 96, s: 31, a: [['palm', 4, 20, 92, 54], ['palm', 176, 20, 84, 48]] },
   { c: '#FCE7A2', h: 46, b: 56, s: 32, a: [['flowers', 140, 26, 46, 60], ['maracas', 24, 28, 44, 40]] },
   { c: '#F5A99F', h: 32, b: 16, s: 33, a: [['IGUANA', 60, 18, 48, 100], ['drum', 166, 16, 48, 36]] }],
  [{ c: '#F7E6C4', h: 44, b: 96, s: 34, a: [['castle', 66, 30, 56, 100]] },
   { c: '#A8DADC', h: 40, b: 56, s: 35, a: [['galleon', 18, 20, 80, 92]] },
   { c: '#7EC4CF', h: 30, b: 16, s: 36, a: [['cannon', 150, 18, 34, 60]] }],
  [{ c: '#FBD3DC', h: 70, b: 96, s: 37, a: [['garland', 8, 46, 26, 214]] },
   { c: '#CDB8E8', h: 44, b: 56, s: 38, a: [['DOLL', 76, 16, 100, 76]] },
   { c: '#FCE7A2', h: 30, b: 16, s: 39, a: [['hat', 14, 14, 34, 56], ['flowers', 168, 14, 40, 50]] }]
];
function layersHTML(k) {
  return LAY[k].map((L, i) => '<div class="ly" style="--i:' + i + ';bottom:' + L.b + 'px">' +
    layer(L.c, { w: 230, h: L.h, amp: 6, n: 2.2 + i * 0.4, seed: L.s }) +
    L.a.map(a => {
      const st = 'left:' + a[1] + 'px;bottom:' + a[2] + 'px;height:' + a[3] + 'px;width:' + a[4] + 'px';
      if (a[0] === 'IGUANA') return '<div style="position:absolute;' + st + '">' + IGUANA.replace('class="igu"', 'class="igu" style="width:100%;height:100%;filter:drop-shadow(0 4px 4px rgba(86,56,36,.26))"') + '</div>';
      if (a[0] === 'DOLL') return '<div style="position:absolute;' + st + '">' + DOLL + '</div>';
      return art(a[0], '', st);
    }).join('') + '</div>').join('');
}
B.D2 = (m, c) => {
  m.innerHTML = cam() + '<div class="hang">' + cloudBox(EXP[0].t, EXP[0].d) + '</div>' +
    '<div class="stage"><div class="book" style="--bc:' + EXP[0].bc + '"><div class="cover"></div><div class="pg l"></div><div class="pg r"></div><div class="pops">' + layersHTML(0) + '</div></div></div>' +
    '<div class="pager"><i class="on"></i><i></i><i></i></div><div class="swipehint"></div>' +
    '<div class="choose glass">' + holdRing(42, 3.5) + '<span class="ic">' + ICON('check', 18, 2.6) + '</span><span class="ok">' + ICON('check', 22, 3) + '</span></div>';
  const book = m.querySelector('.book'), pops = m.querySelector('.pops'), hang = m.querySelector('.hang'), dots = [...m.querySelectorAll('.pager i')], hint = m.querySelector('.swipehint');
  let k = 0, busy = false;
  c.after(250, () => book.classList.add('open'));
  const show = (nk, dir) => {
    if (busy || nk === k) return; busy = true;
    book.classList.remove('open');
    hang.className = 'hang out'; hang.style.transform = 'rotate(' + (dir > 0 ? -70 : 70) + 'deg)';
    c.after(480, () => {
      k = nk; pops.innerHTML = layersHTML(k); book.style.setProperty('--bc', EXP[k].bc);
      dots.forEach((d, i) => d.classList.toggle('on', i === k));
      hang.querySelector('.ct').innerHTML = '<b>' + EXP[k].t + '</b><span>' + EXP[k].d + '</span>';
      hang.style.transition = 'none'; hang.className = 'hang pre'; hang.style.transform = 'rotate(' + (dir > 0 ? 55 : -55) + 'deg)'; reflow(hang);
      hang.style.transition = ''; hang.className = 'hang inn'; hang.style.transform = '';
      reflow(pops); book.classList.add('open');
    });
    c.after(1350, () => { hang.className = 'hang'; busy = false; });
  };
  const go = (dir) => show((k + dir + 3) % 3, dir);
  dots.forEach((d, i) => d.addEventListener('click', () => { c.touch(); show(i, i > k ? 1 : -1); }));
  onSwipe(m.querySelector('.stage'), c, go);
  makeHold(m.querySelector('.choose'), c, 1000, () => burst(m, 247, 455, BITS, 12, 70));
  c.auto(5200, () => { hint.classList.remove('on'); reflow(hint); hint.classList.add('on'); c.after(900, () => go(1)); });
};

/* ---------- E. Durante la experiencia ---------- */
const scene1741 = () =>
  art('cloud', 'flyc c1') + art('cloud', 'flyc c2') + art('cloud', 'flyc c3') +
  layer('#A8DADC', { w: 310, h: 130, amp: 8, n: 2.4, seed: 41, cls: 'drift', style: 'left:-20px;bottom:-12px' }) +
  art('galleon', 'gl') + art('castle', 'cas') +
  layer('#7EC4CF', { w: 310, h: 84, amp: 7, n: 3, seed: 42, cls: 'drift d2', style: 'left:-20px;bottom:-12px' });
const SUBS = [
  'Marzo de 1741.<br>Una enorme flota inglesa llega a la bahía.',
  'Más de ciento ochenta barcos<br>frente a una ciudad amurallada.',
  'Blas de Lezo organiza la defensa<br>desde el castillo de San Felipe.',
  'El humo de los cañones cubre el cielo…',
  '…y Cartagena resiste.'
];
B.E1 = (m, c) => {
  m.innerHTML = cam() + scene1741() + '<div class="subs"><p>' + SUBS[0] + '</p></div>';
  const p = m.querySelector('.subs p'); let i = 0;
  c.every(3800, () => { p.classList.add('hide'); c.after(360, () => { i = (i + 1) % SUBS.length; p.innerHTML = SUBS[i]; p.classList.remove('hide'); }); });
};
B.E2 = (m, c) => {
  m.innerHTML = cam() + scene1741() +
    '<div class="chip glass stat"><span class="ico2">' + ICON('ship', 15) + '</span><span class="bars"><i></i><i></i><i></i><i></i></span><span class="chap"><i class="on"></i><i></i><i></i><i></i></span><span class="prog"><b></b></span></div>' +
    '<div class="exit glass">' + holdRing(34, 3) + '<span class="ic">' + ICON('x', 14, 2.6) + '</span><span class="ok">' + ICON('check', 16, 2.8) + '</span></div>';
  const ch = [...m.querySelectorAll('.chap i')]; let n = 0;
  c.every(6000, () => { n = (n + 1) % 4; ch.forEach((d, i) => d.classList.toggle('on', i <= n)); });
  makeHold(m.querySelector('.exit'), c, 1000, null);
};
B.E3 = (m, c) => {
  m.innerHTML = cam() + '<svg class="ghost" viewBox="0 0 270 480"><path d="' + BODY_D + '"/></svg>' +
    '<div class="chev">' + ICON('down', 22, 3) + ICON('down', 22, 3) + ICON('down', 22, 3) + '</div>' +
    '<div class="chip glass st"><span class="ic">' + ICON('steps', 15) + 'Acércate</span><span class="ok">' + ICON('check', 18, 2.8) + '</span></div>';
  c.loop(10000, [
    [0, () => m.classList.remove('far', 'in', 'fine')],
    [2400, () => m.classList.add('far')],
    [5000, () => { m.classList.remove('far'); m.classList.add('in'); }],
    [6200, () => m.classList.add('fine')]
  ]);
};
B.E4 = (m, c) => {
  const card = '<div class="ccard"><div class="sunc"></div>' +
    layer('#BFE6EA', { w: 270, h: 160, amp: 9, n: 2, seed: 51, style: 'left:0;bottom:0' }) +
    art('galleon', '', 'left:70px;top:262px;width:130px') +
    layer('#8FCAD3', { w: 270, h: 110, amp: 8, n: 2.7, seed: 52, style: 'left:0;bottom:0' }) +
    layer('#7BB6D6', { w: 270, h: 60, amp: 6, n: 3.2, seed: 53, style: 'left:0;bottom:0' }) +
    '<div class="ttl"><small>Capítulo II</small><b>El asedio</b></div></div>';
  const strip = (i) => '<div class="st s' + i + '"' + (i === 0 ? ' style="left:0"' : '') + '><div class="face"><div class="cnt" style="left:' + (-i * 67.5) + 'px">' + card + '</div></div>' + (i < 3 ? strip(i + 1) : '') + '</div>';
  m.innerHTML = cam() + art('garland', 'garT') + '<div class="acc fold hid">' + strip(0) + '</div>';
  const acc = m.querySelector('.acc');
  c.loop(7600, [
    [0, () => { acc.classList.add('fold', 'hid'); }],
    [700, () => { acc.classList.remove('hid'); }],
    [800, () => acc.classList.remove('fold')],
    [4300, () => acc.classList.add('fold')],
    [5150, () => acc.classList.add('hid')]
  ]);
};
B.E5 = (m, c) => {
  const scA = '<div class="sc scA">' + art('garland', 'garT') + art('palm', 'palmL') + art('palm', 'palmR') + art('flowers', 'flB') + '</div>';
  const scB = '<div class="sc scB">' + scene1741() + '</div>';
  const W = [['#BFE6EA', 0], ['#8FCAD3', .12], ['#FFF1D6', .24]];
  m.innerHTML = cam() + scA + scB + W.map((w, i) => layer(w[0], { w: 310, h: 560, amp: 14, n: 1.6 + i * .4, seed: 70 + i, band: true, cls: 'wv', style: '--dl:' + w[1] + 's' })).join('') +
    '<div class="chip glass lab">' + ICON('ship', 14) + '<span>siguiente escena</span></div>';
  const wv = [...m.querySelectorAll('.wv')];
  c.loop(6000, [
    [0, () => { wv.forEach(w => { w.classList.remove('run'); reflow(w); w.classList.add('run'); }); }],
    [1250, () => m.classList.toggle('sB')]
  ]);
};
B.E6 = (m, c) => {
  m.innerHTML = cam() +
    '<div class="hng" style="left:12px;width:84px;--L:64px">' + '<img src="' + ART + 'hat.png" alt="" class="art" style="position:relative">' + '</div>' +
    '<div class="hng b" style="left:178px;width:82px;--L:30px">' + '<img src="' + ART + 'cloud.png" alt="" class="art" style="position:relative">' + '</div>' +
    '<div class="hng c" style="left:226px;width:30px;--L:110px">' + '<img src="' + ART + 'heart.png" alt="" class="art" style="position:relative">' + '</div>' +
    layer('#A8DADC', { w: 320, h: 120, amp: 9, n: 2.3, seed: 81, cls: 'drift', style: 'left:-25px;bottom:-12px' }) +
    art('galleon', 'gl') +
    layer('#7EC4CF', { w: 320, h: 80, amp: 8, n: 3, seed: 82, cls: 'drift d2', style: 'left:-25px;bottom:-12px' }) +
    '<div class="stick">' + '<img src="' + ART + 'palm.png" alt="" class="art" style="position:relative">' + '</div>';
  const st = m.querySelector('.stick');
  c.loop(7000, [[600, () => st.classList.add('in')], [4600, () => st.classList.remove('in')]]);
};

/* ---------- F. Foto ---------- */
B.F1 = (m, c) => {
  m.innerHTML = cam() + '<div class="base"></div><div class="cd">' +
    [['3', '#F5A99F'], ['2', '#FCE7A2'], ['1', '#B9E3C6']].map(x => '<div class="num paper" style="--pc:' + x[1] + '">' + x[0] + '</div>').join('') +
    '</div><div class="pips"><i></i><i></i><i></i></div><div class="flash"></div>';
  const n = [...m.querySelectorAll('.num')], p = [...m.querySelectorAll('.pips i')], fl = m.querySelector('.flash');
  const reset = () => { n.forEach(x => { x.style.transition = 'none'; x.classList.remove('up', 'gone'); reflow(x); x.style.transition = ''; }); p.forEach(x => x.classList.remove('off')); fl.classList.remove('on'); };
  c.loop(6200, [
    [0, reset],
    [300, () => n[0].classList.add('up')],
    [1300, () => { n[0].classList.add('gone'); n[1].classList.add('up'); p[2].classList.add('off'); }],
    [2300, () => { n[1].classList.add('gone'); n[2].classList.add('up'); p[1].classList.add('off'); }],
    [3300, () => { n[2].classList.add('gone'); p[0].classList.add('off'); fl.classList.remove('on'); reflow(fl); fl.classList.add('on'); }]
  ]);
};
B.F2 = (m, c) => {
  const cols = ['#F5A99F', '#FCE7A2', '#A8DADC', '#CDB8E8', '#FBD3DC', '#B9E3C6', '#FFC9A9', '#BFE6EA'];
  let pets = '';
  for (let i = 0; i < 8; i++) {
    const a = i * Math.PI / 4, a1 = a - 0.44, a2 = a + 0.44, R = 700;
    const d = 'M135,240L' + (135 + Math.cos(a1) * R).toFixed(0) + ',' + (240 + Math.sin(a1) * R).toFixed(0) + 'L' + (135 + Math.cos(a2) * R).toFixed(0) + ',' + (240 + Math.sin(a2) * R).toFixed(0) + 'Z';
    pets += '<svg class="pet" viewBox="0 0 270 480" style="--dx:' + (Math.cos(a) * 340).toFixed(0) + 'px;--dy:' + (Math.sin(a) * 340).toFixed(0) + 'px"><path d="' + d + '" fill="' + cols[i] + '"/><path d="' + d + '" fill="url(#grainP)"/></svg>';
  }
  m.innerHTML = cam() + pets + '<div class="flash"></div><div class="shot"><div class="cam"></div>' + personSVG() + '</div>';
  const fl = m.querySelector('.flash'), shot = m.querySelector('.shot');
  m.classList.add('open');
  c.loop(5600, [
    [0, () => shot.classList.remove('on')],
    [1500, () => { m.classList.add('snap'); m.classList.remove('open'); }],
    [1850, () => { fl.classList.remove('on'); reflow(fl); fl.classList.add('on'); }],
    [2100, () => { m.classList.remove('snap'); m.classList.add('open'); }],
    [2800, () => shot.classList.add('on')]
  ]);
};
B.F3 = (m, c) => {
  m.innerHTML = cam() + '<div class="dim"></div>' +
    '<svg class="line" viewBox="0 0 270 60"><path d="M-5,40 Q135,62 275,40" stroke="rgba(255,255,255,.85)" stroke-width="1.5" fill="none"/></svg>' +
    '<div class="pola paper"><div class="ph"><div class="cam"></div>' + personSVG({ vb: '45 110 180 180' }) + art('garland', '', 'left:-10px;top:-6px;width:170px') + art('palm', '', 'left:-26px;top:40px;width:60px') + '</div><i class="clip"></i><div class="cap">Cartagena · 2026</div></div>' +
    '<button class="tok paper redo" aria-label="repetir"><span class="ic">' + ICON('redo', 24, 2.6) + '</span></button>' +
    '<div class="tok paper yes">' + holdRing(62, 4) + '<span class="ic">' + ICON('check', 26, 2.8) + '</span><span class="ok">' + ICON('check', 30, 3) + '</span></div>';
  const po = m.querySelector('.pola');
  const h = makeHold(m.querySelector('.tok.yes'), c, 1100, () => burst(m, 181, 403, BITS, 14, 70));
  c.loop(9000, [
    [0, () => { po.className = 'pola paper'; m.classList.remove('ask'); }],
    [300, () => po.classList.add('in')],
    [2100, () => { po.className = 'pola paper sw'; m.classList.add('ask'); }],
    [4200, () => { if (c.idle(4000)) h.auto(); }]
  ]);
  m.querySelector('.tok.redo').addEventListener('click', () => { c.touch(); po.className = 'pola paper'; m.classList.remove('ask'); reflow(po); po.classList.add('in'); c.after(1800, () => { po.className = 'pola paper sw'; m.classList.add('ask'); }); });
};
function qrSVG(seed) {
  const N = 21, r = rng(seed); let d = '';
  const finder = (x, y) => 'M' + x + ',' + y + 'h7v7h-7zM' + (x + 1) + ',' + (y + 1) + 'v5h5v-5zM' + (x + 2) + ',' + (y + 2) + 'h3v3h-3z';
  const inF = (x, y) => (x < 8 && y < 8) || (x > 12 && y < 8) || (x < 8 && y > 12);
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) if (!inF(x, y) && r() > 0.52) d += 'M' + x + ',' + y + 'h1v1h-1z';
  return '<svg viewBox="-1 -1 23 23" shape-rendering="crispEdges"><rect x="-1" y="-1" width="23" height="23" fill="#fff"/><path d="' + finder(0, 0) + finder(14, 0) + finder(0, 14) + '" fill="#2C3442" fill-rule="evenodd"/><path d="' + d + '" fill="#2C3442"/></svg>';
}
B.F4 = (m, c) => {
  m.innerHTML = cam() + '<div class="dim"></div>' +
    '<div class="qrc"><div class="qb paper"><div class="qr">' + qrSVG(7) + '<i class="beam"></i></div></div>' +
    '<div class="qt"><div class="fr paper"><span class="phone">' + ICON('phone', 30, 2) + '</span>Escanea</div><div class="bk paper">' + bfly('#FBD3DC', '#FCE7A2', '', 'position:relative') + '</div></div>' +
    '<div class="timer glass">' + holdRing(30, 3) + '</div></div>';
  const tm = m.querySelector('.timer .rp');
  tm.style.strokeDashoffset = '0';
  c.loop(9500, [
    [0, () => { m.classList.remove('open'); tm.style.animation = 'none'; reflow(tm); tm.style.animation = ''; }],
    [700, () => m.classList.add('open')],
    [8400, () => m.classList.remove('open')]
  ]);
};

/* ---------- G. Encuesta y despedida ---------- */
function faceSVG(k) {
  const mouths = ['<path d="M8 17.2q4-4.2 8 0"/>', '<path d="M8.5 16h7"/>', '<path d="M8 14.5q4 3.8 8 0"/>', '<path d="M7.5 13.5q4.5 6.5 9 0z" fill="#2C3442"/>'];
  const brows = k === 0 ? '<path d="M7 8.8l3-1.2M17 8.8l-3-1.2"/>' : '';
  return '<svg viewBox="0 0 24 24" fill="none" stroke="#2C3442" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"><circle cx="9" cy="10.5" r="1.2" fill="#2C3442" stroke="none"/><circle cx="15" cy="10.5" r="1.2" fill="#2C3442" stroke="none"/>' + brows + mouths[k] + '</svg>';
}
B.G1 = (m, c) => {
  const C = ['#F5A99F', '#FCE7A2', '#A8DADC', '#B9E3C6'];
  m.innerHTML = cam() + cloudBox('¿Te gustó?', '') + '<div class="tray glass">' + C.map((col, i) => '<button class="chipf paper" style="--pc:' + col + ';left:' + (15 + i * 56) + 'px" aria-label="cara ' + (i + 1) + '">' + faceSVG(i) + '</button>').join('') + '</div>';
  const tray = m.querySelector('.tray'), chips = [...m.querySelectorAll('.chipf')];
  const pick = (i) => {
    chips.forEach((ch, k) => ch.classList.toggle('sel', k === i)); tray.classList.add('chosen');
    const x = 14 + 15 + i * 56 + 25;
    for (let h = 0; h < 4; h++) c.after(h * 140, () => { const e = document.createElement('i'); e.className = 'heartf'; e.style.cssText = 'left:' + x + 'px;top:340px;--hx:' + rand(-30, 30).toFixed(0) + 'px'; e.innerHTML = ICON('heart', 16, 0); m.appendChild(e); setTimeout(() => e.remove(), 1700); });
    c.after(2600, () => { tray.classList.remove('chosen'); chips.forEach(ch => ch.classList.remove('sel')); });
  };
  chips.forEach((ch, i) => ch.addEventListener('click', () => { c.touch(); pick(i); }));
  c.auto(4400, () => pick(2 + Math.floor(Math.random() * 2)));
};
function starSVG(l, d) {
  let s = '';
  const P = [];
  for (let i = 0; i < 10; i++) { const a = -Math.PI / 2 + i * Math.PI / 5, r = i % 2 ? 19 : 46; P.push([50 + Math.cos(a) * r, 52 + Math.sin(a) * r]); }
  for (let i = 0; i < 10; i++) { const p = P[i], q = P[(i + 1) % 10]; s += '<polygon points="50,52 ' + f1(p) + ' ' + f1(q) + '" fill="' + (i % 2 ? d : l) + '"/>'; }
  return '<g stroke="#fff" stroke-width="1.6" stroke-linejoin="round">' + s + '</g>';
}
B.G2 = (m, c) => {
  m.innerHTML = cam() + cloudBox('¿Qué tal?', '') + '<div class="tray glass">' + [0, 1, 2, 3].map(i => '<button class="star" style="left:' + (11 + i * 56) + 'px" aria-label="' + (i + 1) + ' estrellas"><span class="in"><svg viewBox="0 0 100 100">' + starSVG('#F2ECE3', '#E2D9CC') + '</svg><svg class="b" viewBox="0 0 100 100">' + starSVG('#FCE7A2', '#F7C98F') + '</svg></span></button>').join('') + '</div>';
  const st = [...m.querySelectorAll('.star')];
  const set = (n) => st.forEach((s, i) => { s.style.setProperty('--d', (i < n ? i * 0.09 : (3 - i) * 0.05) + 's'); s.classList.toggle('on', i < n); if (i === n - 1) c.after(i * 90 + 300, () => burst(m, 14 + 11 + i * 56 + 26, 374, ['#FCE7A2', '#F7C98F', '#FFF1D6'], 8, 40)); });
  st.forEach((s, i) => s.addEventListener('click', () => { c.touch(); set(i + 1); }));
  const seq = [4, 2, 3, 0]; let j = 0;
  c.auto(2600, () => { set(seq[j]); j = (j + 1) % seq.length; });
};
B.G3 = (m, c) => {
  const cols = [['#F6B5C6', '#FCE7A2'], ['#A8DADC', '#FFF1D6'], ['#CDB8E8', '#FBD3DC'], ['#FCE7A2', '#F5A99F'], ['#B9E3C6', '#FFF1D6'], ['#F5A99F', '#FCE7A2'], ['#FBD3DC', '#CDB8E8'], ['#BFE6EA', '#FFF1D6'], ['#FFC9A9', '#FBD3DC'], ['#D8C5F0', '#FCE7A2']];
  let bf = '';
  cols.forEach((cc, i) => { bf += bfly(cc[0], cc[1], 'wait', 'left:' + (90 + (i % 5) * 18) + 'px;top:' + (400 + (i % 2) * 8) + 'px;--tx:' + rand(-170, 170).toFixed(0) + 'px;--ty:' + rand(-520, -420).toFixed(0) + 'px;--wx:' + rand(-40, 40).toFixed(0) + 'px;--rot:' + rand(-25, 25).toFixed(0) + 'deg;--dl:' + (i * 0.22).toFixed(2) + 's;--dur:' + rand(4.5, 6).toFixed(1) + 's;--end:0;z-index:7'); });
  m.innerHTML = cam() + bf +
    '<div class="pocket"><svg viewBox="0 0 160 84"><path d="M4,26L80,16L156,26L156,82L80,74L4,82Z" fill="#F2A99E"/><path d="M10,23Q45,10 80,19L80,71Q45,62 10,75Z" fill="#FFFBF4"/><path d="M150,23Q115,10 80,19L80,71Q115,62 150,75Z" fill="#F8EFE2"/><path d="M10,23Q45,10 80,19L80,71Q45,62 10,75ZM150,23Q115,10 80,19L80,71Q115,62 150,75Z" fill="url(#grainP)"/><path d="M22,34Q48,26 70,31M22,44Q48,36 70,41M90,31Q112,26 138,34M90,41Q112,36 138,44" stroke="#E6D8C4" stroke-width="1.5" fill="none"/><path d="M80,19V71" stroke="#E0CFB8" stroke-width="1.5"/></svg></div>' +
    cloudBox('¡Gracias!', 'Hasta pronto', 'top:30px', '', '<span style="color:#EE8CA2;margin-top:4px">' + ICON('heart', 14, 0) + '</span>');
  const bfs = [...m.querySelectorAll('.bf')];
  c.loop(10000, [
    [0, () => { m.classList.remove('thanks', 'bye'); bfs.forEach(b => { b.classList.remove('go'); b.classList.add('wait'); }); }],
    [400, () => m.classList.add('thanks')],
    [900, () => bfs.forEach(b => { b.classList.remove('wait'); b.classList.add('go'); })],
    [6200, () => m.classList.add('bye')],
    [8800, () => m.classList.remove('thanks')]
  ]);
};

/* ---------- H. Idioma, consentimiento y distancia ---------- */
B.H1 = (m, c) => {
  const pen = (cls, x, col, t, s) => '<button class="pen ' + cls + '" style="left:' + x + 'px"><svg viewBox="0 0 74 104"><path d="M2,0H72V102L37,80L2,102Z" fill="' + col + '" stroke="#fff" stroke-width="2"/><path d="M2,0H72V102L37,80L2,102Z" fill="url(#grainP)"/></svg><span>' + t + '</span><small>' + s + '</small></button>';
  m.innerHTML = cam() + '<svg class="cord" viewBox="0 0 270 90"><path d="M-5,48 Q135,82 275,48" stroke="rgba(255,255,255,.9)" stroke-width="1.5" fill="none"/></svg>' +
    pen('a', 36, '#F5A99F', 'ES', 'Español') + pen('b', 160, '#A8DADC', 'EN', 'English');
  const P = [...m.querySelectorAll('.pen')];
  const pick = (i) => {
    P[i].classList.add('pick'); P[1 - i].classList.add('fold');
    c.after(2600, () => P.forEach(p => p.classList.remove('pick', 'fold')));
  };
  P.forEach((p, i) => p.addEventListener('click', () => { c.touch(); if (!p.classList.contains('pick')) pick(i); }));
  let j = 0;
  c.auto(4200, () => { pick(j); j = 1 - j; });
};
function camSVG() {
  const L = '#E7DCF6', M = '#D8C5F0', D = '#C4AEE3';
  let lens = '';
  for (let i = 0; i < 8; i++) { const a1 = i * Math.PI / 4, a2 = a1 + Math.PI / 4; lens += '<polygon points="50,52 ' + (50 + Math.cos(a1) * 18).toFixed(1) + ',' + (52 + Math.sin(a1) * 18).toFixed(1) + ' ' + (50 + Math.cos(a2) * 18).toFixed(1) + ',' + (52 + Math.sin(a2) * 18).toFixed(1) + '" fill="' + (i % 2 ? '#A8DADC' : '#BFE6EA') + '"/>'; }
  return '<svg viewBox="0 0 100 82"><g stroke="#fff" stroke-width="1.2" stroke-linejoin="round">' +
    '<polygon points="30,10 62,10 68,22 24,22" fill="' + M + '"/><polygon points="30,10 46,10 46,22 24,22" fill="' + L + '"/>' +
    '<polygon points="2,22 98,22 50,52" fill="' + L + '"/><polygon points="98,22 98,80 50,52" fill="' + M + '"/>' +
    '<polygon points="98,80 2,80 50,52" fill="' + D + '"/><polygon points="2,80 2,22 50,52" fill="' + M + '"/>' +
    '<polygon points="76,28 90,28 90,36 76,36" fill="#FCE7A2"/>' + lens + '</g><circle cx="50" cy="52" r="6" fill="#2C3442"/><circle cx="47.5" cy="49.5" r="1.8" fill="#fff"/></svg>';
}
B.H2 = (m, c) => {
  m.innerHTML = cam() + '<div class="camh">' + camSVG() + '<div class="tag"><b class="paper">¿Foto?</b></div></div>' +
    '<button class="tok paper no" aria-label="no"><span class="ic">' + ICON('x', 22, 2.6) + '</span></button>' +
    '<div class="tok paper yes">' + holdRing(70, 4) + '<span class="ic">' + ICON('cam', 26, 2.2) + '</span><span class="ok">' + ICON('check', 30, 3) + '</span></div>' +
    '<div class="note">La foto es solo para ti</div>';
  const camh = m.querySelector('.camh');
  const h = makeHold(m.querySelector('.tok.yes'), c, 1200, () => { burst(m, 183, 411, BITS, 14, 70); camh.style.animation = 'none'; reflow(camh); camh.style.animation = ''; });
  m.querySelector('.tok.no').addEventListener('click', () => c.touch());
  c.auto(5000, () => h.auto());
};
B.H3 = (m, c) => {
  const foot = '<svg viewBox="0 0 24 24" width="20" height="20" fill="currentColor"><path d="' + IC.steps.match(/d="([^"]+)"/)[1] + '"/></svg>';
  const F = [[118, 400], [140, 368], [120, 338]];
  m.innerHTML = cam() + '<div class="zone"></div>' + F.map(p => '<span class="fp" style="left:' + p[0] + 'px;top:' + p[1] + 'px">' + foot + '</span>').join('') +
    '<div class="chip glass cnt3">' + ICON('steps', 15) + '<span class="dts"><i></i><i></i><i></i></span><span class="ok">' + ICON('check', 16, 2.8) + '</span></div>';
  const pw = m.querySelector('.pw'), fp = [...m.querySelectorAll('.fp')], dt = [...m.querySelectorAll('.dts i')];
  const S = ['scale(1.36) translateY(22px)', 'scale(1.24) translateY(14px)', 'scale(1.12) translateY(6px)', 'none'];
  const step = (k) => { pw.style.transform = S[k]; fp.forEach((f, i) => f.classList.toggle('on', i < k)); dt.forEach((d, i) => d.classList.toggle('on', i < k)); };
  c.loop(8200, [
    [0, () => { m.classList.remove('ok'); pw.style.transition = 'none'; step(0); reflow(pw); pw.style.transition = ''; }],
    [1200, () => step(1)], [2300, () => step(2)], [3400, () => step(3)],
    [4100, () => m.classList.add('ok')]
  ]);
};

/* =========================================================
   CATÁLOGO DE IDEAS
   ========================================================= */
const SECTIONS = [
  ['A', 'Lenguaje visual', 'Paletas pastel, tipografía, papel y vidrio. La base que comparten todas las pantallas.'],
  ['B', 'Botones y gestos', 'Poco texto: iconos, movimiento y gestos. Estas maquetas se pueden tocar o arrastrar (y hacen una demo sola si no las tocas).'],
  ['C', 'Pantalla de atracción', 'Lo que se ve cuando no hay nadie delante. Debe invitar casi sin palabras.'],
  ['D', 'Elegir experiencia', 'Libro pop-up en la franja de abajo; la persona se ve en el centro; arriba una nube con la descripción. Usa las flechas, desliza el libro o mantén el botón de abajo.'],
  ['E', 'Durante la experiencia', 'Subtítulos de película, estado mínimo, presencia y transiciones de papel.'],
  ['F', 'Foto', 'Cuenta regresiva, destello, revisión en polaroid y QR.'],
  ['G', 'Encuesta y despedida', 'Una sola pregunta, respuesta con un toque, despedida que vuela.'],
  ['H', 'Idioma, consentimiento y distancia', 'Pasos del flujo que no estaban en la lista: ES/EN, permiso de foto y “da 3 pasos atrás”.']
];
const ITEMS = [
  { id: 'A1', t: 'Paleta “Brisa del Caribe”', d: 'Agua, coral y arena: la más luminosa y la más “Caribe”. Buena para la Fiesta.', x: swatches('A1'), u: 'Colores como variables USS (<code>--mm-coral</code>…) en el tema de UI Toolkit y un <code>ScriptableObject</code> con los mismos valores para los materiales. Los PNG actuales se pueden re-exportar en pastel o teñir con el color del material.', c: 'bajo' },
  { id: 'A2', t: 'Paleta “Atardecer en la muralla”', d: 'Durazno, rosa y lila: cálida y romántica, combina con piedra y balcones.', x: swatches('A2'), u: 'Igual que A1. Se puede cambiar de paleta por experiencia con solo cambiar la hoja de estilos (<code>styleSheets</code>) del documento raíz.', c: 'bajo' },
  { id: 'A3', t: 'Paleta “Jardín de coral”', d: 'Laguna, alga y anémona: fresca y marina; encaja con el portal submarino (C1) y con 1741.', x: swatches('A3'), u: 'Igual que A1.', c: 'bajo' },
  { id: 'A4', t: 'Tipografía y tamaños', d: 'Títulos en sans redondeada; la historia en serif; subtítulos en sans seminegrita. Máximo ~7 palabras por pantalla fuera de los subtítulos.', x: '<table class="mini-t"><tr><td>Título nube</td><td>64 px @1080</td></tr><tr><td>Texto nube</td><td>42 px</td></tr><tr><td>Subtítulo</td><td>50 px, 2 líneas, ≤42 car.</td></tr><tr><td>Chip</td><td>40 px</td></tr></table>', u: 'UI Toolkit + Font Asset SDF (Text Core). Linux no trae Segoe ni SF: hay que empaquetar fuentes libres, p. ej. <b>Nunito</b> o <b>Baloo 2</b> (títulos) y <b>Lora</b> (historia), licencia OFL; atlas solo con glifos ES/EN.', c: 'bajo' },
  { id: 'A5', t: 'Papel: grano y sombra entre capas', d: 'Izquierda: capas planas. Derecha: las mismas con grano y sombra suave entre capas, con paralaje leve. La diferencia es todo el estilo.', u: 'Grano y sombra <b>horneados en el PNG</b> (la sombra va como alfa suave dentro del mismo sprite, con margen). Cada capa = 1 quad de un atlas; el paralaje es mover transformadas. Nada de sombras en tiempo real.', c: 'bajo' },
  { id: 'A6', t: 'Vidrio: real vs. falso', d: 'Arriba, desenfoque real del fondo. Abajo, vidrio falso: degradado blanco translúcido, borde brillante, grano y un brillo que barre. A esta escala casi no se distinguen.', u: 'Blur real = copiar la cámara a un RT de 1/8 y 2 pasadas Kawase por frame (~2–4 ms en la HD 400, <b>alto</b>). Vidrio falso = sprite 9-slice con degradado 20–60 % alfa y borde claro, un draw call. Intermedio: difuminar una copia de 64×114 px de la cámara solo 2 veces por segundo y usarla de fondo de los paneles.', c: 'bajo', fake: true },

  { id: 'B1', t: 'Mantener presionado con anillo', d: 'Un solo botón grande con icono; el anillo se llena mientras mantienes (1,3 s) y estalla en confeti de papel. Evita toques accidentales.', u: 'VisualElement circular; el anillo con <code>generateVisualContent</code> + <code>Painter2D.Arc</code>. El mismo progreso sirve para “mano encima del botón” (dwell) con la visión. Confeti = 12–16 quads en pool, sin física.', c: 'bajo' },
  { id: 'B2', t: 'Tarjeta de papel deslizable', d: 'Mazo de tarjetas con el arte; arrastra a un lado para pasar. Sin texto: el dibujo dice qué es.', u: 'VisualElements con <code>style.translate</code>/<code>rotate</code> y eventos <code>PointerMove</code>; al soltar, un tween corto en Update. Con visión: mano que se mueve rápido de lado = swipe.', c: 'bajo' },
  { id: 'B3', t: 'Burbuja grande de tocar', d: 'Pompa de jabón con brillo que flota; al tocarla revienta en papelitos. Muy obvia para niños.', u: 'Quad con shader unlit de 3 degradados radiales + borde (o PNG de 256 px pre-pintado). Estallido = escala + fade + partículas de papel en pool.', c: 'bajo' },
  { id: 'B4', t: '“Levanta la mano”', d: 'Al subir la mano aparece un indicador que la sigue y se llena; al completarse, confirma. Nada que tocar.', u: 'La visión ya da muñeca y hombro: muñeca por encima del hombro durante 1,2 s = “sí”. El indicador sigue la muñeca (coordenadas de visión → UI, con suavizado). Sin costo de GPU extra.', c: 'bajo' },
  { id: 'B5', t: 'Pestañas de papel', d: 'Pestañas en el borde con el dibujo de cada opción; la elegida sale un poco más. Arriba, un marcapáginas ES/EN (tócalo).', u: 'VisualElements con 9-slice de papel (sombra horneada) y <code>transition</code> de <code>translate</code> en USS (funciona en Unity 6). El marcapáginas oscila con <code>rotate</code> y <code>transform-origin</code> arriba.', c: 'bajo' },
  { id: 'B6', t: 'Botones de vidrio', d: 'Píldora y círculos de vidrio con un destello que barre; ondita al tocar. Solo iconos: repetir, listo, salir.', u: 'Vidrio falso (9-slice) + brillo como segundo sprite que se traslada dentro de un elemento con <code>overflow: hidden</code> y <code>border-radius</code>. Sin blur.', c: 'bajo', fake: true },
  { id: 'B7', t: 'Puntero de mano en el aire', d: 'Para el TV de 75″ donde no se toca: un cursor sigue la mano; al quedarse 1 s sobre un botón, se activa.', u: 'Cursor = muñeca suavizada (filtro One-Euro) proyectada a pantalla; dwell de 1 s con el anillo de B1. Mostrar el cursor solo cuando la mano está levantada.', c: 'bajo' },

  { id: 'C1', t: 'Portal submarino de papel', d: 'Sin nadie: el portal de capas onduladas está casi cerrado y dice “Acércate”. Al llegar alguien, las capas se abren alrededor de la persona; algas, burbujas y un pez de papel.', u: '5 quads con PNG de anillo (borde ondulado + sombra horneada; 540×960 basta) que escalan desde el centro; algas con shader de vértices (<code>pos.x += sin(_Time.y·f + pos.y)·amp·uv.y</code>). Ojo: 5 capas alfa a pantalla completa = overdraw; recortarlas como mallas con hueco lo baja.', c: 'medio' },
  { id: 'C2', t: 'Teatrino de papel con telón', d: 'Telón rosado, guirnalda y palmeras títere en palitos. Una mano invita a tocar; el telón se recoge y aparece la persona en escena.', u: 'Telón = 2 quads con PNG de tela que escalan en X desde el borde (o malla de 8 columnas que “arruga” en el shader). Palmeras con el shader de balanceo anclado abajo.', c: 'bajo' },
  { id: 'C3', t: 'Jardín que brota', d: 'Flores de papel se despliegan desde abajo y suelta mariposas que salen volando de la página.', u: 'Flores = sprites con pivote en la base; “desplegar” = escala Y 0→1 con rebote (imita la rotación 3D). Mariposa = 2 quads con escala X oscilante + ruta Bézier en script; 10 mariposas = 20 quads.', c: 'bajo' },
  { id: 'C4', t: 'Calle de balcones pop-up', d: 'Dos fachadas coloniales se despliegan como un libro, con balcones y buganvilla; la guirnalda cae y se mece.', u: 'Fachadas = quads con malla trapezoidal (perspectiva falsa en cámara ortográfica) que se abren desde el borde. Buganvilla horneada en el PNG. Guirnalda con shader de balanceo.', c: 'bajo' },

  { id: 'D1', t: 'Libro pop-up con figuras', d: 'Figuras de papel (palmera, iguana low-poly, galeón, castillo, traje) se levantan al abrir la página; la hoja pasa con flechas o swipe; la nube cambia el texto. Mantener abajo para elegir.', u: 'Libro 3D real en la franja inferior (cámara en perspectiva o capa propia): páginas y figuras son quads con pivote en la base que rotan en X 0°→90°, pocos vértices. Hoja que pasa = malla 10×2 curvada en el shader de vértices. Nube = VisualElement con PNG + texto.', c: 'medio' },
  { id: 'D2', t: 'Libro túnel con nube colgante', d: 'Cada página son 3 capas de paisaje recortado que se levantan de atrás hacia adelante. La nube cuelga de dos hilos como marioneta y se va y vuelve al cambiar.', u: 'Igual que D1 pero con 3 PNG anchos (paisaje + arte) por página = 3 draw calls. Nube colgante = VisualElement con <code>rotate</code> desde arriba y péndulo amortiguado en script.', c: 'bajo' },

  { id: 'E1', t: 'Subtítulos de película', d: 'Abajo y centrados, 1–2 líneas, blanco con sombra sobre un degradado oscuro suave. Nubes que vuelan hacia la cámara y galeón meciéndose.', u: 'Label de UI Toolkit con <code>-unity-text-outline</code> fino + PNG de degradado 1×64 detrás. Textos ES/EN con marcas de tiempo sincronizadas con la narración. Nubes = quads que escalan (sin partículas).', c: 'bajo' },
  { id: 'E2', t: 'Chip de estado mínimo', d: 'Arriba: icono de la experiencia, barras de voz (narración sonando), capítulos y una línea de progreso. Salir: mantener la ✕.', u: 'Chip de vidrio falso; barras escaladas por el RMS del AudioSource (<code>GetOutputData</code> cada 3 frames). Salir con el hold de B1 en pequeño.', c: 'bajo', fake: true },
  { id: 'E3', t: 'Indicador “hay alguien / acércate”', d: 'Silueta guía punteada; si la persona está lejos, flechas suaves; al encajar, la guía se pone verde y desaparece.', u: 'Silueta guía = PNG de contorno; el estado sale de la visión (altura de hombros-caderas en píxeles vs. la calibrada).', c: 'bajo' },
  { id: 'E4', t: 'Transición acordeón de papel', d: 'Una tarjeta de capítulo se despliega en acordeón, se queda un momento y se vuelve a plegar hacia el borde.', u: 'Render de la tarjeta a una textura y 4 quads con pivotes alternos que rotan en Y; sombreado por ángulo en el shader. Solo dura ~1 s.', c: 'medio' },
  { id: 'E5', t: 'Transición de olas de papel', d: 'Tres olas de papel suben, tapan la pantalla y, mientras tapan, cambia la escena (Fiesta → 1741).', u: '3 quads con PNG de ola (bordes ondulados arriba y abajo) que suben con easing; la escena se cambia oculta. Sirve para tapar cargas.', c: 'bajo' },
  { id: 'E6', t: 'Marionetas y teatro de papel', d: 'Sombrero, nube y corazón cuelgan de hilos y se mecen; el galeón se balancea; una palmera entra en un palito desde el lado.', u: 'Un solo shader “títere”: rotación alrededor de un pivote superior (colgante) o inferior (palito) con <code>sin(_Time)</code>; parámetros por color de vértice o <code>MaterialPropertyBlock</code>. Cero CPU.', c: 'bajo' },

  { id: 'F1', t: 'Cuenta regresiva de papel', d: '3-2-1 en tarjetas que se levantan desde una bisagra y caen hacia atrás, sobre la cabeza (no tapan la cara). Al final, destello.', u: 'Tarjetas = quads con pivote abajo que rotan en X (o escala Y en ortográfica). Destello = quad blanco con alfa 1→0 en 0,3 s. La foto se toma del frame de cámara, no del render.', c: 'bajo' },
  { id: 'F2', t: 'Obturador de pétalos', d: 'Ocho pétalos de papel se cierran en espiral como un diafragma, destello, y se abren; la miniatura salta a la esquina.', u: '8 triángulos en una sola malla; el shader los traslada/rota con un parámetro <code>_Open</code> 0→1. Un draw call.', c: 'bajo' },
  { id: 'F3', t: 'Polaroid de papel colgada', d: 'La foto cae y queda colgada de una pinza, meciéndose. Debajo, dos fichas: repetir (toque) y listo (mantener).', u: 'Captura → Texture2D en un VisualElement con marco PNG; caída + péndulo amortiguado en script. Fondo atenuado con un quad negro al 35 % (sin blur).', c: 'bajo' },
  { id: 'F4', t: 'QR en tarjeta que se abre', d: 'Una tarjeta doblada se abre hacia arriba y muestra el QR; un rayo lo recorre y el reloj de esquina se vacía. Una sola palabra: “Escanea”.', u: 'QR generado en C# (p. ej. QRCoder, MIT) a Texture2D 256 px con filtro Point; la mitad superior rota en X. Anillo de tiempo con <code>Painter2D</code>.', c: 'bajo' },

  { id: 'G1', t: 'Fichas de caras', d: 'Cuatro fichas de papel con caras; la elegida salta, gira y suelta corazones.', u: '4 VisualElements con PNG de cara; el giro se imita con escala X 1→−1→1. Corazones = 4 elementos con tween.', c: 'bajo' },
  { id: 'G2', t: 'Estrellas de origami', d: 'Cuatro estrellas facetadas, grises; al tocar, las primeras N se dan vuelta y quedan doradas.', u: 'PNG facetado en 2 versiones (gris/color); el giro es escala X 1→0→1 cambiando el sprite a la mitad. Cero 3D.', c: 'bajo' },
  { id: 'G3', t: 'Despedida con mariposas', d: 'Una nube dice “¡Gracias!” y una bandada de mariposas de papel sale de un bolsillo y vuela fuera de la pantalla.', u: 'Pool de 10–12 mariposas como en C3 con rutas Bézier hacia fuera; luego fundido a la pantalla de atracción.', c: 'bajo' },

  { id: 'H1', t: 'Idioma en banderines', d: 'Dos banderines colgados de un cordel, ES y EN; el elegido se columpia y el otro se pliega.', u: 'VisualElements con <code>transform-origin</code> arriba y péndulo en script; cordel con <code>Painter2D</code>. También vale levantar la mano del lado del banderín (B4).', c: 'bajo' },
  { id: 'H2', t: 'Consentimiento de foto', d: 'Cámara low-poly de papel con una etiqueta “¿Foto?”. ✕ con un toque; ✓ manteniendo (evita aceptar por accidente). Texto de ejemplo.', u: 'PNG facetado + dos fichas (toque / hold). Si dicen que no, la experiencia sigue sin cabina de fotos.', c: 'bajo' },
  { id: 'H3', t: '“Da 3 pasos atrás”', d: 'Huellas que aparecen una a una, tres puntos que se llenan y una zona en el piso que se pone verde cuando la persona entra completa.', u: 'Huellas = sprites en secuencia; se avanza cuando la visión confirma el cuerpo completo dentro del cuadro (no por tiempo). La escala de la silueta aquí es ilustrativa.', c: 'bajo' }
];

/* =========================================================
   RENDER, VISIBILIDAD, MOVIMIENTO Y RESPUESTAS
   ========================================================= */
const KEY = 'mm-galeria-votos';
let votes = {};
try { votes = JSON.parse(localStorage.getItem(KEY) || '{}') || {}; } catch (_) { votes = {}; }
const save = () => { try { localStorage.setItem(KEY, JSON.stringify(votes)); } catch (_) {} };

const io = 'IntersectionObserver' in window ? new IntersectionObserver((ents) => {
  ents.forEach(e => e.target.classList.toggle('off', !e.isIntersecting));
}, { rootMargin: '120px 0px' }) : null;

function mount(el, it) {
  if (el._ctx) el._ctx.clear();
  const m = el.querySelector('.mock');
  m.className = 'mock'; m.innerHTML = '';
  const ctx = new Ctx(el); el._ctx = ctx;
  try { B[it.id](m, ctx); } catch (e) { console.error(it.id, e); m.innerHTML = '<p class="err">Error en ' + it.id + '</p>'; }
}
function voteHTML(id) {
  const v = votes[id] || {};
  return '<div class="vote" data-id="' + id + '">' +
    [['si', 'Sí'], ['no', 'No'], ['cambiar', 'Cambiar']].map(b => '<button type="button" data-v="' + b[0] + '" aria-pressed="' + (v.v === b[0]) + '">' + b[1] + '</button>').join('') +
    '<input type="text" placeholder="nota (opcional)" value="' + (v.n || '').replace(/"/g, '&quot;') + '" aria-label="nota para ' + id + '"></div>';
}
function render() {
  const gal = document.getElementById('gal'), toc = document.getElementById('toc');
  SECTIONS.forEach(([k, t, intro]) => {
    const a = document.createElement('a'); a.href = '#sec-' + k; a.innerHTML = '<b>' + k + '</b>' + t; toc.appendChild(a);
    const sec = document.createElement('section'); sec.id = 'sec-' + k;
    sec.innerHTML = '<h2><span>' + k + '</span>' + t + '</h2>' + (intro ? '<p class="intro">' + intro + '</p>' : '') + '<div class="grid"></div>';
    const grid = sec.querySelector('.grid');
    ITEMS.filter(it => it.id[0] === k).forEach(it => {
      const el = document.createElement('article'); el.className = 'item off'; el.id = it.id;
      el.innerHTML = '<header><span class="id">' + it.id + '</span><h3>' + it.t + '</h3><button class="rep" type="button" title="Repetir animación" aria-label="Repetir animación">↻</button></header>' +
        '<div class="frame"><div class="mock" data-m="' + it.id + '"></div></div>' +
        '<p class="desc">' + it.d + '</p>' + (it.x || '') +
        '<p class="unity"><b>En Unity:</b> ' + it.u + ' <span class="cost ' + it.c + '">costo ' + it.c + '</span>' + (it.fake ? '<span class="cost fake">blur falso</span>' : '') + '</p>' +
        voteHTML(it.id);
      grid.appendChild(el);
      mount(el, it);
      el.querySelector('.rep').addEventListener('click', () => mount(el, it));
      if (io) io.observe(el); else el.classList.remove('off');
    });
    gal.appendChild(sec);
  });
}
function summary() {
  const parts = [];
  ITEMS.forEach(it => {
    const v = votes[it.id]; if (!v || (!v.v && !v.n)) return;
    const word = v.v === 'si' ? 'sí' : (v.v || 'nota');
    parts.push(it.id + ' ' + word + (v.n ? ': ' + v.n : ''));
  });
  return parts;
}
function updateBar() {
  const p = summary();
  document.getElementById('cnt').textContent = p.length + (p.length === 1 ? ' respuesta' : ' respuestas');
  document.getElementById('sum').textContent = p.length ? p.join(', ') : 'Marca Sí / No / Cambiar en las maquetas…';
}
function wireVotes() {
  document.getElementById('gal').addEventListener('click', (e) => {
    const b = e.target.closest('.vote button'); if (!b) return;
    const box = b.parentElement, id = box.dataset.id, v = votes[id] || {};
    v.v = v.v === b.dataset.v ? '' : b.dataset.v; votes[id] = v;
    box.querySelectorAll('button').forEach(x => x.setAttribute('aria-pressed', String(x.dataset.v === v.v)));
    if (v.v === 'cambiar') box.querySelector('input').focus();
    save(); updateBar();
  });
  document.getElementById('gal').addEventListener('input', (e) => {
    const inp = e.target.closest('.vote input'); if (!inp) return;
    const id = inp.parentElement.dataset.id, v = votes[id] || {};
    v.n = inp.value.trim(); votes[id] = v; save(); updateBar();
  });
  document.getElementById('copy').addEventListener('click', () => {
    const txt = summary().join(', ');
    const btn = document.getElementById('copy');
    const done = () => { btn.textContent = '¡Copiado!'; setTimeout(() => { btn.textContent = 'Copiar'; }, 1400); };
    if (!txt) return;
    if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(txt).then(done, () => fallback(txt, done));
    else fallback(txt, done);
  });
  document.getElementById('clear').addEventListener('click', () => {
    if (!confirm('¿Borrar todas tus respuestas?')) return;
    votes = {}; save();
    document.querySelectorAll('.vote').forEach(box => { box.querySelectorAll('button').forEach(x => x.setAttribute('aria-pressed', 'false')); box.querySelector('input').value = ''; });
    updateBar();
  });
}
function fallback(txt, done) {
  const ta = document.createElement('textarea'); ta.value = txt; ta.style.cssText = 'position:fixed;opacity:0';
  document.body.appendChild(ta); ta.select();
  try { document.execCommand('copy'); done(); } catch (_) { prompt('Copia tu respuesta:', txt); }
  ta.remove();
}
function wireMotion() {
  const btn = document.getElementById('motion');
  const mq = window.matchMedia ? window.matchMedia('(prefers-reduced-motion: reduce)') : null;
  const set = (still) => { document.body.classList.toggle('still', still); btn.textContent = still ? '▶ Animar' : '⏸ Pausar animaciones'; };
  set(!!(mq && mq.matches));
  btn.addEventListener('click', () => set(!document.body.classList.contains('still')));
  if (mq && mq.addEventListener) mq.addEventListener('change', (e) => set(e.matches));
}

document.addEventListener('error', (e) => { if (e.target && e.target.tagName === 'IMG') e.target.classList.add('missing'); }, true);
render();
wireVotes();
wireMotion();
updateBar();
})();
