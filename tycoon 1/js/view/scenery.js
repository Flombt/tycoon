// Le paysage et la cour : port de unity/Assets/Jeu/View/Scenery.cs. Collines, forêts, rochers, village, champs, puis ce qui
// occupe le terrain en attendant les bâtiments. Rien ici ne touche aux règles : tout se retire quand l'usine a besoin de la place.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const { Mesh, rgb, mix } = U, TAU = Math.PI * 2;
  const Ground = '#7fc159', Concrete = '#d6cbb6', Kerb = '#f0eadc', White = '#fffaf0', Dark = '#2b3440', Glass = '#7cc4e0', Steel = '#8a97a4';
  const noise = (a, b) => { const s = Math.sin(a * 127.1 + b * 311.7) * 43758.5453; return s - Math.floor(s); };

  // ------------------------------------------------------------ relief
  // Hors des terrains, de la route et des limites de la caméra : x, z, rayon, hauteur.
  const Hills = [
    [-30, 67, 21, 5], [8, 74, 25, 7], [46, 66, 20, 5], [80, 30, 20, 5.5], [-105, 28, 20, 6], [-101, -12, 17, 4], [-70, 72, 24, 7],
    [-10, -76, 23, 6], [27, -72, 18, 4.5], [-46, -68, 15, 3.5], [104, 74, 32, 10], [-132, 74, 34, 11], [-22, 116, 36, 11], [52, 114, 32, 9],
    [-92, 122, 32, 9], [112, -44, 28, 7], [-128, -56, 28, 8], [8, -122, 36, 10], [-62, -118, 30, 8], [92, -112, 32, 9], [134, 14, 28, 9], [-158, 14, 30, 9]
  ];
  const rise = (x, z) => { let y = 0; for (const [hx, hz, r, h] of Hills) { const d = Math.hypot(x - hx, z - hz) / r; if (d < 1) y = Math.max(y, h * (1 + Math.cos(Math.PI * d)) / 2); } return y; };
  const Houses = [
    [-33, -39.6, 4.6, 3.8, '#fff4dc', '#c9563f'], [-24.5, -40.6, 3.8, 3.6, '#e9d3b4', '#4f7a94'], [22.5, -37.6, 4.4, 3.8, '#f6ecd9', '#8a5a3a'], [30.5, -39.4, 5, 4, '#dfe9ec', '#c9563f'],
    [-41.5, -43, 4.2, 3.8, '#f2dcc0', '#5b8a5a'], [37, -45.5, 4.2, 3.6, '#fff4dc', '#4f7a94']
  ];
  const Fields = [[62, -24, 82, -10, '#d9b64c', '#c7a23c'], [62, -8, 82, 5, '#6aa84a', '#8cc25c'], [-104, 52, -88, 66, '#d9b64c', '#c7a23c']];
  const Mills = [[8, 74], [80, 30], [-70, 72]];
  // Étang dans le pré, là où viendront les Finitions et la Technologie.
  const PondX = -3, PondZ = 28.5;
  const Petals = ['#ff7aa8', '#ffd23f', '#ffffff', '#ff7a5c'], Boxes = ['#e5744c', '#2f7fc4', '#f0a02e', '#23a6a0', '#8a97a4', '#c9563f'];
  const Leaves = [['#4fae52', '#6cc766'], ['#3d9c5a', '#5dbb72'], ['#e58cb0', '#f6b3cc'], ['#7dbb4a', '#9ad160']];

  // Colline : profil en cloche, teintée du pied au sommet, posée sur le sol plat.
  function hill(m, [x, z, r, h]) {
    const n = 30, rows = 7, g = m.count, foot = rgb(Ground), top = rgb(h > 6 ? '#9ccf6c' : '#8fca66');
    for (let j = 0; j <= rows; j++) {
      const q = j / rows, y = h * (1 + Math.cos(Math.PI * q)) / 2, slope = h * Math.PI / (2 * r) * Math.sin(Math.PI * q);
      m.paint(mix(top, foot, Math.min(1, q * q * 1.25)));
      for (let k = 0; k <= n; k++) { const t = k / n * TAU, c = Math.cos(t), s = Math.sin(t); m.vertex(x + c * q * r, y, z + s * q * r, c * slope, 1, s * slope); }
    }
    for (let j = 0; j < rows; j++) for (let k = 0; k < n; k++) { const a = g + j * (n + 1) + k, b = a + n + 1; m.i.push(a, a + 1, b + 1, a, b + 1, b); }
  }
  function house(m, x, z, w, d, wall, roof) {
    m.at(x, 0, z).paint(wall).box(0, 0, 0, w, 2.3, d, .06).paint(roof).extrude([[-w / 2 - .35, 2.2], [w / 2 + .35, 2.2], [0, 2.2 + w * .36]], d / 2 + .3, .06);
    m.paint('#8a5a3a').box(w * .22, 0, -d / 2, .8, 1.45, .1, .03).paint(Glass, { gloss: 1, glow: .1 }).box(-w * .2, .8, -d / 2, .95, .8, .1, .03).paint(White).box(-w * .2, .72, -d / 2 - .02, 1.15, .1, .14, .02);
    m.paint('#b9836a').box(w * .26, 2.6, d * .15, .5, 1.5, .5, .04).paint('#e4dccb').slab(w * .22 - .5, -d / 2 - 2.2, w * .22 + .5, -d / 2, .01, .02, .1);
    m.paint('#4f9e4a', { sway: .15 }); for (let k = 0; k < 4; k++) m.sphere(-w / 2 + .2 + k * .55, .22, -d / 2 - .5, .36, .32, 7);
    m.at();
  }
  function plant(m, x, z, s, k) {
    const [low, high] = Leaves[k % Leaves.length];
    m.paint('#8a5a3a').cylinder(x, .06, z, .1 * s, 1.1 * s, 7, .07 * s, false).paint(low, { sway: .5 }).sphere(x, 1.6 * s, z, .72 * s, .7 * s, 9).paint(high, { sway: .7 }).sphere(x + .17 * s, 2.05 * s, z - .1 * s, .5 * s, .48 * s, 8);
  }
  function island(m, x, z, seed, r) {
    m.at(x, 0, z).paint(Kerb).slab(-r, -r, r, r, .06, .12, .7).paint('#86c65f').slab(-r + .16, -r + .16, r - .16, r - .16, .06, .15, .6);
    const k = Math.abs(seed) % 4, tall = 1.7 + noise(seed, 3) * .8;
    if (k !== 3) m.paint('#8a5a3a').cylinder(-.4, .2, .3, .13, tall * .6, 7, .09, false).paint(['#4fae52', '#f2a7bd', '#8fc04a'][k], { sway: .5 }).sphere(-.4, .2 + tall * .8, .3, .8, .78, 9).paint(['#66c25f', '#f9c3d2', '#a9d15c'][k], { sway: .8 }).sphere(-.2, .7 + tall * .8, .2, .55, .52, 8);
    else m.paint('#a4643a').box(-.2, .2, .2, 1.9, .12, .55, .03).box(-.2, .42, .45, 1.9, .34, .08, .02).paint(Dark).box(-.95, .2, .2, .1, .22, .5, .01).box(.55, .2, .2, .1, .22, .5, .01);
    m.paint('#4f9e4a', { sway: .15 }).sphere(.85, .22, .7, .42, .36, 7).sphere(1, .22, -.1, .34, .28, 7);
    for (let j = 0; j < 6; j++) m.paint(Petals[(k + Math.floor(j / 3)) % 4], { sway: .15 }).sphere(-1 + j * .36, .3, -.95 + j % 2 * .25, .11, .1, 6);
  }
  function stock(m, x, z, seed) {
    const n = Math.abs(seed), kind = n % 5, shade = Math.floor(n / 5); m.at(x, .06, z, (noise(seed, 5) - .5) * .12);
    if (kind === 0) for (let k = 0; k < 2; k++) {                                                    // conteneurs
      const c = Boxes[(shade + k * 2) % Boxes.length], y = k * 1.4, dx = k * .25;
      m.paint(c).box(dx, y, 0, 3.4, 1.38, 1.5, .05).paint(mix(c, '#1c2430', .22)); for (let j = 0; j < 7; j++) m.box(dx - 1.44 + j * .48, y + .12, -.76, .12, 1.12, .05, .01);
    } else if (kind === 1) for (let k = 0; k < 6; k++) for (let j = 0; j < (k < 3 ? 3 : 2); j++) {   // pneus
      const a = -1.1 + k % 3 * 1.1, b = (k < 3 ? 0 : .95) - .4; m.paint('#2b3440').cylinder(a, j * .3, b, .46, .28, 12).paint(j % 2 ? '#3d4856' : '#dfe6ec').cylinder(a, j * .3 + .28, b, .22, .012, 10);
    } else if (kind === 2) for (let k = 0; k < 2; k++) {                                             // palettes de caisses
      const a = -.85 + k * 1.75; m.paint('#b67c40').box(a, 0, 0, 1.5, .16, 1.5, .02);
      for (let j = 0; j < 5; j++) m.paint((j + k) % 2 ? '#d29a58' : '#c78b4b').box(a - .36 + j % 2 * .72, .16 + (j > 3 ? .6 : 0), -.36 + Math.floor(j / 2) % 2 * .72, .68, .58, .68, .04);
    } else if (kind === 3) {                                                                         // bobines d'acier
      for (let k = 0; k < 3; k++) m.paint('#b9c4cd', { gloss: .9 }).roll(-1.15 + k * 1.15, .55, 0, .54, 1.1, 'z', 16).paint('#5a6573').roll(-1.15 + k * 1.15, .55, 0, .2, 1.12, 'z', 10);
      m.paint('#8a5a3a').box(0, 0, -.45, 3.5, .1, .14, .01).box(0, 0, .45, 3.5, .1, .14, .01);
    } else {                                                                                         // chariot élévateur et sa caisse
      m.paint('#ffbe2e', { gloss: .5 }).box(-.7, .24, 0, 1.3, .6, .9, .1).box(-1.05, .8, 0, .5, .3, .8, .06).paint(Dark).box(.02, .1, 0, .1, 1.7, .8, .02).box(.45, .1, -.25, .8, .06, .12, .01).box(.45, .1, .25, .8, .06, .12, .01);
      for (const a of [-1.15, -.2]) for (const b of [-.45, .45]) m.roll(a, .2, b, .2, .14);
      m.paint('#4a5663'); for (const a of [-1.15, -.25]) for (const b of [-.36, .36]) m.box(a, .8, b, .06, .95, .06, .01);
      m.paint('#ffbe2e').box(-.7, 1.75, 0, 1.05, .07, .88, .02).paint('#c78b4b').box(.5, .17, 0, .8, .6, .8, .04);
    }
  }

  // ------------------------------------------------------------ arbres
  // Bruit lisse, pour des bosquets d'une même essence plutôt qu'un semis uniforme.
  const soft = (x, z) => { const a = Math.floor(x), b = Math.floor(z); let u = x - a, w = z - b; u = u * u * (3 - 2 * u); w = w * w * (3 - 2 * w); return (noise(a, b) * (1 - u) + noise(a + 1, b) * u) * (1 - w) + (noise(a, b + 1) * (1 - u) + noise(a + 1, b + 1) * u) * w; };
  const mass = (x, z) => soft(x / 24 + 40, z / 24 + 11) * .68 + soft(x / 8 + 3, z / 8 + 70) * .32;
  const Lone = [0, 7, 4, 1, 6], Groves = [[2, 2, 9, 2, 3], [0, 1, 0, 3, 5], [4, 4, 3, 0, 4], [6, 0, 3, 1, 7], [5, 1, 5, 3, 0]];

  // Dix essences. n : finesse des boules ; de loin, sept côtés suffisent.
  U.grow = n => {
    const leafy = (trunk, a, b, h, r = .74, ry = .72) => new Mesh().paint(trunk).cylinder(0, 0, 0, .13, h * .5, 7, .09, false).paint(a, { sway: .5 }).sphere(0, h * .72, 0, r, ry, n).paint(b, { sway: .8 }).sphere(.18, h * .72 + ry * .7, -.1, r * .7, ry * .7, n - 1);
    const fir = (a, b, h) => new Mesh().paint('#8a5a3a').cylinder(0, 0, 0, .12, .6, 7, .1, false).paint(a, { sway: .3 }).cylinder(0, .45, 0, .78, .95 * h, n, .3, false).cylinder(0, .45 + .6 * h, 0, .62, .9 * h, n, .18, false).paint(b, { sway: .5 }).cylinder(0, .45 + 1.2 * h, 0, .45, .95 * h, n, 0, false);
    const birch = leafy('#f1efe6', '#9ccc52', '#b7dd6b', 2.5, .62, .86).paint('#5a5f63'); for (let k = 0; k < 3; k++) birch.cylinder(0, .3 + k * .32, 0, .125, .06, 7, .122, false);
    return [
      leafy('#8a5a3a', '#4fae52', '#66c25f', 1.9), leafy('#8a5a3a', '#3d9c5a', '#55b56b', 2.4), fir('#2f8f5b', '#3da56b', 1),
      new Mesh().paint('#5dba5a', { sway: .2 }).sphere(0, .22, 0, .5, .36, n).paint('#74cb68', { sway: .3 }).sphere(.3, .2, .16, .32, .28, n - 1),
      birch, new Mesh().paint('#7a5236').cylinder(0, 0, 0, .12, .7, 7, .1, false).paint('#4c9a48', { sway: .4 }).sphere(0, 1.75, 0, .46, 1.35, n).paint('#62b055', { sway: .6 }).sphere(.06, 2.35, -.05, .34, .95, n - 1),
      leafy('#7a5236', '#f2a7bd', '#f9c3d2', 1.8, .8, .66), leafy('#7a5236', '#e9a94a', '#f3c266', 2),
      new Mesh().paint('#a7afb3').sphere(0, 0, 0, .6, .45, 7), fir('#257a52', '#2f8f5b', 1.45)
    ];
  };

  const P = U.World.prototype;
  Object.assign(P, {
    country(m) {
      for (const h of Hills) hill(m, h);
      for (const [x0, z0, x1, z1, a, b] of Fields) { const n = Math.round((z1 - z0) / 1.2), w = (z1 - z0) / n; for (let k = 0; k < n; k++) m.paint(k % 2 ? a : b, { sway: .02 }).box((x0 + x1) / 2, .02, z0 + (k + .5) * w, x1 - x0, k % 2 ? .34 : .14, w * .92, .05); }
      for (const h of Houses) house(m, ...h);
      // Ferme et silo, au bord des champs ; moulins sur les collines.
      house(m, 72, 10.5, 7.5, 5, '#c9563f', '#6b4a3a'); m.paint('#dfe6ec', { gloss: .6 }).cylinder(78.4, 0, 11, 1.4, 5.4, 16).sphere(78.4, 5.4, 11, 1.4, .9, 16, 0, Math.PI / 2);
      for (const [x, z] of Mills) { const y = rise(x, z); m.paint('#f4f6f5').cylinder(x, y - .2, z, .42, 10.4, 12, .22).box(x, y + 10, z - .1, .7, .6, 1.3, .15); }
      // Des chaos de quatre à sept blocs, et non un caillou de temps en temps.
      for (let k = 0; k < 40; k++) {
        const cx = -125 + noise(k, 21) * 225, cz = -84 + noise(k, 22) * 175; if (!this.wild(cx, cz, 4) || this.owner(cx, cz, 4.5) >= 0) continue;
        const n = 4 + Math.floor(noise(k, 24) * 4);
        for (let j = 0; j < n; j++) {
          const a = j * 2.4 + k, r = j ? .9 + j * .28 : 0, x = cx + Math.cos(a) * r, z = cz + Math.sin(a) * r, s = (j ? .45 + noise(k, j + 60) * .45 : 1.25) * (.8 + noise(k, 23) * .6);
          m.paint(['#a7afb3', '#bcc3c5', '#929ca1'][j % 3]).sphere(x, rise(x, z) - .08, z, s, s * (.6 + noise(j, k) * .35), 7);
        }
        m.paint('#5fae54', { sway: .15 }); for (let j = 0; j < 4; j++) m.sphere(cx + Math.cos(j * 1.7) * 2.3, rise(cx, cz) + .1, cz + Math.sin(j * 1.7) * 2.2, .4, .3, 6);
      }
    },

    // À quel terrain appartient ce point, à « margin » mètres près ; -1 : à aucun.
    owner(x, z, margin) { const a = this.site.zones; for (let i = 0; i < a.length; i++) for (const l of a[i].land) if (x > l[0] - margin && x < l[1] + margin && z > l[2] - margin && z < l[3] + margin) return i; return -1; },
    nearRoad(x, z) {
      if (!this.path) { this.path = []; for (let d = 0; d < this.road.length; d += 2) this.path.push(this.road.point(d)); }
      return this.path.some(p => Math.abs(p[0] - x) < 5.6 && Math.hypot(p[0] - x, p[1] - z) < 5.6);
    },
    wild(x, z, r) {
      if (x > -46.5 && x < 47 && z > -35 && z < -5.5) return false;
      for (const [hx, hz, w, d] of Houses) if (Math.abs(x - hx) < w / 2 + 1 + r && z > hz - 5 - r && z < hz + d / 2 + 1 + r) return false;
      for (const f of Fields) if (x > f[0] - r && x < f[2] + r && z > f[1] - r && z < f[3] + r) return false;
      for (const [mx, mz] of Mills) if (Math.hypot(x - mx, z - mz) < 2 + r) return false;
      return !(x > 66 - r && x < 81 + r && z > 7 - r && z < 14 + r) && Math.hypot((x - PondX) / 7.4, (z - PondZ) / 5) > 1 && !this.nearRoad(x, z);
    },

    // Des forêts serrées, des lisières de buissons et de jeunes arbres, de vraies clairières avec un grand arbre seul.
    forest() {
      const list = [];
      for (let a = 0; a < 98; a++) for (let b = 0; b < 90; b++) {
        const r = noise(a, b), x = -165 + a * 3.2 + (noise(b, a) - .5) * 2.2, z = -130 + b * 3.2 + (noise(a + 9, b + 5) - .5) * 2.2, q = mass(x, z), deep = q > .505, edge = !deep && q > .455;
        if (r < (deep ? .1 : edge ? .5 : .965) || !this.wild(x, z, .6)) continue;
        const zone = this.owner(x, z, 1.4); if (zone === 0) continue;
        let kind, s;
        if (edge) { const low = noise(a * 5, b * 3) < .6; kind = low ? 3 : noise(b, a * 2) < .5 ? 0 : 4; s = low ? .8 + r * .5 : .55 + r * .25; }
        else if (!deep) { kind = Lone[(a + b) % Lone.length]; s = 1.35 + noise(b, a) * .4; }
        else { kind = Groves[Math.max(0, Math.min(4, Math.floor(soft(x / 21 + 7, z / 21 + 90) * 7.4 - 1.2)))][Math.floor(noise(a * 3, b * 7) * 5)]; s = 1.05 + noise(b * 5, a) * .7; }
        list.push({ x, y: rise(x, z), z, zone, kind, s, dx: Math.cos(r * TAU), dz: Math.sin(r * TAU) });
      }
      return list;
    },
    // À chaque image : les arbres du cadre seulement, ombres et cimes du bord comprises, et les ailes des moulins.
    drawCountry(zones, camera, time) {
      const gl = this.gl, m = this.models, wood = camera.size > 19 ? m.lightTrees : m.trees, k = camera.scale;
      const near = (x, z, margin) => { const p = camera.project(x, 0, z), e = margin * k; return p[0] > -e && p[1] > -e && p[0] < camera.width + e && p[1] < camera.height + e * 1.3; };
      for (const q of this.trees) if ((q.zone < 0 || q.zone >= zones) && near(q.x, q.z, 7)) gl.put(wood[q.kind], q.x, q.y, q.z, q.dx, q.dz, null, q.s);
      for (const [x, z] of Mills) if (near(x, z, 16)) gl.put(m.rotor, x, rise(x, z) + 10.3, z - .9, 1, 0, null, 1, 1, time * .7 + x);
    },

    // ------------------------------------------------------------ le pré, tant que le terrain n'est pas acheté
    meadow(zones) {
      const m = new Mesh();
      if (zones < 3) {
        const ring = (k, y) => Array.from({ length: 22 }, (_, j) => { const t = j / 22 * TAU, w = 1 + .1 * Math.sin(t * 3 + 1); return [PondX + Math.cos(t) * 6.2 * k * w, y, PondZ + Math.sin(t) * 4 * k * w]; }), up = [0, 1, 0];
        m.paint('#d9cf9f').face(ring(1.1, .035), up).paint('#5fb6cf', { gloss: 1 }).face(ring(1, .05), up).paint('#7cc9dc', { gloss: 1 }).face(ring(.62, .06), up);
        for (let k = 0; k < 9; k++) { const t = k * .74 + .3, x = PondX + Math.cos(t) * 6.4, z = PondZ + Math.sin(t) * 4.2; m.paint('#4f9e4a', { sway: .5 }); for (let j = 0; j < 4; j++) m.cylinder(x + j * .16, 0, z + j % 2 * .2, .045, .8 + j % 3 * .2, 5, .01, false); if (k % 3 === 0) m.paint('#a7afb3').sphere(x + .9, 0, z, .5, .36, 7); }
      }
      for (let k = 0; k < 120; k++) {
        const x = -78 + noise(k, 31) * 134, z = -6 + noise(k, 32) * 47, own = this.owner(x, z, .8); if (own < zones || !this.wild(x, z, .5)) continue;
        m.paint(Petals[k % 4], { sway: .2 }); for (let j = 0; j < 4; j++) m.sphere(x + noise(k, j + 40) * 1.3, .16, z + noise(k, j + 50) * 1.3, .09, .09, 5);
      }
      return m.count ? m : null;
    },

    // ------------------------------------------------------------ parcelles et cour
    // Une parcelle par atelier à venir sur les terrains achetés : son marquage et ses matériaux livrés, à ses couleurs.
    lots(g) {
      const m = new Mesh();
      this.site.facilities.forEach((f, i) => {
        if (f.zone >= g.state.zones || g.level(i) || g.building(i)) return;
        const w = f.role === 'batch' ? 9 : 4.6, z0 = -1.3, z1 = 6.8;
        m.at(f.x, 0, f.z).paint(mix(f.color, Concrete, .72)).slab(-w, z0, w, z1, .062, .012, .5).paint(mix(f.color, '#ffffff', .3));
        for (let x = -w + .5; x < w - .6; x += 1.5) m.box(x + .4, .07, z0 + .12, .8, .02, .12, .002).box(x + .4, .07, z1 - .12, .8, .02, .12, .002);
        for (let z = z0 + .7; z < z1 - .8; z += 1.5) m.box(-w + .12, .07, z + .4, .12, .02, .8, .002).box(w - .12, .07, z + .4, .12, .02, .8, .002);
        m.paint(f.color).box(-w + 2.1, .07, 5.2, 3, 1.35, 1.5, .06).paint(mix(f.color, '#1c2430', .25)); for (let k = 0; k < 6; k++) m.box(-w + .95 + k * .46, .2, 4.43, .1, 1.1, .05, .01);
        for (let k = 0; k < 5; k++) { const up = k < 3 ? 0 : 1; m.paint(k % 2 ? '#c78b4b' : '#b67c40').box(w - 1.5 - k % 3 * .9 + up * .4, .07 + up * .62, 5.3 - k % 2 * .2, .8, .6, .8, .04); }
        m.paint(Steel); for (let k = 0; k < 4; k++) m.box(.5, .07 + k * .14, 4.9 + k % 2 * .1, 2.2, .1, .5, .02);
      });
      return m.count ? m.at() : null;
    },

    // Trajets que finissent les voitures parties avant l'ouverture d'un atelier : ils restent libres jusqu'à leur passage.
    late(g) { const a = new Set(); for (const c of g.state.cars) if (c.phase === 'flow' && c.goal !== g.nextGoal(c.from)) a.add(c.from + '>' + c.goal); return [...a].sort().join(); },
    // Tout ce qui roule aujourd'hui, pour ne rien poser sur une voie.
    ways(g) {
      const L = g.layout, lines = [L.away], n = g.stallCount, north = Math.min(20, n) - 1;
      for (let i = 0; i < g.line; i++) {
        if (!g.level(i)) continue;
        lines.push(L.route(i, g.nextGoal(i)));
        if (i !== g.batch) for (let k = 0; k < g.slots(i); k++) lines.push(L.access(i, k), L.leave(i, k));
      }
      for (const c of g.state.cars) if (c.phase === 'flow' && c.goal !== g.nextGoal(c.from)) lines.push(L.route(c.from, c.goal));
      for (const k of n > 20 ? [north, n - 1] : [north]) lines.push(L.toStall(k), L.fromStall(k));
      return lines;
    },
    // La cour : îlots plantés, conteneurs, palettes, pneus, là où il ne passe et ne se construit rien.
    yard(g) {
      const m = new Mesh(), site = this.site, s = g.state, n = g.stallCount, ways = new Set(), busy = [], key = (a, b) => a * 1000 + b;
      for (const l of this.ways(g)) for (let d = 0; d <= l.length; d += .5) { const p = l.point(d), a = Math.floor(p[0]), b = Math.floor(p[1]); for (let i = -2; i <= 2; i++) for (let j = -2; j <= 2; j++) ways.add(key(a + i, b + j)); }
      site.facilities.forEach((f, i) => {
        if (f.role !== 'station' || f.zone >= s.zones) return;
        busy.push(g.level(i) ? [f.x - 5, f.x + 5, f.z - 2, f.z + g.slots(i) * site.bay + 2.7 + g.level(i) * .12] : [f.x - 5, f.x + 5, f.z - 2, f.z + 8]);
      });
      // Au-delà de 20 places, une deuxième rangée prend le bord de la route.
      busy.push([-13, 1 + Math.min(20, n) * site.parking.stall + (s.parkingAt ? 7 : 1.5), n > 20 ? -26 : -20.5, -6.4], [-13, n > 20 ? 46 : -7, -26, -6.4]);
      const free = (x, z, r) => {
        if (busy.some(b => x + r > b[0] && x - r < b[1] && z + r > b[2] && z - r < b[3])) return false;
        for (const a of [-r, 0, r]) for (const b of [-r, 0, r]) if (ways.has(key(Math.floor(x + a), Math.floor(z + b)))) return false;
        return true;
      };
      const areas = [[2, 45, -24.6, -7.4], [-7, 2, -24.6, -20.3]].concat(...site.zones.slice(0, Math.min(4, s.zones)).map(z => z.land), [[-43, -27.2, -20.6, -7.4]]);
      if (s.zones > 4) areas.push([-36.6, -20.6, -7.4, 42]);                                        // entre l'usine et le circuit
      for (const [x0, x1, z0, z1] of areas) {
        const nx = Math.max(1, Math.floor((x1 - x0) / 4.3)), nz = Math.max(1, Math.floor((z1 - z0) / 4.3)), dx = (x1 - x0) / nx, dz = (z1 - z0) / nz;
        for (let a = 0; a < nx; a++) for (let b = 0; b < nz; b++) {
          const x = x0 + (a + .5) * dx, z = z0 + (b + .5) * dz, seed = Math.floor(x * 7) * 31 + Math.floor(z * 7), pick = noise(seed, 61);
          if (dz < 3 || !free(x, z, 1.75)) continue;
          // Deux voisins ne se ressemblent jamais.
          if (pick < .52) island(m, x, z, Math.abs(seed) * 4 + (a + 2 * b) % 4, 1.75); else if (pick < .92) stock(m, x, z, Math.abs(seed) * 5 + (2 * a + 3 * b) % 5);
        }
      }
      // Le parc a ses arbres : un alignement le long de la clôture, là où rien ne roule.
      for (let x = 4.1, k = 0; x < Math.min(20, n) * site.parking.stall; x += 4.2, k++) { m.at(x, 0, -6.72).paint(Kerb).slab(-.6, -.42, .6, .42, .06, .1, .2).at(); plant(m, x, -6.72, .78, k); }
      return m.at();
    },

    // Le circuit dans son bois : rangs serrés derrière la tribune, bosquets aux quatre coins, buissons au pied.
    // Celui du sud-est est plus bas que dans Unity, où il cache les voitures qui sortent.
    glade() {
      const m = new Mesh(); let k = 0;
      for (const [x0, x1, z0, z1, step] of [
        [-80, -42, 35.4, 41, 2.5], [-81, -78.6, 25, 33, 2.4], [-42.5, -38, 27, 33, 2.4], [-81, -79.4, 3.2, 8, 2.3], [-41, -38.5, -1.4, .6, 2.3],
        [-77, -66, -8, -1.5, 2.3], [-58, -50, -11, -4.5, 2.2], [-64, -61, -14, -11, 2.2]             // le pré entre le circuit et la route : deux bois et une clairière
      ]) for (let x = x0; x <= x1; x += step) for (let z = z0; z <= z1; z += step) {
        k++; const a = x + (noise(k, 51) - .5) * step * .8, b = z + (noise(k, 52) - .5) * step * .8; if (noise(k, 53) < .12) continue;
        plant(m, a, b, 1.25 + noise(k, 54) * .8, noise(k, 55) < .1 ? 2 : k % 2 === 0 ? 1 : k % 3 === 0 ? 3 : 0);
        if (k % 3 === 0) m.paint('#5dba5a', { sway: .2 }).sphere(a + 1.1, .25, b - .9, .5, .36, 8);
      }
      return m;
    }
  });
})(Usine);
