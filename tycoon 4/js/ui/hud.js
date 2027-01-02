// Interface : portefeuille, barre de mot, panneau à onglets, fenêtres. Règles d'écran du dépôt :
// peu de texte, prix sous le verbe, jamais la différence avec le solde, aucun achat en faisant défiler.
(function (T) {
  'use strict';
  const $ = s => document.querySelector(s), el = (tag, cls, html) => { const e = document.createElement(tag); if (cls) e.className = cls; if (html !== undefined) e.innerHTML = html; return e; };
  const svg = (body, box = 24) => `<svg viewBox="0 0 ${box} ${box}" aria-hidden="true">${body}</svg>`;
  const I = T.ICONS = {
    coin: svg('<circle cx="12" cy="13" r="10" fill="#c67d0d"/><circle cx="12" cy="11.6" r="10" fill="#ffce3a"/><circle cx="12" cy="11.6" r="7" fill="#f3ab1c"/><rect x="8.4" y="8" width="7.2" height="7.2" rx="2" fill="#fff0a8"/>'),
    gem: svg('<path d="M12 22 2 9.5 6.5 3h11L22 9.5z" fill="#1fb9cf" stroke="#0d5b78" stroke-width="1.6" stroke-linejoin="round"/><path d="m7 4.5-3 4.6h6z" fill="#a9f3f7"/><path d="M8.5 9.5h7L12 19z" fill="#5fe0ea"/>'),
    plate: svg('<rect x="2" y="6" width="20" height="13" rx="3" fill="#b97a12"/><rect x="2" y="4" width="20" height="13" rx="3" fill="#ffd257"/><path d="M5 8h3v3H5zm5 0h3v3h-3zm5 0h4v3h-4zM5 12.5h14v2H5z" fill="#c98b1c"/>'),
    usine: svg('<path d="M3 21V10l5 3v-3l5 3V4h4l1 9h3v8z" fill="currentColor"/>'),
    kits: svg('<rect x="3" y="4" width="8" height="8" rx="2.2" fill="currentColor"/><rect x="13" y="4" width="8" height="8" rx="2.2" fill="currentColor" opacity=".6"/><rect x="3" y="14" width="18" height="6.5" rx="2.2" fill="currentColor"/>'),
    buts: svg('<path d="M6 3h12v2h3v3a4 4 0 0 1-4 4 5 5 0 0 1-4 3v2h3v4H8v-4h3v-2a5 5 0 0 1-4-3 4 4 0 0 1-4-4V5h3z" fill="currentColor"/>'),
    gen: svg('<path d="M12 3a9 9 0 0 1 8.5 6H22l-3.5 4.5L15 9h2.3A6 6 0 0 0 6.6 9.3L4 8a9 9 0 0 1 8-5zm0 18a9 9 0 0 1-8.5-6H2l3.500-4.500L9 15H6.700a6 6 0 0 0 10.700-.3L20 16a9 9 0 0 1-8 5z" fill="currentColor"/>'),
    regl: svg('<path d="M4 6h9M17 6h3M4 12h3M11 12h9M4 18h9M17 18h3" stroke="currentColor" stroke-width="2.6" stroke-linecap="round"/><circle cx="15" cy="6" r="2.4" fill="currentColor"/><circle cx="9" cy="12" r="2.4" fill="currentColor"/><circle cx="15" cy="18" r="2.4" fill="currentColor"/>'),
    croix: svg('<path d="m6 6 12 12M18 6 6 18" stroke="currentColor" stroke-width="3" stroke-linecap="round"/>'),
    cible: svg('<circle cx="12" cy="12" r="6" fill="none" stroke="currentColor" stroke-width="2.4"/><path d="M12 2v5M12 17v5M2 12h5M17 12h5" stroke="currentColor" stroke-width="2.4" stroke-linecap="round"/>'),
    lock: svg('<path d="M7 10V8a5 5 0 0 1 10 0v2h1.500v11h-13V10zm2.600 0h4.800V8a2.400 2.400 0 0 0-4.800 0z" fill="currentColor"/>')
  };
  // Pictogrammes des machines, dessinés sur une touche
  const P = {
    moule: '<path d="M4 9h16v3H4zM7 12h10l-2 4H9zM10 17h4v4h-4zM8 3h8l1 5H7z"/>', circuit: '<path d="M7 7h10v10H7zM9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4" stroke="currentColor" stroke-width="2.200" fill="none"/><path d="M10 10h4v4h-4z"/>',
    mousse: '<rect x="3" y="4" width="18" height="4.500" rx="2.200"/><rect x="3" y="10" width="18" height="4.500" rx="2.200" opacity=".65"/><rect x="3" y="16" width="18" height="4.500" rx="2.200"/>', switch: '<path d="M10 3h4v3h3v4H7V6h3z"/><path d="M5 11h14v7H5zM7.500 18h2v3h-2zM14.500 18h2v3h-2z"/>',
    keycap: '<path d="M7 4h10l4 15a1.500 1.500 0 0 1-1.500 1.500h-15A1.500 1.500 0 0 1 3 19z"/><path d="M8.800 6.500h6.400l1.300 8h-9z" fill="#26343b" opacity=".4"/>', rgb: '<path d="M4 20v-7a8 8 0 0 1 16 0v7h-3v-7a5 5 0 0 0-10 0v7z"/><circle cx="12" cy="17" r="2.500"/>',
    test: '<path d="m4 13 5 5L20 6" stroke="currentColor" stroke-width="4" fill="none" stroke-linecap="round" stroke-linejoin="round"/>', colis: '<path d="M3 9h18v12H3zM2 5h20v3.500H2z"/><path d="M10 5h4v16h-4z" fill="#26343b" opacity=".45"/>',
    cadence: '<path d="M13 2 4 14h7l-1 8 9-12h-7z"/>', model: '<path d="M2 6h20v12H2z"/><path d="M4.500 8.500h2.500V11H4.500zM8.500 8.500H11V11H8.500zM12.500 8.500H15V11h-2.500zM16.500 8.500h3V11h-3zM4.500 13h15v2.500h-15z" fill="#26343b" opacity=".6"/>', halls: '<path d="M2 21V9l5-4 5 4v12zM13 21V9.500L17.500 6 22 9.500V21z"/><path d="M5 14h4v7H5zM15.500 14h4v7h-4z" fill="#26343b" opacity=".5"/>'
  };
  const cap = (id, color) => `<span class="cap" style="--c:${color}">${svg('<g fill="currentColor">' + P[id] + '</g>')}</span>`;
  const TINTS = ['#ef6a3a', '#35a36c', '#e87aa0', '#4f86dc', '#e2a51c', '#8a5be0', '#2fb0aa', '#d9704e'];

  T.Hud = class {
    constructor(game) {
      this.game = game; this.tab = 'usine'; this.count = 1; this.open = false; this.streak = 0;
      this.coins = $('#coins b'); this.rate = $('#coins small'); this.gems = $('#gems b'); this.shown = 0;
      $('#coins .ico').innerHTML = I.coin; $('#gems .ico').innerHTML = I.gem; $('#center').innerHTML = I.cible;
      $('#tabs').innerHTML = [['usine', 'Usine'], ['kits', 'Kits'], ['buts', 'Objectifs'], ['gen', 'Génération'], ['regl', 'Réglages']].map(([id, n]) => `<button data-tab="${id}" aria-label="${n}">${I[id]}<span>${n}</span><i></i></button>`).join('');
      $('#tabs').addEventListener('click', e => { const b = e.target.closest('button'); if (!b) return; const same = this.open && this.tab === b.dataset.tab; game.click(); same && !game.wide ? this.close() : this.show(b.dataset.tab); b.blur(); });
      $('#sheet-close').innerHTML = I.croix; $('#sheet-close').onclick = () => { game.click(); this.close(); };
      $('#gems').onclick = e => { game.click(); this.show('kits'); e.currentTarget.blur(); };
      $('#center').onclick = e => { game.click(); game.world.auto = true; e.currentTarget.blur(); };
      $('#frenzy').addEventListener('pointerdown', e => { e.preventDefault(); game.frenzy(); });
      this.build();
    }
    show(tab) { this.tab = tab; this.open = true; document.body.classList.add('sheet-open'); this.build(); }
    close() { this.open = false; document.body.classList.remove('sheet-open'); }
    get visible() { return this.open || this.game.wide; }

    build() {
      if (this.release) this.release(); this.release = null;
      const body = $('#sheet-body'); body.innerHTML = ''; body.scrollTop = 0; this.rows = []; body.dataset.tab = this.tab;
      document.querySelectorAll('#tabs button').forEach(b => b.classList.toggle('on', b.dataset.tab === this.tab));
      this['build_' + this.tab](body); this.refresh();
    }

    // ---- achat : appui bref, ou maintien qui s'accélère. Un glissement annule. ----
    buyer(button, quote) {
      const game = this.game; let timer = 0, start = null, bought = false;   // la fiche refaite sous le doigt (machine installée) coupe le maintien : voir build()
      const go = () => { const ok = game.buy(quote()); if (ok) { bought = true; this.streak++; button.classList.remove('hit'); void button.offsetWidth; button.classList.add('hit'); } return ok; };
      const stop = () => { clearTimeout(timer); timer = 0; start = null; button.classList.remove('down'); clearTimeout(this.streakEnd); this.streakEnd = setTimeout(() => { this.streak = 0; }, 900); };
      button.addEventListener('pointerdown', e => {
        if (e.button) return;
        start = [e.clientX, e.clientY]; bought = false; this.release = stop; button.classList.add('down');
        let wait = 170; const loop = () => { if (!start || !go() || !start) return; wait = Math.max(45, wait * 0.9); timer = setTimeout(loop, wait); };
        timer = setTimeout(loop, 380);
      });
      button.addEventListener('pointermove', e => { if (start && Math.hypot(e.clientX - start[0], e.clientY - start[1]) > 9) stop(); });
      button.addEventListener('pointerup', () => { if (start && !bought) { if (!go()) game.refuse(button); } stop(); button.blur(); });
      for (const n of ['pointercancel', 'pointerleave']) button.addEventListener(n, stop);
      button.addEventListener('click', e => { if (e.detail === 0 && !go()) game.refuse(button); });          // clavier et lecteurs d'écran
      button.addEventListener('contextmenu', e => e.preventDefault());
    }
    // jamais une jauge pleine avant l'ouverture réelle
    part(v, n) { return (v >= n ? 100 : Math.min(99, v / n * 100)) + '%'; }
    row(parent, id, color, name, quote, paint, cls = '') {
      const r = el('div', 'row ' + cls, `${cap(id, color)}<div class="mid"><div class="name"><b>${name}</b><em></em></div><div class="bar"><i></i></div><div class="fact"></div></div>`), b = el('button', 'buy', '<span></span><strong></strong>');
      r.append(b); parent.append(r); this.buyer(b, quote);
      this.rows.push(() => { const q = quote(); b.classList.toggle('off', !q.available); b.classList.toggle('max', q.cost < 0); paint(q, { level: r.querySelector('em'), bar: r.querySelector('.bar i'), fact: r.querySelector('.fact'), name: r.querySelector('b'), verb: t => { b.firstChild.textContent = t; b.lastChild.innerHTML = q.cost < 0 ? '' : this.game.session.unlimited ? 'Offert' : I.coin + T.coins(q.cost); } }); });
      return r;
    }

    build_usine(body) {
      const game = this.game, s = () => game.session, head = el('div', 'head', '<h2>Usine</h2>'), seg = el('div', 'seg');
      for (const [n, t] of [[1, '×1'], [10, '×10'], [0, 'Max']]) { const b = el('button', this.count === n ? 'on' : '', t); b.onclick = () => { this.count = n; game.click(); seg.querySelectorAll('button').forEach(x => x.classList.toggle('on', x === b)); this.refresh(); b.blur(); }; seg.append(b); }
      head.append(seg); body.append(head);
      const n = s().opened; this.builtFor = n;
      if (n < T.STATIONS.length) this.row(body, T.STATIONS[n].id, TINTS[n], T.STATIONS[n].name, () => s().quote('station', n), (q, u) => { u.verb('Installer'); u.level.textContent = 'Nouveau'; u.fact.textContent = '+' + T.coins(T.STATIONS[n].value * s().multiplier) + ' par clavier'; }, 'fresh');
      this.row(body, 'model', '#1c8f88', 'Modèle', () => s().quote('model'), (q, u) => { const m = T.MODELS[s().state.model], x = T.MODELS[s().state.model + 1]; u.level.textContent = m.name; u.bar.style.width = s().state.model / (T.MODELS.length - 1) * 100 + '%'; u.fact.textContent = x ? x.name + ' : valeur ×' + T.decimal(x.mult / m.mult, 1) : 'Valeur ×' + m.mult; u.verb(q.cost < 0 ? 'Maximum' : 'Concevoir'); });
      this.row(body, 'cadence', '#e2a51c', 'Cadence', () => s().quote('cadence'), (q, u) => { u.level.textContent = 'Niv. ' + (s().state.cadence + 1); u.bar.style.width = s().state.cadence / T.CADENCE.max * 100 + '%'; const now = 60 / s().period; u.fact.textContent = T.decimal(now) + (q.cost < 0 ? '' : ' → ' + T.decimal(now / T.CADENCE.ratio)) + ' claviers/min'; u.verb(q.cost < 0 ? 'Maximum' : 'Accélérer'); });
      this.row(body, 'halls', '#7a6bd8', 'Halls', () => s().quote('halls'), (q, u) => { const h = s().state.halls; u.level.textContent = h + ' / 3'; u.bar.style.width = h / 3 * 100 + '%'; u.fact.textContent = q.cost < 0 ? 'Trois lignes complètes' : 'Une ligne complète de plus'; u.verb(q.cost < 0 ? 'Maximum' : 'Construire'); });
      for (let i = 0; i < n; i++) this.row(body, T.STATIONS[i].id, TINTS[i], T.STATIONS[i].name, () => s().quote('station', i, this.count), (q, u) => {
        const l = s().state.stations[i], to = T.MILESTONES.find(m => m > l), from = [0, ...T.MILESTONES].filter(m => m <= l).pop();
        u.level.textContent = 'Niv. ' + l; u.bar.style.width = to ? (l - from) / (to - from) * 100 + '%' : '100%';
        u.fact.innerHTML = '+' + T.coins(s().stationValue(i) * s().multiplier) + ' par clavier' + (to ? `<span>×2 au niv. ${to}</span>` : ''); u.verb('Améliorer' + (q.count > 1 ? ' +' + q.count : ''));
      });
    }

    build_kits(body) {
      const game = this.game, st = game.session.state;
      const hero = el('div', 'crate', `<div class="box"><span></span></div><div><h2>Coffret de keycaps</h2><div class="odds">${T.RARITY.map(r => `<span style="--c:${r.color}">${r.name} ${T.decimal(r.odds * 100)} %</span>`).join('')}</div></div>`), b = el('button', 'buy gem', `<span>Ouvrir</span><strong>${I.gem}${T.CRATE.cost}</strong>`);
      b.onclick = () => { b.blur(); game.crate(b); }; hero.append(b); body.append(hero);
      this.rows.push(() => { b.classList.toggle('off', game.session.state.gems < T.CRATE.cost); pity.textContent = 'Légendaire garanti dans ' + (T.CRATE.pity - game.session.state.pity) + ' coffrets au plus'; gift.classList.toggle('off', !game.session.giftReady(game.day())); gift.lastChild.innerHTML = game.session.giftReady(game.day()) ? I.gem + T.GIFT.gems : this.giftText(); });
      const pity = el('p', 'note'); body.append(pity);
      const g = el('div', 'row gift', `${I.gem}<div class="mid"><div class="name"><b>Cadeau du jour</b></div></div>`), gift = el('button', 'buy gem', '<span>Prendre</span><strong></strong>'); gift.onclick = () => { gift.blur(); if (game.session.takeGift(game.day())) { game.afterGems(gift, T.GIFT.gems); } else game.refuse(gift); }; g.append(gift); body.append(g);
      const grid = el('div', 'grid'); body.append(grid);
      for (const k of T.KITS) {
        const n = st.kits[k.id] || 0, r = T.RARITY[k.r], c = el('button', 'kit' + (n ? '' : ' none') + (st.kit === k.id ? ' on' : ''), `<span class="mini" style="--a:${k.c[0]};--b:${k.c[1]};--c:${k.c[2]};--d:${k.c[3]}"><i></i><i></i><i></i><i></i><i></i></span><b>${n ? k.name : '???'}</b><em style="color:${r.color}">${n ? '+' + T.decimal(r.bonus * (1 + 0.25 * (Math.min(n, 9) - 1)) * 100, 1) + ' %' : r.name}${n > 1 ? ' · ×' + n : ''}</em>`);
        c.disabled = !n; c.setAttribute('aria-label', n ? 'Équiper ' + k.name : 'Kit à découvrir');
        c.onclick = () => { game.equip(k.id); grid.querySelectorAll('.kit').forEach(x => x.classList.remove('on')); c.classList.add('on'); c.blur(); }; grid.append(c);
      }
    }
    giftText() { const st = this.game.session.state, left = Math.ceil(T.GIFT.seconds - st.giftClock); return st.giftDay >= this.game.day() ? 'Demain' : Math.floor(left / 60) + ':' + String(left % 60).padStart(2, '0'); }

    build_buts(body) {
      const s = this.game.session; body.append(el('div', 'head', '<h2>Objectifs</h2>'));
      const list = T.GOALS.map((g, k) => ({ g, k })).filter(o => !s.state.goals.includes(o.k)), sorted = [...list.filter(o => s.metric(o.g.metric) >= o.g.n), ...list.filter(o => s.metric(o.g.metric) < o.g.n)].slice(0, 7);
      if (!sorted.length) body.append(el('p', 'note', 'Tous les objectifs sont atteints.'));
      for (const { g, k } of sorted) {
        const r = el('div', 'row goal', `<div class="mid"><div class="name"><b>${g.text}</b><em></em></div><div class="bar"><i></i></div></div>`), b = el('button', 'buy gem', `<span>Prendre</span><strong>${I.gem}${g.gems}</strong>`);
        b.onclick = () => { b.blur(); if (this.game.session.claim(k)) { this.game.afterGems(b, g.gems); this.build(); } else this.game.refuse(b); }; r.append(b); body.append(r);
        this.rows.push(() => { const v = Math.min(g.n, this.game.session.metric(g.metric)); b.classList.toggle('off', v < g.n); r.querySelector('em').textContent = g.n > 1 ? T.coins(v) + ' / ' + T.coins(g.n) : ''; r.querySelector('.bar i').style.width = this.part(v, g.n); });
      }
      const st = s.state.stats; body.append(el('div', 'stats', [['Touches', st.keys], ['Mots', st.words], ['Claviers vendus', st.sold], ['Meilleur combo', st.combo], ['Dorés attrapés', st.gold], ['Frénésies', st.frenzies]].map(([n, v]) => `<div><b>${T.coins(v)}</b><span>${n}</span></div>`).join('')));
    }

    build_gen(body) {
      const game = this.game, s = game.session; body.append(el('div', 'head', '<h2>Nouvelle génération</h2>'));
      const next = T.WORLDS[(s.state.generation + 1) % T.WORLDS.length], card = el('div', 'gen', `<div class="swatch" style="--a:${next.desk};--b:${next.floor};--c:${next.trim};--d:${next.metal}"><i></i><i></i><i></i></div><div class="big">${I.plate}<b></b></div><p>L’usine repart de zéro dans l’atelier « ${next.name} ». Tu gardes tes kits, tes joyaux et tes plaques d’or. Chaque plaque ajoute ${T.decimal(T.PRESTIGE.bonus * 100)} % de recettes.</p><div class="bar"><i></i></div><div class="need"></div>`), b = el('button', 'buy wide', '<span>Lancer la génération</span><strong></strong>');
      b.onclick = () => { b.blur(); if (!game.session.platesReady) return game.refuse(b); game.confirm('Lancer la génération ' + (game.session.state.generation + 2) + ' ?', '+' + game.session.platesReady + ' plaques d’or : bonus total de +' + T.coins(Math.round(game.session.plateBonusNext * 100)) + ' % de recettes. Tes machines, modèle, cadence, halls et pièces repartent de zéro. Kits, joyaux, objectifs, jauge et frénésie sont gardés.', 'Lancer', () => game.prestige()); };
      card.append(b); body.append(card);
      this.rows.push(() => { const s = game.session, n = s.platesReady; card.querySelector('.big b').textContent = s.state.plates + (n ? '  +' + n : ''); b.classList.toggle('off', !n); b.lastChild.innerHTML = n ? I.plate + '+' + n : ''; card.querySelector('.bar i').style.width = this.part(s.state.run, T.PRESTIGE.need); card.querySelector('.need').textContent = n ? 'Bonus +' + T.coins(Math.round(s.plateBonus * 100)) + ' %, puis +' + T.coins(Math.round(s.plateBonusNext * 100)) + ' %' : T.coins(s.state.run) + ' / ' + T.coins(T.PRESTIGE.need) + ' pièces gagnées'; });
    }

    build_regl(body) {
      const game = this.game, p = T.prefs; body.append(el('div', 'head', '<h2>Réglages</h2>'));
      const slide = (name, key) => { const r = el('label', 'set', `<span>${name}</span><input type="range" min="0" max="100" step="5" value="${p[key]}"><output>${p[key]} %</output>`), i = r.querySelector('input'); i.oninput = () => { p[key] = +i.value; r.querySelector('output').textContent = i.value + ' %'; game.savePrefs(); }; i.onchange = () => { i.blur(); if (key === 'effects') game.audio.key(false, false, 0); }; body.append(r); };
      const flip = (name, get, set) => { const r = el('label', 'set', `<span>${name}</span><input type="checkbox" role="switch" ${get() ? 'checked' : ''}>`), i = r.querySelector('input'); i.onchange = () => { game.click(); set(i.checked); i.blur(); }; body.append(r); };
      const act = (name, verb, f, cls = '') => { const r = el('div', 'set', `<span>${name}</span>`), b = el('button', 'mini-btn ' + cls, verb); b.onclick = () => { game.click(); b.blur(); f(b); }; r.append(b); body.append(r); };
      slide('Musique', 'music'); slide('Effets', 'effects');
      const pref = (n, k) => flip(n, () => p[k], v => { p[k] = v; game.savePrefs(); });
      pref('Mouvements réduits', 'calm'); pref('Texte agrandi', 'large'); pref('Particules', 'particles');
      flip('Argent illimité', () => game.mode === 'essai', v => game.switchMode(v ? 'essai' : 'partie'));
      flip('Tout au maximum', () => game.mode === 'max', v => game.switchMode(v ? 'max' : 'partie'));
      if (game.mode !== 'max') act('Sauvegarde', 'Enregistrer', b => { b.textContent = game.save(true) ? 'Enregistré' : 'Impossible'; });
      if (game.mode !== 'max') act('Réinitialiser la partie', 'Effacer', () => game.confirm('Effacer cette partie ?', 'Machines, kits, joyaux et objectifs seront perdus. Les réglages restent.', 'Effacer', () => game.reset()), 'red');
      body.append(el('div', 'help', '<b>Aide</b><p>Tape sur ton clavier ou touche les lettres. Suis la lettre jaune pour finir le mot. Quand la jauge est pleine, Entrée lance la frénésie. Touche les claviers dorés et le drone. Glisse pour déplacer l’usine, molette ou pincement pour zoomer.</p>'));
    }

    refresh() {
      const s = this.game.session;
      if (this.visible) { if (this.tab === 'usine' && this.builtFor !== s.opened) return this.build(); for (const f of this.rows) f(); }
      const mark = (id, on) => $(`#tabs [data-tab="${id}"]`).classList.toggle('dot', !!on);
      mark('usine', s.opened < 8 && s.quote('station', s.opened).available || s.quote('model').available || s.quote('halls').available || s.quote('cadence').available); mark('kits', s.state.gems >= T.CRATE.cost || s.giftReady(this.game.day())); mark('buts', s.claimable); mark('gen', s.platesReady);
      this.gems.textContent = T.coins(s.state.gems);
      this.rate.textContent = T.coins(s.liveRate) + ' /s';
      $('#center').hidden = this.game.world.auto;
      const h = $('#halls'); if (h.childElementCount !== (s.state.halls > 1 ? s.state.halls : 0)) { h.innerHTML = ''; if (s.state.halls > 1) for (let i = 0; i < s.state.halls; i++) { const b = el('button', '', String(i + 1)); b.setAttribute('aria-label', 'Hall ' + (i + 1)); b.onclick = () => { this.game.click(); this.game.world.focus = i; this.game.world.auto = true; b.blur(); }; h.append(b); } }
      [...h.children].forEach((b, i) => b.classList.toggle('on', this.game.world.focus === i));
      { const t = $('#tools'); this.low = t.offsetWidth > 0 && t.offsetLeft + t.offsetWidth + 8 > $('#purse').offsetLeft; t.classList.toggle('low', this.low); t.classList.toggle('away', this.low && this.open && !this.game.wide); }   // trop étroit : halls et recentrage passent sous les compteurs
    }

    frame(dt) {
      const s = this.game.session, st = s.state, target = st.coins;
      this.shown += (target - this.shown) * (1 - Math.exp(-dt * 14)); if (Math.abs(target - this.shown) < Math.max(1, target * 0.0005)) this.shown = target;
      const text = s.unlimited ? '∞' : T.coins(this.shown); if (text !== this.coinText) this.coins.textContent = this.coinText = text;
      if (this.wordShown !== s.word) { this.wordShown = s.word; $('#word').innerHTML = [...s.word].map(c => `<span>${c}</span>`).join(''); $('#word').classList.toggle('long', s.word.length > 8); this.typedShown = -1; }
      if (this.typedShown !== st.typed) { [...$('#word').children].forEach((c, i) => { c.classList.toggle('ok', i < st.typed); c.classList.toggle('next', i === st.typed); }); this.typedShown = st.typed; }
      const combo = Math.floor(s.combo); if (combo !== this.comboShown) { const c = $('#combo'); c.classList.toggle('on', combo >= 5); c.querySelector('b').textContent = combo; if (combo > (this.comboShown || 0)) { c.classList.remove('hit'); void c.offsetWidth; c.classList.add('hit'); } c.style.setProperty('--heat', Math.min(1, combo / 100)); this.comboShown = combo; }
      const f = $('#frenzy'), v = s.frenzy > 0 ? s.frenzy / T.FRENZY.seconds : st.charge / 100; f.style.setProperty('--v', v.toFixed(3)); f.classList.toggle('ready', st.charge >= 100); f.classList.toggle('live', s.frenzy > 0);
      const label = s.frenzy > 0 ? 'Frénésie ×' + T.FRENZY.value : st.charge >= 100 ? 'Entrée !' : 'Frénésie'; if (label !== this.fLabel) f.querySelector('span').textContent = this.fLabel = label;
    }
    bump(id) { const e = $(id); e.classList.remove('hit'); void e.offsetWidth; e.classList.add('hit'); }

    modal(html, cls = '') { const m = $('#modal'); m.className = 'show ' + cls; m.innerHTML = `<div class="card" role="dialog" aria-modal="true">${html}</div>`; return m; }
    closeModal() { const m = $('#modal'); m.className = ''; m.innerHTML = ''; }
    get blocked() { return $('#modal').classList.contains('show'); }
  };
  T.el = el; T.$ = $;
})(globalThis.T = globalThis.T || {});
