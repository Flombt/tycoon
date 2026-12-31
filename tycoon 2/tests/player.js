// Joueur automatique : il achète ce qui rapporte le plus vite, comme `usine/economie.py` dans le kit.
// Chargé par tests/run.sh avant chaque épreuve.
(function () {
  'use strict';
  const S = T.Session, HZ = S.HZ;

  // La valeur d'un achat : ce qu'il ajoute par minute, limité par la foule réelle.
  function best(s) {
    const list = [], st = s.state, site = s.site;
    const add = (o, gain) => { if (!o.max && (!o.reason || o.reason === 'Solde insuffisant')) list.push({ o, value: gain / o.cost }); };
    const people = Math.max(3, s.salesPerMinute(s.gate));
    site.facilities.forEach((f, i) => {
      const k = st.facilities[i];
      if (f.zone >= st.zones || k.finishAt) return;
      if (k.level === 0) { add(s.quote('level', i), people * f.fare * .5 + f.fare * 2); return; }
      const now = s.now(i), sales = s.salesPerMinute(i), busy = sales / Math.max(.1, now.perMinute);
      const a = s.preview(i, k.level + 1 > f.levels.length ? k.level : k.level + 1, k.speed, k.fare), b = s.preview(i, k.level, k.speed + 1, k.fare), c = s.preview(i, k.level, k.speed, k.fare + 1);
      const room = Math.max(.12, busy);
      add(s.quote('fare', i), sales * (c.fare - now.fare));
      if (k.speed <= f.speedCosts.length) add(s.quote('speed', i), (b.perMinute - now.perMinute) * now.fare * room * room);
      add(s.quote('level', i), sales * (a.fare - now.fare) + (a.perMinute - now.perMinute) * a.fare * room * room + sales * 1.5);
    });
    const p = s.quote('parking', 0);
    const full = st.cars.length / site.parking.levels[st.parkingLevel - 1].stalls;
    add(p, s.incomePerMinute * .35 * full * full);
    const z = s.quote('zone', st.zones);
    if (!z.max && !z.reason) return z;
    if (!z.max && z.reason === 'Solde insuffisant' && st.coins > z.cost * .5) return z;
    list.sort((x, y) => y.value - x.value);
    return list.length ? list[0].o : null;
  }

  T.jouer = function (site, hours, log) {
    const s = new S(site), r = { first: 0, three: 0, wait: 0, late: 0, zone: [], done: 0, buys: 0, min: {} };
    let start = s.tick, affordable = s.tick;
    const t = () => (s.tick - start) / HZ;
    const end = start + hours * 3600 * HZ;
    // Ce que ressent quelqu'un qui joue : depuis combien de temps rien n'est achetable ?
    const possible = () => ['level', 'speed', 'fare'].some(k => site.facilities.some((f, i) => !s.quote(k, i).reason)) || !s.quote('parking', 0).reason || !s.quote('zone', s.state.zones).reason;
    while (s.tick < end) {
      for (let k = 0; k < 20; k++) s.step();
      if (possible()) affordable = s.tick;
      const dry = (s.tick - affordable) / HZ;
      if (t() < 600) r.wait = Math.max(r.wait, dry); else r.late = Math.max(r.late, dry);
      let any = false;
      for (let g = 0; g < 4; g++) {
        const o = best(s);
        if (!o) break;
        const n = s.quote(o.kind, o.index);
        if (n.reason) break;
        s.buy(n);
        any = true;
        r.buys++;
        if (!r.first) r.first = t();
        if (t() < 180) r.three++;
        if (n.kind === 'zone') { r.zone.push(Math.round(t() / 6) / 10); }
        if (log) log(t(), n, s);
      }
      const m = Math.floor(t() / 60);
      if ([3, 10, 20, 30, 60, 90, 120, 180, 240, 300].includes(m) && !r.min[m]) r.min[m] = Math.round(s.incomePerMinute) + '/min, ' + s.state.visitors.length + ' pers., parking ' + s.state.parkingLevel + ', ' + s.openCount + ' bât., note ' + (s.state.rating * 5).toFixed(1) + ', refus ' + s.state.lost;
      if (!best(s) && s.state.zones === site.zones.length && s.state.facilities.every(f => !f.finishAt)) { r.done = t() / 3600; break; }
    }
    r.session = s;
    return r;
  };
})();
