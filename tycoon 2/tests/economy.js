// Les mêmes règles que `usine/economie.py` (REGLES) : sh tests/run.sh economy
(function () {
  'use strict';
  const site = T.makeSite(), r = T.jouer(site, 7), s = r.session, rating = s.state.rating * 5;
  // L'occupation se lit sur une demi-heure de quatre parcs complets : quelques minutes d'un seul tirage ne disent rien d'un champ.
  const sold = site.facilities.map(() => 0), able = site.facilities.map(() => 0);
  for (const seed of [2463534242, 77, 991, 31415]) {
    const p = T.Session.complete(site, 300);
    p.state.seed = seed;
    const start = p.state.facilities.map(f => f.served);
    for (let k = 0; k < 30 * 60 * T.Session.HZ; k++) p.step();
    site.facilities.forEach((f, i) => { sold[i] += (p.state.facilities[i].served - start[i]) / 30; able[i] += p.now(i).perMinute; });
  }
  const occ = site.facilities.map((f, i) => [f.id, sold[i] / able[i]]).sort((a, b) => a[1] - b[1]);
  const away = s.incomePerMinute / 60 * site.offlineLimitSeconds * site.offlineRate / s.incomePerMinute;
  const rules = [
    ['premier achat en 20 s', r.first <= 20, r.first.toFixed(0) + ' s'],
    ['au moins 8 achats en 3 min', r.three >= 8, r.three],
    ['jamais plus de 90 s sans rien à acheter au début', r.wait <= 90, r.wait.toFixed(0) + ' s'],
    ['jamais plus de 210 s ensuite', r.late <= 210, r.late.toFixed(0) + ' s'],
    ['deuxième quartier entre 3 et 25 min', r.zone[0] >= 3 && r.zone[0] <= 25, r.zone.join(', ') + ' min'],
    ['progression complète entre 1 h 30 et 6 h', r.done >= 1.5 && r.done <= 6, r.done.toFixed(1) + ' h'],
    ['une absence vaut au plus 60 min de recettes', away <= 60, away.toFixed(0) + ' min'],
    ['note finale entre 3,2 et 5', rating >= 3.2 && rating <= 5, rating.toFixed(1)],
    ['aucun bâtiment désert ni saturé', occ[0][1] >= .15 && occ[occ.length - 1][1] <= .95, occ[0][0] + ' ' + occ[0][1].toFixed(2) + ' … ' + occ[occ.length - 1][0] + ' ' + occ[occ.length - 1][1].toFixed(2)]
  ];
  let bad = 0;
  for (const [name, ok, value] of rules) { if (!ok) bad++; print((ok ? 'ok      ' : 'ÉCHEC   ') + name + ' · ' + value); }
  print(bad ? bad + ' règle(s) non tenue(s)' : 'Toutes les règles d’économie sont tenues.');
  if (bad) quit(1);
})();
