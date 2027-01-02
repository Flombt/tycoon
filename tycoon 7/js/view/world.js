// Compose la ville à partir de l'état de la simulation. Rien ici ne décide : la simulation est lue, jamais modifiée.
(function (T) {
  'use strict';
  const S = T.SITE, R = T.Reseau, X = T.Session, M = T.M, F = T.Forme, Mo = T.Modeles, I = T.instance, IDX = X.IDX;
  const { A, B, C, D, Z0, S1, S2 } = S.axes, PI = Math.PI, LOTN = R.LOT.nord, LOTS = R.LOT.sud;
  const SAISONS = [
    { feuille: '#6fb544', herbe: '#93c95c', champ: ['#d9cf74', '#a9cc62', '#c7dc7c'] }, { feuille: '#e0903a', herbe: '#b3bf5a', champ: ['#d6b45c', '#b99a4e', '#cfc56d'] },
    { feuille: '#4fa86a', herbe: '#86c46e', champ: ['#cbd789', '#98c873', '#e2d57f'] }, { feuille: '#f0a7bd', herbe: '#9ccf70', champ: ['#e8dc8a', '#b5d67a', '#f1c9d3'] },
    { feuille: '#3f9a86', herbe: '#7dbb77', champ: ['#bcd68c', '#90c08a', '#d8d790'] }, { feuille: '#c9b13c', herbe: '#a9c25c', champ: ['#e3c65f', '#c7ae53', '#b7c766'] }
  ];
  const FACADES = ['#f6d9a8', '#f3b7a0', '#bfdce6', '#f4e6c2', '#cfe0b4', '#e9c4d2', '#f7cf8d', '#d7d0ea'], TOITS = ['#c8553a', '#a9483a', '#5f6f86', '#b8633c', '#7a5a50', '#4e6b74'], PORTES = ['#2f7d86', '#a63d40', '#3f6b45', '#4f5aa0', '#b26a2b', '#6d3f73'];
  const PEAUX = ['#f6cfae', '#eab38a', '#c98d62', '#96633f', '#6d4429', '#fbdcc4'], CHEVEUX = ['#2f2420', '#5b3a24', '#8d5a2c', '#d9a94f', '#b7472f', '#1d1c22', '#c9c5c0'];
  const HAUTS = ['#e8574b', '#3f8fd0', '#f3b53a', '#52ad72', '#8a62c4', '#f08fb0', '#2fa6a6', '#f7f1e6', '#e07b39', '#44566e'], BAS = ['#3c4a66', '#6a5546', '#2f3a46', '#8b97a8', '#51617a', '#b99a72'];
  const AUTOS = ['#e5574a', '#3c86c6', '#f2f0ea', '#f1b63b', '#59aa7a', '#6f7c8c', '#8e67b8', '#2e3a48', '#e9a3a0', '#5cc0c4'];
  const de = (l, k) => l[k % l.length], alea = (x, z) => { const s = Math.sin(x * 127.1 + z * 311.7) * 43758.5453; return s - Math.floor(s); };
  const bois = (x, z) => Math.sin(x * .085 + 1.3) + Math.sin(z * .097 + x * .03 + .4) + Math.sin((x - z) * .051) * .8 + Math.sin(x * .21 - z * .17) * .35;
  const lisse = (a, b, x) => { const t = Math.max(0, Math.min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
  // Ce que fait quelqu'un debout : angle du bras gauche, du bras droit, rotation du corps, petit rebond. Sept gestes, puis deux pour le bureau.
  const geste = (g, t, h) => {
    const p = h % 97 * .31, v = .85 + h % 7 * .06, s = (f, d) => Math.sin(t * f * v + p + (d || 0));
    switch (g) {
      case 0: return [.06, -.04, s(.9) * .55, 0];                                                       // regarde autour de soi
      case 1: return [.04, -1.4 + s(5) * .05, -.1 + s(.5) * .14, 0];                                    // consulte son téléphone
      case 2: { const k = lisse(.1, .6, s(.8)); return [.08 + s(1.2) * .05, -.12 - 1.6 * k, .28 * k + s(.5, 1) * .12, 0]; }             // montre quelque chose
      case 3: return [.5, .46, s(1.3) * .17, Math.abs(s(1.3)) * .03];                                   // mains dans le dos, se balance
      case 4: return [-.75 + s(3.1) * .35, -.8 + s(3.7, 1.9) * .35, s(.7) * .22, 0];                    // parle avec les mains
      case 5: { const k = lisse(.3, .7, s(.6)); return [-.1, -.3 - (2.3 + s(8) * .2) * k, s(.55) * .18 - .1, 0]; }   // salue
      case 6: { const k = lisse(.55, .9, s(.5)); return [-.2 - 2.5 * k, .16 - 2.8 * k, .05 + s(.6, 2) * .16, .03 * k]; }  // s'étire
      case 7: return [-1.02 + s(9) * .13, -1.02 + s(10.3, 2) * .13, s(.6) * .12, 0];                    // tape au clavier
      default: return [-.55, -1.05 + s(2.2) * .28, .08 + s(.45) * .2, 0];                               // écrit, range ses papiers
    }
  };
  const bras = (a, b) => Math.round(a * 100 + 400) * 1000 + Math.round(b * 100 + 400);
  const lin = hex => T.rgb(hex).map(v => Math.pow(v / 255, 1));

  class Ville {
    constructor(rendu) {
      this.r = rendu; this.decor = []; this.biens = []; this.suivi = new Map(); this.bonds = new Map(); this.particules = []; this.t = 0; this.heure = .08; this.lum = { t: 0 }; this.volumes = [];
      this.nomEnseigne = ''; this.marque = '#ff5a3c'; this.reduit = false; this.effets = true;
      for (let k = 0; k < 8; k++) this.m('arbre' + k, () => Mo.arbre(k));
      for (let k = 0; k < 5; k++) this.m('personne' + k, () => Mo.personne(k));
      for (let k = 0; k < 4; k++) this.m('voiture' + k, () => Mo.voiture(k));
      this.m('camion', Mo.camion); this.m('tele', Mo.tele); this.m('car', Mo.autocar);
      for (const k in Mo.petits) this.m(k, Mo.petits[k]);
    }
    m(nom, f) { return this.r.maillages.get(nom) || this.r.maillage(nom, f()); }
    enseigne(nom, couleur) { const k = nom + couleur; if (k === this.nomEnseigne) return; this.nomEnseigne = k; this.marque = couleur; this.r.texte(Mo.signes(nom, couleur)); this.lum.marque = lin(couleur); }

    // ---------------------------------------------------------------- sol
    sol(e) {
      const f = new F(), q = e.quartiers, sa = this.saison = SAISONS[e.ville % SAISONS.length], TROT = '#dccfb8', BIT = '#727b86', BORD = '#f6efe1', TRAIT = '#f6f2e6', PAVE = '#e6d6b8';
      this.lum.feuille = lin(sa.feuille);
      f.plat(-420, -420, 420, 420, 0, sa.herbe, M.HERBE);
      // champs au loin
      for (let i = 0; i < 26; i++) { const a = i * 2.4, d = 118 + (i % 5) * 26, x = Math.cos(a) * d * 1.15, z = Math.sin(a) * d - 15; if (Math.abs(x) < 118 && z > 0 && z < 120 && Math.abs(x) > 70) continue; f.a(x, 0, z, (i % 3) * .3 - .3, () => { f.plat(-15, -10, 15, 10, .012, sa.champ[i % 3], M.HERBE, 2); if (i % 2) for (let k = -4; k <= 4; k++) f.plat(-14, k * 2.1 - .3, 14, k * 2.1 + .3, .02, T.nuance(sa.champ[i % 3], .9), M.HERBE); }); }
      const demi = z => z === Z0 ? 4 : 3.2;
      const rues = R.RUES.filter(r => r[2] < q).map(([a, b]) => { const p = R.CARREFOURS[a], r = R.CARREFOURS[b], h = p[1] === r[1]; return { h, a: h ? Math.min(p[0], r[0]) : Math.min(p[1], r[1]), b: h ? Math.max(p[0], r[0]) : Math.max(p[1], r[1]), k: h ? p[1] : p[0], d: h ? demi(p[1]) : 3.2 }; });
      this.rues = rues;
      const bande = (r, d0, d1, y, col, m, bout) => r.h ? f.plat(r.a - bout, r.k - d0, r.b + bout, r.k + d1, y, col, m) : f.plat(r.k - d0, r.a - bout, r.k + d1, r.b + bout, y, col, m);
      for (const r of rues) {
        const bv = r.k === Z0 && r.h; bande(r, bv ? 8.7 : 7.5, bv ? 7 : 7.5, .03, TROT, M.DALLE, bv ? 0 : 7.5);
        bande(r, r.d + .28, r.d + .28, .04, BORD, 0, bv ? 0 : 3.48); bande(r, r.d, r.d, .05, BIT, M.BITUME, bv ? 0 : 3.2);
        for (let s = r.a + 9; s < r.b - 8; s += 3.6) if (R.bandes.some(b => b.passage && b.q < q && (r.h ? Math.abs((b.x0 + b.x1) / 2 - s - .85) < 2.3 && Math.min(b.z0, b.z1) < r.k + 4 && Math.max(b.z0, b.z1) > r.k - 4 : Math.abs((b.z0 + b.z1) / 2 - s - .85) < 2.3 && Math.min(b.x0, b.x1) < r.k + 4 && Math.max(b.x0, b.x1) > r.k - 4))) continue; else if (r.h) f.plat(s, r.k - .08, s + 1.7, r.k + .08, .06, TRAIT); else f.plat(r.k - .08, s, r.k + .08, s + 1.7, .06, TRAIT);
      }
      // angles arrondis
      for (const h of rues) if (h.h) for (const v of rues) if (!v.h && v.k >= h.a - .1 && v.k <= h.b + .1 && h.k >= v.a - .1 && h.k <= v.b + .1) for (const sx of [-1, 1]) for (const sz of [-1, 1]) {
        if ((sx < 0 && v.k <= h.a + .1) || (sx > 0 && v.k >= h.b - .1) || (sz < 0 && h.k <= v.a + .1) || (sz > 0 && h.k >= v.b - .1)) { const bord = rues.some(o => o !== h && o.h && Math.abs(o.k - h.k) < .1 && (sx < 0 ? o.b : o.a) === v.k), bord2 = rues.some(o => o !== v && !o.h && Math.abs(o.k - v.k) < .1 && (sz < 0 ? o.b : o.a) === h.k); if (((sx < 0 && v.k <= h.a + .1) || (sx > 0 && v.k >= h.b - .1)) && !bord) continue; if (((sz < 0 && h.k <= v.a + .1) || (sz > 0 && h.k >= v.b - .1)) && !bord2) continue; }
        for (const [d, y, c, m] of [[.28, .042, BORD, 0], [0, .052, BIT, M.BITUME]]) { const x = v.k + sx * (3.2 + d), z = h.k + sz * (h.d + d), rr = 2.7 - d, p = [[x, z]]; for (let i = 0; i <= 7; i++) { const a = i / 7 * PI / 2; p.push([x + sx * rr * (1 - Math.sin(a)), z + sz * rr * (1 - Math.cos(a))]); } f.poly(p, y, c, m); }
      }
      // le boulevard s'en va vers le sud
      for (const cote of [-1, 1]) for (const [d, y, c, m] of [[6.6, .03, TROT, M.DALLE], [4.28, .04, BORD, 0], [4, .05, BIT, M.BITUME]]) { const a = R.lointain(cote, d), b = R.lointain(cote, -d); for (let i = 0; i < a.length - 1; i++) f.face([a[i][0], y, a[i][1]], [a[i + 1][0], y, a[i + 1][1]], [b[i + 1][0], y, b[i + 1][1]], [b[i][0], y, b[i][1]], [0, 1, 0], c, m); }
      // passages piétons
      for (const b of R.bandes) if (b.passage && b.q < q) {
        const h = b.z0 === b.z1, m = h ? (b.x0 + b.x1) / 2 : Math.abs(b.x0) < .1 ? Z0 : (b.z0 + b.z1) / 2, d = !h && Math.abs(b.x0) < .1 ? 4 : 3.2;
        if (!rues.some(r => h ? !r.h && Math.abs(r.k - m) < 1 && b.z0 > r.a - 1 && b.z0 < r.b + 1 : r.h && Math.abs(r.k - m) < 1 && b.x0 > r.a - 1 && b.x0 < r.b + 1)) continue;
        for (let s = -d + .35; s < d - .3; s += .98) if (h) f.plat(m + s, b.z0 - 1.15, m + s + .52, b.z0 + 1.15, .062, TRAIT); else f.plat(b.x0 - 1.15, m + s, b.x0 + 1.15, m + s + .52, .062, TRAIT);
      }
      const poche = (x0, z0, x1, z1) => { f.plat(x0 - .2, z0 - .2, x1 + .2, z1 + .2, .053, BORD, 0, .8); f.plat(x0, z0, x1, z1, .055, '#69727d', M.BITUME, .7); };
      e.lieux.forEach((s, i) => { if (!s.niveau) return; for (const k of S.lieux[i].quais || []) { if (k.cap === 'o') poche(k.x - 3.2, k.z - 1.15, k.x + 3.2, k.z + 1.2); else poche(k.x - 1.2, k.z - 3.1, k.x + 1.2, k.z + 3.1); } });
      poche(-16.4, 7.95, -4, 10.1); poche(7.4, 7.95, 16.6, 10.1);
      // parking
      const l = R.lot(e.parking), L = R.LOT, bx = l.demi - 1.35;
      f.plat(l.entree - 2.4, 20.6, l.sortie + 2.4, 37.1, .032, TROT, M.DALLE, 1.6); f.plat(l.entree - 1.95, 21, l.sortie + 1.95, 34.8, .05, BIT, M.BITUME, 1.4);
      for (const x of [l.entree, l.sortie]) { f.plat(x - 1.95, 17.6, x + 1.95, 24, .051, BIT, M.BITUME); for (let k = 0; k < 4; k++) f.plat(x - 1.6 + k * .9, 19.2, x - 1.15 + k * .9, 20.4, .063, TRAIT); }
      f.plat(-1.25, 20.6, 1.25, 25.5, .06, TROT, M.DALLE, .4); f.plat(-1.25, 30.3, 1.25, 37, .06, TROT, M.DALLE, .4); for (let k = 0; k < 5; k++) f.plat(-1.1, 25.8 + k * .95, 1.1, 26.25 + k * .95, .063, TRAIT);
      for (const s of [-1, 1]) for (let x = L.debut - 1.35; x <= l.demi + .01; x += L.pas) for (const [z0, z1] of [[21.2, 25.5], [30.3, 34.6]]) f.plat(s * x - .06, z0, s * x + .06, z1, .06, TRAIT);
      for (let i = l.places; i < Math.ceil(l.places / 4) * 4; i++) { const p = R.place(i); f.plat(p.x - 1.22, p.nord ? 21.3 : 30.4, p.x + 1.22, p.nord ? 25.4 : 34.5, .064, BORD, 0, .5); f.plat(p.x - 1.06, p.nord ? 21.46 : 30.56, p.x + 1.06, p.nord ? 25.24 : 34.34, .072, sa.herbe, M.HERBE, .4); }
      for (const s of [-1, 1]) f.plat(s * (L.debut + bx) / 2 - .8, L.voie - .1, s * (L.debut + bx) / 2 + .8, L.voie + .1, .06, TRAIT);
      // îlot central : parvis, passage, jardin de la fontaine
      f.plat(-8.4, -8, 15, 5.6, .045, PAVE, M.DALLE, .6); f.plat(4.9, -15.2, 7.5, 5.6, .046, PAVE, M.DALLE); f.plat(-5, -15.4, 6, -8, .044, PAVE, M.DALLE, 1.2); f.plat(-15.2, 0, -8, 5.6, .044, T.nuance(sa.herbe, 1.12), M.HERBE, 1);
      const chemin = (pts, l2) => { for (let i = 1; i < pts.length; i++) { const [x0, z0] = pts[i - 1], [x1, z1] = pts[i]; f.plat(Math.min(x0, x1) - l2, Math.min(z0, z1) - l2, Math.max(x0, x1) + l2, Math.max(z0, z1) + l2, .05, PAVE, M.DALLE); } };
      const ouvert = id => e.lieux[IDX[id]].niveau > 0 || e.lieux[IDX[id]].fin;
      e.lieux.forEach((s, i) => { const li = S.lieux[i]; if (li.role !== 'bien' || !(s.niveau || s.fin)) return; const n = Math.max(s.niveau, 1), k = li.niveaux[n - 1].places; li.unites.slice(0, k).forEach(u => { if (li.id !== 'peniches') chemin([u.trottoir, ...(u.via || []), u.porte], .72); }); });
      if (ouvert('garage')) { f.plat(-18.9, -15.2, -8.2, -1, .052, BIT, M.BITUME); }
      f.plat(-15.3, -30.6, 15.3, -29.3, .044, PAVE, M.DALLE); f.plat(-15, -47, 15, -38.6, .02, T.nuance(sa.herbe, 1.09), M.HERBE, 1.5);
      if (ouvert('lilas')) f.plat(-50, -8, -34, 5.6, .034, T.nuance(sa.herbe, 1.12), M.HERBE, 1.4);
      if (ouvert('lofts')) { f.plat(28.4, -45, 55.6, -29.3, .034, PAVE, M.DALLE, .8); }
      if (ouvert('villas')) f.plat(-55.5, -51, -28.5, -29.4, .034, T.nuance(sa.herbe, 1.12), M.HERBE, 1);
      if (ouvert('tour')) { f.plat(29.4, -82, 54.6, -65.4, .034, PAVE, M.DALLE, 1.2); f.plat(30.4, -81, 34.4, -67, .05, T.nuance(sa.herbe, 1.09), M.HERBE, .8); f.plat(49.6, -81, 53.6, -67, .05, T.nuance(sa.herbe, 1.09), M.HERBE, .8); }
      if (ouvert('chateau')) { f.plat(-15.4, -90, 15.4, -65.5, .034, T.nuance(sa.herbe, 1.12), M.HERBE, 1.2); f.plat(-14.6, -75.2, 14.6, -70.4, .044, '#efe2c2', M.DALLE, .6); f.plat(-1.6, -73, 1.6, -65.4, .046, '#efe2c2', M.DALLE); for (const s2 of [-1, 1]) { f.plat(Math.min(s2 * 3, s2 * 12), -69.9, Math.max(s2 * 3, s2 * 12), -66.1, .06, '#7fb850', M.HERBE, 1.2); f.plat(Math.min(s2 * 5, s2 * 10), -68.8, Math.max(s2 * 5, s2 * 10), -67.2, .07, ['#e8607a', '#f4c04a'][s2 > 0 ? 1 : 0], M.HERBE, .7); } }
      // le lac et son quai
      if (q > 2) {
        const lac = k => Array.from({ length: 56 }, (_, i) => { const a = i / 56 * 2 * PI, c = Math.cos(a), s2 = Math.sin(a), p = 2 / 3.2; return [-98 + Math.sign(c) * Math.pow(Math.abs(c), p) * (27 + k + Math.sin(a * 5) * (c > .5 ? 0 : 1.5)), -33 + Math.sign(s2) * Math.pow(Math.abs(s2), p) * (37 + k)]; });
        f.poly(lac(2.2), .014, '#ead9ac', M.HERBE); f.poly(lac(0), .025, '#4aa9c9', M.EAU); f.plat(-73.4, -33.5, -69.3, 5, .036, '#d9c6a2', M.DALLE); f.plat(-73.6, -33.5, -73.1, 5, .06, '#a87f52');
      }
      this.r.maillage('sol', f, { sansOmbre: true });
    }

    // ---------------------------------------------------------------- végétation et mobilier
    planter(e) {
      const L = this.decor = [], q = e.quartiers, p = (m, x, z, yaw, o, y) => { const k = this.m(m); L.push({ m: k, x, z, r: k.rayon * ((o && o.e) || 1) + 2, f: I(x, y || 0, z, yaw || 0, o) }); };
      this.lampes = [];
      const lot = R.lot(e.parking), loin = [R.lointain(-1, 0), R.lointain(1, 0)], seg = (px, pz, a, b) => { const dx = b[0] - a[0], dz = b[1] - a[1], t = Math.max(0, Math.min(1, ((px - a[0]) * dx + (pz - a[1]) * dz) / (dx * dx + dz * dz))); return Math.hypot(a[0] + dx * t - px, a[1] + dz * t - pz); };
      const cadres = S.lieux.filter((l, i) => l.quartier < q && (e.lieux[i].niveau || e.lieux[i].fin)).map(l => l.cadre);
      const allees = S.lieux.flatMap(l => l.quartier < q && l.unites ? l.unites.map(u => [u.trottoir, ...(u.via || []), u.porte]) : []);   // là où marchent les visiteurs
      const occupe = (x, z, r) => {
        for (const c of allees) for (let i = 1; i < c.length; i++) if (seg(x, z, c[i - 1], c[i]) < 1.6) return true;
        for (const s of this.rues) { const d = s.h ? Math.abs(z - s.k) : Math.abs(x - s.k), a = s.h ? x : z; if (d < 8.8 + r && a > s.a - 9 && a < s.b + 9) return true; }
        if (z > 14 && z < 39 + r && x > lot.entree - 3.4 - r && x < lot.sortie + 3.4 + r) return true;
        if (x > -16 && x < 16 && z > -16 && z < 8) return true;
        for (const c of cadres) if (x > c[0] - 1.8 - r && x < c[3] + 1.8 + r && z > c[2] - 2 - r && z < c[5] + 2.6 + r) return true;
        if (Math.abs(x) > 70) for (const l of loin) for (let i = 1; i < l.length; i++) if (seg(x, z, l[i - 1], l[i]) < 7.5 + r) return true;
        if (q > 2) { const a = Math.pow(Math.abs((x + 98) / 30), 3.2) + Math.pow(Math.abs((z + 33) / 40), 3.2); if (a < 1.05 || x < -68 && x > -76 && z > -36 && z < 8) return true; }
        return false;
      };
      const dedans = (x, z) => x > -30 && x < 30 && z > -48 && z < 40 || q > 1 && x > 14 && x < 70 && z > -46 && z < 10 || q > 2 && x > -70 && x < 0 && z > -53 && z < 10 || q > 3 && x > -30 && x < 70 && z > -92 && z < -30;
      // Un paysage composé : le cœur des bois est dense, la lisière basse, les clairières ouvertes avec leurs rochers.
      const planterArbre = (x, z, h, h2, b) => {
        const sapins = Math.sin(x * .052 - 1) + Math.sin(z * .061 + 2) > .1, v = (h * 97 + h2 * 13) % 1;
        const k = b < -.35 ? (v < .6 ? 3 : v < .85 ? 1 : 0) : sapins ? (v < .5 ? 2 : v < .88 ? 6 : 0) : v < .36 ? 0 : v < .58 ? 1 : v < .84 ? 7 : v < .93 ? 2 : 3;
        p('arbre' + k, x, z, h * 6.28, { e: (b < -.35 ? .72 : .9 + Math.min(.28, Math.max(0, b) * .16)) + h2 * .42 });
      };
      for (let gx = -150; gx < 150; gx += 4.3) for (let gz = -150; gz < 104; gz += 4.3) {
        const h = alea(gx, gz), h2 = alea(gz, gx + 9), x = gx + (h - .5) * 3.4, z = gz + (h2 - .5) * 3.4, ville = dedans(x, z);
        if (ville) { if (h * 7.7 % 1 > .3 || occupe(x, z, .4)) continue; const v = (h * 97 + h2 * 13) % 1; p('arbre' + (v < .45 ? 3 : v < .8 ? 0 : 1), x, z, h * 6.28, { e: .72 + h2 * .5 }); continue; }
        const b = bois(x, z);                               // moins de −0,9 : clairière ; plus de 0,4 : cœur du bois
        if (b < -.9) { if (b < -1.35 && h < .1 && !occupe(x, z, 1.6)) p('rochers', x, z, h * 60, { e: .8 + h2 * .7 }); continue; }
        if (b < -.35 && h2 < .3 || occupe(x, z, 0)) continue;
        planterArbre(x, z, h, h2, b);
        if (b > .4 && h < .42) { const x2 = x + 1.9 + h, z2 = z + (h2 - .5) * 2.4; if (!dedans(x2, z2) && !occupe(x2, z2, 0)) planterArbre(x2, z2, h2, h, b); }
      }
      // arbres et lampadaires le long des rues, à l'écart des places et des passages
      const quais = S.lieux.flatMap((l, i) => l.quartier < q ? l.quais || [] : []), portes = S.lieux.flatMap(l => l.quartier < q && l.unites ? l.unites.map(u => u.trottoir) : []), pas = R.bandes.filter(b => b.passage && b.q < q);
      for (const r of this.rues) {
        const bv = r.h && r.k === Z0; let n = 0;
        for (let s = r.a + 11.5; s < r.b - 9; s += 5.4) { n++; for (const c of [-1, 1]) {
          const d = bv ? (c < 0 ? 5.15 : 4.3) : 4.35, x = r.h ? s : r.k + c * d, z = r.h ? r.k + c * d : s;
          if (quais.some(k => Math.hypot(k.x - x, k.z - z) < 4.6) || portes.some(k => Math.abs(k[0] - x) < 1.3 && Math.abs(k[1] - z) < 3)) continue;
          if (pas.some(b => x > Math.min(b.x0, b.x1) - 2 && x < Math.max(b.x0, b.x1) + 2 && z > Math.min(b.z0, b.z1) - 2 && z < Math.max(b.z0, b.z1) + 2)) continue;
          if (!r.h && r.k === A && c > 0 && z < 0 && z > -16 || bv && c > 0 && (Math.abs(x - lot.entree) < 3.4 || Math.abs(x - lot.sortie) < 3.4) || bv && c < 0 && (x > -17.4 && x < -3 || x > 4.4 && x < 17.6)) continue;
          if ((n + (c > 0 ? 1 : 0)) % 2) { p('lampadaire', x, z, r.h ? 0 : PI / 2); this.lampes.push([x, z]); } else p('arbre4', x, z, n, { e: 1.15 });
        } }
      }
      // parking
      p('parking', lot.entree - 2.9, 20.9, .1); p('barriere', lot.entree + 2.35, 20.8, 0, { ex: -.7, ey: .9, ez: .9 });
      for (let x = lot.entree; x <= lot.sortie + .1; x += 2.6) p('arbre3', x, 37.7, x, { e: .85 });
      for (const s of [-1, 1]) for (const z of [23.5, 28, 32.5]) p('arbre4', s * (lot.sortie + 3.1), z, z, { e: 1.1 }); for (const [x, z] of [[0, 23], [0, 33.4]]) { p('lampadaire', x + (z < 30 ? 1.02 : 0) * 0 - 1.05, z, PI / 2); this.lampes.push([x - 1, z]); }
      for (let i = lot.places; i < Math.ceil(lot.places / 4) * 4; i++) { const q = R.place(i); for (const d of [-1.1, 1.1]) p(d < 0 ? 'arbre4' : 'arbre3', q.x, (q.nord ? LOTN : LOTS) + d, i, { e: d < 0 ? 1 : .8 }); }
      // jardin de la fontaine
      p('fontaine', 0, -11.5); for (const [x, z, y] of [[-3.8, -11.5, PI / 2], [3.6, -11.5, -PI / 2]]) p('banc', x, z, y); for (const [x, z] of [[-6.8, -13.6], [-6.6, -9.4], [10.5, -12.4], [13.6, -10.2], [12.8, -14], [-10.8, 3.2], [-13.4, 1.6]]) if (!(x < -8 && z < 0 && e.lieux[IDX.garage].niveau)) p('arbre0', x, z, x, { e: .8 }); p('lampadaire', 4.2, -8.6); this.lampes.push([4.2, -8.6]);
      if (!e.lieux[IDX.garage].niveau) for (const [x, z] of [[-13, -6], [-11, -9.5], [-13.4, -12.8]]) p('arbre1', x, z, x, { e: .85 });
      p('velo', -9.4, 4.7, .4); p('banc', -11.8, 4.9, PI);
      // l'aménagement de chaque ensemble se voit le long de sa façade
      e.lieux.forEach((s, i) => {
        const l = S.lieux[i], g = l.facade; if (!g || !s.niveau) return;
        const [x0, z0, x1, z1] = g, lg = Math.hypot(x1 - x0, z1 - z0), ux = (x1 - x0) / lg, uz = (z1 - z0) / lg, yaw = Math.abs(ux) > .5 ? 0 : PI / 2;
        const libre = (x, z) => !l.unites.some(u => { const pts = [u.trottoir, ...(u.via || []), u.porte]; for (let k = 1; k < pts.length; k++) if (seg(x, z, pts[k - 1], pts[k]) < 1.25) return true; return Math.hypot(u.panneau[0] - x, u.panneau[2] - z) < 1.1 && u.panneau[1] < 1; });
        const poser = (m, t, o, d) => { const x = x0 + ux * lg * t + uz * (d || 0), z = z0 + uz * lg * t + ux * (d || 0); if (libre(x, z)) p(m, x, z, yaw + (o && o.yaw || 0), o); };
        for (let k = 0; k < 4; k++) poser('arbre4', (k + .5) / 4, { e: .95 });
        if (s.a > 1) for (const t of [.06, .3, .46, .7, .94]) poser('bac', t);
        if (s.a > 2) for (const t of [.18, .58, .82]) { const x = x0 + ux * lg * t, z = z0 + uz * lg * t; if (libre(x, z)) { p('lampadaire', x, z, yaw); this.lampes.push([x, z]); } }
        if (s.a > 3) for (const t of [.24, .52, .76]) poser('banc', t, { yaw: 0 });
        if (s.a > 4) { for (const t of l.id === 'tour' || l.id === 'chateau' ? [.12, .88] : [.4]) poser('statue', t, { e: .9 }); for (const t of [.2, .8]) poser('fanions', t, {}, .25); }
      });
      if (e.lieux[IDX.chateau].niveau) for (const s of [-1, 1]) for (let k = 0; k < 4; k++) p('arbre2', s * 14.6, -67.5 - k * 2.4, k, { e: .7 });
      if (e.lieux[IDX.peniches].niveau) for (const z of [-32, -25, -11.6, 3.4]) { p('lampadaire', -70, z, PI / 2); this.lampes.push([-70, z]); }
      for (const z of [-24.75, -5.25]) if (q > 2) p('banc', -72.4, z, -PI / 2);
    }

    // ---------------------------------------------------------------- bâtiments
    batir(e) {
      const L = this.biens = [], V = this.volumes = [];
      const p = (lieu, m, x, y, z, yaw, o) => L.push({ m, x, z, r: m.rayon + 1, lieu, f: I(x, y, z, yaw, o), ey: (o && o.ey) || (o && o.e) || 1 });
      const unique = (id, nom, f, cx, cz) => p(IDX[id], this.m(nom, f), cx, 0, cz, 0, { lit: .8 });
      const va = e.lieux[0].niveau, vn = e.lieux[1].niveau, vg = e.lieux[IDX.garage].niveau, bs = X.BUREAU;
      unique('agence', 'agence' + va, () => Mo.agence(va, -1, -3), -1, -3); unique('notaire', 'notaire' + vn, () => Mo.notaire(vn, 11, -3), 11, -3);
      for (let i = 0; i < e.bureaux.length; i++) p(0, this.m('bureau' + (va > 2 ? 3 : 1), () => Mo.bureau(va)), bs(i).x, .09, 3.05);
      if (vg) { const k = S.lieux[IDX.garage].niveaux[vg - 1].voitures; unique('garage', 'garage' + k, () => Mo.garage(k, -11, -8), -11, -8); }
      V.push({ lieu: 0, cadre: [-7, 0, -7, 5, [5.6, 8.1, 7.4, 7.4, 11][va - 1], 5] }, { lieu: 1, cadre: [7.6, 0, -7, 14.6, vn > 2 ? 8 : 6, 4] }, { lieu: -1, cadre: [R.lot(e.parking).entree - 2, 0, 21, R.lot(e.parking).sortie + 2, 1.2, 36] });
      e.lieux.forEach((s, i) => {
        const l = S.lieux[i]; if (l.quartier >= e.quartiers) return;
        const chantierDe = (w, h, d, x, y, z) => p(i, this.m('chantier' + w + h, () => Mo.chantier(w, h, d)), x, y, z);
        if (l.role !== 'bien') { if (s.fin) { if (i === 0) chantierDe(11, 3, 1.2, -1, va < 2 ? 3.4 : 6.4, -.4); else if (i === 1) chantierDe(6, 2.5, 1.2, 11, 4.6, -.6); else if (!vg) chantierDe(5, 2.8, 3, -11, 0, -4); else chantierDe(4, 2.6, 1.6, -10.4, 0, -2.4 - S.lieux[i].niveaux[vg - 1].voitures * 2.35 + 1); } if (i > 1 && (vg || s.fin)) V.push({ lieu: i, cadre: l.cadre }); return; }
        if (!s.niveau && !s.fin) return;
        const us = e.unites[i], st = s.b, n = us.length; V.push({ lieu: i, cadre: l.cadre.slice() });
        const lit = u => u.e === 'vendu' ? .78 : .12;
        us.forEach((u, k) => {
          const d = l.unites[k], v = u.e === 'vendu', g = l.unites.indexOf(d), t = [de(FACADES, g * 3 + i), de(TOITS, g * 2 + i), de(PORTES, g + i)];
          const o = { lit: lit(u), t };
          switch (l.id) {
            case 'tilleuls': { const f = Math.round((d.x + 12.5) / 5), w = f % 3; p(i, this.m('maison' + w + st, () => Mo.maison(w, st)), d.x, 0, d.z, 0, { lit: o.lit, t: [FACADES[f], de(TOITS, f), de(PORTES, f)] }); break; }
            case 'lilas': { const w = k % 2; p(i, this.m('lilas' + w + st, () => Mo.etageLilas(w, st)), d.x, .4 + k * 2.7, d.z, 0, { lit: o.lit, t: [0, 0, '#5a7f8c'] }); break; }
            case 'pavillons': case 'villas': {
              const ga = l.id === 'pavillons', w = g % 2, nom = ga ? 'pavillon' : 'villa';
              p(i, this.m(nom + w + st, () => Mo[nom](w, st)), d.x, 0, d.z, 0, { lit: o.lit, t: ga ? [de(FACADES, g + 2), de(TOITS, g), de(PORTES, g)] : ['#fff', de(['#8a6a52', '#4f5f6f', '#a97f56'], g), de(['#e8674d', '#2f9aa0', '#f0b23c'], g)] });
              if (ga) p(i, this.m('jardin' + s.a, () => Mo.jardin(s.a)), d.x, 0, d.z); break;
            }
            case 'lofts': { const w = Math.round((d.x - 31) / 4.4) % 3; p(i, this.m('loft' + w + st, () => Mo.loft(w, st)), d.x, 0, d.z, 0, { lit: o.lit, t: [0, 0, de(PORTES, g)] }); break; }
            case 'peniches': { const w = g; p(i, this.m('peniche' + w + st, () => Mo.peniche(w, st)), -73.8, 0, d.z, 0, { lit: o.lit, t: [de(FACADES, g + 3), de(TOITS, g + 2), de(PORTES, g + 1)] }); L[L.length - 1].flotte = g; break; }
            case 'tour': { const w = k % 2; p(i, this.m('tour' + w + st, () => Mo.etageTour(w, st)), 42, 4 + k * 3, -67.6, 0, { lit: o.lit }); break; }
            case 'chateau': { const w = k === 0 ? 0 : k < 3 ? 1 : 2; p(i, this.m('chateau' + w + st, () => Mo.chateau(w, st)), d.x, 0, d.z, 0, { lit: o.lit }); break; }
          }
          const [px, py, pz] = d.panneau, m = d.banniere ? (v ? 'banniereVendu' : 'banniere') : v ? 'poteauVendu' : 'poteau';
          p(i, this.m(m), px, py, pz, l.id === 'peniches' ? .5 : 0, { e: d.banniere ? 1 : 1.12 }); if (v) L[L.length - 1].vendu = u.depuis;
        });
        const max = V[V.length - 1].cadre;
        if (l.id === 'lilas') { p(i, this.m('baseLilas', Mo.baseLilas), -42, 0, 3); if (n) p(i, this.m('toitLilas' + (st > 4 ? 5 : st > 3 ? 4 : 1), () => Mo.toitLilas(st)), -42, .4 + n * 2.7, 3, 0, { t: [0, '#6b7a94', '#5a7f8c'] }); max[4] = 2.4 + n * 2.7; }
        if (l.id === 'tour') { p(i, this.m('halleTour', Mo.halleTour), 42, 0, -67.6); if (n) p(i, this.m('toitTour' + (st > 4 ? 5 : 1), () => Mo.toitTour(st)), 42, 4 + n * 3, -67.6); max[4] = 6 + n * 3; }
        if (s.fin) {                                      // le chantier occupe la place du prochain bien
          const n2 = l.niveaux[s.niveau].places;
          for (let k = n; k < n2; k++) { const d = l.unites[k];
            if (l.id === 'lilas') chantierDe(13, 2.7, 9, -42, .4 + k * 2.7, 3); else if (l.id === 'tour') { if (k === n) chantierDe(12.4, 5.6, 11, 42, 4 + k * 3, -67.7); }
            else if (l.id === 'peniches') { p(i, this.m('chantier4-3', () => Mo.chantier(8, 2.8, 3)), -78, .2, d.z + 1.2); } else chantierDe({ tilleuls: 4.6, lofts: 4.2, pavillons: 5.8, villas: 5.6, chateau: k === 0 ? 7.2 : k < 3 ? 7 : 4.4 }[l.id], { tilleuls: 6, lofts: 6.4, pavillons: 3.4, villas: 5, chateau: 8 }[l.id], 5, d.x, 0, d.z);
          }
        }
      });
    }

    // Reconstruit seulement ce qui a changé.
    adapter(s) {
      const e = s.e, p = e.lieux.map(l => l.niveau + '.' + l.a + '.' + l.b + '.' + (l.fin ? 1 : 0)).join(), terrain = e.ville + '/' + e.quartiers + '/' + e.parking + '/' + p;
      const biens = terrain + '/' + e.unites.map(us => us.map(u => u.e === 'vendu' ? 1 : 0).join('')).join();
      if (terrain !== this.terrain) { this.terrain = terrain; this.sol(e); this.planter(e); }
      if (biens !== this.cleBiens) { this.cleBiens = biens; this.batir(e); }
    }
    // Ce qu'une fiche doit montrer : le lieu tel qu'il est bâti, ses étages en travaux compris.
    cadre(s, i) {
      if (i < 0) { const l = R.lot(s.e.parking); return [l.entree - 2, 0, 21, l.sortie + 2, 2.6, 36]; }
      const l = S.lieux[i], q = s.e.lieux[i], c = l.cadre.slice(), k = q.niveau + (q.fin ? 1 : 0), n = l.niveaux[Math.max(1, Math.min(l.niveaux.length, k)) - 1].places;
      c[4] = { agence: [5.9, 8.3, 10, 10, 14.3][Math.max(1, k) - 1], notaire: k > 4 ? 11.6 : 8.9, tilleuls: 9.2, lilas: 7 + n * 2.7, garage: 4, pavillons: 5.9, lofts: 8.2, peniches: 5, villas: 6.5, tour: 11.2 + n * 3, chateau: 16.4 }[l.id];
      c[0] -= .9; c[2] -= .3; c[3] += l.id === 'peniches' ? 4 : .7; c[5] += l.id === 'notaire' ? 5 : 1.9; return c;
    }
    bondir(lieu) { this.bonds.set(lieu, this.t); }

    // ---------------------------------------------------------------- lumière : une journée de huit minutes
    eclairer(dt) {
      this.t += dt; this.heure = (this.heure + dt / 480) % 1;
      const h = this.heure, nuit = lisse(.64, .74, h) * (1 - lisse(.93, 1, h)), soir = lisse(.5, .64, h) * (1 - lisse(.68, .75, h)) + lisse(.9, .96, h) * (1 - lisse(.97, 1, h)) + (1 - lisse(0, .06, h)) * .5, l = this.lum;
      const m = (j, s, n) => j.map((v, i) => { const a = v + (s[i] - v) * Math.min(1, soir); return a + (n[i] - a) * nuit; }), az = -.75 + (nuit > .5 ? .5 : h / .7 * .5);
      l.t = this.t % 3600; l.nuit = nuit; l.soleil = T.mat.unit([Math.sin(az) * .8, .95 - .25 * soir * (1 - nuit), Math.cos(az) * .8]); l.oeil = [-.14, .72, .68];
      l.lumiere = m([1.30, 1.17, .95], [1.42, .86, .50], [.20, .27, .50]); l.ciel = m([.42, .50, .62], [.44, .39, .52], [.17, .22, .40]); l.sol = m([.34, .32, .25], [.34, .26, .23], [.09, .10, .17]);
      l.force = 1; l.fond = m([.55, .74, .42], [.55, .5, .32], [.08, .13, .16]);
    }

    // ---------------------------------------------------------------- une image
    // Un personnage garde sa propre orientation, adoucie d'une image à l'autre.
    lisser(id, x, z, yaw, dt, net) {
      let a = this.suivi.get(id); if (!a) this.suivi.set(id, a = { x, z, yaw });
      const k = 1 - Math.exp(-(net ? 40 : 10) * dt); a.vu = this.image; if (Math.hypot(a.x - x, a.z - z) > 4) { a.x = x; a.z = z; a.yaw = yaw; }
      const ax = a.x, az = a.z; a.x += (x - a.x) * k; a.z += (z - a.z) * k; a.pas = Math.hypot(a.x - ax, a.z - az) / Math.max(dt, .001); a.ph = ((a.ph || 0) + a.pas * dt * 4.1) % (2 * PI); let d = yaw - a.yaw; d -= Math.round(d / (2 * PI)) * 2 * PI; a.yaw += d * (1 - Math.exp(-11 * dt)); return a;
    }
    humain(modele, a, x, z, o, dx, dz) {
      const c = Math.cos(a.yaw), s = Math.sin(a.yaw); x = a.x + dx * c + dz * s; z = a.z + dz * c - dx * s;
      if (this.cam.visible(x, z, 2)) this.r.poser(this.m(modele), I(x, o.y || .05, z, a.yaw + (o.tour || 0), o));
    }
    // `g` : premier geste de la famille quand elle attend. Deux voisins n'ont jamais le même.
    famille(c, x, z, yaw, marche, dt, pose, g) {
      const a = this.lisser(c.id, x, z, yaw, dt, marche), h = c.air, glisse = !marche && a.pas > .5, ph = marche ? c.s * 4.1 : glisse ? a.ph : 0, dis = [[c.n > 1 ? -.36 : 0, 0], [.4, -.12], [0, marche ? -.85 : -.62]], q = this.reduit ? 0 : this.t;
      for (let k = 0; k < c.n; k++) {
        const u = Math.floor(h / (k * 7 + 1)), enfant = k === 2, o = { e: (enfant ? .78 : 1.16) - (k === 1 ? .05 : 0), phase: ph + k * 2.1, amp: marche || glisse ? .75 : 0, pose: pose || 0, t: [de(HAUTS, u), de(BAS, u >> 3), de(PEAUX, h >> 4), de(CHEVEUX, (u >> 2) + k)] };
        if (!marche && !glisse && !pose) { const m = geste((g + k) % 7, q, h + k * 31); o.bras = bras(m[0], m[1]); o.tour = m[2]; o.y = .05 + m[3]; }
        if (pose === 1 && !this.reduit) o.y = .05 + Math.abs(Math.sin(this.t * 7 + k)) * .22;
        this.humain('personne' + (enfant ? 0 : k === 1 ? 1 : (h >> 6) % 3), a, x, z, o, dis[k][0], dis[k][1]);
      }
      return a;
    }
    conseiller(a, x, z, yaw, marche, dt, s, g) { const b = this.lisser('a' + a.id, x, z, yaw, dt, marche), m = marche ? null : geste(g, this.reduit ? 0 : this.t, a.air + a.id * 13); this.humain('personne' + (3 + a.air % 2), b, x, z, { e: 1.16, phase: s * 4.1, amp: marche ? .75 : 0, bras: m ? bras(m[0], m[1]) : 0, tour: m ? m[2] : 0, y: .05 + (m ? m[3] : 0), t: [0, '#34425c', de(PEAUX, a.air >> 3), de(CHEVEUX, a.air >> 5)] }, 0, 0); }

    // La portière du côté où la famille descend : elle s'ouvre et se ferme en une demi-seconde.
    porte(v, a, ouverte, dt) {
      const k = a.porte = Math.max(0, Math.min(1, (a.porte || 0) + (ouverte ? dt : -dt) * 2.2)); if (!k) return;
      const car = v.t === 'car', dx = car ? -1.22 : .88, dz = car ? 4.1 : .72, c = Math.cos(a.yaw), s = Math.sin(a.yaw), t = v.t === 'agence' ? this.marque : car ? '#17a0a5' : de(AUTOS, v.air >> 2);
      this.r.poser(this.m('portiere'), I(a.x + dx * c + dz * s, car ? 1.05 : .88, a.z + dz * c - dx * s, a.yaw + (car ? -1 : 1) * (PI / 2 - 1.15 * k * k * (3 - 2 * k)) + (car ? PI : 0), { ex: 1, ey: car ? 1.9 : 1, ez: 1, t: [t] }));
    }

    dessiner(s, cam, dt, part) {
      const r = this.r, e = s.e, o = {}; this.cam = cam; this.image = (this.image || 0) + 1; cam.calculer(); this.adapter(s); this.eclairer(dt);
      r.commencer(); r.poser(r.maillages.get('sol'), I(0, 0, 0, 0));
      for (const d of this.decor) if (cam.visible(d.x, d.z, d.r + 3)) r.poser(d.m, d.f);
      for (const d of this.biens) {
        if (!cam.visible(d.x, d.z, d.r + 5)) continue;
        const b = this.bonds.get(d.lieu); let k = 1;
        if (b !== undefined) { const t = (this.t - b) / .7; if (t < 1) k = 1 + Math.sin(t * PI * 3) * .1 * (1 - t); else this.bonds.delete(d.lieu); }
        if (d.vendu !== undefined) { const t = (e.tic - d.vendu) / 12; if (t >= 0 && t < 1) k *= .4 + .6 * t + Math.sin(t * PI) * .35; }
        d.f[5] = d.ey * k; if (d.flotte !== undefined && !this.reduit) d.f[1] = .05 + Math.sin(this.t * 1.1 + d.flotte * 2) * .07;
        r.poser(d.m, d.f);
      }
      const PASM = S.marche / 30, equipe = new Map(e.agents.map(a => [a.id, a]));
      for (const c of e.clients) {
        let marche = false, x = c.x, z = c.z, yaw = 0, pose = 0;
        if (c.pts) { marche = !c.att; R.situer(c.pts, Math.min(R.longueur(c.pts), c.s + (marche ? part * PASM : 0)), o); x = o.x; z = o.z; yaw = Math.atan2(o.dx, o.dz); }     // arrêté au bord d'une voie, on se tient debout
        else if (c.ph === 'bureau') { yaw = PI; pose = 0; } else if (c.ph === 'file' || c.ph === 'fileNotaire') yaw = c.ph === 'file' ? (c.s < 11.2 ? PI + .5 : PI) : (c.s < 2.8 ? PI : -PI / 2);
        else if (c.ph === 'doute') { yaw = 0; x += .2; z += .5; pose = c.humeur > 0 ? 1 : 0; } else continue;
        if (x === undefined) continue;
        const g = (c.ph === 'file' || c.ph === 'fileNotaire' ? Math.round(c.s / X.ECART) : c.ph === 'bureau' ? c.bureau + 1 : c.id) * 3;
        this.famille(c, x, z, yaw, marche, dt, c.ph === 'versNotaire' && c.s < 3.4 ? 1 : pose, g);
        const a = c.agent && equipe.get(c.agent);
        if (a && a.ph === 'suit') {                       // le conseiller ouvre la marche
          if (c.pts) { R.situer(c.pts, Math.min(R.longueur(c.pts), c.s + 1.5), o); this.conseiller(a, o.x + o.dz * .5, o.z - o.dx * .5, Math.atan2(o.dx, o.dz), marche, dt, c.s + .4, (g + 3) % 7); }
          else if (c.ph === 'doute') this.conseiller(a, x + 1.1, z - .1, -.9, false, dt, 0, 4);
        }
      }
      for (const a of e.agents) {
        if (a.ph === 'suit') continue;
        if (a.pts) { R.situer(a.pts, a.s + (a.att ? 0 : part * PASM), o); this.conseiller(a, o.x, o.z, Math.atan2(o.dx, o.dz), !a.att, dt, a.s, a.id % 7); } else if (a.ph === 'bureau') this.conseiller(a, a.x, a.z, 0, false, dt, 0, e.bureaux[a.bureau] && e.bureaux[a.bureau].client ? 7 : 8);
      }
      // le reste de l'équipe reste visible derrière les bureaux
      let n = 0; for (const a of e.agents) if (a.ph === 'pause' && !a.pts && n < 3) this.conseiller(a, 3.9 - n * .9, 1.55, .3 - n * .3, false, dt, 0, [4, 1, 3][n]), n++;
      for (const v of e.vehicules) {
        const legs = v.legs[v.i] || v.legs[v.legs.length - 1]; let x = v.x, z = v.z, dx = v.dx, dz = v.dz;
        if (v.ph === 'route') { R.situer(legs[0], Math.min(R.longueur(legs[0]), v.s + v.v * part / 30), o); x = o.x; z = o.z; dx = legs[1] ? -o.dx : o.dx; dz = legs[1] ? -o.dz : o.dz; }
        const a = this.lisser('v' + v.id, x, z, Math.atan2(dx, dz), dt, true); if (!cam.visible(a.x, a.z, 9)) continue;
        const m = v.t === 'agence' ? 'voiture3' : v.t === 'camion' ? 'camion' : v.t === 'tele' ? 'tele' : v.t === 'car' ? 'car' : 'voiture' + v.air % 3;
        r.poser(this.m(m), I(a.x, .05, a.z, a.yaw, { t: [de(AUTOS, v.air >> 2)] }));
        this.porte(v, a, s.portiere(v), dt);
        if (v.ph === 'route' && this.lum.nuit > .02) r.halos.push([a.x + Math.sin(a.yaw) * 2, .09, a.z + Math.cos(a.yaw) * 2, 5, .5, .42, .26, Math.atan2(Math.sin(a.yaw), Math.cos(a.yaw))]);
        if (v.ph === 'decharge') { const u = S.lieux[v.lieu].unites[v.unite], k = (this.t * .5) % 1, px = a.x + (u.trottoir[0] - a.x) * k, pz = a.z + (u.trottoir[1] - a.z) * k; r.poser(this.m('carton'), I(px, .3 + Math.sin(k * PI) * .9, pz, this.t * 2)); }
      }
      if (e.quartiers > 2) for (let k = 0; k < 4; k++) { const a = this.t * .06 + k * .35; r.poser(this.m('canard'), I(-90 + Math.cos(a) * (6 + k), .05, -34 + Math.sin(a) * 20, -a + PI, { e: 1.5 })); }
      if (this.lum.nuit > .02) { for (const [x, z] of this.lampes) if (cam.visible(x, z, 5)) r.halos.push([x, .08, z, 5.2, .72, .47, .19, 10]); r.halos.push([-1, .12, 4, 9, .55, .38, .18, 10], [11, .12, 3.4, 5, .42, .30, .15, 10]); }
      this.animer(dt);
      r.finir(cam, this.lum);
      if (this.image % 240 === 0) for (const [k, v] of this.suivi) if (v.vu < this.image - 60) this.suivi.delete(k);
    }

    // ---------------------------------------------------------------- particules
    jet(type, x, y, z, n, o) { if (!this.effets) return; o = o || {}; for (let i = 0; i < n && this.particules.length < 260; i++) { const a = Math.random() * 6.28, f = Math.random() * (o.force || 2); this.particules.push({ type, x: x + Math.cos(a) * (o.large || 0) * Math.random(), y, z: z + Math.sin(a) * (o.large || 0) * Math.random(), vx: Math.cos(a) * f, vy: (o.haut || 4) * (.6 + Math.random() * .6), vz: Math.sin(a) * f, t: -(o.etale || 0) * i, vie: (o.vie || 1.4) * (.8 + Math.random() * .4), g: o.g === undefined ? 9 : o.g, e: o.e || 1, c: ['#ef4d6b', '#ffcf3f', '#2eb3a8', '#5b8de0', '#ffffff', '#f58a3c'][i % 6], r: a }); } }
    fete(l) { const c = S.lieux[l] ? S.lieux[l].cadre : S.parking.cadre, k = this.reduit ? 12 : 46; this.jet('confetti', (c[0] + c[3]) / 2, Math.min(9, c[4] * .7), c[5] - 1, k, { large: (c[3] - c[0]) / 3, force: 3, haut: 6, vie: 1.9, g: 7 }); this.jet('fumee', (c[0] + c[3]) / 2, .4, c[5], 7, { large: 3, haut: .8, vie: .8, g: 0, e: .8 }); }
    animer(dt) {
      const P = this.particules;
      for (let i = P.length - 1; i >= 0; i--) {
        const p = P[i]; p.t += dt; if (p.t < 0) continue; if (p.t > p.vie) { P[i] = P[P.length - 1]; P.pop(); continue; }
        p.vy -= p.g * dt; p.x += p.vx * dt; p.y = Math.max(.1, p.y + p.vy * dt); p.z += p.vz * dt; const k = p.t / p.vie, e = p.e * (p.type === 'fumee' ? (.5 + k) * (1 - k) * 2 : Math.min(1, (1 - k) * 3) * Math.min(1, p.t * 9));
        this.r.poser(this.m(p.type), I(p.x, p.y, p.z, p.type === 'coeur' ? -.2 + Math.sin(p.t * 4) * .3 : p.r + p.t * 7, { e, t: [p.c] }));
      }
    }
  }
  T.Ville = Ville; T.SAISONS = SAISONS;
})(globalThis.T);
