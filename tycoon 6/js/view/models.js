// Tous les modèles du jeu. La cuvette est faite de pièces que chaque atelier ajoute vraiment.
(function (TF) {
  'use strict';
  const { Forme, MAT } = TF, G = MAT.gloss, M = MAT.metal, L = MAT.glow, W = MAT.water;
  const C = { blanc: 0xF6F4EE, creme: 0xF3E6CC, bois: 0xC58A4E, boisF: 0x9A6536, acier: 0xB9C4CF, acierF: 0x7C8A99, nuit: 0x2B3A55, noir: 0x353B47, or: 0xF7C145, orF: 0xD9982B,
    brique: 0xCB6B4C, briqueF: 0xA9523A, rouge: 0xE5484D, bleu: 0x2F86F0, teal: 0x13A39A, vert: 0x35B26B, violet: 0x8662E8, orange: 0xFF8A30, rose: 0xF58FB4, jaune: 0xFFCE52, eau: 0x55C4EE, argile: 0xC98F68, carton: 0xD9A566, velours: 0xC22A4A, feuille: 0x4E9E45, feuilleC: 0x74BE4F };
  const make = f => { const o = new Forme(); f(o); return o.data(); };

  // ------------------------------------------------------------------ la cuvette
  const BOL = [[0, 0.27, 0.36, 0.04], [0.05, 0.27, 0.36, 0.04], [0.09, 0.22, 0.3, 0.05], [0.24, 0.21, 0.29, 0.03], [0.4, 0.32, 0.42, -0.04], [0.52, 0.38, 0.49, -0.07], [0.58, 0.38, 0.49, -0.07], [0.6, 0.35, 0.46, -0.07], [0.6, 0.3, 0.4, -0.07], [0.5, 0.27, 0.36, -0.06], [0.36, 0.16, 0.2, -0.02], [0.34, 0, 0, -0.02]];
  const pieces = {
    argile: f => { f.loft(0, 0, BOL, 0xFFFFFF, MAT.tint, 20); f.box(0, 0.12, 0.42, 0.5, 0.48, 0.24, 0xFFFFFF, MAT.tint, 0.07); },
    bol: f => { f.loft(0, 0, BOL, 0xFFFFFF, MAT.tintGloss, 20); f.box(0, 0.12, 0.42, 0.5, 0.48, 0.24, 0xFFFFFF, MAT.tintGloss, 0.07); f.loft(0, 0, [[0.41, 0.2, 0.26, -0.04], [0.411, 0, 0, -0.04]], C.eau, W, 16); },
    reservoir: f => { f.box(0, 0.6, 0.44, 0.7, 0.52, 0.26, 0xFFFFFF, MAT.tintGloss, 0.06); f.box(0, 1.1, 0.44, 0.76, 0.08, 0.32, 0xFFFFFF, MAT.tintGloss, 0.035); f.cyl(0, 1.17, 0.44, 0.075, 0.075, 0.04, C.acier, M, 14); f.rod([0.24, 0.95, 0.3], [0.37, 0.95, 0.28], 0.025, C.acier, M); },
    decor: f => { f.loft(0, 0, [[0.43, 0.345, 0.445, -0.045], [0.5, 0.383, 0.493, -0.065]], 0xFFFFFF, MAT.tintGloss, 20);
      for (let k = 0; k < 7; k++) { const a = -Math.PI * (0.08 + k * 0.14), x = Math.cos(a) * 0.385, z = -0.07 + Math.sin(a) * 0.5; f.ball(x, 0.47, z, 0.035, 0.035, 0.035, k % 2 ? C.blanc : C.jaune, G, 6); } },
    jets: f => { f.box(0.44, 0.52, 0.06, 0.13, 0.12, 0.44, C.nuit, G, 0.04); for (let k = 0; k < 3; k++) f.box(0.45, 0.635, -0.08 + k * 0.13, 0.07, 0.02, 0.07, [0x5CF0E0, 0xFFD54F, 0xFF7FB0][k], L, 0.01); f.box(-0.43, 0.54, 0.1, 0.06, 0.06, 0.3, 0x5CF0E0, L, 0.02); },
    dorure: f => { f.loft(0, 0, [[0, 0.3, 0.39, 0.04], [0.06, 0.3, 0.39, 0.04], [0.08, 0.26, 0.34, 0.045]], C.or, M, 20); f.ring(0, 0.56, -0.07, 0.375, 0.485, 0.03, C.or, M, 26); f.box(0, 1.08, 0.44, 0.79, 0.045, 0.35, C.or, M, 0.02); },
    royal: f => { f.ring(0, 1.24, 0.44, 0.19, 0.19, 0.035, C.or, M, 18);
      for (let k = 0; k < 6; k++) { const a = k / 6 * Math.PI * 2; f.cone(Math.cos(a) * 0.19, 1.25, 0.44 + Math.sin(a) * 0.19, 0.06, 0.2, C.or, M, 6); f.ball(Math.cos(a) * 0.19, 1.46, 0.44 + Math.sin(a) * 0.19, 0.03, 0.03, 0.03, C.rouge, G, 6); }
      f.ball(0, 1.27, 0.44, 0.17, 0.13, 0.17, C.velours, 0, 12); f.ring(0, 0.65, -0.07, 0.31, 0.41, 0.075, C.velours, 0, 26, 0.05); },
    essai: f => { f.at(0.2, 0.84, 0.305, 0, 1, Math.PI / 2).cyl(0, -0.02, 0, 0.12, 0.12, 0.04, C.vert, G, 14).end(); f.box(0.18, 0.79, 0.27, 0.03, 0.07, 0.02, C.blanc, 0, 0.005); f.at(0.2, 0.79, 0.27, 0, 1, 0, -0.7).box(0.03, 0, 0, 0.03, 0.12, 0.02, C.blanc, 0, 0.005).end(); },
    papier: f => { f.rod([-0.47, 0.72, 0.18], [-0.47, 0.72, -0.2], 0.022, C.acier, M); f.at(-0.47, 0.72, 0.13, 0, 1, -Math.PI / 2).cyl(0, 0, 0, 0.115, 0.115, 0.26, 0xFFFFFF, 0, 14, 0.01).end(); f.box(-0.575, 0.5, 0, 0.012, 0.23, 0.24, 0xFFFFFF, 0, 0.004); },
    abattant: f => { f.ring(0, 0.625, -0.07, 0.31, 0.41, 0.065, 0xFFFFFF, MAT.tintGloss, 28, 0.032); f.at(0, 0.66, 0.27, 0, 1, -1.42).loft(0, -0.4, [[0, 0.34, 0.42], [0.05, 0.35, 0.43], [0.07, 0.31, 0.39], [0.07, 0, 0]], 0xFFFFFF, MAT.tintGloss, 22).end(); },
    colis: f => { for (const x of [-0.36, 0, 0.36]) f.box(x, -0.14, 0.02, 0.22, 0.05, 1.12, C.bois, 0, 0.01); for (const z of [-0.42, 0.04, 0.48]) f.box(0, -0.2, z, 0.98, 0.07, 0.14, C.boisF, 0, 0.01);
      f.box(0, 0.23, -0.31, 0.62, 0.09, 0.06, C.rouge, G, 0.02); f.ball(-0.12, 0.33, -0.36, 0.13, 0.08, 0.05, C.rouge, G, 10); f.ball(0.12, 0.33, -0.36, 0.13, 0.08, 0.05, C.rouge, G, 10); f.ball(0, 0.32, -0.38, 0.06, 0.06, 0.05, 0xFF7074, G, 8); },
  };

  // ------------------------------------------------------------------ les gens : quelques pièces animées
  const gens = {
    corps: f => { f.box(0, 0.42, 0, 0.5, 0.56, 0.36, 0xFFFFFF, MAT.tint, 0.13); f.box(0, 0.42, 0.13, 0.32, 0.36, 0.14, 0x34507A, 0, 0.05); f.box(0, 0.42, 0, 0.51, 0.1, 0.37, 0x34507A, 0, 0.05); },
    tete: f => { f.ball(0, 0, 0, 0.225, 0.22, 0.215, 0xFFFFFF, MAT.tint, 16); f.ball(-0.08, 0.02, 0.2, 0.026, 0.036, 0.02, 0x2B2B33, G, 6); f.ball(0.08, 0.02, 0.2, 0.026, 0.036, 0.02, 0x2B2B33, G, 6); f.ball(0, -0.04, 0.215, 0.035, 0.03, 0.03, 0xEBA98A, 0, 6); },
    casque: f => { f.loft(0, 0, [[0.05, 0.25, 0.25], [0.14, 0.24, 0.24], [0.24, 0.15, 0.15], [0.27, 0, 0]], 0xFFFFFF, MAT.tintGloss, 16); f.loft(0, 0, [[0.045, 0.3, 0.33, 0.04], [0.075, 0.29, 0.32, 0.04], [0.08, 0.2, 0.2]], 0xFFFFFF, MAT.tintGloss, 16); f.box(0, 0.12, 0, 0.06, 0.17, 0.46, C.blanc, 0, 0.03); },
    bras: f => { f.box(0, -0.36, 0, 0.14, 0.38, 0.15, 0xFFFFFF, MAT.tint, 0.06); f.ball(0, -0.38, 0, 0.085, 0.085, 0.085, 0xF2C09A, 0, 8); },
    jambe: f => { f.box(0, -0.38, 0, 0.17, 0.36, 0.18, 0x34507A, 0, 0.05); f.box(0, -0.43, 0.04, 0.19, 0.12, 0.28, 0x3A2F2B, 0, 0.05); },
  };

  // ------------------------------------------------------------------ véhicules (avant vers +z)
  const roues = (f, zs, x, r = 0.36) => { for (const z of zs) for (const s of [-1, 1]) f.at(s * x, r, z, 0, 1, 0, Math.PI / 2).cyl(0, -0.13, 0, r, r, 0.26, C.noir, 0, 16).cyl(0, -0.14, 0, r * 0.5, r * 0.5, 0.28, C.acier, M, 12).end(); };
  const camion = f => {
    f.box(0, 0.42, 0, 1.7, 0.24, 4.9, C.noir, 0, 0.06); roues(f, [1.65, -0.85, -1.7], 0.82);
    f.box(0, 0.6, 1.72, 1.86, 1.05, 1.36, 0xFFFFFF, MAT.tintGloss, 0.16); f.box(0, 1.5, 1.6, 1.74, 0.62, 1.1, 0xFFFFFF, MAT.tintGloss, 0.16);
    f.box(0, 1.52, 2.13, 1.5, 0.46, 0.1, 0x8FD4F2, G, 0.04); for (const s of [-1, 1]) { f.box(s * 0.86, 1.54, 1.66, 0.06, 0.4, 0.62, 0x8FD4F2, G, 0.03); f.box(s * 0.64, 0.78, 2.4, 0.3, 0.2, 0.06, 0xFFF3B8, L, 0.03); }
    f.box(0, 0.5, 2.42, 1.8, 0.2, 0.12, C.acierF, M, 0.05);
    f.box(0, 0.62, -0.85, 2.04, 1.96, 3.24, C.blanc, G, 0.1); f.box(0, 0.98, -0.85, 2.07, 0.24, 3.26, 0xFFFFFF, MAT.tintGloss, 0.05);
    for (const s of [-1, 1]) f.at(s * 1.035, 1.88, -0.85, 0, 1, 0, s * -Math.PI / 2).loft(0, 0, [[0, 0.44, 0.58, 0.1], [0.03, 0.42, 0.56, 0.1], [0.03, 0.27, 0.38, 0.1], [0.01, 0.27, 0.38, 0.1], [0.01, 0, 0, 0.1]], 0xFFFFFF, MAT.tintGloss, 20).end();
    f.box(0, 0.7, -2.48, 1.76, 1.75, 0.04, 0x5C6B80, 0, 0.02);
  };
  const fourgon = f => {
    f.box(0, 0.4, 0, 1.76, 1.36, 3.7, C.teal, G, 0.26); roues(f, [1.15, -1.15], 0.8, 0.34); f.box(0, 1.1, 1.76, 1.5, 0.52, 0.16, 0x8FD4F2, G, 0.06); f.box(0, 0.42, 1.84, 1.6, 0.2, 0.14, C.blanc, G, 0.05);
    for (const s of [-1, 1]) { f.box(s * 0.6, 0.74, 1.85, 0.28, 0.18, 0.06, 0xFFF3B8, L, 0.03); f.box(s * 0.88, 1.1, 0.8, 0.05, 0.42, 0.8, 0x8FD4F2, G, 0.03); }
    f.at(0, 1.78, 0.6, 0, 1, -1.25).cyl(0, 0, 0, 0.09, 0.09, 2.3, C.bois, 0, 12).loft(0, 0, [[-0.62, 0.62, 0.62], [-0.5, 0.64, 0.64], [-0.3, 0.42, 0.42], [-0.12, 0.2, 0.2], [0.08, 0.14, 0.14]], C.rouge, G, 20).end();
  };

  // Des lettres en relief, traits arrondis, lisibles de la vue de départ. Une hauteur de lettre vaut 1.
  const LETTRES = { T: [0.62, [[0, 1], [0.62, 1]], [[0.31, 1], [0.31, 0]]], R: [0.56, [[0, 0], [0, 1], [0.36, 1], [0.54, 0.88], [0.54, 0.64], [0.36, 0.5], [0, 0.5]], [[0.3, 0.5], [0.56, 0]]], N: [0.58, [[0, 0], [0, 1], [0.58, 0], [0.58, 1]]], E: [0.5, [[0.5, 1], [0, 1], [0, 0], [0.5, 0]], [[0, 0.52], [0.42, 0.52]]],
    'Ô': [0.72, Array.from({ length: 13 }, (_, k) => [0.36 + 0.36 * Math.cos(k / 6 * Math.PI), 0.5 + 0.5 * Math.sin(k / 6 * Math.PI)]), [[0.14, 1.2], [0.36, 1.4], [0.58, 1.2]]], C: [0.6, Array.from({ length: 9 }, (_, k) => [0.36 + 0.36 * Math.cos((0.25 + k * 0.1875) * Math.PI), 0.5 + 0.5 * Math.sin((0.25 + k * 0.1875) * Math.PI)])],
    I: [0, [[0, 0], [0, 1]]], '&': [0.66, [[0.66, 0], [0.14, 0.72], [0.18, 0.93], [0.32, 1], [0.46, 0.92], [0.44, 0.72], [0.08, 0.38], [0.03, 0.16], [0.16, 0], [0.36, 0.02], [0.64, 0.4]]], ' ': [0.2] };
  const ecrire = (f, texte, y, h, col, m, r = 0.085) => {     // centré sur x = 0, face aux z négatifs
    const pas = 0.26; let x = -[...texte].reduce((a, c) => a + LETTRES[c][0] + pas, -pas) * h / 2;
    for (const c of texte) { const [l, ...traits] = LETTRES[c]; for (const t of traits) t.forEach((p, k) => { const b = [x + p[0] * h, y + p[1] * h, 0]; f.ball(...b, r * h, r * h, r * h, col, m, 8); if (k) f.rod([x + t[k - 1][0] * h, y + t[k - 1][1] * h, 0], b, r * h, col, m, 6); }); x += (l + pas) * h; }
  };
  const fenetre = (f, x, y, z, w, h) => { f.box(x, y, z, w + 0.16, h + 0.16, 0.1, C.blanc, 0, 0.03); f.box(x, y + 0.08, z - 0.05, w, h, 0.06, 0x8FD4F2, G, 0.02); f.box(x, y + 0.08, z - 0.08, 0.05, h, 0.04, C.blanc, 0, 0.01); f.box(x, y - 0.06, z - 0.08, w + 0.3, 0.08, 0.2, C.bois, 0, 0.02); };
  const maison = (f, n) => {
    const h = n > 1 ? 3.7 : 2.3, d = 1.7; f.box(0, 0, 0, 4, 0.22, 3.9, 0xC9BDA8, 0, 0.05); f.box(0, 0.2, 0, 3.5, h, d * 2, C.creme, 0, 0.06); f.box(0, 0.2, 0, 3.56, 0.42, d * 2 + 0.06, C.brique, 0, 0.04);
    for (const s of [-1, 1]) for (const e of [-1, 1]) f.box(s * 1.7, 0.2, e * (d - 0.04), 0.24, h, 0.24, C.blanc, 0, 0.04);
    f.box(0, 0.2, -d - 0.02, 1.16, 1.72, 0.14, C.blanc, 0, 0.04); for (const s of [-1, 1]) { f.box(s * 0.25, 0.2, -d - 0.08, 0.47, 1.56, 0.1, C.teal, G, 0.03); f.box(s * 0.25, 0.95, -d - 0.13, 0.28, 0.6, 0.05, 0x8FD4F2, G, 0.02); f.ball(s * 0.07, 0.9, -d - 0.17, 0.045, 0.045, 0.045, C.or, M, 6); fenetre(f, s * 1.12, 0.95, -d - 0.02, 0.56, 0.78); }
    f.box(0, 0.1, -d - 0.42, 1.5, 0.12, 0.6, 0xC9BDA8, 0, 0.03); for (let k = 0; k < 6; k++) f.at(-0.75 + k * 0.3, 2.06, -d - 0.34, 0, 1, -0.5).box(0, 0, 0, 0.3, 0.06, 0.72, k % 2 ? C.blanc : C.rouge, 0, 0.01).end();
    for (const z of [-0.85, 0.75]) f.at(1.76, 0, z, -Math.PI / 2).box(0, 0.95, 0, 0.78, 0.9, 0.08, C.blanc, 0, 0.02).box(0, 1.02, -0.04, 0.62, 0.76, 0.06, 0x8FD4F2, G, 0.02).end();
    if (n > 1) { f.box(0, 2.18, 0, 3.66, 0.14, d * 2 + 0.16, C.teal, G, 0.04); for (const x of [-1.1, 0, 1.1]) fenetre(f, x, 2.62, -d - 0.02, 0.6, 0.76); for (const z of [-0.85, 0.75]) f.at(1.76, 0, z, -Math.PI / 2).box(0, 2.58, 0, 0.78, 0.86, 0.08, C.blanc, 0, 0.02).box(0, 2.65, -0.04, 0.62, 0.72, 0.06, 0x8FD4F2, G, 0.02).end(); }
    const pente = 0.66, y = h + 0.2, c = Math.cos(pente), T = Math.tan(pente), toit = n > 2 ? C.violet : C.teal;      // deux versants épais, un faîtage, deux pignons
    for (const s of [-1, 1]) f.at(0, y + d * T / 2 + 0.06, s * (d / 2 + 0.08), 0, 1, s * pente).box(0, -0.09, 0, 4.1, 0.18, (d + 0.5) / c, toit, 0, 0.05).end();
    for (const s of [-1, 1]) for (let k = 0; k < 5; k++) f.box(s * 1.66, y + k * d * T / 5 - 0.02, 0, 0.16, d * T / 5 + 0.02, d * 2 * (1 - (k + 0.6) / 5), C.creme, 0, 0.01);
    f.rod([-2.05, y + d * T + 0.14, 0], [2.05, y + d * T + 0.14, 0], 0.11, n > 2 ? C.or : C.blanc, n > 2 ? M : 0); f.box(1.25, y + 0.5, 1.05, 0.5, 1.3, 0.5, C.brique, 0, 0.04); f.box(1.25, y + 1.76, 1.05, 0.62, 0.14, 0.62, C.creme, 0, 0.03);
    f.at(0, y + d * T / 2 + 0.24, -d / 2 - 0.16, 0, 1, Math.PI / 2 - pente); f.box(0, -1.05, 0.02, 4.3, 2.16, 0.16, C.or, M, 0.06); f.box(0, -0.97, -0.04, 4.14, 2, 0.16, C.nuit, 0, 0.05); f.at(0, 0, -0.16); ecrire(f, 'TRÔNE', -0.24, 0.86, 0xFFE9B0, L); ecrire(f, '& CIE', -0.82, 0.4, C.blanc, L, 0.1); f.end(); f.end();      // l'enseigne, couchée sur le versant qu'on voit
    if (n > 1) for (const s of [-1, 1]) { f.cyl(s * 1.95, 0.2, -d - 0.3, 0.05, 0.04, 3.6, C.acier, M, 8); f.box(s * 1.95 + 0.32, 3.2, -d - 0.3, 0.6, 0.42, 0.04, s > 0 ? C.rouge : C.jaune, 0, 0.01); f.ball(s * 1.95, 3.84, -d - 0.3, 0.08, 0.08, 0.08, C.or, M, 8); }
    if (n > 2) { const Y = y + d * T; f.box(0, Y - 0.3, 0.5, 1.2, 1.5, 1.2, C.blanc, 0, 0.05); f.at(0, Y + 0.72, -0.12, 0, 1, Math.PI / 2).cyl(0, -0.03, 0, 0.42, 0.42, 0.06, C.or, M, 18).cyl(0, -0.07, 0, 0.34, 0.34, 0.06, C.blanc, 0, 18).end(); f.box(0.05, Y + 0.7, -0.2, 0.05, 0.26, 0.03, C.nuit, 0, 0.01); f.box(0.1, Y + 0.68, -0.2, 0.22, 0.05, 0.03, C.nuit, 0, 0.01); f.loft(0, 0.5, [[Y + 1.2, 0.82, 0.82], [Y + 1.34, 0.78, 0.78], [Y + 1.75, 0.55, 0.55], [Y + 2, 0.18, 0.18], [Y + 2.3, 0, 0]], C.or, M, 20); }
  };

  // ------------------------------------------------------------------ nature et décor
  const decor = {
    arbreA: f => { f.cyl(0, 0, 0, 0.2, 0.15, 0.9, C.boisF, 0, 8); f.loft(0, 0, [[0.6, 0.5, 0.5], [0.8, 1.15, 1.15], [2.1, 0.45, 0.45], [2.15, 0, 0]], 0xFFFFFF, MAT.tint, 12); f.loft(0, 0, [[1.7, 0.4, 0.4], [1.85, 0.86, 0.86], [3.3, 0, 0]], 0xFFFFFF, MAT.tint, 12); },
    arbreB: f => { f.cyl(0, 0, 0, 0.2, 0.16, 1.1, C.boisF, 0, 8); f.ball(0, 1.8, 0, 1.1, 1, 1.1, 0xFFFFFF, MAT.tint, 14); f.ball(0.45, 2.4, 0.2, 0.7, 0.65, 0.7, 0xFFFFFF, MAT.tint, 12); f.ball(-0.5, 2.2, -0.2, 0.6, 0.55, 0.6, 0xFFFFFF, MAT.tint, 12); },
    buisson: f => { f.ball(0, 0.28, 0, 0.55, 0.42, 0.5, 0xFFFFFF, MAT.tint, 10); f.ball(0.4, 0.22, 0.1, 0.36, 0.3, 0.36, 0xFFFFFF, MAT.tint, 10); },
    fleur: f => { for (const [x, z, h] of [[0, 0, 0.34], [0.28, 0.14, 0.26], [-0.22, 0.2, 0.3], [0.08, -0.26, 0.24]]) { f.cyl(x, 0, z, 0.02, 0.02, h, C.feuille, 0, 4); f.ball(x, h + 0.04, z, 0.1, 0.07, 0.1, 0xFFFFFF, MAT.tint, 7); f.ball(x, h + 0.09, z, 0.04, 0.03, 0.04, C.jaune, 0, 5); } },
    rocher: f => { f.loft(0, 0, [[0, 0.62, 0.5], [0.3, 0.55, 0.44], [0.52, 0.28, 0.24], [0.55, 0, 0]], 0xB9B7AC, 0, 7, true); f.loft(0.6, 0.2, [[0, 0.3, 0.28], [0.22, 0.2, 0.18], [0.24, 0, 0]], 0xA9A89E, 0, 6, true); },
    bac: f => { f.box(0, 0, 0, 1.5, 0.42, 1.5, C.blanc, 0, 0.1); f.box(0, 0.36, 0, 1.24, 0.08, 1.24, 0x6B4A32, 0, 0.03); f.ball(0, 0.75, 0, 0.55, 0.48, 0.55, C.feuilleC, 0, 12); for (let k = 0; k < 7; k++) { const a = k * 0.9; f.ball(Math.cos(a) * 0.48, 0.62 + (k % 3) * 0.14, Math.sin(a) * 0.48, 0.1, 0.09, 0.1, [C.rose, C.blanc, C.jaune][k % 3], 0, 7); } },
    lampe: f => { f.cyl(0, 0, 0, 0.16, 0.12, 0.2, C.nuit, 0, 10); f.cyl(0, 0.1, 0, 0.06, 0.05, 2.5, C.nuit, 0, 8); f.ball(0, 2.72, 0, 0.24, 0.24, 0.24, 0xFFF1C2, L, 12); f.cyl(0, 2.9, 0, 0.2, 0.05, 0.12, C.nuit, 0, 10); },
    // La fontaine de la cour intérieure : la mascotte de l'usine.
    fontaine: f => { f.cyl(0, 0, 0, 1.95, 1.9, 0.4, C.creme, 0, 30); f.loft(0, 0, [[0.41, 1.68, 1.68], [0.411, 0, 0]], C.eau, W, 26); f.cyl(0, 0.2, 0, 0.8, 0.62, 0.55, C.blanc, 0, 20); f.at(0, 0.72, 0, 0, 1.55);
      f.loft(0, 0, BOL, C.blanc, G, 26); f.box(0, 0.12, 0.42, 0.5, 0.48, 0.24, C.blanc, G, 0.07); f.box(0, 0.6, 0.44, 0.7, 0.52, 0.26, C.blanc, G, 0.06); f.box(0, 1.1, 0.44, 0.76, 0.08, 0.32, C.or, M, 0.035); f.loft(0, 0, [[0.52, 0.27, 0.36, -0.06], [0.521, 0, 0, -0.06]], C.eau, W, 18); f.ring(0, 0.6, -0.07, 0.34, 0.45, 0.035, C.or, M, 28); f.end(); },
    boule: f => f.ball(0, 0, 0, 0.5, 0.5, 0.5, 0xFFFFFF, MAT.tint, 10), eclat: f => f.ball(0, 0, 0, 0.5, 0.5, 0.5, 0xFFFFFF, MAT.tintGlow, 8),
    goutte: f => f.ball(0, 0, 0, 0.5, 0.5, 0.5, C.eau, W, 8), piece: f => f.at(0, 0, 0, 0, 1, Math.PI / 2).cyl(0, -0.05, 0, 0.3, 0.3, 0.1, C.or, M, 16).cyl(0, -0.07, 0, 0.18, 0.18, 0.14, C.jaune, M, 12).end(),
    latte: f => f.box(0, 0, 0, 0.72, 0.03, 0.09, 0x6C7686, 0, 0.01),
    // La maison de l'usine, dans la cour : un vrai bâtiment, avec portes, fenêtres, toit et enseigne. Un étage au deuxième hall, un clocheton doré au troisième.
    accueil1: f => maison(f, 1), accueil2: f => maison(f, 2), accueil3: f => maison(f, 3),
    // Le store d'une cabine d'essai, accroché à son linteau : un mètre de haut, déroulé par l'échelle.
    store: f => { const t = [C.teal, C.creme, C.vert, C.creme, C.teal, C.creme, C.vert]; for (let k = 0; k < 7; k++) f.box(0, -(k + 1) / 7, 0, 0.1, 1 / 7, TF.gestes.STORE.large - 0.14, t[k], 0, 0.004); f.box(0, -1, 0, 0.14, 0.05, TF.gestes.STORE.large - 0.08, C.acier, M, 0.01); },
    echafaud: f => { for (const x of [-1.6, 1.6]) for (const z of [-1.6, 1.6]) f.cyl(x, 0, z, 0.07, 0.07, 3, C.jaune, 0, 8); for (const y of [1.2, 2.5]) { f.box(0, y, 0, 3.5, 0.1, 3.5, C.bois, 0, 0.03); for (const s of [-1.6, 1.6]) { f.rod([-1.6, y + 0.45, s], [1.6, y + 0.45, s], 0.05, C.jaune); f.rod([s, y + 0.45, -1.6], [s, y + 0.45, 1.6], 0.05, C.jaune); } } f.rod([-1.6, 0, -1.66], [1.6, 1.2, -1.66], 0.05, C.orange); f.rod([1.6, 1.2, -1.66], [-1.6, 2.5, -1.66], 0.05, C.orange); },
    diable: f => { f.box(0, 0.12, 0.3, 0.8, 0.06, 0.9, C.orange, 0, 0.02); for (const s of [-0.3, 0.3]) { f.rod([s, 0.15, -0.12], [s, 1.05, -0.24], 0.035, C.orange); f.at(s, 0.13, -0.1, 0, 1, 0, Math.PI / 2).cyl(0, -0.05, 0, 0.13, 0.13, 0.1, C.noir, 0, 12).end(); } },
    quai: f => { f.box(0, 0, 0, 2.5, 0.34, 0.8, 0x9AA5B2, 0, 0.05); for (let k = 0; k < 6; k++) f.box(-1.04 + k * 0.415, 0.3, -0.3, 0.21, 0.06, 0.2, k % 2 ? C.noir : C.jaune, 0, 0.01); for (const s of [-1.42, 1.42]) { f.cyl(s, 0, -0.15, 0.13, 0.13, 0.95, C.jaune, 0, 10); f.cyl(s, 0.42, -0.15, 0.137, 0.137, 0.2, C.noir, 0, 10, 0.001); } },
  };

  // ------------------------------------------------------------------ les ateliers : X le long du tapis, Z vers le fond
  const tambour = (f, x, z, r, h, col, m = 0) => { f.cyl(x, 0, z, r, r, h, col, m, 20); f.ring(x, h * 0.33, z, r, r, 0.05, C.acierF, M, 20); f.ring(x, h * 0.72, z, r, r, 0.05, C.acierF, M, 20); };
  const caisse = (f, x, y, z, s, ry = 0, ruban = C.creme) => f.at(x, y, z, ry).box(0, 0, 0, s, s * 0.8, s, C.carton, 0, 0.03).box(0, 0.005, 0, s * 0.2, s * 0.81, s * 1.01, ruban, 0, 0.02).end();
  const signature = {
    moulage(f, n) {
      for (let k = 0; k < 1 + (n >> 1); k++) { const x = -3 + k * 2.9; f.cyl(x, 0.5, 9.9, 0.95, 0.95, 1.5 + n * 0.32, C.creme, G, 22); f.cone(x, 2 + n * 0.32, 9.9, 1.05, 0.9, C.orange, 0, 22); f.cyl(x, 0.1, 9.9, 0.4, 0.9, 0.5, C.acierF, M, 16); for (const s of [-0.6, 0.6]) f.cyl(x + s, 0, 9.4, 0.08, 0.08, 0.7, C.acierF, M, 6); }
      f.ball(3.3, 0.05, 9.6, 1.15 + n * 0.08, 0.7 + n * 0.12, 0.95, C.argile, 0, 14); f.ball(2.6, 0.02, 9.1, 0.6, 0.45, 0.55, 0xB97D57, 0, 12);
      if (n > 3) f.pipe([[-3, 3.3 + n * 0.1, 9.9], [-3, 4.4, 9.9], [2.8, 4.4, 9.9], [2.8, 3.4, 9.9]], 0.16, C.acier, M);
    },
    emaillage(f, n) {
      const w = 4 + n * 0.9; f.box(0, 0, 9.9, w, 2.1 + n * 0.22, 0.3, 0xDDF1F4, G, 0.08); f.box(0, 2 + n * 0.22, 9.6, w + 0.3, 0.2, 1.1, C.teal, G, 0.06);
      for (let k = 0; k < 2 + n; k++) { const x = -w / 2 + 0.6 + k * (w - 1.2) / (1 + n); f.box(x, 0.9 + (k % 3) * 0.3, 9.72, 0.34, 1.2 + n * 0.2 - (k % 3) * 0.3, 0.07, [0x9FE3E8, 0xFFFFFF, 0xF9C8D8, 0xBFD9FF][k % 4], G, 0.03); }
      for (let k = 0; k < Math.min(4, 1 + n); k++) tambour(f, -3.4 + k * 2.25, 8.95, 0.42, 0.85, [0x7FD6DE, C.blanc, C.rose, C.jaune][k], G);
      if (n > 2) { f.ball(3.6, 2.9, 9.9, 0.95, 0.95, 0.95, C.teal, G, 18); f.cyl(3.6, 0, 9.9, 0.3, 0.2, 2.1, C.acierF, M, 10); }
    },
    four(f, n) {   // le four-bouteille des porcelainiers
      const r = 2.1 + n * 0.14, h = 3.2 + n * 0.62;
      f.at(0, 0, 4.7); f.loft(0, 0, [[0, r + 0.22, r + 0.22], [0.3, r + 0.2, r + 0.2], [0.32, r, r], [h * 0.42, r * 0.98, r * 0.98], [h * 0.68, r * 0.62, r * 0.62], [h, r * 0.33, r * 0.33], [h + 0.25, r * 0.4, r * 0.4], [h + 0.25, r * 0.26, r * 0.26], [h, 0, 0]], C.brique, 0, 26);
      for (let k = 0; k < 1 + (n >> 1); k++) f.ring(0, h * (0.2 + k * 0.17), 0, r * (1 - k * 0.12), r * (1 - k * 0.12), 0.09, C.acierF, M, 26);
      const porte = a => f.at(Math.sin(a) * r * 0.9, 0.3, Math.cos(a) * r * 0.9, a).box(0, 0, 0, 1.36, 1.5, 0.36, C.briqueF, 0, 0.12).box(0, 0.08, 0.14, 0.96, 1.16, 0.16, 0xFFA63D, L, 0.1).box(0, 0.12, 0.2, 0.6, 0.76, 0.12, 0xFFE08A, L, 0.08).end();
      [0, Math.PI / 2, Math.PI, -Math.PI / 2].forEach(porte); f.end();
      if (n > 2) for (const s of n > 4 ? [-1, 1] : [1]) { f.cyl(s * 3.1, 0, 9.4, 0.7, 0.42, 3.1 + n * 0.3, C.briqueF, 0, 18); f.ring(s * 3.1, 3 + n * 0.3, 9.4, 0.42, 0.42, 0.1, C.creme, 0, 18); }
      for (let k = 0; k < n; k++) f.rod([-3.9 + (k % 3) * 0.4 + (k > 2 ? 0.2 : 0), 0.18 + (k > 2 ? 0.34 : 0), 8.6], [-3.9 + (k % 3) * 0.4 + (k > 2 ? 0.2 : 0), 0.18 + (k > 2 ? 0.34 : 0), 10], 0.18, C.bois, 0, 10);
    },
    chasse(f, n) {
      const h = 1.5 + n * 0.45, r = 1.1 + n * 0.12; for (const [x, z] of [[-0.8, 9.2], [0.8, 9.2], [-0.8, 10.6], [0.8, 10.6]]) f.rod([x * 1.25, 0, z], [x, h, z], 0.1, C.acierF, M);
      f.cyl(0, h, 9.9, r, r, 1.5 + n * 0.1, C.bleu, G, 24); f.cone(0, h + 1.5 + n * 0.1, 9.9, r + 0.12, 0.8, C.blanc, G, 24); f.ring(0, h + 0.5, 9.9, r, r, 0.08, C.blanc, G, 24);
      f.pipe([[1.1, h + 0.3, 9.6], [3.4, h + 0.3, 9.6], [3.4, 0, 9.6]], 0.15, C.acier, M); if (n > 1) f.pipe([[-1.1, h + 0.3, 9.6], [-3.4, h + 0.3, 9.6], [-3.4, 0, 9.6]], 0.15, C.orange, M);
      for (let k = 0; k < n; k++) f.box(2.2 + (k % 2) * 0.86, Math.floor(k / 2) * 0.56, 9, 0.72, 0.52, 0.4, C.blanc, G, 0.06);
    },
    decor(f, n) {
      const cols = [C.rouge, C.orange, C.jaune, C.vert, C.bleu, C.violet, C.rose];
      for (let k = 0; k < 2 + n; k++) { const x = -2.7 + k * 6.4 / (1 + n); f.cyl(x, 0, 9.4, 0.56, 0.56, 0.95 + (k % 2) * 0.3, C.blanc, G, 18); f.cyl(x, 0.88 + (k % 2) * 0.3, 9.4, 0.5, 0.5, 0.1, cols[k], G, 18); f.box(x + 0.1, 0.3, 8.85, 0.22, 0.7 + (k % 2) * 0.3, 0.05, cols[k], G, 0.02); }
      if (n > 1) for (let k = 0; k < Math.min(5, n + 1); k++) { const r = 1.35 + n * 0.12 - k * 0.19; for (let s = 0; s < 14; s++) { const a = s / 14 * Math.PI, b = (s + 1) / 14 * Math.PI; f.rod([-3.9, Math.sin(a) * r + 0.2, 10.2 + Math.cos(a) * r], [-3.9, Math.sin(b) * r + 0.2, 10.2 + Math.cos(b) * r], 0.11, cols[k], G, 7); } }
      f.at(3.4, 1.2, 9.5, 0, 1, 0.2, -0.35).cyl(0, 0, 0, 0.12, 0.1, 1.7, C.bois, 0, 10).cyl(0, -0.3, 0, 0.17, 0.17, 0.35, C.acier, M, 10).end();
    },
    jets(f, n) {
      f.cyl(0, 0, 10.4, 1.7 + n * 0.12, 1.7 + n * 0.12, 0.45, C.blanc, G, 28); f.loft(0, 10.4, [[0.46, 1.5 + n * 0.12, 1.5 + n * 0.12], [0.461, 0, 0]], C.eau, W, 24); f.cyl(0, 0.3, 10.4, 0.5, 0.3, 0.6 + n * 0.16, C.acier, M, 16); if (n > 2) f.cyl(0, 0.8 + n * 0.16, 10.4, 0.25, 0.8, 0.22, C.blanc, G, 22);
      for (const s of [-1, 1]) for (let k = 0; k < 1 + (n > 1) + (n > 3); k++) { f.box(s * 3.4, k * 0.98, 10, 1.05, 0.94, 0.9, C.nuit, G, 0.1); for (const z of [-1, 1]) f.at(s * 3.4, k * 0.98 + 0.47, 10 + z * 0.44, 0, 1, Math.PI / 2).cyl(0, -0.04, 0, 0.33, 0.33, 0.08, [0x5CF0E0, C.rose, C.jaune][k], L, 16).cyl(0, -0.06, 0, 0.18, 0.18, 0.12, C.noir, 0, 12).end(); }
    },
    dorure(f, n) {
      const r = 1.1 + n * 0.14; f.cyl(0, 0, 10.2, r + 0.4, r + 0.3, 0.35, C.nuit, 0, 24); f.loft(0, 10.2, [[0.4, 0.5, 0.5], [0.7, r * 0.95, r * 0.95], [1.3 + n * 0.12, r, r], [1.6 + n * 0.12, r * 0.86, r * 0.86], [1.72 + n * 0.12, r, r], [1.72 + n * 0.12, r * 0.8, r * 0.8], [1.6 + n * 0.12, r * 0.74, r * 0.74]], C.or, M, 26); f.loft(0, 10.2, [[1.61 + n * 0.12, r * 0.76, r * 0.76], [1.62 + n * 0.12, 0, 0]], 0xFFD65C, L, 22);
      for (let k = 0; k < n * 3; k++) { const q = Math.floor(k / 5), i = k % 5; f.box(-3.6 + (i % 3) * 0.56 + (i > 2 ? 0.28 : 0), q * 0.5 + (i > 2 ? 0.25 : 0), 9.4, 0.5, 0.23, 0.8, C.or, M, 0.05); }
      if (n > 2) for (const s of [-1, 1]) { f.cyl(s * 3.6, 0, 10.6, 0.26, 0.2, 2 + n * 0.2, C.blanc, G, 14); f.ball(s * 3.6, 2.2 + n * 0.2, 10.6, 0.34, 0.34, 0.34, C.or, M, 14); }
    },
    royal(f, n) {   // le trône géant, tourné vers la vue, sur son tapis rouge
      const s = 1.5 + n * 0.3; f.box(0, 0, 12.6, 6.4, 0.26, 3.9, C.blanc, G, 0.08); f.box(0, 0.25, 12.6, 5.4, 0.18, 3, C.velours, 0, 0.05); f.at(0, 0.42, 12.4, Math.PI, s);
      f.loft(0, 0, BOL, n > 2 ? C.or : C.blanc, n > 2 ? M : G, 28); f.box(0, 0.12, 0.42, 0.5, 0.48, 0.24, n > 2 ? C.or : C.blanc, n > 2 ? M : G, 0.07); f.box(0, 0.6, 0.44, 0.7, 0.52, 0.26, n > 3 ? C.or : C.blanc, n > 3 ? M : G, 0.06); f.box(0, 1.1, 0.44, 0.8, 0.08, 0.34, C.or, M, 0.03);
      f.ring(0, 0.62, -0.07, 0.31, 0.41, 0.075, C.velours, 0, 26, 0.05); f.loft(0, 0, [[0.5, 0.27, 0.36, -0.06], [0.501, 0, 0, -0.06]], C.eau, W, 18);
      if (n > 1) { f.ring(0, 1.22, 0.44, 0.2, 0.2, 0.04, C.or, M, 18); for (let k = 0; k < 6; k++) { const a = k / 6 * 6.283; f.cone(Math.cos(a) * 0.2, 1.22, 0.44 + Math.sin(a) * 0.2, 0.07, 0.24, C.or, M, 8); f.ball(Math.cos(a) * 0.2, 1.48, 0.44 + Math.sin(a) * 0.2, 0.035, 0.035, 0.035, k % 2 ? C.rouge : C.bleu, G, 8); } f.ball(0, 1.26, 0.44, 0.17, 0.13, 0.17, C.velours, 0, 12); }
      f.end(); for (const e of n > 3 ? [-1, 1, -0.72, 0.72] : [-1, 1]) { const x = e * 3.5; f.cyl(x, 0, 11.4, 0.09, 0.08, 1.7 + n * 0.15, C.or, M, 10); f.ball(x, 1.78 + n * 0.15, 11.4, 0.16, 0.16, 0.16, C.or, M, 10); f.box(x + 0.4, 0.85 + n * 0.15, 11.4, 0.74, 0.8, 0.05, C.velours, 0, 0.02); }
    },
    essai(f, n, places) {   // colonnes d'eau sous pression
      for (let k = 0; k < 2 + n; k++) { const x = -3.8 + k * 7.6 / (1 + n), h = 1.8 + n * 0.3 + (k % 2) * 0.7; f.cyl(x, 0, 9.9, 0.5, 0.5, 0.35, C.nuit, G, 18); f.cyl(x, 0.35, 9.9, 0.38, 0.38, h, C.eau, W, 18); f.cyl(x, 0.35 + h, 9.9, 0.5, 0.5, 0.28, C.acier, M, 18); }
      // Une cabine par poste : deux montants et un linteau au-devant de la cuvette. Le store s'y déroule pendant l'essai.
      const S = TF.gestes.STORE; for (let k = 0; k < places; k++) { const [x, z] = TF.GRID[k]; for (const s of [-1, 1]) { f.cyl(x + S.avant, 0, z + s * S.large / 2, 0.07, 0.06, S.haut, C.blanc, G, 10); f.box(x + S.avant, 0, z + s * S.large / 2, 0.34, 0.1, 0.26, C.nuit, 0, 0.03); } f.box(x + S.avant, S.haut - 0.06, z, 0.26, 0.26, S.large + 0.2, C.vert, G, 0.06); }
      f.pipe([[-3.8, 0.9, 9.4], [3.8, 0.9, 9.4]], 0.13, C.vert, G); f.box(0, 0, 8.95, 1.3, 1.05, 0.5, C.nuit, G, 0.08); f.box(0, 0.5, 8.68, 1, 0.4, 0.05, 0x7CF5A4, L, 0.03);
    },
    papier(f, n) {
      for (let k = 0; k < 1 + (n > 1) + (n > 3); k++) { const r = 0.95 + n * 0.12 - k * 0.18, x = [-0.2, 2.9, -3.1][k]; f.cyl(x, 0, 10, r, r, 1.5 + n * 0.22 - k * 0.2, 0xFFFFFF, 0, 28, 0.06); f.cyl(x, 0.02, 10, r * 0.36, r * 0.36, 1.52 + n * 0.22 - k * 0.2, C.carton, 0, 18, 0.02); for (let q = 1; q < 4; q++) f.ring(x, 1.5 + n * 0.22 - k * 0.2, 10, r * (0.36 + q * 0.15), r * (0.36 + q * 0.15), 0.02, 0xE3E0EC, 0, 24); f.box(x + r * 0.7, 0.03, 9.35 - r * 0.4, 0.8, 0.05, 1.1, 0xFFFFFF, 0, 0.02); }
      for (let k = 0; k < n * 2; k++) f.cyl(3.7 - (k % 2) * 0.62, Math.floor(k / 2) * 0.42, 8.95, 0.27, 0.27, 0.4, [0xFFFFFF, C.rose, 0xBFD9FF][k % 3], 0, 14);
    },
    abattants(f, n) {
      const s = 1.3 + n * 0.2, col = [C.orange, C.orange, C.violet, C.violet, C.or][n - 1], m = n > 4 ? M : G; f.at(0, 0.2, 10.4, Math.PI / 2, s, -Math.PI / 2 - 0.12).ring(0, 0, -0.95, 0.62, 0.86, 0.2, col, m, 34, 0.12).end(); f.box(0, 0, 10.4, 0.9, 0.35, 2.6, C.nuit, G, 0.1);
      for (let k = 0; k < Math.min(4, 1 + n); k++) { const x = [-3.4, 3.4, -2.2, 2.3][k]; for (let q = 0; q < 2 + n; q++) f.ring(x, 0.1 + q * 0.16, 9.3, 0.36, 0.44, 0.09, [C.blanc, C.bois, C.rose, 0xBFD9FF, C.jaune][(q + k) % 5], G, 18, 0.06); }
    },
    emballage(f, n) {
      const P = [[-3.6, 0, 1.3], [-2.2, 0, 1.2], [-2.9, 1.04, 1.1], [3.4, 0, 1.4], [2, 0, 1.1], [2.8, 1.12, 1.1], [0.4, 0, 1.2], [-3.3, 1.92, 0.9], [3.1, 2, 0.9], [-0.9, 0, 1], [-0.2, 0.94, 1]];
      P.slice(0, 2 + n * 2).forEach(([x, y, s], k) => caisse(f, x, y, 9.8, s, (k * 1.7 % 0.3) - 0.15, [C.creme, C.rouge, C.teal][k % 3]));
      if (n > 1) { f.box(0, 0, 10.7, 1.4 + n * 0.14, 1.9 + n * 0.3, 0.8, C.violet, G, 0.08); f.box(0, 0.01, 10.28, 0.3, 1.9 + n * 0.3, 0.06, C.jaune, G, 0.02); for (const s of [-1, 1]) f.at(s * 0.42, 2.1 + n * 0.3, 10.6, 0, 1, 0, s * 0.5).ball(0, 0, 0, 0.46, 0.26, 0.2, C.jaune, G, 12).end(); }
    },
    expedition(f, n) {   // l'entrepôt : murs, soubassement, toit à deux versants, porte et fenêtres ; il s'allonge à chaque palier
      const h = 1.9 + n * 0.16, long = 5 + n * 0.8, z = 11.6, d = 0.95, a = 4.6 - long, m = 4.6 - long / 2, toit = n > 3 ? C.violet : C.teal, pente = 0.62, T = Math.tan(pente), c = Math.cos(pente);
      f.box(m, 0, z, long, h, d * 2, C.creme, 0, 0.05); f.box(m, 0, z, long + 0.06, 0.4, d * 2 + 0.06, C.brique, 0, 0.04); for (const x of [a + 0.1, 4.5]) for (const s of [-1, 1]) f.box(x, 0, z + s * (d - 0.02), 0.22, h, 0.22, C.blanc, 0, 0.03);
      for (const s of [-1, 1]) f.at(m, h + d * T / 2 + 0.06, z + s * (d / 2 + 0.06), 0, 1, s * pente).box(0, -0.08, 0, long + 0.5, 0.16, (d + 0.36) / c, toit, 0, 0.04).end(); f.rod([a - 0.24, h + d * T + 0.13, z], [4.84, h + d * T + 0.13, z], 0.1, C.blanc);
      for (const x of [a + 0.08, 4.52]) for (let k = 0; k < 4; k++) f.box(x, h + k * d * T / 4 - 0.02, z, 0.14, d * T / 4 + 0.02, d * 2 * (1 - (k + 0.6) / 4), C.creme, 0, 0.01);
      f.at(4.62, 0, z, Math.PI / 2); f.box(0.36, 0, 0, 0.74, 1.5, 0.1, C.blanc, 0, 0.03).box(0.36, 0, 0.05, 0.58, 1.4, 0.08, C.bleu, G, 0.03); f.box(-0.46, 0.75, 0, 0.66, 0.74, 0.1, C.blanc, 0, 0.03).box(-0.46, 0.83, 0.04, 0.52, 0.58, 0.08, 0x8FD4F2, G, 0.02); f.ball(0.36, 1.78, 0.14, 0.12, 0.12, 0.12, 0xFFF1C2, L, 8); f.end();      // le pignon tourné vers la route
      for (let k = 0; k < 2 + n; k++) { const x = a + (k + 0.5) * long / (2 + n); f.box(x, 0.8, z + d, 0.62, 0.7, 0.1, C.blanc, 0, 0.03); f.box(x, 0.87, z + d + 0.04, 0.48, 0.56, 0.06, 0x8FD4F2, G, 0.02); }
      if (n > 1) for (let k = 0; k < n - 1; k++) f.at(a + (k + 0.7) * long / n, h + d * T / 2 + 0.16, z - d / 2 - 0.06, 0, 1, -pente).box(0, 0, 0, 0.7, 0.07, 0.62, 0x8FD4F2, G, 0.02).end();      // verrières
      if (n > 2) { f.box(a + 0.9, h + 0.4, z + 0.42, 0.44, 1.1, 0.44, C.brique, 0, 0.04); f.box(a + 0.9, h + 1.46, z + 0.42, 0.56, 0.12, 0.56, C.creme, 0, 0.03); }
      if (n > 4) { f.cyl(4.5, h + d * T, z, 0.05, 0.04, 1.7, C.acier, M, 8); f.box(4.5, h + d * T + 1.15, z + 0.42, 0.04, 0.5, 0.8, C.jaune, 0, 0.01); f.ball(4.5, h + d * T + 1.74, z, 0.1, 0.1, 0.1, C.or, M, 8); }
      for (let k = 0; k < 2 + n; k++) { const x = a + 0.5 + k * (long - 1) / (1 + n); caisse(f, x, 0, 10.2, 0.66, (k * 1.7 % 0.3) - 0.15, [C.creme, C.teal, C.rouge][k % 3]); if (k % 2) caisse(f, x, 0.53, 10.2, 0.52, 0.1, [C.rouge, C.creme][k % 4 >> 1]); }      // les colis, à l'abri du mur
    },
  };
  // Postes, rouleaux et mobilier communs, puis la silhouette propre au palier.
  const atelier = (spec, n) => make(f => {
    const teintes = { moulage: C.orange, emaillage: C.teal, four: C.brique, chasse: C.bleu, decor: C.rose, jets: C.violet, dorure: C.or, royal: C.velours, essai: C.vert, papier: C.creme, abattants: C.violet, emballage: C.rouge, expedition: C.teal }, col = teintes[spec.id];
    if (spec.role === 'gate') { signature.expedition(f, n); return; }
    for (const s of spec.role === 'source' ? [1] : [-1, 1]) {
      const x = s * TF.SPUR.u; f.box(x, 0.36, 4.75, 1.02, 0.14, 7.9, C.acierF, M, 0.03); for (const e of [-0.52, 0.52]) f.box(x + e, 0.34, 4.75, 0.08, 0.26, 7.9, col, G, 0.03); for (const z of [1.4, 4.7, 8.2]) f.box(x, 0, z, 0.8, 0.4, 0.16, C.nuit, 0, 0.03);
      for (let z = 1; z < 8.6; z += 0.34) f.rod([x - 0.45, 0.5, z], [x + 0.45, 0.5, z], 0.055, C.acier, M, 6);
    }
    if (!spec.hidden) for (let k = 0; k < spec.levels[n - 1].slots; k++) { const g = TF.GRID[k]; f.cyl(g[0], 0, g[1], 0.5, 0.36, 0.5, C.nuit, G, 18); f.cyl(g[0], 0.44, g[1], 0.62, 0.62, 0.28, C.blanc, G, 22); f.ring(g[0], 0.6, g[1], 0.62, 0.62, 0.05, col, G, 22); }
    signature[spec.id](f, n, spec.levels[n - 1].slots);
  });

  const tapis = e => make(f => { const l = TF.belts[e], b = l.length; f.strip(l, 0.46, 0.3, 0.52, 0x4A5363, 0, 0, b); for (const s of [-1, 1]) f.strip(l, 0.07, 0.24, 0.62, 0xEEF2F6, G, 0, b, s * 0.55); for (let d = 1; d < b; d += 2.6) { const q = l.at(d); f.at(q.x, 0, q.z, Math.atan2(q.dx, q.dz)).box(0, 0, 0, 0.9, 0.3, 0.18, C.acierF, M, 0.03).end(); } });
  TF.modeles = { C, pieces, gens, camion, fourgon, decor, atelier, tapis, make };
})(globalThis.TF = globalThis.TF || {});
