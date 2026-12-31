// Fait jouer la partie entière à un profil et juge le rythme, comme usine/economie.py.
// sh tests/run.sh economy actif 5      (profil, heures simulées au plus)
const S = T.SITE, Session = T.Session, HZ = 30;
const PROFILS = {
  actif: { pause: 1, tape: .55 }, econome: { pause: 1, tape: 0, epargne: true }, tranquille: { pause: 20, tape: 0 },
  obstine: { pause: 2, tape: .3, un: true }, hasard: { pause: 3, tape: .2, hasard: true }
};
function offres(s) {
  const r = [s.devis('parking', 0), s.devis('equipe', 0), s.devis('honoraires', 0)];
  if (s.e.quartiers < 4) r.push(s.devis('quartier', s.e.quartiers));
  S.lieux.forEach((l, i) => { r.push(s.devis('niveau', i)); if (l.deco || l.vitesse) r.push(s.devis('a', i)); if (l.standing) r.push(s.devis('b', i)); });
  return r.filter(d => !d.max);
}
const GRAINE = +((globalThis.arguments || [])[2] || 2463534242);
function jouer(nom, heures) {
  const p = PROFILS[nom], s = new Session(null, GRAINE), b = { profil: nom, premier: -1, achats3: 0, achats10: 0, sec10: 0, sec: 0, secA: 0, quartiers: [], fin: -1, revenus: [], n: 0, creux: [] };
  let dernier = 0; const debut = s.e.tic;
  s.ecouter((t, d) => { if (t === 'doute') d.client.essai = true; });
  const max = heures * 3600;
  for (let sec = 0; sec < max; sec++) {
    for (let k = 0; k < HZ; k++) s.pas();
    if (p.tape) for (const c of s.e.clients) if (c.essai && s.e.tic - c.depuis > 60) { c.essai = false; if (s.hasard() < p.tape) { c.bonus = 1.25; s.conclure(c); } }
    if (sec === 600 || sec % 1800 === 1799) b.revenus.push([Math.round(sec / 60), Math.round(s.parMinute)]);
    if (sec % p.pause) continue;
    for (let tour = 0; tour < 12; tour++) {
      const o = offres(s), possible = o.filter(d => !d.refus);
      if (!possible.length) break;
      let d;
      if (p.hasard) d = possible[Math.floor(s.hasard() * possible.length)];
      else {
        o.sort((x, y) => x.prix - y.prix);
        const q = o.find(x => x.quoi === 'quartier');
        if (q && q.refus === 'solde' && s.e.pieces > q.prix * .5 && p.epargne) break;
        d = p.un ? possible.sort((x, y) => (y.i === 2) - (x.i === 2) || x.prix - y.prix)[0] : possible.sort((x, y) => x.prix - y.prix)[0];
      }
      if (!s.acheter(d)) break;
      if (b.premier < 0) b.premier = sec;
      const vide = sec - dernier; dernier = sec; b.n++;
      if (vide > 140) b.creux.push([Math.round(sec / 60), vide, d.quoi + ':' + d.i, d.prix, Math.round(s.parMinute), d.quoi === 'quartier' ? '' : o.length]);
      if (sec < 180) b.achats3++;
      if (sec < 600) { b.achats10++; b.sec10 = Math.max(b.sec10, vide); }
      if (vide > b.sec) { b.sec = vide; b.secA = Math.round(sec / 60); }
      if (d.quoi === 'quartier') b.quartiers.push(+(sec / 60).toFixed(1));
    }
    if (!offres(s).length) { b.fin = +(sec / 60).toFixed(1); break; }
  }
  b.note = +(s.e.note * 5).toFixed(2); b.ventes = s.e.ventes; b.perdus = s.e.perdus; b.complets = s.e.complets; b.visites = s.e.visites;
  b.reste = offres(s).length;
  return b;
}
const a = globalThis.arguments || (typeof process !== 'undefined' ? process.argv.slice(2) : []);
const b = jouer(a[0] || 'actif', +(a[1] || 5));
const D = [], juge = (ok, m) => { if (!ok) D.push(m); };
juge(b.fin > 0, 'la partie ne se termine pas'); juge(b.premier <= 20, 'premier achat à ' + b.premier + ' s');
juge(b.sec10 <= 90 * (a[0] === 'actif' ? 1 : 1.6), b.sec10 + ' s sans achat avant dix minutes'); juge(b.sec <= 210, b.sec + ' s sans achat vers ' + b.secA + ' min');
if (a[0] === 'actif') { juge(b.achats3 >= 5, b.achats3 + ' achats en trois minutes'); juge(b.fin >= 90 && b.fin <= 360, 'durée ' + b.fin + ' min'); juge(b.quartiers[0] >= 3 && b.quartiers[0] <= 25, 'deuxième quartier à ' + b.quartiers[0] + ' min'); }
juge(b.note >= 3.2, 'note ' + b.note);
print(JSON.stringify(b)); print(D.length ? 'À REVOIR ' + b.profil + ' : ' + D.join(' | ') : 'OK ' + b.profil);
