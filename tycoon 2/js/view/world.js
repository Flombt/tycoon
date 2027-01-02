// La vue : elle lit la partie et ne la modifie jamais. La forêt couvre tout, et le sol pousse avec chaque construction.
(function () {
  'use strict';
  const S = T.Session, clamp = S.clamp, hex = T.hex, TAU = Math.PI * 2;
  const smooth = t => { t = clamp(t, 0, 1); return t * t * (3 - 2 * t); }, mix = (a, b, t) => a + (b - a) * t, mix3 = (a, b, t) => [mix(a[0], b[0], t), mix(a[1], b[1], t), mix(a[2], b[2], t)];
  const rnd = (n, k) => { const v = Math.sin(n * 127.1 + k * 311.7) * 43758.5453; return v - Math.floor(v); };
  const COATS = ['#d8493c', '#2f80c9', '#2f9a6c', '#f0a13a', '#8a63c9', '#e2718f', '#2b4f78', '#3cb3b0', '#b5533a', '#f2c14b'].map(hex);
  const PANTS = ['#3d4a5e', '#5b4b46', '#2f3a4b', '#6a5a7a', '#47604f'].map(hex), SKIN = ['#ffd9bd', '#f0bd97', '#c98f66', '#8f5d3f', '#e8ab82'].map(hex), HAIR = ['#4a2f22', '#8a5a33', '#d9a55a', '#26201e', '#a34a2c', '#9a9a9a'].map(hex);
  const CARS = ['#e0523f', '#3b8fd1', '#f3f5f8', '#f2b43c', '#38a07a', '#7a8798'].map(hex), SEATS = ['#e0523f', '#2f9a6c', '#3b8fd1', '#f2b43c', '#8a63c9', '#e2718f'].map(hex);
  const PATH = hex('#d9c6a4'), EDGE = hex('#b7a27e'), ROAD = hex('#5a6675'), LOT = hex('#66727f'), WHITE = hex('#f3f6fa'), WARM = [1, .66, .3];
  const CABIN = ['#cf4334', '#2fa59a'].map(hex);
  const JOBS = { caisse: '#cf4334', bucheron: '#c8402f', emballeur: '#2f8a5f', serveur: '#8a4a32', artisan: '#2f8a5f', vendeur: '#cf4334', gardien: '#2fa59a', forain: '#7a4fb5', moniteur: '#2f80c9', chef: '#f3f5f8', verrier: '#4d5d73', 'chef-gare': '#24415c', noel: '#cf4334', guide: '#cf4334' };

  class World {
    constructor(engine, session) {
      this.e = engine;
      this.time = 0;
      this.batches = new Map();
      this.halos = engine.batch(null);
      for (const n of T.models.names) engine.upload(n, T.models.simple(n));
      engine.upload('enseigne', T.models.name(session.site.title));
      this.fixed = {};
      for (const n of ['sol', 'tapis', 'neige', 'dalle', 'disque', 'lampe', 'kiosque', 'porte', 'banc', 'bonhomme', 'rocher', 'foret-a', 'foret-b', 'foret-c', 'massif', 'bloc', 'sommet-a', 'sommet-b', 'enseigne']) this.fixed[n] = engine.batch(engine.meshes.get(n), true, !['sol', 'tapis', 'neige', 'dalle', 'disque'].includes(n));
      this.bind(session);
    }
    bind(session) {
      this.s = session;
      this.site = session.site;
      this.births = new Map();
      this.fresh = false;
      this.opening = -1;
      this.levelSeen = 0;
      this.pops = new Map();
      this.coins = [];
      this.stamp = -1;
      this.seed();
      this.layout();
      this.fresh = true;
      if (session === this.heard) return;           // une nouvelle saison garde la même partie, donc le même abonnement
      this.heard = session;
      session.on(e => {
        if (e.kind === 'ouvert') this.pops.set(e.index, this.time);
        if (e.kind === 'vente' && this.coins.length < 24) { const v = session.state.visitors.find(o => o.id === e.visitor); if (v) { const w = session.where(v).at; this.coins.push({ x: w.x, y: w.y + 2, z: w.z, t: this.time }); } }
        if (e.kind === 'saison') this.bind(session);
      });
    }

    // ---------------------------------------------------------------- la forêt : une grille très dérangée, que paysage.js compose
    seed() {
      this.trees = [];
      let n = 0, row = 0;
      for (let x = -104; x < 128; x += 2.55) {
        row++;
        for (let z = -96 + (row % 2) * 1.2; z < 100; z += 2.4) {
          n++;
          const t = { x: x + (rnd(n, 1) - .5) * 2.5, z: z + (rnd(n, 2) - .5) * 2.3, h: 2.7 + rnd(n, 3) * 2.1, a: rnd(n, 5) * TAU, cut: 0 }, g = T.paysage.grow(t.x, t.z, n);
          if (!g) continue;
          t.k = g.k; t.h *= g.size;
          this.trees.push(t);
        }
      }
      for (const r of T.paysage.crags()) this.trees.push(Object.assign(r, { cut: 0 }));
    }
    // La silhouette d'un bâtiment, avec ses pièces mobiles et les premiers de la file : ce que la caméra doit montrer entier.
    outline(i, plan) {
      const f = this.site.facilities[i], st = this.s.state.facilities[i], level = Math.max(1, st.level), key = plan ? -1 - i : i * 16 + level, known = this.outlines = this.outlines || new Map();
      if (known.has(key)) return known.get(key);
      const pts = [[f.x - f.w / 2, 0, f.z - 1], [f.x + f.w / 2, 0, f.z - 1], [f.x - f.w / 2, 0, f.z + f.d], [f.x + f.w / 2, 0, f.z + f.d]];
      const all = (v, x, y, z) => { for (let k = 0; k < v.length; k += 10) pts.push([v[k] + x, v[k + 1] + y, v[k + 2] + z]); };
      if (!plan) {
        all(T.models.building(f, level), f.x, 0, f.z);
        if (f.mode === 'manege') all(T.models.simple('manege-toit'), f.x, 0, f.z + f.d / 2);
        if (f.mode === 'spirale') for (const p of T.spiralLoop(f).p) pts.push([f.x + p.x, p.y + 1.6, f.z + p.z]);
      }
      known.set(key, T.Camera.reach(pts));
      return known.get(key);
    }
    // Ce qui est ouvert au départ, la première parcelle à bâtir et la route devant l'entrée.
    start() {
      const site = this.site, list = [T.Camera.reach([[-8, 0, -15.5], [6, 0, -15.5]])];
      site.facilities.forEach((f, i) => { if (f.openLevel > 0) list.push(this.outline(i)); });
      const next = site.facilities.map((f, i) => i).filter(i => site.facilities[i].zone === 0 && !site.facilities[i].openLevel).sort((a, b) => site.facilities[a].levels[0].cost - site.facilities[b].levels[0].cost)[0];
      list.push(this.outline(next, true));
      return T.Camera.union(list);
    }
    // Tout ce qui est dégagé : segments de chemin, façades, route et parking.
    clearings() {
      const s = this.s, site = this.site, p = site.parking, r = [];
      const seg = (ax, az, bx, bz, w) => r.push({ ax, az, bx, bz, w });
      site.edges.forEach((e, i) => { if (s.walked[i]) { const a = site.nodes[e.a], b = site.nodes[e.b]; seg(a.x, a.z, b.x, b.z, e.width / 2 + 1.5); } });
      const pts = p.centre.p;
      for (let i = 1; i < pts.length; i++) seg(pts[i - 1].x, pts[i - 1].z, pts[i].x, pts[i].z, 4.7);
      const box = (x0, x1, z0, z1) => r.push({ x0, x1, z0, z1 });
      site.facilities.forEach((f, i) => { if (s.raised(i)) box(f.x - f.w / 2 - 1.5, f.x + f.w / 2 + 1.5, f.z - 4.6, f.z + f.d + 1.2); });
      box(-21, 15, -12, -6);
      const lot = this.lotShape();
      for (const m of lot.modules) { box(-18.4, 18.4, m - 3.6, m + 3.6); box(-18.4, -11.6, m, -14); box(11.6, 18.4, m, -14); }
      for (const q of lot.spots) box(q.x - 2.2, q.x + 2.2, Math.min(q.z, q.z + q.nose * 4.6) - 2.6, Math.max(q.z, q.z + q.nose * 4.6) + 1.2);
      box(-2.6, 2.6, lot.deep - 1.5, -14);
      return r;
    }
    lotShape() {
      const p = this.site.parking, ids = new Set(p.levels[this.s.state.parkingLevel - 1].places), spots = p.spots.filter(q => ids.has(q.id));
      const modules = [...new Set(spots.map(q => q.id < 20 ? -26.8 : -41.6))], walks = new Map();
      for (const q of spots) { const w = q.id < 10 ? -19.4 : q.id < 30 ? -34.2 : -49, o = walks.get(w) || [0, 0]; o[0] = Math.min(o[0], q.x - 1); o[1] = Math.max(o[1], q.x + 1.3); walks.set(w, o); }
      return { spots, modules, walks, deep: Math.min(...walks.keys()) };
    }
    static inside(c, x, z) {
      for (const q of c) {
        if (q.w) {
          const dx = q.bx - q.ax, dz = q.bz - q.az, t = clamp(((x - q.ax) * dx + (z - q.az) * dz) / (dx * dx + dz * dz || 1), 0, 1), ex = x - q.ax - dx * t, ez = z - q.az - dz * t;
          if (ex * ex + ez * ez < q.w * q.w) return true;
        } else if (x > q.x0 && x < q.x1 && z > q.z0 && z < q.z1) return true;
      }
      return false;
    }

    layout() {
      const s = this.s, site = this.site, c = this.clearings();
      for (const t of this.trees) { const open = World.inside(c, t.x, t.z); if (open && !t.cut) t.cut = this.fresh ? this.time + .01 + rnd(t.x, t.z) * .18 : -9; else if (!open) t.cut = 0; }
      this.opening = s.openings;
      this.parkingSeen = s.state.parkingLevel;
      this.raisedSeen = site.facilities.map((_, i) => s.raised(i)).join();
      this.growUntil = this.time + 4.5;
      // Limites de la caméra : ce qui est construit, avec un peu de forêt autour.
      let x0 = -14, x1 = 14, z0 = -30, z1 = 6;
      const see = (x, z) => { x0 = Math.min(x0, x); x1 = Math.max(x1, x); z0 = Math.min(z0, z); z1 = Math.max(z1, z); };
      site.edges.forEach((e, i) => { if (s.walked[i]) { see(site.nodes[e.a].x, site.nodes[e.a].z); see(site.nodes[e.b].x, site.nodes[e.b].z); } });
      site.facilities.forEach((f, i) => { if (s.raised(i)) { see(f.x - f.w / 2, f.z); see(f.x + f.w / 2, f.z + f.d); } });
      see(0, this.lotShape().deep);
      this.bounds = { x0: x0 + 3, x1: x1 - 3, z0: z0 + 5, z1: z1 - 2 };
      this.placeLamps(c);
      this.build();
    }
    // Un élément du sol naît une fois et pousse en une seconde.
    age(key, wait) {
      if (!this.births.has(key)) this.births.set(key, this.fresh ? this.time + .3 + (wait || 0) : -9);
      return this.still ? 1 : smooth((this.time - this.births.get(key)) / .9);
    }
    placeLamps(c) {
      const s = this.s, site = this.site;
      this.lamps = [];
      const blocked = (x, z) => site.facilities.some((f, i) => s.raised(i) && Math.abs(x - f.x) < f.w / 2 + .5 && z > f.z - 3.4 && z < f.z + f.d + .5) || site.nodes.some(n => Math.hypot(n.x - x, n.z - z) < 1.9);
      site.edges.forEach((e, i) => {
        if (!s.walked[i]) return;
        const a = site.nodes[e.a], b = site.nodes[e.b], l = Math.hypot(b.x - a.x, b.z - a.z), n = Math.floor(l / 6.5 + .6);
        for (let k = 0; k < n; k++) {
          const t = (k + .5) / n, w = e.width / 2 + .5, flat = Math.abs(b.x - a.x) > Math.abs(b.z - a.z), x = mix(a.x, b.x, t) + (flat ? 0 : (k + i) % 2 ? w : -w), z = mix(a.z, b.z, t) - (flat ? w : 0);
          if (!blocked(x, z) && z > -9 && !this.lamps.some(o => Math.hypot(o.x - x, o.z - z) < 4.4)) this.lamps.push({ x, z, key: 'l' + i + '.' + k });
        }
      });
    }
    build() {
      const s = this.s, site = this.site, p = site.parking, f = this.fixed;
      for (const k in f) f[k].clear();
      f.sol.add(8, -.004, 0, 0, 320, 1, 320);
      const strip = (batch, a, b, w, y, tint, g) => {
        const dx = b.x - a.x, dz = b.z - a.z, l = Math.hypot(dx, dz) * g;
        if (l > .01) batch.add(a.x + dx * g / 2, y, a.z + dz * g / 2, Math.atan2(dx, dz), w, 1, l, 0, tint);
      };
      const disc = (x, z, d, y, tint) => f.disque.add(x, y, z, 0, d, 1, d, 0, tint);
      const way = (a, b, w, g) => {
        if (g <= 0) return;
        strip(f.tapis, a, b, w + 3.4, .006, null, g);
        strip(f.dalle, a, b, w + .4, .016, EDGE, g); strip(f.dalle, a, b, w, .026, PATH, g);
        for (const q of [a, { x: mix(a.x, b.x, g), z: mix(a.z, b.z, g) }]) { f.neige.add(q.x, .006, q.z, 0, w + 3.4, 1, w + 3.4); disc(q.x, q.z, w + .4, .016, EDGE); disc(q.x, q.z, w, .026, PATH); }
      };
      const dist = n => Math.hypot(site.nodes[n].x, site.nodes[n].z + 7);
      const start = Math.min(...site.edges.map((e, i) => s.walked[i] && !this.births.has('e' + i) ? Math.min(dist(e.a), dist(e.b)) : 1e9));
      site.edges.forEach((e, i) => {
        if (!s.walked[i]) return;
        const a = site.nodes[e.a], b = site.nodes[e.b], da = Math.hypot(a.x, a.z + 7), db = Math.hypot(b.x, b.z + 7), near = da < db;
        // Un tronçon attend que le précédent l'ait rejoint.
        const g = this.age('e' + i, (Math.min(da, db) - start) / 14);
        way(near ? a : b, near ? b : a, e.width, g);
      });
      // Parvis : de la rue à la façade, sur toute la largeur du bâtiment.
      site.facilities.forEach((k, i) => {
        if (!s.raised(i)) return;
        const g = this.age('f' + i, 1), w = k.w * .94, front = i === s.gate ? [-14.2, -1, -6.2, -1.6] : [k.x - w / 2, k.x + w / 2, k.street, k.z + .4];
        const x = (front[0] + front[1]) / 2, W = (front[1] - front[0]) * g, D = (front[3] - front[2]) * g, z = (front[2] + front[3]) / 2;
        if (g <= 0) return;
        f.tapis.add(k.x, .007, k.z + k.d / 2 - 1.4, 0, (k.w + 2.6) * g, 1, (k.d + 5.4) * g);
        f.dalle.add(x, .015, z, 0, W + .4, 1, D + .4, 0, EDGE); f.dalle.add(x, .025, z, 0, W, 1, D, 0, PATH);
      });
      // La place des arrivées : navette à droite, traîneau à gauche.
      f.dalle.add(-2, .015, -8, 0, 33.4, 1, 4.6, 0, EDGE); f.dalle.add(-2, .025, -8, 0, 33, 1, 4.2, 0, PATH);
      f.tapis.add(-2, .006, -8.4, 0, 37, 1, 6.4);
      // Route.
      const pts = p.centre.p;
      for (let i = 1; i < pts.length; i++) { strip(f.tapis, pts[i - 1], pts[i], 9.6, .004, null, 1); strip(f.dalle, pts[i - 1], pts[i], 6.6, .02, ROAD, 1); if (i < pts.length - 1) { f.neige.add(pts[i].x, .004, pts[i].z, 0, 9.6, 1, 9.6); disc(pts[i].x, pts[i].z, 6.6, .02, ROAD); } }
      for (let d = 1; d < p.centre.length; d += 3.2) { const a = p.centre.at(d), h = p.centre.heading(d); if (Math.abs(a.x) > 2.6 || a.z < -15) f.dalle.add(a.x, .03, a.z, Math.atan2(h.x, h.z), .14, 1, 1.5, 0, WHITE); }
      // Parking : allées, places et passages, qui s'étendent avec le niveau.
      const lot = this.lotShape();
      for (const m of lot.modules) {
        const g = this.age('m' + m), top = m === -26.8 ? -14 : -26.8;
        if (g <= 0) continue;
        f.tapis.add(0, .004, m, 0, 38 * g, 1, 9 * g);
        f.dalle.add(0, .0195, m, 0, 34.4 * g, 1, 4.8, 0, LOT);
        for (const x of [-15, 15]) { f.tapis.add(x, .004, (m + top) / 2, 0, 7, 1, (top - m + 4) * g); f.dalle.add(x, .0195, (m - 2.4 + top) / 2, 0, 4.4, 1, (top - m + 2.4) * g, 0, LOT); }
        for (const x of [-9, 6]) f.dalle.add(x, .03, m, Math.PI / 2, .16, 1, 1.4 * g, 0, WHITE);
      }
      const walk = [];
      for (const [z, [x0, x1]] of lot.walks) { const g = this.age('w' + z + '.' + x0.toFixed(0)); walk.push([{ x: 0, z }, { x: x0, z }, g], [{ x: 0, z }, { x: x1, z }, g]); }
      walk.push([{ x: 0, z: -17.6 }, { x: 0, z: lot.deep }, this.age('d' + lot.deep)]);
      for (const [a, b, g] of walk) if (g > 0) { strip(f.tapis, a, b, 4.6, .005, null, g); strip(f.dalle, a, b, 1.9, .0205, EDGE, g); strip(f.dalle, a, b, 1.6, .0275, PATH, g); }
      for (const q of lot.spots) {
        const g = this.age('s' + q.id);
        if (g <= 0) continue;
        f.tapis.add(q.x, .0045, q.z, 0, 4.6 * g, 1, 7 * g);
        f.dalle.add(q.x, .0197, q.z - q.nose * .4, 0, 2.36 * g, 1, 5 * g, 0, LOT);
        for (const o of [-1.175, 1.175]) f.dalle.add(q.x + o, .0285, q.z, 0, .1, 1, 4 * g, 0, WHITE);
      }
      const zebra = z => { for (let k = -2; k <= 2; k++) f.dalle.add(k * .62, .033, z, 0, .36, 1, z === -14 ? 6 : 4.4, 0, WHITE); };
      zebra(-14);
      for (const m of lot.modules) if (lot.deep < m) { f.dalle.add(0, .0296, m, 0, 3.2, 1, 4.8, 0, LOT); zebra(m); }
      T.paysage.PEAKS.forEach((q, i) => f['sommet-' + (i % 2 ? 'b' : 'a')].add(q.x, -.2, q.z, i * 1.7, q.w, q.h, q.w));
      // Forêt.
      for (const t of this.trees) {
        let k = 1;
        if (t.cut) { k = this.still || t.cut < 0 ? 0 : 1 - smooth((this.time - t.cut) / .45); if (k <= 0) continue; }
        const w = t.h * (.94 + .16 * k);
        f[t.k].add(t.x, 0, t.z, t.a, w * k, t.h * k, w * k);
      }
      for (const l of this.lamps) { const g = this.age(l.key, .8); if (g > 0) f.lampe.add(l.x, 0, l.z, 0, g, g, g); }
      f.kiosque.add(3.5, .03, -5.2, 0, 1.25, 1.25, 1.25);
      f.porte.add(0, 0, -3.9, 0);
      f.enseigne.mesh = this.nameplate();
      f.enseigne.add(0, 0, -3.9, 0);
      f.bonhomme.add(3.3, 0, 1.6, 2.7); f.bonhomme.add(-19.6, 0, -9.4, 2.6, .9, .9, .9);
      f.banc.add(9, .02, -6.2, Math.PI); f.banc.add(-13.4, .02, -6.3, Math.PI);
      for (const [x, z, k] of [[5.2, .8, 1], [-19, -7, 1.2], [15.4, -7.4, .9]]) f.rocher.add(x, 0, z, x, k, k, k);
      if (s.state.zones > 1) { f.bonhomme.add(3.2, 0, 26.6, 3.4); f.banc.add(-3, .02, 21.4, 0); }
      if (s.state.zones > 2) f.bonhomme.add(59.4, 0, 15, -1.9);
      if (s.state.zones > 3) f.banc.add(3.4, .02, 41.4, 0);
      this.growing = this.time < this.growUntil && !this.still;
    }

    // Le nom sur l'arche : celui que la personne a donné, sinon celui du lieu.
    nameplate() {
      const text = (this.s.state.name || '').trim() || this.site.title;
      if (text !== this.named) { this.named = text; this.e.upload('enseigne', T.models.name(text)); }
      return this.e.meshes.get('enseigne');
    }

    // ---------------------------------------------------------------- instances de chaque image
    get(name) {
      let b = this.batches.get(name);
      if (!b) { b = this.e.batch(this.e.meshes.get(name), false); this.batches.set(name, b); }
      return b;
    }
    mesh(i, level) {
      const f = this.site.facilities[i], name = f.id + '-' + level;
      if (!this.e.meshes.has(name)) this.e.upload(name, T.models.building(f, level));
      return name;
    }

    // Une personne en neuf pièces : le pivot de chaque membre tourne, le reste suit.
    person(x, y, z, yaw, o) {
      const k = o.k, c = Math.cos(yaw), s = Math.sin(yaw), t = o.t, q = (dx, dy, dz) => [x + (dx * c + dz * s) * k, y + dy * k, z + (dz * c - dx * s) * k];
      // Chacun a son geste (`way`) et son rythme (`T`) ; deux voisins n'ont jamais le même. « Mouvements réduits » garde la posture et la calme.
      const own = Math.floor(Math.abs(o.id)), way = (own * 2 + Math.floor(own / 5)) % 5, soft = this.still ? .15 : 1, T = this.time * (.85 + own * 53 % 7 * .07) * (this.still ? .35 : 1) + own * 1.9;
      let legA = 0, legB = 0, armA = .06, armB = -.06, lean = 0, up = 0, gaze = 0;
      if (o.pose === 'marche') { const a = Math.sin(t * 5.2 / k); legA = a * .62; legB = -legA; armA = -a * .55; armB = a * .55; up = Math.abs(Math.cos(t * 5.2 / k)) * .03; }
      else if (o.pose === 'assis') { legA = legB = -1.45; up = -.36; armA = armB = -.55; gaze = Math.sin(T * .7) * .45 * soft;
        if (way === 0) armA = -.85 + Math.sin(T * 2.6) * .32 * soft; else if (way === 1) { armB = -.9 + Math.sin(T * 2.1) * .28 * soft; lean = .05; }
        else if (way === 2) lean = .03 + Math.sin(T * 1.3) * .06 * soft; else if (way === 3) { armA = -.5 - Math.max(0, Math.sin(T * .8)) * 1.7 * soft; } else { armA = -.75; armB = -.35 + Math.sin(T * 1.7) * .2 * soft; }
      }
      else if (o.pose === 'travail') { legA = legB = -1.45; up = -.1; armA = -1.05 + Math.sin(T * (5 + way * .6)) * .25 * soft; armB = -1.05 - Math.sin(T * (5 + way * .6) + way) * .25 * soft; gaze = Math.sin(T * .6) * .3 * soft; }
      else if (o.pose === 'scie') { lean = .42; armA = armB = -1.15 + Math.sin(this.time * 9 + o.id) * .32; }
      else if (o.pose === 'glisse') { const a = Math.sin(this.time * 3.4 + o.id); legA = a * .5; legB = -a * .5; armA = -.7 + a * .3; armB = -.7 - a * .3; lean = .16; }
      else if (o.pose === 'monte') { legA = legB = -.55; armA = armB = -1; up = .02; gaze = Math.sin(T * .8) * .5 * soft; lean = Math.sin(T * 2.4) * .07 * soft; if (way === 1) armA = -2.3 + Math.sin(T * 6) * .35 * soft; else if (way === 3) armB = -2.1 + Math.sin(T * 5) * .3 * soft; else if (way === 4) armA = -.6; }
      else if (o.pose === 'sert') { armA = -.85 + Math.sin(T * (3.2 + way * .5)) * .3 * soft; armB = (way % 2 ? -.5 : -.95) + Math.cos(T * (2.6 + way * .4)) * .28 * soft; gaze = Math.sin(T * .9) * .35 * soft; lean = way === 2 ? .1 : .02; }
      else {
        // Attendre dans le froid : changer de jambe, regarder autour, se frotter les mains, taper des pieds, faire signe.
        up = Math.sin(T * 1.7) * .006;
        gaze = Math.sin(T * (.5 + way * .09)) * .55 * soft;
        if (way === 0) { const a = Math.sin(T * .8) * .5 * soft; legA = a * .2 + .06; legB = -a * .2; armA = .12 + a * .16; armB = -.12 - a * .1; }
        else if (way === 1) { armA = -1.05 + Math.sin(T * 7) * .12 * soft; armB = -1.05 - Math.sin(T * 7) * .12 * soft; lean = .05; }
        else if (way === 2) { legA = -Math.max(0, Math.sin(T * 4)) * .34 * soft; legB = -Math.max(0, -Math.sin(T * 4)) * .34 * soft; armA = .1; armB = -.3; }
        else if (way === 3) { const u = Math.sin(T * .55); armA = u > .35 ? -.06 - (2.3 + Math.sin(T * 8) * .3) * Math.min(1, (u - .35) * 5) * soft : -.06; armB = .1; }
        else { armB = -1.35 + Math.sin(T * .9) * .12 * soft; armA = -.1; lean = -.04; gaze *= .4; }
      }
      if (o.tree) { armA = -2.2; armB = -2.2; }
      const hy = .5 + up, ln = Math.sin(lean), lc = Math.cos(lean);
      const put = (name, dx, dy, dz, pitch, tint, side) => { const p = q(dx, dy, dz); this.get(name).add(p[0], p[1], p[2], yaw + (side || 0), k, k, k, pitch, tint); };
      const spread = o.pose === 'monte' ? .17 : .085;
      put('jambe', -spread, hy, 0, legA, o.pants); put('jambe', spread, hy, 0, legB, o.pants);
      put('buste', 0, hy - .02, 0, lean, o.coat);
      const top = d => [hy - .02 + d * lc, d * ln], sh = top(.42), he = top(.49), ha = top(.73);
      put('bras', -.22, sh[0], sh[1], armA, o.coat); put('bras', .22, sh[0], sh[1], armB, o.coat);
      put('tete', 0, he[0], he[1], lean * .4, o.skin, gaze);
      put(o.cap || 'bonnet', 0, ha[0], ha[1], lean * .4, o.hat, gaze);
      if (!o.beard) put('cheveux', 0, he[0] + .02, he[1], lean * .4, o.hair, gaze); else put('barbe', 0, he[0], he[1], 0, undefined, gaze);
      if (o.apron) put('tablier', 0, hy, .0, 0);
      if (o.skates) { put('patins', -.085, .02, 0, 0); put('patins', .085, .02, 0, 0); }
      if (o.saw) { const p = top(.18); put('scie', 0, p[0], .32 + Math.sin(this.time * 9 + o.id) * .12, 0); }
      if (o.tree) { const p = q(.17, sh[0] + .1, -.62), g = 1.5 * k; this.get((o.net ? 'emballe' : 'sapin') + (o.tree - 1)).add(p[0], p[1], p[2], yaw, g * (o.net ? 1 : .8), g, g * (o.net ? 1 : .8), 1.42); }
    }
    look(v) {
      if (v._look) return v._look;
      const n = v.look, kid = n % 10 < 3;
      return v._look = { id: v.id, k: kid ? .94 : 1.24 + (n % 7) * .016, coat: COATS[n % 10], hat: COATS[(n * 7 + 3) % 10], pants: PANTS[(n >> 2) % 5], skin: SKIN[(n >> 3) % 5], hair: HAIR[(n >> 1) % 6] };
    }

    frame(dt, camera, options) {
      const s = this.s, st = s.state, site = this.site;
      this.time += dt;
      const still = !!options.still;
      if (still !== this.still) { this.still = still; this.build(); }
      const raised = site.facilities.map((_, i) => s.raised(i)).join();
      if (((st.name || '').trim() || site.title) !== this.named) this.build();
      if (s.openings !== this.opening || st.parkingLevel !== this.parkingSeen || raised !== this.raisedSeen) this.layout();
      else if (this.growing) this.build();
      for (const b of this.batches.values()) b.clear();
      this.halos.clear();
      this.dials = [];
      this.crew = [];
      const alpha = options.alpha, now = (s.tick - 1 + alpha) * S.STEP;

      // Les positions simulées trente fois par seconde sont lissées entre deux pas.
      if (this.stamp !== s.tick) {
        const one = s.tick - this.stamp === 1;
        for (const v of st.visitors) { const w = s.where(v); v._p = one && v._q ? v._q : w; v._q = w; }
        this.stamp = s.tick;
      }
      this.buildings(now);
      for (const v of st.visitors) this.visitor(v, alpha, camera);
      this.cabins(dt);
      this.traffic(now, dt);
      this.sleighs(now, options);
      for (let i = this.coins.length - 1; i >= 0; i--) {
        const c = this.coins[i], a = (this.time - c.t) / .8;
        if (a >= 1) { this.coins.splice(i, 1); continue; }
        const k = still ? 1 : Math.min(1, a * 5) * (1 - smooth((a - .7) / .3));
        this.get('piece').add(c.x, c.y + (still ? .4 : a * 1.1), c.z, this.time * 7, k, k, k, Math.PI / 2);
      }
      const night = this.night(now, still);
      for (const l of this.lamps) this.halos.add(l.x, .05, l.z, 4.6, 1, 1, 1, 0, WARM, .52);
      this.sun = this.light(night);
      const list = Object.values(this.fixed);
      for (const b of this.batches.values()) if (b.n) list.push(b);
      this.e.render(camera.view, this.sun, list, this.halos, { time: this.time, flakes: options.flakes, pixel: options.pixel });
    }
    // Cinq minutes par journée, dont une petite moitié de soirée illuminée.
    night(now, still) { if (still) return .16; return smooth((-Math.cos((now + 25) / 300 * TAU) + .05) / .9); }
    light(n) {
      const dusk = Math.max(0, 1 - Math.abs(n - .42) / .42), d = [-.56, .78, -.42], l = Math.hypot(...d);
      const color = mix3([.66, .6, .5], [.10, .13, .25], n), sky = mix3([.5, .555, .65], [.21, .26, .43], n), bounce = mix3([.44, .46, .54], [.17, .19, .32], n);
      color[0] += .2 * dusk; color[1] += .03 * dusk; sky[0] += .05 * dusk; bounce[0] += .1 * dusk; bounce[1] += .02 * dusk;
      return { dir: d.map(v => v / l), color, sky, bounce, night: n, clear: mix3([.83, .9, .95], [.16, .2, .33], n) };
    }

    buildings(now) {
      const s = this.s, site = this.site;
      site.facilities.forEach((f, i) => {
        const st = s.state.facilities[i];
        if (st.level > 0) {
          const pop = this.still ? 1 : (this.time - (this.pops.has(i) ? this.pops.get(i) : -9)) / .5, k = pop >= 1 ? 1 : .55 + .45 * smooth(pop) + Math.sin(pop * Math.PI) * .09;
          this.get(this.mesh(i, st.level)).add(f.x, .005, f.z, 0, 1, k, 1);
          this.halos.add(f.x, .055, f.z + (f.mode === 'guichet' ? .4 : f.d * .4), f.w * .82, 1, 1, 1, 0, WARM, .62);
          this.life(f, i, st, now);
        }
        if (st.finishAt) {
          const g = s.buildProgress(i), h = f.id === 'grand-sapin' ? 9 : 4.4;
          this.get('chantier').add(f.x, 0, f.z + f.d / 2, 0, f.w + .5, .8 + h * g, f.d + .5);
          if (st.level === 0) {
            this.dials.push({ x: f.x, y: 2.5 + h * g, z: f.z + f.d / 2, t: g, big: true });
            for (let k = 0; k < 2; k++) { const x = f.x + (k - .5) * f.w * .5; this.person(x, 0, f.z - .5, 0, { id: i + k * 3, pose: 'scie', t: 0, k: 1.28, coat: COATS[3], pants: PANTS[0], skin: SKIN[k], hair: HAIR[0], cap: 'casquette', hat: COATS[9], saw: true }); }
          } else this.dials.push({ x: f.x, y: 4.6, z: f.z + 1, t: g, big: true });
        }
      });
    }
    cycle(i, now) { const f = this.s.state.facilities[i]; if (!f.runUntil) return 0; const d = Math.max(1, Math.round(this.s.seconds(i, f.level, f.speed) * S.HZ)); return clamp((now * S.HZ - f.runUntil + d) / d, 0, 1); }
    // La rangée où travaille l'équipe d'un bâtiment, aux pieds et à la tête : un cadran de client passe au-dessus, quel que soit le geste.
    row(f) {
      if (f.mode === 'guichet') return { z: .98, y: .02, top: 1.98 };
      if (f.mode === 'poste') return f.job === 'noel' ? { z: f.d - 2.8, y: .3, top: 2.4 } : { z: f.d - 2.55, y: .12, top: 2.08 };
      return null;
    }
    // Les enseignes : aucun cadran ne s'y pose. Chaque panneau est un rectangle debout.
    signs() {
      const s = this.s, r = [{ x: 0, z: -4, w: 3.05, y0: 3.86, y1: 6.34 }];
      this.site.facilities.forEach((f, i) => {
        const l = s.state.facilities[i].level, add = (x, z, w, y0, y1) => r.push({ x: f.x + x, z: f.z + z, w, y0, y1 });
        if (!l) return;
        if (f.id === 'accueil') add(0, 1.2, 2.45, T.hallHeight(l), T.hallHeight(l) + 1.06);
        else if (f.mode === 'guichet') add(0, 1.75, .85, 4.3 + l * .24, 6 + l * .24);
        else if (f.mode === 'champ') add(f.w * .1, 0, 1.35, 2.5, 3.3);
        else if (f.mode === 'cabine') add(0, .3, .75, 3.6, 4.4);
        else if (f.id === 'auberge') add(0, f.d - 2.2, 1.7, 4.75, 5.65);
        else if (f.mode === 'poste') add(0, f.d - 1.5, .7, f.id === 'pere-noel' ? 6 : 4.3, f.id === 'pere-noel' ? 7.4 : 6);
      });
      // Le visage et le buste de chaque employé : un cadran monté au-dessus de sa rangée peut en rencontrer une autre.
      for (const p of this.crew) r.push({ x: p.x, z: p.z, w: .2 * p.k, y0: p.y + .5 * p.k, y1: p.y + 1.5 * p.k });
      return r;
    }
    staff(f, x, z, yaw, id, o) {
      this.crew.push({ x: f.x + x, y: o && o.y || .02, z: f.z + z, k: o && o.k || 1.28 });
      this.person(f.x + x, o && o.y || .02, f.z + z, yaw, Object.assign({ id: id + f.w, pose: 'sert', t: 0, k: 1.28, coat: hex(JOBS[f.job]), pants: PANTS[0], skin: SKIN[id * 3 % 5], hair: HAIR[id % 6], cap: 'casquette', hat: hex(JOBS[f.job]), apron: ['serveur', 'emballeur', 'artisan', 'verrier'].includes(f.job) }, o));
    }
    life(f, i, st, now) {
      const s = this.s, spec = f.levels[st.level - 1], places = spec.places;
      if (f.mode === 'guichet') places.forEach((p, k) => this.staff(f, p.ride[0].x, .98, Math.PI, k));
      else if (f.mode === 'champ') {
        const m = 'sapin' + f.tree;
        places.forEach((p, k) => {
          const g = s.growth(i, k), x = f.x + p.tree[0], z = f.z + p.tree[1], h = 2.5 + rnd(k, f.w) * .6, v = this.sawing && this.sawing.get(i * 64 + k);
          this.get('souche').add(x, .05, z, k);
          if (g < .1) return;
          const b = g >= 1 ? 1 : .16 + .8 * Math.pow((g - .1) / .9, .8), fall = v !== undefined && v > .86 ? smooth((v - .86) / .14) * 1.35 : 0;
          this.get(m).add(x, .05, z, fall ? Math.PI / 2 : k * 1.7, h * b * .84, h * b, h * b * .84, fall);
        });
        // De jeunes pousses annoncent les rangs des prochains niveaux.
        for (const [j, p] of f.levels[f.levels.length - 1].places.entries()) if (places.every(q => Math.hypot(q.tree[0] - p.tree[0], q.tree[1] - p.tree[1]) > 1.5)) this.get(m).add(f.x + p.tree[0], .05, f.z + p.tree[1], j, .8, .72 + rnd(j, 3) * .2, .8);
        const last = f.levels[f.levels.length - 1].places.map(p => p.tree), far = Math.max(...last.map(t => t[1]));
        for (let z = far + 1.7; z < f.d - .8; z += 1.5) for (let x = -f.w / 2 + 1.3; x < f.w / 2 - 2.4; x += 1.45) this.get(m).add(f.x + x, .05, f.z + z, x * 3, .62, .62 + rnd(x, z) * .22, .62);
        this.staff(f, f.w / 2 - 2.4, -.7, Math.PI + .3, 1, { pose: 'debout', cap: 'bonnet', hat: COATS[0], saw: false });
      } else if (f.mode === 'poste') {
        const back = f.d - 2.2;
        if (f.job === 'noel') {
          this.person(f.x, .5, f.z + back - .6, Math.PI, { id: 5, pose: 'assis', t: 0, k: 1.6, coat: COATS[0], pants: COATS[0], skin: SKIN[0], hair: WHITE, hat: COATS[0], beard: true });
          for (const k of [-1, 1]) if (st.speed > (k > 0 ? 2 : 0)) this.staff(f, k * 2, back - .5, Math.PI, 2 + k, { y: .12, k: .95, coat: COATS[2], hat: COATS[2], cap: 'bonnet' });
        } else for (let k = 0; k < Math.min(4, 1 + (st.speed >> 1) + (st.level >> 2)); k++) {
          const t = (Math.sin(this.time * .35 + k * 2.1) * .5 + .5), x = this.still ? (k - 1) * 2 : (t - .5) * (f.w - 3) * .8;
          this.staff(f, x * (k % 2 ? 1 : -1), back - .35 - k * .02, Math.PI, k, { y: .12, cap: f.job === 'chef' ? 'toque' : 'casquette' });
        }
        if (f.id === 'verrerie') this.halos.add(f.x, .16, f.z + f.d - 3, 3.6, 1, 1, 1, 0, [1, .42, .12], .8);
      } else this.staff(f, f.mode === 'cabine' ? f.w / 2 - .4 : f.w * .1 + 1.5, f.mode === 'cabine' ? -.4 : -.9, Math.PI, 2, { pose: 'debout' });

      if (f.mode === 'manege') {
        const t = this.cycle(i, now), turn = t * 4 * TAU;
        this.get('manege-toit').add(f.x, 0, f.z + f.d / 2, -turn);
        places.forEach((p, k) => {
          const a = p.angle + turn, x = f.x + Math.cos(a) * 3.5, z = f.z + f.d / 2 + Math.sin(a) * 3.5, y = .36 + (t > 0 && t < 1 && !this.still ? Math.sin(this.time * 3.2 + k * 1.7) * .13 : 0);
          this.get('renne').add(x, y, z, -a, .92, .92, .92);
          this.get('barre-renne').add(x, .1, z, 0);
        });
        if (t > 0) this.dials.push({ x: f.x, y: 7.4, z: f.z + f.d / 2, t, big: true });
      } else if (f.mode === 'train') {
        const loop = T.trainLoop(f), t = this.cycle(i, now), run = t * 2 % 1 * loop.length, cars = Math.ceil(spec.slots / 2);
        for (let k = -1; k < cars; k++) {
          const d = (11.2 - k * 1.5 + run + loop.length * 2) % loop.length, p = loop.at(d), a = loop.at((d + .5) % loop.length), b = loop.at((d - .5 + loop.length) % loop.length);
          this.get(k < 0 ? 'loco' : 'wagon').add(f.x + p.x, 0, f.z + p.z, Math.atan2(a.x - b.x, a.z - b.z), 1, 1, 1, 0, SEATS[(k + 6) % 6]);
          if (k < 0 && t > 0 && !this.still) this.smoke(f.x + p.x, 1.6, f.z + p.z, .6);
        }
        if (t > 0) this.dials.push({ x: f.x, y: 4.4, z: f.z + f.d - .5, t, big: true });
      } else if (f.mode === 'spirale') {
        const loop = T.spiralLoop(f), L = loop.length, t = this.cycle(i, now);
        for (let k = 0; k < Math.ceil(spec.slots / 2); k++) {
          const d = (T.gondola(k) + t * L) % L, p = loop.at(d), a = loop.at((d + .5) % L), b = loop.at((d - .5 + L) % L), n = Math.hypot(a.x - b.x, a.z - b.z);
          this.get('nacelle').add(f.x + p.x, p.y + .08, f.z + p.z, Math.atan2(a.x - b.x, a.z - b.z), 1, 1, 1, -Math.atan2(a.y - b.y, n), SEATS[k % 6]);
        }
        this.halos.add(f.x, .13, f.z + f.d / 2, 15, 1, 1, 1, 0, WARM, .6);
        if (t > 0) this.dials.push({ x: f.x, y: 19.4, z: f.z + f.d / 2, t, big: true, low: [f.x + 6, 1.2, f.z + .8] });
      } else if (f.mode === 'patin') this.halos.add(f.x, .09, f.z + f.d / 2, 9, 1, 1, 1, 0, [.55, .8, 1], .5);
      if (!this.still) { if (f.id === 'chocolat') this.smoke(f.x + 1.6, 5.3 + st.level * .2, f.z + 3.7, .8); if (f.id === 'gaufres') this.smoke(f.x - 2, 5.3 + st.level * .2, f.z + 3.9, .8); if (f.id === 'auberge') this.smoke(f.x + 3.6, 7.2, f.z + 8.8, 1); if (f.id === 'verrerie') this.smoke(f.x - 3.4, 6, f.z + 7.8, 1.1); }
    }
    // Une cabine reste fermée pendant l'usage ; sa porte s'ouvre pour qui arrive ou repart, puis se referme derrière lui.
    pass(v, z) { const d = z - this.site.facilities[v.goal].z; if (v.slot >= 0 && d > -1.15 && (v.phase !== 'file' && v.phase !== 'marche' && v.phase !== 'retrait')) (this.ajar = this.ajar || new Set()).add(v.goal * 64 + v.slot); }
    cabins(dt) {
      const s = this.s, ajar = this.ajar || new Set();
      this.hinge = this.hinge || new Map();
      this.site.facilities.forEach((f, i) => {
        const l = s.state.facilities[i].level;
        if (f.mode !== 'cabine' || !l) return;
        f.levels[l - 1].places.forEach((p, k) => {
          const key = i * 64 + k, want = ajar.has(key) ? 1 : 0, was = this.hinge.has(key) ? this.hinge.get(key) : want, now = this.still ? want : clamp(was + clamp(want - was, -dt * 3.5, dt * 3.5), 0, 1);
          this.hinge.set(key, now);
          this.get('battant').add(f.x + p.ride[0].x - .36, .205, f.z + .27, 1.75 * smooth(now), 1, 1, 1, 0, CABIN[k % 2]);
        });
      });
      ajar.clear();
    }
    smoke(x, y, z, k) { for (let j = 0; j < 4; j++) { const t = (this.time * .28 + j / 4 + x * .13) % 1, r = k * (.35 + t * .9) * (1 - Math.max(0, t - .7) / .3); this.get('fumee').add(x + t * .9, y + t * 2.6, z, j, r, r, r); } }

    visitor(v, alpha, camera) {
      const a = v._p, b = v._q;
      if (!b) return;
      if (v.goal >= 0 && v.phase === 'usage' && this.site.facilities[v.goal].role === 'field') { (this.sawing = this.sawing || new Map()).set(v.goal * 64 + v.slot, b.progress); } else if (v._saw !== undefined) { this.sawing.delete(v._saw); v._saw = undefined; }
      if (v.phase === 'usage' && this.site.facilities[v.goal].role === 'field') v._saw = v.goal * 64 + v.slot;
      const far = Math.abs(a.at.x - b.at.x) + Math.abs(a.at.z - b.at.z) > 1.5, t = far ? 1 : alpha, x = mix(a.at.x, b.at.x, t), y = mix(a.at.y, b.at.y, t), z = mix(a.at.z, b.at.z, t);
      v._x = x; v._z = z; v._y = y;
      if (b.pose === 'cache') { if (b.progress < .03 || b.progress > .965) this.pass(v, z); return; }
      const want = Math.atan2(b.face.x, b.face.z);
      if (v._yaw === undefined) v._yaw = want;
      let turn = (want - v._yaw) % TAU; if (turn > Math.PI) turn -= TAU; if (turn < -Math.PI) turn += TAU;
      v._yaw += turn * (b.pose === 'marche' || b.moving ? .25 : .4);
      const o = this.look(v);
      o.pose = b.pose === 'debout' && b.moving ? 'marche' : b.pose;
      o.t = v.walked;
      o.tree = v.tree; o.net = v.net;
      o.skates = b.pose === 'glisse';
      o.saw = b.pose === 'scie' && b.progress < .9;
      if (v.phase === 'assis' && b.pose === 'glisse') o.pose = 'debout';
      if (v.goal >= 0 && this.site.facilities[v.goal].mode === 'cabine') this.pass(v, z);
      this.person(x, y + .02, z, v._yaw, o);
      if (v.phase === 'usage' && !this.site.facilities[v.goal].batch) { const f = this.site.facilities[v.goal], row = this.row(f); this.dials.push({ x, y: y + 1.85 * o.k, z, t: b.progress, row: row && { z: f.z + row.z, y: row.y, top: row.top } }); }
    }

    traffic(now, dt) {
      const s = this.s;
      for (const c of s.state.cars) {
        const p = s.carPose(c, now), yaw = Math.atan2(p.nose.x, p.nose.z);
        this.get('voiture').add(p.at.x, .03, p.at.z, yaw, 1, 1, 1, 0, CARS[c.look % 6]);
        const open = s.doorOpen(c) ? 1 : 0;
        c._door = this.still || c._door === undefined ? open : clamp(c._door + clamp(open - c._door, -dt * 3.2, dt * 3.2), 0, 1);
        // Les passagers descendent à droite quand la voiture regarde l'entrée, à gauche dans l'autre sens : toujours vers l'est.
        if (c._door > 0) { const e = p.nose.z >= 0 ? 1 : -1; this.get('portiere').add(p.at.x + p.nose.z * e * .75 + p.nose.x * .42, .35, p.at.z - p.nose.x * e * .75 + p.nose.z * .42, yaw - e * 1.15 * smooth(c._door), 1, 1, 1, 0, CARS[c.look % 6]); }
        for (let k = 0; k < Math.min(2, c.trees); k++) { const o = k ? .26 : c.trees > 1 ? -.26 : 0; this.get((c.net ? 'emballe' : 'sapin') + (c.kind || 0)).add(p.at.x + p.nose.z * o - p.nose.x * 1.25, 1.55, p.at.z - p.nose.x * o - p.nose.z * 1.25, yaw, 1.3, 2.3, 1.3, Math.PI / 2); }
        if (c.phase !== 'garee') this.halos.add(p.at.x + p.nose.x * 3, .06, p.at.z + p.nose.z * 3, 2.6, 1, 1, 1, 0, [1, .9, .65], .5);
      }
      const bus = s.shuttle(now);
      if (bus) { this.get('navette').add(bus.at.x, .03, bus.at.z, Math.atan2(bus.nose.x, bus.nose.z)); this.halos.add(bus.at.x + bus.nose.x * 4.6, .06, bus.at.z + bus.nose.z * 4.6, 3.4, 1, 1, 1, 0, [1, .9, .65], .5); }
    }
    sleigh(x, y, z, yaw, k, santa, pitch) {
      this.get('traineau').add(x, y, z, yaw, k, k, k, pitch || 0);
      const c = Math.cos(yaw), s = Math.sin(yaw);
      for (let r = 0; r < 3; r++) for (const o of [-.5, .5]) { const d = (4 + r * 1.9) * k; this.get('renne').add(x + s * d + c * o * k * 1.3, y - Math.tan(pitch || 0) * d + (y > .5 && !this.still ? Math.sin(this.time * 7 + r) * .08 : 0), z + c * d - s * o * k * 1.3, yaw, k, k, k, pitch || 0); }
      if (santa) this.person(x + s * 1.1 * k, y + 1.05 * k, z + c * 1.1 * k, yaw, { id: 1, pose: 'assis', t: 0, k: 1.5 * k, coat: COATS[0], pants: COATS[0], skin: SKIN[0], hair: WHITE, hat: COATS[0], beard: true });
    }
    sleighs(now, options) {
      const s = this.s, p = s.coachProgress;
      if (p > 0) { const u = 1 - smooth(p), out = s.state.coachEnd > 0; this.sleigh(-17.6 + (out ? 34 : -34) * u, .02 + 20 * Math.pow(u, .6), -9.5 + 5 * u, Math.PI / 2, .86, true, this.still ? 0 : (out ? -.3 : .3) * Math.sin(u * Math.PI)); }
      this.gift = null;
      if (options.gift) {
        // Le petit traîneau tourne au-dessus de l'entrée tant que son cadeau attend.
        const a = this.still ? -1.2 : this.time * .32, x = 1 + Math.cos(a) * 9, z = -1 + Math.sin(a) * 8.5;
        this.sleigh(x, 7.2, z, Math.atan2(-Math.sin(a) * 9, Math.cos(a) * 8.5), .62, true);
        this.gift = { x, y: 7.8, z };
      }
    }

    // Ce qui se trouve sous le doigt.
    pick(camera, px, py) {
      const s = this.s, near = (o, r) => { const q = camera.project(o.x, o.y, o.z); return Math.hypot(q[0] - px, q[1] - py) < r; };
      if (this.gift && near(this.gift, 58)) return { kind: 'traineau' };
      if (near({ x: 3.5, y: 1.2, z: -5.2 }, 26)) return { kind: 'parc' };
      let best = Infinity, found = null;
      this.site.facilities.forEach((f, i) => {
        if (!s.raised(i)) return;
        const h = f.id === 'grand-sapin' ? 13 : f.mode === 'champ' ? 2.2 : f.mode === 'patin' ? 1.4 : 3.8, inset = f.id === 'grand-sapin' ? 3.4 : 0, t = camera.hit(px, py, f.x - f.w / 2 + inset, f.x + f.w / 2 - inset, h, f.z - .6, f.z + f.d - inset);
        if (t < best) { best = t; found = { kind: 'batiment', index: i }; }
      });
      if (found) return found;
      const g = camera.ground(px, py), lot = this.lotShape();
      if (g.z < -17.4 && g.z > lot.deep - 1.5 && Math.abs(g.x) < 17.4 || Math.abs(g.x - 12) < 4 && g.z < -6.4 && g.z > -11.6) return { kind: 'parking' };
      return null;
    }
  }
  T.World = World;
})();
