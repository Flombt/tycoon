// Calcule js/config/prices.js : le vrai moteur joue un parcours idéal, chaque prix vaut
// le revenu observé à ce moment multiplié par l'attente visée. Équivalent de « usine tarifer ».
// sh tests/run.sh prices > /tmp/prices.js && mv /tmp/prices.js js/config/prices.js
const S = T.SITE, Session = T.Session, HZ = 30, I = Session.IDX;
const a = globalThis.arguments || (typeof process !== 'undefined' ? process.argv.slice(2) : []);
const DEBUT = +(a[0] || 13), FIN = +(a[1] || 104), COURBE = +(a[2] || .7), QUARTIER = +(a[3] || 1.3);
const plan = [], met = (pos, quoi, i, rang) => plan.push({ pos, quoi, i, rang });
const suite = (quoi, i, positions, depart = 1) => positions.forEach((p, k) => met(p, quoi, i, k + depart));
suite('equipe', I.agence, [.004, .03, .085, .16, .25, .34, .44, .54, .64, .75, .86]);
suite('niveau', I.agence, [.05, .2, .42, .68]); suite('honoraires', I.agence, [.035, .24, .5, .8]);
suite('niveau', I.notaire, [.075, .28, .52, .78]); suite('a', I.notaire, [.045, .22, .47, .74]);
suite('parking', 0, [.012, .04, .09, .17, .26, .37, .5, .65, .82]);
const Q = [0, .13, .36, .64];
[1, 2, 3].forEach(q => met(Q[q], 'quartier', q, q));
const ouvre = { tilleuls: -.03, lilas: .022, garage: Q[1] + .035, pavillons: Q[1] + .008, lofts: Q[1] + .07, peniches: Q[2] + .008, villas: Q[2] + .07, tour: Q[3] + .008, chateau: Q[3] + .08 };
for (const id in ouvre) {
  const i = I[id], l = S.lieux[i], b = ouvre[id], k = Math.min(1, (1 - b) / .42);
  if (!l.ouvert) met(b, 'niveau', i, 0);
  suite('niveau', i, [.055, .13, .24, .38].map(x => b + x * k));
  suite('a', i, [.037, .1, .2, .33].map(x => b + x * k));
  if (l.standing) suite('b', i, [.046, .115, .22, .355].map(x => b + x * k));
}
plan.sort((x, y) => x.pos - y.pos);
const s = new Session(), prix = {}, gains = [];
s.illimite = true;
let sec = 0, vu = s.e.gagne;
// Un achat coûte nettement plus qu'une seule vente (une fois et demie la vente moyenne du moment), sauf le tout premier.
const ventes = [S.lieux[I.tilleuls].commission]; s.ecouter((t, d) => { if (t === 'vente') { ventes.push(d.gain); if (ventes.length > 12) ventes.shift(); } });
const PREMIER = S.depart * .75, VENTES = +(a[4] || 1.5), vente = () => ventes.reduce((x, y) => x + y, 0) / ventes.length;
const avancer = n => { for (let k = 0; k < n; k++) { for (let j = 0; j < HZ; j++) s.pas(); gains.push(s.e.gagne - vu); vu = s.e.gagne; sec++; } };
const arr = v => { const p = Math.pow(10, Math.floor(Math.log10(v)) - 1); return Math.max(150, Math.round(v / p * 2) / 2 * p); };
avancer(20);
for (const p of plan) {
  const attente = DEBUT + (FIN - DEBUT) * Math.pow(p.pos, COURBE), f = gains.slice(-300), rythme = Math.max(11, f.reduce((x, y) => x + y, 0) / f.length);
  const l = p.quoi === 'parking' || p.quoi === 'quartier' ? null : S.lieux[p.i], c = p.quoi + (l ? ':' + l.id : '');
  const liste = prix[c] = prix[c] || [];
  let v = arr(rythme * attente * (p.quoi === 'quartier' ? QUARTIER : 1));
  v = p === plan[0] ? PREMIER : Math.max(v, arr(VENTES * vente()));
  if (liste.length) v = Math.max(v, arr(liste[liste.length - 1] * 1.3));
  liste.push(v);
  avancer(Math.round(attente));
  for (let k = 0; k < 200 && s.devis(p.quoi, p.i).refus; k++) avancer(1);
  if (!s.acheter(s.devis(p.quoi, p.i))) throw new Error('Plan bloqué : ' + JSON.stringify(p) + ' ' + JSON.stringify(s.devis(p.quoi, p.i)));
}
print('// Fichier calculé par tests/prices.js : ne pas le modifier à la main.');
print('// Parcours idéal : ' + plan.length + ' achats en ' + Math.round(sec / 60) + ' minutes, revenu final ' + Math.round(s.parMinute) + ' par minute.');
print('(function (T) {\n  T.PRIX = {');
print(Object.keys(prix).map(k => "    '" + k + "': [" + prix[k].join(', ') + ']').join(',\n'));
print(`  };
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
})(globalThis.T);`);
