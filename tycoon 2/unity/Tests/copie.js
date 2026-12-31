// Le témoin JavaScript de Copy.cs : jsc … copie.js -- etats | economie
(function () {
  'use strict';
  const S = T.Session, HZ = S.HZ, site = T.makeSite();
  if (globalThis.arguments[0] === 'economie') {
    T.jouer(site, 7, (t, n, s) => print(s.tick + ' ' + n.kind + ' ' + n.index + ' ' + n.level + ' ' + n.cost + ' ' + s.state.coins + ' ' + s.state.seed));
    return;
  }
  for (const seed of [2463534242, 77, 991]) {
    const s = new S(site), o = ['parking', 'zone', 'level', 'fare', 'speed'];
    s.state.seed = seed;
    for (let m = 0; m < 1200; m++) {
      for (let k = 0; k < 3 * HZ; k++) s.step();
      if (m % 20 === 0) print(s.write());
      for (let g = 0; g < 4; g++) {
        const kind = o[Math.floor(s.random() * 5)], i = kind === 'zone' ? s.state.zones : kind === 'parking' ? 0 : Math.floor(s.random() * site.facilities.length);
        const q = s.quote(kind, i);
        s.state.coins += 400;
        if (!q.reason) s.buy(q);
      }
    }
  }
  const full = S.complete(site, 0);
  for (let k = 0; k < 60; k++) { for (let i = 0; i < 300; i++) full.step(); print(full.write()); }
})();
