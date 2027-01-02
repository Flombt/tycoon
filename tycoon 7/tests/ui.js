// Parcourt l'interface dans le vrai jeu. À lancer depuis la console du navigateur :
//   const s = document.createElement('script'); s.src = 'tests/ui.js'; document.body.append(s)
// Travaille dans le profil d'essai et rend la partie normale à la fin.
(function () {
  'use strict';
  const j = T.jeu, r = { ok: 0, rates: [] }, dire = (v, n) => { if (v) r.ok++; else r.rates.push(n); }, $ = s => document.querySelector(s), normale = JSON.stringify(j.essai ? null : j.s.e.pieces), reglages = Object.assign({}, j.reglages);
  const presser = b => { const c = b.getBoundingClientRect(), e = t => new PointerEvent(t, { bubbles: true, pointerId: 7, clientX: c.x + c.width / 2, clientY: c.y + c.height / 2, button: 0 }); b.dispatchEvent(e('pointerdown')); b.dispatchEvent(e('pointerup')); };
  const dehors = (i, nom) => { const c = j.cam, k = j.ville.cadre(j.s, i); j.hud.recadrer(); c.x = c.vx; c.z = c.vz; c.zoom = c.vzoom; c.haut = c.vhaut; c.calculer(); let h = 1e9, b = -1e9; for (let q = 0; q < 8; q++) { const p = c.ecran(k[q & 1 ? 3 : 0], k[q & 2 ? 4 : 1], k[q & 4 ? 5 : 2]); h = Math.min(h, p[1]); b = Math.max(b, p[1]); } dire(h >= 58 && b <= innerHeight - c.vhaut - 24, nom + ' : lieu caché, de ' + Math.round(h) + ' à ' + Math.round(b)); };
  const mesurer = nom => {
    const f = $('#feuille'), c = $('#corps'); dire(f.classList.contains('ouverte'), nom + ' : fiche fermée'); dire(c.scrollWidth <= c.clientWidth + 1, nom + ' : déborde en largeur'); dire(f.offsetHeight <= innerHeight * .7, nom + ' : trop haute');
    for (const b of c.querySelectorAll('button')) { dire(b.scrollWidth <= b.clientWidth + 1, nom + ' : texte coupé « ' + b.textContent.trim().slice(0, 30) + ' »'); dire(b.offsetHeight >= 44, nom + ' : bouton trop petit « ' + b.textContent.trim().slice(0, 30) + ' » ' + b.offsetHeight); }
    for (const e of c.querySelectorAll('.tete li b,.tete li small,h3,.dit p')) dire(e.scrollWidth <= e.clientWidth + 1, nom + ' : texte trop large « ' + e.textContent + ' »');
    dire(!/undefined|NaN|null|\[object/.test(c.innerHTML), nom + ' : valeur absente');
  };
  // Écart entre chaque texte d'un bouton et ses voisins : les bords du bouton, ses icônes, ses autres textes.
  const ecart = { min: 1e9, ou: '', vus: 0, pires: {} }, encre = document.createElement('canvas').getContext('2d');
  const ecarter = (racine, nom) => {
    for (const b of racine.querySelectorAll('button')) {
      let fond = b; while (fond.parentElement && /, 0\)$|^transparent$/.test(getComputedStyle(fond).backgroundColor) && getComputedStyle(fond).borderLeftWidth === '0px' && getComputedStyle(fond).backgroundImage === 'none') fond = fond.parentElement; // une ligne sans cadre : le bord visible est celui de sa carte
      const B = fond.getBoundingClientRect(); if (!b.getBoundingClientRect().width) continue; const textes = [], w = document.createTreeWalker(b, NodeFilter.SHOW_TEXT); let n;
      while ((n = w.nextNode())) if (n.textContent.trim() && !n.parentElement.closest('svg')) { const g = document.createRange(); g.selectNodeContents(n); const o = getComputedStyle(n.parentElement); encre.font = o.font; const m = encre.measureText(n.textContent.trim()), a = m.fontBoundingBoxAscent - m.actualBoundingBoxAscent, d = m.fontBoundingBoxDescent - m.actualBoundingBoxDescent; // l'encre des lettres, pas la ligne
        for (const q of g.getClientRects()) if (q.width) textes.push([{ left: q.left, right: q.right, top: q.top + a, bottom: q.bottom - d }, n]); }
      const icones = [...b.querySelectorAll('svg,img')].map(i => i.getBoundingClientRect()).filter(i => i.width);
      const noter = (d, quoi, n) => { ecart.vus++; if (d < 6) ecart.pires[nom + ' ' + n.textContent.trim().slice(0, 20) + ' ' + quoi] = +d.toFixed(1); if (d < ecart.min) { ecart.min = d; ecart.ou = nom + ' « ' + n.textContent.trim().slice(0, 24) + ' » ' + quoi; } };
      for (const [q, n] of textes) { noter(Math.min(q.left - B.left, B.right - q.right), 'au bord', n); for (const i of icones) { const h = Math.max(i.left - q.right, q.left - i.right), v = Math.max(i.top - q.bottom, q.top - i.bottom); noter(Math.max(h, v), 'à l’icône', n); } }
    }
  };
  const toutes = quand => {
    for (const p of [{ t: 'quartiers' }, { t: 'carnet', o: 'objectifs' }, { t: 'carnet', o: 'activite' }, { t: 'carnet', o: 'ville' }, { t: 'boutique', o: 'pieces' }, { t: 'boutique', o: 'couleurs' }, { t: 'boost' }, { t: 'reglages' }, { t: 'aide' }, { t: 'effacer' }, { t: 'partir' }]) { j.hud.page = null; j.hud.ouvrir(p); mesurer(quand + ' ' + p.t + ' ' + (p.o || '')); ecarter($('#feuille'), quand + ' ' + p.t + ' ' + (p.o || '')); }
    for (let i = -1; i < T.SITE.lieux.length; i++) if (i < 0 || T.SITE.lieux[i].quartier < j.s.e.quartiers) { j.hud.page = null; j.hud.voir(i); mesurer(quand + ' lieu ' + i); ecarter($('#feuille'), quand + ' lieu ' + i); dehors(i, quand + ' lieu ' + i); }
    j.hud.fermer();
  };
  const grand = v => { j.reglages.grand = v; j.appliquer(); };
  try {
    if (j.s.vitrine) j.vitrine(); if (!j.essai) j.profil(true); j.effacer();
    for (const g of [false, true]) { grand(g); toutes(g ? 'début agrandi' : 'début'); for (const actif of [0, 5400]) { j.s.e.boost = actif ? j.s.e.tic + actif * 30 : 0; j.hud.affiche = -1; j.hud.poser(); ecarter(document, 'barre' + (actif ? ', gains doublés' : '') + (g ? ', agrandi' : '')); } j.s.e.boost = 0; for (const b of document.querySelectorAll('#bas button')) dire(b.scrollWidth <= b.clientWidth + 1 && b.offsetHeight >= 44, 'barre du bas : ' + b.textContent); }
    grand(false);
    // acheter par un vrai toucher
    j.hud.voir(0); const n = j.s.e.equipe, b = $('[data-a^="achat:equipe"]'); if (b) { presser(b); dire(j.s.e.equipe === n + 1, 'recruter par un toucher'); }
    // retour d'absence
    j.s.e.vu -= 7200; j.s.e.ventes = Math.max(1, j.s.e.ventes); j.s.e.tic = Math.max(j.s.e.tic, 3000); j.accueillir(); const pr = j.s.e.portefeuille; if (pr.base) { mesurer('retour'); const avant = j.s.e.pieces; presser($('[data-a="retour:1"]')); dire(!j.hud.page && j.s.e.pieces === avant && !pr.base, 'encaisser le retour'); } else dire(j.s.vu !== 0, 'retour sans gain');
    // offres sur la carte
    for (const o of ['tele', 'car']) { pr.offre = o; pr.prime = 500; pr.montree = pr.horloge; j.hud.fermer(); j.hud.poser(); dire(!$('#offre').hidden, 'offre ' + o + ' visible'); presser($('#offre')); j.hud.poser(); dire($('#offre').hidden, 'offre ' + o + ' prise'); }
    // couleurs, joyaux
    pr.joyaux = 500; for (const c of T.Portefeuille.COULEURS) { j.hud.page = null; j.hud.ouvrir({ t: 'boutique', o: 'couleurs' }); presser($(`[data-a="couleur:${c.id}"]`)); dire(pr.couleur === c.id, 'couleur ' + c.id); }
    j.hud.fermer();
    // un seul écouteur par partie : après un essai, une vitrine, un effacement ou une nouvelle ville, un événement ne joue qu'un son
    { const vrai = j.son.effet, sons = quand => { let n = 0; j.son.effet = () => { n++; }; j.s.dire('objectif', { nom: 'Essai', prime: 0 }); j.son.effet = vrai; dire(n === 1, 'sons après ' + quand + ' : ' + n + ' au lieu de 1'); };
      sons('un essai'); j.effacer(); sons('un effacement'); j.vitrine(); sons('la vitrine'); j.vitrine(); sons('le retour de vitrine'); j.profil(false); sons('le retour à la partie normale'); j.profil(true); sons('un second essai');
      j.s.e.quartiers = 4; for (const l of j.s.e.lieux) l.niveau = Math.max(l.niveau, 3); T.SITE.lieux.forEach((l, i) => { if (l.niveaux[0].places) while (j.s.e.unites[i].length < l.niveaux[2].places) j.s.e.unites[i].push(T.Session.unite()); }); j.s.e.boost = j.s.e.tic + 9000; const reste = j.s.boostReste; dire(j.s.nouvelleVille(), 'partir dans une autre ville'); j.villeNeuve(); sons('une nouvelle ville'); dire(Math.abs(j.s.boostReste - reste) < 1, 'gains ×2 gardés : ' + j.s.boostReste + ' pour ' + reste); j.effacer(); }
    // la page cachée puis revue avec « Bon retour » ouvert : la fiche reste
    { const p = j.s.e.portefeuille, b = p.base; p.base = 100; p.absence = 600; j.hud.ouvrir({ t: 'retour' }); j.accueillir(); dire(j.hud.page && j.hud.page.t === 'retour', 'la fiche « Bon retour » reste ouverte au retour dans l’onglet'); p.base = b; j.hud.fermer(); }
    // vitrine : tout au maximum, puis retour exact
    const avant = j.s.e.pieces, eq = j.s.e.equipe; j.vitrine(); for (const g of [false, true]) { grand(g); toutes(g ? 'vitrine agrandie' : 'vitrine'); } for (let k = 0; k < 900; k++) j.s.pas(); j.vitrine(); dire(j.s.e.equipe === eq && Math.abs(j.s.e.pieces - avant) < 1, 'la vitrine rend la partie');
  } catch (e) { r.rates.push('exception : ' + e.stack); }
  dire(ecart.vus > 200 && ecart.min >= 4, 'texte à ' + ecart.min.toFixed(1) + ' px : ' + ecart.ou); r.ecart = ecart;
  j.effacer(); j.profil(false); Object.assign(j.reglages, reglages, { essai: false }); j.essai = false; j.garder(); j.appliquer(); j.hud.fermer();
  if (normale !== 'null') dire(Math.abs(j.s.e.pieces - JSON.parse(normale)) < 1, 'la partie normale est intacte');
  window.epreuveInterface = r; console.log('Interface : ' + r.ok + ' vérifications, ' + r.rates.length + ' ratée(s)', r.rates);
})();
