// Même liste que Meshes.cs, produite par le jeu web.
const N = v => { v = Math.round(v * 1e5) / 1e5; return String(v || 0); }, out = [];
const put = (name, k) => { print(`${name} ${k.n} ${k.i.length} ${N(k.alpha || 1)} ${k.flat ? 1 : 0} ${k.i.join(' ')}`); const v = k.v; for (let i = 0; i < v.length; i += 10) print(v.slice(i, i + 10).map(N).join(' ')); };
const D = O.DEFS, levels = { tower: [1, 2, 3, 4, 5, 6, 7, 8, 9, 10], gyro: [135, 160, 185], wreck: [0, 1, 2, 3, 4], rock: [0, 1, 2], lot: [0, 1, 2, 3, 4, 5, 6] };
for (const k of ['scanner', 'burner', 'crane', 'barge', 'pad', 'gantry', 'capsule']) levels[k] = [1, 2, 3, 4, 5];
for (const name in D) {
  if (/^(line|pane)\d/.test(name)) { for (let l = 1; l < 6; l++) put(`${name}:${l}`, D[name](l)); }
  else if (/^(deb|prod|find)\d/.test(name)) put(name, D[name](0));
  else for (const l of levels[name] || [0]) put(`${name}:${l}`, D[name](l));
}
["Orbitri", "Écume & Noël Ça", "WWWWWWWWWWWWWWWWWW", "zoé", "", "★", "0123456789-.,!?:", "+/#*()=%_'&Œß", "L’Étoile ñ ů"].forEach((name, i) => put("enseigne" + i, O.signKit(name)));
const plan = new O.Plan(O.SITE), S = O.SITE;
put('sol0', O.floorKit(O.shape([1, 0, 0, 0], -7, 7.4))); put('sol1', O.floorKit(O.shape([1, .4, 0, 0], -9.3, 9.1))); put('sol2', O.floorKit(O.shape([1, 1, 1, 1], -20.8, 17.4)));
for (let z = 0; z < 4; z++) { put('arrivee' + z, O.beltKit(plan.in, Math.min(plan.bay[z], plan.wreck) - 1.3, plan.inEnd[z], 1, S.belt.speed)); put('sortie' + z, O.beltKit(plan.out, plan.pad[Math.min(2, z)] - .9, plan.outEnd[z], -1, S.belt.outSpeed)); }
