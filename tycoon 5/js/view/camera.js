// Vue fixe en plongée : on glisse, on zoome, on ne tourne pas. Aucune des deux gestes n'achète.
(function (g) {
  const O = g.O, PITCH = 46 * Math.PI / 180, YAW = -11.5 * Math.PI / 180;
  O.Camera = class {
    constructor() { this.pitch = PITCH; this.yaw = YAW; this.at = [0, 0, 6]; this.half = 16; this.sky = 0; this.w = this.h = 1; this.vx = this.vz = 0; this.goal = null; this.lift = 0; this.moved = false; this.limits = [-12, -7, 8, 26]; const p = PITCH, a = YAW; this.R = [Math.cos(a), 0, Math.sin(a)]; this.U = [-Math.sin(a) * Math.sin(p), Math.cos(p), Math.cos(a) * Math.sin(p)]; }
    get scale() { return this.h / (this.half * 2); }                       // pixels par mètre
    size(w, h) { const first = this.w === 1; this.w = w; this.h = h; const wide = Math.max(11.1, Math.min(13, 7.4 + w * .0055)); /* 11,1 m : du four au premier pas de tir, tout ce qui est ouvert au départ */ this.home = { half: Math.max(10.5, Math.min(24, wide * h / w)), at: [2.1, 0, 6.6] }; if (w > h) this.home = { half: 13.6, at: [1.5, 0, 7.2] }; if (first || !this.moved) { this.half = this.home.half; this.at = this.home.at.slice(); } this.clamp(); }
    get min() { return 5.2; } get max() { return Math.max(36, 21 * this.h / this.w); }
    bounds(b) { this.limits = b; }
    clamp() { const [a, b, c, d] = this.limits, A = this.at; this.half = Math.max(this.min, Math.min(this.max, this.half)); A[0] = Math.max(a, Math.min(c, A[0])); A[2] = Math.max(b, Math.min(d, A[2])); }
    project(x, y, z, out = {}) { const k = this.scale, dx = x - this.at[0], dy = y, dz = z - this.at[2], { R, U } = this; out.x = this.w / 2 + (dx * R[0] + dz * R[2]) * k; out.y = this.h / 2 - (dx * U[0] + dy * U[1] + dz * U[2]) * k; return out; }
    // rayon passant par un point de l'écran : origine et direction
    ray(px, py) { const k = this.scale, a = (px - this.w / 2) / k, b = (this.h / 2 - py) / k, { R, U } = this, p = PITCH, y = YAW, F = [-Math.sin(y) * Math.cos(p), -Math.sin(p), Math.cos(y) * Math.cos(p)]; return { o: [this.at[0] + R[0] * a + U[0] * b - F[0] * 80, U[1] * b - F[1] * 80, this.at[2] + R[2] * a + U[2] * b - F[2] * 80], d: F }; }
    ground(px, py) { const { o, d } = this.ray(px, py), t = -o[1] / d[1]; return [o[0] + d[0] * t, o[2] + d[2] * t]; }
    drag(x0, y0, x1, y1) { const a = this.ground(x0, y0), b = this.ground(x1, y1); this.at[0] += a[0] - b[0]; this.at[2] += a[1] - b[1]; this.goal = null; this.moved = true; this.clamp(); }
    zoom(factor, px, py) { const a = this.ground(px, py); this.half *= factor; this.clamp(); const b = this.ground(px, py); this.at[0] += a[0] - b[0]; this.at[2] += a[1] - b[1]; this.goal = null; this.moved = true; this.clamp(); }
    throw(vx, vz) { this.vx = vx; this.vz = vz; }
    // cadre un volume dans la partie de l'écran laissée libre par la fiche
    // Les huit coins comptent, hauteur comprise, plus la place du cadran : rien ne passe sous les compteurs ni sous la fiche.
    focus(box, free, now) { const { R, U } = this, need = Math.max(8.2, Math.hypot(box[3] - box[0], box[5] - box[2]) * 1.28); let a0 = 1e9, a1 = -1e9, b0 = 1e9, b1 = -1e9;
      for (let i = 0; i < 8; i++) { const x = box[i & 1 ? 3 : 0], y = box[i & 2 ? 4 : 1], z = box[i & 4 ? 5 : 2], a = x * R[0] + z * R[2], b = x * U[0] + y * U[1] + z * U[2]; a0 = Math.min(a0, a); a1 = Math.max(a1, a); b0 = Math.min(b0, b); b1 = Math.max(b1, b); } b1 += .85;
      const near = Math.max(this.min, Math.min(this.home.half, need * this.h / Math.min(free.w * 1.02, free.h * 1.5))), half = Math.min(this.max, Math.max(near, this.h / 2 * Math.max((a1 - a0) / (free.w * .94), (b1 - b0) / (free.h * .96)))), k = this.h / (half * 2);
      // point du sol qui place le milieu du volume au milieu de la partie libre
      const u = (a0 + a1) / 2 - (free.x + free.w / 2 - this.w / 2) / k, v = (b0 + b1) / 2 - (this.h / 2 - free.y - free.h / 2) / k, det = R[0] * U[2] - R[2] * U[0]; this.go([(u * U[2] - v * R[2]) / det, 0, (R[0] * v - U[0] * u) / det], half, now); }
    go(at, half, now) { this.vx = this.vz = 0; if (now) { this.at = at.slice(); this.half = half; this.goal = null; } else this.goal = { at, half }; }
    recenter(now) { this.moved = false; this.go(this.home.at, this.home.half, now); }
    step(dt) {
      if (this.goal) { const k = 1 - Math.exp(-dt * 7), G = this.goal; for (const i of [0, 2]) this.at[i] += (G.at[i] - this.at[i]) * k; this.half += (G.half - this.half) * k; if (Math.hypot(G.at[0] - this.at[0], G.at[2] - this.at[2]) < .01 && Math.abs(G.half - this.half) < .01) this.goal = null; }
      else if (Math.abs(this.vx) + Math.abs(this.vz) > .05) { this.at[0] += this.vx * dt; this.at[2] += this.vz * dt; const f = Math.exp(-dt * 5); this.vx *= f; this.vz *= f; this.clamp(); }
    }
  };
})(globalThis);
