// Géométrie partagée : la simulation et l'image lisent les MÊMES courbes (une seule source par vérité).
(function (TF) {
  'use strict';

  // Ligne brisée à coins arrondis, parcourue à la distance.
  class Line {
    constructor(points, radius = 0) {
      const p = [];
      points.forEach((q, i) => {
        const a = points[i - 1], b = points[i + 1];
        if (!radius || !a || !b) { p.push([q[0], q[1]]); return; }
        const la = Math.hypot(a[0] - q[0], a[1] - q[1]), lb = Math.hypot(b[0] - q[0], b[1] - q[1]);
        const r = Math.min(radius, la / 2, lb / 2);
        const s = [q[0] + (a[0] - q[0]) / la * r, q[1] + (a[1] - q[1]) / la * r], e = [q[0] + (b[0] - q[0]) / lb * r, q[1] + (b[1] - q[1]) / lb * r];
        for (let k = 0; k <= 8; k++) {
          const t = k / 8, u = 1 - t;
          p.push([u * u * s[0] + 2 * u * t * q[0] + t * t * e[0], u * u * s[1] + 2 * u * t * q[1] + t * t * e[1]]);
        }
      });
      this.p = p; this.d = [0];
      for (let i = 1; i < p.length; i++) this.d.push(this.d[i - 1] + Math.hypot(p[i][0] - p[i - 1][0], p[i][1] - p[i - 1][1]));
      this.length = this.d[this.d.length - 1];
    }
    at(d) {
      const D = this.d, P = this.p;
      d = Math.max(0, Math.min(this.length, d));
      let lo = 0, hi = D.length - 1;
      while (hi - lo > 1) { const m = (lo + hi) >> 1; if (D[m] <= d) lo = m; else hi = m; }
      const span = D[hi] - D[lo] || 1, t = (d - D[lo]) / span;
      return { x: P[lo][0] + (P[hi][0] - P[lo][0]) * t, z: P[lo][1] + (P[hi][1] - P[lo][1]) * t, dx: (P[hi][0] - P[lo][0]) / span, dz: (P[hi][1] - P[lo][1]) / span };
    }
    // Distance du point de la ligne le plus proche de (x, z).
    near(x, z) {
      let best = 1e9, out = 0;
      for (let i = 1; i < this.p.length; i++) {
        const [ax, az] = this.p[i - 1], [bx, bz] = this.p[i], ux = bx - ax, uz = bz - az, l2 = ux * ux + uz * uz || 1;
        const t = Math.max(0, Math.min(1, ((x - ax) * ux + (z - az) * uz) / l2)), e = Math.hypot(ax + ux * t - x, az + uz * t - z);
        if (e < best - 1e-9) { best = e; out = this.d[i - 1] + Math.sqrt(l2) * t; }
      }
      return out;
    }
  }

  const R = 1.4, X = 3, FIN = 9;
  // Une version du tapis par nombre de zones. Début et fin sont communs : une pièce garde sa version jusqu'au raccord.
  const belts = [
    [[-X, 5], [-X, 31], [X, 31], [X, FIN]],
    [[-X, 5], [-X, 52.5], [X, 52.5], [X, FIN]],
    [[-X, 5], [-X, 59], [36, 59], [36, 52.5], [X, 52.5], [X, FIN]],
  ].map(p => new Line(p, R));
  const joints = [31, 52.5].map((z, k) => ({
    before: belts[k].near(-X, z - R), after: belts[k].near(X, z - R), shift: belts[k + 1].length - belts[k].length,
  }));

  const FRAMES = {   // f : sens du tapis, o : vers l'atelier
    L: at => ({ x: -X, z: at, f: [0, 1], o: [-1, 0] }), R: at => ({ x: X, z: at, f: [0, -1], o: [1, 0] }),
    T: at => ({ x: at, z: 59, f: [1, 0], o: [0, 1] }), B: at => ({ x: at, z: 52.5, f: [-1, 0], o: [0, -1] }),
  };
  const frame = f => {
    const a = FRAMES[f.lane](f.at);
    a.world = (u, w) => [a.x + a.f[0] * u + a.o[0] * w, a.z + a.f[1] * u + a.o[1] * w];
    return a;
  };
  const SPUR = { u: 3.6, near: 0.95, far: 8.1, pitch: 1.12 };           // rouleaux d'entrée (-u) et de sortie (+u)
  const GRID = [[-1.15, 2.5], [1.15, 2.5], [-1.15, 4.9], [1.15, 4.9], [-1.15, 7.3], [1.15, 7.3]];

  // Cour des camions : tout le monde circule vers l'ouest, personne ne croise personne.
  const BAYS = [9, 5.6, 2.2, -1.2, -4.6, -8], GUEST = -12.6;
  const yard = { bays: BAYS, guest: GUEST, dockZ: -4.2, laneIn: -8.3, laneOut: -11.6, roadZ: -18, west: -16.5, east: -19.5, bend: 34, radius: 24, turn: 2.4 };
  const cache = new Map();
  yard.paths = x => {
    if (cache.has(x)) return cache.get(x);
    const y = yard, arc = [];
    for (let k = 0; k <= 10; k++) { const a = k / 10 * Math.PI / 2 * 0.98; arc.push([y.bend + (y.radius + 1.5) * Math.cos(a), y.west - y.radius - 1.5 + (y.radius + 1.5) * Math.sin(a)]); }
    const out = arc.slice().reverse().map(p => [-p[0], p[1]]);
    const set = {
      road: new Line([[y.bend + y.radius + 1.5, -78], ...arc, [23, y.west]]),
      enter: new Line([[23, y.west], [16.5, y.west], [16.5, y.laneIn], [x, y.laneIn], [x, y.laneIn - y.turn]], 2.4),
      back: new Line([[x, y.laneIn - y.turn], [x, y.dockZ]]),
      leave: new Line([[x, y.dockZ], [x, y.laneOut], [-19, y.laneOut], [-19, y.west], [-26, y.west], ...out, [-(y.bend + y.radius + 1.5), -78]], 2.4),
    };
    cache.set(x, set);
    return set;
  };

  const stockSpot = k => {   // rangées de l'entrepôt, puis un second étage
    const i = k % 48;
    return { x: 4.2 + (i % 8) * 1.18, z: 6.9 - Math.floor(i / 8) * 1.2, y: Math.floor(k / 48) * 1.4 };
  };

  Object.assign(TF, { Line, belts, joints, frame, SPUR, GRID, yard, stockSpot });
})(globalThis.TF = globalThis.TF || {});
