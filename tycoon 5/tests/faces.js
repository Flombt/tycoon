// Deux faces confondues, de couleurs différentes, scintillent dès que la vue bouge. Pour chaque modèle : les triangles parallèles à moins de 1 mm
// qui se recouvrent et que la caméra du jeu peut voir, dans les quatre orientations possibles. Méthode reprise de tycoon 2.
(function () {
  const GAP = .001, AREA = 4e-4, PITCH = 46 * Math.PI / 180, YAW = -11.5 * Math.PI / 180;
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], less = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  // vers la caméra, pour un modèle tourné d'un quart de tour à chaque fois
  const base = [Math.sin(YAW) * Math.cos(PITCH), Math.sin(PITCH), -Math.cos(YAW) * Math.cos(PITCH)], EYES = [[base[0], base[2]], [base[2], -base[0]], [-base[0], -base[2]], [-base[2], base[0]]].map(([x, z]) => [x, base[1], z]);
  const seen = (p, faces, eye) => !faces.some(({ a, b, c }) => {
    const e = less(b, a), f = less(c, a), h = cross(eye, f), det = dot(e, h); if (Math.abs(det) < 1e-9) return false;
    const o = less(p, a), u = dot(o, h) / det, q = cross(o, e), v = dot(eye, q) / det; return u >= 0 && v >= 0 && u + v <= 1 && dot(f, q) / det > GAP * 2;
  });
  function common(t, u) {
    const n = t.n, e1 = cross(Math.abs(n[0]) > .7 ? [0, 1, 0] : [1, 0, 0], n), l = Math.hypot(...e1), x = e1.map(k => k / l), y = cross(n, x), flat = p => [dot(p, x), dot(p, y)];
    const size = q => q.reduce((s, p, i) => { const r = q[(i + 1) % q.length]; return s + p[0] * r[1] - r[0] * p[1]; }, 0) / 2, cut = [u.a, u.b, u.c].map(flat); let left = [t.a, t.b, t.c].map(flat);
    if (size(cut) < 0) cut.reverse();
    cut.forEach((A, i) => {
      const B = cut[(i + 1) % 3], side = p => (B[0] - A[0]) * (p[1] - A[1]) - (B[1] - A[1]) * (p[0] - A[0]), next = [];
      left.forEach((p, j) => { const q = left[(j + 1) % left.length], s = side(p), r = side(q); if (s >= 0) next.push(p); if (s * r < 0) next.push([p[0] + (q[0] - p[0]) * s / (s - r), p[1] + (q[1] - p[1]) * s / (s - r)]); }); left = next;
    });
    if (left.length < 3) return [0]; const m = [0, 1].map(k => left.reduce((s, p) => s + p[k], 0) / left.length); return [Math.abs(size(left)), [0, 1, 2].map(k => x[k] * m[0] + y[k] * m[1] + n[k] * t.d)];
  }
  const flicker = k => {
    const faces = [], planes = new Map(), v = k.v, at = i => [v[i * 10], v[i * 10 + 1], v[i * 10 + 2]];
    for (let i = 0; i < k.i.length; i += 3) {
      const a = at(k.i[i]), b = at(k.i[i + 1]), c = at(k.i[i + 2]), w = cross(less(b, a), less(c, a)), s = Math.hypot(...w); if (s < 1e-7) continue;
      const g = k.i[i] * 10, vn = [v[g + 3], v[g + 4], v[g + 5]], n = w.map(q => q / s * (dot(w, vn) < 0 ? -1 : 1)), t = { a, b, c, n, d: dot(n, a), tint: [v[g + 6], v[g + 7], v[g + 8]], near: [] }; faces.push(t);
      const key = n.map(q => Math.round(q * 50)).join() + '|', z = Math.round(t.d / GAP);
      for (const j of [z - 1, z, z + 1]) for (const u of planes.get(key + j) || []) if (Math.abs(u.d - t.d) < GAP && Math.hypot(...less(u.tint, t.tint)) > .03) t.near.push(u);
      if (!planes.has(key + z)) planes.set(key + z, []); planes.get(key + z).push(t);
    }
    let worst = [0]; for (const t of faces) for (const u of t.near) { const [area, p] = common(t, u); if (area > worst[0] && area > AREA && EYES.some(e => dot(t.n, e) > .05 && seen(p, faces, e))) worst = [area, p, Math.abs(t.d - u.d)]; }
    return worst;
  };
  let bad = 0, all = 0; const put = (name, k) => { all++; const w = flicker(k); if (w[0]) { bad++; print(`${name} : ${(w[0] * 1e4).toFixed(0)} cm² en ${w[1].map(x => x.toFixed(2))}, écart ${(w[2] * 1000).toFixed(1)} mm`); } };
  const D = O.DEFS, levels = { tower: [1, 2, 3, 4, 5, 6, 7, 8, 9, 10], gyro: [135, 160, 185], wreck: [0, 1, 2, 3, 4] }; for (const k of ['scanner', 'burner', 'crane', 'barge', 'pad', 'gantry', 'capsule']) levels[k] = [1, 2, 3, 4, 5];
  for (const name in D) if (/^(line|pane)\d/.test(name)) for (let l = 1; l < 6; l++) put(`${name}:${l}`, D[name](l)); else if (/^(deb|prod|find)\d/.test(name)) put(name, D[name](0)); else for (const l of levels[name] || [0]) put(`${name}:${l}`, D[name](l));
  const plan = new O.Plan(O.SITE), S = O.SITE; put('sol0', O.floorKit(O.shape([1, 0, 0, 0], -7, 7.4))); put('sol2', O.floorKit(O.shape([1, 1, 1, 1], -20.8, 17.4)));
  for (let z = 0; z < 4; z++) { put('arrivee' + z, O.beltKit(plan.in, Math.min(plan.bay[z], plan.wreck) - 1.3, plan.inEnd[z], 1, S.belt.speed)); put('sortie' + z, O.beltKit(plan.out, plan.pad[Math.min(2, z)] - .9, plan.outEnd[z], -1, S.belt.outSpeed)); }
  print(`${all} modèles, ${bad} avec des faces qui scintillent`); if (bad) throw new Error('faces confondues');
})();
