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
  // ---------------------------------------------------------------- le monde du 1er janvier : arrivée, intimité, gestes, enseignes, paysage
  const look = { alpha: 0, still: false, flakes: 0, pixel: 1 };
  // Les quatre coins et le toit, tous à l'écran : `shows` se contente d'un seul.
  const whole = (at, nose, w, h) => [-1, 1].every(a => [-.75, .75].every(b => [0, 1.35].every(y => { const q = c.project(at.x + nose.x * a * S.CAR_LENGTH / 2 + nose.z * b, y, at.z + nose.z * a * S.CAR_LENGTH / 2 - nose.x * b); return q[0] >= 0 && q[0] <= w && q[1] >= 0 && q[1] <= h; })));
  check('la première voiture n’est pas là à la première image, puis entre tout entière à l’écran en moins de cinq secondes', () => {
    const told = [];
    for (const [w, h] of SCREENS) for (const seed of [2463534242, 77]) {
      screen(w, h);
      const s = new S(site);
      s.state.seed = seed;
      show(s);
      need(!s.state.cars.length && !s.state.visitors.length, w + '×' + h + ' : du monde à la première image');
      let at = 0;
      for (let k = 1; k <= 300 && !at; k++) { s.step(); for (const car of s.state.cars) { const p = s.carPose(car, s.tick / S.HZ); if (whole(p.at, p.nose, w, h)) at = k / S.HZ; } }
      need(at && at < 5, w + '×' + h + ' : entière après ' + (at || 'plus de 10') + ' s');
      if (seed === 77) told.push(w + '×' + h + ' ' + at.toFixed(1) + ' s');
    }
    return told.join(', ');
  });
  check('le cadran d’un client ne couvre ni l’employé qui le sert, ni une enseigne', () => {
    let seen = 0, onStaff = 0, onSign = 0;
    const where = new Set();
    for (const [w, h] of SCREENS) for (const level of [1, 3, 5]) {
      screen(w, h);
      const s = S.complete(site, 0);
      if (level < 5) { s.state.facilities.forEach(f => { f.level = level; }); s.restore(); s.survey(); }
      show(s);
      g.ui.solid = [];
      for (let k = 0; k < 9000; k++) s.step();
      site.facilities.forEach((f, i) => {
        c.x = f.x; c.z = f.z + 1; c.h = 15; c.limit();
        for (let t = 0; t < 4; t++) {
          for (let k = 0; k < 40; k++) s.step();
          g.world.frame(1.3, c, look);
          arcs.length = 0;
          g.drawDials();
          // Un employé : son visage et son buste, la partie que l'on doit voir.
          const list = arcs.filter((_, k) => k % 5 === 1), crew = g.world.crew.map(p => { const k = p.k, a = c.project(p.x, p.y + 1.5 * k, p.z), b = c.project(p.x, p.y + .5 * k, p.z); return [a[0], a[1], b[1], .2 * k * h / 2 / c.h]; });
          const plates = g.world.signs().map(q => [c.project(q.x - q.w, q.y0, q.z), c.project(q.x + q.w, q.y1, q.z)]);
          for (const [x, y, r] of list) {
            seen++;
            if (crew.some(q => Math.hypot(Math.max(0, Math.abs(x - q[0]) - q[3]), y - Math.max(q[1], Math.min(q[2], y))) < r)) { onStaff++; where.add(f.id + ' ' + level); }
            if (plates.some(([a, b]) => x > a[0] && x < b[0] && y > Math.max(a[1] - h, b[1]) && y < a[1])) { onSign++; where.add('enseigne ' + f.id + ' ' + level); }
          }
        }
      });
    }
    need(seen > 300, 'trop peu de cadrans : ' + seen);
    need(!onStaff && !onSign, onStaff + ' sur un employé, ' + onSign + ' sur une enseigne, sur ' + seen + ' : ' + [...where].slice(0, 8).join(', '));
    return seen + ' cadrans aux niveaux 1, 3 et 5';
  });
  check('les toilettes : porte en face de chaque place, ouverte au passage, fermée pendant l’usage, du premier au dernier niveau', () => {
    const i = site.facilities.findIndex(f => f.mode === 'cabine'), f = site.facilities[i];
    let used = 0, open = 0, through = 0;
    screen(486, 864);
    for (let level = 1; level <= 5; level++) {
      const places = f.levels[level - 1].places, v = T.models.building(f, level), xs = [];
      for (let k = 0; k < v.length; k += 10) if (Math.abs(v[k]) < 9) xs.push(v[k]);
      need(Math.max(...xs) <= f.w / 2 + .5, 'niveau ' + level + ' : le bâtiment dépasse la parcelle');
      // L'embrasure sombre du modèle est centrée sur la place.
      for (const p of places) need(v.some((_, k) => k % 10 === 0 && Math.abs(v[k] - (p.ride[0].x - .36)) < .02 && Math.abs(v[k + 2] - .33) < .05), 'niveau ' + level + ' : aucune embrasure devant la place ' + p.ride[0].x.toFixed(2));
      const s = S.complete(site, 0);
      s.state.facilities[i].level = level; s.restore(); s.survey(); show(s);
      for (let t = 0; t < 30 * 240; t++) {
        s.step();
        g.world.frame(1 / 30, c, look);
        for (const o of s.state.visitors) {
          if (o.goal !== i || o.slot < 0) continue;
          const w = s.where(o), door = g.world.hinge.get(i * 64 + o.slot);
          if (w.pose === 'cache' && w.progress > .12 && w.progress < .9) { used++; need(door < .01, 'niveau ' + level + ' : porte ouverte de ' + door.toFixed(2) + ' pendant l’usage'); }
          if (w.pose !== 'cache' && Math.abs(w.at.z - f.z - .3) < .15 && o.phase !== 'file') { through++; if (door > .5) open++; }
        }
      }
    }
    need(used > 500 && through > 20, 'trop peu de passages : ' + used + ', ' + through);
    need(open > through * .9, 'porte fermée pour ' + (through - open) + ' passages sur ' + through);
    return used + ' images d’usage porte close, ' + open + ' passages sur ' + through + ' porte ouverte';
  });
  check('personne n’est figé : deux voisins n’ont pas le même geste, et « Mouvements réduits » les calme', () => {
    const w = g.world, poses = (still, pose) => {
      w.still = still;
      const all = [];
      for (let id = 0; id < 12; id++) { const track = []; for (let t = 0; t < 60; t++) { w.time = 50 + t * .1; const got = [], get = w.get; w.get = () => ({ add: (x, y, z, yaw, a, b, k, pitch) => got.push(yaw, pitch || 0) }); w.person(0, 0, 0, 0, { id, pose, k: 1.28, coat: [1, 1, 1], pants: [1, 1, 1], skin: [1, 1, 1], hair: [1, 1, 1], hat: [1, 1, 1] }); w.get = get; track.push(got); } all.push(track); }
      return all;
    };
    const swing = track => { let a = 0; for (let j = 0; j < track[0].length; j++) { const l = track.map(t => t[j]); a = Math.max(a, Math.max(...l) - Math.min(...l)); } return a; };
    const apart = (a, b) => { let d = 0; for (let t = 0; t < a.length; t++) for (let j = 0; j < a[t].length; j++) d = Math.max(d, Math.abs(a[t][j] - b[t][j])); return d; };
    const told = [];
    for (const pose of ['debout', 'sert', 'assis', 'monte', 'travail']) {
      const live = poses(false, pose), calm = poses(true, pose), least = Math.min(...live.map(swing)), near = Math.min(...live.slice(1).map((o, k) => apart(o, live[k]))), most = Math.max(...calm.map(swing));
      need(least > .15, pose + ' : un personnage ne bouge que de ' + least.toFixed(3));
      need(near > .25, pose + ' : deux voisins presque pareils, ' + near.toFixed(3));
      need(most < .35 && most < least * 2, pose + ' : encore ' + most.toFixed(2) + ' en mouvements réduits');
      told.push(pose + ' ' + least.toFixed(2));
    }
    w.still = false;
    return 'plus petite amplitude : ' + told.join(', ');
  });
  check('le nom de la vallée se lit sur l’arche, et rien ne passe devant lui à l’ouverture', () => {
    const told = [];
    for (const [w, h] of SCREENS) for (const name of [site.title, 'Chez Noël', 'Là-haut sur la montagne']) {
      screen(w, h);
      const s = new S(site);
      s.state.name = name; show(s);
      const v = T.models.name(name), q = { x0: 1e9, x1: -1e9, y0: 1e9, y1: -1e9 };
      need(v.length > 1000, 'enseigne vide');
      for (let k = 0; k < v.length; k += 10) { const p = c.project(v[k], v[k + 1], -3.9 + v[k + 2]); q.x0 = Math.min(q.x0, p[0]); q.x1 = Math.max(q.x1, p[0]); q.y0 = Math.min(q.y0, p[1]); q.y1 = Math.max(q.y1, p[1]); need(Math.abs(v[k]) < 2.95 && v[k + 1] > 3.95 && v[k + 1] < 6.1, '« ' + name + ' » déborde du panneau'); }
      need(q.x0 > 0 && q.x1 < w && q.y0 > 0 && q.y1 < h, w + '×' + h + ' : « ' + name + ' » hors de l’écran');
      const words = name.split(' ').length > 1 ? 2 : 1, tall = (q.y1 - q.y0) / (words > 1 ? 19 : 9) * 7;
      if (name === site.title) { need(tall > 5, w + '×' + h + ' : lettres de ' + tall.toFixed(1) + ' points'); told.push(w + '×' + h + ' ' + tall.toFixed(1)); }
      for (const t of g.world.trees) { if (t.cut || t.z > -3.9) continue; const p = c.project(t.x, t.h, t.z), b = c.project(t.x, 0, t.z); need(!(p[0] > q.x0 && p[0] < q.x1 && p[1] < q.y1 && b[1] > q.y0), 'un arbre passe devant le nom'); }
    }
    // Un accent aigu monte vers la droite, un accent grave vers la gauche.
    const lean = text => { const v = T.models.name(text); let top = -1e9, x = 0, n = 0; for (let k = 0; k < v.length; k += 10) top = Math.max(top, v[k + 1]); for (let k = 0; k < v.length; k += 10) if (v[k + 1] > top - .01) { x += v[k]; n++; } return x / n; };
    need(lean('É') > .05 && lean('È') < -.05 && Math.abs(lean('Ê')) < .05, 'accents : é ' + lean('É').toFixed(2) + ', è ' + lean('È').toFixed(2) + ', ê ' + lean('Ê').toFixed(2));
    return 'hauteur des lettres en points : ' + told.join(', ');
  });
  check('le paysage est composé : massifs denses, clairières, rochers groupés, aucun grand vide', () => {
    screen(486, 864);
    const told = [];
    for (const [stage, s] of [['départ', new S(site)], ['maximum', S.complete(site, 0)]]) {
      show(s);
      const up = g.world.trees.filter(t => !t.cut), tall = up.filter(t => /foret/.test(t.k)), rocks = up.filter(t => t.k === 'massif' || t.k === 'bloc');
      // Densité par carré de huit mètres, loin des rues : un semis régulier donne presque la même partout.
      const cells = [];
      for (let x = -88; x < 110; x += 8) for (let z = 50; z < 84; z += 8) cells.push(tall.filter(t => t.x >= x && t.x < x + 8 && t.z >= z && t.z < z + 8).length);
      const mean = cells.reduce((a, b) => a + b, 0) / cells.length, spread = Math.sqrt(cells.reduce((a, b) => a + (b - mean) ** 2, 0) / cells.length) / mean;
      need(spread > .3, stage + ' : forêt trop régulière, ' + spread.toFixed(2));
      for (const r of rocks) need(rocks.some(o => o !== r && Math.hypot(o.x - r.x, o.z - r.z) < 8) || rocks.length < 2 || r.k === 'massif', 'un rocher isolé en ' + r.x.toFixed(0) + ', ' + r.z.toFixed(0));
      // Le plus grand vide : le plus grand disque sans arbre, rocher, bâtiment, allée ni parking, dans ce que la vue peut montrer.
      let gap = 0, at = '';
      const solid = (x, z) => site.facilities.some((f, i) => s.raised(i) && x > f.x - f.w / 2 - 1 && x < f.x + f.w / 2 + 1 && z > f.z - 3 && z < f.z + f.d + 1);
      const b = g.world.bounds;
      for (let x = b.x0; x <= b.x1; x += 3) for (let z = Math.max(4, b.z0); z <= 84; z += 3) {
        if (solid(x, z)) continue;
        let d = 99;
        for (const t of up) d = Math.min(d, Math.hypot(t.x - x, t.z - z));
        site.facilities.forEach((f, i) => { if (s.raised(i)) d = Math.min(d, Math.hypot(Math.max(0, Math.abs(x - f.x) - f.w / 2), Math.max(0, f.z - 3 - z, z - f.z - f.d))); });
        for (const n of site.streets || []) d = Math.min(d, Math.abs(z - n));
        if (d > gap) { gap = d; at = x.toFixed(0) + ', ' + z.toFixed(0); }
      }
      need(gap < 9, stage + ' : un vide de ' + gap.toFixed(1) + ' m de rayon en ' + at);
      told.push(stage + ' ' + tall.length + ' arbres, ' + rocks.length + ' rochers, irrégularité ' + spread.toFixed(2) + ', plus grand vide ' + gap.toFixed(1) + ' m');
    }
    return told.join(' ; ');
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
