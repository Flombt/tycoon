// Flocons (monnaie rare), cadeau du jour, traîneau, chorale, retour ×3. Portage de Core/GuestWallet.cs.
// Aucune publicité, aucun achat réel : ces deux branchements du kit restent volontairement absents.
(function () {
  'use strict';
  const K = {
    Welcome: 10, Daily: 5, PlaySeconds: 300, CoachSize: 50, Stay: 75, FirstFlight: 24, FirstCoach: 180, Interval: 480,
    Exchanges: [[10, 25], [30, 70], [60, 125]]
  };
  const whole = v => Number.isSafeInteger(v) && v >= 0;

  class Wallet {
    constructor(d) {
      Object.assign(this, {
        gems: K.Welcome, activeToday: 0, queue: 0, day: 0, dailyClaim: 0, flightAt: K.FirstFlight, coachAt: K.FirstCoach,
        baseCash: 0, absenceSeconds: 0, ticket: 0, clock: 0, offerCash: 0, shownAt: 0, typicalMinute: 0, offer: '', quiet: false
      }, d);
    }
    copy() { return new Wallet(this); }
    validate() {
      const ok = ['gems', 'activeToday', 'queue', 'day', 'dailyClaim', 'flightAt', 'coachAt', 'baseCash', 'absenceSeconds', 'ticket', 'clock', 'offerCash', 'shownAt', 'typicalMinute']
        .every(k => whole(this[k])) && this.dailyClaim <= this.day && this.activeToday <= K.PlaySeconds && this.queue <= K.CoachSize &&
        this.shownAt <= this.clock && ['', 'traineau', 'chorale'].includes(this.offer) && (this.offer === 'traineau') === (this.offerCash > 0) &&
        (this.baseCash > 0) === (this.absenceSeconds > 0) && !(this.baseCash > 0 && this.ticket === 0);
      if (!ok) throw new Error('Portefeuille incohérent');
    }
    // Un relevé toutes les deux minutes actives : consulter un prix ou recevoir un cadeau ne le déplace pas.
    sampleIncome(observed, floor) {
      const anchor = Math.max(this.typicalMinute, floor);
      this.typicalMinute = Math.max(0, Math.round(anchor + (Math.max(observed, floor) - anchor) / 5));
    }
    quoteMinute(observed, floor) { return Math.floor(Math.min(Math.max(observed, floor), Math.max(floor, this.typicalMinute))); }
    // La date ne recule jamais ; le temps passé hors du jeu ne compte pas pour le cadeau.
    playedSecond(utc) {
      const date = Math.floor(utc / 86400);
      if (date > this.day) { this.day = date; this.activeToday = 0; }
      if (date === this.day && this.dailyClaim < this.day && this.activeToday < K.PlaySeconds) this.activeToday++;
    }
    get giftReady() { return this.day > this.dailyClaim && this.activeToday === K.PlaySeconds; }
    claimGift() {
      if (!this.giftReady) return false;
      this.dailyClaim = this.day;
      this.gems += K.Daily;
      return true;
    }
    // Chaque opération renvoie le nouveau solde de pièces, ou -1 si elle est refusée.
    exchange(tier, minute, cash) {
      const e = K.Exchanges[tier];
      if (!e || minute <= 0 || this.gems < e[1]) return -1;
      this.gems -= e[1];
      return cash + e[0] * minute;
    }
    rememberReturn(credit, seconds) {
      if (credit <= this.baseCash || seconds < 1800) return;
      this.ticket++;
      this.baseCash = credit;
      this.absenceSeconds = Math.min(86400, Math.floor(seconds));
    }
    get triplePrice() { return this.baseCash === 0 ? 0 : Math.max(15, Math.min(50, Math.floor((this.absenceSeconds + 719) / 720) * 5)); }
    collect(expected, triple, cash) {
      if (expected !== this.ticket || this.baseCash <= 0) return -1;
      const price = triple ? this.triplePrice : 0;
      if (this.gems < price) return -1;
      const next = cash + (triple ? this.baseCash * 2 : 0);
      this.gems -= price;
      this.baseCash = this.absenceSeconds = 0;
      return next;
    }
    // Cette horloge n'avance que carte visible et dégagée : une offre ne peut pas expirer derrière un panneau.
    mapSecond(minute, coachAvailable, canShow) {
      if (this.quiet) return;
      this.clock++;
      if (this.offer) { if (this.clock - this.shownAt >= K.Stay) this.dismiss(); return; }
      if (!canShow || this.baseCash > 0) return;
      if (this.clock >= this.flightAt && minute > 0) { this.offer = 'traineau'; this.offerCash = Math.max(1, Math.floor(minute * 1.5)); }
      else if (this.clock >= this.coachAt && this.queue === 0 && coachAvailable) this.offer = 'chorale';
      if (this.offer) this.shownAt = this.clock;
    }
    dismiss() {
      if (!this.offer) return;
      if (this.offer === 'traineau') this.flightAt = this.clock + K.Interval; else this.coachAt = this.clock + K.Interval;
      this.flightAt = Math.max(this.flightAt, this.clock + 90);
      this.coachAt = Math.max(this.coachAt, this.clock + 90);
      this.offer = '';
      this.offerCash = 0;
    }
    redeem(expected, stamp, cash) {
      if (!expected || expected !== this.offer || stamp !== this.shownAt) return -1;
      let next = cash;
      if (expected === 'traineau') next += this.offerCash;
      else { if (this.queue !== 0) return -1; this.queue = K.CoachSize; }
      this.dismiss();
      return next;
    }
    newSeason() { this.baseCash = this.absenceSeconds = this.typicalMinute = 0; this.dismiss(); }
  }

  // Pièces et flocons changent ensemble, ou pas du tout : si la sauvegarde échoue, tout revient en arrière.
  T.transaction = function (session, change, save) {
    const before = session.state.wallet, cash = session.state.coins, next = before.copy();
    const balance = change(next, cash);
    if (!(balance >= 0)) return false;
    next.validate();
    session.state.wallet = next;
    session.state.coins = balance;
    let done = false;
    try { return done = !!save(); }
    finally { if (!done) { session.state.wallet = before; session.state.coins = cash; } }
  };
  Wallet.K = K;
  T.Wallet = Wallet;
})();
