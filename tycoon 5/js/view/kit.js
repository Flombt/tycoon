// Formes de base : pavés aux arêtes cassées, tournages, tubes, sphères. Tout le décor en vient.
(function (g) {
  const O = g.O;
  const cache = {};
  O.rgb = c => {
    if (typeof c !== 'string') return c;
    return cache[c] || (cache[c] = [1, 3, 5].map(i => Math.pow(parseInt(c.slice(i, i + 2), 16) / 255, 2.2)));
  };
  // matrices 3×4 rangées par lignes
  const M = O.M = {
    id: () => [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0],
    mul(a, b, o = new Array(12)) {
      for (let r = 0; r < 3; r++) for (let c = 0; c < 4; c++) o[r * 4 + c] = a[r * 4] * b[c] + a[r * 4 + 1] * b[4 + c] + a[r * 4 + 2] * b[8 + c] + (c === 3 ? a[r * 4 + 3] : 0);
      return o;
    },
    // position, rotations y puis x puis z, échelle
    put(x, y, z, ry = 0, s = 1, rx = 0, rz = 0) {
      const cy = Math.cos(ry), sy = Math.sin(ry), cx = Math.cos(rx), sx = Math.sin(rx), cz = Math.cos(rz), sz = Math.sin(rz);
      const [a, b, c] = typeof s === 'number' ? [s, s, s] : s;
      return [(cy * cz + sy * sx * sz) * a, (-cy * sz + sy * sx * cz) * b, sy * cx * c, x, cx * sz * a, cx * cz * b, -sx * c, y, (-sy * cz + cy * sx * sz) * a, (sy * sz + cy * sx * cz) * b, cy * cx * c, z];
    },
    // pièce allongée le long de +y, tendue entre deux points
    span(p, q, w = 1) {
      const d = [q[0] - p[0], q[1] - p[1], q[2] - p[2]], l = Math.hypot(...d) || 1e-6, y = d.map(v => v / l);
      let x = Math.abs(y[1]) > .95 ? [1, 0, 0] : [y[2], 0, -y[0]]; const n = Math.hypot(...x); x = x.map(v => v / n);
      const z = [y[1] * x[2] - y[2] * x[1], y[2] * x[0] - y[0] * x[2], y[0] * x[1] - y[1] * x[0]];
      return [x[0] * w, y[0] * l, z[0] * w, p[0], x[1] * w, y[1] * l, z[1] * w, p[1], x[2] * w, y[2] * l, z[2] * w, p[2]];
    },
    at: (m, x, y, z) => [m[0] * x + m[1] * y + m[2] * z + m[3], m[4] * x + m[5] * y + m[6] * z + m[7], m[8] * x + m[9] * y + m[10] * z + m[11]],
  };

  O.Kit = class {
    constructor(alpha) { this.v = []; this.i = []; this.m = M.id(); this.stack = []; if (alpha) this.alpha = alpha; }
    in(x, y, z, ry, s, rx, rz) { this.stack.push(this.m); this.m = M.mul(this.m, M.put(x, y, z, ry, s, rx, rz)); return this; }
    out() { this.m = this.stack.pop(); return this; }
    get n() { return this.v.length / 10; }
    vert(x, y, z, a, b, c, col, mat) {
      const m = this.m, p = M.at(m, x, y, z); let nx = m[0] * a + m[1] * b + m[2] * c, ny = m[4] * a + m[5] * b + m[6] * c, nz = m[8] * a + m[9] * b + m[10] * c;
      const l = Math.hypot(nx, ny, nz) || 1; this.v.push(p[0], p[1], p[2], nx / l, ny / l, nz / l, col[0], col[1], col[2], mat);
    }
    box() {
      const b = [1e9, 1e9, 1e9, -1e9, -1e9, -1e9];
      for (let i = 0; i < this.v.length; i += 10) for (let k = 0; k < 3; k++) { b[k] = Math.min(b[k], this.v[i + k]); b[k + 3] = Math.max(b[k + 3], this.v[i + k]); }
      return b;
    }
    // pavé posé sur y, centré en x et z
    cube(x, y, z, w, h, d, c, mat = .12, bevel) {
      c = O.rgb(c); const b = Math.min(bevel === undefined ? .06 : bevel, w * .45, h * .45, d * .45), o = this.n, H = [w / 2, h / 2, d / 2], cy = y + h / 2;
      if (b <= 0.001) {
        for (let a = 0; a < 3; a++) for (const s of [-1, 1]) {
          const n = [0, 0, 0]; n[a] = s; const u = (a + 1) % 3, v = (a + 2) % 3, q = this.n;
          for (const [i, j] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) { const p = [0, 0, 0]; p[a] = s * H[a]; p[u] = i * H[u]; p[v] = j * H[v]; this.vert(x + p[0], cy + p[1], z + p[2], ...n, c, mat); }
          this.i.push(q, q + 1, q + 2, q, q + 2, q + 3);
        }
        return this;
      }
      const id = (sx, sy, sz, a) => o + ((sx > 0 ? 4 : 0) + (sy > 0 ? 2 : 0) + (sz > 0 ? 1 : 0)) * 3 + a;
      for (const sx of [-1, 1]) for (const sy of [-1, 1]) for (const sz of [-1, 1]) for (let a = 0; a < 3; a++) {
        const s = [sx, sy, sz], p = s.map((v, k) => v * (H[k] - (k === a ? 0 : b))), n = [0, 0, 0]; n[a] = s[a];
        this.vert(x + p[0], cy + p[1], z + p[2], ...n, c, mat);
      }
      const quad = (a, b2, c2, d2) => this.i.push(a, b2, c2, a, c2, d2), S = [-1, 1];
      for (const s of S) {
        quad(id(s, -1, -1, 0), id(s, 1, -1, 0), id(s, 1, 1, 0), id(s, -1, 1, 0)); quad(id(-1, s, -1, 1), id(1, s, -1, 1), id(1, s, 1, 1), id(-1, s, 1, 1)); quad(id(-1, -1, s, 2), id(1, -1, s, 2), id(1, 1, s, 2), id(-1, 1, s, 2));
        for (const t of S) {
          quad(id(-1, s, t, 1), id(1, s, t, 1), id(1, s, t, 2), id(-1, s, t, 2)); quad(id(s, -1, t, 0), id(s, 1, t, 0), id(s, 1, t, 2), id(s, -1, t, 2)); quad(id(s, t, -1, 0), id(s, t, 1, 0), id(s, t, 1, 1), id(s, t, -1, 1));
          for (const r of S) this.i.push(id(s, t, r, 0), id(s, t, r, 1), id(s, t, r, 2));
        }
      }
      return this;
    }
    // tournage autour de y : profil [rayon, hauteur, couleur?, matière?]
    lathe(x, y, z, profile, c, mat = .15, seg = 20, smooth) {
      c = O.rgb(c);
      const N = profile.length - 1, nor = [];
      for (let k = 0; k < N; k++) { const dr = profile[k + 1][0] - profile[k][0], dy = profile[k + 1][1] - profile[k][1], l = Math.hypot(dr, dy) || 1; nor.push([dy / l, -dr / l]); }
      for (let k = 0; k < N; k++) {
        const A = profile[k], B = profile[k + 1], q = this.n, col = B[2] ? O.rgb(B[2]) : c, mt = B[3] === undefined ? mat : B[3];
        const avg = (i, j) => { const a = nor[i], b = nor[j]; return a && b ? [a[0] + b[0], a[1] + b[1]] : a || b; }, na = smooth ? avg(k - 1, k) : nor[k], nb = smooth ? avg(k, k + 1) : nor[k];
        for (let s = 0; s <= seg; s++) {
          const t = s / seg * Math.PI * 2, cs = Math.cos(t), sn = Math.sin(t);
          this.vert(x + A[0] * cs, y + A[1], z + A[0] * sn, na[0] * cs, na[1], na[0] * sn, col, mt); this.vert(x + B[0] * cs, y + B[1], z + B[0] * sn, nb[0] * cs, nb[1], nb[0] * sn, col, mt);
          if (s < seg) { const e = q + s * 2; this.i.push(e, e + 1, e + 3, e, e + 3, e + 2); }
        }
      }
      return this;
    }
    cyl(x, y, z, r, h, c, mat, seg = 18, r2 = r) { const b = Math.min(.05, h * .3, Math.max(r, r2) * .3); return this.lathe(x, y, z, [[0, 0], [Math.max(0, r - b), 0], [r, b], [r2, h - b], [Math.max(0, r2 - b), h], [0, h]], c, mat, seg); }
    ball(x, y, z, r, c, mat = .3, seg = 16, from = -1, sy = 1) {
      const p = [], n = Math.max(5, Math.round(seg * .6)), a0 = Math.asin(from);
      for (let k = 0; k <= n; k++) { const a = a0 + (Math.PI / 2 - a0) * k / n; p.push([Math.max(0, Math.cos(a) * r), Math.sin(a) * r * sy]); }
      return this.lathe(x, y, z, p, c, mat, seg, true);
    }
    ring(x, y, z, R, r, c, mat = .2, seg = 28, n = 8, arc = 1) {
      c = O.rgb(c); const q = this.n;
      for (let i = 0; i <= seg; i++) for (let j = 0; j <= n; j++) {
        const a = i / seg * Math.PI * 2 * arc, b = j / n * Math.PI * 2, cb = Math.cos(b), sb = Math.sin(b), ca = Math.cos(a), sa = Math.sin(a);
        this.vert(x + (R + r * cb) * ca, y + r * sb, z + (R + r * cb) * sa, cb * ca, sb, cb * sa, c, mat);
        if (i < seg && j < n) { const e = q + i * (n + 1) + j; this.i.push(e, e + 1, e + n + 2, e, e + n + 2, e + n + 1); }
      }
      return this;
    }
    rod(p, q, r, c, mat = .2, seg = 8) {
      this.stack.push(this.m); const l = Math.hypot(q[0] - p[0], q[1] - p[1], q[2] - p[2]), s = M.span(p, q);
      for (const k of [1, 5, 9]) s[k] /= l;
      this.m = M.mul(this.m, s); this.lathe(0, 0, 0, [[0, 0], [r, 0], [r, l], [0, l]], c, mat, seg); return this.out();
    }
    pipe(pts, r, c, mat = .25) { for (let i = 1; i < pts.length; i++) { this.rod(pts[i - 1], pts[i], r, c, mat, 10); if (i < pts.length - 1) this.ball(...pts[i], r * 1.12, c, mat, 10); } return this; }
    // plaque à contour libre dans le plan xz, épaisseur h
    slab(points, y, h, c, mat = .12) {
      c = O.rgb(c); const q = this.n, N = points.length;
      points.forEach(p => this.vert(p[0], y + h, p[1], 0, 1, 0, c, mat)); for (let i = 1; i < N - 1; i++) this.i.push(q, q + i, q + i + 1);
      points.forEach((p, i) => {
        const n = points[(i + 1) % N], dx = n[0] - p[0], dz = n[1] - p[1], e = this.n;
        this.vert(p[0], y, p[1], dz, 0, -dx, c, mat); this.vert(n[0], y, n[1], dz, 0, -dx, c, mat); this.vert(n[0], y + h, n[1], dz, 0, -dx, c, mat); this.vert(p[0], y + h, p[1], dz, 0, -dx, c, mat);
        this.i.push(e, e + 1, e + 2, e, e + 2, e + 3);
      });
      return this;
    }
    // panneau solaire : cadre, cellules, face vers le haut
    cells(w, d, nx, nz, c = '#2A49B8', y = 0) {
      this.cube(0, y, 0, w, .07, d, '#E9EDF1', .3, .02);
      const a = w / nx, b = d / nz; for (let i = 0; i < nx; i++) for (let j = 0; j < nz; j++) this.cube((i + .5) * a - w / 2, y + .05, (j + .5) * b - d / 2, a * .88, .045, b * .88, c, .9, .01);
      return this;
    }
  };
})(globalThis);
