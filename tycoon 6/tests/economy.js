// Port de banc/Banc.cs et d'economie.py : le vrai moteur est joué, les prix en sortent, sept joueurs les jugent.
// Usage : sh tests/run.sh economy | prices
(function (TF) {
  'use strict';
  const HZ = TF.HZ, print = globalThis.print || console.log;
  const copy = o => JSON.parse(JSON.stringify(o));
  const REGLES = { premier: 20, achats3: 8, sec10: 90, secMax: 210, zone2: [3, 25], duree: [1.5, 6], profils: 1.5, absence: 60 };

  function ordre(s) {   // un hall s'ouvre quand le précédent a deux paliers de recul, les crans se glissent entre
    const l = [], Z = 2;
    s.facilities.forEach((f, i) => {
      const fin = 0.02 * i, avant = f.role === 'work' ? 0 : 0.15;
      for (let n = f.openLevel; n < f.levels.length; n++) l.push({ kind: 'level', i, n, r: f.zone * Z + n + fin - avant });
      for (let n = 0; n < 4; n++) l.push({ kind: 'speed', i, n, r: f.zone * Z + 0.55 + n + fin }, { kind: 'fare', i, n, r: f.zone * Z + 0.8 + n + fin });
    });
    for (let z = 1; z < s.zones.length; z++) l.push({ kind: 'zone', i: z, n: z, r: z * Z - 0.02 });
    const last = (s.zones.length - 1) * Z + 3, N = s.parking.levels.length;
    for (let n = 1; n < N; n++) l.push({ kind: 'parking', i: 0, n, r: 0.9 + (last - 0.9) * (n - 1) / (N - 1) });
    return l.sort((a, b) => a.r - b.r);
  }
  function rond(v) {
    if (v < 20) return Math.max(1, Math.floor(v));
    const e = Math.floor(Math.log10(v)), pas = v < 100 ? 5 : 10 ** (e - 1) * (v / 10 ** e >= 5 ? 5 : 1);
    return Math.floor(v / pas) * pas;
  }
  const table = (s, a) => a.kind === 'level' ? s.facilities[a.i].levels.map(l => l.cost) : a.kind === 'speed' ? s.facilities[a.i].speedCosts : a.kind === 'fare' ? s.facilities[a.i].fareCosts :
    a.kind === 'zone' ? s.zones.map(z => z.cost) : s.parking.levels.map(l => l.cost);
  function poser(s, a, prix) {
    if (a.kind === 'level') s.facilities[a.i].levels[a.n].cost = prix; else if (a.kind === 'speed') s.facilities[a.i].speedCosts[a.n] = prix;
    else if (a.kind === 'fare') s.facilities[a.i].fareCosts[a.n] = prix; else if (a.kind === 'zone') s.zones[a.i].cost = prix; else s.parking.levels[a.n].cost = prix;
  }

  // Le barème est calculé et jugé sur une usine déjà en route, aux camions réguliers : le rythme d'une vraie partie ne change aucun prix. « economy » juge le vrai jeu.
  const rodage = (s, secondes) => { s.warmSeconds = secondes; s.trafic = { ouverture: 0, avance: 0, ecart: 0, plein: 1, vide: 1, sejour: [0, 0] }; return s; };
  // Le joueur de référence achète dans l'ordre. Chaque prix est ce qu'il a gagné pendant l'attente voulue.
  function tarifer(base, heures, courbe) {
    const s = copy(base), o = ordre(s), n = o.length, debut = 7, poids = o.map((_, k) => ((k + 1) / n) ** courbe);
    const ampleur = Math.max(1, (heures * 3600 - debut * n) / poids.reduce((a, b) => a + b, 0));
    s.startingCoins = 60; rodage(s, 80);
    const j = new TF.Session(s), t0 = j.tick;
    let dernier = t0;
    o.forEach((a, k) => {
      const attente = debut + ampleur * poids[k], fare = a.kind === 'zone' ? 60 * a.i : a.kind === 'parking' ? 12 * a.n : s.facilities[a.i].fare;
      const avant = table(s, a)[a.n - 1] || 0, plancher = Math.max(avant * 1.18, fare * 3), limite = j.tick + (attente * 6 + 600) * HZ;
      for (;;) {
        const libre = a.kind === 'parking' ? !j.state.parkingAt : a.kind === 'zone' || !j.building(a.i);
        if (libre && (k === 0 || j.tick - dernier >= attente * HZ) && rond(j.coins * (k === 0 ? 0.45 : 0.97)) >= plancher) break;
        if (j.tick > limite) throw new Error(`Économie bloquée : ${JSON.stringify(a)} ${j.coins} pièces, ${j.incomePerMinute}/min`);
        if (s.goals[j.state.goal]) s.goals[j.state.goal].reward = rond(Math.max(10, j.incomePerMinute / 60 * 18));
        j.step();
      }
      poser(s, a, rond(j.coins * (k === 0 ? 0.45 : 0.97)));
      const q = j.quote(a.kind, a.i);
      if (!j.buy(q)) throw new Error('Achat refusé : ' + JSON.stringify([a, q]));
      dernier = j.tick;
    });
    return { depart: s.startingCoins, ateliers: Object.fromEntries(s.facilities.map(f => [f.id, { niveaux: f.levels.map(l => l.cost), vitesse: f.speedCosts, tarif: f.fareCosts }])),
      quai: s.parking.levels.map(l => l.cost), zones: s.zones.map(z => z.cost), objectifs: s.goals.map(g => g.reward) };
  }

  const offres = j => {
    const l = [];
    j.site.facilities.forEach((_, i) => l.push(j.quote('level', i), j.quote('speed', i), j.quote('fare', i)));
    for (let z = 1; z < j.site.zones.length; z++) l.push(j.quote('zone', z));
    l.push(j.quote('parking'));
    return l;
  };
  function gain(j, o) {
    if (o.kind === 'zone' || o.kind === 'parking') return j.incomePerMinute * 0.3;
    const f = j.state.facilities[o.index], a = j.now(o.index), b = j.preview(o.index, f.level + (o.kind === 'level'), f.speed + (o.kind === 'speed'), f.fare + (o.kind === 'fare'));
    const sold = j.salesPerMinute(o.index), full = sold > 0.7 * a.perMinute ? 1 : 0.15;
    return sold * (b.fare - a.fare) + Math.max(0, b.perMinute - a.perMinute) * b.fare * full + (f.level ? 0 : b.fare * Math.min(b.perMinute, 8));
  }
  function choisir(j, profil, alea) {
    const tout = offres(j), o = tout.filter(x => x.available), par = (l, f) => l.slice().sort((a, b) => f(a) - f(b))[0], retour = x => x.cost / Math.max(0.01, gain(j, x));
    if (!o.length) return null;
    switch (profil) {
      case 'rentable': { const m = par(tout.filter(x => x.available || x.poor), retour); return m.available ? m : (m.cost - j.coins) / Math.max(1, j.incomePerMinute) < 1 ? null : par(o, retour); }
      case 'batisseur': return par(o, x => (x.kind === 'zone' ? 0 : x.kind === 'level' ? 1 + x.level * 0.1 : 3) * 1e12 + x.cost);
      case 'obstine': return par(o, x => (x.kind === 'zone' ? 50 : x.kind === 'parking' ? 40 : x.index) * 1e12 + x.cost);
      case 'distrait': return o[Math.floor(alea() * o.length)];
      case 'maladroit': return par(o, x => -retour(x));
      default: return par(o, x => x.cost);
    }
  }
  function partie(site, profil, pas, heures) {
    let j = new TF.Session(site), seed = 7, sec = 0, utc = 1e6;
    const b = { profil, premier: -1, achats: 0, achats3: 0, zones: [0, -1, -1], fin: -1, sec10: 0, sec: 0, secA: 0, revenu10: 0, absence: 0, erreurs: [] };
    const alea = () => (seed = seed * 16807 % 2147483647) / 2147483647, t0 = j.tick;
    let t = 0;
    for (; t < heures * 3600 * HZ; t++) {
      j.step();
      if (t % HZ === 0) {
        sec = offres(j).some(o => o.available) ? 0 : sec + 1;
        if (sec > b.sec) { b.sec = sec; b.secA = +(t / 1800).toFixed(1); }
        if (t < 600 * HZ) b.sec10 = b.sec;
      }
      if (t === 600 * HZ) b.revenu10 = Math.round(j.incomePerMinute);
      if (profil === 'absent' && t && t % (240 * HZ) === 0) {   // quatre minutes de jeu, une heure et demie dehors, vraie sauvegarde
        j.creditAbsence(utc);
        const r = j.incomePerMinute;
        j = new TF.Session(site, copy(j.state));
        utc += 5400;
        const c = j.creditAbsence(utc);
        if (j.creditAbsence(utc) || j.creditAbsence(utc - 9999)) b.erreurs.push('absence créditée deux fois');
        b.absence = Math.max(b.absence, r > 0 ? c / r : 0);
      }
      if (t % (pas * HZ)) continue;
      for (let n = 0; n < 6; n++) {
        const c = choisir(j, profil, alea);
        if (!c) break;
        const avant = j.coins;
        if (j.buy(c)) {
          b.achats++; if (t < 180 * HZ) b.achats3++; if (b.premier < 0) b.premier = t / HZ;
          if (c.kind === 'zone') b.zones[c.index] = +(t / 1800).toFixed(1);
          if (avant - j.coins !== c.cost) b.erreurs.push('prix affiché différent du prix payé');
          if (j.buy(c)) b.erreurs.push('double toucher payé deux fois');
        }
        if (profil === 'distrait' || profil === 'maladroit') break;
      }
      if (offres(j).every(o => o.max)) { b.fin = +(t / 1800).toFixed(1); break; }
    }
    for (let k = 0; k < 300 * HZ; k++) j.step();
    b.revenuFin = Math.round(j.incomePerMinute); b.note = +j.stars.toFixed(2); b.parMin = +j.salesPerMinute(j.gate).toFixed(1); b.stock = j.stock.length;
    b.manques = Object.fromEntries(j.site.facilities.map((f, i) => [f.id, +j.missRate(i).toFixed(2)]).filter(x => x[1] > 0));
    return b;
  }
  const JOUEURS = [['actif', 2], ['rentable', 2], ['batisseur', 3], ['obstine', 3], ['distrait', 40], ['maladroit', 8], ['absent', 3]];

  function juger(B) {
    const d = [], R = REGLES, a = B[0];
    for (const b of B) {
      const n = b.profil, large = ['obstine', 'maladroit', 'absent'].includes(n) ? 1.6 : 1;
      b.erreurs.forEach(e => d.push(`${n} : ${e}`));
      if (b.fin < 0) d.push(`${n} : partie jamais terminée`);
      if (n !== 'distrait' && n !== 'absent' && b.premier > R.premier) d.push(`${n} : premier achat à ${b.premier} s`);
      if (b.sec10 > R.sec10) d.push(`${n} : ${b.sec10} s sans achat possible dans les dix premières minutes`);
      if (b.sec > R.secMax * large) d.push(`${n} : ${b.sec} s sans achat possible vers ${b.secA} min`);
      if (b.absence > R.absence) d.push(`${n} : une absence rapporte ${b.absence} min`);
    }
    if (a.achats3 < R.achats3) d.push(`seulement ${a.achats3} achats en trois minutes`);
    if (a.zones[1] < R.zone2[0] || a.zones[1] > R.zone2[1]) d.push(`deuxième hall à ${a.zones[1]} min`);
    if (a.fin / 60 < R.duree[0] || a.fin / 60 > R.duree[1]) d.push(`progression complète en ${(a.fin / 60).toFixed(1)} h`);
    const f = B.filter(b => b.profil !== 'absent' && b.fin > 0).map(b => b.fin);
    if (Math.max(...f) / Math.min(...f) > R.profils) d.push(`un style va ${(Math.max(...f) / Math.min(...f)).toFixed(1)} fois plus vite qu'un autre`);
    if (a.note < 3.2) d.push(`satisfaction finale ${a.note}`);
    return d;
  }
  const jouer = site => JOUEURS.map(([n, p]) => partie(site, n, p, 9));

  TF.banc = {
    prix() {
      let heures = 3, courbe = 1.1, best = null;
      for (let k = 0; k < 7; k++) {
        const prix = tarifer(TF.site, heures, courbe), B = jouer(rodage(TF.poserPrix(copy(TF.site), prix), 106)), d = juger(B);
        if (!best || d.length < best.d.length) best = { d, prix, B };
        if (!d.length) break;
        if (d.some(x => x.includes('sans achat'))) { courbe = Math.max(0.6, courbe - 0.12); heures *= 0.93; } else if (d.some(x => x.includes('progression'))) heures *= B[0].fin / 60 < 1.5 ? 1.15 : 0.85; else courbe -= 0.08;
      }
      print('// Généré par « sh tests/run.sh prices ». Corriger la source (js/config/site.js ou tests/economy.js), jamais ce fichier.');
      print(`// Défauts restants : ${best.d.length ? best.d.join(' ; ') : 'aucun'}`);
      print(`(globalThis.TF = globalThis.TF || {}).prix = ${JSON.stringify(best.prix)};`);
      print('if (TF.site) TF.poserPrix(TF.site, TF.prix);');
    },
    jouer() { const B = jouer(TF.site); B.forEach(b => print(JSON.stringify(b))); const d = juger(B); print(d.length ? 'DÉFAUTS\n' + d.join('\n') : 'Économie : aucune règle enfreinte'); return !d.length; },
    offres, copy, partie, juger,
  };
})(globalThis.TF);
