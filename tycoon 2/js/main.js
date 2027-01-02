// Assemble tout : horloge, gestes, sauvegarde, réglages. Une seule boucle ; la partie avance à 30 pas par seconde.
(function () {
  'use strict';
  const S = T.Session, { nombre } = T.format, $ = id => document.getElementById(id), utc = () => Date.now() / 1000;
  const DEFAULTS = { musique: 40, effets: 70, calme: false, grand: false, neige: true, essai: false };

  class Game {
    constructor() {
      this.site = T.makeSite();
      this.disk = this.openDisk();
      this.settings = Object.assign({}, DEFAULTS, this.readSettings());
      if (this.settings.calme === false && this.settings.choisi !== true && matchMedia('(prefers-reduced-motion: reduce)').matches) this.settings.calme = true;
      this.profile = this.settings.essai ? 'essai' : 'normale';
      this.canvas = $('monde');
      this.over = $('cadrans');
      this.pen = this.over.getContext('2d');
      this.sound = new T.Sound(this.settings);
      this.camera = new T.Camera();
      this.load();
      this.engine = new T.Engine(this.canvas);
      this.world = new T.World(this.engine, this.session);
      this.ui = new T.Interface(this, $('interface'));
      this.follow = null;
      this.left = 0; this.last = 0; this.second = 0; this.slow = 0; this.quality = 1;
      this.apply();
      this.camera.first = this.world.start();
      this.resize();
      this.camera.home();
      this.gestures();
      addEventListener('resize', () => this.resize());
      document.addEventListener('visibilitychange', () => this.visible(!document.hidden));
      addEventListener('pagehide', () => this.save());
      this.canvas.addEventListener('webglcontextlost', e => { e.preventDefault(); this.save(); T.fail('L’affichage s’est interrompu. La partie est sauvegardée : rechargez la page.'); });
      if (this.message) this.ui.say('disque', this.message);
      this.welcomeBack();
      this.ui.update();
      requestAnimationFrame(t => { this.last = t; this.loop(t); });
    }
    // Sans stockage (navigation privée stricte), le jeu reste jouable et le dit.
    openDisk() {
      try { const d = localStorage; d.setItem('vallee/essai-ecriture', '1'); d.removeItem('vallee/essai-ecriture'); return d; }
      catch (e) { const m = new Map(); this.volatile = true; return { getItem: k => m.has(k) ? m.get(k) : null, setItem: (k, v) => m.set(k, v), removeItem: k => m.delete(k) }; }
    }
    readSettings() { try { return JSON.parse(this.disk.getItem('vallee/reglages')) || {}; } catch (e) { return {}; } }

    load() {
      this.store = new T.RevisionStore(this.disk, 'vallee/' + this.profile);
      const saved = this.store.load(text => S.read(this.site, text));
      this.message = this.volatile ? 'Ce navigateur ne garde pas la partie' : '';
      if (this.store.damaged) { this.store.setAside(Date.now()); this.message = 'Sauvegarde illisible, mise de côté'; }
      else if (this.store.recovered) this.message = 'Sauvegarde précédente reprise';
      this.session = saved || new S(this.site);
      this.session.unlimited = this.profile === 'essai';
      this.listen();
      this.credit = saved ? this.session.creditAbsence(utc()) : (this.session.markTime(utc()), 0);
    }
    // Un seul abonné par partie : revenir à une partie déjà écoutée ne double pas ses sons.
    listen() {
      this.session.listeners.length = 0;
      this.session.sight = (at, nose) => this.camera.shows(at, nose, S.CAR_LENGTH / 2);
      this.session.on(e => {
        if (e.kind === 'vente') this.sound.fx('vente');
        else if (e.kind === 'ouvert') { this.sound.fx('ouvert'); }
        else if (e.kind === 'objectif') { this.sound.fx('objectif'); this.ui.say('cible', T.format.esc(this.site.goals[e.index].label), '+ ' + nombre(e.coins) + (e.gems ? ' et ' + e.gems + ' flocons' : '')); }
      });
    }
    swap(session) {
      this.session = session;
      this.listen();
      this.world.bind(session);
      this.follow = null;
      this.ui.close();
      this.camera.home();
      this.camera.bounds = this.world.bounds;
    }
    save(loud) {
      if (this.session.showcase || this.erasing) return false;
      this.session.markTime(utc());
      let ok = false;
      // Un état incohérent n'écrase jamais une bonne sauvegarde.
      try { const text = this.session.write(); this.verify(text); ok = this.store.save(text); } catch (e) { ok = false; }
      if (loud) this.ui.say('disque', ok ? 'Partie sauvegardée' : 'Sauvegarde impossible');
      if (!ok && !loud && !this.warned && this.ui) { this.warned = true; this.ui.say('disque', this.store.stale ? 'La vallée est ouverte dans une autre fenêtre' : 'Sauvegarde impossible'); }
      if (ok) this.warned = false;
      return ok;
    }
    // Relit le texte avec les règles de reprise, dans une partie témoin gardée pour cela.
    verify(text) {
      const copy = JSON.parse(text);
      copy.wallet = new T.Wallet(copy.wallet);
      this.witness = this.witness || new S(this.site);
      this.witness.state = copy;
      this.witness.restore();
    }
    welcomeBack() { if (this.session.state.wallet.baseCash > 0 && !this.session.showcase) this.ui.open('retour'); else if (this.credit > 0) this.ui.say('piece', 'Pendant votre absence', '+ ' + nombre(this.credit)); this.credit = 0; }
    visible(on) {
      if (!on) { this.save(); this.sound.pause(true); this.hiddenAt = utc(); return; }
      this.sound.pause(false);
      if (this.hiddenAt && !this.session.showcase) this.credit = utc() - this.hiddenAt > 20 ? this.session.creditAbsence(utc()) : 0;
      this.last = performance.now();
      this.welcomeBack();
    }

    // ---------------------------------------------------------------- réglages et profils
    apply() {
      document.body.classList.toggle('grand', this.settings.grand);
      document.body.classList.toggle('calme', this.settings.calme);
      this.sound.volumes();
    }
    set(key, value) {
      if (key === 'nom') { this.session.state.name = String(value).slice(0, 24); return; }
      this.settings[key] = key === 'musique' || key === 'effets' ? +value : !!value;
      if (key === 'calme') this.settings.choisi = true;
      try { this.disk.setItem('vallee/reglages', JSON.stringify(this.settings)); } catch (e) { /* le réglage vaut pour cette visite */ }
      this.apply();
    }
    toggleOffers() { const w = this.session.state.wallet; w.quiet = !w.quiet; if (w.quiet) w.dismiss(); }
    toggleTrial() {
      this.save();
      this.set('essai', this.profile !== 'essai');
      this.profile = this.settings.essai ? 'essai' : 'normale';
      this.load();
      this.credit = 0;
      this.swap(this.session);
      this.ui.say(this.profile === 'essai' ? 'infini' : 'sapin', this.profile === 'essai' ? 'Vallée d’essai, enregistrée à part' : 'De retour dans votre vallée');
    }
    toggleShowcase() {
      if (this.session.showcase) { const own = this.own; this.own = null; own.markTime(utc()); this.swap(own); return; }
      this.save();
      this.own = this.session;
      this.swap(S.complete(this.site));
      this.camera.h = this.camera.portrait ? 26 : 22;
      this.ui.say('etoile', 'Tout est construit. Votre vallée vous attend');
    }
    erase() { this.store.clear(); this.session = new S(this.site); this.session.unlimited = this.profile === 'essai'; this.session.markTime(utc()); this.swap(this.session); this.save(); this.ui.say('sapin', 'Une nouvelle vallée commence'); }

    // ---------------------------------------------------------------- achats
    buy(kind, index, quiet) {
      const s = this.session, o = s.quote(kind, index), first = kind === 'level' && o.level === 0;
      if (!s.buy(o)) { if (!quiet) this.sound.fx('refus'); return false; }
      this.sound.fx('achat');
      if (s.state.hint < 2) s.state.hint = Math.max(s.state.hint, 1);
      if (first) { const f = this.site.facilities[index]; this.ui.close(); this.camera.frame(f.x, f.z + f.d * .3, Math.max(this.camera.portrait ? 16 : 13, f.w * (this.camera.portrait ? 1 : .8)), .48); this.camera.moved = true; this.follow = null; }
      if (kind === 'zone') { const n = this.site.nodes[s.firsts[index]]; this.ui.close(); this.camera.frame(n.x, n.z, 19, .5); this.camera.moved = true; this.follow = null; }
      this.save();
      return true;
    }
    tx(change, sound) { const ok = T.transaction(this.session, change, () => this.session.showcase || this.save()); this.sound.fx(ok ? sound || 'achat' : 'refus'); return ok; }
    boost(q) { const ok = this.session.buyBoost(q); this.sound.fx(ok ? 'ouvert' : 'refus'); if (ok) { this.save(); this.ui.close(); } return ok; }
    exchange(k, minute) { return this.tx((w, c) => w.exchange(k, minute, c)); }
    claimGift() { return this.tx((w, c) => w.claimGift() ? c : -1, 'objectif'); }
    redeem(offer, stamp) { const ok = this.tx((w, c) => w.redeem(offer, stamp, c), offer === 'traineau' ? 'traineau' : 'objectif'); if (ok) this.ui.close(); return ok; }
    collect(times, ticket) { const ok = this.tx((w, c) => w.collect(ticket, times === 3, c)); return ok; }
    season() { if (!this.session.startSeason()) return false; this.sound.fx('objectif'); this.camera.home(); this.ui.close(); this.save(); this.ui.say('calendrier', 'Hiver ' + (this.session.state.season + 1)); return true; }

    // ---------------------------------------------------------------- aide du départ : deux bulles, liées à deux gestes
    hint() {
      const st = this.session.state;
      if (this.session.showcase || st.hint >= 2 || this.follow) return null;
      return st.hint === 0 ? { text: 'Ouvrez la mise en filet depuis le Parc' } : { text: 'Touchez un bâtiment pour l’améliorer', free: true };
    }
    show(index) {
      const c = this.camera, s = this.session;
      if (s.state.hint === 1) s.state.hint = 2;
      this.follow = null;
      this.ui.open('batiment', index);
      if (!s.raised(index)) return;
      // La carte ne bouge que si la fiche ou les compteurs cacheraient une partie du bâtiment, faîte et pièces mobiles compris.
      const shape = this.world.outline(index), area = this.ui.area();
      if (c.sees(shape, area)) return;
      c.show(shape, area, c.portrait ? Math.min(c.h, 19) : c.h);
    }
    followOne(index) {
      const all = this.session.state.visitors, v = all.filter(o => o.goal === index && o.phase !== 'sortie' && o.phase !== 'retrait').pop() || all.find(o => o.phase === 'marche') || all[0];
      if (!v) return;
      this.follow = v.id;
      this.ui.close();
      this.camera.h = Math.min(this.camera.h, this.camera.portrait ? 11 : 9);
    }
    followText() {
      const s = this.session, v = s.state.visitors.find(o => o.id === this.follow);
      if (!v) return '';
      const place = i => this.site.facilities[i].label;
      if (v.phase === 'usage' || v.phase === 'assis') return place(v.goal);
      if (v.phase === 'retrait') return 'Quitte la file';
      if (v.phase === 'file') return 'File · ' + place(v.goal);
      if (v.goal >= 0) return 'Vers · ' + place(v.goal);
      return v.leaving ? (v.tree ? 'Rentre avec son sapin' : 'Rentre') : 'Se promène';
    }

    // ---------------------------------------------------------------- gestes : glisser, pincer, molette, toucher
    gestures() {
      const c = this.canvas, on = new Map();
      let travel = 0, spread = 0, middle = null, start = 0;
      const pair = () => { const [a, b] = [...on.values()]; return { d: Math.hypot(a.x - b.x, a.y - b.y), x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 }; };
      c.addEventListener('pointerdown', e => {
        this.sound.wake();
        c.setPointerCapture(e.pointerId);
        on.set(e.pointerId, { x: e.clientX, y: e.clientY });
        if (on.size === 1) { travel = 0; start = performance.now(); } else { travel = 99; const p = pair(); spread = p.d; middle = p; }
      });
      c.addEventListener('pointermove', e => {
        const p = on.get(e.pointerId);
        if (!p) return;
        const dx = e.clientX - p.x, dy = e.clientY - p.y;
        p.x = e.clientX; p.y = e.clientY;
        if (on.size === 1) {
          travel += Math.hypot(dx, dy);
          if (travel > 7) { this.camera.pan(dx, dy); this.follow = null; }
        } else if (on.size === 2) {
          const q = pair();
          this.camera.pan(q.x - middle.x, q.y - middle.y);
          if (q.d > 20 && spread > 20) this.camera.zoom(spread / q.d, q.x, q.y);
          spread = q.d; middle = q; this.follow = null;
        }
      });
      const up = e => {
        const had = on.delete(e.pointerId);
        if (had && e.type === 'pointerup' && on.size === 0 && travel <= 7 && performance.now() - start < 600) this.tap(e.clientX, e.clientY);
        if (on.size === 1) travel = 99;
      };
      c.addEventListener('pointerup', up);
      c.addEventListener('pointercancel', up);
      // Un pincement au pavé tactile arrive comme une molette avec « ctrl » : l'image suit alors les doigts.
      c.addEventListener('wheel', e => { e.preventDefault(); const k = e.deltaMode === 1 ? 16 : 1, step = Math.max(-60, Math.min(60, e.deltaY * k)); this.camera.zoom(Math.exp(step * (e.ctrlKey ? .01 : .0032)), e.clientX, e.clientY); this.follow = null; }, { passive: false });
      addEventListener('keydown', e => {
        this.keyboard = true;
        if (e.target.matches && e.target.matches('input')) return;
        const step = 60, k = { ArrowLeft: [step, 0], ArrowRight: [-step, 0], ArrowUp: [0, step], ArrowDown: [0, -step] }[e.key];
        if (k) { this.camera.pan(k[0], k[1]); this.follow = null; }
        else if (e.key === '+' || e.key === '=') this.camera.zoom(.88, innerWidth / 2, innerHeight / 2);
        else if (e.key === '-') this.camera.zoom(1.14, innerWidth / 2, innerHeight / 2);
      });
      addEventListener('pointerdown', () => { this.keyboard = false; }, true);
    }
    tap(x, y) {
      const hit = this.world.pick(this.camera, x, y);
      if (!hit) { this.ui.close(); return; }
      this.sound.fx('touche');
      if (hit.kind === 'batiment') this.show(hit.index);
      else this.ui.open(hit.kind);
    }

    // ---------------------------------------------------------------- image
    resize() {
      const w = innerWidth, h = innerHeight, d = Math.min(2, devicePixelRatio || 1) * this.quality;
      for (const c of [this.canvas, this.over]) { c.width = Math.round(w * d); c.height = Math.round(h * d); }
      this.pixel = d;
      this.camera.bounds = this.world.bounds;
      this.camera.resize(w, h);
    }
    loop(t) {
      const dt = Math.min(.25, Math.max(0, (t - this.last) / 1000));
      this.last = t;
      const s = this.session;
      this.left += dt * S.HZ;
      let n = Math.min(8, Math.floor(this.left));
      this.left -= Math.floor(this.left);
      while (n-- > 0) s.step();
      this.second += dt;
      if (this.second >= 1) {
        this.second -= 1;
        if (!s.showcase) {
          const w = s.state.wallet, clear = !this.ui.page && !document.hidden;
          w.playedSecond(Math.floor(utc()));
          if (clear) w.mapSecond(s.standardMinute, s.coachAvailable, s.state.hint >= 2 && s.openCount >= 3);
          s.markTime(utc());
          this.saves = (this.saves || 0) + 1;
          if (this.saves % 10 === 0) this.save();
        }
      }
      if (this.follow) {
        const v = s.state.visitors.find(o => o.id === this.follow);
        if (!v || v._x === undefined) { if (!v) this.follow = null; } else { this.camera.goal = null; this.camera.moved = true; const k = 1 - Math.exp(-dt * 5); this.camera.x += (v._x - this.camera.x) * k; this.camera.z += (v._z - this.camera.z) * k; }
      }
      this.camera.bounds = this.world.bounds;
      this.camera.update(dt, this.settings.calme);
      this.world.frame(dt, this.camera, { alpha: Math.min(1, this.left), still: this.settings.calme, flakes: this.settings.neige && !this.settings.calme ? 260 : 0, pixel: this.pixel, gift: s.state.wallet.offer === 'traineau' && !s.showcase });
      this.drawDials();
      this.tock = (this.tock || 0) + dt;
      if (this.tock > .12) { this.tock = 0; this.ui.update(); }
      // Un appareil lent dessine un peu moins de points, jamais moins de pas de simulation.
      if (dt > .034 && dt < .2) this.slow++; else this.slow = Math.max(0, this.slow - 1);
      if (this.slow > 90 && this.quality > .55) { this.quality *= .8; this.slow = 0; this.resize(); }
      requestAnimationFrame(q => this.loop(q));
    }
    // Cadran : anneau ivoire, disque marine, secteur doré depuis midi, moyeu clair.
    drawDials() {
      const p = this.pen, d = this.pixel, c = this.camera;
      p.setTransform(d, 0, 0, d, 0, 0);
      p.clearRect(0, 0, c.width, c.height);
      for (const { x, y, r, t } of T.placeDials(c, this.world.dials, this.ui.solid, this.world.signs())) {
        const ring = (q, f) => { p.fillStyle = f; p.beginPath(); p.arc(x, y, q, 0, 7); p.fill(); };
        p.fillStyle = 'rgba(16,54,71,.25)'; p.beginPath(); p.arc(x, y + 1.6, r + .6, 0, 7); p.fill();
        ring(r, '#fffbe8'); ring(r * .8, '#103647');
        p.fillStyle = '#ffc23d'; p.beginPath(); p.moveTo(x, y); p.arc(x, y, r * .8, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * t); p.fill();
        ring(r * .26, '#fffbe8');
      }
    }
  }

  T.fail = text => { const p = $('panne'); p.hidden = false; p.textContent = text; };
  addEventListener('DOMContentLoaded', () => {
    try { T.jeu = new Game(); }
    catch (e) { T.fail(/WebGL/.test(e.message) ? 'Ce jeu a besoin de WebGL 2. Activez l’accélération graphique du navigateur, ou essayez une version récente de Chrome, Firefox ou Safari.' : 'Le jeu n’a pas pu démarrer : ' + e.message); throw e; }
  });
})();
