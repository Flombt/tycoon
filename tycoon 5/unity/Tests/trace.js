// Même parcours que Trace.cs, joué par le jeu web.
const S = O.SITE, HZ = O.HZ, mark = (name, g) => print(`${name} ${g.state.tick} ${g.state.coins} ${g.state.seed} ${O.crc(JSON.stringify(g.state))}`);
const p = new O.Plan(S);
print('plan ' + O.crc([...p.in.l, p.out.length, p.scan, p.wreck, p.line[0].s, p.line[0].yaw, p.line[6].s, p.line[6].u, p.line[6].yaw].join(' ')));
const g = new O.Session(S);
mark('neuve', g); print(JSON.stringify(g.state));
g.state.coins = 1e9; let seed = 5;
for (let k = 0; k < 400; k++) {
  const b = g.best; if (!b.length) break;
  g.buy(b[(seed = seed * 16807 % 2147483647) % b.length]);
  if (k % 40 === 10) { g.state.wallet.offer = true; g.callWreck(); }
  for (let i = 0; i < 14 * HZ; i++) {
    g.step();
    if (i % 90 === 0) { const it = g.state.belt.find(x => x.k); if (it) g.salvage(it.id); }
    if (i % HZ === 0) O.Wallet.second(g.state.wallet, 1800000000 + Math.floor(g.state.tick / HZ));
  }
  g.events.length = 0; mark('achat ' + k, g);
}
print(JSON.stringify(g.state));
g.leave(); mark('orbite', g);
for (let i = 0; i < 300 * HZ; i++) g.step();
mark('plus tard', g);
print(`absence ${g.absence(1800000000)} ${g.absence(1800005000)}`); mark('absence', g);
for (let n = 0; n < 4; n++) mark('complete ' + n, O.Session.complete(S, n));
