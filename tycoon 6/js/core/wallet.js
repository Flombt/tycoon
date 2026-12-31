// Port de GuestWallet.cs : joyaux, cadeau quotidien, échanges, retour d'absence, offres sur la carte.
(function (TF) {
  'use strict';
  const W = { Welcome: 10, Daily: 5, PlaySeconds: 300, GroupSize: 50, Stay: 75, FirstPrime: 24, FirstGroup: 180, Interval: 480 };
  const exchanges = [{ minutes: 10, gems: 25 }, { minutes: 30, gems: 70 }, { minutes: 60, gems: 125 }];
  const packs = [{ id: 'gems_25', gems: 25 }, { id: 'gems_100', gems: 100 }, { id: 'gems_300', gems: 300 }];
  const int = n => Number.isSafeInteger(n) && n >= 0;

  const wallet = {
    fresh: () => ({ gems: W.Welcome, activeToday: 0, queue: 0, day: 0, dailyClaim: 0, primeAt: W.FirstPrime, groupAt: W.FirstGroup, baseCash: 0,
      absenceSeconds: 0, ticket: 0, clock: 0, offerCash: 0, shownAt: 0, typicalMinute: 0, offer: '', quiet: false }),
    validate(w) {
      const ok = w && ['gems', 'activeToday', 'queue', 'day', 'dailyClaim', 'primeAt', 'groupAt', 'baseCash', 'absenceSeconds', 'ticket', 'clock', 'offerCash', 'shownAt', 'typicalMinute'].every(k => int(w[k])) &&
        w.activeToday <= W.PlaySeconds && w.queue <= W.GroupSize && w.dailyClaim <= w.day && w.shownAt <= w.clock && ['', 'prime', 'group'].includes(w.offer) &&
        (w.offer === 'prime') === (w.offerCash > 0) && (w.baseCash > 0) === (w.absenceSeconds > 0);
      if (!ok) throw new Error('Portefeuille incohérent');
    },
    // Regarder un prix ou recevoir un cadeau ne change jamais le cours.
    sampleIncome(w, seen, floor) { const a = Math.max(w.typicalMinute, floor); w.typicalMinute = Math.max(0, Math.round(a + (Math.max(seen, floor) - a) / 5)); },
    quoteMinute: (w, seen, floor) => Math.round(Math.min(Math.max(seen, floor), Math.max(floor, w.typicalMinute))),
    // L'heure UTC la plus avancée fait foi : reculer l'horloge ne donne rien.
    playedSecond(w, utc) {
      const date = Math.floor(utc / 86400);
      if (date > w.day) { w.day = date; w.activeToday = 0; }
      if (date === w.day && w.dailyClaim < w.day && w.activeToday < W.PlaySeconds) w.activeToday++;
    },
    giftReady: w => w.day > w.dailyClaim && w.activeToday === W.PlaySeconds,
    claimGift(w) { if (!wallet.giftReady(w)) return false; w.dailyClaim = w.day; w.gems += W.Daily; return true; },
    exchange(s, tier, rate) {
      const e = exchanges[tier];
      if (!e || !(rate > 0) || s.wallet.gems < e.gems) return false;
      s.wallet.gems -= e.gems; s.coins += e.minutes * rate; return true;
    },
    rememberReturn(w, credit, seconds) {   // la base est déjà versée ; seul un supplément peut être réclamé
      if (credit <= w.baseCash || seconds < 1800) return;
      w.ticket++; w.baseCash = credit; w.absenceSeconds = seconds;
    },
    triplePrice: w => w.baseCash ? Math.max(15, Math.min(50, Math.ceil(w.absenceSeconds / 720) * 5)) : 0,
    collect(s, ticket, times) {
      const w = s.wallet, price = times === 3 ? wallet.triplePrice(w) : 0;
      if (ticket !== w.ticket || !w.baseCash || ![1, 2, 3].includes(times) || w.gems < price) return false;
      s.coins += w.baseCash * (times - 1); w.gems -= price; w.baseCash = w.absenceSeconds = 0;
      return true;
    },
    // Une seconde de carte réellement visible. Une fiche ouverte arrête cette horloge.
    mapSecond(w, perMinute, groupFree) {
      if (w.quiet) return;
      w.clock++;
      if (w.offer) { if (w.clock - w.shownAt >= W.Stay) wallet.dismiss(w); return; }
      if (w.baseCash) return;
      if (w.clock >= w.primeAt && perMinute > 0) { w.offer = 'prime'; w.offerCash = Math.max(1, Math.round(perMinute * 1.5)); }
      else if (w.clock >= w.groupAt && groupFree) w.offer = 'group';
      if (w.offer) w.shownAt = w.clock;
    },
    dismiss(w) {
      if (!w.offer) return;
      w[w.offer === 'prime' ? 'primeAt' : 'groupAt'] = w.clock + W.Interval;
      w.primeAt = Math.max(w.primeAt, w.clock + 90); w.groupAt = Math.max(w.groupAt, w.clock + 90);
      w.offer = ''; w.offerCash = 0;
    },
    redeem(s, offer, stamp) {
      const w = s.wallet;
      if (!offer || offer !== w.offer || stamp !== w.shownAt) return false;
      if (offer === 'prime') s.coins += w.offerCash; else { if (w.queue) return false; w.queue = W.GroupSize; }
      wallet.dismiss(w);
      return true;
    },
  };
  Object.assign(TF, { WALLET: W, wallet, exchanges, packs });
})(globalThis.TF = globalThis.TF || {});
