// Épreuves du moteur, sans écran. Équivalent de MOBILE_TYCOON_FRAMEWORK/Banc dans le dépôt.
//   sh tests/run.sh rules            tout
//   sh tests/run.sh rules contact    un seul groupe
load('tests/load.js'); load('js/config/prices.js');
const { FactorySession: G, Site, Wallet, RevisionStore } = Usine, Hz = G.Hz;
Usine.applyPrices(Site, Usine.Prices);
const seul = (typeof arguments !== 'undefined' && arguments[0]) || null;
let faits = 0, rates = 0;
const ok = (v, quoi) => { faits++; if (!v) { rates++; print('  ÉCHEC · ' + quoi); } };
const groupe = (nom, f) => { if (seul && seul !== nom) return; const avant = rates, n = faits, t = Date.now(); f(); print((rates === avant ? 'ok     ' : 'RATÉ   ') + nom.padEnd(12) + (faits - n) + ' contrôles, ' + (Date.now() - t) + ' ms'); };
const pas = (g, s) => { for (let i = Math.round(s * Hz); i > 0; i--) g.step(); };
const refuse = f => { try { f(); return false; } catch (e) { return true; } };
const memoire = () => { const m = new Map(); return { getItem: k => m.has(k) ? m.get(k) : null, setItem: (k, v) => m.set(k, String(v)), removeItem: k => m.delete(k), m }; };
const achete = (g, k, i) => g.buy(g.quote(k, i));
// Joue vite : tout ce qui est achetable le devient, dans l'ordre de la chaîne.
const joue = (g, minutes) => {
  for (let s = 0; s < minutes * 60; s++) {
    pas(g, 1);
    achete(g, 'zone', g.state.zones); achete(g, 'parking', 0);
    for (let i = 0; i < g.n; i++) for (const k of ['level', 'speed', 'fare']) achete(g, k, i);
  }
};

// Deux rectangles orientés se touchent-ils ? (axes séparateurs)
const L = 2.1, W = 1.05;
const touche = (a, b) => {
  const dx = b.x - a.x, dz = b.z - a.z;
  if (dx * dx + dz * dz > L * L + W * W) return false;
  for (const [ux, uz] of [[a.dx, a.dz], [-a.dz, a.dx], [b.dx, b.dz], [-b.dz, b.dx]]) {
    const r = p => Math.abs(p.dx * ux + p.dz * uz) * L / 2 + Math.abs(-p.dz * ux + p.dx * uz) * W / 2;
    if (Math.abs(dx * ux + dz * uz) > r(a) + r(b) - .06) return false;
  }
  return true;
};
const contacts = (g, secondes, vus) => {
  for (let i = 0; i < secondes * Hz; i++) {
    g.step();
    if (i % 5) continue;
    const p = g.state.cars.map(c => Object.assign(g.placeCar(c, 1), { c })).sort((a, b) => a.x - b.x);
    for (let j = 0; j < p.length; j++) for (let k = j + 1; k < p.length && p[k].x - p[j].x < 2.6; k++) if (touche(p[j], p[k])) {
      const cle = [p[j].c, p[k].c].map(c => c.phase + '>' + c.goal + (c.phase === 'flow' ? '<' + c.from : '')).sort().join(' / ');
      const v = vus.get(cle) || { n: 0, x: p[j].x.toFixed(1), z: p[j].z.toFixed(1) }; v.n++; vus.set(cle, v);
    }
  }
};

groupe('contact', () => {
  const vus = new Map();
  const g = new G(Site, null, { unlimited: true });
  joue(g, 3); contacts(g, 120, vus);
  contacts(G.complete(Site), 180, vus);
  const debut = new G(Site); contacts(debut, 180, vus);
  // Chaîne partielle : chaque étape de l'histoire a son propre chemin vers le parc.
  for (let n = 2; n <= 9; n++) {
    const h = new G(Site, null, { unlimited: true });
    h.state.zones = 5; h.state.facilities.forEach((f, i) => { f.level = i < n ? 1 + i % 3 : i === h.shop ? 3 : 0; });
    h.state.parkingLevel = 5; pas(h, 60); contacts(h, 60, vus);
  }
  for (const [k, v] of vus) print('   ' + v.n + ' fois  ' + k + '  vers ' + v.x + ', ' + v.z);
  ok(vus.size === 0, vus.size + ' sortes de contact entre voitures');
});

groupe('debit', () => {
  const g = G.complete(Site), avant = g.state.served;
  pas(g, 600);
  ok(g.state.served - avant > 200, 'usine finie : ' + (g.state.served - avant) + ' ventes en dix minutes');
  const h = new G(Site); pas(h, 1800);
  ok(h.state.served > 120, 'usine neuve laissée seule : ' + h.state.served + ' ventes en trente minutes');
  ok(h.state.cars.length < 40, 'pas de voitures accumulées : ' + h.state.cars.length);
});

// Une voiture ou une file en attente n'arrête jamais les autres : quatre tirages de l'usine finie.
groupe('blocages', () => {
  for (const seed of [2463534242, 12345, 987654321, 777]) {
    const g = G.complete(Site), vus = new Map(); let remise = 0, retard = 0, maigres = 0, departs = 0, vente = g.tick, trou = 0, avant = g.state.served;
    g.state.seed = seed;
    g.on(e => { if (e.kind === 'started') { departs++; if (g.active(g.batch) < g.slots(g.batch) && g.waiting(g.batch) >= g.slots(g.batch)) maigres++; } if (e.kind === 'sale') { trou = Math.max(trou, g.tick - vente); vente = g.tick; } });
    for (let i = 0; i < 600 * Hz; i++) {
      g.step();
      const h = g.outs[0]; if (h && h.phase === 'hand' && !h.until) remise++;
      for (const c of g.state.cars) if (c.phase === 'sold') { const n = (vus.get(c.id) || 0) + 1; vus.set(c.id, n); retard = Math.max(retard, n); }
    }
    ok(remise / Hz < 30, `tirage ${seed} : remise des clés arrêtée ${Math.round(remise / Hz)} s en dix minutes`);
    ok(retard < 25 * Hz, `tirage ${seed} : une voiture vendue attend ${Math.round(retard / Hz)} s sur sa place`);
    ok(departs > 15 && maigres === 0, `tirage ${seed} : ${maigres} départs presque vides sur ${departs}`);
    ok(trou < 15 * Hz && g.state.served - avant > 200, `tirage ${seed} : ${g.state.served - avant} ventes, ${Math.round(trou / Hz)} s au plus sans vente`);
  }
});

// À pied, personne ne traverse personne : quatre tirages de l'usine finie, une usine neuve, deux usines en pleine croissance.
groupe('croisements', () => {
  const mesure = (g, secondes, quoi) => {
    const vus = new Map(); let mele = 0; const avant = g.state.served;
    for (let i = 0; i < secondes * Hz; i++) {
      g.step();
      const p = g.state.clients.map(v => [g.placeClient(v, 1), v]).filter(q => q[0]).sort((a, b) => a[0].x - b[0].x); let touche = false;
      for (let j = 0; j < p.length; j++) for (let k = j + 1; k < p.length && p[k][0].x - p[j][0].x < .45; k++) if (Math.hypot(p[k][0].x - p[j][0].x, p[k][0].z - p[j][0].z) < .45) { touche = true; const cle = [p[j][1].phase, p[k][1].phase].sort().join(' / '); vus.set(cle, (vus.get(cle) || 0) + 1); }
      if (touche) mele++;
    }
    ok(mele === 0, `${quoi} : deux clients confondus ${(mele / secondes / Hz * 100).toFixed(1)} % du temps (${[...vus.keys()].join(', ')})`);
    return g.state.served - avant;
  };
  for (const seed of [2463534242, 12345, 987654321, 777]) { const g = G.complete(Site); g.state.seed = seed; const v = mesure(g, 600, 'tirage ' + seed); ok(v > 260, `tirage ${seed} : personne n'est ralenti, ${v} ventes`); }
  mesure(new G(Site), 600, 'usine neuve');
  for (const m of [2, 3]) { const g = new G(Site, null, { unlimited: true }); joue(g, m); mesure(g, 300, 'usine à ' + m + ' min'); }
  // Le car dépose ses clients à travers le trottoir du retour.
  const h = new G(Site, null, { unlimited: true }); joue(h, 2); h.state.wallet.queue = 50; mesure(h, 300, 'car de cinquante');
});

// Mise à jour du 1er janvier 2027 : l'usine neuve est vide, la première tôle et la première vente ne tardent pas.
groupe('ouverture', () => {
  const g = new G(Site); ok(g.tick === 0 && !g.state.cars.length && !g.state.clients.length && g.coins === Site.startingCoins, `partie neuve vide : ${g.state.cars.length} voitures, ${g.state.clients.length} clients, pas ${g.tick}`);
  let tole = 0, client = 0, vente = 0; const ecarts = []; let avant = 0, n = 0;
  for (let i = 1; i <= 180 * Hz; i++) {
    g.step();
    if (!tole && g.state.cars.length) tole = i; if (!client && g.state.clients.length) client = i; if (!vente && g.state.served) vente = i;
    if (g.state.clients.length && g.state.nextClientAt !== n) { if (n) ecarts.push(g.state.nextClientAt - n); n = g.state.nextClientAt; }
  }
  ok(tole > 0 && tole < 5 * Hz && client > 0 && client < 5 * Hz, `première tôle à ${(tole / Hz).toFixed(1)} s, premier client à ${(client / Hz).toFixed(1)} s`);
  ok(vente > 0 && vente < 180 * Hz, `première vente à ${(vente / Hz).toFixed(1)} s sans aucun achat`);
  ok(new Set(ecarts).size > ecarts.length * .8 && Math.max(...ecarts) > Math.min(...ecarts) * 1.5, 'arrivées irrégulières : ' + ecarts.map(e => (e / Hz).toFixed(1)).join(' '));
  // Le même tirage attend 1,4 fois plus quand la file est presque pleine.
  const ecart = plein => { const h = new G(Site); pas(h, 1); h.state.nextClientAt = h.tick + 1; h.state.seed = 99; if (plein) h.queue = new Array(h.queuePlaces - 1).fill(0).map((_, k) => ({ d: k * .8 })); h.arrivals(); h.state.tick++; h.arrivals(); return h.state.nextClientAt - h.tick; };
  const [a, b] = [ecart(false), ecart(true)]; ok(Math.abs(b / a - 1.4) < .02, `écart ${a} pas, ${b} quand c'est presque plein`);
  // Trois minutes avec le premier achat proposé, et sans.
  const gagne = achat => { const h = new G(Site); if (achat) ok(achete(h, ...achat), 'premier achat possible : ' + achat); pas(h, 180); return h.state.earned; };
  const sans = gagne(null), chassis = gagne(['level', 0]), moteurs = gagne(['level', 1]);
  ok(chassis > sans && moteurs > sans, `à 180 s : ${sans} sans achat, ${chassis} avec le Châssis, ${moteurs} avec les Moteurs`);
  // Hors premier achat, rien ne se paie avec un seul client.
  const prix = []; Site.facilities.forEach((f, i) => { if (f.zone === 0) { f.costs.slice(1).forEach((c, k) => { if (i || k) prix.push([f.label + ' ' + (k + 2), c]); }); prix.push([f.label + ' équipe', f.speedCosts[0]], [f.label + ' qualité', f.fareCosts[0]]); if (!f.openLevel) prix.push([f.label, f.costs[0]]); } });
  const h = new G(Site); h.state.facilities[1].level = 1; const un = h.carValue, mini = Math.min(...prix.map(p => p[1])); ok(mini >= 2 * un, `le moins cher coûte ${mini}, un client rapporte ${un}`);
});

// Chaque client rejoint sa propre voiture, portière ouverte ; elle part après lui. Une place d'attente n'est rendue qu'une fois.
groupe('remise', () => {
  for (const [quoi, g, duree] of [['usine neuve', new G(Site), 600], ['usine finie', G.complete(Site), 600]]) {
    let montes = 0, loin = 0, autre = 0, tot = 0, fantome = 0, long = 0, perdue = 0; const la = new Map();
    for (let i = 0; i < duree * Hz; i++) {
      const avant = g.state.clients.map(v => [v, v.phase, g.placeClient(v, 1)]);
      g.step();
      const reste = new Set(g.state.clients.map(v => v.id));
      for (const [v, phase, p] of avant) if (!reste.has(v.id)) {
        if (phase === 'home') { if (Math.hypot(p.x + 38, p.z + 24.2) > 1) loin++; continue; }
        montes++; const c = g.state.cars.find(x => x.id === v.car), q = c && g.placeCar(c, 1);
        if (!c || c.buyer !== v.id) autre++; else if (Math.hypot(p.x - q.x, p.z - q.z) > 1.1) loin++; else if (c.phase !== 'hand') tot++;
      }
      for (const c of g.state.cars) if (c.phase === 'away' && g.clientById(c.buyer)) tot++;
      g.spots.forEach((id, k) => { const v = id && g.clientById(id); if (id && !(v && v.spot === k && (v.phase === 'spot-walk' || v.phase === 'wait'))) fantome++; });
      for (const v of g.state.clients) if ((v.phase === 'spot-walk' || v.phase === 'wait') && g.spots[v.spot] !== v.id) perdue++;
      for (const c of g.state.cars) if (c.phase === 'hand') la.set(c.id, (la.get(c.id) || 0) + 1);
    }
    long = Math.max(...la.values()) / Hz;
    ok(montes > 30 && loin === 0 && autre === 0 && tot === 0, `${quoi} : ${montes} montées, ${loin} disparitions loin d'une voiture, ${autre} dans une autre voiture, ${tot} départs trop tôt`);
    ok(fantome === 0 && perdue === 0, `${quoi} : ${fantome} places fantômes, ${perdue} places prises à quelqu'un`);
    ok(long < 6, `${quoi} : remise la plus longue ${long.toFixed(1)} s`);
  }
});

// Trente minutes à chaque niveau : les arrivées ne s'arrêtent jamais, personne ne reste sans fin, et tout se vide.
groupe('flux', () => {
  const usine = (niveau, seed) => {
    const g = new G(Site, null, { unlimited: true }), s = g.state; if (seed) s.seed = seed;
    if (niveau > 1) { s.zones = Math.min(5, niveau); s.parkingLevel = Math.min(10, niveau * 2); s.facilities.forEach((f, i) => { const p = Site.facilities[i]; if (p.zone < s.zones) { f.level = niveau; f.speed = Math.min(5, niveau); f.fare = Math.min(5, niveau); } }); }
    return g;
  };
  for (const [nom, g] of [['niveau 1', usine(1)], ['niveau 2', usine(2)], ['niveau 3', usine(3)], ['niveau 5', usine(5)], ['maximum', G.complete(Site)], ['maximum, autre tirage', (() => { const g = G.complete(Site); g.state.seed = 424242; return g; })()]]) {
    let sans = 0, pire = 0, vieux = 0, parc = 0, plein = 0; const vus = new Set(), sejours = new Set();
    for (let i = 0; i < 1800 * Hz; i++) {
      g.step(); let neuf = false;
      for (const v of g.state.clients) { if (!vus.has(v.id)) { vus.add(v.id); neuf = true; if (v.stay) sejours.add(v.stay); } vieux = Math.max(vieux, g.tick - v.since); }
      sans = neuf || g.queue.length >= g.queuePlaces ? 0 : sans + 1; pire = Math.max(pire, sans);
      parc = g.freeStall() < 0 ? parc + 1 : 0; plein = Math.max(plein, parc);
    }
    ok(pire < 45 * Hz, `${nom} : ${(pire / Hz).toFixed(0)} s au plus sans arrivée`);
    ok(sejours.size > 20, `${nom} : ${sejours.size} durées de patience différentes`);
    ok(vieux < 240 * Hz, `${nom} : un client reste ${(vieux / Hz).toFixed(0)} s au plus`);
    ok(plein < 120 * Hz, `${nom} : parc plein ${(plein / Hz).toFixed(0)} s au plus`);
    g.state.nextClientAt = 1e12; let t = 0; while (g.state.clients.length && t < 900 * Hz) { g.step(); t++; }
    ok(!g.state.clients.length, `${nom} : tout le monde est sorti en ${(t / Hz).toFixed(0)} s`);
    print('   ' + nom + ' : ' + (pire / Hz).toFixed(0) + ' s sans arrivée, ' + (vieux / Hz).toFixed(0) + ' s au plus sur place, parc plein ' + (plein / Hz).toFixed(0) + ' s, vidé en ' + (t / Hz).toFixed(0) + ' s');
  }
  // Agrandir n'arrête pas les voitures : on agrandit tout, sans cesse, et il se passe toujours quelque chose.
  const g = usine(2); pas(g, 120); let fige = 0, pire = 0;
  for (let i = 0; i < 300 * Hz; i++) {
    const avant = g.state.cars.map(c => c.d + c.a * 7 + c.phase.length).reduce((a, b) => a + b, g.state.cars.length); g.step();
    fige = g.state.cars.map(c => c.d + c.a * 7 + c.phase.length).reduce((a, b) => a + b, g.state.cars.length) === avant ? fige + 1 : 0; pire = Math.max(pire, fige);
    if (i % Hz === 0) { achete(g, 'parking', 0); for (let k = 0; k < g.n; k++) achete(g, 'level', k); }
  }
  ok(pire < 15 * Hz, `pendant les travaux, ${(pire / Hz).toFixed(1)} s au plus sans une voiture en marche`);
});

// Le parc s'ouvre en rangées continues depuis l'entrée, et une place gardée ne bouge jamais.
groupe('parc', () => {
  const g = new G(Site), L = g.layout, niveaux = Site.parking.levels.map(l => l.stalls); let saut = 0, tourne = 0;
  for (let k = 1; k < 40; k++) if (k !== 20) { const a = L.stall(k - 1), b = L.stall(k); if (Math.abs(b[0] - a[0] - Site.parking.stall) > 1e-9 || b[1] !== a[1]) saut++; const d = q => L.toStall(q).dir(L.toStall(q).length)[1]; if (Math.sign(d(k)) !== Math.sign(d(k - 1))) tourne++; }
  ok(saut === 0 && tourne === 0 && L.stall(0)[0] === L.stall(20)[0], `${saut} trous dans les rangées, ${tourne} places tournées autrement`);
  ok(niveaux.every((n, i) => !i || n > niveaux[i - 1]), 'chaque niveau prolonge le précédent : ' + niveaux.join(' '));
});

// Des travaux finis attendent que le bâtiment se vide : jamais 100 % avant l'ouverture, et on dit ce qu'on attend.
groupe('travaux', () => {
  const g = new G(Site, null, { unlimited: true }), dits = new Set(); pas(g, 75); let plein = 0, muet = 0, tot = 0, parc = 0; const ouverts = new Set(); g.on(e => { if (e.kind === 'opened') ouverts.add(e.index); });
  for (let s = 0; s < 360 * Hz; s++) {
    g.step();
    if (g.state.parkingAt && g.parkingProgress > .99) parc++;
    for (let i = 0; i < g.n; i++) if (g.building(i)) {
      const mot = g.waitingFor(i), fini = g.tick >= g.state.facilities[i].finishAt;
      if (g.buildProgress(i) > .99) plein++;
      if (fini && !mot) muet++; if (!fini && mot) tot++; if (mot) dits.add(mot);
    } else if (g.waitingFor(i)) tot++;
    if (s % Hz === 0) { achete(g, 'zone', g.state.zones); achete(g, 'parking', 0); for (let i = 0; i < g.n; i++) achete(g, 'level', i); }
  }
  ok(plein === 0 && parc === 0, `jauge pleine avant l'ouverture : ${plein} pas, parc ${parc}`);
  ok(muet === 0 && tot === 0, `attente sans explication : ${muet} pas, expliquée trop tôt : ${tot}`);
  ok(dits.has('Derniers clients') && (dits.has('Dernière voiture') || dits.has('Voie occupée')), 'raisons vues : ' + [...dits].join(', '));
  ok(ouverts.size === g.n + 1 && g.state.facilities.every((f, i) => f.level === Site.facilities[i].slots.length), 'chaque niveau redevient achetable jusqu’au dernier');
  const h = G.complete(Site), f = h.state.facilities[h.batch]; f.level = 4; achete(h, 'level', h.batch); let mot = ''; for (let i = 0; i < 120 * Hz && f.finishAt; i++) { h.step(); mot = h.waitingFor(h.batch) || mot; }
  ok(f.level === 5 && mot === 'Fin du tour', 'la piste finit son tour : ' + mot);
});

// Un premier achat n'en rend pas d'un coup une dizaine d'autres possibles.
groupe('premiers', () => {
  const g = new G(Site), choix = () => { let n = 0; for (let i = 0; i < g.n; i++) for (const k of ['level', 'speed', 'fare']) if (g.quote(k, i).available) n++; return n + g.quote('zone', 1).available + g.quote('parking', 0).available; };
  const avant = choix(); achete(g, 'level', 0); const apres = choix();
  ok(avant <= 8 && apres <= 5 && apres > 0, `${avant} achats possibles au départ, ${apres} après le premier`);
});

groupe('achats', () => {
  const g = new G(Site); g.state.coins = 1000;
  const q = g.quote('level', 0), avant = g.coins;
  ok(g.buy(q) && !g.buy(q), 'un double appui ne paie qu’une fois');
  ok(g.coins === avant - q.cost, 'le prix payé est le prix affiché');
  ok(g.state.facilities[0].level === 1, 'le niveau change à la fin des travaux');
  pas(g, 40); ok(g.state.facilities[0].level === 2, 'les travaux finissent');
  ok(!g.quote('level', 2).available && g.quote('level', 2).reason === 'Terrain à acheter', 'terrain requis');
  ok(!g.quote('zone', 2).available, 'les terrains se suivent');
  g.state.coins = 0; ok(g.quote('speed', 0).reason === 'Solde insuffisant', 'solde insuffisant');
  const vieux = g.quote('speed', 0); g.state.coins = 1e6;
  ok(!g.buy(vieux), 'un devis refusé reste refusé');
  // Toute l'usine peut être achetée, jusqu'au bout.
  const h = new G(Site, null, { unlimited: true }); joue(h, 6);
  ok(h.state.zones === 5 && h.state.parkingLevel === 10, 'terrains et parc complets');
  h.state.facilities.forEach((f, i) => { ok(h.quote('level', i).max && h.quote('speed', i).max && h.quote('fare', i).max, f.id + ' au maximum'); });
  // Chaque axe améliore le chiffre qu'il annonce.
  for (let i = 0; i < h.n; i++) {
    const p = Site.facilities[i];
    for (let l = 1; l < p.slots.length; l++) ok(h.preview(i, l + 1, 1, 1).perMinute > h.preview(i, l, 1, 1).perMinute && h.preview(i, l + 1, 1, 1).fare > h.preview(i, l, 1, 1).fare, p.id + ' niveau ' + l);
    for (let l = 1; l <= p.speedCosts.length; l++) ok(h.preview(i, 3, l + 1, 1).perMinute > h.preview(i, 3, l, 1).perMinute, p.id + ' équipe ' + l);
    for (let l = 1; l <= p.fareCosts.length; l++) ok(h.preview(i, 1, 1, l + 1).fare > h.preview(i, 1, 1, l).fare, p.id + ' qualité ' + l);
  }
});

groupe('reprise', () => {
  const g = new G(Site, null, { unlimited: true });
  for (const m of [0, .5, 1, 2, 4, 6]) {
    joue(g, m); pas(g, 7.3);
    const texte = g.serialize(), a = new G(Site, JSON.parse(texte), { unlimited: true }), b = new G(Site, JSON.parse(texte), { unlimited: true });
    pas(a, 90); pas(b, 90); pas(g, 90);
    ok(a.serialize() === b.serialize(), 'deux reprises identiques à ' + m);
    ok(a.serialize() === g.serialize(), 'la reprise suit la partie d’origine à ' + m);
  }
  const s = JSON.parse(g.serialize());
  for (const [casse, quoi] of [[x => x.coins = -1, 'solde négatif'], [x => x.schema = 2, 'autre version'], [x => x.facilities.pop(), 'bâtiment absent'], [x => x.zones = 9, 'terrain inconnu'], [x => x.wallet.gems = 1.5, 'joyaux'], [x => { const c = x.cars.filter(c => c.phase === 'stock'); c[1].slot = c[0].slot; }, 'place double']]) {
    const x = JSON.parse(JSON.stringify(s)); casse(x); ok(refuse(() => new G(Site, x)), 'sauvegarde refusée · ' + quoi);
  }
});

// Une partie enregistrée avant la mise à jour du 30 décembre 2026 s'ouvre et continue.
groupe('ancienne', () => {
  const texte = read('tests/partie-du-30-decembre.json'), avant = JSON.parse(texte), g = new G(Site, JSON.parse(texte));
  ok(g.state.coins === avant.coins && g.state.tick === avant.tick && g.state.cars.length === avant.cars.length, 'même partie');
  ok(g.state.facilities.every((f, i) => f.level === avant.facilities[i].level && f.speed === avant.facilities[i].speed && f.fare === avant.facilities[i].fare), 'mêmes niveaux');
  pas(g, 300);
  ok(g.state.served > avant.served + 20, 'elle continue : ' + (g.state.served - avant.served) + ' ventes en cinq minutes');
  // Celle du 31 décembre a cinq clients en route vers leur voiture et un bonus en cours.
  const t = read('tests/partie-du-31-decembre.json'), a = JSON.parse(t), h = new G(Site, JSON.parse(t), { unlimited: true });
  ok(h.state.coins === a.coins && h.state.clients.length === a.clients.length && h.boostLeft === a.boostThrough - a.tick, 'même partie du 31, bonus compris');
  pas(h, 300); ok(h.state.served > a.served + 100, 'elle continue : ' + (h.state.served - a.served) + ' ventes en cinq minutes');
  // Celle du 1er janvier, d'avant la montée à pied : un client attend déjà sa voiture, qui arrive.
  const u = read('tests/partie-du-1er-janvier.json'), b = JSON.parse(u), k = new G(Site, JSON.parse(u), { unlimited: true }), ici = (g, c) => JSON.stringify(g.placeCar(c, 1));
  ok(k.state.coins === b.coins && k.state.cars.length === b.cars.length && k.state.clients.length === b.clients.length, 'même partie du 1er janvier');
  const gares = k.state.cars.filter(c => c.phase === 'stock').map(c => [c, c.slot, ici(k, c)]); pas(k, 1);
  ok(gares.length > 3 && gares.every(([c, s, p]) => c.phase !== 'stock' || c.slot === s && ici(k, c) === p), gares.length + ' voitures gardées à leur place');
  pas(k, 300); ok(k.state.served > b.served + 100 && b.clients.every(v => !k.clientById(v.id)), 'elle continue : ' + (k.state.served - b.served) + ' ventes, et chaque client d’avant est reparti');
});

groupe('sauvegarde', () => {
  const disque = memoire(), ouvre = t => new G(Site, JSON.parse(t)), neuf = () => new RevisionStore('jeu', disque);
  let r = neuf(); ok(r.load(ouvre) === null, 'aucune partie au départ');
  ok(refuse(() => neuf().save('{}')), 'écrire avant de lire est interdit');
  const g = new G(Site); r.save(g.serialize()); g.state.coins = 777; r.save(g.serialize()); g.state.coins = 888; r.save(g.serialize());
  ok(neuf().load(ouvre).coins === 888, 'la révision la plus récente gagne');
  const k = r.slot(r.active), brut = disque.getItem(k); disque.setItem(k, brut.slice(0, brut.length >> 1));
  r = neuf(); ok(r.load(ouvre).coins === 777 && r.recovered, 'écriture coupée : la précédente revient');
  disque.setItem(r.slot(0), 'x'); disque.setItem(r.slot(1), 'y');
  ok(refuse(() => neuf().load(ouvre)), 'deux fichiers illisibles : on prévient, on n’efface pas');
  ok(disque.getItem(r.slot(0)) === 'x', 'fichiers conservés');
  r.clear(); ok(neuf().load(ouvre) === null, 'réinitialisation');
});

groupe('absence', () => {
  const base = new G(Site); pas(base, 600);
  const t0 = 1800000000, rev = base.ordinaryIncome;
  base.markTime(t0);
  const retour = min => { const g = new G(Site, JSON.parse(base.serialize())), avant = g.coins, c = g.creditAbsence(t0 + min * 60); return { g, c, gain: g.coins - avant }; };
  ok(retour(0).c === 0, '0 min : rien');
  for (const m of [29, 30, 120]) { const r = retour(m), v = Math.floor(rev / 60 * m * 60 * .2); ok(Math.abs(r.c - v) <= 1 && r.gain === r.c, m + ' min : ' + r.c + ' attendu ' + v); }
  ok(retour(29).g.state.wallet.baseCash === 0 && retour(30).g.state.wallet.baseCash > 0, 'écran de retour dès 30 min');
  ok(retour(480).c === retour(120).c, 'plafond de deux heures');
  const { g } = retour(-60); ok(g.coins === base.coins && g.state.lastUtc === t0, 'horloge reculée : aucun gain');
  const r = retour(120).g, w = r.state.wallet, b = w.baseCash, avant = r.coins, ticket = w.ticket; w.gems = 100;
  ok(w.triplePrice === 50, '×3 à 50 joyaux après deux heures : ' + w.triplePrice);
  ok(!Usine.transact(r, (x, c) => x.collect(ticket + 1, 2, c), () => true), 'ticket périmé refusé');
  ok(!Usine.transact(r, (x, c) => x.collect(ticket, 3, c), () => false) && r.coins === avant && r.state.wallet.gems === 100, 'écriture échouée : rien ne change');
  ok(Usine.transact(r, (x, c) => x.collect(ticket, 3, c), () => true) && r.coins === avant + 2 * b && r.state.wallet.gems === 50, '×3 ajoute deux fois la base');
  ok(!Usine.transact(r, (x, c) => x.collect(ticket, 2, c), () => true), 'une seule collecte');
});

groupe('joyaux', () => {
  const w = new Wallet(), jour = 20000, t = jour * 86400;
  ok(w.gems === 10 && !w.giftReady, 'dix joyaux au départ');
  for (let i = 0; i < 299; i++) w.playedSecond(t + i); ok(!w.giftReady && w.giftLeft === 1, 'pas avant 300 s');
  w.playedSecond(t + 299); ok(w.giftReady && w.claimGift() && w.gems === 15 && !w.claimGift(), 'un cadeau par jour');
  for (let i = 0; i < 400; i++) w.playedSecond(t - 86400 + i); ok(!w.giftReady, 'horloge reculée');
  for (let i = 0; i < 300; i++) w.playedSecond(t + 86400 + i); ok(w.giftReady, 'le lendemain');
  ok(w.exchange(0, 50, 100) === null && w.gems === 15, 'échange trop cher');
  w.gems = 70; ok(w.exchange(1, 50, 100) === 1600 && w.gems === 0, '30 min de revenu contre 70');
});

groupe('offres', () => {
  const w = new Wallet();
  for (let i = 0; i < 24; i++) w.mapSecond(60, true, true);
  ok(w.offer === 'prime' && w.offerCash === 90, 'première prime à 24 s');
  ok(w.redeem('prime', w.shownAt + 1, 0) === null && w.redeem('prime', w.shownAt, 10) === 100 && !w.offer, 'une prime ne se prend qu’une fois');
  for (let i = 24; i < 180; i++) w.mapSecond(60, true, true); ok(w.offer === 'coach', 'car à 180 s : ' + w.offer);
  for (let i = 0; i < 75; i++) w.mapSecond(60, true, true); ok(!w.offer, 'l’offre s’en va seule');
  const q = new Wallet(); q.quiet = true; for (let i = 0; i < 900; i++) q.mapSecond(60, true, true); ok(!q.offer, 'offres masquées');
  const g = new G(Site); pas(g, 200); g.state.wallet.queue = 50; const avant = g.state.ticket; let car = 0;
  const vus = new Set(); for (let i = 0; i < 900 * Hz; i++) { g.step(); for (const v of g.state.clients) if (v.coach) vus.add(v.id); }
  ok(vus.size === 50 && g.coachAvailable, 'cinquante clients descendent, le car repart : ' + vus.size);
});

groupe('boost', () => {
  const g = new G(Site); g.state.coins = 1000;
  const q = g.quoteBoost(); ok(q.price === 350, '35 % du solde'); ok(g.buyBoost(q) && !g.buyBoost(q) && g.coins === 650, 'un seul achat');
  pas(g, 1800); ok(g.boostLeft === 0, 'trente minutes');
  g.state.coins = 100; ok(!g.canBoost(g.quoteBoost()), 'minimum 150');
  // Recommencer l'usine garde ce qui reste du bonus acheté ; la mise en place n'en consomme pas.
  const h = new G(Site); h.state.coins = 1000; h.buyBoost(h.quoteBoost()); pas(h, 300); h.state.wallet.gems = 21;
  const reste = h.boostLeft, r = G.restart(Site, h);
  ok(reste === 1500 * Hz && r.boostLeft === reste && r.state.wallet.gems === 21 && r.coins === Site.startingCoins && r.state.served === 0, `recommencer : ${r.boostLeft / Hz} s de bonus sur ${reste / Hz}`);
  pas(r, 1500); ok(r.boostLeft === 0 && G.restart(Site, r).boostLeft === 0, 'il finit à l’heure, et rien n’apparaît sans bonus');
});

groupe('millesime', () => {
  const g = new G(Site, null, { unlimited: true });
  ok(!g.startSeason(), 'pas avant la fin');
  joue(g, 6); g.state.wallet.gems = 33;
  g.buyBoost(g.quoteBoost()); pas(g, 300); const reste = g.boostLeft, dits = []; g.on(e => dits.push(e.kind));
  const w = g.state.served;
  ok(g.canStartSeason && g.startSeason(), 'nouveau millésime');
  ok(reste === 1500 * Hz && g.boostLeft === reste, `bonus gardé : ${g.boostLeft / Hz} s sur ${reste / Hz}`);
  ok(dits.join() === 'season', 'la mise en place est silencieuse : ' + dits.join());
  ok(g.state.season === 1 && g.state.zones === 1 && g.state.wallet.gems === 33 && g.state.served === w, 'joyaux et historique gardés');
  ok(g.income(100) === 150, '+50 % de revenu'); ok(g.quote('zone', 1).cost > Site.zones[1].cost, 'prix relevés');
  pas(g, 300); new G(Site, JSON.parse(g.serialize())); ok(!G.complete(Site).startSeason(), 'jamais depuis la démonstration');
});

print(rates ? `\n${rates} échec(s) sur ${faits} contrôles.` : `\n${faits} contrôles réussis.`);
if (rates) quit(1);
