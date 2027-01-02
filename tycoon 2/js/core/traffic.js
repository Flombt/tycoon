// Voitures, navette et piétons du parking. Portage de Core/ParkSession.Traffic.cs.
// Chaque trajet est connu à l'avance, et ne commence que s'il ne croisera personne : rien ne freine ni ne se chevauche.
(function () {
  'use strict';
  const S = T.Session, { P, Line, Course } = T, { HZ, STEP, ticks, clamp } = S;
  const BEAT = 3, LANE = 1.55, AXLE = .95, CAR = .85, BUS = 1.15, PERSON = .22, KERBS = .3;
  const LENGTH = 2.96, WIDTH = 1.48, BUS_LENGTH = 6.2, BUS_WIDTH = 2;
  // Une voiture prête passe avant les nouvelles après PRIORITY, un piéton après CROSSING ; au-delà de FIXED, une réservation ne recule plus.
  const PRIORITY = ticks(12), CROSSING = ticks(20), FIXED = ticks(50), OVERDUE = ticks(18), WEARY = ticks(32), DROP = ticks(.6), BOARD = ticks(.4), DOORS = ticks(.3);
  const stay = level => Math.max(3.5, level.shuttleSeats * .6 + 1.2);
  const row = rank => (rank >> 1) * .66, file = rank => .3 + rank % 2 * .62;

  // Un trajet à pied. Chacun tient sa droite, sauf entre deux voitures où il n'y a pas la place.
  class Trail {
    constructor(line, leaving) {
      this.line = line;
      const G = .1, n = Math.ceil(line.length / G) + 2;
      this.s = new Float32Array(n);
      this.hx = new Float32Array(n);
      this.hz = new Float32Array(n);
      for (let i = 0; i < n; i++) {
        const d = i * G, car = leaving ? line.length - d : d, a = line.at(d + .5), b = line.at(d - .5), l = Math.hypot(a.x - b.x, a.z - b.z);
        this.s[i] = car < 1.6 ? 0 : .2;
        if (l > .1 || i === 0) { this.hx[i] = (a.x - b.x) / (l || 1); this.hz[i] = (a.z - b.z) / (l || 1); } else { this.hx[i] = this.hx[i - 1]; this.hz[i] = this.hz[i - 1]; }
      }
      for (let i = 1; i < n; i++) this.s[i] = Math.min(this.s[i], this.s[i - 1] + .025);
      for (let i = n - 2; i >= 0; i--) this.s[i] = Math.min(this.s[i], this.s[i + 1] + .025);
    }
    mix(a, d) { d = clamp(d / .1, 0, a.length - 1.001); const i = d | 0; return a[i] + (a[i + 1] - a[i]) * (d - i); }
    side(d) { return this.mix(this.s, d); }
    heading(d) { const x = this.mix(this.hx, d), z = this.mix(this.hz, d), l = Math.hypot(x, z) || 1; return P(x / l, 0, z / l); }
    at(d, right) { const h = this.heading(d), p = this.line.at(d); return P(p.x + h.z * right, 0, p.z - h.x * right); }
  }

  const drive = (course, seconds, sense) => {
    const d = course.at(seconds), l = course.line, at = l.at(d), a = l.at(d + AXLE), b = l.at(d - AXLE), n = Math.hypot(a.x - b.x, a.z - b.z) || 1;
    return { at, nose: P((a.x - b.x) / n * sense, 0, (a.z - b.z) / n * sense) };
  };
  const leaving = (s, t) => t < s.back.seconds + KERBS ? drive(s.back, t, -1) : drive(s.leave, t - s.back.seconds - KERBS, 1);
  // Quatre disques par battement couvrent toute la voiture.
  const discs = (seconds, at) => {
    const n = Math.ceil(seconds * HZ / BEAT) + 1, r = new Float32Array(8 * n);
    for (let k = 0; k < n; k++) { const q = at(k * BEAT * STEP); for (let j = 0; j < 4; j++) { r[8 * k + 2 * j] = q.at.x + q.nose.x * (j - 1.5) * .74; r[8 * k + 2 * j + 1] = q.at.z + q.nose.z * (j - 1.5) * .74; } }
    return r;
  };
  const meet = (a, na, sa, b, nb, sb, gap) => {
    const shift = Math.round((sa - sb) / BEAT), la = a.length / na / 2, lb = b.length / nb / 2, g = gap * gap;
    for (let k = Math.max(0, -shift); k < la && k + shift < lb; k++) {
      const p = k * na * 2, q = (k + shift) * nb * 2;
      if (na * nb > 1 && Math.abs(a[p] - b[q]) + Math.abs(a[p + 1] - b[q + 1]) > 8) continue;
      for (let i = 0; i < na; i++) for (let j = 0; j < nb; j++) {
        const x = a[p + 2 * i] - b[q + 2 * j], z = a[p + 2 * i + 1] - b[q + 2 * j + 1];
        if (x * x + z * z < g) return true;
      }
    }
    return false;
  };

  const methods = {
    pave() {
      const p = this.site.parking, hall = this.network.nodes[p.node];
      this.kerb = new Line([P(hall.x, 0, p.road + 3.3 + .45), hall]);
      const fast = 9, slow = 3.8, step = this.step_ * BEAT;
      const steps = trail => {
        const n = Math.ceil(trail.line.length / step) + 1, r = new Float32Array(2 * n);
        for (let k = 0; k < n; k++) { const q = trail.at(k * step, trail.side(k * step)); r[2 * k] = q.x; r[2 * k + 1] = q.z; }
        return r;
      };
      this.stalls = new Map();
      for (const s of p.spots) {
        const a = new Line(s.arrive, 2.1), b = new Line(s.back, 2.1), c = new Line(s.leave, 2.1);
        let road = 0, lot = c.length;
        while (a.at(road).x < -17) road += .5;
        while (c.at(lot).x > 17) lot -= .5;
        const home = s.walk.slice().reverse();
        home[0] = this.kerb.at(0);
        const st = {
          id: s.id, walk: new Trail(new Line(s.walk), false), home: new Trail(new Line(home), true),
          arrive: new Course(a, d => d < road ? fast : slow, fast, 0, 2.4, 2.4), back: new Course(b, () => 1.9, 0, 0, 1.6, 1.8),
          leave: new Course(c, d => d > lot ? fast : slow, 0, fast, 2.6, 2.4)
        };
        st.arriving = discs(st.arrive.seconds, t => drive(st.arrive, t, 1));
        st.away = st.back.seconds + KERBS + st.leave.seconds;
        st.leaving = discs(st.away, t => leaving(st, t));
        st.walking = steps(st.walk);
        st.returning = steps(st.home);
        this.stalls.set(s.id, st);
      }
      this.lots = p.levels.map(l => new Map(l.places.map(id => [id, this.stalls.get(id)])));
      this.nearest = this.lots.map(m => [...m.values()].sort((a, b) => a.walk.line.length - b.walk.line.length || a.id - b.id));
      // La navette : elle vient de l'est par la voie du haut, s'arrête dans sa baie, repart vers l'ouest.
      const bay = this.network.nodes[p.shuttleNode].z - 2.3, pts = p.north.map(q => {
        const u = clamp((Math.abs(q.x - p.shuttleX) - 2) / 9, 0, 1), k = q.z > p.road - 1 ? 1 - u * u * (3 - 2 * u) : 0;
        return P(q.x, 0, q.z + (bay - q.z) * k);
      });
      const cut = pts.findIndex(q => q.x <= p.shuttleX);
      const stop = P(p.shuttleX, 0, bay);
      this.busIn = new Course(new Line(pts.slice(0, cut).concat([stop])), () => 11, 11, 0, 2.6, 2.6);
      this.busOut = new Course(new Line([stop].concat(pts.slice(cut))), () => 11, 0, 11, 2.2, 2.6);
    },
    stay(level) { return stay(level); },
    lot(level) { return this.lots[level - 1]; },
    stallOf(c) { return this.stalls.get(c.stall); },
    get shuttleSpec() { return this.site.parking.levels[this.state.shuttleLevel - 1]; },

    carPose(c, time) {
      const s = this.stallOf(c), t = time - c.since * STEP;
      return c.phase === 'arrive' ? drive(s.arrive, t, 1) : c.phase === 'garee' ? drive(s.arrive, 1e9, 1) : leaving(s, t);
    },
    // Elle suit l'horloge ; shuttleAt est son premier passage à l'arrêt.
    shuttle(time) {
      const level = this.shuttleSpec;
      if (level.shuttleSeats <= 0) return null;
      const t = time - this.state.shuttleAt * STEP, period = level.shuttleSeconds, wait = stay(level);
      if (t < -this.busIn.seconds) return null;
      // Un tour sans personne à déposer ni à reprendre n'a pas lieu. Les suivants sont attendus tant qu'ils ne sont pas décidés.
      if (this.state.busSkips && this.turn(Math.floor(time * HZ + .01)) === this.state.busTurn) return null;
      const phase = t < 0 ? t + period : t % period;
      if (phase > period - this.busIn.seconds) return drive(this.busIn, phase - period + this.busIn.seconds, 1);
      if (phase < wait) return { at: this.busOut.line.at(0), nose: P(-1, 0, 0), stopped: true };
      return phase - wait < this.busOut.seconds ? drive(this.busOut, phase - wait, 1) : null;
    },

    // ---------------------------------------------------------------- une navette vient pour quelqu'un
    // Le tour n va de son entrée sur la route à la suivante. Qui vient, et si elle vient, se décide juste avant.
    turn(tick) { return Math.max(0, Math.floor((tick - this.state.shuttleAt + ticks(this.busIn.seconds)) / ticks(this.shuttleSpec.shuttleSeconds)) + 1); },
    get busPlaces() {
      const seats = this.shuttleSpec.shuttleSeats, most = this.site.maxVisitors;
      return seats <= 0 ? 0 : Math.min(most - this.site.arrival.groupMax, Math.max(seats + Math.ceil(seats / 2) + 1, Math.floor(most * this.site.arrival.busShare)));
    },
    dispatch(turn) {
      const s = this.state, seats = this.shuttleSpec.shuttleSeats;
      let riders = 0, home = 0;
      for (const v of s.visitors) { if (v.car === -1) riders++; if (v.phase === 'navette') home++; }
      const room = Math.min(seats, this.busPlaces - riders), admit = !this.closed && !s.opening && s.tick >= s.nextBusArrival && room > 0;
      s.busTurn = turn;
      // Ceux qui rentrent gardent leur horaire ; seules les arrivées sont rares.
      s.busLoad = admit ? Math.min(room, Math.ceil(seats * (.5 + .5 * this.random()))) : 0;
      if (admit) s.nextBusArrival = s.tick + S.BUS_GAP + ticks(25 * this.random());
      s.busSkips = s.busLoad === 0 && home === 0;
    },

    safe(trip, car) {
      const n = car ? 4 : 1, s = this.state, now = s.tick;
      for (const c of s.cars) {
        if (c.phase === 'garee') continue;
        const st = this.stallOf(c);
        if (meet(trip, n, now, c.phase === 'arrive' ? st.arriving : st.leaving, 4, c.since, CAR + (car ? CAR : PERSON))) return false;
      }
      if (car) for (const v of s.visitors) {
        if (v.phase !== 'parking') continue;
        const st = this.stallOf(this.carById.get(v.car));
        if (meet(trip, 4, now, v.leaving ? st.returning : st.walking, 1, v.since, CAR + PERSON)) return false;
      }
      return !this.bus(trip, n, now);
    },
    // La navette sera-t-elle sur ce trajet s'il commence à cet instant ? Son horaire se calcule une fois par pas.
    bus(trip, n, at) {
      if (this.shuttleSpec.shuttleSeats <= 0) return false;
      const now = this.tick, gap = BUS + (n > 1 ? CAR + .2 : 1.2), len = trip.length / n / 2, from = (at - now) / BEAT * 2;
      if (this.busTick !== now) { this.busTick = now; this.buses = []; }
      for (let h = 0; h < 2 * len; h++) {
        const o = (h >> 1) * n * 2;
        if (trip[o + 1] < this.site.parking.road - 4.5) continue;      // au sud de la route, la navette ne passe jamais
        while (this.buses.length <= from + h) this.buses.push(this.shuttle((now + this.buses.length * BEAT * .5) * STEP));
        const bus = this.buses[from + h];
        if (!bus || Math.abs(bus.at.x - trip[o]) > 9) continue;
        for (let j = -1; j < 2; j++) for (let i = 0; i < n; i++) {
          const x = trip[o + 2 * i] - bus.at.x - bus.nose.x * j * 2, z = trip[o + 2 * i + 1] - bus.at.z - bus.nose.z * j * 2;
          if (x * x + z * z < gap * gap) return true;
        }
      }
      return false;
    },

    // ---------------------------------------------------------------- un parking plein se vide de front
    // Chaque voiture prête réserve le premier instant où sa voie se libère dans la demi-minute, la plus patiente d'abord.
    // Qui peut partir maintenant part, si chaque réservation plus ancienne tient encore à deux secondes près :
    // une voiture ne retient jamais une voie libre. Après cinquante secondes, une réservation ne recule plus.
    empty() {
      const s = this.state, now = s.tick, turns = [], moving = this.moving = [], booked = this.booked;
      for (const c of s.cars) {
        if (this.ready(c)) turns.push(c);
        else if (c.phase !== 'garee') { const st = this.stallOf(c); moving.push({ trip: c.phase === 'arrive' ? st.arriving : st.leaving, n: 4, since: c.since }); }
      }
      for (const v of s.visitors) if (v.phase === 'parking') { const st = this.stallOf(this.carById.get(v.car)); moving.push({ trip: v.leaving ? st.returning : st.walking, n: 1, since: v.since }); }
      turns.sort((a, b) => a.until - b.until || a.id - b.id);
      for (const c of turns) {
        const trip = this.stallOf(c).leaving, at = this.opening(trip, now, booked.length < 5 ? now + ticks(30) : now);
        if (at < 0) continue;
        if (at === now) {
          moving.push({ trip, n: 4, since: now });
          if (booked.every(b => this.opening(b.trip, b.at, b.last) >= 0)) { this.setOff(c); continue; }
          moving.pop();
        }
        if (booked.length < 5) booked.push({ trip, at, last: now > c.until + FIXED ? at : at + ticks(2) });
      }
    },
    // Le premier instant entre deux dates où une voiture ne croise personne. Un obstacle à la fois, jusqu'à ce qu'aucun ne la retarde.
    opening(trip, at, last) {
      const moving = this.moving, n = moving.length;
      for (let clear = 0, k = 0; clear <= n; k = (k + 1) % (n + 1), clear++)
        while (k === n ? this.bus(trip, 4, at) : meet(trip, 4, at, moving[k].trip, moving[k].n, moving[k].since, CAR + (moving[k].n > 1 ? CAR : PERSON))) {
          if ((at += 2 * BEAT) > last) return -1;
          clear = 0;
        }
      return at;
    },
    setOff(c) {
      const s = this.state, kept = (this.tick - c.since) * STEP;
      s.turnover = this.turnover + (kept - this.turnover) * .12;
      c.phase = 'part'; c.since = this.tick; c.until = this.tick + ticks(this.stallOf(c).away);
    },
    // Personne ne s'engage à pied devant les deux premières réservations : sinon la foule qui rentre retient une voiture sans fin.
    yields(steps) {
      for (let k = 0; k < 2 && k < this.booked.length; k++) if (meet(steps, 1, this.tick, this.booked[k].trip, 4, this.booked[k].at, CAR + PERSON)) return false;
      return true;
    },

    ready(c) { return c.phase === 'garee' && c.toDrop === 0 && c.away === 0 && this.tick > c.until + ticks(1.2); },
    // Une place est libre dès que sa voiture recule ; la suivante ne vient que si sa voie le permet.
    get held() { let n = 0; for (const c of this.state.cars) if (c.phase !== 'part') n++; return n; },
    get motorists() { let n = 0; for (const v of this.state.visitors) if (v.car >= 0) n++; for (const c of this.state.cars) n += c.toDrop; return n; },
    // Le parc ouvre vide : ses deux premières voitures se suivent, avec des familles entières.
    get early() { return this.state.nextCar - this.state.openedAt < 2; },
    // Le temps qu'une voiture garde sa place, appris de celles qui sont parties.
    get turnover() { return this.state.turnover > 0 ? this.state.turnover : 40 + 2.2 * this.nearest[this.state.parkingLevel - 1][0].arrive.seconds + 1.2 * this.visit; },
    // Ce que le parc attire le premier jour, pour comparer avec aujourd'hui.
    get firstDay() {
      if (!this._first) { let appeal = 0; for (const f of this.site.facilities) if (f.openLevel > 0) appeal += f.appeal * (1 + .15 * (f.openLevel - 1)); this._first = (1 + this.site.arrival.appealGain * appeal) * .875; }
      return this._first;
    },
    // Les voitures viennent au rythme où les places se libèrent, à intervalles irréguliers, plus longs quand c'est presque plein.
    nextGap() {
      const a = this.site.arrival, stalls = this.site.parking.levels[this.state.parkingLevel - 1].stalls;
      if (this.early) return Math.max(3, a.gapMin * (.7 + .3 * this.random()));
      const family = (a.groupMin + a.groupMax) * .5, room = Math.min(Math.max(1, stalls * a.fill - 1), Math.max(1, this.site.maxVisitors - this.busPlaces) * .92 / family);
      const full = clamp(this.held / room, 0, 1.15), least = Math.min(2.2, a.gapMin), eager = clamp(a.gapMin * this.firstDay / Math.max(.1, this.demand), least, a.gapMin);
      let gap = Math.max(eager, this.turnover / room * (.7 + .36 * full));
      if (this.held >= stalls * a.packed) gap = Math.max(gap, a.gapFull);          // les dernières places se donnent lentement : un grand parking continue de respirer
      const luck = this.random();
      return clamp(gap * (.78 + .44 * luck), least, a.gapMax * (.7 + .3 * luck));
    },
    // Presque plus de place : les familles arrivées depuis le plus longtemps terminent, quelques-unes à la fois.
    sendHome() {
      const s = this.state, soon = s.tick + ticks(45), stalls = this.site.parking.levels[s.parkingLevel - 1].stalls;
      let oldest = null, going = 0;
      for (const c of s.cars) {
        if (c.phase !== 'garee' || c.toDrop > 0) continue;
        if (c.homeAt <= soon || this.ready(c)) going++;
        else if (s.tick >= c.since + ticks(Math.max(75, this.visit * this.site.arrival.visitKept)) && (!oldest || c.id < oldest.id)) oldest = c;
      }
      if (oldest && going < Math.max(2, Math.floor(stalls / 6)) + (this.held >= stalls ? 1 : 0)) oldest.homeAt = soon;
    },
    // Avance de la toute première voiture sur sa route : elle part une demi-seconde avant d'entrer dans la vue. La page dit ce que
    // sa caméra montre (`sight`) ; sans page, la vue s'arrête à seize mètres de l'entrée.
    approach(st) {
      let t = 0;
      for (; t < 30 * HZ; t += BEAT) { const q = drive(st.arrive, t * STEP, 1); if (this.sight ? this.sight(q.at, q.nose) : Math.abs(q.at.x) <= 16) break; }
      return Math.max(0, Math.floor((t - ticks(.5)) / BEAT) * BEAT);
    },

    arrivals() {
      const s = this.state, now = s.tick, site = this.site, a = site.arrival, beat = now % BEAT === 0, stalls = site.parking.levels[s.parkingLevel - 1].stalls;
      // Un parking plein laisse d'abord sortir qui attend depuis longtemps ; un piéton patient passe avant les nouvelles voitures.
      let first = null, patient = null;
      const held = this.held, wait = held >= stalls ? ticks(3) : PRIORITY;    // la prochaine voiture attend justement cette place
      for (const c of s.cars) if (this.ready(c) && now > c.until + wait && (!first || c.until < first.until)) first = c;
      const yields = !!first, turn = !yields || now % (2 * BEAT) === 0;
      for (const v of this.waiting) if (now > v.since + CROSSING && (!patient || v.since < patient.since)) patient = v;
      const people = !!patient && (!first || patient.since < first.until), seats = site.maxVisitors - this.busPlaces;
      // Entre deux départs, une voiture attendue depuis longtemps entre quand même : la route n'a jamais l'air fermée.
      const due = !this.closed && now >= s.nextCarAt && (yields || people) && now > s.carAt + OVERDUE && held < stalls &&
        (!first || now < first.until + WEARY) && this.motorists + a.groupMin <= seats;
      this.booked = [];
      if (now % HZ === 0 && held >= stalls) this.sendHome();
      if (yields && turn && !people && !due) this.empty();
      if (!this.closed && beat && (!yields && !people || due) && now >= s.nextCarAt) {
        const least = this.early ? Math.min(3, a.groupMax) : a.groupMin, group = due ? a.groupMin : least + Math.floor(this.random() * (a.groupMax - least + 1)), room = this.motorists + group <= seats;
        let any = false, place = null, tries = 0;
        if (room) for (const st of this.nearest[s.parkingLevel - 1]) {
          if (tries === 4) break;
          if (s.cars.some(c => c.stall === st.id && c.phase !== 'part')) continue;
          any = true;
          tries++;
          if (this.safe(st.arriving, true)) { place = st; break; }
        }
        if (place) {
          const since = now - (s.opening ? this.approach(place) : 0);
          s.opening = false;
          const c = { id: ++s.nextCar, stall: place.id, look: Math.floor(this.random() * 6), group, toDrop: group, away: 0, trees: 0, phase: 'arrive', since, until: since + ticks(place.arrive.seconds), nextDrop: 0, wants: 1 + Math.floor(this.random() * 4), homeAt: 0 };
          s.cars.push(c);
          this.carById.set(c.id, c);
          s.carAt = now;
          s.nextCarAt = now + ticks(this.nextGap());
          if (this.held >= stalls * (s.turnover > 0 ? a.crowded : .5) || this.motorists >= seats * .75) this.sendHome();
        } else if (any) s.nextCarAt = now + 2 * BEAT;
        else { if (room) s.full++; this.sendHome(); s.nextCarAt = now + HZ; }
      }
      for (let i = 0; i < s.cars.length; i++) {
        const c = s.cars[i];
        // La durée de la visite est fixée ici, une fois pour toutes.
        if (c.phase === 'arrive' && now >= c.until) { c.phase = 'garee'; c.until = now; c.nextDrop = now + ticks(.5); c.homeAt = now + ticks(this.budget(c.id)); }
        else if (c.phase === 'garee' && c.toDrop > 0) {
          if (yields || due || !beat || now < c.nextDrop || !this.safe(this.stallOf(c).walking, false)) continue;      // leurs places ont été gardées à l'entrée de la voiture
          c.nextDrop = now + ticks(.9);
          c.toDrop--; c.away++;
          c.until = now;
          const v = this.newcomer(site.parking.node, c.id);
          v.phase = 'parking';
          if (c.wants > 0) v.wants = c.wants;            // une famille partage son programme et revient ensemble
        } else if (this.ready(c)) {
          if (!yields && !people && !due && beat && (now / BEAT + c.id) % 6 === 0 && this.safe(this.stallOf(c).leaving, true)) this.setOff(c);
        } else if (c.phase === 'part' && now >= c.until) { this.carById.delete(c.id); s.cars.splice(i--, 1); }
      }
      // Au passage piéton on part deux par deux, dès que la voie est libre jusqu'à sa propre voiture.
      if (beat && turn && !due) for (let i = 0; i < this.waiting.length && i < 2; i++) {
        const v = this.waiting[i], home = this.stallOf(this.carById.get(v.car)).returning;
        if (v.along > row(i) + .02 || !this.safe(home, false) || !this.yields(home)) continue;
        this.waiting.splice(i--, 1);
        v.phase = 'parking';
        v.since = now;
        v.along = v._before = 0;
        v.from = v.to;
      }
      const level = this.shuttleSpec;
      if (level.shuttleSeats <= 0) return;
      if (this.turn(now) > s.busTurn) this.dispatch(this.turn(now));
      if (s.busSkips || now < s.shuttleAt) return;
      // Une occasion par place dans chaque sens : on descend dès l'arrêt, on monte jusqu'à la fermeture des portes.
      const phase = (now - s.shuttleAt) % ticks(level.shuttleSeconds), leave = ticks(stay(level)) - DOORS - phase;
      if (leave < 0) return;
      if (!this.closed && phase % DROP === 0 && phase / DROP < s.busLoad) this.decide(this.newcomer(site.parking.shuttleNode, -1));
      if (leave % BOARD === 0 && leave / BOARD < level.shuttleSeats) for (const v of s.visitors) if (v.phase === 'navette' && v.until === 0) { v.until = now; break; }
    },

    // Une portière reste ouverte pendant la descente, et s'ouvre avant que le passager qui revient ne l'atteigne.
    doorOpen(c) {
      if (c.phase !== 'garee') return false;
      if (c.toDrop > 0 || this.tick < c.nextDrop) return true;
      for (const v of this.state.visitors) if (v.car === c.id && v.phase === 'parking' && v.leaving && this.stallOf(c).home.line.length - v.along <= 1.4) return true;
      return false;
    },

    // Un niveau s'ouvre dès la fin des travaux : aucune place existante ne bouge. Le nouvel horaire de la navette
    // attend qu'elle soit loin, puis que tous les trajets déjà calculés soient finis.
    enlarge() {
      const s = this.state;
      if (s.parkingAt !== 0 && s.tick >= s.parkingAt) { s.parkingAt = 0; s.parkingLevel++; this.raise('ouvert', -1, { upgrade: 'parking' }); }
      if (s.shuttleLevel === s.parkingLevel || s.tick % BEAT !== 0 || this.shuttle(s.tick * STEP)) return;
      let last = s.tick;
      for (const c of s.cars) if (c.phase !== 'garee') last = Math.max(last, c.until);
      for (const v of s.visitors) if (v.phase === 'parking') { const st = this.stallOf(this.carById.get(v.car)); last = Math.max(last, v.since + Math.ceil((v.leaving ? st.home : st.walk).line.length / this.step_)); }
      s.shuttleLevel = s.parkingLevel;
      s.shuttleAt = Math.ceil((last + ticks(this.busIn.seconds + 1.5)) / BEAT) * BEAT;
      s.busTurn = s.busLoad = 0;
      s.busSkips = true;
      this.busTick = -1;
    },

    cross(v) {
      const c = this.carById.get(v.car), s = this.stallOf(c), before = v.along;
      v.along = (this.tick - v.since) * this.step_;
      v.walked += v.along - before;
      if (v.along < (v.leaving ? s.home : s.walk).line.length) return true;
      if (!v.leaving) { v.along = v._before = 0; v.phase = 'marche'; this.decide(v); return true; }
      c.away--;
      c.until = this.tick;
      if (v.tree) { c.trees++; c.kind = v.tree - 1; c.net = v.net; }
      this.farewell(v);
      return false;
    },
    kerbStep(v) {
      const rank = this.waiting.indexOf(v), next = Math.max(row(rank), v.along - this.step_);
      if (v.along > next) { v.walked += v.along - next; v.along = next; }
      v.aside += clamp(file(rank) - v.aside, -this.step_ * .5, this.step_ * .5);
    },
    crossing(v) {
      if (v.phase === 'trottoir') { const on = this.kerb.at(v.along); return { at: P(on.x - v.aside, 0, on.z), face: P(0, 0, -1), pose: 'debout', moving: v.along < v._before - .001 }; }
      const s = this.stallOf(this.carById.get(v.car)), l = v.leaving ? s.home : s.walk, park = v.leaving ? v.along : l.line.length - v.along;
      let side = l.side(v.along);
      if (park < 8) side += ((v.leaving ? v.aside + (v._side - v.aside) * Math.min(1, v.along / 5) : v._side) - side) * Math.min(1, (8 - park) / 4);
      return { at: l.at(v.along, side), face: l.heading(v.along), pose: 'marche', moving: true };
    },

    // Épreuves : la plus petite distance entre deux corps qui ne doivent jamais se toucher.
    clearance(time) {
      let best = 9, who = '';
      const keep = (gap, what) => { if (gap < best) { best = gap; who = what; } };
      const cars = this.state.cars.map(c => ({ p: this.carPose(c, time), moving: c.phase !== 'garee', id: c.id, stall: c.stall }));
      for (let i = 0; i < cars.length; i++) for (let j = i + 1; j < cars.length; j++)
        if (cars[i].moving || cars[j].moving) keep(apart(cars[i].p, cars[j].p, LENGTH, WIDTH), 'voitures ' + cars[i].stall + (cars[i].moving ? '*' : '') + ' et ' + cars[j].stall + (cars[j].moving ? '*' : ''));
      const bus = this.shuttle(time);
      if (bus) for (const c of cars) if (c.moving) keep(apart(bus, c.p, BUS_LENGTH, BUS_WIDTH), 'navette et voiture');
      for (const v of this.state.visitors) {
        if (v.phase !== 'parking' && v.phase !== 'trottoir') continue;
        const at = this.where(v).at;
        for (const c of cars) keep(outside(at, c.p, LENGTH, WIDTH) - .17, 'visiteur et voiture ' + (c.moving ? 'en marche' : 'garée') + ' place ' + c.stall + ' en ' + at.x.toFixed(1) + ',' + at.z.toFixed(1));
        if (bus) keep(outside(at, bus, BUS_LENGTH, BUS_WIDTH) - .17, 'visiteur et navette');
      }
      return { gap: best, who };
    }
  };
  const outside = (p, q, length, width) => {
    const h = q.nose, x = p.x - q.at.x, z = p.z - q.at.z, a = Math.abs(x * h.x + z * h.z) - length / 2, b = Math.abs(x * h.z - z * h.x) - width / 2;
    return a > 0 && b > 0 ? Math.hypot(a, b) : Math.max(a, b);
  };
  const apart = (p, q, length, width) => {
    const u = p.nose, v = q.nose, dx = q.at.x - p.at.x, dz = q.at.z - p.at.z, cos = Math.abs(u.x * v.x + u.z * v.z), sin = Math.abs(u.x * v.z - u.z * v.x);
    const a = length / 2, b = width / 2, c = LENGTH / 2, e = WIDTH / 2;
    return Math.max(Math.abs(dx * u.x + dz * u.z) - a - c * cos - e * sin, Math.abs(dx * u.z - dz * u.x) - b - c * sin - e * cos,
      Math.abs(dx * v.x + dz * v.z) - c - a * cos - b * sin, Math.abs(dx * v.z - dz * v.x) - e - a * sin - b * cos);
  };
  Object.defineProperties(S.prototype, Object.getOwnPropertyDescriptors(methods));
  Object.assign(S, { CAR_LENGTH: LENGTH, CAR_WIDTH: WIDTH });
})();
