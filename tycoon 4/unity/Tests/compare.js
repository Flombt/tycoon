// Côté web de compare.sh : chargé par jsc après site.js, base.js, session.js et synth.js. N'écrit rien dans le jeu.
const what = arguments[0];
const R = d => { let [m, e] = d.toExponential(15).split('e'); return m + 'E' + e[0] + e.slice(1).padStart(3, '0'); };
if (what === 'costs') {
  const s = new T.Session(T.Session.fresh(1)), o = [];
  for (let i = 0; i < 8; i++) for (let l = 1; l <= 600; l++) o.push(R(s.levelCost(i, l)));
  for (let k = 0; k < T.CADENCE.max; k++) { s.state.cadence = k; o.push(R(s.quote('cadence').cost) + ' ' + R(s.period)); }
  for (const d of T.stationAt) o.push(R(d));
  for (let d = -3; d < 90; d += .37) { const p = T.route.at(d); o.push(R(p[0]) + ' ' + R(p[1]) + ' ' + R(T.route.yaw(d))); }
  for (let n = 1; n < 1e40; n *= 3.7) o.push(T.coins(n) + ' ' + (n < 1e15 ? (n / 7).toFixed(1) + ' ' + T.decimal(n / 16, 2) : ''));
  print(o.join('\n'));
} else if (what === 'samples') {
  const out = (name, d) => { const o = ['# ' + name + ' ' + d.length]; for (const v of d) o.push(Math.floor(v * 1e6 + .5)); print(o.join('\n')); };
  const seed = () => { const r = T.random(99); Math.random = () => r.next(); };
  for (const k of T.KITS) for (const size of [1, 1.7]) for (const up of [false, true]) { seed(); out(k.id + size + (up ? 'True' : 'False'), T.keySound(k.son, size, up)); }
  for (const n in T.SOUNDS) { seed(); out(n, T.SOUNDS[n][3]()); }
}
