// La carte, les bâtiments et les prix de la Vallée des Sapins (l'équivalent de Site.json, schéma 2).
// x va vers la droite, z vers le haut de l'écran. Les façades regardent vers -z, vers la caméra.
(function () {
  'use strict';
  const { P, Line } = T;
  const ROAD = -14, SET = 4;                      // axe de la route ; recul des façades depuis la rue

  T.makeSite = function (prix) {
    prix = Object.assign({ base: 1, pente: 1 }, T.PRIX, prix);
    const nodes = [], edges = [], index = new Map();
    const node = (x, z, pause) => {
      const k = x.toFixed(2) + ',' + z.toFixed(2);
      if (!index.has(k)) { index.set(k, nodes.length); nodes.push({ x, z, pause: !!pause }); }
      const i = index.get(k);
      if (pause) nodes[i].pause = true;
      return i;
    };
    const edge = (a, b, zone, width) => { if (a !== b) edges.push({ a, b, zone, width: width || 3 }); };

    const zones = [
      { id: 'hameau', label: 'Le Hameau', cost: 0, needOpen: 0 },
      { id: 'clairiere', label: 'La Clairière', cost: 700, needOpen: 5 },
      { id: 'lac', label: 'Le Lac Gelé', cost: 5500, needOpen: 9 },
      { id: 'etoile', label: 'La Grande Étoile', cost: 20000, needOpen: 12 }
    ];

    // ------------------------------------------------------------ les places, une par usager
    const span = (n, w, step) => i => (i - (n - 1) / 2) * Math.min(step, (w - 1.6) / Math.max(1, n));
    const head = f => P(f.w * .1, 0, -1.7);
    const out = f => [P(f.w / 2 - .4, 0, -1.15)];

    const MODES = {
      guichet(f, n) {
        const x = span(n, f.w, 1.7);
        return Array.from({ length: n }, (_, i) => ({
          lane: i, pose: 'debout', cap: 0, access: [], ride: [P(x(i), 0, -.62)], leave: [P(x(i), 0, -1.15), ...out(f)]
        }));
      },
      cabine(f, n) {
        const x = span(n, f.w, 1.12);
        return Array.from({ length: n }, (_, i) => ({
          lane: i, pose: 'cache', cap: 0, access: [P(x(i), 0, -.7)], ride: [P(x(i), .1, .7)], leave: [P(x(i), 0, -.7), ...out(f)]
        }));
      },
      // Tables autour d'une allée centrale ; chacun s'installe derrière la sienne, tourné vers la caméra.
      poste(f, n) {
        const hx = f.w * .1, spots = [], y = .12;
        for (let r = 0; r < 4 && spots.length < n; r++) {
          const z = 1.25 + r * 2.05, row = [];
          for (let k = 0; k < 8; k++)
            for (const s of [-1, 1]) {
              const x = hx + s * (1.35 + k * 1.55);
              if (Math.abs(x) < f.w / 2 - .6) row.push(x);
            }
          for (const x of row) if (spots.length < n) spots.push([x, z]);
        }
        return spots.map(([x, z], i) => ({
          lane: i, pose: f.pose || 'assis', cap: 180, table: [x, z],
          access: [P(hx, 0, -.2), P(hx, y, .1), P(hx, y, z + 1.12), P(x, y, z + 1.12)], ride: [P(x, y, z + .62)],
          leave: [P(x, y, z + 1.12), P(hx, y, z + 1.12), P(hx, y, .1), P(hx, 0, -.9), ...out(f)]
        }));
      },
      // Rangs de sapins : l'allée du client longe son arbre par la gauche.
      champ(f, n) {
        const hx = f.w * .1, cols = Math.floor((f.w - 2) / 1.9), all = [];
        for (let r = 0; r < 5; r++) for (let c = 0; c < cols; c++) all.push([-f.w / 2 + 2 + c * 1.9, 2 + r * 1.75, r]);
        all.sort((a, b) => a[2] - b[2] || Math.abs(a[0] - hx) - Math.abs(b[0] - hx));
        return all.slice(0, n).map(([x, z], i) => ({
          lane: i, pose: 'scie', cap: 90, tree: [x, z],
          access: [P(hx, 0, .6), P(x - .85, 0, .6)], ride: [P(x - .85, 0, z)],
          leave: [P(x - .85, 0, .6), P(f.w / 2 - .7, 0, .6), P(f.w / 2 - .7, 0, -1.1)]
        }));
      },
      patin(f, n) {
        const cx = 0, cz = f.d / 2 + .2;
        return Array.from({ length: n }, (_, i) => {
          const k = i % 4, rx = f.w / 2 - 1.5 - k * .85, rz = f.d / 2 - 1.3 - k * .85, ride = [];
          for (let a = 0; a <= 48; a++) { const t = -Math.PI / 2 + a / 48 * 2 * Math.PI; ride.push(P(cx + Math.cos(t) * rx, .1, cz + Math.sin(t) * rz)); }
          return { lane: i % 3, pose: 'glisse', laps: 3 + (i % 2), access: [P(f.w * .1, 0, .2)], ride, leave: [P(1.2, 0, .1), ...out(f)] };
        });
      },
      manege(f, n) {
        const c = P(0, 0, f.d / 2), R = 3.5, edgeR = 4.7;
        return Array.from({ length: n }, (_, i) => {
          const a0 = -Math.PI / 2 + (i + .5) / n * 2 * Math.PI, ride = [], arc = [];
          for (let a = 0; a <= 48; a++) { const t = a0 + a / 48 * 2 * Math.PI; ride.push(P(c.x + Math.cos(t) * R, .95, c.z + Math.sin(t) * R)); }
          let turn = a0 + Math.PI / 2; if (turn > Math.PI) turn -= 2 * Math.PI;
          const k = Math.max(1, Math.ceil(Math.abs(turn) / .35));
          for (let j = 0; j <= k; j++) { const t = -Math.PI / 2 + turn * j / k; arc.push(P(c.x + Math.cos(t) * edgeR, 0, c.z + Math.sin(t) * edgeR)); }
          return { lane: i, pose: 'monte', laps: 4, prop: 'renne', angle: a0, access: arc, ride, leave: [...arc.slice().reverse(), ...out(f)] };
        });
      },
      train(f, n) {
        const loop = T.trainLoop(f), L = loop.length;
        return Array.from({ length: n }, (_, i) => {
          const d0 = 11.2 - Math.floor(i / 2) * 1.5, side = i % 2 ? .27 : -.27, ride = [];
          for (let k = 0; k <= 120; k++) { const d = (d0 + k / 120 * L) % L, p = loop.at(d), h = loop.heading(d); ride.push(P(p.x + h.z * side, .62, p.z - h.x * side)); }
          return { lane: i, pose: 'assis', laps: 2, access: [P(ride[0].x, 0, -.75)], ride, leave: [P(ride[0].x, 0, -.75), ...out(f)] };
        });
      },
      // Une seule courbe pour le rail, les nacelles et les passagers.
      spirale(f, n) {
        const loop = T.spiralLoop(f), L = loop.length;
        return Array.from({ length: n }, (_, i) => {
          const d0 = T.gondola(i >> 1), side = i % 2 ? .34 : -.34, ride = [];
          for (let k = 0; k <= 260; k++) { const d = (d0 + k / 260 * L) % L, p = loop.at(d), h = loop.heading(d); ride.push(P(p.x + h.x * side, p.y + .22, p.z + h.z * side)); }
          const s = ride[0];
          return { lane: i, pose: 'assis', laps: 1, access: [P(f.w * .1, 0, -.4), P(s.x, 0, -.4 + Math.max(0, s.z - 1.9))], ride, leave: [P(s.x, 0, -.5 + Math.max(0, s.z - 1.9)), ...out(f)] };
        });
      }
    };

    // ------------------------------------------------------------ les bâtiments
    // n : places par niveau, s : durée, q : file ; h : intervalle entre deux départs, ou repousse d'un sapin
    const facilities = [];
    const add = (id, zone, x, street, w, d, h, o) => {
      const f = Object.assign({ id, zone, x, z: street + SET, w, d, h, street, openLevel: 0, appeal: 1, headway: 1 }, o);
      const L = v => v / 1;
      f.queue = f.queue || [P(x + w * .1, 0, f.z - 1.7), P(x - w / 2 + .5, 0, f.z - 1.7), P(x - w / 2 + .5, 0, f.z - 2.6), P(x - w * .06, 0, f.z - 2.6)];
      f.door = f.doorAt ? node(...f.doorAt) : node(x - w * .06, street);
      f.leave = f.leaveAt ? node(...f.leaveAt) : node(x + w / 2 - .4, street);
      const open = f.cost * prix.base * Math.pow(prix.pente, zone), curve = [[1, 1.45, 3, 6, 11], [1, 1.4, 2.6, 4.6, 7.6], [1, 1.3, 2.2, 3.6, 5.5], [1, 1.05, 1.4, 1.9, 2.5]][zone];
      f.levels = f.n.map((n, k) => ({
        slots: n, seconds: f.s[k] || f.s[f.s.length - 1], queue: f.q[k], headway: Array.isArray(f.headway) ? f.headway[k] : f.headway,
        workSeconds: k === 0 ? 3 : 3 + k * 1.5, cost: T.rond(k === 0 && f.openLevel ? 0 : (f.openLevel || k ? f.up || open : open) * (k ? curve[k] : 1)),
        places: f.mode === 'guichet' && f.id === 'accueil' ? MODES.guichet(f, n).map(p => (p.leave = [P(p.ride[0].x, 0, -1.2), P(-x - 1.4, 0, -1.2)], p)) : MODES[f.mode](f, n)
      }));
      // Une amélioration coûte toujours nettement plus que ce que laisse un seul client (11 pièces au départ).
      const u = f.up ? f.up : open * [.55, .5, .42, .35][zone];
      f.speedCosts = [1, 1.9, 3.6, 6.8].map(k => T.rond(u * k));
      f.fareCosts = [1.2, 2.3, 4.6, 8.6].map(k => T.rond(u * k));
      facilities.push(f);
    };
    T.rond = T.rond || (c => { if (c < 100) return Math.round(c); const p = Math.pow(10, Math.floor(Math.log10(c)) - 1); return Math.round(c / p) * p; });

    add('accueil', 0, -8, -6, 9, 5, 5, {
      label: 'Accueil', unit: 'entrées', role: 'entrance', mode: 'guichet', openLevel: 1, appeal: 1, fare: 3, up: 18,
      n: [1, 2, 2, 3, 4], s: [7, 7.6, 6.4, 7.2, 7.4], q: [8, 11, 15, 19, 23], icon: 'ticket', job: 'caisse', speedLabel: 'Caissiers', fareLabel: 'Entrée',
      queue: [P(-7.1, 0, -3.7), P(-12.6, 0, -3.7), P(-12.6, 0, -4.7), P(-3.6, 0, -4.7), P(-3.6, 0, -5.6)], doorAt: [-3.6, -6.8], leaveAt: [0, .5]
    });
    add('epicea', 0, -11, 6, 13.4, 10.4, 2, {
      label: 'Champ d’épicéas', unit: 'sapins', role: 'field', mode: 'champ', openLevel: 1, appeal: 3, fare: 8, up: 20, tree: 0,
      n: [3, 5, 8, 11, 15], s: [9], q: [5, 7, 10, 13, 16], headway: [30, 32, 34, 36, 38], icon: 'sapin', job: 'bucheron', speedLabel: 'Pousse', fareLabel: 'Qualité'
    });
    add('filet', 0, 7.6, 6, 8, 5.5, 4, {
      label: 'Mise en filet', unit: 'sapins emballés', role: 'pack', mode: 'guichet', appeal: 1, fare: 4, cost: 45,
      n: [1, 2, 2, 3, 4], s: [7, 8, 6.8, 7.6, 8], q: [5, 6, 8, 10, 12], icon: 'filet', job: 'emballeur', speedLabel: 'Machines', fareLabel: 'Forfait'
    });
    add('chocolat', 0, 17.4, 6, 7.6, 5, 4.5, {
      label: 'Chocolat chaud', unit: 'tasses', role: 'drink', mode: 'guichet', appeal: 1.4, fare: 5, cost: 80,
      n: [1, 1, 2, 2, 3], s: [9, 7, 9.5, 8, 9], q: [4, 6, 8, 10, 12], icon: 'tasse', job: 'serveur', speedLabel: 'Serveurs', fareLabel: 'Recette'
    });
    add('couronnes', 0, -24.5, 6, 10.5, 8.5, 5, {
      label: 'Atelier des couronnes', unit: 'couronnes', role: 'activity', mode: 'poste', pose: 'travail', appeal: 3, fare: 9, cost: 190,
      n: [3, 4, 6, 8, 10], s: [34], q: [4, 6, 8, 10, 13], headway: .8, icon: 'couronne', job: 'artisan', speedLabel: 'Fleuristes', fareLabel: 'Rubans'
    });

    add('nordmann', 1, 12, 24, 15.2, 10.4, 2.4, {
      label: 'Champ de Nordmann', unit: 'sapins', role: 'field', mode: 'champ', appeal: 3.4, fare: 17, cost: 620, tree: 1,
      n: [4, 6, 9, 13, 18], s: [10], q: [5, 7, 10, 13, 17], headway: [36, 37, 38, 40, 42], icon: 'sapin', job: 'bucheron', speedLabel: 'Pousse', fareLabel: 'Qualité'
    });
    add('gaufres', 1, -20, 24, 8.4, 5.5, 5, {
      label: 'Gaufres du Hameau', unit: 'gaufres', role: 'food', mode: 'guichet', appeal: 1.4, fare: 9, cost: 480,
      n: [1, 1, 2, 2, 3], s: [11, 8.5, 12, 10, 11.5], q: [4, 6, 8, 10, 13], icon: 'gaufre', job: 'serveur', speedLabel: 'Cuisiniers', fareLabel: 'Garniture'
    });
    add('boules', 1, -8, 24, 9, 6, 5.5, {
      label: 'Boutique de boules', unit: 'boules', role: 'shop', mode: 'guichet', appeal: 1.6, fare: 12, cost: 800,
      n: [1, 2, 2, 3, 3], s: [9, 10, 8.6, 10, 8.4], q: [4, 6, 8, 11, 14], icon: 'boule', job: 'vendeur', speedLabel: 'Vendeurs', fareLabel: 'Collection'
    });
    add('toilettes', 1, 25.8, 24, 7, 4.6, 4, {
      label: 'Toilettes', unit: 'passages', role: 'toilet', mode: 'cabine', appeal: .6, fare: 2, cost: 300,
      n: [2, 3, 4, 5, 6], s: [20], q: [4, 5, 6, 8, 9], headway: .5, icon: 'toilettes', job: 'gardien', speedLabel: 'Entretien', fareLabel: 'Tarif'
    });
    add('manege', 1, -33, 24, 11.6, 10.6, 7, {
      label: 'Manège des rennes', unit: 'tours', role: 'activity', mode: 'manege', batch: true, boardSeconds: 8, appeal: 4, fare: 15, cost: 1500,
      n: [5, 6, 8, 10, 12], s: [30], q: [8, 10, 13, 16, 19], headway: .4, icon: 'renne', job: 'forain', speedLabel: 'Équipe', fareLabel: 'Tarif'
    });

    add('patinoire', 2, 33.5, 6, 16.4, 12, 3, {
      label: 'Patinoire', unit: 'séances', role: 'activity', mode: 'patin', appeal: 4, fare: 26, cost: 3200,
      n: [5, 7, 10, 14, 18], s: [52], q: [6, 9, 12, 16, 20], headway: 1.1, icon: 'patin', job: 'moniteur', speedLabel: 'Loueurs', fareLabel: 'Séance'
    });
    add('auberge', 2, 48.6, 6, 12, 9.5, 7, {
      label: 'Auberge du Traîneau', unit: 'repas', role: 'food', mode: 'poste', appeal: 2.4, fare: 28, cost: 4500,
      n: [4, 6, 8, 11, 14], s: [46], q: [5, 7, 10, 13, 16], headway: .8, icon: 'couverts', job: 'chef', speedLabel: 'Cuisiniers', fareLabel: 'Menu'
    });
    add('verrerie', 2, 40, 24, 11.4, 8.6, 7, {
      label: 'Verrerie des boules', unit: 'boules soufflées', role: 'activity', mode: 'poste', pose: 'travail', appeal: 4, fare: 34, cost: 6000,
      n: [3, 4, 6, 8, 10], s: [38], q: [5, 7, 10, 13, 16], headway: .8, icon: 'verre', job: 'verrier', speedLabel: 'Souffleurs', fareLabel: 'Finition'
    });

    add('argente', 3, -14.5, 44, 17.2, 10.4, 2.6, {
      label: 'Champ de sapins bleus', unit: 'sapins', role: 'field', mode: 'champ', appeal: 4, fare: 52, cost: 8000, tree: 2,
      n: [5, 8, 12, 16, 22], s: [10], q: [6, 9, 12, 15, 18], headway: [44, 45, 46, 48, 50], icon: 'sapin', job: 'bucheron', speedLabel: 'Pousse', fareLabel: 'Qualité'
    });
    add('train', 3, -34, 44, 16, 11, 4, {
      label: 'Petit train', unit: 'voyages', role: 'activity', mode: 'train', batch: true, boardSeconds: 8, appeal: 5, fare: 44, cost: 9500,
      n: [6, 8, 10, 12, 14], s: [34], q: [8, 10, 13, 17, 21], headway: .4, icon: 'train', job: 'chef-gare', speedLabel: 'Cheminots', fareLabel: 'Billet'
    });
    add('pere-noel', 3, 28.5, 44, 10.4, 8, 7.5, {
      label: 'Chalet du Père Noël', unit: 'photos', role: 'activity', mode: 'poste', pose: 'debout', appeal: 5, fare: 46, cost: 11000,
      n: [1, 2, 3, 4, 5], s: [17], q: [6, 9, 12, 14, 16], headway: .8, icon: 'bonnet', job: 'noel', speedLabel: 'Lutins', fareLabel: 'Photo'
    });
    add('grand-sapin', 3, 10, 44, 18, 18, 17, {
      label: 'Le Grand Sapin', unit: 'ascensions', role: 'activity', mode: 'spirale', batch: true, boardSeconds: 8, appeal: 6, fare: 80, cost: 18000,
      n: [4, 6, 8, 10, 12], s: [44, 42, 40, 38, 36], q: [9, 13, 17, 21, 25], headway: .4, icon: 'etoile', job: 'guide', speedLabel: 'Guides', fareLabel: 'Billet'
    });

    // ------------------------------------------------------------ rues : avenue, trois rues, une boucle à l'est
    const hall = node(0, -9.2, true), plaza = node(0, -6.8), shuttle = node(12, -7.6), coach = node(-16, -7.6);
    const line = (list, zone, width) => { for (let i = 1; i < list.length; i++) edge(node(...list[i - 1]), node(...list[i]), typeof zone === 'function' ? zone(list[i - 1], list[i]) : zone, width); };
    line([[0, -9.2], [0, -6.8], [0, .5], [0, 6]], 0, 3.4);
    line([[0, -6.8], [-3.6, -6.8]], 0, 2.6);
    line([[0, -7.6], [12, -7.6]], 0, 2.2);
    line([[-16, -7.6], [0, -7.6]], 0, 2.2);
    edge(node(0, -6.8), node(0, -7.6), 0, 3.4);
    edge(node(0, -7.6), hall, 0, 3.4);
    const street = (z, x0, x1, zoneOf) => {
      const xs = new Set([0].filter(x => x >= x0 && x <= x1).concat([x0, x1]));
      for (const f of facilities) if (f.street === z && f.id !== 'accueil') for (const k of [f.door, f.leave]) xs.add(nodes[k].x);
      const l = [...xs].filter(x => x >= x0 && x <= x1).sort((a, b) => a - b).map(x => [x, z]);
      line(l, (a, b) => zoneOf((a[0] + b[0]) / 2), 3);
    };
    node(0, 6, true); node(0, 24, true); node(0, 44, true); node(24, 6, true); node(56.6, 15, true);
    street(6, -28, 56.6, x => x > 24 ? 2 : 0);
    line([[0, 6], [0, 24]], 1, 3.2);
    street(24, -36, 45.6, x => x > 30 ? 2 : 1);
    line([[45.6, 24], [56.6, 24], [56.6, 15], [56.6, 6]], 2, 3);
    line([[0, 24], [0, 44]], 3, 3.2);
    street(44, -38, 34, () => 3);

    // ------------------------------------------------------------ parking : dix niveaux, un seul sens de circulation
    const centre = new Line([P(-66, 0, -96), P(-45, 0, ROAD), P(45, 0, ROAD), P(66, 0, -96)], 17);
    const offset = side => {
      const r = [];
      for (let d = 0; d <= centre.length; d += 1.2) { const p = centre.at(d), h = centre.heading(d); r.push(P(p.x - h.z * side, 0, p.z + h.x * side)); }
      return r;
    };
    const south = offset(-1.55), north = offset(1.55).reverse();
    const spots = [];
    const aisle = [-26.8, -41.6], rows = [[-22.3, 0], [-31.3, 0], [-37.1, 1], [-46.1, 1]], walks = [-19.4, -34.2, -34.2, -49];
    rows.forEach(([z, m], r) => {
      for (let k = 0; k < 5; k++) for (const s of [-1, 1]) {
        const x = s * (2.5 + 2.35 * k), a = aisle[m];
        const arrive = south.filter(p => p.x < -17.5).concat([P(-15, 0, ROAD - 1.55), P(-15, 0, a), P(x, 0, a), P(x, 0, z)]);
        const leave = [P(x - 3.1, 0, a), P(15, 0, a), P(15, 0, ROAD - 1.55)].concat(south.filter(p => p.x > 17.5));
        const side = x + 1.175, w = walks[r], end = z + (w > z ? 2.55 : -2.55);
        const walk = [P(side, 0, z), P(side, 0, end), P(side, 0, w), P(0, 0, w)];
        if (w < -20) walk.push(P(0, 0, -19.4));
        walk.push(P(0, 0, -10.4), P(0, 0, -9.2));
        spots.push({ id: r * 10 + k * 2 + (s > 0 ? 1 : 0), x, z, nose: w > z ? 1 : -1, arrive, back: [P(x, 0, z), P(x, 0, a), P(x - 3.1, 0, a)], leave, walk });
      }
    });
    // Rangée par rangée depuis l'entrée : chaque niveau prolonge la dernière, puis ouvre sa voisine.
    const order = spots.map(q => q.id);
    const counts = [4, 6, 8, 10, 13, 16, 20, 26, 32, 40];
    const seats = [0, 22, 22, 24, 24, 26, 26, 28, 28, 30], every = [0, 60, 58, 56, 54, 52, 50, 48, 46, 44];
    const lotCost = [0, 45, 130, 340, 900, 2400, 5000, 10000, 18000, 32000];
    const parking = {
      label: 'Parking', road: ROAD, centre, north, node: hall, shuttleNode: shuttle, coachNode: coach, shuttleX: 12, coachX: -16, spots,
      levels: counts.map((n, k) => ({ stalls: n, places: order.slice(0, n), shuttleSeats: seats[k], shuttleSeconds: every[k], cost: T.rond(lotCost[k] * prix.base), workSeconds: 3 + k * .7 }))
    };

    zones.forEach((z, k) => { z.cost = T.rond(z.cost * prix.base * Math.pow(prix.pente, k)); });
    const goals = [
      ['Améliorer l’accueil', 'level', 'accueil', 2, 30], ['Ouvrir la mise en filet', 'level', 'filet', 1, 40], ['Couper 30 sapins', 'cut', '', 30, 70],
      ['Agrandir le parking', 'parking', '', 3, 110], ['Ouvrir cinq bâtiments', 'open', '', 5, 260], ['Ouvrir la Clairière', 'zone', '', 2, 400, 5],
      ['Couper 250 sapins', 'cut', '', 250, 700], ['Lancer le manège', 'level', 'manege', 1, 1000], ['Parking au niveau 5', 'parking', '', 5, 1300],
      ['Ouvrir le Lac Gelé', 'zone', '', 3, 3500, 10], ['Souffler des boules', 'level', 'verrerie', 1, 6000], ['Couper 1 200 sapins', 'cut', '', 1200, 9000],
      ['Ouvrir la Grande Étoile', 'zone', '', 4, 16000, 15], ['Dresser le Grand Sapin', 'level', 'grand-sapin', 1, 40000], ['Champ d’épicéas au maximum', 'level', 'epicea', 5, 30000],
      ['Parking au niveau 10', 'parking', '', 10, 60000], ['Grand Sapin au maximum', 'level', 'grand-sapin', 5, 150000, 25]
    ].map(([label, kind, target, count, reward, gems]) => ({ label, kind, target, count, reward: T.rond(reward * prix.base), gems: gems || 0 }));

    return {
      schema: 1, id: 'vallee-des-sapins', title: 'Vallée des Sapins', startingCoins: 70, offlineLimitSeconds: 7200, offlineRate: .2, walkSpeed: 1.75,
      maxVisitors: 225,
      // gap : secondes entre deux voitures ; fill, crowded, packed : part du parking visée, où l'on commence à rentrer, où l'on ralentit ;
      // visit : durée d'une visite, par place de parking et bornée ; visitKept : part toujours accordée ; lateSeconds : gardées pour le sapin.
      arrival: {
        gapMin: 6, gapMax: 32, gapFull: 16, fill: 1, crowded: .9, packed: .95, busShare: .25,
        visitStall: 26, visitMin: 330, visitMax: 540, visitKept: .8, lateSeconds: 260, appealGain: .11, groupMin: 3, groupMax: 6
      },
      event: 'La chorale du Grand Traîneau',
      season: { incomePercent: 50, pricePercent: 7 }, zones, facilities, nodes, edges, goals, parking
    };
  };

  // ------------------------------------------------------------ courbes partagées par la simulation et le rendu (repère du bâtiment)
  const closed = pts => new Line(pts.concat([pts[0]]));
  const cache = {};
  T.trainLoop = f => cache.train = cache.train || (() => {
    const x = f.w / 2 - 1.4, z0 = .95, z1 = f.d - 1.2, r = 2.6, pts = [];
    const arc = (cx, cz, a0) => { for (let k = 0; k <= 8; k++) { const a = a0 + k / 8 * Math.PI / 2; pts.push(P(cx + Math.cos(a) * r, .3, cz + Math.sin(a) * r)); } };
    pts.push(P(-x + r, .3, z0));
    arc(x - r, z0 + r, -Math.PI / 2); arc(x - r, z1 - r, 0); arc(-x + r, z1 - r, Math.PI / 2); arc(-x + r, z0 + r, Math.PI);
    pts.pop();
    return closed(pts);
  })();
  T.trunkRadius = y => 5.3 * (1 - y / 15.5);
  T.gondola = k => 9.6 - k * 1.75;                 // abscisse de départ de chaque nacelle, à quai
  T.spiralLoop = f => cache.spiral = cache.spiral || (() => {
    const pts = [], turns = 2.5, top = 10.6, cz = f.d / 2 + .3, flat = .86;
    const smooth = t => t * t * (3 - 2 * t);
    const put = (a, y, gap) => { const r = T.trunkRadius(y) + gap; pts.push(P(Math.cos(a) * r, y, cz + Math.sin(a) * r)); };
    const start = -Math.PI / 2 - flat, n = 150;
    for (let k = 0; k <= 16; k++) put(start + 2 * flat * k / 16, .42, 2.3);                                   // quai
    for (let k = 1; k <= n; k++) { const t = k / n; put(start + 2 * flat + t * turns * 2 * Math.PI, .42 + (top - .42) * smooth(t) * .5 + (top - .42) * t * .5, 2.3 - 1.4 * Math.min(1, t * 5)); }
    const a1 = start + 2 * flat + turns * 2 * Math.PI, rest = Math.ceil((a1 - start) / (2 * Math.PI) + .6) * 2 * Math.PI + start - a1;
    for (let k = 1; k < n; k++) { const t = k / n; put(a1 + t * (rest + 2 * Math.PI), .42 + (top - .42) * (1 - t * .5 - smooth(t) * .5), .9 + 1.4 * Math.min(1, t * 6)); }
    return closed(pts);
  })();
})();
