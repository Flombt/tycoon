// Début de partie, arrivées et séjour : ce que voit une personne qui arrive, puis trente minutes sans elle.
(function () {
  const neuve = (seed = 3) => new T.Session(T.Session.fresh(seed));
  const run = (s, sec, each) => { for (let i = 0; i < sec * T.HZ; i++) { s.step(); const t = (i + 1) / T.HZ, e = s.drain(); if (each) each(t, e, s); } };
  const s1 = x => x.toFixed(2);
  // première image, première matière, première vente
  { const s = neuve(); print('au départ : ' + s.items.length + ' clavier, jauge du moule à ' + Math.round(Math.max(0, s.halls[0]) * 100) + ' %, ' + s.state.total + ' pièce gagnée');
    let born = 0, land = 0, sale = 0; run(s, 20, (t, e) => { for (const x of e) { if (x.type === 'spawn') born = born || t; if (x.type === 'part' && x.station === 0) land = land || t; if (x.type === 'sell') sale = sale || t; } });
    print('premier boîtier : sort du moule à ' + s1(born) + ' s, posé à ' + s1(land) + ' s, vendu à ' + s1(sale) + ' s'); }
  // sans achat, et avec le premier achat proposé dès qu'il est payable, sans une seule frappe
  for (const end of [60, 180]) {
    const out = [0, 1, 2].map(kind => { const s = neuve(); let bought = [], sold = 0, spent = 0; run(s, end, (t, e) => { for (const x of e) if (x.type === 'sell') sold++; const q = kind === 1 ? s.quote('station', 0) : s.opened < 2 ? s.quote('station', s.opened) : null; if (kind && bought.length < 1 && q && q.available) { spent += q.cost; s.buy(q); s.drain(); bought.push(t); } }); return { total: s.state.total, coins: s.state.coins, bought, sold, spent, rate: s.rate }; });
    print('à ' + end + ' s, sans frappe : ' + ['sans achat', 'moulage niveau 2', 'circuit'].map((n, i) => n + ' ' + out[i].total + ' gagnées (' + out[i].sold + ' ventes' + (i ? ', acheté à ' + (out[i].bought.length ? s1(out[i].bought[0]) : '—') + ' s, ' + out[i].spent + ' pièces' : '') + ')').join(' ; ')); }
  // prix des achats proposés, en ventes de clavier
  { const s = neuve(), v = () => s.itemValue({ parts: (1 << s.opened) - 1, model: s.state.model, gold: false }); print('une vente rapporte ' + v() + ' ; premiers prix : ' + [s.quote('station', 0), s.quote('station', 1), s.quote('cadence')].map(q => q.cost + ' (' + (q.cost / v()).toFixed(0) + ' ventes)').join(', ')); }
  // trente minutes sans personne : jamais plus de 45 s sans arrivée ni sans vente, aucun clavier sans fin
  const levels = [[1, [1, 0, 0, 0, 0, 0, 0, 0], 0, 0, 1], [2, [10, 5, 0, 0, 0, 0, 0, 0], 2, 0, 1], [3, [25, 20, 10, 1, 0, 0, 0, 0], 4, 1, 1], [5, [50, 45, 40, 30, 20, 1, 0, 0], 8, 3, 2], ['max', [400, 400, 400, 400, 400, 400, 400, 400], 14, 5, 3]];
  for (const [name, st, cad, model, halls] of levels) for (const seed of name === 'max' ? [3, 77] : [3]) {
    const f = T.Session.fresh(seed); f.stations = st; f.cadence = cad; f.model = model; f.halls = halls; const s = new T.Session(f); let born = 0, sale = 0, g1 = 0, g2 = 0, age = 0, most = 0;
    run(s, 1800, (t, e) => { if (t === 900 && s.opened < 8) { s.state.coins += 1e15; s.buy(s.quote('station', s.opened)); } for (const x of e) { if (x.type === 'spawn') { g1 = Math.max(g1, t - born); born = t; } if (x.type === 'sell') { g2 = Math.max(g2, t - sale); sale = t; age = Math.max(age, x.item.age); } } most = Math.max(most, s.items.length); });
    print('niveau ' + name + ', graine ' + seed + ' : ' + s1(Math.max(g1, 1800 - born)) + ' s au plus sans arrivée, ' + s1(Math.max(g2, 1800 - sale)) + ' s sans vente, un clavier reste ' + s1(age) + ' s, ' + most + ' à la fois'); }
})();
