// Démarrage, boucle, gestes sur la ville, sauvegarde. Équivalent de Park/ParkApp.cs.
(function (T) {
  'use strict';
  const S = T.SITE, X = T.Session, P = T.Portefeuille, I = T.Icones, $ = id => document.getElementById(id), utc = () => Date.now() / 1000;
  const magasin = (() => { try { localStorage.setItem('cles-en-main/essai-ecriture', '1'); localStorage.removeItem('cles-en-main/essai-ecriture'); return localStorage; } catch (e) { const m = new Map(); return { absent: true, getItem: k => m.has(k) ? m.get(k) : null, setItem: (k, v) => m.set(k, v), removeItem: k => m.delete(k) }; } })();

  class Jeu {
    constructor() {
      this.reglages = Object.assign({ musique: 40, effets: 70, reduit: matchMedia('(prefers-reduced-motion: reduce)').matches, grand: false, particules: true, essai: false }, this.lireReglages());
      this.rendu = new T.Rendu($('scene')); this.ville = new T.Ville(this.rendu); this.cam = new T.Camera(); this.calque = new T.Calque($('calque')); this.son = new T.Son(this.reglages); this.cadence = new T.Cadence();
      this.essai = this.reglages.essai; this.archive = new T.Archive(magasin, this.essai ? 'essai' : 'normal'); this.sauve = 0; this.client = 0; this.densite = 1; this.lent = 0; this.reperes = [];
      this.charger(); this.hud = new T.Hud(this); this.appliquer(); this.taille(); this.gestes(); this.cam.rentrer(); this.cam.x = this.cam.vx; this.cam.z = this.cam.vz; this.cam.zoom = this.cam.vzoom;
      this.accueillir(); if (this.archive.illisible) this.hud.dire('Sauvegarde illisible : une copie est gardée'); if (magasin.absent) this.hud.dire('Ce navigateur bloque la sauvegarde');
      addEventListener('resize', () => this.taille()); addEventListener('pagehide', () => this.sauver());
      document.addEventListener('visibilitychange', () => { if (document.hidden) { this.sauver(); this.son.pause(true); } else { this.son.pause(false); this.avant = 0; this.accueillir(); } });
      addEventListener('storage', e => { if (e.key && e.key.startsWith(this.archive.cle) && e.newValue && !this.s.vitrine) this.doublon(); });
      $('scene').addEventListener('webglcontextlost', e => { e.preventDefault(); this.sauver(); this.perdu = true; }); $('scene').addEventListener('webglcontextrestored', () => location.reload());
      this.avant = 0; requestAnimationFrame(t => this.image(t));
    }
    lireReglages() { try { return JSON.parse(magasin.getItem('cles-en-main/reglages')) || {}; } catch (e) { return {}; } }
    garder() { try { magasin.setItem('cles-en-main/reglages', JSON.stringify(this.reglages)); } catch (e) { /* plein */ } }
    appliquer() { const r = this.reglages, h = document.documentElement; h.classList.toggle('grand', r.grand); h.classList.toggle('reduit', r.reduit); this.ville.reduit = r.reduit; this.ville.effets = r.particules; }

    // ---------------------------------------------------------------- partie
    brancher(s) { this.s = s; s.illimite = this.essai || s.vitrine; s.ecouter((t, d) => this.entendre(t, d)); this.cam.quartiers = s.e.quartiers; this.peindre(); this.client = 0; if (this.hud) { this.hud.affiche = -1; this.hud.poser(); } }
    charger() { const s = this.archive.lire(e => new X(e)) || new X(null, Math.floor(Math.random() * 4e9) + 1); this.brancher(s); if (s.e.portefeuille.offre === 'tele' && !s.e.vehicules.some(v => v.t === 'tele')) s.television(true); }
    accueillir() { const s = this.s; if (s.vitrine) return; const g = s.absence(utc()); if (s.e.portefeuille.base) this.hud.ouvrir({ t: 'retour' }); else if (g) this.hud.dire('Pendant ton absence · +' + T.argent(g)); this.sauver(); }
    sauver() { if (!this.s || this.s.vitrine || this.arret) return; this.s.marquer(utc()); this.ecrit = this.archive.ecrire(this.s.e); this.sauve = 0; }
    get etatSauvegarde() { return this.s.vitrine ? 'Vitrine non enregistrée' : magasin.absent ? 'Sauvegarde bloquée par le navigateur' : this.ecrit === false ? 'Échec de la dernière sauvegarde' : 'Partie enregistrée sur cet appareil'; }
    profil(essai) { this.sauver(); this.essai = this.reglages.essai = essai; this.garder(); this.archive = new T.Archive(magasin, essai ? 'essai' : 'normal'); this.charger(); this.s.absence(utc()); this.sauver(); }
    vitrine() { if (this.s.vitrine) { this.archive = new T.Archive(magasin, this.essai ? 'essai' : 'normal'); this.charger(); this.s.marquer(utc()); } else { this.sauver(); this.brancher(X.complete(this.s.e)); } this.cam.rentrer(); }
    effacer() { if (this.s.vitrine) this.vitrine(); this.archive.effacer(); this.brancher(new X(null, Math.floor(Math.random() * 4e9) + 1)); this.sauver(); this.hud.fermer(); this.cam.rentrer(); }
    villeNeuve() { this.brancher2(); this.son.effet('fete'); this.hud.dire(S.villes[this.s.e.ville % S.villes.length] + ' · Commissions +' + this.s.e.ville * S.ville.gains + ' %'); this.cam.rentrer(); this.sauver(); }
    brancher2() { this.cam.quartiers = this.s.e.quartiers; this.client = 0; this.hud.affiche = -1; this.peindre(); }
    doublon() { if (this.arret) return; this.arret = true; const d = document.createElement('div'); d.id = 'voile'; d.innerHTML = '<div><h2>Partie ouverte ailleurs</h2><button>Reprendre ici</button></div>'; d.querySelector('button').onclick = () => location.reload(); document.body.append(d); this.son.pause(true); }
    get couleur() { return P.COULEURS.find(c => c.id === this.s.e.portefeuille.couleur).teinte; }
    peindre() { this.ville.enseigne(this.s.e.nom || 'Clés en Main', this.couleur); document.documentElement.style.setProperty('--marque', this.couleur); }
    achete(d) { this.sauve = Math.max(this.sauve, 9); if (d.quoi === 'quartier') { const q = this.s.e.quartiers; this.cam.quartiers = q; this.hud.fermer(); this.cam.aller(...[[0, 0], [40, -16], [-52, -18], [14, -66]][q - 1], .62); this.son.effet('fete'); } else if (d.quoi === 'niveau') this.revoir(d.i); else if (d.quoi !== 'parking') this.ville.bondir(d.i); }
    // Un lieu qui grandit sous sa fiche ouverte reste montré en entier, sauf si l'on a bougé la vue.
    revoir(i) { const p = this.hud && this.hud.page; if (p && p.t === 'lieu' && p.i === i && this.cam.sujet) this.cam.viser(this.ville.cadre(this.s, i)); }

    entendre(t, d) {
      const v = this.ville;
      if (t === 'vente') { v.jet('piece', 11, 5.5, 1.5, 7, { haut: 5, force: 1.6, vie: 1, g: 12, e: .9, etale: .05 }); if (this.cam.visible && this.proche(11, 0)) this.son.effet('vente'); }
      else if (t === 'coeur') { const u = S.lieux[d.lieu].unites[d.unite]; v.jet('coeur', u.porte[0], (u.etage || 0) * 2.8 + 2.6, u.porte[1] + 1.4, 5, { haut: 2.3, force: .8, vie: 1.5, g: 1, etale: .12 }); }
      else if (t === 'doute') { if (this.proche(d.client.x, d.client.z)) this.son.effet('doute'); }
      else if (t === 'ouvert') { this.revoir(d.lieu); v.bondir(d.lieu); v.fete(d.lieu); this.son.effet('fete'); }
      else if (t === 'objectif') { this.hud.dire(d.nom + ' · +' + T.argent(d.prime)); this.son.effet('fete'); this.sauve = 9; }
    }
    proche(x, z) { return this.cam.c && this.cam.visible(x, z, 2) && this.cam.zoom > this.cam.base * .5; }
    pret(i) { const s = this.s; if (i < 0) return !s.devis('parking', 0).refus; const l = S.lieux[i], q = l.role === 'accueil' ? ['niveau', 'equipe', 'honoraires'] : l.role === 'bien' ? ['niveau', 'a', 'b'] : ['niveau', 'a']; return q.some(k => !s.devis(k, i).refus); }
    // Charge de chaque étape : la plus pleine freine toutes les autres.
    chaine() {
      const s = this.s, e = s.e, n = S.parking.places[e.parking - 1], pris = e.vehicules.filter(v => v.t === 'client' && v.place >= 0).length, file = e.clients.filter(c => c.ph === 'file').length, m = s.fileMax, occ = e.agents.filter(a => a.ph === 'suit').length, b = s.compter(), sg = e.signatures.length, att = e.signatures.filter(Boolean).length + e.clients.filter(c => c.ph === 'fileNotaire').length;
      return [{ i: -1, nom: 'Parking', ico: I.parking, p: pris / n, v: pris + '/' + n, conseil: 'Le parking est plein : des familles passent leur chemin.' }, { i: 0, nom: 'Conseillers', ico: I.valise, p: file > m / 2 ? 1 : occ / e.agents.length * .8, v: occ + '/' + e.agents.length, conseil: 'La file s’allonge : recrute un conseiller ou ajoute un bureau.' }, { i: this.plein(), nom: 'Biens', ico: I.maison, p: 1 - b.libres / b.total, v: b.libres + ' libres', conseil: 'Presque tout est vendu : agrandis un ensemble.' }, { i: 1, nom: 'Notaire', ico: I.plume, p: Math.min(1, att / (sg * 1.5)), v: att + '/' + sg, conseil: 'On attend pour signer : agrandis l’étude.' }];
    }
    plein() { let k = X.BIENS[0], m = -1; for (const i of X.BIENS) { const u = this.s.e.unites[i]; if (!u.length) continue; const p = u.filter(x => x.e !== 'libre').length / u.length; if (p > m) { m = p; k = i; } } return k; }

    // ---------------------------------------------------------------- gestes sur la ville
    taille() { const w = innerWidth, h = innerHeight, d = this.densite = Math.min(2, devicePixelRatio || 1, Math.max(1, Math.sqrt(2.4e6 / (w * h)))) * (this.qualite || 1); for (const c of [$('scene'), $('calque')]) { c.width = Math.round(w * d); c.height = Math.round(h * d); } this.cam.taille(w, h); if (this.hud) this.hud.recadrer(); }
    gestes() {
      const c = $('calque'), D = new Map(); let bouge = false, ecart = 0;
      const pos = e => ({ x: e.clientX, y: e.clientY });
      c.addEventListener('pointerdown', e => {
        this.son.demarrer(); try { c.setPointerCapture(e.pointerId); } catch (x) { /* pointeur déjà levé */ } D.set(e.pointerId, Object.assign(pos(e), { x0: e.clientX, y0: e.clientY, t: performance.now() })); this.cam.elan = [0, 0]; if (D.size === 1) bouge = false; else { bouge = true; const [a, b] = [...D.values()]; ecart = Math.hypot(a.x - b.x, a.y - b.y); } this.trace = [];
      });
      c.addEventListener('pointermove', e => {
        const p = D.get(e.pointerId); if (!p) return; const dx = e.clientX - p.x, dy = e.clientY - p.y;
        if (D.size === 1) { if (!bouge && Math.hypot(e.clientX - p.x0, e.clientY - p.y0) < 7) return; if (!bouge) { bouge = true; this.suivre(null); } this.cam.glisser(e.clientX - p.x, e.clientY - p.y); this.trace.push([performance.now(), dx, dy]); }
        p.x = e.clientX; p.y = e.clientY;
        if (D.size === 2) { const [a, b] = [...D.values()], l = Math.hypot(a.x - b.x, a.y - b.y); this.cam.glisser(dx / 2, dy / 2); if (ecart > 0) this.cam.zoomer(l / ecart, (a.x + b.x) / 2, (a.y + b.y) / 2); ecart = l; this.suivre(null); }
      });
      const lever = e => { const p = D.get(e.pointerId); D.delete(e.pointerId); if (!p || D.size) return; if (!bouge && e.type === 'pointerup') this.toucher(e.clientX, e.clientY); else if (e.type === 'pointerup') { const t = performance.now(), r = this.trace.filter(q => t - q[0] < 90); if (r.length > 1) { const k = 1000 / Math.max(30, t - r[0][0]); this.cam.elan = [r.reduce((a, q) => a + q[1], 0) * k, r.reduce((a, q) => a + q[2], 0) * k]; } } };
      c.addEventListener('pointerup', lever); c.addEventListener('pointercancel', lever);
      c.addEventListener('wheel', e => { e.preventDefault(); this.cam.zoomer(Math.exp(-Math.max(-60, Math.min(60, e.deltaY)) * .004), e.clientX, e.clientY); }, { passive: false });
      addEventListener('keydown', e => { if (e.target.tagName === 'INPUT') return; const k = { ArrowLeft: [60, 0], ArrowRight: [-60, 0], ArrowUp: [0, 60], ArrowDown: [0, -60] }[e.key]; if (k) { this.suivre(null); this.cam.glisser(...k); e.preventDefault(); } else if (e.key === 'Escape') this.hud.fermer(); else if (e.key === '+' || e.key === '=') this.cam.zoomer(1.15, innerWidth / 2, innerHeight / 2); else if (e.key === '-') this.cam.zoomer(.87, innerWidth / 2, innerHeight / 2); });
      addEventListener('gesturestart', e => e.preventDefault());
    }
    toucher(x, y) {
      const z = this.calque.sous(x, y);
      if (z) { const c = this.s.e.clients.find(k => k.id === z.id), r = this.s.negocier(z.id, this.cadence.part); if (r !== null) { this.son.effet(r ? 'reussi' : 'rate'); if (r && c) this.ville.jet('confetti', c.x, 3, c.z, 18, { haut: 5, force: 2.5 }); } return; }
      if (!this.hud.page && this.cam.zoom > this.cam.base * .6) { let m = 0, d = 18; for (const c of this.s.e.clients) { if (c.x === undefined || c.ph === 'trajet' || c.ph === 'visite' || c.ph === 'signe') continue; const p = this.cam.ecran(c.x, 1, c.z), l = Math.hypot(p[0] - x, p[1] - y); if (l < d) { d = l; m = c.id; } } if (m && !this.cam.toucher(x, y, this.ville.volumes.filter(v => v.lieu === 0 && y < 0))) { this.suivre(m); this.son.effet('touche'); return; } }
      const v = this.cam.toucher(x, y, this.ville.volumes);
      const o = this.hud.page; if (v && !(o && o.t === 'lieu' && o.i === v.lieu)) this.hud.voir(v.lieu); else if (o) this.hud.fermer();
    }
    suivre(id) {
      this.client = id || 0; if (!id) { this.cam.suit = null; return; }
      this.cam.vzoom = Math.max(this.cam.vzoom, this.cam.base * 1.25);
      this.cam.suit = () => { const c = this.s.e.clients.find(k => k.id === this.client); if (!c) { this.client = 0; return null; } if (c.ph === 'trajet') { const v = this.s.e.vehicules.find(k => k.id === c.voiture); if (v) return [v.x, v.z]; } if (c.ph === 'visite') { const u = S.lieux[c.lieu].unites[c.unite]; return u.porte; } return [c.x === undefined ? 0 : c.x, c.z === undefined ? 0 : c.z]; };
    }

    // ---------------------------------------------------------------- boucle
    seconde() {
      const s = this.s, p = s.e.portefeuille; if (s.vitrine) return;
      P.seconde(p, utc());
      if (!this.hud.page) { const r = P.carte(p, s.parMinute, !s.e.car && !s.e.vehicules.some(v => v.t === 'car')); if (r === 'debut' && p.offre === 'tele') s.television(true); if (r === 'fin') s.television(false); }
      if (++this.sauve >= 10) this.sauver();
    }
    marquer() {                                          // pastilles vertes : ce qu'on peut améliorer maintenant
      const R = this.reperes = [], s = this.s, e = s.e; this.guide = null; if (s.illimite) return;
      if (e.equipe === 1 && e.gagne < 4000 && !e.lieux.some(l => l.a > 1 || l.b > 1)) { this.guide = s.devis('equipe', 0).refus ? null : { x: -1, y: 5, z: 0 }; return; } this.guide = null;
      S.lieux.forEach((l, i) => { if (l.quartier < e.quartiers && !e.lieux[i].fin && this.pret(i)) { const v = this.ville.volumes.find(k => k.lieu === i), c = (v || l).cadre; if (e.lieux[i].niveau) R.push({ x: l.role === 'bien' ? Math.min(...e.unites[i].map((u, k) => l.unites[k].porte[0])) : c[0] + 1.5, y: Math.min(c[4], 8) + .6, z: (c[2] + c[5]) / 2 }); else R.push({ x: (c[0] + c[3]) / 2, y: .6, z: c[5] }); } });
      if (this.pret(-1)) { const k = T.Reseau.lot(e.parking); R.push({ x: k.sortie - 1, y: .8, z: 33 }); }
    }
    image(t) {
      requestAnimationFrame(u => this.image(u)); if (this.perdu || this.arret) return;
      const dt = this.avant ? Math.min(.25, (t - this.avant) / 1000) : 0; this.avant = t; if (document.hidden) return;
      this.cadence.avancer(dt, false, () => this.s.pas()); this.cumul = (this.cumul || 0) + dt; if (this.cumul >= 1) { this.cumul -= 1; this.seconde(); }
      this.quart = (this.quart || 0) + dt; if (this.quart > .25) { this.quart = 0; this.marquer(); this.hud.poser(); }
      this.cam.avancer(dt, !this.reglages.reduit || !!this.cam.suit); this.ville.dessiner(this.s, this.cam, dt, this.cadence.part);
      this.calque.dessiner(this.s, this.cam, this.cadence.part, { densite: this.densite, reperes: this.reperes, discret: !!this.hud.page, guide: this.hud.page ? null : this.guide, reduit: this.reglages.reduit, t: this.ville.t });
      this.hud.image(dt);
      // Trop lent pendant trois secondes : on réduit la finesse plutôt que la fluidité.
      if (dt > 0 && dt < .12) { this.lent = dt > .026 ? this.lent + dt : Math.max(0, this.lent - dt * 2); if (this.lent > 3 && (this.qualite || 1) > .55) { this.qualite = (this.qualite || 1) * .8; this.lent = 0; this.taille(); } }
    }
  }
  function demarrer() {
    try { T.jeu = new Jeu(); $('attente').remove(); } catch (e) { console.error(e); $('attente').innerHTML = '<div><h2>Impossible d’ouvrir la ville</h2><p>' + (/WebGL2/.test(e.message) ? 'Ce navigateur n’a pas WebGL2.' : 'Recharge la page.') + '</p></div>'; }
  }
  setTimeout(demarrer, 60);                              // le temps de peindre l'écran d'accueil
})(globalThis.T);
