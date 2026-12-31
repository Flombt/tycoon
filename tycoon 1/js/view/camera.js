// La caméra : port de ParkCamera.cs. Orthographique, inclinaison et cap fixes ; on glisse, on pince, rien d'autre.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const Tilt = 46 * Math.PI / 180, Yaw = -11.5 * Math.PI / 180;
  const st = Math.sin(Tilt), ct = Math.cos(Tilt), sy = Math.sin(Yaw), cy = Math.cos(Yaw);
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v));

  U.Camera = class {
    constructor(home) {
      this.home = home;                                      // { x, z, size } ; size = demi-petit côté visible, en mètres
      this.x = home.x; this.z = home.z; this.size = home.size;
      this.goal = null; this.vx = this.vz = 0; this.moved = false;
      this.view = null; this.snap = 0; this.free = { top: 0, bottom: 0, right: 0, sheet: 0 };   // ce qu'on garde dans le cadre, et ce que les boutons et la feuille cachent
      this.forward = [sy * ct, -st, cy * ct];
      this.bounds = { x0: -20, x1: 20, z0: -28, z1: 20 };
      this.width = this.height = 1; this.top = 0; this.bottom = 0; this.right = 0;
    }
    resize(w, h) { this.width = w; this.height = h; }
    get scale() { return Math.min(this.width, this.height * .8) / (2 * this.size); }          // pixels par mètre
    get reach() { return Math.hypot(this.width, this.height / st) / (2 * this.scale); }

    update() {
      const sx = 2 * this.scale / this.width, sh = 2 * this.scale / this.height, far = 160;
      const r = [cy, 0, -sy], u = [sy * st, ct, cy * st], f = this.forward, c = [this.x, 0, this.z];
      const dot = a => a[0] * c[0] + a[2] * c[2];
      const lift = this.shift / this.height * 2;
      this.matrix = new Float32Array([r[0] * sx, u[0] * sh, f[0] / far, 0, 0, u[1] * sh, f[1] / far, 0, r[2] * sx, u[2] * sh, f[2] / far, 0, -dot(r) * sx - this.right / this.width, -dot(u) * sh + lift, -dot(f) / far, 1]);
    }
    get shift() { return (this.bottom - this.top) / 2; }     // recentre la carte entre les bandeaux et la feuille

    project(x, y, z) {
      const k = this.scale, dx = x - this.x, dz = z - this.z;
      return [(this.width - this.right) / 2 + (dx * cy - dz * sy) * k, this.height / 2 - (dx * sy * st + y * ct + dz * cy * st) * k - this.shift];
    }
    // Point du plan y = h sous le doigt.
    ground(px, py, h = 0) {
      const k = this.scale, a = (px - (this.width - this.right) / 2) / k, b = ((this.height / 2 - py - this.shift) / k - h * ct) / st;
      return [this.x + a * cy + b * sy, this.z - a * sy + b * cy];
    }
    // Le plus près possible, avec tous ces points [x, y, z] dans la partie libre de l'écran : la hauteur compte autant que le sol.
    fit(points, near) {
      const { top, bottom, right, sheet } = this.free, edge = 10; let u0 = 1e9, u1 = -1e9, v0 = 1e9, v1 = -1e9;
      for (const [x, y, z] of points) { const u = x * cy - z * sy, v = (x * sy + z * cy) * st + y * ct; u0 = Math.min(u0, u); u1 = Math.max(u1, u); v0 = Math.min(v0, v); v1 = Math.max(v1, v); }
      const w = Math.max(60, this.width - right - 2 * edge), h = Math.max(60, this.height - top - bottom - 2 * edge), side = Math.min(this.width, this.height * .8) / 2;
      const size = clamp(side / Math.min(w / (u1 - u0), h / (v1 - v0)), near, 46), k = side / size;
      const u = (u0 + u1) / 2, v = ((v0 + v1) / 2 - (bottom - top - sheet) / 2 / k) / st;      // milieu de la partie libre, moins ce que « shift » décale déjà pour la feuille
      return { x: u * cy + v * sy, z: v * cy - u * sy, size };
    }
    // Suit un sujet tant qu'on ne touche pas à la carte : il peut grandir, la feuille aussi.
    frame(points, near) { this.view = { points, near }; this.vx = this.vz = 0; this.moved = true; }
    clampToSite() {
      const b = this.bounds;
      this.x = clamp(this.x, b.x0, b.x1); this.z = clamp(this.z, b.z0, b.z1);
    }
    pan(dx, dy) {
      const k = this.scale, a = -dx / k, b = dy / k / st;
      this.x += a * cy + b * sy; this.z += -a * sy + b * cy;
      this.goal = this.view = null; this.moved = true; this.clampToSite();
    }
    // Le point sous le doigt reste sous le doigt.
    zoom(factor, px, py) {
      const before = this.ground(px, py);
      this.size = clamp(this.size / factor, 6.5, 46);
      const after = this.ground(px, py);
      this.x += before[0] - after[0]; this.z += before[1] - after[1];
      this.goal = this.view = null; this.moved = true; this.clampToSite();
    }
    fling(vx, vy) { this.vx = vx; this.vz = vy; }
    focus(x, z, size) { this.view = null; this.goal = { x, z, size: size || this.size }; this.vx = this.vz = 0; this.moved = true; }
    recentre() { this.frame(() => this.home.points, this.home.size); this.moved = false; }
    still(reduced) { if (reduced && this.goal) { Object.assign(this, { x: this.goal.x, z: this.goal.z, size: this.goal.size }); this.goal = null; } }
    step(dt, reduced) {
      if (this.view) { this.goal = this.fit(this.view.points(), this.view.near); if (this.snap > 0) { this.snap--; Object.assign(this, this.goal); } }
      if (this.goal) {
        this.still(reduced);
        const g = this.goal; if (!g) return;
        const k = 1 - Math.exp(-dt * 7);
        this.x += (g.x - this.x) * k; this.z += (g.z - this.z) * k; this.size += (g.size - this.size) * k;
        if (Math.hypot(g.x - this.x, g.z - this.z) < .02 && Math.abs(g.size - this.size) < .02) this.goal = null;
      } else if (Math.abs(this.vx) + Math.abs(this.vz) > 4) {
        this.pan(this.vx * dt, this.vz * dt);
        const k = Math.exp(-dt * 6); this.vx *= k; this.vz *= k;
      }
    }
  };
})(Usine);
