// Épreuves du moteur, sans image. Chacune cherche une panne précise déjà rencontrée dans le dépôt d'origine.
(function (TF) {
  'use strict';
  const { HZ, PHASE: P, VAN: V, wallet } = TF, print = globalThis.print || console.log, copy = o => JSON.parse(JSON.stringify(o));
  const memoire = () => { const m = new Map(); return { getItem: k => m.has(k) ? m.get(k) : null, setItem: (k, v) => m.set(k, String(v)), removeItem: k => m.delete(k), m }; };
  const run = (j, s) => { for (let k = Math.round(s * HZ); k > 0; k--) j.step(); return j; };
  const riche = () => { const j = new TF.Session(TF.site); j.unlimited = true; return j; };
  const ECRANS = [[486, 864, 263.5], [390, 844, 257], [360, 640, 195]];        // largeur, hauteur, haut de la fiche la plus grande
  const doit = (ok, quoi) => { if (!ok) throw new Error(quoi); };

  // Un camion entier entre les compteurs et la barre du bas, à la vue de départ.
  const dansLaVue = (C, p, w, H) => {
    const b = C.base(w, H);
    for (const a of [-2.5, 2.5]) for (const c of [-1, 1]) for (const h of [0, 2.6]) {
      const dx = p.x + p.dx * a - p.dz * c - C.depart[0], dz = p.z + p.dz * a + p.dx * c - C.depart[1], x = w / 2 + (dx * C.AXES.r[0] + dz * C.AXES.r[2]) * b, y = H / 2 - (dx * C.AXES.u[0] + h * C.AXES.u[1] + dz * C.AXES.u[2]) * b;
      if (x < 0 || x > w || y < C.HAUT || y > H - C.BAS) return false;
    }
    return true;
  };

  // Achète tout au fil de l'eau et surveille chaque image : ni saut, ni pièce perdue, ni superposition, ni blocage.
  function surveiller(j, secondes, acheter) {
    const avant = new Map(), bouge = new Map(), vans = new Map();
    let saut = 0, ou = '', tapis = 9, camions = 99, etapes = 0;
    for (let t = 0; t < secondes * HZ; t++) {
      if (acheter && t % (3 * HZ) === 0) { const o = TF.banc.offres(j).filter(x => x.available); if (o.length) j.buy(o[(t / 90 * 7) % o.length | 0]); }
      j.step(); etapes++;
      const now = j.state.zones - 1;
      for (const it of j.state.items) {
        const w = j.where(it), a = avant.get(it.id), cle = it.phase + ':' + it.at;
        doit(Number.isFinite(w.x + w.y + w.z), 'position absurde');
        if (a) {
          const d = Math.hypot(w.x - a.x, w.z - a.z, (w.y - a.y) * 0.5);
          if (d > saut) { saut = d; ou = `${a.cle} → ${cle}`; }
        }
        avant.set(it.id, { x: w.x, y: w.y, z: w.z, cle });
        const b = bouge.get(it.id);
        if (!b || b.cle !== cle) bouge.set(it.id, { cle, t }); else if (it.phase !== P.STOCK && t - b.t > 90 * HZ) doit(false, `pièce bloquée en ${cle}`);
      }
      if (t % 5 === 0) {
        const l = j.belt.filter(i => i.epoch === now).map(i => i.along).sort((a, b) => a - b);
        for (let k = 1; k < l.length; k++) tapis = Math.min(tapis, l[k] - l[k - 1]);
        const c = j.state.vans.map(v => ({ v, p: j.vanPose(v) }));
        for (let a = 0; a < c.length; a++) for (let b = a + 1; b < c.length; b++) camions = Math.min(camions, Math.hypot(c[a].p.x - c[b].p.x, c[a].p.z - c[b].p.z));
      }
      for (const v of j.state.vans) { const p = j.vanPose(v), a = vans.get(v.id); if (a) doit(Math.hypot(p.x - a.x, p.z - a.z) < 0.6, 'camion téléporté en phase ' + v.phase); vans.set(v.id, p); }
    }
    doit(saut < 0.75, `saut de ${saut.toFixed(2)} m (${ou})`);
    doit(tapis > 1.0, `deux pièces à ${tapis.toFixed(2)} m sur le tapis`);
    doit(camions > 2.9, `deux camions à ${camions.toFixed(2)} m`);
    return `saut max ${saut.toFixed(2)} m, tapis ≥ ${tapis.toFixed(2)} m, camions ≥ ${camions.toFixed(2)} m`;
  }

  const epreuves = {
    'tout acheter, image par image': () => { const j = riche(), r = surveiller(j, 620, true); doit(TF.banc.offres(j).every(o => o.max), 'achats incomplets'); return r; },
    'usine terminée, trois minutes': () => surveiller(TF.Session.complete(TF.site), 180, false),
    'reprise identique à tout instant': () => {
      const j = riche();
      for (let k = 0; k < 24; k++) {
        const o = TF.banc.offres(j).filter(x => x.available); if (o.length) j.buy(o[k * 5 % o.length]);
        run(j, 7.37);
        const b = new TF.Session(TF.site, copy(j.state), { unlimited: true });
        run(b, 20); const a = new TF.Session(TF.site, copy(j.state), { unlimited: true }); run(a, 20);
        run(j, 20);
        doit(JSON.stringify(a.state) === JSON.stringify(b.state) && JSON.stringify(j.state) === JSON.stringify(b.state), 'reprise différente au tour ' + k);
      }
    },
    'sauvegarde coupée ou abîmée': () => {
      const m = memoire(), s = new TF.RevisionStore(m, 'x'), j = new TF.Session(TF.site), ouvrir = d => new TF.Session(TF.site, d);
      s.save(j.state); run(j, 5); const tick = j.tick; s.save(j.state); run(j, 5); s.save(j.state);
      const k = [...m.m.keys()].find(k => TF.RevisionStore.decode(m.m.get(k)).revision === 3);
      m.setItem(k, m.getItem(k).slice(0, -40));
      const r = new TF.RevisionStore(m, 'x'), p = r.load(ouvrir);
      doit(p && p.tick === tick && r.recovered, 'révision précédente perdue');
      for (const c of [...m.m.keys()]) m.setItem(c, 'abîmé');
      const z = new TF.RevisionStore(m, 'x'); doit(!z.load(ouvrir) && z.recovered && [...m.m.keys()].some(c => c.endsWith('.illisible')), 'fichier illisible non mis de côté');
    },
    'sauvegarde trafiquée refusée': () => {
      const j = run(riche(), 30);
      const faux = [s => { s.coins = -5; }, s => { s.coins = 1.5; }, s => { s.zones = 9; }, s => { s.facilities[0].level = 12; }, s => { s.items[0].phase = 44; }, s => { s.items.push(s.items[0]); }, s => { s.schema = 2; }, s => { s.wallet.gems = -1; }];
      faux.forEach((f, k) => { const s = copy(j.state); f(s); let ok = false; try { new TF.Session(TF.site, s); } catch (e) { ok = true; } doit(ok, 'falsification acceptée ' + k); });
    },
    'absences 0 à 480 minutes': () => {
      const l = [];
      for (const min of [0, 29, 30, 60, 90, 120, 480]) {
        const j = run(new TF.Session(TF.site), 90), avant = j.coins; j.creditAbsence(1e6);
        const c = j.creditAbsence(1e6 + min * 60), w = j.state.wallet, attendu = Math.floor(j.incomePerMinute * Math.min(120, min) * 0.2);
        doit(Math.abs(c - attendu) <= 1 && j.coins === avant + c, `absence ${min} : ${c}`);
        doit((w.baseCash > 0) === (min >= 30), `fiche de retour à ${min} min`);
        if (w.baseCash) { const t = w.ticket, q = j.coins; doit(wallet.collect(j.state, t, 2) && j.coins === q + c && !wallet.collect(j.state, t, 2), 'retour doublé deux fois'); }
        doit(!j.creditAbsence(1e6 + min * 60) && !j.creditAbsence(5), 'crédit rejoué'); l.push(`${min} min → ${c}`);
      }
      return l.join(', ');
    },
    'joyaux, cadeau, offres, prime': () => {
      const j = run(new TF.Session(TF.site), 90), w = j.state.wallet, utc = 86400 * 20000 + 50;
      doit(w.gems === 10 && !wallet.exchange(j.state, 0, 30), 'échange sans joyaux');
      for (let k = 0; k < 299; k++) wallet.playedSecond(w, utc + k);
      doit(!wallet.giftReady(w), 'cadeau trop tôt'); wallet.playedSecond(w, utc + 300);
      doit(wallet.claimGift(w) && !wallet.claimGift(w) && w.gems === 15, 'cadeau');
      w.gems = 25; const c = j.coins; doit(wallet.exchange(j.state, 0, 30) && j.coins === c + 300 && w.gems === 0, 'échange');
      for (let k = 0; k < 24; k++) wallet.mapSecond(w, 40, true);
      doit(w.offer === 'prime', 'prime absente'); const t = w.shownAt, p = w.offerCash, d = j.coins;
      doit(wallet.redeem(j.state, 'prime', t) && !wallet.redeem(j.state, 'prime', t) && j.coins === d + p, 'prime versée deux fois');
      let n = 0; while (w.offer !== 'group' && n++ < 400) wallet.mapSecond(w, 40, true);
      doit(wallet.redeem(j.state, 'group', w.shownAt) && w.queue === 50, 'commande du festival');
      let vu = 0, livres = 0, double = true; j.on((k, x) => { if (k === 'sale' && x.van.kind) { livres++; double = double && x.coins % 2 === 0; } });
      for (let k = 0; k < 900 * HZ; k++) { j.step(); if (j.state.vans.some(v => v.kind)) vu++; else if (vu) break; }
      doit(vu && j.groupFree, 'camion du festival jamais reparti'); doit(livres === 50 && double, `commande du festival : ${livres} cuvettes payées double sur 50`); doit(vu <= 480 * HZ, `camion du festival resté ${(vu / HZ).toFixed(0)} s`);
      const g = j.quoteBoost(); j.state.coins = g.price; const g2 = j.quoteBoost(); doit(!j.buyBoost(g) && j.buyBoost(g2) && !j.buyBoost(g2) && j.boostLeft === 1800 * HZ, 'gains doublés');
      return `festival : ${livres} cuvettes en ${(vu / HZ).toFixed(0)} s`;
    },
    'nouvelle saison': () => {
      const j = TF.Session.complete(TF.site); j.showcase = false; j.unlimited = false; j.state.wallet.gems = 77; j.state.boostThrough = j.tick + 900 * HZ; let bruit = 0; j.on(k => { if (k !== 'season') bruit++; });
      doit(j.startSeason() && j.state.season === 1 && j.state.wallet.gems === 77 && j.state.zones === 1 && j.coins === TF.site.startingCoins, 'saison');
      doit(j.income(100) === 150 && !j.startSeason(), 'bonus de saison');
      doit(j.boostLeft === 900 * HZ, `gains doublés : ${(j.boostLeft / HZ).toFixed(0)} s gardées sur 900`); doit(!j.state.items.length && !j.state.vans.length && !bruit, `réouverture : ${j.state.items.length} pièces, ${bruit} bruits`);
      const n = TF.Session.recommencer(j); doit(n.boostLeft === 900 * HZ && n.state.wallet.gems === 77 && !n.state.season && n.coins === TF.site.startingCoins, 'nouveau départ'); run(j, 60); new TF.Session(TF.site, copy(j.state));
    },
    'une partie reliée deux fois ne s’entend qu’une fois': () => {
      const j = new TF.Session(TF.site); let n = 0, ventes = 0; const oreille = k => { if (k === 'sale') n++; }; j.on(oreille); j.on(oreille); const avant = j.state.served; run(j, 60); ventes = j.state.served - avant;
      doit(ventes > 0 && n === ventes, `${n} sons pour ${ventes} ventes`); return `${ventes} ventes, ${n} sons`;
    },
    'réglages abîmés : chacun revient seul à l’origine': () => {
      const o = { musique: 40, effets: 70, calme: false, grand: false, particules: true, illimite: false, offres: true }, l = [];
      for (const t of ['{"musique":10,"effets":"fort","calme":true,"offres":false}', '{"musique":900,"effets":-5,"grand":1,"particules":false,"inconnu":[1,{"a":null}]}', '{"calme":true', 'null', '[1,2]', '{"musique":12.6,"illimite":true}']) l.push(Object.values(TF.relireReglages(t, o)).join(' '));
      doit(l[0] === '10 70 true false true false false', 'un seul réglage abîmé : ' + l[0]); doit(l[1] === '100 0 false false false false true', 'valeurs hors bornes : ' + l[1]); doit(l[2] === l[3] && l[3] === l[4] && l[4] === '40 70 false false true false true', 'texte illisible : ' + l[2]);
      return l[5];
    },
    'partie neuve : prête et vide, puis un camion entier à l’écran en moins de 5 secondes': () => {
      const C = TF.cadrage, j = new TF.Session(TF.site), entier = ECRANS.map(() => 0), servi = TF.site.facilities.map(() => 0), debuts = [], vus = new Set(); let vente = 0;
      doit(!j.state.items.length && !j.state.vans.length && !j.tick, `${j.state.items.length} pièces et ${j.state.vans.length} camions déjà là`); j.on(k => { if (k === 'sale' && !vente) vente = j.tick; });
      for (let t = 1; t <= 1200 * HZ; t++) {
        j.step(); for (const v of j.state.vans) if (!vus.has(v.id)) { vus.add(v.id); debuts.push(t); }
        if (t <= 30 * HZ) ECRANS.forEach(([w, H], i) => { if (!entier[i] && j.state.vans.some(v => dansLaVue(C, j.vanPose(v), w, H))) entier[i] = t; }); j.state.facilities.forEach((f, i) => { if (!servi[i] && f.served) servi[i] = t; });
      }
      doit(entier.every(t => t && t < 5 * HZ), 'camion entier à l’écran : ' + entier.map(t => (t / HZ).toFixed(1)).join(', ') + ' s'); doit(vente && vente < 180 * HZ, `première vente à ${(vente / HZ).toFixed(0)} s`);
      TF.site.facilities.forEach((f, i) => doit(!f.openLevel || servi[i] && servi[i] < 180 * HZ, `${f.id} : rien avant ${(servi[i] / HZ).toFixed(0)} s`));
      const e = debuts.slice(1).map((t, i) => t - debuts[i]), ecart = Math.max(...e) - Math.min(...e); doit(ecart >= 5 * HZ, `arrivées trop régulières, ${(ecart / HZ).toFixed(1)} s d'écart`);
      return `camion à ${entier.map(t => (t / HZ).toFixed(1)).join(', ')} s, première vente à ${(vente / HZ).toFixed(0)} s, ${debuts.length} arrivées espacées de ${(Math.min(...e) / HZ).toFixed(0)} à ${(Math.max(...e) / HZ).toFixed(0)} s`;
    },
    'premier achat proposé : gagnant trois minutes plus tard': () => {
      const suite = achat => { const j = new TF.Session(TF.site); if (achat) doit(j.buy(j.quote('level', j.index('emaillage'))), 'premier achat refusé'); run(j, 180); const g = j.state.earned; run(j, 120); return [g, (j.state.earned - g) / 2]; }, a = suite(false), b = suite(true);
      doit(b[0] > a[0] && b[1] > a[1], `avec : ${b.join(' puis ')}, sans : ${a.join(' puis ')}`); return `sans achat ${a[0]} pièces puis ${a[1].toFixed(0)}/min, avec ${b[0]} puis ${b[1].toFixed(0)}/min`;
    },
    'trente minutes à chaque niveau : les camions arrivent, chargent et repartent': () => {
      const l = [];
      for (const [nom, n, quai, zones, graine] of [['1', 1, 1, 1, 11], ['2', 2, 3, 1, 11], ['3', 3, 5, 2, 11], ['5', 5, 8, 3, 11], ['max', 5, 10, 3, 11], ['max bis', 5, 10, 3, 9182], ['petite usine, grand quai', 1, 9, 1, 77]]) {
        const d = TF.Session.fresh(TF.site); Object.assign(d, { zones, parking: quai, seed: graine, goal: TF.site.goals.length }); d.facilities.forEach((f, i) => { const spec = TF.site.facilities[i]; if (spec.zone < zones) { f.level = Math.max(n, spec.openLevel); f.speed = f.fare = n; } });
        const j = new TF.Session(copy(TF.site), d, { unlimited: true }), vus = new Map(), ventes = new Map(); let sejour = 0, sans = 0, depuis = 0, departs = 0, bouge = 0, arrete = 0, dit = false;
        j.on((k, x) => { if (k === 'sale') ventes.set(x.van.id, (ventes.get(x.van.id) || 0) + 1); if (k === 'departure') { departs++; if (!dit) doit(x.van.got > 0, `niveau ${nom} : camion reparti vide`); doit(!x.van.coming && ventes.get(x.van.id) === (x.van.got || undefined), `niveau ${nom} : camion parti avant sa dernière cuvette`); } });
        for (let t = 1; t <= 1800 * HZ; t++) {
          if (nom === '3' && t === 900 * HZ) doit(j.buy(j.quote('parking')), 'quai non agrandi');
          j.step(); let arrivee = false, route = false;
          for (const v of j.state.vans) { if (!vus.has(v.id)) { vus.set(v.id, 0); arrivee = true; } if (v.phase === V.DOCK || v.phase === V.READY) { if (!vus.get(v.id)) vus.set(v.id, t); sejour = Math.max(sejour, t - vus.get(v.id)); } else route = true; }
          if (arrivee || j.state.vans.length >= j.dock().bays) depuis = t; if (t > 120 * HZ) sans = Math.max(sans, t - depuis); if (j.state.parkingAt) { arrete++; if (route) bouge++; }
        }
        doit(sans <= 45 * HZ, `niveau ${nom} : ${(sans / HZ).toFixed(0)} s sans arrivée malgré une porte libre`); doit(sejour <= 210 * HZ, `niveau ${nom} : camion ${(sejour / HZ).toFixed(0)} s à quai`); if (nom === '3') doit(bouge, 'les travaux du quai arrêtent les camions');
        // Plus d'argile : les camions emportent ce qui reste, puis tout le monde s'en va.
        dit = true; j.site.trafic.ouverture = 1e9;
        let t = 0; while (t < 1800 * HZ && (j.state.items.length || j.state.vans.length)) { if (!j.state.items.length) j.state.nextVanAt = j.tick + 9e5; j.step(); t++; } doit(t <= 900 * HZ, `niveau ${nom} : encore ${j.state.items.length} pièces et ${j.state.vans.length} camions`);
        l.push(`${nom} : ${departs} départs, attente ${(sans / HZ).toFixed(0)} s, à quai ${(sejour / HZ).toFixed(0)} s, vidée en ${(t / HZ).toFixed(0)} s`);
      }
      return l.join(' ; ');
    },
    'séjour des camions : tiré à l’arrivée, gardé par la sauvegarde, donné aux anciennes parties': () => {
      const j = run(riche(), 400); j.state.parking = 6; run(j, 90); const s = copy(j.state), a = s.vans.map(v => v.stay), T = TF.site.trafic.sejour; doit(a.length > 1 && new Set(a).size === a.length && a.every(x => x >= T[0] * HZ && x <= T[1] * HZ), 'séjours : ' + a.join(', '));
      doit(new TF.Session(TF.site, s).state.vans.every((v, i) => v.stay === a[i]), 'séjour perdu'); const vieux = copy(j.state); vieux.vans.forEach(v => { delete v.stay; }); const k = new TF.Session(TF.site, vieux); doit(k.state.vans.every(v => v.stay === T[0] * HZ), 'ancienne partie sans séjour'); const ids = k.state.vans.map(v => v.id); run(k, 300); doit(!k.state.vans.some(v => ids.includes(v.id)), 'camion d’une ancienne partie resté à quai');
      const c = TF.yard.bays; for (let i = 1; i < c.length; i++) doit(Math.abs(c[i - 1] - c[i] - 3.4) < 1e-9, 'portes du quai dispersées'); return a.map(x => (x / HZ).toFixed(0)).join(', ') + ' s';
    },
    'file pleine : le départ groupé emmène tout le monde': () => {
      const l = [];
      for (const id of ['four', 'essai']) for (const niveau of [1, 5]) {
        const j = riche(), i = j.index(id); j.unlimited = true; j.state.zones = 2; j.state.facilities[i].level = niveau; run(j, 20);
        let compte = -1, monte = -1; const f = j.state.facilities[i];
        j.on((k, d) => { if (k === 'cycle' && d.index === i) { if (compte < 0) f.runUntil = 1e9; else if (monte < 0) monte = j.slotsOf[i].filter(Boolean).length; } });
        let n = 0; while (j.lines[i].length < j.queuePlaces(i) && n++ < 900 * HZ) j.step();
        doit(f.runUntil === 1e9 && j.lines[i].length === j.queuePlaces(i), `${id} niveau ${niveau} : file jamais pleine`);
        compte = Math.min(j.slots(i), j.lines[i].length); f.runUntil = j.tick; n = 0; while (monte < 0 && n++ < 60 * HZ) j.step();
        doit(monte >= compte, `${id} niveau ${niveau} : part avec ${monte} pour ${compte}`); l.push(`${id} ${niveau} : ${monte}/${j.slots(i)}`);
      }
      return l.join(', ');
    },
    'maximum, quatre histoires : rien ne bloque rien': () => {
      const l = [];
      for (let graine of [7, 1234, 98765, 20261230]) {
        const j = new TF.Session(TF.site, undefined, { unlimited: true }), alea = () => (graine = graine * 16807 % 2147483647) / 2147483647;
        let n = 0; for (; n < 3600 * HZ; n++) { j.step(); if (n % 15) continue; const o = TF.banc.offres(j).filter(x => x.available); if (o.length) j.buy(o[Math.floor(alea() * o.length)]); else if (TF.banc.offres(j).every(x => x.max)) break; }
        doit(TF.banc.offres(j).every(x => x.max), 'maximum jamais atteint'); run(j, 300);   // le tapis allongé se remplit en trois minutes environ
        let vente = j.tick, trou = 0, pret = 0, file = 0, departs = 0, vides = 0; const avant = j.state.served;
        j.on((k, d) => {
          if (k === 'sale') { trou = Math.max(trou, j.tick - vente); vente = j.tick; }
          if (k === 'cycle') { departs++; const m = j.slotsOf[d.index].filter(Boolean).length, q = j.lines[d.index].length; if (q === j.queuePlaces(d.index) && m < j.slots(d.index) / 2) vides++; }
        });
        for (let k = 0; k < 600 * HZ; k++) {
          j.step();
          for (const v of j.state.vans) if (v.phase === TF.VAN.READY) pret = Math.max(pret, j.tick - v.since);
          j.lines.forEach((f, i) => { for (const it of f) { const e = it.entree = it.entree && it.entree[0] === i ? it.entree : [i, j.tick]; file = Math.max(file, j.tick - e[1]); } });
        }
        l.push(`${((j.state.served - avant) / 10).toFixed(1)}/min, ${departs} départs, file ${(file / HZ).toFixed(0)} s`);
        doit(trou <= 10 * HZ, `aucune livraison pendant ${(trou / HZ).toFixed(0)} s`); doit(pret <= 30 * HZ, `camion prêt retenu ${(pret / HZ).toFixed(0)} s`);
        doit(file <= 60 * HZ, `pièce en file ${(file / HZ).toFixed(0)} s`); doit(!vides, `${vides} départs presque vides devant une file pleine`);
      }
      return l.join(' ; ');
    },
    'acheter ne fait jamais baisser la recette': () => {
      const l = [];
      const mesure = (j, k) => { run(j, 150); return j.incomePerMinute; };
      TF.site.facilities.forEach((f, i) => {
        const j = riche(); while (j.state.zones <= f.zone) j.state.zones++;
        if (f.zone) return;                                            // halls suivants : jugés par les sept joueurs
        const a = mesure(new TF.Session(TF.site, copy(j.state), { unlimited: true })), q = j.quote('level', i);
        j.buy(q); const b = mesure(j); l.push(`${f.id} ${a.toFixed(0)}→${b.toFixed(0)}`); doit(b >= a * 0.93, `${f.id} : ${a.toFixed(0)} → ${b.toFixed(0)}`);
      });
      return l.join(', ');
    },
    'personne n’est figé : chaque métier a son geste, deux voisins ne se copient pas, « Mouvements réduits » calme tout': () => {
      const G = TF.gestes, vec = (g, n, t, c) => { const p = G.pose(g, n, t, c); return [...p.g, ...p.d, p.penche * 2, p.tourne, p.tete, p.pas]; }, ecart = (a, b) => Math.hypot(...a.map((x, k) => x - b[k])), N = 240, noms = new Set(); let plat = 9, copie = 0, calme = 0;
      TF.site.facilities.forEach((spec, i) => {
        if (spec.role === 'gate') return; noms.add(G.metier(spec, true)); const places = spec.hidden ? 2 : spec.levels[4].slots;
        for (const actif of [true, false]) {
          const g = G.metier(spec, actif), L = Array.from({ length: places }, (_, k) => [false, true].map(c => Array.from({ length: N }, (_, q) => vec(g, spec.hidden ? i + k * 2 : i * 7 + k, 50 + q / 10, c))));
          const course = l => { let m = 0; for (const a of l) for (let k = 0; k < a.length; k++) m = Math.max(m, Math.max(...l.map(b => Math.abs(a[k] - b[k])))); return m; };
          L.forEach(([vif, doux], k) => { const a = course(vif.filter((_, q) => q % 8 === 0)), b = course(doux.filter((_, q) => q % 8 === 0)); doit(a > 0.15, `${spec.id} ${k} figé : ${a.toFixed(2)}`); plat = Math.min(plat, a); calme = Math.max(calme, b / a); doit(b < a * 0.6, `${spec.id} ${k} : mouvements réduits ${b.toFixed(2)} contre ${a.toFixed(2)}`);
            if (k) { const meme = vif.filter((v, q) => ecart(v, L[k - 1][0][q]) < 0.12).length / N; copie = Math.max(copie, meme); doit(meme < 0.1, `${spec.id} ${k} et ${k - 1} : même posture ${(meme * 100).toFixed(0)} % du temps`); } });
        }
      });
      doit(noms.size === 12, noms.size + ' gestes de métier'); return `${noms.size} gestes de métier, course ≥ ${plat.toFixed(2)}, voisins semblables ${(copie * 100).toFixed(0)} % du temps au plus, mouvements réduits ≤ ${(calme * 100).toFixed(0)} %`;
    },
    'banc d’essai : le store est baissé pendant l’essai, levé à l’entrée et à la sortie, jusqu’au dernier palier': () => {
      const l = []; for (let n = 1; n <= 5; n++) {
        const d = TF.Session.fresh(TF.site); Object.assign(d, { zones: 2, parking: 6 }); d.facilities.forEach((f, i) => { if (TF.site.facilities[i].zone < 2) { f.level = n; f.speed = 1 + n % 5; } }); const j = new TF.Session(TF.site, d, { unlimited: true }), i = j.index('essai'), P = TF.PHASE; let ferme = 0, essais = 0, ouvert = 0;
        for (let t = 0; t < 400 * HZ; t++) { j.step(); for (const it of j.slotsOf[i]) { if (!it) continue; const k = TF.gestes.store(it, j.tick, false); if (it.phase !== P.WORK) { doit(k === 0, `palier ${n} : store baissé devant une cuvette qui passe`); ouvert++; } else { essais++; if (k === 1) ferme++; } } }
        doit(essais && ouvert && ferme / essais > 0.75, `palier ${n} : store fermé ${(ferme / essais * 100).toFixed(0)} % de l'essai`); l.push((ferme / essais * 100).toFixed(0) + ' %');
      }
      const S = TF.gestes.STORE; for (const [x, z] of TF.GRID) { doit(S.large / 2 < 1.2 - 0.3, 'le store touche la personne voisine'); doit(S.haut - S.bas > 2.2 && x < 9 && z < 9, 'store trop court'); } return 'fermé ' + l.join(', ') + ' de l’essai';
    },
    'aucun cadran devant une personne au travail': () => {
      const C = TF.cadrage, tete = 1.5; let pire = 99, n = 0;
      for (const [w, H] of ECRANS) { const b = C.base(w, H); for (const z of [1, 1.6, 2.6]) { const ppm = b * z, k = Math.max(0.65, Math.min(1.25, z)), ecr = (x, y, q) => [(x * C.AXES.r[0] + q * C.AXES.r[2]) * ppm, (x * C.AXES.u[0] + y * C.AXES.u[1] + q * C.AXES.u[2]) * ppm];
        TF.site.facilities.forEach(spec => { const fr = TF.frame(spec), large = spec.lane === 'L' || spec.lane === 'R'; for (let p = 0; p <= 5; p++) {
          const gens = []; if (p < 5) for (const e of [-1.1, 1.1]) gens.push(['chantier', fr.world(e, p ? 8 : 2.6)]); if (p && spec.role !== 'gate') { if (spec.hidden) for (const e of [-1.5, 1.5]) gens.push(['poste', fr.world(e, 1.75)]); else for (const g of TF.GRID.slice(0, spec.levels[p - 1].slots)) gens.push(['poste', large ? fr.world(g[0], g[1] + 1.2) : fr.world(g[0] + Math.sign(g[0]) * 1.22, g[1])]); }
          const cadrans = []; if (p < 5) cadrans.push([C.chantier(spec, p), 17 * k]); if (p && spec.batch) cadrans.push([C.cycle(spec, p), 14 * k]);
          for (const [[u, y, v], r] of cadrans) { const q = fr.world(u, v), c = ecr(q[0], y, q[1]); for (const [quoi, g] of gens) { const a = ecr(g[0], 0, g[1]), h = ecr(g[0], tete, g[1]), d = Math.hypot(Math.max(0, Math.abs(c[0] - a[0]) - 0.34 * ppm), Math.max(0, a[1] - c[1], c[1] - h[1])) - r; n++; pire = Math.min(pire, d); doit(d >= 0, `${spec.id} ${p}, ${quoi} : cadran sur la personne de ${(-d).toFixed(1)} px en ${w} × ${H}, zoom ${z}`); } }
        } }); } }
      return `${n} cas, ${pire.toFixed(1)} px au plus près`;
    },
    'le fourgon du plombier vient par la route, se gare, repart, sans toucher un camion': () => {
      const j = new TF.Session(TF.site, null, { unlimited: true }); let g = 9; const r = () => (g = g * 16807 % 2147483647) / 2147483647; Object.assign(j.state, { zones: 3, parking: 10, goal: TF.site.goals.length }); j.state.facilities.forEach(f => { f.level = f.speed = f.fare = 5; }); run(j, 400);
      const v = new TF.gestes.Visite(false); let la = false, fin = 0, avant = null, pres = 99, visites = 0, etait = '', saut = 0, attente = 0, pire = 0;
      for (let t = 0; t < 2400 * HZ; t++) {
        if (t >= fin) { la = !la; fin = t + Math.round((la ? 20 + r() * 55 : 90 + r() * 60) * HZ); } j.step(); const o = j.state.vans.map(x => j.vanPose(x)); v.avancer(1 / HZ, la, (x, z) => o.every(q => Math.hypot(q.x - x, q.z - z) > 4)); const p = v.pose();
        if (p) { for (const q of o) pres = Math.min(pres, Math.hypot(q.x - p.x, q.z - p.z)); if (avant) saut = Math.max(saut, Math.hypot(p.x - avant.x, p.z - avant.z)); else doit(p.z < -70, 'le fourgon apparaît sur la carte'); } else if (avant) doit(avant.z < -70, 'le fourgon disparaît sur la carte');
        if (v.etat === 'la' && etait === 'vient') visites++; attente = p && avant && p.x === avant.x && p.z === avant.z && v.etat !== 'la' ? attente + 1 : 0; pire = Math.max(pire, attente); etait = v.etat; avant = p;
      }
      doit(visites > 8, visites + ' visites'); doit(saut < 0.6, `saut de ${saut.toFixed(2)} m`); doit(pres > 2.9, `fourgon à ${pres.toFixed(1)} m d'un camion`); doit(pire < 20 * HZ, 'fourgon arrêté ' + pire / HZ + ' s'); doit(new TF.gestes.Visite(true).pose().z === -4.4, 'offre reprise sans fourgon'); return `${visites} visites, ${pres.toFixed(1)} m au plus près, arrêt de ${(pire / HZ).toFixed(1)} s au plus`;
    },
    'une fiche montre tout son sujet, hauteur comprise': () => {
      const C = TF.cadrage, F = TF.site.facilities, l = [];
      for (const [w, H, haut] of ECRANS) {
        let marge = 99, ppm = 99; const base = C.base(w, H);
        const voir = (nom, b, ox, oz) => {
          const q = C.cadrer(b, ox, oz, haut, w, H, base), dx = ox - q.x, dz = oz - q.z, x = w / 2 + (dx * C.AXES.r[0] + dz * C.AXES.r[2]) * q.ppm, y = H / 2 - (dx * C.AXES.u[0] + dz * C.AXES.u[2]) * q.ppm;
          const m = Math.min(y - b.y1 * q.ppm - C.HAUT, haut - (y - b.y0 * q.ppm), x + b.x0 * q.ppm, w - (x + b.x1 * q.ppm)); doit(m >= 0, `${nom} dépasse de ${(-m).toFixed(0)} px en ${w} × ${H}`); marge = Math.min(marge, m); ppm = Math.min(ppm, q.ppm);
        };
        F.forEach((f, i) => { const fr = TF.frame(f); for (let n = 0; n <= 5; n++) voir(`${f.id} ${n}`, C.atelier(f, fr, n, n < 5), fr.x, fr.z); }); for (let n = 1; n <= 6; n++) voir(`quai ${n}`, C.quai(n), 0, 0);
        F.forEach(f => { if (!f.openLevel) return; const b = C.atelier(f, TF.frame(f), 1, false), fr = TF.frame(f), x = w / 2 + ((fr.x - C.depart[0]) * C.AXES.r[0] + (fr.z - C.depart[1]) * C.AXES.r[2]) * base; doit(x + b.x0 * base >= 0 && x + b.x1 * base <= w, `${f.id} coupé au départ en ${w} × ${H}`); });
        l.push(`${w} × ${H} : ${marge.toFixed(1)} px, ${ppm.toFixed(1)} px par m`);
      }
      return l.join(' ; ');
    },
    'les cadrans ne se touchent pas et ne passent sous aucun bouton': () => {
      const C = TF.cadrage; let g = 5, poses = 0, omis = 0; const r = () => (g = g * 16807 % 2147483647) / 2147483647;
      for (let t = 0; t < 900; t++) {
        const [w, H] = ECRANS[t % 3], l = [], o = [{ x: w - 64, y: H - 150, w: 48, h: 48 }, { x: w - 190, y: 90, w: 180, h: 62 }], n = 1 + Math.floor(r() * 14); if (t % 2) o.push({ x: r() * 60, y: 120 + r() * 300, w: 260, h: 54 }); if (t % 5 === 0) o.push({ x: 0, y: H * 0.45, w, h: H, plein: true });
        for (let k = 0; k < n; k++) l.push({ x: r() * w, y: r() * (H - C.BAS), part: 0, r: 9 + r() * 12 });
        const q = C.placer(l, w, H, o); poses += q.length; omis += l.length - q.length;
        q.forEach((a, i) => {
          doit(a.x >= a.r && a.x <= w - a.r && a.y - a.r >= C.HAUT - 1e-9 && a.y + a.r <= H - C.BAS + 1e-9, 'cadran sous une barre'); o.forEach(b => doit(!(a.x + a.r > b.x && a.x - a.r < b.x + b.w && a.y + a.r > b.y && a.y - a.r < b.y + b.h), 'cadran sous un bouton'));
          for (let k = 0; k < i; k++) doit(Math.hypot(a.x - q[k].x, a.y - q[k].y) >= a.r + q[k].r, 'cadrans superposés');
        });
      }
      return `${poses} posés, ${omis} omis`;
    },
  };
  TF.eprouver = () => {
    let ko = 0;
    for (const [nom, f] of Object.entries(epreuves)) {
      try { const r = f(); print(`ok   ${nom}${r ? ' · ' + r : ''}`); } catch (e) { ko++; print(`KO   ${nom} · ${e.message}`); }
    }
    print(ko ? `${ko} épreuve(s) en échec` : 'Toutes les épreuves passent');
    return !ko;
  };
})(globalThis.TF);
