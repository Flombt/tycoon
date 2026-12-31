// Assemblage : boucle, gestes, sons et effets branchés sur les événements de la partie (rôle de ParkGame.cs).
(function (T) {
  'use strict';
  const { $, el } = T;
  T.FONT = '"Arial Rounded MT Bold", "Nunito", "Avenir Next", system-ui, sans-serif';
  const box = (() => { try { const s = window.localStorage; s.setItem('thock.test', '1'); s.removeItem('thock.test'); return s; } catch (e) { const m = {}; return { volatile: true, getItem: k => k in m ? m[k] : null, setItem: (k, v) => { m[k] = String(v); }, removeItem: k => { delete m[k]; } }; } })();
  T.prefs = Object.assign({ music: 40, effects: 70, calm: matchMedia('(prefers-reduced-motion: reduce)').matches, large: false, particles: true }, (() => { try { return JSON.parse(box.getItem('thock.reglages')) || {}; } catch (e) { return {}; } })());

  class Game {
    constructor() {
      this.mode = box.getItem('thock.mode') === 'essai' ? 'essai' : 'partie';
      this.loadSession();
      this.audio = new T.Audio(T.prefs);
      this.world = new T.World(this.session); this.deck = new T.Deck(); this.fx = new T.Fx($('#fx'));
      this.gl = new T.Renderer($('#gl')); this.gl.glyphs(T.LABELS, T.FONT);
      this.stepper = new T.FixedStepper(); this.held = new Map(); this.touches = new Map(); this.glow = 0; this.quality = 1; this.slow = 0;
      this.layout(); this.hud = new T.Hud(this); this.savePrefs(); this.setKit();
      this.bindInput();
      if (navigator.keyboard && navigator.keyboard.getLayoutMap) navigator.keyboard.getLayoutMap().then(m => m.forEach((v, c) => { if (/^[a-z]$/i.test(v)) this.deck.learn(c, v.toUpperCase()); })).catch(() => {});
      this.last = performance.now(); this.saveIn = 12; this.uiIn = 0;
      this.frame(this.last);
    }

    // ---- partie et sauvegarde ----
    loadSession() {
      this.store = new T.RevisionStore(box, this.mode);
      this.session = this.store.load(T.Session.open) || new T.Session(T.Session.fresh(Date.now()));
      this.session.unlimited = this.mode === 'essai';
      this.back = this.mode === 'partie' ? this.session.returnFrom(Date.now()) : null;
      this.warm();
    }
    // Dès la première image, un clavier est en route sur le tapis. Un bonus en cours n'est pas entamé.
    warm() { if (this.session.frenzy > 0) return; for (let t = 0; t < 0.6; t += T.STEP) this.session.step(); for (const e of this.session.drain()) this.quiet(e); }
    quiet(e) { const w = this.world; if (!w) return; if (e.type === 'sell') w.kick('sale' + e.item.hall); else if (e.type === 'part') { e.item.hit = w.time; w.kick('hit' + e.item.hall + e.station); } }
    save() {
      if (this.mode === 'max' || this.foreign) return false;
      this.saveIn = 12;
      if (this.mode === 'partie') this.session.state.seen = Math.max(this.session.state.seen, Date.now());
      try { if (this.store.save(this.session.serialize())) return !box.volatile; } catch (e) { return false; }
      this.foreign = true;
      const m = this.hud.modal('<h2>Partie ouverte ailleurs</h2><p>Un autre onglet a repris cette usine.</p><button class="buy wide"><span>Reprendre ici</span></button>'); m.querySelector('button').onclick = () => location.reload();
      return false;
    }
    adopt() { this.world.bind(this.session); this.world.focus = 0; this.setKit(); this.hud.shown = this.session.state.coins; this.hud.wordShown = null; document.body.classList.toggle('frenzy', this.session.frenzy > 0); this.hud.build(); }
    switchMode(mode) {
      if (this.mode !== 'max') this.save();
      this.mode = mode; if (mode !== 'max') box.setItem('thock.mode', mode);
      if (mode === 'max') {                                  // vitrine : jamais enregistrée
        const st = T.Session.fresh(5); st.stations = T.STATIONS.map(() => 100); st.cadence = T.CADENCE.max; st.model = T.MODELS.length - 1; st.halls = 3; st.gems = 999; T.KITS.forEach(k => { st.kits[k.id] = 1; });
        this.session = new T.Session(st); this.session.unlimited = true;
      } else this.loadSession();
      this.adopt(); if (this.back && this.started) this.welcome(this.back);
    }
    reset() { if (this.mode === 'max') return this.switchMode('partie'); this.store.clear(); this.session = new T.Session(T.Session.fresh(Date.now())); this.session.unlimited = this.mode === 'essai'; this.warm(); this.adopt(); this.hud.close(); this.save(); }
    savePrefs() { try { box.setItem('thock.reglages', JSON.stringify(T.prefs)); } catch (e) { /* stockage plein */ } document.body.classList.toggle('large', T.prefs.large); document.body.classList.toggle('calm', T.prefs.calm); this.audio.volumes(); }
    day() { return new Date().toISOString().slice(0, 10); }

    // ---- écran ----
    layout() {
      const w = innerWidth, h = innerHeight; this.wide = w >= 900 && h >= 480; document.body.classList.toggle('wide', this.wide);
      const panel = this.wide ? Math.min(384, w * 0.34) : 0, short = !this.wide && h < 480, dock = this.wide ? 0 : short ? 48 : 72, free = w - panel, small = free < 620;
      this.deck.set(small); document.body.classList.toggle('short', short);
      const dh = Math.round(small ? T.clamp(free * 0.50, 150, h * 0.34) : T.clamp(free * 0.30, Math.min(170, h * 0.32), h * 0.36));
      const root = document.documentElement.style; root.setProperty('--panel', panel + 'px'); root.setProperty('--dock', dock + 'px'); root.setProperty('--deck', dh + 'px');
      this.sheet = short ? h - 78 : Math.min(h * 0.62, 640, h - 272); root.setProperty('--sheet', this.sheet + 'px');
      this.dpr = Math.min(devicePixelRatio || 1, 2) * this.quality;
      this.rect = { w, h, free, dock, dh, short };
      const k = this.dpr, W = Math.round(w * k), H = Math.round(h * k);
      this.gl.resize(W, H); this.fx.resize(w, h, Math.min(devicePixelRatio || 1, 2));
      // vues en pixels CSS pour les gestes ; le rendu applique dpr
      this.viewWorld = { x: 0, y: 0, w: Math.round(free), h: h - dock - dh }; this.viewDeck = { x: 0, y: h - dock - dh, w: Math.round(free), h: dh };
    }
    px(v) { const k = this.dpr, x = Math.round(v.x * k), y = Math.round(v.y * k); return { x, y, w: Math.round((v.x + v.w) * k) - x, h: Math.round((v.y + v.h) * k) - y }; }

    frame(now) {
      requestAnimationFrame(t => this.frame(t));
      const raw = Math.min(0.25, (now - this.last) / 1000), dt = Math.min(0.05, raw); this.last = now;
      if (document.hidden) return;
      if (innerWidth !== this.rect.w || innerHeight !== this.rect.h) this.layout();
      const paused = this.foreign || this.resetting;
      this.stepper.advance(raw, paused, () => this.session.step());
      for (const e of this.session.drain()) if (this.started) this.react(e); else this.quiet(e);   // l'usine tourne dès l'écran titre, sans bruit
      this.glow += ((this.session.frenzy > 0 ? 1 : 0) - this.glow) * (1 - Math.exp(-dt * 6));
      const s = this.session, inset = { left: 14, right: 14, top: this.rect.short ? 8 : this.wide ? 26 : 62, bottom: this.rect.short ? 50 : this.rect.free < 620 ? 112 : 66 };
      if (this.hud.open && !this.wide && !this.rect.short) inset.bottom = this.viewWorld.h - (this.rect.h - this.rect.dock - this.sheet) + 12;   // l'usine reste entière au-dessus de la fiche
      this.world.update(dt, this.viewWorld, inset); this.deck.update(dt, this.viewDeck);
      this.world.build(this.stepper.alpha); this.deck.build(s, this.kitColors, this.world.w);
      this.gl.begin(this.world.w, this.glow); this.gl.draw(this.world.scene, this.world.cam, this.px(this.viewWorld)); this.gl.draw(this.deck.scene, this.deck.cam, this.px(this.viewDeck)); this.gl.finish();
      this.fx.draw(dt, this.hud.blocked); this.hud.frame(dt); this.tags();
      if ((this.uiIn -= dt) <= 0) { this.uiIn = 0.15; this.hud.refresh(); }
      if (this.started && (this.saveIn -= dt) <= 0) this.save();
      this.audio.warm(); if (this.started) this.audio.pump(s.frenzy > 0);
      // machine trop lente : on baisse la définition plutôt que la cadence
      if (raw < 0.12) this.slow = raw > 0.026 ? this.slow + 1 : Math.max(0, this.slow - 2);   // au-delà : onglet ralenti par le navigateur, pas par le jeu
      if (this.slow > 90 && this.quality > 0.5) { this.quality *= 0.75; this.slow = 0; this.layout(); }
    }

    // étiquettes posées sur la scène : prochaine machine, drone. Elles s'écartent des compteurs, des boutons et l'une de l'autre.
    tags() {
      const s = this.session, n = s.opened, cam = this.world.cam, tag = $('#next'), d = $('#drone'), busy = this.blocks();
      if (n < 8 && this.world.focus === 0 && this.started && (this.wide || !this.hud.open)) { const p = this.world.stationPoint(n), o = T.STATIONS[n]; if (this.tagFor !== n + (s.unlimited ? 'x' : '')) { this.tagFor = n + (s.unlimited ? 'x' : ''); tag.innerHTML = `<b>${o.name}</b><strong>${s.unlimited ? 'Offert' : T.ICONS.coin + T.coins(o.open)}</strong>`; } p[1] = 0; p[0] += Math.sin(cam.yaw) * 1.5; p[2] += Math.cos(cam.yaw) * 1.5; this.place(tag, cam.project(p), 0, busy); tag.classList.toggle('ok', s.unlimited || s.state.coins >= o.open); } else tag.hidden = true;
      if (this.started && s.droneLeft > 0 && this.world.drone > 0.6) { const q = this.world.dronePoint(); q[1] += 1.7; const t = T.ICONS.coin + T.coins(Math.max(T.DRONE.floor, s.rate * T.DRONE.seconds)); if (d.dataset.t !== t) d.innerHTML = d.dataset.t = t; this.place(d, cam.project(q), 1, busy); } else d.hidden = true;
    }
    // Place une étiquette sous (0) ou au-dessus (1) d'un point, au plus près, sans rien recouvrir.
    place(e, q, above, busy) {
      const v = this.viewWorld, low = this.hud.open && !this.wide ? this.rect.h - this.rect.dock - this.sheet : v.h; e.hidden = q[0] < 8 || q[0] > v.w - 8 || q[1] < 8 || q[1] > low; if (e.hidden) return;
      const w = e.offsetWidth, h = e.offsetHeight, r = T.settle(q[0] - w / 2, q[1] - (above ? h : 0), w, h, v.w, low, busy);
      if (!r) { e.hidden = true; return; } e.style.transform = `translate(${r[0].toFixed(1)}px,${r[1].toFixed(1)}px)`; busy.push([r[0], r[1], r[0] + w, r[1] + h]);
    }
    blocks() {
      const k = this.uiIn + this.rect.w; if (this.blockAt === undefined || k > this.blockAt || !this.blockList) this.blockList = ['#gems', '#coins', '#tools', '#word', '#frenzy'].map(i => $(i).getBoundingClientRect()).filter(r => r.width > 0).map(r => [r.left, r.top, r.right, r.bottom + 4]);
      this.blockAt = k; return this.blockList.slice();
    }

    // ---- réactions aux événements ----
    screen(p) { return this.world.cam.project(p); }
    wallet(id = '#coins') { const r = $(id + ' .ico').getBoundingClientRect(); return [r.left + r.width / 2, r.top + r.height / 2]; }
    pan(p) { const q = this.screen(p); return T.clamp(q[0] / this.viewWorld.w * 2 - 1, -1, 1) * 0.6; }
    near() { return T.clamp(1.5 - this.world.cam.height / 75, 0.35, 1); }
    react(e) {
      const W = this.world, A = this.audio, s = this.session;
      switch (e.type) {
        case 'part': {
          e.item.hit = W.time; W.kick('hit' + e.item.hall + e.station);
          if (e.item.hall !== W.focus) break;
          const p = W.on(e.item.hall, T.stationAt[e.station], 1.6), id = T.STATIONS[e.station].id;
          A.play(id === 'moule' ? 'lache' : id, { pan: this.pan(p), gain: this.near() * (s.combo > 25 ? 0.55 : 0.85) });
          if (e.station === 1) W.burst(p, 5, [T.rgb('#7dffb0'), T.rgb('#ffe27a')], 3.4, 0.09, 1); else if (e.station === 4) W.burst(p, 4, W.kit, 4, 0.2); else if (e.station === 7) W.burst(p, 9, [T.rgb('#ffd23c'), T.rgb('#ff5f7e'), T.rgb('#3fd0c0')], 5, 0.14);
          break;
        }
        case 'sell': {
          const h = e.item.hall, p = W.on(h, s.exit, 2.2), q = this.screen(p), seen = q[0] > 0 && q[0] < this.viewWorld.w && q[1] > 0 && q[1] < this.viewWorld.h;
          W.kick('sale' + h); W.burst(p, e.item.gold ? 26 : 6, [T.rgb('#ffd23c'), T.rgb('#fff0a8')], e.item.gold ? 8 : 4.5, 0.15, 0.3);
          if (seen) { this.fx.text([q[0], q[1] - 26], '+' + T.coins(e.amount), e.item.gold ? 30 : 17, e.item.gold ? '#ffe45c' : '#fff6d8'); this.fx.fly(q, this.wallet(), e.item.gold ? 14 : 3, () => this.hud.bump('#coins')); }
          if (h === W.focus) A.sale(0.9 * this.near(), this.pan(p)); if (e.item.gold) A.play('dore');
          break;
        }
        case 'gold': { const q = e.at || [this.viewWorld.w / 2, 200]; this.fx.text(q, '+' + T.coins(e.amount), 32, '#ffe45c'); this.fx.fly(q, this.wallet(), 18, i => { A.play('piece', { semi: i }); this.hud.bump('#coins'); }); this.fx.fly(q, this.wallet('#gems'), 1, () => this.hud.bump('#gems'), true); this.fx.ring(q, '#ffe45c'); A.play('dore'); W.shake = 0.5; break; }
        case 'letter': A.letter(e.index, s.combo); break;
        case 'word': { const r = $('#word').getBoundingClientRect(), q = [r.left + r.width / 2, r.top]; this.fx.text([q[0], q[1] - 12], '+' + T.coins(e.amount), 28, '#ffe45c'); this.fx.fly(q, this.wallet(), 9, i => { A.play('piece', { semi: i }); this.hud.bump('#coins'); }); if (e.gem) this.fx.fly(q, this.wallet('#gems'), 1, () => this.hud.bump('#gems'), true); A.play('mot', { semi: [0, 2, 4, 7][s.state.stats.words % 4] - 2 }); this.hud.bump('#word'); for (const k of this.deck.keys) k.glow = Math.max(k.glow, 0.8 - Math.abs(k.x) * 0.05); break; }
        case 'ready': A.play('pret'); break;
        case 'frenzy': A.play('frenesie'); W.shake = 1; this.fx.ring([this.viewDeck.w / 2, this.viewDeck.y], '#ff5f7e'); this.fx.confetti(70); document.body.classList.add('frenzy'); break;
        case 'frenzyEnd': document.body.classList.remove('frenzy'); break;
        case 'drone': A.play('drone'); A.play('apparait'); break;
        case 'droneGift': { const p = W.dronePoint(), q = this.screen(p); W.burst([p[0], p[1] - 1.5, p[2]], 34, ['#22b8c9', '#ffd23c', '#fff4dd', '#ff5f7e'].map(T.rgb), 9, 0.26); this.fx.text(q, '+' + T.coins(e.amount), 34, '#ffe45c'); this.fx.fly(q, this.wallet(), 22, i => { A.play('piece', { semi: i * 0.7 }); this.hud.bump('#coins'); }); A.play('palier'); W.shake = 0.5; break; }
        case 'buy': {
          if (e.kind === 'station') { W.kick('buy' + e.index, e.opened ? 2 : 1); const p = W.on(W.focus, T.stationAt[e.index], 2.4); if (e.opened) { A.play('machine'); W.shake = 0.9; W.burst(p, 40, [T.rgb('#fff4dd'), T.rgb('#ffd23c'), W.trim], 9, 0.24); this.fx.ring(this.screen(p), '#fff4dd'); this.fx.confetti(60); W.auto = true; } else if (e.milestone) { A.play('palier'); W.burst(p, 26, [T.rgb('#ffd23c'), T.rgb('#fff0a8')], 8, 0.2, 0.5); W.shake = 0.4; this.fx.text(this.screen(p), '×2', 36, '#ffe45c'); this.fx.ring(this.screen(p), '#ffd23c'); } else { A.buy(this.hud.streak); W.burst(p, 5, [T.rgb('#fff4dd'), W.trim], 5, 0.14); } }
          else { A.play(e.kind === 'cadence' ? 'palier' : 'machine'); W.shake = e.kind === 'cadence' ? 0.25 : 0.9; if (e.kind !== 'cadence') this.fx.confetti(90); for (let i = 0; i < s.opened; i++) W.kick('buy' + i); if (e.kind === 'halls') { W.focus = s.state.halls - 1; W.auto = true; this.hud.close(); } }
          this.saveIn = Math.min(this.saveIn, 1.5); break;
        }
        case 'prestige': A.play('neuve'); this.fx.confetti(220); W.shake = 1; break;
      }
    }

    // ---- commandes ----
    click() { this.audio.start(); this.audio.play('clic'); }
    refuse(b) { this.audio.play('refus'); if (b) { b.classList.remove('no'); void b.offsetWidth; b.classList.add('no'); } }
    buy(q) { const ok = this.session.buy(q); if (ok) { for (const e of this.session.drain()) this.react(e); this.hud.refresh(); } return ok; }
    frenzy() { this.audio.start(); if (!this.session.startFrenzy()) this.refuse($('#frenzy')); }
    setKit() { const k = T.KITS.find(x => x.id === this.session.state.kit); this.kitColors = k.c.map(T.rgb); this.audio.setKit(k); this.audio.wantKit = k; }
    equip(id) { if (!this.session.equip(id)) return; this.audio.start(); this.setKit(); this.saveIn = 1; [0, 95, 190, 300].forEach((d, i) => setTimeout(() => { this.audio.key(false, i === 3, 0); const k = this.deck.keys[(i * 7 + 16) % this.deck.keys.length]; this.deck.down(k.code); setTimeout(() => { this.deck.up(k); this.audio.key(true, i === 3, 0); }, 70); }, d)); }
    afterGems(from, n) { const r = from.getBoundingClientRect(); this.audio.play('palier'); this.fx.fly([r.left + r.width / 2, r.top], this.wallet('#gems'), Math.min(8, n), i => { this.audio.play('piece', { semi: i + 3 }); this.hud.bump('#gems'); }, true); this.saveIn = 1; this.hud.refresh(); }

    crate(button) {
      if (this.opening) return;
      const r = this.session.openCrate(); if (!r) return this.refuse(button);
      this.opening = true; this.save();
      const rar = T.RARITY[r.kit.r], mini = k => `<span class="mini" style="--a:${k.c[0]};--b:${k.c[1]};--c:${k.c[2]};--d:${k.c[3]}"><i></i><i></i><i></i><i></i><i></i></span>`;
      const m = this.hud.modal(`<div class="roll"><div class="rays"></div><div class="slot">${mini(T.KITS[0])}</div></div><h2>&nbsp;</h2><p>&nbsp;</p><div class="two" hidden><button class="buy gem again"><span>Encore</span><strong>${T.ICONS.gem}${T.CRATE.cost}</strong></button><button class="buy use"><span>Équiper</span></button></div><button class="link" hidden>Fermer</button>`, 'crate-open');
      this.audio.play('roule'); const slot = m.querySelector('.slot'); let t = 0, k = Math.floor(Math.random() * 16);
      const spin = () => { slot.innerHTML = mini(T.KITS[k++ % T.KITS.length]); };
      while (t < 1.05) { setTimeout(spin, t * 1000); t += 0.095 * (1 - 0.72 * t); }
      setTimeout(() => {
        slot.innerHTML = mini(r.kit); m.querySelector('.card').style.setProperty('--r', rar.color); m.classList.add('done'); m.querySelector('h2').textContent = r.kit.name; m.querySelector('p').innerHTML = `<b style="color:${rar.color}">${rar.name}</b> ${r.isNew ? 'Nouveau son' : 'Doublon : bonus augmenté'}`;
        this.audio.play(['commun', 'rare', 'epique', 'legende', 'mythe'][r.kit.r]); this.fx.confetti(40 + r.kit.r * 60, [rar.color, '#fff4dd', '#ffd23c']); if (r.kit.r >= 3) this.world.shake = 1;
        m.querySelector('.two').hidden = m.querySelector('.link').hidden = false; this.opening = false;
        const end = () => { this.hud.closeModal(); if (this.hud.tab === 'kits') this.hud.build(); };
        const again = m.querySelector('.again'); again.classList.toggle('off', this.session.state.gems < T.CRATE.cost); again.onclick = () => this.crate(again);
        m.querySelector('.use').onclick = () => { end(); this.equip(r.kit.id); this.hud.build(); }; m.querySelector('.link').onclick = () => { this.click(); end(); };
      }, 1150);
    }
    confirm(title, text, verb, run) { const m = this.hud.modal(`<h2>${title}</h2><p>${text}</p><div class="two"><button class="buy grey"><span>Annuler</span></button><button class="buy"><span>${verb}</span></button></div>`), [no, yes] = m.querySelectorAll('button'); no.onclick = () => { this.click(); this.hud.closeModal(); }; yes.onclick = () => { this.click(); this.hud.closeModal(); run(); }; no.focus(); }
    prestige() { if (!this.session.prestige()) return; for (const e of this.session.drain()) this.react(e); this.adopt(); this.hud.close(); this.hud.show(this.wide ? 'usine' : 'usine'); if (!this.wide) this.hud.close(); this.save(); }

    begin() {
      if (this.started) return;
      this.started = true; this.audio.start(); document.body.classList.add('started'); this.hud.shown = this.session.state.coins; this.hud.build();
      if (this.back) this.welcome(this.back);
    }
    welcome(b) {
      const m = this.hud.modal(`<h2>Pendant ton absence</h2><div class="sum">${T.ICONS.coin}<b>+${T.coins(b.base)}</b></div><div class="${b.triple ? 'two' : ''}">${b.triple ? `<button class="buy gem x3"><span>Total ${T.coins(b.base * 3)}</span><strong>${T.ICONS.gem}${b.triple.cost}</strong></button>` : ''}<button class="buy ok ${b.triple ? '' : 'wide'}"><span>Reprendre</span></button></div>`), x = m.querySelector('.x3'); this.back = null;
      m.querySelector('.ok').onclick = () => { this.click(); this.hud.closeModal(); };
      if (x) { x.classList.toggle('off', this.session.state.gems < b.triple.cost); x.onclick = () => { if (this.session.takeTriple()) { this.audio.play('legende'); this.fx.confetti(); this.hud.closeModal(); this.save(); } else this.refuse(x); }; }
    }

    // ---- frappe et gestes ----
    strike(code, key) {
      this.begin();
      const k = this.deck.down(code), letter = key && /^[a-z]$/i.test(key) ? key.toUpperCase() : this.deck.letter(code), wide = k.w > 1.9;
      this.audio.key(false, wide, k.x / this.deck.cols * 2);
      if (code === 'Enter' && this.session.state.charge >= 100) this.session.startFrenzy();
      this.session.press(letter);
      if (T.prefs.particles && Math.random() < 0.5) { const q = this.deck.cam.project([k.x, 0.6, k.z]); this.fx.text(q, '+' + T.coins(this.session.pressValue), 13 + Math.min(9, this.session.combo / 12)); }
      return k;
    }
    lift(k) { this.deck.up(k); this.audio.key(true, k.w > 1.9, k.x / this.deck.cols * 2); }

    bindInput() {
      addEventListener('keydown', e => {
        if (e.metaKey || e.ctrlKey || e.altKey && e.key.length !== 1 || e.key === 'Tab' || /^F\d+$/.test(e.key)) return;
        if (e.key === 'Escape') { if (this.hud.blocked) { const c = document.querySelector('#modal .link:not([hidden]), #modal .grey, #modal .ok'); if (c) c.click(); return; } this.hud.close(); }
        const a = document.activeElement; if (this.hud.blocked || a && a !== document.body && (a.tagName === 'INPUT' || a.tagName === 'BUTTON' && (e.key === 'Enter' || e.key === ' '))) return;
        if (e.key.length === 1 || e.key === 'Enter' || e.key === 'Backspace') e.preventDefault();
        if (e.repeat || this.held.has(e.code)) return;
        if (/^[a-z]$/i.test(e.key)) this.deck.learn(e.code, e.key.toUpperCase());
        this.held.set(e.code, this.strike(e.code, e.key));
      });
      addEventListener('keyup', e => { const k = this.held.get(e.code); if (k) { this.held.delete(e.code); this.lift(k); } });
      const drop = () => { this.held.clear(); this.touches.clear(); this.deck.releaseAll(); };
      addEventListener('blur', drop);
      document.addEventListener('visibilitychange', () => {
        if (document.hidden) { drop(); if (this.started) this.save(); this.audio.suspend(true); }
        else { this.audio.suspend(false); this.last = performance.now(); if (this.started && this.mode === 'partie' && !this.foreign) { const b = this.session.returnFrom(Date.now()); if (b && !this.hud.blocked) this.welcome(b); } }
      });
      addEventListener('pagehide', () => { if (this.started) this.save(); });

      const c = $('#gl'); c.addEventListener('contextmenu', e => e.preventDefault());
      c.addEventListener('pointerdown', e => {
        e.preventDefault(); if (document.activeElement) document.activeElement.blur();
        if (this.hud.open && !this.wide) { this.hud.close(); return; }
        try { c.setPointerCapture(e.pointerId); } catch (x) { /* pointeur déjà relâché */ }
        if (e.clientY >= this.viewDeck.y) { const k = this.deck.pick(e.clientX, e.clientY); if (k) this.touches.set(e.pointerId, { key: this.strike(k.code) }); return; }
        this.begin(); this.touches.set(e.pointerId, { x: e.clientX, y: e.clientY, x0: e.clientX, y0: e.clientY, moved: false });
      });
      c.addEventListener('pointermove', e => {
        const t = this.touches.get(e.pointerId);
        if (!t) { if (e.pointerType === 'mouse') c.style.cursor = e.clientY >= this.viewDeck.y ? 'pointer' : this.hit(e.clientX, e.clientY) ? 'pointer' : 'grab'; return; }
        if (t.key) return;
        const maps = [...this.touches.values()].filter(o => !o.key);
        if (maps.length === 2) { const o = maps.find(q => q !== t), a = Math.hypot(t.x - o.x, t.y - o.y), b = Math.hypot(e.clientX - o.x, e.clientY - o.y); if (a > 20 && b > 20) this.world.zoom(a / b, (e.clientX + o.x) / 2, (e.clientY + o.y) / 2); maps.forEach(m => { m.moved = true; }); }
        else { if (!t.moved && Math.hypot(e.clientX - t.x0, e.clientY - t.y0) > 8) { t.moved = true; t.x = e.clientX; t.y = e.clientY; } if (t.moved) this.world.pan(e.clientX - t.x, e.clientY - t.y); }
        t.x = e.clientX; t.y = e.clientY;
      });
      const end = (e, tap) => { const t = this.touches.get(e.pointerId); if (!t) return; this.touches.delete(e.pointerId); if (t.key) this.lift(t.key); else if (tap && !t.moved) this.tap(e.clientX, e.clientY); };
      c.addEventListener('pointerup', e => end(e, true)); c.addEventListener('pointercancel', e => end(e, false));
      c.addEventListener('wheel', e => { e.preventDefault(); if (e.clientY < this.viewDeck.y) this.world.zoom(Math.exp(T.clamp(e.deltaY, -60, 60) * 0.004), e.clientX, e.clientY); }, { passive: false });
      for (const t of ['gesturestart', 'dblclick']) document.addEventListener(t, e => e.preventDefault());
      $('#next').onclick = e => { e.currentTarget.blur(); this.openNext(e.currentTarget); }; $('#drone').onclick = e => { e.currentTarget.blur(); this.audio.start(); this.session.openDrone(); };
      $('#start').addEventListener('pointerdown', e => { e.preventDefault(); this.strike('Space'); setTimeout(() => this.lift(this.deck.map.Space), 90); });
    }
    openNext(b) { const n = this.session.opened; if (n < 8 && !this.buy(this.session.quote('station', n))) this.refuse(b); }
    // ce qui se trouve sous le doigt : doré, drone, socle, machine
    hit(x, y) {
      const W = this.world, s = this.session, k = W.cam.scale, d = p => { const q = W.cam.project(p); return Math.hypot(q[0] - x, q[1] - y); };
      for (const it of s.items) if (it.gold) { const p = W.on(it.hall, it.view === undefined ? it.s : it.view, 1.3); if (d(p) < Math.max(30, 1.9 * k)) return { gold: it.id }; }
      if (s.droneLeft > 0 && d(W.dronePoint()) < Math.max(40, 2.2 * k)) return { drone: true };
      if (s.opened < 8 && d(W.stationPoint(s.opened)) < Math.max(26, 2 * k)) return { next: true };
      let best = null, gap = Math.max(26, 2.2 * k);
      for (let h = 0; h < s.state.halls; h++) for (let i = 0; i < s.opened; i++) { const p = W.stationPoint(i, h); p[1] = 2.2; const g = d(p); if (g < gap) { gap = g; best = { station: i }; } }
      return best;
    }
    tap(x, y) {
      const h = this.hit(x, y); if (!h) return;
      if (h.gold) { this.session.catchGold(h.gold); for (const e of this.session.drain()) { e.at = [x, y]; this.react(e); } }
      else if (h.drone) this.session.openDrone(); else if (h.next) this.openNext($('#next'));
      else { this.click(); this.world.kick('buy' + h.station, 0.8); if (this.hud.tab !== 'usine' || !this.hud.visible) this.hud.show('usine'); const rows = document.querySelectorAll('#sheet-body .row:not(.fresh)'), r = rows[3 + h.station]; if (r) { r.scrollIntoView({ block: 'center', behavior: T.prefs.calm ? 'auto' : 'smooth' }); r.classList.remove('flash'); void r.offsetWidth; r.classList.add('flash'); } }
    }
  }

  try { T.game = new Game(); } catch (e) { console.error(e); $('#start').innerHTML = '<p class="fail">Ce navigateur ne peut pas afficher le jeu en 3D (WebGL2). Essaie avec une version récente de Chrome, Safari, Edge ou Firefox.</p>'; }
})(globalThis.T = globalThis.T || {});
