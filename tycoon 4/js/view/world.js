// L'usine miniature posée sur le bureau. Lit la partie, ne la modifie jamais.
(function (T) {
  'use strict';
  const C = T.rgb, PI = Math.PI, BELT = 1.0;
  const GOLD = C('#f6b92f'), CREAM = C('#fff4dd'), DARK = C('#2a3138'), PCB = C('#1f8f5a'), FOAM = C('#ff9dbb'), COPPER = C('#e8b45c'), WHITE = C('#ffffff'), STEEL = C('#c9ced2'), CASE = C('#2b343b'), CLEAR = C('#e9eef0');
  const TINT = ['#ef6a3a', '#35a36c', '#f08fb0', '#4f86dc', '#f2b92e', '#8a5be0', '#2fb0aa', '#d9704e'].map(C);
  const FLAT = T.qAxis(1, 0, 0, PI / 2), SIDE = T.qAxis(0, 0, 1, PI / 2);
  const STEMS = ['#ff5b4d', '#4f86dc', '#8a5be0', '#35a36c'].map(C);

  // ---- modèles de clavier : touches en unités, centrées, mod 0 lettre, 1 modificateur, 2 accent ----
  function layout(kind) {
    const keys = [], row = (y, x, widths, tag) => widths.forEach((w, i) => { keys.push({ x: x + w / 2, z: y, w, m: tag ? tag(i, widths.length) : 0 }); x += w; });
    const ends = (i, n) => i === 0 || i === n - 1 ? 1 : 0, ones = n => Array(n).fill(1);
    let u;
    const block = (y, x) => {
      row(y, x, [...ones(13), 2], (i, n) => i === 0 ? 2 : i === n - 1 ? 1 : 0); row(y + 1, x, [1.5, ...ones(12), 1.5], ends); row(y + 2, x, [1.75, ...ones(11), 2.25], (i, n) => i === n - 1 ? 2 : i ? 0 : 1);
      row(y + 3, x, [2.25, ...ones(10), 2.75], ends); row(y + 4, x, [1.25, 1.25, 1.25, 6.25, 1.25, 1.25, 1.25, 1.25], i => i === 3 ? 0 : 1);
    };
    const nav = (y, x) => { for (let r = 0; r < 2; r++) row(y + r, x, ones(3), () => 1); row(y + 3, x + 1, [1], () => 1); row(y + 4, x, ones(3), () => 1); };
    const fn = y => { row(y, 0, [1], () => 2); for (let g = 0; g < 3; g++) row(y, 2 + g * 4.4, ones(4), () => g % 2); };
    if (kind === 'pad') { u = 0.52; for (let r = 0; r < 3; r++) row(r, 0, ones(3), i => r === 0 && i === 0 ? 2 : r === 2 ? 1 : 0); }
    else if (kind === 'forty') { u = 0.31; row(0, 0, ones(11), (i, n) => i ? ends(i, n) : 2); row(1, 0, [1.25, ...ones(8), 1.75], (i, n) => i === n - 1 ? 2 : i ? 0 : 1); row(2, 0, [1.75, ...ones(8), 1.25], ends); row(3, 0, [1.25, 1.25, 1, 4, 1, 1.25, 1.25], i => i === 3 ? 0 : 1); }
    else if (kind === 'sixty') { u = 0.235; block(0, 0); }
    else if (kind === 'tkl') { u = 0.2; fn(0); block(1.35, 0); nav(1.35, 15.4); row(0, 15.4, ones(3), () => 1); }
    else if (kind === 'full') { u = 0.168; fn(0); block(1.35, 0); nav(1.35, 15.4); row(0, 15.4, ones(3), () => 1); for (let r = 0; r < 5; r++) row(1.35 + r, 18.8, r === 0 ? ones(4) : r === 4 ? [2, 1, 1] : ones(4), (i, n) => i === n - 1 ? (r === 4 ? 2 : 1) : 0); }
    else { u = 0.245; for (const half of [0, 1]) for (let r = 0; r < 4; r++) for (let k = 0; k < 6; k++) { const out = half ? k : 5 - k; keys.push({ x: (half ? 8.6 : 0) + k + 0.5, z: r + [0, 0.12, 0.3, 0.18, 0.05, 0.05][out] * -1 + 0.3, w: 1, m: out === 5 ? 1 : r === 0 && !half && k === 0 ? 2 : 0 }); } for (const x of [5.4, 6.6, 8, 9.2]) keys.push({ x: x, z: 4.3, w: 1.1, m: x === 8 ? 2 : 1 }); }
    let x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9;
    for (const k of keys) { x0 = Math.min(x0, k.x - k.w / 2); x1 = Math.max(x1, k.x + k.w / 2); z0 = Math.min(z0, k.z); z1 = Math.max(z1, k.z + 1); }
    for (const k of keys) { k.x = (k.x - (x0 + x1) / 2) * u; k.z = (k.z + 0.5 - (z0 + z1) / 2) * u; k.w = (k.w - 0.12) * u; k.d = 0.88 * u; }
    return { keys, u, w: (x1 - x0) * u + 0.16, d: (z1 - z0) * u + 0.16 };
  }
  T.LAYOUTS = T.MODELS.map(m => layout(m.keys));

  T.World = class {
    constructor(session) {
      this.scene = new T.Scene(9000);
      this.cam = new T.Camera(0.36, 0.80);
      this.bits = []; this.time = 0; this.belt = 0; this.shake = 0;
      this.bump = {}; this.coinSpin = [0, 0, 0];
      this.auto = true; this.goal = { x: 0, z: 0, height: 20 }; this.focus = 0;
      this.drone = 0; this.first = true; this.row1 = this.row2 = 1; this.fitH = 20; this.broad = 1;
      this.bind(session);
    }
    bind(session) { this.session = session; this.floor = null; this.first = true; this.auto = true; }
    kick(key, force = 1) { this.bump[key] = { t: this.time, f: force }; }
    wob(key, freq = 24, damp = 7) { const b = this.bump[key]; if (!b) return 0; const t = this.time - b.t; if (t > 1) { delete this.bump[key]; return 0; } return Math.exp(-t * damp) * Math.cos(t * freq) * b.f; }

    // position monde d'un point du tapis
    on(hall, s, y = 1.4) { const p = T.route.at(s); return [p[0] + hall * T.HALL_PITCH, y, p[1]]; }
    stationPoint(i, hall = 0) { return this.on(hall, T.stationAt[i], 0); }

    burst(p, n, colors, speed = 5, size = 0.18, glow = 0) {
      if (!T.prefs.particles) return;
      for (let i = 0; i < n && this.bits.length < 420; i++) {
        const a = Math.random() * PI * 2, v = speed * (0.4 + Math.random() * 0.8);
        this.bits.push({ x: p[0], y: p[1], z: p[2], vx: Math.cos(a) * v * 0.7, vy: v * (0.8 + Math.random() * 0.7), vz: Math.sin(a) * v * 0.7, t: 0, life: 0.6 + Math.random() * 0.6, size: size * (0.6 + Math.random() * 0.8), c: colors[i % colors.length], e: glow, a: Math.random() * 6, w: (Math.random() - 0.5) * 14 });
      }
    }

    // ---- cadrage : toujours l'atelier entier, jusqu'au premier geste ----
    bounds() {
      const s = this.session, exit = T.route.at(s.exitTarget()), n = s.opened, row = n < T.STATIONS.length ? T.STATIONS[n].row : 2, last = T.STATIONS[Math.min(n, T.STATIONS.length - 1)];
      const lastRow = T.STATIONS[n - 1].row, x1 = lastRow || row ? 15 : Math.max(exit[0], last.x) + 3.2;
      return { x0: lastRow ? -15 : -11.5, x1: lastRow === 2 || row === 2 ? 19 : x1, z0: -12.4, z1: [-4.6, 4, 12.8][Math.max(lastRow, exit[1] > -7 ? 1 : 0)], padZ: [-5, 4, 12.8][row] };
    }
    fit(view, inset) {
      const b = this.bounds(), off = this.focus * T.HALL_PITCH, cam = this.cam, pts = [];
      for (const x of [b.x0, b.x1]) for (const z of [b.z0, Math.max(b.z1, b.padZ)]) for (const y of [0, z < -10 ? 5.4 : 1]) pts.push([x + off, y, z]);
      cam.update(view);
      let r0 = 1e9, r1 = -1e9, u0 = 1e9, u1 = -1e9;
      const d3 = (a, c) => a[0] * c[0] + a[1] * c[1] + a[2] * c[2];
      for (const p of pts) { const r = d3(p, cam.right), u = d3(p, cam.up); r0 = Math.min(r0, r); r1 = Math.max(r1, r); u0 = Math.min(u0, u); u1 = Math.max(u1, u); }
      const w = view.w - inset.left - inset.right, h = view.h - inset.top - inset.bottom, scale = Math.min(w / (r1 - r0), h / (u1 - u0), 62 * view.w / Math.max(view.w, 700) + 8);
      const cr = (r0 + r1) / 2 - (inset.left - inset.right) / 2 / scale, cu = (u0 + u1) / 2 + (inset.top - inset.bottom) / 2 / scale;
      // retour au plan du sol
      const x = cam.right[0] * cr + cam.up[0] * cu, y = cam.up[1] * cu, z = cam.right[2] * cr + cam.up[2] * cu, t = -y / cam.eye[1];
      this.fitted = { x: x + cam.eye[0] * t, z: z + cam.eye[2] * t, height: view.h / scale };
      this.fitH = view.h / scale; this.broad = Math.min(1, 1.2 * view.h / view.w);
      if (this.auto) Object.assign(this.goal, this.fitted);
    }
    pan(dx, dy) { const c = this.cam, k = 1 / c.scale, f = 1 / Math.sin(c.pitch); this.auto = false; this.goal.x -= c.right[0] * dx * k + Math.sin(c.yaw) * dy * k * f; this.goal.z -= c.right[2] * dx * k + Math.cos(c.yaw) * dy * k * f; this.clampGoal(); this.cam.x = this.goal.x; this.cam.z = this.goal.z; }
    zoom(factor, px, py) {
      this.auto = false;
      const c = this.cam, before = c.ground(px, py), h = T.clamp(this.goal.height * factor, 9, Math.max(this.fitH * 1.2, (64 + 23 * (this.session.state.halls - 1)) * this.broad)), k = h / c.height;
      this.goal.x = before[0] + (c.x - before[0]) * k; this.goal.z = before[1] + (c.z - before[1]) * k; this.goal.height = h; this.clampGoal();
    }
    clampGoal() { const g = this.goal; g.x = T.clamp(g.x, -20, 20 + (this.session.state.halls - 1) * T.HALL_PITCH); g.z = T.clamp(g.z, -20, 22); }

    update(dt, view, inset) {
      this.time += dt;
      const s = this.session, cam = this.cam;
      this.belt += s.belt * dt;
      cam.pitch = view.h > view.w ? 1.0 : 0.80;                   // en portrait, vue plus plongeante : la ligne remplit mieux la hauteur
      this.fit(view, inset);
      const k = this.first ? 1 : 1 - Math.exp(-dt * 5); this.first = false;
      cam.x += (this.goal.x - cam.x) * k; cam.z += (this.goal.z - cam.z) * k; cam.height += (this.goal.height - cam.height) * k;
      this.shake = Math.max(0, this.shake - dt * 2.6);
      const q = T.prefs.calm ? 0 : this.shake * this.shake * 0.5, x = cam.x, z = cam.z;
      cam.x += Math.sin(this.time * 71) * q; cam.z += Math.sin(this.time * 83 + 1) * q;
      cam.update(view); cam.x = x; cam.z = z;
      this.drone += ((s.droneLeft > 0 ? 1 : 0) - this.drone) * (1 - Math.exp(-dt * 2.2));
      for (let i = this.bits.length - 1; i >= 0; i--) { const b = this.bits[i]; b.t += dt; if (b.t > b.life) { this.bits.splice(i, 1); continue; } b.vy -= 20 * dt; b.x += b.vx * dt; b.y += b.vy * dt; b.z += b.vz * dt; if (b.y < 0.12 && b.vy < 0) { b.y = 0.12; b.vy *= -0.4; b.vx *= 0.6; b.vz *= 0.6; } }
    }

    build(alpha) {
      const G = this.scene, s = this.session, w = T.WORLDS[s.state.generation % T.WORLDS.length];
      G.clear(); this.w = w; this.metal = C(w.metal); this.trim = C(w.trim);
      this.kit = T.KITS.find(k => k.id === s.state.kit).c.map(C);
      G.box(0, -0.9, 0, 900, 0.6, 900, C(w.desk), 0.01, 0, 1, -1, 0.02);
      this.mat(G); this.props(G); this.bench(G);
      this.near = Array.from({ length: s.state.halls }, () => T.STATIONS.map(() => 99));
      for (const it of s.items) { const at = T.lerp(it.prev, it.s, alpha); it.view = at; const near = this.near[it.hall]; for (let i = 0; i < 8; i++) { const d = at - T.stationAt[i]; if (Math.abs(d) < Math.abs(near[i])) near[i] = d; } }
      for (let h = 0; h < s.state.halls; h++) { G.push(h * T.HALL_PITCH, 0, 0); this.hall(G, h); G.pop(); }
      for (const it of s.items) this.keyboard(G, it);
      this.pad(G);
      if (this.drone > 0.02) this.flyer(G);
      for (const b of this.bits) { const k = Math.min(1, (b.life - b.t) * 4); G.bit(b.x, b.y, b.z, b.size * k, b.size * k, b.size * k, b.c, 0.04, b.e, 1, -1, 0.5, T.qAxis(0.6, 0.64, 0.48, b.a + b.w * b.t)); }
    }

    hall(G, h) {
      const s = this.session, st = s.state, w = this.w, b = this.bounds(), grow = h === 0 ? 'floor' : 'floor' + h;
      const f = this[grow] && this.floor ? this[grow] : (this[grow] = Object.assign({}, b));
      for (const k of ['x0', 'x1', 'z0', 'z1']) f[k] += (b[k] - f[k]) * 0.09;
      const fw = f.x1 - f.x0, fd = f.z1 - f.z0, cx = (f.x0 + f.x1) / 2, cz = (f.z0 + f.z1) / 2;
      G.box(cx, -0.42, cz, fw + 0.7, 0.5, fd + 0.7, this.metal, 0.2);
      G.box(cx, -0.16, cz, fw, 0.34, fd, C(w.floor), 0.16, 0, 1, -1, 0.15);
      const line = C(w.line);
      for (let x = Math.ceil(f.x0 / 3) * 3; x < f.x1 - 0.5; x += 3) G.bit(x, 0.012, cz, 0.05, 0.02, fd - 0.5, line, 0.01, 0, 1, -1, 0);
      for (let z = Math.ceil(f.z0 / 3) * 3; z < f.z1 - 0.5; z += 3) G.bit(cx, 0.012, z, fw - 0.5, 0.02, 0.05, line, 0.01, 0, 1, -1, 0);
      this.conveyor(G);
      for (let i = 0; i < s.opened; i++) this.machine(G, h, i);
      this.collector(G, h);
    }

    conveyor(G) {
      const s = this.session, end = s.exit, belt = C(this.w.belt), rail = this.metal, frenzy = s.frenzy > 0;
      const slat = T.mix(belt, WHITE, 0.07);
      for (let d = -1.9; d < end - 0.2; d += 0.8) {
        const p = T.route.at(d + 0.4), yaw = T.route.yaw(d + 0.4);
        G.push(p[0], 0, p[1], yaw);
        G.bit(0, 0.62, 0, 0.98, 0.42, 1.7, rail, 0.05, 0, 1, -1, 0.3);
        G.bit(0, 0.84, 1.08, 0.98, 0.34, 0.2, this.trim, 0.07, frenzy ? 0.35 : 0); G.bit(0, 0.84, -1.08, 0.98, 0.34, 0.2, this.trim, 0.07, frenzy ? 0.35 : 0);
        G.pop();
      }
      for (let d = -1.4; d < end; d += 4.2) { const p = T.route.at(d), yaw = T.route.yaw(d); G.push(p[0], 0, p[1], yaw); for (const z of [-0.85, 0.85]) G.bit(0, 0.26, z, 0.3, 0.56, 0.3, rail, 0.06); G.pop(); }
      const pitch = 0.46, n0 = Math.floor(this.belt / pitch);
      for (let k = 0, d = this.belt % pitch - 1.9; d < end; d += pitch, k++) {
        const p = T.route.at(d), id = (((k - n0) % 5) + 5) % 5;
        G.bit(p[0], 0.93, p[1], 0.38, 0.12, 1.94, frenzy ? T.mix(belt, T.hue(d * 0.03 - this.time * 0.8), 0.75) : id ? belt : slat, 0.03, frenzy ? 0.5 : 0, 1, -1, 0.25, T.qAxis(0, 1, 0, T.route.yaw(d)));
      }
    }

    // edge : les flancs, dorés au quatrième palier ; le corps garde toujours la couleur de la machine
    gantry(G, col, edge, h = 3.5, len = 1.5) {
      const m = this.metal;
      G.box(0, 0.16, 0, len + 1, 0.34, 4.2, m, 0.14);
      for (const z of [-1.62, 1.62]) { G.box(0, h / 2, z, len * 0.62, h, 0.52, m, 0.14); G.box(0, h * 0.5, z + Math.sign(z) * 0.2, len * 0.36, h * 0.62, 0.2, edge, 0.08); G.box(0, h + 0.1, z * 1.06, len + 0.12, 0.84, 0.34, edge, 0.1, 0, 1, -1, 0.9); }
      G.box(0, h + 0.1, 0, len, 0.8, 4, col, 0.22, 0, 1, -1, 0.6);
    }

    machine(G, h, i) {
      const s = this.session, st = T.STATIONS[i], level = s.state.stations[i], stars = T.Session.milestones(level), near = this.near[h][i], act = T.clamp(1 - Math.abs(near) / 1.25, 0, 1);
      const p = T.route.at(T.stationAt[i]), yaw = st.row === 1 ? PI : 0, back = st.row === 1 ? 1 : -1, col = TINT[i], rich = stars >= 4, edge = rich ? GOLD : col, band = rich ? GOLD : CREAM, t = this.time;
      const pop = 1 + 0.16 * this.wob('buy' + i, 20, 6) + 0.035 * this.wob('hit' + h + i, 30, 12);
      G.push(p[0], 0, p[1], yaw, pop);
      if (i === 0) {
        const load = s.halls[h];
        G.box(0, 0.16, 0, 3, 0.34, 4.2, this.metal, 0.14);
        G.box(0, 2.5, -1.95, 2.1, 5, 0.95, this.metal, 0.2);
        for (const x of [-0.75, 0.75]) G.box(x, 2, 1.62, 0.4, 4, 0.4, this.metal, 0.12);
        G.box(0, 4.45, 0, 2.5, 1.15, 4.1, col, 0.3, 0, 1, -1, 0.65); if (rich) for (const z of [-1.5, 1.5]) G.box(0, 4.45, z, 2.62, 1.2, 0.34, GOLD, 0.1, 0, 1, -1, 0.9);
        G.can(0, 3.72 - load * 0.12, 0, 1.5, 0.7, 1.2, DARK, 0.1);
        G.can(0, 5.65, -0.2, 1.5, 1.35, 1.5, CREAM, 0.12, 0, 1.45);
        for (let k = 0; k < 9; k++) G.bit(Math.cos(k * 2.4) * 0.55, 6.28 + 0.1 * Math.sin(k * 5 + load * 9), -0.2 + Math.sin(k * 2.4) * 0.55, 0.44, 0.44, 0.44, k % 3 ? this.kit[3] : this.kit[0], 0.12);
        G.bit(0, 4.45, 2.1, 1.9, 0.26, 0.08, DARK, 0.04); G.bit(-0.92 + 0.92 * load, 4.45, 2.14, Math.max(0.05, 1.84 * load), 0.18, 0.08, C('#7dffb0'), 0.04, 0.9);
      } else if (i === 1) {
        this.gantry(G, col, edge, 3.5);
        const y = 2.95 - act * act * 1.02;
        G.can(0, (y + 3.4) / 2, 0, 0.5, 3.6 - y, 0.5, WHITE, 0.05, 0, 1, -1, 0.9);
        G.box(0, y, 0, 1.9, 0.24, 1.7, DARK, 0.08); G.box(0, y - 0.18, 0, 1.6, 0.12, 1.4, PCB, 0.03);
        for (let k = 0; k < 6; k++) G.bit(1.25, 0.55 + k * 0.17, back * 2.75, 1.5, 0.11, 1, k % 2 ? PCB : T.mix(PCB, WHITE, 0.15), 0.03);
        for (let k = 0; k < 3; k++) G.bit(-0.5 + k * 0.5, 3.6, 2.02, 0.2, 0.2, 0.1, C('#7dffb0'), 0.05, (Math.sin(t * 6 + k * 2) > 0 || act > 0.2) ? 0.9 : 0.05);
      } else if (i === 2) {
        this.gantry(G, col, edge, 3.2, 2.2);
        for (const x of [-0.62, 0.62]) { G.can(x, 2.12, 0, 1.05, 2.3, 1.05, FOAM, 0.16, 0, 1, -1, 0.1, FLAT); for (let k = 0; k < 6; k++) { const a = this.belt * 1.4 * Math.sign(x || 1) * -1 + k * PI / 3; G.bit(x + Math.cos(a) * 0.5, 2.12 + Math.sin(a) * 0.5, 0, 0.13, 0.13, 2.2, T.mix(FOAM, WHITE, 0.4), 0.05); } }
        for (let k = 0; k < 3; k++) G.can(-0.9 + k * 0.95, 0.72, back * 2.85, 0.85, 1.1, 0.85, T.mix(FOAM, WHITE, k * 0.22), 0.14);
      } else if (i === 3) {
        this.gantry(G, col, edge, 3.6, 1.7);
        for (let k = 0; k < 7; k++) { const z = -1.1 + k * 0.366, y = 2.55 - (act > 0.05 ? 0.62 * Math.max(0, Math.sin(t * 34 + k * 0.95)) : 0); G.can(0, y + 0.55, z, 0.2, 1.2, 0.2, WHITE, 0.04, 0, 1, -1, 0.9); G.bit(0, y - 0.12, z, 0.3, 0.3, 0.26, STEMS[k % 4], 0.05); }
        for (let k = 0; k < 4; k++) G.can(-0.45 + k % 2 * 0.9, 4.75, -0.8 + (k >> 1) * 1.6, 0.6, 1.3, 0.6, T.mix(STEMS[k], WHITE, 0.25), 0.14, 0, 1, -1, 0.8);
      } else if (i === 4) {
        this.gantry(G, col, edge, 3.35, 2.1);
        const jig = act * 0.05 * Math.sin(t * 60);
        G.box(jig, 4.6, 0, 2.7, 0.24, 3.3, this.metal, 0.1); G.box(jig, 3.05, 0, 1.6, 0.5, 2, DARK, 0.1, 0, 1.25);
        for (const [x, z] of [[-1.25, -1.5], [1.25, -1.5], [-1.25, 1.5], [1.25, 1.5]]) G.bit(x + jig, 5.25, z, 0.16, 1.3, 0.16, this.metal, 0.05);
        const hues = [this.kit[0], this.kit[1], this.kit[2], this.kit[0]];
        for (let k = 0; k < 26; k++) { const a = k * 2.399, r = 0.24 * Math.sqrt(k); G.bit(Math.cos(a) * r * 0.95 + jig, 5 + ((k * 7) % 5) * 0.17 + act * 0.07 * Math.sin(t * 40 + k), Math.sin(a) * r * 1.15, 0.46, 0.34, 0.46, hues[k % 4], 0.07, 0, 0.78, -1, 0.4, T.qAxis(0.6, 0.4, 0.69, k)); }
      } else if (i === 5) {
        G.box(0, 0.16, 0, 3.6, 0.34, 4.2, this.metal, 0.14);
        for (let k = 0; k < 4; k++) { const x = -1.35 + k * 0.9, c = T.hue(t * 0.22 + k * 0.13), e = 0.72 + 0.28 * act; for (const z of [-1.6, 1.6]) { G.box(x, 1.55, z, 0.42, 2.9, 0.42, DARK, 0.14); G.bit(x, 1.6, z - Math.sign(z) * 0.2, 0.2, 2.3, 0.14, c, 0.05, e); } G.box(x, 3.05, 0, 0.42, 0.44, 3.6, DARK, 0.14); G.bit(x, 2.85, 0, 0.2, 0.14, 2.8, c, 0.05, e); G.bit(x, 3.3, 0, 0.22, 0.1, 2.9, c, 0.04, e); }
        G.box(0, 3.62, 0, 1.6, 0.6, 1.4, col, 0.2); if (rich) G.box(0, 3.62, 0, 0.5, 0.66, 1.46, GOLD, 0.08, 0, 1, -1, 0.9);
      } else if (i === 6) {
        this.gantry(G, col, edge, 3.5, 2.4);
        for (let k = 0; k < 9; k++) { const x = -1.2 + k * 0.3, d = act > 0.02 ? Math.max(0, Math.sin(t * 16 - k * 0.7)) : 0; for (const z of [-0.35, 0.35]) { G.bit(x, 2.75 - d * 0.62, z, 0.14, 1.1, 0.14, WHITE, 0.04, 0, 1, -1, 0.8); G.bit(x, 2.14 - d * 0.62, z, 0.24, 0.24, 0.24, C('#ff7a6b'), 0.1); } }
        G.box(0, 2.2, back * 2.7, 2.6, 1.7, 0.4, DARK, 0.14); for (let k = 0; k < 9; k++) { const v = 0.12 + 0.95 * act * Math.abs(Math.sin(t * 13 + k * 1.7)) + 0.1 * Math.abs(Math.sin(t * 2 + k)); G.bit(-1 + k * 0.25, 1.55 + v / 2, back * 2.7 + 0.24 * (back > 0 ? 1 : 1), 0.16, v, 0.06, T.hue(0.35 + k * 0.03), 0.02, 0.85); }
      } else {
        G.box(0, 0.16, 0, 4.2, 0.34, 4.2, this.metal, 0.14);
        const lid = 0.05 * Math.max(0, this.wob('hit' + h + i, 18, 6));
        G.box(0, 2.62 + lid, 0, 3.9, 1.7, 3.5, col, 0.3, 0, 1, -1, 0.5); for (const z of [-1.55, 1.55]) G.box(0, 1, z, 3.9, 1.9, 0.44, col, 0.14);
        G.box(0, 2.66 + lid, 0, 0.6, 1.82, 3.62, band, 0.1); G.box(0, 3.5 + lid, 0, 4, 0.14, 0.6, band, 0.06);
        for (const x of [-0.5, 0.5]) G.can(x, 3.95 + lid, 0, 1, 0.34, 0.62, band, 0.14, 0, 1, -1, 0.5, T.qAxis(0, 0, 1, x > 0 ? 0.5 : -0.5));
        for (let k = 0; k < 4; k++) this.gift(G, -1.3 + (k % 2) * 1.5, 0.4 + (k >> 1) * 0.8, back * 2.9, 1.3, 0.75, 0.9, TINT[(k * 3 + 1) % 8]);
      }
      // étoiles de palier sur le socle, puis l'équipe
      for (let k = 0; k < Math.min(stars, 6); k++) G.can(-0.95 + k * 0.38, 0.2, -back * 2.16, 0.28, 0.1, 0.28, GOLD, 0.03, 0.35, 1, -1, 0.9, FLAT);
      G.pop();
      const crew = Math.min(4, stars);
      for (let k = 0; k < crew; k++) this.worker(G, p[0] + [1.55, -1.55, 0.5, -0.5][k] * (k > 1 ? 1 : 1), p[1] + (k > 1 ? 3.15 : 2.75), i * 7 + k + h * 3, act, TINT[(i + k * 2) % 8], h * 97 + i);
    }

    // Un petit employé à tête de touche
    worker(G, x, z, seed, act, col, key) {
      // quatre métiers, chacun à son rythme : 0 saute et applaudit, 1 tape au marteau, 2 porte une pièce, 3 surveille la main au front
      const job = seed % 4, busy = act > 0.1, calm = T.prefs.calm, r = 0.78 + seed * 5 % 11 * 0.045, t = this.time * r, move = calm ? 0 : 1, breath = Math.sin(t * 1.7 + seed * 2);
      const hop = move * ((job === 0 ? Math.abs(Math.sin(t * 9 + seed)) * 0.42 : job === 2 ? Math.abs(Math.sin(t * 6 + seed)) * 0.16 : 0) * act + Math.max(0, breath) * 0.05), turn = Math.sin(t * 0.8 + seed) * (job === 3 ? 0.75 : 0.35) * (calm ? 0.4 : 1);
      if (job === 2) x += move * 0.16 * Math.sin(t * 1.1 + seed);
      G.push(x, hop, z, turn + 0.2);
      for (const a of [-0.13, 0.13]) G.bit(a, 0.12, 0.02, 0.17, 0.24, 0.24, DARK, 0.06);
      G.bit(0, 0.42, 0, 0.5, 0.44, 0.36, col, 0.13);
      for (const a of [-1, 1]) {
        const arm = job === 2 ? -1.25 : !busy ? -0.2 * a + 0.12 * move * breath : job === 0 ? (Math.sin(t * 18 + seed) * 0.5 * move - 0.9) * a : job === 1 ? (a > 0 ? -1.3 + 0.85 * move * Math.sin(t * 13 + seed) : -0.25) : a > 0 ? -2.5 + 0.2 * move * Math.sin(t * 3 + seed) : -0.15;
        G.bit(a * 0.34, 0.48 + (busy && job !== 3 ? 0.1 : 0), job === 2 ? 0.14 : 0, 0.13, 0.36, 0.15, col, 0.06, 0, 1, -1, 0.3, T.qAxis(1, 0, 0, arm));
      }
      if (job === 2) G.bit(0, 0.55, 0.4, 0.42, 0.2, 0.26, TINT[(seed + 3) % 8], 0.05); else if (job === 1) { G.bit(0.34, 0.78, 0.3, 0.07, 0.07, 0.34, this.metal, 0.02); G.bit(0.34, 0.8, 0.5, 0.2, 0.16, 0.14, GOLD, 0.03); }
      G.box(0, 0.98, 0, 0.78, 0.64, 0.74, this.kit[seed % 3 === 0 ? 2 : 0], 0.12, 0, 0.8, -1, 0.5);
      const blink = Math.sin(t * 1.3 + seed * 3) > 0.985 ? 0.02 : 0.15;
      for (const a of [-0.15, 0.15]) G.bit(a, 0.97, 0.36, 0.1, blink, 0.06, DARK, 0.03);
      G.pop();
    }
    gift(G, x, y, z, w, h, d, col) { G.box(x, y, z, w, h, d, col, 0.08, 0, 1, -1, 0.5); G.bit(x, y, z, w * 0.16, h + 0.03, d + 0.03, CREAM, 0.03); G.bit(x, y, z, w + 0.03, h + 0.03, d * 0.2, CREAM, 0.03); }

    collector(G, h) {
      const s = this.session, p = T.route.at(s.exit), yaw = T.route.yaw(s.exit), t = this.time, hit = this.wob('sale' + h, 22, 7), glow = 0.55 + 0.4 * Math.max(0, hit);
      G.push(p[0], 0, p[1], yaw, 1 + 0.06 * hit);
      const g = C('#5dffa8');
      G.box(1.1, 0.42, 0, 3, 0.86, 3.4, this.metal, 0.24); G.box(1.1, 0.9, 0, 2.6, 0.16, 3, GOLD, 0.07, 0, 1, -1, 0.9);
      G.can(1.1, 0.99, 0, 2.3, 0.06, 2.5, DARK, 0.02); G.can(1.1, 1.01, 0, 2.1, 0.06, 2.3, g, 0.02, glow * 0.75);
      for (const z of [-1.62, 1.62]) { G.box(1.1, 1.7, z, 0.5, 2.4, 0.42, this.metal, 0.14); G.bit(0.83, 1.7, z, 0.08, 1.8, 0.16, g, 0.03, glow); }
      G.box(1.1, 2.95, 0, 0.7, 0.5, 3.8, GOLD, 0.18, 0, 1, -1, 0.9);
      this.coinSpin[h] += 0.02 + 0.3 * Math.max(0, hit);
      G.push(1.1, 4.15 + 0.12 * Math.sin(t * 2.4) + 0.35 * Math.max(0, hit), 0, this.coinSpin[h]);
      G.can(0, 0, 0, 1.5, 0.26, 1.5, GOLD, 0.09, 0.12, 1, -1, 1, FLAT); G.can(0, 0, 0, 1.08, 0.32, 1.08, T.mix(GOLD, WHITE, 0.35), 0.05, 0.15, 1, -1, 1, FLAT);
      G.bit(0, 0, 0, 0.46, 0.46, 0.4, GOLD, 0.08, 0.1); G.pop(); G.pop();
    }

    keyboard(G, it) {
      const s = this.session, L = T.LAYOUTS[it.model], at = it.view, p = T.route.at(at), t = this.time, S = T.stationAt, gone = T.clamp((s.exit - at) / 1.5, 0, 1);
      let y = BELT, size = 0.25 + 0.75 * gone;
      if (it.age < T.DROP_TIME) { const k = it.age / T.DROP_TIME; y += 2.3 * (1 - k * k); }
      const since = it.hit === undefined ? 9 : t - it.hit, sq = since < 0.6 ? 1 - 0.28 * Math.exp(-since * 9) * Math.cos(since * 26) : 1;
      G.push(p[0] + it.hall * T.HALL_PITCH, y - (1 - gone) * 0.5, p[1], T.route.yaw(at), size);
      const gold = it.gold, tone = c => gold ? T.mix(GOLD, c, 0.12) : c, e = gold ? 0.16 + 0.1 * Math.sin(t * 8) : 0, gl = gold ? 1 : 0.45;
      if (it.parts & 128) { this.gift(G, 0, 0.42, 0, Math.min(3.6, L.w + 0.35), 0.84, L.d + 0.3, tone(TINT[it.id % 8])); for (const x of [-0.24, 0.24]) G.can(x, 0.95, 0, 0.5, 0.2, 0.34, CREAM, 0.08, 0, 1, -1, 0.5, T.qAxis(0, 0, 1, x > 0 ? 0.5 : -0.5)); G.pop(); return; }
      const lit = at - S[5], H = 0.26 * sq;
      G.box(0, H / 2, 0, L.w, H, L.d, tone(this.kit[3]), 0.07, e, 1, -1, gl); if (!(it.parts & 2)) G.bit(0, H, 0, L.w - 0.14, 0.03, L.d - 0.14, tone(T.mix(this.kit[3], DARK, 0.22)), 0.02);
      if (lit > -L.w / 2 && s.opened > 5) { const n = 6; for (let k = 0; k < n; k++) { const x = -L.w / 2 + (k + 0.5) * L.w / n; if (lit + x > 0) G.bit(x, 0.05, 0, L.w / n, 0.07, L.d + 0.1, T.hue(t * 0.35 + x * 0.16), 0.02, 0.95); } }
      let top = H;
      if (it.parts & 2) { G.bit(0, top + 0.02, 0, L.w - 0.12, 0.05, L.d - 0.12, PCB, 0.02); top += 0.045; }
      if (it.parts & 4) { G.bit(0, top + 0.025, 0, L.w - 0.12, 0.06, L.d - 0.12, FOAM, 0.02, 0, 1, -1, 0.1); top += 0.05; }
      const sw = s.opened > 3 && at + L.w / 2 > S[3], cap = s.opened > 4 && at + L.w / 2 > S[4], test = s.opened > 6 ? at - S[6] : -99, u = L.u;
      // avant les switches, chaque touche à venir a déjà sa place : un clavier se reconnaît dès le boîtier nu
      const pcb = it.parts & 2, foam = it.parts & 4, well = tone(foam ? T.mix(FOAM, DARK, 0.3) : pcb ? COPPER : T.mix(this.kit[3], DARK, 0.62)), hole = foam ? 0.6 : pcb ? 0.42 : 0.74, pads = pcb && !foam;
      for (const key of L.keys) {
        const a = at + key.x, fall = a - S[4];
        if (!sw || a < S[3]) { G.bit(key.x, top + 0.02, key.z, pads ? u * hole : key.w * hole, 0.03, key.d * hole, well, 0.01, 0, 1, -1, pads ? 0.9 : 0.1); continue; }
        if (!cap || fall < 0) { G.bit(key.x, top + 0.05, key.z, u * 0.52, 0.12, u * 0.52, gold ? GOLD : STEMS[it.model % 4], 0.02); continue; }
        const lift = fall < 0.85 ? (1 - fall / 0.85) ** 2 * 1.25 : 0, dip = Math.abs(test) < 1.6 ? Math.max(0, Math.sin(t * 16 - key.x * 2.4 + key.z)) * 0.07 : 0;
        const c = tone(this.kit[key.m]), on = lit + key.x > 0 && s.opened > 5;
        G.bit(key.x, top + 0.075 + lift - dip, key.z, key.w, 0.17, key.d, on && !gold ? T.mix(c, T.hue(t * 0.35 + key.x * 0.16), 0.28) : c, 0.03, on ? 0.12 : e, 0.8, -1, gl);
      }
      if (it.parts & 64) G.can(L.w / 2 - 0.14, top + 0.24, -L.d / 2 + 0.1, 0.34, 0.07, 0.34, GOLD, 0.03, 0.3, 1, -1, 1);
      G.pop();
      if (gold && Math.random() < 0.25) this.burst([p[0] + it.hall * T.HALL_PITCH + (Math.random() - 0.5) * L.w, y + 0.6, p[1]], 1, [GOLD, CREAM], 2.2, 0.12, 0.8);
    }

    // Socle de la prochaine machine
    pad(G) {
      const s = this.session, n = s.opened;
      if (n >= T.STATIONS.length) return;
      const p = this.stationPoint(n), ok = s.state.coins >= T.STATIONS[n].open || s.unlimited, t = this.time, c = ok ? C('#5dffa8') : T.mix(TINT[n], CREAM, 0.35), k = ok ? 1 + 0.05 * Math.sin(t * 6) : 1;
      G.can(p[0], -0.18, p[2], 4.5, 0.5, 4.5, this.metal, 0.16); G.can(p[0], 0.08, p[2], 4.1 * k, 0.12, 4.1 * k, c, 0.05, ok ? 0.6 : 0); G.can(p[0], 0.12, p[2], 3.4 * k, 0.12, 3.4 * k, C(this.w.floor), 0.05);
    }

    flyer(G) {
      const t = this.time, k = this.drone, [x, y, z] = this.dronePoint();
      G.push(x, y, z, 0.4 + Math.sin(t * 0.7) * 0.2); G.turn(T.qAxis(0, 0, 1, Math.sin(t * 1.9) * 0.07));
      G.box(0, 0, 0, 1.5, 0.55, 1.1, CREAM, 0.24, 0, 1, -1, 0.7); G.box(0, 0.1, 0.5, 0.8, 0.26, 0.2, C('#2fd0c8'), 0.08, 0.6);
      for (const a of [-1, 1]) for (const b of [-1, 1]) { G.bit(a * 0.95, 0.12, b * 0.75, 0.9, 0.12, 0.14, this.metal, 0.05, 0, 1, -1, 0.4, T.qAxis(0, 1, 0, -a * b * 0.65)); G.can(a * 1.25, 0.3, b * 1, 0.2, 0.3, 0.2, this.metal, 0.05); G.bit(a * 1.25, 0.48, b * 1, 1.3, 0.04, 0.12, DARK, 0.02, 0, 1, -1, 0.4, T.qAxis(0, 1, 0, t * 40 * a)); }
      for (const a of [-0.45, 0.45]) G.bit(a, -0.55, 0, 0.05, 0.8, 0.05, DARK, 0.02);
      this.gift(G, 0, -1.4, 0, 1.5, 1.1, 1.3, C('#22b8c9'));
      G.pop(); G.pop();
    }
    dronePoint() { const b = this.bounds(), t = this.time, k = this.drone; return [T.lerp(b.x0 - 24, (b.x0 + b.x1) / 2 + 1, k) + Math.sin(t * 0.9) * 0.5, T.lerp(16, 7.2, k) + Math.sin(t * 2.1) * 0.25, b.z0 + 1.5]; }

    // Tapis de coupe quadrillé : le bureau n'est jamais une surface vide, même au zoom le plus large
    mat(G) {
      const x0 = -64, x1 = 64 + (this.session.state.halls - 1) * T.HALL_PITCH, z0 = -34, z1 = 60, mat = T.mix(C(this.w.desk), C(this.w.mat), 0.16), thin = T.mix(mat, WHITE, 0.07), bold = T.mix(mat, WHITE, 0.17);
      G.box((x0 + x1) / 2, -0.57, (z0 + z1) / 2, x1 - x0, 0.14, z1 - z0, mat, 0.05, 0, 1, -1, 0.04);
      for (let x = x0 + 4, k = 1; x < x1; x += 4, k++) G.bit(x, -0.495, (z0 + z1) / 2, k % 5 ? 0.07 : 0.16, 0.02, z1 - z0 - 2, k % 5 ? thin : bold, 0.005, 0, 1, -1, 0);
      for (let z = z0 + 2, k = 0; z < z1; z += 4, k++) G.bit((x0 + x1) / 2, -0.495, z, x1 - x0 - 2, 0.02, k % 5 ? 0.07 : 0.16, k % 5 ? thin : bold, 0.005, 0, 1, -1, 0);
    }

    // ---- pièces du métier, à taille réelle ----
    // Un switch : boîtier, capot clair, tige en croix de la couleur du ressenti
    switch(G, x, z, stem, yaw, k = 1) {
      if (k < 0.02) return; G.push(x, -0.5, z, yaw, k); G.box(0, 0.75, 0, 3.7, 1.5, 3.7, CASE, 0.2); G.box(0, 2, 0, 3.4, 1.2, 3.4, CLEAR, 0.25, 0, 0.78, -1, 0.9);
      G.bit(0, 2.95, 0, 1.5, 0.9, 1.5, stem, 0.12); G.bit(0, 3.6, 0, 1.15, 0.7, 0.36, stem, 0.06); G.bit(0, 3.6, 0, 0.36, 0.7, 1.15, stem, 0.06); G.pop();
    }
    screw(G, x, z, yaw, k = 1) { if (k < 0.02) return; G.push(x, -0.5, z, yaw, k); G.can(0, 0.35, 0, 1.5, 0.7, 1.5, STEEL, 0.2, 0, 1, -1, 1); G.bit(0, 0.7, 0, 1, 0.06, 0.2, CASE, 0.02); G.bit(0, 0.7, 0, 0.2, 0.06, 1, CASE, 0.02); G.pop(); }
    loose(G, x, z, glyph, c, yaw, k = 1) { if (k < 0.02) return; G.push(x, -0.5, z, yaw, k); G.box(0, 1.3, 0, 3.9, 2.6, 3.9, c, 0.4, 0, 0.76, glyph, 0.5); G.pop(); }

    // L'établi autour du plateau. Ce qui se trouve sur une future rangée s'efface avant que le plateau ne s'étende.
    bench(G) {
      const n = this.session.opened, halls = this.session.state.halls, many = halls > 1, m = this.kit, x2 = (halls - 1) * T.HALL_PITCH;
      this.row1 += ((n < 3 && !many ? 1 : 0) - this.row1) * 0.14; this.row2 += ((n < 5 && !many ? 1 : 0) - this.row2) * 0.14; const a1 = this.row1, a2 = this.row2;
      // devant : switches, touches et vis en attente de montage
      this.switch(G, -10.2, -1.8, C('#e2504a'), 0.25, a1); this.switch(G, -6.2, 0.2, C('#3f9be0'), -0.35, a1); this.loose(G, -10.4, 3.6, 7, m[2], 0.4, a1); this.screw(G, -7, -2.9, 0.4, a1); this.screw(G, -2.2, -2.7, 1.1, a1); this.loose(G, 6.2, 1.2, 14, m[0], -0.3, a1); this.switch(G, 11.4, -0.6, C('#8a5a3c'), 0.5, a1); this.screw(G, 1.8, 2.4, 0.2, a1);
      this.switch(G, -12.2, 9.4, C('#f2b92e'), -0.2, a2); this.loose(G, -5.6, 7.4, 11, m[1], 0.2, a2); this.switch(G, 0.4, 9.2, C('#7a6bd8'), 0.6, a2); this.screw(G, 5.4, 7.2, 0.8, a2); this.loose(G, 11.4, 8.4, 3, m[0], -0.5, a2);
      // derrière : le circuit d'un vrai clavier, avec ses emplacements de switches
      const pad = C('#e9c46a'), hole = C('#1f5a41'); G.push(3.6, -0.5, -20.4, 0.06); G.box(0, 0.2, 0, 21, 0.4, 11.4, C('#2f7d5b'), 0.12, 0, 1, -1, 0.7);
      for (let r = 0; r < 2; r++) for (let c = 0; c < 4; c++) { const x = -7.6 + c * 5 + r * 0.8, z = -2.6 + r * 5; G.bit(x, 0.42, z, 3.9, 0.06, 3.9, hole, 0.02); G.can(x, 0.46, z, 1.2, 0.08, 1.2, CASE, 0.02); G.can(x - 1.2, 0.46, z - 0.9, 0.6, 0.1, 0.6, pad, 0.02, 0, 1, -1, 1); G.can(x + 0.8, 0.46, z - 1.4, 0.6, 0.1, 0.6, pad, 0.02, 0, 1, -1, 1); }
      for (let c = 0; c < 9; c++) G.bit(-8.8 + c * 2.2, 0.42, 5.2, 1.3, 0.06, 0.18, pad, 0.02); G.pop();
      this.switch(G, -4, -22.6, C('#e2504a'), 0.06); this.switch(G, 1, -22.9, C('#e2504a'), 0.06); this.loose(G, -3, -17.6, 19, m[0], 0.06); this.screw(G, -9.6, -16.2, 0.5); this.screw(G, 16.2, -16.6, 0.9);
      // câble enroulé
      G.push(-17.4, -0.5, -21.6); const cord = T.mix(this.trim, CASE, 0.12); for (let k = 0; k < 3; k++) for (let i = 0; i < 18; i++) { const a = i * PI / 9 + k * 0.4, q = 3.6 + (k === 1 ? 0.5 : 0); G.bit(Math.cos(a) * q, 0.45 + k * 0.62, Math.sin(a) * q, 0.8, 0.8, 1.5, cord, 0.3, 0, 1, -1, 0.4, T.qAxis(0, 1, 0, -a)); }
      G.box(4.9, 0.6, 3.4, 1.5, 0.8, 3.4, CASE, 0.2, 0, 1, -1, 0.4, T.qAxis(0, 1, 0, 0.5)); G.bit(5.9, 0.6, 5.4, 0.9, 0.4, 1.4, STEEL, 0.1, 0, 1, -1, 1, T.qAxis(0, 1, 0, 0.5)); G.pop();
      // au large : règle, tournevis, pince, et le clavier fini au fond du bureau
      G.push(2, -0.5, 24, -0.05); G.box(0, 0.2, 0, 62, 0.4, 6, STEEL, 0.08, 0, 1, -1, 0.9); for (let k = 0; k <= 60; k++) G.bit(-30 + k, 0.42, k % 5 ? -2.4 : -2, 0.12, 0.03, k % 5 ? 1 : 1.8, CASE, 0.01); G.pop();
      G.push(-36, -0.5, -4, 0.25); G.can(0, 1.8, 9, 3.4, 15, 3.4, C('#e2504a'), 0.7, 0, 1, -1, 0.6, FLAT); G.can(0, 1.8, 0.6, 2.2, 2.4, 2.2, CASE, 0.2, 0, 1, -1, 0.4, FLAT); G.can(0, 1.8, -8.4, 1, 16, 1, STEEL, 0.2, 0, 1, -1, 1, FLAT); G.pop();
      G.push(36 + x2, -0.5, 24, -0.4); for (const q of [-1, 1]) G.bit(q * 1.1, 0.8, -4, 0.9, 0.5, 30, STEEL, 0.15, 0, 1, -1, 1, T.qAxis(0, 1, 0, q * 0.055)); G.box(0, 0.8, 11.4, 2.6, 0.9, 3, STEEL, 0.3, 0, 1, -1, 1); G.pop();
      this.switch(G, 33 + x2, -22, C('#3f9be0'), 0.4); this.switch(G, 39 + x2, -17, C('#e2504a'), -0.3); this.switch(G, 37 + x2, 6, C('#f2b92e'), 0.2); this.front(G, m, x2);
      G.push(6 + x2 / 2, -0.6, -48, 0); G.box(0, 1.6, 0, 84, 3.2, 27, this.metal, 1); for (let r = 0; r < 4; r++) for (let c = 0; c < 15; c++) { if (r === 3 && c > 3 && c < 10) { if (c === 4) G.box(-37.8 + 6.5 * 5.4, 3.9, 9, 31.6, 2.6, 5, m[1], 0.5, 0, 0.94, -1, 0.5); continue; } G.box(-37.8 + c * 5.4, 3.9, -9 + r * 6, 5, 2.6, 5, r === 1 && c === 14 ? m[2] : c === 0 || c > 12 ? m[1] : m[0], 0.5, 0, 0.78, -1, 0.5); } G.pop();
    }

    // Au premier plan, derrière la règle : casier de tri, colis prêts à partir et, avec les halls, un clavier fini puis une plaque de switches
    front(G, m, x2) {
      G.push(-17, -0.5, 37, 0.1); G.box(0, 0.3, 0, 34, 0.6, 15, CASE, 0.3); for (const q of [-1, 0, 1]) G.box(0, 1.3, q * 7.2, 34, 2, 0.6, this.metal, 0.2); for (let q = 0; q <= 5; q++) G.box(-16.7 + q * 6.68, 1.3, 0, 0.6, 2, 14.6, this.metal, 0.2);
      for (let b = 0; b < 10; b++) { const c = b % 4 === 3 ? TINT[b % 8] : m[b * 2 % 3], x = -13.4 + b % 5 * 6.68, z = b < 5 ? -3.6 : 3.6; for (let k = 0; k < 5; k++) { const a = k * 2.399 + b, r = k ? 1.55 : 0; G.bit(x + Math.cos(a) * r, 1.2 + (k ? k % 2 * 0.35 : 1.1), z + Math.sin(a) * r, 2, 1.5, 2, c, 0.25, 0, 0.78, -1, 0.5, T.qAxis(0.3, 0.9, 0.3, a)); } } G.pop();
      G.push(21 + x2, -0.5, 39, -0.25); this.gift(G, 0, 2, 0, 9, 4, 7, TINT[6]); this.gift(G, -0.6, 5.4, 0.3, 6.6, 2.8, 5, TINT[0]); this.gift(G, 8.6, 1.6, 1.6, 6, 3.2, 6, TINT[4]); this.gift(G, 5, 1.2, 7.4, 7.4, 2.4, 4.4, TINT[3]); G.can(-7.6, 0.9, 4.6, 4.4, 1.8, 4.4, C('#d8a861'), 0.3); G.can(-7.6, 1, 4.6, 2.6, 1.84, 2.6, CASE, 0.1); G.pop();
      const halls = this.session.state.halls;
      if (halls > 1) { G.push(25, -0.5, 38, -0.12); G.box(0, 0.8, 0, 27, 1.6, 11, m[3], 0.5); for (let r = 0; r < 4; r++) for (let c = 0; c < 11; c++) { if (r === 3 && c > 2 && c < 8) { if (c === 3) G.bit(0, 2, 3.75, 11.6, 1.3, 2.1, m[0], 0.25, 0, 0.9, -1, 0.5); continue; } G.bit(-12 + c * 2.4, 2, -3.75 + r * 2.5, 2.1, 1.3, 2.1, r === 0 && c === 0 || r === 2 && c === 10 ? m[2] : c === 0 || c === 10 || r === 3 ? m[1] : m[0], 0.25, 0, 0.78, -1, 0.5); } G.pop(); }
      if (halls > 2) { G.push(63, -0.5, 38, 0.1); G.box(0, 0.4, 0, 25, 0.8, 12, FOAM, 0.3, 0, 1, -1, 0.1); for (let k = 0; k < 18; k++) this.switch(G, -10 + k % 6 * 4, -3.9 + (k / 6 | 0) * 3.9, STEMS[(k + (k / 6 | 0)) % 4], 0, 0.72); G.pop(); }
    }

    // Le bureau à l'échelle humaine autour de la miniature
    props(G) {
      const w = this.w, m = this.kit, cream = CREAM, x2 = (this.session.state.halls - 1) * T.HALL_PITCH;
      G.push(-25, -0.6, -13); G.can(0, 4.2, 0, 8.4, 8.4, 8.4, cream, 0.5, 0, 1.06, -1, 0.8); G.can(0, 8.3, 0, 7.6, 0.4, 7.6, C('#5b3520'), 0.1, 0, 1, -1, 0.9); for (let k = 0; k < 7; k++) { const a = -PI / 2 + k * PI / 6; G.can(-4.2 - Math.cos(a) * 2, 4.4 + Math.sin(a) * 2.3, 0, 1, 1.5, 1, cream, 0.4, 0, 1, -1, 0.8, T.qAxis(0, 0, 1, a)); } G.bit(0, 4, 4.3, 3, 2.6, 0.3, C(w.trim), 0.1);
      if (!T.prefs.calm) for (let k = 0; k < 5; k++) { const f = (this.time * 0.22 + k / 5) % 1; G.bit(Math.sin(f * 5 + k) * 1.2, 8.8 + f * 5, 0, 0.7 * (1 - f), 0.7 * (1 - f), 0.7 * (1 - f), WHITE, 0.35, 0.25); }
      G.pop();
      G.push(-24, -0.6, 6, 0.35); G.can(0, 0.55, 0, 1.1, 17, 1.1, C('#f2b92e'), 0.12, 0, 1, -1, 0.5, FLAT); G.can(0, 0.55, 9.2, 1.1, 1.4, 1.1, C('#f3d9b0'), 0.05, 0, 0.15, -1, 0.2, FLAT); G.can(0, 0.55, -9, 1.14, 1.1, 1.14, C('#c9ced2'), 0.05, 0, 1, -1, 0.9, FLAT); G.can(0, 0.55, -10, 1.1, 1.1, 1.1, C('#ef7f8c'), 0.3, 0, 1, -1, 0.2, FLAT); G.pop();
      const cap = (x, z, k, c, yaw) => { G.push(x, -0.6, z, yaw); G.box(0, 1.7, 0, 5, 3.4, 5, c, 0.5, 0, 0.76, k, 0.5); G.pop(); };
      cap(-20, 17, 8, m[2], 0.5); cap(25 + x2, 14, 16, m[0], -0.4); cap(24.5 + x2, -14, 24, m[1], 0.3); cap(27 + x2, -7, 10, m[2], -0.7);
      cap(19.5, -23.5, 12, m[0], 0.2); cap(26, -28, 14, m[1], -0.15);
      G.push(-11, -0.6, -27.6, 0.3); G.can(0, 2.2, 0, 6, 4.4, 6, C('#d9704e'), 0.3, 0, 1.18, -1, 0.3); G.can(0, 4.3, 0, 6.2, 0.4, 6.2, C('#5a3d2b'), 0.1); for (let k = 0; k < 13; k++) { const a = k * 2.4, l = 2.6 + (k % 4) * 0.9; G.box(Math.cos(a) * l * 0.55, 6 + (k % 3) * 1.2, Math.sin(a) * l * 0.55, 1.1, l * 1.7, 0.4, T.mix(C('#3f9b5c'), C('#8fce6a'), (k % 5) / 5), 0.2, 0, 0.35, -1, 0.3, T.qMul(T.qAxis(0, 1, 0, -a), T.qAxis(0, 0, 1, -0.55))); } G.pop();
      G.push(24 + x2, -0.6, 3, -0.15); [['#ffe27a', 0], ['#ff9eb5', 0.35], ['#9fe3d4', 0.7]].forEach(([c, y], k) => G.box(k * 0.4, 0.2 + y, k * 0.3, 6.4, 0.3, 6.4, C(c), 0.05, 0, 1, -1, 0.05, T.qAxis(0, 1, 0, k * 0.12))); G.pop();
    }
  };
})(globalThis.T = globalThis.T || {});
