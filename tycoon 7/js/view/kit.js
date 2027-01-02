// Atelier de formes : tout le décor est assemblé à partir de quelques volumes simples.
(function (T) {
  'use strict';
  // Matières lues par le shader.
  const M = T.M = { UNI: 0, VITRE: 1, MARQUE: 2, FEUILLE: 3, EAU: 4, T0: 5, T1: 6, T2: 7, T3: 8, SIGNE: 9, LAMPE: 10, HERBE: 11, BITUME: 12, DALLE: 13, DRAPEAU: 15 };
  const memo = new Map();
  const rgb = T.rgb = c => { if (Array.isArray(c)) return c; if (!memo.has(c)) { const v = parseInt(c.length === 4 ? c[1] + c[1] + c[2] + c[2] + c[3] + c[3] : c.slice(1), 16); memo.set(c, [v >> 16, v >> 8 & 255, v & 255]); } return memo.get(c); };
  const nuance = T.nuance = (c, k) => rgb(c).map(v => Math.max(0, Math.min(255, Math.round(v * k))));

  class Forme {
    constructor() { this.v = []; this.i = []; this.n = 0; this.tx = 0; this.ty = 0; this.tz = 0; this.c = 1; this.s = 0; this.os = 0; this.pivot = 0; this.graine = 7; }
    alea() { this.graine = (this.graine * 16807) % 2147483647; return this.graine / 2147483647; }
    // Tout ce qui est dessiné dans `f` est déplacé puis tourné autour de la verticale.
    a(x, y, z, r, f) {
      const g = [this.tx, this.ty, this.tz, this.c, this.s];
      this.tx = g[0] + x * g[3] + z * g[4]; this.ty = g[1] + y; this.tz = g[2] + z * g[3] - x * g[4];
      const c = Math.cos(r), s = Math.sin(r); this.c = g[3] * c - g[4] * s; this.s = g[4] * c + g[3] * s;
      f(); [this.tx, this.ty, this.tz, this.c, this.s] = g; return this;
    }
    membre(os, pivot, f) { this.os = os; this.pivot = pivot; f(); this.os = 0; this.pivot = 0; }
    p(x, y, z, nx, ny, nz, c, m, w, u, v) {
      const { c: k, s } = this;
      this.v.push(x * k + z * s + this.tx, y + this.ty, z * k - x * s + this.tz, nx * k + nz * s, ny, nz * k - nx * s, c[0], c[1], c[2], m || 0, this.os, Math.round(this.pivot * 100), 0, w || 0, u || 0, v || 0);
      return this.n++;
    }
    face(a, b, c, d, nn, col, m, w, uv) {
      col = rgb(col); const t = uv || [0, 0, 0, 0, 0, 0, 0, 0];
      const q = [a, b, c, d].map((p, k) => this.p(p[0], p[1], p[2], nn[0], nn[1], nn[2], col, m, w, t[k * 2], t[k * 2 + 1]));
      this.i.push(q[0], q[1], q[2], q[0], q[2], q[3]);
    }
    tri(a, b, c, nn, col, m, w) { col = rgb(col); const q = [a, b, c].map(p => this.p(p[0], p[1], p[2], nn[0], nn[1], nn[2], col, m, w)); this.i.push(...q); }
    // Boîte entre deux coins ; `b` : biseau du dessus.
    b(x0, y0, z0, x1, y1, z1, col, m, b) {
      const t = b ? y1 - b : y1;
      this.face([x0, y0, z1], [x1, y0, z1], [x1, t, z1], [x0, t, z1], [0, 0, 1], col, m); this.face([x0, y0, z0], [x1, y0, z0], [x1, t, z0], [x0, t, z0], [0, 0, -1], col, m);
      this.face([x1, y0, z0], [x1, y0, z1], [x1, t, z1], [x1, t, z0], [1, 0, 0], col, m); this.face([x0, y0, z0], [x0, y0, z1], [x0, t, z1], [x0, t, z0], [-1, 0, 0], col, m);
      if (b) this.tronc(x0, t, z0, x1, y1, z1, b, b, col, m); else this.face([x0, y1, z0], [x1, y1, z0], [x1, y1, z1], [x0, y1, z1], [0, 1, 0], col, m);
      return this;
    }
    // Tronc de pyramide : toits à quatre pans, combles, socles.
    tronc(x0, y0, z0, x1, y1, z1, dx, dz, col, m, haut) {
      const h = y1 - y0, X0 = x0 + dx, X1 = x1 - dx, Z0 = z0 + dz, Z1 = z1 - dz, lz = Math.hypot(h, dz) || 1, lx = Math.hypot(h, dx) || 1;
      this.face([x0, y0, z1], [x1, y0, z1], [X1, y1, Z1], [X0, y1, Z1], [0, dz / lz, h / lz], col, m); this.face([x0, y0, z0], [x1, y0, z0], [X1, y1, Z0], [X0, y1, Z0], [0, dz / lz, -h / lz], col, m);
      this.face([x1, y0, z0], [x1, y0, z1], [X1, y1, Z1], [X1, y1, Z0], [h / lx, dx / lx, 0], col, m); this.face([x0, y0, z0], [x0, y0, z1], [X0, y1, Z1], [X0, y1, Z0], [-h / lx, dx / lx, 0], col, m);
      this.face([X0, y1, Z0], [X1, y1, Z0], [X1, y1, Z1], [X0, y1, Z1], [0, 1, 0], haut || col, m);
      return this;
    }
    // Un pan couvert par rangs, d'une arête à l'autre : deux nuances, comme des tuiles ou des ardoises.
    pan(a, b, c, d, nn, col, m) {
      const k = Math.max(3, Math.round(Math.hypot(d[0] - a[0], d[1] - a[1], d[2] - a[2]) / .62)), v = (p, q, t) => [0, 1, 2].map(i => p[i] + (q[i] - p[i]) * t);
      for (let i = 0; i < k; i++) this.face(v(a, d, i / k), v(b, c, i / k), v(b, c, (i + 1) / k), v(a, d, (i + 1) / k), nn, i % 2 ? nuance(col, .91) : col, m);
    }
    // Toit à quatre pans, couvert par rangs.
    combles(x0, y0, z0, x1, y1, z1, dx, dz, col, m, haut) {
      const h = y1 - y0, X0 = x0 + dx, X1 = x1 - dx, Z0 = z0 + dz, Z1 = z1 - dz, lz = Math.hypot(h, dz), lx = Math.hypot(h, dx);
      this.pan([x0, y0, z1], [x1, y0, z1], [X1, y1, Z1], [X0, y1, Z1], [0, dz / lz, h / lz], col, m); this.pan([x0, y0, z0], [x1, y0, z0], [X1, y1, Z0], [X0, y1, Z0], [0, dz / lz, -h / lz], col, m);
      this.pan([x1, y0, z0], [x1, y0, z1], [X1, y1, Z1], [X1, y1, Z0], [h / lx, dx / lx, 0], col, m); this.pan([x0, y0, z0], [x0, y0, z1], [X0, y1, Z1], [X0, y1, Z0], [-h / lx, dx / lx, 0], col, m);
      this.face([X0, y1, Z0], [X1, y1, Z0], [X1, y1, Z1], [X0, y1, Z1], [0, 1, 0], haut || nuance(col, .94), haut ? 0 : m);
      return this;
    }
    // Toit à deux pans. axe « x » : faîtage est-ouest (on voit un grand pan) ; « z » : pignon sur rue.
    toit(x0, y0, z0, x1, h, z1, axe, d, col, mur, m, mm) {
      const e = .16;
      if (axe === 'x') {
        const zm = (z0 + z1) / 2, dz = (z1 - z0) / 2, l = Math.hypot(dz, h), k = d * h / dz;
        for (const s of [1, -1]) {
          const zb = zm + s * (dz + d), n = [0, dz / l, s * h / l];
          this.pan([x0 - d, y0 - k + e, zb], [x1 + d, y0 - k + e, zb], [x1 + d, y0 + h + e, zm], [x0 - d, y0 + h + e, zm], n, col, m);
          this.face([x0 - d, y0 - k, zb], [x1 + d, y0 - k, zb], [x1 + d, y0 - k + e, zb], [x0 - d, y0 - k + e, zb], [0, 0, s], nuance(col, .82), m);
        }
        for (const [x, s] of [[x0, -1], [x1, 1]]) {
          this.tri([x, y0, z0], [x, y0, z1], [x, y0 + h, zm], [s, 0, 0], mur, mm);
          for (const q of [1, -1]) this.face([x + s * d, y0 - k, zm + q * (dz + d)], [x + s * d, y0 - k + e, zm + q * (dz + d)], [x + s * d, y0 + h + e, zm], [x + s * d, y0 + h, zm], [s, 0, 0], nuance(col, .82), m);
        }
      } else {
        const xm = (x0 + x1) / 2, dx = (x1 - x0) / 2, l = Math.hypot(dx, h), k = d * h / dx;
        for (const s of [1, -1]) {
          const xb = xm + s * (dx + d), n = [s * h / l, dx / l, 0];
          this.pan([xb, y0 - k + e, z0 - d], [xb, y0 - k + e, z1 + d], [xm, y0 + h + e, z1 + d], [xm, y0 + h + e, z0 - d], n, col, m);
          this.face([xb, y0 - k, z1 + d], [xb, y0 - k + e, z1 + d], [xm, y0 + h + e, z1 + d], [xm, y0 + h, z1 + d], [0, 0, 1], '#f6efe0');
        }
        this.tri([x0, y0, z1], [x1, y0, z1], [xm, y0 + h, z1], [0, 0, 1], mur, mm); this.tri([x0, y0, z0], [x1, y0, z0], [xm, y0 + h, z0], [0, 0, -1], mur, mm);
      }
      return this;
    }
    cyl(x, y0, z, r0, r1, h, n, col, m, w) {
      const c = rgb(col), pente = (r0 - r1) / Math.hypot(h, r0 - r1), k = h / Math.hypot(h, r0 - r1), b = [];
      for (let i = 0; i <= n; i++) { const a = i / n * Math.PI * 2, X = Math.cos(a), Z = Math.sin(a); b.push(this.p(x + X * r0, y0, z + Z * r0, X * k, pente, Z * k, c, m, w), this.p(x + X * r1, y0 + h, z + Z * r1, X * k, pente, Z * k, c, m, w)); }
      for (let i = 0; i < n; i++) { const o = b[i * 2]; this.i.push(o, o + 1, o + 2, o + 1, o + 3, o + 2); }
      if (r1 > .01) this.disque(x, y0 + h, z, r1, r1, n, col, m, w);
      return this;
    }
    disque(x, y, z, rx, rz, n, col, m, w) {
      const c = rgb(col), o = this.p(x, y, z, 0, 1, 0, c, m, w);
      for (let i = 0; i <= n; i++) { const a = i / n * Math.PI * 2; this.p(x + Math.cos(a) * rx, y, z + Math.sin(a) * rz, 0, 1, 0, c, m, w); if (i) this.i.push(o, o + i, o + i + 1); }
      return this;
    }
    boule(x, y, z, rx, ry, rz, col, m, w, n = 8, l = 5) {
      const c = rgb(col), o = this.n;
      for (let j = 0; j <= l; j++) { const b = j / l * Math.PI - Math.PI / 2, cy = Math.sin(b), r = Math.cos(b); for (let i = 0; i <= n; i++) { const a = i / n * Math.PI * 2, X = Math.cos(a) * r, Z = Math.sin(a) * r, k = 1 + (w ? cy * .13 : 0); this.p(x + X * rx, y + cy * ry, z + Z * rz, X, cy, Z, c.map(v => Math.min(255, v * k)), m, w); } }
      for (let j = 0; j < l; j++) for (let i = 0; i < n; i++) { const a = o + j * (n + 1) + i; this.i.push(a, a + 1, a + n + 1, a + 1, a + n + 2, a + n + 1); }
      return this;
    }
    // Surface plate : rectangle, éventuellement arrondi.
    plat(x0, z0, x1, z1, y, col, m, r) {
      if (!r) { this.face([x0, y, z0], [x1, y, z0], [x1, y, z1], [x0, y, z1], [0, 1, 0], col, m); return this; }
      const pts = [];
      for (const [cx, cz, a0] of [[x1 - r, z1 - r, 0], [x0 + r, z1 - r, 1], [x0 + r, z0 + r, 2], [x1 - r, z0 + r, 3]]) for (let i = 0; i <= 5; i++) { const a = (a0 + i / 5) * Math.PI / 2; pts.push([cx + Math.cos(a) * r, cz + Math.sin(a) * r]); }
      return this.poly(pts, y, col, m);
    }
    poly(pts, y, col, m) { const c = rgb(col), o = this.n; for (const p of pts) this.p(p[0], y, p[1], 0, 1, 0, c, m); for (let i = 2; i < pts.length; i++) this.i.push(o, o + i - 1, o + i); return this; }
    // Panneau de texte, face au sud.
    signe(x0, y0, x1, y1, z, uv) { this.face([x0, y0, z], [x1, y0, z], [x1, y1, z], [x0, y1, z], [0, 0, 1], '#ffffff', M.SIGNE, 0, [uv[0], uv[3], uv[2], uv[3], uv[2], uv[1], uv[0], uv[1]]); return this; }
    octets() {
      const n = this.n, t = new ArrayBuffer(n * 32), f = new Float32Array(t), b = new Int8Array(t), o = new Uint8Array(t), v = this.v;
      for (let i = 0; i < n; i++) {
        const k = i * 16, q = i * 8, r = i * 32;
        f[q] = v[k]; f[q + 1] = v[k + 1]; f[q + 2] = v[k + 2];
        const l = Math.hypot(v[k + 3], v[k + 4], v[k + 5]) || 1; for (let j = 0; j < 3; j++) b[r + 12 + j] = Math.round(v[k + 3 + j] / l * 127);
        for (let j = 0; j < 4; j++) { o[r + 16 + j] = v[k + 6 + j]; o[r + 20 + j] = v[k + 10 + j]; }
        f[q + 6] = v[k + 14]; f[q + 7] = v[k + 15];
      }
      return { sommets: t, indices: new Uint32Array(this.i) };
    }
    rayon() { let r = 0; for (let i = 0; i < this.v.length; i += 16) r = Math.max(r, Math.hypot(this.v[i], this.v[i + 1], this.v[i + 2])); return r; }
  }
  T.Forme = Forme;
})(globalThis.T);
