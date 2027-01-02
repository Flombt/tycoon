// Le cadrage, sans image : où se pose la caméra et où se posent les cadrans. Mêmes calculs que CameraRig.cs et Cadrage.cs.
(function (TF) {
  'use strict';
  const PITCH = 46 * Math.PI / 180, YAW = -11.5 * Math.PI / 180, sa = Math.sin(YAW), ca = Math.cos(YAW), sp = Math.sin(PITCH), cp = Math.cos(PITCH);
  const AXES = { r: [ca, 0, -sa], u: [sa * sp, cp, ca * sp], f: [sa * cp, -sp, ca * cp] }, HAUT = 66, BAS = 84, clamp = (v, a, b) => Math.max(a, Math.min(b, v));
  const versSol = (a, b) => { const y = b / sp; return [a * ca + y * sa, -a * sa + y * ca]; };        // décalage d'écran en mètres → sol

  const cadrage = {
    AXES, cp, versSol, HAUT, BAS, depart: [0, 9.5],
    base: (w, h) => clamp(Math.min(w / 31.5, h / 42), 10, 26),
    // Où se posent les cadrans d'un atelier : au-dessus de la machine, jamais devant ceux qui y travaillent. [le long du tapis, hauteur, vers le fond]
    chantier: (spec, n) => !n ? [0, 6.6, 5] : spec.lane === 'B' ? [0, 5, 2] : [0, 4.9, 10],      // l'atelier royal tourne le dos à la route : son cadran passe côté tapis
    cycle: (spec, n) => spec.hidden ? [0, 4.6 + n * 0.62, 5] : [0, 4 + n * 0.3, 9.9],
    // L'emprise d'un sujet : le rectangle d'écran, en mètres autour de son point au sol, qui contient tout, hauteur comprise.
    vide: () => ({ x0: 1e9, x1: -1e9, y0: 1e9, y1: -1e9 }),
    ajouter(b, x, y, z, m = 0) {
      const sx = x * AXES.r[0] + z * AXES.r[2], sy = x * AXES.u[0] + y * AXES.u[1] + z * AXES.u[2];
      b.x0 = Math.min(b.x0, sx - m); b.x1 = Math.max(b.x1, sx + m); b.y0 = Math.min(b.y0, sy - m); b.y1 = Math.max(b.y1, sy + m); return b;
    },
    atelier(spec, frame, n, travaux) {
      const b = cadrage.vide(), v = TF.modeles.atelier(spec, Math.max(1, n)), c = frame.o[1], s = frame.o[0], pose = (u, y, w, m) => { const q = frame.world(u, w); cadrage.ajouter(b, q[0] - frame.x, y, q[1] - frame.z, m); };
      for (let k = 0; k < v.length; k += 10) cadrage.ajouter(b, v[k] * c + v[k + 2] * s, v[k + 1], -v[k] * s + v[k + 2] * c);
      if (spec.batch) pose(...cadrage.cycle(spec, n), 1);                       // le cadran, au plus haut
      if (travaux) pose(...cadrage.chantier(spec, n), 1.2);
      if (spec.role === 'gate') for (const x of [3.4, 13]) for (const z of [0, 7.6]) for (const y of [0, 1.8]) cadrage.ajouter(b, x - frame.x, y, z - frame.z);      // le stock et ses porteurs
      return b;
    },
    quai(portes) {   // les portes ouvertes, un camion devant chacune
      const b = cadrage.vide(), l = TF.yard.bays; for (const x of [l[portes - 1] - 1.9, l[0] + 1.9]) for (const z of [-8.8, 0.4]) for (const y of [0, 3.4]) cadrage.ajouter(b, x, y, z); return b;
    },
    // Tout le sujet entre les compteurs et la fiche, le plus grand possible.
    cadrer(b, ox, oz, haut, w, H, base) {
      const a = HAUT + 4, z = haut - 8, ppm = clamp(Math.min((z - a) / (b.y1 - b.y0), (w - 16) / (b.x1 - b.x0)), base * 0.45, base * 1.25), m = versSol((b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2), d = versSol(0, (H / 2 - (a + z) / 2) / ppm);
      return { x: ox + m[0] - d[0], z: oz + m[1] - d[1], ppm };
    },
    // Un cadran reste entier à l'écran, hors des compteurs, des boutons et des autres cadrans. Le premier arrivé garde sa place.
    placer(l, w, H, obstacles = []) {
      const out = [];
      for (const c of l) {
        const r = c.r; if (c.x < -r || c.x > w + r || c.y < 0 || c.y > H - BAS + r || obstacles.some(o => o.plein && c.x > o.x && c.x < o.x + o.w && c.y > o.y && c.y < o.y + o.h)) continue;
        const dans = (x, y) => [clamp(x, r + 4, w - r - 4), clamp(y, HAUT + r, H - BAS - r)];
        const gene = (x, y) => { for (const o of obstacles) if (x + r > o.x && x - r < o.x + o.w && y + r > o.y && y - r < o.y + o.h) return o; for (const p of out) if (Math.hypot(x - p.x, y - p.y) < r + p.r + 2) return { x: p.x - p.r, y: p.y - p.r, w: p.r * 2, h: p.r * 2 }; return null; };
        let [x, y] = dans(c.x, c.y), o = gene(x, y);
        if (o) {
          const essais = []; let q = [[x, y, o]];
          for (let tour = 0; tour < 3 && !essais.length; tour++) { const suite = []; for (const [a, b, g] of q) for (const [u, v] of [[a, g.y - r - 3], [g.x - r - 3, b], [g.x + g.w + r + 3, b], [a, g.y + g.h + r + 3]]) { const n = dans(u, v), e = gene(n[0], n[1]); if (e) suite.push([n[0], n[1], e]); else essais.push(n); } q = suite; }
          if (!essais.length) continue; essais.sort((a, b) => Math.hypot(a[0] - c.x, a[1] - c.y) - Math.hypot(b[0] - c.x, b[1] - c.y)); [x, y] = essais[0];
        }
        out.push(Object.assign({}, c, { x, y }));
      }
      return out;
    },
  };
  TF.cadrage = cadrage;
})(globalThis.TF = globalThis.TF || {});
