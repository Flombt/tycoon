// Fichier calculé par tests/prices.js : ne pas le modifier à la main.
// Parcours idéal : 151 achats en 155 minutes, revenu final 200911 par minute.
(function (T) {
  T.PRIX = {
    'equipe:agence': [450, 975, 1450, 1950, 6150, 14500, 26500, 49000, 67000, 99500, 145000],
    'a:tilleuls': [930, 1350, 3200, 11000],
    'parking': [930, 1200, 1550, 2400, 7950, 22000, 35500, 72000, 215000],
    'b:tilleuls': [930, 1550, 4000, 12500],
    'niveau:lilas': [930, 1450, 1950, 8900, 22500],
    'niveau:tilleuls': [930, 1600, 6250, 14000],
    'honoraires:agence': [1100, 6150, 35000, 170000],
    'a:notaire': [1250, 6750, 27000, 115000],
    'niveau:agence': [1250, 5200, 21000, 84500],
    'a:lilas': [1300, 1700, 6950, 12500],
    'b:lilas': [1300, 1750, 6500, 23500],
    'niveau:notaire': [1350, 10000, 38000, 135000],
    'quartier': [1600, 23500, 85500],
    'niveau:pavillons': [1750, 4350, 10000, 22500, 38000],
    'niveau:garage': [2100, 6750, 11000, 19000, 54000],
    'a:pavillons': [3450, 6600, 12500, 27000],
    'b:pavillons': [3700, 7600, 15000, 34500],
    'niveau:lofts': [5350, 7400, 11500, 31000, 53000],
    'a:garage': [5750, 9500, 19000, 36500],
    'a:lofts': [6650, 11500, 22500, 46000],
    'b:lofts': [6350, 13500, 23500, 50500],
    'niveau:peniches': [19000, 26500, 36000, 54500, 84000],
    'a:peniches': [20000, 27000, 56000, 86500],
    'b:peniches': [19500, 29500, 62000, 105000],
    'niveau:villas': [24500, 37000, 58500, 80000, 185000],
    'a:villas': [28500, 47500, 62000, 120000],
    'b:villas': [26500, 56500, 73500, 135000],
    'niveau:tour': [72500, 95000, 125000, 190000, 270000],
    'a:tour': [89000, 115000, 185000, 240000],
    'b:tour': [91500, 120000, 210000, 295000],
    'niveau:chateau': [95500, 125000, 170000, 225000, 295000],
    'a:chateau': [115000, 150000, 195000, 255000],
    'b:chateau': [115000, 150000, 195000, 305000]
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
