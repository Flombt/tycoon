// Contrôles des règles, sans navigateur. Lancer : sh tests/run.sh rules
let ok = 0, ko = 0;
const check = (name, cond, info) => { if (cond) ok++; else { ko++; print('ÉCHEC  ' + name + (info === undefined ? '' : '  → ' + info)); } };
const fresh = (over) => new T.Session(Object.assign(T.Session.fresh(7), over));
const run = (s, sec) => { for (let i = 0; i < sec * T.HZ; i++) s.step(); };
const box = () => { const m = {}; return { m, getItem: k => k in m ? m[k] : null, setItem: (k, v) => { m[k] = String(v); }, removeItem: k => { delete m[k]; } }; };

// tracé
check('huit machines dans l’ordre du tapis', T.stationAt.every((d, i) => !i || d > T.stationAt[i - 1] + T.EXIT_GAP), T.stationAt.map(d => d.toFixed(1)));
check('la sortie finale reste sur le tapis', T.stationAt[7] + T.EXIT_GAP < T.route.length);
T.STATIONS.forEach((s, i) => { const p = T.route.at(T.stationAt[i]); check('machine ' + s.id + ' sur une ligne droite', Math.abs(p[0] - s.x) < .1 && Math.abs(Math.sin(T.route.yaw(T.stationAt[i]))) < .01); });

// première minute
{ const s = fresh(); let first = 0; for (let t = 0; t < 60 * T.HZ && !first; t++) { s.step(); if (s.state.run) first = t / T.HZ; }
  check('première vente en moins de 5 s', first > 0 && first < 5, first); }

{ const s = fresh(); const q = s.quote('station', 0), r = s.rate; check('un achat est possible dès le départ', q.available && !s.quote('station', 1).available); check('il augmente les recettes et vide le solde', s.buy(q) && s.rate > r && s.state.coins === 0); }
{ const s = fresh({ run: T.PRESTIGE.need }); s.prestige(); check('une génération repart sans pièces', s.state.coins === 0); }

// usine au maximum : quatre tirages, aucune ligne ne s'arrête
for (let g = 1; g <= 4; g++) { const s = new T.Session(Object.assign(T.Session.fresh(g * 977), { stations: T.STATIONS.map(() => 400), cadence: T.CADENCE.max, model: 5, halls: 3 })); run(s, 90);
  const sold = [0, 0, 0]; let last = [0, 0, 0], gap = 0; s.drain(); for (let t = 0; t < 180 * T.HZ; t++) { s.step(); for (const e of s.drain()) if (e.type === 'sell') { const h = e.item.hall; if (last[h]) gap = Math.max(gap, t - last[h]); last[h] = t; sold[h]++; } }
  check('trois lignes régulières au maximum, tirage ' + g, Math.min(...sold) > 0 && Math.max(...sold) - Math.min(...sold) <= 2 && gap / T.HZ < s.period * 1.5, sold + ' ; écart ' + (gap / T.HZ).toFixed(2) + ' s pour ' + s.period.toFixed(2)); }

// débit réel = débit affiché
for (const over of [{}, { stations: [30, 20, 10, 5, 0, 0, 0, 0], cadence: 9, model: 2, halls: 2 }, { stations: [60, 50, 40, 30, 20, 10, 5, 2], cadence: 14, model: 5, halls: 3 }]) {
  const s = fresh(over); s.state.drone = 1e9; s.rng = { next: () => .99, state: 1 };
  run(s, 60); const a = s.state.coins; run(s, 120);
  const real = (s.state.coins - a) / 120; check('débit mesuré ≈ affiché', Math.abs(real / s.rate - 1) < .03, real + ' / ' + s.rate);
  const same = s.items.filter(i => i.hall === 0 && i.landed).map(i => i.s).sort((a, b) => a - b); let gap = 99; for (let i = 1; i < same.length; i++) gap = Math.min(gap, same[i] - same[i - 1]);
  check('claviers jamais superposés', gap > 4.2, gap); }

// achats
{ const s = fresh({ coins: 160 }); const q = s.quote('station', 1), left = 160 - T.STATIONS[1].open; check('achat', s.buy(q) && s.state.coins === left); check('double appui sans second débit', !s.buy(q) && s.state.coins === left); }
{ const s = fresh({ coins: 59 }); check('refus au centime près', !s.buy(s.quote('station', 1)) && s.state.coins === 59); }
{ const s = fresh({ coins: 1e9 }); check('ordre des machines', !s.quote('station', 3).available); const q = s.quote('station', 0, 0); s.buy(q); check('achat maximum jamais à découvert', s.state.coins >= 0 && !s.quote('station', 0).available, s.state.coins); }
{ const s = fresh({ coins: 1e30 }); while (s.buy(s.quote('model'))); while (s.buy(s.quote('halls'))); while (s.buy(s.quote('cadence'))); check('plafonds', s.state.model === 5 && s.state.halls === 3 && s.state.cadence === T.CADENCE.max); }
{ const s = fresh({ coins: 1e6 }); run(s, 3); s.buy(s.quote('station', 1)); run(s, 1); s.buy(s.quote('station', 2)); run(s, 8); check('la sortie rejoint la nouvelle machine', s.exit === s.exitTarget()); }
{ const s = fresh(); s.items = []; const it = { model: 0, parts: 1, gold: false }; s.state.stations[1] = 5; check('pièce non posée = non payée', Math.floor(s.itemValue(it)) === 5, s.itemValue(it)); }

// frappe
{ const s = fresh(); const w = s.word; for (const c of w) s.press(c); check('mot terminé', s.state.stats.words === 1 && s.state.typed === 0 && s.word !== w); }
{ const s = fresh(); s.press('9'); check('faute sans pénalité', s.state.typed === 0 && s.state.run > 0); }
{ const s = fresh(); for (let i = 0; i < 130; i++) s.press(null); check('frénésie prête puis unique', s.startFrenzy() && !s.startFrenzy()); run(s, 13); check('frénésie finie', s.frenzy === 0); check('combo retombé', s.combo === 0); }

// dorés et drone
{ const s = fresh(); s.spawn(0); s.items[0].gold = true; const id = s.items[0].id; check('doré une seule fois', s.catchGold(id) && !s.catchGold(id) && s.state.gems === 11); }
{ const s = fresh(); run(s, 51); check('drone arrivé', s.droneLeft > 0); check('drone ouvert une fois', s.openDrone() && !s.openDrone()); }

// coffrets
{ const s = fresh({ gems: 9 }); check('coffret refusé', s.openCrate() === null && s.state.gems === 9); }
{ const s = fresh({ gems: 2e5 }); const seen = [0, 0, 0, 0, 0]; let drought = 0, worst = 0; for (let i = 0; i < 2e4; i++) { const r = s.openCrate().kit.r; seen[r]++; drought = r >= 3 ? 0 : drought + 1; worst = Math.max(worst, drought); }
  check('garantie légendaire', worst < T.CRATE.pity, worst); check('mythique proche de 1,5 %', Math.abs(seen[4] / 2e4 - .015) < .004, seen); check('somme des chances', Math.abs(T.RARITY.reduce((a, r) => a + r.odds, 0) - 1) < 1e-9); }

// retour
for (const [min, off] of [[0, false], [29, false], [30, true], [60, true], [120, true], [480, true]]) {
  const s = fresh({ seen: 1e12 }); const r = s.returnFrom(1e12 + min * 6e4), exp = Math.floor(s.rate * 60 * Math.min(min, 120) * .2);
  check('retour ' + min + ' min', min ? r.base === exp && !!r.triple === off : r === null); check('retour non répété', s.returnFrom(1e12 + min * 6e4) === null); }
{ const s = fresh({ seen: 1e12 }); check('horloge reculée', s.returnFrom(1e12 - 9e6) === null && s.state.seen === 1e12); }
{ const s = fresh({ coins: 0, seen: 1e12, gems: 50 }); const r = s.returnFrom(1e12 + 72e5); check('×3 une fois', s.takeTriple() && !s.takeTriple() && s.state.gems === 0 && s.state.coins === r.base * 3); }

// objectifs et génération
{ const s = fresh(); check('objectif non atteint', !s.claim(0)); for (let i = 0; i < 30; i++) s.press(null); check('objectif une fois', s.claim(0) && !s.claim(0)); T.GOALS.forEach(g => check('mesure ' + g.metric, typeof s.metric(g.metric) === 'number')); }
{ const s = fresh({ run: T.PRESTIGE.need, gems: 33, coins: 5 }); s.state.kits.miel = 2; const g = s.platesReady; check('génération', g > 0 && s.prestige() && s.state.plates === g && s.state.gems === 33 && s.state.kits.miel === 2 && s.state.stations[0] === 1 && s.state.coins === 0 && !s.prestige()); }

// bonus en cours, premier choix, étiquettes
{ const s = fresh({ run: T.PRESTIGE.need * 10, plates: 10, charge: 40 }); s.frenzy = 7.5; const b = s.plateBonusNext, n = s.platesReady; s.prestige(); check('la frénésie passe dans la nouvelle usine', s.frenzy === 7.5 && s.state.charge === 40, [s.frenzy, s.state.charge]); check('bonus annoncé = bonus obtenu', s.plateBonus === b && s.state.plates === 10 + n, b); }
{ const s = fresh({ charge: 100 }); s.startFrenzy(); run(s, 4); const left = s.frenzy, r = T.Session.open(s.serialize()); check('la frénésie survit à la fermeture', left > 7 && r.frenzy === left, [left, r.frenzy]); }
{ const s = fresh(), o = JSON.parse(s.serialize()); delete o.frenzy; check('ancienne sauvegarde sans frénésie', T.Session.open(JSON.stringify(o)).frenzy === 0); o.frenzy = 1e9; check('durée de frénésie bornée', T.Session.open(JSON.stringify(o)).frenzy === T.FRENZY.seconds); }
{ const s = fresh(), all = () => [...T.STATIONS.map((_, i) => s.quote('station', i)), s.quote('model'), s.quote('cadence'), s.quote('halls')].filter(q => q.available).length, a = all(); s.buy(s.quote('station', 0)); check('premier achat : un seul choix, puis rien de déverrouillé en bloc', a === 1 && all() === 0, [a, all()]); }
{ const busy = [[300, 10, 474, 60]], r = T.settle(280, 20, 100, 50, 486, 549, busy), f = T.settle(100, 200, 100, 50, 486, 549, busy); check('étiquette écartée des compteurs au plus près', r[0] === 280 && r[1] === 66 && f[0] === 100 && f[1] === 200, [r, f]); check('étiquette sans place', T.settle(0, 0, 100, 50, 120, 60, []) === null && T.settle(5, 5, 100, 40, 130, 60, [[0, 0, 130, 60]]) === null); }

// partie neuve prête et vide, première vente, premier choix gagnant, arrivées sans arrêt
{ const s = new T.Session(T.Session.fresh(7)); check('partie neuve : rien sur le tapis, jauge vide, aucune recette', s.items.length === 0 && s.halls[0] === 0 && s.state.total === 0 && s.state.active === 0, [s.items.length, s.halls[0], s.state.total]);
  let land = 0, sold = 0; for (let t = 1; t <= 180 * T.HZ; t++) { s.step(); for (const e of s.drain()) { if (e.type === 'part' && !land) land = t / T.HZ; if (e.type === 'sell') sold++; } }
  check('premier boîtier posé entre 1 et 5 s', land > 1 && land < 5, land); check('ventes avant trois minutes sans achat ni frappe', sold > 20, sold);
  const paid = id => { const a = new T.Session(T.Session.fresh(7)); let q; for (let t = 0; t < 180 * T.HZ; t++) { a.step(); if (!q && (q = a.quote('station', id)).available) a.buy(q); else if (!q.available) q = null; } return a.state.total; };
  check('à trois minutes, chaque premier achat rapporte plus que rien', [0, 1].every(i => paid(i) > s.state.total * 1.5), [s.state.total, paid(0), paid(1)]); }
{ const s = fresh({ active: 12, coins: 40 }); check('une partie déjà commencée reprend telle quelle', s.halls[0] === 0.99 && s.state.coins === 40, s.halls[0]); }
for (const [n, cad, halls] of [[1, 0, 1], [3, 4, 1], [8, 14, 3]]) { const s = fresh({ cadence: cad, halls }); for (let i = 0; i < n; i++) s.state.stations[i] = 1; let last = 0, gap = 0, old = 0; for (let t = 1; t <= 1800 * T.HZ; t++) { s.step(); for (const e of s.drain()) { if (e.type === 'spawn') { gap = Math.max(gap, t - last); last = t; } if (e.type === 'sell') old = Math.max(old, e.item.age); } } check('trente minutes sans arrêt des arrivées, ' + n + ' machine(s)', Math.max(gap, 1800 * T.HZ - last) / T.HZ < 5 && old < 45, [gap / T.HZ, old]); }

// sauvegarde
{ const b = box(), st = new T.RevisionStore(b, 'x'); check('aucune partie', st.load(T.Session.open) === null);
  const s = fresh({ coins: 111 }); st.save(s.serialize()); s.state.coins = 222; st.save(s.serialize());
  check('dernière révision', new T.RevisionStore(b, 'x').load(T.Session.open).state.coins === 222);
  b.m['thock.x.b'] = b.m['thock.x.b'].slice(0, -9); const r = new T.RevisionStore(b, 'x'); check('copie de secours', r.load(T.Session.open).state.coins === 111 && r.recovered);
  const other = new T.RevisionStore(b, 'x'); other.load(T.Session.open); other.save(s.serialize()); check('autre onglet jamais écrasé', r.save(s.serialize()) === false); }

// textes
check('nombres', T.coins(1234567) === '1,23 M' && T.coins(100) === '100' && T.coins(12345) === '12\u202f345' && T.coins(200e6) === '200 M' && T.coins(10e6) === '10 M', [T.coins(1234567), T.coins(200e6), T.coins(10e6)]);
check('mots en lettres simples', T.WORDS.every(w => /^[A-Z]+$/.test(w)));
print(ok + ' contrôles réussis, ' + ko + ' échec(s)');
if (ko) quit(1);
