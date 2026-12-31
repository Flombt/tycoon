// Prix, débits, devis et achats. Portage de Core/ParkSession.Economy.cs.
(function () {
  'use strict';
  const S = T.Session, { HZ, BUCKETS, BUCKET, PITCH, STEP, ticks, clamp } = S;
  const BOOST = 30 * 60 * HZ, BOOST_MIN = 150;

  const methods = {
    spec(i, level) { return this.site.facilities[i].levels[level - 1]; },
    slots(i) { const l = this.state.facilities[i].level; return l === 0 ? 0 : this.spec(i, l).slots; },
    queuePlaces(i) { const l = this.state.facilities[i].level; return l === 0 ? 0 : Math.min(this.spec(i, l).queue, Math.floor(this.queues[i].length / PITCH)); },
    building(i) { return this.state.facilities[i].finishAt !== 0; },
    buildProgress(i) {
      const f = this.state.facilities[i];
      return f.finishAt === 0 ? 1 : clamp(1 - (f.finishAt - this.tick) * STEP / this.spec(i, f.level + 1).workSeconds, 0, .99);
    },
    get parkingProgress() {
      const s = this.state;
      return s.parkingAt === 0 ? 1 : clamp(1 - (s.parkingAt - this.tick) * STEP / this.site.parking.levels[s.parkingLevel].workSeconds, 0, .99);
    },
    // Travaux finis mais bâtiment encore occupé : ce qu'on attend pour l'ouvrir, ou rien.
    awaited(i) {
      const f = this.state.facilities[i];
      return !f.draining ? '' : this.site.facilities[i].batch && f.runUntil > this.tick ? 'Fin du tour' : 'Derniers clients';
    },
    // Une équipe plus nombreuse raccourcit un peu le service, et rapproche les départs (ou la repousse).
    seconds(i, level, speed) { return Math.max(.5, this.spec(i, level).seconds * (1 - .07 * (speed - 1))); },
    headway(i, level, speed) { return Math.max(.4, this.spec(i, level).headway / (1 + .12 * (speed - 1))); },
    fare(i, level, fare) {
      const standard = Math.round(this.site.facilities[i].fare * (1 + .3 * (level - 1)));
      return Math.max(standard + fare - 1, Math.round(standard * (1 + .15 * (fare - 1))));
    },
    income(fare) { return Math.floor(fare * (100 + this.state.season * this.site.season.incomePercent) / 100); },

    preview(i, level, speed, fare) {
      if (level === 0) return { slots: 0, queue: 0, perMinute: 0, fare: 0 };
      const f = this.site.facilities[i], spec = this.spec(i, level), set = this.set(i, level);
      const use = set.walk / this.site.walkSpeed + this.seconds(i, level, speed);
      let rate;
      if (f.batch) rate = 60 * spec.slots / ((spec.slots - 1) * .5 + use + .5);
      else if (f.role === 'field') rate = 60 * spec.slots / (use + this.headway(i, level, speed));
      else rate = Math.min(60 * spec.slots / use, 60 * set.lanes / this.headway(i, level, speed), 120);
      return {
        slots: spec.slots, queue: Math.min(spec.queue, Math.floor(this.queues[i].length / PITCH)),
        perMinute: Math.max(.1, Math.round(rate * 10) / 10), fare: this.income(this.fare(i, level, fare))
      };
    },
    now(i) { const f = this.state.facilities[i]; return this.preview(i, f.level, f.speed, f.fare); },
    perMinute(i) {
      const f = this.state.facilities[i], key = f.level * 100 + f.speed, r = this.rates[i];
      if (r && r.key === key) return r.value;
      const value = this.now(i).perMinute;
      this.rates[i] = { key, value };
      return value;
    },

    get window() { return Math.max(1, Math.min(this.tick, (BUCKETS - 1) * BUCKET + this.tick % BUCKET)) / (60 * HZ); },
    get incomePerMinute() { return this.state.income.reduce((a, b) => a + b, 0) / this.window; },
    salesPerMinute(i) { return this.state.facilities[i].sales.reduce((a, b) => a + b, 0) / this.window; },
    get openCount() { return this.state.facilities.reduce((n, f) => n + (f.level > 0 ? 1 : 0), 0); },
    seasonCost(cost, zone) { return Math.floor(cost * (100 + this.state.season * this.site.season.pricePercent * zone) / 100); },
    purse(cost) { return !this.unlimited && this.state.coins < cost ? 'Solde insuffisant' : ''; },

    // Un devis : { kind, index, level, cost (-1 au maximum), reason ('' si l'achat est possible) }
    quote(kind, i) {
      const s = this.state, site = this.site, offer = (level, cost, reason) => ({ kind, index: i, level, cost, reason, max: cost < 0 });
      if (kind === 'zone') {
        if (i >= site.zones.length) return offer(s.zones, -1, 'Niveau maximum');
        if (i !== s.zones) return offer(s.zones, -1, i < s.zones ? 'Ouvert' : 'Terrain précédent requis');
        const z = site.zones[i], price = this.seasonCost(z.cost, i);
        return offer(s.zones, price, this.openCount < z.needOpen ? 'Ouvrir ' + z.needOpen + ' bâtiments (' + this.openCount + '/' + z.needOpen + ')' : this.purse(price));
      }
      if (kind === 'parking') {
        if (s.parkingLevel >= site.parking.levels.length) return offer(s.parkingLevel, -1, 'Niveau maximum');
        const price = site.parking.levels[s.parkingLevel].cost;
        return offer(s.parkingLevel, price, s.parkingAt !== 0 ? 'Travaux en cours' : this.purse(price));
      }
      const f = s.facilities[i], k = site.facilities[i], level = f[kind], steps = kind === 'speed' ? k.speedCosts : k.fareCosts;
      if (kind === 'level' ? level >= k.levels.length : level > steps.length) return offer(level, -1, 'Niveau maximum');
      const cost = this.seasonCost(kind === 'level' ? k.levels[level].cost : steps[level - 1], k.zone);
      return offer(level, cost, k.zone >= s.zones ? 'Terrain à acheter' : this.building(i) ? 'Travaux en cours' : f.level === 0 && kind !== 'level' ? 'À construire' : this.purse(cost));
    },
    // Le devis est refait au clic : deux appuis ne dépensent qu'une fois.
    buy(shown) {
      if (!shown || shown.reason) return false;
      const s = this.state, now = this.quote(shown.kind, shown.index);
      if (now.reason || now.level !== shown.level || now.cost !== shown.cost) return false;
      if (!this.unlimited) s.coins -= now.cost;
      const f = s.facilities[shown.index];
      if (shown.kind === 'level') f.finishAt = this.tick + ticks(this.spec(shown.index, f.level + 1).workSeconds);
      else if (shown.kind === 'speed' || shown.kind === 'fare') f[shown.kind]++;
      else if (shown.kind === 'zone') s.zones++;
      else s.parkingAt = this.tick + ticks(this.site.parking.levels[s.parkingLevel].workSeconds);
      if (shown.kind === 'zone' || shown.kind === 'level' && now.level === 0) this.survey();
      this.raise('achat', shown.index, { upgrade: shown.kind, coins: now.cost, level: now.level });
      return true;
    },

    // Trente minutes de recettes doublées. Le prix est figé à l'ouverture du panneau, et ne se paie qu'une fois.
    get boostLeft() { return clamp(this.state.boostThrough - this.tick, 0, BOOST); },
    quoteBoost() { return this.offered = { price: this.unlimited ? 0 : Math.max(BOOST_MIN, Math.floor(this.state.coins * .35)) }; },
    canBoost(q) { return !!q && q === this.offered && this.boostLeft === 0 && (this.unlimited || this.state.coins >= q.price); },
    buyBoost(q) {
      if (!this.canBoost(q)) return false;
      this.offered = null;
      this.state.coins -= q.price;
      this.state.boostThrough = this.tick + BOOST;
      return true;
    }
  };
  Object.defineProperties(S.prototype, Object.getOwnPropertyDescriptors(methods));
})();
