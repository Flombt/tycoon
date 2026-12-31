// L'interface : pastille de pièces, barre du bas, fiche bleue. Mêmes règles que Park/Interface/Hud.*.cs.
// Un bouton gris n'explique pas combien il manque ; maintenir répète l'achat ; faire défiler n'achète jamais.
(function (T) {
  'use strict';
  const S = T.SITE, X = T.Session, P = T.Portefeuille, I = T.Icones, IDX = X.IDX, $ = id => document.getElementById(id);
  const UNITES = [[1e12, ' T'], [1e9, ' Md'], [1e6, ' M'], [1e3, ' k']];
  const nb = v => String(v).replace('.', ',');
  const argent = T.argent = v => { v = Math.floor(v + 1e-6); if (v < 10000) return String(v).replace(/\B(?=(\d{3})+$)/g, '\u202f'); for (const [u, n] of UNITES) if (v >= u) { const k = v / u, d = k >= 100 ? 0 : k >= 10 ? 1 : 2, f = Math.pow(10, d); return nb((Math.floor(k * f + 1e-6) / f).toFixed(d).replace(/\.?0+$/, m => d ? '' : m)) + n; } return '0'; };
  const duree = s => { s = Math.max(0, Math.ceil(s)); return s >= 3600 ? Math.floor(s / 3600) + ' h ' + String(Math.floor(s % 3600 / 60)).padStart(2, '0') : s >= 60 ? Math.floor(s / 60) + ' min ' + (s < 600 ? String(s % 60).padStart(2, '0') : '') : s + ' s'; };
  const texte = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
  const etoiles = (n, max) => `<span class="etoiles" aria-label="Niveau ${n} sur ${max}">${Array.from({ length: Math.min(5, max) }, (_, i) => `<i class="${i < n / max * 5 - .01 ? 'on' : ''}">${I.etoile}</i>`).join('')}</span>`;
  const jauge = p => `<div class="jauge"><b style="width:${Math.round(Math.max(0, Math.min(1, p)) * 100)}%"></b></div>`;
  const PHASES = { venir: 'Arrive à l’agence', rang: 'Prend place dans la file', file: 'Attend un conseiller', verBureau: 'Va au bureau', bureau: 'Raconte son projet', versVoiture: 'Va à la voiture', trajet: 'En route', approche: 'Arrive devant le bien', marche: 'Va visiter à pied', visite: 'Visite', doute: 'Hésite…', retourVoiture: 'Rejoint la voiture', versNotaire: 'File chez le notaire', rangNotaire: 'Attend le notaire', fileNotaire: 'Attend le notaire', entreNotaire: 'Entre chez le notaire', signe: 'Signe l’acte', reprise: 'Rentre chez soi' };

  T.Hud = class {
    constructor(jeu) {
      this.j = jeu; this.page = null; this.htmlFeuille = ''; this.appui = null; this.affiche = -1; this.mots = [];
      $('hud').innerHTML = `
        <div id="haut"><div id="pieces" role="status" aria-label="Pièces">${I.piece}<b></b></div><button id="joyaux" data-a="page:boutique" aria-label="Boutique et joyaux">${I.joyau}<b></b><i class="puce"></i></button></div>
        <button id="suivi" data-a="lacher" hidden></button>
        <button id="centre" class="rond" data-a="centrer" aria-label="Revenir à l’agence" hidden>${I.centre}</button>
        <button id="offre" data-a="offre" hidden></button>
        <div id="mot" role="status" hidden></div>
        <nav id="bas"><button id="boost" data-a="page:boost" class="ticket">${I.ticket}<span></span></button><button data-a="page:carnet" class="creme" id="bcarnet">${I.carnet}<span>Carnet</span><i class="puce"></i></button><button data-a="page:quartiers" class="sarcelle" id="bquartiers">${I.quartiers}<span>Quartiers</span><i class="puce"></i></button><button data-a="page:reglages" class="creme carre" aria-label="Réglages">${I.reglages}</button></nav>
        <section id="feuille" role="dialog" aria-hidden="true" inert><div id="poignee"><i></i></div><h2 id="titre"></h2><button id="fermer" data-a="fermer" aria-label="Fermer">${I.croix}</button><div id="corps"></div></section>`;
      this.poser(); this.gestes();
    }
    get s() { return this.j.s; }

    // ---------------------------------------------------------------- gestes : un seul chemin pour la souris, le doigt et le clavier
    gestes() {
      const h = $('hud');
      const cible = e => { const b = e.target.closest && e.target.closest('[data-a]'); return b && !b.disabled ? b : null; };
      h.addEventListener('pointerdown', e => {
        this.j.son.demarrer(); if (e.button > 0) return;
        const p = e.target.closest('#poignee,#titre'); if (p) { this.tire = { y: e.clientY, id: e.pointerId, d: 0 }; h.setPointerCapture(e.pointerId); return; }
        const b = cible(e); if (!b || b.tagName === 'INPUT') return;
        this.arreter(); const a = this.appui = { a: b.dataset.a, x: e.clientX, y: e.clientY, id: e.pointerId, n: 0, b }; b.classList.add('presse');
        if (b.dataset.repete) a.t = setTimeout(() => this.repeter(a), 430);
      });
      h.addEventListener('pointermove', e => {
        if (this.tire && e.pointerId === this.tire.id) { this.tire.d = Math.max(0, e.clientY - this.tire.y); $('feuille').style.transform = `translate(-50%,${this.tire.d}px)`; return; }
        const a = this.appui; if (a && e.pointerId === a.id && Math.hypot(e.clientX - a.x, e.clientY - a.y) > 9) this.arreter();
      });
      const fin = e => {
        if (this.tire && e.pointerId === this.tire.id) { const d = this.tire.d; this.tire = null; $('feuille').style.transform = ''; if (d > 70) this.fermer(); return; }
        const a = this.appui; if (!a || e.pointerId !== a.id) return; const n = a.n || Math.hypot(e.clientX - a.x, e.clientY - a.y) > 9; this.arreter(); this.passe = Date.now(); if (e.type === 'pointerup' && !n) this.faire(a.a, a.b);
      };
      h.addEventListener('pointerup', fin); h.addEventListener('pointercancel', e => { if (this.tire) { this.tire = null; $('feuille').style.transform = ''; } void e; this.arreter(); });
      h.addEventListener('click', e => { const b = cible(e); if (b && e.detail === 0 && Date.now() - (this.passe || 0) > 350) this.faire(b.dataset.a, b); });
      h.addEventListener('contextmenu', e => e.preventDefault()); $('corps').addEventListener('scroll', () => this.arreter(), { passive: true });
      h.addEventListener('change', e => { const c = e.target.dataset.c; if (c) this.regler(c, e.target); });
      h.addEventListener('input', e => { if (e.target.type === 'range') { this.j.reglages[e.target.dataset.c] = +e.target.value; this.j.son.regler(); e.target.nextElementSibling.textContent = e.target.value + ' %'; } });
      h.addEventListener('keydown', e => { if (e.key === 'Enter' && e.target.tagName === 'INPUT') e.target.blur(); });
    }
    repeter(a) { if (this.appui !== a) return; a.n++; if (!this.faire(a.a, a.b, true)) { this.arreter(true); return; } a.t = setTimeout(() => this.repeter(a), Math.max(90, 200 - a.n * 8)); }
    arreter() { const a = this.appui; if (!a) return; clearTimeout(a.t); this.appui = null; document.querySelectorAll('.presse').forEach(b => b.classList.remove('presse')); }

    faire(a, b, repete) {
      const j = this.j, s = this.s, [quoi, x, y, z] = a.split(':');
      switch (quoi) {
        case 'page': this.ouvrir({ t: x, o: y }); return true;
        case 'onglet': this.page.o = x; this.dessiner(true); j.son.effet('touche'); return true;
        case 'fermer': this.fermer(); return true;
        case 'centrer': j.cam.rentrer(); j.son.effet('touche'); return true;
        case 'lieu': this.voir(+x); return true;
        case 'achat': {                                  // le prix affiché est rejoué contre le devis du moment
          const d = s.devis(x, +y); if (d.refus || String(d.rang) !== z) { if (!repete) j.son.effet('refus'); return false; }
          if (!s.acheter(d)) return false;
          j.son.effet('achat'); j.achete(d); this.dessiner(true); return x !== 'quartier';
        }
        case 'boost': if (s.acheterBoost(this.page.d)) { j.son.effet('fete'); j.sauver(); this.fermer(); } else j.son.effet('refus'); return true;
        case 'cadeau': if (P.prendreCadeau(s.e.portefeuille)) { j.son.effet('joyau'); j.sauver(); this.dessiner(true); } return true;
        case 'echange': if (s.echanger(+x, this.page.minute)) { j.son.effet('achat'); j.sauver(); } else j.son.effet('refus'); this.dessiner(true); return true;
        case 'couleur': if (s.peindre(x)) { j.son.effet('achat'); j.peindre(); j.sauver(); } else j.son.effet('refus'); this.dessiner(true); return true;
        case 'retour': if (s.encaisserRetour(s.e.portefeuille.ticket, +x)) { j.son.effet('fete'); j.sauver(); this.fermer(); } else j.son.effet('refus'); return true;
        case 'offre': { const r = s.accepter(); if (r) { j.son.effet('fete'); j.sauver(); this.dire(r.tele ? 'Reportage diffusé · +' + argent(r.tele) : 'L’autocar arrive'); } return true; }
        case 'lacher': j.suivre(null); return true;
        case 'bascule': this.regler(x); return true;
        case 'partir': if (s.nouvelleVille()) { j.villeNeuve(); this.fermer(); } return true;
        case 'effacer': j.effacer(); return true;
      }
      return false;
    }
    regler(c, el) {
      const r = this.j.reglages;
      if (c === 'nom') { this.s.e.nom = el.value.trim().slice(0, 22); this.j.peindre(); this.j.sauver(); return; }
      if (el && el.type === 'range') { r[c] = +el.value; this.j.son.regler(); this.j.garder(); this.j.son.effet('touche'); return; }
      if (c === 'illimite') { this.j.profil(!this.j.essai); this.dessiner(true); return; }
      if (c === 'vitrine') { this.j.vitrine(); this.dessiner(true); return; }
      if (c === 'offres') { this.s.e.portefeuille.discret = !this.s.e.portefeuille.discret; P.refermer(this.s.e.portefeuille); this.s.television(false); this.j.sauver(); } else r[c] = !r[c];
      this.j.garder(); this.j.appliquer(); this.j.son.effet('touche'); this.dessiner(true);
    }

    // ---------------------------------------------------------------- pages
    ouvrir(p) {
      if (this.page && this.page.t === p.t && p.t !== 'lieu' && p.t !== 'retour') { this.fermer(); return; }
      if (p.t === 'carnet') p.o = p.o || 'objectifs'; if (p.t === 'boutique') { p.o = p.o || 'pieces'; p.minute = this.s.minute; } if (p.t === 'boost' && !this.s.boostReste) p.d = this.s.devisBoost();
      const deja = !!this.page; this.page = p; this.dessiner(true); $('corps').scrollTop = 0;
      const f = $('feuille'); f.classList.add('ouverte'); f.setAttribute('aria-hidden', 'false'); f.inert = false; document.body.classList.add('fiche'); if (!deja) this.j.son.effet('ouvre');
      requestAnimationFrame(() => this.recadrer());
    }
    recadrer() { this.j.cam.vhaut = this.page ? Math.min($('feuille').offsetHeight, innerHeight * .7) : 0; if (this.page) this.j.cam.cadrer(); }
    fermer() { if (!this.page) return; this.page = null; const f = $('feuille'); f.classList.remove('ouverte'); f.setAttribute('aria-hidden', 'true'); f.inert = true; document.body.classList.remove('fiche'); this.j.cam.vhaut = 0; this.j.son.effet('ferme'); }
    voir(i) {
      this.j.suivre(null); this.j.cam.viser(this.j.ville.cadre(this.s, i)); this.ouvrir({ t: 'lieu', i });
    }
    ligne(l) {
      const d = l.d, choisi = !d.refus && l.fort;
      const fin = d.refus === 'travaux' ? `<span class="etat">${I.marteau}<em>${l.attend || duree(l.reste)}</em></span>` : d.max ? '<span class="max">Max</span>' : d.refus === 'quartier' || d.refus === 'ferme' ? `<span class="etat">${I.cadenas}</span>`
        : `<button class="payer" data-a="achat:${d.quoi}:${d.i}:${d.rang}" data-repete="1" ${d.refus ? 'disabled' : ''}><small>${l.verbe}</small><b>${I.piece}${argent(d.prix)}</b></button>`;
      return `<article class="carte ligne ${choisi ? 'choisi' : ''}"><span class="ico">${l.ico}</span><div class="dit"><h3>${l.titre}</h3><p>${d.max ? `<strong class="or">${l.av}</strong>` : `${l.av} <i>→</i> <strong>${l.ap}</strong>`}</p></div>${fin}</article>`;
    }
    pageLieu(i) {
      const s = this.s, e = s.e, L = [], reste = l => (l.fin - e.tic) / X.HZ;
      if (i < 0) {
        const n = S.parking.places[e.parking - 1], pris = e.vehicules.filter(v => v.t === 'client' && v.place >= 0).length, d = s.devis('parking', 0);
        return { titre: 'Parking', html: this.entete('Voiturier', 'Parking', e.parking, 10, [[I.parking, pris + '/' + n, 'Occupées'], [I.personne, nb(s.demande.toFixed(1)), 'Par minute'], [I.voiture, e.complets, 'Complet'], [I.etoile, nb((e.note * 5).toFixed(1)), 'Avis']]) + this.ligne({ d, ico: I.parking, titre: 'Agrandir', av: n, ap: S.parking.places[e.parking] + ' places', verbe: 'Agrandir', reste: (e.parkingFin - e.tic) / X.HZ, attend: s.attente(-1), fort: true }) };
      }
      const l = S.lieux[i], q = e.lieux[i], n = l.niveaux[q.niveau - 1] || {}, m = l.niveaux[q.niveau] || {}, dn = s.devis('niveau', i), stats = [];
      const attente = ph => e.clients.filter(c => c.ph === ph).length;
      if (l.role === 'accueil') {
        stats.push([I.personne, attente('file') + '/' + n.file, 'En attente'], [I.valise, e.agents.length, 'Conseillers'], [I.etoile, nb((e.note * 5).toFixed(1)), 'Avis'], [I.maison, s.compter().libres, 'Biens libres']);
        const de = s.devis('equipe', i), dh = s.devis('honoraires', i);
        L.push({ d: de, ico: I.valise, titre: 'Conseillers', av: e.equipe, ap: e.equipe + 1, verbe: 'Recruter' }, { d: dn, ico: I.bureau, titre: 'Bureaux', av: n.bureaux, ap: m.bureaux, verbe: 'Agrandir' }, { d: dh, ico: I.pourcent, titre: 'Honoraires', av: '+' + (e.honoraires - 1) * 8 + ' %', ap: '+' + e.honoraires * 8 + ' %', verbe: 'Négocier' });
      } else if (l.role === 'notaire') {
        const t = v => nb(s.dureeNotaire(v).toFixed(1)) + ' s';
        stats.push([I.personne, attente('fileNotaire'), 'En attente'], [I.plume, e.signatures.filter(Boolean).length + '/' + n.bureaux, 'Signatures'], [I.chrono, t(q.a), 'Par acte'], [I.cle, e.ventes, 'Ventes']);
        L.push({ d: dn, ico: I.plume, titre: 'Études', av: n.bureaux, ap: m.bureaux, verbe: 'Agrandir' }, { d: s.devis('a', i), ico: I.chrono, titre: 'Temps par acte', av: t(q.a), ap: t(q.a + 1), verbe: 'Équiper' });
      } else if (l.role === 'garage') {
        const t = v => Math.round(s.allureA(v) * 3.6) + ' km/h', f = e.vehicules.filter(v => v.t === 'agence');
        stats.push([I.voiture, f.length, 'Voitures'], [I.cle, f.filter(v => v.ph !== 'range').length, 'En visite'], [I.moteur, t(q.a), 'Allure'], [I.chrono, f.filter(v => v.ph === 'range').length, 'Au garage']);
        L.push({ d: dn, ico: I.voiture, titre: 'Voitures', av: n.voitures || 0, ap: m.voitures, verbe: q.niveau ? 'Acheter' : 'Construire' }); if (q.niveau) L.push({ d: s.devis('a', i), ico: I.moteur, titre: 'Moteurs', av: t(q.a), ap: t(q.a + 1), verbe: 'Régler' });
      } else {
        const us = e.unites[i], c = (nv, b) => argent(T.arrondi(s.commissionA(i, nv, b, e.honoraires))), pc = v => Math.round(Math.min(1, .6 + .09 * (v - 1)) * 100) + ' %';
        stats.push([I.maison, us.filter(u => u.e === 'libre').length + '/' + us.length, 'À vendre'], [I.piece, argent(s.commission(i)), 'Commission'], [I.coeur, pc(q.a), 'Coup de cœur'], [I.cle, q.ventes, 'Ventes']);
        L.push({ d: dn, ico: I.maison, titre: l.bien, av: n.places || 0, ap: m.places, verbe: q.niveau ? 'Agrandir' : 'Construire' });
        if (q.niveau) L.push({ d: s.devis('b', i), ico: I.lustre, titre: 'Standing', av: c(q.niveau, q.b), ap: c(q.niveau, q.b + 1), verbe: 'Rénover' }, { d: s.devis('a', i), ico: I.coeur, titre: 'Coup de cœur', av: pc(q.a), ap: pc(q.a + 1), verbe: 'Aménager' });
      }
      const bon = L.filter(k => !k.d.refus).sort((a, b) => a.d.prix - b.d.prix)[0]; if (bon) bon.fort = true; for (const k of L) { k.reste = reste(q); k.attend = s.attente(i); }
      return { titre: l.nom, html: this.entete(l.metier, l.bien || l.nom, q.niveau, l.niveaux.length, stats) + L.map(k => this.ligne(k)).join('') };
    }
    entete(metier, nom, n, max, stats) { return `<article class="carte tete"><span class="portrait">${T.portrait(metier, this.j.couleur)}</span><div><h3><u>${metier}</u></h3>${etoiles(n, max)}${jauge(n / max)}</div><ul>${stats.map(([i, v, t]) => `<li>${i}<b>${v}</b><small>${t}</small></li>`).join('')}</ul></article>`; }
    pageQuartiers() {
      const s = this.s, e = s.e;
      return { titre: 'Quartiers', html: S.quartiers.map((q, k) => {
        if (k > e.quartiers) return `<article class="carte ligne ferme"><span class="ico">${I.cadenas}</span><div class="dit"><h3>${q.nom}</h3></div></article>`;
        if (k === e.quartiers) { const d = s.devis('quartier', k), o = Math.min(s.ouverts, q.ouverts); return `<article class="carte neuf ${d.refus ? '' : 'choisi'}"><div class="ligne"><span class="ico">${I.quartiers}</span><div class="dit"><h3>${q.nom}</h3><p>${o}/${q.ouverts} lieux ouverts</p>${jauge(o / q.ouverts)}</div><button class="payer" data-a="achat:quartier:${k}:${d.rang}" ${d.refus ? 'disabled' : ''}><small>Ouvrir</small><b>${I.piece}${argent(d.prix)}</b></button></div></article>`; }
        const rangs = S.lieux.map((l, i) => [l, i]).filter(([l]) => l.quartier === k); 
        const bouton = (i, nom, n, max, ico, pret) => `<button class="lieu" data-a="lieu:${i}"><span class="ico">${ico}</span><span>${nom}</span>${n ? etoiles(n, max) : `<em>À construire</em>`}${pret ? '<i class="puce on"></i>' : ''}</button>`;
        return `<article class="carte"><h3><u>${q.nom}</u></h3><div class="lieux">${rangs.map(([l, i]) => bouton(i, l.nom, e.lieux[i].niveau, l.niveaux.length, { accueil: I.bureau, notaire: I.plume, garage: I.voiture, bien: I.maison }[l.role], this.j.pret(i))).join('')}${k ? '' : bouton(-1, 'Parking', e.parking, 10, I.parking, this.j.pret(-1))}</div></article>`;
      }).join('') };
    }
    pageCarnet(o) {
      const s = this.s, e = s.e, tab = (k, n) => `<button data-a="onglet:${k}" class="${o === k ? 'on' : ''}">${n}</button>`; let h = `<div class="onglets">${tab('objectifs', 'Objectifs')}${tab('activite', 'Activité')}${tab('ville', 'Villes')}</div>`;
      if (o === 'objectifs') {
        const L = S.objectifs.slice(e.objectif, e.objectif + 4); h += L.length ? L.map((b, k) => { const a = Math.min(b.but, s.avancement(b)), f = b.type === 'etoiles' ? v => nb(v / 10) : v => v; return `<article class="carte ligne ${k ? 'suite' : 'choisi'}"><span class="ico">${k ? I.cadenas : I.etoile}</span><div class="dit"><h3>${b.nom}</h3>${k ? '' : jauge(a / b.but) + `<p>${f(a)}/${f(b.but)}</p>`}</div><span class="prime">${I.piece}${argent(s.prime(b))}</span></article>`; }).join('') : `<article class="carte ligne choisi"><span class="ico">${I.oui}</span><div class="dit"><h3>Tous les objectifs sont atteints</h3></div></article>`;
        h += `<p class="note">${Math.min(e.objectif, S.objectifs.length)}/${S.objectifs.length} objectifs</p>`;
      } else if (o === 'activite') {
        const c = this.j.chaine(), pire = c.reduce((a, b) => b.p >= a.p ? b : a);
        h += `<article class="carte tete seul"><ul><li>${I.piece}<b>${argent(s.parMinute)}</b><small>Par minute</small></li><li>${I.cle}<b>${e.ventes}</b><small>Ventes</small></li><li>${I.etoile}<b>${nb((e.note * 5).toFixed(1))}</b><small>Avis</small></li><li>${I.personne}<b>${e.perdus}</b><small>Partis</small></li></ul></article>`;
        h += `<article class="carte"><h3><u>Le parcours client</u></h3><div class="chaine">${c.map(k => `<button data-a="lieu:${k.i}" class="${k === pire && k.p > .8 ? 'plein' : ''}"><span class="ico">${k.ico}</span><span>${k.nom}</span>${jauge(k.p)}<b>${k.v}</b></button>`).join('')}</div>${pire.p > .8 ? `<p class="conseil">${pire.conseil}</p>` : '<p class="conseil bon">Tout s’enchaîne bien.</p>'}</article>`;
      } else {
        const v = k => S.villes[k % S.villes.length], pret = s.peutPartir, faits = e.lieux.filter(l => l.niveau >= 3).length;
        h += `<article class="carte tete seul"><div><h3><u>${v(e.ville)}</u></h3><p>Commissions +${e.ville * S.ville.gains} % au total</p></div></article><article class="carte ${pret ? 'choisi' : ''}"><div class="ligne"><span class="ico">${I.valise}</span><div class="dit"><h3>${v(e.ville + 1)}</h3><p>Commissions <strong>+${(e.ville + 1) * S.ville.gains} % au total</strong></p></div><button class="payer simple" data-a="page:partir" ${pret ? '' : 'disabled'}>Partir</button></div><p class="petit">Quartiers ouverts ${e.quartiers}/${S.quartiers.length} · Lieux au niveau 3 : ${faits}/${e.lieux.length}</p>${jauge((e.quartiers / S.quartiers.length + faits / e.lieux.length) / 2)}</article>`;
      }
      return { titre: 'Carnet', html: h };
    }
    pageBoutique(o) {
      const s = this.s, p = s.e.portefeuille, pret = P.cadeauPret(p), tab = (k, n) => `<button data-a="onglet:${k}" class="${o === k ? 'on' : ''}">${n}</button>`;
      let h = `<div class="onglets">${tab('pieces', 'Pièces')}${tab('couleurs', 'Couleurs')}</div>`;
      if (o === 'pieces') {
        h += `<article class="carte ligne ${pret ? 'choisi' : ''}"><span class="ico">${I.cadeau}</span><div class="dit"><h3>Cadeau du jour</h3>${pret || p.cadeau >= p.jour ? '' : jauge(p.actif / P.JEU)}${p.cadeau >= p.jour && p.jour ? '<p>Déjà ouvert</p>' : ''}</div><button class="payer gemme" data-a="cadeau" ${pret ? '' : 'disabled'}><small>Ouvrir</small><b>${I.joyau}+${P.CADEAU}</b></button></article>`;
        h += P.ECHANGES.map((x, k) => `<article class="carte ligne"><span class="ico">${I.piece}</span><div class="dit"><h3>${argent(T.arrondi(this.page.minute * x.minutes))}</h3><p>${x.minutes} min de recettes</p></div><button class="payer gemme" data-a="echange:${k}" ${p.joyaux < x.joyaux ? 'disabled' : ''}><small>Échanger</small><b>${I.joyau}${x.joyaux}</b></button></article>`).join('');
      } else h += `<div class="couleurs">${P.COULEURS.map(c => { const a = p.couleurs.includes(c.id), on = p.couleur === c.id; return `<button class="carte ${on ? 'choisi' : ''}" data-a="couleur:${c.id}" ${!a && p.joyaux < c.joyaux ? 'disabled' : ''}><i style="background:${c.teinte}"></i><span>${c.nom}</span><b>${on ? I.oui : a ? 'Choisir' : I.joyau + c.joyaux}</b></button>`; }).join('')}</div>`;
      return { titre: 'Boutique', html: h };
    }
    pageBoost() {
      const s = this.s, r = s.boostReste, d = this.page.d; if (!r && !d) this.page.d = s.devisBoost(); const v = this.page.d;
      return { titre: 'Gains ×2', html: `<article class="carte centre"><span class="grand">${I.ticket}</span><h3>Commissions doublées</h3><p>${r ? 'Encore ' + duree(r) : '30 minutes'}</p>${r ? jauge(r / 1800) : `<button class="payer large" data-a="boost" ${!s.illimite && s.e.pieces < v.prix ? 'disabled' : ''}><small>Lancer</small><b>${I.piece}${argent(v.prix)}</b></button>`}</article>` };
    }
    pageRetour() {
      const p = this.s.e.portefeuille, k = (n, prix) => `<button class="payer gemme" data-a="retour:${n}" ${p.joyaux < prix ? 'disabled' : ''}><small>×${n} · ${argent(p.base * n)}</small><b>${I.joyau}${prix}</b></button>`;
      return { titre: 'Bon retour', html: `<article class="carte centre"><span class="grand">${I.lune}</span><p>${duree(Math.floor(p.absence / 60) * 60)} d’absence</p><h3 class="gros">${I.piece}+${argent(p.base)}</h3><button class="payer large simple" data-a="retour:1">Encaisser</button><div class="deux">${k(2, P.prixDouble(p))}${k(3, P.prixTriple(p))}</div></article>` };
    }
    pageReglages() {
      const r = this.j.reglages, s = this.s, b = (c, n, on) => `<button class="reglage" data-a="bascule:${c}" role="switch" aria-checked="${!!on}"><span>${n}</span><i class="${on ? 'on' : ''}"></i></button>`, v = (c, n) => `<label class="reglage"><span>${n}</span><input type="range" min="0" max="100" step="5" data-c="${c}" value="${r[c]}"><output>${r[c]} %</output></label>`;
      return { titre: 'Réglages', html: `<article class="carte"><label class="reglage"><span>Nom de l’agence</span><input type="text" maxlength="22" data-c="nom" placeholder="Clés en Main" value="${texte(s.e.nom)}" autocomplete="off" ${s.vitrine ? 'disabled' : ''}></label>${v('musique', 'Musique')}${v('effets', 'Effets sonores')}${b('reduit', 'Mouvements réduits', r.reduit)}${b('grand', 'Texte agrandi', r.grand)}${b('particules', 'Particules', r.particules)}${b('offres', 'Offres sur la carte', !s.e.portefeuille.discret)}</article>
        <article class="carte">${b('illimite', 'Argent illimité', this.j.essai)}${b('vitrine', 'Tout au maximum', s.vitrine)}<p class="petit">${s.vitrine ? 'Vitrine : rien n’est enregistré. Appuie encore pour retrouver ta partie.' : this.j.essai ? 'Partie d’essai, enregistrée à part.' : 'Ta partie reste intacte dans les deux cas.'}</p></article>
        <article class="carte"><p class="petit" id="etat-sauvegarde">${this.j.etatSauvegarde}</p><div class="deux"><button class="secondaire" data-a="page:aide">Aide</button><button class="secondaire rouge" data-a="page:effacer">Recommencer</button></div></article>` };
    }
    pageAide() { const l = (i, t) => `<li>${i}<span>${t}</span></li>`; return { titre: 'Aide', html: `<article class="carte"><ul class="aide">${l(I.personne, 'Touche un lieu pour l’améliorer. Maintiens le bouton pour enchaîner.')}${l(I.coeur, 'Un client hésite ? Touche le cadran quand l’aiguille est dans le vert : la vente rapporte 25 % de plus.')}${l(I.plume, 'La commission tombe à la signature, chez le notaire.')}${l(I.carnet, 'Carnet, Activité : la jauge la plus pleine ralentit toute l’agence.')}${l(I.voiture, 'Au garage, les voitures emmènent les clients aux visites éloignées.')}${l(I.lune, 'Jeu fermé, l’agence gagne encore un peu, jusqu’à deux heures.')}</ul></article>` }; }
    pageEffacer() { return { titre: 'Recommencer', html: `<article class="carte centre"><h3>Effacer cette partie ?</h3><p>L’agence, l’argent et les joyaux seront perdus.</p><div class="deux"><button class="secondaire" data-a="page:reglages">Garder</button><button class="secondaire rouge plein" data-a="effacer">Tout effacer</button></div></article>` }; }
    pagePartir() { const e = this.s.e; return { titre: S.villes[(e.ville + 1) % S.villes.length], html: `<article class="carte centre"><span class="grand">${I.valise}</span><h3>Ouvrir une agence ici ?</h3><p><strong>Commissions +${(e.ville + 1) * S.ville.gains} % au total</strong>${e.ville ? `, contre +${e.ville * S.ville.gains} % aujourd’hui` : ''}</p><p>Tu gardes : nom, joyaux, couleurs, objectifs${this.s.boostReste ? ' et gains ×2 en cours' : ''}.</p><p>Tu recommences : argent, équipe, honoraires, parking, quartiers et tous les lieux.</p><button class="payer large simple" data-a="partir" ${this.s.peutPartir ? '' : 'disabled'}>Partir</button></article>` }; }

    dessiner(force) {
      const p = this.page; if (!p || (this.appui && !force)) return;
      if (!force && ['reglages', 'aide', 'effacer', 'partir'].includes(p.t)) return;
      const f = { lieu: () => this.pageLieu(p.i), quartiers: () => this.pageQuartiers(), carnet: () => this.pageCarnet(p.o), boutique: () => this.pageBoutique(p.o), boost: () => this.pageBoost(), retour: () => this.pageRetour(), reglages: () => this.pageReglages(), aide: () => this.pageAide(), effacer: () => this.pageEffacer(), partir: () => this.pagePartir() }[p.t], r = f();
      if (r.html === this.htmlFeuille && $('titre').textContent === r.titre) return;
      const c = $('corps'), y = c.scrollTop, actif = document.activeElement && document.activeElement.dataset && document.activeElement.dataset.a; $('titre').textContent = r.titre; c.innerHTML = this.htmlFeuille = r.html; c.scrollTop = y;
      if (actif && c.contains(document.activeElement) === false) { const b = c.querySelector(`[data-a="${actif}"]`); if (b && document.activeElement === document.body) b.focus({ preventScroll: true }); }
      if (this.appui) { const b = c.querySelector(`[data-a^="${this.appui.a.split(':').slice(0, 3).join(':')}:"]`); if (b && !b.disabled) { this.appui.a = b.dataset.a; this.appui.b = b; b.classList.add('presse'); } else if (this.appui.n) this.arreter(); }
      if (this.page) this.recadrer();
    }

    // ---------------------------------------------------------------- rafraîchissement, quatre fois par seconde
    poser() { this.dessiner(); const s = this.s, e = s.e, p = e.portefeuille, r = s.boostReste, b = $('boost');
      const t = (el, v) => { if (el.textContent !== v) el.textContent = v; };
      t($('joyaux').querySelector('b'), String(p.joyaux)); $('joyaux').querySelector('.puce').classList.toggle('on', P.cadeauPret(p));
      t(b.querySelector('span'), r ? duree(r) : 'Gains ×2'); b.classList.toggle('actif', r > 0);
      const d = s.devis('quartier', e.quartiers); $('bquartiers').querySelector('.puce').classList.toggle('on', !d.refus); $('bcarnet').querySelector('.puce').classList.toggle('on', s.peutPartir);
      $('centre').hidden = !this.j.cam.partie || !!this.page;
      const o = $('offre'), k = p.offre; o.hidden = !k || !!this.page;
      if (k) { const h = k === 'tele' ? `${I.tele}<span><small>Reportage</small><b>+${argent(p.prime)}</b></span>` : `${I.car}<span><small>Portes ouvertes</small><b>${P.GROUPE} familles</b></span>`; if (this.htmlOffre !== h) { this.htmlOffre = h; o.innerHTML = h; } o.style.setProperty('--r', (1 - (p.horloge - p.montree) / P.SEJOUR).toFixed(3)); }
      const c = this.j.client && e.clients.find(x => x.id === this.j.client), v = $('suivi'); v.hidden = !c || !!this.page;
      if (c) { const h = `${I.personne}<span>${PHASES[c.ph] || ''}${c.lieu >= 0 && ['visite', 'approche', 'marche', 'trajet'].includes(c.ph) ? ' · ' + S.lieux[c.lieu].nom : ''}</span><em>${I.croix}</em>`; if (this.htmlSuivi !== h) { this.htmlSuivi = h; v.innerHTML = h; } }
      this.couvrir();
    }
    // Ce que l'interface couvre : les cadrans de la ville s'en écartent (Camera.placer).
    couvrir() {
      const cam = this.j.cam, B = []; if (!cam) return;
      for (const id of ['pieces', 'joyaux', 'suivi', 'centre', 'offre', 'mot']) { const e = $(id); if (!e || e.hidden) continue; const r = e.getBoundingClientRect(); if (r.width) B.push([r.left, r.top, r.right, r.bottom]); }
      if (this.page) { const r = $('feuille').getBoundingClientRect(); B.push([r.left, cam.h - cam.vhaut, r.right, cam.h]); } else { const r = $('bas').getBoundingClientRect(); B.push([r.left, cam.h - r.height - 14, r.right, cam.h]); }
      cam.boites = B;
    }
    // Le compteur glisse vers sa valeur.
    image(dt) {
      const v = this.s.illimite ? Infinity : this.s.e.pieces; if (this.affiche < 0 || !isFinite(v)) this.affiche = isFinite(v) ? v : 0;
      const k = 1 - Math.exp(-9 * dt); this.affiche += (Math.min(v, 1e18) - this.affiche) * k; if (Math.abs(v - this.affiche) < 1) this.affiche = v;
      const t = isFinite(v) ? argent(this.affiche) : '∞', el = $('pieces').lastElementChild; if (el.textContent !== t) el.textContent = t;
    }
    dire(m) { this.mots.push(m); if (this.mots.length === 1) this.suivant(); }
    suivant() { const m = $('mot'); if (!this.mots.length) { m.hidden = true; return; } m.textContent = this.mots[0]; m.hidden = false; m.classList.remove('entre'); void m.offsetWidth; m.classList.add('entre'); setTimeout(() => { this.mots.shift(); this.suivant(); }, 2600); }
  };
  T.duree = duree;
})(globalThis.T);
