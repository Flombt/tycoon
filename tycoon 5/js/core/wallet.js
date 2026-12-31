// Joyaux, cadeau du jour, retour d'absence, offre latérale. Reprend GuestWallet.cs.
// Aucun achat réel ni publicité : ces deux branches du dépôt ne sont pas portées.
(function (g) {
  const O = g.O;
  const W = O.Wallet = {
    WELCOME: 10, DAILY: 5, PLAY: 300, STAY: 75, FIRST: 150, EVERY: 480, LEAST: 1800,
    EXCHANGES: [{ minutes: 10, gems: 25 }, { minutes: 30, gems: 70 }, { minutes: 60, gems: 125 }],
    create: () => ({ gems: W.WELCOME, day: 0, claimed: 0, active: 0, clock: 0, wreckAt: W.FIRST, offer: false, shownAt: 0, quiet: false,
      typical: 0, base: 0, away: 0, ticket: 0 }),
    valid(w) {
      return w && ['gems', 'day', 'claimed', 'active', 'clock', 'wreckAt', 'shownAt', 'typical', 'base', 'away', 'ticket'].every(k => Number.isSafeInteger(w[k]) && w[k] >= 0)
        && w.claimed <= w.day && w.active <= W.PLAY && (w.base > 0) === (w.away > 0);
    },
    // Recette de référence : lissée toutes les deux minutes, un cadeau ne la déplace pas.
    sample(w, observed, floor) {
      const from = Math.max(w.typical, floor), now = Math.max(observed, floor);
      w.typical = Math.round(from + (now - from) / 5);
    },
    minute: (w, observed, floor) => Math.round(Math.min(Math.max(observed, floor), Math.max(floor, w.typical))),
    second(w, utc) {
      const date = Math.floor(utc / 86400);
      if (date > w.day) { w.day = date; w.active = 0; }
      if (date === w.day && w.claimed < w.day && w.active < W.PLAY) w.active++;
    },
    giftReady: w => w.day > w.claimed && w.active === W.PLAY,
    gift(w) { if (!W.giftReady(w)) return false; w.claimed = w.day; w.gems += W.DAILY; return true; },
    remember(w, credit, seconds) {
      if (credit <= w.base || seconds < W.LEAST) return;
      w.ticket++; w.base = credit; w.away = Math.min(86400, seconds);
    },
    triple: w => w.base ? Math.max(15, Math.min(50, Math.floor((w.away + 719) / 720) * 5)) : 0,
    // Horloge de la carte dégagée seulement : une fiche ouverte ne fait pas expirer l'offre.
    mapSecond(w, can) {
      if (w.quiet) return;
      w.clock++;
      if (w.offer) { if (w.clock - w.shownAt >= W.STAY) W.dismiss(w); return; }
      if (can && !w.base && w.clock >= w.wreckAt) { w.offer = true; w.shownAt = w.clock; }
    },
    dismiss(w) { if (w.offer) { w.offer = false; w.wreckAt = w.clock + W.EVERY; } },
  };
})(globalThis);
