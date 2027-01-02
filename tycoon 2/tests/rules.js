// Épreuves du cœur, sans affichage. sh tests/run.sh rules   ou   tests/rules.html dans un navigateur.
(function () {
  'use strict';
  const S = T.Session, HZ = S.HZ, out = [], say = globalThis.print || (m => out.push(m));
  let bad = 0;
  const check = (name, f) => {
    try { const more = f(); say('ok      ' + name + (more ? ' · ' + more : '')); }
    catch (e) { bad++; say('ÉCHEC   ' + name + ' · ' + e.message); }
  };
  const need = (ok, what) => { if (!ok) throw new Error(what); };
  const disk = () => { const d = {}; return { d, getItem: k => k in d ? d[k] : null, setItem: (k, v) => { d[k] = String(v); }, removeItem: k => { delete d[k]; } }; };
  const run = (s, seconds) => { for (let i = seconds * HZ; i > 0; i--) s.step(); };

  // Chaque compteur est recompté depuis les visiteurs vivants.
  function sound(s) {
    const n = s.site.facilities.length, reserved = new Array(n).fill(0), active = new Array(n).fill(0), away = {};
    for (const v of s.state.visitors) {
      if (v.next >= 0) reserved[v.next]++;
      if (v.goal >= 0) { if (v.phase === 'marche' || v.phase === 'file') reserved[v.goal]++; else if (v.phase !== 'sortie' && v.phase !== 'retrait') active[v.goal]++; }
      if (v.car >= 0) away[v.car] = (away[v.car] || 0) + 1;
      need(s.onPath(v), 'visiteur ' + v.id + ' hors des chemins');
      need(s.tick - v.since < 400 * HZ, 'visiteur ' + v.id + ' immobile en ' + v.phase + ' vers ' + v.goal);
      need(!(v.net && !v.tree), 'filet sans sapin');
    }
    for (let i = 0; i < n; i++) {
      const id = s.site.facilities[i].id;
      need(reserved[i] === s.reserved[i], 'réservations ' + id + ' ' + reserved[i] + ' / ' + s.reserved[i]);
      need(active[i] === s.active[i], 'usagers ' + id);
      let bits = 0; for (let k = 0; k < 32; k++) bits += s.occupied[i] >>> k & 1;
      need(bits === active[i], 'places ' + id);
      need(s.state.facilities[i].level === 0 || active[i] <= s.slots(i), 'surnombre ' + id);
      need(s.reserved[i] <= Math.max(s.queuePlaces(i), 0) + 1, 'file trop longue ' + id);
    }
    for (const c of s.state.cars) need(c.away === (away[c.id] || 0), 'voiture ' + c.id);
    need(Number.isSafeInteger(s.state.coins) && s.state.coins >= 0, 'pièces');
  }

  const site = T.makeSite();

  check('la carte est cohérente', () => {
    const net = new T.Network(site), hall = site.parking.node;
    need(site.facilities.filter(f => f.role === 'entrance').length === 1, 'une seule entrée');
    site.facilities.forEach(f => {
      for (const n of [f.door, f.leave]) need(net.path(hall, n, f.zone + 1), 'pas de chemin vers ' + f.id);
      f.levels.forEach((l, k) => {
        need(l.places.length === l.slots && l.slots <= 32, f.id + ' niveau ' + (k + 1) + ' : ' + l.places.length + ' places pour ' + l.slots);
        for (const p of l.places) for (const q of p.ride) need(Math.abs(q.x) <= f.w / 2 + .3 && q.z > -1 && q.z < f.d + .8, f.id + ' place hors du bâtiment ' + JSON.stringify(q));
      });
    });
    for (let i = 0; i < site.facilities.length; i++) for (let j = i + 1; j < site.facilities.length; j++) {
      const a = site.facilities[i], b = site.facilities[j];
      need(Math.abs(a.x - b.x) > (a.w + b.w) / 2 || a.z + a.d < b.z - 3 || b.z + b.d < a.z - 3, a.id + ' touche ' + b.id);
    }
    for (const e of site.edges) {
      const a = site.nodes[e.a], b = site.nodes[e.b];
      for (const f of site.facilities) for (let t = 0; t <= 1; t += .05) {
        const x = a.x + (b.x - a.x) * t, z = a.z + (b.z - a.z) * t;
        need(!(Math.abs(x - f.x) < f.w / 2 && z > f.z && z < f.z + f.d), 'un chemin traverse ' + f.id);
      }
    }
    return site.facilities.length + ' bâtiments, ' + site.parking.levels.length + ' niveaux de parking';
  });

  check('une partie jouée 100 minutes reste saine, sans collision ni visiteur bloqué', () => {
    let least = 9, who = '', worst = 0, when = 0;
    for (const seed of [2463534242, 77, 991]) {
      const s = new S(site);
      s.state.seed = seed;
      for (let m = 0; m < 100 * 20; m++) {
        for (let k = 0; k < 3 * HZ; k++) {
          s.step();
          if (k % 5 === 0) { const c = s.clearance(s.tick * S.STEP); if (c.gap < least) { least = c.gap; who = c.who; when = s.tick; } }
        }
        sound(s);
        worst = Math.max(worst, s.state.visitors.length);
        const o = ['parking', 'zone', 'level', 'fare', 'speed'];
        for (let g = 0; g < 4; g++) {
          const kind = o[Math.floor(s.random() * 5)], i = kind === 'zone' ? s.state.zones : kind === 'parking' ? 0 : Math.floor(s.random() * site.facilities.length);
          const q = s.quote(kind, i);
          s.state.coins += 400;
          if (!q.reason) s.buy(q);
        }
      }
    }
    need(least > -.02, 'contact de ' + least.toFixed(2) + ' m : ' + who + ' au tick ' + when);
    return 'au plus près ' + least.toFixed(2) + ' m (' + who + '), ' + worst + ' visiteurs au plus';
  });

  check('le parc complet tourne à plein, sans collision', () => {
    const s = S.complete(site, 60);
    let least = 9, who = '';
    for (let k = 0; k < 900 * HZ; k++) {
      s.step();
      if (k % 4 === 0) { const c = s.clearance(s.tick * S.STEP); if (c.gap < least) { least = c.gap; who = c.who; } }
      if (k % 90 === 0) sound(s);
    }
    need(least > -.02, 'contact de ' + least.toFixed(2) + ' m : ' + who);
    site.facilities.forEach((f, i) => need(s.state.facilities[i].served > 0, f.id + ' ne sert personne'));
    return s.state.visitors.length + ' visiteurs, ' + s.state.cars.length + ' voitures, au plus près ' + least.toFixed(2) + ' m (' + who + ')';
  });

  check('une partie reprise se déroule comme si elle n’avait pas été fermée', () => {
    for (const at of [130, 611, 1507]) {
      const a = S.complete(site, 0);
      a.unlimited = a.showcase = false;
      run(a, at);
      const b = S.read(site, a.write());
      for (let k = 0; k < 120 * HZ; k++) { a.step(); b.step(); }
      need(a.write() === b.write(), 'les deux parties divergent après ' + at + ' s');
    }
  });

  check('deux emplacements : le précédent sert si le dernier est abîmé', () => {
    const d = disk(), store = new T.RevisionStore(d, 'x');
    need(store.load(t => S.read(site, t)) === null, 'disque vide');
    const s = new S(site);
    need(store.save(s.write()), 'écriture 1');
    run(s, 40);
    const second = s.write();
    need(store.save(second), 'écriture 2');
    need(new T.RevisionStore(d, 'x').load(t => S.read(site, t)).tick === s.tick, 'dernière révision');
    d.d['x/parc-b'] = d.d['x/parc-b'].slice(0, -40);
    const again = new T.RevisionStore(d, 'x'), old = again.load(t => S.read(site, t));
    need(old && old.tick < s.tick && again.recovered, 'révision précédente');
    d.d['x/parc-a'] = 'n’importe quoi';
    const lost = new T.RevisionStore(d, 'x');
    need(lost.load(t => S.read(site, t)) === null && lost.damaged, 'aucune lisible');
    lost.setAside(1);
    need(Object.keys(d.d).length === 2, 'fichiers conservés de côté');
  });

  check('une fenêtre plus ancienne n’écrase pas la plus récente', () => {
    const d = disk(), a = new T.RevisionStore(d, 'x'), b = new T.RevisionStore(d, 'x');
    a.load(t => t); b.load(t => t);
    need(a.save('un') && a.save('deux'), 'première fenêtre');
    need(!b.save('ancienne'), 'la seconde devait refuser');
  });

  check('un achat ne se paie qu’une fois, et jamais à crédit', () => {
    const s = new S(site);
    s.state.coins = 100;
    const i = site.facilities.findIndex(f => f.id === 'filet'), q = s.quote('level', i);
    need(s.buy(q) && !s.buy(q), 'deux appuis');
    need(s.state.coins === 100 - q.cost, 'montant');
    s.state.coins = 0;
    need(s.quote('fare', s.gate).reason === 'Solde insuffisant' && !s.buy(s.quote('fare', s.gate)), 'crédit');
    need(s.quote('level', site.facilities.length - 1).reason === 'Terrain à acheter', 'terrain');
    const b = s.quoteBoost();
    s.state.coins = 1000;
    need(s.buyBoost(b) && !s.buyBoost(b) && s.state.coins === 850, 'gains doublés');
  });

  check('un tour part plein aussitôt, ou deux secondes après la dernière montée', () => {
    const i = site.facilities.findIndex(f => f.id === 'manege'), start = S.fresh(site);
    start.zones = 2; start.parkingLevel = start.shuttleLevel = 7;
    for (const k of ['accueil', 'epicea', 'nordmann']) start.facilities[site.facilities.findIndex(f => f.id === k)].level = 4;
    start.facilities[i].level = 1;
    const s = new S(site, start);
    let full = 0, partial = 0;
    s.on(e => {
      if (e.kind !== 'depart' || e.index !== i) return;
      const riders = s.active[i], last = s.state.facilities[i].boardAt;
      if (riders === s.slots(i)) { full++; need(s.tick === last, 'tour plein retardé'); } else { partial++; need(s.tick - last <= 2 * HZ + 1, 'tour incomplet retardé de ' + (s.tick - last)); }
      need(!s.state.visitors.some(v => v.goal === i && v.phase === 'acces'), 'départ pendant une montée');
    });
    run(s, 1500);
    need(full > 3 && partial > 3, 'trop peu de tours : ' + full + ' et ' + partial);
    return full + ' pleins, ' + partial + ' incomplets';
  });

  check('le premier tour emmène toute la file, dans la limite des places', () => {
    let rides = 0;
    site.facilities.forEach((f, i) => {
      if (!f.batch) return;
      for (const level of [1, 5]) for (const n of [2, 3, 5, 8, 12, 20]) {
        const st = S.fresh(site);
        st.zones = 4;
        st.nextCarAt = 1e9;
        st.shuttleAt = 1e9;
        st.facilities[i].level = level;
        const s = new S(site, st);
        if (n > s.queuePlaces(i)) continue;
        for (let k = 0; k < n; k++) Object.assign(s.newcomer(f.door, -1), { paid: true, goal: i, phase: 'file', along: k * S.PITCH, ticket: k + 1 });
        s.restore();
        let left = 0;
        s.on(e => { if (e.kind === 'depart' && e.index === i && !left) left = s.active[i]; });
        for (let k = 0; k < 60 * HZ && !left; k++) s.step();
        need(left === Math.min(n, s.slots(i)), f.id + ' niveau ' + level + ' part à ' + left + ' devant une file de ' + n);
        rides++;
      }
    });
    return rides + ' départs';
  });

  check('niveaux, équipe et prix améliorent toujours quelque chose', () => {
    const s = S.complete(site, 0);
    site.facilities.forEach((f, i) => {
      for (let l = 1; l < 5; l++) {
        const a = s.preview(i, l, 1, 1), b = s.preview(i, l + 1, 1, 1);
        need(b.perMinute > a.perMinute, f.id + ' niveau ' + (l + 1) + ' : débit ' + a.perMinute + ' → ' + b.perMinute);
        need(b.fare > a.fare || f.fare < 3, f.id + ' niveau ' + (l + 1) + ' : prix');
        need(s.preview(i, l, l + 1, 1).perMinute > s.preview(i, l, l, 1).perMinute, f.id + ' équipe ' + (l + 1) + ' au niveau ' + l);
        need(s.preview(i, 3, 1, l + 1).fare > s.preview(i, 3, 1, l).fare, f.id + ' tarif');
        need(f.levels[l].cost > (l > 1 ? f.levels[l - 1].cost : 0), f.id + ' coût');
      }
    });
  });

  check('la chorale descend, visite et repart ; l’absence ne se paie qu’une fois', () => {
    const s = new S(site);
    run(s, 60);
    s.state.wallet.queue = 50;
    let seen = false;
    for (let k = 0; k < 2400 * HZ && !(seen && s.state.coachArrival === 0); k++) { s.step(); seen = seen || s.state.delivered === 50 && s.state.wallet.queue === 0; if (k % 300 === 0) sound(s); }
    need(seen && s.state.coachArrival === 0 && s.state.returned === s.state.delivered, 'le traîneau n’est pas reparti : ' + s.state.returned + '/' + s.state.delivered);
    s.markTime(1e6);
    const gain = s.creditAbsence(1e6 + 4000), again = s.creditAbsence(1e6 + 4000);
    need(gain > 0 && again === 0, 'absence ' + gain + ' puis ' + again);
    const w = s.state.wallet, coins = s.state.coins;
    w.gems = 50;
    need(!T.transaction(s, (n, c) => n.collect(n.ticket, true, c), () => false) && s.state.coins === coins && s.state.wallet.gems === 50, 'retour en arrière');
    need(T.transaction(s, (n, c) => n.collect(n.ticket, true, c), () => true) && s.state.coins === coins + 2 * gain, 'triplement');
    need(!T.transaction(s, (n, c) => n.collect(n.ticket, true, c), () => true), 'une seule fois');
  });

  check('une nouvelle saison repart d’une carte neuve et garde les flocons', () => {
    const s = S.complete(site, 100);
    s.showcase = s.unlimited = false;
    s.state.wallet.gems = 33;
    need(s.startSeason(), 'refusée');
    need(s.state.season === 1 && s.state.zones === 1 && s.state.coins === site.startingCoins && s.state.wallet.gems === 33, 'état');
    run(s, 200);
    sound(s);
    need(s.income(100) === 150, 'recettes de saison');
  });

  // ---------------------------------------------------------------- mise à jour du 31 décembre 2026
  const at = id => site.facilities.findIndex(f => f.id === id);
  // Un bâtiment seul, avec n visiteurs déjà en file devant lui.
  const alone = (i, level, n) => {
    const st = S.fresh(site);
    st.zones = 4; st.nextCarAt = st.shuttleAt = 1e9; st.facilities[i].level = level; st.goal = site.goals.length;
    const s = new S(site, st);
    for (let k = 0; k < Math.min(n, s.queuePlaces(i)); k++) Object.assign(s.newcomer(site.facilities[i].door, -1), { paid: true, goal: i, phase: 'file', along: k * S.PITCH, ticket: k + 1, wants: 0 });
    s.restore();
    return s;
  };

  check('un chantier reste sous 100 % tant qu’il n’est pas ouvert, et dit ce qu’il attend', () => {
    const seen = {};
    let longest = 0;
    for (const [id, level] of [['couronnes', 2], ['manege', 3], ['epicea', 2], ['train', 2], ['grand-sapin', 1], ['auberge', 3]]) {
      const i = at(id), s = alone(i, level, 20);
      s.state.coins = 1e9;
      for (let k = 0; k < 40 * HZ && !(s.active[i] >= Math.min(4, s.slots(i))); k++) s.step();
      need(s.active[i] > 0, id + ' : personne');
      need(s.buy(s.quote('level', i)), id + ' : achat');
      s.state.facilities[i].finishAt = s.tick + 1;
      const since = s.tick;
      while (s.state.facilities[i].level === level) {
        s.step();
        if (s.state.facilities[i].level !== level) break;
        const g = s.buildProgress(i), wait = s.awaited(i);
        need(g <= .99, id + ' affiche ' + Math.round(g * 100) + ' % avant l’ouverture');
        need(wait === 'Fin du tour' || wait === 'Derniers clients', id + ' n’explique pas son attente : ' + wait);
        need(s.quote('level', i).reason === 'Travaux en cours', id + ' vendu deux fois');
        seen[wait] = 1;
        need(s.tick - since < 240 * HZ, id + ' ne s’ouvre pas');
      }
      longest = Math.max(longest, (s.tick - since) / HZ);
      need(!s.state.visitors.some(v => v.goal === i && v.phase === 'sortie'), id + ' s’ouvre sur quelqu’un qui sort');
      need(s.awaited(i) === '' && s.buildProgress(i) === 1 && !s.quote('level', i).reason, id + ' : le niveau suivant devait s’acheter');
    }
    need(seen['Fin du tour'] && seen['Derniers clients'], 'les deux attentes devaient se voir');
    const s = new S(site);
    s.state.coins = 1e9;
    need(s.buy(s.quote('parking', 0)), 'parking');
    for (let k = 0; k < 400 * HZ && s.state.parkingLevel === 1; k++) { need(s.parkingProgress <= .99, 'parking à 100 % avant l’ouverture'); s.step(); }
    need(s.state.parkingLevel === 2 && !s.quote('parking', 0).reason, 'parking : niveau suivant');
    return 'attente la plus longue ' + longest.toFixed(0) + ' s';
  });

  check('à la fin d’un tour, chacun sort à son moment : personne ne marche dans un autre', () => {
    let least = 9, who = '', slow = 0;
    site.facilities.forEach((f, i) => {
      if (!f.batch) return;
      for (let level = 1; level <= f.levels.length; level++) {
        const s = alone(i, level, 32), set = s.set(i, level), riders = f.levels[level - 1].slots;
        s.state.visitors.length = 0;
        for (let k = 0; k < riders; k++) Object.assign(s.newcomer(f.door, -1), { paid: true, goal: i, phase: 'usage', slot: k, level, until: s.tick + 30, since: s.tick, wants: 0 });
        s.state.facilities[i].boardAt = s.tick;
        s.state.facilities[i].runUntil = s.tick + 30;
        s.restore();
        const end = s.tick + 30;
        let last = 0;
        for (let k = 0; k < 90 * HZ; k++) {
          s.step();
          const out = s.state.visitors.filter(v => v.goal === i && v.phase === 'sortie');
          if (!out.length && s.tick > end) break;
          last = s.tick;
          const places = out.map(v => s.where(v).at);
          for (let a = 0; a < out.length; a++) for (let b = a + 1; b < out.length; b++) {
            const p = places[a], q = places[b], d = Math.hypot(p.x - q.x, p.z - q.z);
            if (Math.abs(p.y - q.y) < 1.2 && d < least) { least = d; who = f.id + ' niveau ' + level; }
          }
        }
        slow = Math.max(slow, (last - end) / HZ - Math.max(...set.leave.map(l => l.length)) / site.walkSpeed);
      }
    });
    need(least > .3, 'deux visiteurs à ' + least.toFixed(2) + ' m : ' + who);
    return 'au plus près ' + least.toFixed(2) + ' m (' + who + '), sortie allongée de ' + slow.toFixed(1) + ' s au plus';
  });

  check('la navette dépose rarement, ramène tous ceux qui attendent et ne s’arrête jamais pour rien', () => {
    const told = [];
    let least = 1e9;
    site.parking.levels.forEach((l, k) => {
      if (!l.shuttleSeats) return;
      const st = S.fresh(site);
      st.parkingLevel = st.shuttleLevel = k + 1; st.nextCarAt = 1e9; st.shuttleAt = 20 * HZ; st.goal = site.goals.length; st.opening = false;
      const s = new S(site, st);
      let open = false, down = 0, up = 0, before = 0, last = -1e9, drops = 0, empty = 0, full = 0;
      for (let t = 0; t < 1200 * HZ; t++) {
        // Trois vagues de retours, plus nombreuses que les places ; le reste du temps, personne n'attend.
        if (t === 100 * HZ || t === 400 * HZ || t === 800 * HZ) for (let n = 0; n < 35; n++) Object.assign(s.newcomer(site.parking.shuttleNode, -1), { paid: true, goal: -1, phase: 'navette', leaving: true });
        const next = s.state.nextVisitor, ids = s.state.visitors.filter(v => v.phase === 'navette').map(v => v.id);
        s.step();
        const came = s.state.nextVisitor - next, here = new Set(s.state.visitors.map(v => v.id)), left = ids.filter(id => !here.has(id)).length, bus = s.shuttle(s.tick * S.STEP);
        const stopped = !!bus && Math.abs(bus.at.x - site.parking.shuttleX) < .05;
        need(!came && !left || stopped, 'niveau ' + (k + 1) + ' : portes ouvertes en roulant');
        if (stopped && !open) { down = up = 0; before = ids.length; }
        down += came; up += left;
        if (came && down === came) { least = Math.min(least, s.tick - last); last = s.tick; drops++; }
        if (!stopped && open) {
          if (!down && !up) empty++;
          need(down <= l.shuttleSeats && (!down || down >= Math.min(l.shuttleSeats, 15) / 2 - 1), 'niveau ' + (k + 1) + ' : ' + down + ' descentes pour ' + l.shuttleSeats + ' places');
          need(up <= l.shuttleSeats && up >= Math.min(l.shuttleSeats, before), 'niveau ' + (k + 1) + ' : ' + up + ' montées, ' + before + ' attendaient');
          if (up === l.shuttleSeats) full++;
        }
        open = stopped;
      }
      need(!empty, 'niveau ' + (k + 1) + ' : ' + empty + ' arrêts pour rien');
      need(drops >= 2 && full >= 2, 'niveau ' + (k + 1) + ' : ' + drops + ' déposes, ' + full + ' retours pleins');
      told.push(drops);
    });
    need(least >= 180 * HZ, 'deux déposes à ' + (least / HZ).toFixed(0) + ' s');
    return 'déposes en vingt minutes ' + told.join(', ') + ', jamais à moins de ' + (least / HZ).toFixed(0) + ' s';
  });

  check('la chorale garde son programme et ne se fait pas attendre', () => {
    const times = [];
    for (const seed of [2463534242, 77, 991, 31415]) {
      const s = S.complete(site, 200);
      s.state.seed = seed;
      s.state.wallet.queue = 50;
      let arrived = 0;
      const plan = new Map();
      for (let k = 0; k < 90 * 60 * HZ; k++) {
        s.step();
        for (const v of s.state.visitors) if (v.car === -2) {
          if (!plan.has(v.id)) plan.set(v.id, v.wants);
          need(v.wants <= plan.get(v.id), 'un repas rallonge la visite d’un choriste');
          plan.set(v.id, v.wants);
        }
        if (!arrived && s.state.delivered === 50) arrived = s.tick;
        if (arrived && s.state.coachArrival === 0) break;
      }
      need(s.state.coachArrival === 0, 'le traîneau attend encore après 90 minutes');
      times.push((s.tick - arrived) / HZ / 60);
    }
    need(Math.max(...times) <= 20, 'le traîneau attend ' + times.map(t => t.toFixed(0)).join(', ') + ' min');
    return 'repart ' + times.map(t => t.toFixed(1)).join(', ') + ' min après la dernière descente';
  });

  check('les gains doublés passent à la saison suivante, et l’ouverture n’en consomme pas', () => {
    const s = S.complete(site, 100);
    s.showcase = s.unlimited = false;
    s.state.coins = 1e6;
    need(s.buyBoost(s.quoteBoost()), 'achat');
    run(s, 60);
    const left = s.boostLeft, old = s.quoteBoost(), seen = {};
    s.on(e => { seen[e.kind] = (seen[e.kind] || 0) + 1; });
    need(s.startSeason(), 'saison');
    need(s.boostLeft === left && left > 0, 'il restait ' + Math.round(left / HZ) + ' s, il reste ' + Math.round(s.boostLeft / HZ) + ' s');
    need(!s.canBoost(old), 'un devis de l’hiver passé tient encore');
    need(Object.keys(seen).join() === 'saison', 'l’ouverture s’entend : ' + JSON.stringify(seen));
    const again = S.read(site, s.write());
    need(again.boostLeft === left, 'reprise');
    run(s, 10);
    need(s.boostLeft === left - 10 * HZ, 'il s’écoule ensuite');
  });

  check('le premier achat ouvre un choix, pas une avalanche', () => {
    const s = new S(site), open = () => {
      const list = ['level', 'speed', 'fare'].flatMap(k => site.facilities.map((f, i) => s.quote(k, i).reason ? '' : f.id + ' ' + k));
      return list.concat(s.quote('parking', 0).reason ? '' : 'parking', s.quote('zone', 1).reason ? '' : 'terrain').filter(Boolean);
    };
    const before = open();
    need(before.length >= 1, 'rien à acheter au départ');
    need(s.buy(s.quote('level', at('filet'))), 'premier achat');
    const after = open(), added = new Set();
    for (let k = 0; k < 60; k++) { run(s, 1); for (const o of open()) if (!before.includes(o)) added.add(o); }
    need(after.length < before.length && added.size <= 4, before.length + ' choix avant, ' + after.length + ' après, puis ' + [...added].join(', '));
    return before.length + ' choix avant, ' + after.length + ' juste après, ' + added.size + ' nouveaux dans la minute';
  });

  // ---------------------------------------------------------------- mise à jour du 1er janvier 2027
  check('une partie neuve et un nouvel hiver ouvrent prêts et vides, la première voiture arrive aussitôt', () => {
    const look = (s, name) => {
      const t0 = s.tick, cars = [];
      need(!s.state.visitors.length && !s.state.cars.length && !s.state.served && !s.state.trees || s.state.season > 0, name + ' : déjà joué');
      need(!s.state.visitors.length && !s.state.cars.length && s.state.facilities.every(f => f.served === 0 && !f.runUntil && f.sales.every(v => !v)), name + ' : pas vide');
      let whole = 0, known = s.state.nextCar, dry = 0, longest = 0;
      for (let k = 1; k <= 240 * HZ; k++) {
        s.step();
        if (s.state.nextCar > known) { known = s.state.nextCar; cars.push(k / HZ); dry = 0; }
        if (s.held < site.parking.levels[0].stalls) longest = Math.max(longest, ++dry / HZ); else dry = 0;
        if (!whole && s.state.cars.some(c => Math.abs(s.carPose(c, s.tick * S.STEP).at.x) < 9)) whole = k / HZ;
      }
      need(whole > .3 && whole < 5, name + ' : première voiture après ' + whole.toFixed(1) + ' s');
      const gaps = cars.slice(1).map((v, k) => v - cars[k]), later = gaps.slice(1);
      need(cars.length >= 4 && Math.max(...later) - Math.min(...later) > 2 && longest <= 45, name + ' : ' + longest.toFixed(0) + ' s sans arrivée, intervalles ' + gaps.map(v => v.toFixed(0)).join(', '));
      return whole;
    };
    const s = new S(site);
    need(s.tick === 0 && s.state.coins === site.startingCoins, 'du temps a passé avant la première image');
    const first = look(s, 'partie neuve');
    let worst = first;
    for (const seed of [77, 991, 31415, 5, 6, 7]) {
      const w = S.complete(site, 20);
      w.showcase = w.unlimited = false;
      w.state.seed = seed;
      const t = w.tick;
      need(w.startSeason(), 'saison');
      need(w.tick === t, 'l’hiver a déjà commencé');
      worst = Math.max(worst, look(w, 'nouvel hiver, tirage ' + seed));
    }
    return 'au milieu de la route après ' + first.toFixed(1) + ' s, ' + worst.toFixed(1) + ' s au pire sur six hivers';
  });

  check('sans rien acheter, chaque service ouvert vend avant trois minutes', () => {
    let worst = 0;
    for (const seed of [2463534242, 77, 991, 31415]) {
      const st = S.fresh(site);
      st.seed = seed;
      const s = new S(site, st);
      const open = site.facilities.map((f, i) => i).filter(i => site.facilities[i].openLevel > 0);
      let t = 0;
      while (open.some(i => !s.state.facilities[i].served)) { s.step(); need(++t < 180 * HZ, 'tirage ' + seed + ' : ' + open.filter(i => !s.state.facilities[i].served).map(i => site.facilities[i].id) + ' n’a rien vendu'); }
      worst = Math.max(worst, t / HZ);
    }
    return 'dernière première vente à ' + worst.toFixed(0) + ' s';
  });

  check('le premier achat proposé rapporte plus que de ne rien acheter, et coûte plus que ne laisse un client', () => {
    const told = [];
    for (const seed of [2463534242, 77, 991, 31415]) {
      const earned = buys => {
        const st = S.fresh(site);
        st.seed = seed;
        const s = new S(site, st);
        run(s, 180);
        const from = s.state.earned;
        if (buys) need(s.buy(s.quote('level', at('filet'))), 'achat');
        run(s, 600);
        return s.state.earned - from;
      };
      const none = earned(false), filet = earned(true);
      need(filet > none * 1.05, 'tirage ' + seed + ' : ' + filet + ' pièces avec, ' + none + ' sans');
      told.push('+' + Math.round((filet / none - 1) * 100) + ' %');
    }
    const s = new S(site), one = site.facilities[s.gate].fare + site.facilities[at('epicea')].fare;
    for (const k of ['level', 'speed', 'fare']) site.facilities.forEach((f, i) => { const o = s.quote(k, i); if (f.openLevel || k === 'level' && f.zone === 0) need(o.cost >= one * 1.5, f.id + ' ' + k + ' à ' + o.cost + ' pour ' + one + ' pièces par client'); });
    return told.join(', ') + ' dans les dix minutes';
  });

  check('une visite a une fin : rien de nouveau après l’heure, la file se quitte à pied, chaque place se rend une fois', () => {
    let quits = 0, longest = 0, left = 0;
    for (const [level, seed] of [[1, 5], [3, 77], [10, 991]]) {
      const s = level === 10 ? S.complete(site, 300) : (() => { const st = S.fresh(site); st.parkingLevel = st.shuttleLevel = level; st.zones = level > 1 ? 2 : 1; st.facilities.forEach((f, i) => { if (site.facilities[i].zone < st.zones) f.level = Math.max(f.level, level > 1 ? 2 : 1); }); return new S(site, st); })();
      s.state.seed = seed;
      const was = new Map();
      for (let k = 0; k < 1500 * HZ; k++) {
        s.step();
        for (const v of s.state.visitors) {
          const o = was.get(v.id), p = s.where(v).at;
          if (o) {
            // Après l'échéance, aucune activité nouvelle : ni réservation, ni file. Le sapin déjà coupé passe encore au filet.
            if (o.over && v.goal >= 0 && v.goal !== o.goal && site.facilities[v.goal].role !== 'pack' && v.car !== -2) throw new Error('visiteur ' + v.id + ' réserve ' + site.facilities[v.goal].id + ' après sa visite');
            if (v.phase === 'retrait' || o.phase === 'retrait') { const d = Math.hypot(p.x - o.x, p.z - o.z); need(d < .12, 'un saut de ' + d.toFixed(2) + ' m en quittant la file'); }
            if (v.phase === 'retrait' && o.phase !== 'retrait') { quits++; need(o.phase === 'file', 'quitte ' + o.phase); }
          }
          was.set(v.id, { goal: v.goal, phase: v.phase, over: s.over(v), x: p.x, z: p.z });
        }
        if (k % 30 === 0) { const now = new Set(s.state.visitors.map(v => v.id)); for (const id of was.keys()) if (!now.has(id)) { was.delete(id); left++; } for (const v of s.state.visitors) if (v.car !== -2) longest = Math.max(longest, (s.tick - v.born) / HZ / s.visit); }
        if (k % 150 === 0) sound(s);
      }
    }
    need(quits > 0, 'personne n’a quitté de file');
    need(longest < 1.9, 'une visite dure ' + longest.toFixed(2) + ' fois sa durée');
    return left + ' visites finies, ' + quits + ' files quittées, au plus ' + longest.toFixed(2) + ' fois la durée prévue';
  });

  check('chacun repart dans sa voiture, portière ouverte, et elle attend le dernier', () => {
    let gone = 0, doors = 0;
    for (const level of [1, 4, 10]) {
      const s = level === 10 ? S.complete(site, 100) : (() => { const st = S.fresh(site); st.parkingLevel = st.shuttleLevel = level; return new S(site, st); })(), size = new Map(), back = new Map();
      for (let k = 0; k < 1200 * HZ; k++) {
        const before = s.state.visitors.filter(v => v.phase === 'parking'), state = new Map(s.state.cars.map(c => [c.id, c.phase])), known = new Set(s.state.visitors.map(v => v.id));
        s.step();
        const here = new Set(s.state.visitors.map(v => v.id));
        for (const v of before) if (!here.has(v.id)) { back.set(v.car, (back.get(v.car) || 0) + 1); need(s.doorOpen(s.carById.get(v.car)) || s.tick - s.carById.get(v.car).until <= 1, 'monte portière fermée'); doors++; }
        for (const v of s.state.visitors) if (v.car >= 0 && !known.has(v.id)) { size.set(v.car, (size.get(v.car) || 0) + 1); need(s.doorOpen(s.carById.get(v.car)), 'descend portière fermée'); doors++; }
        for (const c of s.state.cars) {
          if (c.phase !== 'garee') need(!s.doorOpen(c), 'roule portière ouverte');
          if (c.phase === 'part' && state.get(c.id) === 'garee') { gone++; if (size.get(c.id) === c.group) need(back.get(c.id) === c.group, 'voiture ' + c.id + ' part avec ' + back.get(c.id) + ' sur ' + c.group); }
        }
      }
    }
    need(gone > 60, 'trop peu de départs : ' + gone);
    return gone + ' départs, ' + doors + ' passages de portière';
  });

  check('les places se remplissent par rangées continues, et aucune place ouverte ne bouge', () => {
    const P = site.parking;
    P.levels.forEach((l, k) => {
      const open = l.places.map(id => P.spots.find(q => q.id === id)), rows = new Map();
      if (k) need(P.levels[k - 1].places.every((id, j) => id === l.places[j]), 'niveau ' + (k + 1) + ' : une place a changé');
      for (const q of open) { if (!rows.has(q.z)) rows.set(q.z, []); rows.get(q.z).push(q); }
      const list = [...rows.keys()];
      list.forEach((z, r) => {
        const row = rows.get(z), xs = row.map(q => q.x).sort((a, b) => a - b);
        need(new Set(row.map(q => q.nose)).size === 1, 'niveau ' + (k + 1) + ' : deux sens dans une rangée');
        need(r === list.length - 1 || row.length === P.spots.filter(q => q.z === z).length, 'niveau ' + (k + 1) + ' : une rangée s’ouvre avant que la précédente soit pleine');
        for (let j = 1; j < xs.length; j++) need(xs[j] - xs[j - 1] < (xs[j - 1] < 0 && xs[j] > 0 ? 5.01 : 2.36), 'niveau ' + (k + 1) + ' : un trou dans la rangée');
      });
    });
    return P.levels.map(l => l.stalls).join(', ') + ' places';
  });

  check('quand les entrées ferment, tout le monde rentre en moins de quinze minutes', () => {
    const told = [];
    for (const level of [1, 5, 10]) {
      const s = level === 10 ? S.complete(site, 400) : (() => { const st = S.fresh(site); st.parkingLevel = st.shuttleLevel = level; st.zones = level > 1 ? 3 : 1; st.facilities.forEach((f, i) => { if (site.facilities[i].zone < st.zones) f.level = Math.max(f.level, 2); }); const q = new S(site, st); run(q, 500); return q; })(), n = s.state.visitors.length;
      s.closed = true;
      let t = 0;
      while ((s.state.visitors.length || s.state.cars.length) && t < 900) { run(s, 1); t++; }
      need(!s.state.visitors.length && !s.state.cars.length, 'niveau ' + level + ' : il reste ' + s.state.visitors.length + ' visiteurs et ' + s.state.cars.length + ' voitures');
      sound(s);
      told.push(n + ' en ' + (t / 60).toFixed(1) + ' min');
    }
    return told.join(', ');
  });

  if (globalThis.readFile) check('une partie du 31 décembre se rouvre : chacun garde sa place, et le parc continue', () => {
    const told = [];
    for (const name of ['depart', 'arret', 'approche']) {
      const text = readFile('tests/anciennes/' + name + '.json'), old = JSON.parse(text), s = S.read(site, text), busy = old.cars.filter(c => c.phase !== 'part').map(c => c.id + ':' + c.stall).join();
      need(s.state.coins === old.coins && s.state.visitors.length === old.visitors.length && s.state.cars.filter(c => c.phase !== 'part').map(c => c.id + ':' + c.stall).join() === busy, name + ' : contenu');
      need(s.state.facilities.every((f, i) => f.level === old.facilities[i].level && f.served === old.facilities[i].served), name + ' : bâtiments');
      const bus = s.shuttle(s.tick * S.STEP), twin = S.read(site, s.write());
      need(bus && !!bus.stopped === (name === 'arret'), name + ' : navette');
      let least = 9, who = '', here = bus.at, sent = 0;
      const first = new Set(old.visitors.map(v => v.id)), n = s.state.nextVisitor;
      for (let k = 0; k < 900 * HZ; k++) {
        s.step();
        if (k < 120 * HZ) twin.step();
        if (k === 120 * HZ - 1) need(s.write() === twin.write(), name + ' : la reprise diverge');
        if (k % 3 === 0) { const c = s.clearance(s.tick * S.STEP); if (c.gap < least) { least = c.gap; who = c.who; } }
        if (k < 3 * HZ) { const b = s.shuttle(s.tick * S.STEP); need(b && Math.hypot(b.at.x - here.x, b.at.z - here.z) < .5, name + ' : la navette saute'); here = b.at; }
        if (k % 150 === 0) sound(s);
      }
      for (const v of s.state.visitors) if (first.has(v.id)) sent++;
      need(least > -.02, name + ' : contact de ' + least.toFixed(2) + ' m, ' + who);
      need(s.state.nextVisitor > n + 20 && sent === 0, name + ' : ' + (s.state.nextVisitor - n) + ' arrivées, ' + sent + ' visiteurs d’avant encore là');
      told.push(old.visitors.length + ' visiteurs et ' + old.cars.length + ' voitures');
    }
    return told.join(' ; ');
  });

  say(bad ? bad + ' épreuve(s) en échec' : 'Toutes les épreuves passent.');
  T.epreuves = { bad, out };
  if (bad && globalThis.quit) quit(1);
})();
