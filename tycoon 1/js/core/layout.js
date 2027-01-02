// Le plan de circulation. Équivalent de ParkSession.Paths.cs et Network.cs : chaque trajet est calculé une fois,
// puis partagé par la simulation (distances, écarts) et par le dessin (voies, virages).
var Usine = Usine || {};

(function (U) {
  'use strict';
  const { Line } = U;
  const PARC = 100, HALF = 4.6, COLUMN = 3.4, RADIUS = 1.25;

  // Repères fixes du site, au sol.
  const Plan = {
    root: [-5, -7],                 // entrée du parc de livraison
    feeder: -5, arrive: -9, depart: -16, south: -23, eastColumn: 42,
    pickup: [-7.5, -16],            // remise des clés
    door: [-7.4, -15.2], brink: -14.97, // portière côté clients, et bord de la voie où l'on marche jusqu'à elle
    metro: [-38, -23], counter: [-19.5, -20.5], coach: [-27, -25.4],
    home: -24.2, aside: -25,        // trottoir du retour, et aller de ceux qui renoncent de loin
    road: -30, west: -17, circuitWest: -32
  };

  class Layout {
    constructor(site) {
      this.site = site;
      this.stations = site.facilities.filter(f => f.role !== 'showroom');
      this.cache = new Map();
      const loop = Line.rounded([[-58, 24], [-78, 24], [-78, 6], [-46, 6], [-46, 24], [-58, 24]], 6);
      this.loop = loop;
      let best = 1e9;
      for (let c = loop.length * .4; c < loop.length * .9; c += .05) {
        const p = loop.point(c), e = Math.hypot(p[0] + 52, p[1] - 6);
        if (e < best) { best = e; this.loopExit = c; }
      }
      this.front = 26;                                     // première place de la grille de départ
      this.shift = this.loopExit - this.front;             // la grille d'arrivée est la même, décalée
    }
    keep(key, make) { let l = this.cache.get(key); if (!l) this.cache.set(key, l = make()); return l; }

    entry(i) { const f = this.stations[i]; return f.role === 'batch' ? [-42.6, 24] : [f.x - f.dir * HALF, f.z]; }
    exit(i) { const f = this.stations[i]; return f.role === 'batch' ? [-40, 6] : [f.x + f.dir * HALF, f.z]; }
    seat(slot) { return this.front - slot * this.site.grid; }

    access(i, slot) {
      return this.keep(`a${i}.${slot}`, () => {
        const f = this.stations[i], e = this.entry(i);
        if (f.role === 'batch') return Line.join(new Line([e, [-58, 24]]), this.loop.slice(0, this.seat(slot)));
        const x = f.x - f.dir * COLUMN, z = f.z + slot * this.site.bay;
        return Line.rounded(slot ? [e, [x, f.z], [x, z], [f.x, z]] : [e, [f.x, z]], RADIUS);
      });
    }
    leave(i, slot) {
      return this.keep(`l${i}.${slot}`, () => {
        const f = this.stations[i], e = this.exit(i);
        if (f.role === 'batch') return Line.join(this.loop.slice(this.seat(slot) + this.shift, this.loopExit), new Line([[-52, 6], e]));
        const x = f.x + f.dir * COLUMN, z = f.z + slot * this.site.bay;
        return Line.rounded(slot ? [[f.x, z], [x, z], [x, f.z], e] : [[f.x, z], e], RADIUS);
      });
    }

    // De la sortie d'une station à l'entrée de la suivante, ou au parc.
    route(from, goal) {
      return this.keep(`r${from}.${goal}`, () => {
        const a = this.exit(from), pts = [a];
        if (goal !== PARC) {
          const b = this.entry(goal);
          if (Math.abs(a[1] - b[1]) > 1) pts.push([52.5, a[1]], [52.5, b[1]]);
          pts.push(b);
          return Line.rounded(pts, 2.2);
        }
        const f = this.stations[from], P = Plan;
        if (f.role === 'batch') pts.push([P.circuitWest, a[1]], [P.circuitWest, P.feeder]);
        else if (f.dir > 0) pts.push([from === 3 ? 52.5 : a[0] + 1.9, a[1]], [from === 3 ? 52.5 : a[0] + 1.9, P.feeder]);
        else if (f.x < -20) pts.push([P.circuitWest, a[1]], [P.circuitWest, P.feeder]);
        else if (f.x < 0) pts.push([P.west, a[1]], [P.west, P.feeder]);
        else pts.push([a[0] - 1.9, a[1]], [a[0] - 1.9, 19.6], [P.west, 19.6], [P.west, P.feeder]);
        pts.push([P.root[0], P.feeder], P.root);
        return Line.rounded(pts, 1.6);
      });
    }
    // Sortie du poste et route d'un seul tenant : la distance restante suffit à placer la voiture.
    flow(from, slot, goal) { return this.keep(`f${from}.${slot}.${goal}`, () => Line.join(this.leave(from, slot), this.route(from, goal))); }

    stall(k) {
      const north = k < 20;
      return [1 + (north ? k : k - 20) * this.site.parking.stall, north ? -12.5 : -19.5];
    }
    toStall(k) {
      return this.keep(`p${k}`, () => {
        const [x, z] = this.stall(k), P = Plan;
        return Line.rounded(k < 20 ? [P.root, [P.root[0], P.arrive], [x, P.arrive], [x, z]]
          : [P.root, [P.root[0], P.arrive], [P.eastColumn, P.arrive], [P.eastColumn, P.south], [x, P.south], [x, z]], 1.5);
      });
    }
    fromStall(k) {
      return this.keep(`o${k}`, () => { const [x, z] = this.stall(k); return Line.rounded([[x, z], [x, Plan.depart], Plan.pickup], 1.5); });
    }
    get away() {
      return this.keep('away', () => Line.rounded([Plan.pickup, [-10.4, -16], [-10.4, -28.4], [-62, -28.4], [-80, -46], [-86, -80]], 2.6));
    }

    // Clients à pied
    desk(j) { return [-24.6 + j * 2, -15.3]; }
    walkIn(coach) {
      return this.keep('in' + (coach ? 1 : 0), () => Line.rounded(coach ? [Plan.coach, [Plan.coach[0], -23], [-19.5, -23], Plan.counter] : [Plan.metro, [-19.5, -23], Plan.counter], .5));
    }
    toDesk(j) { return this.keep('d' + j, () => { const [x, z] = this.desk(j); return Line.rounded([Plan.counter, [-19.5, -17.6], [x, -17.6], [x, z]], .4); }); }
    // Deux rangées de part et d'autre de l'allée, assez loin pour qu'on y passe sans frôler ceux qui attendent.
    spot(n) { return [-7.4 + n % 10 * .72, n < 10 ? -14.25 : -12.75]; }
    toSpot(j, n) {
      return this.keep(`s${j}.${n}`, () => { const [x, z] = this.desk(j), e = this.spot(n); return Line.rounded([[x, z], [x, -16.6], [-12.3, -16.6], [-12.3, -13.5], [e[0], -13.5], e], .4); });
    }
    // Jusqu'à la portière, par le bord de la voie ; la deuxième rangée contourne la première par l'ouest.
    toDoor(n) {
      return this.keep('b' + n, () => {
        const [x, z] = this.spot(n), [dx, dz] = Plan.door, k = Plan.brink;
        return Line.rounded(n >= 10 ? [[x, z], [x, -13.5], [-8.15, -13.5], [-8.15, k], [dx, k], Plan.door] : Math.abs(x - dx) < .1 ? [[x, z], [dx, dz]] : [[x, z], [x, k], [dx, k], Plan.door], .2);
      });
    }
    // Le retour longe la file sans la couper : du tronçon qui monte au comptoir, on s'écarte d'abord vers l'est.
    // Départ arrondi au décimètre : le chemin ne dépend pas de qui l'a pris avant.
    wayHome(at) {
      const z = Plan.home, from = at && at.map(q => Math.round(q * 10) / 10);
      return this.keep('h' + (from ? from.join() : ''), () => Line.rounded(!from ? [[-38, Plan.aside], [-31, Plan.aside], [-31, z], [-38, z]] : from[1] > -22.99 ? [from, [-18.6, from[1]], [-18.6, z], [-38, z]] : [from, [from[0], z], [-38, z]], .4));
    }
  }
  Layout.PARC = PARC;
  Layout.Plan = Plan;
  U.Layout = Layout;
})(Usine);
