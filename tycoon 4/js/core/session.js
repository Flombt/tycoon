// La partie : règles, économie et tapis. Aucune dépendance au navigateur (comme Core/ParkSession).
// La vue lit l'état et vide la file d'événements ; elle ne crédite jamais rien elle-même.
(function (T) {
  'use strict';
  const S = T.STATIONS;

  T.route = new T.RoadPath(T.ROUTE, 4);
  T.stationAt = S.map(s => {
    // les rangées sont droites : on cherche seulement dans la bonne
    return T.route.locate(s.x, T.ROUTE[s.row * 2][1]);
  });

  T.Session = class {
    static fresh(seed) {
      return {
        v: 1, coins: T.WELCOME_COINS, run: 0, total: 0, gems: T.WELCOME_GEMS, plates: 0, generation: 0,
        stations: S.map((_, i) => i ? 0 : 1), cadence: 0, model: 0, halls: 1,
        kits: { creme: 1 }, kit: 'creme', pity: 0, goals: [], combo: 0,
        stats: { keys: 0, words: 0, sold: 0, gold: 0, crates: 0, combo: 0, frenzies: 0, drones: 0 },
        charge: 0, frenzy: 0, word: 0, typed: 0, drone: T.DRONE.first, active: 0, giftDay: '', giftClock: 0,
        seen: 0, seed: seed >>> 0
      };
    }

    constructor(state) {
      this.state = state;
      this.rng = T.random(state.seed);
      this.events = [];
      this.items = [];                      // { hall, s, prev, parts, model, gold, age }
      this.resetHalls(!state.active);
      this.combo = state.combo || 0;
      this.idle = 0;
      this.frenzy = T.clamp(+state.frenzy || 0, 0, T.FRENZY.seconds);   // un bonus lancé survit à la fermeture
      this.droneLeft = 0;
      this.serial = 0;
      this.unlimited = false;
      this.exit = this.exitTarget();
    }

    // Une usine neuve ouvre vide : le moule se remplit sous les yeux, rien n'est déjà en route. Une partie reprise moule tout de suite.
    resetHalls(empty) { this.halls = [empty ? 0 : 0.99, 0.99 - 1 / 3, 0.99 - 2 / 3]; }

    static open(body) {
      const raw = JSON.parse(body), base = T.Session.fresh(1);
      if (raw.v !== 1 || !Array.isArray(raw.stations)) throw new Error('Format inconnu.');
      const state = Object.assign(base, raw, { stats: Object.assign(base.stats, raw.stats) });
      const num = v => typeof v === 'number' && isFinite(v) && v >= 0;
      if (![state.coins, state.run, state.total, state.gems, state.plates].every(num) || state.stations.length !== S.length || !state.stations.every(num)) throw new Error('Valeurs invalides.');
      if (!T.KITS.some(k => k.id === state.kit)) state.kit = 'creme';
      return new T.Session(state);
    }
    serialize() { this.state.seed = this.rng.state; this.state.combo = 0; this.state.frenzy = this.frenzy; return JSON.stringify(this.state); }

    emit(type, data) { this.events.push(Object.assign({ type }, data)); }
    drain() { const e = this.events; this.events = []; return e; }

    // ---- chiffres ----
    get opened() { let n = 0; while (n < S.length && this.state.stations[n]) n++; return n; }
    exitTarget() { return T.stationAt[this.opened - 1] + T.EXIT_GAP; }
    static milestones(level) { let n = 0; for (const m of T.MILESTONES) if (level >= m) n++; return n; }
    stationValue(i, level = this.state.stations[i]) { return S[i].value * level * 2 ** T.Session.milestones(level); }
    get kitBonus() { let b = 0; for (const k of T.KITS) { const n = this.state.kits[k.id] || 0; if (n) b += T.RARITY[k.r].bonus * (1 + 0.25 * (Math.min(n, 9) - 1)); } return b; }
    get plateBonus() { return this.state.plates * T.PRESTIGE.bonus; }
    get multiplier() { return T.MODELS[this.state.model].mult * (1 + this.kitBonus) * (1 + this.plateBonus); }
    get period() { return T.CADENCE.start * T.CADENCE.ratio ** this.state.cadence; }
    get unitValue() { let v = 0; for (let i = 0; i < this.opened; i++) v += this.stationValue(i); return v * this.multiplier; }
    get rate() { return this.unitValue * this.state.halls / this.period; }          // recettes ordinaires, sans combo ni frénésie
    get comboBoost() { return Math.min(1, this.combo / T.COMBO.full); }
    get lineSpeed() { return (1 + T.COMBO.speed * this.comboBoost) * (this.frenzy > 0 ? T.FRENZY.speed : 1); }
    get liveRate() { return this.rate * this.lineSpeed * (this.frenzy > 0 ? T.FRENZY.value : 1); }
    get belt() { return Math.max(T.BELT_MIN, T.SPACING / this.period) * this.lineSpeed; }
    get pressValue() { return Math.max(T.PRESS.floor, Math.floor(this.rate * T.PRESS.share)) * (this.frenzy > 0 ? T.FRENZY.value : 1); }
    get word() { return T.WORDS[this.state.word % T.WORDS.length]; }
    get wordReward() { return Math.max(T.WORD.floor, Math.floor(this.rate * T.WORD.seconds * this.word.length / 6)); }

    earn(amount) { amount = Math.floor(amount); this.state.coins += amount; this.state.run += amount; this.state.total += amount; return amount; }

    // ---- boucle à pas fixe ----
    step() {
      const st = this.state, dt = T.STEP;
      st.active += dt;
      if (st.giftClock < T.GIFT.seconds) st.giftClock += dt;
      this.idle += dt;
      if (this.idle > T.COMBO.hold && this.combo > 0) this.combo = Math.max(0, this.combo - Math.max(12, this.combo * 0.9) * dt);
      if (this.frenzy > 0 && (this.frenzy -= dt) <= 0) { this.frenzy = 0; this.emit('frenzyEnd'); }
      this.stepDrone(dt);

      // le collecteur glisse jusqu'à la nouvelle machine
      const goal = this.exitTarget();
      if (this.exit < goal) this.exit = Math.min(goal, this.exit + 9 * dt);

      const flow = dt * this.lineSpeed / this.period;
      for (let h = 0; h < st.halls; h++) {
        this.halls[h] += flow;
        if (this.halls[h] >= 1) { this.halls[h] -= 1; this.spawn(h); }
      }
      const move = this.belt * dt, open = this.opened;
      let kept = 0;
      for (const it of this.items) {
        it.prev = it.s; it.age += dt;
        if (it.age < T.DROP_TIME) { this.items[kept++] = it; continue; }   // encore en l'air sous le moule
        if (!it.landed) { it.landed = true; this.emit('part', { station: 0, item: it }); }
        it.s += move;
        for (let i = 1; i < open; i++) {
          const at = T.stationAt[i];
          if (it.prev < at && it.s >= at && !(it.parts & 1 << i)) { it.parts |= 1 << i; this.emit('part', { station: i, item: it }); }
        }
        if (it.s >= this.exit) this.sell(it); else this.items[kept++] = it;
      }
      this.items.length = kept;
    }

    spawn(hall) {
      const gold = this.state.stats.sold > 12 && this.rng.next() < T.GOLD.odds;
      const s = T.stationAt[0];
      const it = { id: ++this.serial, hall, s, prev: s, parts: 1, model: this.state.model, gold, age: 0, landed: false };
      this.items.push(it);
      this.emit('spawn', { item: it });
    }

    // Seules les pièces réellement posées sur ce clavier sont payées.
    itemValue(it) {
      let v = 0;
      for (let i = 0; i < S.length; i++) if (it.parts & 1 << i) v += this.stationValue(i);
      return v * T.MODELS[it.model].mult * (1 + this.kitBonus) * (1 + this.plateBonus) * (this.frenzy > 0 ? T.FRENZY.value : 1) * (it.gold ? T.GOLD.sale : 1);
    }
    sell(it) {
      this.state.stats.sold++;
      this.emit('sell', { item: it, amount: this.earn(Math.max(1, this.itemValue(it))) });
    }
    catchGold(id) {
      const k = this.items.findIndex(i => i.id === id && i.gold);
      if (k < 0) return false;
      const it = this.items[k];
      this.items.splice(k, 1);
      this.state.stats.gold++;
      this.state.gems++;
      const amount = this.earn(Math.max(20, this.rate * T.GOLD.tap));
      this.emit('gold', { item: it, amount });
      return true;
    }

    // ---- frappe ----
    press(letter) {
      const st = this.state;
      this.idle = 0;
      this.combo++;
      st.stats.keys++;
      if (this.combo > st.stats.combo) st.stats.combo = Math.floor(this.combo);
      const amount = this.earn(this.pressValue);
      const wasReady = st.charge >= 100;
      if (this.frenzy <= 0) st.charge = Math.min(100, st.charge + T.FRENZY.perKey);
      let hit = false;
      if (letter && letter === this.word[st.typed]) {
        hit = true; st.typed++;
        this.emit('letter', { index: st.typed });
        if (st.typed >= this.word.length) this.finishWord();
      }
      if (!wasReady && st.charge >= 100) this.emit('ready');
      this.emit('press', { amount, hit });
      return hit;
    }
    finishWord() {
      const st = this.state, word = this.word, amount = this.earn(this.wordReward);
      st.stats.words++;
      const gem = st.stats.words % T.WORD.gemEvery === 0;
      if (gem) st.gems++;
      if (this.frenzy <= 0) st.charge = Math.min(100, st.charge + T.FRENZY.perWord);
      // jamais deux fois le même mot d'affilée
      st.word = (st.word + 1 + Math.floor(this.rng.next() * (T.WORDS.length - 1))) % T.WORDS.length;
      st.typed = 0;
      this.emit('word', { word, amount, gem });
    }
    startFrenzy() {
      if (this.state.charge < 100 || this.frenzy > 0) return false;
      this.state.charge = 0;
      this.frenzy = T.FRENZY.seconds;
      this.state.stats.frenzies++;
      this.emit('frenzy');
      return true;
    }

    // ---- drone du collectionneur ----
    stepDrone(dt) {
      if (this.droneLeft > 0) { if ((this.droneLeft -= dt) <= 0) { this.droneLeft = 0; this.emit('droneGone'); } return; }
      if ((this.state.drone -= dt) <= 0) {
        this.state.drone = T.DRONE.min + this.rng.next() * (T.DRONE.max - T.DRONE.min);
        this.droneLeft = T.DRONE.stay;
        this.emit('drone');
      }
    }
    openDrone() {
      if (this.droneLeft <= 0) return false;
      this.droneLeft = 0;
      this.state.stats.drones++;
      this.emit('droneGift', { amount: this.earn(Math.max(T.DRONE.floor, this.rate * T.DRONE.seconds)) });
      return true;
    }

    // ---- achats : même contrat que ParkSession.Quote / Buy ----
    levelCost(i, level) { return Math.floor(S[i].base * T.LEVEL_GROWTH ** (level - 1)); }
    // count : 1, 10 ou 0 pour « autant que possible »
    quote(kind, index = 0, count = 1) {
      const st = this.state, purse = cost => this.unlimited || st.coins >= cost ? null : 'Solde insuffisant';
      const offer = (level, cost, n, reason) => ({ kind, index, level, cost, count: n, reason, available: !reason });
      if (kind === 'station') {
        const level = st.stations[index];
        if (level === 0) return offer(0, S[index].open, 1, index !== this.opened ? 'Machine précédente requise' : purse(S[index].open));
        let cost = 0, n = 0;
        const limit = count || (this.unlimited ? 25 : 1000);
        while (n < limit) {
          const c = this.levelCost(index, level + n);
          if (!count && n > 0 && !this.unlimited && cost + c > st.coins) break;
          cost += c; n++;
        }
        return offer(level, cost, n, purse(cost));
      }
      if (kind === 'cadence') {
        if (st.cadence >= T.CADENCE.max) return offer(st.cadence, -1, 0, 'Niveau maximum');
        const cost = Math.floor(T.CADENCE.base * T.CADENCE.growth ** st.cadence);
        return offer(st.cadence, cost, 1, purse(cost));
      }
      const table = kind === 'model' ? T.MODELS.map(m => m.cost) : T.HALLS, level = kind === 'model' ? st.model + 1 : st.halls;
      if (level >= table.length) return offer(level, -1, 0, 'Niveau maximum');
      return offer(level, table[level], 1, purse(table[level]));
    }
    // Le devis est recalculé au clic : deux appuis ne paient qu'une fois.
    buy(shown) {
      if (!shown || !shown.available) return false;
      const now = this.quote(shown.kind, shown.index, shown.count);
      if (!now.available || now.level !== shown.level || now.cost !== shown.cost) return false;
      const st = this.state;
      if (!this.unlimited) st.coins -= now.cost;
      const before = now.level;
      if (now.kind === 'station') st.stations[now.index] += now.count;
      else if (now.kind === 'cadence') st.cadence++;
      else if (now.kind === 'model') st.model++;
      else st.halls++;
      const milestone = now.kind === 'station' && before > 0 && T.Session.milestones(before + now.count) > T.Session.milestones(before);
      this.emit('buy', { kind: now.kind, index: now.index, opened: now.kind === 'station' && before === 0, milestone, count: now.count });
      return true;
    }

    // ---- coffrets ----
    openCrate() {
      const st = this.state;
      if (st.gems < T.CRATE.cost) return null;
      st.gems -= T.CRATE.cost;
      st.stats.crates++;
      let roll = this.rng.next(), r = 0;
      while (r < T.RARITY.length - 1 && roll >= T.RARITY[r].odds) roll -= T.RARITY[r++].odds;
      if (++st.pity >= T.CRATE.pity && r < 3) r = 3;
      if (r >= 3) st.pity = 0;
      const pool = T.KITS.filter(k => k.r === r), kit = pool[Math.floor(this.rng.next() * pool.length)];
      const isNew = !st.kits[kit.id];
      st.kits[kit.id] = (st.kits[kit.id] || 0) + 1;
      this.emit('crate', { kit, isNew });
      return { kit, isNew };
    }
    equip(id) { if (!this.state.kits[id]) return false; this.state.kit = id; this.emit('equip'); return true; }

    // ---- objectifs, cadeau, génération, retour ----
    metric(name) {
      const st = this.state;
      if (name.startsWith('station:')) return st.stations[+name.slice(8)];
      if (name === 'kits') return Object.keys(st.kits).length;
      if (name in st.stats) return st.stats[name];
      return st[name];
    }
    claim(k) {
      const g = T.GOALS[k];
      if (!g || this.state.goals.includes(k) || this.metric(g.metric) < g.n) return false;
      this.state.goals.push(k);
      this.state.gems += g.gems;
      this.emit('goal', { gems: g.gems });
      return true;
    }
    get claimable() { return T.GOALS.reduce((n, g, k) => n + (!this.state.goals.includes(k) && this.metric(g.metric) >= g.n ? 1 : 0), 0); }

    giftReady(day) { return this.state.giftDay < day && this.state.giftClock >= T.GIFT.seconds; }
    takeGift(day) {
      if (!this.giftReady(day)) return false;
      this.state.giftDay = day; this.state.giftClock = 0; this.state.gems += T.GIFT.gems;
      this.emit('goal', { gems: T.GIFT.gems });
      return true;
    }

    get platesReady() { return this.state.run < T.PRESTIGE.need ? 0 : Math.floor(Math.sqrt(this.state.run / T.PRESTIGE.scale) * 4); }
    get plateBonusNext() { return (this.state.plates + this.platesReady) * T.PRESTIGE.bonus; }
    // La jauge et le temps restant de frénésie passent dans la nouvelle usine.
    prestige() {
      const gain = this.platesReady;
      if (!gain) return false;
      const o = this.state, n = T.Session.fresh(this.rng.state);
      for (const k of ['total', 'gems', 'kits', 'kit', 'pity', 'goals', 'stats', 'charge', 'word', 'giftDay', 'giftClock', 'active']) n[k] = o[k];
      n.coins = 0; n.plates = o.plates + gain; n.generation = o.generation + 1; n.drone = o.drone;
      this.state = n;
      this.items = []; this.combo = 0; this.droneLeft = 0; this.exit = this.exitTarget();
      this.resetHalls(true);
      this.emit('prestige', { gain });
      return true;
    }

    // Crédit d'absence : versé une seule fois, l'horloge avance dans la même révision.
    returnFrom(now) {
      const seen = this.state.seen;
      this.state.seen = Math.max(seen, now);
      if (!seen || now <= seen) return null;
      const minutes = Math.min((now - seen) / 60000, T.AWAY.capMinutes);
      if (minutes < 1) return null;
      const base = this.earn(this.rate * 60 * minutes * T.AWAY.share);
      if (base <= 0) return null;
      const triple = minutes >= T.AWAY.offerMinutes ? { cost: T.clamp(5 * Math.ceil(minutes / 12), 15, 50), extra: base * 2 } : null;
      this.away = triple;
      return { minutes, base, triple };
    }
    takeTriple() {
      const t = this.away;
      if (!t || this.state.gems < t.cost) return false;
      this.away = null;
      this.state.gems -= t.cost;
      this.earn(t.extra);
      return true;
    }
  };
  T.DROP_TIME = 0.42;
})(globalThis.T = globalThis.T || {});
