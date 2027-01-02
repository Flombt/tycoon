// Trajets : trottoirs pour les piétons, voies orientées pour les véhicules.
// Équivalent de Core/Network.cs et Runtime/RoadPath.cs.
(function (T) {
  'use strict';
  const { A, B, C, D, Z0, S1, S2, TROTTOIR: TR, POCHE } = T.SITE.axes;

  // ------------------------------------------------------------------ lignes
  // Un trajet est une liste plate [x, z, x, z…] : il se range tel quel dans la sauvegarde.
  // Longueur et dernier tronçon sont gardés sur le tableau : ils ne vont pas dans la sauvegarde.
  function longueur(p) {
    if (p.l !== undefined && p.n === p.length) return p.l;
    let l = 0;
    for (let i = 2; i < p.length; i += 2) l += Math.hypot(p[i] - p[i - 2], p[i + 1] - p[i - 1]);
    p.l = l; p.n = p.length;
    return l;
  }
  // Position et direction à une distance donnée. `out` évite d'allouer à chaque image.
  function situer(p, s, out) {
    const n = p.length;
    let i = 2, base = 0;
    if (p.k && p.kn === n && s >= p.kb) { i = p.k; base = p.kb; }
    for (; i < n; i += 2) {
      const dx = p[i] - p[i - 2], dz = p[i + 1] - p[i - 1], l = Math.sqrt(dx * dx + dz * dz);
      if (l < 1e-6) continue;
      if (s - base <= l || i === n - 2) {
        const t = Math.max(0, Math.min(1, (s - base) / l));
        out.x = p[i - 2] + dx * t; out.z = p[i - 1] + dz * t;
        out.dx = dx / l; out.dz = dz / l;
        p.k = i; p.kb = base; p.kn = n;
        return out;
      }
      base += l;
    }
    out.x = p[0]; out.z = p[1]; out.dx = 0; out.dz = 1;
    return out;
  }
  function net(p) {                                  // retire les points confondus
    const r = [p[0], p[1]];
    for (let i = 2; i < p.length; i += 2)
      if (Math.hypot(p[i] - r[r.length - 2], p[i + 1] - r[r.length - 1]) > .03) r.push(+p[i].toFixed(2), +p[i + 1].toFixed(2));
    if (r.length < 4) r.push(r[0], r[1] + .01);
    return r;
  }

  // ------------------------------------------------------------------ piétons
  const noeuds = [], aretes = [], cle = new Map();
  function noeud(x, z) {
    const k = x.toFixed(1) + '/' + z.toFixed(1);
    if (!cle.has(k)) { cle.set(k, noeuds.length); noeuds.push({ x, z, liens: [] }); }
    return cle.get(k);
  }
  // Une bande droite de trottoir. Les accès des bâtiments s'y raccordent ensuite.
  const bandes = [];
  const bande = (x0, z0, x1, z1, q, passage) => bandes.push({ x0, z0, x1, z1, q, passage, points: [[x0, z0], [x1, z1]] });

  const nord = Z0 - 7.2, sud = Z0 + 5.6;             // trottoirs du boulevard
  // tour de l'îlot central, puis façades des îlots voisins, quartier par quartier
  bande(A - TR, nord, A + TR, nord, 0, true); bande(A + TR, nord, B - TR, nord, 0); bande(B - TR, nord, B + TR, nord, 0, true);
  bande(-56, nord, A - TR, nord, 0); bande(B + TR, nord, 55.6, nord, 1);
  bande(A + TR, nord, A + TR, S1 + TR, 0); bande(B - TR, nord, B - TR, S1 + TR, 0);
  bande(A + TR, S1 + TR, B - TR, S1 + TR, 0);
  bande(A - TR, nord, A - TR, S1 + TR, 0); bande(A - TR, S1 + TR, A + TR, S1 + TR, 0, true);
  bande(A + TR, S1 + TR, A + TR, S1 - TR, 0, true); bande(B - TR, S1 + TR, B - TR, S1 - TR, 0, true);
  bande(A + TR, S1 - TR, B - TR, S1 - TR, 0);
  bande(0, nord, 0, sud, 0, true);
  // le passage entre l'agence et le notaire, puis la traversée vers la rue des Tilleuls
  bande(6.2, nord, 6.2, S1 + TR, 0); bande(6.2, S1 + TR, 6.2, S1 - TR, 0, true);
  // Les Jardins
  bande(B + TR, nord, B + TR, S1 + TR, 1); bande(B - TR, S1 + TR, B + TR, S1 + TR, 1, true); bande(B + TR, S1 + TR, D - TR, S1 + TR, 1);
  bande(B - TR, S1 - TR, B + TR, S1 - TR, 1, true); bande(B + TR, S1 - TR, D - TR, S1 - TR, 1); bande(B + TR, S1 + TR, B + TR, S1 - TR, 1, true);
  bande(D - TR, nord, D - TR, S1 + TR, 1); bande(D - TR, S1 + TR, D - TR, S1 - TR, 1, true);
  bande(B + TR, -7, D - TR, -7, 1);
  // Le Lac
  bande(A - TR, S1 - TR, A + TR, S1 - TR, 2, true); bande(A - TR, S1 + TR, A - TR, S1 - TR, 2, true);
  bande(C + TR, S1 - TR, A - TR, S1 - TR, 2); bande(C + TR, S1 + TR, A - TR, S1 + TR, 2); bande(C + TR, S1 + TR, C + TR, S1 - TR, 2, true);
  bande(C + TR, nord, C + TR, S1 + TR, 2); bande(C - TR, nord, C + TR, nord, 2, true); bande(C - TR, S1 + TR, C + TR, S1 + TR, 2, true);
  bande(C - TR, nord, C - TR, -31, 2);
  bande(C + TR, S1 - TR, C + TR, -40.8, 2); bande(C + TR, -40.8, A - TR, -40.8, 2); bande(A - TR, S1 - TR, A - TR, -40.8, 2);
  // Les Hauteurs
  bande(A + TR, S1 - TR, A + TR, S2 + TR, 3); bande(B - TR, S1 - TR, B - TR, S2 + TR, 3); bande(A + TR, S2 + TR, B - TR, S2 + TR, 3);
  bande(A + TR, S2 + TR, A + TR, S2 - TR, 3, true); bande(B - TR, S2 + TR, B - TR, S2 - TR, 3, true); bande(A + TR, S2 - TR, B - TR, S2 - TR, 3);
  bande(B - TR, S2 - TR, B + TR, S2 - TR, 3, true); bande(B + TR, S2 - TR, D - TR, S2 - TR, 3);
  bande(B + TR, S1 - TR, B + TR, S2 + TR, 3); bande(B - TR, S2 + TR, B + TR, S2 + TR, 3, true); bande(B + TR, S2 + TR, B + TR, S2 - TR, 3, true);

  function raccorder(x, z) {
    let mieux = null, dist = .3;
    for (const b of bandes) {
      const lx = b.x1 - b.x0, lz = b.z1 - b.z0, l2 = lx * lx + lz * lz;
      const t = Math.max(0, Math.min(1, ((x - b.x0) * lx + (z - b.z0) * lz) / l2));
      const d = Math.hypot(b.x0 + lx * t - x, b.z0 + lz * t - z);
      if (d < dist) { dist = d; mieux = b; }
    }
    if (!mieux) throw new Error('Accès hors trottoir ' + x + ' ' + z);
    mieux.points.push([x, z]);
    return [x, z];
  }
  const PORTES = {
    agence: raccorder(3.4, nord), agenceSortie: raccorder(6.2, 4.75), agencePorte: raccorder(6.2, -1), notaire: raccorder(11, nord),
    notaireSortie: raccorder(8.6, nord), garage: raccorder(A + TR, -8), car: raccorder(-10, nord), traversee: raccorder(0, sud)
  };
  for (const l of T.SITE.lieux) for (const u of l.unites || []) raccorder(u.trottoir[0], u.trottoir[1]);
  for (const l of T.SITE.lieux) for (const q of l.quais || []) {
    // du bord de la voiture vers le trottoir le plus proche
    q.pied = q.cap === 'o' ? [q.x, S1 - POCHE === q.z ? S1 - TR : S2 - TR] : [q.cap === 's' ? q.x - 2.1 : q.x + 2.1, q.z];
    raccorder(q.pied[0], q.pied[1]);
  }
  // Deux trottoirs qui se touchent partagent un point.
  for (const h of bandes) if (h.z0 === h.z1) for (const v of bandes) if (v.x0 === v.x1) {
    if (v.x0 < Math.min(h.x0, h.x1) - .01 || v.x0 > Math.max(h.x0, h.x1) + .01 || h.z0 < Math.min(v.z0, v.z1) - .01 || h.z0 > Math.max(v.z0, v.z1) + .01) continue;
    h.points.push([v.x0, h.z0]); v.points.push([v.x0, h.z0]);
  }
  for (const b of bandes) {
    const axe = Math.abs(b.x1 - b.x0) > Math.abs(b.z1 - b.z0) ? 0 : 1;
    b.points.sort((p, q) => p[axe] - q[axe]);
    for (let i = 1; i < b.points.length; i++) {
      const a = noeud(...b.points[i - 1]), c = noeud(...b.points[i]);
      if (a === c) continue;
      const l = Math.hypot(noeuds[a].x - noeuds[c].x, noeuds[a].z - noeuds[c].z);
      noeuds[a].liens.push([c, l, b.q]); noeuds[c].liens.push([a, l, b.q]);
      aretes.push([a, c, b.q]);
    }
  }

  const memoire = new Map();
  // Plus court chemin sur les trottoirs ouverts (q = nombre de quartiers ouverts).
  function pieton(de, vers, q) {
    const a = noeud(...de), b = noeud(...vers), k = a + '>' + b + '@' + q;
    if (memoire.has(k)) return memoire.get(k);
    const n = noeuds.length, dist = new Float64Array(n).fill(Infinity), prec = new Int32Array(n).fill(-1), vu = new Uint8Array(n);
    dist[a] = 0;
    for (;;) {
      let u = -1, m = Infinity;
      for (let i = 0; i < n; i++) if (!vu[i] && dist[i] < m) { m = dist[i]; u = i; }
      if (u < 0 || u === b) break;
      vu[u] = 1;
      for (const [v, l, z] of noeuds[u].liens) if (z < q && dist[u] + l < dist[v]) { dist[v] = dist[u] + l; prec[v] = u; }
    }
    if (dist[b] === Infinity) return null;
    const pts = [];
    for (let i = b; i >= 0; i = prec[i]) pts.unshift(noeuds[i].x, noeuds[i].z);
    memoire.set(k, pts);
    return pts;
  }

  // ------------------------------------------------------------------ voies
  const CARREFOURS = {
    W: [-75, Z0], C0: [C, Z0], A0: [A, Z0], B0: [B, Z0], D0: [D, Z0], E: [75, Z0],
    C1: [C, S1], A1: [A, S1], B1: [B, S1], D1: [D, S1], A2: [A, S2], B2: [B, S2], D2: [D, S2]
  };
  const RUES = [
    ['W', 'C0', 0], ['C0', 'A0', 0], ['A0', 'B0', 0], ['B0', 'D0', 0], ['D0', 'E', 0],
    ['A0', 'A1', 0], ['A1', 'B1', 0], ['B0', 'B1', 0],
    ['B1', 'D1', 1], ['D0', 'D1', 1],
    ['A1', 'C1', 2], ['C0', 'C1', 2],
    ['A1', 'A2', 3], ['B1', 'B2', 3], ['A2', 'B2', 3], ['B2', 'D2', 3], ['D1', 'D2', 3]
  ];
  const boulevard = (u, v) => CARREFOURS[u][1] === Z0 && CARREFOURS[v][1] === Z0;
  const decal = (u, v) => boulevard(u, v) ? 1.9 : 1.6;
  const dir = (u, v) => {
    const p = CARREFOURS[u], q = CARREFOURS[v], l = Math.hypot(q[0] - p[0], q[1] - p[1]);
    return [(q[0] - p[0]) / l, (q[1] - p[1]) / l, l];
  };
  // à droite de la marche : un quart de tour (x, z) -> (-z, x)
  const droite = d => [-d[1], d[0]];

  function suivants(u, v, q) {
    const r = [];
    for (const [a, b, z] of RUES) if (z < q) {
      if (a === v && b !== u) r.push(b); else if (b === v && a !== u) r.push(a);
    }
    return r;
  }
  // Itinéraire en voies orientées, sans demi-tour : [u,v] -> … -> [p,r]
  const routes = new Map();
  function itineraire(depart, arrivee, q) {
    const k = depart + '>' + arrivee + '@' + q;
    if (routes.has(k)) return routes.get(k);
    const but = arrivee.join(), file = [[0, depart, null]], vus = new Set();
    let trouve = null;
    while (file.length) {
      file.sort((a, b) => a[0] - b[0]);
      const cour = file.shift(), [cout, arc] = cour, nom = arc.join();
      if (cour[2] && nom === but) { trouve = cour; break; }
      if (cour[2] && vus.has(nom)) continue;
      if (cour[2]) vus.add(nom);
      for (const w of suivants(arc[0], arc[1], q)) file.push([cout + dir(arc[1], w)[2], [arc[1], w], cour]);
    }
    const liste = [];
    for (let c = trouve; c; c = c[2]) liste.unshift(c[1]);
    const r = trouve ? liste : null;
    routes.set(k, r);
    return r;
  }

  function courbe(pts, x0, z0, cx, cz, x1, z1, n = 7) {
    for (let i = 0; i <= n; i++) {
      const t = i / n, a = (1 - t) * (1 - t), b = 2 * t * (1 - t), c = t * t;
      pts.push(a * x0 + b * cx + c * x1, a * z0 + b * cz + c * z1);
    }
  }
  const surVoie = (arc, s) => {
    const p = CARREFOURS[arc[0]], d = dir(...arc), r = droite(d), o = decal(...arc);
    return [p[0] + d[0] * s + r[0] * o, p[1] + d[1] * s + r[1] * o];
  };
  // Abscisse d'un point le long d'une voie
  const abscisse = (arc, x, z) => { const p = CARREFOURS[arc[0]], d = dir(...arc); return (x - p[0]) * d[0] + (z - p[1]) * d[1]; };

  // Tracé complet entre deux abscisses de voies, virages arrondis.
  function rouler(arc0, s0, arc1, s1, q) {
    const pts = [...surVoie(arc0, s0)];
    let voies;
    if (arc0.join() === arc1.join() && s1 > s0) voies = [arc0];
    else voies = itineraire(arc0, arc1, q);
    if (!voies) return null;
    for (let i = 1; i < voies.length; i++) {
      const a = voies[i - 1], b = voies[i], n = CARREFOURS[a[1]], da = dir(...a), db = dir(...b), ra = droite(da), rb = droite(db);
      const oa = decal(...a), ob = decal(...b);
      if (Math.abs(da[0] * db[0] + da[1] * db[1]) > .9) { pts.push(...surVoie(b, 0)); continue; }
      const recul = 5.6;
      const px = n[0] - da[0] * recul + ra[0] * oa, pz = n[1] - da[1] * recul + ra[1] * oa;
      const qx = n[0] + db[0] * recul + rb[0] * ob, qz = n[1] + db[1] * recul + rb[1] * ob;
      courbe(pts, px, pz, n[0] + ra[0] * oa + rb[0] * ob, n[1] + ra[1] * oa + rb[1] * ob, qx, qz);
    }
    pts.push(...surVoie(arc1, s1));
    return pts;
  }

  // Le boulevard tourne vers le sud au-delà de la ville : les voitures arrivent et partent hors de vue.
  const RAYON = 40, ANGLE = 75 * Math.PI / 180;
  function lointain(cote, off) {                      // points de la limite de la ville vers l'extérieur
    const pts = [], x0 = 75 * cote, r = RAYON - off * cote * 0;
    for (let i = 0; i <= 12; i++) {
      const a = ANGLE * i / 12;
      pts.push([x0 + cote * Math.sin(a) * r, Z0 + (1 - Math.cos(a)) * r, a]);
    }
    const f = pts[12];
    pts.push([f[0] + cote * Math.cos(ANGLE) * 50, f[1] + Math.sin(ANGLE) * 50, ANGLE]);
    // décalage perpendiculaire (vers le sud ou l'intérieur du virage)
    return pts.map(([x, z, a]) => [x - cote * Math.sin(a) * off, z + Math.cos(a) * off]);
  }
  const plat = l => l.reduce((r, p) => (r.push(p[0], p[1]), r), []);
  const venir = cote => plat(lointain(cote, cote < 0 ? 1.9 : -1.9).reverse());   // vers la ville
  const partir = cote => plat(lointain(cote, cote > 0 ? 1.9 : -1.9));            // hors de la ville

  // ------------------------------------------------------------------ parking
  const LOT = { nord: 23.3, voie: 27.9, sud: 32.5, bord: sud, fond: 35.9, pas: 2.7, debut: 2.95 };
  const place = i => { const k = i >> 2, s = i & 1 ? -1 : 1; return { x: s * (LOT.debut + k * LOT.pas), nord: (i & 2) === 0 }; };
  // Les n places ouvertes, rangée nord puis rangée sud, chacune de l'entrée vers la sortie.
  const rangs = [];
  const rangees = n => rangs[n] || (rangs[n] = Array.from({ length: n }, (_, i) => i).sort((a, b) => { const p = place(a), q = place(b); return q.nord - p.nord || p.x - q.x; }));
  function lot(niveau) {
    const n = T.SITE.parking.places[niveau - 1], col = Math.ceil(n / 4), demi = LOT.debut + (col - 1) * LOT.pas + 1.35;
    return { places: n, demi, entree: -(demi + 2.6), sortie: demi + 2.6 };
  }
  function virage(i) {                                 // de la voie vers la place, vers l'est
    const p = place(i), zz = p.nord ? LOT.nord : LOT.sud, pts = [], bord = p.nord ? 25.4 : 30.4;
    courbe(pts, p.x - 4.4, LOT.voie, p.x, LOT.voie, p.x, bord, 7);
    pts.push(p.x, zz);
    return pts;
  }
  function garer(i, niveau) {
    const l = lot(niveau), v = Z0 + 1.9, pts = venir(-1);
    courbe(pts, l.entree - 3.6, v, l.entree, v, l.entree, v + 3.6, 6);
    courbe(pts, l.entree, LOT.voie - 2.6, l.entree, LOT.voie, l.entree + 2.6, LOT.voie, 6);
    const w = virage(i);
    if (w[0] < l.entree + 2.6) { w[0] = Math.max(w[0], l.entree + 2.6); }
    return net(pts.concat(w));
  }
  const reculer = i => { const v = virage(i), r = []; for (let k = v.length - 2; k >= 0; k -= 2) r.push(v[k], v[k + 1]); return net(r); };
  function quitter(i, niveau) {
    const l = lot(niveau), v = Z0 + 1.9, pts = [place(i).x - 4.4, LOT.voie];
    courbe(pts, l.sortie - 2.6, LOT.voie, l.sortie, LOT.voie, l.sortie, LOT.voie - 2.6, 6);
    courbe(pts, l.sortie, v + 3.6, l.sortie, v, l.sortie + 3.6, v, 6);
    return net(pts.concat(partir(1)));
  }
  function descendre(i) {                              // de la voiture au passage piéton
    const p = place(i), x = p.x + 1.35;
    return p.nord ? [x, LOT.nord + .4, x, sud, 0, sud] : [x, LOT.sud - .4, x, LOT.fond, 0, LOT.fond, 0, sud];
  }

  // ------------------------------------------------------------------ garage et places en bordure
  const BOX = i => ({ x: -11.6, z: -2.4 - i * 2.35 });
  const NORD = ['A0', 'A1'], SUD = ['A1', 'A0'];
  function entrerBox(i, sens) {
    const b = BOX(i), pts = [], arc = sens === 'n' ? NORD : SUD, x = surVoie(arc, 0)[0], avance = sens === 'n' ? 4.2 : -4.2;
    courbe(pts, x, b.z + avance, x, b.z, x + 4.2, b.z, 7);
    pts.push(b.x, b.z);
    return pts;
  }
  const arcQuai = q => {
    if (q.cap === 'n') return q.x > 0 ? ['B0', 'B1'] : NORD;
    if (q.cap === 's') return q.x < -40 ? ['C1', 'C0'] : SUD;
    if (q.z === Z0 - 5.1) return q.x > -22 && q.x < 22 ? ['B0', 'A0'] : null;
    if (q.z < S1 - 20) return q.x > 22 ? ['D2', 'B2'] : ['B2', 'A2'];
    return q.x > 22 ? ['D1', 'B1'] : q.x < -22 ? ['A1', 'C1'] : ['B1', 'A1'];
  };
  function accoster(pts, arc, s, q) {                  // glisse de la voie vers la place
    const a = surVoie(arc, s - 8), b = surVoie(arc, s - 1.2), d = dir(...arc);
    pts.push(...a);
    for (let i = 1; i <= 6; i++) {
      const t = i / 6, e = t * t * (3 - 2 * t), bx = q.x - d[0] * 1.2, bz = q.z - d[1] * 1.2;
      pts.push(a[0] + (b[0] - a[0]) * t + (bx - b[0]) * e, a[1] + (b[1] - a[1]) * t + (bz - b[1]) * e);
    }
    pts.push(q.x, q.z);
  }
  function deboiter(q, arc, s) {                       // l'inverse
    const c = surVoie(arc, s + 8), b = surVoie(arc, s + 1.2), d = dir(...arc), pts = [q.x, q.z];
    for (let i = 0; i <= 6; i++) {
      const t = i / 6, e = 1 - t * t * (3 - 2 * t), bx = q.x + d[0] * 1.2, bz = q.z + d[1] * 1.2;
      pts.push(b[0] + (c[0] - b[0]) * t + (bx - b[0]) * e, b[1] + (c[1] - b[1]) * t + (bz - b[1]) * e);
    }
    return pts;
  }

  // Voiture d'agence : box -> place en bordure du bien. Deux temps : marche arrière puis route.
  function allerBien(box, q, ouverts) {
    const arc = arcQuai(q), s = abscisse(arc, q.x, q.z);
    let mieux = null;
    for (const sens of ['n', 's']) {
      const vir = entrerBox(box, sens), depart = sens === 'n' ? NORD : SUD, s0 = abscisse(depart, vir[0], vir[1]);
      const route = rouler(depart, s0, arc, s - 8, ouverts);
      if (!route) continue;
      const l = longueur(route);
      if (!mieux || l < mieux.l) {
        const arr = [];
        for (let k = vir.length - 2; k >= 0; k -= 2) arr.push(vir[k], vir[k + 1]);
        const pts = route.slice(); accoster(pts, arc, s, q);
        mieux = { l, recul: net(arr), route: net(pts) };
      }
    }
    return mieux;
  }
  function rentrer(box, q, ouverts) {
    const arc = arcQuai(q), s = abscisse(arc, q.x, q.z), debut = deboiter(q, arc, s);
    let mieux = null;
    for (const sens of ['n', 's']) {
      const vir = entrerBox(box, sens), but = sens === 'n' ? NORD : SUD, s1 = abscisse(but, vir[0], vir[1]);
      const route = rouler(arc, s + 8, but, s1, ouverts);
      if (!route) continue;
      const l = longueur(route);
      if (!mieux || l < mieux.l) mieux = { l, route: net(debut.concat(route, vir)) };
    }
    return mieux && mieux.route;
  }
  // Camion de déménagement : depuis l'ouest, puis vers la sortie la plus proche.
  function livrer(q, ouverts) {
    const arc = arcQuai(q), s = abscisse(arc, q.x, q.z), route = rouler(['W', 'C0'], 1, arc, s - 8, ouverts);
    if (!route) return null;
    const pts = venir(-1).concat(route); accoster(pts, arc, s, q);
    let fin = null;
    for (const [but, cote] of [[['D0', 'E'], 1], [['C0', 'W'], -1]]) {
      const r = rouler(arc, s + 8, but, dir(...but)[2] - 1, ouverts);
      if (r && (!fin || longueur(r) < fin.l)) fin = { l: longueur(r), pts: deboiter(q, arc, s).concat(r, partir(cote)) };
    }
    return fin && { aller: net(pts), retour: net(fin.pts) };
  }
  // Arrêt devant l'agence, côté nord du boulevard (autocar, équipe de télévision).
  function escale(x) {
    const q = { x, z: Z0 - 5.1, cap: 'o' }, arc = ['B0', 'A0'], s = abscisse(arc, x, q.z);
    const pts = venir(1).concat(rouler(['E', 'D0'], 1, arc, s - 8, 1)); accoster(pts, arc, s, q);
    return { aller: net(pts), retour: net(deboiter(q, arc, s).concat(rouler(arc, s + 8, ['C0', 'W'], 12, 1), partir(-1))) };
  }
  const passer = cote => {                             // circulation de passage
    const z = Z0 + (cote < 0 ? 1.9 : -1.9);
    return net(venir(cote).concat([75 * cote, z, -75 * cote, z], partir(-cote)));
  };

  const chaussee = (x, z, q) => {
    if (z > Z0 - 4 && z < Z0 + 4) return true;
    if (Math.abs(z - LOT.voie) < 2.3 && Math.abs(x) < 24) return true;
    for (const [a, b, zone] of RUES) {
      if (zone >= q) continue;
      const p = CARREFOURS[a], r = CARREFOURS[b];
      if (x > Math.min(p[0], r[0]) - 3.2 && x < Math.max(p[0], r[0]) + 3.2 && z > Math.min(p[1], r[1]) - 3.2 && z < Math.max(p[1], r[1]) + 3.2) return true;
    }
    return false;
  };
  // Devant les boxes du garage, les voitures d'agence coupent le trottoir.
  const manoeuvre = (x, z) => x > -18.9 && x < -12.4 && z > -15.2 && z < -.9;
  // Où un trajet à pied croise des véhicules : [début, fin, début, fin…]. Mesuré une fois par trajet, hors sauvegarde.
  // Devant le garage on peut s'arrêter partout : le passage est coupé en morceaux de deux mètres.
  function coupes(p, q) {
    if (p.c && p.cq === q) return p.c;
    const l = longueur(p), r = [], ou = {}; let dedans = false, debut = 0;
    for (let s = 0; ; s += .25) {
      const u = Math.min(s, l); situer(p, u, ou);
      const g = manoeuvre(ou.x, ou.z), d = g || chaussee(ou.x, ou.z, q);
      if (d !== dedans) { r.push(u); dedans = d; debut = u; } else if (g && u - debut >= 2 && u < l) { r.push(u, u); debut = u; }
      if (s >= l) break;
    }
    if (dedans) r.push(l);
    p.c = r; p.cq = q;
    return r;
  }

  T.Reseau = {
    longueur, situer, net, pieton, PORTES, bandes, CARREFOURS, RUES, chaussee, manoeuvre, coupes, lointain, RAYON,
    LOT, place, rangees, lot, garer, reculer, quitter, descendre, BOX, allerBien, rentrer, livrer, escale, passer, nord, sud
  };
})(globalThis.T);
