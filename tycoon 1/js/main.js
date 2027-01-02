// Le chef d'orchestre : port de Park/ParkGame.cs. Relie la simulation, la carte, l'interface, le son et la sauvegarde.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const { FactorySession, RevisionStore, Site, icon, money } = U, Hz = FactorySession.Hz, PARC = U.Layout.PARC;
  // Tout ce qui est ouvert au départ : showroom, Châssis et son toit, les six premières places du parc.
  const Home = { x: -8, z: -6.5, size: 12.5, points: [[-26.4, 0, -18.6], [-26.4, 3.2, -10.6], [-24.9, 5.1, -12.1], [-12.7, 0, -1.5], [-12.4, 2.8, 4.7], [-3.4, 5, 3.2], [11.8, 0, -17], [11.8, 0, -7]] }, ROOT = 'car-factory';
  const utc = () => Math.floor(Date.now() / 1000), el = id => document.getElementById(id);

  // Un navigateur peut interdire le stockage : le jeu tourne quand même, et le dit.
  const disk = (() => { try { const s = window.localStorage; s.setItem(ROOT + '/essai', '1'); s.removeItem(ROOT + '/essai'); return s; } catch (e) { const m = new Map(); return { volatile: true, getItem: k => m.has(k) ? m.get(k) : null, setItem: (k, v) => m.set(k, String(v)), removeItem: k => m.delete(k) }; } })();

  class Game {
    constructor() {
      this.settings = Object.assign({ music: .4, effects: .7, reduced: matchMedia('(prefers-reduced-motion: reduce)').matches, large: false, particles: true, unlimited: false }, this.read(ROOT + '/reglages'));
      this.canvas = el('map'); this.over = new U.Overlay(el('over')); this.sound = new U.Sound(); this.camera = new U.Camera(Home);
      this.clock = new U.FixedStepper(Hz); this.id = Math.random().toString(36).slice(2); this.paused = false; this.keyboard = false; this.savedAt = 0; this.seconds = 0;
      let failure = null;
      try { this.session = this.load(); } catch (e) { failure = e; this.session = new FactorySession(Site, null, { unlimited: this.settings.unlimited }); this.frozen = true; }
      this.hud = new U.Hud(el('hud'), this);
      this.listen(this.session);
      this.gl = new U.Renderer(this.canvas); this.world = new U.World(this.gl, Site);
      this.applySettings(); this.resize(); this.gestures(); this.bounds();
      this.camera.recentre();
      if (failure) this.hud.ask('panne', { message: failure.message });
      else { this.claim(); this.welcome(); }
      this.hud.refresh(true);
      this.last = performance.now(); requestAnimationFrame(t => this.frame(t));
    }

    // ---------------------------------------------------------------- sauvegarde
    read(key) { try { return JSON.parse(disk.getItem(key)) || {}; } catch (e) { return {}; } }
    load() {
      this.store = new RevisionStore(this.settings.unlimited ? ROOT + '-essai' : ROOT, disk);
      const o = { unlimited: this.settings.unlimited }, g = this.store.load(t => new FactorySession(Site, JSON.parse(t), o));
      this.returned = 0;
      if (g) this.returned = g.creditAbsence(utc());
      const s = g || new FactorySession(Site, null, o);
      s.markTime(utc());
      return s;
    }
    save(quiet) {
      if (this.frozen || this.session.showcase || !this.owner()) return false;
      try { this.session.markTime(utc()); this.store.save(this.session.serialize()); this.savedAt = Date.now(); return true; }
      catch (e) { if (!quiet || !this.warned) this.hud.toast("L'enregistrement a échoué"); this.warned = true; return false; }
    }
    saveNote() { return disk.volatile ? 'Stockage bloqué par le navigateur' : this.session.showcase ? 'Vitrine : rien n’est enregistré' : this.savedAt ? 'Dernière sauvegarde à ' + new Date(this.savedAt).toLocaleTimeString('fr-FR', { hour: '2-digit', minute: '2-digit' }) : 'Automatique'; }
    // Un seul onglet écrit : le dernier qui a pris la main.
    claim() { disk.setItem(ROOT + '/onglet', JSON.stringify({ id: this.id })); }
    owner() { const o = this.read(ROOT + '/onglet'); return !o.id || o.id === this.id; }
    guard() { if (this.frozen && this.hud.modal && this.hud.modal.name === 'ailleurs') return; if (!this.owner()) { this.frozen = true; this.hud.close(); this.hud.ask('ailleurs'); this.sound.sleep(true); } }

    swap(session) {
      this.session = session; this.listen(session); this.clock.acc = 0; this.hud.close(); this.hud.dismiss();
      this.world.particles = []; this.over.floats = []; this.bounds(); this.camera.recentre(); this.hud.cache = {}; this.hud.refresh(true);
    }
    welcome() {
      const w = this.session.state.wallet;
      if (this.store.recovered) this.hud.toast('Sauvegarde précédente restaurée');
      if (w.baseCash > 0) this.hud.ask('retour');
      else if (this.returned > 0) this.hud.toast(`${icon('coin')}+${money(this.returned)} en votre absence`, 'gold');
      this.returned = 0;
    }

    // ---------------------------------------------------------------- événements de la simulation
    // Une partie n'est écoutée qu'une fois, et seulement tant que c'est elle qu'on joue : sinon chaque retour de vitrine doublait les sons.
    listen(session) {
      this.heard = this.heard || new WeakSet(); if (this.heard.has(session)) return; this.heard.add(session);
      session.on(e => {
        if (!this.world || session !== this.session) return;
        if (e.kind === 'sale') { this.over.gain(e.at[0], e.at[1] + 1, e.coins); return; }
        if (e.kind === 'opened') {
          const park = e.index === PARC, f = park ? null : Site.facilities[e.index], level = park ? session.state.parkingLevel : session.level(e.index);
          const [x, z] = this.world.anchor(session, e.index);
          if (this.settings.particles) this.world.burst(x, z, ['#ffc233', '#ff6b57', '#2f80ed', '#3fb96f', f ? f.color : '#ffffff'].map(U.rgb));
          this.sound.play('ouverture');
          this.hud.toast(`${icon(park ? 'parc' : f.id)}${park ? `Parc de livraison : ${session.stallCount} places` : level === 1 ? `${f.label} : ouvert` : `${f.label} : ${f.stages[level - 1]}`}`);
        } else if (e.kind === 'goal') { this.sound.play('objectif'); this.hud.toast(`${icon('trophy')}${Site.goals[e.index].label}<b>+${money(e.coins)}</b>`, 'gold'); }
        else if (e.kind === 'purchased') { this.sound.play('achat'); if (e.upgrade === 'zone') this.bounds(); }
        else if (e.kind === 'boost') this.sound.play('achat');
      });
    }

    // ---------------------------------------------------------------- actions de l'interface
    act(what, d) {
      const g = this.session, w = g.state.wallet, hud = this.hud, money2 = (change, sound = 'achat') => { const ok = U.transact(g, change, () => g.showcase || this.save()); this.sound.play(ok ? sound : 'refus'); if (!ok) hud.toast('Opération refusée'); hud.refresh(true); return ok; };
      this.sound.wake();
      const click = () => this.sound.play('clic');
      switch (what) {
        case 'buy': {
          const kind = d.kind, i = +d.index, q = g.quote(kind, i);
          // Le prix a bougé depuis l'affichage : on montre le nouveau, on ne débite rien.
          if (q.level !== +d.level || q.cost !== +d.cost) { hud.refresh(true); return; }
          if (!g.buy(q)) { this.sound.play('refus'); hud.refresh(true); return; }
          if (kind === 'zone') { const l = Site.zones[i].land[0], z = Site.zones[i]; hud.close(); this.camera.focus((l[0] + l[1]) / 2, (l[2] + l[3]) / 2, 17); hud.toast(`${icon('land')}${z.label} : terrain acheté`); }
          this.save(true); hud.refresh(true); break;
        }
        case 'pick': click(); hud.page.pick = d.key; hud.refresh(true); break;
        case 'open': click(); this.inspect(+d.index); break;
        case 'page': click(); hud.page && hud.page.name === d.page ? hud.close() : hud.open(d.page); break;
        case 'close': click(); hud.close(); break;
        case 'close-modal': click(); hud.dismiss(); break;
        case 'recentre': click(); this.camera.recentre(); break;
        case 'shop': click(); hud.ask('boutique', { tab: d.tab }); break;
        case 'tab': click(); hud.modal.tab = d.key; hud.refresh(true); break;
        case 'exchange': money2((x, c) => x.exchange(+d.index, +d.rate, c)); break;
        case 'gift': money2((x, c) => x.claimGift() ? c : null, 'objectif'); break;
        case 'pack': if (g.unlimited) money2((x, c) => { x.gems += U.Wallet.Packs[+d.index].gems; return c; }); break;
        case 'boost-open': click(); hud.ask('boost', { quote: g.boostLeft ? null : g.quoteBoost() }); break;
        case 'boost': if (g.buyBoost(hud.modal.quote)) { hud.dismiss(); this.save(true); } else this.sound.play('refus'); hud.refresh(true); break;
        case 'collect': { const k = +d.mult, t = w.ticket; if (money2((x, c) => x.collect(t, k, c), k > 1 ? 'objectif' : 'achat')) hud.dismiss(); break; }
        case 'offer': if (!w.offer) break; click(); hud.ask('offre', { offer: w.offer, stamp: w.shownAt }); break;
        case 'dismiss': click(); w.dismiss(); hud.dismiss(); hud.refresh(true); break;
        case 'video': click(); hud.ask('video', { age: 0, length: 4, then: d.then, offer: w.offer, stamp: w.shownAt, ticket: w.ticket }); break;
        case 'cancel-video': { click(); const back = hud.modal.then; hud.dismiss(); if (back === 'double') hud.ask('retour'); break; }
        case 'rename': click(); hud.ask('nom'); break;
        case 'set-name': { const v = el('name').value.trim().slice(0, 22); g.state.name = v || null; click(); hud.dismiss(); document.title = v || Site.title; this.save(true); hud.refresh(true); break; }
        case 'save': this.save() ? (this.sound.play('achat'), hud.toast(`${icon('check')}Partie enregistrée`)) : this.sound.play('refus'); hud.refresh(true); break;
        case 'toggle': this.toggle(d.key); break;
        case 'season': click(); hud.ask('millesime'); break;
        case 'season-yes': if (g.startSeason()) { this.swap(g); this.save(true); this.sound.play('objectif'); hud.toast(`${icon('trophy')}Millésime ${g.state.season + 1}`, 'gold'); } break;
        case 'reset': click(); hud.ask('recommencer'); break;
        case 'reset-yes': case 'fresh-start': {
          const o = { unlimited: this.settings.unlimited }, s = what === 'reset-yes' ? FactorySession.restart(Site, g, o) : new FactorySession(Site, null, o);
          // Une sauvegarde illisible est mise de côté avant d'être remplacée.
          if (what === 'fresh-start') for (const i of [0, 1]) { const raw = disk.getItem(this.store.slot(i)); if (raw !== null) disk.setItem(this.store.slot(i) + '.illisible', raw); }
          this.store.clear(); this.frozen = false; this.plain = null; this.swap(s); this.claim(); this.save(true); break;
        }
        case 'take-over': this.claim(); this.frozen = false; this.sound.sleep(false); this.swap(this.load()); this.welcome(); break;
      }
    }

    toggle(key) {
      const o = this.settings, g = this.session;
      this.sound.play('clic');
      if (key === 'offers') { const w = g.state.wallet; w.quiet = !w.quiet; if (w.quiet) w.dismiss(); this.save(true); }
      else if (key === 'showcase') {
        if (g.showcase) { const back = this.plain; this.plain = null; back.markTime(utc()); this.swap(back); }
        else { this.save(true); this.plain = g; this.swap(FactorySession.complete(Site)); }
        this.hud.open('reglages'); return;
      } else if (key === 'unlimited') {
        if (g.showcase) { const back = this.plain; this.plain = null; this.session = back; }
        this.save(true); o.unlimited = !o.unlimited; this.writeSettings();
        try { this.swap(this.load()); }
        catch (e) { this.frozen = true; this.swap(new FactorySession(Site, null, { unlimited: o.unlimited })); this.hud.ask('panne', { message: e.message }); return; }
        this.session.state.wallet.baseCash = this.session.state.wallet.absenceSeconds = 0; this.hud.open('reglages'); return;
      } else { o[key] = !o[key]; this.applySettings(); this.writeSettings(); }
      this.hud.refresh(true);
    }
    set(key, value) { this.settings[key] = value; this.sound.wake(); this.applySettings(); clearTimeout(this.later); this.later = setTimeout(() => { this.writeSettings(); if (key === 'effects') this.sound.play('clic'); }, 200); }
    writeSettings() { try { disk.setItem(ROOT + '/reglages', JSON.stringify(this.settings)); } catch (e) { /* réglages non gardés */ } }
    applySettings() { const o = this.settings, r = document.documentElement; this.sound.volumes(o.music, o.effects); r.classList.toggle('large', o.large); r.classList.toggle('reduced', o.reduced); if (!o.particles && this.world) this.world.particles = []; document.title = this.session.state.name || Site.title; }

    // ---------------------------------------------------------------- carte
    inspect(i) {
      this.hud.open(i === PARC ? 'parc' : 'facility', { index: i });
      this.camera.frame(() => this.world.subject(this.session, i), 7.5);
    }
    bounds() {
      const b = { x0: -40, x1: 42, z0: -31, z1: 12 };
      Site.zones.slice(0, this.session.state.zones).forEach(z => z.land.forEach(l => { b.x0 = Math.min(b.x0, l[0]); b.x1 = Math.max(b.x1, l[1]); b.z1 = Math.max(b.z1, l[3] - 4); }));
      this.camera.bounds = b;
    }
    resize() {
      const w = innerWidth, h = innerHeight, r = Math.min(2, devicePixelRatio || 1), unit = Math.min(w / 342 * .92, Math.max(.92, Math.min(1.3, Math.min(w / 372, h / 660))));   // sous 342 points de large, tout rétrécit : aucun bouton ne sort de l'écran
      this.unit = unit; this.camera.snap = 12;
      this.canvas.width = Math.round(w * r); this.canvas.height = Math.round(h * r); this.over.resize(w, h, r); this.camera.resize(w, h);
      document.documentElement.style.fontSize = 10 * unit + 'px';
    }
    gestures() {
      const c = this.canvas, cam = this.camera, touch = new Map(); let start = null, spread = 0, trail = [];
      const mid = () => { const p = [...touch.values()]; return [(p[0][0] + p[1][0]) / 2, (p[0][1] + p[1][1]) / 2, Math.hypot(p[0][0] - p[1][0], p[0][1] - p[1][1])]; };
      c.addEventListener('pointerdown', e => {
        this.keyboard = false; this.sound.wake(); c.setPointerCapture(e.pointerId); touch.set(e.pointerId, [e.clientX, e.clientY]);
        if (touch.size === 1) { start = { x: e.clientX, y: e.clientY, drag: false, page: !!this.hud.page }; trail = []; cam.vx = cam.vz = 0; } else { start = null; spread = mid()[2]; }
      });
      c.addEventListener('pointermove', e => {
        const p = touch.get(e.pointerId); if (!p) { c.style.cursor = e.pointerType === 'mouse' && this.world.pick(this.session, cam, e.clientX, e.clientY) !== null ? 'pointer' : ''; return; }
        if (touch.size >= 2) { const a = mid(); touch.set(e.pointerId, [e.clientX, e.clientY]); const b = mid(); cam.pan(b[0] - a[0], b[1] - a[1]); if (spread > 0) cam.zoom(b[2] / spread, b[0], b[1]); spread = b[2]; return; }
        const dx = e.clientX - p[0], dy = e.clientY - p[1]; touch.set(e.pointerId, [e.clientX, e.clientY]);
        if (start && !start.drag && Math.hypot(e.clientX - start.x, e.clientY - start.y) > 9) { start.drag = true; if (this.hud.page) this.hud.close(); }
        if (!start || start.drag) { cam.pan(dx, dy); trail.push([performance.now(), e.clientX, e.clientY]); if (trail.length > 6) trail.shift(); }
      });
      const up = e => {
        if (!touch.delete(e.pointerId)) return;
        if (start && !start.drag && e.type === 'pointerup') this.tap(e.clientX, e.clientY);
        else if (start && start.drag && trail.length > 2 && !this.settings.reduced) { const a = trail[0], b = trail[trail.length - 1], t = (b[0] - a[0]) / 1000; if (performance.now() - b[0] < 60 && t > .01) cam.fling((b[1] - a[1]) / t, (b[2] - a[2]) / t); }
        start = null;
      };
      c.addEventListener('pointerup', up); c.addEventListener('pointercancel', up);
      c.addEventListener('wheel', e => { e.preventDefault(); cam.zoom(Math.exp(-e.deltaY * (e.ctrlKey ? .01 : .0014)), e.clientX, e.clientY); }, { passive: false });
      c.addEventListener('contextmenu', e => e.preventDefault());
      window.addEventListener('resize', () => this.resize());
      window.addEventListener('keydown', e => {
        if (e.key === 'Tab') this.keyboard = true;
        if (e.key === 'Escape') { if (this.hud.modal) { if (!this.hud.view(this.hud.modal, true).locked) this.act('close-modal', {}); } else if (this.hud.page) this.act('close', {}); return; }
        if (e.target.matches && e.target.matches('input') || e.ctrlKey || e.metaKey || this.hud.modal) return;
        const k = { ArrowLeft: [60, 0], ArrowRight: [-60, 0], ArrowUp: [0, 60], ArrowDown: [0, -60] }[e.key];
        if (k && document.activeElement === c) { cam.pan(...k); e.preventDefault(); }
        else if (e.key === '+' || e.key === '=') cam.zoom(1.15, innerWidth / 2, innerHeight / 2);
        else if (e.key === '-') cam.zoom(1 / 1.15, innerWidth / 2, innerHeight / 2);
        else if (e.key.toLowerCase() === 'u') { this.keyboard = true; this.act('page', { page: 'usine' }); }
      });
      document.addEventListener('visibilitychange', () => {
        if (document.hidden) { this.save(true); this.sound.sleep(true); this.away = utc(); return; }
        this.sound.sleep(this.frozen); this.last = performance.now(); if (!this.frozen) this.back();
      });
      window.addEventListener('pagehide', () => this.save(true));
      window.addEventListener('storage', e => { if (e.key === ROOT + '/onglet') this.guard(); });
    }
    // Retour sur l'onglet : le temps caché compte comme une absence.
    back() {
      if (!this.away || this.session.showcase) return;
      const gone = utc() - this.away; this.away = 0;
      if (gone < 20) { this.session.markTime(utc()); return; }
      this.returned = this.session.creditAbsence(utc()); this.save(true);
      if (!this.hud.modal) this.welcome();
    }
    tap(x, y) {
      const hit = this.world.pick(this.session, this.camera, x, y);
      if (hit === 'offer') this.act('offer', {});
      else if (hit !== null) { this.sound.play('clic'); this.session.state.hintSeen = true; this.inspect(hit); }
      else if (this.hud.page) this.act('close', {});
    }

    // ---------------------------------------------------------------- boucle
    second() {
      const g = this.session, w = g.state.wallet, m = this.hud.modal;
      this.seconds++;
      if (this.frozen) return;
      w.playedSecond(utc());
      const clear = !this.hud.page && !m && !g.showcase;
      w.mapSecond(Math.floor(g.ordinaryIncome), g.coachAvailable, clear);
      if (m && m.name === 'offre' && (w.offer !== m.offer || w.shownAt !== m.stamp)) this.hud.dismiss();
      if (!g.showcase) g.markTime(utc());
      if (this.seconds % 12 === 0) this.save(true);
      if (this.seconds % 2 === 0) this.guard();
    }
    video(dt) {
      const m = this.hud.modal; if (!m || m.name !== 'video') return;
      m.age += dt; if (m.age < m.length) return;
      const g = this.session; this.hud.dismiss();
      const ok = U.transact(g, (w, c) => m.then === 'double' ? w.collect(m.ticket, 2, c) : w.redeem(m.offer, m.stamp, c), () => g.showcase || this.save());
      this.sound.play(ok ? 'objectif' : 'refus');
      this.hud.toast(ok ? (m.then === 'double' ? 'Gains doublés' : m.offer === 'prime' ? 'Commande encaissée' : 'Le car arrive') : 'Offre terminée', ok ? 'gold' : '');
      if (!ok && m.then === 'double') this.hud.ask('retour');
    }
    frame(now) {
      const dt = Math.min(.25, Math.max(0, (now - this.last) / 1000)); this.last = now;
      const o = this.settings, cam = this.camera, time = now / 1000;
      this.clock.advance(dt, this.frozen, () => { this.session.step(); if (this.session.tick % Hz === 0) this.second(); });
      this.video(dt);
      this.tickUi = (this.tickUi || 0) + dt; if (this.tickUi > .2) { this.tickUi = 0; this.hud.refresh(); }
      const cover = this.hud.covered, ease = o.reduced ? 1 : 1 - Math.exp(-dt * 10); cam.bottom += (cover[0] - cam.bottom) * ease; cam.right += (cover[1] - cam.right) * ease;
      cam.free = { top: 62 * this.unit, bottom: this.hud.page ? cover[0] : 84 * this.unit, right: cover[1], sheet: cover[0] };
      cam.step(dt, o.reduced); cam.update();
      const t = o.reduced ? 1 : this.clock.interpolation;
      this.world.draw(this.session, t, dt, time, cam, { particles: o.particles && !o.reduced, still: o.reduced });
      this.gl.render(cam, o.reduced ? 0 : time, [.42, .68, .32], true);
      this.over.draw(this.session, t, dt, time, cam, this.world, { busy: this.hud.busy, reduced: o.reduced, hint: !this.session.state.hintSeen && !this.hud.page && !this.hud.modal });
      requestAnimationFrame(t => this.frame(t));
    }
  }

  U.applyPrices(Site, U.Prices);
  try { U.game = new Game(); }
  catch (e) { console.error(e); el('hud').innerHTML = `<div class="veil"><section class="modal"><header><h1>Affichage impossible</h1></header><div class="body"><p class="center">${/WebGL/.test(e.message) ? 'Ce navigateur ne propose pas WebGL2. Essayez une version récente de Safari, Chrome, Edge ou Firefox.' : U.escape(e.message)}</p></div></section></div>`; }
})(Usine);
