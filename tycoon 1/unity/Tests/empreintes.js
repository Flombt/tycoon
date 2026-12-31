// Référence web des empreintes. Depuis « tycoon 1 » :
//   /System/Library/Frameworks/JavaScriptCore.framework/Versions/Current/Helpers/jsc unity/Tests/empreintes.js
load('tests/load.js'); load('js/config/prices.js');
const { FactorySession: G, Site } = Usine, Hz = G.Hz;
Usine.applyPrices(Site, Usine.Prices);
let h = 0;
const add = t => { for (let i = 0; i < t.length; i++) h = Math.imul(h ^ t.charCodeAt(i), 16777619) >>> 0; };
const vue = new DataView(new ArrayBuffer(8));
const bits = v => { vue.setFloat64(0, v === 0 ? 0 : v); return vue.getBigUint64(0).toString(16).padStart(16, '0'); };
const put = o => {
  if (o === null || o === undefined) add('null');
  else if (Array.isArray(o)) { add('['); o.forEach(put); add(']'); }
  else if (typeof o === 'object') { add('{'); for (const k of Object.keys(o).sort()) { add(k); put(o[k]); } add('}'); }
  else if (typeof o === 'number') add(bits(o));
  else if (typeof o === 'string') add('"' + o);
  else add(o ? 'true' : 'false');
};
const hex = v => v.toString(16).padStart(8, '0');
const mark = g => {
  h = 2166136261; put(JSON.parse(g.serialize())); const etat = h;
  h = 2166136261;
  const place = p => { p = p || { x: 0, z: 0, dx: 0, dz: 0 }; /* pas encore parti : zéros, comme en C# */ add(bits(p.x)); add(bits(p.z)); add(bits(p.dx)); add(bits(p.dz)); };
  for (const c of g.state.cars) place(g.placeCar(c, .37));
  for (const v of g.state.clients) place(g.placeClient(v, .37));
  return `${hex(etat)} ${hex(h)} ${g.coins} ${g.state.cars.length} ${g.state.clients.length}`;
};
const pas = (g, s) => { for (let i = s * Hz; i > 0; i--) g.step(); };
const achete = (g, k, i) => g.buy(g.quote(k, i));
const joue = (g, minutes) => {
  for (let s = 0; s < minutes * 60; s++) {
    pas(g, 1);
    achete(g, 'zone', g.state.zones); achete(g, 'parking', 0);
    for (let i = 0; i < g.n; i++) for (const k of ['level', 'speed', 'fare']) achete(g, k, i);
  }
};
const a = new G(Site, null);
for (let m = 0; m <= 30; m += 2) { print(`neuve ${m} ${mark(a)}`); pas(a, 120); }
let b = new G(Site, null, { unlimited: true });
for (let m = 1; m <= 8; m++) { joue(b, 1); if (m === 5) b.state.wallet.queue = 50; print(`achats ${m} ${mark(b)}`); }
b = new G(Site, JSON.parse(b.serialize()), { unlimited: true }); pas(b, 120); print(`reprise ${mark(b)}`);
b.startSeason(); print(`saison ${mark(b)}`);
joue(b, 3); print(`saison 3 ${mark(b)}`);
const c = G.complete(Site); print(`complete ${mark(c)}`);
pas(c, 600); print(`complete 10 ${mark(c)}`);
