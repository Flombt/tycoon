// Le vrai moteur est joué en entier par plusieurs profils. Bornes reprises de usine/economie.py.
const S = O.SITE, HZ = O.HZ;
const PROFILES = {
  actif: { every: 1, hand: 25, how: 'cheap' },
  passif: { every: 5, hand: 0, how: 'cheap' },
  distrait: { every: 45, hand: 0, how: 'cheap' },
  hasard: { every: 3, hand: 5, how: 'random' },
  gourmand: { every: 2, hand: 10, how: 'dear' },
};
function play(name, hours) {
  const p = PROFILES[name], game = new O.Session(S), r = { name, first: 0, buys3: 0, dry10: 0, dry: 0, dryAt: 0, zones: [], lines: [], inc10: 0, end: 0, log: [] };
  let last = 0, dice = 7, buys = 0;
  const rnd = () => (dice = dice * 16807 % 2147483647) / 2147483647, t0 = game.state.tick;
  for (let sec = 1; sec < hours * 3600; sec++) {
    for (let k = 0; k < HZ; k++) game.step();
    game.events.length = 0;
    // la main : rattrape ce qui va brûler
    if (p.hand && sec % Math.round(60 / p.hand) === 0) {
      const it = game.state.belt.find(b => b.k && (b.f >= 0 || !game.state.lines[b.t].level)) ; if (it) game.salvage(it.id);
    }
    if (sec % p.every === 0) for (let n = 0; n < 6; n++) {
      const can = game.best;
      if (!can.length) break;
      // la ligne et le module neufs passent d'abord, comme pour un vrai joueur
      can.sort((a, b) => a.cost - b.cost);
      const fresh = can.find(q => q.kind === 'zone' || q.kind === 'level' && q.level === 0);
      const q = fresh || (p.how === 'random' ? can[Math.floor(rnd() * can.length)] : p.how === 'dear' ? can[can.length - 1] : can[0]);
      if (!game.buy(q)) throw new Error('achat refusé');
      buys++; if (!r.first) r.first = sec;
      if (sec <= 180) r.buys3++;
      const dry = sec - last; last = sec;
      if (sec <= 600) r.dry10 = Math.max(r.dry10, dry); if (dry > r.dry) { r.dry = dry; r.dryAt = Math.round(sec / 60); }
      if (q.kind === 'zone') r.zones.push(+(sec / 60).toFixed(1));
      if (q.kind === 'level' && q.level === 0) r.lines.push(+(sec / 60).toFixed(1));
    }
    if (sec === 600) r.inc10 = game.incomePerMinute;
    if (sec % 900 === 0) r.log.push(game.incomePerMinute);
    const s = game.state;
    if (game.quote('zone').reason === 'max' && s.lines.every(l => l.level === 5 && l.speed === 10 && l.fare === 10) && s.fac.dock.level === 10
      && s.fac.scanner.level === 5 && s.fac.scanner.speed === 10 && s.fac.pad.level === 5 && s.fac.pad.fare === 10 && s.fac.burner.level === 5) { r.end = sec / 60; break; }
  }
  for (let k = 0; k < 240 * HZ; k++) game.step();
  r.buys = buys; r.incEnd = game.incomePerMinute; r.clean = Math.round(game.clean * 100); r.sorted = game.state.sorted; r.burnt = game.state.burnt;
  r.use = game.state.lines.map((l, i) => Math.round(100 * game.per(l.sold) / game.lineRate(i))); r.lost = game.state.lines.map(l => +game.per(l.lost).toFixed(1));
  r.scan = Math.round(game.scanRate()); r.finds = game.findCount;
  return r;
}
let bad = 0;
const fail = m => { bad++; print('  ✗ ' + m); }, ends = [];
for (const n in PROFILES) {
  const r = play(n, 9);
  print(`${n} : fin ${(r.end / 60).toFixed(2)} h, ${r.buys} achats, 1er à ${r.first} s, ${r.buys3} en 3 min, attente max ${r.dry10} s puis ${r.dry} s (min ${r.dryAt}), revenu ${r.inc10} → ${r.incEnd}`);
  print(`   modules ${r.zones} min, lignes ${r.lines} min, occupation ${r.use} %, perdus ${r.lost}, propre ${r.clean} %, triés ${r.sorted}, brûlés ${r.burnt}, trouvailles ${r.finds}`);
  print(`   revenu/min par quart d'heure : ${r.log.slice(0, 20)}`);
  if (!r.end) fail(n + ' ne termine pas'); else ends.push(r.end);
  const slow = n === 'distrait' ? 1.6 : 1;
  if (n !== 'distrait' && r.first > 20) fail(`${n} : premier achat à ${r.first} s`);
  if (r.dry10 > 90 * slow) fail(`${n} : ${r.dry10} s sans achat au début`);
  if (r.dry > (n === 'actif' || n === 'hasard' || n === 'gourmand' ? 210 : 260)) fail(`${n} : ${r.dry} s sans achat`);
  if (n === 'actif') {
    if (r.buys3 < 8) fail('moins de 8 achats en 3 min');
    if (r.zones[0] < 3 || r.zones[0] > 25) fail('deuxième module à ' + r.zones[0] + ' min');
    if (r.end < 90 || r.end > 360) fail('durée ' + r.end + ' min');
    if (r.incEnd > r.inc10 * 80) fail('revenus ×' + Math.round(r.incEnd / r.inc10));
    r.use.forEach((u, i) => { if (u < 22 || u > 97) fail(`${S.lines[i].name} occupée à ${u} %`); });
  }
}
// 1,5 dans le dépôt ; ici un profil ne touche jamais aux débris, le geste du joueur a le droit de compter un peu plus
if (Math.max(...ends) / Math.min(...ends) > 1.8) fail('écart entre profils ×' + (Math.max(...ends) / Math.min(...ends)).toFixed(2));
print(bad ? `\n${bad} défaut(s)` : '\nÉquilibre validé'); if (bad) quit(1);
