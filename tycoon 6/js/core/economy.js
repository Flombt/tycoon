// Port de ParkSession.Economy.cs : devis, achats, aperçus. Le devis est recalculé à l'appui, deux touches ne paient qu'une fois.
(function (TF) {
  'use strict';
  const { Session, HZ, BUCKETS, BUCKET, ticks, clamp, sum, wallet } = TF;
  const POOR = 'Solde insuffisant', BOOST = 30 * 60 * HZ;
  const api = {
    levelSpec(i, level) { return this.site.facilities[i].levels[level - 1]; },
    slots(i) { const l = this.state.facilities[i].level; return l ? this.levelSpec(i, l).slots : 0; },
    queuePlaces(i) { const l = this.state.facilities[i].level; return l ? this.levelSpec(i, l).queue : 0; },
    active(i) { return i === this.gate ? this.state.carriers.filter(c => c.until > this.tick).length : this.slotsOf[i].filter(Boolean).length; },
    waiting(i) { return i === this.gate ? this.stock.length : this.lines[i].length; },
    seconds(i, level, speed) { return Math.max(0.5, this.levelSpec(i, level).seconds * (1 - 0.07 * (speed - 1))); },
    building(i) { return this.state.facilities[i].finishAt > 0; },
    buildProgress(i) { const f = this.state.facilities[i]; return f.finishAt ? clamp(1 - (f.finishAt - this.tick) / ticks(this.levelSpec(i, f.level + 1).workSeconds), 0, 1) : 1; },
    parkingProgress() { const s = this.state; return s.parkingAt ? clamp(1 - (s.parkingAt - s.tick) / ticks(this.site.parking.levels[s.parking].workSeconds), 0, 1) : 1; },
    dock(level) { return this.site.parking.levels[(level || this.state.parking) - 1]; },
    // Chaque cran vaut au moins une pièce de plus, même sur un petit tarif.
    fare(i, level, fare) {
      const base = Math.round(this.site.facilities[i].fare * (1 + 0.3 * (level - 1)));
      return Math.max(base + fare - 1, Math.round(base * (1 + 0.15 * (fare - 1))));
    },
    income(n) { return Math.floor(n * (100 + this.state.season * this.site.season.incomePercent) / 100); },
    preview(i, level, speed, fare) {
      if (!level) return { slots: 0, queue: 0, perMinute: 0, fare: 0 };
      const f = this.site.facilities[i], l = this.levelSpec(i, level), sec = this.seconds(i, level, speed);
      const rate = f.batch ? 60 * l.slots / (sec + l.slots * 0.47 + 0.9) : 60 * l.slots / (sec + (f.role === 'work' ? 0.75 : 0.05));
      return { slots: l.slots, queue: l.queue, perMinute: Math.round(rate * 10) / 10, fare: this.fare(i, level, fare) };
    },
    now(i) { const f = this.state.facilities[i]; return this.preview(i, f.level, f.speed, f.fare); },
    // Ce que le quai peut absorber : cadence des commandes ou rotation des portes, la plus lente des deux.
    demand(level) {
      const d = this.dock(level), g = this.now(this.gate), n = Math.min(d.bays, g.slots);
      const turn = 12 + d.load * 60 / (g.perMinute / Math.max(1, n));
      return Math.round(Math.min(60 * d.load / d.gap * (0.8 + 0.4 * this.state.rating), 60 * d.bays * d.load / turn, g.perMinute) * 10) / 10;
    },
    get window() { return Math.max(1, Math.min(this.tick, (BUCKETS - 1) * BUCKET + this.tick % BUCKET)) / (60 * HZ); },
    get incomePerMinute() { return sum(this.state.income) / this.window; },
    salesPerMinute(i) { return sum(this.state.facilities[i].sales) / this.window; },
    missRate(i) { const f = this.state.facilities[i], m = sum(f.miss); return m ? m / (m + sum(f.sales)) : 0; },
    get openCount() { return this.state.facilities.filter(f => f.level > 0).length; },
    get stars() { return 1 + this.state.rating * 4; },
    seasonCost(cost, zone) { return Math.floor(cost * (100 + this.state.season * this.site.season.pricePercent * zone) / 100); },

    quote(kind, i = 0) {
      const s = this.state, purse = cost => !this.unlimited && s.coins < cost ? POOR : null;
      const offer = (level, cost, reason) => ({ kind, index: i, level, cost, reason, max: cost < 0, available: !reason, poor: reason === POOR });
      if (kind === 'zone') {
        if (i !== s.zones || !this.site.zones[i]) return offer(s.zones, -1, i < s.zones ? 'Ouvert' : 'Hall précédent requis');
        const z = this.site.zones[i], cost = this.seasonCost(z.cost, i), n = this.openCount;
        return offer(s.zones, cost, n < z.needOpen ? `Ouvrir ${z.needOpen} ateliers (${n}/${z.needOpen})` : purse(cost));
      }
      if (kind === 'parking') {
        const next = this.site.parking.levels[s.parking];
        return next ? offer(s.parking, next.cost, s.parkingAt ? 'Travaux en cours' : purse(next.cost)) : offer(s.parking, -1, 'Niveau maximum');
      }
      const f = s.facilities[i], spec = this.site.facilities[i], level = f[kind], steps = kind === 'level' ? spec.levels.length : 5;
      if (level >= steps) return offer(level, -1, 'Niveau maximum');
      const cost = this.seasonCost(kind === 'level' ? spec.levels[level].cost : (kind === 'speed' ? spec.speedCosts : spec.fareCosts)[level - 1], spec.zone);
      return offer(level, cost, spec.zone >= s.zones ? 'Hall à construire' : f.finishAt ? 'Travaux en cours' : !f.level && kind !== 'level' ? 'À construire' : purse(cost));
    },
    buy(shown) {
      if (!shown || !shown.available) return false;
      const now = this.quote(shown.kind, shown.index), s = this.state;
      if (!now.available || now.level !== shown.level || now.cost !== shown.cost) return false;
      if (!this.unlimited) s.coins -= now.cost;
      const f = s.facilities[shown.index];
      if (shown.kind === 'level') f.finishAt = s.tick + ticks(this.levelSpec(shown.index, f.level + 1).workSeconds);
      else if (shown.kind === 'zone') s.zones++;
      else if (shown.kind === 'parking') s.parkingAt = s.tick + ticks(this.site.parking.levels[s.parking].workSeconds);
      else f[shown.kind]++;
      this.raise('purchased', { ...now });
      return true;
    },

    // Trente minutes jouées de recettes doublées. Le prix est figé à l'ouverture de la fiche.
    get boostLeft() { return clamp(this.state.boostThrough - this.tick, 0, BOOST); },
    quoteBoost() { return this.boostOffer = { price: this.unlimited ? 0 : Math.max(150, Math.floor(this.coins * 0.35)) }; },
    canBoost(q) { return !!q && q === this.boostOffer && !this.boostLeft && (this.unlimited || this.coins >= q.price); },
    buyBoost(q) {
      if (!this.canBoost(q)) return false;
      this.boostOffer = null;
      this.state.coins -= q.price; this.state.boostThrough = this.tick + BOOST;
      return true;
    },
    get minuteFloor() { return 20; },
    get standardMinute() { return wallet.quoteMinute(this.state.wallet, Math.round(this.incomePerMinute), this.minuteFloor); },
    get groupFree() { return !this.state.wallet.queue && !this.state.vans.some(v => v.kind === 1); },
  };
  Object.defineProperties(Session.prototype, Object.getOwnPropertyDescriptors(api));
  TF.BOOST = BOOST;
})(globalThis.TF = globalThis.TF || {});
