// Port de ParkWorld / ParkView / ParkCamera : l'image lit la session et ne décide de rien.
(function (TF) {
  'use strict';
  const { mat, mul, Scene, modeles, PHASE: P, VAN: V, HZ, clamp, lerp } = TF;
  const { AXES, cp, versSol, depart: DEPART } = TF.cadrage, { STORE } = TF.gestes;
  const rgb = h => TF.hex(h), ease = t => 1 - (1 - t) ** 3, back = t => { const c = 1.9, u = t - 1; return 1 + (c + 1) * u * u * u + c * u * u; };
  const EMAUX = [0xFAF8F3, 0xFAF8F3, 0xFAF8F3, 0xBDEBD9, 0xF9C9D8, 0xBFDDF9, 0xFBEBA6].map(rgb), SIEGES = [0xC58A4E, 0x3B7DD8, 0xF07A9A, 0xFAF8F3, 0x2FB08A, 0x8662E8, 0xF2A93B].map(rgb), MOTIFS = [0x2F86F0, 0xE5484D, 0x13A39A, 0x8662E8, 0xFF8A30].map(rgb);
  const PEAUX = [0xF6CFAE, 0xE3AC82, 0xB97C56, 0x8A5A3C, 0xF2C09A].map(rgb), CAMIONS = [0x2F86F0, 0xFF8A30, 0x18AD74, 0xE5484D, 0x13A39A, 0xF2B233].map(rgb);
  const TENUES = { moulage: 0xFF8A30, emaillage: 0x13A39A, four: 0xCB6B4C, chasse: 0x2F86F0, decor: 0xF58FB4, jets: 0x8662E8, dorure: 0xF2B233, royal: 0xC22A4A, essai: 0x35B26B, papier: 0xE9DFC8, abattants: 0x8662E8, emballage: 0xE5484D, expedition: 0x13A39A };
  const VERTS = [0x5FA944, 0x6FB84B, 0x4F9A45, 0x82C255, 0x5CA85A].map(rgb), FLEURS = [0xF58FB4, 0xFFFFFF, 0xFFCE52, 0xB79BF2].map(rgb);
  const TONS = [[0.955, 0.912, 0.835], [0.862, 0.925, 0.932], [0.925, 0.885, 0.955]], SOLS = [[0.985, 0.945, 0.872], [0.905, 0.955, 0.962], [0.958, 0.925, 0.982]];
  const YARD = [-1, -8.3, 20.5, 6.6];
  const dist = (x, z, r, k = 1) => { const a = Math.abs(x - r[0]) - r[2] + k, b = Math.abs(z - r[1]) - r[3] + k; return Math.hypot(Math.max(a, 0), Math.max(b, 0)) + Math.min(Math.max(a, b), 0) - k; };
  const route = (x, z) => { x = Math.abs(x); return (x < 34 ? Math.abs(z + 18) : z > -42 ? Math.abs(Math.hypot(x - 34, z + 42) - 24) : Math.abs(x - 58)) - 3.35; };

  class Monde {
    constructor(canvas, dessus) {
      this.canvas = canvas; this.dessus = dessus; this.g = dessus.getContext('2d'); this.scene = new Scene(canvas);
      this.cam = { x: DEPART[0], z: DEPART[1], ppm: 18, tx: DEPART[0], tz: DEPART[1], tp: 18 }; this.obstacles = []; this.moved = false; this.t = 0; this.poussieres = []; this.particules = true; this.selected = -1; this.suivi = 0;
      this.monter();
      canvas.addEventListener('webglcontextlost', e => { e.preventDefault(); this.perdu = true; });
      canvas.addEventListener('webglcontextrestored', () => { this.scene = new Scene(canvas); this.monter(); if (this.s) this.lier(this.s); this.perdu = false; });
    }
    monter() {
      const S = this.scene, D = modeles, table = o => Object.fromEntries(Object.entries(o).map(([k, f]) => [k, S.mesh(D.make(f))]));
      this.p = table(D.pieces); this.h = table(D.gens); this.d = table(D.decor); this.camion = S.mesh(D.make(D.camion)); this.fourgon = S.mesh(D.make(D.fourgon));
      this.belts = [0, 1, 2].map(e => S.mesh(D.tapis(e))); this.ateliers = []; this.semer();
      for (const k of ['latte', 'goutte', 'eclat']) this.d[k].shadow = false;
      for (const k of ['decor', 'jets', 'dorure', 'essai', 'papier', 'colis']) this.p[k].shadow = false;     // détails collés à la cuvette : leur ombre ne se voit pas
    }
    semer() {
      let s = 77; const r = () => (s = s * 16807 % 2147483647) / 2147483647;
      this.nature = [];
      for (let z = -64; z < 104; z += 2.7) for (let x = -80; x < 92; x += 2.7) {
        const px = x + (r() - 0.5) * 2.2, pz = z + (r() - 0.5) * 2.2, a = r(), b = r(), c = r();
        const kind = TF.gestes.plante(px, pz, a, b);
        if (!kind || route(px, pz) < (kind[0] === 'a' ? 1.9 : 1) || dist(px, pz, YARD, 1.2) < 1.8) continue;
        this.nature.push({ kind, x: px, z: pz, s: (kind[0] === 'a' ? 0.85 : 0.75) + c * 0.55, ry: b * 6.3, c: kind === 'fleur' ? FLEURS[c * 4 | 0] : kind === 'rocher' ? [1, 1, 1] : VERTS[c * 5 | 0], k: 0, on: false });
      }
    }

    // ------------------------------------------------------------------ liaison à une partie
    lier(session) {
      this.s = session; this.pos = new Map(); this.vans = new Map(); this.port = []; this.sols = new Map(); this.sauts = []; this.poussieres = []; this.suivi = 0; this.neuf = true; this.visite = new TF.gestes.Visite(session.state.wallet.offer === 'prime');
      for (const m of this.ateliers) if (m) this.scene.free(m.mesh);
      this.ateliers = []; this.capture(); this.capture();
      session.on(this.oreille = this.oreille || ((kind, d) => this.evenement(kind, d)));
    }
    evenement(kind, d) {
      if (kind === 'opened') { if (d.parking) return; const c = this.centre(d.index, 5); this.sauts[d.index] = this.t; this.gerbe(c.x, 1.5, c.z, 26); }
      if (kind === 'sale' && this.particules) { const v = this.s.vanPose(d.van); this.semerPoussiere({ mesh: 'piece', x: v.x + (Math.random() - 0.5), y: 2.7, z: v.z + 1.5, vy: 3.1, g: 5.2, vie: 1.05, s: 0.85, tourne: 7 }); }
    }
    semerPoussiere(o) { if (this.poussieres.length < 420) this.poussieres.push(Object.assign({ vx: 0, vy: 0, vz: 0, g: 0, age: 0, vie: 1, s: 0.3, c: [1, 1, 1], gonfle: 0, tourne: 0 }, o)); }
    gerbe(x, y, z, n) { if (this.particules) for (let k = 0; k < n; k++) { const a = Math.random() * 6.28, v = 2 + Math.random() * 3.6; this.semerPoussiere({ mesh: 'eclat', x, y, z, vx: Math.cos(a) * v, vz: Math.sin(a) * v, vy: 4 + Math.random() * 4, g: 10, vie: 0.8 + Math.random() * 0.6, s: 0.16 + Math.random() * 0.14, c: [[1, 0.82, 0.3], [0.45, 0.9, 0.85], [1, 0.55, 0.7], [1, 1, 1]][k % 4] }); } }

    // Après chaque pas : la position d'avant et celle d'après, l'écran glisse entre les deux.
    capture() {
      const s = this.s, vu = this.pos, t = s.tick;
      for (const it of s.state.items) {
        const w = s.where(it), o = vu.get(it.id);
        if (!o) vu.set(it.id, { a: w, b: w, t, it }); else { o.a = Math.hypot(w.x - o.b.x, w.z - o.b.z) > 2 ? w : o.b; o.b = w; o.t = t; o.it = it; }
      }
      for (const [k, o] of vu) if (o.t !== t) vu.delete(k);
      for (const v of s.state.vans) { const w = s.vanPose(v), o = this.vans.get(v.id); if (!o) this.vans.set(v.id, { a: w, b: w, t, v }); else { o.a = o.b; o.b = w; o.t = t; o.v = v; } }
      for (const [k, o] of this.vans) if (o.t !== t) this.vans.delete(k);
      s.state.carriers.forEach((_, k) => { const w = s.carrier(k), o = this.port[k]; if (!o) this.port[k] = { a: w, b: w }; else { o.a = Math.hypot(w.x - o.b.x, w.z - o.b.z) > 1.5 ? w : o.b; o.b = w; } });
    }

    // ------------------------------------------------------------------ écran ↔ sol
    taille(w, h, dpr) {
      this.w = w; this.H = h; this.dpr = dpr;
      for (const c of [this.canvas, this.dessus]) { c.width = Math.round(w * dpr); c.height = Math.round(h * dpr); }
      const base = TF.cadrage.base(w, h); if (!this.base) this.cam.ppm = this.cam.tp = base; else if (this.base !== base) this.cam.tp = this.cam.ppm *= base / this.base; this.base = base;
    }
    ecran(x, y, z) {
      const c = this.cam, dx = x - c.x, dz = z - c.z;
      return { x: this.w / 2 + (dx * AXES.r[0] + dz * AXES.r[2]) * c.ppm, y: this.H / 2 - (dx * AXES.u[0] + y * AXES.u[1] + dz * AXES.u[2]) * c.ppm };
    }
    versSol(a, b) { return versSol(a, b); }
    sol(px, py, y = 0) { const c = this.cam, [x, z] = this.versSol((px - this.w / 2) / c.ppm, (this.H / 2 - py) / c.ppm - y * cp); return { x: c.x + x, z: c.z + z }; }
    centre(i, w = 5) { const q = this.s.frames[i].world(0, i === this.s.gate ? 6 : w); return { x: q[0], z: q[1] }; }
    toucher(px, py) {
      const s = this.s;
      for (const y of [3.6, 2.6, 1.7, 0.9, 0]) {
        const q = this.sol(px, py, y);
        for (let i = 0; i < s.frames.length; i++) {
          const f = s.state.facilities[i], fr = s.frames[i]; if (!f.level && !f.finishAt) continue;
          const dx = q.x - fr.x, dz = q.z - fr.z, u = dx * fr.f[0] + dz * fr.f[1], w = dx * fr.o[0] + dz * fr.o[1], spec = s.site.facilities[i], loin = spec.star && spec.lane === 'B' ? 14.8 : 12.4;
          if (Math.abs(u) > 4.7 || w > loin || w < (i === s.gate ? 0.5 : 0.9)) continue;
          if (y > 2 && !(spec.hidden ? Math.hypot(u, w - 4.7) < 1.9 || w > 8.8 : w > 8.9)) continue;
          return { kind: 'atelier', index: i };
        }
        if (y === 0 && Math.abs(q.x - TF.yard.guest) < 1.9 && Math.abs(q.z + 4.6) < 3.6 && s.state.wallet.offer === 'prime') return { kind: 'prime' };
        if (y === 0 && dist(q.x, q.z, YARD) < 0) return { kind: 'quai' };
      }
      return null;
    }
    bornes() { const z = this.s.state.zones; return { x0: -13, x1: z > 2 ? 36 : 13, z0: -12, z1: [31, 53, 58][z - 1] }; }
    glisser(dx, dy) { const [x, z] = this.versSol(-dx / this.cam.ppm, dy / this.cam.ppm), b = this.bornes(), c = this.cam; c.x = c.tx = clamp(c.x + x, b.x0, b.x1); c.z = c.tz = clamp(c.z + z, b.z0, b.z1); this.moved = true; this.suivi = 0; }
    zoomer(k, px = this.w / 2, py = this.H / 2) {
      const a = this.sol(px, py), c = this.cam; c.ppm = c.tp = clamp(c.ppm * k, this.base * 0.42, this.base * 2.6);
      const q = this.sol(px, py), b = this.bornes(); c.x = c.tx = clamp(c.x + a.x - q.x, b.x0, b.x1); c.z = c.tz = clamp(c.z + a.z - q.z, b.z0, b.z1); this.moved = true;
    }
    viser(x, z, py = this.H / 2, ppm = this.cam.tp) { const [ox, oz] = this.versSol(0, (this.H / 2 - py) / ppm); this.cam.tx = x - ox; this.cam.tz = z - oz; this.cam.tp = ppm; }
    cadrer(k, haut) {   // k : l'atelier, ou -1 pour le quai
      const s = this.s, f = s.state.facilities[k], fr = s.frames[k], b = k < 0 ? TF.cadrage.quai(s.dock().bays) : TF.cadrage.atelier(s.site.facilities[k], fr, f.level, f.finishAt > 0), q = TF.cadrage.cadrer(b, k < 0 ? 0 : fr.x, k < 0 ? 0 : fr.z, haut, this.w, this.H, this.base);
      this.cam.tx = q.x; this.cam.tz = q.z; this.cam.tp = q.ppm;
    }
    recentrer() { this.viser(...DEPART, this.H / 2, this.base); this.moved = false; this.suivi = 0; }

    // ------------------------------------------------------------------ sol, travaux, végétation
    surfaces() {
      const s = this.s, out = [], Z = s.state.zones, add = (key, x0, z0, x1, z1, c, a = 0) => out.push({ key, r: [(x0 + x1) / 2, (z0 + z1) / 2, (x1 - x0) / 2, (z1 - z0) / 2], c, a });
      add('allee0', -4.9, 2.4, 4.9, 33.4, TONS[0]); if (Z > 1) add('allee1', -4.9, 32, 4.9, 54.9, TONS[1]); if (Z > 2) add('allee2', 3.5, 50.1, 38.4, 61.4, TONS[2]);
      add('quai', -10.6, -1.7, 14, 3.4, TONS[0]);
      s.state.facilities.forEach((f, i) => {
        if (!f.level && !f.finishAt) return;
        const fr = s.frames[i], spec = s.site.facilities[i], loin = spec.lane === 'B' ? 14.9 : i === s.gate ? 12.8 : 11.6, a = fr.world(i === s.gate ? -6.2 : -4.9, 0.9), b = fr.world(4.9, loin);
        add(spec.id, Math.min(a[0], b[0]), Math.min(a[1], b[1]), Math.max(a[0], b[0]), Math.max(a[1], b[1]), this.selected === i ? [1, 0.93, 0.70] : SOLS[spec.zone], 1);
      });
      return out;
    }
    poserSol(dt) {
      const l = this.surfaces(), S = this.scene; let n = 0, change = this.neuf;
      const cles = l.map(o => o.key).join();
      if (cles !== this.cles) { this.cles = cles; change = true; }
      for (const o of l) {
        let g = this.sols.get(o.key); if (!g) { g = { k: this.neuf ? 1 : 0 }; this.sols.set(o.key, g); }
        g.k = Math.min(1, g.k + dt / 0.75); const k = ease(g.k);
        if (n < TF.RECTS) { S.rects.set([o.r[0], o.r[1], o.r[2] * k, o.r[3] * k], n * 4); S.tones.set([...o.c, o.a], n * 4); n++; }
      }
      for (const k of [...this.sols.keys()]) if (!l.some(o => o.key === k)) this.sols.delete(k);
      if (change) for (const a of this.nature) { a.on = !l.some(o => dist(a.x, a.z, o.r) < (a.kind[0] === 'a' ? 1.7 : 0.9)); if (this.neuf) a.k = a.on ? 1 : 0; }
      this.neuf = false;
      const p = TF.yard, bays = this.s.dock().bays;
      return { count: n, yard: YARD, bays: [...p.bays.map((x, k) => k < bays ? x : -99), this.visite.etat ? p.guest : -99] };
    }

    // ------------------------------------------------------------------ une image
    image(dt, alpha) {
      if (this.perdu || !this.s) return;
      const s = this.s, S = this.scene, c = this.cam, st = s.state, calme = st.reducedMotion;
      this.t += dt; this.alpha = alpha; const t = this.t, tick = s.tick + alpha;
      if (this.suivi) { const o = this.pos.get(this.suivi); if (o) this.viser(lerp(o.a.x, o.b.x, alpha), lerp(o.a.z, o.b.z, alpha), this.H * 0.45, this.base * 1.7); else { this.suivi = 0; this.finSuivi && this.finSuivi(); } }
      const k = calme ? 1 : 1 - Math.exp(-dt * 7); c.x += (c.tx - c.x) * k; c.z += (c.tz - c.z) * k; c.ppm += (c.tp - c.ppm) * k;
      const floor = this.poserSol(dt), hw = this.w / 2 / c.ppm, hh = this.H / 2 / c.ppm;
      const vu = (x, z, m = 3) => { const dx = x - c.x, dz = z - c.z; return Math.abs(dx * AXES.r[0] + dz * AXES.r[2]) < hw + m && Math.abs(dx * AXES.u[0] + dz * AXES.u[2]) < hh + m * 1.6; };
      const D = this.d;

      for (const a of this.nature) {
        a.k += clamp((a.on ? 1 : 0) - a.k, -dt * 3, dt * 1.5); if (a.k <= 0.01 || !vu(a.x, a.z, 4)) continue;
        S.add(D[a.kind], mat(a.x, 0, a.z, a.ry, a.s * a.k, calme ? 0 : Math.sin(t * 1.1 + a.x) * 0.012), ...a.c);
      }
      const v = st.zones - 1; S.add(this.belts[v], mat(0, 0, 0)); if (v && s.belt.some(i => i.epoch < v)) S.add(this.belts[v - 1], mat(0, -0.004, 0));
      { const l = TF.belts[v], pas = 0.8; for (let d = (tick / HZ * s.site.beltSpeed) % pas; d < l.length; d += pas) { const q = l.at(d); if (vu(q.x, q.z, 1)) S.add(D.latte, mat(q.x, 0.505, q.z, Math.atan2(q.dx, q.dz))); } }
      S.add(D.fontaine, mat(0, 0, 12.2)); S.add(D['accueil' + st.zones], mat(0, 0, 26.6)); for (const z of [6.2, 18.4]) S.add(D.bac, mat(0, 0, z));
      if (v > 0) for (const z of [35.8, 41.6, 47.4]) S.add(D.bac, mat(0, 0, z)); if (v > 1) for (const x of [8.5, 17, 25.5, 33]) S.add(D.bac, mat(x, 0, 55.75));
      for (const [x, z] of [[1.3, 21.4], [1.3, 9], ...(v > 0 ? [[-1.3, 38.7], [1.3, 44.5]] : []), ...(v > 1 ? [[12.7, 55.7], [29, 55.7]] : [])]) S.add(D.lampe, mat(x, 0, z));
      for (let b = 0; b < s.dock().bays; b++) S.add(D.quai, mat(TF.yard.bays[b], 0, -1.25));
      if (this.particules && !calme && Math.random() < dt * 26) { const a = Math.random() * 6.28; this.semerPoussiere({ mesh: 'goutte', x: 0, y: 1.75, z: 12.1, vx: Math.cos(a) * 1.5, vz: Math.sin(a) * 1.5, vy: 2.9, g: 9, vie: 0.8, s: 0.17 }); }

      this.dessinerAteliers(dt, tick, vu, calme); this.dessinerPieces(tick, vu, calme); this.dessinerCamions(alpha, vu); this.promeneurs(t, v); this.plombier(dt, t, calme);
      for (let i = this.poussieres.length - 1; i >= 0; i--) {
        const p = this.poussieres[i]; p.age += dt; if (p.age >= p.vie) { this.poussieres.splice(i, 1); continue; }
        p.vy -= p.g * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt; if (p.y < 0.05 && p.g) { p.y = 0.05; p.vy *= -0.3; }
        const q = p.age / p.vie, e = p.gonfle ? (0.5 + q * p.gonfle) * (1 - q * q) : Math.min(1, (1 - q) * 2.4); S.add(D[p.mesh], mat(p.x, p.y, p.z, p.tourne * p.age, p.s * e), ...p.c);
      }
      S.render({ ...AXES, x: c.x, z: c.z, w: hw, h: hh }, floor, t, true);
      this.superposer(tick);
    }

    dessinerAteliers(dt, tick, vu, calme) {
      const s = this.s, S = this.scene, t = this.t;
      s.state.facilities.forEach((f, i) => {
        const spec = s.site.facilities[i], fr = s.frames[i], ry = Math.atan2(fr.o[0], fr.o[1]), c = this.centre(i, 6), voir = vu(c.x, c.z, 9);
        if (f.level) {
          let m = this.ateliers[i];
          if (!m || m.n !== f.level) { if (m) S.free(m.mesh); m = this.ateliers[i] = { n: f.level, mesh: S.mesh(modeles.atelier(spec, f.level)) }; }
          const a = this.sauts[i] === undefined ? 1 : clamp((t - this.sauts[i]) / 0.55, 0, 1), k = calme ? 1 : 0.82 + 0.18 * back(a);
          if (voir) S.add(m.mesh, mat(fr.x, 0, fr.z, ry, 1, 0, 0, k, 1), 1, 1, 1, this.selected === i ? 0.05 + 0.04 * Math.sin(t * 5) : 0);
        }
        if (f.finishAt && voir) {
          const q = fr.world(0, f.level ? 10 : 5), g = f.level ? 1 : 1.35; S.add(this.d.echafaud, mat(q[0], 0, q[1], ry, g));
          for (const [k, e] of [[0, -1.1], [1, 1.1]]) { const p = fr.world(e, (f.level ? 8 : 2.6)); this.personne(p[0], p[1], Math.atan2(q[0] - p[0], q[1] - p[1]), rgb(0xFF8A30), rgb(0xFFCE52), k, 'marteau', t); }
          if (this.particules && Math.random() < dt * 9) this.semerPoussiere({ mesh: 'boule', x: q[0] + (Math.random() - 0.5) * 4, y: 0.4, z: q[1] + (Math.random() - 0.5) * 3, vy: 0.9, vie: 0.9, s: 0.7, gonfle: 1, c: [0.93, 0.89, 0.81] });
        }
        if (!f.level || !voir) return;
        const tenue = rgb(TENUES[spec.id]), casque = rgb(0xFFCE52);
        if (i === s.gate) { this.manutention(tenue, casque, t); return; }
        if (spec.hidden) {
          const actif = f.runUntil > 0; for (const e of [-1, 1]) { const p = fr.world(e * 1.5, 1.75); this.personne(p[0], p[1], ry, tenue, casque, i + e + 1, TF.gestes.metier(spec, actif), t); }
          if (actif && this.particules && Math.random() < dt * 9) { const q = fr.world(0, 4.7); this.semerPoussiere({ mesh: 'boule', x: q[0] + (Math.random() - 0.5) * 0.5, y: 3.6 + f.level * 0.62, z: q[1], vy: 1.5, vx: 0.45, vie: 2.4, s: 1.05, gonfle: 1.1, c: [0.95, 0.94, 0.93] }); }
          return;
        }
        const large = spec.lane === 'L' || spec.lane === 'R';
        for (let k = 0; k < s.slots(i); k++) {
          const g = TF.GRID[k], p = large ? fr.world(g[0], g[1] + 1.2) : fr.world(g[0] + Math.sign(g[0]) * 1.22, g[1]), q = fr.world(g[0], g[1]), it = s.slotsOf[i][k], actif = it && it.phase === P.WORK;
          this.personne(p[0], p[1], Math.atan2(q[0] - p[0], q[1] - p[1]) * 0.8 + Math.PI * 0.2 * Math.sign(q[0] - p[0] || 1), tenue, casque, i * 7 + k, TF.gestes.metier(spec, actif), t);
          if (spec.id === 'essai') { const q = fr.world(g[0] + STORE.avant, g[1]), e = TF.gestes.store(it, tick, calme); S.add(this.d.store, mat(q[0], STORE.haut, q[1], ry, 1, 0, 0, 0.12 + (STORE.haut - STORE.bas - 0.12) * e, 1)); }
          if (actif && this.particules) {
            const n = { essai: 14, dorure: 5, jets: 7, emaillage: 5, royal: 3 }[spec.id] || 0;
            if (n && Math.random() < dt * n) { const eau = spec.id === 'essai' || spec.id === 'jets', a = Math.random() * 6.28; this.semerPoussiere({ mesh: eau ? 'goutte' : 'eclat', x: q[0], y: 1.35, z: q[1] - 0.1, vx: Math.cos(a) * 0.9, vz: Math.sin(a) * 0.9, vy: eau ? 3.2 : 1.8, g: 7, vie: 0.7, s: eau ? 0.15 : 0.12, c: spec.id === 'emaillage' ? [0.6, 0.93, 0.95] : [1, 0.84, 0.36] }); }
          }
        }
      });
    }

    dessinerPieces(tick, vu, calme) {
      const s = this.s, bit = this.bits || (this.bits = Object.fromEntries(s.site.facilities.map((f, i) => [f.id, 1 << i])));
      for (const o of this.pos.values()) {
        const { a, b, it } = o; if (b.hidden || !vu(b.x, b.z, 2)) continue;
        let ry = 0, y = lerp(a.y, b.y, this.alpha), g = lerp(a.grow, b.grow, this.alpha);
        if (it.phase === P.WORK && !calme) {
          const q = clamp((tick - it.since) / (it.until - it.since), 0, 1), id = s.site.facilities[it.at].id, e = q * q * (3 - 2 * q);
          if (id === 'moulage') ry = -e * Math.PI * 6; else if (id === 'decor' || id === 'dorure') ry = e * Math.PI * 2; else y += Math.abs(Math.sin(q * Math.PI * 6)) * 0.03;
        }
        this.cuvette(it, bit, lerp(a.x, b.x, this.alpha), y, lerp(a.z, b.z, this.alpha), ry, g, it.id === this.suivi ? 0.12 + 0.1 * Math.sin(this.t * 6) : 0);
      }
    }
    cuvette(it, bit, x, y, z, ry, g, flash) {
      const S = this.scene, p = this.p, m = it.mask, cuit = m & bit.four, email = m & bit.emaillage, large = 1.07 * (g < 1 ? 0.55 + 0.45 * g : 1);
      if (m & bit.emballage) y += 0.2;
      const M = mat(x, y, z, ry, large, 0, 0, 1.07 * g, large), corps = cuit ? email ? EMAUX[it.look % 7] : [0.95, 0.83, 0.71] : email ? [0.80, 0.88, 0.90] : [0.80, 0.58, 0.43];
      S.add(cuit ? p.bol : p.argile, M, ...corps, flash);
      if (m & bit.chasse) S.add(p.reservoir, M, ...(cuit ? corps : [0.97, 0.96, 0.93]), flash);
      if (m & bit.decor) S.add(p.decor, M, ...MOTIFS[it.look % 5]);
      if (m & bit.jets) S.add(p.jets, M); if (m & bit.dorure) S.add(p.dorure, M); if (m & bit.papier) S.add(p.papier, M);
      if (m & bit.abattants) S.add(p.abattant, M, ...SIEGES[(it.look >> 3) % 7]); if (m & bit.royal) S.add(p.royal, M);
      if (m & bit.essai && m & bit.chasse) S.add(p.essai, M); if (m & bit.emballage) S.add(p.colis, M);
    }

    personne(x, z, ry, tenue, casque, n, geste, t) {
      const S = this.scene, h = this.h, p = TF.gestes.pose(geste, n, t, this.s.state.reducedMotion), B = mat(x, 0.02 + p.bob, z, ry + p.tourne, 1), H = mul(B, mat(0, 0.45, 0, 0, 1, p.penche)), at = (m, b, a, ...c) => S.add(m, mul(b, a), ...c);
      at(h.jambe, B, mat(-0.13, 0.45, 0, 0, 1, p.pas)); at(h.jambe, B, mat(0.13, 0.45, 0, 0, 1, -p.pas)); at(h.corps, H, mat(0, -0.45, 0), ...tenue);
      at(h.bras, H, mat(-0.33, 0.45, 0, 0, 1, p.g[0], p.g[1]), ...tenue); at(h.bras, H, mat(0.33, 0.45, 0, 0, 1, p.d[0], p.d[1]), ...tenue);
      const T = mat(0, 0.74, 0.01, p.tete, 1); at(h.tete, H, T, ...PEAUX[n * 3 % 5]); at(h.casque, H, T, ...casque);
    }
    manutention(tenue, casque, t) {
      for (let k = 0; k < this.s.slots(this.s.gate); k++) {
        const o = this.port[k]; if (!o) continue;
        const { a, b } = o, x = lerp(a.x, b.x, this.alpha), z = lerp(a.z, b.z, this.alpha), ry = b.busy ? Math.atan2(b.dx, b.dz) : Math.PI, d = b.loaded ? 0.55 : 0;
        this.personne(x - Math.sin(ry) * d, z - Math.cos(ry) * d, ry, tenue, casque, k + 40, b.loaded ? 'porte' : b.busy ? 'marche' : 'repos', t);
      }
    }
    promeneurs(t, v) {   // contrôleurs de ligne, dans l'allée centrale
      if (this.s.state.reducedMotion) return;
      const l = [[-1.35, 5, 22.8, 0], [1.75, 15.5, 22.8, 9]]; if (v) l.push([-1.5, 33.5, 50, 4], [1.6, 33.5, 50, 15]);
      for (const [x, z0, z1, d] of l) { const L = (z1 - z0) * 2, q = (t * 1.15 + d * 3) % L, va = q < L / 2; this.personne(x + (va ? 0 : 0.42), va ? z0 + q : z1 - (q - L / 2), va ? 0 : Math.PI, rgb(0xF6F4EE), rgb(0x2F86F0), d, 'marche', t); }
    }
    plombier(dt, t, calme) {   // il arrive par la route, se gare, salue, et repart par la route
      const o = [...this.vans.values()].map(v => v.b); this.visite.avancer(Math.min(dt, 0.1), this.s.state.wallet.offer === 'prime', (x, z) => o.every(q => Math.hypot(q.x - x, q.z - z) > 4)); const q = this.visite.pose(); if (!q) return;
      const la = this.visite.etat === 'la'; this.scene.add(this.fourgon, mat(q.x, la && !calme ? Math.abs(Math.sin(t * 3)) * 0.05 : 0, q.z, Math.atan2(q.dx, q.dz))); if (la && this.visite.depuis > 0.5) this.personne(q.x + 1.6, q.z - 1.2, Math.PI, rgb(0x13A39A), rgb(0xFFCE52), 4, 'salut', t);
    }
    dessinerCamions(alpha, vu) {
      for (const { a, b, v } of this.vans.values()) {
        const x = lerp(a.x, b.x, alpha), z = lerp(a.z, b.z, alpha); if (!vu(x, z, 5)) continue;
        const quai = v.phase === V.DOCK || v.phase === V.READY, c = v.kind ? rgb(0x8662E8) : CAMIONS[v.look % 6];
        this.scene.add(this.camion, mat(x, quai ? Math.sin(this.t * 14) * 0.008 : 0, z, Math.atan2(lerp(a.dx, b.dx, alpha), lerp(a.dz, b.dz, alpha))), ...c);
      }
    }

    // Cadrans de cycle, bulles : port de ServiceDial.
    superposer(tick) {
      const g = this.g, s = this.s; g.setTransform(this.dpr, 0, 0, this.dpr, 0, 0); g.clearRect(0, 0, this.w, this.H);
      const l = [], cadran = (x, y, part, r) => l.push({ x, y, part, r }), peindre = ({ x, y, part, r }) => {
        g.save(); g.shadowColor = 'rgba(20,30,60,.35)'; g.shadowBlur = 6; g.shadowOffsetY = 2; g.fillStyle = '#fff9ec'; g.beginPath(); g.arc(x, y, r, 0, 7); g.fill(); g.restore();
        g.fillStyle = '#17354a'; g.beginPath(); g.arc(x, y, r - 3, 0, 7); g.fill(); g.fillStyle = '#ffce52'; g.beginPath(); g.moveTo(x, y); g.arc(x, y, r - 3, -Math.PI / 2, -Math.PI / 2 + part * Math.PI * 2); g.fill(); g.fillStyle = '#fff9ec'; g.beginPath(); g.arc(x, y, r * 0.24, 0, 7); g.fill();
      };
      const k = clamp(this.cam.ppm / this.base, 0.65, 1.25);
      s.state.facilities.forEach((f, i) => {
        const spec = s.site.facilities[i]; if (!f.finishAt && !f.runUntil) return;
        const au = ([u, y, w]) => { const q = s.frames[i].world(u, w); return this.ecran(q[0], y, q[1]); }, e = au(TF.cadrage.chantier(spec, f.level));
        if (f.finishAt) cadran(e.x, e.y, s.buildProgress(i), 17 * k); if (f.runUntil && !(f.finishAt && !f.level)) { const d = au(TF.cadrage.cycle(spec, f.level)), T = TF.ticks(s.seconds(i, f.level, f.speed)); cadran(d.x, d.y, clamp(1 - (f.runUntil - tick) / T, 0, 1), 14 * k); }
      });
      if (s.state.parkingAt) { const b = Math.min(5, s.dock().bays), e = this.ecran(TF.yard.bays[b], 1.4, -4.4); cadran(e.x, e.y, s.parkingProgress(), 17 * k); }
      TF.cadrage.placer(l, this.w, this.H, this.obstacles).forEach(peindre);
      for (const o of this.pos.values()) {
        const d = tick - o.it.frown; if (d < 0 || d > 45 || o.b.hidden) continue;
        const e = this.ecran(o.b.x, 2.15, o.b.z), r = 10 * k * Math.min(1, d / 5); g.globalAlpha = Math.min(1, (45 - d) / 12); g.fillStyle = '#fff9ec'; g.beginPath(); g.arc(e.x, e.y, r, 0, 7); g.fill(); g.beginPath(); g.moveTo(e.x - r * 0.35, e.y + r * 0.8); g.lineTo(e.x, e.y + r * 1.5); g.lineTo(e.x + r * 0.35, e.y + r * 0.8); g.fill();
        g.strokeStyle = g.fillStyle = '#c4552f'; g.lineWidth = r * 0.17; g.lineCap = 'round'; for (const q of [-1, 1]) { g.beginPath(); g.arc(e.x + q * r * 0.35, e.y - r * 0.18, r * 0.12, 0, 7); g.fill(); } g.beginPath(); g.arc(e.x, e.y + r * 0.62, r * 0.36, Math.PI * 1.2, Math.PI * 1.8); g.stroke(); g.globalAlpha = 1;
      }
    }
  }
  TF.Monde = Monde;
})(globalThis.TF = globalThis.TF || {});
