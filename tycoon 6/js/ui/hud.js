// Port de ParkHud.cs : portefeuille, barre basse, fiche qui monte, offre latérale. Un seul écouteur, un seul dessin.
(function (TF) {
  'use strict';
  const { icones: I, nb, esc, jauge, ic, HZ, pages, PHASE: P } = TF, $ = (h) => { const t = document.createElement('template'); t.innerHTML = h.trim(); return t.content.firstChild; };
  // Met à jour sans recréer : un bouton tenu reste le même bouton pendant que les prix bougent.
  function accorder(a, b) {
    if (a.nodeType !== b.nodeType || a.nodeName !== b.nodeName) { a.replaceWith(b); return; }
    if (a.nodeType === 3) { if (a.data !== b.data) a.data = b.data; return; }
    if (a === document.activeElement && a.nodeName === 'INPUT') return;
    for (const { name, value } of [...b.attributes]) if (a.getAttribute(name) !== value) a.setAttribute(name, value);
    for (const { name } of [...a.attributes]) if (!b.hasAttribute(name)) a.removeAttribute(name);
    if (a.namespaceURI !== 'http://www.w3.org/1999/xhtml') { if (a.innerHTML !== b.innerHTML) a.innerHTML = b.innerHTML; return; }
    const x = [...a.childNodes], y = [...b.childNodes];
    y.forEach((n, k) => { if (x[k]) accorder(x[k], n); else a.append(n); }); x.slice(y.length).forEach(n => n.remove());
  }
  const poser = (el, html) => { if (el._h === html) return; el._h = html; const b = el.cloneNode(false); b.innerHTML = html; accorder(el, b); };

  const SAUVER = 'act=sauver', BOUTONS = '[data-achat],[data-page],[data-act]', cleDe = b => b.dataset.achat ? 'achat=' + b.dataset.achat : b.dataset.page ? 'page=' + b.dataset.page : 'act=' + b.dataset.act;

  class Hud {
    constructor(racine, jeu) {
      this.r = racine; this.j = jeu; this.page = null; this.vu = -1;
      racine.append(...[
        '<div class="haut"><div class="bourse"><button class="pilule" data-page="gains" aria-label="Joyaux"></button><div class="pilule" role="status" aria-label="Pièces"></div></div><button class="but" data-page="carnet"></button></div>',
        `<div class="bas"><button class="ticket" data-page="gains"></button><button class="b-carnet" data-page="carnet">${ic('carnet')}Carnet</button><button class="b-usine" data-page="usine">${ic('usine')}Usine</button><button class="b-reglages" data-page="reglages" aria-label="Réglages">${ic('reglages')}</button></div>`,
        `<button class="rond" data-act="centrer" aria-label="Recentrer" hidden>${ic('viseur')}</button>`, '<div class="offre-zone"></div>', '<div class="bulle" hidden>Touche <b>👆</b></div>', '<div class="suivi" hidden></div>',
        `<section class="fiche" role="dialog" aria-modal="false" aria-label="Fiche" inert><div class="tete"><div class="onglet"></div><button class="fermer" data-act="fermer" aria-label="Fermer">${I.ferme}</button></div><div class="corps"></div></section>`,
      ].map($));
      const q = c => racine.querySelector(c); this.e = { but: q('.but'), joyaux: q('.bourse button'), pieces: q('.bourse div'), ticket: q('.ticket'), carnet: q('.b-carnet'), rond: q('.rond'), offre: q('.offre-zone'), bulle: q('.bulle'), suivi: q('.suivi'), fiche: q('.fiche'), onglet: q('.onglet'), corps: q('.corps'), tete: q('.tete') };
      this.brancher();
    }
    brancher() {
      const r = this.r, stop = () => { clearTimeout(this.tenu); this.tenu = 0; };
      r.addEventListener('pointerdown', e => {
        const b = e.target.closest(BOUTONS); this.repete = 0; stop(); this.appui = null; if (!b || e.button || !e.isPrimary || this.double(e)) return;
        this.depart = [e.clientX, e.clientY]; this.appui = { cle: cleDe(b), id: e.pointerId, page: this.e.fiche.contains(b) ? this.page : null }; if (!b.dataset.achat) return;
        const cle = b.dataset.achat, tour = () => { const n = r.querySelector(`[data-achat="${cle}"]:not(.pauvre)`); if (!n) return stop(); this.repete++; this.j.acheter(cle); this.dessiner(); this.tenu = setTimeout(tour, 170); };
        this.tenu = setTimeout(tour, 320);
      });
      // La fiche qui s'efface ne vend plus rien, mais « Sauvegarder » répond tant qu'on le voit.
      addEventListener('pointerdown', e => {
        const f = this.e.fiche, b = !this.page && !e.button && e.isPrimary && getComputedStyle(f).visibility !== 'hidden' && f.querySelector('[data-act="sauver"]'); if (!b || this.double(e)) return;
        const dans = n => { const q = n.getBoundingClientRect(); return e.clientX >= q.left && e.clientX <= q.right && e.clientY >= q.top && e.clientY <= q.bottom; }; if (!dans(b) || !dans(this.e.corps)) return;
        e.stopPropagation(); this.repete = 0; stop(); this.depart = [e.clientX, e.clientY]; this.appui = { cle: SAUVER, id: e.pointerId, page: null };
      }, true);
      r.addEventListener('pointermove', e => { if (this.tenu && Math.hypot(e.clientX - this.depart[0], e.clientY - this.depart[1]) > 8) stop(); });
      for (const n of ['pointerup', 'pointercancel', 'pointerleave', 'blur']) addEventListener(n, stop);
      // Le bouton appuyé reste le bon tant que le doigt n'a pas bougé, même s'il a glissé, s'il a été recréé ou si un autre a pris sa place.
      addEventListener('pointerup', e => {
        this.relache = [e.clientX, e.clientY]; this.relacheA = performance.now(); const a = this.appui; if (!a || a.id !== e.pointerId) return; this.appui = null; if (a.page && a.page !== this.page && a.cle !== SAUVER) return;
        if (Math.hypot(e.clientX - this.depart[0], e.clientY - this.depart[1]) > 10) { const t = document.elementFromPoint(e.clientX, e.clientY), n = t && t.closest(BOUTONS); if (!n || cleDe(n) !== a.cle) return; }
        const b = [...r.querySelectorAll(BOUTONS)].find(n => cleDe(n) === a.cle); if (b || a.cle.startsWith('page=') || a.cle === SAUVER) this.cliquer(b, a.cle);
      }, true);
      for (const n of ['pointercancel', 'blur']) addEventListener(n, () => { this.appui = null; });
      this.e.corps.addEventListener('scroll', stop, { passive: true });
      r.addEventListener('contextmenu', e => { if (e.target.closest('button')) e.preventDefault(); });
      r.addEventListener('click', e => { const b = e.target.closest(BOUTONS); if (b && !e.detail) { this.repete = 0; this.cliquer(b, cleDe(b)); } });   // clavier et aides techniques : la souris et le doigt sont déjà servis
      r.addEventListener('change', e => { if (e.target.id === 'nom') this.j.renommer(e.target.value); });
      r.addEventListener('keydown', e => { if (e.target.id === 'nom' && e.key === 'Enter') e.target.blur(); });
      const t = this.e.tete, f = this.e.fiche; let y0 = null;
      t.addEventListener('pointerdown', e => { if (e.target.closest('button')) return; y0 = e.clientY; t.setPointerCapture(e.pointerId); f.style.transition = 'none'; });
      t.addEventListener('pointermove', e => { if (y0 !== null) f.style.transform = `translateY(${Math.max(0, e.clientY - y0)}px)`; });
      const fin = e => { if (y0 === null) return; const d = e.clientY - y0; y0 = null; f.style.transition = ''; if (d > 70) this.j.agir('fermer'); if (this.page) f.style.transform = ''; };      // tirée, elle s'efface là où on l'a laissée
      t.addEventListener('pointerup', fin); t.addEventListener('pointercancel', fin);
    }
    cliquer(b, cle) {
      const k = cle.indexOf('='), quoi = cle.slice(0, k), v = cle.slice(k + 1), sur = this.j.confirme; this.j.son.eveiller();
      if (quoi === 'achat') { if (!this.repete && !this.j.acheter(v)) this.refuser(b); this.repete = 0; }
      else if (quoi === 'page') { const [p, n] = v.split(':'); this.j.son.jouer('clic'); this.ouvrir(p, n === undefined ? undefined : +n); }
      else if (this.j.agir(v) === false) this.refuser(b);
      if (sur !== this.j.confirme) this.change(); this.dessiner();
    }
    // Second coup d'un double appui : il visait l'écran d'avant, pas la fiche qui vient de prendre sa place.
    change() { this.changeA = performance.now(); this.changeOu = this.changeA - this.relacheA < 100 ? this.relache : null; }   // seulement si c'est un appui qui a changé l'écran
    double(e) { return !!this.changeOu && performance.now() - this.changeA < 350 && Math.hypot(e.clientX - this.changeOu[0], e.clientY - this.changeOu[1]) < 16; }
    refuser(b) { if (!b) return; this.j.son.jouer('refus'); b.classList.remove('non'); void b.offsetWidth; b.classList.add('non'); setTimeout(() => b.classList.remove('non'), 260); }
    ouvrir(page, arg) {
      if (page === 'gains' && !(this.page && this.page.nom === 'gains')) this.j.devis = this.j.s.quoteBoost();
      this.j.confirme = false; this.change(); this.page = { nom: page, arg }; this.e.corps.scrollTop = 0; this.e.fiche.inert = false; this.e.fiche.style.transform = ''; this.dessiner(); this.j.focaliser(page, arg);
    }
    fermer() { if (!this.page) return; if (document.activeElement && this.e.fiche.contains(document.activeElement)) document.activeElement.blur(); this.page = null; this.change(); this.e.fiche.inert = true; this.j.focaliser(null); this.dessiner(); }
    get obstacle() { return !!this.page; }
    // Hauteur du bord supérieur de la fiche, pour cadrer l'atelier dans la partie visible.
    sommet() { return this.e.fiche.offsetHeight ? this.r.clientHeight - this.e.fiche.offsetHeight : this.r.clientHeight * 0.32; }

    dessiner() {
      const j = this.j, s = j.s, st = s.state, w = st.wallet, e = this.e, g = s.site.goals[st.goal];
      poser(e.joyaux, ic('joyau') + `<span class="nb">${nb(w.gems)}</span><span class="plus">${I.plus}</span>`);
      poser(e.pieces, ic('piece') + `<span class="nb">${s.showcase ? '∞ Max' : s.unlimited ? '∞' : nb(s.coins)}</span>`);
      e.but.hidden = !g || s.showcase; if (g) poser(e.but, ic('carnet') + `<span>${esc(g.label)}</span>${jauge(s.goalProgress(g) / g.count)}`);
      e.but.style.visibility = e.but.hidden ? 'hidden' : '';
      const m = Math.ceil(s.boostLeft / HZ); e.ticket.classList.toggle('actif', m > 0); poser(e.ticket, ic('x2') + `<span>Gains ×2<small class="nb">${m ? `${Math.floor(m / 60)}:${String(m % 60).padStart(2, '0')}` : '30 min'}</small></span>`);
      e.carnet.classList.toggle('point', TF.wallet.giftReady(w)); e.rond.hidden = !j.monde.moved || !!j.monde.suivi || !!this.page;
      const o = j.offreVisible ? w.offer : ''; poser(e.offre, !o || this.page ? '' : `<div class="offre"><button data-act="offre" class="prendre" aria-label="${esc(o === 'prime' ? s.site.eventName : s.site.groupName)}">${ic(o === 'prime' ? 'fourgon' : 'festival')}<span><span class="nb somme">${o === 'prime' ? '+' + nb(w.offerCash) + ic('piece') : '50 ×2'}</span>${jauge(1 - (w.clock - w.shownAt) / TF.WALLET.Stay)}</span></button><button class="offre-x" data-act="refuser" aria-label="Écarter l’offre">${I.ferme}</button></div>`);
      const it = j.monde.suivi && st.items.find(x => x.id === j.monde.suivi); e.suivi.hidden = !it || !!this.page; if (it) poser(e.suivi, `<div><strong>Cuvette n° ${it.id}</strong><span>${esc(this.etat(s, it))}</span></div><strong class="nb" style="display:flex;gap:4px;align-items:center">${nb(s.income(it.value))}${ic('piece')}</strong><button class="fermer" style="position:static" data-act="lacher" aria-label="Arrêter de suivre">${I.ferme}</button>`);
      e.fiche.classList.toggle('ouverte', !!this.page); this.r.classList.toggle('recouvre', !!this.page);
      if (this.page) { const p = pages[this.page.nom](j, this.page.arg); if (e.onglet.textContent !== p.titre) e.onglet.textContent = p.titre; poser(e.corps, p.html); }
      this.masquer();
    }
    etat(s, it) { return it.phase === P.BELT ? 'Sur le tapis' : it.phase === P.CARRY ? 'Vers le camion' : it.phase === P.LINE ? `En file · ${s.site.facilities[it.at].label}` : it.at >= 0 ? s.site.facilities[it.at].doing : 'Sur le tapis'; }
    // Ce que les cadrans de la carte ne doivent pas toucher.
    masquer() {
      const r = this.j.monde.canvas.getBoundingClientRect(), e = this.e, a = this.a && this.a.isConnected ? this.a : null;      // plein : la fiche, qui cache ce qui est dessous
      this.j.monde.obstacles = (this.page ? [e.fiche, a] : [e.but, e.offre.firstElementChild, e.bulle, e.rond, e.suivi, a]).filter(n => n && !n.hidden).map(n => [n, n.getBoundingClientRect()]).filter(q => q[1].width).map(([n, q]) => ({ x: q.left - r.left, y: q.top - r.top, w: q.width, h: q.height, plein: n === e.fiche }));
    }
    chaqueImage() {   // seule la bulle d'aide suit la caméra, image par image
      const j = this.j, b = this.e.bulle, vue = !j.s.state.hintSeen && !this.page && !j.s.showcase; if (b.hidden === vue) b.hidden = !vue; if (!vue) return;
      const c = j.monde.centre(j.s.source, 6), p = j.monde.ecran(c.x, 2.4, c.z), r = this.r.getBoundingClientRect(); b.style.transform = `translate(${Math.max(8, Math.min(r.width - b.offsetWidth - 8, p.x - r.left - b.offsetWidth / 2))}px,${p.y - 52}px)`;
    }
    annoncer(html) { if (this.a) this.a.remove(); const a = this.a = $(`<div class="annonce" role="status">${html}</div>`); this.r.append(a); setTimeout(() => a.remove(), 2600); }
  }
  TF.Hud = Hud;
})(globalThis.TF = globalThis.TF || {});
