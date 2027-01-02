// L'usine avance ici, à 30 pas par seconde, affichée ou non. Règles du dépôt conservées :
// la simulation décide et l'image suit, un devis est revérifié au clic, l'argent est compté en entiers.
(function (g) {
  const O = g.O, HZ = O.HZ, W = O.Wallet;
  const BUCKETS = 12, BUCKET = 10 * HZ;
  const zeros = n => Array(n).fill(0);
  const ticks = s => Math.max(1, Math.round(s * HZ));

  class Session {
    constructor(site, saved) {
      this.site = site; this.plan = new O.Plan(site); this.events = [];
      this.unlimited = false; this.showcase = false; this.quote2 = null;
      this.state = saved || Session.fresh(site);
      this.check();
    }

    static fresh(site) {
      return {
        schema: 1, site: site.id, seed: 20250305, tick: 0, id: 1, coins: site.startingCoins, earned: 0, zones: 1, season: 0, goal: 0, hint: 0, utc: 0,
        sorted: 0, burnt: 0, hand: 0, clean: 0, boost: 0, scanFree: 0, handAt: 0, findAt: site.find.first * HZ, finds: zeros(site.finds.length),
        fac: {
          dock: { level: 1, finish: 0 }, scanner: { level: 1, speed: 1, finish: 0 },
          pad: { level: 1, fare: 1, finish: 0 }, burner: { level: 1, finish: 0 },
        },
        lines: site.lines.map((l, i) => ({ level: i ? 0 : 1, speed: 1, fare: 1, finish: 0, hop: [], slots: [null], sold: zeros(BUCKETS), lost: zeros(BUCKETS) })),
        belt: [], out: [], bays: [{ st: 0, until: site.dock.first, way: site.dock.travel, left: 0, next: 0 }], pads: [{ st: 0, until: 0, n: 0, cash: 0, last: 0, next: 0, cargo: [] }],
        wreck: null, income: zeros(BUCKETS), wallet: W.create(),
      };
    }

    // « Tout au maximum » : l'usine terminée, à regarder. Jamais enregistrée.
    static complete(site, season = 0) {
      const s = Session.fresh(site);
      s.zones = site.zones.length; s.goal = site.goals.length; s.hint = 9; s.season = season; s.clean = site.cleanTarget; s.finds.fill(1);
      s.fac.dock.level = 10; s.fac.burner.level = 5;
      Object.assign(s.fac.scanner, { level: 5, speed: 10 }); Object.assign(s.fac.pad, { level: 5, fare: 10 });
      for (const l of s.lines) Object.assign(l, { level: 5, speed: 10, fare: 10 });
      s.bays = [0, 1, 2, 3].map(i => ({ st: 0, until: 20 + 50 * i, way: site.dock.travel, left: 0, next: 0 }));
      s.pads = [0, 1, 2].map(() => ({ st: 0, until: 0, n: 0, cash: 0, last: 0, next: 0, cargo: [] }));
      const game = new Session(site, s);
      game.unlimited = game.showcase = true;
      for (let i = 110 * HZ; i > 0; i--) game.step();
      game.events.length = 0;
      return game;
    }

    random() {
      let x = this.state.seed;
      x ^= x << 13; x ^= x >>> 17; x ^= x << 5;
      this.state.seed = x >>> 0;
      return (x >>> 8) / 0x1000000;
    }
    raise(type, data) { if (this.events.length < 400) this.events.push(Object.assign({ type }, data)); }

    // ------------------------------------------------------------- un pas
    step() {
      const s = this.state;
      s.tick++;
      if (s.tick % BUCKET === 0) {
        const b = this.bucket = s.tick / BUCKET % BUCKETS;
        s.income[b] = 0;
        for (const l of s.lines) l.sold[b] = l.lost[b] = 0;
      }
      this.works(); this.dock(); this.wreck(); this.moveBelt(); this.machines(); this.moveOut(); this.launches();
      if (s.tick % HZ === 0) this.goals();
      if (s.tick % (120 * HZ) === 0) W.sample(s.wallet, this.incomePerMinute, this.floor);
    }
    get b() { return Math.floor(this.state.tick / BUCKET) % BUCKETS; }

    works() {
      const s = this.state, end = (f, kind, i) => {
        if (!f.finish || s.tick < f.finish) return;
        f.finish = 0; f.level++;
        this.fit(); this.raise('built', { kind, i, level: f.level });
      };
      for (const k in s.fac) end(s.fac[k], k, 0);
      s.lines.forEach((l, i) => end(l, 'line', i));
    }
    // Les places suivent les niveaux ; ce qui est en cours continue sans être déplacé.
    fit() {
      const s = this.state, T = this.site;
      while (s.bays.length < T.dock.bays[s.fac.dock.level - 1]) s.bays.push({ st: 0, until: s.tick + T.dock.travel, way: T.dock.travel, left: 0, next: 0 });
      while (s.pads.length < T.pad.pads[s.fac.pad.level - 1]) s.pads.push({ st: 0, until: 0, n: 0, cash: 0, last: 0, next: 0, cargo: [] });
      for (const l of s.lines) while (l.level && l.slots.length < T.slots[l.level - 1]) l.slots.push(null);
    }

    // Les matières visibles : les lignes des modules ouverts, plus la première du module suivant,
    // que l'on voit partir en fumée et qui donne envie d'ouvrir.
    weights() {
      const s = this.state, key = s.zones * 100 + this.openCount;
      if (this.wkey === key) return this.wval;
      let ahead = false, total = 0;
      const w = this.site.lines.map(l => {
        let v = l.share;
        if (l.zone >= s.zones) { v = ahead || l.zone > s.zones ? 0 : v * .5; ahead = true; }
        total += v; return v;
      });
      this.wkey = key;
      return this.wval = w.map(v => v / total);
    }
    pick(openOnly) {
      const w = this.weights(), L = this.state.lines;
      for (let guard = 0; guard < 30; guard++) {
        let r = this.random();
        for (let i = 0; i < w.length; i++) if ((r -= w[i]) < 0) { if (openOnly && !L[i].level) break; return i; }
      }
      return 0;
    }
    // un objet n'est posé que si le tapis est libre à cet endroit
    room(at) {
      const B = this.state.belt, gap = this.site.belt.gap - 1e-6;
      let i = 0;
      while (i < B.length && B[i].s > at) i++;
      return i > 0 && B[i - 1].s - at < gap || i < B.length && at - B[i].s < gap ? -1 : i;
    }
    drop(at, fromWreck) {
      const s = this.state, B = s.belt, i = this.room(at);
      if (i < 0) return false;
      const F = this.site.find;
      let find = -1, t = 0;
      if (!fromWreck && s.tick >= s.findAt && (!s.finds.some(n => n) || this.random() < F.chance)) {
        find = this.pickFind(); s.findAt = s.tick + F.every * HZ;
      } else t = this.pick(fromWreck);
      B.splice(i, 0, { id: s.id++, t, v: Math.floor(this.random() * 3), s: at, o: at, k: 0, f: find, b: s.tick, w: fromWreck ? 1 : 0 });
      return true;
    }
    pickFind() {
      const F = this.site.finds, w = F.map((f, i) => this.state.finds[i] ? f.w * .25 : f.w);
      let r = this.random() * w.reduce((a, b) => a + b);
      for (let i = 0; i < w.length; i++) if ((r -= w[i]) < 0) return i;
      return 0;
    }

    dock() {
      const s = this.state, D = this.site.dock, load = D.load[s.fac.dock.level - 1];
      s.bays.forEach((b, i) => {
        if (b.st === 0 && s.tick >= b.until) { b.st = 1; b.left = b.full = load; b.next = s.tick + 8; this.raise('berth', { i }); }
        else if (b.st === 1) {
          if (b.left > 0) { if (s.tick >= b.next && this.turn(i) && this.drop(this.plan.bay[i])) { b.left--; b.next = s.tick + D.drop; b.grab = s.tick; } }
          else { b.st = 2; b.until = s.tick + D.leave; }
        } else if (b.st === 2 && s.tick >= b.until) { const n = this.gap(); b.st = 0; b.until = s.tick + n; b.way = Math.min(D.travel, n); }
      });
    }
    // Les barges ne reviennent pas au métronome : l'écart est tiré au sort, et s'allonge quand le tapis est presque plein devant le Portique.
    gap() {
      const s = this.state, D = this.site.dock, P = this.plan, from = P.bay[s.bays.length - 1], full = (P.scan - from) / this.site.belt.gap;
      const n = s.belt.reduce((k, b) => k + (b.s >= from && b.s <= P.scan), 0);
      return D.gap[0] + Math.floor(this.random() * (D.gap[1] - D.gap[0] + 1)) + (n >= full * .9 ? D.crowd : 0);
    }

    // Chaque barge pose au pas du tapis. Si une barge d'aval attend depuis trop longtemps, celle-ci lui laisse sa place.
    turn(i) {
      const s = this.state, P = this.plan, C = this.site.belt;
      if ((s.tick + P.beat[i]) % C.beat) return false;
      for (let j = 0; j < i; j++) { const o = s.bays[j]; if (o.st === 1 && o.left && s.tick - o.next > C.hold) return false; }
      return true;
    }

    // L'épave : arrivée, déchargement réel, départ. st 0 approche, 1 découpe, 2 départ.
    callWreck() {
      const s = this.state;
      if (s.wreck || !s.wallet.offer) return false;
      W.dismiss(s.wallet);
      s.wreck = { st: 0, until: s.tick + this.site.wreck.travel, left: this.site.wreck.size, next: 0 };
      this.raise('wreck', {});
      return true;
    }
    wreck() {
      const s = this.state, w = s.wreck, T = this.site.wreck;
      if (!w) return;
      if (w.st === 0 && s.tick >= w.until) w.st = 1;
      else if (w.st === 1) {
        if (w.left > 0) { if (s.tick >= w.next && this.drop(this.plan.wreck, true)) { w.left--; w.next = s.tick + T.drop; } }
        else { w.st = 2; w.until = s.tick + T.travel; }
      } else if (w.st === 2 && s.tick >= w.until) s.wreck = null;
    }

    moveBelt() {
      const s = this.state, B = s.belt, P = this.plan, C = this.site.belt, v = C.speed / HZ, end = P.inEnd[s.zones - 1];
      let ahead = 1e9;
      for (let i = 0; i < B.length; i++) {
        const it = B[i];
        it.o = it.s;
        let to = Math.min(it.s + v, ahead - C.gap);
        if (to < it.s) to = it.s;
        if (!it.k && to >= P.scan) {
          to = P.scan;
          if (s.tick >= s.scanFree) { it.k = s.tick; s.scanFree = Math.max(s.scanFree, s.tick - 1) + 60 * HZ / this.scanRate(); this.raise('scan', { t: it.t, f: it.f }); }
        }
        const from = it.s;
        it.s = ahead = to;
        if (it.k && it.f < 0) {
          const L = s.lines[it.t], at = P.line[it.t].s;
          if (L.level && from < at && to >= at) {
            if (L.hop.length < this.site.hopper[L.level - 1]) {
              L.hop.push({ id: it.id, v: it.v, at: s.tick + 14 });
              B.splice(i--, 1); this.raise('grab', { t: it.t });
              continue;
            }
            L.lost[this.b]++;
          }
        }
        if (to >= end) {
          B.splice(i--, 1);
          if (it.f < 0) {
            if (!s.lines[it.t].level) s.lines[it.t].lost[this.b]++;
            s.burnt++; this.pay(this.burnPay()); this.raise('burn', { t: it.t });
          } else this.raise('missed', {});
        }
      }
    }

    machines() {
      const s = this.state, C = this.site.belt;
      s.lines.forEach((L, i) => {
        if (!L.level) return;
        for (let k = 0; k < L.slots.length; k++) {
          const p = L.slots[k];
          if (p && s.tick >= p.until) {
            // fini : attend une place libre sur le tapis de sortie avant de libérer la machine
            const u = this.plan.line[i].u, R = s.out;
            let j = 0;
            while (j < R.length && R[j].u < u) j++;
            if (j > 0 && u - R[j - 1].u < C.outGap || j < R.length && R[j].u - u < C.outGap) continue;
            R.splice(j, 0, { id: p.id, t: i, c: this.fare(i), u, o: u, b: s.tick });
            L.slots[k] = null; L.sold[this.b]++;
            s.sorted++; s.clean++; this.raise('made', { t: i });
          }
          if (!L.slots[k] && L.hop.length && s.tick >= L.hop[0].at) {
            const it = L.hop.shift();
            L.slots[k] = { id: it.id, v: it.v, from: s.tick, until: s.tick + ticks(this.seconds(i)) };
          }
        }
      });
    }

    moveOut() {
      const s = this.state, R = s.out, P = this.plan, C = this.site.belt, v = C.outSpeed / HZ, T = this.site.pad;
      const cap = T.cap[s.fac.pad.level - 1], last = P.pad[s.pads.length - 1];
      let ahead = -1e9;
      for (let i = 0; i < R.length; i++) {
        const it = R[i];
        it.o = it.u;
        const from = it.u, to = Math.min(from, Math.max(from - v, ahead + C.outGap, last));
        let loaded = false;
        for (let k = 0; k < s.pads.length; k++) {
          const at = P.pad[k], p = s.pads[k];
          // un objet arrêté juste avant un pas de tir libre y monte : la file ne laisse jamais une fusée vide devant elle
          if ((to <= at ? from > at || to === last && at === last : to === from && to - at < C.outGap) && p.st === 0 && p.n < cap && s.tick >= p.next) {
            p.n++; p.cash += it.c; p.last = s.tick; p.next = s.tick + T.load; p.cargo.push([it.t, s.tick]);
            loaded = true; break;
          }
        }
        if (loaded) { R.splice(i--, 1); continue; }
        it.u = ahead = to;
      }
    }

    // Départ à plein, ou après un moment sans nouveau chargement (contrat des cycles du dépôt).
    launches() {
      const s = this.state, T = this.site.pad, cap = T.cap[s.fac.pad.level - 1];
      s.pads.forEach((p, i) => {
        if (p.st === 0 && p.n && (p.n >= cap || s.tick - p.last >= T.quiet) && s.tick - p.last >= T.seal) {
          const cash = this.income(p.cash);
          p.st = 1; p.until = s.tick + T.flight; p.n = p.cash = 0; p.cargo = [];
          this.pay(cash); this.raise('launch', { i, cash });
        } else if (p.st === 1 && s.tick >= p.until) p.st = 0;
      });
    }

    pay(n) { const s = this.state; s.coins += n; s.earned += n; s.income[this.b] += n; }

    // ------------------------------------------------------------- la main du joueur
    // Un objet scanné se rattrape du doigt : il vaut le gain de sa ligne, même si elle n'est pas installée.
    salvage(id) {
      const s = this.state, i = s.belt.findIndex(b => b.id === id), it = s.belt[i];
      if (!it || !it.k || s.tick < s.handAt || this.showcase) return null;
      s.belt.splice(i, 1); s.handAt = s.tick + 7;
      if (it.f >= 0) {
        const first = !s.finds[it.f], cash = Math.max(20, Math.round(this.minute * .2));
        s.finds[it.f]++; if (first) s.wallet.gems += 2;
        this.pay(cash); this.raise('find', { f: it.f, first, cash });
        return { find: it.f, first, cash };
      }
      const cash = this.income(this.fare(it.t));
      this.pay(cash); s.hand++; s.sorted++; s.clean++;
      this.raise('hand', { t: it.t, cash });
      return { t: it.t, cash };
    }

    // ------------------------------------------------------------- chiffres
    scanRate(level = this.state.fac.scanner.level, speed = this.state.fac.scanner.speed) {
      const S = this.site.scanner; return S.rate * (1 + S.levelGain * (level - 1)) * (1 + S.speedGain * (speed - 1));
    }
    // neuf pas de Cadence, du plus sensible au plus fin : le premier achat se voit tout de suite
    seconds(i, speed = this.state.lines[i].speed) { const T = this.site; return T.lines[i].sec / (1 + T.speedGain * T.steps * ((speed - 1) / T.steps) ** T.speedCurve); }
    lineRate(i, level = this.state.lines[i].level || 1, speed = this.state.lines[i].speed) {
      return 60 * this.site.slots[level - 1] / this.seconds(i, speed);
    }
    fare(i, level = this.state.lines[i].level || 1, fare = this.state.lines[i].fare) {
      const base = Math.round(this.site.lines[i].base * (1 + this.site.levelGain * (level - 1)));
      return Math.max(base + fare - 1, Math.round(base * (1 + this.site.fareGain * (fare - 1))));
    }
    dockRate(level = this.state.fac.dock.level) {
      // entre deux chargements : départ, retour, accostage, puis le premier pas de tapis libre
      const D = this.site.dock, n = D.load[level - 1], beat = this.site.belt.beat, wait = Math.ceil((D.leave + (D.gap[0] + D.gap[1]) / 2 + 9) / beat) * beat;
      return D.bays[level - 1] * n * 60 * HZ / ((n - 1) * D.drop + wait);
    }
    padRate(level = this.state.fac.pad.level) {
      const P = this.site.pad, n = P.cap[level - 1]; return P.pads[level - 1] * n * 60 * HZ / ((n - 1) * P.load + P.seal + P.flight + 1);
    }
    worksLeft(what) { const f = typeof what === 'number' ? this.state.lines[what] : this.state.fac[what]; return f.finish ? Math.max(1, Math.ceil((f.finish - this.state.tick) / HZ)) : 0; }
    get findCount() { return this.state.finds.reduce((n, f) => n + (f > 0), 0); }
    // contrats de l'Envol, saison, trouvailles et gains ×2
    income(n) {
      const s = this.state, P = this.site.pad;
      const pct = (100 + s.season * this.site.season.income) * (1 + P.fareGain * (s.fac.pad.fare - 1)) * (1 + this.site.find.bonus / 100 * this.findCount);
      return Math.max(1, Math.round(n * pct / 100)) * (s.boost > s.tick ? 2 : 1);
    }
    burnPay() { return Math.round(this.site.burner.pay[this.state.fac.burner.level - 1] * (1 + this.state.season * this.site.season.income / 100)); }

    get window() { const t = this.state.tick; return Math.max(20 * HZ, Math.min(t, (BUCKETS - 1) * BUCKET + this.state.tick % BUCKET)) / (60 * HZ); }
    per(list) { return list.reduce((a, b) => a + b) / this.window; }
    get incomePerMinute() { return Math.round(this.per(this.state.income)); }
    get floor() { return 25; }
    get minute() { return W.minute(this.state.wallet, this.incomePerMinute, this.floor); }
    get openCount() { return this.state.lines.reduce((n, l) => n + (l.level > 0), 0); }
    get clean() { return Math.min(1, this.state.clean / this.site.cleanTarget); }

    // ------------------------------------------------------------- achats
    price(cost, zone = 1) { return Math.round(cost * (1 + this.state.season * this.site.season.price / 100 * Math.min(1, zone))); }
    along([a, b], t) { return a * (b / a) ** t; }
    round(n) { const d = n < 100 ? 5 : n < 1000 ? 10 : n < 1e4 ? 100 : 10 ** (Math.floor(Math.log10(n)) - 1); return Math.round(n / d) * d; }

    // kind : level | speed | fare | zone ; what : numéro de ligne, ou dock | scanner | pad | burner
    quote(kind, what) {
      const s = this.state, T = this.site, max = level => ({ kind, what, level, cost: -1, reason: 'max' });
      const offer = (level, cost, block) => {
        cost = this.round(this.price(cost));
        return { kind, what, level, cost, reason: block || (!this.unlimited && s.coins < cost ? 'coins' : null) };
      };
      if (kind === 'zone') {
        if (s.zones >= T.zones.length) return max(s.zones);
        const z = T.zones[s.zones];
        return offer(s.zones, z.cost, this.openCount < z.need ? 'need' : null);
      }
      const line = typeof what === 'number', f = line ? s.lines[what] : s.fac[what], spec = line ? T.lines[what] : T[what];
      if (kind === 'level') {
        if (f.level >= (what === 'dock' ? 10 : 5)) return max(f.level);
        const cost = !line ? spec.cost[f.level - 1] : !f.level ? spec.open
          : this.along(spec.cost, (f.level - 1) / 3) * (T.levelCost[0] + (T.levelCost[1] - T.levelCost[0]) * (f.level - 1) / 3);
        return offer(f.level, cost, line && spec.zone >= s.zones ? 'zone' : f.finish ? 'works' : null);
      }
      const n = f[kind];
      if (n > T.steps) return max(n);
      return offer(n, this.along(line ? spec.cost : spec[kind], (n - 1) / (T.steps - 1)) * (line && kind === 'fare' ? 1.1 : 1), f.level ? null : 'closed');
    }

    // Le devis est recalculé au clic : deux appuis ne peuvent payer qu'une fois.
    buy(shown) {
      if (!shown || shown.reason || this.showcase) return false;
      const now = this.quote(shown.kind, shown.what), s = this.state;
      if (now.reason || now.level !== shown.level || now.cost !== shown.cost) return false;
      if (!this.unlimited) s.coins -= now.cost;
      const { kind, what } = now;
      if (kind === 'zone') { s.zones++; this.raise('zone', { i: s.zones - 1 }); }
      else {
        const line = typeof what === 'number', f = line ? s.lines[what] : s.fac[what];
        if (kind !== 'level') f[kind]++;
        else if (line && !f.level) { f.level = 1; this.fit(); this.raise('built', { kind: 'line', i: what, level: 1 }); }
        else f.finish = s.tick + ticks(this.site.levelWork[Math.min(3, f.level - 1)]);
      }
      this.raise('bought', { kind, what, cost: now.cost });
      return true;
    }
    get best() {
      const all = [this.quote('zone')];
      this.state.lines.forEach((l, i) => ['level', 'speed', 'fare'].forEach(k => all.push(this.quote(k, i))));
      for (const k of ['dock', 'scanner', 'pad', 'burner']) all.push(this.quote('level', k));
      all.push(this.quote('speed', 'scanner'), this.quote('fare', 'pad'));
      return all.filter(q => !q.reason);
    }

    // Trente minutes de recettes doublées ; seul le devis affiché peut être payé.
    quoteBoost() { return this.quote2 = { price: this.unlimited ? 0 : Math.max(150, Math.floor(this.state.coins * .35)) }; }
    get boostLeft() { return Math.max(0, Math.min(1800 * HZ, this.state.boost - this.state.tick)) / HZ; }
    canBoost(q) { return !!q && q === this.quote2 && !this.boostLeft && (this.unlimited || this.state.coins >= q.price); }
    buyBoost(q) {
      if (!this.canBoost(q)) return false;
      this.quote2 = null; this.state.coins -= q.price; this.state.boost = this.state.tick + 1800 * HZ;
      return true;
    }
    exchange(k, rate) {
      const w = this.state.wallet, e = W.EXCHANGES[k];
      if (!e || !(rate > 0) || w.gems < e.gems) return false;
      w.gems -= e.gems; this.state.coins += e.minutes * rate;
      return true;
    }

    // ------------------------------------------------------------- objectifs, absence, nouvelle orbite
    progress(goal) {
      const s = this.state;
      switch (goal.kind) {
        case 'hand': return s.hand; case 'sorted': return s.sorted; case 'zone': return s.zones;
        case 'open': return s.lines[goal.target].level ? 1 : 0; case 'level': return s.lines[goal.target].level;
        case 'dock': return s.fac.dock.level; case 'finds': return this.findCount; case 'clean': return Math.floor(this.clean * 100);
      }
      return 0;
    }
    goals() {
      const s = this.state, goal = this.site.goals[s.goal];
      if (!goal || this.progress(goal) < goal.count) return;
      s.goal++; s.coins += goal.reward;
      this.raise('goal', { i: s.goal - 1, cash: goal.reward });
    }

    // Une fraction bornée du revenu observé, créditée une seule fois.
    absence(utc) {
      const s = this.state;
      let credit = 0;
      if (s.utc > 0 && utc > s.utc && s.tick >= 60 * HZ) {
        const seconds = Math.min(this.site.offlineLimit, utc - s.utc);
        const plain = this.incomePerMinute / (s.boost > s.tick ? 2 : 1);
        credit = Math.floor(plain / 60 * seconds * this.site.offlineRate);
        s.coins += credit; W.remember(s.wallet, credit, seconds);
      }
      s.utc = Math.max(s.utc, utc);
      return credit;
    }
    collect(ticket, times) {
      const s = this.state, w = s.wallet, cost = times === 3 ? W.triple(w) : 0;
      if (ticket !== w.ticket || !w.base || times !== 1 && times !== 3 || w.gems < cost) return false;
      w.gems -= cost; s.coins += w.base * (times - 1); w.base = w.away = 0;
      return true;
    }

    get canLeave() { const s = this.state; return s.zones >= this.site.zones.length && s.lines.every(l => l.level >= this.site.season.level); }
    leave() {
      if (this.showcase || !this.canLeave) return false;
      const old = this.state, s = Session.fresh(this.site), left = Math.max(0, old.boost - old.tick);
      Object.assign(s, { season: old.season + 1, seed: old.seed, finds: old.finds, wallet: old.wallet, goal: old.goal, hand: old.hand, hint: 9, utc: old.utc, earned: 0 });
      Object.assign(s.wallet, { base: 0, away: 0, typical: 0 }); W.dismiss(s.wallet);
      this.state = s; this.wkey = 0; this.events.length = 0;
      s.boost = left;     // les gains ×2 en cours suivent
      this.raise('season', { i: s.season });
      return true;
    }

    // ------------------------------------------------------------- reprise
    check() {
      const s = this.state, T = this.site, need = (ok, what) => { if (!ok) throw new Error('Sauvegarde incompatible : ' + what); };
      const int = (v, a, b) => Number.isSafeInteger(v) && v >= a && v <= b, big = Number.MAX_SAFE_INTEGER;
      need(s && s.schema === 1 && s.site === T.id, 'version');
      for (const k of ['tick', 'coins', 'earned', 'sorted', 'burnt', 'hand', 'clean', 'boost', 'season', 'utc', 'hint', 'handAt', 'findAt']) need(int(s[k], 0, big), k);
      need(int(s.seed, 1, 0xffffffff) && int(s.id, 1, big) && int(s.zones, 1, T.zones.length) && int(s.goal, 0, T.goals.length), 'compteurs');
      need(s.scanFree >= 0 && s.finds.length === T.finds.length && s.income.length === BUCKETS && W.valid(s.wallet), 'portefeuille');
      need(int(s.fac.dock.level, 1, 10) && int(s.fac.scanner.level, 1, 5) && int(s.fac.scanner.speed, 1, 10) && int(s.fac.pad.level, 1, 5)
        && int(s.fac.pad.fare, 1, 10) && int(s.fac.burner.level, 1, 5), 'équipements');
      need(s.lines.length === T.lines.length, 'lignes');
      s.lines.forEach((l, i) => {
        need(int(l.level, 0, 5) && int(l.speed, 1, 10) && int(l.fare, 1, 10) && l.sold.length === BUCKETS && l.lost.length === BUCKETS, 'ligne ' + i);
        need(!l.level || T.lines[i].zone < s.zones, 'module de la ligne ' + i);
        need(l.slots.length <= T.slots[Math.max(0, l.level - 1)] && l.hop.length <= T.hopper[Math.max(0, l.level - 1)], 'places de la ligne ' + i);
      });
      need(s.bays.length <= T.dock.bays[s.fac.dock.level - 1] && s.pads.length <= T.pad.pads[s.fac.pad.level - 1], 'quais');
      for (let i = 1; i < s.belt.length; i++) need(s.belt[i].s < s.belt[i - 1].s, 'ordre du tapis');
      for (let i = 1; i < s.out.length; i++) need(s.out[i].u > s.out[i - 1].u, 'ordre de la sortie');
      need(s.belt.every(b => Number.isFinite(b.s) && int(b.t, 0, 6) && int(b.f, -1, T.finds.length - 1)) && s.out.every(o => Number.isFinite(o.u) && int(o.t, 0, 6) && o.c >= 0), 'objets');
      need(s.pads.every(p => p.cash >= 0 && p.n === p.cargo.length), 'capsules');
      this.fit();
    }
  }
  O.Session = Session;
})(globalThis);
