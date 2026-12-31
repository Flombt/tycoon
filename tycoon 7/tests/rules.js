// Épreuves du cœur : aucune image, seulement la ville. sh tests/run.sh rules
const S = T.SITE, X = T.Session, P = T.Portefeuille, HZ = 30;
let bons = 0; const rates = [];
const epreuve = (nom, f) => { try { f(); bons++; } catch (e) { rates.push(nom + ' : ' + e.message); } };
const vrai = (ok, m) => { if (!ok) throw new Error(m || 'faux'); };
const jouer = (s, sec, chaque) => { for (let i = 0; i < sec * HZ; i++) { s.pas(); if (chaque) chaque(i); } };
const riche = () => { const s = new X(); s.e.pieces = 1e15; return s; };
const copie = e => JSON.parse(JSON.stringify(e));
const magasin = () => { const m = new Map(); return { m, getItem: k => m.has(k) ? m.get(k) : null, setItem: (k, v) => m.set(k, String(v)), removeItem: k => m.delete(k) }; };
const toutAcheter = s => { for (let i = 0; i < 400; i++) { let fait = false; const essai = (q, k) => { const d = s.devis(q, k); if (!d.refus && s.acheter(d)) fait = true; };
  essai('quartier', s.e.quartiers); S.lieux.forEach((l, k) => { essai('niveau', k); if (l.deco || l.vitesse) essai('a', k); if (l.standing) essai('b', k); }); essai('equipe', 0); essai('honoraires', 0); essai('parking', 0); if (!fait && !s.e.lieux.some(l => l.fin) && !s.e.parkingFin) return; jouer(s, 5); } };

// Personne ne reste coincé, aucune promesse ne se perd.
function sain(s) {
  const e = s.e, ids = new Set(e.clients.map(c => c.id));
  e.unites.forEach((us, i) => us.forEach(u => { if (u.e === 'reserve') vrai(ids.has(u.client), 'bien réservé par un absent, ' + S.lieux[i].nom); }));
  e.bureaux.forEach(b => { if (b.client) vrai(ids.has(b.client), 'bureau pris par un absent'); });
  e.signatures.forEach(n => { if (n) vrai(ids.has(n), 'signature d’un absent'); });
  const places = e.vehicules.filter(v => v.t === 'client' && v.place >= 0).map(v => v.place); vrai(new Set(places).size === places.length, 'place de parking promise deux fois');
  for (const c of e.clients) vrai(Number.isFinite(c.s) && (c.x === undefined || Number.isFinite(c.x + c.z)), 'position perdue');
  const f = e.clients.filter(c => c.ph === 'file').map(c => c.s).sort((a, b) => a - b); for (let i = 1; i < f.length; i++) vrai(f[i] - f[i - 1] > .5, 'deux familles superposées dans la file : ' + (f[i] - f[i - 1]).toFixed(2));
}
epreuve('première vente avant une minute', () => { const s = new X(); let t = -1; s.ecouter(k => { if (k === 'vente' && t < 0) t = s.e.tic; }); const d = s.e.tic; jouer(s, 60); vrai(t > 0, 'aucune vente'); print('  première vente à ' + ((t - d) / HZ).toFixed(1) + ' s'); });
epreuve('vingt minutes sans rien acheter', () => { const s = new X(); jouer(s, 1200, i => { if (i % 300 === 0) sain(s); }); vrai(s.e.ventes > 15, s.e.ventes + ' ventes'); });
epreuve('ville complète, vingt minutes, personne de bloqué', () => {
  const s = riche(); toutAcheter(s); vrai(s.e.lieux.every((l, i) => l.niveau === S.lieux[i].niveaux.length), 'tout n’est pas construit');
  const vus = new Map();
  jouer(s, 1200, i => { if (i % 150) return; sain(s); for (const c of s.e.clients) { if (!vus.has(c.id)) vus.set(c.id, i); vrai(i - vus.get(c.id) < 420 * HZ, 'client bloqué : ' + c.ph); } });
  vrai(s.parMinute > 0); print('  ville complète : ' + Math.round(s.parMinute) + ' par minute');
});
// Emprise au sol des caisses : demi-longueur et demi-largeur. Un chevauchement compte à partir de 45 cm.
const CAISSE = t => t === 'car' ? [4.4, 1.15] : t === 'camion' ? [2.9, 1.05] : t === 'tele' ? [2.6, 1] : [2.1, .9];
const emmeles = (a, b) => {
  const [ha, wa] = CAISSE(a.t), [hb, wb] = CAISSE(b.t), ex = b.x - a.x, ez = b.z - a.z; let m = 1e9;
  for (const [x, z] of [[a.dx, a.dz], [-a.dz, a.dx], [b.dx, b.dz], [-b.dz, b.dx]]) { const p = (h, w, v) => h * Math.abs(v.dx * x + v.dz * z) + w * Math.abs(-v.dz * x + v.dx * z); m = Math.min(m, p(ha, wa, a) + p(hb, wb, b) - Math.abs(ex * x + ez * z)); }
  return m > .45;
};
// Relève qui passe à travers qui, chaque couple une fois, hors des bords lointains de la carte.
const heurts = () => {
  const pieton = new Set(), auto = new Set(), vu = v => Math.abs(v.x) < 70 && v.z < 45;
  return { pieton, auto, relever(s) { const vs = s.e.vehicules; for (const v of vs) { if (v.ph !== 'route' || !vu(v)) continue; const [h, w] = CAISSE(v.t);
    for (const c of s.e.clients) if (c.pts && c.x !== undefined) { const ex = c.x - v.x, ez = c.z - v.z; if (Math.abs(ex * v.dx + ez * v.dz) < h && Math.abs(ex * v.dz - ez * v.dx) < w) pieton.add(v.id + '/' + c.id); }
    for (const w2 of vs) if (w2 !== v && vu(w2) && Math.hypot(w2.x - v.x, w2.z - v.z) < 8 && emmeles(v, w2)) auto.add(Math.min(v.id, w2.id) + '/' + Math.max(v.id, w2.id)); } } };
};
epreuve('ville au maximum, quatre tirages : personne ne passe à travers personne, rien ne reste bloqué', () => {
  for (const g of [1, 77777, 123456789, 3999999999]) {
    const s = X.complete(null), arret = new Map(), gare = new Map(), h = heurts(); s.e.graine = g; let pire = 0, attente = 0, pied = 0, car = 0, fin = 0;
    jouer(s, 600, i => {
      if (i === 3000) vrai(s.inviter(), 'autocar'); if (i % 90 === 0) sain(s); h.relever(s); if (s.e.car) car = i; else if (car && !fin) fin = i;
      for (const v of s.e.vehicules) { const n = v.ph === 'route' && !v.pret && v.v < .05 ? (arret.get(v.id) || 0) + 1 : 0; arret.set(v.id, n); if (n > pire) pire = n; if (v.pret) attente = Math.max(attente, s.e.tic - v.pret); }
      for (const c of s.e.clients) if (c.att && c.pts) pied = Math.max(pied, s.e.tic - c.att);
    });
    const f = n => (n / HZ).toFixed(1);
    print('  tirage ' + g + ' : à travers un piéton ' + h.pieton.size + ', véhicules emmêlés ' + h.auto.size + ', arrêt ' + f(pire) + ' s, place quittée après ' + f(attente) + ' s, piéton au bord ' + f(pied) + ' s, autocar ' + f(fin - 3000) + ' s, ' + s.e.ventes + ' ventes');
    vrai(h.pieton.size <= 8, h.pieton.size + ' piétons traversés'); vrai(h.auto.size <= 8, h.auto.size + ' véhicules emmêlés');
    vrai(pire <= 10 * HZ, 'arrêté ' + f(pire) + ' s'); vrai(attente <= 30 * HZ, 'garé ' + f(attente) + ' s'); vrai(pied <= 20 * HZ, 'au bord ' + f(pied) + ' s'); vrai(fin && fin - 3000 < 360 * HZ, 'autocar bloqué'); vrai(s.e.perdus === 0, s.e.perdus + ' clients perdus');
  }
});
epreuve('ville du départ : aucun heurt en vingt minutes', () => { for (const g of [1, 77777]) { const s = new X(null, g), h = heurts(); jouer(s, 1200, () => h.relever(s)); vrai(!h.pieton.size && !h.auto.size, h.pieton.size + ' piétons, ' + h.auto.size + ' véhicules'); } });
epreuve('première image : une activité en cours et un véhicule qui roule', () => { for (let g = 1; g <= 60; g++) { const e = new X(null, g * 7919).e; vrai(e.clients.some(c => ['bureau', 'visite', 'signe'].includes(c.ph) && c.jusqua > e.tic) && e.vehicules.some(v => v.ph === 'route' && v.v > 1 && Math.abs(v.x) < 15 && v.z < 30), 'tirage ' + g); } });
epreuve('premier choix : un achat ne rend pas les autres possibles', () => {
  const offres = s => { const r = [s.devis('parking', 0), s.devis('equipe', 0), s.devis('honoraires', 0)]; S.lieux.forEach((l, i) => { r.push(s.devis('niveau', i)); if (l.deco || l.vitesse) r.push(s.devis('a', i)); if (l.standing) r.push(s.devis('b', i)); }); return r.filter(d => !d.refus); };
  const s = new X(), o = offres(s); vrai(o.some(d => d.quoi === 'equipe'), 'le premier conseil n’est pas à portée');
  for (const d of o) { const t = new X(copie(s.e)); vrai(t.acheter(d)); const n = offres(t).length; vrai(n <= 2, d.quoi + d.i + ' laisse ' + n + ' achats'); }
});
epreuve('travaux : 99 % jusqu’à l’ouverture, puis le niveau suivant se paie', () => {
  const s = riche(); let vu = 0, plein = 0; for (let k = 0; k < 4; k++) { vrai(s.acheter(s.devis('parking', 0))); const n = s.e.parking; jouer(s, 90, () => { if (!s.e.parkingFin) return; if (s.avancee(-1) > .99) plein++; if (s.e.tic >= s.e.parkingFin) { vu++; vrai(s.attente(-1) === 'Voie occupée', 'rien n’est dit'); } else vrai(!s.attente(-1)); }); vrai(s.e.parking === n + 1, 'pas ouvert'); vrai(!s.devis('parking', 0).refus, 'niveau suivant fermé'); }
  vrai(!plein, 'jauge pleine avant l’ouverture'); vrai(vu > 0, 'aucune attente observée');
});
epreuve('un devis ne se paie qu’une fois', () => { const s = riche(), d = s.devis('equipe', 0), a = s.e.pieces; vrai(s.acheter(d)); vrai(!s.acheter(d)); vrai(s.e.pieces === a - d.prix); });
epreuve('pas d’achat sans argent', () => { const s = new X(); s.e.pieces = 0; vrai(s.devis('equipe', 0).refus === 'solde'); vrai(!s.acheter(s.devis('equipe', 0))); vrai(s.e.equipe === 1); });
epreuve('sauver et reprendre à tout moment donne la même ville', () => {
  const s = riche(); toutAcheter(s);
  for (let k = 0; k < 12; k++) { jouer(s, 7.3); const r = new X(copie(s.e)); vrai(r.e.clients.length === s.e.clients.length, 'la rue a été vidée'); const t = new X(copie(s.e)); jouer(r, 20); jouer(t, 20); vrai(JSON.stringify(r.e) === JSON.stringify(t.e), 'suites différentes'); }
  const r = new X(copie(s.e)); jouer(r, 60); jouer(s, 60); vrai(r.e.gagne === s.e.gagne, 'la reprise diverge : ' + r.e.gagne + ' / ' + s.e.gagne);
});
epreuve('une famille qui revient sans acheter survit à la reprise', () => {
  const s = riche(); toutAcheter(s); s.e.lieux.forEach(l => { l.a = 1; }); let vus = 0;
  jouer(s, 900, () => { if (vus > 60 || !s.e.clients.some(c => !c.vente && (c.ph === 'retourVoiture' || c.ph === 'trajet' && s.e.vehicules.some(v => v.id === c.voiture && v.retour === true)))) return; vus++; vrai(new X(copie(s.e)).e.clients.length === s.e.clients.length, 'la rue a été vidée'); });
  vrai(vus > 0, 'cas jamais rencontré');
});
epreuve('une rue abîmée repart vide sans perdre la progression', () => { const s = riche(); toutAcheter(s); jouer(s, 60); const e = copie(s.e); e.vehicules = []; const r = new X(e); vrai(r.e.pieces === s.e.pieces && r.e.quartiers === 4); jouer(r, 240, i => { if (i % 90 === 0) sain(r); }); vrai(r.e.ventes > s.e.ventes, 'plus aucune vente'); });
epreuve('écriture coupée : la révision précédente est relue', () => {
  const m = magasin(), a = new T.Archive(m, 'normal'), s = new X(); a.ecrire(s.e); const avant = s.e.pieces; s.e.pieces = 777; a.ecrire(s.e);
  const b = new T.Archive(m, 'normal'); vrai(b.lire(e => new X(e)).e.pieces === 777); const cle = 'cles-en-main/normal/' + b.active; m.setItem(cle, m.getItem(cle).slice(0, 400));
  const c = new T.Archive(m, 'normal'); vrai(c.lire(e => new X(e)).e.pieces === avant); vrai(c.reparee);
  m.setItem('cles-en-main/normal/0', 'x'); m.setItem('cles-en-main/normal/1', 'y'); const d = new T.Archive(m, 'normal'); vrai(d.lire(e => new X(e)) === null && d.illisible); vrai(m.getItem('cles-en-main/normal/illisible-0') === 'x', 'copie perdue');
});
epreuve('absence : 0, 29, 30, 120 et 480 minutes', () => {
  const s = new X(); jouer(s, 300); const u = 1.7e9; s.marquer(u); const g = min => { const r = new X(copie(s.e)); return [r.absence(u + min * 60), r]; };
  vrai(g(0)[0] === 0); const [a, ra] = g(29), [b, rb] = g(30), [c] = g(120), [d, rd] = g(480);
  vrai(a > 0 && !ra.e.portefeuille.base, '29 min'); vrai(b >= a && rb.e.portefeuille.base === b, '30 min'); vrai(c === d, 'plafond de deux heures'); vrai(rd.absence(u + 480 * 60) === 0, 'crédité deux fois'); vrai(rd.absence(u) === 0, 'horloge reculée');
  rd.e.portefeuille.joyaux = 100; const p = rd.e.pieces, t = rd.e.portefeuille.ticket; vrai(rd.encaisserRetour(t, 3)); vrai(rd.e.pieces === p + 2 * d); vrai(!rd.encaisserRetour(t, 3), 'triplé deux fois');
});
epreuve('négociation : dedans on vend mieux, dehors on perd, une seule fois', () => {
  const s = new X(); s.e.ventes = 10; let gagne = 0, perdu = 0; s.ecouter((t, d) => { if (t === 'doute') d.client.test = true; });
  jouer(s, 1500, () => { for (const c of s.e.clients) if (c.test && c.ph === 'doute' && s.e.tic - c.depuis > 20) { const dans = s.aiguille(c) >= c.zone && s.aiguille(c) <= c.zone + .25; if (dans || s.e.tic - c.depuis > 150) { c.test = false; const r = s.negocier(c.id); vrai(r === dans, 'zone'); if (r) { gagne++; vrai(c.bonus === 1.25); } else perdu++; vrai(s.negocier(c.id) === null, 'rejouable'); break; } } });
  vrai(gagne > 3, gagne + ' réussies');
});
epreuve('recettes ×2 : prix affiché, une seule fois', () => { const s = riche(), d = s.devisBoost(); vrai(s.acheterBoost(d)); vrai(!s.acheterBoost(d)); vrai(s.gain(100) === 200); jouer(s, 1801); vrai(s.gain(100) === 100); });
epreuve('ville suivante : les gains ×2 gardent leur temps', () => { const s = riche(); toutAcheter(s); vrai(s.acheterBoost(s.devisBoost())); jouer(s, 100); const r = s.boostReste; vrai(s.nouvelleVille()); vrai(s.boostReste === r && r > 1600, s.boostReste + ' s au lieu de ' + r); vrai(s.gain(100) === 200); });
epreuve('argent illimité : rien n’est débité', () => { const s = new X(), p = s.e.pieces = 5; s.illimite = true; for (const [q, i] of [['equipe', 0], ['parking', 0], ['niveau', 2], ['honoraires', 0]]) vrai(s.acheter(s.devis(q, i)), q); vrai(s.acheterBoost(s.devisBoost())); vrai(s.e.pieces === p, 'solde ' + s.e.pieces); });
epreuve('visites spéciales : télévision et autocar', () => {
  const s = new X(); jouer(s, 200); const p = s.e.portefeuille; let vu = '';
  for (let i = 0; i < 400 && !vu; i++) { if (P.carte(p, s.parMinute, !s.e.car) === 'debut') vu = p.offre; }
  vrai(vu === 'tele', vu); s.television(true); jouer(s, 60); const a = s.e.pieces, r = s.accepter(); vrai(r.tele > 0 && s.e.pieces === a + r.tele); vrai(!s.accepter()); jouer(s, 90); vrai(!s.e.vehicules.some(v => v.t === 'tele'), 'camionnette restée');
  vrai(s.inviter()); vrai(!s.inviter()); jouer(s, 700, i => { if (i % 90 === 0) sain(s); }); vrai(!s.e.car, 'autocar bloqué ' + JSON.stringify(s.e.car));
});
epreuve('ville suivante : on garde ses gains, ses joyaux et son nom', () => { const s = riche(); toutAcheter(s); s.e.nom = 'Test'; vrai(s.peutPartir); const j = s.e.portefeuille.joyaux; const base = s.commissionA(2, 1, 1, 1); vrai(s.nouvelleVille()); vrai(s.e.ville === 1 && s.e.nom === 'Test' && s.e.portefeuille.joyaux === j && s.e.pieces === S.depart); vrai(Math.abs(s.commissionA(2, 1, 1, 1) / base - 1.5) < .01); jouer(s, 120); sain(s); new X(copie(s.e)); vrai(!s.nouvelleVille()); });
epreuve('vitrine : tout est construit et rien ne se gagne', () => { const s = X.complete(null); vrai(s.e.lieux.every((l, i) => l.niveau === S.lieux[i].niveaux.length)); const p = s.e.pieces; jouer(s, 300, i => { if (i % 90 === 0) sain(s); }); vrai(s.e.pieces === p); vrai(!s.peutPartir); });
epreuve('chaque bien est accessible à pied et par la route', () => { const R = T.Reseau; S.lieux.forEach(l => { if (l.role !== 'bien') return; const q = l.quartier + 1; l.unites.forEach(u => vrai(R.pieton(R.PORTES.agenceSortie, u.trottoir, q), l.nom + ' à pied')); l.quais.forEach(k => { vrai(R.livrer(k, q), l.nom + ' camion'); vrai(R.allerBien(0, k, Math.max(2, q)), l.nom + ' voiture'); vrai(R.rentrer(0, k, Math.max(2, q)), l.nom + ' retour'); }); }); });
epreuve('prix toujours croissants', () => { const c = (v, n) => v.forEach((x, i) => vrai(!i || x > v[i - 1], n)); S.lieux.forEach(l => { c(l.niveaux.map(n => n.prix), l.nom); if (l.deco) c(l.deco, l.nom); if (l.standing) c(l.standing, l.nom); }); c(S.parking.prix, 'parking'); c(S.quartiers.map(q => q.prix), 'quartiers'); });
rates.forEach(r => print('RATÉ  ' + r)); print(bons + ' épreuves réussies, ' + rates.length + ' ratée(s)');
