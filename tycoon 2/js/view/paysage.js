// La composition du paysage : des forêts denses, leurs lisières, des clairières, des rochers groupés et des sommets au loin.
// Elle ne touche à aucune règle. Traduite dans unity/Assets/Jeu/View/Paysage.cs : Tests/ compare les deux arbre par arbre.
(function () {
  'use strict';
  const rnd = (n, k) => { const v = Math.sin(n * 127.1 + k * 311.7) * 43758.5453; return v - Math.floor(v); };
  // De grandes taches lentes : une essence domine par massif, et la hauteur ondule d'un bout à l'autre de la vallée.
  const patch = (x, z) => (Math.sin(x * .11 + 1.3) + Math.sin(z * .13 + x * .05) + Math.sin((x + z) * .071 + 4)) / 3;
  const swell = (x, z) => (Math.sin(x * .19 + z * .07 + 2) + Math.sin(z * .23 - x * .06)) / 2;

  // Clairières : centre, demi-axes, angle. Placées là où la vue s'arrête : près de l'entrée, entre deux rues, au bord de la vallée.
  const GLADES = [
    [-27, -3, 7, 3.6, .2], [22, -2.2, 5.5, 2.4, -.1], [9.4, -19.4, 2.6, 2, 0], [-28, -24, 7, 5, .5], [30, -25, 8, 5.5, -.3], [-45, 8, 6.5, 8, .2], [-53, 33, 7, 9, -.3], [67, 6, 7.5, 6, .4],
    [19.5, 37.5, 5.5, 2.3, .1], [57, 36, 8, 5.5, -.4], [-52, 56, 8, 6, .5], [-18, 68, 11, 5, .1], [27, 70, 10, 5.5, -.2], [66, 62, 9, 7, .3], [-72, 12, 8, 7, 0], [-76, 70, 9, 7, .4], [90, 30, 9, 12, .2],
    [84, -14, 9, 6, -.3], [44, -52, 11, 7, .2], [-44, -55, 10, 7, -.2], [0, -70, 14, 6, 0], [74, -60, 9, 8, .5], [-82, -34, 9, 9, .2], [108, 70, 10, 9, 0], [-98, 42, 8, 10, .1], [116, -34, 9, 8, 0]
  ];
  // Repères rocheux au bord des clairières : centre, hauteur du grand rocher, nombre de blocs autour.
  const CRAGS = [
    [-31.5, -1.2, 2.5, 5], [25.6, -.6, 1.7, 4], [11, -19, 1.1, 3], [-24, -28, 3.2, 6], [35, -22, 3.6, 7], [-50, 12, 4.2, 7], [-50, 41, 3.8, 6], [72, 10, 4.6, 7], [22.6, 38, 1.9, 4], [62, 40, 4, 6],
    [-46, 60, 4.4, 7], [-9, 71, 4.8, 7], [34, 73, 4.4, 6], [73, 66, 5, 8], [-78, 18, 5, 7], [-70, 76, 5.5, 7], [96, 40, 5, 8], [90, -18, 4.4, 6], [36, -50, 4.4, 7], [-40, -55, 4.2, 6], [10, -74, 4, 6], [-88, -28, 5, 7]
  ];
  // Des rangs de sommets au nord, de plus en plus hauts, qui laissent passer la forêt entre eux.
  const PEAKS = [];
  for (const [z, step, w, h] of [[91, 17, 9, 5.5], [103, 12, 13, 8.5], [116, 12, 16, 12], [131, 13, 20, 16], [147, 15, 24, 20]])
    for (let x = -150; x < 170; x += step) {
      const n = 900 + PEAKS.length;
      if (z < 95 && rnd(n, 41) < .4) continue;        // le premier rang ne garde que ses sommets de l'ouest
      const k = .8 + rnd(n, 42) * .45;
      PEAKS.push({ x: x + (rnd(n, 43) - .5) * 8, z: z + (rnd(n, 44) - .5) * 7, w: w * k, h: h * k * (.85 + rnd(n, 45) * .3) });
    }

  // Moins de 1 : dans une clairière ; juste au-delà : sa lisière.
  function glade(x, z) {
    let best = 9;
    for (const [cx, cz, rx, rz, turn] of GLADES) {
      const c = Math.cos(turn), s = Math.sin(turn), dx = x - cx, dz = z - cz, a = (dx * c + dz * s) / rx, b = (dz * c - dx * s) / rz;
      best = Math.min(best, Math.sqrt(a * a + b * b));
    }
    return best + patch(x * 3, z * 3) * .14;
  }
  const rocky = (x, z) => CRAGS.some(([cx, cz, h]) => Math.hypot(x - cx, z - cz) < h * .62 + .9) || PEAKS.some(p => Math.hypot(x - p.x, z - p.z) < p.w * .43);

  // Ce qui pousse en ce point de la grille : une essence et sa taille, ou rien.
  function grow(x, z, n) {
    if (rocky(x, z)) return null;
    const r = rnd(n, 6), q = rnd(n, 7), g = glade(x, z), p = patch(x, z);
    if (g < .84) return r < .07 ? { k: 'foret-c', size: .2 + q * .16, zone: 0 } : null;
    const first = p > .22 ? 'foret-b' : p < -.22 ? 'foret-c' : 'foret-a', other = p > .22 ? 'foret-a' : p < -.22 ? 'foret-a' : 'foret-b', k = r < .8 ? first : other;
    if (g < 1.3) return q < .16 ? null : { k, size: .34 + (g - .84) * .95 + q * .12, zone: 1 };
    return { k, size: .92 + swell(x, z) * .2 + q * .12, zone: 2 };
  }
  // Les repères rocheux : le grand rocher, ses blocs d'un même côté, et quelques jeunes sapins à son pied.
  function crags() {
    const all = [];
    CRAGS.forEach(([x, z, h, n], i) => {
      const side = rnd(i, 61) * 2 * Math.PI;
      all.push({ x, z, h, k: 'massif', a: rnd(i, 62) * 6 });
      for (let j = 0; j < n; j++) {
        const a = side + (j / n - .5) * 3.4 + (rnd(i * 9 + j, 63) - .5) * .5, d = h * (.52 + rnd(i * 9 + j, 64) * .4) + .35;
        all.push({ x: x + Math.cos(a) * d * 1.2, z: z + Math.sin(a) * d, h: h * (.16 + rnd(i * 9 + j, 65) * .26), k: 'bloc', a: j * 1.9 });
      }
      for (let j = 0; j < 3; j++) { const a = side + Math.PI + (j - 1) * .75, d = h * .62 + .7; all.push({ x: x + Math.cos(a) * d, z: z + Math.sin(a) * d, h: .8 + rnd(i * 9 + j, 66) * 1.1, k: j === 1 ? 'foret-b' : 'foret-a', a: j }); }
    });
    return all;
  }
  T.paysage = { GLADES, CRAGS, PEAKS, patch, glade, rocky, grow, crags };
})();
