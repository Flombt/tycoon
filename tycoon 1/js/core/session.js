// Le cœur du jeu : port de Core/ParkSession*.cs. Tout l'état avance ici à 30 Hz, à l'écran ou non.
// Dans le dépôt, un visiteur va d'une attraction à l'autre. Ici, une voiture suit la chaîne, et un client l'achète au bout.
// Règles gardées : une place réservée appartient toujours à quelqu'un, un bâtiment ne change de niveau
// qu'une fois vidé, le prix est relu au moment du clic, le hasard vient de la sauvegarde.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const Hz = 30, Buckets = 12, BucketTicks = 10 * Hz, PARC = U.Layout.PARC;
  const BoostTicks = 30 * 60 * Hz, BoostMinimum = 150, Travel = 6 * Hz;
  const Shut = .5;                                      // de la montée du client au départ, portière refermée
  const Room = .7, Hurry = 1.15, Crossing = -27.8;       // écart entre deux personnes ; pas d'un client qui a payé ; fin de la traversée devant le car
  const ticks = s => Math.max(1, Math.round(s * Hz));
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
  const zeros = n => new Array(n).fill(0);

  class FactorySession {
    constructor(site, saved, options = {}) {
      this.site = site;
      this.layout = new U.Layout(site);
      this.n = site.facilities.length;
      this.line = this.layout.stations.length;          // les stations occupent les premiers index
      this.shop = site.facilities.findIndex(f => f.role === 'showroom');
      this.batch = site.facilities.findIndex(f => f.role === 'batch');
      this.unlimited = !!options.unlimited;
      this.showcase = false;
      this.listeners = [];
      this.offered = null;
      this.state = saved || this.fresh();
      this.restore();
    }

    // Une usine neuve est prête et vide : ni voiture, ni client. La première tôle arrive en une seconde et demie.
    fresh() {
      const s = this.site;
      return {
        schema: 1, site: s.id, name: null, tick: 0, coins: s.startingCoins, earned: 0, lastUtc: 0, ticket: 0,
        served: 0, lost: 0, season: 0, zones: 1, goal: 0, parkingLevel: 1, parkingAt: 0, nextClientAt: Hz / 2, boostThrough: 0,
        seed: 2463534242, rating: .5, hintSeen: false, income: zeros(Buckets), wallet: new U.Wallet(),
        coachArrival: 0, coachEnd: 0, nextPassenger: 0, delivered: 0,
        facilities: s.facilities.map(f => ({ id: f.id, level: f.openLevel, speed: 1, fare: 1, served: 0, finishAt: 0, draining: false, boardAt: 0, runFrom: 0, runUntil: 0, ready: zeros(12).fill(f.openLevel && f.role === 'station' ? ticks(1.5) : 0), sales: zeros(Buckets) })),
        cars: [], clients: []
      };
    }

    // Recommencer l'usine : tout repart, sauf les joyaux, le cadeau du jour et ce qui reste du bonus acheté.
    static restart(site, old, options) {
      const g = new FactorySession(site, null, options), w = old.state.wallet;
      Object.assign(g.state.wallet, { gems: w.gems, day: w.day, dailyClaim: w.dailyClaim, activeToday: w.activeToday });
      g.state.boostThrough = old.boostLeft ? g.tick + old.boostLeft : 0;
      return g;
    }

    // « Tout au maximum » : l'usine terminée. Jamais enregistrée.
    static complete(site) {
      const g = new FactorySession(site, null, { unlimited: true }), s = g.state;
      g.showcase = true;
      s.zones = site.zones.length; s.parkingLevel = site.parking.levels.length; s.goal = site.goals.length; s.hintSeen = true; s.rating = .8;
      s.facilities.forEach((f, i) => { const p = site.facilities[i]; f.level = p.slots.length; f.speed = p.speedCosts.length + 1; f.fare = p.fareCosts.length + 1; });
      for (let i = 300 * Hz; i > 0; i--) g.step();
      return g;
    }

    on(fn) { this.listeners.push(fn); }
    raise(kind, data) { const e = Object.assign({ kind }, data); for (const f of this.listeners) f(e); }
    get tick() { return this.state.tick; }
    get coins() { return this.state.coins; }
    random() {
      let x = this.state.seed;
      x ^= x << 13; x >>>= 0; x ^= x >>> 17; x ^= x << 5; x >>>= 0;
      this.state.seed = x;
      return (x & 0xffffff) / 0x1000000;
    }

    // ---------------------------------------------------------------- un pas
    step() {
      const s = this.state;
      s.tick++;
      if (s.tick % BucketTicks === 0) {
        const b = Math.floor(s.tick / BucketTicks) % Buckets;
        s.income[b] = 0;
        for (const f of s.facilities) f.sales[b] = 0;
      }
      if (s.parkingAt && s.tick >= s.parkingAt) { s.parkingAt = 0; s.parkingLevel++; this.raise('opened', { index: PARC }); }
      this.serviceCoach();
      this.arrivals();
      for (let i = 0; i < this.n; i++) this.works(i);
      this.make();
      this.moveCars();
      this.moveClients();
      if (s.tick % Hz === 0) this.goals();
      if (s.tick % (120 * Hz) === 0) s.wallet.sampleIncome(Math.floor(this.ordinaryIncome), this.minuteFloor);
    }

    works(i) {
      const f = this.state.facilities[i];
      if (f.finishAt && this.tick >= f.finishAt) {
        f.draining = true;
        if (this.active(i) === 0) {
          f.level++; f.finishAt = 0; f.draining = false; f.boardAt = f.runFrom = f.runUntil = 0;
          this.raise('opened', { index: i });
        }
      }
      if (i === this.batch && f.level > 0) this.cycle(i, f);
    }

    // ---------------------------------------------------------------- production
    make() {
      const s = this.state, f = s.facilities[0], slots = this.slots(0);
      if (f.draining) return;
      for (let k = 0; k < slots; k++) {
        if (this.taken[0][k] || f.ready[k] > s.tick || this.blocked(0, k)) continue;
        const r = this.random();
        const car = { id: ++s.ticket, look: Math.floor(r * 3), hue: Math.floor(this.random() * 12), parts: 0, value: 0, phase: 'work', goal: 0, slot: k, from: 0, d: 0, a: 0, since: s.tick, until: s.tick + this.workTicks(0), buyer: 0, share: zeros(this.line) };
        this.taken[0][k] = car;
        s.cars.push(car);
      }
    }
    workTicks(i) { const f = this.state.facilities[i]; return ticks(this.seconds(i, f.level, f.speed)); }

    nextGoal(i) { for (let k = i + 1; k < this.line; k++) if (this.state.facilities[k].level > 0) return k; return PARC; }

    // Une voiture finie ne quitte son poste que si la voie peut l'accueillir sans contact.
    release(car, from) {
      const goal = this.nextGoal(from), way = this.layout.flow(from, car.slot, goal), queue = this.streams.get(goal) || this.stream(goal);
      const pitch = this.site.pitch, cap = this.capacity(from, goal);
      let same = 0;
      for (const o of queue) {
        if (o.from === from) same++;
        if (Math.abs(o.d - way.length) < pitch * .985) return false;
      }
      if (same >= cap) return false;
      car.from = from; car.goal = goal; car.d = car.pd = way.length; car.phase = 'flow';
      let at = queue.length;
      while (at > 0 && queue[at - 1].d > car.d) at--;
      queue.splice(at, 0, car);
      this.leaving[from][car.slot] = car;
      return true;
    }
    capacity(from, goal) { return Math.floor((this.layout.route(from, goal).length + 6) / this.site.pitch); }
    stream(goal) { let q = this.streams.get(goal); if (!q) this.streams.set(goal, q = []); return q; }

    finish(car, i) {
      const f = this.state.facilities[i], worth = this.fare(i, f.level, f.fare);
      car.parts |= 1 << i; car.value += worth; car.share[i] = worth;
      f.served++;
    }

    moveCars() {
      const s = this.state, step = this.site.carSpeed / Hz, pitch = this.site.pitch;
      let gone = false;
      for (const c of s.cars) {
        c.pd = c.d; c.pa = c.a;
        switch (c.phase) {
          case 'work':
            if (s.tick < c.until) break;
            if (!(c.parts >> c.goal & 1)) this.finish(c, c.goal);
            { const i = c.goal, k = c.slot; if (this.release(c, i)) { this.taken[i][k] = null; s.facilities[i].ready[k] = s.tick + ticks(1.1); } }
            break;
          case 'grid':
            if (!s.cars.some(o => o.phase === 'grid' && o.slot < c.slot) && this.release(c, this.batch)) c.a = c.pa = 0;
            break;
          case 'access': {
            const way = c.goal === PARC ? this.layout.toStall(c.slot) : this.layout.access(c.goal, c.slot);
            c.a += step;
            if (c.a < way.length) break;
            c.a = way.length;
            if (c.goal === PARC) { c.phase = 'stock'; c.since = s.tick; }
            else if (c.goal === this.batch) { c.phase = 'seat'; c.since = s.tick; s.facilities[c.goal].boardAt = s.tick; }
            else { c.phase = 'work'; c.since = s.tick; c.until = s.tick + this.workTicks(c.goal); }
            break;
          }
          case 'sold': this.toPickup(c); break;
          case 'hand':
            if (c.until && s.tick >= c.until && (!this.lastAway || this.lastAway.phase !== 'away' || this.lastAway.a >= pitch)) {
              c.phase = 'away'; c.a = c.pa = 0; this.lastAway = c; this.outs.shift();
            } else if (!c.until) {
              // Portière ouverte tant que son client n'est pas monté ; elle se referme, puis la voiture part.
              const b = this.clientById(c.buyer);
              if (!b || b.phase === 'board' && b.a >= this.layout.toDoor(b.spot).length) { c.until = s.tick + ticks(Shut); if (b) b.phase = 'gone'; }
            }
            break;
          case 'away':
            c.a += Math.min(9, 4 + c.a * .16) / Hz;
            if (c.a >= this.layout.away.length) { c.phase = 'gone'; gone = true; }
            break;
        }
      }
      if (gone) s.cars = s.cars.filter(c => c.phase !== 'gone');
      for (const [goal, queue] of this.streams) this.flow(goal, queue, step, pitch);
      this.flowOut(step, pitch);
    }

    flow(goal, queue, step, pitch) {
      const last = this.entered.get(goal);
      let limit = last && last.phase === 'access' && last.goal === goal && last.a < pitch ? pitch - last.a : 0;
      for (const c of queue) {
        if (c.d > limit) c.d = Math.max(limit, c.d - step);
        limit = c.d + pitch;
      }
      const head = queue[0];
      if (!head || head.d > 1e-6 || limit < 0) return;
      const slot = goal === PARC ? this.freeStall() : this.freeSlot(goal);
      if (slot < 0) return;
      queue.shift();
      head.phase = 'access'; head.slot = slot; head.a = head.pa = 0; head.d = 0;
      this.entered.set(goal, head);
      if (goal === PARC) this.stalls[slot] = head; else this.taken[goal][slot] = head;
    }
    freeSlot(i) {
      const f = this.state.facilities[i];
      if (f.level === 0 || f.draining || (i === this.batch && f.runUntil)) return -1;
      const n = this.slots(i);
      for (let k = 0; k < n; k++) if (!this.taken[i][k] && !this.blocked(i, k)) return k;
      return -1;
    }
    // Le poste reste pris tant que la voiture finie n'a pas quitté l'emplacement. (La piste a deux grilles : rien à attendre.)
    blocked(i, k) {
      const o = this.leaving[i][k];
      return i !== this.batch && !!o && o.phase === 'flow' && o.from === i && this.layout.flow(i, k, o.goal).length - o.d < this.site.pitch;
    }
    get stallCount() { return this.site.parking.levels[this.state.parkingLevel - 1].stalls; }
    freeStall() { for (let k = 0; k < this.stallCount; k++) if (!this.stalls[k] && !this.outs.some(o => o.phase === 'out' && o.slot === k && this.layout.fromStall(k).length - o.d < this.site.pitch)) return k; return -1; }

    // Essai groupé, règle du skill « tycoon-cycles » : départ à plein, ou deux secondes après la dernière montée.
    cycle(i, f) {
      if (f.runUntil) {
        if (this.tick < f.runUntil) return;
        for (const c of this.taken[i]) if (c) { this.finish(c, i); c.phase = 'grid'; c.a = 0; }
        this.taken[i].fill(null);
        f.runUntil = f.runFrom = f.boardAt = 0;
        return;
      }
      if (!f.boardAt) return;
      let seated = 0;
      for (const c of this.taken[i]) if (c) { if (c.phase !== 'seat') return; seated++; }
      if (!seated) { f.boardAt = 0; return; }
      if (seated < this.slots(i) && !f.draining && this.tick - f.boardAt < 2 * Hz) return;
      // La piste doit être dégagée : personne sur la grille d'arrivée ni dans le dernier virage.
      for (const c of this.state.cars) {
        if (c.phase === 'grid') return;
        if (c.phase === 'flow' && c.from === i && c.d > this.layout.route(i, c.goal).length) return;
      }
      f.runFrom = this.tick; f.runUntil = this.tick + this.workTicks(i);
      for (const c of this.taken[i]) if (c) { c.phase = 'lap'; c.since = this.tick; }
      this.raise('started', { index: i });
    }

    // ---------------------------------------------------------------- livraison
    // La voiture quitte sa place quand elle est sûre de trouver son client à la remise : elle n'y arrête jamais les suivantes.
    toPickup(car) {
      const way = this.layout.fromStall(car.slot), pitch = this.site.pitch, b = this.clientById(car.buyer);
      if (b && b.phase === 'spot-walk' && (this.layout.toSpot(b.desk, b.spot).length - b.a + this.layout.toDoor(b.spot).length) / (this.site.walkSpeed * Hurry) > way.length / this.site.carSpeed) return;
      for (const o of this.outs) if (Math.abs(o.d - way.length) < pitch * .985) return;
      this.stalls[car.slot] = null;
      car.phase = 'out'; car.d = car.pd = way.length;
      let at = this.outs.length;
      while (at > 0 && this.outs[at - 1].d > car.d) at--;
      this.outs.splice(at, 0, car);
    }
    flowOut(step, pitch) {
      let limit = this.lastAway && this.lastAway.phase === 'away' ? Math.max(0, pitch - this.lastAway.a) : 0;
      for (const c of this.outs) {
        if (c.phase === 'out') {
          if (c.d > limit) c.d = Math.max(limit, c.d - step);
          if (c.d <= 1e-6) { c.phase = 'hand'; c.d = 0; c.until = 0; }
        }
        limit = c.d + pitch;
      }
    }

    // ---------------------------------------------------------------- clients
    get demand() {
      const s = this.state;
      let appeal = 0;
      s.facilities.forEach((f, i) => { if (f.level > 0) appeal += this.site.facilities[i].appeal * (1 + .15 * (f.level - 1)); });
      appeal += .12 * (s.parkingLevel - 1);
      return (1 + this.site.arrival.appealGain * appeal) * (.65 + .5 * s.rating);
    }
    get clientsPerMinute() { return 60 / this.site.arrival.seconds * this.demand; }

    arrivals() {
      const s = this.state;
      if (s.tick < s.nextClientAt) return;
      // Des écarts irréguliers, et plus longs quand la file est presque pleine.
      s.nextClientAt = s.tick + ticks(60 / this.clientsPerMinute * (.6 + .8 * this.random()) * (this.queue.length >= this.queuePlaces * .75 ? 1.4 : 1));
      // File pleine : une partie des passants renonce de loin, les autres viennent voir et repartent fâchés.
      if (this.queue.length >= this.queuePlaces) { if (this.random() < .4) this.refuse(null); return; }
      this.enter(false);
    }
    enter(coach) {
      const s = this.state, way = this.layout.walkIn(coach);
      for (const o of this.queue) if (Math.abs(o.d - way.length) < .78) return false;
      if (coach && s.clients.some(v => v.phase === 'home' && this.ahead(v, 0)[0] > Crossing)) return false;
      const v = { id: ++s.ticket, look: Math.floor(this.random() * 997), phase: 'queue', coach, d: way.length, a: 0, since: s.tick, until: 0, desk: -1, spot: -1, car: 0, sad: false, from: null, stay: 0 };
      v.stay = ticks(this.site.arrival.patience * (.8 + .4 * this.random()) * (coach ? 3 : 1));     // fixé à l'arrivée, propre à chacun
      s.clients.push(v);
      let at = this.queue.length;
      while (at > 0 && this.queue[at - 1].d > v.d) at--;
      this.queue.splice(at, 0, v);
      return true;
    }
    // Complet ou trop long : la personne ne paie pas et repart mécontente.
    refuse(v) {
      const s = this.state;
      let wait = 0;
      if (!v) { wait = this.pause(this.layout.wayHome(null), 1, 'home'); v = { id: ++s.ticket, look: Math.floor(this.random() * 997), coach: false, d: 0, since: s.tick, until: 0, desk: -1, spot: -1, car: 0, stay: 0 }; s.clients.push(v); v.from = null; }
      else { v.from = this.place(v); this.queue.splice(this.queue.indexOf(v), 1); }
      v.phase = 'home'; v.sad = true; v.a = -wait * this.site.walkSpeed / Hz;
      s.lost++;
      s.rating -= s.rating * .022;
    }

    place(v) { const way = this.layout.walkIn(v.coach); return way.point(way.length - v.d); }

    // ---------------------------------------------------------------- croisements à pied
    // Chacun marche à son pas sans jamais s'arrêter : c'est au départ qu'on choisit un moment où le chemin est libre.
    // Une distance négative est une attente : la personne n'est pas encore partie.
    ahead(v, k) {
      const L = this.layout, step = this.site.walkSpeed / Hz;
      switch (v.phase) {
        case 'desk-walk': return L.toDesk(v.desk).point(v.a + k * step);
        case 'spot-walk': return L.toSpot(v.desk, v.spot).point(v.a + k * step * Hurry);
        case 'board': return L.toDoor(v.spot).point(v.a + k * step * Hurry);
        default: return L.wayHome(v.from).point(v.a + k * step);
      }
    }
    // Personne à moins de Room sur ce chemin, si l'on part dans « wait » pas ?
    clear(way, wait, pace, ...phases) {
      const step = this.site.walkSpeed * pace / Hz, end = wait + Math.ceil(way.length / step);
      for (const v of this.state.clients) {
        if (!phases.includes(v.phase)) continue;
        for (let k = 0; k <= end; k += 2) {
          const p = way.point((k - wait) * step), q = this.ahead(v, k), x = p[0] - q[0], z = p[1] - q[1];
          if (x * x + z * z < Room * Room) return false;
        }
      }
      return true;
    }
    // Du car à la file, on coupe le chemin du retour, et une file pleine peut y arrêter quelqu'un : chacun son tour.
    get alighting() { return this.queue.some(v => v.coach && this.place(v)[1] < -23.3); }
    pause(way, pace, ...phases) { let k = 0; while (k < 10 * Hz && !this.clear(way, k, pace, ...phases)) k += 2; return k; }

    clientById(id) { return this.state.clients.find(v => v.id === id); }

    bestCar() {
      let best = null;
      for (let k = 0; k < this.stallCount; k++) {
        const c = this.stalls[k];
        if (c && c.phase === 'stock' && !c.buyer && (!best || c.value > best.value)) best = c;
      }
      return best;
    }

    moveClients() {
      const s = this.state, step = this.site.walkSpeed / Hz, shop = s.facilities[this.shop];
      let gone = false, limit = 0;
      for (const v of this.queue) {
        v.pd = v.d;
        if (v.d > limit) v.d = Math.max(limit, v.d - step);
        limit = v.d + .8;
      }
      const head = this.queue[0];
      if (head && head.d <= 1e-6 && !shop.draining) {
        let desk = -1;
        for (let j = 0; j < this.slots(this.shop) && desk < 0; j++) if (!this.taken[this.shop][j]) desk = j;
        const car = desk < 0 ? null : this.bestCar();        // la voiture est réservée avant l'encaissement
        if (car && this.clear(this.layout.toDesk(desk), 0, 1, 'spot-walk')) {
          this.queue.shift();
          car.buyer = head.id; head.car = car.id; head.phase = 'desk-walk'; head.desk = desk; head.a = 0;
          this.taken[this.shop][desk] = head;
        }
      }
      if (s.tick % Hz === 0)
        for (const v of this.queue.slice()) if (s.tick - v.since > v.stay && !this.alighting && this.clear(this.layout.wayHome(this.place(v)), 0, 1, 'home')) this.refuse(v);
      for (const v of s.clients) {
        v.pa = v.a;
        if (v.phase === 'desk-walk') {
          v.a += step;
          if (v.a >= this.layout.toDesk(v.desk).length) { v.phase = 'desk'; v.since = s.tick; v.until = s.tick + this.workTicks(this.shop); }
        } else if (v.phase === 'desk') { if (s.tick >= v.until) this.sell(v); }
        else if (v.phase === 'spot-walk') { v.a += step * Hurry; if (v.a >= this.layout.toSpot(v.desk, v.spot).length) { v.phase = 'wait'; v.a = v.pa = 0; } }
        else if (v.phase === 'home') { v.a += step; if (v.a >= this.layout.wayHome(v.from).length) v.phase = 'gone'; }
        if (v.phase === 'gone') { gone = true; this.freeSpot(v); }
      }
      this.boarding(step * Hurry);
      if (gone) s.clients = s.clients.filter(v => v.phase !== 'gone');
    }

    freeSpot(v) { if (v.spot >= 0 && this.spots[v.spot] === v.id) this.spots[v.spot] = 0; }
    // Chacun rejoint sa voiture à pied, dans l'ordre où elles se présentent, pour l'atteindre quand elle s'arrête.
    boarding(step) {
      const pace = this.site.walkSpeed * Hurry;
      let before = -1;                                                          // ce qu'il reste à marcher au client précédent
      for (const c of this.outs) {
        const v = this.clientById(c.buyer);
        if (!v || v.phase === 'gone') continue;
        const way = this.layout.toDoor(v.spot);
        if (v.phase === 'wait') {
          if (before >= 0 && way.length < before + .8 || way.length / pace < c.d / this.site.carSpeed || v.spot >= 10 && !this.clear(way, 0, Hurry, 'spot-walk')) return;
          v.phase = 'board'; this.freeSpot(v);
        }
        if (v.phase !== 'board') return;
        v.a = Math.max(v.a, Math.min(way.length, v.a + step, before < 0 ? way.length : way.length - before - .8));
        before = way.length - v.a;
      }
    }

    sell(v) {
      const s = this.state, car = s.cars.find(c => c.id === v.car), shop = s.facilities[this.shop];
      const margin = this.fare(this.shop, shop.level, shop.fare), boosted = this.boostLeft > 0;
      const price = this.income(car.value + margin), cash = price * (boosted ? 2 : 1), b = Math.floor(s.tick / BucketTicks) % Buckets;
      s.coins += cash; s.earned += cash; s.served++;
      s.income[b] += cash;
      car.share.forEach((w, i) => { if (w) s.facilities[i].sales[b] += this.income(w); });
      shop.sales[b] += this.income(margin); shop.served++;
      s.rating += (1 - s.rating) * (car.parts >> 7 & 1 ? .022 : .014);
      car.phase = 'sold';
      this.taken[this.shop][v.desk] = null;
      let n = this.spots.findIndex(x => !x);
      if (n < 0) n = this.spots.length - 1;
      this.spots[n] = v.id;
      const way = this.layout.toSpot(v.desk, n), wait = this.pause(way, Hurry, 'spot-walk', 'desk-walk', 'board');
      v.spot = n; v.phase = 'spot-walk'; v.a = v.pa = -wait * this.site.walkSpeed * Hurry / Hz;
      this.raise('sale', { coins: cash, at: this.layout.desk(v.desk) });
    }

    // ---------------------------------------------------------------- car de 50 clients
    get coachAvailable() { return this.state.coachArrival === 0 && this.state.wallet.queue === 0; }
    get coachProgress() {
      const s = this.state;
      return s.coachArrival === 0 ? 0 : clamp((s.coachEnd > 0 ? s.coachEnd - s.tick : s.tick + Travel - s.coachArrival) / Travel, 0, 1);
    }
    serviceCoach() {
      const s = this.state, w = s.wallet;
      if (s.coachArrival === 0) {
        if (w.queue === 0) return;
        s.coachArrival = s.tick + Travel; s.nextPassenger = s.coachArrival + Hz / 2; s.delivered = U.Wallet.CoachSize - w.queue;
      }
      if (w.queue > 0) {
        if (s.tick < s.nextPassenger || this.queue.length >= this.queuePlaces || !this.enter(true)) return;
        w.queue--; s.delivered++;
        s.nextPassenger = s.tick + ticks(.9);
      } else if (s.coachEnd === 0) s.coachEnd = s.tick + Travel;
      else if (s.tick >= s.coachEnd) s.coachArrival = s.coachEnd = s.nextPassenger = s.delivered = 0;
    }

    // ---------------------------------------------------------------- chiffres
    level(i) { return this.state.facilities[i].level; }
    slots(i, level = this.level(i)) { return level === 0 ? 0 : this.site.facilities[i].slots[level - 1]; }
    active(i) { let n = 0; for (const c of this.taken[i]) if (c) n++; return n; }
    waiting(i) { return i === this.shop ? this.queue.length : i === 0 ? 0 : (this.streams.get(i) || []).length; }
    queueCap(i) { return i === this.shop ? this.queuePlaces : i === 0 ? 0 : this.capacity(i - 1, i); }
    get queuePlaces() { return this.site.facilities[this.shop].queue[this.level(this.shop) - 1]; }
    get stock() { let n = 0; for (const c of this.stalls) if (c && c.phase !== 'access') n++; return n; }
    building(i) { return this.state.facilities[i].finishAt !== 0; }
    // Jamais 100 % avant l'ouverture : à l'échéance, il faut encore que le bâtiment se vide.
    buildProgress(i) {
      const f = this.state.facilities[i];
      return f.finishAt ? clamp(1 - (f.finishAt - this.tick) / Hz / this.site.facilities[i].work[f.level], 0, .99) : 1;
    }
    get parkingProgress() { const s = this.state; return s.parkingAt ? clamp(1 - (s.parkingAt - s.tick) / Hz / this.site.parking.levels[s.parkingLevel].work, 0, .99) : 1; }
    // Ce que des travaux terminés attendent encore pour ouvrir ; vide tant qu'il reste du temps.
    waitingFor(i) {
      const f = this.state.facilities[i];
      if (!f.finishAt || this.tick < f.finishAt) return '';
      if (i === this.shop) return 'Derniers clients';
      if (i === this.batch) return 'Fin du tour';
      return this.taken[i].every(c => !c || c.phase === 'work' && this.tick >= c.until) ? 'Voie occupée' : 'Dernière voiture';
    }
    seconds(i, level, speed) { const f = this.site.facilities[i]; return Math.max(.5, f.seconds * f.pace[Math.max(0, level - 1)] * (1 - .07 * (speed - 1))); }

    fare(i, level, fare) {
      const standard = Math.round(this.site.facilities[i].fare * (1 + .3 * (level - 1)));
      return Math.max(standard + fare - 1, Math.round(standard * (1 + .15 * (fare - 1))));
    }
    income(v) { return Math.floor(v * (100 + this.state.season * this.site.season.incomePercent) / 100); }

    preview(i, level, speed, fare) {
      const f = this.site.facilities[i], slots = this.slots(i, level), secs = this.seconds(i, level, speed), v = this.site.carSpeed;
      let rate;
      if (f.role === 'showroom') rate = 60 * slots / (secs + 4.2);
      else if (f.role === 'batch') rate = 60 * slots / (secs + Math.max(this.layout.access(i, 0).length / v, (this.layout.access(i, slots - 1).length + slots * this.site.grid) / v) + .4);
      else {
        let way = 0;
        for (let k = 0; k < slots; k++) way += (i === 0 ? 0 : this.layout.access(i, k).length) / slots;
        rate = Math.min(60 * slots / (secs + way / v + (i === 0 ? 1.1 : .3)), 60 * v / this.site.pitch);
      }
      return { slots, perMinute: Math.max(.1, Math.round(rate * 10) / 10), fare: level ? this.income(this.fare(i, level, fare)) : 0 };
    }
    now(i) { const f = this.state.facilities[i]; return f.level ? this.preview(i, f.level, f.speed, f.fare) : { slots: 0, perMinute: 0, fare: 0 }; }

    // La station la plus lente donne le rythme de toute l'usine.
    get bottleneck() {
      let best = -1, rate = 1e9;
      for (let i = 0; i < this.n; i++) if (this.level(i) > 0) { const r = this.now(i).perMinute; if (r < rate) { rate = r; best = i; } }
      return best;
    }
    get window() { return Math.max(1, Math.min(this.tick, (Buckets - 1) * BucketTicks + this.tick % BucketTicks)) / (60 * Hz); }
    get incomePerMinute() { return this.state.income.reduce((a, b) => a + b, 0) / this.window; }
    get ordinaryIncome() { return this.state.facilities.reduce((a, f) => a + f.sales.reduce((x, y) => x + y, 0), 0) / this.window; }
    get minuteFloor() { return Math.max(1, this.site.facilities[0].fare * 2); }
    get standardMinute() { return this.state.wallet.quoteMinute(Math.floor(this.ordinaryIncome), this.minuteFloor); }
    get carValue() { return this.state.facilities.reduce((a, f, i) => a + (f.level ? this.income(this.fare(i, f.level, f.fare)) : 0), 0); }
    get openCount() { return this.state.facilities.filter(f => f.level > 0).length; }

    // ---------------------------------------------------------------- achats
    seasonal(cost, zone) { return Math.floor(cost * (100 + this.state.season * this.site.season.pricePercent * zone) / 100); }
    purse(cost) { return !this.unlimited && this.coins < cost ? 'Solde insuffisant' : null; }

    // kind : level, speed, fare, zone, parking
    quote(kind, i) {
      const s = this.state, offer = (level, cost, reason) => ({ kind, index: i, level, cost, reason, max: cost < 0, available: reason === null });
      if (kind === 'zone') {
        if (i >= this.site.zones.length) return offer(s.zones, -1, 'Domaine complet');
        if (i !== s.zones) return offer(s.zones, -1, i < s.zones ? 'Ouvert' : 'Terrain précédent requis');
        const z = this.site.zones[i], price = this.seasonal(z.cost, i);
        return offer(s.zones, price, this.openCount < z.needOpen ? `Ouvrir ${z.needOpen} bâtiments (${this.openCount}/${z.needOpen})` : this.purse(price));
      }
      if (kind === 'parking') {
        const levels = this.site.parking.levels;
        if (s.parkingLevel >= levels.length) return offer(s.parkingLevel, -1, 'Niveau maximum');
        const price = levels[s.parkingLevel].cost;
        return offer(s.parkingLevel, price, s.parkingAt ? 'Travaux en cours' : this.purse(price));
      }
      const f = s.facilities[i], p = this.site.facilities[i], level = f[kind];
      const steps = kind === 'speed' ? p.speedCosts : p.fareCosts;
      if (kind === 'level' ? level >= p.slots.length : level > steps.length) return offer(level, -1, 'Niveau maximum');
      const cost = this.seasonal(kind === 'level' ? p.costs[level] : steps[level - 1], p.zone);
      const before = i > 0 && i < this.line ? i - 1 : -1;
      const reason = p.zone >= s.zones ? 'Terrain à acheter' : before >= 0 && s.facilities[before].level === 0 ? `Ouvrir ${this.site.facilities[before].label} d'abord`
        : this.building(i) ? 'Travaux en cours' : f.level === 0 && kind !== 'level' ? 'À construire' : this.purse(cost);
      return offer(level, cost, reason);
    }

    // Le devis est recalculé au clic : deux appuis ne dépensent qu'une fois.
    buy(shown) {
      if (!shown || !shown.available) return false;
      const now = this.quote(shown.kind, shown.index), s = this.state, i = shown.index;
      if (!now.available || now.level !== shown.level || now.cost !== shown.cost) return false;
      if (!this.unlimited) s.coins -= now.cost;
      if (shown.kind === 'level') s.facilities[i].finishAt = s.tick + ticks(this.site.facilities[i].work[now.level]);
      else if (shown.kind === 'zone') s.zones++;
      else if (shown.kind === 'parking') s.parkingAt = s.tick + ticks(this.site.parking.levels[s.parkingLevel].work);
      else s.facilities[i][shown.kind]++;
      s.hintSeen = true;
      this.raise('purchased', { index: i, coins: now.cost, upgrade: shown.kind });
      return true;
    }

    get boostLeft() { return clamp(this.state.boostThrough - this.tick, 0, BoostTicks); }
    quoteBoost() { return this.offered = { price: this.unlimited ? 0 : Math.max(BoostMinimum, Math.floor(this.coins * 35 / 100)) }; }
    canBoost(q) { return !!q && q === this.offered && this.boostLeft === 0 && (this.unlimited || this.coins >= q.price); }
    buyBoost(q) {
      if (!this.canBoost(q)) return false;
      this.offered = null; this.state.coins -= q.price; this.state.boostThrough = this.tick + BoostTicks;
      this.raise('boost', { coins: q.price });
      return true;
    }

    // ---------------------------------------------------------------- objectifs, millésime, absence
    goals() {
      const s = this.state, g = this.site.goals[s.goal];
      if (!g || this.goalProgress(g) < g.count) return;
      s.goal++;
      s.coins += g.reward || 0;
      this.raise('goal', { index: s.goal - 1, coins: g.reward || 0 });
    }
    goalProgress(g) {
      const s = this.state;
      switch (g.kind) {
        case 'served': return s.served;
        case 'parking': return s.parkingLevel;
        case 'stars': return Math.floor(s.rating * 50 + 1e-9);
        case 'level': return s.facilities.find(f => f.id === g.target).level;
        default: return g.count;
      }
    }
    get canStartSeason() { return this.state.zones >= this.site.zones.length && this.state.facilities.every(f => f.level >= 3); }
    startSeason() {
      if (this.showcase || !this.canStartSeason) return false;
      const old = this.state, next = this.fresh(), boost = this.boostLeft;
      old.wallet.newSeason();
      // Une saison garde les joyaux, l'historique et les clients du car qui ne sont pas encore descendus.
      Object.assign(next, { wallet: old.wallet, season: old.season + 1, name: old.name, seed: old.seed, lastUtc: old.lastUtc, ticket: old.ticket, hintSeen: true, rating: old.rating });
      const queue = old.wallet.queue;
      old.wallet.queue = 0;
      this.state = next;
      this.restore();
      Object.assign(this.state, { served: old.served, earned: old.earned, goal: old.goal, boostThrough: boost ? this.tick + boost : 0 });   // le bonus reprend où il en était
      this.state.wallet.queue = queue;
      this.offered = null;
      this.raise('season', { index: this.state.season });
      return true;
    }

    markTime(utc) { this.state.lastUtc = Math.max(this.state.lastUtc, utc); }
    creditAbsence(utc) {
      const s = this.state;
      let credit = 0;
      if (s.lastUtc > 0 && utc > s.lastUtc && s.tick >= 60 * Hz) {
        const secs = Math.min(this.site.offlineLimitSeconds, utc - s.lastUtc);
        credit = Math.floor(this.ordinaryIncome / 60 * secs * this.site.offlineRate);
        s.coins += credit;
        s.wallet.rememberReturn(credit, secs);
      }
      this.markTime(utc);
      return credit;
    }

    // ---------------------------------------------------------------- reprise
    // Les files et les réservations se déduisent des voitures et des clients : rien n'est enregistré en double.
    restore() {
      const s = this.state, need = (ok, what) => { if (!ok) throw new Error('Sauvegarde incompatible · ' + what); };
      need(s && s.schema === 1 && s.site === this.site.id, 'jeu ou version');
      s.wallet = new U.Wallet(s.wallet);
      s.wallet.validate();
      need(Number.isSafeInteger(s.coins) && s.coins >= 0 && s.tick >= 0 && s.seed > 0 && s.rating >= 0 && s.rating <= 1, 'compteurs');
      need(s.zones >= 1 && s.zones <= this.site.zones.length && s.parkingLevel >= 1 && s.parkingLevel <= this.site.parking.levels.length, 'domaine');
      need(Array.isArray(s.facilities) && s.facilities.length === this.n && s.income.length === Buckets, 'contenu');
      s.facilities.forEach((f, i) => {
        const p = this.site.facilities[i];
        need(f.id === p.id && f.level >= 0 && f.level <= p.slots.length && f.speed >= 1 && f.speed <= p.speedCosts.length + 1 && f.fare >= 1 && f.fare <= p.fareCosts.length + 1, 'bâtiment ' + p.id);
        need(!f.finishAt || f.level < p.slots.length, 'travaux ' + p.id);
      });
      this.streams = new Map(); this.entered = new Map();
      for (let i = 1; i < this.line; i++) this.stream(i);     // ordre fixe : une reprise rejoue exactement la même partie
      this.stream(PARC);
      this.taken = this.site.facilities.map(f => new Array(f.slots[f.slots.length - 1]).fill(null));
      this.leaving = this.taken.map(l => l.map(() => null));
      this.stalls = new Array(this.site.parking.levels[this.site.parking.levels.length - 1].stalls).fill(null);
      this.outs = []; this.queue = []; this.spots = zeros(20); this.lastAway = null;
      const put = (list, k, v) => { need(k >= 0 && k < list.length && !list[k], 'place réservée'); list[k] = v; };
      for (const c of s.cars) {
        need(Number.isFinite(c.d) && Number.isFinite(c.a) && c.value >= 0, 'voiture');
        c.pd = c.d; c.pa = c.a;
        if (c.phase === 'flow') {
          this.stream(c.goal).push(c);
          const o = this.leaving[c.from][c.slot];
          if (!o || this.layout.flow(c.from, c.slot, c.goal).length - c.d < this.layout.flow(o.from, o.slot, o.goal).length - o.d) this.leaving[c.from][c.slot] = c;
        }
        else if (c.phase === 'access' || c.phase === 'work' || c.phase === 'seat' || c.phase === 'lap') {
          put(c.goal === PARC ? this.stalls : this.taken[c.goal], c.slot, c);
          const e = this.entered.get(c.goal);
          if (c.phase === 'access' && (!e || c.a < e.a)) this.entered.set(c.goal, c);
        } else if (c.phase === 'stock' || c.phase === 'sold') put(this.stalls, c.slot, c);
        else if (c.phase === 'out' || c.phase === 'hand') this.outs.push(c);
        else if (c.phase === 'away') { if (!this.lastAway || c.a < this.lastAway.a) this.lastAway = c; }
        else need(c.phase === 'grid', 'étape');
      }
      const near = (a, b) => a.d - b.d;
      for (const q of this.streams.values()) q.sort(near);
      this.outs.sort((a, b) => (a.phase === 'hand' ? -1 : 0) - (b.phase === 'hand' ? -1 : 0) || a.d - b.d);
      for (const v of s.clients) {
        v.pd = v.d; v.pa = v.a;
        if (v.phase === 'queue') this.queue.push(v);
        else if (v.phase === 'desk-walk' || v.phase === 'desk') { put(this.taken[this.shop], v.desk, v); need(s.cars.some(c => c.id === v.car && c.buyer === v.id), 'voiture promise'); }
        else if (v.phase === 'spot-walk' || v.phase === 'wait') this.spots[v.spot] = v.id;
        if (v.phase === 'wait') v.a = v.pa = 0;                                                       // d'avant le 1er janvier : la marche du comptoir y restait comptée
        if (v.stay === undefined) v.stay = ticks(this.site.arrival.patience * (v.coach ? 3 : 1));
      }
      this.queue.sort(near);
    }
    serialize() { return JSON.stringify(this.state, (k, v) => k === 'pd' || k === 'pa' ? undefined : v); }

    // ---------------------------------------------------------------- où se trouve qui (lu par le dessin)
    placeCar(c, t) {
      const L = this.layout, mix = (p, v) => (p === undefined ? v : p + (v - p) * t);
      let line, at;
      switch (c.phase) {
        case 'work': { const f = this.site.facilities[c.goal]; return { x: f.x, z: f.z + c.slot * this.site.bay, dx: f.dir, dz: 0 }; }
        case 'flow': line = L.flow(c.from, c.slot, c.goal); at = line.length - mix(c.pd, c.d); break;
        case 'access': line = c.goal === PARC ? L.toStall(c.slot) : L.access(c.goal, c.slot); at = mix(c.pa, c.a); break;
        case 'stock': case 'sold': line = L.toStall(c.slot); at = line.length; break;
        case 'out': line = L.fromStall(c.slot); at = line.length - mix(c.pd, c.d); break;
        case 'hand': line = L.fromStall(c.slot); at = line.length; break;
        case 'away': line = L.away; at = mix(c.pa, c.a); break;
        case 'seat': case 'lap': case 'grid': {
          const f = this.state.facilities[this.batch], loop = L.loop;
          let p = L.seat(c.slot);
          if (c.phase === 'grid') p += L.shift;
          else if (c.phase === 'lap') {
            const q = clamp((this.tick - 1 + t - f.runFrom) / (f.runUntil - f.runFrom), 0, 1);
            const e = q < .18 ? q * q / .36 : q > .82 ? .82 - (1 - q) * (1 - q) / .36 : q - .09;   // accélération, vitesse, freinage
            p += (L.shift + loop.length) * e / .82;
          }
          p %= loop.length;
          const [x, z] = loop.point(p), a = loop.point((p - .6 + loop.length) % loop.length), b = loop.point((p + .6) % loop.length), n = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1;
          return { x, z, dx: (b[0] - a[0]) / n, dz: (b[1] - a[1]) / n };
        }
        default: return null;
      }
      const [x, z] = line.point(at), [dx, dz] = line.dir(at);
      return { x, z, dx, dz };
    }
    placeClient(v, t) {
      const L = this.layout, mix = (p, x) => (p === undefined ? x : p + (x - p) * t);
      let line, at, moving = true;
      switch (v.phase) {
        case 'queue': line = L.walkIn(v.coach); at = line.length - mix(v.pd, v.d); moving = v.pd - v.d > 1e-4; break;
        case 'desk-walk': line = L.toDesk(v.desk); at = mix(v.pa, v.a); break;
        case 'desk': { const [x, z] = L.desk(v.desk); return { x, z, dx: 0, dz: 1, moving: false, at: 0 }; }
        case 'spot-walk':
          if (v.a <= 0) { const [x, z] = L.desk(v.desk); return { x, z, dx: 0, dz: 1, moving: false, at: 0 }; }
          line = L.toSpot(v.desk, v.spot); at = Math.max(0, mix(v.pa, v.a)); break;
        case 'board': line = L.toDoor(v.spot); at = mix(v.pa, v.a); moving = v.a - v.pa > 1e-4; if (!moving && at >= line.length - .01) { const [x, z] = line.point(at); return { x, z, dx: 0, dz: -1, moving, at: 0 }; } break;
        case 'wait': { const [x, z] = L.spot(v.spot); return { x, z, dx: 0, dz: -1, moving: false, at: 0 }; }
        case 'home': if (v.a < 0) return null; line = L.wayHome(v.from); at = Math.max(0, mix(v.pa, v.a)); break;
        default: return null;
      }
      const [x, z] = line.point(at), [dx, dz] = line.dir(at, .3);
      return { x, z, dx, dz, moving, at };
    }
  }
  Object.assign(FactorySession, { Hz, Buckets, PARC, BoostTicks, BoostMinimum });
  U.FactorySession = FactorySession;
})(Usine);
