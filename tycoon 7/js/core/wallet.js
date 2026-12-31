// Joyaux, cadeau quotidien, retours d'absence et visites spéciales.
// Port de Core/GuestWallet.cs. Aucun achat réel ni publicité : les joyaux se gagnent en jouant.
(function (T) {
  'use strict';
  const P = T.Portefeuille = {
    BIENVENUE: 10, CADEAU: 5, JEU: 300, GROUPE: 10, SEJOUR: 75, INTERVALLE: 420,
    ECHANGES: [{ minutes: 10, joyaux: 25 }, { minutes: 30, joyaux: 70 }, { minutes: 60, joyaux: 125 }],
    COULEURS: [
      { id: 'corail', nom: 'Corail', teinte: '#e8503a', joyaux: 0 }, { id: 'canard', nom: 'Canard', teinte: '#0f8b8d', joyaux: 15 },
      { id: 'safran', nom: 'Safran', teinte: '#e9a11b', joyaux: 15 }, { id: 'prune', nom: 'Prune', teinte: '#7b3fa0', joyaux: 25 },
      { id: 'nuit', nom: 'Bleu nuit', teinte: '#27488f', joyaux: 25 }, { id: 'sapin', nom: 'Sapin', teinte: '#2c7a4b', joyaux: 40 }
    ],

    neuf: () => ({
      joyaux: P.BIENVENUE, actif: 0, jour: 0, cadeau: 0, horloge: 0, teleA: 100, carA: 240,
      offre: '', prime: 0, montree: 0, base: 0, absence: 0, ticket: 0, typique: 0, couleurs: ['corail'], couleur: 'corail', discret: false
    }),
    valider(p) {
      const n = ['joyaux', 'actif', 'jour', 'cadeau', 'horloge', 'teleA', 'carA', 'prime', 'montree', 'base', 'absence', 'ticket', 'typique'];
      if (!p || n.some(k => !Number.isFinite(p[k]) || p[k] < 0) || p.actif > P.JEU || p.cadeau > p.jour ||
        !Array.isArray(p.couleurs) || !p.couleurs.includes(p.couleur) || !['', 'tele', 'car'].includes(p.offre)) throw new Error('Portefeuille incohérent');
    },
    // Le temps UTC ne recule jamais ; une partie en pause ne compte pas.
    seconde(p, utc) {
      const jour = Math.floor(utc / 86400);
      if (jour > p.jour) { p.jour = jour; p.actif = 0; }
      if (p.cadeau < p.jour && p.actif < P.JEU) p.actif++;
    },
    cadeauPret: p => p.jour > p.cadeau && p.actif >= P.JEU,
    prendreCadeau(p) {
      if (!P.cadeauPret(p)) return false;
      p.cadeau = p.jour; p.joyaux += P.CADEAU;
      return true;
    },
    echantillon(p, observe, plancher) {
      const a = Math.max(p.typique, plancher), c = Math.max(observe, plancher);
      p.typique = a + (c - a) / 5;
    },
    minute: (p, observe, plancher) => Math.min(Math.max(observe, plancher), Math.max(plancher, p.typique)),
    retour(p, gain, secondes) {
      if (gain <= p.base || secondes < 1800) return;
      p.ticket++; p.base = gain; p.absence = secondes;
    },
    prixDouble: p => p.base ? Math.max(5, Math.min(20, Math.ceil(p.absence / 720) * 2)) : 0,
    prixTriple: p => p.base ? Math.max(15, Math.min(50, Math.ceil(p.absence / 720) * 5)) : 0,
    // Cette horloge n'avance que sur une carte dégagée : une fiche ouverte ne fait pas expirer une offre.
    carte(p, parMinute, carLibre) {
      if (p.discret) return '';
      p.horloge++;
      if (p.offre) { if (p.horloge - p.montree >= P.SEJOUR) { P.refermer(p); return 'fin'; } return ''; }
      if (p.base) return '';
      if (p.horloge >= p.teleA && parMinute > 0) { p.offre = 'tele'; p.prime = T.arrondi(parMinute * 1.5); }
      else if (p.horloge >= p.carA && carLibre) p.offre = 'car';
      if (!p.offre) return '';
      p.montree = p.horloge;
      return 'debut';
    },
    refermer(p) {
      if (!p.offre) return;
      if (p.offre === 'tele') p.teleA = p.horloge + P.INTERVALLE; else p.carA = p.horloge + P.INTERVALLE;
      p.teleA = Math.max(p.teleA, p.horloge + 90); p.carA = Math.max(p.carA, p.horloge + 90);
      p.offre = ''; p.prime = 0;
    }
  };

  // Un montant affiché en abrégé est exactement celui qui est débité : trois chiffres significatifs.
  T.arrondi = v => {
    if (v < 100) return Math.max(0, Math.round(v));
    const p = Math.pow(10, Math.floor(Math.log10(v)) - 2);
    return Math.round(v / p) * p;
  };
})(globalThis.T);
