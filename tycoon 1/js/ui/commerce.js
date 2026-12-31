// Boutique, boost, retour d'absence, offres : port de ParkHud.Commerce.cs.
// Aucun paiement, aucune régie publicitaire : les « vidéos » sont des démonstrations locales, et c'est écrit dessus.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const { icon, money, duration } = U, W = U.Wallet;
  const Modals = U.Modals = {};

  Modals.boutique = (g, view, game) => {
    const w = g.state.wallet, rate = g.standardMinute, tab = view.tab || 'pieces';
    const pieces = W.Exchanges.map((e, k) => `<div class="offer"><span class="art">${icon('coin')}</span><span class="what"><strong>+${money(rate * e.minutes)}</strong><small>${e.minutes} min de revenus</small></span><button class="plain teal" data-do="exchange" data-index="${k}" data-rate="${rate}" ${w.gems < e.gems ? 'disabled' : ''}>${icon('gem')}${e.gems}</button></div>`).join('');
    const left = w.giftLeft;
    const joyaux = `<div class="offer"><span class="art">${icon('gift')}</span><span class="what"><strong>+${W.Daily} joyaux</strong><small>${w.giftReady ? 'Cadeau du jour' : left < 0 ? 'Déjà reçu aujourd’hui' : `Encore ${duration(left)} de jeu`}</small></span><button class="plain teal" data-do="gift" ${w.giftReady ? '' : 'disabled'}>Prendre</button></div>`
      + (g.unlimited && !g.showcase ? W.Packs.map((p, k) => `<div class="offer"><span class="art">${icon('gem')}</span><span class="what"><strong>+${p.gems} joyaux</strong><small>Essai, sans paiement</small></span><button class="plain teal" data-do="pack" data-index="${k}">Ajouter</button></div>`).join('') : '');
    return {
      title: 'Boutique', side: `<span class="gems">${icon('gem')}${money(w.gems)}</span>`, html: `
      <div class="tabs" role="tablist"><button role="tab" aria-selected="${tab === 'pieces'}" data-do="tab" data-key="pieces">${icon('coin')}Pièces</button><button role="tab" aria-selected="${tab === 'joyaux'}" data-do="tab" data-key="joyaux">${icon('gem')}Joyaux</button></div>
      <div class="offers">${tab === 'pieces' ? pieces : joyaux}</div>`
    };
  };

  Modals.boost = (g, view) => {
    const left = g.boostLeft / 30, q = view.quote;
    return {
      title: 'Gains ×2', html: `<div class="amount">${icon('bolt')}<strong>${left ? duration(left) : '30 min'}</strong></div>
      <p class="center">${left ? 'Chaque vente rapporte le double.' : 'Chaque vente rapportera le double.'}</p>`,
      foot: left ? '' : `<button class="buy" data-do="boost" ${g.canBoost(q) ? '' : 'aria-disabled="true"'}><span>Activer</span>${icon('coin')}<b>${money(q.price)}</b></button>`
    };
  };

  Modals.retour = (g) => {
    const w = g.state.wallet, triple = w.triplePrice;
    return {
      title: 'Bon retour', locked: true, html: `<p class="center">L'usine a tourné ${duration(w.absenceSeconds)}</p><div class="amount">${icon('coin')}<strong>+${money(w.baseCash)}</strong></div>
      <div class="pair"><button class="plain yellow" data-do="video" data-then="double">${icon('film')}<span>×2<small>Vidéo démo</small></span></button><button class="plain teal" data-do="collect" data-mult="3" ${w.gems < triple ? 'disabled' : ''}><span>×3</span>${icon('gem')}${triple}</button></div>`,
      foot: '<button class="buy" data-do="collect" data-mult="1"><span>Garder mes gains</span></button>'
    };
  };

  Modals.offre = (g) => {
    const w = g.state.wallet, prime = w.offer === 'prime';
    return {
      title: prime ? 'Commande spéciale' : 'Car de clients', html: `<div class="amount">${icon(prime ? 'coin' : 'queue')}<strong>${prime ? '+' + money(w.offerCash) : '50 clients'}</strong></div>
      <p class="center">${prime ? 'Un transporteur paie comptant.' : 'Ils viennent acheter une voiture, l’un après l’autre.'}</p>`,
      foot: `<button class="buy" data-do="video" data-then="offer"><span>${icon('film')}Vidéo démo</span></button><button class="link" data-do="dismiss">Laisser passer</button>`
    };
  };

  Modals.video = (g, view) => ({
    title: 'Vidéo démo', locked: true, html: `<div class="screen">${icon('cars')}</div><span class="gauge"><i style="width:${Math.min(100, view.age / view.length * 100)}%"></i></span><p class="center">Aucune publicité n'est branchée.</p>`,
    foot: '<button class="link" data-do="cancel-video">Annuler</button>'
  });

  Modals.nom = (g) => ({ title: "Nom de l'usine", html: `<input id="name" class="field" maxlength="22" autocomplete="off" value="${U.escape(g.state.name || g.site.title)}" aria-label="Nom de l'usine">`, foot: '<button class="buy" data-do="set-name"><span>Valider</span></button>' });
  Modals.recommencer = (g) => ({ title: "Recommencer l'usine ?", html: `<p class="center">Bâtiments, améliorations, terrains, parc, pièces, objectifs, réputation et millésime repartent de zéro. Les ${money(g.state.wallet.gems)} joyaux${g.boostLeft ? ', les gains ×2 en cours' : ''} et les réglages restent.</p>`, foot: '<button class="buy red" data-do="reset-yes"><span>Recommencer</span></button><button class="link" data-do="close-modal">Annuler</button>' });
  Modals.millesime = (g) => ({ title: `Millésime ${g.state.season + 2}`, html: `<div class="amount">${icon('trophy')}<strong>+${(g.state.season + 1) * g.site.season.incomePercent}\u202f%</strong></div><p class="center"><strong>de revenus au total, pour toujours.</strong></p><p class="center">Bâtiments, améliorations, terrains, parc et pièces repartent de zéro, et tout coûte un peu plus cher sur les nouveaux terrains. Les joyaux, le carnet${g.boostLeft ? ', la réputation et les gains ×2 en cours' : ' et la réputation'} restent.</p>`, foot: '<button class="buy" data-do="season-yes"><span>Lancer le millésime</span></button><button class="link" data-do="close-modal">Pas maintenant</button>' });
  Modals.ailleurs = () => ({ title: 'Partie ouverte ailleurs', locked: true, html: '<p class="center">Cette usine tourne dans un autre onglet. Une seule fenêtre peut l’enregistrer.</p>', foot: '<button class="buy" data-do="take-over"><span>Continuer ici</span></button>' });
  Modals.panne = (g, view) => ({ title: 'Sauvegarde illisible', locked: true, html: `<p class="center">${U.escape(view.message)}</p>`, foot: '<button class="buy" data-do="fresh-start"><span>Nouvelle partie</span></button>' });
})(Usine);
