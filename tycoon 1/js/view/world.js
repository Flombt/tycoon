// Le monde : équivalent de Park/ParkWorld*.cs. Lit la simulation, ne la modifie jamais.
// Un morceau de décor n'est reconstruit que lorsque l'usine change ; le reste bouge à chaque image.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const { Mesh, Line, rgb, mix, Models } = U, Plan = U.Layout.Plan, PARC = U.Layout.PARC;
  const Ground = '#7fc159', Concrete = '#d6cbb6', Kerb = '#f0eadc', Asphalt = '#5b6672', White = '#fffaf0', Dark = '#2b3440', Glass = '#7cc4e0', Cream = '#f6ecd9', Steel = '#8a97a4', Gold = '#ffc233', Sand = '#e6d5b5';
  const ROAD = .1, TAU = Math.PI * 2;
  const mod = (a, n) => ((a % n) + n) % n, noise = (a, b) => { const s = Math.sin(a * 127.1 + b * 311.7) * 43758.5453; return s - Math.floor(s); };

  const Trades = ['visser', 'contrôler', 'marteler', 'polir', 'guider', 'porter'], Pauses = ['attendre', 'regarder', 'téléphoner', "s'étirer", 'consulter'], Waiters = ['téléphoner', 'regarder', 'consulter', 'attendre', 'saluer'];
  const Iron = rgb('#aeb8c2'), Paper = rgb('#fffdf4'), Slate = rgb('#2b3440'), Orange = rgb('#ff8a2a'), clamp01 = v => Math.max(0, Math.min(1, v));

  class World {
    constructor(gl, site) {
      this.gl = gl; this.site = site;
      this.models = Models.build(gl);
      this.chunks = new Map(); this.keys = {};
      this.particles = [];
      this.manners = new Map(); this.lastManner = 0; this.drivers = new Map(); this.handed = 0; this.ajar = 0;
      this.colors = site.facilities.map(f => rgb(f.color));
      this.depth = site.facilities.map(() => 0);
      this.pops = new Map();
      this.road = Line.rounded([[62, -86], [56, -48], [38, -30], [-61, -30], [-81.6, -47], [-88, -86]], 9);
      this.trees = this.forest();
      this.atlas = this.letters();
    }

    // ------------------------------------------------------------ décor fixe
    chunk(name, key, make) {
      if (this.keys[name] === key) return false;
      this.keys[name] = key;
      this.gl.free(this.chunks.get(name));
      const mesh = make();
      if (mesh) this.chunks.set(name, this.gl.upload(mesh)); else this.chunks.delete(name);
      return true;
    }
    sync(g) {
      const s = g.state, site = this.site;
      let changed = this.chunk('nature', 1, () => this.nature());
      changed = this.chunk('land', s.zones, () => this.land(s.zones)) || changed;
      changed = this.chunk('meadow', s.zones, () => this.meadow(s.zones)) || changed;
      const works = s.facilities.map((f, i) => g.slots(i) + '.' + f.level + (g.building(i) ? 'b' : '')).join() + '/' + s.zones;
      changed = this.chunk('lots', works, () => this.lots(g)) || changed;
      changed = this.chunk('yard', works + '/' + g.stallCount + (s.parkingAt ? 'b' : '') + '/' + this.late(g), () => this.yard(g)) || changed;
      changed = this.chunk('glade', g.level(g.batch) > 0, () => g.level(g.batch) ? this.glade() : null) || changed;
      changed = this.chunk('lanes', s.facilities.map((f, i) => g.slots(i)).join() + '/' + g.stallCount, () => this.lanes(g)) || changed;
      changed = this.chunk('parc', g.stallCount, () => this.parc(g.stallCount, s.parkingLevel)) || changed;
      site.facilities.forEach((f, i) => {
        const st = s.facilities[i];
        this.depth[i] = f.role === 'station' ? g.slots(i) * site.bay - .95 : 0;
        changed = this.chunk('f' + i, st.level + '.' + st.fare, () => !st.level ? null : f.role === 'showroom' ? this.showroom(f, g.slots(i), st.level, st.fare) : f.role === 'batch' ? this.circuit(f, g.slots(i), st.level, st.fare) : this.station(f, g.slots(i), st.level, st.fare)) || changed;
      });
      const called = ((s.name || '').trim() || site.title).toUpperCase(); if (called !== this.called) { this.called = called; this.title(called); changed = true; }
      if (changed) { this.gl.fixed = [...this.chunks.values()]; this.signs(g); }
    }

    nature() {
      const m = new Mesh().paint(Ground).face([[-230, 0, -210], [210, 0, -210], [210, 0, 210], [-230, 0, 210]], [0, 1, 0]);
      for (let k = 0; k < 90; k++) m.paint(k % 2 ? '#8ac963' : '#77b952').disc(-105 + noise(k, 1) * 190, .008 + k * .0002, -70 + noise(k, 2) * 135, 2.5 + noise(k, 3) * 5, 22);
      this.country(m);
      // Route, trottoir, passage vers la station de métro.
      m.paint('#e4dccb').ribbon(this.road, 8.2, .03).paint(Asphalt).ribbon(this.road, 6.4, .045).paint(White).dashes(this.road, .13, .055, 1.6, 1.7);
      m.paint('#e4dccb').slab(-14, -36.2, 18, -30, .02, .01, 1.6).paint(Asphalt).slab(-13, -35.6, 17, -31, .02, .018, 1.4);
      m.paint(Concrete).slab(-44, -26.4, 45, -7, 0, .06, 1.4).paint(Asphalt).slab(-34, -27.8, -20, -25.9, .05, .02, .5);
      m.paint('#e9e1d1').slab(-41, -25.2, -12.9, -21.9, .06, .012, .5);
      m.paint(Asphalt).slab(-11.8, -27.6, -9, -24, .02, .05, .1);
      for (let k = 0; k < 6; k++) m.paint(White).slab(-30 + k * .75, -26.3, -29.6 + k * .75, -25.4, .06, .02, .05);
      // Entrée de métro : les clients en sortent, les clients servis y retournent sans voiture… s'ils n'ont rien acheté.
      m.at(-39.4, .06, -23.6).paint('#cfc6b4').box(0, 0, 0, 3.2, .12, 3.4, .05).paint('#39424e').box(.35, .1, 0, 2.2, .05, 2.4, .02).paint('#0f7f78').box(-1.35, .1, 0, .16, 2.3, 3.1, .05);
      for (const z of [-1.45, 1.45]) m.paint('#0f7f78').box(.1, .1, z, 2.8, .75, .14, .05).box(1.35, .1, z, .13, 2.3, .13, .03);
      m.paint('#ffbe2e').box(0, 2.35, 0, 3.2, .16, 3.4, .07).paint(Glass, { gloss: 1 }).box(0, 2.5, 0, 2.6, .05, 2.8, .02);
      for (let k = 0; k < 4; k++) m.paint('#5a6573').box(-.5 + k * .45, .1 + k * .02, 0, .1, .06, 2.3, .01);
      m.at(-27, .06, -24.3).paint(Dark).cylinder(1.9, 0, -1, .05, 2, 8).paint('#ff9f2e').box(1.9, 1.7, -1, .5, .5, .08, .04);
      m.at();
      for (let k = 0; k < 9; k++) this.lamp(m, -35 + k * 9.6, -26, 1);
      return m;
    }
    lamp(m, x, z) { m.paint('#4a5663').cylinder(x, .06, z, .06, 2.9, 7, .04).box(x, 2.92, z + .22, .1, .07, .7, .03).paint('#fff3c4', { glow: .7 }).box(x, 2.87, z + .42, .16, .06, .28, .02); }
    planter(m, x, y, z, w = 1.2, tone = 0) {
      m.paint('#c98a5a').box(x, y, z, w, .26, .42, .06).paint('#5dba5a', { sway: .15 }).sphere(x - w * .25, y + .34, z, .27, .22, 8).sphere(x + w * .22, y + .34, z, .3, .24, 8);
      m.paint(['#ff7aa8', '#ffd23f', '#ffffff', '#ff7a5c'][tone % 4], { sway: .15 });
      for (let k = 0; k < 4; k++) m.sphere(x - w * .34 + k * w * .23, y + .52 - (k % 2) * .06, z - .1 + (k % 3) * .06, .07, .06, 6);
    }

    land(zones) {
      const m = new Mesh();
      this.site.zones.slice(0, zones).forEach((z, i) => z.land.forEach(([x0, x1, z0, z1], k) => {
        if (i === 4 && k === 0) x0 = -37;                                    // le circuit garde sa pelouse
        m.paint(Concrete).slab(x0, z0, x1, z1, 0, .06, .01);
        { m.paint('#cabfa9'); for (let x = Math.ceil(x0 / 4) * 4; x < x1 - .5; x += 4) if (x > x0 + .5) m.face([[x - .03, .063, z0 + .6], [x + .03, .063, z0 + .6], [x + .03, .063, z1 - .6], [x - .03, .063, z1 - .6]], [0, 1, 0]); }
      }));
      return m;
    }

    // Seules les voies utilisées existent, comme dans le dépôt.
    lanes(g) {
      const L = g.layout, lines = [], wide = [], open = [];
      for (let i = 0; i < g.line; i++) if (g.level(i)) open.push(i);
      for (const i of open) {
        lines.push(L.route(i, g.nextGoal(i)));
        if (i === g.batch) { lines.push(new Line([L.entry(i), [-58, 24]]), new Line([[-52, 6], L.exit(i)])); continue; }
        for (let k = 0; k < g.slots(i); k++) { if (i) lines.push(L.access(i, k)); lines.push(L.leave(i, k)); }
      }
      const n = g.stallCount, north = Math.min(20, n) - 1;
      for (const k of [0, north].concat(n > 20 ? [20, n - 1] : [])) lines.push(L.toStall(k), L.fromStall(k));
      for (let k = 0; k < n; k++) { const [x, z] = L.stall(k); wide.push(new Line([[x, k < 20 ? Plan.arrive : Plan.south], [x, Plan.depart]])); }
      lines.push(L.away.slice(0, 13));
      const m = new Mesh();
      m.paint(Kerb); lines.forEach(l => m.ribbon(l, 1.86, .072)); wide.forEach(l => m.ribbon(l, 1.95, .072));
      m.paint(Asphalt); lines.forEach(l => m.ribbon(l, 1.52, .084)); wide.forEach(l => m.ribbon(l, 1.97, .084));
      m.paint('#8794a1');
      for (const l of open.map(i => L.route(i, g.nextGoal(i))).concat([L.toStall(north), L.fromStall(north)])) for (let d = 2; d < l.length - 1; d += 4.6) {
        const [x, z] = l.point(d), [a, b] = l.dir(d, .3), p = (f, s) => [x + a * f - b * s, .092, z + b * f + a * s];
        m.face([p(.34, 0), p(-.14, .34), p(-.02, 0)], [0, 1, 0]).face([p(.34, 0), p(-.02, 0), p(-.14, -.34)], [0, 1, 0]);
      }
      return m;
    }

    parc(n, level) {
      const m = new Mesh(), L = this.site.parking.stall, north = Math.min(20, n), row = (count, z, up) => {
        m.paint('#cfd8de');
        for (let k = 0; k <= count; k++) m.box(1 + (k - .5) * L, .085, z, .07, .012, 2.5, .002);
        for (let k = 0; k < count; k++) m.box(1 + k * L, .085, z + up * 1.25, L, .012, .07, .002);
      };
      row(north, -12.5, -1);
      if (n > 20) row(n - 20, -19.5, 1);
      const end = 1 + (north - .5) * L;
      // Clôture basse, bornes et lampadaires : le parc se lit de loin.
      for (let x = 0; x <= end; x += 3.9) { m.paint('#4a5663').cylinder(x, .06, -7.55, .05, .5, 6); if (x + 3.9 <= end) m.paint('#ffbe2e').beam([x, .46, -7.55], [x + 3.9, .46, -7.55], .06); }
      for (let x = 3; x < end; x += 9.75) this.lamp(m, x + .92, -14.6);
      if (level >= 3) for (let k = 0; k < Math.min(5, level); k++) this.planter(m, 2 + k * 4.2 > end ? end : 2 + k * 4.2, .06, -7, 1.3, k);
      // Guérite et portique d'entrée.
      m.paint('#0f7f78').box(-7.1, .06, -7.2, 1.3, 1.5, 1.2, .1).paint(Glass, { gloss: 1 }).box(-7.1, .75, -7.78, 1, .55, .08, .03).paint(White).box(-7.1, 1.56, -7.2, 1.6, .14, 1.5, .06);
      m.paint('#ffbe2e').box(-6.1, .06, -8, .18, 2.7, .18, .04).box(-3.9, .06, -8, .18, 2.7, .18, .04).paint('#0f7f78').box(-5, 2.35, -8, 3.2, .74, .2, .08);
      if (level >= 7) { m.paint(Steel).cylinder(end + .3, .06, -9.8, .09, 4, 8).paint(Gold, { glow: .3 }).sphere(end + .3, 4.2, -9.8, .24, .24, 10); }
      return m;
    }

    // Une station : une travée équipée par poste, et une halle derrière qui recule et grandit avec le niveau.
    station(f, slots, level, fare) {
      const m = new Mesh().at(f.x, 0, f.z), bay = this.site.bay, back = slots * bay - .95, dir = f.dir, tone = f.color, soft = mix(tone, '#ffffff', .72), deep = mix(tone, '#1c2430', .35);
      for (let k = 0; k < slots; k++) {
        const z = k * bay;
        m.paint(soft).box(0, .06, z, 5.2, .035, 1.9, .015).paint(mix(tone, '#ffffff', .25));
        for (const x of [-2.5, 2.5]) m.box(x, .062, z, .1, .036, 1.9, .01);
        this.bench(m, f, level, 0, .06, z, k);
      }
      // Halle
      const h = 2.1 + level * .26, w = 8.7, d = 2.7 + level * .12, zc = back + .2 + d / 2;
      m.paint(Cream).box(0, .06, zc, w, h, d, .1).paint(tone).box(0, .06, zc, w + .1, .5, d + .1, .06).box(0, h - .16, zc, w + .16, .26, d + .16, .06);
      m.paint(Sand); for (let k = 0; k <= 4; k++) m.box(-w / 2 + .18 + k * (w - .36) / 4, .5, back + .19, .3, h - .66, .09, .02); for (const e of [-1, 1]) for (let k = 0; k < 2; k++) m.box(e * w / 2, .5, zc - d / 4 + k * d / 2, .09, h - .66, .34, .02);
      const teeth = level >= 4 ? 5 : level >= 2 ? 4 : 3, tw = (w - .3) / teeth, th = .62 + level * .1;
      for (let k = 0; k < teeth; k++) {
        const x = -w / 2 + .15 + k * tw, flip = dir > 0;
        const p = flip ? [[x, h + .06], [x + tw, h + .06], [x + tw, h + .1], [x + .12, h + th]] : [[x, h + .06], [x + tw, h + .06], [x + tw - .12, h + th], [x, h + .1]];
        m.paint(k % 2 ? mix(tone, '#1c2430', .1) : mix(tone, '#ffffff', .12)).extrude(p, d / 2 - .1, .04, zc);
        m.paint(Glass, { gloss: 1, glow: .08 }); const gx = flip ? x + .02 : x + tw - .02; m.box(gx, h + .2, zc, .06, th - .3, d - .7, .02);
      }
      // Portes et vitres de façade
      const doors = level >= 3 ? 3 : 2;
      for (let k = 0; k < doors; k++) {
        const x = (k - (doors - 1) / 2) * 2.55;
        m.paint(deep).box(x, .06, back + .2, 1.75, 1.35, .1, .04).paint(Steel); for (let j = 0; j < 4; j++) m.box(x, .16 + j * .29, back + .15, 1.55, .2, .05, .02);
      }
      m.paint(tone).box(0, h - .9, back + .08, 5.6 + f.sign.length * .12, 1.2, .22, .08).paint(White).box(0, h - .82, back - .03, 5.4 + f.sign.length * .12, 1.04, .04, .02);
      this.signAt = this.signAt || {}; this.signAt[f.id] = { x: f.x, y: h - .3, z: f.z + back - .07, w: 5.1 + f.sign.length * .12, h: .92 };
      this.crown(m, f, level, w, h, zc, d);
      for (let k = 0; k < fare - 1; k++) this.planter(m, -3.6 + k * 2.4, .06, -1.75, 1.25, k);
      if (fare > 4) for (const x of [-4.35, 4.35]) m.paint(Gold, { gloss: 1 }).cylinder(x, .06, back - .1, .07, 2.4, 8).sphere(x, 2.56, back - .1, .16, .16, 10);
      return m;
    }

    // Ce que chaque métier pose sur le toit : on reconnaît la halle sans lire l'enseigne.
    crown(m, f, level, w, h, z, d) {
      const top = h + .5, chimney = (x, r, t) => m.paint('#c7bda9').cylinder(x, h, z + .4, r, t, 12, r * .85).paint(f.color).cylinder(x, h + t - .3, z + .4, r * .95, .2, 12);
      switch (f.id) {
        case 'chassis': for (let k = 0; k < Math.min(3, level); k++) chimney(-3.4 + k * .95, .27, 1.7 + k * .25); break;
        case 'moteurs': for (let k = 0; k < 1 + (level > 2); k++) m.paint(Steel, { gloss: .8 }).roll(2.2 - k * 2.6, top + .55, z, .52, 1.6, 'x', 16).paint('#e07b2a').roll(2.2 - k * 2.6, top + .55, z, .55, .2, 'x', 16); break;
        case 'carrosserie': for (let k = 0; k < 2 + (level > 3); k++) m.paint(Steel).box(-2.8 + k * 2.6, top, z, 1.3, .7, 1.2, .1).paint(Dark).disc(-2.8 + k * 2.6, top + .71, z, .42, 14); break;
        case 'peinture': ['#e5383b', '#ffd23f', '#2f80ed', '#3fb96f', '#f06ba8'].slice(0, Math.min(5, level + 1)).forEach((c, k) => m.paint('#eef2f5', { gloss: .6 }).cylinder(-3.2 + k * 1.55, h, z, .5, 1.35, 14).paint(c, { gloss: .8 }).cylinder(-3.2 + k * 1.55, h + .75, z, .53, .4, 14).sphere(-3.2 + k * 1.55, h + 1.33, z, .5, .18, 14)); break;
        case 'habitacle': m.paint('#a4643a').box(-2.4, top - .1, z, 1.7, .4, 1.3, .15).box(-3.1, top + .1, z, .36, 1.2, 1.3, .15).paint('#c98a5a').box(-2.3, top + .28, z, 1.3, .16, 1.1, .07); if (level > 2) m.paint(Steel).box(2.2, top, z, 1.4, .6, 1.2, .1); break;
        case 'vitrages': for (let k = 0; k < Math.min(4, level); k++) m.paint('#8fd3e8', { gloss: 1, glow: .12 }).box(-2.8 + k * 1.3, top - .1, z, .09, 1.35, 1.7, .03).paint(Dark).box(-2.8 + k * 1.3, top - .14, z, .3, .16, 1.8, .03); break;
        case 'electronique': m.paint(Steel).cylinder(-2.6, h, z, .08, 2, 8).paint(White, { gloss: .5 }).sphere(-2.6, h + 2, z, .75, .32, 16, Math.PI / 2).paint('#7fe3ff', { glow: .9 }).sphere(-2.6, h + 2.32, z, .13, .13, 8); for (let k = 0; k < level; k++) m.paint('#1f3f74', { gloss: 1 }).box(-.6 + k * .95, top + .1, z, .8, .08, 1.5, .02); break;
        case 'controle': m.paint('#ffffff').box(-2.4, top - .2, z, 1.8, 1.2, 1.5, .12).paint(Glass, { gloss: 1 }).box(-2.4, top + .3, z, 1.86, .45, 1.56, .04).paint('#2c9b5b', { glow: .3 }).beam([1.2, top + .7, z - .9], [1.8, top + .2, z - .9], .24).beam([1.8, top + .2, z - .9], [2.9, top + 1.35, z - .9], .24); break;
        case 'soufflerie': m.paint('#eef4f8', { gloss: .5 }).roll(-2, top + .75, z, 1.0, 2.2, 'x', 20).paint('#3b8fd9').roll(-2, top + .75, z, 1.05, .3, 'x', 20).roll(-3, top + .75, z, 1.05, .2, 'x', 20).paint(Dark).roll(-3.12, top + .75, z, .8, .02, 'x', 20); break;
      }
      if (level >= 5) { m.paint(Steel).cylinder(w / 2 - .5, h, z, .05, 2.6, 7).paint(Gold, { gloss: 1 }).sphere(w / 2 - .5, h + 2.65, z, .12, .12, 8).paint(f.color, { sway: .6 }).box(w / 2 - 1.1, h + 1.75, z, 1.1, .7, .04, .01); }
    }

    // L'équipement fixe d'un poste. Les parties mobiles sont dans work().
    bench(m, f, level, x, y, z, k) {
      const gantry = (color, h, xs, w = 1.02) => { for (const gx of xs) { m.paint(color).box(gx, y, z - w, .13, h, .13, .03).box(gx, y, z + w, .13, h, .13, .03).box(gx, y + h - .06, z, .15, .14, w * 2 + .13, .03); } };
      switch (f.id) {
        case 'moteurs': gantry('#f0a02e', 2.0, [-.75, 1.05]); m.paint(Steel).box(.15, y + 1.98, z, 2.1, .12, .16, .03); break;
        case 'peinture': gantry('#ffffff', 1.85, [-1.55, 0, 1.55]); m.paint('#f7d9ec', { gloss: 1 }).box(0, y + 1.83, z + .5, 3.2, .06, 1.0, .02).paint('#c04a9b').box(0, y, z + 1.06, 3.2, .5, .07, .03); break;
        case 'habitacle': gantry('#a4643a', 1.95, [-1.2]); m.paint('#d9a06b').box(1.55, y, z + 1.08, 1.0, .5, .5, .06).paint('#7a4a2b').box(1.55, y + .5, z + 1.08, .5, .2, .36, .06); break;
        case 'vitrages': for (let j = 0; j < 3; j++) m.paint('#8fd3e8', { gloss: 1, glow: .1 }).box(1.35 + j * .17, y + .1, z + 1.12, .04, .82, .66, .01); m.paint(Dark).box(1.5, y, z + 1.12, .7, .12, .74, .03); break;
        case 'electronique': gantry('#6a5bd0', 1.7, [0]); for (const q of [-1.5, 1.5]) m.paint(Dark).box(q, y, z + 1.08, .08, .8, .08, .02).box(q, y + .75, z + 1.08, .72, .48, .08, .03).paint('#7fe3ff', { glow: .8 }).box(q, y + .8, z + 1.03, .6, .37, .02, .005); break;
        case 'controle': for (const q of [-1.3, 0, 1.3]) { m.paint('#ffffff').box(q, y, z - 1.0, .16, 1.75, .12, .03).box(q, y, z + 1.0, .16, 1.75, .12, .03).box(q, y + 1.7, z, .16, .1, 2.1, .03).paint('#fdffe8', { glow: .9 }).box(q, y + 1.66, z, .1, .04, 1.8, .01); } break;
        case 'soufflerie': m.paint('#3b8fd9').roll(0, y + 1.02, z + 1.22, 1.04, .2, 'z', 24, false).paint('#234f7a').roll(0, y + 1.02, z + 1.3, .98, .02, 'z', 24).paint('#3b8fd9').box(-.8, y, z + 1.22, .2, .35, .3, .04).box(.8, y, z + 1.22, .2, .35, .3, .04); break;
        default: m.paint(Steel).box(0, y, z + 1.18, 2.9, .1, .36, .03);
      }
    }

    showroom(f, desks, level, fare) {
      const m = new Mesh().at(f.x, .06, f.z), t = f.color, w = 13, front = -3.5, back = 4.4, h = 2.9 + level * .16;
      m.paint('#f7f1e3').slab(-w / 2, front, w / 2, back, 0, .03, .4).paint(mix(t, '#ffffff', .72)).slab(-w / 2 + .5, front + .5, w / 2 - .5, back - .3, .03, .004, .3);
      m.paint('#e8c46e').slab(-.85, front - 1.9, .85, front + 2.6, .034, .006, .1);                             // tapis vers les guichets
      // Un vrai bâtiment, ouvert comme une maison de poupée : quatre murs, une entrée, une sortie, un toit en volume sur le salon.
      m.paint(Cream).box(0, 0, back, w, h, .3, .08).paint(t).box(0, 0, back - .06, w + .1, .4, .34, .05);
      m.paint(Glass, { gloss: 1, glow: .1 }); for (let k = 0; k < 6; k++) m.box(-5.3 + k * 2.12, .55, back - .17, 1.85, h - 1.7, .06, .03);
      m.paint(White).box(0, h, back - .7, w + .7, .2, 2.2, .09).paint(t).box(0, h + .02, back - 1.82, w + .8, .3, .16, .06);
      m.paint(mix(t, '#ffffff', .1)).frustum(0, h + .2, back - .62, w + .5, 2, 1.15, w - 1.6, .5, 0).paint(mix(t, '#1c2430', .22)); for (let k = 0; k < 7; k++) m.beam([-5.4 + k * 1.8, h + 1.34, back - .62], [-6 + k * 2, h + .24, back + .36], .09);
      m.paint(White).box(0, h + 1.33, back - .62, w - 1.4, .1, .62, .04);
      // Murs de côté : pleins en bas, vitrés en haut, deux teintes. À l'est, la porte par où l'on rejoint sa voiture.
      const wall = (x, z0, z1) => {
        const zc = (z0 + z1) / 2, d = z1 - z0; m.paint(Cream).box(x, 0, zc, .18, 1, d, .04).paint(Sand).box(x, 0, zc, .22, .34, d + .02, .03).paint(Glass, { gloss: 1, glow: .08 }).box(x, 1, zc, .07, h - 1.3, d - .1, .02).paint(t).box(x, h - .32, zc, .2, .32, d, .04);
        for (const z of [z0, z1]) m.paint(White).box(x, 0, z, .24, h, .2, .05);
      }, side = w / 2 - .1;
      wall(-side, front + .1, -.2); wall(-side, -.2, back - .1); wall(side, front + .1, -2.45); wall(side, -.75, back - .1);
      m.paint(t).box(side, 2.1, -1.6, .26, h - 2.1, 1.7, .05);
      // Façade : muret et vitrine basse, pour voir les guichets, et le portique d'entrée avec l'enseigne.
      for (const e of [-1, 1]) {
        const xc = e * (w / 2 + 1.5) / 2, half = w / 2 - 1.5; m.paint(Cream).box(xc, 0, front + .1, half, .5, .18, .04).paint(Sand).box(xc, 0, front + .08, half, .2, .22, .03).paint(Glass, { gloss: 1, glow: .08 }).box(xc, .5, front + .1, half - .1, .42, .06, .02).paint(White).box(xc, .9, front + .1, half, .08, .14, .02);
        m.paint(t).box(e * 1.5, 0, front + .1, .26, 2.5, .3, .05).paint('#e8c46e').box(e * 1.5, 0, front + .1, .34, .24, .38, .04);
        if (level >= 2) m.paint(Dark).box(e * 1.5, 1.7, front - .12, .1, .24, .14, .03).paint('#fff3c4', { glow: .9 }).sphere(e * 1.5, 1.66, front - .16, .1, .12, 8);
      }
      const sw = 6.9; m.paint(t).box(0, 2.42, front + .1, sw + .2, 1.18, .3, .08).paint(White).box(0, 2.49, front - .06, sw, 1.04, .04, .02);
      this.signAt = this.signAt || {}; this.signAt[f.id] = { x: f.x, y: 3.07, z: f.z + front - .1, w: sw - .3, h: .92 };
      // Le nom du lieu, sur le toit : c'est lui qu'on lit d'abord.
      const nw = 10.4; for (const x of [-3.6, 3.6]) m.paint(Steel).box(x, h + .2, back - 1.3, .12, .5, .12, .02);
      m.paint('#ffbe2e').box(0, h + .42, back - 1.5, nw + .24, 1.42, .2, .1).paint('#123f4a').box(0, h + .53, back - 1.62, nw, 1.2, .04, .03);
      this.signAt.lieu = { x: f.x, y: h + 1.19, z: f.z + back - 1.66, w: nw - .5, h: 1.02 };
      for (let j = 0; j < desks; j++) {
        const x = this.site.facilities.length ? -24.6 + j * 2 - f.x : 0;
        m.paint('#ffffff').box(x, .03, .55, 1.5, .62, .5, .1).paint(t).box(x, .1, .29, 1.3, .4, .05, .02).paint('#e8c46e').box(x, .64, .55, 1.6, .06, .6, .03).paint(Dark).box(x + .35, .7, .62, .34, .26, .04, .02).paint('#7fe3ff', { glow: .6 }).box(x + .35, .73, .65, .28, .2, .01, .002);
      }
      // Plateaux d'exposition : un de plus par niveau, les voitures sont posées par draw().
      this.plates = []; for (let k = 0; k < Math.min(4, level); k++) { const x = -4.6 + k * 3.05; this.plates.push([f.x + x, f.z + 2.75]); m.paint(Steel).cylinder(x, .03, 2.75, 1.32, .14, 30).paint(White, { gloss: .8 }).cylinder(x, .17, 2.75, 1.24, .04, 30).paint(Gold, { glow: .35 }).cylinder(x, .12, 2.75, 1.34, .03, 30, 1.34, false); }
      for (let k = 0; k < fare - 1; k++) this.planter(m, (k < 2 ? -5.6 + k * 1.7 : 3.9 + (k - 2) * 1.7), 0, front + .1, 1.3, k + 1);
      if (level >= 3) for (const x of [-w / 2 - .05, w / 2 + .05]) { m.paint(Steel).cylinder(x, 0, front + .4, .06, 4.2, 8).paint(t, { sway: .5 }).box(x + .42, 2.5, front + .4, .75, 1.6, .05, .02).paint(Gold).sphere(x, 4.25, front + .4, .13, .13, 8); }
      if (level >= 4) for (const x of [-5.9, 5.9]) m.paint(Glass, { gloss: 1, glow: .15 }).sphere(x, h + .35, back - .9, .55, .6, 12, 0, Math.PI / 2);
      if (level >= 5) m.paint(Gold, { gloss: 1 }).box(0, h + 1.86, back - 1.5, nw + .4, .12, .3, .05).sphere(0, h + 2.2, back - 1.5, .28, .28, 14);
      return m;
    }

    circuit(f, slots, level, fare) {
      const m = new Mesh(), loop = new Line(this.loop.p);
      m.paint('#f2f2ec').ribbon(loop, 3.7, .07).paint('#4c5661').ribbon(loop, 3.2, .084);
      for (const side of [1, -1]) for (let d = 0, k = 0; d < loop.length - .5; d += 1, k++) {       // vibreurs
        const [x, z] = loop.point(d + .5), [a, b] = loop.dir(d + .5, .5), o = side * 1.72, straight = Math.max(Math.abs(a), Math.abs(b)) > .985;
        if (straight && level < 2) continue;
        m.paint(k % 2 ? '#e5383b' : '#ffffff').face([[x - b * (o - .16) - a * .52, .095, z + a * (o - .16) - b * .52], [x - b * (o + .16) - a * .52, .095, z + a * (o + .16) - b * .52], [x - b * (o + .16) + a * .52, .095, z + a * (o + .16) + b * .52], [x - b * (o - .16) + a * .52, .095, z + a * (o - .16) + b * .52]], [0, 1, 0]);
      }
      for (let k = 0; k < slots; k++) { const [x, z] = loop.point(26 - k * this.site.grid + 1.35), [a, b] = loop.dir(26 - k * this.site.grid + 1.35); m.paint('#ffffff').beam([x - b * .8, .1, z + a * .8], [x + b * .8, .1, z - a * .8], .07); }
      const [gx, gz] = loop.point(28.2);
      for (let i = 0; i < 8; i++) for (let j = 0; j < 2; j++) m.paint((i + j) % 2 ? '#ffffff' : '#20262e').box(gx - 1.4 + i * .4, .088, gz - .2 + j * .4, .4, .012, .4, .001);
      m.paint('#d8433b').box(gx - 2.1, .06, gz, .3, 3.6, .3, .06).box(gx + 2.1, .06, gz, .3, 3.6, .3, .06).box(gx, 3.2, gz, 4.8, .9, .36, .1).paint(White).box(gx, 3.3, gz - .2, 4.4, .7, .04, .02);
      this.signAt = this.signAt || {}; this.signAt[f.id] = { x: gx, y: 3.65, z: gz - .24, w: 4, h: .6 };
      // Paddock au centre, tribune au nord, pneus dans les virages.
      m.at(-62, 0, 15).paint(Cream).box(0, .06, 1.6, 10 + level, 2, 3, .12).paint(Sand).box(0, .06, 1.6, 10.1 + level, .5, 3.1, .05); for (let k = 0; k < 5 + level; k++) m.box((k - (4 + level) / 2) * 1.6, .06, .1, .24, 1.9, .1, .02); m.paint(f.color).box(0, 2, 1.6, 10.3 + level, .28, 3.3, .08).paint(Dark); for (let k = 0; k < 4 + level; k++) m.box((k - (3 + level) / 2) * 1.6, .06, .08, 1.2, 1.4, .1, .03);
      m.paint(Concrete).slab(-6.6, -3.2, 6.6, 0, .06, .02, .5);
      if (level >= 4) m.paint(Glass, { gloss: 1 }).box(0, 2.25, 1.8, 5, 1.1, 2, .1).paint(White).box(0, 3.35, 1.8, 5.5, .16, 2.4, .07);
      m.at(-60, 0, 28.6);
      if (level >= 3) {
        const len = 12 + (level - 3) * 5;
        for (let r = 0; r < 4; r++) m.paint(r % 2 ? '#e9e2d4' : '#d8cfbd').box(0, .06, r * .95, len, .45 + r * .5, .95, .04);
        // Fond et côtés fermés, toit à deux teintes : une tribune, pas un auvent.
        m.paint(Cream).box(0, .06, 3.95, len + .3, 3.5, .2, .05).paint(Sand).box(0, .06, 3.84, len + .3, .9, .1, .03); for (const e of [-1, 1]) m.paint(Cream).box(e * (len / 2 + .1), .06, 2.4, .16, 2.3, 3.1, .04).paint(f.color).box(e * (len / 2 + .1), 2.3, 2.4, .2, .16, 3.2, .04);
        for (let k = 0; k < len; k++) { const b = (len + .5) / len; m.paint(k % 2 ? '#f4ece0' : f.color).box(-len / 2 - .25 + (k + .5) * b, 3.72, 2.6, b, .14, 3.7, .02); }
        m.paint(f.color).box(0, 3.56, .78, len + .5, .3, .14, .05); for (let k = 0; k <= 4; k++) m.paint(Steel).cylinder(-len / 2 + .3 + k * (len - .6) / 4, .06, 3.9, .1, 3.6, 8);
        this.crowd = { len, z: 28.6 };
      } else this.crowd = null;
      m.at();
      for (const [cx, cz, a0] of [[-72, 18, 1], [-72, 12, 2], [-52, 12, 3], [-52, 18, 0]]) for (let k = 0; k < 7; k++) { const t = (a0 + k / 6) * Math.PI / 2, r = 8.7; for (let j = 0; j < 2; j++) m.paint(j ? (k % 2 ? '#ffffff' : '#e5383b') : '#2b3440').cylinder(cx + Math.cos(t) * r, .02 + j * .24, cz + Math.sin(t) * r, .32, .24, 10); }
      for (let k = 0; k < fare - 1; k++) this.planter(m, -67 + k * 3.2, .06, 10.6, 1.6, k);
      if (level >= 5) for (const x of [-79.5, -44.6]) { m.paint(Steel).cylinder(x, 0, 27, .1, 6, 8).paint('#fffbe0', { glow: .9 }).box(x, 5.8, 26.8, 1.8, .7, .2, .05); }
      return m;
    }

    // ------------------------------------------------------------ enseignes
    letters() {
      const c = document.createElement('canvas'); c.width = 1024; c.height = 1024;
      const x = c.getContext('2d'), words = this.site.facilities.map(f => [f.id, f.sign, f.color]).concat([['parc', 'LIVRAISON', '#ffffff'], ['metro', 'MÉTRO', '#ffffff']]);
      x.textAlign = 'center'; x.textBaseline = 'middle';
      this.words = {};
      words.forEach(([id, text, color], k) => {
        const y = k * 74; let size = 54;
        do x.font = `900 ${size--}px "Avenir Next", "Nunito", "Trebuchet MS", system-ui, sans-serif`; while (x.measureText(text).width > 500);
        x.fillStyle = color === '#ffffff' ? color : '#' + mix(color, '#141c28', .35).map(v => Math.round(v * 255).toString(16).padStart(2, '0')).join('');
        x.fillText(text, 256, y + 42);
        const w = x.measureText(text).width + 12;
        this.words[id] = { u0: (256 - w / 2) / 1024, u1: (256 + w / 2) / 1024, v0: (y + 6) / 1024, v1: (y + 70) / 1024, ratio: w / 64 };
      });
      return c;
    }
    // Le nom du lieu occupe la colonne de droite de la planche de lettres ; il est redessiné quand on le change.
    title(text) {
      const x = this.atlas.getContext('2d'); let size = 54; x.clearRect(512, 0, 512, 74); x.textAlign = 'center'; x.textBaseline = 'middle';
      do x.font = `900 ${size--}px "Avenir Next", "Nunito", "Trebuchet MS", system-ui, sans-serif`; while (x.measureText(text).width > 490);
      x.fillStyle = '#fff6df'; x.fillText(text, 768, 42); const w = x.measureText(text).width + 12;
      this.words.lieu = { u0: (768 - w / 2) / 1024, u1: (768 + w / 2) / 1024, v0: 6 / 1024, v1: 70 / 1024, ratio: w / 64 };
    }
    signs(g) {
      const q = [], put = (id, s) => {
        const w = this.words[id]; let h = s.h * 1.32, l = h * w.ratio; if (l > s.w) { h *= s.w / l; l = s.w; }
        const a = [s.x - l / 2, s.y - h / 2, s.z, w.u0, w.v1], b = [s.x + l / 2, s.y - h / 2, s.z, w.u1, w.v1], c = [s.x + l / 2, s.y + h / 2, s.z, w.u1, w.v0], d = [s.x - l / 2, s.y + h / 2, s.z, w.u0, w.v0];
        q.push(...a, ...b, ...c, ...a, ...c, ...d);
      };
      this.site.facilities.forEach((f, i) => { if (g.level(i) && this.signAt[f.id]) put(f.id, this.signAt[f.id]); });
      if (this.signAt.lieu) put('lieu', this.signAt.lieu);
      put('parc', { x: -5, y: 2.72, z: -8.12, w: 2.9, h: .5 });
      this.gl.setSigns(q, this.atlas);
    }

    // ------------------------------------------------------------ à chaque image
    draw(g, t, dt, time, camera, o) {
      const gl = this.gl, m = this.models, s = g.state, reach = camera.reach + 4;
      const near = (x, z) => Math.abs(x - camera.x) < reach && Math.abs(z - camera.z) < reach;
      gl.begin();
      this.loop = g.layout.loop;
      this.sync(g);
      this.drawCountry(s.zones, camera, o.still ? 0 : time);

      this.still = !!o.still;
      for (const v of s.clients) if (v.car) this.drivers.set(v.car, v.look);
      for (const c of s.cars) {
        const p = g.placeCar(c, t); if (!p || !near(p.x, p.z)) continue;
        Models.drawCar(gl, m, c, p.x, ROAD, p.z, p.dx, p.dz);
        if (c.phase === 'hand') this.boarding(g, c, p, t, dt); else if (c.phase === 'away' && !(c.parts & 32)) Models.drawDriver(gl, m, this.driver(c), p.x, ROAD, p.z, p.dx, p.dz);
      }
      if (this.drivers.size > 400) this.drivers.clear();
      for (const v of s.clients) {
        const p = g.placeClient(v, t); if (!p || !near(p.x, p.z)) continue;
        const bag = v.look % 4 === 0;
        if (p.moving) { Models.drawPerson(gl, m, v.look, p.x, .1, p.z, p.dx, p.dz, p.at, { moving: true, bag, lean: v.sad ? -.16 : 0 }); continue; }
        this.body(v.look, p.x, .1, p.z, p.dx, p.dz, v.phase === 'desk' ? 'parler' : v.phase === 'wait' ? Waiters[v.spot % Waiters.length] : v.phase === 'board' ? 'regarder' : Waiters[this.manner(v.id)], v.id % 9973, time, { bag });
      }
      this.site.facilities.forEach((f, i) => { if (s.facilities[i].level && near(f.x, f.z + 5)) (f.role === 'showroom' ? this.salon(g, i, time) : f.role === 'batch' ? this.track(g, i, time) : this.work(g, i, f, time, dt, o)); });
      this.sites(g, time, near);
      this.traffic(g, time, near);
      this.dust(dt);
    }

    // ------------------------------------------------------------ gestes
    // Chacun a son geste, son rythme et son moment ; deux voisins ne tirent jamais le même. « Mouvements réduits » fige chacun dans sa pose.
    body(look, x, y, z, dx, dz, kind, seed, time, o = {}) {
      const q = (this.still ? 0 : time * (.75 + .5 * noise(seed, 7))) + noise(seed, 8) * 40, S = (k, p = 0) => Math.sin(q * k + p);
      let a = 0, b = 0, lean = 0, turn = 0, hop = 0, tool = null;
      switch (kind) {
        case 'visser': b = 1.35 + .07 * S(15); a = .85 + .08 * S(1.1); lean = -.13 + .03 * S(1.3); tool = Iron; break;
        case 'marteler': b = 1.1 + Math.abs(S(3)); a = .7; lean = -.08 - .05 * Math.abs(S(3, 1.2)); tool = Iron; break;
        case 'contrôler': a = 1.2; b = 1.3 + .12 * S(5); turn = .55 * S(.8); tool = Paper; break;
        case 'polir': a = 1.25 + .35 * S(3.6); b = 1.25 + .35 * S(3.6, 1.6); lean = -.17 + .05 * S(1.8); break;
        case 'guider': b = 2.6 + .3 * S(4.4); a = .15 + .1 * S(1.2); turn = .25 * S(.9); break;
        case 'porter': a = b = 1.5 + .45 * S(1.5); lean = -.02 - .08 * S(1.5); tool = Orange; break;
        case 'téléphoner': b = 2 + .08 * S(1.7); a = .12 * S(1.1); turn = .3 * S(.6); lean = .02 * S(1.1); tool = Slate; break;
        case 'consulter': a = S(.55) > 0 ? 1.45 : .15 + .1 * S(2); b = .12 * S(1.3); lean = -.03 + .03 * S(.9); turn = .2 * S(.5, 1); break;
        case 'attendre': a = b = -.55 + .06 * S(1.4); lean = .04 + .035 * S(1.2); turn = .35 * S(.45); break;
        case "s'étirer": { const u = Math.max(0, S(.7)); a = b = 2.9 * u * u; lean = .07 * u; turn = .15 * S(.5); break; }
        case 'regarder': a = .1 * S(1.6); b = -.1 * S(1.6); turn = .75 * S(.7); hop = .015 * Math.max(0, S(2.1)); break;
        case 'parler': b = .9 + .45 * S(2.9); a = .45 + .35 * S(2.1, 1); lean = -.04 + .03 * S(1.7); turn = .12 * S(1.1); break;
        case 'taper': a = 1.3 + .1 * S(11); b = 1.3 + .1 * S(13, 1); lean = -.07 + .02 * S(.9); turn = .15 * S(.5); break;
        case 'saluer': b = 2.5 + .35 * S(6); a = .1 * S(1.5); hop = .04 * Math.max(0, S(4)); break;
      }
      const c = Math.cos(turn), d = Math.sin(turn);
      Models.drawPerson(this.gl, this.models, look, x, y, z, dx * c - dz * d, dz * c + dx * d, 0, Object.assign({ left: a, right: b, lean, hop, tool }, o));
    }
    manner(id) { if (this.manners.size > 300) this.manners.clear(); if (!this.manners.has(id)) this.manners.set(id, this.lastManner = (this.lastManner + 1 + id % 3) % Waiters.length); return this.manners.get(id); }
    driver(c) { return this.drivers.has(c.id) ? this.drivers.get(c.id) : (c.buyer || 0) % 997; }
    // La remise des clés : la portière s'ouvre à l'arrêt, le client monte, elle se referme, la voiture part.
    boarding(g, c, p, t, dt) {
      const gl = this.gl, m = this.models;
      if (this.handed !== c.id) { this.handed = c.id; this.ajar = 0; }
      const left = (c.until - g.tick - t + 1) / 15;                                                           // ouverte le temps de monter, puis refermée avant le départ
      this.ajar = clamp01(this.ajar + (c.until && left < .56 ? -dt / .24 : dt / .16));
      Models.drawDoor(gl, m, c, p.x, ROAD, p.z, p.dx, p.dz, this.ajar * this.ajar * (3 - 2 * this.ajar));
      if (!c.until) return;
      const q = Math.min(1, (1 - left) * 2.2);                          // le temps de s'asseoir
      if (q < 1) Models.drawPerson(gl, m, this.driver(c), p.x + .1 * (1 - q) + p.dx * -.3 * q, .1 + .1 * Math.sin(q * Math.PI), p.z + .8 - .72 * q, 0, -1, q * .8, { moving: true });
      else if (!(c.parts & 32)) Models.drawDriver(gl, m, this.driver(c), p.x, ROAD, p.z, p.dx, p.dz);
    }

    // Les postes au travail.
    work(g, i, f, time, dt, o) {
      const gl = this.gl, m = this.models, st = g.state.facilities[i], n = g.slots(i), color = this.colors[i], bay = this.site.bay, dir = f.dir, y = .06;
      const crew = Math.min(n * 2, n - 1 + st.speed);
      for (let k = 0; k < n; k++) {
        const c = g.taken[i][k], on = !!c && c.phase === 'work' && g.tick < c.until, p = on ? Math.min(1, (g.tick - c.since) / Math.max(1, c.until - c.since)) : 0, z = f.z + k * bay, x = f.x;
        const spark = (sx, sy, sz, tint, rate = 9) => { if (on && o.particles && Math.random() < dt * rate) this.spark(sx, sy, sz, tint); };
        if (f.id === 'chassis' || f.id === 'carrosserie' || f.id === 'vitrages') {
          const arms = f.id === 'vitrages' ? [-.95] : [-.95, .95];
          arms.forEach((ax, j) => {
            const sway = on ? Math.sin(time * 2.6 + j * 2 + k) * .16 : 0, a = on ? 1.15 + sway : 2.0, b = on ? -.62 - sway * 1.3 : -.95;
            const tip = Models.drawArm(gl, m, x + ax * dir, y, z + 1.2, sway * 1.4, -1, a, b, f.id === 'vitrages' ? rgb('#23a6a0') : rgb('#ff8a2a'), .92);
            if (f.id === 'vitrages') { if (!on || p < .8) gl.put(m.pane, tip[0], tip[1] - .08, tip[2], dir, 0); }
            else spark(tip[0], tip[1], tip[2], j ? [1, .85, .4] : [1, .7, .2], 14);
          });
        }
        if (f.id === 'moteurs') { const h = on ? 1.75 - Math.min(1, p * 1.7) * 1.05 : 1.75; if (p < .78) gl.put(m.motor, x + .62 * dir, y + h, z, dir, 0); gl.put(m.cable, x + .62 * dir, y + h, z, 1, 0, null, 1, 1.95 - h); }
        if (f.id === 'habitacle') { const h = on ? 1.6 - Math.min(1, p * 1.6) * .85 : 1.6; if (p < .8) gl.put(m.seat, x - .3 * dir, y + h, z, dir, 0); gl.put(m.cable, x - .3 * dir, y + h, z, 1, 0, null, 1, 1.9 - h); }
        if (f.id === 'peinture') {
          const bar = x + Math.sin(time * 1.7 + k) * (on ? 1.05 : 0), hue = c ? Models.Hues[c.hue] : [1, 1, 1];
          gl.put(m.scan, bar, y + .35, z + .86, 1, 0, on ? hue : [.8, .8, .85], 1.6, 1.2);
          if (on && o.particles && Math.random() < dt * 16) this.puff(bar, .5 + Math.random() * .5, z + .7, hue, .34, -.6);
        }
        if (f.id === 'electronique' && on) for (const q of [-.5, .5]) gl.put(m.scan, x + Math.sin(time * 2.2 + k + q) * .9, y + .3, z + q * 1.35, 1, 0, [.45, .9, 1], 1, .8);
        if (f.id === 'controle' && on) { const q = x + (p * 2.6 - 1.3); for (const e of [-.7, .7]) gl.put(m.scan, q, y + .15, z + e, 1, 0, [.35, 1, .55], 1.2, 1.25); }
        if (f.id === 'soufflerie') {
          gl.put(m.fan, x, y + 1.02, z + 1.12, 1, 0, null, .96, .96, time * (on ? 11 : 1.5));
          if (on && o.particles && Math.random() < dt * 14) this.puff(x + (Math.random() - .5) * 1.7, .4 + Math.random(), z + .95, [.86, .95, 1], .16, -3.2);
        }
        for (let j = 0; j < 2; j++) if (k + j * n < crew) {
          const px = x + (j ? 1.78 : -1.78) * dir, pz = z + (f.id === 'soufflerie' ? .85 : 1.0);
          this.body(i * 37 + k * 11 + j * 5, px, .08, pz, (j ? -1 : 1) * dir * .75, -.66, on || this.still ? Trades[(k * 2 + j + i) % Trades.length] : Pauses[(k * 2 + j + i) % Pauses.length], i * 101 + k * 13 + j * 7, time, { shirt: color, pants: [.25, .3, .38], helmet: f.id === 'peinture' ? [1, 1, 1] : [1, .78, .2] });
        }
      }
      if (f.id === 'chassis' && o.particles && Math.random() < dt * 1.6) { const l = g.level(i); this.puff(f.x - 3.4 + Math.floor(Math.random() * Math.min(3, l)) * .95, 4.6, f.z + this.depth[i] + 2.1, [.95, .95, .93], .5, 0, .9); }
    }

    salon(g, i, time) {
      const gl = this.gl, m = this.models, n = g.slots(i);
      for (let j = 0; j < n; j++) {
        const v = g.taken[i][j], busy = v && v.phase === 'desk', [x] = g.layout.desk(j);
        this.body(401 + j * 13, x - .1, .1, -13.75, 0, -1, busy || this.still ? j % 2 ? 'taper' : 'parler' : Pauses[j * 2 % Pauses.length], 700 + j * 17, time, { shirt: this.colors[i], pants: [.2, .24, .3] });
      }
      (this.plates || []).forEach(([x, z], k) => {
        const a = time * .35 + k * 1.7, parts = g.state.facilities.reduce((q, f, j) => j < g.line && f.level ? q | 1 << j : q, 0);
        Models.drawCar(gl, m, { look: k % 3, hue: [0, 5, 2, 4][k], parts }, x, .27, z, Math.cos(a), Math.sin(a));
      });
    }

    track(g, i, time) {
      const gl = this.gl, m = this.models, st = g.state.facilities[i], [gx, gz] = this.loop.point(28.2);
      const go = st.runUntil && g.tick - st.runFrom < 60;
      this.body(77, gx - 2.6, .08, gz - 1.1, 1, .4, go || this.still ? 'guider' : 'regarder', 77, time, { shirt: [1, 1, 1] });
      gl.put(m.chip, gx - 2.45, 1.5 + (go ? Math.sin(time * 14) * .25 : 0), gz - 1.1, 1, 0, go ? [.2, .75, .35] : [.9, .2, .2], .34, .26);
      for (let k = 0; k < Math.min(st.speed + 1, 6); k++) this.body(500 + k * 17, -66 + k * 1.7, .08, 13.2 - (k % 2) * .9, .2, -1, st.runUntil && !this.still ? Pauses[k % Pauses.length] : Trades[k % Trades.length], 500 + k, time, { shirt: this.colors[i], helmet: [.95, .95, .95], pants: [.2, .24, .3] });
      // Dans la tribune, pas de spectateurs sortis de nulle part : les équipes de l'usine en pause, par couleur d'atelier.
      if (this.crowd) {
        const len = this.crowd.len; let teams = 0; for (let j = 0; j < g.line; j++) if (g.level(j)) teams++;
        for (let k = 0; k < len * .9; k++) {
          const r = k % 4, x = -60 - len / 2 + .7 + (Math.floor(k / 4) + .5 * (r % 2)) * 4 * (len - 1.4) / (len * .9);
          this.body(k * 29 + 3, x, .5 + r * .5, 28.6 + r * .95, 0, -1, st.runUntil && !this.still ? ['saluer', "s'étirer", 'regarder'][(k + r) % 3] : Pauses[(k + r) % Pauses.length], 900 + k, time, { shirt: this.colors[Math.floor(k * 5 / 4) % Math.max(1, teams)], pants: [.2, .24, .3], helmet: k % 3 ? undefined : [1, .78, .2] });
        }
      }
    }

    // Chantiers : grue, caisses, cônes. Le bâtiment n'apparaît que terminé.
    sites(g, time, near) {
      const gl = this.gl, m = this.models, crane = (x, z, w) => {
        const a = Math.sin(time * .5 + x) * 1.2 + 1.6;
        gl.put(m.mast, x, .06, z, 1, 0, null, .8); gl.put(m.jib, x, 5.0, z, Math.cos(a), Math.sin(a), null, .8);
        gl.put(m.cable, x + Math.cos(a) * 2.6, 2.6, z + Math.sin(a) * 2.6, 1, 0, null, 1, 2.4); gl.put(m.crate, x + Math.cos(a) * 2.6, 2.1, z + Math.sin(a) * 2.6, 1, 0);
        for (let k = 0; k < 4; k++) gl.put(m.cone, x - w / 2 + k * w / 3, .07, z - 1.9, 1, 0);
        gl.put(m.crate, x + 1.5, .06, z - .4, .9, .4); gl.put(m.crate, x + 1.5, .6, z - .4, .8, -.5, null, .8);
        for (let k = 0; k < 2; k++) this.body(91 + k * 8, x - 1.5 + k * 3.6, .08, z - 1.2, k ? -1 : 1, 0, k ? 'guider' : 'marteler', 91 + k, time, { helmet: [1, .75, .15], shirt: [1, .5, .15] });
      };
      this.site.facilities.forEach((f, i) => { if (!g.building(i)) return; const z = f.role === 'showroom' ? f.z + 6 : f.role === 'batch' ? 20.5 : f.z + (g.level(i) ? this.depth[i] + 1.4 : 4); if (near(f.x, z)) crane(f.role === 'batch' ? -55 : g.level(i) ? f.x + 3.3 : f.x, z, 5); });
      if (g.state.parkingAt) crane(1 + Math.min(20, g.stallCount) * this.site.parking.stall + 1.5, -12, 4);
    }

    // La route : quelques passages, le car de clients, le porte-voitures quand une offre attend.
    traffic(g, time, near) {
      const gl = this.gl, m = this.models, road = this.road;
      for (let k = 0; k < 2; k++) {                                       // voie sud, vers l'est
        const d = road.length - mod(time * 5.2 + k * 97, road.length), [x, z] = road.point(d), [e, f] = road.dir(d, 1.4), px = x - f * 1.6, pz = z + e * 1.6;
        if (near(px, pz)) Models.drawCar(gl, m, { look: k * 2, hue: 5 + k * 4, parts: 255 }, px, .06, pz, -e, -f, 1.05);
      }
      const s = g.state, w = s.wallet;
      const ease = q => q * q * (3 - 2 * q);
      if (s.coachArrival) { const q = ease(g.coachProgress), leaving = s.coachEnd > 0, x = leaving ? -27 - (1 - q) * 40 : -27 + (1 - q) * 46; gl.put(m.coach, x, .06, -26.75, -1, 0, null, .95); }
      this.offer = null;
      if (w.offer) {
        const q = ease(Math.min(1, (w.clock - w.shownAt + g.tick % 30 / 30) / 3)), x = 2 - (1 - q) * 44, z = -34.3 + Math.min(1, (1 - q) * 5) * 2.7;
        gl.put(w.offer === 'prime' ? m.truck : m.coach, x, .06, z, 1, 0);
        if (w.offer === 'prime') for (let k = 0; k < 4; k++) Models.drawCar(gl, m, { look: k % 3, hue: [2, 0, 5, 8][k], parts: 255 }, x - 1.9 + (k % 2) * 2.4, k < 2 ? .78 : 2.14, z, 1, 0, .92);
        this.offer = { x, z, kind: w.offer };
      }
    }

    // ------------------------------------------------------------ particules
    spark(x, y, z, c) { const a = Math.random() * TAU; this.particles.push({ x, y, z, vx: Math.cos(a) * 1.5, vy: 1.5 + Math.random() * 1.6, vz: Math.sin(a) * 1.5, g: 8, c, s: .07, life: .45, age: 0, chip: true }); }
    puff(x, y, z, c, s, vz = 0, vy = .25) { this.particles.push({ x, y, z, vx: (Math.random() - .5) * .3, vy, vz, g: 0, c, s, life: .9 + Math.random() * .4, age: 0 }); }
    burst(x, z, colors, n = 46) {
      for (let k = 0; k < n; k++) { const a = Math.random() * TAU, v = 1.5 + Math.random() * 3.4; this.particles.push({ x, y: 1.4, z, vx: Math.cos(a) * v, vy: 4 + Math.random() * 4, vz: Math.sin(a) * v, g: 9, c: colors[k % colors.length], s: .13, life: 1.5, age: 0, chip: true }); }
      for (let k = 0; k < 14; k++) this.puff(x + (Math.random() - .5) * 6, .3, z + (Math.random() - .5) * 4, [.93, .89, .82], .8, 0, .7);
    }
    dust(dt) {
      const gl = this.gl, m = this.models;
      if (this.particles.length > 500) this.particles.splice(0, this.particles.length - 500);
      this.particles = this.particles.filter(p => {
        p.age += dt; if (p.age >= p.life) return false;
        p.vy -= p.g * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt;
        if (p.y < .08) { p.y = .08; p.vy *= -.3; p.vx *= .6; p.vz *= .6; }
        const q = p.age / p.life, s = p.chip ? p.s * (1 - q * .6) : p.s * Math.sin(Math.PI * Math.min(1, .15 + q * .85));
        gl.put(p.chip ? m.chip : m.puff, p.x, p.y, p.z, Math.cos(p.age * 9), Math.sin(p.age * 9), p.c, s, s, p.chip ? p.age * 7 : 0);
        return true;
      });
    }

    // ------------------------------------------------------------ ce qu'on touche
    // Rend l'index du bâtiment, PARC, 'offer', ou null. On essaie le toit avant le sol.
    pick(g, camera, px, py) {
      if (this.offer) { const [ox, oy] = camera.project(this.offer.x, 1.4, this.offer.z), r = 3.4 * camera.scale; if (Math.abs(px - ox) < r && Math.abs(py - oy) < r * .7 + 16) return 'offer'; }
      for (const h of [2.4, 1.2, 0]) {
        const [x, z] = camera.ground(px, py, h);
        for (let i = 0; i < this.site.facilities.length; i++) {
          const f = this.site.facilities[i]; if (!g.level(i) && !g.building(i)) continue;
          const d = this.depth[i], hit = f.role === 'showroom' ? x > -26.4 && x < -12.6 && z > (h ? -13 : -19.6) && z < -10 : f.role === 'batch' ? x > -80 && x < -44 && z > 4 && z < 33
            : x > f.x - 4.7 && x < f.x + 4.7 && z > (h ? f.z + d : f.z - 1.4) && z < f.z + d + 3.6 + (d ? 0 : 5);
          if (hit) return i;
        }
        if (!h && x > -8 && x < 2 + Math.min(20, g.stallCount) * 1.95 && z > (g.stallCount > 20 ? -24 : -17) && z < -6.4) return PARC;
      }
      return null;
    }
    // Où regarder quand on ouvre une fiche.
    // Ce qui doit tenir dans l'écran quand on ouvre une fiche : le bâtiment, son toit, sa grue, son cadran.
    subject(g, i) {
      const s = g.state;
      if (i === PARC) {
        const n = g.stallCount, x1 = 1 + (Math.min(20, n) - .5) * this.site.parking.stall + (s.parkingAt ? 5 : .4), x0 = Math.max(-7.8, x1 - 24), z = n > 20 ? -21.2 : -17, l = [[x0, 0, z], [x1, 0, z], [x0, 0, -6.4], [x1, 0, -6.4], [x0, 3, -8]];
        return s.parkingAt ? l.concat([[x1 - 5, 7, -12], [x1, 6, -12]]) : l;
      }
      const f = this.site.facilities[i], L = s.facilities[i].level, on = g.building(i), box = (x, z0, z1, y = 0) => [[f.x - x, y, f.z + z0], [f.x + x, y, f.z + z0], [f.x - x, y, f.z + z1], [f.x + x, y, f.z + z1]];
      const [cx, cy, cz] = this.crest(g, i), dial = on ? [[cx - 1, cy + (L ? 2.4 : 1.3), cz], [cx + 1, cy + (L ? 2.4 : 1.3), cz]] : [];
      if (f.role === 'batch') return (L ? [[-80, 0, 4.5], [-44, 0, 4.5], [-80, 0, 26], [-44, 0, 26], [-75.5, 4, 14], [-62, 5.4, 15]] : on ? [[-61, 0, 17], [-49, 0, 17], [-61, 0, 24], [-49, 0, 24]] : box(9.3, -1.5, 7)).concat(dial);
      if (f.role === 'showroom') { const h = 3 + L * .16; return box(6.9, -4.4, 4.5).concat(box(6.9, 3, 4.4, h + .2), box(5.4, 2.8, 3, h + (L > 4 ? 2.5 : 1.9)), on ? [[f.x + 5.9, 6, f.z + 6]] : [], dial); }
      if (!L) return box(4.8, -1.5, 7).concat(box(4, 5, 6, 1.6), on ? [[f.x - 2.7, 5.6, f.z + 4], [f.x + 2.7, 5.6, f.z + 4]] : [], dial);
      const back = this.depth[i] + .2, d = 2.7 + L * .12, h = 2.1 + L * .26;
      return box(4.8, -1.6, back + d).concat(box(4.5, back, back + d, h + .4), box(3.9, back + d / 2, back + d / 2, h + (L > 4 ? 2.8 : 2.3)), on ? [[f.x + 5.9, 5.6, f.z + this.depth[i] + 1.4]] : [], dial);
    }
    // Où se pose le cadran d'un chantier : sur la grue d'une parcelle, au-dessus du toit d'un bâtiment ouvert, jamais sur son enseigne.
    crest(g, i) {
      const f = this.site.facilities[i], L = g.level(i);
      if (f.role === 'batch') return [-55, 5.6, 20.5];
      if (f.role === 'showroom') return [f.x, 3 + L * .16 + 1.9, f.z + 2.9];
      return L ? [f.x, 2.1 + L * .26 + .75 + L * .1, f.z + this.depth[i] + 1.6 + L * .06] : [f.x, 5.6, f.z + 4];
    }
    anchor(g, i) {
      if (i === PARC) return [Math.min(14, 1 + g.stallCount * .8), -13, 11];
      const f = this.site.facilities[i];
      if (f.role === 'showroom') return [-19.5, -15.5, 9.5];
      if (f.role === 'batch') return [-62, 16, 19];
      return [f.x, f.z + 3.4 + this.depth[i] * .3, 8.5 + this.depth[i] * .22];
    }
  }
  U.World = World;
})(Usine);
