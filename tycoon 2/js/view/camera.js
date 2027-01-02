// Caméra orthographique du kit : plongée de 46°, cap de -11,5°. Glisser, pincer et molette ne font que regarder.
(function () {
  'use strict';
  const PITCH = 46 * Math.PI / 180, YAW = -11.5 * Math.PI / 180;
  const R = [Math.cos(YAW), 0, -Math.sin(YAW)], F = [Math.sin(YAW) * Math.cos(PITCH), -Math.sin(PITCH), Math.cos(YAW) * Math.cos(PITCH)];
  const U = [Math.sin(YAW) * Math.sin(PITCH), Math.cos(PITCH), Math.cos(YAW) * Math.sin(PITCH)], G = [Math.sin(YAW), 0, Math.cos(YAW)];
  const clamp = (v, a, b) => v < a ? a : v > b ? b : v;

  class Camera {
    constructor() {
      this.x = 0; this.z = 0; this.h = 17; this.w = 1; this.width = 1; this.height = 1;
      this.bounds = { x0: -20, x1: 20, z0: -34, z1: 12 };
      this.goal = null; this.moved = false; this.vx = this.vz = 0; this.far = 0;
      this.home();
    }
    resize(width, height) { const first = this.width === 1; this.width = width; this.height = height; if (first) this.home(); this.limit(); }
    get portrait() { return this.width < this.height; }
    // L'ouverture montre tout ce qui est ouvert au départ (`first`), quel que soit l'écran.
    base() {
      if (this.first) return this.portrait ? this.fit(this.first, { x0: 8, x1: this.width - 8, y0: 70, y1: this.height - 150 }, 20.5) : this.fit(this.first, { x0: 12, x1: this.width - 12, y0: 16, y1: this.height - 84 }, 16.5);
      return this.portrait ? { x: -4.6, z: -4.6, h: 20.5 } : { x: -2, z: -3.5, h: 16.5 };
    }
    home() { this.far = 0; const b = this.base(); this.x = b.x; this.z = b.z; this.h = b.h; this.goal = null; this.moved = false; }
    goHome() { this.far = 0; const b = this.base(); this.go(b.x, b.z, b.h); this.moved = false; }
    get half() { return [this.h * this.width / this.height, this.h]; }
    get view() { const d = 90; return { right: R, up: U, forward: F, pitch: PITCH, half: this.half, center: [this.x, 0, this.z], eye: d }; }
    limit() {
      const b = this.bounds;
      this.h = clamp(this.h, 6.5, Math.max(35, Math.min(46, (b.z1 - b.z0) * .55), this.far));
      this.x = clamp(this.x, b.x0, b.x1);
      this.z = clamp(this.z, b.z0, b.z1);
    }
    // Déplace de façon que le point sous le doigt y reste.
    pan(dx, dy) {
      const k = 2 * this.h / this.height, a = -dx * k, b = dy * k / Math.sin(PITCH);
      this.x += R[0] * a + G[0] * b;
      this.z += R[2] * a + G[2] * b;
      this.vx = a; this.vz = b;
      this.goal = null; this.moved = true;
      this.limit();
    }
    zoom(factor, px, py) {
      if (this.h < 35) this.far = 0;
      const before = this.ground(px, py);
      this.h *= factor;
      this.limit();
      const after = this.ground(px, py);
      this.x += before.x - after.x; this.z += before.z - after.z;
      this.goal = null; this.moved = true;
      this.limit();
    }
    ray(px, py) {
      const [w, h] = this.half, a = (px / this.width * 2 - 1) * w, b = (1 - py / this.height * 2) * h;
      return [this.x + R[0] * a + U[0] * b, U[1] * b, this.z + R[2] * a + U[2] * b];
    }
    ground(px, py) { const o = this.ray(px, py), t = -o[1] / F[1]; return { x: o[0] + F[0] * t, z: o[2] + F[2] * t }; }
    project(x, y, z) {
      const [w, h] = this.half, dx = x - this.x, dz = z - this.z;
      return [((dx * R[0] + dz * R[2]) / w * .5 + .5) * this.width, (.5 - (dx * U[0] + y * U[1] + dz * U[2]) / h * .5) * this.height];
    }
    // Une voiture touche-t-elle l'écran ? Ses quatre coins et son toit.
    shows(at, nose, half) {
      for (const a of [-half, half]) for (const b of [-.75, .75]) for (const y of [0, 1.35]) {
        const q = this.project(at.x + nose.x * a + nose.z * b, y, at.z + nose.z * a - nose.x * b);
        if (q[0] >= 0 && q[0] <= this.width && q[1] >= 0 && q[1] <= this.height) return true;
      }
      return false;
    }
    // Amène un point du sol à une hauteur d'écran donnée (0 en haut, 1 en bas).
    frame(x, z, h, at, side) {
      const H = h || this.h, k = ((at === undefined ? .5 : at) - .5) * 2 * H / Math.sin(PITCH), a = -(side || 0) * 2 * H * this.width / this.height;
      this.go(x + G[0] * k + R[0] * a, z + G[2] * k + R[2] * a, H);
    }
    // Ce qu'un objet occupe à l'écran, hauteur comprise : l'étendue de ses points sur les deux axes de la vue.
    static reach(points) {
      const r = { a0: Infinity, a1: -Infinity, b0: Infinity, b1: -Infinity };
      for (const [x, y, z] of points) {
        const a = x * R[0] + z * R[2], b = x * U[0] + y * U[1] + z * U[2];
        r.a0 = Math.min(r.a0, a); r.a1 = Math.max(r.a1, a); r.b0 = Math.min(r.b0, b); r.b1 = Math.max(r.b1, b);
      }
      return r;
    }
    static union(list) { return { a0: Math.min(...list.map(r => r.a0)), a1: Math.max(...list.map(r => r.a1)), b0: Math.min(...list.map(r => r.b0)), b1: Math.max(...list.map(r => r.b1)) }; }
    box(r) {
      const k = this.height / 2 / this.h, a = this.x * R[0] + this.z * R[2], b = this.x * U[0] + this.z * U[2];
      return { x0: this.width / 2 + (r.a0 - a) * k, x1: this.width / 2 + (r.a1 - a) * k, y0: this.height / 2 - (r.b1 - b) * k, y1: this.height / 2 - (r.b0 - b) * k };
    }
    sees(r, area) { const q = this.box(r); return q.x0 >= area.x0 - .5 && q.x1 <= area.x1 + .5 && q.y0 >= area.y0 - .5 && q.y1 <= area.y1 + .5; }
    // La vue la plus proche, au plus à `h`, où l'objet entier tient dans la zone libre de l'écran, en pixels.
    fit(r, area, h) {
      const H = Math.max(h, (r.a1 - r.a0) * this.height / 2 / (area.x1 - area.x0), (r.b1 - r.b0) * this.height / 2 / (area.y1 - area.y0)), k = 2 * H / this.height;
      const a = (r.a0 + r.a1) / 2 - ((area.x0 + area.x1) / 2 - this.width / 2) * k, g = ((r.b0 + r.b1) / 2 + ((area.y0 + area.y1) / 2 - this.height / 2) * k) / Math.sin(PITCH);
      return { x: R[0] * a + G[0] * g, z: R[2] * a + G[2] * g, h: H };
    }
    // Montrer un objet entier peut demander plus de recul que le geste n'en permet : le Grand Sapin sur un petit écran.
    show(r, area, h) { const g = this.fit(r, area, h); this.go(g.x, g.z, g.h); this.far = g.h; }
    go(x, z, h) { this.goal = { x, z, h: h || this.h }; }
    // Entrée d'un rayon dans une boîte posée au sol, ou Infinity.
    hit(px, py, x0, x1, y1, z0, z1) {
      const o = this.ray(px, py), lo = [x0, 0, z0], hi = [x1, y1, z1];
      let a = -Infinity, b = Infinity;
      for (let k = 0; k < 3; k++) { const s = (lo[k] - o[k]) / F[k], e = (hi[k] - o[k]) / F[k]; a = Math.max(a, Math.min(s, e)); b = Math.min(b, Math.max(s, e)); }
      return a <= b ? a : Infinity;
    }
    update(dt, still) {
      if (!this.goal) return;
      const g = this.goal, k = still ? 1 : 1 - Math.exp(-dt * 6);
      this.x += (g.x - this.x) * k; this.z += (g.z - this.z) * k; this.h += (g.h - this.h) * k;
      if (Math.abs(g.x - this.x) + Math.abs(g.z - this.z) + Math.abs(g.h - this.h) < .02) this.goal = null;
      this.limit();
    }
  }
  // Où dessiner chaque cadran : jamais sous un bouton (`solid`, en pixels), ni sur un autre cadran. Les cycles d'abord, puis les usagers.
  // Un cadran suit son client de gauche à droite ; il monte juste assez pour dégager la rangée des employés (`row`), et ne va jamais sur
  // une enseigne (`signs`).
  T.placeDials = (c, dials, solid, signs) => {
    const out = [], size = Math.max(6.5, Math.min(11, 160 / c.h));
    if (c.height / 2 / c.h < 11) return out;
    const plates = (signs || []).map(q => { const a = c.project(q.x - q.w, q.y0, q.z), b = c.project(q.x + q.w, q.y0, q.z), d = c.project(q.x - q.w, q.y1, q.z), e = c.project(q.x + q.w, q.y1, q.z); return { x0: Math.min(a[0], d[0]), x1: Math.max(b[0], e[0]), y0: Math.min(d[1], e[1]), y1: Math.max(a[1], b[1]) }; });
    const open = (x, y, r) => !plates.some(q => Math.hypot(x - clamp(x, q.x0, q.x1), y - clamp(y, q.y0, q.y1)) < r + 1);
    const free = (x, y, r) => open(x, y, r) && x > r && y > r && x < c.width - r && y < c.height - r && !solid.some(q => Math.hypot(x - clamp(x, q.x0, q.x1), y - clamp(y, q.y0, q.y1)) < r + 2) && !out.some(o => Math.hypot(o.x - x, o.y - y) < o.r + r);
    for (const big of [true, false]) for (const o of dials) {
      if (!!o.big !== big) continue;
      const r = big ? size * 1.5 : size, at = [c.project(o.x, o.y, o.z)];
      if (o.low) at.push(c.project(o.low[0], o.low[1], o.low[2]));
      if (o.row) { const feet = c.project(o.x, o.row.y, o.row.z)[1], head = c.project(o.x, o.row.top, o.row.z)[1]; if (at[0][1] + r > head - 1.5 && at[0][1] - r < feet) at[0][1] = head - 1.5 - r; }
      let done = false;
      for (const [x, y] of at) {
        if (x < 0 || y < 0 || x > c.width || y > c.height) continue;
        for (const [i, j] of big ? [[0, 0], [0, -2.3], [0, -4.6], [2.3, 0], [-2.3, 0], [4, 0], [-4, 0]] : [[0, 0], [0, -2.1], [2.1, 0], [-2.1, 0]])
          if (!done && free(x + i * r, y + j * r, r)) { out.push({ x: x + i * r, y: y + j * r, r, t: o.t }); done = true; }
      }
    }
    return out;
  };
  T.Camera = Camera;
})();
