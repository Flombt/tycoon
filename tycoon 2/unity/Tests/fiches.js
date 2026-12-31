// Le témoin JavaScript de Sheets.cs : textes, boutons et jauges de chaque fiche, à plusieurs moments d'une partie.
(function () {
  'use strict';
  const S = T.Session, site = T.makeSite(), out = [];
  const flat = h => h.replace(/<svg.*?<\/svg>/g, ' ').replace(/<br>/g, ' ').replace(/<[^>]*>/g, ' ').replace(/&amp;/g, '&').replace(/[ \n]+/g, ' ').trim();
  const all = (g, ui) => {
    const s = g.session, page = (name, arg) => {
      const p = T.PAGES[name](g, arg, ui), acts = [...p.html.matchAll(/data-(?:act|set)="([^"]*)"/g)].map(m => ' ' + m[1]).join(''), bars = [...p.html.matchAll(/width:(\d+)%/g)].map(m => ' ' + m[1]).join('');
      out.push(name + ' ' + (arg || 0) + ' « ' + p.title + ' » ' + flat(p.html) + ' |' + acts + ' |' + bars);
    };
    for (const c of ['level', 'speed', 'fare']) { ui.choice = c; site.facilities.forEach((f, i) => { if (f.zone < s.state.zones) page('batiment', i); }); }
    ui.choice = 'level';
    ui.quote = s.quoteBoost();
    for (const p of ['parking', 'parc', 'carnet', 'saison', 'double', 'flocons', 'traineau', 'chorale', 'retour', 'reglages', 'effacer', 'aide']) page(p, 0);
  };
  const settings = { musique: 40, effets: 70, calme: false, grand: false, neige: true };
  const s = new S(site), g = { session: s, settings, profile: 'normale' };
  for (let k = 0; k < 1500 * 30; k++) {
    s.step();
    if (k % 60 === 0) {
      const kind = ['parking', 'zone', 'level', 'level', 'speed', 'fare'][Math.floor(s.random() * 6)], i = kind === 'zone' ? s.state.zones : kind === 'parking' ? 0 : Math.floor(s.random() * site.facilities.length), q = s.quote(kind, i);
      s.state.coins += 400 + k * .05;
      if (!q.reason && !q.max) s.buy(q);
    }
    if (k === 9000) { for (let n = 0; n < 400; n++) s.state.wallet.playedSecond(86400 * 20000 + n); s.buyBoost(s.quoteBoost()); }
    if (k === 15000) s.state.wallet.rememberReturn(12345, 5400);
    if (k % 2250 === 7) all(g, {});
  }
  const c = S.complete(site);
  c.unlimited = true;
  all({ session: c, settings, profile: 'essai' }, {});
  for (const v of [0, 7, 999, 1000, 12345, 99999, 100000, 123456, 999999, 1e6, 1234567, 12345678, 123456789, 1e9, 1.5e9, 98765432109, 7e11]) out.push(T.format.nombre(v) + ' · ' + T.format.un(v / 7) + ' · ' + T.format.duree(v / 3));
  print(out.join('\n'));
})();
