// La visite d'une famille : guichet, activités, coupe du sapin, filet, boutique, retour. Portage de Core/ParkSession.Visitors.cs.
// Ajouts pour le thème : rôle « field » (un sapin par place, qui repousse), rôle « pack » (mise en filet), v.tree et v.net.
(function () {
  'use strict';
  const S = T.Session, { P, Line } = T, { HZ, BUCKETS, BUCKET, STEP, PITCH, DEPART, STROLL, WELCOME, EXCURSION, ticks, clamp } = S;

  const compass = cap => { const a = cap * Math.PI / 180; return P(Math.sin(a), 0, Math.cos(a)); };
  const methods = {
    advance(v) {
      const step = this.step_, s = this.state;
      v._before = v.along;
      switch (v.phase) {
        case 'marche':
          v.along += step; v.walked += step;
          if (v.along >= this.walking(v).length) return this.arrive(v);
          break;
        case 'file': {
          if (this.over(v)) { this.quitLine(v); break; }
          const line = this.lines[v.goal], rank = line.indexOf(v);
          let target = rank * PITCH;
          if (rank > 0) target = Math.max(target, line[rank - 1].along + PITCH * .92);
          // Loin de la personne de devant, on presse le pas : personne ne traîne dans une file vide.
          if (v.along > target) { const next = Math.max(target, v.along - step * (v.along - target > 2.5 ? 1.5 : 1)); v.walked += v.along - next; v.along = next; }
          if (rank === 0 && v.along <= .001) this.start(v);
          break;
        }
        case 'retrait':
          v.along += step; v.walked += step;
          if (v.along >= this.queues[v.goal].length) { v.from = this.site.facilities[v.goal].door; this.leave(v); }
          break;
        case 'acces':
          v.along += step; v.walked += step;
          if (v.along < this.set(v.goal, v.level).access[v.slot].length) break;
          v.along = 0;
          v.since = s.tick;
          if (this.site.facilities[v.goal].batch) { v.phase = 'assis'; s.facilities[v.goal].boardAt = s.tick; this.startCycle(v.goal); break; }
          v.phase = 'usage';
          v.until = s.tick + ticks(this.seconds(v.goal, v.level, s.facilities[v.goal].speed));
          break;
        case 'usage': if (s.tick >= v.until) this.finish(v); break;
        case 'sortie': {
          const set = this.set(v.goal, v.level);
          if (v.along === 0 && set.delay && s.tick - v.until <= set.delay[v.slot]) break;
          v.along += step; v.walked += step;
          if (v.along < set.leave[v.slot].length) break;
          v.from = this.site.facilities[v.goal].leave;
          v.slot = -1;
          this.decide(v);
          break;
        }
        case 'pause':
          v.along = Math.min(.9, v.along + step, (v.until - s.tick) * step);
          if (s.tick >= v.until) { v.along = 0; this.decide(v); }
          break;
        case 'trottoir': this.kerbStep(v); break;
        case 'parking': return this.cross(v);
        case 'navette': {
          if (v.until !== 0) { this.farewell(v); return false; }
          let place = 0;
          for (const o of s.visitors) { if (o === v) break; if (o.phase === 'navette') place += .62; }
          v.along += clamp(place - v.along, -step, step);
          break;
        }
      }
      return true;
    },

    walking(v) { return this.network.path(v.from, v.to, v.epoch); },
    walk(v, node) { v.phase = 'marche'; v.to = node; v.along = v._before = 0; v.since = this.tick; },
    go(v, i) { v.goal = i; this.reserved[i]++; this.walk(v, this.site.facilities[i].door); },

    arrive(v) {
      const s = this.state;
      v.from = v.to;
      // Visite finie en chemin : on va au bout de son trajet, on rend sa place, puis on rentre.
      if (!v.leaving && this.over(v)) { if (v.goal >= 0) this.reserved[v.goal]--; this.release(v); this.farewellTree(v); this.leave(v); return true; }
      if (v.goal >= 0) {
        v.phase = 'file';
        v.along = v._before = this.queues[v.goal].length;
        v.since = s.tick;
        v.ticket = ++s.ticket;
        this.lines[v.goal].push(v);
        return true;
      }
      if (v.goal === WELCOME) {
        // Vu depuis l'accueil : une place a pu se libérer en chemin.
        if (this.admitted(v)) { v.refused = false; v.goal = this.gate; this.reserved[this.gate]++; return this.arrive(v); }
        v.mood = .15;
        this.leave(v);
        return true;
      }
      if (v.goal === STROLL) { v.phase = 'pause'; v.along = 0; v.until = s.tick + ticks(3 + 4 * this.random()); return true; }
      if (v.car >= 0) {
        v.phase = 'trottoir';
        v.since = s.tick;
        v.along = v._before = this.kerb.length;
        v.aside = v._side;
        v.ticket = ++s.ticket;
        this.waiting.push(v);
        return true;
      }
      if (v.car === EXCURSION) { s.returned++; this.farewell(v); return false; }
      v.phase = 'navette';
      v.along = v.until = 0;
      return true;
    },
    farewell(v) {
      if (!v.paid) this.state.lost++;
      this.state.rating += (clamp(v.mood, 0, 1) - this.state.rating) * .03;
    },

    start(v) {
      const s = this.state, i = v.goal, f = s.facilities[i], spec = this.site.facilities[i];
      if (f.draining || s.tick < f.readyAt || spec.batch && f.runUntil !== 0) return;
      if (spec.batch && f.boardAt !== 0 && s.tick - f.boardAt >= 2 * HZ) return;
      const set = this.set(i, f.level);
      if (this.active[i] >= set.lane.length) return;
      // Personne n'embarque s'il doit encore marcher au moment du départ : il reste en tête pour le tour suivant.
      let earliest = Infinity, latest = -Infinity;
      if (spec.batch && this.active[i] > 0) {
        if (f.boardAt !== 0) latest = f.boardAt - s.tick;
        for (const o of s.visitors) {
          if (o.goal !== i || o.phase !== 'acces') continue;
          const left = (set.access[o.slot].length - o.along) / this.step_;
          earliest = Math.min(earliest, left); latest = Math.max(latest, left);
        }
      }
      let slot = -1;
      for (const k of set.order) {
        if (this.occupied[i] >>> k & 1 || s.tick < f.lanes[set.lane[k]]) continue;
        if (latest !== -Infinity) {
          const reach = set.access[k].length / this.step_;
          if (reach > latest + 2 * HZ - 1 || reach < earliest - 2 * HZ + 1 && f.boardAt === 0) continue;
        }
        slot = k;
        break;
      }
      if (slot < 0) return;
      if (i === this.gate) {
        // Le billet n'est vendu qu'avec une place : l'étape suivante est réservée maintenant, sinon le guichet attend.
        const next = this.choose(v);
        if (next < 0) return;
        v.next = next;
        this.reserved[next]++;
      }
      this.occupied[i] = (this.occupied[i] | 1 << slot) >>> 0;
      this.active[i]++;
      this.reserved[i]--;
      this.lines[i].shift();
      if (spec.role !== 'field') f.lanes[set.lane[slot]] = s.tick + ticks(this.headway(i, f.level, f.speed));
      f.readyAt = s.tick + ticks(.5);
      const waited = (s.tick - v.since) * STEP;
      if (waited > 25) v.mood -= Math.min(.2, (waited - 25) * .004);
      v.phase = 'acces';
      v.slot = slot;
      v.level = f.level;
      v.along = v._before = 0;
      v.fare = this.fare(i, f.level, f.fare);
    },

    finish(v) {
      const s = this.state, i = v.goal, f = s.facilities[i], spec = this.site.facilities[i];
      // La phase change avant l'encaissement : une reprise ne peut pas payer deux fois.
      v.phase = 'sortie';
      v.along = v._before = 0;
      this.occupied[i] = (this.occupied[i] & ~(1 << v.slot)) >>> 0;
      this.active[i]--;
      if (spec.batch) {
        // Le tour suivant ne prend pas ce passage avant que son occupant l'ait quitté.
        const set = this.set(i, v.level), lane = set.lane[v.slot];
        if (set.delay[v.slot] > 0) f.lanes[lane] = Math.max(f.lanes[lane], s.tick + set.delay[v.slot] + 1);
      }
      v.done |= 1 << i;
      v.tries = 0;
      switch (spec.role) {
        case 'entrance': v.paid = true; break;
        case 'activity': v.wants--; v.mood += .06 + .012 * spec.appeal + .012 * v.level; break;
        case 'field':
          v.tree = spec.tree + 1;
          v.mood += .1 + .02 * v.level + .02 * spec.tree;
          s.trees++;
          f.lanes[v.slot] = s.tick + ticks(this.headway(i, f.level, f.speed));       // la souche, puis la repousse
          break;
        case 'pack': v.net = true; v.mood += .05; break;
        case 'food': v.hunger = 0; v.thirst *= .3; v.mood += .05; if (this.random() < .35 && v.car !== EXCURSION) v.wants++; break;   // un groupe garde son programme
        case 'drink': v.thirst = 0; v.mood += .04; break;
        case 'toilet': v.relief = 0; v.mood += .03; break;
        default: v.mood += .04;
      }
      v.mood = clamp(v.mood, 0, 1);
      let paid = this.income(v.fare);
      const b = Math.floor(s.tick / BUCKET) % BUCKETS;
      s.income[b] += paid;                      // les recettes observées restent hors bonus : ni prix ni absence ne le suivent
      if (this.boostLeft > 0) paid *= 2;
      s.coins += paid;
      s.earned += paid;
      f.sales[b]++;
      f.served++;
      s.served++;
      this.raise('vente', i, { coins: paid, visitor: v.id });
    },

    // ---------------------------------------------------------------- une visite a une fin
    // Elle est fixée à l'arrivée, propre à chaque famille, et suit la taille du parking : un petit se vide aussi vite qu'il se remplit.
    get visit() { const a = this.site.arrival; return clamp(this.shuttleSpec.stalls * a.visitStall, a.visitMin, a.visitMax); },
    budget(id) { return this.visit * (.85 + id * 37 % 36 * .01); },
    deadline(v) { return v.car >= 0 ? this.carById.get(v.car).homeAt : v.born + ticks(this.budget(v.id)); },
    over(v) { return v.car !== EXCURSION && this.tick >= this.deadline(v); },
    // Les dernières minutes sont pour le sapin : plus d'activité, un arbre, son filet, la boutique.
    late(v) { return v.car !== EXCURSION && this.tick >= this.deadline(v) - ticks(Math.min(this.site.arrival.lateSeconds, this.visit * .6)); },
    release(v) { if (v.next >= 0) { this.reserved[v.next]--; v.next = -1; } },
    // Quitter la file : on la remonte à pied, et sa réservation n'est rendue qu'une fois.
    quitLine(v) {
      const line = this.lines[v.goal];
      line.splice(line.indexOf(v), 1);
      this.reserved[v.goal]--;
      this.release(v);
      this.farewellTree(v);
      v.phase = 'retrait';
      v.since = this.tick;
      v.leaving = true;
    },
    farewellTree(v) { if (!v.tree) v.mood = Math.max(0, v.mood - .2); },

    decide(v) {
      const s = this.state, elapsed = (s.tick - v.since) * STEP;
      v.hunger = Math.min(1.2, v.hunger + elapsed / 260);
      v.thirst = Math.min(1.2, v.thirst + elapsed / 190);
      v.relief = Math.min(1.2, v.relief + elapsed / 300);
      v.epoch = s.zones;
      // La fin de la visite arrête les nouvelles activités, jamais celle qui est commencée.
      if (this.over(v)) { this.release(v); this.farewellTree(v); this.leave(v); return; }
      if (this.late(v)) v.wants = 0;
      if (!v.paid) {
        if (this.admitted(v)) { this.go(v, this.gate); return; }
        // Complet : on vient quand même jusqu'à l'accueil, puis on repart.
        v.refused = true;
        v.goal = WELCOME;
        this.walk(v, this.site.facilities[this.gate].door);
        return;
      }
      if (v.next >= 0) { v.goal = v.next; v.next = -1; this.walk(v, this.site.facilities[v.goal].door); return; }
      const best = this.choose(v);
      if (v.relief > .95 || v.hunger > 1.05) v.mood = Math.max(0, v.mood - .06);
      if (best >= 0) { this.go(v, best); return; }
      if (!v.tree && v.tries++ < 3 && this.pauses.length) { this.wander(v); return; }
      this.farewellTree(v);
      this.leave(v);
    },
    admitted(v) { return this.reserved[this.gate] < this.queuePlaces(this.gate) && this.choose(v) >= 0; },
    expected(i) { return Math.max(0, this.reserved[i] + this.active[i] - this.slots(i)); },

    // D'abord un besoin pressant, sinon l'activité la moins chargée (gens en route compris), sinon un champ de sapins.
    // Le sapin coupé, on ne fait plus que l'emballer et passer à la boutique.
    choose(v) {
      const s = this.state;
      let best = -1, top = -.35, crowd = Infinity, tie = 0, fun = -1, wood = -1, tall = -Infinity;
      for (let i = 0; i < s.facilities.length; i++) {
        const f = s.facilities[i];
        if (i === this.gate || f.level === 0 || this.reserved[i] >= this.queuePlaces(i)) continue;
        const spec = this.site.facilities[i], seen = v.done >>> i & 1, r = spec.role;
        let want;
        if (r === 'pack') { if (!v.tree || v.net) continue; want = 2.6; }
        else if (r === 'shop') { if (seen || !v.tree && v.wants > 0) continue; want = 1; }
        else if (v.tree) continue;
        else if (r === 'field') want = [1.16, 1.2, 1.7][spec.tree] + this.random() * .9;   // le sapin bleu vaut le détour, tout au fond
        else if (r === 'activity') { if (v.wants <= 0 || seen) continue; want = 1.1 + .1 * spec.appeal * (1 + .08 * (f.level - 1)) + this.random() * .7; }
        else if (r === 'food') { if (v.hunger < .45) continue; want = v.hunger * 2.2; }
        else if (r === 'drink') { if (v.thirst < .4) continue; want = v.thirst * 2.1; }
        else { if (v.relief < .5) continue; want = v.relief * 2.3; }
        const path = this.network.path(v.from, spec.door, v.epoch);
        if (!path) continue;
        const score = want - path.length / this.reach - 60 * this.reserved[i] / Math.max(1, this.perMinute(i)) / 70 + this.random() * .55;
        if (r === 'field') { if (score > tall) { tall = score; wood = i; } }
        else if (r === 'activity') { const people = this.expected(i); if (people < crowd || people === crowd && score > tie) { crowd = people; tie = score; fun = i; } }
        else if (score > top) { top = score; best = i; }
      }
      if (fun >= 0 && tie > top) return fun;
      return best >= 0 ? best : wood;
    },

    wander(v) {
      const n = this.pauses.length, start = Math.floor(this.random() * n);
      for (let k = 0; k < n; k++) {
        const node = this.pauses[(start + k) % n];
        if (node === v.from || !this.network.path(v.from, node, v.epoch)) continue;
        v.goal = STROLL;
        this.walk(v, node);
        return;
      }
      this.leave(v);
    },
    leave(v) {
      const p = this.site.parking;
      v.leaving = true;
      v.goal = DEPART;
      this.walk(v, v.car === EXCURSION ? p.coachNode : v.car >= 0 ? p.node : p.shuttleNode);
    },
    newcomer(node, car) {
      const s = this.state, id = ++s.nextVisitor;
      const v = {
        id, look: Math.floor(this.random() * 1000), car, goal: STROLL, slot: -1, level: 0, from: node, to: node, epoch: s.zones, fare: 0,
        wants: 1 + Math.floor(this.random() * 4), tries: 0, next: -1, done: 0, until: 0, since: s.tick, born: s.tick, ticket: 0, phase: 'marche', along: 0, aside: 0, walked: 0,
        hunger: this.random() * .4, thirst: this.random() * .55, relief: this.random() * .4, mood: .42, tree: 0, net: false, paid: false, leaving: false, refused: false,
        _side: S.side(id), _before: 0
      };
      s.visitors.push(v);
      return v;
    },

    // ---------------------------------------------------------------- ce que la vue dessine : { at, face, pose, moving }
    seated(v, t) {
      const l = this.set(v.goal, v.level).ride[v.slot], p = this.site.facilities[v.goal].levels[v.level - 1].places[v.slot];
      const laps = p.laps || 1, d = t >= 1 ? l.length : t * laps % 1 * l.length;
      return { at: l.at(d), face: l.length > .5 ? l.heading(d) : compass(p.cap || 0), pose: p.pose, moving: false, place: p, progress: t };
    },
    where(v) {
      switch (v.phase) {
        case 'marche': {
          const path = this.walking(v), hall = this.site.parking.node;
          // On se rassemble à un arrêt, sauf au passage piéton où chacun garde son côté. La corde plutôt que
          // la tangente : elle rétrécit dans un virage serré, personne n'est projeté en travers du chemin.
          const edge = Math.max(0, Math.min(1, Math.min(v.from === hall ? 9 : v.along, v.to === hall ? 9 : path.length - v.along) / 1.4));
          const a = Math.min(path.length, v.along + .8), b = Math.max(0, v.along - .8), pa = path.at(a), pb = path.at(b), k = 1 / Math.max(.1, a - b);
          const at = path.at(v.along), side = v._side * edge;
          return { at: P(at.x + (pa.z - pb.z) * k * side, 0, at.z - (pa.x - pb.x) * k * side), face: path.heading(v.along), pose: 'marche', moving: true };
        }
        case 'file': {
          const q = this.queues[v.goal], h = q.heading(v.along);
          return { at: q.at(v.along), face: v.along < .3 ? P(0, 0, 1) : P(-h.x, 0, -h.z), pose: 'debout', moving: v.along < v._before - .001 };
        }
        case 'retrait': {
          const q = this.queues[v.goal], h = q.heading(v.along), a = Math.min(q.length, v.along + .8), b = Math.max(0, v.along - .8), pa = q.at(a), pb = q.at(b), k = 1 / Math.max(.1, a - b);
          const at = q.at(v.along), side = clamp(Math.min((this.tick - v.since) * this.step_, q.length - v.along) * .35, 0, .48);
          return { at: P(at.x + (pa.z - pb.z) * k * side, 0, at.z - (pa.x - pb.x) * k * side), face: h, pose: 'marche', moving: true };
        }
        case 'acces': case 'sortie': {
          if (v.phase === 'sortie' && v.along === 0 && this.site.facilities[v.goal].batch) return this.seated(v, 1);
          const set = this.set(v.goal, v.level), l = (v.phase === 'acces' ? set.access : set.leave)[v.slot];
          return { at: l.at(v.along), face: l.heading(v.along), pose: 'marche', moving: true };
        }
        case 'assis': case 'usage': return this.seated(v, v.phase === 'assis' ? 0 : this.rideProgress(v));
        case 'trottoir': case 'parking': return this.crossing(v);
        case 'navette': { const n = this.network.nodes[this.site.parking.shuttleNode]; return { at: P(n.x - v.along, 0, n.z - .5), face: P(0, 0, -1), pose: 'debout', moving: false }; }
        default: { const a = v.id * 2.4, n = this.network.nodes[v.from]; return { at: P(n.x + Math.cos(a) * v.along, 0, n.z + Math.sin(a) * v.along), face: compass(v.id * 71 % 360), pose: 'debout', moving: false }; }
      }
    },
    rideProgress(v) { return v.phase === 'usage' ? clamp((this.tick - v.since) / Math.max(1, v.until - v.since), 0, 1) : 0; },
    // Un sapin du champ : 0 = souche fraîche, 1 = prêt à couper.
    growth(i, lane) {
      const f = this.state.facilities[i], left = (f.lanes[lane] || 0) - this.tick;
      return left <= 0 ? 1 : clamp(1 - left / ticks(this.headway(i, f.level, f.speed)), 0, 1);
    }
  };
  Object.defineProperties(S.prototype, Object.getOwnPropertyDescriptors(methods));
})();
