// Les pages du jeu web, à comparer à `Tests -- pages` (voir comparer.sh, qui charge aussi js/ui et js/main.js sans navigateur).
(function (T) {
  const X = T.Session, P = T.Portefeuille, S = T.SITE, h = Object.create(T.Hud.prototype), j = Object.create(T.Jeu.prototype);
  Object.defineProperty(j, 'etatSauvegarde', { value: 'Partie enregistrée sur cet appareil' }); j.essai = false; j.reglages = { musique: 40, effets: 70, reduit: false, grand: false, particules: true, essai: false }; h.j = j;
  const tout = nom => {
    const s = j.s, pages = { lieu: () => h.pageLieu(h.page.i), quartiers: () => h.pageQuartiers(), carnet: () => h.pageCarnet(h.page.o), boutique: () => h.pageBoutique(h.page.o), boost: () => h.pageBoost(), retour: () => h.pageRetour(), reglages: () => h.pageReglages(), aide: () => h.pageAide(), effacer: () => h.pageEffacer(), partir: () => h.pagePartir() };
    const p = (t, o, i) => { h.page = { t, o, i: i || 0, minute: s.minute }; if (t === 'boost' && !s.boostReste) h.page.d = s.devisBoost(); const r = pages[t](); print(nom + ' | ' + t + ' ' + (o || '') + ' ' + (i || 0) + ' | ' + r.titre + ' | ' + r.html); };
    for (let i = -1; i < S.lieux.length; i++) p('lieu', null, i); p('quartiers'); for (const o of ['objectifs', 'activite', 'ville']) p('carnet', o); p('boutique', 'pieces'); p('boutique', 'couleurs'); for (const t of ['boost', 'retour', 'reglages', 'aide', 'effacer', 'partir']) p(t);
    print(nom + ' prets ' + Array.from({ length: S.lieux.length + 1 }, (_, i) => j.pret(i - 1) ? 1 : 0).join(''));
  };
  for (const v of [0, 7, 999, 1000, 9999, 10000, 12345, 100000, 123456, 999999, 1e6, 1234567, 10500000, 2.5e9, 1e12, 3.21e14]) print(T.argent(v) + ' | ' + T.duree(v));
  for (const v of [.2, 59.1, 60, 61.5, 599, 601, 3599.5, 3725]) print(T.duree(v));
  let s = j.s = new X(); const jouer = sec => { for (let i = 0; i < sec * 30; i++) s.pas(); }; tout('départ');
  jouer(200); tout('200 s'); s.e.pieces = 250000; for (const [q, i] of [['niveau', 0], ['niveau', 2], ['a', 2], ['b', 2], ['equipe', 0], ['honoraires', 0], ['parking', 0], ['quartier', 1]]) { const d = s.devis(q, i); if (!d.refus) s.acheter(d); }
  s.e.nom = 'Chez "Léa" & <co>'; s.e.portefeuille.base = 1234; s.e.portefeuille.absence = 4000; tout('travaux'); jouer(120); s.e.boost = s.e.tic + 9000; s.e.portefeuille.actif = 400; s.e.portefeuille.jour = 5; j.essai = true; tout('plus tard');
  s = j.s = X.complete(null); jouer(60); tout('complet');
})(globalThis.T);
