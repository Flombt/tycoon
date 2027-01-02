// Port de ParkSession.cs pour une usine : ce ne sont plus des visiteurs qui circulent, ce sont les cuvettes.
// Tout avance ici à 30 pas par seconde, écran allumé ou non. Règles reprises du dépôt :
//  - une pièce sur le tapis n'est jamais bloquée par une autre ; un atelier plein est contourné, avec une issue définie ;
//  - une place réservée appartient toujours à une pièce vivante ;
//  - la simulation décide, l'image suit : where() donne la position, le rendu n'en invente aucune.
(function (TF) {
  'use strict';
  const HZ = 30, STEP = 1 / HZ, BUCKETS = 12, BUCKET = 10 * HZ, SCHEMA = 1;
  const P = { BELT: 0, LINE: 1, LOAD: 2, SEATED: 3, WORK: 4, DONE: 5, UNLOAD: 6, OUT: 7, STOCK: 8, CARRY: 9 };
  const V = { ROAD: 0, WAIT: 1, ENTER: 2, BACK: 3, DOCK: 4, READY: 5, LEAVE: 6 };
  const LOAD = 21, UNLOAD = 18, STAGGER = 6, STORE = 24, GAP = 1.32;
  const { SPUR, GRID, belts, joints, yard, wallet, WALLET } = TF;
  const ticks = s => Math.max(1, Math.round(s * HZ));
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
  const lerp = (a, b, t) => a + (b - a) * t;
  const sum = a => { let n = 0; for (const v of a) n += v; return n; };
  const need = (ok, what) => { if (!ok) throw new Error('Sauvegarde incompatible · ' + what); };
  const count = n => Number.isSafeInteger(n) && n >= 0;

  class Session {
    constructor(site, saved, options = {}) {
      this.site = site; this.unlimited = !!options.unlimited; this.showcase = false; this.listeners = [];
      this.frames = site.facilities.map(TF.frame);
      this.gate = site.facilities.findIndex(f => f.role === 'gate');
      this.source = site.facilities.findIndex(f => f.role === 'source');
      // Entrée et sortie de chaque atelier, mesurées sur chaque version du tapis.
      this.ports = belts.map((belt, e) => site.facilities.map((f, i) => f.zone > e || f.role === 'gate' ? null :
        { in: f.role === 'source' ? -1 : belt.near(...this.frames[i].world(-SPUR.u, 0)), out: belt.near(...this.frames[i].world(SPUR.u, 0)) }));
      this.state = saved || Session.fresh(site);
      this.restore();
      if (!saved) this.warm();
    }

    static fresh(site) {
      return {
        schema: SCHEMA, site: site.id, tick: 0, coins: site.startingCoins, earned: 0, served: 0, season: 0, zones: 1, goal: 0, parking: 1, parkingAt: 0,
        nextVanAt: Math.max(1, site.trafic.ouverture) * HZ, nextItem: 1, nextVan: 1, ticket: 1, seed: 2463534242, rating: 0.45, boostThrough: 0, lastUtc: 0, name: site.title, hintSeen: false, reducedMotion: false,
        income: Array(BUCKETS).fill(0), wallet: wallet.fresh(), items: [], vans: [], carriers: [],
        facilities: site.facilities.map(f => ({ id: f.id, level: f.openLevel, speed: 1, fare: 1, served: 0, finishAt: 0, boardAt: 0, runUntil: 0, outAt: 0, draining: false, sales: Array(BUCKETS).fill(0), miss: Array(BUCKETS).fill(0) })),
      };
    }

    warm() {   // réservé au calcul du barème : une vraie partie ouvre vide (warmSeconds vaut 0)
      if (!this.site.warmSeconds) return;
      for (let k = this.site.warmSeconds * HZ; k > 0; k--) this.step();
      const s = this.state;
      s.coins = this.site.startingCoins; s.earned = s.served = s.goal = 0; s.income.fill(0);
      for (const f of s.facilities) { f.served = 0; f.sales.fill(0); f.miss.fill(0); }
    }

    // « Tout au maximum » : l'usine terminée, à regarder. Jamais enregistrée.
    static complete(site) {
      const s = Session.fresh(site);
      s.zones = site.zones.length; s.parking = site.parking.levels.length; s.goal = site.goals.length; s.hintSeen = true;
      s.facilities.forEach((f, i) => { f.level = site.facilities[i].levels.length; f.speed = f.fare = 5; });
      const full = new Session(site, s, { unlimited: true });
      full.showcase = true;
      for (let k = 200 * HZ; k > 0; k--) full.step();
      return full;
    }

    get tick() { return this.state.tick; }
    get coins() { return this.state.coins; }
    on(fn) { if (!this.listeners.includes(fn)) this.listeners.push(fn); }   // reliée deux fois, entendue une seule
    raise(kind, data) { for (const fn of this.listeners) fn(kind, data || {}); }
    random() {
      let x = this.state.seed;
      x ^= x << 13; x ^= x >>> 17; x ^= x << 5; x >>>= 0;
      this.state.seed = x;
      return (x & 0xffffff) / 0x1000000;
    }

    // ------------------------------------------------------------------ un pas de simulation
    step() {
      const s = this.state;
      s.tick++;
      if (s.tick % BUCKET === 0) {
        const b = s.tick / BUCKET % BUCKETS;
        s.income[b] = 0;
        for (const f of s.facilities) { f.sales[b] = 0; f.miss[b] = 0; }
      }
      this.bucket = Math.floor(s.tick / BUCKET) % BUCKETS;
      this.works();
      this.moveBelt();
      for (let i = 0; i < s.facilities.length; i++) if (s.facilities[i].level && i !== this.gate) this.serve(i);
      this.carry();
      this.traffic();
      this.goals();
      if (s.tick % (120 * HZ) === 0) wallet.sampleIncome(s.wallet, Math.round(this.incomePerMinute), this.minuteFloor);
    }

    works() {
      const s = this.state;
      s.facilities.forEach((f, i) => {
        if (!f.finishAt || s.tick < f.finishAt) return;
        f.finishAt = 0; f.level++;
        this.raise('opened', { index: i, first: f.level === 1 });
      });
      if (s.parkingAt && s.tick >= s.parkingAt) { s.parkingAt = 0; s.parking++; this.raise('opened', { parking: true }); }
    }

    moveBelt() {
      const s = this.state, now = s.zones - 1, v = this.site.beltSpeed * STEP;
      for (let n = this.belt.length - 1; n >= 0; n--) {
        const it = this.belt[n], from = it.along;
        it.along += v;
        if (it.side > 0) it.side = Math.max(0, it.side - v);
        // Le tapis s'est allongé : la pièce garde son ancien tracé jusqu'au raccord, sans saut.
        while (it.epoch < now) {
          const j = joints[it.epoch];
          if (it.along <= j.before) it.epoch++;
          else if (it.along >= j.after) { it.along += j.shift; it.epoch++; } else break;
        }
        if (it.along >= belts[it.epoch].length) { this.belt.splice(n, 1); this.shelve(it); continue; }
        const ports = this.ports[it.epoch];
        for (let i = 0; i < ports.length; i++) {
          const p = ports[i], f = s.facilities[i];
          if (!p || !f.level || p.in < 0 || !(p.in <= it.along && p.in > it.along - v - 1e-9) || it.mask & 1 << i || it.seen === i) continue;
          it.seen = i;
          if (this.lines[i].length < this.queuePlaces(i)) {
            this.belt.splice(n, 1);
            it.phase = P.LINE; it.at = i; it.along = 0; it.side = 0; it.ticket = s.ticket++;
            this.lines[i].push(it);
          } else { it.missed++; it.frown = s.tick; f.miss[this.bucket]++; }
          break;
        }
      }
    }

    serve(i) {
      const s = this.state, f = s.facilities[i], spec = this.site.facilities[i], slots = this.slotsOf[i], line = this.lines[i], out = this.outs[i];
      const v = this.site.beltSpeed * STEP, limit = this.slots(i), batch = spec.batch;
      line.forEach((it, k) => { it.along = Math.min(it.along + v, SPUR.far - k * SPUR.pitch); });
      out.forEach((it, k) => { if (it.phase === P.OUT) it.along = Math.max(it.along - v, SPUR.near + k * SPUR.pitch); });

      // La sortie s'insère entre deux pièces du tapis, jamais dessus.
      const head = out[0];
      if (head && head.phase === P.OUT && head.along <= SPUR.near + 1e-6) {
        const e = s.zones - 1, at = this.ports[e][i].out;
        let clear = true;
        for (const it of this.belt) if (it.epoch === e && Math.abs(it.along - at) < GAP) { clear = false; break; }
        if (clear) { out.shift(); head.phase = P.BELT; head.epoch = e; head.along = at; head.side = SPUR.near; head.at = -1; this.belt.push(head); }
      }

      let seated = 0, loading = 0;
      for (let k = 0; k < slots.length; k++) {
        const it = slots[k];
        if (!it) continue;
        if (it.phase === P.LOAD && s.tick >= it.until) {
          if (batch) { it.phase = P.SEATED; f.boardAt = s.tick; }
          else { it.phase = P.WORK; it.since = s.tick; it.until = s.tick + ticks(this.seconds(i, f.level, f.speed)); }
        }
        if (it.phase === P.LOAD) loading++;
        if (it.phase === P.SEATED) seated++;
        if (it.phase === P.WORK && !batch && s.tick >= it.until) this.finish(it, i);
        if (it.phase === P.DONE && s.tick >= f.outAt && out.length < 7) {
          f.outAt = s.tick + STAGGER; slots[k] = null;
          it.phase = P.UNLOAD; it.since = s.tick; it.until = s.tick + UNLOAD; it.ticket = s.ticket++; it.from = k;
          out.push(it);
        }
      }
      for (const it of out) if (it.phase === P.UNLOAD && s.tick >= it.until) { it.phase = P.OUT; it.along = SPUR.far; }

      if (batch) {   // départ : complet, ou deux secondes après le dernier embarquement (skill tycoon-cycles)
        if (f.runUntil && s.tick >= f.runUntil) { f.runUntil = 0; f.draining = true; for (const it of slots) if (it) this.finish(it, i); }
        if (f.draining && !slots.some(it => it && it.phase === P.DONE)) f.draining = false;   // la place vidée se remplit aussitôt
        if (!f.runUntil && !f.draining && seated && !loading && (seated >= limit || s.tick - f.boardAt >= 2 * HZ)) {
          f.runUntil = s.tick + ticks(this.seconds(i, f.level, f.speed));
          for (const it of slots) if (it) { it.phase = P.WORK; it.since = s.tick; it.until = f.runUntil; }
          this.raise('cycle', { index: i });
        }
        if (f.runUntil) return;
      }
      if (i === this.source) {
        if (this.stock.length >= this.queuePlaces(this.gate) || s.tick < this.site.trafic.ouverture * HZ) return;       // entrepôt plein, ou usine qui ouvre : les presses attendent
        for (let k = 0; k < limit; k++) if (!slots[k]) {
          const it = { id: s.nextItem++, look: Math.floor(this.random() * 1000), mask: 0, value: 0, missed: 0, seen: -1, phase: P.WORK, at: i, slot: k, from: k, along: 0, side: 0, epoch: 0,
            ticket: 0, frown: -9999, carrier: -1, since: s.tick, until: s.tick + ticks(this.seconds(i, f.level, f.speed)) };
          s.items.push(it); slots[k] = it;
        }
        return;
      }
      const first = line[0];
      if (first && first.along >= SPUR.far - 0.02) for (let k = 0; k < limit; k++) if (!slots[k]) {
        line.shift(); slots[k] = first;
        first.phase = P.LOAD; first.slot = k; first.since = s.tick; first.until = s.tick + LOAD;
        break;
      }
    }

    finish(it, i) {
      const f = this.state.facilities[i];
      it.phase = P.DONE; it.mask |= 1 << i; it.value += this.fare(i, f.level, f.fare);
      f.served++; f.sales[this.bucket]++;
    }

    shelve(it) {
      const used = new Set(this.stock.map(o => o.slot));
      let k = 0; while (used.has(k)) k++;
      const s = this.state;
      it.phase = P.STOCK; it.slot = k; it.at = this.gate; it.since = s.tick; it.until = s.tick + STORE; it.ticket = s.ticket++;
      this.stock.push(it);
    }

    carry() {
      const s = this.state, g = this.gate, f = s.facilities[g], n = this.slots(g);
      while (s.carriers.length < n) s.carriers.push({ item: 0, van: 0, since: 0, dropAt: 0, until: 0, x: 0, z: 0, to: 0 });
      s.carriers.forEach((c, k) => {
        if (c.item && s.tick >= c.dropAt) {
          const it = this.held[k], van = s.vans.find(o => o.id === c.van);
          this.sell(it, van);
          van.got++; van.coming--;
          this.held[k] = null; c.item = 0;
          if (van.got >= van.load) { van.phase = V.READY; van.since = s.tick; }
        }
        if (c.until > s.tick || c.item || k >= n) return;
        const van = s.vans.filter(o => o.phase === V.DOCK && o.got + o.coming < o.load && !(this.echu(o) && o.got + o.coming)).sort((a, b) => this.rang(a) - this.rang(b) || a.id - b.id)[0];
        const p = van ? this.stock.findIndex(o => s.tick >= o.until) : -1;
        if (p < 0) return;
        const it = this.stock.splice(p, 1)[0], spot = TF.stockSpot(it.slot), time = ticks(this.seconds(g, f.level, f.speed));
        c.item = it.id; c.van = van.id; c.since = s.tick; c.dropAt = s.tick + Math.max(1, Math.round(time * 0.6)); c.until = s.tick + time;
        c.x = spot.x; c.z = spot.z; c.to = this.bayX(van);
        it.phase = P.CARRY; it.carrier = k; this.held[k] = it; van.coming++;
      });
    }

    sell(it, van) {
      const s = this.state, g = this.gate, f = s.facilities[g];
      const base = this.income(it.value + this.fare(g, f.level, f.fare)), paid = base * (this.boostLeft ? 2 : 1) * (van.kind ? 2 : 1);
      s.coins += paid; s.earned += paid; s.served++; van.paid += paid;
      s.income[this.bucket] += base;                       // les bonus ne gonflent jamais le revenu de référence
      f.served++; f.sales[this.bucket]++;
      let done = 0; for (let m = it.mask; m; m &= m - 1) done++;
      s.rating += (done / (done + it.missed) - s.rating) * 0.03;
      s.items.splice(s.items.indexOf(it), 1);
      this.raise('sale', { coins: paid, van });
    }

    bayX(van) { return yard.bays[van.bay]; }
    // Chaque camion sait dès son arrivée combien de temps il reste à quai. L'heure venue, il ne réserve plus rien, attend ce qui est en chemin et part.
    // Il ne repart jamais vide : s'il n'a rien reçu, la prochaine pièce est pour lui. La commande du festival, payée d'avance, attend d'être complète.
    echu(v) { return v.stay > 0 && v.phase === V.DOCK && this.state.tick >= v.since + v.stay; }
    rang(v) { return this.echu(v) && !v.got ? 0 : v.since + (v.stay || Math.round(this.site.trafic.sejour[0] * HZ)); }

    traffic() {
      const s = this.state, L = this.dock(), T = this.site.trafic;
      for (const v of s.vans) if (this.echu(v) && !v.coming && (v.got || !s.items.length)) { v.phase = V.READY; v.since = s.tick; }
      const docking = s.vans.some(v => v.phase === V.ROAD || v.phase === V.WAIT);
      if (!docking && s.tick >= s.nextVanAt) {
        let bay = 0;
        while (bay < L.bays && s.vans.some(v => v.bay === bay)) bay++;
        if (bay < L.bays) {
          const group = s.wallet.queue > 0;
          if (group) s.wallet.queue = 0;
          s.vans.push({ id: s.nextVan++, kind: group ? 1 : 0, bay, look: Math.floor(this.random() * 1000), load: group ? WALLET.GroupSize : L.load, got: 0, coming: 0, paid: 0, phase: V.ROAD, along: s.nextVan === 2 ? T.avance : 0, since: s.tick, clear: false,
            stay: group || !T.sejour[1] ? 0 : ticks(T.sejour[0] + (T.sejour[1] - T.sejour[0]) * this.random()) });
          const libres = L.bays - s.vans.length, hasard = T.ecart ? 1 - T.ecart + 2 * T.ecart * this.random() : 1;
          s.nextVanAt = s.tick + ticks(L.gap / (0.8 + 0.4 * s.rating) * hasard * (L.bays > 2 && libres < 2 ? T.plein : T.vide));
        }
      }
      // Une seule manœuvre à la fois dans la cour, et les départs passent avant les arrivées.
      const busy = s.vans.some(v => v.phase === V.ENTER || v.phase === V.BACK || v.phase === V.LEAVE && !v.clear);
      if (!busy) {
        const out = s.vans.filter(v => v.phase === V.READY).sort((a, b) => a.since - b.since)[0], next = s.vans.find(v => v.phase === V.WAIT);
        if (out) { out.phase = V.LEAVE; out.along = 0; this.raise('departure', { van: out }); } else if (next) { next.phase = V.ENTER; next.along = 0; }
      }
      for (let n = s.vans.length - 1; n >= 0; n--) {
        const v = s.vans[n], w = yard.paths(this.bayX(v));
        const go = (line, speed, then) => { v.along += speed * STEP; if (v.along >= line.length) { v.along = 0; v.phase = then; v.since = s.tick; } };
        if (v.phase === V.ROAD) go(w.road, 11, V.WAIT);
        else if (v.phase === V.ENTER) go(w.enter, 6, V.BACK);
        else if (v.phase === V.BACK) go(w.back, 3.4, V.DOCK);
        else if (v.phase === V.LEAVE) {
          v.along += Math.min(9, 3 + v.along * 0.25) * STEP;
          if (v.along > 9.5) v.clear = true;
          if (v.along >= w.leave.length) s.vans.splice(n, 1);
        }
      }
    }

    goals() {
      const s = this.state, g = this.site.goals[s.goal];
      if (!g || this.goalProgress(g) < g.count) return;
      s.goal++; s.coins += g.reward;
      this.raise('goal', { goal: g });
    }
    goalProgress(g) {
      const s = this.state;
      switch (g.kind) {
        case 'served': return s.served;
        case 'zone': return s.zones;
        case 'parking': return s.parking;
        case 'stars': return Math.floor(10 + s.rating * 40);
        case 'open': return this.openCount;
        default: return s.facilities[this.index(g.target)].level;
      }
    }
    index(id) { return this.site.facilities.findIndex(f => f.id === id); }

    // ------------------------------------------------------------------ positions
    spot(i, k) {
      const spec = this.site.facilities[i], g = spec.hidden ? [0, 4.6] : GRID[k % 6];
      return this.frames[i].world(g[0], g[1]);
    }
    where(it) {
      const s = this.state, t = it.until > it.since ? clamp((s.tick - it.since) / (it.until - it.since), 0, 1) : 1;
      const hop = (a, b, y0, y1, h) => ({ x: lerp(a[0], b[0], t), z: lerp(a[1], b[1], t), y: lerp(y0, y1, t) + Math.sin(Math.PI * t) * h, hidden: false, grow: 1 });
      const flat = (p, y) => ({ x: p[0], z: p[1], y, hidden: false, grow: 1 });
      const H = 0.55, fr = this.frames[it.at], hidden = it.at >= 0 && !!this.site.facilities[it.at].hidden;
      switch (it.phase) {
        case P.BELT: { const q = belts[it.epoch].at(it.along); return { x: q.x - q.dz * it.side, z: q.z + q.dx * it.side, y: H, hidden: false, grow: 1 }; }
        case P.LINE: return flat(fr.world(-SPUR.u, it.along), H);
        case P.LOAD: { const q = hop(fr.world(-SPUR.u, SPUR.far), this.spot(it.at, it.slot), H, 0.75, 1.5); if (hidden) q.grow = 1 - 0.5 * t * t; return q; }
        case P.SEATED: case P.WORK: case P.DONE: { const q = flat(this.spot(it.at, it.slot), 0.75); q.hidden = hidden; if (it.at === this.source) q.grow = it.phase === P.WORK ? 0.12 + 0.88 * t : 1; return q; }
        case P.UNLOAD: { const q = hop(this.spot(it.at, it.from), fr.world(SPUR.u, SPUR.far), 0.75, H, 1.5); if (hidden) q.grow = 0.5 + 0.5 * t; return q; }
        case P.OUT: return flat(fr.world(SPUR.u, it.along), H);
        case P.STOCK: { const b = TF.stockSpot(it.slot); return hop([3, 9], [b.x, b.z], H, 0.3 + b.y, 1.2 + b.y); }
        default: { const c = this.carrier(it.carrier); return { x: c.x, z: c.z, y: 1.15, hidden: false, grow: 1 }; }
      }
    }
    carrier(k) {   // le manutentionnaire : prend, marche jusqu'à la porte, revient
      const s = this.state, c = s.carriers[k], home = [4.2 + k * 1.9, 0.2];
      if (!c || s.tick >= c.until) return { x: home[0], z: home[1], dx: 0, dz: -1, busy: false, loaded: false };
      const lane = -0.75 + k * 0.34, legs = c.item ? [[c.x, c.z], [c.x, lane], [c.to, lane], [c.to, -1.9]] : [[c.to, -1.9], [c.to, lane], [home[0], lane], home];
      const line = new TF.Line(legs), t = c.item ? (s.tick - c.since) / (c.dropAt - c.since) : (s.tick - c.dropAt) / (c.until - c.dropAt), q = line.at(line.length * clamp(t, 0, 1));
      return { x: q.x, z: q.z, dx: q.dx, dz: q.dz, busy: true, loaded: !!c.item };
    }
    vanPose(v) {
      const w = yard.paths(this.bayX(v));
      let q, back = 1;
      if (v.phase === V.ROAD) q = w.road.at(v.along); else if (v.phase === V.WAIT) q = w.enter.at(0); else if (v.phase === V.ENTER) q = w.enter.at(v.along);
      else if (v.phase === V.BACK) { q = w.back.at(v.along); back = -1; } else if (v.phase === V.LEAVE) q = w.leave.at(v.along); else { q = w.back.at(1e9); back = -1; }
      return { x: q.x, z: q.z, dx: q.dx * back, dz: q.dz * back };
    }

    // ------------------------------------------------------------------ absences, saisons, reprise
    creditAbsence(utc) {
      const s = this.state;
      let credit = 0;
      if (s.lastUtc > 0 && utc > s.lastUtc && s.tick >= 60 * HZ) {
        const seconds = Math.min(this.site.offlineLimitSeconds, utc - s.lastUtc);
        credit = Math.floor(this.incomePerMinute / 60 * seconds * this.site.offlineRate);
        s.coins += credit;
        wallet.rememberReturn(s.wallet, credit, seconds);
      }
      s.lastUtc = Math.max(s.lastUtc, utc);
      return credit;
    }
    get canStartSeason() { return !this.showcase && this.state.zones >= this.site.zones.length && this.state.facilities.every(f => f.level >= 3); }
    startSeason() {
      if (!this.canStartSeason) return false;
      const reste = this.boostLeft, s = this.state, n = Session.fresh(this.site), keep = { wallet: s.wallet, season: s.season + 1, name: s.name, hintSeen: true, reducedMotion: s.reducedMotion, lastUtc: s.lastUtc, seed: s.seed, rating: s.rating };
      Object.assign(keep.wallet, { baseCash: 0, absenceSeconds: 0, typicalMinute: 0 });
      wallet.dismiss(keep.wallet);
      this.state = Object.assign(n, keep);
      this.restore();
      this.rouvrir(reste, s.seed, s.rating);
      this.raise('season');
      return true;
    }

    // L'usine rouvre, sans bruit. Le temps payé des gains doublés ne s'use pas pendant ce réglage.
    rouvrir(reste, seed, rating) {
      const l = this.listeners; this.listeners = []; this.warm(); this.listeners = l;
      Object.assign(this.state, { seed, rating, boostThrough: reste ? this.tick + reste : 0 });
    }
    // « Réinitialiser » : tout repart, sauf ce qui n'appartient pas à l'usine.
    static recommencer(vieille) {
      const s = vieille.state, w = s.wallet, n = new Session(vieille.site, null, { unlimited: vieille.unlimited });
      n.state.wallet = Object.assign(wallet.fresh(), { gems: w.gems, day: w.day, dailyClaim: w.dailyClaim, activeToday: w.activeToday, quiet: w.quiet });
      n.state.name = s.name; n.state.lastUtc = s.lastUtc; if (vieille.boostLeft) n.state.boostThrough = n.tick + vieille.boostLeft;
      return n;
    }

    restore() {   // ce qui se déduit des pièces est recalculé, jamais cru sur parole
      const s = this.state, site = this.site, n = site.facilities.length;
      need(s && s.schema === SCHEMA && s.site === site.id, 'jeu ou version');
      need(['tick', 'coins', 'earned', 'served', 'season', 'goal', 'nextItem', 'nextVan', 'ticket', 'boostThrough', 'lastUtc', 'parkingAt'].every(k => count(s[k])) && s.seed > 0, 'compteurs');
      need(s.zones >= 1 && s.zones <= site.zones.length && s.parking >= 1 && s.parking <= site.parking.levels.length && s.rating >= 0 && s.rating <= 1, 'domaine');
      need(Array.isArray(s.items) && Array.isArray(s.vans) && Array.isArray(s.carriers) && s.income.length === BUCKETS && s.facilities.length === n, 'contenu');
      wallet.validate(s.wallet);
      s.facilities.forEach((f, i) => need(f.id === site.facilities[i].id && f.level >= 0 && f.level <= site.facilities[i].levels.length && f.speed >= 1 && f.speed <= 5 && f.fare >= 1 && f.fare <= 5 &&
        (!f.finishAt || f.level < site.facilities[i].levels.length), 'atelier ' + site.facilities[i].id));
      this.belt = []; this.stock = []; this.held = [];
      this.lines = site.facilities.map(() => []); this.outs = site.facilities.map(() => []); this.slotsOf = site.facilities.map(() => []);
      this.bucket = Math.floor(s.tick / BUCKET) % BUCKETS;
      const byId = new Set(), vans = new Map(s.vans.map(v => [v.id, v]));
      for (const v of s.vans) { need(v.bay >= 0 && v.bay < site.parking.levels[s.parking - 1].bays && v.phase >= 0 && v.phase <= 6 && v.got + v.coming <= v.load && count(v.stay || 0), 'camion'); v.coming = 0; if (v.stay === undefined) v.stay = v.kind ? 0 : Math.round(site.trafic.sejour[0] * HZ); }
      for (const it of s.items) {
        need(!byId.has(it.id) && it.phase >= 0 && it.phase <= 9 && Number.isFinite(it.along) && count(it.value), 'cuvette'); byId.add(it.id);
        if (it.phase === P.BELT) { need(it.epoch >= 0 && it.epoch < s.zones, 'tapis'); this.belt.push(it); continue; }
        if (it.phase === P.STOCK) { this.stock.push(it); continue; }
        if (it.phase === P.CARRY) {
          const c = s.carriers[it.carrier];
          need(c && c.item === it.id && vans.has(c.van), 'manutention');
          this.held[it.carrier] = it; vans.get(c.van).coming++; continue;
        }
        need(it.at >= 0 && it.at < n && s.facilities[it.at].level > 0, 'atelier de la pièce');
        if (it.phase === P.LINE) this.lines[it.at].push(it);
        else if (it.phase === P.UNLOAD || it.phase === P.OUT) this.outs[it.at].push(it);
        else { need(it.slot >= 0 && it.slot < this.slots(it.at) && !this.slotsOf[it.at][it.slot], 'place réservée'); this.slotsOf[it.at][it.slot] = it; }
      }
      for (const l of [this.stock, ...this.lines, ...this.outs]) l.sort((a, b) => a.ticket - b.ticket);
      s.carriers.forEach((c, k) => need(!c.item || this.held[k], 'manutentionnaire'));
    }
  }

  Object.assign(TF, { Session, HZ, STEP, BUCKETS, BUCKET, PHASE: P, VAN: V, ticks, clamp, lerp, sum });
})(globalThis.TF = globalThis.TF || {});
