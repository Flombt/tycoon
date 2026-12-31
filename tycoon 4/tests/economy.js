// Un joueur simulé : mesure le rythme d'une première génération. a[0] = touches par seconde.
const kps = +(arguments[0] || 4), s = new T.Session(T.Session.fresh(3)), log = [];
let gap = 0, longest = 0, last = 0, key = 0, over = 0;
const MAX = 3 * 3600;
for (let t = 0; t < MAX * T.HZ && !over; t++) {
  s.step();
  const sec = t / T.HZ, playing = kps && sec % 60 < 35;                  // frappe 35 s par minute
  if (playing && (key += kps / T.HZ) >= 1) { key -= 1; s.press(Math.random() < .8 ? s.word[s.state.typed] : null); }
  if (s.state.charge >= 100 && playing) s.startFrenzy();
  if (s.droneLeft > 0 && s.droneLeft < 20) s.openDrone();
  T.GOALS.forEach((_, k) => s.claim(k)); if (s.state.gems >= 10) s.openCrate();
  if (t % 15 === 0) {                                                    // meilleur temps de retour
    let best = null, score = Infinity;
    const consider = (q, gain) => { if (q.cost < 0 || /requise|maximum/.test(q.reason || '')) return; const w = Math.max(0, q.cost - s.state.coins) / s.rate + q.cost / gain; if (w < score) { score = w; best = q; } };
    const m = s.multiplier * s.state.halls / s.period;
    T.STATIONS.forEach((_, i) => { const l = s.state.stations[i], next = T.MILESTONES.find(x => x > l), q = s.quote('station', i);
      if (l && next - l <= 6) { let c = 0; for (let k = l; k < next; k++) c += s.levelCost(i, k); consider(Object.assign({}, q), (s.stationValue(i, next) - s.stationValue(i, l)) * m * q.cost / c); }
      consider(q, Math.max(1e-9, (s.stationValue(i, l + 1) - (l ? s.stationValue(i, l) : 0)) * m)); });
    consider(s.quote('cadence'), s.rate * (1 / T.CADENCE.ratio - 1)); const md = T.MODELS[s.state.model + 1]; if (md) consider(s.quote('model'), s.rate * (md.mult / T.MODELS[s.state.model].mult - 1)); consider(s.quote('halls'), s.rate / s.state.halls);
    if (best && best.available) { const o = s.opened; s.buy(best); longest = Math.max(longest, sec - last); last = sec;
      const note = best.kind === 'station' ? (best.level ? null : T.STATIONS[best.index].name) : best.kind === 'model' ? T.MODELS[s.state.model].name : best.kind === 'halls' ? 'Hall ' + s.state.halls : null;
      if (note) log.push((sec / 60).toFixed(1) + ' min  ' + note + '   (' + T.coins(s.rate) + '/s)'); }
  }
  if (s.platesReady) { over = sec; log.push((sec / 60).toFixed(1) + ' min  Génération prête, ' + s.platesReady + ' plaques'); }
  s.drain();
}
print(kps + ' touches/s'); print(log.join('\n')); print('attente la plus longue : ' + longest.toFixed(0) + ' s ; niveaux ' + s.state.stations + ' ; cadence ' + s.state.cadence + ' ; kits ' + Object.keys(s.state.kits).length);
