// L'image suit la simulation : rien ici ne décide de l'argent ni du trajet des objets.
(function (g) {
  const O = g.O, M = O.M, S = O.SITE, HZ = O.HZ, P = Math.PI;
  const clamp = (v, a = 0, b = 1) => Math.max(a, Math.min(b, v)), mix = (a, b, t) => a + (b - a) * t, ease = t => { t = clamp(t); return t * t * (3 - 2 * t); };
  const out3 = t => 1 - (1 - clamp(t)) ** 3, mix3 = (a, b, t) => [mix(a[0], b[0], t), mix(a[1], b[1], t), mix(a[2], b[2], t)];
  const rnd = n => { const x = Math.sin(n * 127.1 + 311.7) * 43758.5453; return x - Math.floor(x); };
  const tint = S.lines.map(l => O.rgb(l.color).map(v => Math.pow(v, .8)));
  const zs = n => n === 1 ? [0] : n === 2 ? [-1.1, 1.1] : [-1.75, 0, 1.75];
  const tray = k => [-2.16 + (k % 2 ? .22 : -.22), .4, .78 + (k >> 1) * .45];

  const DECOR = [
    // [modèle, x, y, z, angle, module]
    ['garden', -6.55, 0, 7.2, 0, 0], ['tank', -6.7, 0, 11.3, 0, 0], ['pins', -6.55, 0, 14.4, 0, 0], ['crate', -6.7, 0, 18.3, .2, 0], ['pile', -6.55, 0, 19.35, -.1, 0], ['crate', -6.75, 0, 20.3, .05, 0], ['tank', -6.7, 0, 22, 0, 0],
    ['potager', 6, 0, 5.4, 0, 0], ['pile', 6.1, 0, 8.9, .1, 0], ['silo', 6.1, 0, 11.6, 0, 0], ['tank', 6.1, 0, 13, 0, 0], ['lamp', 4.5, 0, 7.6, P / 2, 0], ['lamp', -4.75, 0, 12.6, P / 2, 0], ['lamp', 4.5, 0, 13.6, P / 2, 0], ['lamp', -4.75, 0, 5.2, P / 2, 0],
    ['dome', 0, 0, 21.4, 0, 0], ['crate', 1.9, 0, .2, .3, 0], ['crate', 1.6, 0, 1.4, -.1, 0], ['crate', 1.75, .74, .6, .5, 0], ['wing', -7.7, .1, 13, 0, 0], ['wing', 7.1, .1, 9, P, 0],
    ['garden', 10, 0, 28.2, P / 2, 1], ['tank', 14.2, 0, 28.3, 0, 1], ['pins', 18, 0, 28.2, P / 2, 1], ['pile', 9.4, 0, 16.7, .2, 1], ['crate', 10.5, 0, 16.6, -.1, 1], ['potager', 15, 0, 16.9, P / 2, 1], ['silo', 21.2, 0, 23.6, 0, 1], ['tank', 22.7, 0, 22.2, 0, 1], ['lamp', 12.5, 0, 17.4, 0, 1], ['lamp', 12.5, 0, 27.5, 0, 1], ['wing', 20.4, .1, 15.5, -P / 2, 1],
    ['dome', 30.5, 0, 24.8, 0, 2], ['garden', 36.3, 0, 24, 0, 2], ['silo', 36.4, 0, 28.4, 0, 2], ['potager', 36.3, 0, 35.8, 0, 2], ['crate', 36.2, 0, 40.4, .2, 2], ['pile', 24.6, 0, 33, .1, 2], ['pins', 24.7, 0, 37.4, 0, 2], ['lamp', 24.7, 0, 35.2, P / 2, 2], ['lamp', 36.6, 0, 32.4, P / 2, 2], ['wing', 37.7, .1, 32, P, 2], ['wing', 23.3, .1, 41, 0, 2],
    ['dome', 28.4, 0, 53.6, 0, 3], ['pins', 14, 0, 59.2, P / 2, 3], ['silo', 18.4, 0, 59.3, 0, 3], ['garden', 23, 0, 59.2, P / 2, 3], ['tank', 10.6, 0, 53.4, 0, 3], ['potager', 14, 0, 47.9, P / 2, 3], ['pile', 19.4, 0, 47.7, .2, 3], ['lamp', 16.8, 0, 48.6, 0, 3], ['lamp', 27.5, 0, 59.2, 0, 3], ['wing', 2.5, .1, 55, 0, 3], ['wing', 38.9, .1, 54, P, 3],
  ];
  // Autour de la station, sous le pont : groupes denses aux bords effilés, trouées, grands repères au loin. [modèle, x, y, z, angle, taille, bascule]
  const SPACE = [
    ['rock:0', -25, -14, 27, .3, 3.4, .1], ['rock:1', -20.4, -15, 31.5, 1.4, 2.2, .3], ['rock:2', -21, -13.4, 24, 2.2, 1.7, 0], ['rock:1', -29.5, -16, 33, .8, 2.6, .2], ['rock:0', -16.8, -14, 27.8, 2.9, 1, .4], ['rock:0', -26, -14, 20.6, 4, 1.2, 0], ['rock:1', -31, -15, 23.5, 5, 1.4, .3], ['rock:2', -24.5, -16, 37.5, 1, 1.3, .2], ['rock:0', -18, -15, 37.6, .5, .7, 0], ['rock:1', -14.6, -14, 32, 2, .55, .2],
    ['relic', 18, -11, 13.4, .7, 1.25, .25], ['rock:2', 23.4, -13, 19, .4, 1.5, .1], ['rock:0', 26, -14, 15, 1.7, 2.1, .2], ['rock:1', 13.4, -13, 20.6, 3, 1, 0], ['rock:1', 28.6, -14, 20.4, .2, .9, .3], ['rock:0', 21.6, -13, 8.6, 2.4, .7, 0],
    ['anneau', 20, -24, 74, .5, 1.25, .3], ['rock:1', 8, -25, 80, 1, 2.8, .2], ['rock:0', 3, -24, 76, 2, 1.6, 0], ['rock:2', 33, -25, 82, .2, 2, .3], ['rock:0', 37.6, -24, 77, 4, 1.1, 0],
    ['rock:1', 12, -13, 49, 1.2, 2.4, .1], ['rock:0', 17, -14, 52, .3, 1.5, .3], ['rock:2', 8, -13, 53, 2.6, 1.2, 0], ['rock:0', 7.4, -14, 46.4, 3.6, .8, .2],
    ['rock:0', 27, -12, -4, 1, 2.2, .2], ['rock:1', 31.5, -13, .6, 2.1, 1.4, 0], ['rock:2', 23.4, -12, -7.6, .6, 1, .1], ['rock:1', 33, -12, -7, 4, .8, .3],
    ['anneau', 62, -26, 52, 2.4, 1.1, .35], ['rock:0', 53, -20, 34, .4, 3, .1], ['rock:1', 57, -21, 28, 1.8, 1.9, .3], ['rock:2', 49, -20, 28.6, 3, 1.3, 0], ['rock:0', -20, -22, 64, 1.2, 2.6, .2], ['rock:1', -14.6, -23, 69, .2, 1.6, 0], ['rock:2', -24, -22, 70, 2, 1.1, .1],
  ];
  // à l'arrêt, chacun son geste : bras gauche, bras droit, écart gauche, écart droit
  const REST = [
    t => [.15, 2.5, .12, .3 + Math.sin(t * 6) * .35],                 // salue
    t => [1.15, 1.25 + Math.sin(t * 9) * .14, -.25, -.25],            // note sur sa tablette
    t => [.25, .25, .8, .8],                                          // regarde le tapis, bras écartés
    t => [.1, 1.5 + Math.sin(t * 1.5) * .12, .12, .1],                // montre du doigt
    t => [.1, 2.25, .15, -.3],                                        // scrute au loin, main en visière
    t => [2.75 + Math.sin(t * 2) * .2, 2.75 + Math.sin(t * 2) * .2, .4, .4],      // s'étire
    t => [.9, 1 + Math.abs(Math.sin(t * 5)) * .8, 0, 0],              // tape du marteau
  ];
  // rondes de l'équipe : dans les passages laissés libres par les tapis
  const WALKS = [
    [0, [[-5.35, 4.3], [-5.35, 19.4]]], [0, [[1.6, 2.5], [2.6, 2.6], [2.6, 4.9], [1.4, 4.9]]], [0, [[4.95, 3.2], [4.95, 15.4]]], [0, [[-2, 18.4], [2.4, 18.4], [2.4, 24]]],
    [1, [[5.2, 18], [22.6, 18]]], [1, [[4, 27], [22, 27]]], [1, [[12.5, 20.6], [12.5, 24.4]]], [2, [[35.2, 21], [35.2, 45.6]]], [2, [[25.9, 30], [25.9, 43]]], [2, [[29, 28.4], [32.4, 28.2]]],
    [3, [[11, 58.05], [31, 58.05]]], [3, [[24.4, 51.4], [24.2, 55.6]]], [3, [[11.4, 51.5], [11.8, 55.4]]],
  ];
  O.LOOKS = [
    { glow: [.35, .62, 1], ambient: [.52, .58, .72], sea: [.03, .22, .42], land: [.2, .36, .13], cloud: [.95, .97, 1], air: [.3, .66, 1], deep: [.01, .07, .2] },
    { glow: [1, .55, .25], ambient: [.64, .55, .52], sea: [.16, .2, .28], land: [.62, .29, .11], cloud: [1, .9, .76], air: [1, .6, .3], deep: [.06, .06, .13] },
    { glow: [.3, .95, .68], ambient: [.5, .62, .6], sea: [.02, .3, .3], land: [.1, .42, .12], cloud: [.92, 1, .96], air: [.35, 1, .7], deep: [.01, .12, .14] },
    { glow: [1, .6, .86], ambient: [.64, .56, .7], sea: [.42, .34, .62], land: [.84, .62, .74], cloud: [1, .97, 1], air: [1, .68, .92], deep: [.16, .12, .34] },
  ];

  O.SIGN = [1, 0, -3.35];
  O.World = class {
    constructor(stage) {
      this.stage = stage; this.lib = new O.Models(stage); this.parts = []; this.fly = []; this.photos = {};
      this.name = S.name; this.particles = true; this.calm = false; this.flash = {}; this.pop = {}; this.grabs = []; this.look = Object.assign({ dirt: 1 }, O.LOOKS[0]);
// Les débris dérivent en bancs : serrés au cœur, clairsemés au bord. Nettoyer l'orbite les éclaircit un par un.
      this.junk = Array.from({ length: 170 }, (_, i) => { const c = i % 14, r = Math.pow(rnd(i + 210), 1.5) * 8, a = rnd(i + 420) * 6.283; return { c: rnd(c * 3 + 1) * 170, x: Math.cos(a) * r * 1.9, y: -5 - rnd(c + 40) * 4 - rnd(i + 500) * 2, z: -32 + ((c * 5) % 14 + rnd(c + 60) * .6) * 8.4 + Math.sin(a) * r * .8, k: `deb${i % 7}${i % 3}`, s: 1 + (1 - r / 8) * 1.5 + rnd(i + 70), v: .2 + rnd(c + 33) * .3, a: rnd(i + 5) * 6 }; });
    }
    bind(game) {
      this.game = game; const s = game.state; this.plan = game.plan; this.fresh = 0;
      this.grow = S.zones.map((_, i) => i < s.zones ? 1 : 0); this.bay = this.lastBay(); this.pad = this.lastPad();
      this.arms = S.lines.map(() => ({ grab: -99, x: -3.3, y: 1.35, z: 0 })); this.cranes = [0, 1, 2, 3].map(() => ({ a: -2.4, y: 0 })); this.parts.length = this.fly.length = 0; this.pop = {}; this.flash = {};
      this.dirt = 1 - game.clean; this.floor = this.belts = ''; this.ground();
    }
    lastBay() { return S.bays[this.game.state.bays.length - 1]; }
    lastPad() { return S.pads[this.game.state.pads.length - 1]; }
    // Le sol et les tapis ne sont refaits que lorsque leur contour change.
    ground() {
      const G = this.game, z = G.state.zones, P = this.plan, a = this.grow.map(v => v.toFixed(3)).join() + this.bay.toFixed(2) + this.pad.toFixed(2);
      if (a !== this.floor) { this.floor = a; this.shape = O.shape(this.grow, this.bay, this.pad); this.lib.own('floor', O.floorKit(this.shape)); }
      const first = Math.min(P.bay[G.state.bays.length - 1], P.wreck) - 1.3, last = P.pad[G.state.pads.length - 1] - .9, b = [z, first, last].join();
      if (b !== this.belts) { this.belts = b; this.lib.own('beltIn', O.beltKit(P.in, first, P.inEnd[z - 1], 1, S.belt.speed)); this.lib.own('beltOut', O.beltKit(P.out, last, P.outEnd[z - 1], -1, S.belt.outSpeed)); }
    }

    // ------------------------------------------------------------- effets
    spark(x, y, z, n, c, speed = 2.4, size = .16, up = 2) {
      if (!this.particles) return;
      for (let i = 0; i < n && this.parts.length < 460; i++) { const a = Math.random() * 6.283, v = speed * (.4 + Math.random() * .6); this.parts.push({ x, y, z, vx: Math.cos(a) * v, vy: up * (.5 + Math.random()), vz: Math.sin(a) * v, t: 0, life: .45 + Math.random() * .5, size: size * (.6 + Math.random() * .8), c, g: 5, a: 1 }); }
    }
    smoke(x, y, z, size, c = [.75, .75, .8], vy = .6, life = 1.6, a = -.3) { if (this.particles && this.parts.length < 460) this.parts.push({ x, y, z, vx: (Math.random() - .5) * .5, vy, vz: (Math.random() - .5) * .5, t: 0, life, size, c, g: 0, a, grow: 1.4 }); }
    at(i, x, y, z) { const L = this.plan.line[i]; return M.at(M.put(L.x, 0, L.z, L.yaw), x, y, z); }
    burnerAt(z = this.game.state.zones) { const e = this.plan.in.at(this.plan.inEnd[z - 1], {}); return { x: e.x, z: e.z, yaw: Math.atan2(e.dx, e.dz) }; }
    event(e) {
      const T = this.game.state.tick;
      if (e.type === 'scan') { this.flash.scan = { t: T, c: e.f >= 0 ? [1, .85, .3] : tint[e.t] }; if (e.f >= 0) this.spark(-3.5, 1.2, 3.3, 14, [1, .8, .3], 2); }
      else if (e.type === 'grab') this.arms[e.t].grab = T;
      else if (e.type === 'made') { const p = this.at(e.t, 2.4, .8, 0); this.spark(p[0], p[1], p[2], 4, tint[e.t], 1.1, .13, 1.6); }
      else if (e.type === 'burn' || e.type === 'missed') { this.flash.burn = T; const b = this.burnerAt(); for (let i = 0; i < 3; i++) this.smoke(b.x + Math.sin(b.yaw) * 1.9, 3.2, b.z + Math.cos(b.yaw) * 1.9, .34, [.45, .42, .44]); }
      else if (e.type === 'built') { const k = e.kind === 'line' ? 'line' + e.i : e.kind; this.pop[k] = T; const b = this.boxOf(e.kind === 'line' ? e.i : e.kind); if (b) this.spark((b[0] + b[3]) / 2, b[4] * .6, (b[2] + b[5]) / 2, 40, e.kind === 'line' ? tint[e.i] : [1, .72, .3], 4.6, .26, 4); }
      else if (e.type === 'zone') this.fresh = T;
      else if (e.type === 'season') this.bind(this.game);
    }
    // l'objet sauvé à la main file vers le doigt, puis disparaît
    lift(it, key) { const p = this.itemAt(it, 1); this.fly.push({ x: p[0], y: p[1], z: p[2], t: 0, key, spin: rnd(it.id) * 6 }); this.spark(p[0], p[1] + .3, p[2], 16, it.f >= 0 ? [1, .82, .3] : tint[it.t], 2.6, .18, 3); }

    itemAt(it, alpha) { const p = this.plan.in.at(it.o + (it.s - it.o) * alpha, this.tmp || (this.tmp = {})); return [p.x, .46, p.z]; }

    // ------------------------------------------------------------- volumes cliquables
    boxOf(what) {
      const G = this.game, s = G.state, F = s.fac;
      const turn = (b, x, z, yaw) => { const m = M.put(x, 0, z, yaw), a = M.at(m, b[0], b[1], b[2]), c = M.at(m, b[3], b[4], b[5]); return [Math.min(a[0], c[0]), Math.min(a[1], c[1]), Math.min(a[2], c[2]), Math.max(a[0], c[0]), Math.max(a[1], c[1]), Math.max(a[2], c[2])]; };
      if (typeof what === 'number') { const l = s.lines[what], q = this.plan.line[what]; return l.level ? turn(this.lib.box(`line${what}:${l.level}`), q.x, q.z, q.yaw) : null; }
      if (what === 'scanner') return turn(this.lib.box('scanner:' + F.scanner.level), -3.5, 3.2, 0);
      if (what === 'burner') { const b = this.burnerAt(); return turn(this.lib.box('burner:' + F.burner.level), b.x, b.z, b.yaw); }
      if (what === 'dock') { const b = this.lib.box('tower:' + F.dock.level); return [-6.1 + b[0], 0, 1.2 + b[2], -6.1 + b[3], b[4], 1.2 + b[5]]; }
      return [S.pads[0] - 1.7, 0, O.PAD_Z - 1.6, this.lastPad() + 2.9, 3 + F.pad.level * .15, -2.9];
    }
    // Le même volume, jusqu'au point le plus haut de ce qui bouge ou dépasse : piston, pétales fermés, anneaux, portique de tir.
    whole(what) {
      const b = this.boxOf(what), s = this.game.state; if (!b) return b;
      const l = typeof what === 'number' ? s.lines[what].level : 0, top = what === 0 ? 3.3 + l * .22 : what === 5 ? O.stem(l, l >= 4 ? 1 : 0) + 1.5 : what === 6 ? 4.75 : what === 'pad' ? this.lib.box('gantry:' + s.fac.pad.level)[4] : 0;
      b[4] = Math.max(b[4], top); return b;
    }
    targets() {
      const s = this.game.state, list = [];
      s.lines.forEach((l, i) => { if (l.level) list.push(i); });
      const out = list.concat('scanner', 'burner', 'dock', 'pad').map(what => ({ what, box: this.boxOf(what) }));
      s.bays.forEach((b, i) => out.push({ what: 'dock', box: [S.bays[i] - 1.5, -1, O.BAY_Z - 5, S.bays[i] + 1.7, 2, -2.6] }));
      return out;
    }

    // ------------------------------------------------------------- une image
    draw(alpha, time, dt, chosen) {
      const G = this.game, s = G.state, lib = this.lib, st = this.stage, T = this.T = s.tick - 1 + alpha, calm = this.calm; this.time = time; this.dt = dt; this.chosen = chosen;
      // agrandissements
      const k = calm ? 1 : dt / 1.3; this.grow.forEach((v, i) => { if (v < 1 && i < s.zones) this.grow[i] = v + k > .999 ? 1 : v + k; });
      const toward = (v, w) => Math.abs(w - v) < .05 || calm ? w : v + (w - v) * Math.min(1, dt * 3); this.bay = toward(this.bay, this.lastBay()); this.pad = toward(this.pad, this.lastPad()); this.ground();
      const L = O.LOOKS[s.season % O.LOOKS.length], look = this.look; Object.assign(look, L); this.dirt = mix(this.dirt, 1 - G.clean, Math.min(1, dt)); look.dirt = this.dirt; look.belt = (T / HZ) % 2625;
      const id = M.id(); lib.push('floor', id); lib.push('beltIn', id); lib.push('beltOut', id);

      this.decor(T); this.crew(T); this.cloud(time);
      this.scanner(T); this.items(T, alpha); this.dockSide(T); this.buoys(); this.padSide(T, alpha); this.wreck(T); this.burner(T);
      const near = S.lines.map(() => 9); for (const b of s.belt) if (b.k && b.f < 0) { const d = this.plan.line[b.t].s - b.s; if (d > 0 && d < near[b.t]) near[b.t] = d; }
      s.lines.forEach((l, i) => { if (l.level && this.grow[S.lines[i].zone] >= 1) this.line(i, l, T, near[i]); else if (!l.level && this.grow[S.lines[i].zone] >= 1) { const q = this.plan.line[i]; lib.push('lot:' + i, M.put(q.x, 0, q.z, q.yaw)); } });
      this.sign();
      this.effects(dt);
    }
    // L'enseigne porte le nom choisi dans les réglages ; elle n'est refaite que s'il change.
    sign() { if (this.signed !== this.name) { this.signed = this.name; this.lib.own('sign', O.signKit(this.name)); } this.lib.push('sign', M.put(...O.SIGN)); }
    bounce(key) { const t = this.pop[key]; if (t === undefined || this.calm) return 1; const e = (this.T - t) / 16; if (e > 1.4 || e < 0) return 1; return 1 + Math.sin(e * 9) * .07 * Math.exp(-e * 3); }
    shine(what) { return this.chosen === what ? .035 + .03 * Math.sin(this.time * 4) : 0; }
    works(b, f) { if (!f.finish || !b) return; const t = this.time * 9 | 0; for (let i = 0; i < 3; i++) { const q = t * 3 + i; if (rnd(q) > .4) this.stage.glow(mix(b[0], b[3], rnd(q + 1)), mix(.3, b[4], rnd(q + 2)), mix(b[2], b[5], rnd(q + 3)), .34, 1, .75, .35, .9); } if (rnd(t) > .8) this.spark(mix(b[0], b[3], rnd(t + 9)), b[4] * .7, mix(b[2], b[5], rnd(t + 7)), 3, [1, .7, .3], 1.6, .1); }

    decor() {
      const zone = this.grow;
      for (const [key, x, y, z, a, q] of DECOR) {
        if (zone[q] < 1) continue; const m = M.put(x, y, z, a, this.fresh && q === this.game.state.zones - 1 ? mix(.2, 1, out3((this.T - this.fresh - 40) / 14)) : 1);
        this.lib.push(key, m); if (key === 'garden') this.lib.push('gardenG', M.mul(m, M.put(0, 0, 0, 0, [.72, .92, 1.27]))); if (key === 'dome') this.lib.push('domeG', m);
        if (key === 'lamp') this.stage.glow(x, 1.9, z, .7, 1, .72, .35, .28);
      }
    }
    crew(T) {
      const lib = this.lib;
      WALKS.forEach(([zone, path], n) => {
        if (this.grow[zone] < 1) return; const speed = .68 + rnd(n + 11) * .36, halt = 1.6 + rnd(n + 23) * 2.4;
        const go = path.concat(path.slice(1, -1).reverse()); let total = 0; const legs = go.map((p, i) => { const q = go[(i + 1) % go.length], d = Math.hypot(q[0] - p[0], q[1] - p[1]), w = d / speed + halt; total += w; return [p, q, d, w]; });
        let t = (T / HZ + n * 7.3) % total, i = 0; while (t > legs[i][3]) t -= legs[i++][3];
        const [p, q, d, w] = legs[i], walk = t < d / speed, f = Math.min(1, t * speed / d), x = mix(p[0], q[0], f), z = mix(p[1], q[1], f), yaw = Math.atan2(-(q[0] - p[0]), -(q[1] - p[1]));
        const sw = walk && !this.calm ? Math.sin(t * (7.4 + n % 3)) : 0, m = M.put(x, .02 + Math.abs(sw) * .035, z, walk ? yaw : yaw + Math.sin((t - d / speed) * 3.1416 / halt) * (n % 2 ? 1 : -1) * (this.calm ? .12 : .8), 1.02 + (n % 4 - 1.5) * .03), rest = t - d / speed, hold = walk ? 0 : Math.min(1, rest * 4, (halt - rest) * 4) * (this.calm ? .35 : 1), pose = REST[n % 7](this.calm ? 0 : t);
        const c = [[1, 1, 1], [1, .93, .8], [.86, .95, 1]][n % 3]; lib.push('body', m, ...c);
        for (const e of [-1, 1]) { lib.push('leg', M.mul(m, M.put(e * .1, .44, 0, 0, 1, e * sw * .6)), ...c); lib.push('arm', M.mul(m, M.put(e * .225, .8, 0, 0, 1, -e * sw * .5 + hold * pose[e > 0 ? 1 : 0], e * mix(.12, pose[e > 0 ? 3 : 2], hold))), ...c); }
      });
      // chariot qui fait la navette entre les deux tapis
      const f = (T / HZ * .11) % 2, u = f < 1 ? ease(f) : 1 - ease(f - 1); lib.push('forklift', M.put(mix(-1.7, .2, u), 0, mix(.3, 3.9, u), f < 1 ? P + .45 : .45));
    }
    cloud(time) {
      const n = Math.round(8 + (this.junk.length - 8) * this.dirt), t = this.calm ? 0 : time;
      SPACE.forEach(([key, x, y, z, a, size, tip], i) => this.lib.push(key, M.put(x, y + (this.calm ? 0 : Math.sin(time * .25 + i) * .25), z, a + t * (i % 2 ? .006 : -.005), size, tip), .9, .9, .96));
      for (let i = 0; i < n; i++) { const j = this.junk[i]; this.lib.push(j.k, M.put((j.c + t * j.v) % 170 - 66 + j.x, j.y, j.z, j.a + t * .12 * j.v, j.s, j.a + t * .2 * j.v, j.a), .62, .6, .66); }
    }

    scanner(T) {
      const F = this.game.state.fac.scanner, f = this.flash.scan, e = f ? (T - f.t) / 18 : 9, q = clamp(1 - e), lib = this.lib, b = this.bounce('scanner');
      lib.push('scanner:' + F.level, M.put(-3.5, 0, 3.2, 0, [1, b, 1]), 1, 1, 1, this.shine('scanner')); this.works(this.boxOf('scanner'), F);
      const c = q > 0 ? f.c : [.45, 1, .92]; lib.push('beam', M.put(-3.5, .5, 3.2 + (this.calm ? 0 : Math.sin(this.time * 3) * .3), 0, 1), c[0], c[1], c[2], .1 + q * .5);
      if (q > 0) this.stage.glow(-3.5, .9, 3.2, 1.5, c[0], c[1], c[2], q * .7);
    }
    items(T, alpha) {
      const G = this.game, s = G.state, lib = this.lib, p = {};
      for (const it of s.belt) {
        this.plan.in.at(it.o + (it.s - it.o) * alpha, p); const age = (T - it.b) / 9, y = age < 1 ? .46 + (1 - age) * (1 - age) * (it.w ? 3 : .9) : .46, yaw = rnd(it.id) * 6.28;
        if (it.f >= 0) {
          const t = this.time * 1.8 + it.id; lib.push('find' + it.f, M.put(p.x, y + .05 + Math.abs(Math.sin(t)) * .1, p.z, t * .8, 1.12), 1, 1, 1, .06);
          this.stage.glow(p.x, y + .3, p.z, 1.15 + .15 * Math.sin(t * 2), 1, .74, .22, .55); if (it.k) lib.push('tag', M.put(p.x, .43, p.z, 0, 1.12), 1, .7, .15, .25);
        } else {
          const c = it.k ? [1, 1, 1] : [.62, .62, .68]; lib.push(`deb${it.t}${it.v}`, M.put(p.x, y, p.z, yaw, 1.18), ...c);
          if (it.k) { const q = tint[it.t], pop = clamp((T - it.k) / 7), live = s.lines[it.t].level > 0; lib.push('tag', M.put(p.x, .43, p.z, 0, .2 + .85 * out3(pop)), q[0], q[1], q[2], live ? .1 : .02); }
        }
      }
      for (const it of s.out) {
        this.plan.out.at(it.o + (it.u - it.o) * alpha, p); const e = clamp((T - it.b) / 12), side = (1 - ease(e)) * 1.1;     // le tapis de sortie est à droite des machines
        lib.push('prod' + it.t, M.put(p.x - p.dz * side, .43 + Math.sin(e * P) * .28 + (1 - e) * .1, p.z + p.dx * side, Math.atan2(p.dx, p.dz), .98));
      }
    }

    dockSide(T) {
      const G = this.game, s = G.state, F = s.fac.dock, lib = this.lib, D = S.dock, size = Math.min(5, Math.ceil(D.load[F.level - 1] / 4)), w = 1.5 + size * .2, gate = this.shine('dock');
      lib.push('tower:' + F.level, M.put(-6.1, 0, 1.2, 0, [1, this.bounce('dock'), 1]), 1, 1, 1, gate); this.works(this.boxOf('dock'), F);
      const style = Math.ceil(F.level / 2), top = 1.22 + style * .12;
      s.bays.forEach((b, i) => {
        if (S.bays[i] < this.bay - .3) return;
        const x = S.bays[i], home = O.BAY_Z - w * 1.15 - .15; let q = 0, away = 0, show = true;
        if (b.st === 0) { const way = b.way || D.travel; q = 1 - clamp((b.until - T) / way); show = b.until - T < way; away = 1 - out3(q); } else if (b.st === 2) { q = 1 - (b.until - T) / D.leave; away = clamp(q) ** 2; }
        const bz = home - away * 17, bx = x + away ** 1.5 * 7, by = -away * 4 + (this.calm ? 0 : Math.sin(this.time * 1.3 + i) * .06), tilt = b.st === 2 ? .12 * away : -.06 * away;
        if (show) {
          // couloirs parallèles ; la barge prend et quitte sa taille tout au bout
          const grown = ease((1 - away) * 5), m = M.put(bx, by, bz, -P / 2 - ease(away * 2) * .39, grown, 0, tilt); lib.push('barge:' + size, m);
          const n = b.st === 2 ? 0 : b.st === 0 ? 14 : Math.ceil(14 * b.left / (b.full || 1));
          for (let j = 0; j < n; j++) { const layer = j < 9 ? 0 : 1, c = layer ? j - 9 : j; lib.push(`deb${Math.floor(rnd(j * 3 + i * 40 + 1) * Math.min(7, G.openCount + 1))}${j % 3}`, M.mul(m, M.put(layer ? (c % 3 - 1) * .6 - .1 : ((c % 3) - 1) * .8 - .1, -.12 + layer * .34, layer ? (Math.floor(c / 3) - .5) * .5 : (Math.floor(c / 3) - 1) * (.5 + size * .06), j, 1.25)), .74, .74, .78); }
          if (b.st !== 1) for (const e of [-1, 1]) { const o = M.at(m, -w - .6, -.45, e * (1 + size * .1) * .55); this.stage.glow(o[0], o[1], o[2], .7 * grown, .35, .75, 1, .7); }
        }
        // grue : la charge est prise dans la barge et posée au moment exact où l'objet existe
        const c = this.cranes[i], cx = x + 1.15, cz = -3.1, f = b.st === 1 && b.grab !== undefined && b.left > 0 ? clamp((T - b.grab) / D.drop) : -1;
        const phase = f < 0 ? .5 : f, swing = phase < .5 ? ease(phase * 2.2) : 1 - ease((phase - .55) * 2.3), aim = mix(-.62, -2.5, swing); c.a = f < 0 ? mix(c.a, aim, Math.min(1, this.dt * 3)) : f < .04 ? mix(c.a, aim, .5) : aim;
        lib.push('crane:' + style, M.put(cx, 0, cz)); const mast = M.put(cx, top + .16, cz, c.a); lib.push('boom', mast);
        const low = f < 0 ? .5 : Math.max(0, 1 - Math.abs(phase - .5) * 9) * 1.15 + Math.max(0, 1 - Math.abs(phase < .5 ? phase : 1 - phase) * 9) * .62 + .25, tip = M.at(mast, 0, -.1, 2.02);
        lib.push('cable', M.put(tip[0], tip[1] - low, tip[2], 0, [1, low, 1])); lib.push('claw', M.put(tip[0], tip[1] - low - .1, tip[2], c.a));
        if (f >= .52 && f < 1) lib.push(`deb${Math.floor(rnd(s.id + i) * 7)}0`, M.put(tip[0], tip[1] - low - .52, tip[2], c.a, 1.1), .62, .62, .68);
      });
    }

    // bouées du couloir des barges : une file à droite du premier quai, une à gauche du dernier
    buoys() {
      for (const side of [S.bays[0] + 2.9, this.bay - 2.9]) for (let i = 0; i < 4; i++) {
        const a = .12 + i * .27, x = side + a ** 1.5 * 7, y = -1 - a * 4 + (this.calm ? 0 : Math.sin(this.time * 1.1 + i * 1.7 + side) * .1), z = O.BAY_Z - 3 - a * 17; this.lib.push('bouee', M.put(x, y, z));
        const on = this.calm ? 1 : .35 + .65 * Math.max(0, Math.sin(this.time * 2.4 - i * .9)); this.stage.glow(x, y + .8, z, .75, .4, 1, .9, .55 * on);
      }
    }
    padSide(T, alpha) {
      const s = this.game.state, F = s.fac.pad, lib = this.lib, D = S.pad, cap = D.cap[F.level - 1], e0 = this.shine('pad'); this.works(this.boxOf('pad'), F);
      s.pads.forEach((p, i) => {
        const x = S.pads[i], z = O.PAD_Z; if (x > this.pad + .4) return;
        lib.push('pad:' + F.level, M.put(x, 0, z), 1, 1, 1, e0); lib.push('gantry:' + F.level, M.put(x + 2.25, 0, -3.65, 0, [1, this.bounce('pad'), 1]), 1, 1, 1, e0);
        let y = .16, show = true, fire = 0, shake = 0;
        if (p.st === 1) {
          const e = D.flight - (p.until - T);
          if (e < 120) { const t = Math.max(0, e - 14) / HZ; y = .16 + 5.2 * t * t; fire = clamp(e / 8); shake = e < 20 ? .03 : 0; show = y < 46; } else if (e < 165) show = false; else { const t = 1 - (e - 165) / 75; y = .16 + 34 * t * t; fire = clamp(t * 6); }
          if (this.particles && fire && y < 5 && show) { const a = Math.random() * 6.3; this.smoke(x + Math.cos(a) * 1.1, .25, z + Math.sin(a) * 1.1, .5, [.86, .86, .9], .25, 1.5, -.38); }
        }
        if (show) {
          const m = M.put(x + (shake ? Math.sin(T * 9) * shake : 0), y, z, .4, this.bounce('pad')); lib.push('capsule:' + F.level, m, 1, 1, 1, e0);
          const h = 1.35 + F.level * .14, r = .62 + F.level * .04, fill = p.st === 0 ? clamp(p.n / cap) : 1;
          for (let q = 0; q < 3; q++) lib.push('window', M.mul(m, M.put(Math.sin(q * 2.09 + 2.7) * r * .96, h * .82 + .1, Math.cos(q * 2.09 + 2.7) * r * .96, q * 2.09 + 2.7, 1.1, P / 2)));
          if (fill > 0) lib.push('gauge', M.put(x, y + .5 + fill * h * .42, z, 0, [r + .02, 1, r + .02]));
          if (fire) { const f = fire * (.85 + .15 * Math.sin(T * 5)); this.stage.glow(x, y - .3, z, 1.15 * f, 1, .62, .2, .95); this.stage.glow(x, y - .9, z, .8 * f, 1, .42, .12, .8); this.stage.glow(x, y - 1.4, z, .5 * f, 1, .3, .1, .6); }
          for (const [t, k] of p.cargo) { const e = (T - k) / 13; if (e < 1) lib.push('prod' + t, M.put(x, .5 + Math.sin(e * P) * 1.5 + e * .9, mix(S.outPath[0][1], z, ease(e)), e * 3, 1 - e * e * .6)); }
        }
      });
    }

    wreck(T) {
      const w = this.game.state.wreck; if (!w) return; const D = S.wreck, lib = this.lib;
      const q = w.st === 0 ? 1 - out3(1 - (w.until - T) / D.travel) : w.st === 2 ? ease(1 - (w.until - T) / D.travel) : 0, y = 1.5 + (this.calm ? 0 : Math.sin(this.time * .9) * .12), m = M.put(S.wreckX - 2.4 - q * 34, y - q * 3, 5.4 + q * 7, .5 + q * .3, .92, .05, .06);
      const left = Math.ceil(w.left / D.size * 5); for (let i = 0; i < left; i++) lib.push('wreck:' + i, m); const g = M.mul(m, M.put(5.6, .1, 0)); lib.push('tug', g); lib.push('cable', M.span(M.at(m, 4.2, .1, 0), M.at(m, 5.2, .1, 0), 1.6));
      if (w.st !== 1) for (const e of [-.2, .2]) { const o = M.at(g, -.7, -.2, e); this.stage.glow(o[0], o[1], o[2], .5, .4, .8, 1, .8); }
      else if (rnd(Math.floor(T / 3)) > .45) { const o = M.at(m, (left - 3) * 1.7 + .8, (rnd(T | 0) - .5) * 1.8, -.9); this.stage.glow(o[0], o[1], o[2], .7, 1, .8, .4, 1); this.spark(o[0], o[1], o[2], 1, [1, .7, .3], 1.4, .1); }
      for (const it of this.game.state.belt) if (it.w && T - it.b < 9) { const o = M.at(m, 0, 0, 0); this.stage.glow(mix(o[0], S.wreckX, clamp((T - it.b) / 9)), 1.6, mix(o[2], -1.5, clamp((T - it.b) / 9)), .5, .5, .9, 1, .8); }
    }
    burner(T) {
      const F = this.game.state.fac.burner, b = this.burnerAt(), m = M.put(b.x, 0, b.z, b.yaw, [1, this.bounce('burner'), 1]), hot = clamp(1 - (T - (this.flash.burn || -99)) / 22);
      if (this.grow[this.game.state.zones - 1] < 1) return;
      this.lib.push('burner:' + F.level, m, 1, 1, 1, this.shine('burner')); this.works(this.boxOf('burner'), F);
      const o = M.at(m, 0, .75, .1); this.stage.glow(o[0], o[1], o[2], .75 + hot * .7, 1, .5, .15, .5 + hot * .5);
      if (!this.calm && this.particles && Math.random() < this.dt * 3) { const l = O.CHIMNEYS[F.level - 1], c = l[Math.floor(Math.random() * l.length)], q = M.at(m, c[0], 1.7 + F.level * .16 + c[2], c[1]); this.smoke(q[0], q[1], q[2], .22, [.6, .58, .62], .8, 2, -.22); }
    }

    // ------------------------------------------------------------- lignes
    line(i, l, T, near) {
      const q = this.plan.line[i], m = M.put(q.x, 0, q.z, q.yaw), w = this.game.state, idle = l.hop.length < S.hopper[l.level - 1];
      this.machine(i, l.level, m, l.slots, T, this.bounce('line' + i), this.shine(i)); this.works(this.boxOf(i), l);
      // plateau : les objets avancent d'une place quand le premier part en machine
      let last = -99; for (const p of l.slots) if (p) last = Math.max(last, p.from); const shift = clamp(1 - (T - last) / 8), arm = this.arms[i], e = T - arm.grab;
      // bras : il descend quand un objet arrive, puis le porte au plateau
      const next = Math.min(7, Math.max(0, l.hop.length - 1)), to = tray(next); let h;
      if (e < 14) { const f = ease(e / 14), a = mix(0, Math.atan2(to[2], to[0] + 2.12) , 0); h = [mix(-3.5, to[0], f), .78 + Math.sin(f * P) * .85, mix(0, to[2], f)]; h[0] += Math.sin(f * P) * -.35 + a; }
      else { const f = ease((e - 14) / 14), d = idle ? clamp(near / 1.1) : 1, rest = [-3.42, .82 + d * .62, 0]; h = [mix(to[0], rest[0], f) - Math.sin(f * P) * .3, mix(.82, rest[1], f) + Math.sin(f * P) * .5, mix(to[2], 0, f)]; }
      this.arm(m, h);
      l.hop.forEach((it, k) => { const key = `deb${i}${it.v}`; if (it.at > T) this.lib.push(key, M.mul(m, M.put(h[0], h[1] - .45, h[2], rnd(it.id) * 6, 1.05))); else { const p = mix3(tray(k), tray(k + 1), shift); this.lib.push(key, M.mul(m, M.put(p[0], p[1], p[2], rnd(it.id) * 6, .82))); } });
    }
    arm(m, h) {
      const s = [-2.12, .58, 0], L = .94, wrist = [h[0], h[1] + .16, h[2]], d = [wrist[0] - s[0], wrist[1] - s[1], wrist[2] - s[2]], r = Math.min(L * 1.99, Math.hypot(...d)), up = Math.sqrt(Math.max(0, L * L - r * r / 4)), flat = Math.hypot(d[0], d[2]) || 1e-4;
      const nx = -d[0] / flat * d[1] / r, ny = flat / r, nz = -d[2] / flat * d[1] / r, elbow = [s[0] + d[0] / 2 + nx * up, s[1] + d[1] / 2 + ny * up, s[2] + d[2] / 2 + nz * up];
      this.lib.push('bone', M.mul(m, M.span(s, elbow))); this.lib.push('bone', M.mul(m, M.span(elbow, wrist, .8))); this.lib.push('claw', M.mul(m, M.put(h[0], h[1] + .04, h[2], Math.atan2(d[0], d[2]))));
    }

    // Le même dessin sert à la carte et au portrait de la fiche.
    machine(i, level, m, slots, T, pop = 1, e = 0) {
      const lib = this.lib, st = this.stage, n = S.slots[level - 1], Z = zs(n), at = (x, y, z, ...r) => M.mul(m, M.put(x, y, z, ...r)), glow = (x, y, z, size, c, a) => { const p = M.at(m, x, y, z); st.glow(p[0], p[1], p[2], size, c[0], c[1], c[2], a); };
      const body = pop === 1 ? m : M.mul(m, M.put(0, 0, 0, 0, [1, pop, 1])); lib.push(`line${i}:${level}`, body, 1, 1, 1, e); lib.push(`pane${i}:${level}`, body);
      const feed = tray(0), run = p => p ? clamp((T - p.from) / (p.until - p.from)) : -1, raw = (p, x, y, z, s = 1) => lib.push(`deb${i}${p.v}`, at(x, y, z, 1, s)), carry = (p, f, to) => { const q = mix3(feed, to, ease(f)); raw(p, q[0], q[1] + Math.sin(f * P) * .9, q[2], .95); };
      const c = tint[i], tick = this.calm ? 0 : T;
      if (i < 6) for (let k = 0; k < n; k++) {
        const z = Z[k], p = slots[k], f = run(p), on = f >= 0;
        if (i === 0) {
          const H = 2 + level * .22, u = clamp((f - .12) / .78), beat = u * 3 % 1, hit = !on || f < .12 || f > .9 ? 0 : beat < .3 ? (beat / .3) ** 2 : 1 - ease((beat - .3) / .6), done = on ? Math.floor(u * 3 + .7) : 0, tall = [1, .72, .5, .5][Math.min(3, done)];
          const y = mix(H - .5, .78 + .42 * tall, hit); lib.push('ram', at(.4, y, z));
          if (on) { if (f < .12) carry(p, f / .12, [.4, .77, z]); else if (done < 3) lib.push(`deb0${p.v}`, at(.4, .77, z, 1, [1.25, tall, 1.25])); else lib.push('prod0', at(.4, .77, z)); if (hit > .9) { glow(.4, .85, z, 1, [1, .7, .3], .8); } }
        } else if (i === 1) {
          const spin = on && f > .12 ? tick * .16 : k; lib.push('drum', at(.1, 1.52, z, 0, 1, spin));
          if (on) { if (f < .16) carry(p, f / .16, [-1.02, 1.75, z]); else { const d = T * .06 % 1; for (let q = 0; q < 3; q++) glow(1.12, 1.4 - ((d + q / 3) % 1) * .8, z, .13, [1, .55, .78], .9); } if (f > .86) lib.push('prod1', at(1.35, .5, z, 0, ease((f - .86) / .1))); }
        } else if (i === 2) {
          const r = n === 3 ? .78 : .92, hot = on ? 1 : .45; for (const [x, w] of [[-.2 + r, 0], [-.2, r]]) glow(x, .8, z + w * 1.05, .5, [1, .5, .16], hot * (.6 + .15 * Math.sin(tick * .3 + k)));
          if (on) { if (f < .16) carry(p, f / .16, [-.7, .8, z]); else if (f < .9) { const b = .07 + .33 * ease((f - .16) / .66); lib.push('bubble', at(1.55, 1 + b, z, 0, [b, b * 1.12, b]), 1, 1, 1, .05); glow(1.55, 1 + b, z, b * 1.5, [1, .55, .2], .75 * (1 - f)); } else lib.push('prod2', at(1.55, .98, z)); }
        } else if (i === 3) {
          const u = clamp((f - .15) / .7), x = .1 + (on ? Math.sin(u * 31) * .36 : 0), w = z + (on ? Math.cos(u * 23) * .24 : 0); lib.push('head', at(x, 1.42, w));
          if (on) { if (f < .15) carry(p, f / .15, [.1, .78, z]); else if (f < .88) { lib.push('board', at(.1, .78, z, 0, [.4 + .6 * u, 1, 1])); for (let q = 0; q < 5; q++) glow(x, .86 + q * .12, w, q ? .1 : .3, [.35, 1, .55], .9); } else lib.push('prod3', at(.1, .78, z)); }
        } else if (i === 4) {
          const h = 1.25 + level * .1, u = clamp((f - .1) / .85); lib.push('charge', at(.1, .5, z, 0, [1, Math.max(.03, on ? u * (h - .1) : .03), 1]), 1, 1, 1, .05 + .04 * Math.sin(tick * .4 + k));
          if (on) { if (f < .1) carry(p, f / .1, [.1, 1.6, z]); glow(.1, .5 + u * h, z, .9, [1, .75, .2], .5); const q = T / 3 | 0; if (rnd(q + k * 9) > .35) { const a = rnd(q + k) * 6.3; for (let j = 0; j < 4; j++) glow(.1 + Math.cos(a) * j * .16, 1.2 + h - j * .06 + (rnd(q + j) - .5) * .16, z + Math.sin(a) * j * .16, .2, [1, .92, .55], .95); } }
        } else {
          const h = O.stem(level, k), open = on ? ease(clamp(f / .22)) * (1 - ease(clamp((f - .86) / .14))) : .06, big = (n === 1 ? 1.08 : n === 2 ? .82 : .72) * (level >= 4 && k === 1 ? 1.25 : 1), turn = tick * .006 + k;
          for (let j = 0; j < 8; j++) lib.push('petal', at(.35, h + .28, z, turn + j * P / 4, big, 0, mix(1.35, .2, open))); lib.push('pistil', at(.35, h + .32, z, 0, .8 + open * .3), 1, 1, 1, open * .1);
          if (on) { if (f < .12) carry(p, f / .12, [.35, .6, z]); glow(.35, h + .55, z, 1.5 * open + .2, [1, .84, .4], .5 * open); if (f > .88) lib.push('prod5', at(1.2, .5, z, 0, ease((f - .88) / .08))); }
        }
      } else {
        const y = 2.75, R = slots.map(run), busy = R.filter(v => v >= 0), heat = busy.length ? .5 + .5 * busy.reduce((a, b) => a + b) / busy.length : .25, r = (.66 + level * .045) * (.9 + heat * .14 + (this.calm ? 0 : Math.sin(tick * .09) * .015));
        lib.push('star', at(.5, y, 0, tick * .01, r), 1, 1, 1, heat * .12); glow(.5, y, 0, r * 2.7, [.6, .2, 1], .4 + heat * .3);
        const rings = [135, 160, 185]; for (let k = 0; k < Math.min(3, 1 + Math.ceil(level / 2)); k++) lib.push('gyro:' + rings[k], at(.5, y, 0, tick * (.012 + k * .005) + k, 1, tick * (.018 - k * .007) + k * 1.1, .4 * k));
        slots.forEach((p, k) => { const f = R[k]; if (f < 0) return; const a = f * 9 + k * 2.1, w = 1.5 * (1 - ease((f - .1) / .5)); if (f < .1) carry(p, f / .1, [.5 + Math.cos(.9 + k * 2.1) * 1.5, y, Math.sin(.9 + k * 2.1) * 1.5]); else if (f < .6) { raw(p, .5 + Math.cos(a) * w, y + Math.sin(a * 1.3) * .3, Math.sin(a) * w, 1 - f); glow(.5 + Math.cos(a) * w, y + .2, Math.sin(a) * w, .5, [.85, .6, 1], .7); } else if (f > .84) { const q = (f - .84) / .16; lib.push('prod6', at(mix(.9, 2.2, ease(q)), mix(2.2, .6, q * q), 0, q * 4, .6 + q * .4)); glow(mix(.9, 2.2, ease(q)), mix(2.4, .8, q * q), 0, .6, [.85, .6, 1], .7); } });
      }
      if (level >= 5) for (const e2 of [-1, 1]) glow(.5, .3, e2 * (O.lineReach(i, level) - .1), 1.1, c, .22);
    }

    effects(dt) {
      const st = this.stage, A = this.parts; let n = 0;
      for (const p of A) { p.t += dt; if (p.t >= p.life) continue; p.vy -= p.g * dt; p.x += p.vx * dt; p.y = Math.max(.08, p.y + p.vy * dt); p.z += p.vz * dt; const f = p.t / p.life; st.glow(p.x, p.y, p.z, p.size * (1 + (p.grow || 0) * f), p.c[0], p.c[1], p.c[2], p.a * (1 - f)); A[n++] = p; }
      A.length = n; n = 0;
      for (const f of this.fly) { f.t += dt * 2.6; if (f.t >= 1) continue; this.lib.push(f.key, M.put(f.x, f.y + out3(f.t) * 2.3, f.z, f.spin + f.t * 5, 1.2 + f.t * .5 - f.t * f.t * 1.5), 1, 1, 1, .1 + f.t * .4); this.fly[n++] = f; }
      this.fly.length = n;
    }

    // Cadrans : temps, chargement ou travaux, au-dessus du bâtiment concerné.
    dials() {
      const s = this.game.state, T = this.T, list = [], add = (b, f, gold, y = .5) => list.push({ x: (b[0] + b[3]) / 2, y: b[4] + y, z: (b[2] + b[5]) / 2, f: clamp(f), gold });
      const works = (f, what, i) => { if (!f.finish) return false; const total = S.levelWork[Math.min(3, f.level - 1)] * HZ, b = this.whole(what); if (b) add(b, Math.min(.99, 1 - (f.finish - T) / total), true); return true; };
      s.lines.forEach((l, i) => { if (!l.level || this.grow[S.lines[i].zone] < 1 || works(l, i)) return; let best = -1; for (const p of l.slots) if (p) best = Math.max(best, (T - p.from) / (p.until - p.from)); if (best >= 0) add(this.whole(i), best); });
      for (const k of ['dock', 'scanner', 'burner']) works(s.fac[k], k);
      const cap = S.pad.cap[s.fac.pad.level - 1], h = 3.2 + s.fac.pad.level * .16; if (!works(s.fac.pad, 'pad')) s.pads.forEach((p, i) => { if (p.st === 0 && p.n) list.push({ x: S.pads[i], y: h, z: O.PAD_Z, f: p.n / cap }); });
      return list;
    }

    photo(what, level) {
      const key = what + ':' + level; if (this.photos[key]) return this.photos[key];
      const m = M.id(), lib = this.lib, parts = this.particles; let draw, box; this.particles = false; this.time = 0;
      if (typeof what === 'number') { const n = S.slots[level - 1]; box = lib.box(`line${what}:${level}`).slice(); if (what === 5) box[4] = O.stem(level, 1) + 1; if (what === 6) box[4] = Math.max(box[4], 5); draw = () => this.machine(what, level, m, Array.from({ length: n }, (_, k) => ({ v: k, from: 0, until: 100 })), 58 + 0); }
      else if (what === 'pad') { draw = () => { lib.push('pad:' + level, m); lib.push('capsule:' + level, M.put(0, .16, 0, .4)); lib.push('gantry:' + level, M.put(2.1, 0, .6)); }; box = [-1.5, 0, -1.5, 2.6, 2.9 + level * .4, 1.5]; }
      else if (what === 'dock') { draw = () => lib.push('tower:' + level, m); box = lib.box('tower:' + level); }
      else if (what === 'wreck') { draw = () => { for (let i = 0; i < 5; i++) lib.push('wreck:' + i, m); }; box = [-5, -1.4, -2.2, 5.4, 2, 2.2]; }
      else { const k = what.startsWith('find') || /^(deb|prod)/.test(what) ? what : `${what}:${level}`; draw = () => lib.push(k, M.put(0, 0, 0, what === 'burner' ? 0 : 0)); box = lib.box(k); }
      const T = this.T; this.T = 58; const url = this.stage.portrait(draw, box, Object.assign({}, O.LOOKS[0], { dirt: 0, ambient: [.7, .72, .78] }), /^(find|deb|prod)/.test(what) ? 64 : 132); this.T = T; this.particles = parts;
      return this.photos[key] = url;
    }
  };
})(globalThis);
