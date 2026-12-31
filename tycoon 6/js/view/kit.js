// Les modèles sont calculés, jamais importés : formes simples, bords doux, couleurs par sommet.
(function (TF) {
  'use strict';
  const hex = c => typeof c === 'number' ? [(c >> 16 & 255) / 255, (c >> 8 & 255) / 255, (c & 255) / 255] : c;
  const MAT = { matte: 0, gloss: 1, metal: 2, glow: 3, water: 4, tint: 5, tintGloss: 6, tintMetal: 7, tintGlow: 8 };
  class Forme {
    constructor() { this.v = []; this.M = TF.mat(0, 0, 0); this.stack = []; }
    data() { return new Float32Array(this.v); }
    at(x, y, z, ry = 0, s = 1, rx = 0, rz = 0) { this.stack.push(this.M); this.M = TF.mul(this.M, TF.mat(x, y, z, ry, s, rx, rz)); return this; }
    end() { this.M = this.stack.pop(); return this; }
    put(p, n, c, m) {
      const M = this.M, v = this.v;
      let a = M[0] * n[0] + M[1] * n[1] + M[2] * n[2], b = M[4] * n[0] + M[5] * n[1] + M[6] * n[2], d = M[8] * n[0] + M[9] * n[1] + M[10] * n[2];
      const l = Math.hypot(a, b, d) || 1;
      v.push(M[0] * p[0] + M[1] * p[1] + M[2] * p[2] + M[3], M[4] * p[0] + M[5] * p[1] + M[6] * p[2] + M[7], M[8] * p[0] + M[9] * p[1] + M[10] * p[2] + M[11], a / l, b / l, d / l, c[0], c[1], c[2], m);
    }
    quad(a, b, c, d, na, nb, nc, nd, col, m) { for (const [p, n] of [[a, na], [b, nb], [c, nc], [a, na], [c, nc], [d, nd]]) this.put(p, n, col, m); }

    // Boîte posée sur y, bords arrondis de rayon r.
    box(x, y, z, w, h, d, col, m = 0, r = Math.min(w, h, d) * 0.16) {
      col = hex(col);
      const H = [w / 2, h / 2, d / 2], C = [x, y + h / 2, z];
      r = Math.min(r, ...H.map(v => v * 0.98));
      const g = r > 0.012 ? [[-1, -1], [-1, 0], [1, 0], [1, 1]] : [[-1, 0], [1, 0]];
      for (let ax = 0; ax < 3; ax++) for (const s of [-1, 1]) {
        const b = (ax + 1) % 3, c = (ax + 2) % 3, P = [], N = [];
        for (const [i, e] of g) for (const [j, q] of g) {
          const n = [0, 0, 0]; n[ax] = s; n[b] = e; n[c] = q;
          const l = Math.hypot(...n); for (let k = 0; k < 3; k++) n[k] /= l;
          const p = [0, 0, 0]; p[ax] = s * (H[ax] - r); p[b] = i * (H[b] - r); p[c] = j * (H[c] - r);
          for (let k = 0; k < 3; k++) p[k] += n[k] * r + C[k];
          if (g.length === 2) p[ax] = C[ax] + s * H[ax], p[b] = C[b] + i * H[b], p[c] = C[c] + j * H[c];
          P.push(p); N.push(n);
        }
        const k = g.length;
        for (let i = 0; i < k - 1; i++) for (let j = 0; j < k - 1; j++) { const a = i * k + j, e = [a, a + 1, a + k + 1, a + k]; this.quad(...e.map(q => P[q]), ...e.map(q => N[q]), col, m); }
      }
      return this;
    }
    // Suite de sections ovales [y, rx, rz, décalage z] reliées ; les cassures nettes restent nettes.
    loft(x, z, sec, col, m = 0, seg = 18, flat = false) {
      col = hex(col);
      const ring = s => Array.from({ length: seg + 1 }, (_, k) => { const a = k / seg * Math.PI * 2; return [x + Math.cos(a) * s[1], s[0], z + (s[3] || 0) + Math.sin(a) * s[2]]; });
      const rings = sec.map(ring), slope = sec.slice(1).map((s, i) => { const o = sec[i], dy = s[0] - o[0], dr = (s[1] + s[2] - o[1] - o[2]) / 2, l = Math.hypot(dy, dr) || 1; return [dy / l, -dr / l]; });
      const nor = (i, end) => {
        const a = slope[i], b = slope[i + (end ? 1 : -1)];
        if (flat || !b || a[0] * b[0] + a[1] * b[1] < 0.55) return a;
        const l = Math.hypot(a[0] + b[0], a[1] + b[1]) || 1; return [(a[0] + b[0]) / l, (a[1] + b[1]) / l];
      };
      for (let i = 0; i < slope.length; i++) {
        const n0 = nor(i, false), n1 = nor(i, true), s0 = sec[i], s1 = sec[i + 1];
        for (let k = 0; k < seg; k++) {
          const f = (j, n, s) => { const a = j / seg * Math.PI * 2, ex = Math.cos(a) * (s[2] || 1e-3), ez = Math.sin(a) * (s[1] || 1e-3), l = Math.hypot(ex, ez) || 1; return [ex / l * n[0], n[1], ez / l * n[0]]; };
          this.quad(rings[i][k], rings[i][k + 1], rings[i + 1][k + 1], rings[i + 1][k], f(k, n0, s0), f(k + 1, n0, s0), f(k + 1, n1, s1), f(k, n1, s1), col, m);
        }
      }
      return this;
    }
    cyl(x, y, z, r0, r1, h, col, m = 0, seg = 18, cap = Math.min(0.05, h * 0.3, r1 * 0.4)) {
      return this.loft(x, z, [[y, r0, r0], [y + h - cap, r1, r1], [y + h, Math.max(0, r1 - cap), Math.max(0, r1 - cap)], [y + h, 0, 0]], col, m, seg);
    }
    cone(x, y, z, r, h, col, m = 0, seg = 14) { return this.loft(x, z, [[y, r * 0.2, r * 0.2], [y, r, r], [y + h, 0, 0]], col, m, seg); }
    ball(x, y, z, rx, ry, rz, col, m = 0, seg = 14) {
      const n = Math.max(5, seg >> 1), s = [];
      for (let k = 0; k <= n; k++) { const a = -Math.PI / 2 + k / n * Math.PI; s.push([y + Math.sin(a) * ry, Math.cos(a) * rx, Math.cos(a) * rz]); }
      return this.loft(x, z, s, col, m, seg);
    }
    // Anneau : tube de rayon t autour d'un ovale couché dans le plan xz.
    ring(x, y, z, rx, rz, t, col, m = 0, seg = 26, ty = t, from = 0, to = 1) {
      col = hex(col);
      const P = (a, b) => [x + Math.cos(a) * (rx + Math.cos(b) * t), y + Math.sin(b) * ty, z + Math.sin(a) * (rz + Math.cos(b) * t)], N = (a, b) => [Math.cos(a) * Math.cos(b), Math.sin(b), Math.sin(a) * Math.cos(b)];
      for (let i = 0; i < seg; i++) for (let j = 0; j < 8; j++) {
        const a = (from + (to - from) * i / seg) * Math.PI * 2, c = (from + (to - from) * (i + 1) / seg) * Math.PI * 2, b = j / 8 * Math.PI * 2, d = (j + 1) / 8 * Math.PI * 2;
        this.quad(P(a, b), P(c, b), P(c, d), P(a, d), N(a, b), N(c, b), N(c, d), N(a, d), col, m);
      }
      return this;
    }
    rod(a, b, r, col, m = 0, seg = 8) {   // barre entre deux points
      const d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], l = Math.hypot(...d), ry = Math.atan2(d[0], d[2]), rx = Math.acos(d[1] / l);
      return this.at(a[0], a[1], a[2], ry, 1, rx).cyl(0, 0, 0, r, r, l, col, m, seg, 0.001).end();
    }
    pipe(points, r, col, m = 0) { for (let i = 1; i < points.length; i++) { this.rod(points[i - 1], points[i], r, col, m, 10); this.ball(...points[i], r, r, r, col, m, 10); } return this; }
    // Profil extrudé le long d'une ligne du sol : tapis, rails.
    strip(line, half, y0, y1, col, m = 0, from = 0, to = line.length, off = 0) {
      col = hex(col);
      const n = Math.max(1, Math.ceil((to - from) / 0.9)), P = [];
      const D = [...new Set([...Array(n + 1).keys()].map(k => from + (to - from) * k / n).concat(line.d.filter(d => d > from && d < to)))].sort((a, b) => a - b);
      for (const d of D) { const q = line.at(d + 1e-4); P.push([[q.x - q.dz * (off - half), q.z + q.dx * (off - half)], [q.x - q.dz * (off + half), q.z + q.dx * (off + half)], [-q.dz, q.dx]]); }
      for (let i = 1; i < P.length; i++) {
        const [a, b, n0] = P[i - 1], [c, d, n1] = P[i], up = [0, 1, 0], s = n => [n[0], 0, n[1]], t = n => [-n[0], 0, -n[1]];
        this.quad([a[0], y1, a[1]], [b[0], y1, b[1]], [d[0], y1, d[1]], [c[0], y1, c[1]], up, up, up, up, col, m);
        this.quad([b[0], y0, b[1]], [b[0], y1, b[1]], [d[0], y1, d[1]], [d[0], y0, d[1]], s(n0), s(n0), s(n1), s(n1), col, m);
        this.quad([a[0], y0, a[1]], [a[0], y1, a[1]], [c[0], y1, c[1]], [c[0], y0, c[1]], t(n0), t(n0), t(n1), t(n1), col, m);
      }
      return this;
    }
  }
  Object.assign(TF, { Forme, MAT, hex });
})(globalThis.TF = globalThis.TF || {});
