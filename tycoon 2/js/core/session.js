// Tout l'état du jeu avance ici à 30 Hz, affiché ou non. Portage de Core/ParkSession.cs et ParkSession.Paths.cs.
// Règles du kit : une marche n'est jamais bloquée par un autre marcheur, une place réservée appartient toujours à
// un visiteur vivant, un bâtiment ne change de niveau qu'après le départ de son dernier usager.
(function () {
  'use strict';
  const { P, Line, Network } = T;
  const HZ = 30, BUCKETS = 12, BUCKET = 10 * HZ, STEP = 1 / HZ, PITCH = .72;
  const DEPART = -1, STROLL = -2, WELCOME = -3, EXCURSION = -2, TRAVEL = 6 * HZ;
  const ticks = s => Math.max(1, Math.round(s * HZ));
  const clamp = (v, a, b) => v < a ? a : v > b ? b : v;
  const exiting = (visitors, i) => visitors.some(v => v.goal === i && v.phase === 'sortie');

  class Session {
    constructor(site, saved) {
      this.site = site;
      this.network = new Network(site);
      this.step_ = site.walkSpeed / HZ;
      const n = site.facilities.length;
      this.state = saved || Session.fresh(site);
      this.queues = site.facilities.map(f => new Line(f.queue.concat([this.network.nodes[f.door]])));
      this.lines = site.facilities.map(() => []);
      this.reserved = new Array(n).fill(0);
      this.active = new Array(n).fill(0);
      this.occupied = new Array(n).fill(0);
      this.gate = site.facilities.findIndex(f => f.role === 'entrance');
      this.rides = new Map();
      this.rates = [];
      this.listeners = [];
      this.waiting = [];
      this.openings = 0;
      this.unlimited = this.showcase = false;
      // Ce qui paraît loin dépend de la taille du parc : le dernier quartier ne doit pas rester vide.
      this.reach = 55;
      for (const f of site.facilities) {
        const way = this.network.path(site.facilities[this.gate].leave, f.door, site.zones.length);
        if (way) this.reach = Math.max(this.reach, way.length * .5);
      }
      this.closed = false;                         // entrées fermées : plus personne n'arrive, chacun finit sa visite
      this.pave();
      this.restore();
      this.survey();
    }

    static fresh(site) {
      return {
        schema: site.schema, site: site.id, tick: 0, coins: site.startingCoins, earned: 0, lastUtc: 0, ticket: 0, nextVisitor: 0, nextCar: 0,
        served: 0, trees: 0, lost: 0, full: 0, season: 0, zones: 1, goal: 0, parkingLevel: 1, shuttleLevel: 1, parkingAt: 0, shuttleAt: 0,
        nextCarAt: 0, boostThrough: 0, seed: 2463534242, rating: .45, hint: 0, name: '',
        coachArrival: 0, coachEnd: 0, nextPassenger: 0, delivered: 0, returned: 0,
        opening: true, openedAt: 0, carAt: 0, turnover: 0, busTurn: 0, busLoad: 0, busSkips: true, nextBusArrival: Session.BUS_GAP,
        income: new Array(BUCKETS).fill(0), wallet: new T.Wallet(), visitors: [], cars: [],
        facilities: site.facilities.map(f => ({
          id: f.id, level: f.openLevel, speed: 1, fare: 1, served: 0, finishAt: 0, readyAt: 0, boardAt: 0, runUntil: 0, lanes: [],
          sales: new Array(BUCKETS).fill(0), draining: false
        }))
      };
    }
    static read(site, text) {
      const s = JSON.parse(text);
      s.wallet = new T.Wallet(s.wallet);
      return new Session(site, s);
    }
    write() { return JSON.stringify(this.state, (k, v) => k[0] === '_' ? undefined : v); }

    // Une partie neuve et un nouvel hiver ouvrent prêts et vides : rien n'est joué d'avance, la première voiture est déjà en route.
    // Tout construit et amélioré, pour regarder la fin du jeu. N'est jamais enregistré.
    static complete(site, seconds) {
      const s = Session.fresh(site);
      s.zones = site.zones.length;
      s.parkingLevel = s.shuttleLevel = site.parking.levels.length;
      s.goal = site.goals.length;
      s.hint = 9;
      s.facilities.forEach((f, i) => { const k = site.facilities[i]; f.level = k.levels.length; f.speed = k.speedCosts.length + 1; f.fare = k.fareCosts.length + 1; });
      const full = new Session(site, s);
      full.unlimited = full.showcase = true;
      for (let i = (seconds === undefined ? 240 : seconds) * HZ; i > 0; i--) full.step();
      return full;
    }

    // Les places d'un bâtiment à un niveau : accès depuis la tête de file, usage, sortie vers la rue.
    set(i, level) {
      const key = i * 16 + level;
      let r = this.rides.get(key);
      if (r) return r;
      const f = this.site.facilities[i], spec = f.levels[level - 1], head = this.queues[i].at(0), end = this.network.nodes[f.leave];
      const at = p => P(p.x + f.x, p.y, p.z + f.z);
      r = { access: [], ride: [], leave: [], lane: [], lanes: 0, walk: 0 };
      for (const p of spec.places) {
        const ride = new Line(p.ride.map(at));
        const access = new Line([head, ...p.access.map(at), ride.at(0)], .35);
        r.access.push(access);
        r.ride.push(ride);
        r.leave.push(new Line([ride.at(1e9), ...p.leave.map(at), end], .35));
        r.lane.push(p.lane);
        r.lanes = Math.max(r.lanes, p.lane + 1);
        r.walk += access.length / spec.slots;
      }
      // Un tour se remplit par le fond : le plus loin monte d'abord, et tous s'assoient presque ensemble.
      r.order = r.lane.map((_, k) => k);
      if (f.batch) {
        r.order.sort((a, b) => r.access[b].length - r.access[a].length || a - b);
        // Tous descendent au même instant vers la même porte : le plus proche part d'abord, les autres
        // attendent assis juste ce qu'il faut pour ne pas marcher dans quelqu'un.
        const gap = Math.ceil(.44 / this.step_) + 1;
        let next = 0;
        r.delay = r.lane.map(() => 0);
        for (const k of r.lane.map((_, i) => i).sort((a, b) => r.leave[a].length - r.leave[b].length || a - b)) {
          const arrival = Math.ceil(r.leave[k].length / this.step_);
          r.delay[k] = Math.max(0, next - arrival);
          next = Math.max(next, arrival) + gap;
        }
      }
      this.rides.set(key, r);
      return r;
    }

    random() {
      let x = this.state.seed | 0;
      x ^= x << 13; x ^= x >>> 17; x ^= x << 5;
      this.state.seed = x >>> 0;
      return (x & 0xffffff) / 0x1000000;
    }
    on(f) { this.listeners.push(f); }
    raise(kind, index, more) { const e = Object.assign({ kind, index }, more); for (const f of this.listeners) f(e); }
    get tick() { return this.state.tick; }

    step() {
      const s = this.state;
      s.tick++;
      if (s.tick % BUCKET === 0) {
        const b = s.tick / BUCKET % BUCKETS;
        s.income[b] = 0;
        for (const f of s.facilities) f.sales[b] = 0;
      }
      this.serviceCoach();
      this.arrivals();
      for (let i = 0; i < s.facilities.length; i++) this.works(i);
      this.enlarge();
      const all = s.visitors;
      let keep = 0;
      for (let i = 0; i < all.length; i++) { const v = all[i]; if (this.advance(v)) all[keep++] = v; }
      all.length = keep;
      if (s.tick % HZ === 0) this.goals();
      if (s.tick % (120 * HZ) === 0) s.wallet.sampleIncome(Math.floor(this.incomePerMinute), this.minuteFloor);
    }

    works(i) {
      const f = this.state.facilities[i];
      if (f.finishAt !== 0 && this.tick >= f.finishAt) {
        f.draining = true;
        // Une place libre ne veut pas dire que le passage l'est : les derniers sortent par l'ancien chemin.
        if (this.active[i] === 0 && !exiting(this.state.visitors, i)) {
          f.level++;
          f.finishAt = f.boardAt = f.runUntil = 0;
          f.draining = false;
          f.lanes = new Array(this.set(i, f.level).lanes).fill(0);
          this.raise('ouvert', i);
        }
      }
      if (f.level === 0 || !this.site.facilities[i].batch || f.boardAt === 0 || f.runUntil > this.tick) return;
      if (f.runUntil !== 0) { if (this.active[i] === 0) f.runUntil = f.boardAt = 0; return; }
      this.startCycle(i);
    }
    // Un tour complet part dès que le dernier est assis ; un tour incomplet, deux secondes après la dernière montée.
    startCycle(i) {
      const s = this.state, f = s.facilities[i];
      if (this.active[i] === 0 || f.runUntil !== 0 || f.boardAt === 0) return;
      if (this.active[i] < this.slots(i) && this.tick - f.boardAt < 2 * HZ) return;
      for (const v of s.visitors) if (v.goal === i && v.phase === 'acces') return;
      f.runUntil = this.tick + ticks(this.seconds(i, f.level, f.speed));
      for (const v of s.visitors) if (v.goal === i && v.phase === 'assis') { v.phase = 'usage'; v.since = this.tick; v.until = f.runUntil; }
      this.raise('depart', i);
    }

    get demand() {
      let appeal = 0;
      this.state.facilities.forEach((f, i) => { if (f.level > 0) appeal += this.site.facilities[i].appeal * (1 + .15 * (f.level - 1)); });
      return (1 + this.site.arrival.appealGain * appeal) * (.65 + .5 * this.state.rating);
    }

    goals() {
      const s = this.state, g = this.site.goals[s.goal];
      if (!g || this.goalProgress(g) < g.count) return;
      s.goal++;
      s.coins += g.reward;
      s.wallet.gems += g.gems;
      this.raise('objectif', s.goal - 1, { coins: g.reward, gems: g.gems });
    }
    goalProgress(g) {
      const s = this.state;
      switch (g.kind) {
        case 'cut': return s.trees;
        case 'zone': return s.zones;
        case 'parking': return s.parkingLevel;
        case 'open': return this.openCount;
        case 'level': return s.facilities[this.site.facilities.findIndex(f => f.id === g.target)].level;
        default: return g.count;
      }
    }

    get canStartSeason() { return this.state.zones === this.site.zones.length && this.state.facilities.every(f => f.level >= 3); }
    startSeason() {
      if (this.showcase || !this.canStartSeason) return false;
      const s = this.state, fresh = Session.fresh(this.site), pending = this.unservedGroup;
      s.wallet.newSeason();
      s.wallet.queue = 0;
      Object.assign(s, {
        coachArrival: 0, coachEnd: 0, nextPassenger: 0, delivered: 0, returned: 0, season: s.season + 1, coins: fresh.coins, facilities: fresh.facilities,
        zones: 1, parkingLevel: 1, shuttleLevel: 1, parkingAt: 0, shuttleAt: 0, nextCarAt: s.tick,
        opening: true, openedAt: s.nextCar, turnover: 0, busTurn: 0, busLoad: 0, busSkips: true, nextBusArrival: s.tick + Session.BUS_GAP
      });
      this.offered = null;                         // un prix montré l'hiver passé ne vaut plus
      s.visitors.length = s.cars.length = 0;
      s.income.fill(0);
      this.restore();
      this.survey();
      s.wallet.queue = pending;
      this.raise('saison', s.season);
      return true;
    }

    markTime(utc) { this.state.lastUtc = Math.max(this.state.lastUtc, Math.floor(utc)); }
    // Une part des recettes observées hors bonus, bornée dans le temps, versée une seule fois.
    creditAbsence(utc) {
      const s = this.state;
      let credit = 0;
      utc = Math.floor(utc);
      if (s.lastUtc > 0 && utc > s.lastUtc && s.tick >= 60 * HZ) {
        const seconds = Math.min(this.site.offlineLimitSeconds, utc - s.lastUtc);
        credit = Math.floor(this.incomePerMinute / 60 * seconds * this.site.offlineRate);
        s.coins += credit;
        s.wallet.rememberReturn(credit, seconds);
      }
      this.markTime(utc);
      return credit;
    }

    // ---------------------------------------------------------------- le Grand Traîneau et sa chorale
    get unservedGroup() { return this.state.wallet.queue + this.state.visitors.reduce((n, v) => n + (v.car === EXCURSION && !v.paid ? 1 : 0), 0); }
    get coachAvailable() { return this.state.coachArrival === 0 && this.state.wallet.queue === 0; }
    get minuteFloor() { return Math.max(1, this.site.facilities[this.gate].fare * 2); }
    get standardMinute() { return this.state.wallet.quoteMinute(this.incomePerMinute, this.minuteFloor); }
    // 0 : absent ; vers 1 : il se pose ; 1 : posé ; retour vers 0 : il s'envole.
    get coachProgress() {
      const s = this.state;
      return s.coachArrival === 0 ? 0 : clamp((s.coachEnd > 0 ? s.coachEnd - s.tick : s.tick + TRAVEL - s.coachArrival) / TRAVEL, 0, 1);
    }
    serviceCoach() {
      const s = this.state, w = s.wallet;
      if (s.coachArrival === 0) {
        if (w.queue === 0) return;
        s.delivered = s.returned = T.Wallet.K.CoachSize - w.queue;
        s.coachArrival = s.tick + TRAVEL;
        s.nextPassenger = s.coachArrival + HZ / 2;
      }
      if (w.queue > 0) {
        if (s.tick < s.nextPassenger || this.reserved[this.gate] >= this.queuePlaces(this.gate) || s.visitors.length >= this.site.maxVisitors + 12) return;
        this.go(this.newcomer(this.site.parking.coachNode, EXCURSION), this.gate);
        s.delivered++;
        w.queue--;
        s.nextPassenger = s.tick + ticks(.9);
      } else if (s.returned === s.delivered) {
        if (s.coachEnd === 0) s.coachEnd = s.tick + TRAVEL;
        if (s.tick >= s.coachEnd) s.coachArrival = s.coachEnd = s.nextPassenger = 0;
      }
    }

    // ---------------------------------------------------------------- reprise d'une partie
    restore() {
      const s = this.state, site = this.site;
      const need = (ok, what) => { if (!ok) throw new Error('Sauvegarde incompatible · ' + what); };
      need(s && s.schema === site.schema && s.site === site.id, 'jeu ou version');
      need(Number.isSafeInteger(s.tick) && s.tick >= 0 && s.coins >= 0 && Number.isFinite(s.coins) && s.served >= 0 && s.seed !== 0, 'compteurs');
      need(s.zones >= 1 && s.zones <= site.zones.length && s.parkingLevel >= 1 && s.parkingLevel <= site.parking.levels.length &&
        s.shuttleLevel >= 1 && s.shuttleLevel <= s.parkingLevel, 'domaine');
      need(Array.isArray(s.income) && s.income.length === BUCKETS && Array.isArray(s.visitors) && Array.isArray(s.cars) &&
        Array.isArray(s.facilities) && s.facilities.length === site.facilities.length, 'contenu');
      s.wallet.validate();
      this.reserved.fill(0); this.active.fill(0); this.occupied.fill(0);
      for (const l of this.lines) l.length = 0;
      this.waiting.length = 0;
      s.facilities.forEach((f, i) => {
        const k = site.facilities[i];
        need(f && f.id === k.id && f.level >= 0 && f.level <= k.levels.length, 'bâtiment ' + k.id);
        need(f.speed >= 1 && f.speed <= k.speedCosts.length + 1 && f.fare >= 1 && f.fare <= k.fareCosts.length + 1, 'améliorations ' + k.id);
        need(f.finishAt === 0 || f.level < k.levels.length, 'travaux ' + k.id);
        if (f.level > 0 && f.lanes.length !== this.set(i, f.level).lanes) f.lanes = new Array(this.set(i, f.level).lanes).fill(0);
        if (k.batch && f.runUntil === 0) f.boardAt = 0;
      });
      const away = new Map();
      this.carById = new Map();
      for (const c of s.cars) {
        need(c && this.stalls.has(c.stall) && !away.has(c.id), 'voiture');     // une place ouverte dans l'ancien ordre sert jusqu'au départ de sa voiture
        away.set(c.id, 0);
        this.carById.set(c.id, c);
      }
      let passengers = 0;
      const N = this.network.nodes.length;
      for (const v of s.visitors) {
        need(v && v.from >= 0 && v.from < N && v.to >= 0 && v.to < N && v.goal >= WELCOME && v.goal < this.lines.length && v.next >= -1 && v.next < this.lines.length, 'visiteur');
        need(v.epoch >= 1 && v.epoch <= site.zones.length && this.network.path(v.from, v.to, v.epoch), 'trajet');
        need(v.along >= 0 && v.car >= EXCURSION, 'position');
        if (v.born === undefined) v.born = s.tick;             // partie d'avant les visites bornées : leur temps commence maintenant
        v._before = v.along;
        v._side = Session.side(v.id);
        if (v.car === EXCURSION) { passengers++; need(v.phase !== 'navette', 'quai de retour'); }
        if (v.car >= 0) { need(away.has(v.car), 'voiture du visiteur'); away.set(v.car, away.get(v.car) + 1); }
        if (v.phase === 'retrait') need(v.goal >= 0 && v.leaving, 'file quittée');
        need(v.phase !== 'trottoir' && v.phase !== 'parking' || v.car >= 0, 'piéton du parking');
        if (v.phase === 'trottoir') this.waiting.push(v);
        if (v.next >= 0) { need(s.facilities[v.next].level > 0, 'place promise'); this.reserved[v.next]++; }
        if (v.goal < 0) continue;
        if (v.phase === 'sortie') need(v.level > 0 && v.level <= site.facilities[v.goal].levels.length && v.slot >= 0 && v.slot < site.facilities[v.goal].levels[v.level - 1].slots, 'sortie');
        if (v.phase === 'marche') this.reserved[v.goal]++;
        else if (v.phase === 'file') { this.reserved[v.goal]++; this.lines[v.goal].push(v); }
        else if (v.phase === 'acces' || v.phase === 'assis' || v.phase === 'usage') {
          const f = s.facilities[v.goal];
          need(v.level === f.level && v.slot >= 0 && v.slot < site.facilities[v.goal].levels[v.level - 1].slots && !(this.occupied[v.goal] >>> v.slot & 1), 'place réservée');
          this.occupied[v.goal] = (this.occupied[v.goal] | 1 << v.slot) >>> 0;
          this.active[v.goal]++;
          if (v.phase === 'assis' && f.runUntil === 0) f.boardAt = Math.max(f.boardAt, v.since);
        }
      }
      need(s.returned >= 0 && s.returned <= s.delivered && s.delivered <= T.Wallet.K.CoachSize && s.returned + passengers === s.delivered, 'suivi du traîneau');
      if (s.coachArrival > 0) need(s.wallet.queue + s.delivered === T.Wallet.K.CoachSize, 'excursion');
      else need(s.coachEnd === 0 && passengers === 0, 'retour du traîneau');
      for (const c of s.cars) c.away = away.get(c.id);   // la voiture attend ceux qui l'ont vraiment quittée
      this.upgrade();
      const order = (a, b) => a.ticket - b.ticket;
      for (const l of this.lines) l.sort(order);
      this.waiting.sort(order);
      this.rates.length = 0;
    }

    // Une partie d'avant le 1er janvier 2027 n'a ni fin de visite ni navette décidée à chaque tour. Ceux qui sont là gardent leur place
    // et reçoivent une fin échelonnée ; la navette déjà en route finit son arrêt comme elle l'avait commencé.
    upgrade() {
      const s = this.state;
      for (const c of s.cars) if (c.homeAt === undefined) { c.wants = 0; c.homeAt = c.phase === 'garee' ? Math.max(c.since + ticks(this.budget(c.id)), s.tick + ticks(30 + c.id * 37 % 36 * 4)) : 0; }
      if (s.opening !== undefined) return;
      // L'arrêt dure plus longtemps qu'avant : la navette à quai ou en route vers l'ouest garde son heure de départ.
      const bus = this.shuttleSpec, t = s.tick - s.shuttleAt, period = ticks(bus.shuttleSeconds);
      if (bus.shuttleSeats > 0 && t >= 0 && t % period < period - ticks(this.busIn.seconds))
        s.shuttleAt -= ticks(this.stay(bus)) - ticks(Math.max(3.5, [0, 4, 6, 6, 8, 8, 10, 10, 12, 12][s.shuttleLevel - 1] * .6 + 1.2));
      Object.assign(s, { opening: false, openedAt: 0, carAt: s.tick, turnover: 0, busTurn: this.turn(s.tick), busLoad: this.shuttleSpec.shuttleSeats, busSkips: false, nextBusArrival: s.tick + Session.BUS_GAP });
    }

    // ---------------------------------------------------------------- un chemin existe quand quelqu'un a une raison d'y marcher
    raised(i) { return this.state.facilities[i].level > 0 || this.building(i); }
    survey() {
      const site = this.site, net = this.network, s = this.state;
      this.firsts = this.firsts || this.findFirsts();
      this.walked = new Array(site.edges.length).fill(false);
      const ends = new Set([site.parking.node, site.parking.shuttleNode, site.parking.coachNode]);
      site.facilities.forEach((f, i) => { if (this.raised(i)) { ends.add(f.door); ends.add(f.leave); } });
      for (let k = 0; k < s.zones; k++) ends.add(this.firsts[k]);
      let idle = [];
      for (let known = 0; known !== ends.size;) {
        known = ends.size;
        const list = [...ends];
        for (let zones = 1; zones <= s.zones; zones++)
          for (const a of list) for (const b of list) for (const e of net.edges(a, b, zones)) this.walked[e] = true;
        idle = [];
        site.nodes.forEach((n, i) => { if (n.pause && site.edges.some((e, k) => this.walked[k] && (e.a === i || e.b === i))) { idle.push(i); ends.add(i); } });
      }
      this.pauses = idle;
      this.openings++;
    }
    findFirsts() {
      const site = this.site, land = new Array(site.nodes.length).fill(99);
      for (const e of site.edges) { land[e.a] = Math.min(land[e.a], e.zone); land[e.b] = Math.min(land[e.b], e.zone); }
      return site.zones.map((_, k) => {
        const cost = this.network.tree(site.parking.node, k + 1).cost;
        let best = Infinity, found = 0;
        land.forEach((z, i) => { const c = cost[i] + (site.nodes[i].pause ? 0 : 1000); if (z === k && c < best) { best = c; found = i; } });
        return found;
      });
    }
    onPath(v) { return v.phase !== 'marche' || this.network.edges(v.from, v.to, v.epoch).every(e => this.walked[e]); }

    static side(id) { return ((id * 37 % 11) / 10 - .5) * .9 + .32; }
  }
  Session.BUS_GAP = 180 * HZ;                      // la navette dépose au plus une fois toutes les trois minutes
  Object.assign(Session, { HZ, BUCKETS, BUCKET, STEP, PITCH, DEPART, STROLL, WELCOME, EXCURSION, TRAVEL, ticks, clamp });
  T.Session = Session;
})();
