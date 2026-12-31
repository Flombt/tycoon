// Les pages de la feuille : bâtiment, parc, usine, carnet, réglages, aide. Équivalent de ParkHud.Pages.cs.
// Une page est une fonction pure : (jeu, vue) → HTML. Les actions passent par data-do.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const { icon, money, decimal, duration, escape } = U, PARC = U.Layout.PARC;
  const Pages = U.Pages = {};

  Pages.stars = (n, max) => `<span class="stars${max > 6 ? ' many' : ''}" aria-label="Niveau ${n} sur ${max}">${Array.from({ length: max }, (_, k) => icon('star', k < n ? 'on' : '')).join('')}</span>`;
  const portrait = (name, color) => `<span class="portrait" style="--c:${color}">${icon(name)}</span>`;
  const stat = (glyph, label, value, tint) => `<div class="stat" style="--tint:${tint}">${icon(glyph)}<b>${value}</b><small>${label}</small></div>`;
  const price = q => q.max ? 'Maximum' : `${icon('coin')}<b>${money(q.cost)}</b>`;
  const change = (a, b) => b === null ? `<b>${a}</b>` : `<b>${a}</b>${icon('chevron')}<b class="up">${b}</b>`;

  // Le seul bouton vert de la page. Grisé, il dit pourquoi.
  Pages.buyButton = (g, q, verb) => {
    if (q.max) return `<button class="buy max" disabled>${icon('check')}Niveau maximum</button>`;
    const poor = q.reason === 'Solde insuffisant';
    if (!q.available && !poor) return `<button class="buy" disabled>${escape(q.reason)}</button>`;
    return `<button class="buy" data-do="buy" data-kind="${q.kind}" data-index="${q.index}" data-level="${q.level}" data-cost="${q.cost}" ${poor ? 'aria-disabled="true"' : ''}><span>${verb}</span>${price(q)}</button>`;
  };

  const row = (key, glyph, name, q, count, max, values, picked) => `
    <button class="row ${picked ? 'picked' : ''} ${q.max ? 'full' : ''}" data-do="pick" data-key="${key}" aria-pressed="${picked}">
      <span class="glyph">${icon(glyph)}</span>
      <span class="what"><strong>${name}</strong><span class="gauge" style="--n:${max}"><i style="width:${count / max * 100}%"></i></span></span>
      <span class="values">${values}</span>
      <span class="cost ${q.available || q.max ? '' : 'no'}">${q.max ? icon('check') : price(q)}</span>
    </button>`;

  const Adds = { chassis: 'Un châssis roulant', moteurs: 'Un moteur', carrosserie: 'Une carrosserie', peinture: 'La couleur', habitacle: 'Les sièges', vitrages: 'Le toit et les vitres', electronique: 'Les phares', controle: 'Le certificat qualité', soufflerie: "L'aileron", circuit: 'Les bandes de course' };

  Pages.facility = (g, view) => {
    const i = view.index, f = g.site.facilities[i], s = g.state.facilities[i], now = g.now(i), level = g.quote('level', i);
    if (!s.level) {
      const next = g.preview(i, 1, 1, 1);
      return { title: f.label, icon: f.id, html: `
        <div class="hero" style="--c:${f.color}">${portrait(f.id, f.color)}<div><h2>${f.label}</h2><p>${Adds[f.id]} sur chaque voiture</p></div></div>
        <div class="stats">${stat('post', 'Postes', next.slots, '#d7f8e9')}${stat('clock', 'Par min', decimal(next.perMinute), '#ffebcf')}${stat('coin', 'Valeur', '+' + money(next.fare), '#eae5ff')}</div>
        ${g.building(i) ? Pages.progress(g, i) : ''}`, foot: Pages.buyButton(g, level, 'Construire') };
    }
    const speed = g.quote('speed', i), fare = g.quote('fare', i), pick = view.pick || (view.pick = ['level', 'speed', 'fare'].map(k => ({ k, q: { level, speed, fare }[k] })).filter(x => !x.q.max).sort((a, b) => a.q.cost - b.q.cost).map(x => x.k)[0] || 'level');
    const up = { level: level.max ? null : g.preview(i, s.level + 1, s.speed, s.fare), speed: speed.max ? null : g.preview(i, s.level, s.speed + 1, s.fare), fare: fare.max ? null : g.preview(i, s.level, s.speed, s.fare + 1) };
    const slow = g.bottleneck === i && f.role !== 'showroom' && g.openCount > 3;
    return {
      title: f.label, icon: f.id, html: `
      <div class="hero" style="--c:${f.color}">${portrait(f.id, f.color)}<div><h2>${f.label}</h2><p>${f.stages[s.level - 1]}${slow ? ' <em class="slow">Freine la chaîne</em>' : ''}</p>${Pages.stars(s.level, f.slots.length)}</div></div>
      <div class="stats">${i ? stat('queue', 'File', `${g.waiting(i)}/${g.queueCap(i)}`, '#d9eeff') : stat('cars', 'Produites', money(s.served), '#d9eeff')}${stat('post', 'Postes', `${g.active(i)}/${now.slots}`, '#d7f8e9')}${stat('clock', 'Par min', decimal(now.perMinute), '#ffebcf')}${stat('coin', 'Valeur', '+' + money(now.fare), '#eae5ff')}</div>
      ${g.building(i) ? Pages.progress(g, i) : ''}
      <div class="rows">
      ${row('level', 'machine', 'Machines', level, s.level, f.slots.length, change(decimal(now.perMinute), up.level && decimal(up.level.perMinute)) + '<small>/min</small>', pick === 'level')}
      ${row('speed', 'crew', f.team, speed, s.speed, f.speedCosts.length + 1, change(decimal(now.perMinute), up.speed && decimal(up.speed.perMinute)) + '<small>/min</small>', pick === 'speed')}
      ${row('fare', 'medal', 'Qualité', fare, s.fare, f.fareCosts.length + 1, change('+' + money(now.fare), up.fare && '+' + money(up.fare.fare)), pick === 'fare')}
      </div>`,
      foot: Pages.buyButton(g, { level, speed, fare }[pick], pick === 'level' ? 'Agrandir' : pick === 'speed' ? 'Former' : 'Améliorer')
    };
  };
  Pages.progress = (g, i) => { const s = g.state.facilities[i]; return `<div class="works"><span>${icon('machine')}${g.waitingFor(i) || 'Travaux'}</span><span class="gauge"><i style="width:${Math.floor(g.buildProgress(i) * 100)}%"></i></span>${g.tick < s.finishAt ? `<b>${duration((s.finishAt - g.tick) / 30)}</b>` : ''}</div>`; };

  Pages.parc = (g) => {
    const p = g.site.parking, s = g.state, q = g.quote('parking', 0), next = p.levels[s.parkingLevel];
    return {
      title: p.label, icon: 'parc', html: `
      <div class="hero" style="--c:#4a5663">${portrait('parc', '#4a5663')}<div><h2>${p.label}</h2><p>Les voitures finies attendent ici leur client</p>${Pages.stars(s.parkingLevel, p.levels.length)}</div></div>
      <div class="stats">${stat('cars', 'En stock', `${g.stock}/${g.stallCount}`, '#d9eeff')}${stat('coin', 'Par voiture', money(g.carValue), '#eae5ff')}${stat('queue', 'Clients/min', decimal(g.clientsPerMinute), '#ffebcf')}</div>
      ${s.parkingAt ? `<div class="works"><span>${icon('machine')}Travaux</span><span class="gauge"><i style="width:${Math.floor(g.parkingProgress * 100)}%"></i></span><b>${duration((s.parkingAt - g.tick) / 30)}</b></div>` : ''}
      <div class="rows">${row('parking', 'parc', 'Places', q, s.parkingLevel, p.levels.length, change(g.stallCount, next ? next.stalls : null), true)}</div>`,
      foot: Pages.buyButton(g, q, 'Agrandir')
    };
  };

  // La liste de l'usine : seulement ce qui est à nous, et la prochaine étape.
  Pages.usine = (g) => {
    const s = g.state, slow = g.bottleneck, line = i => {
      const f = g.site.facilities[i], st = s.facilities[i], q = g.quote('level', i), now = g.now(i);
      const can = ['level', 'speed', 'fare'].some(k => g.quote(k, i).available);
      if (!st.level && !g.building(i) && i > 0 && !s.facilities[i - 1].level && f.role !== 'showroom') return '';
      return `<button class="item" data-do="open" data-index="${i}" data-key="f${i}">${portrait(f.id, st.level ? f.color : '#9fb0c4')}<span class="what"><strong>${f.label}</strong>${st.level ? Pages.stars(st.level, f.slots.length) : `<small>${Adds[f.id]}</small>`}</span>
        <span class="end">${g.building(i) ? `<span class="tag">${icon('machine')}${g.waitingFor(i) || duration((st.finishAt - g.tick) / 30)}</span>` : st.level ? `<span class="rate">${decimal(now.perMinute)}<small>/min</small></span>${slow === i && g.openCount > 3 ? '<em class="slow">Le plus lent</em>' : ''}` : `<span class="cost ${q.available ? '' : 'no'}">${price(q)}</span>`}</span>${can ? '<i class="dot"></i>' : ''}</button>`;
    };
    const zones = g.site.zones.slice(0, s.zones).map((z, k) => {
      const rows = g.site.facilities.map((f, i) => f.zone === k ? line(i) : '').join('');
      return `<h3>${z.label}</h3><div class="list">${rows}${k === 0 ? `<button class="item" data-do="open" data-index="${PARC}" data-key="parc">${portrait('parc', '#4a5663')}<span class="what"><strong>Parc de livraison</strong>${Pages.stars(s.parkingLevel, g.site.parking.levels.length)}</span><span class="end"><span class="rate">${g.stock}/${g.stallCount}</span></span>${g.quote('parking', 0).available ? '<i class="dot"></i>' : ''}</button>` : ''}</div>`;
    });
    const z = g.site.zones[s.zones], q = z && g.quote('zone', s.zones);
    const land = z ? `<div class="land">${portrait('land', '#5dba5a')}<span class="what"><strong>${z.label}</strong><small>${q.available || q.reason === 'Solde insuffisant' ? 'Nouveau terrain' : escape(q.reason)}</small></span>${q.available || q.reason === 'Solde insuffisant' ? Pages.buyButton(g, q, 'Acheter') : `<span class="cost no">${price(q)}</span>`}</div>` : '';
    return { title: 'Usine', icon: 'factory', html: land + zones.reverse().join('') };
  };

  Pages.carnet = (g) => {
    const s = g.state, goal = g.site.goals[s.goal], done = g.site.goals.slice(0, s.goal), n = goal ? Math.min(goal.count, g.goalProgress(goal)) : 0;
    const show = v => goal.kind === 'stars' ? decimal(v / 10) : money(v);
    return {
      title: 'Carnet', icon: 'book', html: `
      ${goal ? `<div class="goal"><span class="num">${s.goal + 1}</span><div><strong>${goal.label}</strong><span class="gauge big"><i style="width:${n / goal.count * 100}%"></i><b>${show(n)} / ${show(goal.count)}</b></span></div><span class="cost">${icon('coin')}<b>${money(goal.reward)}</b></span></div>` : `<div class="goal"><span class="num">${icon('trophy')}</span><div><strong>Tous les objectifs sont atteints</strong></div></div>`}
      <div class="stats two">${stat('cars', 'Vendues', money(s.served), '#d9eeff')}${stat('coin', 'Par minute', money(g.incomePerMinute), '#eae5ff')}${stat('star', 'Réputation', decimal(s.rating * 5), '#ffebcf')}${stat('queue', 'Clients perdus', money(s.lost), '#ffe0dc')}</div>
      <div class="season"><span class="portrait" style="--c:#8e4ec6">${icon('trophy')}</span><div><strong>Millésime ${s.season + 1}</strong><small>${g.canStartSeason ? `Repartir à neuf, avec +${(s.season + 1) * g.site.season.incomePercent}\u202f% de revenus au total` : 'Prochain millésime : tous les bâtiments au niveau 3'}</small></div>${g.canStartSeason && !g.showcase ? '<button class="plain gold" data-do="season">Lancer</button>' : `<b class="count">${s.facilities.filter(f => f.level >= 3).length}/${g.n}</b>`}</div>
      ${done.length ? `<h3>Objectifs atteints</h3><ul class="done">${done.map(d => `<li>${icon('check')}${d.label}</li>`).reverse().join('')}</ul>` : ''}`
    };
  };

  const toggle = (key, name, on, note = '') => `<button class="setting" role="switch" aria-checked="${on}" data-do="toggle" data-key="${key}"><span><strong>${name}</strong>${note ? `<small>${note}</small>` : ''}</span><i class="switch"></i></button>`;
  const slider = (key, name, v) => `<label class="setting"><strong>${name}</strong><input type="range" min="0" max="100" step="5" value="${Math.round(v * 100)}" data-slide="${key}"><output>${Math.round(v * 100)}\u202f%</output></label>`;
  // Ordre du dépôt.
  Pages.reglages = (g, view, game) => {
    const o = game.settings;
    return {
      title: 'Réglages', icon: 'gear', html: `<div class="settings">
      <button class="setting" data-do="rename"><span><strong>Nom de l'usine</strong></span><b class="value">${escape(g.state.name || g.site.title)}</b></button>
      ${slider('music', 'Musique', o.music)}${slider('effects', 'Effets', o.effects)}
      ${toggle('reduced', 'Mouvements réduits', o.reduced)}${toggle('large', 'Texte agrandi', o.large)}${toggle('particles', 'Particules', o.particles)}
      ${toggle('unlimited', 'Argent illimité', o.unlimited, 'Partie d’essai séparée')}
      ${toggle('offers', 'Offres sur la carte', !g.state.wallet.quiet)}
      ${toggle('showcase', 'Tout au maximum', g.showcase, 'Vitrine, jamais enregistrée')}
      <button class="setting" data-do="save"><span><strong>Enregistrer</strong><small>${game.saveNote()}</small></span><b class="value">${icon('check')}</b></button>
      <button class="setting" data-do="page" data-page="aide"><span><strong>Aide</strong></span><b class="value">${icon('chevron')}</b></button>
      <button class="setting danger" data-do="reset"><span><strong>Recommencer l'usine</strong></span></button></div>`
    };
  };
  Pages.aide = () => ({
    title: 'Aide', icon: 'help', html: `<div class="help">
    <p>${icon('chassis')}<span>Chaque voiture passe par toutes les stations ouvertes. Une station de plus, c'est une pièce de plus et une voiture plus chère.</span></p>
    <p>${icon('clock')}<span>La station la plus lente fixe le rythme. La liste <strong>Usine</strong> la signale.</span></p>
    <p>${icon('parc')}<span>Les voitures finies attendent au parc. Un parc plein arrête la chaîne ; un parc vide fait patienter les clients.</span></p>
    <p>${icon('star')}<span>Un client servi augmente la réputation. Un client qui repart déçu la baisse, et il en vient moins.</span></p>
    <p>${icon('clock')}<span>En votre absence, l'usine rapporte 20\u202f% de son revenu, pendant deux heures au plus.</span></p>
    <p>${icon('target')}<span>Glisser pour se déplacer, pincer ou faire tourner la molette pour zoomer, toucher un bâtiment pour l'ouvrir.</span></p></div>`
  });
})(Usine);
