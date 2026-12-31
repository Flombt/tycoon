// Mesure des sons : crête, durée utile, centre de gravité spectral des 60 premières ms.
let bad = 0;
function centroid(d) { const N = 2048; let num = 0, den = 0; for (let k = 2; k < 420; k++) { const w = 2 * Math.PI * k / N; let re = 0, im = 0; for (let i = 0; i < N; i++) { const v = (d[i] || 0) * (.5 - .5 * Math.cos(2 * Math.PI * Math.min(i + N / 2, N) / N)); re += v * Math.cos(w * i); im -= v * Math.sin(w * i); } const p = re * re + im * im; num += p * k * T.SR / N; den += p; } return num / den; }
function look(name, d) { let peak = 0, sum = 0; for (const v of d) { if (v !== v) { print('NaN ' + name); bad++; return 0; } peak = Math.max(peak, Math.abs(v)); sum += v; } let end = d.length; while (end && Math.abs(d[end - 1]) < peak * .02) end--;
  const c = centroid(d); print(name.padEnd(18) + ' crête ' + peak.toFixed(2) + '  ' + (end / T.SR * 1000).toFixed(0).padStart(5) + ' ms  centre ' + c.toFixed(0).padStart(5) + ' Hz');
  if (peak > .93 || peak < .05 || Math.abs(d[d.length - 1]) > .002 || Math.abs(sum / d.length) > .02) { print('   ^ à revoir'); bad++; } return c; }
const c = {}; for (const k of T.KITS) { c[k.id] = look(k.id, T.keySound(k.son, 1, false)); }
look('creme espace', T.keySound(T.KITS[0].son, 1.7, false)); look('creme remontée', T.keySound(T.KITS[0].son, 1, true));
if (!(c.miel < c.creme && c.creme < c.ardoise && c.creme < 420)) { print('le thock doit rester grave et les kits se distinguer'); bad++; }
for (const n in T.SOUNDS) look(n, T.SOUNDS[n][3]());
print(bad ? bad + ' son(s) à revoir' : 'tous les sons sont propres'); if (bad) quit(1);
