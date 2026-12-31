// Fichier calculé par tests/prices.js : ne pas le modifier à la main.
// Parcours idéal : 151 achats en 163 minutes, revenu final 180065 par minute.
(function (T) {
  T.PRIX = {
    'equipe:agence': [465, 605, 1100, 2850, 7800, 11500, 27000, 40500, 76500, 120000, 185000],
    'a:tilleuls': [285, 635, 4350, 7850],
    'parking': [425, 555, 1200, 3700, 9000, 22000, 43000, 77000, 185000],
    'b:tilleuls': [335, 1150, 5550, 9050],
    'niveau:lilas': [285, 840, 2700, 9700, 22500],
    'niveau:tilleuls': [375, 1650, 5450, 12000],
    'honoraires:agence': [405, 6300, 42500, 170000],
    'a:notaire': [575, 6050, 32500, 110000],
    'niveau:agence': [650, 5350, 22500, 100000],
    'a:lilas': [730, 1950, 5750, 16000],
    'b:lilas': [690, 2200, 6900, 20000],
    'niveau:notaire': [795, 9650, 41000, 160000],
    'quartier': [2500, 22500, 95500],
    'niveau:pavillons': [2100, 5250, 9650, 24000, 36500],
    'niveau:garage': [3600, 6300, 10000, 22500, 43000],
    'a:pavillons': [4750, 6200, 13500, 33500],
    'b:pavillons': [5100, 7900, 19500, 41000],
    'niveau:lofts': [5400, 8550, 11000, 28500, 54500],
    'a:garage': [5300, 9650, 20000, 44500],
    'a:lofts': [5550, 7600, 23000, 38000],
    'b:lofts': [8100, 10500, 26500, 49500],
    'niveau:peniches': [21500, 30000, 46500, 60500, 125000],
    'a:peniches': [19500, 31000, 46500, 110000],
    'b:peniches': [22000, 33500, 56500, 100000],
    'niveau:villas': [28000, 38500, 50000, 92000, 160000],
    'a:villas': [27000, 38000, 72500, 140000],
    'b:villas': [35500, 50000, 94000, 160000],
    'niveau:tour': [83500, 110000, 145000, 190000, 310000],
    'a:tour': [98500, 130000, 170000, 280000],
    'b:tour': [94500, 125000, 180000, 285000],
    'niveau:chateau': [97000, 130000, 170000, 230000, 305000],
    'a:chateau': [110000, 160000, 210000, 290000],
    'b:chateau': [140000, 180000, 235000, 320000]
  };
  const S = T.SITE, P = T.PRIX;
  S.parking.prix = [0].concat(P.parking);
  P.quartier.forEach((v, i) => { S.quartiers[i + 1].prix = v; });
  for (const l of S.lieux) {
    const n = P['niveau:' + l.id], d = l.niveaux.length - n.length;
    n.forEach((v, i) => { l.niveaux[i + d].prix = v; });
    if (P['a:' + l.id]) { if (l.deco) l.deco = P['a:' + l.id]; else l.vitesse = P['a:' + l.id]; }
    if (P['b:' + l.id]) l.standing = P['b:' + l.id];
    if (l.equipe) { l.equipe = P['equipe:' + l.id]; l.honoraires = P['honoraires:' + l.id]; }
  }
})(globalThis.T);
