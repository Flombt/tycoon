// Équilibrage : port de banc/Banc.cs et usine/economie.py. Le vrai moteur joue, les prix se posent au rythme voulu,
// puis plusieurs façons de jouer jugent le résultat. Usage : sh tests/run.sh economy | prices
load('tests/load.js');
const Site = Usine.Site, G = Usine.FactorySession, Hz = G.Hz;
const REGLES = { premier: 20, achats3: 8, sec10: 90, sec: 210, zone2: [3, 25], duree: [1.5, 6], ecart: 1.5, note: [3.2, 5] };

function ordre() {
  const l = [], Zone = 2;
  Site.facilities.forEach((f, i) => {
    const fin = .02 * i, pas = 1;
    for (let n = f.openLevel; n < 5; n++) l.push({ kind: 'level', i, n, rang: f.zone * Zone + n + fin - (i === 0 ? .15 : 0) });
    for (let n = 0; n < 4; n++) { l.push({ kind: 'speed', i, n, rang: f.zone * Zone + .55 + n * pas + fin }); l.push({ kind: 'fare', i, n, rang: f.zone * Zone + .8 + n * pas + fin }); }
  });
  for (let z = 1; z < Site.zones.length; z++) l.push({ kind: 'zone', i: z, n: z, rang: z * Zone - .02 });
  const dernier = (Site.zones.length - 1) * Zone + 3, m = Site.parking.levels.length;
  for (let n = 1; n < m; n++) l.push({ kind: 'parking', i: 0, n, rang: .9 + (dernier - .9) * (n - 1) / (m - 1) });
  return l.sort((a, b) => a.rang - b.rang);
}
function rond(v) {
  if (v < 20) return Math.max(1, Math.floor(v));
  const d = Math.pow(10, Math.floor(Math.log10(v))), pas = v < 100 ? 5 : d / 10 * (v / d >= 5 ? 5 : 1);
  return Math.floor(v / pas + 1e-9) * pas;
}
const liste = a => { const f = Site.facilities[a.i]; return a.kind === 'level' ? f.costs : a.kind === 'speed' ? f.speedCosts : a.kind === 'fare' ? f.fareCosts : null; };
function poser(a, p) { if (a.kind === 'zone') Site.zones[a.i].cost = p; else if (a.kind === 'parking') Site.parking.levels[a.n].cost = p; else liste(a)[a.n] = p; }
function precedent(a) { return a.kind === 'zone' ? Site.zones[a.i - 1].cost : a.kind === 'parking' ? Site.parking.levels[a.n - 1].cost : a.n > 0 ? liste(a)[a.n - 1] : 0; }

function tarifer(heures, courbe) {
  Site.facilities.forEach(f => { f.costs = [0, 0, 0, 0, 0]; f.speedCosts = [0, 0, 0, 0]; f.fareCosts = [0, 0, 0, 0]; });
  Site.goals.forEach(g => { g.reward = 0; });
  Site.startingCoins = 60;
  const o = ordre(), n = o.length, Debut = 7, poids = o.map((_, k) => Math.pow((k + 1) / n, courbe));
  const ampleur = Math.max(1, (heures * 3600 - Debut * n) / poids.reduce((a, b) => a + b));
  const g = new G(Site, null), debut = g.tick;
  let dernier = debut;
  o.forEach((a, k) => {
    const attente = Debut + ampleur * poids[k], tarif = a.kind === 'zone' ? 60 * a.i : a.kind === 'parking' ? 12 * a.n : Site.facilities[a.i].fare;
    const plancher = Math.max(precedent(a) * 1.18, tarif * 3), limite = g.tick + (attente * 6 + 600) * Hz, part = k === 0 ? .45 : .97;
    for (;;) {
      const libre = a.kind === 'zone' || (a.kind === 'parking' ? !g.state.parkingAt : !g.building(a.i));
      if (libre && (k === 0 || g.tick - dernier >= attente * Hz) && rond(g.coins * part) >= plancher) break;
      if (g.tick > limite) throw new Error(`Économie bloquée : ${a.kind} ${a.i} cran ${a.n}, ${g.coins} pièces`);
      if (g.state.goal < Site.goals.length) Site.goals[g.state.goal].reward = rond(Math.max(10, g.incomePerMinute / 60 * 18));
      g.step();
    }
    const prix = rond(g.coins * part);
    poser(a, prix);
    if (a.kind === 'zone') Site.zones[a.i].needOpen = Math.min(Site.zones[a.i].needOpen, g.openCount);
    if (!g.buy(g.quote(a.kind, a.i))) throw new Error(`Achat refusé : ${a.kind} ${a.i} cran ${a.n} : ${g.quote(a.kind, a.i).reason}`);
    dernier = g.tick;
  });
  // Les objectifs que cette partie n'a pas atteints reçoivent la prime du revenu final.
  Site.goals.forEach((x, k) => { if (k >= g.state.goal) x.reward = rond(g.incomePerMinute / 60 * 18 * (1 + .25 * (k - g.state.goal))); });
  return {
    start: Site.startingCoins, zones: Site.zones.map(z => z.cost), parking: Site.parking.levels.map(l => l.cost), goals: Site.goals.map(x => x.reward),
    facilities: Object.fromEntries(Site.facilities.map(f => [f.id, { levels: f.costs, speed: f.speedCosts, fare: f.fareCosts }]))
  };
}

// ------------------------------------------------------------------ façons de jouer
function offres(g) {
  const l = [];
  for (let i = 0; i < g.n; i++) for (const k of ['level', 'speed', 'fare']) l.push(g.quote(k, i));
  if (g.state.zones < Site.zones.length) l.push(g.quote('zone', g.state.zones));
  l.push(g.quote('parking', 0));
  return l.filter(q => !q.max);
}
const PROFILS = {
  // le moins cher d'abord, toutes les deux secondes
  actif: { pause: 2, choix: l => l.sort((a, b) => a.cost - b.cost)[0] },
  // agrandit d'abord la station la plus lente
  stratege: { pause: 2, choix: (l, g) => { const b = g.bottleneck; return l.find(q => q.index === b && q.kind === 'level') || l.find(q => q.index === b && q.kind === 'speed') || l.sort((x, y) => x.cost - y.cost)[0]; } },
  // tarif avant tout
  avide: { pause: 2, choix: l => l.sort((a, b) => (b.kind === 'fare') - (a.kind === 'fare') || a.cost - b.cost)[0] },
  // regarde son usine toutes les 45 secondes et achète tout ce qu'il peut
  distrait: { pause: 45, tout: true, choix: l => l.sort((a, b) => a.cost - b.cost)[0] },
  // au hasard
  maladroit: { pause: 3, choix: (l, g, r) => l[Math.floor(r() * l.length)] }
};
function jouer(nom, heures) {
  const p = PROFILS[nom], g = new G(Site, null), debut = g.tick, b = { profil: nom, premier: -1, achats3: 0, zones: [0], sec10: 0, sec: 0, secA: 0, fin: -1 };
  let seed = 7, dernierPossible = g.tick, n = 0;
  const r = () => (seed = (seed * 48271) % 2147483647) / 2147483647;
  const min = () => (g.tick - debut) / 60 / Hz;
  while (min() < heures * 60) {
    g.step();
    if (args[1] === 'detail' && nom === 'actif' && (g.tick - debut) % (600 * Hz) === 0) {
      print(Math.round(min()), 'min  ventes', g.state.served, 'perdus', g.state.lost, 'demande', g.clientsPerMinute.toFixed(1), 'goulot', Site.facilities[g.bottleneck].id, g.now(g.bottleneck).perMinute, 'stock', g.stock, 'note', (g.state.rating * 5).toFixed(1), 'revenu', Math.round(g.incomePerMinute), 'objectif', g.state.goal);
    }
    if (g.tick % 15 === 0) {
      const l = offres(g);
      if (!l.length) { b.fin = min(); break; }
      if (l.some(q => q.available)) dernierPossible = g.tick;
      const sec = (g.tick - dernierPossible) / Hz;
      if (min() < 10) b.sec10 = Math.max(b.sec10, sec);
      if (sec > b.sec) { b.sec = sec; b.secA = Math.round(min()); }
    }
    if (g.tick % (p.pause * Hz)) continue;
    for (let k = 0; k < (p.tout ? 20 : 1); k++) {
      const l = offres(g).filter(q => q.available);
      if (!l.length) break;
      const q = p.choix(l, g, r);
      if (!g.buy(q)) throw new Error('achat proposé puis refusé');
      n++;
      if (b.premier < 0) b.premier = min() * 60;
      if (min() <= 3) b.achats3++;
      if (q.kind === 'zone') b.zones.push(+min().toFixed(1));
    }
    if (n && min() >= 10 && !b.revenu10) b.revenu10 = Math.round(g.incomePerMinute);
  }
  for (let i = 0; i < 300 * Hz; i++) g.step();
  b.achats = n; b.revenuFin = Math.round(g.incomePerMinute); b.note = +(g.state.rating * 5).toFixed(2); b.ventes = g.state.served; b.perdus = g.state.lost;
  b.sec = Math.round(b.sec); b.sec10 = Math.round(b.sec10); b.premier = Math.round(b.premier); b.fin = Math.round(b.fin);
  return b;
}
function juger(bilans) {
  const R = REGLES, d = [], a = bilans.find(b => b.profil === 'actif');
  for (const b of bilans) {
    if (b.fin < 0) d.push(`${b.profil} : la partie ne se termine pas`);
    if (b.profil !== 'distrait' && b.premier > R.premier) d.push(`${b.profil} : premier achat à ${b.premier} s`);
    if (b.sec10 > R.sec10 * (b.profil === 'maladroit' ? 1.6 : 1)) d.push(`${b.profil} : ${b.sec10} s sans achat possible dans les dix premières minutes`);
    if (b.sec > R.sec) d.push(`${b.profil} : ${b.sec} s sans achat possible vers ${b.secA} min`);
  }
  if (a.achats3 < R.achats3) d.push(`seulement ${a.achats3} achats en trois minutes`);
  if (a.zones[1] < R.zone2[0] || a.zones[1] > R.zone2[1]) d.push(`deuxième zone à ${a.zones[1]} min`);
  if (a.fin / 60 < R.duree[0] || a.fin / 60 > R.duree[1]) d.push(`progression complète en ${(a.fin / 60).toFixed(1)} h`);
  const fins = bilans.map(b => b.fin).filter(x => x > 0);
  if (Math.max(...fins) / Math.min(...fins) > R.ecart) d.push(`un style de jeu va ${(Math.max(...fins) / Math.min(...fins)).toFixed(1)} fois plus vite qu'un autre`);
  if (a.note < R.note[0] || a.note > R.note[1]) d.push(`satisfaction finale de ${a.note} étoiles`);
  return d;
}

const args = typeof arguments === 'undefined' ? [] : Array.from(arguments), quoi = args[0] || 'juger';
if (quoi === 'tarifer') {
  const p = tarifer(+(args[1] || 2.6), +(args[2] || 1.1));
  print("// Barème calculé par tests/economy.js : ne pas modifier à la main.\nvar Usine = Usine || {};\nUsine.Prices = " + JSON.stringify(p, null, 1).replace(/\n\s+(-?\d)/g, ' $1').replace(/(\d)\n\s*\]/g, '$1 ]') + ";\nUsine.applyPrices(Usine.Site, Usine.Prices);");
} else {
  load('js/config/prices.js');
  const bilans = Object.keys(PROFILS).map(n => jouer(n, 9));
  bilans.forEach(b => print(JSON.stringify(b)));
  const d = juger(bilans);
  print(d.length ? 'DÉFAUTS\n- ' + d.join('\n- ') : 'Économie validée : toutes les règles du dépôt sont respectées.');
}
