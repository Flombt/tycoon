// Empreintes des maillages du jeu web, à comparer à `Tests -- models`. Depuis « tycoon 7 » :
//   jsc js/config/site.js … js/view/models.js unity/Tests/empreintes.js   (voir Tests/comparer.sh)
(function (T) {
  const Mo = T.Modeles, P = (n, f) => {
    const { sommets, indices } = f.octets(); let h = 2166136261;
    for (const b of new Uint8Array(sommets)) h = Math.imul(h ^ b, 16777619); for (const i of indices) h = Math.imul(h ^ i, 16777619);
    print(n + ' ' + f.n + ' ' + indices.length + ' ' + (h >>> 0));
  };
  for (let s = 1; s < 6; s++) {
    for (let k = 0; k < 3; k++) { P('maison' + k + s, Mo.maison(k, s)); P('loft' + k + s, Mo.loft(k, s)); P('chateau' + k + s, Mo.chateau(k, s)); }
    for (let k = 0; k < 2; k++) { P('pavillon' + k + s, Mo.pavillon(k, s)); P('lilas' + k + s, Mo.etageLilas(k, s)); P('villa' + k + s, Mo.villa(k, s)); P('tour' + k + s, Mo.etageTour(k, s)); }
    for (let k = 0; k < 8; k++) P('peniche' + k + s, Mo.peniche(k, s));
    P('jardin' + s, Mo.jardin(s)); P('toitLilas' + s, Mo.toitLilas(s)); P('toitTour' + s, Mo.toitTour(s));
  }
  P('baseLilas', Mo.baseLilas()); P('halleTour', Mo.halleTour());
  for (let v = 1; v < 8; v++) { P('agence' + v, Mo.agence(v, -1, -3)); P('notaire' + v, Mo.notaire(v, 11, -3)); P('garage' + v, Mo.garage(v, -11, -8)); P('bureau' + v, Mo.bureau(v)); }
  for (const [l, h, p] of [[11, 3, 1.2], [6, 2.5, 1.2], [5, 2.8, 3], [4, 2.6, 1.6], [13, 2.7, 9], [12.4, 5.6, 11], [8, 2.8, 3], [4.6, 6, 5], [4.2, 6.4, 5], [5.8, 3.4, 5], [5.6, 5, 5], [7.2, 8, 5], [7, 8, 5], [4.4, 8, 5]]) P('chantier' + l + '/' + h, Mo.chantier(l, h, p));
  for (let k = 0; k < 5; k++) P('personne' + k, Mo.personne(k)); for (let k = 0; k < 4; k++) P('voiture' + k, Mo.voiture(k));
  P('camion', Mo.camion()); P('tele', Mo.tele()); P('car', Mo.autocar()); for (let k = 0; k < 6; k++) P('arbre' + k, Mo.arbre(k));
  for (const k in Mo.petits) P(k, Mo.petits[k]());
})(globalThis.T);
