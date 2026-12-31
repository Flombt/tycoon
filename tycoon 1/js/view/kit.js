// Le kit de formes : tient le rôle de l'atelier Blender du dépôt. Tout le décor est bâti ici, à l'exécution, sans fichier de modèle.
// Arêtes toujours cassées, peu de couleurs par objet, volumes francs : les règles de style du dépôt.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const rgb = h => typeof h === 'string' ? [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16) / 255) : h;
  const mix = (a, b, t) => { a = rgb(a); b = rgb(b); return a.map((v, i) => v + (b[i] - v) * t); };

  // Matière : tint = prend la couleur de l'instance, glow = lumineux, gloss = brillant, sway = feuillage.
  class Mesh {
    constructor() { this.v = []; this.i = []; this.color = [1, 1, 1]; this.mat = [0, 0, 0, 0]; this.ox = this.oy = this.oz = 0; this.c = 1; this.s = 0; }
    get count() { return this.v.length / 14; }
    paint(color, o = {}) { this.color = color ? rgb(color) : [1, 1, 1]; this.mat = [o.tint ? 1 : 0, o.glow || 0, o.gloss || 0, o.sway || 0]; return this; }
    // Repère local : tout ce qui suit est posé en (x, y, z), tourné de « turn » radians.
    at(x = 0, y = 0, z = 0, turn = 0) { this.ox = x; this.oy = y; this.oz = z; this.c = Math.cos(turn); this.s = Math.sin(turn); return this; }
    vertex(x, y, z, nx, ny, nz) {
      const l = Math.hypot(nx, ny, nz) || 1; nx /= l; ny /= l; nz /= l;
      this.v.push(this.ox + x * this.c - z * this.s, this.oy + y, this.oz + x * this.s + z * this.c, nx * this.c - nz * this.s, ny, nx * this.s + nz * this.c, ...this.color, 1, ...this.mat);
      return this.v.length / 14 - 1;
    }
    face(points, normal) {
      let n = normal;
      if (!n) {
        const [a, b, c] = points, u = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], w = [c[0] - a[0], c[1] - a[1], c[2] - a[2]];
        n = [u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]];
      }
      const f = points.map(p => this.vertex(p[0], p[1], p[2], n[0], n[1], n[2]));
      for (let k = 2; k < f.length; k++) this.i.push(f[0], f[k - 1], f[k]);
      return this;
    }

    // Boîte centrée au sol (x, z), base en y, arêtes cassées de b.
    box(x, y, z, w, h, d, b = .05) {
      b = Math.min(b, w * .45, h * .45, d * .45);
      const X = w / 2, Y = h / 2, Z = d / 2, cy = y + h / 2, id = [];
      for (const sx of [-1, 1]) for (const sy of [-1, 1]) for (const sz of [-1, 1]) {
        const p = [sx * X, sy * Y, sz * Z];
        const own = [0, 1, 2].map(k => { const q = p.map((v, j) => j === k ? v : v - Math.sign(v) * b), n = [0, 0, 0]; n[k] = Math.sign(p[k]); return this.vertex(x + q[0], cy + q[1], z + q[2], ...n); });
        id.push(own);
      }
      const at = (sx, sy, sz, k) => id[(sx > 0 ? 4 : 0) + (sy > 0 ? 2 : 0) + (sz > 0 ? 1 : 0)][k], quad = (a, b, c, d) => this.i.push(a, b, c, a, c, d);
      for (const s of [-1, 1]) {
        quad(at(s, -1, -1, 0), at(s, 1, -1, 0), at(s, 1, 1, 0), at(s, -1, 1, 0));
        quad(at(-1, s, -1, 1), at(1, s, -1, 1), at(1, s, 1, 1), at(-1, s, 1, 1));
        quad(at(-1, -1, s, 2), at(1, -1, s, 2), at(1, 1, s, 2), at(-1, 1, s, 2));
        for (const t of [-1, 1]) {
          quad(at(s, t, -1, 0), at(s, t, 1, 0), at(s, t, 1, 1), at(s, t, -1, 1));
          quad(at(s, -1, t, 0), at(s, 1, t, 0), at(s, 1, t, 2), at(s, -1, t, 2));
          quad(at(-1, s, t, 1), at(1, s, t, 1), at(1, s, t, 2), at(-1, s, t, 2));
          for (const r of [-1, 1]) this.i.push(at(s, t, r, 0), at(s, t, r, 1), at(s, t, r, 2));
        }
      }
      return this;
    }
    // Tronc de pyramide : cabines, trémies, socles.
    frustum(x, y, z, w, d, h, tw, td, sx = 0) {
      const b = [[-w / 2, -d / 2], [w / 2, -d / 2], [w / 2, d / 2], [-w / 2, d / 2]].map(q => [x + q[0], y, z + q[1]]);
      const t = [[-tw / 2, -td / 2], [tw / 2, -td / 2], [tw / 2, td / 2], [-tw / 2, td / 2]].map(q => [x + sx + q[0], y + h, z + q[1]]);
      const n = [[0, (d - td) / 2, -h], [h, (w - tw) / 2 - sx, 0], [0, (d - td) / 2, h], [-h, (w - tw) / 2 + sx, 0]];
      for (let k = 0; k < 4; k++) { const j = (k + 1) % 4; this.face([b[k], b[j], t[j], t[k]], n[k]); }
      return this.face(t, [0, 1, 0]);
    }
    // Cylindre vertical ; r2 donne un cône. Couvercle bombé si dome.
    cylinder(x, y, z, r, h, n = 14, r2 = r, cap = true) {
      const a = [], slope = (r - r2) / h;
      for (let k = 0; k <= n; k++) { const t = k / n * Math.PI * 2, c = Math.cos(t), s = Math.sin(t); a.push(this.vertex(x + c * r, y, z + s * r, c, slope, s), this.vertex(x + c * r2, y + h, z + s * r2, c, slope, s)); }
      for (let k = 0; k < n; k++) this.i.push(a[k * 2], a[k * 2 + 1], a[k * 2 + 3], a[k * 2], a[k * 2 + 3], a[k * 2 + 2]);
      if (cap && r2 > .001) this.disc(x, y + h, z, r2, n);
      return this;
    }
    disc(x, y, z, r, n = 14) { const c = this.vertex(x, y, z, 0, 1, 0), f = []; for (let k = 0; k <= n; k++) { const t = k / n * Math.PI * 2; f.push(this.vertex(x + Math.cos(t) * r, y, z + Math.sin(t) * r, 0, 1, 0)); } for (let k = 0; k < n; k++) this.i.push(c, f[k], f[k + 1]); return this; }
    // Cylindre couché : axis 'z' (roues) ou 'x' (rouleaux).
    roll(x, y, z, r, w, axis = 'z', n = 16, cap = true) {
      const put = (a, b, c) => axis === 'z' ? [x + a, y + b, z + c] : [x + c, y + b, z + a], nor = (a, b, c) => axis === 'z' ? [a, b, c] : [c, b, a], ring = [];
      for (let k = 0; k <= n; k++) { const t = k / n * Math.PI * 2, c = Math.cos(t), s = Math.sin(t); for (const e of [-1, 1]) ring.push(this.vertex(...put(c * r, s * r, e * w / 2), ...nor(c, s, 0))); }
      for (let k = 0; k < n; k++) this.i.push(ring[k * 2], ring[k * 2 + 1], ring[k * 2 + 3], ring[k * 2], ring[k * 2 + 3], ring[k * 2 + 2]);
      if (cap) for (const e of [-1, 1]) { const f = []; for (let k = 0; k < n; k++) { const t = k / n * Math.PI * 2; f.push(put(Math.cos(t) * r, Math.sin(t) * r, e * w / 2)); } this.face(f, nor(0, 0, e)); }
      return this;
    }
    sphere(x, y, z, r, ry = r, n = 10, from = 0, to = Math.PI) {
      const rows = Math.max(4, n >> 1), g = [];
      for (let j = 0; j <= rows; j++) { const p = from + (to - from) * (1 - j / rows), sp = Math.sin(p), cp = Math.cos(p); for (let k = 0; k <= n; k++) { const t = k / n * Math.PI * 2, c = Math.cos(t) * sp, s = Math.sin(t) * sp; g.push(this.vertex(x + c * r, y + cp * ry, z + s * r, c / r, cp / ry, s / r)); } }
      for (let j = 0; j < rows; j++) for (let k = 0; k < n; k++) { const a = j * (n + 1) + k, b = a + n + 1; this.i.push(g[a], g[a + 1], g[b + 1], g[a], g[b + 1], g[b]); }
      return this;
    }
    // Profil (x, y) extrudé en largeur, chanfreiné : coques de voiture. smooth adoucit les arêtes du profil.
    extrude(profile, half, bevel = .06, z = 0, smooth = false) {
      const n = profile.length, cx = profile.reduce((a, p) => a + p[0], 0) / n, cy = profile.reduce((a, p) => a + p[1], 0) / n;
      let area = 0; for (let k = 0; k < n; k++) { const a = profile[k], b = profile[(k + 1) % n]; area += a[0] * b[1] - b[0] * a[1]; }
      const dir = area > 0 ? 1 : -1, normal = k => { const a = profile[k], b = profile[(k + 1) % n]; return [(b[1] - a[1]) * dir, -(b[0] - a[0]) * dir]; };
      const inner = profile.map((p, k) => { const a = normal((k + n - 1) % n), b = normal(k), la = Math.hypot(...a) || 1, lb = Math.hypot(...b) || 1; let x = a[0] / la + b[0] / lb, y = a[1] / la + b[1] / lb; const q = Math.hypot(x, y) || 1; return [p[0] - x / q * bevel, p[1] - y / q * bevel]; });
      const point = k => { const a = normal((k + n - 1) % n), b = normal(k), la = Math.hypot(...a) || 1, lb = Math.hypot(...b) || 1; return [a[0] / la + b[0] / lb, a[1] / la + b[1] / lb]; };
      for (let k = 0; k < n; k++) {
        const j = (k + 1) % n, a = profile[k], b = profile[j], e = normal(k), l = Math.hypot(...e); if (l < 1e-6) continue;
        const na = smooth ? point(k) : e, nb = smooth ? point(j) : e, w = half - bevel;
        const q = [this.vertex(a[0], a[1], z - w, na[0], na[1], 0), this.vertex(b[0], b[1], z - w, nb[0], nb[1], 0), this.vertex(b[0], b[1], z + w, nb[0], nb[1], 0), this.vertex(a[0], a[1], z + w, na[0], na[1], 0)];
        this.i.push(q[0], q[1], q[2], q[0], q[2], q[3]);
        for (const s of [-1, 1]) {
          const ln = Math.hypot(...na), lm = Math.hypot(...nb), c = [this.vertex(a[0], a[1], z + s * w, na[0], na[1], s * ln * .35), this.vertex(b[0], b[1], z + s * w, nb[0], nb[1], s * lm * .35), this.vertex(inner[j][0], inner[j][1], z + s * half, nb[0] * .35, nb[1] * .35, s * lm), this.vertex(inner[k][0], inner[k][1], z + s * half, na[0] * .35, na[1] * .35, s * ln)];
          this.i.push(c[0], c[1], c[2], c[0], c[2], c[3]);
        }
      }
      for (const s of [-1, 1]) { const c = this.vertex(cx, cy, z + s * half, 0, 0, s), f = inner.map(p => this.vertex(p[0], p[1], z + s * half, 0, 0, s)); for (let k = 0; k < n; k++) this.i.push(c, f[k], f[(k + 1) % n]); }
      return this;
    }
    // Ruban au sol le long d'un tracé : voies, allées, marquages.
    ribbon(line, width, y, from = 0, to = line.length) {
      const p = [], add = d => { const [x, z] = line.point(d), [dx, dz] = line.dir(d, .12); p.push(this.vertex(x + dz * width / 2, y, z - dx * width / 2, 0, 1, 0), this.vertex(x - dz * width / 2, y, z + dx * width / 2, 0, 1, 0)); };
      add(from); line.at.forEach(d => { if (d > from + .02 && d < to - .02) add(d); }); add(to);
      for (let k = 2; k < p.length; k += 2) this.i.push(p[k - 2], p[k - 1], p[k + 1], p[k - 2], p[k + 1], p[k]);
      return this;
    }
    dashes(line, width, y, on, off) { for (let d = off / 2; d + on < line.length; d += on + off) this.ribbon(line, width, y, d, d + on); return this; }
    // Dalle à coins ronds, vue de dessus.
    slab(x0, z0, x1, z1, y, h, r = .6) {
      r = Math.min(r, (x1 - x0) / 2, (z1 - z0) / 2);
      const e = []; for (const [cx, cz, a] of [[x1 - r, z1 - r, 0], [x0 + r, z1 - r, 1], [x0 + r, z0 + r, 2], [x1 - r, z0 + r, 3]]) for (let k = 0; k <= 5; k++) { const t = (a + k / 5) * Math.PI / 2; e.push([cx + Math.cos(t) * r, cz + Math.sin(t) * r, Math.cos(t), Math.sin(t)]); }
      this.face(e.map(q => [q[0], y + h, q[1]]), [0, 1, 0]);
      if (h > 0) for (let k = 0; k < e.length; k++) { const a = e[k], b = e[(k + 1) % e.length], q = [this.vertex(a[0], y, a[1], a[2], 0, a[3]), this.vertex(b[0], y, b[1], b[2], 0, b[3]), this.vertex(b[0], y + h, b[1], b[2], 0, b[3]), this.vertex(a[0], y + h, a[1], a[2], 0, a[3])]; this.i.push(q[0], q[1], q[2], q[0], q[2], q[3]); }
      return this;
    }
    beam(a, b, w) {                                                  // poutre entre deux points quelconques
      const d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], l = Math.hypot(...d), f = d.map(v => v / l);
      const u = Math.abs(f[1]) > .9 ? [1, 0, 0] : [0, 1, 0], r = [f[1] * u[2] - f[2] * u[1], f[2] * u[0] - f[0] * u[2], f[0] * u[1] - f[1] * u[0]], q = Math.hypot(...r); r.forEach((v, i) => r[i] = v / q);
      const t = [r[1] * f[2] - r[2] * f[1], r[2] * f[0] - r[0] * f[2], r[0] * f[1] - r[1] * f[0]], k = w / 2;
      const c = (p, s, v) => p.map((x, i) => x + r[i] * k * s + t[i] * k * v), ring = [[-1, -1], [1, -1], [1, 1], [-1, 1]];
      for (let j = 0; j < 4; j++) { const [s, v] = ring[j], [m, n] = ring[(j + 1) % 4], nn = r.map((x, i) => x * (s + m) + t[i] * (v + n)); this.face([c(a, s, v), c(a, m, n), c(b, m, n), c(b, s, v)], nn); }
      this.face(ring.map(([s, v]) => c(b, s, v)), f); return this.face(ring.map(([s, v]) => c(a, s, v)), f.map(v => -v));
    }

    pack() {
      const n = this.count, buffer = new ArrayBuffer(n * U.Renderer.STRIDE), f = new Float32Array(buffer), b = new Int8Array(buffer), u = new Uint8Array(buffer), v = this.v;
      for (let k = 0; k < n; k++) {
        const o = k * 14, w = k * 6, y = k * 24;
        f[w] = v[o]; f[w + 1] = v[o + 1]; f[w + 2] = v[o + 2];
        for (let j = 0; j < 3; j++) b[y + 12 + j] = Math.round(v[o + 3 + j] * 127);
        for (let j = 0; j < 4; j++) { u[y + 16 + j] = Math.round(Math.min(1, v[o + 6 + j]) * 255); u[y + 20 + j] = Math.round(Math.min(1, v[o + 10 + j]) * 255); }
      }
      return { vertices: buffer, indices: new Uint32Array(this.i) };
    }
  }
  U.Mesh = Mesh; U.rgb = rgb; U.mix = mix;
})(Usine);
