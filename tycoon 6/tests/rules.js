// Épreuves du moteur, sans image. Chacune cherche une panne précise déjà rencontrée dans le dépôt d'origine.
(function (TF) {
  'use strict';
  const { HZ, PHASE: P, VAN: V, wallet } = TF, print = globalThis.print || console.log, copy = o => JSON.parse(JSON.stringify(o));
  const memoire = () => { const m = new Map(); return { getItem: k => m.has(k) ? m.get(k) : null, setItem: (k, v) => m.set(k, String(v)), removeItem: k => m.delete(k), m }; };
  const run = (j, s) => { for (let k = Math.round(s * HZ); k > 0; k--) j.step(); return j; };
  const riche = () => { const j = new TF.Session(TF.site); j.unlimited = true; return j; };
  const ECRANS = [[486, 864, 263.5], [390, 844, 257], [360, 640, 195]];        // largeur, hauteur, haut de la fiche la plus grande
  const doit = (ok, quoi) => { if (!ok) throw new Error(quoi); };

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
      doit(j.boostLeft === 900 * HZ, `gains doublés : ${(j.boostLeft / HZ).toFixed(0)} s gardées sur 900`); doit(j.belt.length && j.stock.length && !bruit, `réouverture : ${j.belt.length} pièces sur le tapis, ${bruit} bruits`);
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
    'première image : le four tourne et un camion roule': () => {
      const j = new TF.Session(TF.site), four = j.index('four'); let n = 0;
      for (; n < 10 * HZ; n++) { const roule = j.state.vans.some(v => ![V.WAIT, V.DOCK, V.READY].includes(v.phase) && Math.abs(j.vanPose(v).x + 0.6) < 14); if (!j.state.facilities[four].runUntil || !roule || !j.belt.length) break; j.step(); }
      doit(n >= 1.5 * HZ, `ensemble pendant ${(n / HZ).toFixed(1)} s`); return `ensemble pendant ${(n / HZ).toFixed(1)} s`;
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
