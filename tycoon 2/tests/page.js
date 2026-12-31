// La page autour des règles : js/main.js joué sans navigateur. sh tests/run.sh page
// Seuls l'écran, le son et les fiches sont remplacés par des témoins ; la partie, les profils et la sauvegarde sont les vrais.
(function () {
  'use strict';
  const S = T.Session, heard = [], said = [], ready = [];
  let bad = 0;
  const check = (name, f) => { try { const more = f(); print('ok      ' + name + (more ? ' · ' + more : '')); } catch (e) { bad++; print('ÉCHEC   ' + name + ' · ' + e.message); } };
  const need = (ok, what) => { if (!ok) throw new Error(what); };

  const kept = {}, nothing = () => {}, arcs = [], brush = new Proxy({}, { get: (_, k) => k === 'arc' ? (x, y, r) => arcs.push([x, y, r]) : nothing, set: () => true });
  const element = () => ({ width: 0, height: 0, style: {}, classList: { toggle: nothing }, addEventListener: nothing, getContext: () => brush });
  Object.assign(globalThis, {
    innerWidth: 486, innerHeight: 864, devicePixelRatio: 1,
    document: { hidden: false, body: element(), getElementById: element, addEventListener: nothing },
    localStorage: { getItem: k => k in kept ? kept[k] : null, setItem: (k, v) => { kept[k] = String(v); }, removeItem: k => { delete kept[k]; } },
    matchMedia: () => ({ matches: false }), requestAnimationFrame: nothing, addEventListener: (kind, f) => { if (kind === 'DOMContentLoaded') ready.push(f); }
  });
  if (!globalThis.performance) globalThis.performance = { now: () => Date.now() };
  const batch = () => ({ clear: nothing, add: nothing });
  T.Engine = class { constructor() { this.meshes = new Map(); } upload(name) { this.meshes.set(name, name); } batch() { return batch(); } render() {} };
  T.Sound = class { fx(name) { heard.push(name); } volumes() {} wake() {} pause() {} };
  T.Interface = class { constructor() { this.page = ''; this.solid = []; } open(p) { this.page = p; } close() { this.page = ''; } update() {} say(icon, text) { said.push(text); }
    area() { return room(); } };
  // La plus grande fiche possible : 69,5 % de la hauteur en portrait, 430 points à droite en paysage.
  const room = () => innerWidth < innerHeight ? { x0: 8, x1: innerWidth - 8, y0: 66, y1: innerHeight * .305 - 20 } : { x0: 12, x1: innerWidth - 460, y0: 16, y1: innerHeight - 84 };
  load('js/main.js');
  ready.forEach(f => f());
  const g = T.jeu;

  // Chaque évènement de la partie affichée doit produire un son et un message, une seule fois.
  const once = where => {
    need(g.session.listeners.length === 2, where + ' : ' + g.session.listeners.length + ' abonnés au lieu de la page et de la carte');
    for (const kind of ['vente', 'ouvert', 'objectif']) {
      heard.length = said.length = 0;
      g.session.raise(kind, 0, { coins: 1, gems: 0 });
      need(heard.length === 1 && heard[0] === kind, where + ' : « ' + kind + ' » joué ' + heard.length + ' fois');
      need(said.length === (kind === 'objectif' ? 1 : 0), where + ' : objectif annoncé ' + said.length + ' fois');
    }
  };
  check('chaque son est joué une fois, quel que soit le chemin suivi', () => {
    const steps = [['au départ', nothing], ['vallée d’essai', () => g.toggleTrial()], ['retour de l’essai', () => g.toggleTrial()], ['tout au maximum', () => g.toggleShowcase()],
      ['retour du maximum', () => g.toggleShowcase()], ['partie effacée', () => g.erase()], ['second essai', () => g.toggleTrial()], ['maximum depuis l’essai', () => g.toggleShowcase()], ['fin', () => g.toggleShowcase()]];
    const wrong = [];
    for (const [where, go] of steps) { go(); try { once(where); } catch (e) { wrong.push(e.message); } }
    need(!wrong.length, wrong.join(' ; '));
    return steps.length + ' passages';
  });
  check('la vallée d’essai et la vraie partie ne se mélangent pas', () => {
    if (g.profile === 'essai') g.toggleTrial();
    g.session.state.coins = 1234;
    g.toggleTrial();
    need(g.session.unlimited && g.session.state.coins !== 1234, 'essai');
    g.toggleTrial();
    need(!g.session.unlimited && g.session.state.coins === 1234, 'retour : ' + g.session.state.coins);
  });

  // ---------------------------------------------------------------- ce que montre la carte
  const site = g.site, SCREENS = [[486, 864], [390, 844], [360, 640], [1280, 800]], c = g.camera;
  const screen = (w, h) => { innerWidth = w; innerHeight = h; c.width = 1; g.resize(); c.home(); };
  const settle = () => { for (let k = 0; k < 400 && c.goal; k++) c.update(.1, false); };
  const show = s => { g.swap(s); g.world.frame(1 / 30, c, { alpha: 0, still: false, flakes: 0, pixel: 1 }); };
  // Le rectangle qu'un bâtiment occupe vraiment, sommet par sommet, manège qui tourne et nacelles compris.
  const around = (i, level) => {
    const f = site.facilities[i], q = { x0: 1e9, x1: -1e9, y0: 1e9, y1: -1e9 };
    const add = (x, y, z) => { const p = c.project(x, y, z); q.x0 = Math.min(q.x0, p[0]); q.x1 = Math.max(q.x1, p[0]); q.y0 = Math.min(q.y0, p[1]); q.y1 = Math.max(q.y1, p[1]); };
    const all = (v, z) => { for (let k = 0; k < v.length; k += 10) add(f.x + v[k], v[k + 1], z + v[k + 2]); };
    all(T.models.building(f, level), f.z);
    if (f.mode === 'manege') all(T.models.simple('manege-toit'), f.z + f.d / 2);
    if (f.mode === 'spirale') for (const p of T.spiralLoop(f).p) add(f.x + p.x, p.y + 1.5, f.z + p.z);
    return q;
  };
  check('à l’ouverture, tout ce qui est ouvert tient à l’écran et les personnages restent lisibles', () => {
    const told = [], wrong = [];
    for (const [w, h] of SCREENS) {
      screen(w, h);
      show(new S(site));
      site.facilities.forEach((f, i) => { if (!f.openLevel) return; const q = around(i, 1); if (q.x0 < 0 || q.x1 > w || q.y0 < 0 || q.y1 > h) wrong.push(w + '×' + h + ' : ' + f.id + ' de ' + q.x0.toFixed(0) + ' à ' + q.x1.toFixed(0) + ' sur ' + w); });
      const scale = h / 2 / c.h;
      if (scale < 9) wrong.push(w + '×' + h + ' : ' + scale.toFixed(1) + ' pixels par mètre');
      told.push(w + '×' + h + ' ' + scale.toFixed(1));
    }
    need(!wrong.length, wrong.join(' ; '));
    return 'pixels par mètre : ' + told.join(', ');
  });
  check('une fiche ouverte montre le bâtiment entier, faîte et pièces mobiles compris', () => {
    const wrong = new Map();
    let n = 0;
    for (const [w, h] of SCREENS) {
      screen(w, h);
      show(S.complete(site, 0));
      const a = room();
      for (let i = 0; i < site.facilities.length; i++) for (const from of ['accueil', 'loin']) {
        c.home();
        if (from === 'loin') { c.x = 30; c.z = 30; c.h = 14; }
        g.show(i);
        settle();
        const q = around(i, 5), over = Math.max(a.x0 - q.x0, q.x1 - a.x1, a.y0 - q.y0, q.y1 - a.y1);
        n++;
        if (over > 2) wrong.set(w + '×' + h + ' ' + site.facilities[i].id, Math.round(over));
      }
    }
    need(!wrong.size, wrong.size + ' cachés : ' + [...wrong].slice(0, 5).map(([k, v]) => k + ' de ' + v + ' px').join(', '));
    return n + ' fiches sur ' + SCREENS.length + ' écrans';
  });
  check('un cadran n’est jamais sous un bouton, sous un autre cadran ni devant les passagers', () => {
    const who = new Set();
    let seen = 0, cycles = 0, onButton = 0, onDial = 0, onRider = 0;
    for (const [w, h] of SCREENS) {
      screen(w, h);
      const s = S.complete(site, 200);
      show(s);
      g.ui.solid = [{ x0: w - 230, x1: w - 12, y0: 12, y1: 58 }, { x0: 12, x1: w - 12, y0: h - 66, y1: h - 14 }];
      for (let t = 0; t < 40; t++) {
        for (let k = 0; k < 45; k++) s.step();
        const f = site.facilities[t % site.facilities.length];
        c.x = f.x; c.z = f.z + f.d / 2; c.h = [12, 17, 22][t % 3]; c.limit();
        g.world.frame(1.5, c, { alpha: 0, still: false, flakes: 0, pixel: 1 });
        arcs.length = 0;
        g.drawDials();
        const list = arcs.filter((_, k) => k % 5 === 1), size = Math.max(6.5, Math.min(11, 160 / c.h));
        seen += list.length;
        list.forEach(([x, y, r], a) => {
          if (g.ui.solid.some(q => Math.hypot(x - Math.max(q.x0, Math.min(q.x1, x)), y - Math.max(q.y0, Math.min(q.y1, y))) < r)) onButton++;
          for (let b = 0; b < a; b++) if (Math.hypot(list[b][0] - x, list[b][1] - y) < (list[b][2] + r) * .9) onDial++;
          if (r < size * 1.3) return;
          cycles++;
          for (const v of s.state.visitors) if (v.phase === 'usage' && site.facilities[v.goal].batch) { const p = s.where(v).at, q = c.project(p.x, p.y + 1, p.z); if (Math.hypot(q[0] - x, q[1] - y) < r) { onRider++; who.add(site.facilities[v.goal].id + ' ' + w); break; } }
        });
      }
    }
    need(cycles > 20, 'trop peu de cycles vus : ' + cycles);
    need(!onButton && !onDial && !onRider, onButton + ' sous un bouton, ' + onDial + ' superposés, ' + onRider + ' sur ' + cycles + ' devant un passager ' + [...who].join(', '));
    return seen + ' cadrans, dont ' + cycles + ' cycles';
  });
  check('un arbre garde son espèce et ne pousse ni sur la route, ni dans une place, ni dans un passage', () => {
    screen(486, 864);
    const s = S.complete(site, 0), P = site.parking;
    s.state.facilities.forEach(f => { f.level = 1; });
    s.state.parkingLevel = s.state.shuttleLevel = 1;
    s.restore(); s.survey(); show(s);
    const kinds = g.world.trees.map(t => t.k + t.x + t.z).join();
    let standing = 0;
    for (const level of [1, 5, 10]) {
      s.state.parkingLevel = level;
      s.state.facilities.forEach(f => { f.level = Math.ceil(level / 2); });
      s.restore(); s.survey(); g.world.layout();
      need(g.world.trees.map(t => t.k + t.x + t.z).join() === kinds, 'une espèce a changé au niveau ' + level);
      for (const t of g.world.trees) {
        if (t.cut) continue;
        standing++;
        need(P.centre.p.every((q, k, l) => { if (!k) return true; const a = l[k - 1], dx = q.x - a.x, dz = q.z - a.z, u = Math.max(0, Math.min(1, ((t.x - a.x) * dx + (t.z - a.z) * dz) / (dx * dx + dz * dz || 1))); return Math.hypot(t.x - a.x - dx * u, t.z - a.z - dz * u) > 3.9; }), 'arbre sur la route en ' + t.x.toFixed(1));
        for (const id of P.levels[level - 1].places) { const q = P.spots.find(o => o.id === id); need(Math.hypot(t.x - q.x, t.z - q.z) > 1.6, 'arbre dans la place ' + id); }
        site.facilities.forEach(f => need(!(Math.abs(t.x - f.x) < f.w / 2 + .5 && t.z > f.z - 3 && t.z < f.z + f.d + .4), 'arbre dans ' + f.id));
        site.edges.forEach((e, i) => { if (!s.walked[i]) return; const a = site.nodes[e.a], b = site.nodes[e.b], dx = b.x - a.x, dz = b.z - a.z, u = Math.max(0, Math.min(1, ((t.x - a.x) * dx + (t.z - a.z) * dz) / (dx * dx + dz * dz || 1))); need(Math.hypot(t.x - a.x - dx * u, t.z - a.z - dz * u) > e.width / 2 + .6, 'arbre sur une allée'); });
      }
    }
    return standing + ' arbres vérifiés';
  });

  check('aucune face visible ne se confond avec sa voisine : rien ne scintille', () => {
    const wrong = [], look = (name, v) => { const area = T.confondues(v); if (area > .01) wrong.push(name + ' ' + area.toFixed(2) + ' m²'); };
    for (const n of T.models.names) look(n, T.models.simple(n));
    for (const f of site.facilities) for (let l = 1; l <= 5; l++) look(f.id + ' ' + l, T.models.building(f, l));
    need(!wrong.length, wrong.length + ' modèles : ' + wrong.slice(0, 6).join(', '));
    return T.models.names.length + site.facilities.length * 5 + ' modèles';
  });

  check('chaque accessoire repose sur quelque chose : aucune enseigne, aucun sapin emballé dans le vide', () => {
    const wrong = [];
    // Pièces que la scène pose elle-même sur une autre : la couronne du faîte compte deux boules à peine détachées.
    for (const n of ['renne', 'traineau']) { const k = T.suspendus(T.models.simple(n)); if (k) wrong.push(n + ' ' + k); }
    for (const f of site.facilities) for (let l = 1; l <= 5; l++) { const k = T.suspendus(T.models.building(f, l)); if (k > (f.id === 'couronnes' ? 2 : 0)) wrong.push(f.id + ' ' + l + ' : ' + k); }
    need(!wrong.length, wrong.length + ' modèles : ' + wrong.slice(0, 6).join(', '));
    return site.facilities.length * 5 + 2 + ' modèles';
  });

  // ---------------------------------------------------------------- ce que disent les fiches
  check('le nouvel hiver dit le bonus total et ce qui repart de zéro', () => {
    const s = S.complete(site, 0);
    s.showcase = s.unlimited = false;
    s.state.season = 2;
    show(s);
    const text = T.PAGES.saison(g).html, book = T.PAGES.carnet(g).html, all = 3 * site.season.incomePercent;
    need(text.includes('+ ' + all + ' %'), 'le total de + ' + all + ' % manque');
    need(book.includes('+ ' + all + ' %'), 'le carnet n’annonce pas + ' + all + ' %');
    for (const word of ['terrains', 'parking', 'pièces', 'locons']) need(text.includes(word), 'rien sur : ' + word);
    s.state.coins = 1e6;
    s.buyBoost(s.quoteBoost());
    need(T.PAGES.saison(g).html.includes('×2'), 'rien sur les gains doublés en cours');
    return '+ ' + all + ' % à la troisième fois';
  });
  check('la fiche d’un chantier fini dit ce qu’elle attend, jamais « 100 % »', () => {
    const s = S.complete(site, 200), i = site.facilities.findIndex(f => f.id === 'patinoire');
    s.state.facilities[i].level = 4;
    for (const v of s.state.visitors) if (v.goal === i && v.level) v.level = 4;
    show(s);
    s.state.visitors.filter(v => v.goal === i && ['acces', 'usage', 'sortie'].includes(v.phase) && v.slot >= site.facilities[i].levels[3].slots).forEach(v => { v.phase = 'marche'; });
    s.state.facilities[i].finishAt = s.tick + 1;
    s.step();
    const text = T.PAGES.batiment(g, i, { choice: 'level' }).html;
    need(!text.includes('100 %</span>'), 'la fiche affiche 100 %');
    need(text.includes('Derniers clients'), 'la fiche ne dit pas ce qu’elle attend');
  });

  print(bad ? bad + ' épreuve(s) en échec' : 'Toutes les épreuves passent.');
  if (bad) quit(1);
})();
