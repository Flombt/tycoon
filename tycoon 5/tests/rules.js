// Règles du jeu, sans navigateur. Les cas viennent des fiches BUGS-ET-CORRECTIONS du dépôt.
const S = O.SITE, HZ = O.HZ, W = O.Wallet;
let ok = 0, bad = 0;
const test = (name, value) => { if (value) ok++; else { bad++; print('  ✗ ' + name); } };
const copy = v => JSON.parse(JSON.stringify(v));
const run = (g, sec, each) => { for (let i = 0; i < sec * HZ; i++) { g.step(); if (each) each(g); } g.events.length = 0; return g; };
const rich = (n = 1e9) => { const g = new O.Session(S); g.state.coins = n; return g; };
const grow = (g, n, seed = 5) => { for (let k = 0; k < n; k++) { const b = g.best; if (!b.length) break; g.buy(b[(seed = seed * 16807 % 2147483647) % b.length]); run(g, 14); } return g; };

print('Tracés');
{
  const p = new O.Plan(S), a = p.in, b = p.out;
  let far = 0, near = 99;
  p.line.forEach((l, i) => {
    const m = a.at(l.s, {}), r = b.at(l.u, {});
    test(`${S.lines[i].name} à mi-chemin des deux tapis`, Math.abs(Math.hypot(m.x - l.x, m.z - l.z) - 3.5) < .02 && Math.abs(Math.hypot(r.x - l.x, r.z - l.z) - 3.5) < .02);
    test(`${S.lines[i].name} avant l'incinérateur`, l.s < p.inEnd[S.lines[i].zone] - 2 && l.u < p.outEnd[S.lines[i].zone] && (!S.lines[i].zone || l.s > p.inEnd[S.lines[i].zone - 1]));
  });
  for (let s = 0; s < a.length; s += .25) { const m = a.at(s, {}); for (let u = 0; u < b.length; u += .25) { const r = b.at(u, {}); near = Math.min(near, Math.hypot(m.x - r.x, m.z - r.z)); } }
  test('les deux tapis ne se croisent jamais', near > 5);
}

print('Premier écran');
{
  const g = new O.Session(S), s = g.state;
  test('départ sans gain caché', s.coins === S.startingCoins && s.earned === 0 && s.sorted === 0 && s.goal === 0);
  test('le solde de départ paie une première amélioration', s.coins >= g.quote('speed', 0).cost);
  test('une usine déjà en marche', s.belt.length >= 4);
  test('un premier achat en moins de 20 s', (() => { for (let i = 0; i < 20; i++) { if (g.best.length) return true; run(g, 1); } })());
}

print('Débits, écarts, conservation');
for (const [name, g] of [['neuve', new O.Session(S)], ['moyenne', grow(rich(), 60)], ['maximale', O.Session.complete(S)]]) {
  const C = S.belt, s = g.state;
  let gap = 9, gapOut = 9, jump = 0, made = 0, in0 = s.id;
  const inside = () => s.belt.length + s.lines.reduce((n, l) => n + l.hop.length + l.slots.filter(x => x).length, 0);
  const before = inside(); let sorted = s.sorted, burnt = s.burnt, lostFind = 0;
  for (let i = 0; i < 240 * HZ; i++) {
    g.step();
    for (let k = 1; k < s.belt.length; k++) gap = Math.min(gap, s.belt[k - 1].s - s.belt[k].s);
    for (let k = 1; k < s.out.length; k++) gapOut = Math.min(gapOut, s.out[k].u - s.out[k - 1].u);
    for (const b of s.belt) jump = Math.max(jump, b.s - b.o);
    for (const e of g.events) if (e.type === 'missed') lostFind++;
    g.events.length = 0;
  }
  test(`${name} : objets jamais superposés (${gap.toFixed(2)} / ${gapOut.toFixed(2)})`, gap > C.gap - 1e-6 && gapOut > C.outGap - 1e-6);
  test(`${name} : aucun saut`, jump <= C.speed / HZ + 1e-9);
  test(`${name} : aucun objet perdu ni créé`, before + (s.id - in0) === inside() + s.sorted - sorted + s.burnt - burnt + lostFind);
  test(`${name} : la chaîne tourne`, s.sorted - sorted > 10);
}

print('Chaque amélioration a un effet mesuré');
{
  const g = rich();
  const more = (f, a, b) => f(a) < f(b);
  for (let l = 1; l < 10; l++) test('quai ' + (l + 1), more(x => g.dockRate(x), l, l + 1));
  for (let l = 1; l < 5; l++) test('envol ' + (l + 1), more(x => g.padRate(x), l, l + 1));
  S.lines.forEach((L, i) => {
    for (let l = 1; l < 5; l++) test(`${L.name} niveau ${l + 1}`, g.fare(i, l + 1, 1) > g.fare(i, l, 1) && g.lineRate(i, l + 1, 1) >= g.lineRate(i, l, 1));
    for (let n = 1; n < 10; n++) test(`${L.name} pas ${n + 1}`, g.fare(i, 1, n + 1) > g.fare(i, 1, n) && g.lineRate(i, 1, n + 1) > g.lineRate(i, 1, n));
  });
  const full = O.Session.complete(S);
  // le débit réel, barge par barge, sur quatre tirages
  const seeds = [20250305, 7, 424242, 99991], port = (level, seed) => {
    const x = O.Session.complete(S), s = x.state; s.seed = seed; s.fac.dock.level = level;
    s.bays = Array.from({ length: S.dock.bays[level - 1] }, (_, i) => ({ st: 0, until: s.tick + 20 + 50 * i, left: 0, next: 0 })); run(x, 60);
    const n = s.bays.map(() => 0), still = s.bays.map(() => 0), last = s.bays.map(b => b.left); let wait = 0;
    run(x, 600, () => s.bays.forEach((b, i) => { if (b.left < last[i]) { n[i]++; still[i] = 0; } else if (b.st === 1 && b.left) wait = Math.max(wait, ++still[i]); else still[i] = 0; last[i] = b.left; }));
    return { all: n.reduce((a, b) => a + b), least: Math.min(...n) / Math.max(...n), wait: wait / HZ };
  };
  const real = S.dock.load.map((_, k) => seeds.map(q => port(k + 1, q)));
  for (let l = 1; l < 10; l++) test('quai ' + (l + 1) + ' décharge vraiment plus', real[l].reduce((a, r) => a + r.all, 0) > real[l - 1].reduce((a, r) => a + r.all, 0));
  seeds.forEach((q, k) => { const r = real[9][k]; test(`au maximum, aucune barge n’est oubliée, tirage ${q} (${r.wait.toFixed(1)} s)`, r.wait < 12 && r.least > .5); });
  test('au maximum, le portique suit le quai', full.scanRate() > full.dockRate());
  test('au maximum, l’envol suit le portique', full.padRate() > full.scanRate());
  test('au maximum, presque rien ne brûle', (() => { const b = full.state.burnt, n = full.state.sorted; run(full, 300); return (full.state.burnt - b) / (full.state.sorted - n) < .04; })());
}

print('Le débit affiché est le débit livré, à 3 % près');
{
  const near = (name, shown, given) => test(`${name} : ${shown.toFixed(1)} affichés, ${given.toFixed(1)} livrés`, Math.abs(given / shown - 1) <= .03);
  // quai : objets réellement posés sur le tapis, station complète derrière, quatre tirages d’un quart d’heure
  for (let l = 1; l <= 10; l++) {
    let n = 0, x;
    for (const q of [20250305, 7, 424242, 99991]) {
      x = O.Session.complete(S); const s = x.state; s.seed = q; s.fac.dock.level = l; s.belt = []; s.bays = Array.from({ length: S.dock.bays[l - 1] }, (_, i) => ({ st: 0, until: s.tick + 20 + 50 * i, left: 0, next: 0 }));
      run(x, 60); const id = s.id; run(x, 900); n += s.id - id;
    }
    near('quai ' + l, x.dockRate(l), n / 60);
  }
  const count = (x, sec, type, before) => { let n = 0; const s = x.state; for (let i = 0; i < sec * HZ; i++) { before(s); x.step(); for (const e of x.events) if (e.type === type) n++; x.events.length = 0; } return n; };
  // portique : tapis toujours plein devant lui
  for (let l = 1; l <= 5; l++) for (let v = 1; v <= 10; v++) {
    const x = O.Session.complete(S), F = x.state.fac.scanner; F.level = l; F.speed = v; const feed = s => s.bays.forEach(b => { b.st = 1; b.left = 99; });
    count(x, 60, 'scan', feed); near(`portique ${l}, cadence ${v}`, x.scanRate(), count(x, 300, 'scan', feed) / 5);
  }
  // lignes : trémie toujours pleine, sortie libre
  for (let l = 1; l <= 5; l++) for (let v = 1; v <= 10; v++) {
    const x = O.Session.complete(S), made = S.lines.map(() => 0); x.state.lines.forEach(L => Object.assign(L, { level: l, speed: v, hop: [], slots: Array(S.slots[l - 1]).fill(null) }));
    for (let i = 0; i < 1860 * HZ; i++) {
      const s = x.state; s.belt = []; s.out = []; s.lines.forEach(L => { while (L.hop.length < S.hopper[l - 1]) L.hop.push({ id: s.id++, v: 0, at: 0 }); });
      x.step(); if (i >= 60 * HZ) for (const e of x.events) if (e.type === 'made') made[e.t]++; x.events.length = 0;
    }
    S.lines.forEach((L, i) => near(`${L.name} ${l}, cadence ${v}`, x.lineRate(i), made[i] / 30));
  }
  // envol : file toujours pleine devant les fusées ; chacune emporte sa part
  for (let l = 1; l <= 5; l++) {
    const x = O.Session.complete(S), s = x.state, end = x.plan.out.length; s.fac.pad.level = l; s.out = []; s.pads = Array.from({ length: S.pad.pads[l - 1] }, () => ({ st: 0, until: 0, n: 0, cash: 0, last: 0, next: 0, cargo: [] }));
    const took = s.pads.map(() => 0); let was = s.pads.map(() => 0);
    for (let i = 0; i < 960 * HZ; i++) {
      s.belt = []; s.lines.forEach(L => { L.hop = []; L.slots.fill(null); }); if (!s.out.length || end - s.out[s.out.length - 1].u >= S.belt.outGap) s.out.push({ id: s.id++, t: 0, c: 1, u: end, o: end, b: s.tick });
      x.step(); x.events.length = 0; s.pads.forEach((p, k) => { if (i >= 60 * HZ && p.n > was[k]) took[k]++; was[k] = p.n; });
    }
    near('envol ' + l, x.padRate(l), took.reduce((a, b) => a + b) / 15); test(`envol ${l} : chaque fusée sert (${took})`, Math.min(...took) > Math.max(...took) * .85);
  }
}

print('Achats');
{
  const g = rich(100), q = g.quote('level', 1);
  test('un devis se paie une fois', g.buy(q) && !g.buy(q) && g.state.coins === 100 - q.cost);
  test('solde insuffisant', g.quote('level', 2).reason && !g.buy(g.quote('zone')) && g.state.coins === 100 - q.cost);
  test('ligne d’un module fermé', rich().quote('level', 3).reason === 'zone');
  const h = rich(), u = h.quote('level', 0); h.buy(u);
  test('travaux en cours', h.quote('level', 0).reason === 'works');
  run(h, 4); test('travaux terminés', h.state.lines[0].level === 2 && h.state.lines[0].slots.length === 2);
  const b = h.quoteBoost(); test('gains ×2', h.buyBoost(b) && !h.buyBoost(b) && h.income(10) === 20);
}

{
  const h = rich(); h.buy(h.quote('level', 0)); test('travaux : trois secondes annoncées', h.worksLeft(0) === 3 && h.quote('level', 0).reason === 'works');
  run(h, 2); test('travaux : encore une seconde, toujours fermé', h.worksLeft(0) === 1 && h.state.lines[0].level === 1);
  run(h, 1); test('travaux finis : le niveau suivant s’achète', h.worksLeft(0) === 0 && h.state.lines[0].level === 2 && !h.quote('level', 0).reason);
  // un premier achat ne doit pas en ouvrir une dizaine d'un coup
  const f = new O.Session(S), wide = []; f.buy(f.quote('speed', 0)); for (let i = 0; i < 30; i++) { wide.push(f.best.length); run(f, 1); }
  test(`premier achat : ${Math.max(...wide)} achats possibles au plus dans les 30 s`, Math.max(...wide) <= 4);
}

print('Départ des capsules');
{
  const g = new O.Session(S), s = g.state, P = s.pads[0];
  Object.assign(P, { st: 0, n: 4, cash: 16, last: s.tick, next: 0, cargo: [[0, 1], [0, 1], [0, 1], [0, 1]] }); s.out = [];
  s.lines[0].slots = [null]; s.lines[0].hop = []; s.belt = []; const at = s.tick;
  let left = 0; for (let i = 0; i < 300 && !left; i++) { g.step(); if (P.st === 1) left = s.tick - at; }
  test(`partielle : part après l’attente (${left})`, left === S.pad.quiet);
  P.st = 0; P.n = 5; P.cash = 20; P.last = s.tick; P.cargo = [1, 2, 3, 4, 5].map(() => [0, 1]);
  for (let i = 0; i < 15; i++) g.step();
  test('pleine : part tout de suite', P.st === 1);
}

print('Tri à la main');
{
  const g = new O.Session(S), s = g.state;
  const it = s.belt.find(b => b.k), raw = s.belt.find(b => !b.k), coins = s.coins;
  if (raw) test('pas avant le portique', !g.salvage(raw.id));
  const got = g.salvage(it.id);
  test('paie le gain de la ligne', got && s.coins === coins + got.cash && !g.salvage(it.id));
  s.findAt = 0; let f = null; for (let i = 0; i < 60 * HZ && !f; i++) { g.step(); f = s.belt.find(b => b.f >= 0 && b.k); }
  const gems = s.wallet.gems, r = f && g.salvage(f.id);
  test('une trouvaille entre au carnet', r && r.first && g.findCount === 1 && s.wallet.gems === gems + 2);
}

print('Épave');
{
  let g = grow(rich(), 12); const s0 = g.state;
  test('sur invitation seulement', !g.callWreck());
  s0.wallet.offer = true; test('une seule à la fois', g.callWreck() && !g.callWreck());
  let n = 0, seen = new Set();
  for (let i = 0; i < 600 * HZ && g.state.wreck; i++) {
    g.step(); g.events.length = 0;
    for (const b of g.state.belt) if (b.w && !seen.has(b.id)) { seen.add(b.id); n++; }
    if (i === 900) g = new O.Session(S, copy(g.state));        // coupée en plein déchargement
  }
  test(`50 objets, même après une reprise (${n})`, n === 50 && !g.state.wreck);
}

print('Sauvegarde');
{
  // partie enregistrée le 30/12/2026, avant la mise à jour des barges
  const old = { getItem: k => k === 'x.a' ? readFile('tests/partie-avant.txt') : null, setItem: () => { } }, was = new O.Store(old, 'x').load(s => new O.Session(S, s));
  test('une partie d’avant la mise à jour s’ouvre et continue', was && was.state.coins === 2450568 && was.state.zones === 4 && run(was, 600).state.sorted > 1282);
  // partie du 31/12/2026, ancien tapis et anciens prix : quai niveau 9, travaux, gains ×2 et fusées en cours
  const last = { getItem: k => k === 'x.a' ? readFile('tests/partie-avant-2.txt') : null, setItem: () => { } }, then = new O.Store(last, 'x').load(s => new O.Session(S, s)), t = then && then.state;
  test('une partie du 31/12 s’ouvre telle quelle', t && t.coins === 6485050 && t.zones === 3 && t.sorted === 1101 && then.boostLeft === 1799 && then.worksLeft(2) === 11);
  run(then, 12); test('ses travaux se terminent, rien n’est perdu', t.lines[2].finish === 0 && then.boostLeft === 1787 && t.coins >= 6485050);
  run(then, 600); const n0 = t.id; run(then, 900); test(`elle suit les nouveaux débits (${((t.id - n0) / 15).toFixed(1)} par min)`, t.sorted > 1500 && (t.id - n0) / 15 > 100);
  const g = grow(rich(), 45), h = new O.Session(S, copy(g.state));
  run(g, 200); run(h, 200);
  test('la partie reprise suit exactement la même route', JSON.stringify(g.state) === JSON.stringify(h.state));
  const mem = {}, disk = { getItem: k => mem[k] === undefined ? null : mem[k], setItem: (k, v) => { mem[k] = v; } }, open = s => new O.Session(S, s);
  let st = new O.Store(disk, 't'); st.load(open); st.save(g.state); const kept = g.state.coins; g.state.coins = kept + 7; st.save(g.state);
  test('dernière révision', new O.Store(disk, 't').load(open).state.coins === kept + 7);
  mem['t.b'] = mem['t.b'].slice(0, 400);
  const back = new O.Store(disk, 't').load(open), back2 = new O.Store(disk, 't'); back2.load(open);
  test('fichier coupé : révision précédente', back.state.coins === kept && back2.recovered);
  mem['t.a'] = 'x'; const none = new O.Store(disk, 't'); test('deux fichiers illisibles : signalé, conservé', !none.load(open) && none.lost && mem['t.a'] === 'x');
  const full = { getItem: () => null, setItem: () => { throw new Error('plein'); } };
  test('disque plein : échec annoncé', !new O.Store(full, 't').save(g.state));
  for (const [what, spoil] of [['pièces négatives', s => { s.coins = -1; }], ['niveau 9', s => { s.lines[0].level = 9; }], ['tapis en désordre', s => { s.belt.reverse(); }], ['ligne sans module', s => { s.zones = 1; s.lines[6].level = 1; }], ['graine nulle', s => { s.seed = 0; }]]) {
    const s = copy(g.state); spoil(s); let refused = false; try { new O.Session(S, s); } catch (e) { refused = true; } test('refuse : ' + what, refused);
  }
}

print('Absence, cadeau, échanges');
{
  const T0 = 1800000000;
  const after = min => { const g = grow(rich(), 8); g.state.coins = 0; run(g, 130); g.state.utc = T0; const c = g.state.coins, got = g.absence(T0 + min * 60); return { g, got, ok: g.state.coins === c + got }; };
  const m = [0, 29, 30, 60, 120, 480].map(after);
  test('rien sans absence', m[0].got === 0); test('crédité une fois', m.every(x => x.ok) && m[3].g.absence(T0 + 3600) === 0);
  test('offre à partir de 30 min', !m[1].g.state.wallet.base && m[2].g.state.wallet.base > 0);
  test('borné à deux heures', Math.abs(m[5].got - m[4].got) <= 1 && m[4].got > m[3].got);
  test('horloge reculée', after(-90).got === 0);
  const g = m[4].g, w = g.state.wallet, c = g.state.coins, base = w.base; w.gems = 200;
  test('×3 : une seule fois, prix exact', W.triple(w) === 50 && g.collect(w.ticket, 3) && g.state.coins === c + 2 * base && w.gems === 150 && !g.collect(w.ticket, 3));
  const k = W.create(); for (let i = 0; i < 299; i++) W.second(k, T0); test('cadeau pas avant 5 min', !W.gift(k)); W.second(k, T0);
  test('un cadeau par jour', W.gift(k) && !W.gift(k) && k.gems === 15); for (let i = 0; i < 400; i++) W.second(k, T0 - 90000); test('pas de cadeau en reculant l’horloge', !W.giftReady(k));
  const x = rich(0); x.state.wallet.gems = 24; test('échange refusé sans perte', !x.exchange(0, 50) && x.state.wallet.gems === 24); x.state.wallet.gems = 25; test('échange exact', x.exchange(0, 50) && x.state.coins === 500 && !x.state.wallet.gems);
}

print('Nouvelle orbite et longue durée');
{
  const g = rich(1e12); test('pas avant la fin', !g.leave()); grow(g, 400, 3); test('tout s’achète', !g.best.length && g.canLeave);
  const offer = g.quoteBoost(); g.buyBoost(offer); run(g, 600); const left = g.boostLeft;
  const finds = g.state.finds = g.state.finds.map(() => 1), gems = g.state.wallet.gems, goal = g.state.goal;
  test('repart en gardant trouvailles, joyaux et objectifs', g.leave() && g.state.season === 1 && g.state.zones === 1 && g.state.finds.every(n => n === 1) && g.state.wallet.gems === gems && g.state.goal === goal && g.state.coins === S.startingCoins);
  test(`les gains ×2 en cours suivent, ${left} s puis ${g.boostLeft} s`, left === 1200 && g.boostLeft === left && g.income(100) === 348); g.state.boost = 0;
  test('gains relevés', g.income(100) === 174); new O.Session(S, copy(g.state));
  let stuck = 0;
  for (let k = 0; k < 24; k++) {        // vingt-quatre usines différentes, une heure chacune
    const h = grow(rich(), 6 + k * 5, 11 + k * 97); h.state.wallet.offer = true; h.callWreck();
    for (let m = 0; m < 60; m++) { const n = h.state.sorted; run(h, 60); if (h.state.sorted === n) stuck++; }
  }
  test('24 heures simulées sans blocage', stuck === 0);
}
print(`\n${ok} contrôles réussis, ${bad} échec(s)`); if (bad) quit(1);
