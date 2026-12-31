// Le sol et les tapis : une seule pièce, dont le contour se calcule et s'agrandit à l'achat.
(function (g) {
  const O = g.O, S = O.SITE, C = O.PALETTE;
  const FROM = [null, [-6.4, 15.6, 5.8, 23.6], [23.4, 16.8, 24, 28.4], [30, 46.4, 36.4, 47.4]];
  const STEP = .5, X0 = -27, Z0 = -10, NX = 134, NZ = 146;

  O.PAD_Z = -5.5; O.BAY_Z = -4.5;
  // grow : avancement 0..1 de chaque zone, bay et pad : dernier quai et dernier pas de tir (valeurs animées)
  O.shape = (grow, bay, pad, wide) => {
    const rects = [[Math.min(bay - 2.3, S.wreckX - 1.9), -4.3, pad + 3.2, 1, 1.3]], discs = [];
    S.floors.forEach((f, z) => { const t = z ? grow[z] : 1; if (t > 0) rects.push([0, 1, 2, 3].map(i => FROM[z] ? FROM[z][i] + (f[i] - FROM[z][i]) * t : f[i]).concat(1.7)); });
    S.pads.forEach((x, i) => { const r = 2.05 * Math.max(0, Math.min(1, (pad - x) / 2.5 + 1)) + (wide || 0); if (r > .4) discs.push([x, O.PAD_Z, r]); });
    return { rects, discs };
  };
  O.depth = ({ rects, discs }, x, z) => {
    let d = 1e3; const k = 1.1, join = e => { const h = Math.max(k - Math.abs(d - e), 0) / k; d = Math.min(d, e) - h * h * k * .25; };
    for (const [x0, z0, x1, z1, r] of rects) { const ax = Math.abs(x - (x0 + x1) / 2) - (x1 - x0) / 2 + r, az = Math.abs(z - (z0 + z1) / 2) - (z1 - z0) / 2 + r; join(Math.hypot(Math.max(ax, 0), Math.max(az, 0)) + Math.min(Math.max(ax, az), 0) - r); }
    for (const [a, b, r] of discs) join(Math.hypot(x - a, z - b) - r);
    return d;
  };

  O.floorKit = shape => {
    const k = new O.Kit(), D = new Float32Array((NX + 1) * (NZ + 1)), hull = O.rgb('#D9D4CA'), dark = O.rgb('#3A4456'), glow = O.rgb('#FFFFFF');
    for (let j = 0; j <= NZ; j++) for (let i = 0; i <= NX; i++) D[j * (NX + 1) + i] = O.depth(shape, X0 + i * STEP, Z0 + j * STEP);
    const out = p => { const e = .06, x = O.depth(shape, p[0] + e, p[1]) - O.depth(shape, p[0] - e, p[1]), z = O.depth(shape, p[0], p[1] + e) - O.depth(shape, p[0], p[1] - e), l = Math.hypot(x, z) || 1; return [x / l, z / l]; };
    const side = (a, b, A, B, y0, y1, in0, in1, ny, c, m) => {
      const q = k.n; for (const [p, n, y, s] of [[a, A, y0, in0], [b, B, y0, in0], [b, B, y1, in1], [a, A, y1, in1]]) k.vert(p[0] - n[0] * s, y, p[1] - n[1] * s, n[0], ny, n[1], c, m); k.i.push(q, q + 1, q + 2, q, q + 2, q + 3);
    };
    for (let j = 0; j < NZ; j++) for (let i = 0; i < NX; i++) {
      const o = j * (NX + 1) + i, d = [D[o], D[o + 1], D[o + NX + 2], D[o + NX + 1]];
      if (d[0] > 0 && d[1] > 0 && d[2] > 0 && d[3] > 0) continue;
      const x = X0 + i * STEP, z = Z0 + j * STEP, at = [[x, z], [x + STEP, z], [x + STEP, z + STEP], [x, z + STEP]], poly = [], cut = [];
      for (let e = 0; e < 4; e++) {
        const f = (e + 1) % 4; if (d[e] <= 0) poly.push([at[e][0], at[e][1], -d[e]]);
        if (d[e] <= 0 !== d[f] <= 0) { const t = d[e] / (d[e] - d[f]), p = [at[e][0] + (at[f][0] - at[e][0]) * t, at[e][1] + (at[f][1] - at[e][1]) * t, 0]; poly.push(p); cut.push(p); }
      }
      const q = k.n; for (const p of poly) k.vert(p[0], 0, p[1], 0, 1, 0, [Math.min(3, p[2]), 0, 0], -1);
      for (let e = 1; e < poly.length - 1; e++) k.i.push(q, q + e, q + e + 1);
      for (let e = 0; e + 1 < cut.length; e += 2) {
        const [a, b] = [cut[e], cut[e + 1]], l = Math.hypot(b[0] - a[0], b[1] - a[1]); if (l < 1e-5) continue;
        const A = out(a), B = out(b); side(a, b, A, B, 0, -.5, 0, 0, 0, hull, .3); side(a, b, A, B, -.5, -.62, .02, .02, 0, glow, -3); side(a, b, A, B, -.62, -1.5, 0, .5, -.5, dark, .2);
      }
    }
    return k;
  };

  // Tapis : dessus animé par le programme graphique, joues et piètement extrudés le long du tracé.
  O.beltKit = (track, s0, s1, dir, speed) => {
    const k = new O.Kit(), n = Math.max(1, Math.ceil((s1 - s0) / .3)), p = {}, prev = {}, hull = O.rgb(C.hull), dark = O.rgb(C.dark), orange = O.rgb(C.orange);
    const profile = [[.5, .44, dark], [.5, .54, hull], [.62, .54, hull], [.62, .3, orange], [.62, .22, dark], [.62, 0, dark]];
    const row = s => { track.at(s, p); return { x: p.x, z: p.z, dx: p.dx, dz: p.dz, s }; };
    let a = row(s0);
    for (let i = 1; i <= n; i++) {
      const b = row(s0 + (s1 - s0) * i / n), pt = (r, w, y) => [r.x + r.dz * w, y, r.z - r.dx * w];
      let q = k.n; for (const [r, w] of [[a, -1], [a, 1], [b, 1], [b, -1]]) k.vert(...pt(r, w * .5, .42), 0, 1, 0, [r.s * dir, w * .5, speed], -2); k.i.push(q, q + 1, q + 2, q, q + 2, q + 3);
      for (const w of [-1, 1]) for (let e = 0; e < profile.length - 1; e++) {
        const [u, y, ] = profile[e], [v, t, c] = profile[e + 1], out = e === 0 ? [-w, 0] : e === 1 ? [0, 1] : [w, 0]; q = k.n;
        for (const [r, m, h] of [[a, u, y], [a, v, t], [b, v, t], [b, u, y]]) k.vert(...pt(r, w * m, h), r.dz * out[0], out[1], -r.dx * out[0], c, .3);
        k.i.push(q, q + 1, q + 2, q, q + 2, q + 3);
      }
      a = b;
    }
    // rouleaux de bout
    for (const [s, e] of [[s0, -1], [s1, 1]]) { const r = row(s), yaw = Math.atan2(r.dx, r.dz); k.in(r.x + r.dx * e * .08, 0, r.z + r.dz * e * .08, yaw).cube(0, 0, 0, 1.24, .54, .2, C.hull, .3, .05).cube(0, .2, 0, 1.27, .1, .22, C.orange, .4, .02).out(); }
    return k;
  };
})(globalThis);
