// Portefeuille : port de Core/GuestWallet.cs. Joyaux, cadeau quotidien, retour d'absence, offres du décor.
// Seule la simulation écrit ces champs. Aucune conversion vers de l'argent réel.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const Welcome = 10, Daily = 5, PlaySeconds = 300, CoachSize = 50;
  const Stay = 75, FirstPrime = 24, FirstCoach = 180, Interval = 480;
  const MAX = Number.MAX_SAFE_INTEGER;
  const Exchanges = [{ minutes: 10, gems: 25 }, { minutes: 30, gems: 70 }, { minutes: 60, gems: 125 }];
  // Lots du barème d'origine. Aucun service de paiement n'est branché : ils n'existent que dans le profil Essai.
  const Packs = [{ id: 'gems_25', gems: 25 }, { id: 'gems_100', gems: 100 }, { id: 'gems_300', gems: 300 }];
  const whole = v => Number.isSafeInteger(v) && v >= 0;

  class Wallet {
    constructor(saved) {
      Object.assign(this, {
        gems: Welcome, activeToday: 0, queue: 0, day: 0, dailyClaim: 0, primeAt: FirstPrime, coachAt: FirstCoach,
        baseCash: 0, absenceSeconds: 0, ticket: 0, clock: 0, offerCash: 0, shownAt: 0, typicalMinute: 0,
        offer: null, quiet: false
      }, saved || {});
    }
    copy() { return new Wallet(JSON.parse(JSON.stringify(this))); }

    validate() {
      const counts = [this.gems, this.activeToday, this.queue, this.day, this.dailyClaim, this.primeAt, this.coachAt, this.baseCash,
        this.absenceSeconds, this.ticket, this.clock, this.offerCash, this.shownAt, this.typicalMinute];
      if (!counts.every(whole) || this.dailyClaim > this.day || this.activeToday > PlaySeconds || this.queue > CoachSize ||
        this.shownAt > this.clock || ![null, 'prime', 'coach'].includes(this.offer) || (this.offer === 'prime') !== (this.offerCash > 0) ||
        this.absenceSeconds > 86400 || (this.baseCash > 0) !== (this.absenceSeconds > 0) || (this.baseCash > 0 && this.ticket === 0))
        throw new Error('Portefeuille incohérent');
    }

    // Moyenne lente : un pic ou un creux de quelques minutes ne déplace pas le devis.
    sampleIncome(observed, floor) {
      const anchor = Math.max(this.typicalMinute, floor), current = Math.max(observed, floor);
      this.typicalMinute = anchor + Math.trunc((current - anchor) / 5);
    }
    quoteMinute(observed, floor) { return Math.min(Math.max(observed, floor), Math.max(floor, this.typicalMinute)); }

    // L'heure UTC ne recule jamais ; ni l'absence ni la pause ne rapprochent du cadeau.
    playedSecond(utc) {
      const date = Math.floor(utc / 86400);
      if (date > this.day) { this.day = date; this.activeToday = 0; }
      if (date === this.day && this.day > 0 && this.dailyClaim < this.day && this.activeToday < PlaySeconds) this.activeToday++;
    }
    get giftReady() { return this.day > this.dailyClaim && this.activeToday === PlaySeconds; }
    get giftLeft() { return this.dailyClaim >= this.day && this.day > 0 ? -1 : PlaySeconds - this.activeToday; }
    claimGift() {
      if (!this.giftReady) return false;
      this.dailyClaim = this.day; this.gems += Daily;
      return true;
    }

    // Chaque opération rend le nouveau solde, ou null si elle est refusée.
    exchange(tier, quotedRate, balance) {
      const price = Exchanges[tier];
      if (!price || !(quotedRate > 0) || this.gems < price.gems || price.minutes * quotedRate > MAX - balance) return null;
      this.gems -= price.gems;
      return balance + price.minutes * quotedRate;
    }

    rememberReturn(credit, seconds) {
      if (credit <= this.baseCash || seconds < 1800) return;
      this.ticket++; this.baseCash = credit; this.absenceSeconds = Math.min(86400, seconds);
    }
    get triplePrice() { return this.baseCash === 0 ? 0 : Math.max(15, Math.min(50, Math.floor((this.absenceSeconds + 719) / 720) * 5)); }
    collect(expected, multiplier, balance) {
      if (expected !== this.ticket || this.baseCash <= 0 || ![1, 2, 3].includes(multiplier)) return null;
      const price = multiplier === 3 ? this.triplePrice : 0;
      if (this.gems < price) return null;
      balance += this.baseCash * (multiplier - 1);
      this.gems -= price; this.baseCash = this.absenceSeconds = 0;
      return balance;
    }

    // N'avance que lorsque la carte est réellement visible.
    mapSecond(perMinute, coachAvailable, canShow) {
      if (this.quiet) return;
      this.clock++;
      if (this.offer) { if (this.clock - this.shownAt >= Stay) this.dismiss(); return; }
      if (!canShow || this.baseCash > 0) return;
      if (this.clock >= this.primeAt && perMinute > 0) { this.offer = 'prime'; this.offerCash = Math.max(1, Math.floor(perMinute * 90 / 60)); }
      else if (this.clock >= this.coachAt && this.queue === 0 && coachAvailable) this.offer = 'coach';
      if (this.offer) this.shownAt = this.clock;
    }
    dismiss() {
      if (!this.offer) return;
      if (this.offer === 'prime') this.primeAt = this.clock + Interval; else this.coachAt = this.clock + Interval;
      this.primeAt = Math.max(this.primeAt, this.clock + 90);
      this.coachAt = Math.max(this.coachAt, this.clock + 90);
      this.offer = null; this.offerCash = 0;
    }
    redeem(expected, stamp, balance) {
      if (!expected || expected !== this.offer || stamp !== this.shownAt) return null;
      if (this.offer === 'prime') balance += this.offerCash;
      else { if (this.queue !== 0) return null; this.queue = CoachSize; }
      this.dismiss();
      return balance;
    }
    newSeason() { this.baseCash = this.absenceSeconds = this.typicalMinute = 0; this.dismiss(); }
  }
  Object.assign(Wallet, { Welcome, Daily, PlaySeconds, CoachSize, Exchanges, Packs, Stay });
  U.Wallet = Wallet;

  // WalletTransaction.Try : le solde et les joyaux partent dans la même révision, ou rien ne change.
  U.transact = function (session, change, save) {
    const before = session.state.wallet, coins = session.state.coins, next = before.copy();
    const balance = change(next, coins);
    if (balance === null || balance === undefined || balance === false || !(balance >= 0)) return false;
    next.validate();
    session.state.wallet = next; session.state.coins = balance;
    let done = false;
    try { done = save() !== false; }
    finally { if (!done) { session.state.wallet = before; session.state.coins = coins; } }
    return done;
  };
})(Usine);
