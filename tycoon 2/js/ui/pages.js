// Le contenu de chaque fiche. Une page lit la partie et rend du texte ; les actions passent par data-act.
(function () {
  'use strict';
  const I = T.icones, HZ = T.Session.HZ, esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
  const TINTS = { activity: 'lilas', field: 'foret', pack: 'foret', entrance: 'sable', drink: 'sable', food: 'sable', shop: 'lilas', toilet: 'ciel' };
  const nombre = n => {
    n = Math.floor(n);
    const short = (v, u) => v.toLocaleString('fr-FR', { maximumFractionDigits: v < 10 ? 2 : v < 100 ? 1 : 0 }) + ' ' + u;
    return n >= 1e9 ? short(Math.floor(n / 1e7) / 100, 'Md') : n >= 1e6 ? short(Math.floor(n / 1e4) / 100, 'M') : n >= 1e5 ? short(Math.floor(n / 1e3), 'k') : n.toLocaleString('fr-FR');
  };
  const un = v => v.toLocaleString('fr-FR', { maximumFractionDigits: 1 });
  const duree = s => { s = Math.max(0, Math.round(s)); return s >= 3600 ? Math.floor(s / 3600) + ' h ' + String(Math.floor(s / 60) % 60).padStart(2, '0') : s >= 60 ? Math.floor(s / 60) + ' min' : s + ' s'; };
  const stars = (n, max) => '<div class="etoiles" role="img" aria-label="' + n + ' sur ' + max + '">' + Array.from({ length: max }, (_, i) => '<i>' + (i < n ? I.etoile : I.vide) + '</i>').join('') + '</div>';
  const prix = c => '<span><i>' + I.piece + '</i>' + nombre(c) + '</span>';
  const flocons = c => '<span><i>' + I.flocon + '</i>' + c + '</span>';

  // Le bouton d'un devis. Un solde trop court le grise, sans jamais afficher ce qui manque. Un chantier fini dit qui il attend.
  function achat(g, o, verb, progress, wait) {
    if (o.max) return '<span class="fini">Maximum</span>';
    if (o.reason === 'Travaux en cours') return '<button class="achat gris" data-act="rien">Travaux<span>' + (wait || Math.round((progress || 0) * 100) + ' %') + '</span></button>';
    if (o.reason && o.reason !== 'Solde insuffisant') return '<button class="achat gris" data-act="refus">' + verb + prix(o.cost) + '</button>';
    return '<button class="achat' + (o.reason ? ' gris' : '') + '" data-act="acheter:' + o.kind + ':' + o.index + '" data-repeat="1">' + verb + prix(o.cost) + '</button>';
  }
  const jauge = (label, a, b) => '<small>' + label + ' ' + a + ' / ' + b + '</small><div class="jauge"><span style="width:' + Math.round(a / b * 100) + '%"></span></div>';
  const mesure = (label, value, better) => '<div' + (better ? ' class="mieux"' : '') + '><small>' + label + '</small><b>' + value + '</b></div>';

  const PAGES = {
    batiment(g, i, ui) {
      const s = g.session, f = s.site.facilities[i], st = s.state.facilities[i], now = st.level ? s.now(i) : s.preview(i, 1, 1, 1), q = { level: s.quote('level', i), speed: s.quote('speed', i), fare: s.quote('fare', i) };
      const pick = ui.choice || 'level';
      let next = now;
      if (st.level && !q[pick].max) next = s.preview(i, st.level + (pick === 'level' ? 1 : 0), st.speed + (pick === 'speed' ? 1 : 0), st.fare + (pick === 'fare' ? 1 : 0));
      const m = (label, a, b, fmt) => mesure(label, b > a ? fmt(b) : fmt(a), b > a), n = v => nombre(v);
      const hero = '<div class="carte heros"><div class="portrait ' + TINTS[f.role] + '">' + I[f.icon] + '</div><div><h2>' + esc(f.label) + '</h2>' + stars(st.level, f.levels.length) + '</div>' +
        '<div class="mesures">' + (st.level ? mesure('File', s.lines[i].length + ' / ' + (next.queue > now.queue ? next.queue : now.queue), next.queue > now.queue) : mesure('File', now.queue)) +
        m(f.role === 'field' ? 'Sapins' : 'Places', now.slots, next.slots, n) + m('Par min', now.perMinute, next.perMinute, un) + m('Tarif', now.fare, next.fare, n) + '</div></div>';
      if (!st.level) return { title: 'À ouvrir', html: hero + '<div class="carte"><p class="texte">' + esc(T.TEXTES[f.id]) + '</p></div>' + large(achat(g, q.level, 'Ouvrir', s.buildProgress(i), s.awaited(i))) };
      const row = (kind, icon, title, a, b, verb) => '<div class="ligne' + (pick === kind ? ' choisie' : '') + '" data-act="choisir:' + kind + '"><i class="' + (kind === 'level' ? 'sable' : kind === 'speed' ? 'ciel' : 'foret') + '">' + icon + '</i><div><b>' + title + '</b>' + jauge('Niv.', a, b) + '</div>' + achat(g, q[kind], verb, s.buildProgress(i), s.awaited(i)) + '</div>';
      return {
        title: s.site.zones[f.zone].label,
        html: hero + row('level', I.agrandir, f.role === 'field' ? 'Rangs' : 'Bâtiment', st.level, f.levels.length, 'Agrandir') + row('speed', f.role === 'field' ? I.sapin : I.equipe, f.speedLabel, st.speed, f.speedCosts.length + 1, f.role === 'field' ? 'Soigner' : /^(Machines|Moteur|Mécanisme|Surfaceuse|Fours|Treuils?)/.test(f.speedLabel) ? 'Équiper' : 'Recruter') +
          row('fare', I.piece, f.fareLabel, st.fare, f.fareCosts.length + 1, 'Améliorer') +
          '<div class="duo"><button class="neutre" data-act="suivre:' + i + '">Suivre un visiteur</button><button class="neutre" data-act="page:parc">Tout le parc</button></div>'
      };
    },

    parking(g) {
      const s = g.session, st = s.state, p = s.site.parking, l = p.levels[st.parkingLevel - 1], next = p.levels[st.parkingLevel], o = s.quote('parking', 0);
      const seats = l.shuttleSeats, more = next && next.shuttleSeats > seats, left = s.parkingProgress;
      return {
        title: 'Arrivées',
        html: '<div class="carte heros"><div class="portrait ciel">' + I.parking + '</div><div><h2>Parking</h2>' + stars(Math.round(st.parkingLevel / 2), 5) + '</div><div class="mesures">' +
          mesure('Places', next ? next.stalls : l.stalls, !!next) + mesure('Navette', (more ? next.shuttleSeats : seats) || 'Non', more) + mesure('Visiteurs', st.visitors.length) + mesure('Note', un(st.rating * 5)) + '</div></div>' +
          '<div class="ligne choisie"><i class="ciel">' + I.parking + '</i><div><b>Voitures garées : ' + st.cars.filter(c => c.phase === 'garee').length + '</b>' + jauge('Niv.', st.parkingLevel, p.levels.length) + '</div>' + achat(g, o, 'Agrandir', left) + '</div>' +
          (seats ? '<div class="ligne"><i class="sable">' + I.navette + '</i><div><b>Navette du village</b><small>Toutes les ' + l.shuttleSeconds + ' secondes</small></div><span class="fini">' + seats + ' places</span></div>' : '') +
          '<button class="neutre" data-act="page:parc">Tout le parc</button>'
      };
    },

    // Le prochain bâtiment d'abord, puis le parking, puis chaque quartier.
    parc(g) {
      const s = g.session, st = s.state, site = s.site, closed = site.facilities.map((f, i) => [f, i]).filter(([f, i]) => f.zone < st.zones && !s.raised(i)).sort((a, b) => s.quote('level', a[1]).cost - s.quote('level', b[1]).cost);
      const icon = f => '<button class="vignette ' + TINTS[f.role] + '" data-act="batiment:' + site.facilities.indexOf(f) + '" aria-label="' + esc(f.label) + '">' + I[f.icon] + '</button>';
      let html = '';
      if (closed.length) html += '<h2 class="titre">À ouvrir</h2>' + closed.map(([f, i], k) => '<div class="ligne' + (k ? '' : ' choisie') + '">' + icon(f) + '<div data-act="batiment:' + i + '"><b>' + esc(f.label) + '</b><small>' + esc(site.zones[f.zone].label) + '</small></div>' + achat(g, s.quote('level', i), 'Ouvrir') + '</div>').join('');
      const z = site.zones[st.zones];
      if (z) {
        const o = s.quote('zone', st.zones), short = s.openCount < z.needOpen;
        html += '<h2 class="titre">Prochain terrain</h2><div class="ligne"><i class="foret">' + I.terrain + '</i><div><b>' + esc(z.label) + '</b><small>' + (short ? 'Bâtiments ouverts ' + s.openCount + ' / ' + z.needOpen : site.facilities.filter(f => f.zone === st.zones).length + ' bâtiments à découvrir') + '</small></div>' + achat(g, o, 'Acheter') + '</div>';
      }
      const lot = s.quote('parking', 0);
      html += '<h2 class="titre">Arrivées</h2><div class="ligne"><button class="vignette ciel" data-act="page:parking" aria-label="Parking">' + I.parking + '</button><div data-act="page:parking"><b>Parking</b>' + jauge('Niv.', st.parkingLevel, site.parking.levels.length) + '</div>' + achat(g, lot, 'Agrandir', s.parkingProgress) + '</div>';
      for (let k = 0; k < st.zones; k++) {
        const list = site.facilities.map((f, i) => [f, i]).filter(([f, i]) => f.zone === k && s.raised(i));
        if (list.length) html += '<h2 class="titre">' + esc(site.zones[k].label) + '</h2>' + list.map(([f, i]) => '<div class="ligne">' + icon(f) + '<div data-act="batiment:' + i + '"><b>' + esc(f.label) + '</b>' + jauge('Niv.', st.facilities[i].level, f.levels.length) + '</div>' + achat(g, s.quote('level', i), 'Agrandir', s.buildProgress(i), s.awaited(i)) + '</div>').join('');
      }
      return { title: 'Parc', html };
    },

    carnet(g) {
      const s = g.session, st = s.state, goal = s.site.goals[st.goal];
      let html = '<div class="carte heros"><div class="portrait sable">' + I.livre + '</div><div><h2>' + esc(st.name || s.site.title) + '</h2>' + stars(Math.round(st.rating * 5), 5) + '</div><div class="mesures">' +
        mesure('Par minute', nombre(s.incomePerMinute)) + mesure('Sapins', nombre(st.trees)) + mesure('Visiteurs', st.visitors.length) + mesure('Note', un(st.rating * 5)) + '</div></div>';
      if (goal) { const n = Math.min(goal.count, s.goalProgress(goal)); html += '<h2 class="titre">Objectif ' + (st.goal + 1) + ' sur ' + s.site.goals.length + '</h2><div class="ligne choisie"><i class="sable">' + I.cible + '</i><div><b>' + esc(goal.label) + '</b>' + jauge('', nombre(n), nombre(goal.count)).replace(/width:[^"]*/, 'width:' + Math.round(n / goal.count * 100) + '%') + '</div><span class="fini">+ ' + nombre(goal.reward) + (goal.gems ? '<br>+ ' + goal.gems + ' flocons' : '') + '</span></div>'; }
      else html += '<div class="ligne"><i class="sable">' + I.etoile + '</i><div><b>Tous les objectifs sont atteints</b></div></div>';
      const w = st.wallet;
      html += '<h2 class="titre">Cadeau du jour</h2><div class="ligne"><i class="lilas">' + I.cadeau + '</i><div><b>' + (w.dailyClaim >= w.day && w.day > 0 ? 'Déjà ouvert aujourd’hui' : T.Wallet.K.Daily + ' flocons') + '</b><small>' + (w.giftReady ? 'Prêt à ouvrir' : w.dailyClaim >= w.day && w.day > 0 ? 'Revient demain' : 'Temps de jeu ' + Math.floor(w.activeToday / 60) + ' / 5 min') + '</small></div>' + (w.giftReady ? '<button class="achat flocon" data-act="cadeau">Ouvrir' + flocons(T.Wallet.K.Daily) + '</button>' : '') + '</div>';
      const ready = s.canStartSeason, left = st.facilities.filter(f => f.level >= 3).length;
      html += '<h2 class="titre">Saison ' + (st.season + 1) + '</h2><div class="ligne"><i class="ciel">' + I.calendrier + '</i><div><b>Nouvel hiver</b><small>' + (ready ? 'Recettes + ' + (st.season + 1) * s.site.season.incomePercent + ' % au total' : 'Bâtiments au niveau 3 : ' + left + ' / ' + st.facilities.length) + '</small></div>' + (ready && !s.showcase ? '<button class="achat or" data-act="page:saison">Préparer</button>' : '') + '</div>';
      return { title: 'Carnet', html };
    },
    saison(g) {
      const s = g.session;
      return { title: 'Nouvel hiver', html: '<div class="carte"><p class="texte">' + T.nouvelHiver(s) + '</p></div><div class="duo"><button class="neutre" data-act="page:carnet">Plus tard</button><button class="achat or large" data-act="saison">Commencer l’hiver ' + (s.state.season + 2) + '</button></div>' };
    },

    double(g, _, ui) {
      const s = g.session, left = s.boostLeft, q = ui.quote;
      return {
        title: 'Gains ×2',
        html: '<div class="carte heros"><div class="portrait sable">' + I.double + '</div><div><h2>Recettes doublées</h2><small>Pendant 30 minutes de jeu</small></div></div>' +
          (left ? '<div class="carte grande">' + duree(left / HZ) + '</div>' : '<button class="achat or large' + (s.canBoost(q) ? '' : ' gris') + '" data-act="double">Doubler' + prix(q ? q.price : 0) + '</button>')
      };
    },
    flocons(g) {
      const s = g.session, w = s.state.wallet, minute = s.standardMinute;
      return {
        title: 'Flocons',
        html: '<div class="carte grande"><i>' + I['flocon-bleu'] + '</i>' + w.gems + '</div>' + T.Wallet.K.Exchanges.map(([m, c], k) => '<div class="ligne"><i class="sable">' + I.piece + '</i><div><b>' + nombre(m * minute) + ' pièces</b><small>' + m + ' minutes de recettes</small></div><button class="achat flocon' + (w.gems < c ? ' gris' : '') + '" data-act="echange:' + k + ':' + minute + '">Échanger' + flocons(c) + '</button></div>').join('') +
          '<div class="ligne"><i class="lilas">' + I.cadeau + '</i><div><b>Gagner des flocons</b><small>Cadeau du jour et objectifs de terrain</small></div><button class="achat" data-act="page:carnet">Carnet</button></div>'
      };
    },
    traineau(g) {
      const w = g.session.state.wallet;
      return { title: 'Traîneau', html: '<div class="carte heros"><div class="portrait lilas">' + I.traineau + '</div><div><h2>Le Père Noël passe !</h2><small>Il laisse un cadeau au-dessus du hameau</small></div></div><div class="carte grande"><i>' + I.piece + '</i>+ ' + nombre(w.offerCash) + '</div><button class="achat large" data-act="offre:traineau:' + w.shownAt + '">Attraper le cadeau</button>' };
    },
    chorale(g) {
      const w = g.session.state.wallet;
      return { title: 'Chorale', html: '<div class="carte heros"><div class="portrait ciel">' + I.bonnet + '</div><div><h2>La chorale arrive</h2><small>Le Grand Traîneau dépose ' + T.Wallet.K.CoachSize + ' chanteurs</small></div></div><div class="carte"><p class="texte">Chacun paie son entrée, visite la vallée et repart du même endroit.</p></div><button class="achat large" data-act="offre:chorale:' + w.shownAt + '">Accueillir la chorale</button>' };
    },
    retour(g) {
      const w = g.session.state.wallet, t = w.triplePrice;
      return {
        title: 'Bon retour !',
        html: '<div class="carte heros"><div class="portrait foret">' + I.sapin + '</div><div><h2>La vallée a travaillé</h2><small>Absence comptée : ' + duree(w.absenceSeconds) + '</small></div></div><div class="carte grande"><i>' + I.piece + '</i>+ ' + nombre(w.baseCash) + '</div>' +
          '<button class="achat large" data-act="retour:1:' + w.ticket + '">Continuer</button><button class="achat flocon large' + (w.gems < t ? ' gris' : '') + '" data-act="retour:3:' + w.ticket + '">Tripler' + flocons(t) + '</button>'
      };
    },

    reglages(g) {
      const r = g.settings, range = (k, icon, label) => '<label class="reglage"><i>' + I[icon] + '</i><b>' + label + '</b><input type="range" min="0" max="100" step="5" value="' + r[k] + '" data-set="' + k + '" aria-label="' + label + '"></label>';
      const on = (k, icon, label, act, value) => '<button class="reglage" role="switch" aria-checked="' + (value === undefined ? !!r[k] : value) + '" data-act="' + (act || 'regler:' + k) + '"><i>' + I[icon] + '</i><b>' + label + '</b><span class="bascule"></span></button>';
      const go = (act, icon, label) => '<button class="reglage" data-act="' + act + '"><i>' + I[icon] + '</i><b>' + label + '</b></button>';
      return {
        title: 'Réglages',
        html: '<label class="reglage"><i>' + I.crayon + '</i><input type="text" maxlength="24" value="' + esc(g.session.state.name) + '" placeholder="Nom de la vallée" data-set="nom" aria-label="Nom de la vallée"></label>' +
          range('musique', 'note', 'Musique') + range('effets', 'son', 'Effets') + on('calme', 'calme', 'Mouvements réduits') + on('grand', 'texte', 'Texte agrandi') + on('neige', 'neige', 'Neige qui tombe') +
          on('', 'infini', 'Argent illimité', 'essai', g.profile === 'essai') + on('', 'traineau', 'Offres sur la carte', 'offres', !g.session.state.wallet.quiet) +
          go('maximum', 'etoile', g.session.showcase ? 'Revenir à ma vallée' : 'Tout au maximum') + (g.session.showcase ? '' : go('sauver', 'disque', 'Sauvegarder') + go('page:effacer', 'poubelle', 'Réinitialiser')) + go('page:aide', 'aide', 'Revoir l’aide')
      };
    },
    effacer(g) { return { title: 'Réinitialiser', html: '<div class="carte"><p class="texte">Cette vallée' + (g.profile === 'essai' ? ' d’essai' : '') + ' sera effacée et une nouvelle partie commencera. Cette action est définitive.</p></div><div class="duo"><button class="neutre" data-act="page:reglages">Garder ma vallée</button><button class="achat rouge large" data-act="effacer">Effacer</button></div>' }; },
    aide() {
      const step = (icon, tint, title, text) => '<div class="ligne"><i class="' + tint + '">' + I[icon] + '</i><div style="grid-column:2/-1"><b>' + title + '</b><small>' + text + '</small></div></div>';
      return {
        title: 'Aide', html: step('personne', 'sable', 'Les familles arrivent', 'Entrée, activités, coupe du sapin, filet, boutique : chaque étape rapporte des pièces.') +
          step('agrandir', 'foret', 'Touchez un bâtiment', 'Plus de places, une équipe plus rapide ou un meilleur tarif.') + step('liste', 'ciel', 'Ouvrez le Parc', 'La liste donne le prochain bâtiment et le prochain terrain.') +
          step('parking', 'ciel', 'Agrandissez le parking', 'Sans place libre, les voitures passent sans s’arrêter.') + step('etoile', 'lilas', 'Dressez le Grand Sapin', 'Il attend au bout de la vallée, avec son manège en spirale.') + '<button class="achat large" data-act="fermer">C’est parti</button>'
      };
    }
  };
  // Ce que le nouvel hiver apporte au total, ce qu'il efface, ce qu'il garde.
  T.nouvelHiver = s => 'Recettes : + ' + (s.state.season + 1) * s.site.season.incomePercent + ' % au total, pour toujours. Bâtiments, terrains, parking et pièces repartent de zéro. Flocons et objectifs atteints restent à vous' + (s.boostLeft ? ', gains ×2 en cours compris.' : '.');
  const large = b => b.replace('class="achat', 'class="achat large');

  T.TEXTES = {
    accueil: 'Les familles achètent leur entrée.', epicea: 'On y coupe son sapin soi-même, puis il repousse.', filet: 'Le sapin passe dans l’entonnoir et ressort bien serré, prêt pour le toit de la voiture.',
    chocolat: 'Une tasse fumante pour réchauffer les visiteurs avant la coupe.', couronnes: 'La première activité : chacun tresse sa couronne avant de choisir son sapin.', nordmann: 'Des sapins plus fournis, vendus plus cher.',
    gaufres: 'Pour les petites faims de l’après-midi.', boules: 'Les visiteurs repartent avec des boules pour décorer leur sapin.', toilettes: 'Un vrai confort : la note de la vallée s’en ressent.',
    manege: 'Un tour part quand il est plein, ou deux secondes après la dernière montée.', patinoire: 'Trois tours de glace autour du sapin central.', auberge: 'Un vrai repas au chaud, pour les longues visites.',
    verrerie: 'Chacun souffle sa propre boule devant le four.', argente: 'Les grands sapins bleus, les plus recherchés.', train: 'Le petit train fait deux fois le tour de la colline.',
    'pere-noel': 'Une photo avec le Père Noël, et un mot à l’oreille.', 'grand-sapin': 'Quinze mètres de haut. Les nacelles montent en spirale jusqu’à l’étoile.'
  };
  T.PAGES = PAGES;
  T.format = { nombre, un, duree, esc };
})();
