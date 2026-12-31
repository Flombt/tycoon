// Contenu des feuilles : des chaînes calculées depuis la partie, sans aucune décision de prix.
(function (g) {
  const O = g.O, S = O.SITE, I = O.ICONS, HZ = O.HZ, esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
  const pic = src => `<span class="pic"><img src="${src}" alt=""></span>`, price = n => `<span>${I.coin}${n ? O.num(n) : 'Gratuit'}</span>`;
  const stars = (n, of) => `<div class="stars" aria-label="Niveau ${n} sur ${of}">${Array.from({ length: Math.min(5, of) }, (_, i) => `<i class="${i < (of > 5 ? Math.ceil(n / 2) : n) ? 'on' : ''}">${I.star}</i>`).join('')}<span>Niveau ${n}</span></div>`;
  const stat = (icon, v, t) => `<div>${icon}<b>${v}</b><small>${t}</small></div>`;

  O.Pages = class {
    constructor(app) { this.app = app; this.quotes = {}; }
    get game() { return this.app.game; }
    title(p) {
      const G = this.game; switch (p.name) {
        case 'usine': return esc(this.app.opt.name); case 'fiche': return typeof p.what === 'number' ? S.lines[p.what].mat : { dock: 'Arrivages', scanner: 'Tri', pad: 'Expéditions', burner: 'Rebuts' }[p.what];
        case 'boost': return 'Gains ×2'; case 'carnet': return 'Carnet'; case 'gems': return 'Joyaux'; case 'retour': return 'Bon retour'; case 'reglages': return 'Réglages'; case 'epave': return 'Épave en vue'; case 'orbite': return 'Nouvelle orbite'; case 'aide': return 'Aide'; case 'effacer': return 'Réinitialiser';
      } return '';
    }
    html(p) { this.quotes = {}; return this[p.name](p); }
    // Bouton vert et prix ; gris avec le même prix quand la caisse ne suffit pas.
    buy(q, word = 'Améliorer', wide = '') {
      const key = q.kind + ':' + (q.what ?? ''); this.quotes[key] = q; if (q.reason === 'max') return '<span class="badge">Max</span>';
      if (q.reason === 'works') return `<span class="badge">Travaux<small>${O.time(this.game.worksLeft(q.what))}</small></span>`; const lead = this.app.lead && !q.reason ? ' lead' : '';
      return `<button class="buy${q.reason ? ' off' : ''}${lead} ${wide}" data-act="buy" data-key="${key}" aria-disabled="${!!q.reason}"><small>${word}</small>${price(q.cost)}</button>`;
    }
    step(q, icon, name, val, next, n, of, word) {
      const max = q.reason === 'max', key = q.kind + ':' + (q.what ?? '');
      return `<div class="row${max ? ' max' : ''}${this.app.chosen === key ? ' sel' : ''}">${icon}<div class="mid"><b>${name}</b><div class="val">${val}${!max && next !== undefined && next !== val ? ` <i>→ ${next}</i>` : ''}</div><div class="bar"><i style="width:${n / of * 100}%"></i><span><em style="font-style:normal">Niv. ${n}</em><em style="font-style:normal">${n} / ${of}</em></span></div></div>${this.buy(q, word)}</div>`;
    }

    // ------------------------------------------------------------- bâtiment
    fiche({ what }) {
      const G = this.game, s = G.state, W = this.app.world, line = typeof what === 'number', f = line ? s.lines[what] : s.fac[what], T = line ? S.lines[what] : S[what], of = what === 'dock' ? 10 : 5, lv = f.level, up = Math.min(of, lv + 1), Q = k => G.quote(k, what), d = O.dec;
      const head = `<div class="head">${pic(W.photo(what, Math.max(1, lv)))}<div><h2>${T.name}</h2>${stars(lv, of)}</div></div>`; let stats, rows = '';
      if (line) {
        if (!lv) return `<div class="head">${pic(W.photo(what, 1))}<div><h2>${T.name}</h2><div class="stars"><span style="margin:0">${T.mat}</span></div></div></div><div class="stats">${stat(I.fare, O.num(G.income(G.fare(what, 1, 1))), 'par objet')}${stat(I.speed, d(60 / G.seconds(what, 1)), 'par min')}${stat(I.machine, S.slots[0], 'machine')}${stat(I.clock, d(G.seconds(what, 1)) + '\u202Fs', 'durée')}</div>${this.buy(Q('level'), 'Installer', 'wide')}`;
        const rate = G.lineRate(what); stats = stat(I.fare, O.num(G.income(G.fare(what))), 'par objet') + stat(I.speed, d(rate), 'par min') + stat(O.matIcon(what), d(G.per(f.sold)), 'triés/min') + stat(I.stack, `${f.hop.length}/${S.hopper[lv - 1]}`, 'en attente');
        const more = S.slots[up - 1] > S.slots[lv - 1], slots = n => more ? `${S.slots[n - 1]} machine${S.slots[n - 1] > 1 ? 's' : ''}` : `${O.num(G.income(G.fare(what, n)))} par objet`;
        rows = this.step(Q('level'), I.level, 'Agrandir', slots(lv), slots(up), lv, of) + this.step(Q('speed'), I.speed, 'Cadence', d(G.seconds(what)) + '\u202Fs', d(G.seconds(what, f.speed + 1)) + '\u202Fs', f.speed, 10) + this.step(Q('fare'), I.fare, 'Valeur', O.num(G.income(G.fare(what))), O.num(G.income(G.fare(what, lv, f.fare + 1))), f.fare, 10);
      } else if (what === 'dock') {
        const D = S.dock, v = n => `${D.bays[n - 1]} barge${D.bays[n - 1] > 1 ? 's' : ''} × ${D.load[n - 1]}`; stats = stat(I.barge, D.bays[lv - 1], D.bays[lv - 1] > 1 ? 'barges' : 'barge') + stat(I.stack, D.load[lv - 1], 'par barge') + stat(I.speed, d(G.dockRate()), 'par min') + stat(I.belt, s.belt.length, 'sur le tapis');
        rows = this.step(Q('level'), I.level, 'Agrandir', v(lv), v(up), lv, of);
      } else if (what === 'scanner') {
        stats = stat(I.speed, d(G.scanRate(), 0), 'par min') + stat(I.stack, s.belt.filter(b => !b.k).length, 'en attente') + stat(I.check.replace('#fff', '#7CE0B6'), O.num(s.sorted), 'recyclés') + stat(I.hand, O.num(s.hand), 'à la main');
        rows = this.step(Q('level'), I.level, 'Agrandir', d(G.scanRate(), 0) + ' / min', d(G.scanRate(up), 0) + ' / min', lv, of) + this.step(Q('speed'), I.speed, 'Cadence', d(G.scanRate(), 0) + ' / min', d(G.scanRate(lv, f.speed + 1), 0) + ' / min', f.speed, 10);
      } else if (what === 'pad') {
        const D = S.pad, v = n => `${D.pads[n - 1]} fusée${D.pads[n - 1] > 1 ? 's' : ''} × ${D.cap[n - 1]}`, p = n => `+${Math.round(D.fareGain * (n - 1) * 100)}\u202F%`; stats = stat(I.rocket, D.pads[lv - 1], D.pads[lv - 1] > 1 ? 'fusées' : 'fusée') + stat(I.stack, D.cap[lv - 1], 'par fusée') + stat(I.speed, d(G.padRate()), 'par min') + stat(I.fare, p(f.fare), 'contrats');
        rows = this.step(Q('level'), I.level, 'Agrandir', v(lv), v(up), lv, of) + this.step(Q('fare'), I.fare, 'Contrats', p(f.fare), p(f.fare + 1), f.fare, 10);
      } else {
        const k = 1 + s.season * S.season.income / 100, v = n => O.num(S.burner.pay[n - 1] * k) + ' par rebut'; stats = stat(I.fare, O.num(G.burnPay()), 'par rebut') + stat(I.fire, O.num(s.burnt), 'brûlés') + stat(I.speed, d(s.lines.reduce((n, l) => n + G.per(l.lost), 0)), 'par min') + stat(I.coin, O.num(s.burnt ? G.incomePerMinute : 0), 'recette/min');
        rows = this.step(Q('level'), I.level, 'Agrandir', v(lv), v(up), lv, of);
      }
      return head + `<div class="stats">${stats}</div>` + rows;
    }

    // ------------------------------------------------------------- toute l'usine
    usine() {
      const G = this.game, s = G.state, W = this.app.world, zone = G.quote('zone'); let out = '';
      if (zone.reason !== 'max') { const z = S.zones[s.zones], need = zone.reason === 'need'; out += `<div class="row">${I.map}<div class="mid"><b>${z.name}</b>${need ? `<div class="bar"><i style="width:${G.openCount / z.need * 100}%"></i><span><em style="font-style:normal">Lignes</em><em style="font-style:normal">${G.openCount} / ${z.need}</em></span></div>` : ''}</div>${need ? `<span class="need">${I.lock}${O.num(zone.cost)}</span>` : this.buy(zone, 'Ouvrir')}</div>`; }
      else out += `<button class="row" data-act="orbite">${I.planet}<span class="mid"><b>Nouvelle orbite</b><span class="val">${S.planets[(s.season + 1) % 4]}</span></span><span class="up">${G.canLeave ? I.level : I.lock}</span></button>`;
      const lines = S.lines.map((l, i) => i).filter(i => S.lines[i].zone < s.zones);
      for (const i of lines.filter(i => !s.lines[i].level)) { const l = S.lines[i]; out += `<div class="row">${pic(W.photo(i, 1))}<div class="mid"><b>${l.name}</b><div class="val">${l.mat}</div></div>${this.buy(G.quote('level', i), 'Installer')}</div>`; }
      const row = (what, name, lv, of, ks) => { const can = ks.some(k => !G.quote(k, what).reason), all = ks.every(k => G.quote(k, what).reason === 'max'); return `<button class="row${all ? ' max' : ''}" data-act="fiche" data-what="${what}">${pic(W.photo(what, lv))}<span class="mid"><b>${name}</b><span class="val">Niveau ${lv}</span></span>${all ? '<span class="badge">Max</span>' : can ? `<span class="up">${I.level}</span>` : ''}</button>`; };
      for (const i of lines.filter(i => s.lines[i].level).reverse()) out += row(i, S.lines[i].name, s.lines[i].level, 5, ['level', 'speed', 'fare']);
      return out + row('dock', S.dock.name, s.fac.dock.level, 10, ['level']) + row('scanner', S.scanner.name, s.fac.scanner.level, 5, ['level', 'speed']) + row('pad', S.pad.name, s.fac.pad.level, 5, ['level', 'fare']) + row('burner', S.burner.name, s.fac.burner.level, 5, ['level']);
    }

    boost() {
      const G = this.game, left = G.boostLeft; if (left) return `<div class="hero"><div class="pic">${I.ticket}</div><div class="sum">${I.clock}${O.time(left)}</div></div>`;
      const q = this.boostQuote || (this.boostQuote = G.quoteBoost()), ok = G.canBoost(q); return `<div class="hero"><div class="pic">${I.ticket}</div><div class="sum">30 min</div><button class="buy wide${ok ? '' : ' off'}" data-act="double" aria-disabled="${!ok}"><small>Doubler les gains</small>${price(q.price)}</button></div>`;
    }
    carnet({ tab }) {
      const G = this.game, s = G.state, sky = `<div class="sky">${I.planet}<div class="mid"><b>${S.planets[s.season % 4]}</b><div class="bar"><i style="width:${G.clean * 100}%"></i><span><em style="font-style:normal">Ciel nettoyé</em><em style="font-style:normal">${Math.floor(G.clean * 100)}\u202F%</em></span></div></div></div>`;
      const tabs = `<div class="tabs" role="tablist"><button role="tab" aria-selected="${!tab}" class="${tab ? '' : 'on'}" data-act="tab" data-tab="">Objectifs</button><button role="tab" aria-selected="${!!tab}" class="${tab ? 'on' : ''}" data-act="tab" data-tab="1">Trouvailles ${G.findCount}/16</button></div>`;
      if (tab) return sky + tabs + `<div class="finds">${S.finds.map((f, i) => { const n = s.finds[i]; return `<div class="${n ? '' : 'no'}">${n > 1 ? `<em>×${n}</em>` : ''}<img src="${this.app.world.photo('find' + i, 0)}" alt="">${n ? f.name : '?'}</div>`; }).join('')}</div>`;
      const from = Math.max(0, Math.min(s.goal, S.goals.length - 4)), row = (o, i) => { const done = i < s.goal, n = Math.min(o.count, G.progress(o)); return `<div class="row${done ? ' done' : i === s.goal ? ' sel' : ''}">${done ? `<span class="tick">${I.check}</span>` : ''}<div class="mid"><b>${o.text}</b>${i === s.goal ? `<div class="bar"><i style="width:${n / o.count * 100}%"></i><span><em></em><em style="font-style:normal">${O.num(n)} / ${O.num(o.count)}</em></span></div>` : ''}</div><span class="gain">${I.coin}${O.num(o.reward)}</span></div>`; };
      return sky + tabs + S.goals.slice(from, from + 5).map((o, k) => row(o, from + k)).join('') + (s.goal ? `<div class="row done"><span class="tick">${I.check}</span><div class="mid"><b>Objectifs atteints</b></div><b>${s.goal} / ${S.goals.length}</b></div>` : '');
    }
    gems() {
      const G = this.game, w = G.state.wallet, W = O.Wallet, ready = W.giftReady(w), rate = this.rate || (this.rate = G.minute);
      return `<div class="row">${I.gift}<div class="mid"><b>Cadeau du jour</b>${ready || w.claimed === w.day && w.day ? '' : `<div class="bar"><i style="width:${w.active / W.PLAY * 100}%"></i><span><em style="font-style:normal">En jeu</em><em style="font-style:normal">${O.time(W.PLAY - w.active)}</em></span></div>`}</div>${ready ? `<button class="act" data-act="gift">${I.gem}+${W.DAILY}</button>` : w.day && w.claimed === w.day ? `<span class="tick">${I.check}</span>` : `<span class="gain">${I.gem}${W.DAILY}</span>`}</div>`
        + W.EXCHANGES.map((e, k) => `<div class="row">${I.coin}<div class="mid"><b>${O.num(e.minutes * rate)}</b><div class="val">${e.minutes} min de recettes</div></div><button class="buy${w.gems < e.gems ? ' off' : ''}" data-act="swap" data-k="${k}" aria-disabled="${w.gems < e.gems}"><small>Échanger</small><span>${I.gem}${e.gems}</span></button></div>`).join('');
    }
    retour() { const w = this.game.state.wallet, n = O.Wallet.triple(w), ok = w.gems >= n; return `<div class="hero"><div class="pic"><img src="${this.app.world.photo('pad', this.game.state.fac.pad.level)}" alt=""></div><p>Pendant ${O.time(w.away)}, la station a gagné</p><div class="sum">${I.coin}${O.num(w.base)}</div><div class="pair"><button class="act plain" data-act="take" data-times="1">Récupérer</button><button class="buy${ok ? '' : ' off'}" data-act="take" data-times="3" aria-disabled="${!ok}"><small>Tripler</small><span>${I.gem}${n}</span></button></div></div>`; }
    epave() { return `<div class="hero"><div class="pic" style="width:190px;height:140px"><img src="${this.app.world.photo('wreck', 0)}" alt="" style="object-fit:contain"></div><div class="sum">${I.stack}${S.wreck.size} objets</div><button class="act wide" data-act="tow">Remorquer</button></div>`; }
    orbite() {
      const G = this.game, s = G.state, n = s.lines.filter(l => l.level >= S.season.level).length; return `<div class="hero"><div class="pic">${I.planet}</div><div class="sum">${S.planets[(s.season + 1) % 4]}</div><p>Bonus total sur les gains : <b>+${(s.season + 1) * S.season.income}\u202F%</b>.<br>Pièces, lignes, modules et niveaux repartent de zéro ; les prix passent à +${(s.season + 1) * S.season.price}\u202F%.<br>Trouvailles, joyaux, objectifs et gains ×2 en cours restent.</p>${G.canLeave ? (this.sure ? '<div class="pair"><button class="act plain" data-act="usine">Rester</button><button class="act warn" data-act="leave">Tout quitter</button></div>' : '<button class="act wide" data-act="sure">Changer d’orbite</button>') : `<div class="row"><div class="mid"><b>Lignes au niveau ${S.season.level}</b><div class="bar"><i style="width:${n / 7 * 100}%"></i><span><em></em><em style="font-style:normal">${n} / 7</em></span></div></div></div>`}</div>`;
    }
    reglages() {
      const o = this.app.opt, sw = (k, t) => `<div class="row set"><b>${t}</b><button class="switch" role="switch" aria-checked="${!!o[k]}" aria-label="${t}" data-act="flip" data-k="${k}"><i></i></button></div>`, range = (k, t) => `<div class="row set"><label for="o-${k}">${t}</label><input id="o-${k}" type="range" min="0" max="100" value="${Math.round(o[k] * 100)}" data-opt="${k}"></div>`, show = this.app.showcase;
      return `<div class="row set"><label for="o-name">Nom de la station</label><input id="o-name" type="text" maxlength="18" value="${esc(o.name)}" data-opt="name" autocomplete="off" spellcheck="false"></div>` + range('music', 'Musique') + range('effects', 'Effets') + sw('calm', 'Mouvements réduits') + sw('big', 'Texte agrandi') + sw('particles', 'Particules') + sw('unlimited', 'Argent illimité') + sw('offers', 'Offres sur la carte')
        + `<div class="row set"><b>Tout au maximum</b><button class="switch" role="switch" aria-checked="${show}" aria-label="Tout au maximum" data-act="showcase"><i></i></button></div><div class="row set"><b>Sauvegarde</b><button class="act" data-act="save">${this.app.saved === false ? 'Échec' : this.app.savedNow ? 'Enregistrée' : 'Enregistrer'}</button></div><div class="row set"><b>Partie</b><button class="act warn" data-act="effacer">Réinitialiser</button></div><div class="row set"><b>Comment jouer</b><button class="act plain" data-act="aide">Aide</button></div>`;
    }
    effacer() { return `<div class="hero"><p>La partie${this.app.opt.unlimited ? ' d’essai' : ''} repart de zéro.<br>Les réglages sont conservés.</p><div class="pair"><button class="act plain" data-act="reglages">Annuler</button><button class="act warn" data-act="wipe">Tout effacer</button></div></div>`; }
    aide() { const r = (i, t) => `<div class="row">${i}<div class="mid">${t}</div></div>`; return `<div class="help">${r(I.hand, 'Touchez un objet coloré sur le tapis pour le sauver : il vaut autant qu’en machine.')}${r(I.level, 'Touchez une machine pour l’améliorer. Restez appuyé sur le bouton vert pour enchaîner.')}${r(I.plant, 'Usine installe de nouvelles lignes et ouvre des modules.')}${r(I.rocket, 'L’argent arrive quand la fusée décolle : pleine, ou après un court moment sans chargement.')}${r(I.star.replace('currentColor', '#FFC93C'), 'Attrapez les trouvailles qui brillent : +1\u202F% de gains chacune.')}${r(I.planet, 'Plus vous triez, plus le ciel de la planète se dégage.')}</div>`; }
  };
})(globalThis);
