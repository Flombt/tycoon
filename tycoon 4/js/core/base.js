// Socle générique porté du paquet com.flo.mobile-tycoon (FixedStepper, RoadPath, RevisionStore, HudText).
(function (T) {
  'use strict';

  // Runtime/FixedStepper.cs : 30 Hz, rattrapage limité à huit pas par image.
  T.FixedStepper = class {
    constructor(step) { this.step = step; this.acc = 0; }
    get alpha() { return this.acc / T.STEP; }
    advance(delta, paused, run) {
      if (paused) { this.acc = 0; return; }
      this.acc = Math.min(this.acc + delta, 8 * T.STEP);
      while (this.acc >= T.STEP) { run(); this.acc -= T.STEP; }
    }
  };

  // Runtime/RoadPath.cs : même tracé pour la simulation et pour le décor.
  T.RoadPath = class {
    constructor(points, radius) {
      const out = [points[0].slice()];
      const add = p => { const q = out[out.length - 1]; if ((q[0] - p[0]) ** 2 + (q[1] - p[1]) ** 2 > 1e-5) out.push(p); };
      const mix = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t];
      for (let i = 1; i < points.length - 1; i++) {
        const c = points[i], inc = [points[i - 1][0] - c[0], points[i - 1][1] - c[1]], o = [points[i + 1][0] - c[0], points[i + 1][1] - c[1]];
        const li = Math.hypot(inc[0], inc[1]), lo = Math.hypot(o[0], o[1]), inset = Math.min(radius, 0.499 * Math.min(li, lo));
        const a = [c[0] + inc[0] / li * inset, c[1] + inc[1] / li * inset], b = [c[0] + o[0] / lo * inset, c[1] + o[1] / lo * inset];
        for (let k = 0; k <= 12; k++) { const t = k / 12; add(mix(mix(a, c, t), mix(c, b, t), t)); }
      }
      add(points[points.length - 1]);
      this.points = out;
      this.dist = [0];
      for (let i = 1; i < out.length; i++) this.dist.push(this.dist[i - 1] + Math.hypot(out[i][0] - out[i - 1][0], out[i][1] - out[i - 1][1]));
      this.length = this.dist[this.dist.length - 1];
    }
    at(d) {
      const D = this.dist, P = this.points;
      if (d <= 0) return [P[0][0] + d, P[0][1]];
      if (d >= this.length) return P[P.length - 1].slice();
      let lo = 0, hi = D.length - 1;
      while (hi - lo > 1) { const m = (lo + hi) >> 1; if (D[m] <= d) lo = m; else hi = m; }
      const t = (d - D[lo]) / (D[hi] - D[lo]);
      return [P[lo][0] + (P[hi][0] - P[lo][0]) * t, P[lo][1] + (P[hi][1] - P[lo][1]) * t];
    }
    // angle de lacet : 0 quand le tapis avance vers +x
    yaw(d) { const a = this.at(d - 0.3), b = this.at(d + 0.3); return Math.atan2(-(b[1] - a[1]), b[0] - a[0]); }
    // distance du point le plus proche sur le tracé
    locate(x, z) {
      let best = 0, gap = Infinity;
      for (let d = 0; d <= this.length; d += 0.05) { const p = this.at(d), g = (p[0] - x) ** 2 + (p[1] - z) ** 2; if (g < gap) { gap = g; best = d; } }
      return best;
    }
  };

  T.crc32 = function (text) {
    let crc = 0xffffffff;
    for (let i = 0; i < text.length; i++) {
      const c = text.charCodeAt(i);
      for (const b of [c & 255, c >> 8]) {
        crc ^= b;
        for (let k = 0; k < 8; k++) crc = crc & 1 ? 0xedb88320 ^ (crc >>> 1) : crc >>> 1;
      }
    }
    return (~crc >>> 0).toString(16).padStart(8, '0');
  };

  // Core/RevisionStore.cs : deux emplacements alternés, numéro de révision et somme de contrôle.
  T.RevisionStore = class {
    constructor(storage, name) { this.box = storage; this.name = name; this.revision = 0; this.active = -1; this.recovered = false; }
    slot(i) { return 'thock.' + this.name + (i ? '.b' : '.a'); }
    decode(raw) {
      const cut = raw.indexOf('\n'), tag = raw.slice(0, cut).split(' '), body = raw.slice(cut + 1);
      if (cut < 0 || tag.length !== 4 || tag[0] !== 'TYCOONPARK' || tag[1] !== '1' || !/^\d+$/.test(tag[2]) || T.crc32(body) !== tag[3]) throw new Error('Sauvegarde incomplète.');
      return { revision: +tag[2], body };
    }
    load(open) {
      let best = null, failed = false;
      this.revision = 0; this.active = -1;
      for (let i = 0; i < 2; i++) {
        const raw = this.box.getItem(this.slot(i));
        if (raw === null) continue;
        try {
          const d = this.decode(raw);
          if (d.revision <= this.revision) continue;
          best = open(d.body); this.active = i; this.revision = d.revision;
        } catch (e) { failed = true; }
      }
      this.recovered = failed;
      return best;
    }
    // Un autre onglet a écrit entre-temps : on ne l'écrase pas.
    foreign() {
      for (let i = 0; i < 2; i++) {
        const raw = this.box.getItem(this.slot(i));
        if (raw !== null) try { if (this.decode(raw).revision > this.revision) return true; } catch (e) { /* copie abîmée */ }
      }
      return false;
    }
    save(body) {
      if (this.foreign()) return false;
      const slot = this.active === 0 ? 1 : 0, next = this.revision + 1;
      this.box.setItem(this.slot(slot), 'TYCOONPARK 1 ' + next + ' ' + T.crc32(body) + '\n' + body);
      this.decode(this.box.getItem(this.slot(slot)));
      this.active = slot; this.revision = next;
      return true;
    }
    clear() { for (let i = 0; i < 2; i++) this.box.removeItem(this.slot(i)); this.revision = 0; this.active = -1; }
  };

  // Park/Interface/HudText.cs : nombres à la française, espace fine insécable.
  const UNITS = ['', '', ' M', ' Md', ' T', ' Qa', ' Qi', ' Sx', ' Sp', ' Oc', ' No', ' Dc'];
  T.coins = function (n) {
    n = Math.floor(n + 1e-9);
    if (n < 1e6) return String(n).replace(/\B(?=(\d{3})+$)/g, '\u202f');
    let k = 0;
    while (n >= 1000 && k < UNITS.length - 1) { n /= 1000; k++; }
    const digits = n >= 100 ? 0 : n >= 10 ? 1 : 2, f = 10 ** digits;
    return (Math.floor(n * f) / f).toFixed(digits).replace(/\.?0+$/, m => digits ? '' : m).replace('.', ',') + UNITS[k];
  };
  T.decimal = (n, d = 1) => n.toFixed(d).replace(/\.0+$/, '').replace('.', ',');

  // Range un rectangle dans une vue de w × h en l'écartant le moins possible des rectangles occupés ; null s'il n'y a pas de place.
  T.settle = function (x, y, rw, rh, w, h, busy) {
    const gap = 6, put = (a, b) => { a = Math.max(gap, Math.min(w - gap - rw, a)); b = Math.max(gap, Math.min(h - gap - rh, b)); return busy.some(o => a < o[2] + gap - 0.01 && a + rw > o[0] - gap + 0.01 && b < o[3] + gap - 0.01 && b + rh > o[1] - gap + 0.01) ? null : [a, b]; };
    if (rw + 2 * gap > w || rh + 2 * gap > h) return null;
    const free = put(x, y); if (free) return free;
    let best = null, near = Infinity; const xs = [x], ys = [y];
    for (const o of busy) { xs.push(o[0] - gap - rw, o[2] + gap); ys.push(o[1] - gap - rh, o[3] + gap); }
    for (const a of xs) for (const b of ys) { const p = put(a, b); if (p) { const d = Math.hypot(p[0] - x, p[1] - y); if (d < near) { near = d; best = p; } } }
    return best;
  };
  T.clamp = (v, a, b) => v < a ? a : v > b ? b : v;
  T.lerp = (a, b, t) => a + (b - a) * t;
  T.random = function (seed) {      // mulberry32 : parties rejouables
    let a = seed >>> 0;
    return { get state() { return a; }, next() { a = (a + 0x6d2b79f5) >>> 0; let t = a; t = Math.imul(t ^ t >>> 15, t | 1); t ^= t + Math.imul(t ^ t >>> 7, t | 61); return ((t ^ t >>> 14) >>> 0) / 4294967296; } };
  };
})(globalThis.T = globalThis.T || {});
