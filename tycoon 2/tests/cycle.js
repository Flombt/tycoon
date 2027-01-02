// Le cycle des visiteurs et des véhicules : sh tests/run.sh cycle [minutes]
// Trente minutes par niveau (1, 2, 3, 5, maximum, puis une seconde graine au maximum), ensuite les entrées ferment et tout le monde rentre.
(function () {
  'use strict';
  const S = T.Session, HZ = S.HZ, site = T.makeSite(), args = globalThis.arguments || [], minutes = +args[0] || 30;
  const pad = (v, n) => String(v).padStart(n);
  let bad = 0;
  const fail = what => { bad++; print('ÉCHEC   ' + what); };
  // Un parc ordinaire à chaque étape : les terrains et les bâtiments qu'on a d'habitude à ce niveau de parking.
  const park = (level, seed) => {
    const st = S.fresh(site), top = level === 10, zones = top ? 4 : level >= 5 ? 3 : level >= 3 ? 2 : 1;
    st.zones = zones; st.parkingLevel = st.shuttleLevel = level; st.seed = seed; st.goal = site.goals.length;
    site.facilities.forEach((f, i) => { if (f.zone < zones && (level > 1 || f.openLevel)) st.facilities[i].level = top ? 5 : Math.min(5, Math.max(1, level - 1 - f.zone)); });
    return new S(site, st);
  };
  print('niveau  tirage       arrivées  attente max  navettes  vides  écart min  visite max  présents  pleins  sortie');
  for (const [level, seed] of [[1, 2463534242], [2, 2463534242], [3, 2463534242], [5, 2463534242], [10, 2463534242], [10, 77]]) {
    const s = park(level, seed), name = 'niveau ' + level + ' tirage ' + seed, stalls = site.parking.levels[level - 1].stalls;
    const born = new Map(), stops = [], came = [];
    let quiet = 0, worst = 0, cars = 0, oldest = 0, stop = null, sum = 0, full = 0, ticks = minutes * 60 * HZ, ghost = '';
    for (let k = 0; k < ticks; k++) {
      const car = s.state.nextCar, people = s.state.nextVisitor, before = s.state.visitors.filter(v => v.phase === 'navette').length;
      s.step();
      const held = s.state.cars.filter(c => c.phase !== 'part').length;
      if (s.state.nextCar > car) { cars++; quiet = 0; } else if (held < stalls) { quiet++; worst = Math.max(worst, quiet); } else full++;
      for (const v of s.state.visitors) { if (!born.has(v.id)) born.set(v.id, s.tick); if (v.car !== -2) oldest = Math.max(oldest, s.tick - born.get(v.id)); }
      const bus = s.shuttle(s.tick * S.STEP), here = bus && Math.abs(bus.at.x - site.parking.shuttleX) < .05;
      if (here && !stop) { stop = { at: s.tick, down: 0, up: 0 }; stops.push(stop); }
      if (!here) stop = null;
      for (const v of s.state.visitors) if (v.car === -1 && v.id > people && stop) stop.down++;
      const gone = before - s.state.visitors.filter(v => v.phase === 'navette').length;
      if (gone > 0 && stop) stop.up += gone;
      sum += s.state.visitors.length;
    }
    const empty = stops.filter(q => !q.down && !q.up && q !== stop).length, loads = stops.filter(q => q.down);
    let gap = Infinity;
    for (let k = 1; k < loads.length; k++) gap = Math.min(gap, (loads[k].at - loads[k - 1].at) / HZ);
    // Les entrées ferment.
    s.closed = true; s.state.nextCarAt = 1e9;
    let out = 0;
    for (; out < 40 * 60 * HZ && (s.state.visitors.length || s.state.cars.length); out++) s.step();
    print(pad(level, 6) + '  ' + String(seed).padEnd(12) + pad(cars, 9) + pad((worst / HZ).toFixed(0), 13) + pad(stops.length, 10) + pad(empty, 7) + pad(gap === Infinity ? '—' : gap.toFixed(0), 11) +
      pad((oldest / HZ / 60).toFixed(1), 12) + pad((sum / ticks).toFixed(0), 10) + pad((full / ticks * 100).toFixed(0) + ' %', 8) + pad((out / HZ / 60).toFixed(1), 8));
    if (worst > 45 * HZ) fail(name + ' : ' + (worst / HZ).toFixed(0) + ' s sans arrivée alors qu’une place est libre');
    if (empty) fail(name + ' : la navette s’arrête ' + empty + ' fois pour personne');
    if (gap < 180) fail(name + ' : ' + gap.toFixed(0) + ' s seulement entre deux navettes qui déposent');
    const limit = s.visit * 1.2 + 240;                // la plus longue durée accordée, puis l'activité en cours et le retour à la voiture
    if (oldest > limit * HZ) fail(name + ' : une visite dure ' + (oldest / HZ / 60).toFixed(0) + ' min');
    if (out > 15 * 60 * HZ) fail(name + ' : ' + (out / HZ / 60).toFixed(0) + ' min pour que tout le monde sorte');
  }
  print(bad ? bad + ' limite(s) dépassée(s)' : 'Les arrivées ne s’arrêtent jamais, et chacun rentre.');
  if (bad && globalThis.quit) quit(1);
})();
