// Port de ParkHud.Pages.cs : chaque page est une fonction pure de la partie. Aucun prix n'est recalculé ici.
(function (TF) {
  'use strict';
  const { icones: I, vignette, HZ, wallet } = TF;
  const entier = n => Math.floor(n).toString().replace(/\B(?=(\d{3})+(?!\d))/g, '\u202f');
  const nb = n => n < 1e6 ? entier(n) : [[1e12, ' T'], [1e9, ' Md'], [1e6, ' M']].map(([v, u]) => n >= v ? (Math.floor(n / v * 100) / 100).toString().replace('.', ',') + '\u202f' + u.trim() : null).find(Boolean);
  const dec = n => (Math.round(n * 10) / 10).toString().replace('.', ','), esc = t => String(t).replace(/[&<>"]/g, c => `&#${c.charCodeAt(0)};`), i = (n, c = '') => `<i class="${c}">${I[n]}</i>`;
  const duree = s => s >= 3600 ? `${Math.floor(s / 3600)} h ${String(Math.floor(s % 3600 / 60)).padStart(2, '0')}` : s >= 60 ? `${Math.floor(s / 60)} min` : `${Math.ceil(s)} s`;
  const jauge = p => `<span class="jauge"><b style="width:${Math.round(Math.max(0, Math.min(1, p)) * 100)}%"></b></span>`;
  const etoiles = n => `<div class="etoiles">${[1, 2, 3, 4, 5].map(k => i('etoile', k <= n ? 'on' : '')).join('')}</div>`;

  // Un seul bouton d'achat pour tout le jeu : vert, gris avec le même prix, doré au maximum, ou la vraie raison.
  function bouton(s, q, verbe) {
    if (q.max) return '<span class="acheter max">Max</span>';
    if (q.reason && !q.poor) return `<span class="acheter attente">${esc(q.reason)}</span>`;
    const prix = s.unlimited ? 'Gratuit' : `${nb(q.cost)}${i('piece')}`;
    return `<button class="acheter${q.poor ? ' pauvre' : ''}" data-achat="${q.kind}:${q.index}" aria-label="${verbe}, ${nb(q.cost)} pièces">${verbe}<span class="prix nb">${prix}</span></button>`;
  }
  const hero = (vig, nom, niv, n, mesures, chip = '') => `<section class="hero"><div class="qui"><span class="vig">${vig}</span><div><h2>${esc(nom)}</h2><span class="tiret"></span>${n === null ? '' : etoiles(n)}<div class="niv">${niv}${chip}</div></div></div>
    <div class="mesures">${mesures.map(([ic, v, l], k) => `<div>${i(ic, 'c' + k)}<strong class="nb">${v}</strong><span>${l}</span></div>`).join('')}</div></section>`;
  const ligne = (ic, c, nom, avant, apres, niv, max, b) => `<div class="ligne">${i(ic, 'c' + c)}<div class="txt"><strong>${esc(nom)}</strong><span class="nb">${avant}${apres === null ? '' : ` → <em>${apres}</em>`}</span>${jauge(niv / max)}<span class="nb">Niv. ${niv} / ${max}</span></div>${b}</div>`;
  const sature = (s, k) => s.missRate(k) > 0.1 ? '<span class="chip">Saturé</span>' : '';

  const pages = {
    atelier(j, k) {
      const s = j.s, spec = s.site.facilities[k], f = s.state.facilities[k], n = f.level, max = spec.levels.length, now = s.now(k);
      if (!n) return { titre: 'Atelier', html: hero(vignette(spec.id), spec.label, f.finishAt ? 'Travaux en cours' : 'À construire', 0, mesurer(s, k, s.preview(k, 1, 1, 1), 0)) + (f.finishAt ? '' : `<div class="ligne dore">${i('niveau', 'c0')}<div class="txt"><strong>${esc(spec.label)}</strong></div>${bouton(s, s.quote('level', k), 'Construire')}</div>`) };
      const up = n < max ? s.preview(k, n + 1, f.speed, f.fare) : null, v = f.speed < 5 ? s.preview(k, n, f.speed + 1, f.fare) : null, t = f.fare < 5 ? s.preview(k, n, f.speed, f.fare + 1) : null;
      return { titre: 'Atelier', html: hero(vignette(spec.id), spec.label, `Niveau ${n}`, n, mesurer(s, k, now, s.waiting(k)), f.finishAt ? '<span class="chip bleu">Travaux</span>' : sature(s, k)) +
        ligne('niveau', 0, 'Agrandir', `${now.slots} ${now.slots > 1 ? 'places' : 'place'}`, up && up.slots, n, max, bouton(s, s.quote('level', k), 'Agrandir')) +
        ligne('vitesse', 1, spec.speedLabel, `${dec(now.perMinute)} / min`, v && dec(v.perMinute), f.speed, 5, bouton(s, s.quote('speed', k), 'Améliorer')) +
        ligne('tarif', 2, spec.fareLabel, nb(s.income(now.fare)), t && nb(s.income(t.fare)), f.fare, 5, bouton(s, s.quote('fare', k), 'Améliorer')) +
        `<button class="large" data-act="suivre:${k}">${i('oeil')}Suivre une cuvette</button>` };
    },
    quai(j) {
      const s = j.s, n = s.state.parking, max = s.site.parking.levels.length, d = s.dock(), up = n < max ? s.dock(n + 1) : null;
      return { titre: 'Quai', html: hero(vignette('quai'), s.site.parking.label, `Niveau ${n}`, Math.ceil(n / 2), [['camion', d.bays, d.bays > 1 ? 'Portes' : 'Porte'], ['places', d.load, 'Par camion'], ['cadence', dec(s.demand()), 'Par min'], ['file', s.stock.length, 'En stock']], s.state.parkingAt ? '<span class="chip bleu">Travaux</span>' : '') +
        ligne('camion', 0, 'Agrandir le quai', `${dec(s.demand(n))} / min`, up && dec(Math.max(s.demand(n), s.demand(n + 1))), n, max, bouton(s, s.quote('parking'), 'Agrandir')) +
        `<button class="ligne" data-page="atelier:${s.gate}"><span class="vig">${vignette('expedition')}</span><div class="txt"><strong>${esc(s.site.facilities[s.gate].label)}</strong><span>Niveau ${s.state.facilities[s.gate].level}</span></div></button>` };
    },
    usine(j) {
      const s = j.s, st = s.state, z = st.zones, rang = [];
      const cle = (q, l) => rang.push([q, l]);
      let h = hero(vignette('royal'), st.name, st.season ? `Saison ${st.season + 1}` : esc(s.site.zones[z - 1].label), null, [['piece', nb(s.incomePerMinute), 'Pièces / min'], ['camion', dec(s.salesPerMinute(s.gate)), 'Livrées / min'], ['halls', `${s.openCount}/${s.site.facilities.length}`, 'Ateliers'], ['etoile', dec(s.stars), 'Note']]);
      if (z < s.site.zones.length) { const q = s.quote('zone', z); cle(q); h += `<div class="ligne${q.available ? ' dore' : ''}">${i('halls', 'c3')}<div class="txt"><strong>${esc(s.site.zones[z].label)}</strong><span>${s.site.facilities.filter(f => f.zone === z).length} ateliers</span></div>${bouton(s, q, 'Construire')}</div>`; }
      if (s.canStartSeason) h += '<button class="large or" data-page="saison">Nouvelle saison</button>';
      const q = s.quote('parking');
      h += `<div class="ligne"><button class="ouvrir" data-page="quai"><span class="vig">${vignette('quai')}</span><span class="txt"><strong>${esc(s.site.parking.label)}</strong><span>Niveau ${st.parking}</span></span></button>${bouton(s, q, 'Agrandir')}</div>`;
      s.site.zones.slice(0, z).forEach((zone, n) => {
        h += `<div class="titre">${esc(zone.label)}</div>`;
        s.site.facilities.forEach((f, k) => { if (f.zone === n) { const a = st.facilities[k]; h += `<div class="ligne${a.level ? '' : ' dore'}"><button class="ouvrir" data-page="atelier:${k}"><span class="vig">${vignette(f.id)}</span><span class="txt"><strong>${esc(f.label)}</strong><span>${a.level ? `Niveau ${a.level} · ${nb(s.income(s.fare(k, a.level, a.fare)))} pièces` : 'À construire'} </span>${a.level ? sature(s, k) : ''}</span></button>${bouton(s, s.quote('level', k), a.level ? 'Agrandir' : 'Construire')}</div>`; } });
      });
      return { titre: 'Usine', html: h };
    },
    carnet(j) {
      const s = j.s, st = s.state, g = s.site.goals[st.goal], w = st.wallet;
      let h = g ? `<section class="hero"><div class="qui"><span class="vig">${I.carnet}</span><div style="flex:1"><h2>${esc(g.label)}</h2><span class="tiret"></span>${jauge(s.goalProgress(g) / g.count)}<div class="niv nb">${avance(s, g)}</div></div></div><div class="gros" style="display:flex;justify-content:center;gap:6px;align-items:center;font-weight:800;font-size:1.3em;margin-top:8px">${i('piece')}${nb(g.reward)}</div></section>` : `<section class="hero"><h2>Tous les objectifs sont atteints</h2></section>`;
      s.site.goals.slice(st.goal + 1, st.goal + 3).forEach(o => { h += `<div class="ligne">${i('horloge', 'c3')}<div class="txt"><strong>${esc(o.label)}</strong></div><span class="nb" style="display:flex;gap:4px;font-weight:800">${nb(o.reward)}${i('piece')}</span></div>`; });
      h += `<div class="ligne">${i('cadeau')}<div class="txt"><strong>Cadeau du jour</strong><span>${w.dailyClaim === w.day && w.day ? 'Reçu' : jauge(w.activeToday / TF.WALLET.PlaySeconds)}</span></div>${wallet.giftReady(w) ? `<button class="acheter" data-act="cadeau">Recevoir<span class="prix">5 ${i('joyau')}</span></button>` : `<span class="acheter attente">${w.dailyClaim === w.day && w.day ? 'Demain' : duree(TF.WALLET.PlaySeconds - w.activeToday)}</span>`}</div>`;
      h += `<div class="titre">Registre</div><div class="ligne">${i('camion', 'c0')}<div class="txt"><strong>Cuvettes livrées</strong></div><strong class="nb">${nb(st.served)}</strong></div><div class="ligne">${i('piece')}<div class="txt"><strong>Pièces gagnées</strong></div><strong class="nb">${nb(st.earned)}</strong></div><div class="ligne">${i('etoile', 'c2')}<div class="txt"><strong>Note des clients</strong></div><strong class="nb">${dec(s.stars)} / 5</strong></div>`;
      if (s.canStartSeason) h += '<button class="large or" data-page="saison">Nouvelle saison</button>';
      return { titre: 'Carnet', html: h };
    },
    saison(j) {
      const s = j.s, d = s.site.season;
      return { titre: 'Saison', html: `<section class="bloc" style="border-radius:0 15px 15px 15px"><h2>Saison ${s.state.season + 2}</h2><div class="gros">Recettes +${(s.state.season + 1) * d.incomePercent} %</div>${s.state.season ? `<p>Bonus total, contre +${s.state.season * d.incomePercent} % aujourd’hui.</p>` : ''}<p>Repart de zéro : pièces, ateliers, halls, quai, objectifs.</p><p>Gardé : joyaux, nom, Gains ×2 en cours.</p><p>Hall Confort et Aile Royale coûtent un peu plus cher.</p></section><div class="rang"><button class="large" data-act="fermer">Plus tard</button><button class="large or" data-act="saison">Commencer</button></div>` };
    },
    gains(j) {
      const s = j.s, w = s.state.wallet, q = j.devis, taux = s.standardMinute;
      let h = `<section class="bloc" style="border-radius:0 15px 15px 15px"><h2>Gains ×2</h2><div class="gros">${i('x2')}${s.boostLeft ? duree(s.boostLeft / HZ) : '30 min'}</div>${s.boostLeft ? jauge(s.boostLeft / TF.BOOST) : `<button class="acheter${s.canBoost(q) ? '' : ' pauvre'}" style="width:100%" data-act="boost">Activer<span class="prix nb">${s.unlimited ? 'Gratuit' : nb(q.price) + i('piece')}</span></button>`}</section><div class="titre">Comptoir</div>`;
      TF.exchanges.forEach((e, k) => { h += `<div class="ligne">${i('piece')}<div class="txt"><strong class="nb">${nb(e.minutes * taux)} pièces</strong><span>${e.minutes} min de recette</span></div><button class="acheter violet${w.gems < e.gems ? ' pauvre' : ''}" data-act="echange:${k}">Échanger<span class="prix nb">${e.gems}${i('joyau')}</span></button></div>`; });
      if (s.unlimited && !s.showcase) TF.packs.forEach(p => { h += `<div class="ligne">${i('joyau')}<div class="txt"><strong class="nb">${p.gems} joyaux</strong><span class="chip bleu">Essai</span></div><button class="acheter bleu" data-act="pack:${p.gems}">Ajouter</button></div>`; });
      return { titre: 'Gains', html: h };
    },
    retour(j) {
      const w = j.s.state.wallet, p = wallet.triplePrice(w);
      return { titre: 'Retour', html: `<section class="bloc" style="border-radius:0 15px 15px 15px"><h2>L’usine a tourné ${duree(w.absenceSeconds)}</h2><div class="gros nb">${i('piece')}+${nb(w.baseCash)}</div></section><button class="acheter bleu" data-act="video">Vidéo démo ×2<span class="prix nb">${nb(w.baseCash * 2)}${i('piece')}</span></button><button class="acheter violet${w.gems < p ? ' pauvre' : ''}" data-act="tripler">Tripler ×3<span class="prix nb">${p}${i('joyau')}</span></button><button class="large" data-act="garder">Garder mes gains</button>` };
    },
    video(j) { return { titre: 'Vidéo démo', html: `<section class="bloc" style="border-radius:0 15px 15px 15px"><h2>Vidéo démo</h2><div class="gros nb">${Math.ceil(j.video)} s</div>${jauge(1 - j.video / 5)}</section><button class="large" data-act="couper">Annuler</button>` }; },
    reglages(j) {
      const p = j.prefs, s = j.s, on = (k, l, ic) => `<div class="ligne">${i(ic, 'c0')}<div class="txt"><strong>${l}</strong></div><button class="choix" role="switch" aria-checked="${!!p[k]}" aria-label="${l}" data-act="pref:${k}"></button></div>`, vol = (k, l) => `<div class="ligne">${i(k, 'c1')}<div class="txt"><strong>${l}</strong></div><div class="pas"><button aria-label="Baisser : ${l}" data-act="vol:${k}:-10">${I.moins}</button><span class="nb">${p[k]} %</span><button aria-label="Monter : ${l}" data-act="vol:${k}:10">${I.plus}</button></div></div>`;
      if (j.confirme) return { titre: 'Réglages', html: `<section class="bloc" style="border-radius:0 15px 15px 15px"><h2>Réinitialiser l’usine ?</h2><p>Perdu : pièces, ateliers, halls, quai, objectifs${s.state.season ? ` et bonus de saison (+${s.state.season * s.site.season.incomePercent} %)` : ''}.</p><p>Gardé : joyaux, nom, Gains ×2 en cours.</p></section><div class="rang"><button class="large" data-act="annuler">Annuler</button><button class="large rouge" data-act="reset">Réinitialiser</button></div>` };
      return { titre: 'Réglages', html: `<section class="bloc" style="border-radius:0 15px 15px 15px"><input id="nom" maxlength="22" aria-label="Nom de l’usine" value="${esc(s.state.name)}"></section>` + vol('musique', 'Musique') + vol('effets', 'Effets') + on('calme', 'Mouvements réduits', 'calme') + on('grand', 'Texte agrandi', 'texte') + on('particules', 'Particules', 'etoile') + on('illimite', 'Argent illimité', 'piece') + on('offres', 'Offres sur la carte', 'carte') +
        `<button class="large or" data-act="max">${s.showcase ? 'Revenir à ma partie' : 'Tout au maximum'}</button><button class="large clair" data-act="sauver">Sauvegarder</button><button class="large" data-act="aide">Revoir l’aide</button><button class="large rouge" data-act="demander">Réinitialiser</button>` };
    },
  };
  const mesurer = (s, k, p, file) => [k === s.source ? ['file', nb(s.state.facilities[k].served), 'Moulées'] : ['file', `${file}/${p.queue}`, k === s.gate ? 'Stock' : 'File'], ['places', p.slots, k === s.gate ? 'Porteurs' : 'Places'], ['cadence', dec(p.perMinute), 'Par min'], ['tarif', nb(s.income(p.fare)), 'Tarif']];
  const avance = (s, g) => g.kind === 'stars' ? `${dec(s.stars)} / ${g.count / 10}` : `${nb(Math.min(g.count, s.goalProgress(g)))} / ${nb(g.count)}`;
  Object.assign(TF, { pages, nb, dec, esc, jauge, avance, ic: i });
})(globalThis.TF = globalThis.TF || {});
