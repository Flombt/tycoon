// Assemble la partie : horloge, gestes, sauvegardes, profils.
(function (g) {
  const O = g.O, S = O.SITE, HZ = O.HZ, W = O.Wallet, I = O.ICONS, $ = id => document.getElementById(id), now = () => Math.floor(Date.now() / 1000);
  const memory = {}; let disk; try { disk = g.localStorage; disk.getItem('x'); } catch (e) { disk = { getItem: k => memory[k] || null, setItem: (k, v) => { memory[k] = v; }, removeItem: k => { delete memory[k]; } }; }

  class App {
    constructor() {
      const calm = g.matchMedia && matchMedia('(prefers-reduced-motion: reduce)').matches;
      this.opt = { name: 'Orbitri', music: .4, effects: .7, calm, big: false, particles: true, unlimited: false, offers: true };
      try { const o = JSON.parse(disk.getItem('orbitri.reglages') || '{}'); for (const k in this.opt) if (typeof o[k] === typeof this.opt[k]) this.opt[k] = o[k]; } catch (e) { /* réglages illisibles : valeurs d'origine */ }
      this.stage = new O.Stage($('scene')); this.world = new O.World(this.stage); this.cam = new O.Camera(); this.over = new O.Overlay($('over')); this.sound = new O.Sound(); this.showcase = false;
      this.start(); this.hud = new O.Hud(this); this.apply(); this.gestures();
      addEventListener('resize', () => this.resize()); this.resize(); $('hud').hidden = false; this.hud.update();
      if (this.store.lost) this.hud.toast('<span>Sauvegarde illisible : nouvelle partie</span>');
      document.addEventListener('visibilitychange', () => { this.sound.sleep(document.hidden); if (document.hidden) this.save(); else { this.last = performance.now(); this.back(); } });
      addEventListener('pagehide', () => this.save());
      $('scene').addEventListener('webglcontextlost', e => { e.preventDefault(); this.lost = true; this.save(); $('halt').hidden = false; $('halt').innerHTML = '<div>L’affichage 3D s’est interrompu.<br><br><button class="act" onclick="location.reload()">Relancer</button></div>'; });
      this.last = performance.now(); this.acc = 0; this.sec = 0; this.slow = 0; this.quarter = 0; this.elapsed = 0; requestAnimationFrame(t => this.frame(t)); if (this.game.state.wallet.base) this.open('retour');
    }
    // Deux profils : la partie normale et la partie « argent illimité ».
    start() { this.store = new O.Store(disk, this.opt.unlimited ? 'orbitri.essai' : 'orbitri.jeu'); this.game = this.store.load(s => new O.Session(S, s)) || new O.Session(S); this.game.unlimited = this.opt.unlimited; this.game.absence(now()); this.enter(); }
    enter() { this.world.bind(this.game); this.over.floats.length = 0; this.limits(); }
    limits() { const f = S.floors.slice(0, this.game.state.zones); this.cam.bounds([Math.min(...f.map(r => r[0])) - 8, -8, Math.max(...f.map(r => r[2]), S.pads[this.game.state.pads.length - 1]) + 1, Math.max(...f.map(r => r[3])) + 2]); }
    back() { if (this.showcase) return; this.game.absence(now()); if (this.game.state.wallet.base && !this.hud.page) this.open('retour'); }
    save() { if (this.showcase) return true; this.game.state.utc = Math.max(this.game.state.utc, now()); return this.saved = this.store.save(this.game.state); }
    keep() { try { disk.setItem('orbitri.reglages', JSON.stringify(this.opt)); } catch (e) { /* rien à faire de plus */ } }
    apply() { const o = this.opt, c = document.documentElement.classList; c.toggle('big', o.big); c.toggle('calm', o.calm); this.world.calm = o.calm; this.world.name = o.name; this.world.particles = o.particles; this.sound.music = o.music; this.sound.effects = o.effects; this.sound.levels(); this.game.state.wallet.quiet = !o.offers; }
    option(k, v) { if (k === 'name') v = v.replace(/\s+/g, ' ').trimStart().slice(0, 18) || 'Orbitri'; this.opt[k] = v; this.keep(); this.apply(); }
    resize() { const w = innerWidth, h = innerHeight, r = Math.min(2, devicePixelRatio || 1) * (this.thin || 1); this.w = w; this.h = h; this.stage.size(w, h, r); this.over.size(w, h, Math.min(2, devicePixelRatio || 1)); this.cam.size(w, h); if (this.hud && this.hud.page && this.hud.page.name === 'fiche') this.frameIt(this.hud.page.what); }

    // ------------------------------------------------------------- horloge
    frame(t) {
      requestAnimationFrame(q => this.frame(q)); if (this.lost) return; const gap = (t - this.last) / 1000; this.last = t; const dt = Math.max(0, Math.min(.27, gap));
      this.elapsed += dt; this.acc += dt * HZ; let n = 0; while (this.acc >= 1 && n < 8) { this.game.step(); this.acc--; n++; } if (this.acc >= 1) this.acc = 0;
      this.events(); this.cam.step(dt); this.sec += dt; if (this.sec >= 1) { this.sec -= 1; this.second(); }
      this.world.draw(this.acc, this.elapsed, dt, this.hud.page && this.hud.page.name === 'fiche' ? this.hud.page.what : null);
      this.stage.render(this.cam, this.world.look, this.elapsed, this.opt.calm ? 0 : 1);
      this.over.draw(this.cam, this.world.dials(), this.hint(), dt, this.opt.big, this.opt.calm, this.hud.blocks()); this.hud.money(dt); this.quarter += dt; if (this.quarter > .25) { this.quarter = 0; this.hud.update(); } this.sound.open = this.game.openCount; this.sound.tick(); this.pace(gap);
    }
    // Une machine lente garde la fluidité en réduisant la finesse, jamais la simulation.
    pace(gap) { if (gap > .2) return; this.slow = this.slow * .97 + gap * .03; if (this.elapsed > (this.paced || 4) && this.slow > .027 && (this.thin || 1) > .55) { this.thin = (this.thin || 1) * .8; this.paced = this.elapsed + 4; this.resize(); } }
    second() {
      const s = this.game.state; if (this.showcase) return; s.utc = Math.max(s.utc, now()); W.second(s.wallet, s.utc); if (!this.hud.page) W.mapSecond(s.wallet, s.sorted > 25 && !s.wreck && this.opt.offers); this.beat = (this.beat || 0) + 1; if (this.beat % 15 === 0) this.save();
    }
    events() {
      const E = this.game.events, V = this.world; if (!E.length) return; const list = E.splice(0);
      for (const e of list) {
        V.event(e); const s = this.sound; if (e.type === 'made') s.play('made', e.t); else if (e.type === 'scan') s.play('scan');
        else if (e.type === 'launch') { this.over.float([S.pads[e.i], 3.8, O.PAD_Z], '+' + O.num(e.cash)); s.play('launch'); }
        else if (e.type === 'built') s.play('built'); else if (e.type === 'zone') { s.play('zone'); this.limits(); }
        else if (e.type === 'goal') { s.play('goal'); const o = S.goals[e.i]; this.hud.toast(`<span class="tick">${I.check}</span><span>${o.text}<small>${I.coin}+${O.num(o.reward)}</small></span>`); }
        else if (e.type === 'find') { s.play('find'); if (e.first) this.hud.toast(`<img src="${V.photo('find' + e.f, 0)}" alt=""><span>${S.finds[e.f].name}<small>${I.gem}+2</small></span>`); }
        else if (e.type === 'season') { this.limits(); this.cam.recenter(true); s.play('zone'); }
      }
    }

    // ------------------------------------------------------------- actions
    open(name, more) { this.hud.open(Object.assign({ name }, more)); }
    inspect(what) { const s = this.game.state; if (s.hint === 1) s.hint = 2; this.open('fiche', { what }); this.frameIt(what); }
    frameIt(what) { const b = this.world.whole(what); if (b) this.cam.focus(b, this.hud.free(this.w, this.h), this.opt.calm); this.cam.moved = true; }
    closed() { this.chosen = null; }
    get lead() { return this.game.state.hint === 2 && !this.showcase; }
    purchase(q) {
      if (!q || q.reason || !this.game.buy(q)) return false; const s = this.game.state; if (s.hint === 2) s.hint = 3; else if (s.hint === 3 && q.kind === 'level') s.hint = 4; this.sound.play('buy'); this.save();
      if (q.kind === 'zone') { this.hud.close(); const f = S.floors[q.level]; this.cam.moved = true; this.cam.focus([f[0], 0, f[1], f[2], 2, f[3]], this.hud.free(this.w, this.h), this.opt.calm); }
      else if (q.kind === 'level' && typeof q.what === 'number' && !q.level) { this.hud.close(); this.cam.focus(this.world.whole(q.what), this.hud.free(this.w, this.h), this.opt.calm); this.cam.moved = true; }
      return true;
    }
    act(a, d) {
      const G = this.game, w = G.state.wallet;
      switch (a) {
        case 'close': this.hud.close(); break; case 'center': this.cam.recenter(this.opt.calm); break;
        case 'usine': if (G.state.hint === 3) G.state.hint = 4; this.open(a); break; case 'boost': case 'gems': case 'reglages': case 'epave': case 'orbite': case 'aide': case 'effacer': this.savedNow = false; this.open(a); break;
        case 'carnet': this.open(a, { tab: '' }); break; case 'sure': this.open('orbite', { sure: true }); break;
        case 'double': if (G.buyBoost(this.hud.pages.boostQuote)) { this.sound.play('built'); this.save(); } this.hud.render(); break;
        case 'gift': if (W.gift(w)) { this.sound.play('find'); this.save(); } this.hud.update(); break;
        case 'swap': if (G.exchange(+d.k, this.hud.pages.rate)) { this.sound.play('buy'); this.save(); } this.hud.update(); break;
        case 'take': if (G.collect(w.ticket, +d.times)) { this.sound.play('goal'); this.save(); this.hud.close(); } break;
        case 'tow': if (G.callWreck()) { this.hud.close(); this.save(); this.cam.focus([-12, 0, -2, -4, 3, 7], this.hud.free(this.w, this.h), this.opt.calm); this.cam.moved = true; } else this.hud.close(); break;
        case 'hush': W.dismiss(w); this.hud.update(); break;
        case 'leave': if (G.leave()) { this.hud.close(); this.save(); } break;
        case 'flip': this.flip(d.k); break; case 'showcase': this.exhibit(!this.showcase); break;
        case 'save': this.savedNow = this.save(); this.hud.render(); break;
        case 'wipe': if (this.showcase) this.exhibit(false); try { for (const k of ['a', 'b']) disk.removeItem(`${this.store.name}.${k}`); } catch (e) { /* mémoire indisponible */ } this.start(); this.apply(); this.hud.close(); this.cam.recenter(true); this.save(); break;
      }
    }
    flip(k) {
      if (k === 'unlimited') { if (this.showcase) this.exhibit(false); this.save(); this.opt.unlimited = !this.opt.unlimited; this.keep(); this.start(); this.apply(); this.cam.recenter(true); }
      else { this.opt[k] = !this.opt[k]; this.keep(); this.apply(); if (k === 'offers' && !this.opt.offers) W.dismiss(this.game.state.wallet); } this.hud.coins = -1; this.hud.update();
    }
    // L'usine terminée se visite ; la vraie partie attend, intacte.
    exhibit(on) { if (on) { this.save(); this.real = this.game; this.game = O.Session.complete(S, this.real.state.season); } else { this.game = this.real; this.game.state.utc = Math.max(this.game.state.utc, now()); } this.showcase = on; this.enter(); this.apply(); this.hud.coins = -1; this.hud.close(); this.cam.recenter(true); if (on) { this.cam.moved = true; this.cam.at = [11, 0, 24]; this.cam.half = this.w < this.h ? 37 : 25; this.cam.clamp(); } this.hud.update(); }

    // ------------------------------------------------------------- premiers gestes
    hint() {
      const s = this.game.state, p = {}; if (this.showcase || this.hud.page || s.hint > 3) return null;
      if (s.hint === 0) { let best = null; for (const it of s.belt) if (it.k && it.f < 0 && it.s < this.game.plan.line[1].s + 5) best = it; if (!best) return null; const q = this.world.itemAt(best, this.acc); return this.cam.project(q[0], q[1] + .2, q[2], p); }
      if (s.hint === 1) { const L = this.game.plan.line[0]; return this.game.best.length ? this.cam.project(L.x, 1.4, L.z, p) : null; }
      if (s.hint === 3 && !this.game.quote('level', 1).reason) { const r = $('plant').getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + 8 }; } return null;
    }

    // ------------------------------------------------------------- toucher, souris, clavier
    pick(x, y) {
      const s = this.game.state, p = {}; let best = null, near = 1e9;
      if (!this.showcase) for (const it of s.belt) { if (!it.k) continue; const q = this.world.itemAt(it, this.acc); this.cam.project(q[0], q[1] + .25, q[2], p); const d = Math.hypot(p.x - x, p.y - y), r = it.f >= 0 ? 30 : Math.max(20, Math.min(26, this.cam.scale * .62)); if (d < r && d - (it.f >= 0 ? 12 : 0) < near) { near = d - (it.f >= 0 ? 12 : 0); best = it; } }
      if (best) return { item: best };
      const { o, d } = this.cam.ray(x, y); let hit = null, far = 1e9;
      for (const t of this.world.targets()) { let a = -1e9, b = 1e9; for (let i = 0; i < 3; i++) { const u = (t.box[i] - o[i]) / (d[i] || 1e-9), v = (t.box[i + 3] - o[i]) / (d[i] || 1e-9); a = Math.max(a, Math.min(u, v)); b = Math.min(b, Math.max(u, v)); } if (a <= b && a < far) { far = a; hit = t.what; } } return { what: hit };
    }
    tap(x, y) {
      const q = this.pick(x, y);
      if (q.item) { const it = q.item, key = it.f >= 0 ? 'find' + it.f : `deb${it.t}${it.v}`, at = this.world.itemAt(it, this.acc), got = this.game.salvage(it.id); if (!got) return; this.world.lift(it, key); this.over.float([at[0], 1, at[2]], '+' + O.num(got.cash)); this.sound.play('hand', it.t); if (this.game.state.hint === 0) this.game.state.hint = 1; return; }
      if (q.what !== null) { this.sound.play('tap'); this.inspect(q.what); } else this.hud.close();
    }
    gestures() {
      const c = $('scene'), P = new Map(); let moved = 0, pinch = 0, trail = [];
      const wake = () => this.sound.wake(); addEventListener('pointerdown', wake); addEventListener('keydown', wake);
      c.addEventListener('pointerdown', e => { if (e.button > 0) return; c.setPointerCapture(e.pointerId); P.set(e.pointerId, { x: e.clientX, y: e.clientY, x0: e.clientX, y0: e.clientY }); if (P.size === 1) { moved = 0; trail = []; this.cam.throw(0, 0); } else { moved = 99; pinch = this.spread(P); } });
      c.addEventListener('pointermove', e => {
        const p = P.get(e.pointerId); if (!p) { if (e.pointerType === 'mouse') { const q = this.pick(e.clientX, e.clientY); c.style.cursor = q.item || q.what !== null ? 'pointer' : 'grab'; } return; }
        const x = p.x, y = p.y; p.x = e.clientX; p.y = e.clientY;
        if (P.size === 1) { moved = Math.max(moved, Math.hypot(p.x - p.x0, p.y - p.y0)); if (moved > 8) { const a = this.cam.at.slice(); this.cam.drag(x, y, p.x, p.y); trail.push([performance.now(), this.cam.at[0] - a[0], this.cam.at[2] - a[2]]); if (trail.length > 6) trail.shift(); } }
        else if (P.size === 2) { const d = this.spread(P), [a, b] = [...P.values()], mx = (a.x + b.x) / 2, my = (a.y + b.y) / 2; if (pinch && pinch.r > 4 && d.r > 4) { this.cam.zoom(pinch.r / d.r, mx, my); this.cam.drag(pinch.x, pinch.y, mx, my); } pinch = { r: d.r, x: mx, y: my }; }
      });
      const up = e => { const p = P.get(e.pointerId); if (!p) return; P.delete(e.pointerId); if (e.type === 'pointerup' && moved <= 8) this.tap(p.x, p.y); else if (!P.size && trail.length > 1 && !this.opt.calm) { const t = (performance.now() - trail[0][0]) / 1000; if (t < .16) this.cam.throw(trail.reduce((n, q) => n + q[1], 0) / Math.max(.03, t), trail.reduce((n, q) => n + q[2], 0) / Math.max(.03, t)); } if (P.size === 1) { const q = [...P.values()][0]; q.x0 = q.x; q.y0 = q.y; trail = []; } };
      c.addEventListener('pointerup', up); c.addEventListener('pointercancel', up);
      c.addEventListener('wheel', e => { e.preventDefault(); const k = e.deltaMode === 1 ? 18 : 1; this.cam.zoom(Math.exp(Math.max(-60, Math.min(60, e.deltaY * k)) * .0042), e.clientX, e.clientY); }, { passive: false });
      addEventListener('keydown', e => {
        if (e.key === 'Escape') { this.hud.close(); return; } if (e.target.tagName === 'INPUT' || e.metaKey || e.ctrlKey) return; const m = 1.6, v = { ArrowLeft: [-m, 0], ArrowRight: [m, 0], ArrowUp: [0, m], ArrowDown: [0, -m] }[e.key];
        if (v) { this.cam.at[0] += v[0]; this.cam.at[2] += v[1]; this.cam.goal = null; this.cam.moved = true; this.cam.clamp(); e.preventDefault(); } else if (e.key === '+' || e.key === '=') this.cam.zoom(.88, this.w / 2, this.h / 2); else if (e.key === '-') this.cam.zoom(1.14, this.w / 2, this.h / 2);
      });
    }
    spread(P) { const [a, b] = [...P.values()]; return { r: Math.hypot(a.x - b.x, a.y - b.y), x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 }; }
  }

  const halt = text => { const h = $('halt'); h.hidden = false; h.textContent = text; };
  try { O.app = new App(); } catch (e) { console.error(e); halt(e.message === 'webgl2' ? 'Ce navigateur n’affiche pas la 3D (WebGL 2). Essayez une version récente de Safari, Chrome, Edge ou Firefox.' : 'Orbitri n’a pas pu démarrer. Rechargez la page.'); }
})(globalThis);
