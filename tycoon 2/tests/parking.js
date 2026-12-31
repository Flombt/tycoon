// Une voiture prête ne retient jamais les autres : sh tests/run.sh parking [tirage] [minutes]
// 1. Parc complet, dernier niveau de parking, quatre tirages. 2. Les autres niveaux. 3. Toute la foule rentre d'un coup. 4. Toutes les voitures prêtes en même temps.
// Attente d'une voiture : de l'instant où tous ses passagers sont remontés jusqu'à sa marche arrière.
// Attente d'un piéton : de son arrivée au bord de la route jusqu'à son premier pas sur le passage.
(function () {
  'use strict';
  const S = T.Session, HZ = S.HZ, site = T.makeSite(), args = globalThis.arguments || [], only = +args[0] || 0, minutes = +args[1] || 15;
  const pad = (v, n) => String(v).padStart(n), SEEDS = only ? [only] : [2463534242, 77, 991, 31415];
  let bad = 0;
  const fail = what => { bad++; print('ÉCHEC   ' + what); };

  function watch(s, seconds, until) {
    const waits = [], since = new Map(), feet = [], kerb = new Map(), cars = s.state.nextCar, earned = s.state.earned;
    let least = 9, who = '', k = 0;
    for (; k < seconds * HZ && !(until && until()); k++) {
      s.step();
      const now = s.tick;
      for (const c of s.state.cars) {
        if (c.phase === 'garee' && c.toDrop === 0 && c.away === 0 && now > c.until + S.ticks(1.2)) { if (!since.has(c.id)) since.set(c.id, now); }
        else if (since.has(c.id)) { waits.push((now - since.get(c.id)) / HZ); since.delete(c.id); }
      }
      for (const v of s.waiting) if (!kerb.has(v.id)) kerb.set(v.id, v.since);
      for (const v of s.state.visitors) if (v.phase === 'parking' && v.since === now && kerb.has(v.id)) { feet.push((now - kerb.get(v.id)) / HZ); kerb.delete(v.id); }
      if (k % 5 === 0) { const c = s.clearance(now * S.STEP); if (c.gap < least) { least = c.gap; who = c.who; } }
    }
    for (const t of since.values()) waits.push((s.tick - t) / HZ);
    for (const t of kerb.values()) feet.push((s.tick - t) / HZ);
    const rank = list => { list.sort((a, b) => a - b); return q => list.length ? list[Math.min(list.length - 1, Math.floor(q * list.length))] : 0; }, at = rank(waits), on = rank(feet);
    return { n: waits.length, half: at(.5), most: at(.95), max: at(1), walkers: feet.length, step: on(.5), slow: on(.95), people: on(1), least, who, cars: (s.state.nextCar - cars) / k * HZ * 60, gain: (s.state.earned - earned) / k * HZ * 60, seconds: k / HZ };
  }
  const line = (name, r) => print(name + pad(r.n, 9) + pad(r.half.toFixed(1), 10) + pad(r.most.toFixed(1), 8) + pad(r.max.toFixed(1), 9) + pad(r.walkers, 9) + pad(r.step.toFixed(1), 10) + pad(r.slow.toFixed(1), 8) + pad(r.people.toFixed(1), 9) + pad(r.cars.toFixed(1), 14) + pad(Math.round(r.gain), 12) + pad(r.least.toFixed(2), 9));
  const full = (seed, level, cars) => {
    const st = S.complete(site, 0).state;
    st.seed = seed;
    st.parkingLevel = st.shuttleLevel = level;
    if (cars) { st.cars = cars; st.nextCar = cars.length; st.nextCarAt = 1e9; }
    return new S(site, st);
  };
  const head = '  départs   médiane    95 %  maximum  piétons   médiane    95 %  maximum  voitures/min  pièces/min  écart m';

  for (const seed of SEEDS) {
    print('tirage ' + seed + ' · attentes en secondes');
    print('niveau  ' + head);
    for (const level of [10, 8, 6, 4, 2, 1]) {
      const s = full(seed, level);
      for (let k = 0; k < 240 * HZ; k++) s.step();
      const r = watch(s, minutes * 60);
      line(pad(level, 6) + '    ', r);
      if (r.least < -.02) fail('contact : ' + r.who);
      if (r.max > 60) fail('niveau ' + level + ' : une voiture attend ' + r.max.toFixed(0) + ' s');
    }
    // La fin de journée : le parking se remplit sans pause, puis toute la foule rentre en même temps, à pied contre les voitures.
    const c = full(seed, 10), hurry = () => { if (c.state.nextCarAt > c.tick + 45) c.state.nextCarAt = c.tick + 45; };
    for (let k = 0; k < 300 * HZ; k++) { hurry(); c.step(); }
    for (const v of c.state.visitors) if (v.paid) v.wants = 0;
    const full40 = c.state.cars.length, e = watch(c, 600, () => { hurry(); return false; });
    line('foule     ', e);
    if (full40 < 30) fail('foule : ' + full40 + ' voitures seulement');
    if (e.least < -.02) fail('contact : ' + e.who);
    if (e.max > 90) fail('foule : une voiture attend ' + e.max.toFixed(0) + ' s');
    if (e.people > 60) fail('foule : un piéton attend ' + e.people.toFixed(0) + ' s');
    // Le pire moment : les quarante voitures sont prêtes au même instant.
    const s = full(seed, 10, site.parking.levels[9].places.map(id => ({ id: id + 1, stall: id, look: 0, group: 2, toDrop: 0, away: 0, trees: 0, phase: 'garee', since: 0, until: 0, nextDrop: 0 })));
    const r = watch(s, 900, () => s.state.cars.every(c => c.phase === 'part'));
    line('40 prêtes ', r);
    if (r.least < -.02) fail('contact : ' + r.who);
    if (r.max > 120) fail('la dernière des quarante attend ' + r.max.toFixed(0) + ' s');
  }
  print(bad ? bad + ' limite(s) dépassée(s)' : 'Aucune voiture ne retient les autres.');
  if (bad) quit(1);
})();
