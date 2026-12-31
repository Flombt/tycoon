// Port de ParkApp.cs : assemble session, monde, HUD, son et sauvegarde. C'est le seul fichier qui connaît tout le monde.
(function (TF) {
  'use strict';
  const { Session, Monde, Hud, Son, RevisionStore, STEP, wallet } = TF, REGLAGES = 'trone/reglages', PROPRIETAIRE = 'trone/proprietaire';
  const DEFAUT = { musique: 40, effets: 70, calme: false, grand: false, particules: true, illimite: false, offres: true };
  const utc = () => Math.floor(Date.now() / 1000);
  const memoire = () => { const m = new Map(); return { getItem: k => m.has(k) ? m.get(k) : null, setItem: (k, v) => m.set(k, String(v)) }; };

  class Jeu {
    constructor() {
      try { localStorage.setItem('trone/essai-ecriture', '1'); localStorage.removeItem('trone/essai-ecriture'); this.disque = localStorage; } catch (e) { this.disque = memoire(); this.sansDisque = true; }
      const garde = this.disque.getItem(REGLAGES); this.prefs = TF.relireReglages(garde, DEFAUT); if (!garde) this.prefs.calme = matchMedia('(prefers-reduced-motion: reduce)').matches;      // au premier lancement seulement
      this.jeton = Math.random().toString(36).slice(2); this.disque.setItem(PROPRIETAIRE, this.jeton);
      this.son = new Son(this.prefs); this.monde = new Monde(document.getElementById('vue'), document.getElementById('dessus'));
      this.monde.finSuivi = () => { this.son.jouer('vente'); this.monde.recentrer(); };
      this.charger(); this.hud = new Hud(document.getElementById('hud'), this); this.appliquer(); this.brancher(); this.taille();
      if (this.recupere) this.hud.annoncer('Sauvegarde précédente rétablie'); else if (this.sansDisque) this.hud.annoncer('Sauvegarde indisponible sur ce navigateur');
      this.accueillir(); this.reste = 0; this.horloge = 0; this.vuA = 0; this.avant = performance.now(); requestAnimationFrame(t => this.image(t));
    }

    // ------------------------------------------------------------------ parties et sauvegardes
    charger() {
      const illimite = this.prefs.illimite; this.archive = new RevisionStore(this.disque, illimite ? 'trone/essai' : 'trone/normal');
      const s = this.archive.load(d => new Session(TF.site, d, { unlimited: illimite })); this.recupere = this.archive.recovered;
      this.lier(s || new Session(TF.site, null, { unlimited: illimite }));
      this.s.creditAbsence(utc());
    }
    lier(session) { this.s = session; session.state.reducedMotion = this.prefs.calme; session.state.wallet.quiet = !this.prefs.offres; this.monde.lier(session); session.on(this.oreille = this.oreille || ((k, d) => this.entendre(k, d))); }
    // L'appui sur « Sauvegarder » (demande) reçoit toujours une réponse ; les sauvegardes automatiques ne préviennent qu'une fois.
    sauver(demande) {
      const AILLEURS = 'Pas sauvegardé : partie ouverte dans un autre onglet', dire = (t, deja) => { if (demande || !deja) this.hud.annoncer(t); return false; };
      if (this.s.showcase) return dire('Démonstration jamais sauvegardée. Ta partie t’attend, intacte', true);
      if (this.perdu) return dire(AILLEURS, true);
      try {
        const qui = this.disque.getItem(PROPRIETAIRE); if (!qui) this.disque.setItem(PROPRIETAIRE, this.jeton); else if (qui !== this.jeton) { this.perdu = true; return dire(AILLEURS, false); }
        this.s.state.lastUtc = Math.max(this.s.state.lastUtc, utc()); this.archive.save(this.s.state);
      } catch (e) { const deja = this.averti; this.averti = true; return dire('Sauvegarde impossible', deja); }
      this.averti = false; if (this.sansDisque) return dire('Sauvegarde indisponible sur ce navigateur', true);      // gardée en mémoire seulement : elle ne survivra pas à la page
      if (demande) this.hud.annoncer('Partie sauvegardée'); return true;
    }
    accueillir() { if (this.s.state.wallet.baseCash) this.hud.ouvrir('retour'); }
    entendre(k, d) {
      if (k === 'opened') this.son.jouer(d.parking ? 'achat' : 'ouverture');
      if (k === 'goal') { this.son.jouer('objectif'); this.hud && this.hud.annoncer(`${TF.ic('piece')}<span>${TF.esc(d.goal.label)}</span><span class="nb">+${TF.nb(d.goal.reward)}</span>`); }
      if (k === 'sale') this.son.jouer('vente'); if (k === 'cycle' && this.s.site.facilities[d.index].id === 'essai') this.son.jouer('chasse');
    }

    // ------------------------------------------------------------------ actions du HUD
    acheter(cle) {
      const [kind, k] = cle.split(':'), q = this.s.quote(kind, +k); if (!this.s.buy(q)) return false;
      this.son.jouer('achat'); if (kind === 'level' && !q.level) { this.hud.page && this.hud.page.nom === 'usine' ? this.focaliser('atelier', +k) : 0; } if (kind === 'zone') { this.hud.fermer(); const m = this.monde; m.viser(+k === 1 ? 0 : 20, +k === 1 ? 41 : 52, m.H * 0.42, m.base); m.moved = true; }
      return true;
    }
    agir(act) {
      const [a, b, c] = act.split(':'), s = this.s, st = s.state, w = st.wallet, clic = () => this.son.jouer('clic');
      switch (a) {
        case 'fermer': if (this.hud.page && this.hud.page.nom === 'video') return false; clic(); if (this.hud.page && this.hud.page.nom === 'retour') wallet.collect(st, w.ticket, 1); this.hud.fermer(); break;
        case 'centrer': clic(); this.monde.recentrer(); break; case 'lacher': clic(); this.monde.recentrer(); break;
        case 'suivre': { const i = +b, l = st.items.filter(o => o.at === i && !s.where(o).hidden), n = l.length ? l : s.belt; if (!n.length) return false; clic(); const it = n[Math.floor(n.length / 2)]; this.hud.fermer(); this.monde.suivi = it.id; this.monde.moved = true; break; }
        case 'boost': if (!s.buyBoost(this.devis)) return false; this.son.jouer('achat'); break;
        case 'echange': if (!wallet.exchange(st, +b, s.standardMinute)) return false; this.son.jouer('achat'); break;
        case 'pack': if (!s.unlimited || s.showcase) return false; w.gems += +b; this.son.jouer('achat'); break;
        case 'cadeau': if (!wallet.claimGift(w)) return false; this.son.jouer('objectif'); break;
        case 'offre': if (!wallet.redeem(st, w.offer, w.shownAt)) return false; this.son.jouer('objectif'); break; case 'refuser': clic(); wallet.dismiss(w); break;
        case 'garder': wallet.collect(st, w.ticket, 1); clic(); this.hud.fermer(); break;
        case 'tripler': if (!wallet.collect(st, w.ticket, 3)) return false; this.son.jouer('objectif'); this.hud.fermer(); break;
        case 'video': clic(); this.video = 5; this.ticketVideo = w.ticket; this.hud.ouvrir('video'); break; case 'couper': clic(); this.video = 0; this.hud.ouvrir('retour'); break;
        case 'saison': if (!s.startSeason()) return false; this.son.jouer('ouverture'); this.hud.fermer(); this.lier(s); this.monde.recentrer(); this.sauver(); break;
        case 'pref': this.prefs[b] = !this.prefs[b]; clic(); if (b === 'illimite') this.changerProfil(); this.appliquer(); break;
        case 'vol': this.prefs[b] = TF.clamp(this.prefs[b] + +c, 0, 100); this.appliquer(); clic(); break;
        case 'max': this.vitrine(); break; case 'sauver': if (!this.sauver(true)) return false; clic(); break;
        case 'aide': clic(); st.hintSeen = false; this.hud.fermer(); this.monde.recentrer(); break; case 'demander': clic(); this.confirme = true; break; case 'annuler': clic(); this.confirme = false; break;
        case 'reset': { if (s.showcase) return false; const n = Session.recommencer(s); n.state.lastUtc = utc(); this.confirme = false; this.lier(n); this.hud.fermer(); this.monde.recentrer(); this.sauver(); this.son.jouer('ouverture'); break; }
      }
      return true;
    }
    changerProfil() { if (this.s.showcase) this.enPause = null; else { this.prefs.illimite = !this.prefs.illimite; this.sauver(); this.prefs.illimite = !this.prefs.illimite; } this.charger(); this.monde.recentrer(); }
    vitrine() {   // « Tout au maximum » : la partie réelle attend, intacte, et revient au second appui
      this.son.jouer('ouverture');
      if (this.s.showcase) { const s = this.enPause; this.enPause = null; if (s) { this.lier(s); s.creditAbsence(utc()); } else this.charger(); } else { this.sauver(); this.enPause = this.s; this.lier(Session.complete(TF.site)); }
      this.hud.fermer(); this.monde.recentrer(); if (this.s.showcase) { this.monde.zoomer(0.72); this.monde.viser(5, 24, this.monde.H / 2); }
    }
    renommer(t) { t = t.replace(/\s+/g, ' ').trim().slice(0, 22); if (t) this.s.state.name = t; this.hud.dessiner(); }
    appliquer() {
      const p = this.prefs; this.disque.setItem(REGLAGES, JSON.stringify(p)); document.documentElement.classList.toggle('grand', p.grand); document.documentElement.classList.toggle('calme', p.calme);
      this.monde.particules = p.particules; this.s.state.reducedMotion = p.calme; const w = this.s.state.wallet; w.quiet = !p.offres; if (!p.offres) wallet.dismiss(w); this.son.volumes();
    }
    get offreVisible() { return !this.s.showcase && !!this.s.state.wallet.offer; }
    focaliser(page, k) {
      const m = this.monde; m.selected = page === 'atelier' ? k : -1; if (page !== 'atelier' && page !== 'quai') { if (this.retourVue && !page) { [m.cam.tx, m.cam.tz, m.cam.tp] = this.retourVue; this.retourVue = null; } return; }
      this.retourVue = this.retourVue || [m.cam.tx, m.cam.tz, m.cam.tp]; m.suivi = 0;
      m.cadrer(page === 'quai' ? -1 : k, Math.max(150, this.hud.sommet()));
    }

    // ------------------------------------------------------------------ gestes sur la carte
    brancher() {
      const c = this.monde.canvas, doigts = new Map(); let ecart = 0, bouge = 0, tape = 0;
      const lieu = e => [e.clientX, e.clientY], deux = () => { const [a, b] = [...doigts.values()]; return [Math.hypot(a[0] - b[0], a[1] - b[1]), (a[0] + b[0]) / 2, (a[1] + b[1]) / 2]; };
      c.addEventListener('pointerdown', e => { this.son.eveiller(); if (this.hud.double(e)) return; c.setPointerCapture(e.pointerId); doigts.set(e.pointerId, lieu(e)); if (doigts.size === 1) { bouge = 0; tape = e.timeStamp; } if (doigts.size === 2) { ecart = deux()[0]; bouge = 99; } });
      c.addEventListener('pointermove', e => {
        const o = doigts.get(e.pointerId); if (!o) return; const n = lieu(e), dx = n[0] - o[0], dy = n[1] - o[1];
        if (doigts.size === 1) { bouge += Math.hypot(dx, dy); if (bouge > 8) { this.retourVue = null; this.monde.glisser(dx, dy); } doigts.set(e.pointerId, n); return; }
        const [, ax, ay] = deux(); doigts.set(e.pointerId, n); const [d, bx, by] = deux(); this.monde.glisser(bx - ax, by - ay); if (ecart) this.monde.zoomer(d / ecart, bx, by); ecart = d;
      });
      const fin = e => { if (!doigts.delete(e.pointerId)) return; if (e.type === 'pointerup' && bouge <= 8 && !doigts.size && e.timeStamp - tape < 600) this.toucher(e.clientX, e.clientY); };
      c.addEventListener('pointerup', fin); c.addEventListener('pointercancel', fin);
      c.addEventListener('wheel', e => { e.preventDefault(); this.retourVue = null; this.monde.zoomer(Math.exp(-TF.clamp(e.deltaY, -120, 120) * 0.0022), e.clientX, e.clientY); }, { passive: false });
      addEventListener('keydown', e => {
        if (e.target.nodeName === 'INPUT') return; if (e.key === 'Escape') this.agir('fermer'); const p = { ArrowLeft: [60, 0], ArrowRight: [-60, 0], ArrowUp: [0, 60], ArrowDown: [0, -60] }[e.key]; if (p && !this.hud.page) { this.monde.glisser(...p); e.preventDefault(); }
        if (!this.hud.page && (e.key === '+' || e.key === '=')) this.monde.zoomer(1.15); if (!this.hud.page && e.key === '-') this.monde.zoomer(1 / 1.15);
      });
      addEventListener('resize', () => this.taille());
      document.addEventListener('visibilitychange', () => { if (document.hidden) { this.sauver(); this.son.pause(true); } else { this.son.pause(false); this.avant = performance.now(); if (!this.s.showcase) { this.s.creditAbsence(utc()); if (!this.hud.page) this.accueillir(); } } });
      addEventListener('pagehide', () => this.sauver());
    }
    toucher(x, y) {
      const q = this.monde.toucher(x, y), p = this.hud.page; if (p && (p.nom === 'video' || p.nom === 'retour')) return;
      if (!q) { if (p) this.agir('fermer'); return; }
      if (q.kind === 'prime') { this.agir('offre'); this.hud.dessiner(); return; }
      this.son.jouer('clic'); if (q.kind === 'atelier') this.s.state.hintSeen = true; this.hud.ouvrir(q.kind, q.index);
    }
    taille() { const r = this.monde.canvas.getBoundingClientRect(); this.monde.taille(Math.max(1, r.width), Math.max(1, r.height), Math.min(2, devicePixelRatio || 1)); }

    image(t) {
      requestAnimationFrame(n => this.image(n));
      const dt = Math.min(0.25, Math.max(0, (t - this.avant) / 1000)); this.avant = t; if (document.hidden) return;
      this.reste += dt; let n = 0; while (this.reste >= STEP && n++ < 8) { this.s.step(); this.monde.capture(); this.reste -= STEP; } if (this.reste > STEP) this.reste = 0;
      this.horloge += dt;
      while (this.horloge >= 1) { this.horloge--; const w = this.s.state.wallet; if (!this.s.showcase) { wallet.playedSecond(w, utc()); if (!this.hud.page) wallet.mapSecond(w, this.s.standardMinute, this.s.groupFree); } if (++this.secondes % 10 === 0) this.sauver(); }
      if (this.hud.page && this.hud.page.nom === 'video') { this.video -= dt; if (this.video <= 0) { wallet.collect(this.s.state, this.ticketVideo, 2); this.son.jouer('objectif'); this.hud.fermer(); } }
      if (t - this.vuA > 120) { this.vuA = t; this.hud.dessiner(); }
      this.monde.image(Math.min(dt, 0.1), Math.min(1, this.reste / STEP)); this.hud.chaqueImage();
    }
  }
  Jeu.prototype.secondes = 0;
  addEventListener('DOMContentLoaded', () => {
    try { TF.jeu = new Jeu(); } catch (e) { const d = document.createElement('div'); d.className = 'panne'; d.textContent = /WebGL2/.test(e.message) ? 'Ce navigateur ne propose pas WebGL2. Ouvrez le jeu dans Chrome, Edge, Firefox ou Safari à jour.' : 'Le jeu n’a pas pu démarrer : ' + e.message; document.body.append(d); throw e; }
  });
})(globalThis.TF = globalThis.TF || {});
