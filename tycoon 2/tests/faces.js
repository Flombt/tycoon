// Deux faces confondues, de couleurs différentes, scintillent dès que la carte bouge. Pour chaque modèle : les faces parallèles à moins
// de 6 mm qui se recouvrent, et que la caméra du jeu peut voir. Chargé par tests/page.js, qui appelle T.confondues(sommets).
// T.suspendus(sommets) compte les pièces qui ne touchent ni le sol ni une autre pièce posée ; une ampoule de guirlande peut pendre.
(function () {
  'use strict';
  const GAP = .006, PITCH = 46 * Math.PI / 180, YAW = -11.5 * Math.PI / 180, EYE = [-Math.sin(YAW) * Math.cos(PITCH), Math.sin(PITCH), -Math.cos(YAW) * Math.cos(PITCH)];
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], less = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  // Rien d'autre du modèle ne se trouve entre ce point et la caméra.
  function seen(p, faces) {
    for (const { a, b, c } of faces) {
      const e = less(b, a), f = less(c, a), h = cross(EYE, f), det = dot(e, h);
      if (Math.abs(det) < 1e-9) continue;
      const o = less(p, a), u = dot(o, h) / det, q = cross(o, e), v = dot(EYE, q) / det;
      if (u >= 0 && v >= 0 && u + v <= 1 && dot(f, q) / det > GAP * 2) return false;
    }
    return true;
  }
  // L'aire commune à deux triangles du même plan, et son milieu.
  function common(t, u) {
    const n = t.n, e1 = cross(Math.abs(n[0]) > .7 ? [0, 1, 0] : [1, 0, 0], n), l = Math.hypot(...e1), x = e1.map(k => k / l), y = cross(n, x), flat = p => [dot(p, x), dot(p, y)];
    const size = q => q.reduce((s, p, i) => { const r = q[(i + 1) % q.length]; return s + p[0] * r[1] - r[0] * p[1]; }, 0) / 2;
    let left = [t.a, t.b, t.c].map(flat);
    const cut = [u.a, u.b, u.c].map(flat);
    if (size(cut) < 0) cut.reverse();
    cut.forEach((A, i) => {
      const B = cut[(i + 1) % 3], side = p => (B[0] - A[0]) * (p[1] - A[1]) - (B[1] - A[1]) * (p[0] - A[0]), next = [];
      left.forEach((p, j) => { const q = left[(j + 1) % left.length], s = side(p), r = side(q); if (s >= 0) next.push(p); if (s * r < 0) next.push([p[0] + (q[0] - p[0]) * s / (s - r), p[1] + (q[1] - p[1]) * s / (s - r)]); });
      left = next;
    });
    if (left.length < 3) return [0];
    const m = [0, 1].map(k => left.reduce((s, p) => s + p[k], 0) / left.length);
    return [Math.abs(size(left)), [0, 1, 2].map(k => x[k] * m[0] + y[k] * m[1] + n[k] * t.d)];
  }
  T.confondues = v => {
    const faces = [], planes = new Map();
    for (let i = 0; i < v.length; i += 30) {
      const p = k => [v[i + k * 10], v[i + k * 10 + 1], v[i + k * 10 + 2]], n = [v[i + 3], v[i + 4], v[i + 5]], t = { a: p(0), b: p(1), c: p(2), n, d: dot(n, p(0)), tint: [v[i + 6], v[i + 7], v[i + 8]] };
      faces.push(t);
      if (dot(n, EYE) < .05) continue;
      const key = n.map(k => Math.round(k * 50)).join() + '|', at = Math.round(t.d / GAP);
      for (const k of [at - 1, at, at + 1]) for (const u of planes.get(key + k) || []) if (Math.abs(u.d - t.d) < GAP && Math.hypot(...less(u.tint, t.tint)) > .03) (t.near = t.near || []).push(u);
      if (!planes.has(key + at)) planes.set(key + at, []);
      planes.get(key + at).push(t);
    }
    let worst = 0;
    for (const t of faces) for (const u of t.near || []) { const [area, at] = common(t, u); if (area > worst && seen(at, faces)) worst = area; }
    return worst;
  };
  T.suspendus = v => {
    const n = v.length / 30, up = [], root = i => { while (up[i] !== i) i = up[i] = up[up[i]]; return i; }, seenAt = new Map(), parts = new Map();
    for (let t = 0; t < n; t++) {
      up[t] = t;
      for (let k = 0; k < 3; k++) { const o = t * 30 + k * 10, key = v[o].toFixed(3) + ',' + v[o + 1].toFixed(3) + ',' + v[o + 2].toFixed(3); if (seenAt.has(key)) up[root(t)] = root(seenAt.get(key)); else seenAt.set(key, t); }
    }
    for (let t = 0; t < n; t++) {
      const r = root(t);
      if (!parts.has(r)) parts.set(r, { a: [1e9, 1e9, 1e9], b: [-1e9, -1e9, -1e9] });
      const p = parts.get(r);
      for (let k = 0; k < 3; k++) for (let d = 0; d < 3; d++) { const q = v[t * 30 + k * 10 + d]; p.a[d] = Math.min(p.a[d], q); p.b[d] = Math.max(p.b[d], q); }
    }
    const all = [...parts.values()], held = new Set(all.filter(p => p.a[1] < .09)), open = [...held];
    while (open.length) { const p = open.pop(); for (const q of all) if (!held.has(q) && [0, 1, 2].every(d => q.a[d] <= p.b[d] + .03 && q.b[d] >= p.a[d] - .03)) { held.add(q); open.push(q); } }
    return all.filter(p => !held.has(p) && Math.max(...p.b.map((q, d) => q - p.a[d])) > .22).length;
  };
})();
