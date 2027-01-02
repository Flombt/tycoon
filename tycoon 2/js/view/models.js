// Tous les modèles sont calculés ici, en facettes. Repère : x à droite, y en haut, z vers le fond ; façade en z = 0.
(function () {
  'use strict';
  const hex = T.hex, cache = {}, col = c => cache[c] || (cache[c] = hex(c));
  const PLAIN = 0, TINT = 1, GLOW = 2, GLOWTINT = 3, SNOW = 4;
  const C = {
    snow: '#f6f9fe', wood: '#a8734a', dark: '#6d4a35', plank: '#c79664', red: '#cf4334', green: '#2f8a5f', pine: '#2c6b52', cream: '#fff0d4',
    gold: '#ffc23d', light: '#ffd98a', stone: '#9aa5b4', slate: '#4d5d73', navy: '#24415c', ice: '#bfe6f5', white: '#ffffff', brick: '#a85a44', pink: '#f39c9c', teal: '#2fa59a'
  };
  const shade = (c, k) => '#' + [1, 3, 5].map(i => Math.max(0, Math.min(255, Math.round(parseInt(c.slice(i, i + 2), 16) * k))).toString(16).padStart(2, '0')).join('');
  const BULBS = ['#ff6a56', '#ffd05a', '#63d58c', '#66b8ff', '#ff9ed2'];

  class Model {
    constructor() { this.v = []; this.m = [1, 0, 0, 0, 0, 1]; this.k = 1; }
    // Déplace, tourne (cap) et met à l'échelle tout ce que `f` ajoute.
    at(x, y, z, yaw, k, f) {
      const o = [this.ox, this.oy, this.oz, this.oa, this.ok];
      const c = Math.cos(this.oa || 0), s = Math.sin(this.oa || 0), q = this.ok || 1;
      this.ox = (this.ox || 0) + (x * c + z * s) * q; this.oy = (this.oy || 0) + y * q; this.oz = (this.oz || 0) + (z * c - x * s) * q;
      this.oa = (this.oa || 0) + (yaw || 0); this.ok = q * (k || 1);
      f(this);
      [this.ox, this.oy, this.oz, this.oa, this.ok] = o;
      return this;
    }
    // Un polygone convexe ; `inside` sert à tourner la normale vers l'extérieur.
    face(pts, color, kind, inside) {
      const [a, b, c] = pts;
      let nx = (b[1] - a[1]) * (c[2] - a[2]) - (b[2] - a[2]) * (c[1] - a[1]), ny = (b[2] - a[2]) * (c[0] - a[0]) - (b[0] - a[0]) * (c[2] - a[2]), nz = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]);
      const l = Math.hypot(nx, ny, nz) || 1;
      nx /= l; ny /= l; nz /= l;
      if (inside && (a[0] - inside[0]) * nx + (a[1] - inside[1]) * ny + (a[2] - inside[2]) * nz < 0) { nx = -nx; ny = -ny; nz = -nz; }
      const k = this.ok || 1, cs = Math.cos(this.oa || 0), sn = Math.sin(this.oa || 0), ox = this.ox || 0, oy = this.oy || 0, oz = this.oz || 0, rgb = col(color);
      const put = p => this.v.push((p[0] * cs + p[2] * sn) * k + ox, p[1] * k + oy, (p[2] * cs - p[0] * sn) * k + oz, nx * cs + nz * sn, ny, nz * cs - nx * sn, rgb[0], rgb[1], rgb[2], kind || 0);
      for (let i = 2; i < pts.length; i++) { put(pts[0]); put(pts[i - 1]); put(pts[i]); }
      return this;
    }
    box(x, y, z, w, h, d, color, kind) {
      const a = x - w / 2, b = x + w / 2, e = y + h, c = z - d / 2, f = z + d / 2, o = [x, y + h / 2, z];
      this.face([[a, e, c], [b, e, c], [b, e, f], [a, e, f]], color, kind, o);
      this.face([[a, y, c], [b, y, c], [b, e, c], [a, e, c]], color, kind, o);
      this.face([[a, y, f], [b, y, f], [b, e, f], [a, e, f]], color, kind, o);
      this.face([[a, y, c], [a, y, f], [a, e, f], [a, e, c]], color, kind, o);
      return this.face([[b, y, c], [b, y, f], [b, e, f], [b, e, c]], color, kind, o);
    }
    cyl(x, y, z, r0, r1, h, n, color, kind, turn) {
      const p = (r, yy, i) => { const a = (i + (turn || 0)) / n * 2 * Math.PI; return [x + Math.cos(a) * r, yy, z + Math.sin(a) * r]; }, o = [x, y + h * .4, z];
      for (let i = 0; i < n; i++) {
        const q = r1 > 0 ? [p(r0, y, i), p(r0, y, i + 1), p(r1, y + h, i + 1), p(r1, y + h, i)] : [p(r0, y, i), p(r0, y, i + 1), [x, y + h, z]];
        this.face(q, color, kind, o);
      }
      if (r1 > 0) this.face(Array.from({ length: n }, (_, i) => p(r1, y + h, i)), color, kind, o);
      return this;
    }
    ball(x, y, z, r, color, kind, ry, n) {
      const rows = 4, m = n || 7, q = ry || r, o = [x, y, z];
      const p = (j, i) => { const t = j / rows * Math.PI, a = i / m * 2 * Math.PI; return [x + Math.sin(t) * Math.cos(a) * r, y + Math.cos(t) * q, z + Math.sin(t) * Math.sin(a) * r]; };
      for (let j = 0; j < rows; j++) for (let i = 0; i < m; i++)
        this.face(j === 0 ? [p(0, 0), p(1, i), p(1, i + 1)] : j === rows - 1 ? [p(j, i), p(j, i + 1), p(rows, 0)] : [p(j, i), p(j, i + 1), p(j + 1, i + 1), p(j + 1, i)], color, kind, o);
      return this;
    }
    bar(a, b, r, color, kind) {
      const d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], l = Math.hypot(...d) || 1, u = d.map(v => v / l), t = Math.abs(u[1]) > .9 ? [1, 0, 0] : [0, 1, 0];
      const s = [u[1] * t[2] - u[2] * t[1], u[2] * t[0] - u[0] * t[2], u[0] * t[1] - u[1] * t[0]], n = Math.hypot(...s), e = s.map(v => v / n * r), g = [u[1] * e[2] - u[2] * e[1], u[2] * e[0] - u[0] * e[2], u[0] * e[1] - u[1] * e[0]];
      const c = [[1, 1], [1, -1], [-1, -1], [-1, 1]], at = (p, k) => [0, 1, 2].map(i => p[i] + e[i] * c[k][0] + g[i] * c[k][1]), o = [0, 1, 2].map(i => (a[i] + b[i]) / 2);
      for (let k = 0; k < 4; k++) this.face([at(a, k), at(a, (k + 1) % 4), at(b, (k + 1) % 4), at(b, k)], color, kind, o);
      this.face([0, 1, 2, 3].map(k => at(a, k)), color, kind, o);
      return this.face([0, 1, 2, 3].map(k => at(b, k)), color, kind, o);
    }
    // Toit à deux pans, faîtage selon x ou z, avec son épaisseur de neige.
    roof(x, y, z, w, h, d, color, axis, snow) {
      const o = [x, y + h * .3, z], X = w / 2, Z = d / 2, q = axis === 'z' ? (a, b, c) => [x + c * X, b, z + a * Z] : (a, b, c) => [x + a * X, b, z + c * Z];
      this.face([q(-1, y, -1), q(1, y, -1), q(1, y + h, 0), q(-1, y + h, 0)], color, 0, o);
      this.face([q(-1, y, 1), q(1, y, 1), q(1, y + h, 0), q(-1, y + h, 0)], color, 0, o);
      this.face([q(-1, y, -1), q(-1, y, 1), q(-1, y + h, 0)], color, 0, o);
      this.face([q(1, y, -1), q(1, y, 1), q(1, y + h, 0)], color, 0, o);
      // Un rang de tuiles sur deux est plus sombre ; la neige s'arrête plus ou moins haut, et laisse voir la couleur du toit.
      const dim = shade(color, .78), up = k => y + h * (1 - k), lift = .024;
      for (const s of [-1, 1]) for (const k of [.99, .83]) this.face([q(-.995, up(k) + lift, s * k), q(.995, up(k) + lift, s * k), q(.995, up(k - .075) + lift, s * (k - .075)), q(-.995, up(k - .075) + lift, s * (k - .075))], dim, 0, o);
      if (snow === 0) return this;
      const t = snow || .2, e = .97, m = [x, y - 3, z], n = Math.max(3, Math.round(w / .95)), edge = k => [.93, .79, .87, .74, .9, .82, .71][(k * 3 + Math.round(w * 7)) % 7];
      const at = k => -e + 2 * e * k / n;
      for (const s of [-1, 1]) for (let k = 0; k < n; k++) {
        const a = at(k), b = at(k + 1), i = edge(k + (s > 0 ? 2 : 0)), c = [(a + b) / 2, 0];
        this.face([q(a, up(i) + t, s * i), q(b, up(i) + t, s * i), q(b, y + h + t, 0), q(a, y + h + t, 0)], C.snow, SNOW, m);
        this.face([q(a, up(i), s * i), q(b, up(i), s * i), q(b, up(i) + t, s * i), q(a, up(i) + t, s * i)], C.snow, SNOW, m);
        // Les marches entre deux largeurs de neige, et les bouts du toit.
        for (const [v, side] of [[a, k ? edge(k - 1 + (s > 0 ? 2 : 0)) : 0], [b, k < n - 1 ? edge(k + 1 + (s > 0 ? 2 : 0)) : 0]])
          if (side < i) this.face([q(v, up(i), s * i), q(v, up(i) + t, s * i), q(v, up(side) + t, s * side), q(v, up(side), s * side)], C.snow, SNOW, q(c[0], y, s * i));
      }
      return this;
    }
    // Guirlande lumineuse qui pend entre deux points.
    garland(a, b, sag, n, size) {
      for (let i = 0; i <= n; i++) {
        const t = i / n, y = a[1] + (b[1] - a[1]) * t - sag * 4 * t * (1 - t), r = size || .085;
        this.box(a[0] + (b[0] - a[0]) * t, y - r, a[2] + (b[2] - a[2]) * t, r * 2, r * 2, r * 2, BULBS[i % 5], GLOW);
      }
      return this;
    }
    window(x, y, z, w, h) { this.box(x, y, z, w + .2, h + .2, .1, C.cream); return this.box(x, y + .1, z - .05, w, h, .06, C.light, GLOW).box(x, y + .1, z - .09, .07, h, .04, C.cream).box(x, y + .1 + h / 2, z - .09, w, .07, .04, C.cream); }
    door(x, y, z, w, h, color) { return this.box(x, y, z, w + .24, h + .14, .12, C.cream).box(x, y, z - .06, w, h, .08, color || C.red).ball(x + w * .32, y + h * .48, z - .13, .06, C.gold).wreath(x, y + h * .68, z - .14, .22); }
    wreath(x, y, z, r) {
      for (let i = 0; i < 9; i++) { const a = i / 9 * 2 * Math.PI; this.box(x + Math.cos(a) * r, y + Math.sin(a) * r - r * .28, z, r * .62, r * .62, r * .5, i % 3 ? C.pine : C.green); if (i % 3 === 0) this.box(x + Math.cos(a) * r, y + Math.sin(a) * r - r * .1, z - r * .3, r * .24, r * .24, r * .2, C.red); }
      return this.box(x, y - r * 1.25, z - r * .25, r * .7, r * .42, r * .3, C.red);
    }
    fir(x, y, z, h, r, tones, snow, n) {
      const k = n || 7, layers = 3;
      this.cyl(x, y, z, r * .16, r * .13, h * .2, 5, C.dark);
      for (let i = 0; i < layers; i++) {
        const y0 = y + h * (.13 + i * .235), hh = h * (.42 - i * .015), rr = r * (1 - i * .27);
        this.cyl(x, y0, z, rr, 0, hh, k, tones[i % tones.length], 0, i * .5);
        if (snow) { const a = .5; this.cyl(x, y0 + hh * a + .012 * h, z, rr * (1 - a) * 1.06, 0, hh * (1 - a), k, C.snow, SNOW, i * .5); }
      }
      return this;
    }
    gift(x, y, z, s, a, b) { return this.box(x, y, z, s, s * .8, s, a).box(x, y, z, s * 1.05, s * .82, s * .2, b).box(x, y, z, s * .2, s * .82, s * 1.05, b).box(x, y + s * .82, z, s * .34, s * .16, s * .2, b); }
    lamp(x, z, h) { return this.cyl(x, 0, z, .09, .06, h, 5, C.navy).box(x, h, z, .34, .4, .34, C.light, GLOW).cyl(x, h + .4, z, .3, 0, .24, 4, C.navy, 0, .5).cyl(x, h + .5, z, .2, 0, .18, 4, C.snow, SNOW, .5); }
  }

  // Un chalet : rondins, fenêtres éclairées, toit enneigé. z0 est sa façade.
  function chalet(m, o) {
    const { x = 0, z, w, d, h, wall = C.wood, roof = C.brick, rise = 1.7, axis = 'x', windows = 2, door } = o, zc = z + d / 2;
    m.box(x, 0, zc, w + .3, .22, d + .3, C.stone);
    m.box(x, .2, zc, w, h - .2, d, wall);
    for (let y = .75, k = 0; y < h - .2; y += .55, k++) { m.box(x, y, zc, w + .06, .07, d + .06, C.dark); if (k % 2 === 0 && y + .55 < h - .1) m.box(x, y + .07, zc, w + .03, .48, d + .03, shade(wall, 1.13)); }
    for (const sx of [-1, 1]) m.box(x + sx * (w / 2 - .04), .2, z + .02, .3, h - .2, .3, C.dark);
    if (axis === 'z') { m.face([[x - w / 2, h, z], [x + w / 2, h, z], [x, h + rise, z]], wall, 0, [x, h, zc]); m.box(x, h + rise * .25, z - .03, .55, .55, .1, C.light, GLOW); }
    m.roof(x, h - .05, zc, axis === 'x' ? w + .9 : w + 1.1, rise, axis === 'x' ? d + 1.1 : d + 1, roof, axis, .22);
    if (door !== undefined) m.door(x + door, .2, z - .04, 1.05, 1.95, o.doorColor);
    for (let i = 0; i < windows; i++) { const px = x + (windows === 1 ? 0 : (i / (windows - 1) - .5) * (w - 2)); if (door === undefined || Math.abs(px - x - door) > 1.15) m.window(px, 1.05, z - .02, .95, .95); }
    if (o.chimney) m.box(x + o.chimney, h + .2, zc + d * .1, .75, rise + .7, .75, C.stone).box(x + o.chimney, h + rise + .85, zc + d * .1, .95, .2, .95, C.snow, SNOW);
    const e = axis === 'x' ? h - .12 : h - .1;
    m.garland([x - w / 2 - .3, e, z - .55], [x + w / 2 + .3, e, z - .55], .12, Math.round(w * 1.7));
    return m;
  }

  // L'enseigne d'un comptoir, sur deux poteaux plantés dans le toit ; `into` : de combien ils entrent dans l'enseigne.
  const sign = (m, level, y, z, k, logo, into) => { for (const s of [-1, 1]) m.box(s * .32, 2.9 + level * .16, z, .1, y + into - 2.9 - level * .16, .1, C.dark); m.at(0, y, z, 0, k, logo); };
  const counter = (f, level) => { const n = f.levels[level - 1].slots, step = Math.min(1.7, (f.w - 1.6) / n), w = Math.max(2.4, n * step + .5); return { n, step, w, roof: Math.max(w + .6, f.w * (.5 + .075 * level)) }; };
  // Comptoir : autant de guichets que de places, auvent rayé, et l'enseigne en volume.
  function booth(m, n, step, w, o, level) {
    m.box(0, 0, .1, w, .92, .7, o.front || C.cream).box(0, .92, .06, w + .16, .1, .86, C.plank);
    for (let i = 0; i < n; i++) m.box((i - (n - 1) / 2) * step, .18, -.27, step * .62, .52, .06, o.tone).box((i - (n - 1) / 2) * step, .36, -.31, step * .2, .18, .04, C.gold);
    const strips = Math.max(4, Math.round(w / .6)), sw = (w + .5) / strips;
    for (let i = 0; i < strips; i++) {
      const x = -(w + .5) / 2 + (i + .5) * sw, a = x - sw / 2, b = x + sw / 2, c = i % 2 ? C.cream : o.tone;
      m.face([[a, 2.3, .5], [b, 2.3, .5], [b, 2.85, 1.95], [a, 2.85, 1.95]], c, 0, [x, 0, 1]);
      m.face([[a, 2.08, .5], [b, 2.08, .5], [b, 2.3, .5], [a, 2.3, .5]], c, 0, [x, 2.2, 3]);
    }
    for (const s of [-1, 1]) m.box(s * (w / 2 + .05), 0, .55, .13, 2.32, .13, C.dark);
    if (level > 1) m.garland([-(w + .5) / 2, 2.05, .46], [(w + .5) / 2, 2.05, .46], .1, Math.round(w * 2.4), .07);
    return m;
  }
  function stand(m, f, level, o) {
    const { n, step, w, roof } = counter(f, level), depth = f.d - 1.9;
    m.box(0, 0, (f.d - .8) / 2 + .1, Math.max(w, f.w * .72) + .5, .06, f.d + .2, C.plank);
    chalet(m, { z: 1.9, w: roof, d: depth, h: 2.7 + level * .16, wall: o.wall || C.wood, roof: o.roof, rise: 1.3 + level * .09, windows: 0, chimney: o.chimney });
    booth(m, n, step, w, o, level);
    for (let i = 1; i < level; i++) { const s = i % 2 ? -1 : 1, x = s * (f.w / 2 - .55 - (i > 2 ? .9 : 0)); m.fir(x, 0, 1 + (i > 2 ? .5 : 0), 1.7, .55, [C.pine, C.green], true, 6).garlandTree(x, 1 + (i > 2 ? .5 : 0), 1.7, .55, 6); }
    return m;
  }
  Model.prototype.garlandTree = function (x, z, h, r, n, y0) {
    for (let i = 0; i < n; i++) { const t = i / n, a = i * 2.4, q = r * (1 - t) * .86 + .03; this.box(x + Math.cos(a) * q, (y0 || 0) + h * (.2 + t * .72), z + Math.sin(a) * q, .1, .1, .1, BULBS[i % 5], GLOW); }
    return this.box(x, (y0 || 0) + h * .98, z, .2, .2, .08, C.gold, GLOW);
  };
  // Terrasse ouverte : plancher, muret, poteaux et guirlandes au-dessus des tables.
  function deck(m, f, level, o) {
    const w = f.w, d = f.d, back = d - 1.5, hx = w * .1;
    // Chaque plan se décale d'au moins 1 cm de son voisin : deux faces confondues scintillent quand la carte bouge.
    m.box(0, 0, d / 2, w + .04, .12, d, o.floor || C.plank);
    for (let x = -w / 2 + .5; x < w / 2; x += .9) m.box(x, .12, d / 2, .04, .008, d - .1, C.wood);
    for (const s of [-1, 1]) { m.box(s * (w / 2 - .1), .1, d / 2, .16, .62, d - .1, C.dark); m.box(s * (w / 2 - .1), .72, d / 2, .24, .1, d, C.snow, SNOW); }
    m.box((-w / 2 + hx - .7) / 2, .1, .066, hx - .7 + w / 2, .62, .16, C.dark).box((w / 2 + hx + .7) / 2, .1, .066, w / 2 - hx - .7, .62, .16, C.dark);
    const posts = 1 + Math.min(3, level);
    for (let i = 0; i <= posts; i++) for (const s of [-1, 1]) m.box(s * (w / 2 - .12), .1, .2 + i / posts * (back - .3), .16, 2.9, .16, C.dark);
    for (let i = 0; i <= posts; i++) { const z = .2 + i / posts * (back - .3); m.garland([-w / 2 + .12, 2.95, z - .03], [w / 2 - .12, 2.95, z - .03], .5, Math.round(w * 1.5), .075); }
    return back;
  }
  const table = (m, x, z, tone) => m.box(x, .12, z - .1, .16, .62, .16, C.dark).box(x, .74, z - .1, 1.05, .09, .72, C.wood).box(x, .831, z - .1, .5, .01, .72, tone).box(x, .12, z + .62, .5, .42, .3, C.dark);

  T.hallHeight = level => 3.25 + level * .13;     // les murs de l'accueil
  const LOGO = {
    ticket: m => m.box(0, 0, 0, 1.5, .8, .16, C.gold).box(-.3, .18, -.09, .5, .44, .04, C.red).box(.45, .1, -.09, .08, .6, .04, C.cream),
    tasse: m => m.cyl(0, 0, 0, .5, .62, .95, 8, C.red).cyl(0, .9, 0, .52, .5, .08, 8, '#6b3f2a').box(.72, .25, 0, .12, .5, .16, C.red).box(.62, .22, 0, .2, .12, .16, C.red).box(.62, .66, 0, .2, .12, .16, C.red).ball(-.12, 1.02, -.05, .24, C.snow, SNOW).ball(.2, 1.02, .08, .2, C.snow, SNOW),
    gaufre: m => { m.box(0, 0, 0, 1.3, 1.3, .24, '#e0a24c'); for (let i = 0; i < 4; i++) for (let j = 0; j < 4; j++) m.box(-.45 + i * .3, .1 + j * .3, -.13, .19, .19, .03, '#a96a2b'); return m.ball(0, 1.32, 0, .3, C.snow, SNOW).ball(.05, 1.6, 0, .12, C.red); },
    boule: m => m.ball(0, .62, 0, .62, C.red, 0, 0, 9).cyl(0, 1.2, 0, .16, .16, .18, 6, C.gold).box(0, .52, -.56, .7, .12, .16, C.gold),
    filet: m => { m.at(0, .35, 0, 0, 1, q => q.box(0, 0, 0, 1.7, .5, .5, C.pine)); for (let i = 0; i < 6; i++) m.box(-.75 + i * .3, .33, 0, .05, .54, .54, C.snow); return m.box(1, .5, 0, .3, .2, .2, C.dark); }
  };

  // ------------------------------------------------------------ un modèle par bâtiment et par niveau
  const BUILD = {
    accueil(m, f, l) {
      // Une maison : murs de rondins, porte à gauche, fenêtre à droite, et les guichets sous leur auvent au milieu.
      const n = f.levels[l - 1].slots, step = Math.min(1.7, (f.w - 1.6) / n), w = Math.max(2.4, (n - 1) * step + 1.3), W = Math.min(9, 6.4 + .52 * l), h = T.hallHeight(l), side = w / 2 + .25, room = W / 2 - side, d = Math.min(.95, room - .4);
      m.box(0, 0, (f.d - .8) / 2 + .1, Math.max(W, w) + .5, .06, f.d + .2, C.plank);
      chalet(m, { z: 1.9, w: W, d: 3.1, h, wall: '#b07a4e', roof: C.green, rise: 1.75 + l * .05, windows: 0, chimney: -W / 2 + 1.3 });
      booth(m, n, step, w, { tone: C.red }, l);
      m.door(-side - room / 2, .2, 1.86, d, 2.05, C.green).box(-side - room / 2, .06, 1.6, d + .3, .14, .5, C.stone);
      m.window(side + room / 2, 1.05, 1.86, d * .92, 1.05).box(side + room / 2, .84, 1.72, d + .2, .18, .26, C.green);
      for (let i = 0; i < 4; i++) m.box(side + room / 2 + (i - 1.5) * d * .28, 1.02, 1.7, .16, .14, .16, i % 2 ? C.red : C.cream);
      // Le nom du guichet, en lettres, sur l'avant du toit.
      m.box(0, h + .02, 1.28, 4.9, 1.04, .14, C.gold).box(0, h + .09, 1.2, 4.72, .9, .06, '#8f2f27');
      m.at(-1.94, h + .25, 1.15, 0, .46, LOGO.ticket).text('ACCUEIL', .42, h + .25, 1.15, .58, C.cream);
      // Chaque niveau ajoute quelque chose : sapins, lucarnes, drapeaux, clocheton.
      if (l > 1) for (const s of [-1, 1]) m.fir(s * (W / 2 + .1), 0, .75, 1.9, .55, [C.pine, C.green], true, 6).garlandTree(s * (W / 2 + .1), .75, 1.9, .55, 7);
      if (l > 2) for (const s of [-1, 1]) m.at(s * (W / 2 - 1.25), h + .55, 2.1, 0, 1, q => q.box(0, 0, .6, 1, .95, 1.3, '#b07a4e').window(0, .14, -.06, .5, .5).roof(0, .9, .5, 1.3, .5, 1.6, C.green, 'z', .1));
      if (l > 3) for (const s of [-1, 1]) m.box(s * (W / 2 - .25), h + .3, 1.5, .08, 2.3, .08, C.dark).face([[s * (W / 2 - .25), h + 2.55, 1.5], [s * (W / 2 - .25), h + 1.95, 1.5], [s * (W / 2 - .25) + .95, h + 2.25, 1.5]], s < 0 ? C.red : C.gold, 0, [0, h + 2.2, 4]);
      if (l > 4) m.at(0, h + 1.75, 3.45, 0, 1, q => q.box(0, 0, 0, 1.3, 1.3, 1.3, C.cream).box(0, .36, -.67, .74, .74, .06, C.navy).box(0, .7, -.72, .07, .3, .04, C.gold).box(.1, .7, -.72, .24, .07, .04, C.gold).cyl(0, 1.3, 0, 1.1, 0, 1.25, 4, C.green, 0, .5).ball(0, 2.62, 0, .16, C.gold, GLOW, 0, 6));
    },
    epicea: (m, f, l) => field(m, f, l, C.red), nordmann: (m, f, l) => field(m, f, l, C.green), argente: (m, f, l) => field(m, f, l, '#3f7fb5'),
    filet(m, f, l) {
      stand(m, f, l, { roof: C.slate, tone: C.green, wall: '#94694a' });
      // L'emballeuse : un entonnoir rouge et un sapin qui en sort saucissonné.
      m.at(f.w / 2 - 1.1, 0, 1.1, 0, 1, q => q.cyl(0, .55, 0, .3, .62, .8, 8, C.red).cyl(0, 1.35, 0, .52, 0, .02, 8, C.dark).box(0, 0, 0, .9, .55, .9, C.slate).box(0, 1.35, 0, .16, .7, .16, C.pine));
      for (let i = 0; i < l; i++) m.at(-f.w / 2 + .5 + i * .34, 0, 1.2, 0, 1, q => q.cyl(0, 0, 0, .15, .08, 1.7, 6, C.pine).cyl(0, .5, 0, .17, .15, .06, 6, C.snow).cyl(0, 1, 0, .15, .13, .06, 6, C.snow));
      sign(m, l, 4.4 + l * .24, 1.75, 1, LOGO.filet, .45);
    },
    chocolat(m, f, l) { stand(m, f, l, { roof: C.brick, tone: '#8a4a32', wall: '#8d5f41', chimney: 1.6 }); sign(m, l, 4.35 + l * .24, 1.8, 1.05, LOGO.tasse, .1); },
    gaufres(m, f, l) { stand(m, f, l, { roof: '#3b6fa0', tone: '#e39a3b', wall: C.plank, chimney: -2 }); sign(m, l, 4.35 + l * .24, 1.8, 1, LOGO.gaufre, .1); },
    boules(m, f, l) {
      stand(m, f, l, { roof: C.red, tone: '#3d8f6b', wall: '#b9825a' });
      const wide = counter(f, l).roof + .4; // pendues sous le bord du toit, d'un bout à l'autre
      for (let i = 0; i < 4 + l * 2; i++) m.ball((i / (3 + l * 2) - .5) * wide, 2.68 + l * .16, 1.7, .17, BULBS[i % 5], GLOW, 0, 6);
      sign(m, l, 4.4 + l * .24, 1.8, 1, LOGO.boule, .2);
    },
    toilettes(m, f, l) {
      const n = f.levels[l - 1].slots, step = Math.min(1.12, (f.w - 1.6) / n), w = n * step + .4;   // l'écart des places
      chalet(m, { z: .45, w, d: 3.2, h: 2.6, wall: '#7fa3a8', roof: C.navy, rise: 1.2, windows: 0 });
      for (let i = 0; i < n; i++) { const x = (i - (n - 1) / 2) * step; m.box(x, .2, .4, .86, 1.95, .1, C.cream).box(x, .23, .33, .72, 1.81, .06, '#2c3a44').box(x, 2.17, .3, .2, .12, .12, C.light, GLOW); }
      m.box(0, 3.6, .3, 1.5, .8, .14, C.cream).cyl(-.35, 3.98, .18, .13, .1, .2, 6, C.navy).box(-.35, 3.68, .2, .22, .32, .06, C.navy).cyl(.35, 3.98, .18, .13, .1, .2, 6, C.red).box(.35, 3.68, .2, .3, .32, .06, C.red);
    },
    couronnes(m, f, l) {
      const back = deck(m, f, l, {});
      chalet(m, { z: back, w: f.w - .4, d: 1.5, h: 3, wall: C.wood, roof: C.green, rise: 1.2, windows: 0 });
      for (let i = 0; i < 2 + l; i++) m.wreath((i - (1 + l) / 2) * (f.w - 1.6) / (2 + l), 1.75, back - .12, .42);
      m.at(0, 4.2, back + .17, 0, 1, q => q.wreath(0, .8, 0, .62));
      f.levels[l - 1].places.forEach((p, i) => { table(m, p.table[0], p.table[1], C.green); m.at(p.table[0], .86, p.table[1] - .1, 0, 1, q => { for (let k = 0; k < 6; k++) q.box(Math.cos(k) * .19, 0, Math.sin(k) * .19, .15, .09, .15, k % 3 ? C.pine : C.red); }); });
    },
    auberge(m, f, l) {
      const back = deck(m, f, l, { floor: '#b5835a' });
      chalet(m, { z: back - .4, w: f.w - .3, d: 1.9, h: 4.4, wall: '#8d5f41', roof: C.brick, rise: 1.9, windows: 4, chimney: 3.6 });
      for (let i = 0; i < 4; i++) m.window((i / 3 - .5) * (f.w - 2.6), 2.9, back - .42, .8, .8);
      m.box(0, 4.75, back - .7, 3.4, .9, .16, C.dark).at(0, 4.85, back - .85, 0, 1, q => q.box(-1, .1, 0, .1, .55, .05, C.cream).box(-.8, .1, 0, .06, .55, .05, C.cream).cyl(.1, .05, .02, .34, .3, .1, 10, C.gold, GLOW).box(1, .1, 0, .16, .55, .05, C.cream));
      f.levels[l - 1].places.forEach((p, i) => { table(m, p.table[0], p.table[1], C.red); m.at(p.table[0], .84, p.table[1] - .15, 0, 1, q => q.cyl(0, 0, 0, .19, .21, .04, 8, C.white).ball(0, .08, 0, .12, i % 2 ? '#d98a3c' : '#b5533a').cyl(.33, 0, .05, .06, .07, .16, 6, C.gold)); });
    },
    verrerie(m, f, l) {
      const back = deck(m, f, l, { floor: '#8792a3' });
      chalet(m, { z: back - .3, w: f.w - .3, d: 1.8, h: 3.6, wall: C.brick, roof: C.slate, rise: 1.4, windows: 0, chimney: -3.4 });
      for (let i = 0; i < Math.min(3, 1 + (l >> 1)); i++) { const x = (i - (Math.min(3, 1 + (l >> 1)) - 1) / 2) * 3; m.box(x, .2, back - .6, 1.7, 1.7, .8, C.stone).box(x, .55, back - 1.02, .95, .85, .1, '#ff8a30', GLOW).box(x, 1.9, back - .55, 1, .5, .6, C.stone); }
      m.at(0, 4.6, back, 0, 1, q => q.ball(0, .65, 0, .62, '#66b8ff', GLOW, 0, 9).cyl(0, 1.24, 0, .16, .16, .18, 6, C.gold));
      f.levels[l - 1].places.forEach((p, i) => { table(m, p.table[0], p.table[1], C.slate); m.ball(p.table[0] + .28, 1, p.table[1] - .2, .15, BULBS[i % 5], GLOW, 0, 6).ball(p.table[0] - .3, .97, p.table[1] - .2, .12, BULBS[(i + 2) % 5], GLOW, 0, 6); });
    },
    'pere-noel'(m, f, l) {
      const back = deck(m, f, l, { floor: '#b1453a' });
      chalet(m, { z: back - .4, w: f.w - .2, d: 1.9, h: 4, wall: C.wood, roof: C.red, rise: 2.4, axis: 'z', windows: 2, door: 0, doorColor: C.green, chimney: 3.2 });
      f.levels[l - 1].places.forEach((p, i) => m.gift(p.table[0] - .62, .12, p.table[1] + .3, .55, BULBS[i % 5], C.cream).gift(p.table[0] + .6, .12, p.table[1] + .5, .42, BULBS[(i + 2) % 5], C.gold));
      for (const s of [-1, 1]) m.fir(s * (f.w / 2 - .9), .12, back - 1.1, 2.4, .8, [C.pine, C.green], true).garlandTree(s * (f.w / 2 - .9), back - 1.1, 2.4, .8, 10, .12);
      m.at(0, 6, back - 1, 0, 1, q => q.cyl(0, 0, 0, .6, .66, .24, 9, C.snow, SNOW).cyl(0, .22, 0, .52, .1, .95, 9, C.red).ball(.05, 1.22, 0, .2, C.snow, SNOW));
    },
    patinoire(m, f, l) {
      const w = f.w - .8, d = f.d - 1, cz = f.d / 2 + .2, n = 28, k = (r, i) => [Math.cos(i / n * 2 * Math.PI) * (w / 2 + r), Math.sin(i / n * 2 * Math.PI) * (d / 2 + r) + cz];
      const pts = Array.from({ length: n }, (_, i) => { const p = k(-.1, i); return [p[0], .06, p[1]]; });
      m.face(pts, C.ice, 0, [0, -5, cz]);
      for (let i = 0; i < 9; i++) { const a = i * 2.4, r = 1 + i * .42; m.at(Math.cos(a) * r, .066, cz + Math.sin(a) * r * .6, a, 1, q => q.box(0, 0, 0, 1.4, .004, .05, C.white)); }
      for (let i = 0; i < n; i++) {
        const a = k(0, i), b = k(0, i + 1), mid = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2];
        if (Math.abs(mid[0] - f.w * .06) < 1.5 && mid[1] < cz) continue;
        m.bar([a[0], .42, a[1]], [b[0], .42, b[1]], .1, i % 2 ? C.red : C.cream).bar([a[0], .62, a[1]], [b[0], .62, b[1]], .07, C.snow, SNOW).box(a[0], 0, a[1], .14, .6, .14, C.dark);
      }
      for (let i = 0; i < 4 + l; i++) { const p = k(.35, (i + .5) / (4 + l) * n), q = k(.35, (i + 1.5) / (4 + l) * n); m.lamp(p[0], p[1], 2.6); if (l > 1) m.garland([p[0], 2.6, p[1]], [q[0], 2.6, q[1]], .5, 9, .07); }
      m.fir(0, .05, cz, 2.2 + l * .35, .8 + l * .1, [C.pine, C.green], true).garlandTree(0, cz, 2.2 + l * .35, .8 + l * .1, 12 + l * 4);
    },
    manege(m, f, l) {
      const z = f.d / 2;
      m.cyl(0, 0, z, 4.6, 4.5, .3, 24, C.red).cyl(0, .3, z, 4.3, 4.3, .06, 24, C.plank);
      for (let i = 0; i < 24; i++) { const a = i / 24 * 2 * Math.PI; m.box(Math.cos(a) * 4.52, .14, z + Math.sin(a) * 4.52, .13, .13, .13, BULBS[i % 5], GLOW); }
    },
    train(m, f, l) {
      const loop = T.trainLoop(f), n = Math.floor(loop.length / .55);
      for (let i = 0; i < n; i++) { const p = loop.at(i * .55), h = loop.heading(i * .55); m.at(p.x, .02, p.z, Math.atan2(h.x, h.z), 1, q => q.box(0, 0, 0, 1, .07, .2, C.dark)); }
      for (const s of [-.32, .32]) for (let i = 0; i < n; i++) { const a = loop.at(i * loop.length / n), ha = loop.heading(i * loop.length / n), b = loop.at((i + 1) * loop.length / n), hb = loop.heading((i + 1) * loop.length / n); m.bar([a.x + ha.z * s, .13, a.z - ha.x * s], [b.x + hb.z * s, .13, b.z - hb.x * s], .035, C.stone); }
      m.box(.2, 0, -.25, 9.6, .3, .8, C.plank);
      m.at(4.4, 0, 3.4, 0, .82, q => chalet(q, { z: 0, w: 3.6, d: 2.6, h: 2.5, wall: '#b9825a', roof: C.green, rise: 1.4, windows: 2, chimney: 1 }));
      m.at(-2.6, 0, 5.6, 0, 1, q => { q.ball(0, 0, 0, 2.6, C.snow, SNOW, 1.7, 10); q.fir(.2, 1.3, 0, 2.4 + l * .25, .9, [C.pine, C.green], true).garlandTree(.2, 0, 2.4 + l * .25, .9, 10 + l * 3, 1.3); });
      for (let i = 0; i < l; i++) m.gift(1.2 + (i % 3) * .8, 0, 6.6 + (i > 2 ? .9 : 0), .55, BULBS[i], C.cream);
      m.lamp(-5.2, -.3, 2.5).lamp(5.4, -.3, 2.5);
    },
    'grand-sapin'(m, f, l) {
      const cz = f.d / 2 + .3, tones = ['#2a6a50', '#347a5a', '#2f7155'], H = 15.5;
      m.cyl(0, 0, cz, 1.1, .9, 2.2, 8, C.dark).cyl(0, 0, cz, 7.6, 7.4, .12, 28, C.snow, SNOW);
      const rows = 8;
      for (let i = 0; i < rows; i++) {
        const y = .7 + i * 1.72, r = T.trunkRadius(y) * .98, h = i === rows - 1 ? 3.1 : 2.7;
        m.cyl(0, y, cz, r, r * .28 * (1 - i / rows), h, 16, tones[i % 3], 0, i * .5);
        m.cyl(0, y + h * .52, cz, r * .54, r * .2 * (1 - i / rows), h * .4, 16, C.snow, SNOW, i * .5);
      }
      const bulbs = 60 + l * 34;
      for (let i = 0; i < bulbs; i++) { const t = i / bulbs, y = 1 + t * 13, a = i * 2.39996, r = T.trunkRadius(y) * (.86 - .1 * (i % 3)) + .12, s = i % 7 === 0 ? .3 : .14; m.ball(Math.cos(a) * r, y + .2, cz + Math.sin(a) * r, s, BULBS[i % 5], GLOW, 0, 5); }
      m.at(0, H - .5, cz, 0, 1 + l * .06, q => { for (let i = 0; i < 5; i++) { const a = i / 5 * 2 * Math.PI + Math.PI / 2, b = a + Math.PI / 5, c = a - Math.PI / 5, o = [0, 1, 0], p = (r, t, z) => [Math.cos(t) * r, 1 + Math.sin(t) * r, z]; for (const z of [-.28, .28]) { q.face([p(1.35, a, 0), p(.55, b, 0), [0, 1, z]], C.gold, GLOW, o); q.face([p(1.35, a, 0), p(.55, c, 0), [0, 1, z]], C.gold, GLOW, o); } } });
      // Le rail, exactement sur la courbe des nacelles.
      const loop = T.spiralLoop(f), n = Math.floor(loop.length / .8);
      for (const s of [-.3, .3]) for (let i = 0; i < n; i++) {
        const a = loop.at(i * loop.length / n), ha = loop.heading(i * loop.length / n), b = loop.at((i + 1) * loop.length / n), hb = loop.heading((i + 1) * loop.length / n);
        const q = (p, h) => { const k = 1 / (Math.hypot(h.x, h.z) || 1); return [p.x + h.z * k * s, p.y - .04, p.z - h.x * k * s]; };
        m.bar(q(a, ha), q(b, hb), .05, C.red);
      }
      for (let i = 0; i < n; i += 3) { const p = loop.at(i * loop.length / n), r = Math.hypot(p.x, p.z - cz), t = Math.max(.2, T.trunkRadius(p.y) * .6) / r; if (p.y > 1) m.bar([p.x, p.y - .1, p.z], [p.x * t, p.y - .5, cz + (p.z - cz) * t], .05, C.dark); else if (p.y > .25) m.box(p.x, 0, p.z, .12, p.y, .12, C.dark); }
      for (let i = 0; i < 4 + l * 2; i++) { const a = -Math.PI / 2 + (i % 2 ? 1 : -1) * (1.15 + (i >> 1) * .22); m.gift(Math.cos(a) * 6.9, .1, cz + Math.sin(a) * 6.9, .8 + (i % 3) * .2, BULBS[i % 5], C.cream); }
      for (const s of [-1, 1]) m.lamp(s * 5.5, .1, 2.8);
    }
  };
  function field(m, f, l, tone) {
    const w = f.w, d = f.d, hx = w * .1, gap = .95;
    m.box(0, 0, d / 2 + .1, w - .3, .05, d - .2, '#e6ddd0');
    m.box(0, .02, .55, w - .4, .05, 1.1, '#d8c5a4');
    const post = (x, z) => m.box(x, 0, z, .14, .8, .14, C.dark).box(x, .8, z, .2, .08, .2, C.snow, SNOW);
    const rail = (a, b) => { for (const y of [.35, .62]) m.bar([a[0], y, a[1]], [b[0], y, b[1]], .045, C.wood); };
    for (const [a, b] of [[[-w / 2, 0], [hx - gap, 0]], [[hx + gap, 0], [w / 2 - 1.5, 0]], [[-w / 2, 0], [-w / 2, d]], [[-w / 2, d], [w / 2, d]], [[w / 2, .9], [w / 2, d]]]) {
      const n = Math.max(1, Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / 1.9));
      for (let i = 0; i <= n; i++) post(a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n);
      rail(a, b);
    }
    // Le portail et sa pancarte ; la cabane à outils grandit avec le champ.
    for (const s of [-1, 1]) m.box(hx + s * gap, 0, 0, .22, 2.7, .22, C.dark);
    m.box(hx, 2.55, 0, 2.7, .72, .16, tone).at(hx, 2.62, -.1, 0, .5, q => q.fir(0, 0, 0, 1.2, .55, [C.cream], false, 5)).garland([hx - 1.3, 2.45, -.12], [hx + 1.3, 2.45, -.12], .12, 9, .06);
    m.at(-w / 2 + 1.15, 0, .2, 0, .5 + l * .04, q => chalet(q, { z: 0, w: 3, d: 1.7, h: 2.3, wall: C.wood, roof: tone, rise: 1.2, windows: 0, door: 0 }));
    for (let i = 0; i < l; i++) m.at(w / 2 - 1.1, .02 + (i > 2 ? .34 : 0), d - 1.1 + (i % 3) * .0, 0, 1, q => q.box(-(i % 3) * .5 + (i > 2 ? -.2 : 0), 0, 0, .42, .34, 1.1, i % 2 ? C.wood : C.plank));
  }

  const TREES = [['#2d6b4f', '#377a58', '#2f7253'], ['#24705d', '#2f8069', '#287660'], ['#5f93a5', '#74a8b6', '#689dad']];
  const SIMPLE = {
    disque: m => m.cyl(0, -.02, 0, .5, .5, .02, 28, C.white, TINT), dalle: m => m.box(0, -.02, 0, 1, .02, 1, C.white, TINT),
    sol: m => m.box(0, -.02, 0, 1, .02, 1, '#eef4fa', SNOW),
    neige: m => m.cyl(0, -.02, 0, .5, .5, .02, 24, '#eef4fa', SNOW), tapis: m => m.box(0, -.02, 0, 1, .02, 1, '#eef4fa', SNOW),
    'foret-a': m => m.fir(0, 0, 0, 1, .36, ['#2f6a55', '#38775e', '#33705a'], true, 6), 'foret-b': m => m.fir(0, 0, 0, 1, .31, ['#28604f', '#316c57', '#2c6653'], true, 6),
    'foret-c': m => m.fir(0, 0, 0, 1, .4, ['#3d7a63', '#46866c', '#417f67'], false, 6),
    sapin0: m => m.fir(0, 0, 0, 1, .33, TREES[0], true, 7), sapin1: m => m.fir(0, 0, 0, 1, .42, TREES[1], true, 8), sapin2: m => m.fir(0, 0, 0, 1, .39, TREES[2], true, 8),
    emballe0: m => bundled(m, TREES[0][1]), emballe1: m => bundled(m, TREES[1][1]), emballe2: m => bundled(m, TREES[2][1]),
    souche: m => m.cyl(0, 0, 0, .15, .13, .16, 7, C.dark).cyl(0, .16, 0, .12, .12, .015, 7, '#d9b083'),
    lampe: m => m.lamp(0, 0, 2.3),
    // Rochers à facettes, hauteur 1 : un grand repère, un bloc, et les sommets du nord.
    massif: m => crag(m, 5, '#8f9bab', '#a7b2c1', .46), bloc: m => crag(m, 11, '#98a4b3', '#aeb8c6', .62),
    'sommet-a': m => crag(m, 3, '#8f9cb0', '#a3b0c2', .5, 16), 'sommet-b': m => crag(m, 19, '#8896ab', '#9dabbe', .5, 16),
    rocher: m => m.ball(0, .1, 0, .5, C.stone, 0, .4, 6).ball(0, .28, 0, .36, C.snow, SNOW, .26, 6),
    bonhomme: m => m.ball(0, .42, 0, .5, C.snow, SNOW).ball(0, 1.05, 0, .36, C.snow, SNOW).ball(0, 1.5, 0, .25, C.snow, SNOW).box(0, 1.48, -.3, .07, .07, .26, '#ff8a30').cyl(0, 1.68, 0, .3, .3, .05, 8, C.navy).cyl(0, 1.7, 0, .2, .18, .32, 8, C.navy).box(0, 1.24, 0, .54, .12, .5, C.red).box(-.09, 1.56, -.23, .05, .05, .04, C.navy).box(.09, 1.56, -.23, .05, .05, .04, C.navy),
    banc: m => m.box(0, .32, 0, 1.3, .08, .4, C.wood).box(0, .4, .18, 1.3, .45, .06, C.wood).box(-.5, 0, 0, .1, .34, .36, C.dark).box(.5, 0, 0, .1, .34, .36, C.dark),
    kiosque: m => m.box(-.5, 0, 0, .12, 1.9, .12, C.dark).box(.5, 0, 0, .12, 1.9, .12, C.dark).box(0, .75, 0, 1.3, .95, .1, C.cream).box(-.25, .9, -.06, .5, .6, .03, '#9bd3b4').box(.32, .9, -.06, .4, .28, .03, C.gold).box(.32, 1.24, -.06, .4, .26, .03, '#8fc3ee').roof(0, 1.85, 0, 1.8, .5, .8, C.green, 'x', .12),
    porte: m => {   // l'arche d'entrée, au-dessus de l'avenue
      for (const s of [-1, 1]) m.box(s * 2.5, 0, 0, .46, 4, .46, C.dark).box(s * 2.5, 0, 0, .8, .5, .8, C.stone).box(s * 2.5, .5, 0, .86, .1, .86, C.snow, SNOW);
      m.box(0, 3.5, 0, 6, .36, .5, C.dark).garland([-2.4, 3.4, -.28], [2.4, 3.4, -.28], .3, 15, .1);
      // Le panneau attend le nom de la vallée : « enseigne », posée à part, car ce nom peut changer.
      m.box(0, 3.86, 0, 6, 2.32, .26, C.gold).box(0, 3.95, -.1, 5.84, 2.14, .14, '#1f5a46').box(0, 6.18, 0, 6.2, .16, .5, C.snow, SNOW).wreath(-2.5, 2.5, -.3, .34).wreath(2.5, 2.5, -.3, .34);
      for (const s of [-1, 1]) m.at(s * 2.6, 6.3, 0, 0, 1, q => q.fir(0, 0, 0, 1.15, .42, TREES[0], true, 6).garlandTree(0, 0, 1.15, .42, 6));
    },
    // La porte d'une cabine : charnière à l'origine, elle s'ouvre vers la rue.
    battant: m => m.box(.36, 0, 0, .72, 1.84, .06, C.white, TINT).box(.36, .22, -.035, .5, .6, .03, C.cream).box(.36, 1.02, -.035, .5, .6, .03, C.cream).ball(.62, .92, -.06, .05, C.gold, 0, 0, 5),
    chantier: m => { for (const x of [-.5, .5]) for (const z of [-.5, .5]) m.box(x, 0, z, .02, 1, .02, C.wood); for (const y of [.33, .66, 1]) m.box(0, y - .02, -.5, 1, .02, .02, C.plank).box(0, y - .02, .5, 1, .02, .02, C.plank).box(-.5, y - .02, 0, .02, .02, 1, C.plank).box(.5, y - .02, 0, .02, .02, 1, C.plank); },
    fumee: m => m.ball(0, 0, 0, .5, '#eef3f9', SNOW, 0, 6),
    // --- personnes : le pivot de chaque membre est à l'origine
    buste: m => m.box(0, 0, 0, .34, .46, .24, C.white, TINT).box(0, .4, 0, .3, .1, .26, '#fff4e2').box(0, .02, 0, .36, .07, .26, '#5a4a48'),
    jambe: m => m.box(0, -.42, 0, .13, .42, .15, C.white, TINT).box(0, -.44, -.02, .14, .1, .22, '#4b3a36'),
    bras: m => m.box(0, -.36, 0, .1, .38, .12, C.white, TINT).box(0, -.42, 0, .1, .09, .11, '#7a4c3c'),
    tete: m => m.box(0, 0, 0, .27, .27, .26, C.white, TINT).box(-.065, .13, .135, .04, .055, .015, '#2b2320').box(.065, .13, .135, .04, .055, .015, '#2b2320'),
    bonnet: m => m.box(0, 0, 0, .31, .1, .3, '#fff8ea').box(0, .09, -.01, .28, .13, .27, C.white, TINT).ball(0, .27, 0, .075, '#fff8ea', 0, 0, 5),
    cheveux: m => m.box(0, 0, -.1, .3, .22, .12, C.white, TINT),
    toque: m => m.cyl(0, 0, 0, .15, .19, .28, 7, C.white),
    casquette: m => m.box(0, 0, 0, .29, .1, .28, C.white, TINT).box(0, 0, .2, .24, .035, .16, C.white, TINT),
    tablier: m => m.box(0, 0, .13, .28, .42, .02, C.cream),
    barbe: m => m.box(0, -.1, .1, .27, .2, .14, C.snow).box(0, .07, .15, .08, .06, .05, '#f0b79a'),
    patins: m => m.box(0, 0, 0, .04, .05, .3, '#dfe8f2'),
    scie: m => m.box(0, 0, .3, .02, .1, .55, '#dfe8f2').box(0, .02, 0, .05, .14, .16, C.red),
    renne: m => {
      m.box(0, .62, 0, .36, .38, .82, '#a9764c').box(0, .92, .42, .22, .42, .22, '#a9764c').box(0, 1.24, .56, .245, .24, .38, '#b98658').box(0, 1.28, .77, .09, .09, .06, C.red, GLOW).box(0, .8, -.44, .12, .14, .1, C.cream);
      for (const x of [-.12, .12]) for (const z of [-.3, .3]) m.box(x, 0, z, .09, .65, .1, '#8a5d3b');
      for (const s of [-1, 1]) m.bar([s * .07, 1.46, .48], [s * .3, 1.86, .4], .025, C.cream).bar([s * .19, 1.67, .44], [s * .3, 1.62, .62], .02, C.cream);
      m.box(0, .98, -.02, .4, .08, .44, C.red);
    },
    'barre-renne': m => m.cyl(0, .3, 0, .03, .03, 2.9, 5, C.gold),
    'manege-toit': m => {
      m.cyl(0, .3, 0, .75, .6, 3.4, 10, C.cream);
      for (let i = 0; i < 10; i++) { const a = i / 10 * 2 * Math.PI; m.box(Math.cos(a) * .7, 1, Math.sin(a) * .7, .18, 1.4, .18, i % 2 ? C.gold : C.red).bar([0, 3.9, 0], [Math.cos(a) * 3.9, 3.3, Math.sin(a) * 3.9], .035, C.gold).box(Math.cos(a) * 3.9, 3.12, Math.sin(a) * 3.9, .2, .2, .2, BULBS[i % 5], GLOW); }
      for (let i = 0; i < 12; i++) { const a = i / 12 * 2 * Math.PI, b = (i + 1) / 12 * 2 * Math.PI, r = 2.1; m.face([[Math.cos(a) * r, 3.7, Math.sin(a) * r], [Math.cos(b) * r, 3.7, Math.sin(b) * r], [0, 5.2, 0]], i % 2 ? C.cream : C.red, 0, [0, 3.8, 0]); }
      m.box(0, 5.1, 0, .3, .5, .3, C.gold, GLOW);
    },
    loco: m => m.box(0, .3, 0, .8, .24, 1.5, C.navy).cyl(0, .5, .25, .34, .34, .7, 8, C.red).box(0, .54, .3, .62, .56, .85, C.red).box(0, .54, -.45, .8, 1, .58, C.green).box(0, 1.54, -.45, .94, .1, .74, C.snow, SNOW).cyl(0, 1.05, .52, .11, .16, .42, 7, C.navy).box(0, .72, .76, .26, .26, .06, C.light, GLOW).box(0, 1.1, -.15, .5, .3, .04, C.light, GLOW).box(-.36, .14, .3, .1, .34, .5, C.dark).box(.36, .14, .3, .1, .34, .5, C.dark),
    wagon: m => m.box(0, .3, 0, 1.1, .16, 1.3, C.navy).box(-.53, .46, 0, .08, .4, 1.3, C.white, TINT).box(.53, .46, 0, .08, .4, 1.3, C.white, TINT).box(0, .46, -.62, 1.1, .5, .08, C.white, TINT).box(0, .46, .62, 1.1, .3, .08, C.white, TINT).box(0, .46, -.2, .95, .14, .36, C.plank).box(-.4, .14, 0, .1, .26, .8, C.dark).box(.4, .14, 0, .1, .26, .8, C.dark),
    nacelle: m => m.box(0, -.1, 0, .84, .14, 1.42, C.white, TINT).box(-.4, 0, 0, .1, .42, 1.42, C.white, TINT).box(.4, 0, 0, .1, .42, 1.42, C.white, TINT).box(0, 0, -.7, .84, .5, .1, C.white, TINT).box(0, 0, .7, .84, .34, .1, C.gold).box(0, .3, .76, .24, .2, .08, C.light, GLOW),
    voiture: m => {
      m.box(0, .3, 0, 1.46, .46, 2.94, C.white, TINT).box(0, .76, -.18, 1.28, .5, 1.66, '#33475c').box(0, 1.22, -.18, 1.24, .1, 1.5, C.white, TINT);
      for (const x of [-.62, .62]) { for (const z of [.62, -.96]) m.box(x * .98, .76, z - .06, .1, .5, .1, C.white, TINT); m.box(x, .76, -.18, .06, .5, .1, C.white, TINT); for (const z of [-.95, .95]) m.box(x * 1.1, 0, z, .18, .56, .58, '#262d38').box(x * 1.26, .16, z, .03, .24, .24, '#d5dce6'); }
      m.box(-.48, .48, 1.46, .3, .16, .05, '#fff3c8', GLOW).box(.48, .48, 1.46, .3, .16, .05, '#fff3c8', GLOW).box(-.5, .5, -1.48, .26, .14, .05, '#ff5a48', GLOW).box(.5, .5, -1.48, .26, .14, .05, '#ff5a48', GLOW).box(0, .3, 1.47, 1.3, .14, .08, '#39424f').box(0, .3, -1.47, 1.3, .14, .08, '#39424f');
      for (const z of [-.65, .3]) m.box(0, 1.32, z, 1.2, .05, .07, '#39424f');
    },
    // La portière du côté où l'on descend ; sa charnière est à l'origine, vers l'avant.
    portiere: m => m.box(0, 0, -.5, .07, .44, 1, C.white, TINT).box(0, .44, -.5, .05, .4, .94, '#33475c').box(0, .84, -.5, .06, .05, .98, C.white, TINT).box(0, .3, -.84, .12, .05, .16, '#39424f'),
    navette: m => {
      m.box(0, .42, 0, 1.96, 1.15, 6.2, C.red).box(0, 1.5, 0, 1.9, .82, 6.1, '#2f4357').box(0, 2.3, 0, 1.96, .28, 6.2, C.cream).box(0, 2.58, 0, 1.7, .14, 5.9, C.snow, SNOW);
      for (let z = -2.9; z <= 2.95; z += 1.16) for (const x of [-.95, .95]) m.box(x, 1.5, z, .08, .84, .14, C.cream);
      for (const x of [-.95, .95]) for (const z of [-2, 2]) m.box(x, 0, z, .24, .8, .84, '#262d38').box(x * 1.13, .24, z, .03, .34, .34, '#d5dce6');
      m.box(-.6, .7, 3.12, .36, .22, .05, '#fff3c8', GLOW).box(.6, .7, 3.12, .36, .22, .05, '#fff3c8', GLOW).box(0, 2.34, 3.12, 1.2, .2, .04, C.gold, GLOW).wreath(0, 1.05, 3.2, .3);
    },
    traineau: m => {
      m.box(0, .7, 0, 2, .3, 4.4, C.red).box(0, 1, -2, 2, 1.5, .24, C.red).box(0, 2.4, -2, 2.1, .2, .34, C.gold);
      for (const s of [-1, 1]) m.box(s * .95, 1, -.4, .16, .8, 3.4, C.red).box(s * .95, 1.8, -.4, .22, .1, 3.4, C.gold).bar([s * .85, .1, -2.4], [s * .85, .1, 2.6], .08, C.gold).bar([s * .85, .1, 2.6], [s * .85, .9, 3.1], .08, C.gold).bar([s * .85, .1, -1.4], [s * .85, .75, -1.4], .07, C.gold).bar([s * .85, .1, 1.4], [s * .85, .75, 1.4], .07, C.gold);
      m.box(0, 1, 1.1, 1.8, .2, .6, C.dark).box(0, 1, 2.15, 1.9, .7, .16, C.red);
      m.ball(0, 1.75, -1.1, .85, '#8a5a3a', 0, 1).gift(-.5, 1.3, .1, .6, '#66b8ff', C.cream).gift(.45, 1.3, 0, .7, '#63d58c', C.red).gift(0, 2.5, -1.1, .5, C.gold, C.red);
      for (const s of [-1, 1]) m.bar([s * .5, 1.1, 2.2], [s * .5, 1.1, 8.6], .03, C.dark);
    },
    piece: m => m.at(0, 0, 0, 0, 1, q => q.cyl(0, -.05, 0, .22, .22, .1, 10, C.gold, GLOW))
  };
  // Un relief à trois étages, jamais régulier : versants de deux gris, creux et sommet enneigés. `r` est son rayon.
  function crag(m, seed, low, high, r, n = 9) {
    const rnd = (i, k) => { const v = Math.sin((i + seed) * 127.1 + k * 311.7) * 43758.5453; return v - Math.floor(v); };
    const ring = (i, q, y, k) => { i %= n; const a = (i + (rnd(i, k) - .5) * .5) / n * 2 * Math.PI, d = q * (.8 + rnd(i, k + 1) * .4); return [Math.cos(a) * d, y * (.84 + rnd(i, k + 2) * .32), Math.sin(a) * d]; };
    const top = [(rnd(0, 50) - .5) * .12, 1, (rnd(0, 51) - .5) * .12], o = [0, .1, 0];
    for (let i = 0; i < n; i++) {
      const a = ring(i, r, 0, 31), b = ring(i + 1, r, 0, 31), c = ring(i, r * .68, .38, 34), d = ring(i + 1, r * .68, .38, 34), e = ring(i, r * .36, .7, 37), f = ring(i + 1, r * .36, .7, 37), tone = i % 2 ? high : low, snowy = rnd(i, 40) < .4;
      m.face([a, b, d], snowy ? C.snow : tone, snowy ? SNOW : 0, o).face([a, d, c], tone, 0, o);
      m.face([c, d, f], C.snow, SNOW, o).face([c, f, e], i % 3 ? C.snow : high, i % 3 ? SNOW : 0, o).face([e, f, top], C.snow, SNOW, o);
    }
    return m;
  }
  // Lettres en volume, sur une grille de cinq points par sept. Un accent se pose au-dessus.
  const FONT = {
    A: '0e11111f111111', B: '1e11111e11111e', C: '0e11101010110e', D: '1e11111111111e', E: '1f10101e10101f', F: '1f10101e101010', G: '0e11101711110f', H: '1111111f111111', I: '0e04040404040e', J: '0702020202120c',
    K: '11121418141211', L: '1010101010101f', M: '111b1515111111', N: '11111915131111', O: '0e11111111110e', P: '1e11111e101010', Q: '0e11111115120d', R: '1e11111e141211', S: '0f10100e01011e', T: '1f040404040404',
    U: '1111111111110e', V: '11111111110a04', W: '1111111515150a', X: '11110a040a1111', Y: '1111110a040404', Z: '1f01020408101f', 0: '0e11131519110e', 1: '040c040404040e', 2: '0e11010204081f', 3: '1f02040201110e',
    4: '02060a121f0202', 5: '1f101e0101110e', 6: '0608101e11110e', 7: '1f010204080808', 8: '0e11110e11110e', 9: '0e11110f01020c', "'": '04040800000000', '-': '0000001f000000', '&': '0c12140815120d', '!': '04040404040004', '.': '00000000000c0c'
  };
  const MARKS = { '\u0300': [2, 1], '\u0301': [2, 3], '\u0302': [1, 3], '\u0308': [1, 3] };   // grave, aigu, circonflexe, tréma
  const letters = text => {
    const out = [];
    for (const c of String(text).replace(/[’`]/g, "'").replace(/[œŒ]/g, 'OE').replace(/[æÆ]/g, 'AE').normalize('NFD').toUpperCase()) {
      if (c === ' ') out.push({ c: ' ' });
      else if (FONT[c]) out.push({ c, mark: '' });
      else if (out.length && MARKS[c]) out[out.length - 1].mark = c;
      else if (c === '\u0327' && out.length) out[out.length - 1].tail = true;
    }
    return out;
  };
  const wide = list => list.reduce((n, l) => n + (l.c === ' ' ? 3 : 6), -1);
  Model.prototype.text = function (text, x, y, z, height, color) { return this.letters(letters(text), x, y, z, height, color); };
  Model.prototype.letters = function (list, x, y, z, height, color) {
    const u = height / 7, dot = (a, b, n) => this.box(x + (a + n / 2) * u, y + b * u, z, n * u * 1.02, u * 1.02, .07, color);
    let at = -wide(list) / 2;
    for (const l of list) {
      if (l.c === ' ') { at += 3; continue; }
      for (let r = 0; r < 7; r++) {
        const bits = parseInt(FONT[l.c].substr(r * 2, 2), 16);
        for (let k = 0; k < 5; k++) if (bits >> 4 - k & 1) { let n = 1; while (k + n < 5 && bits >> 4 - k - n & 1) n++; dot(at + k, 6 - r, n); k += n; }
      }
      if (l.mark) { const [a, b] = MARKS[l.mark]; dot(at + a, 7.5, 1); dot(at + b, l.mark === '\u0302' ? 7.5 : l.mark === '\u0308' ? 7.5 : 8.3, 1); if (l.mark === '\u0302') dot(at + 2, 8.3, 1); if (l.mark < '\u0302') dot(at + (a + b) / 2, 7.9, 1); }
      if (l.tail) dot(at + 2, -1.3, 1);
      at += 6;
    }
    return this;
  };
  // Le nom sur une ligne ou deux, aussi grand que le panneau le permet.
  function nameplate(m, name) {
    const words = letters(name), lines = [words];
    let best = wide(words);
    words.forEach((l, i) => { if (l.c !== ' ') return; const a = words.slice(0, i), b = words.slice(i + 1), w = Math.max(wide(a), wide(b)); if (a.length && b.length && w < best) { best = w; lines.splice(0, lines.length, a, b); } });
    const u = Math.min(5.7 / Math.max(1, best), (lines.length > 1 ? 1.92 : 1.3) / (lines.length > 1 ? 19 : 9)), high = lines.length > 1 ? 19 * u : 9 * u;
    lines.forEach((l, i) => m.letters(l, 0, 5.02 + high / 2 - 9 * u - i * 10 * u, -.19, 7 * u, C.cream));
    return m;
  }
  function bundled(m, tone) { m.cyl(0, 0, 0, .05, .05, .1, 5, C.dark).cyl(0, .08, 0, .13, .11, .5, 7, tone).cyl(0, .58, 0, .11, .03, .42, 7, tone); for (let i = 0; i < 7; i++) m.cyl(0, .14 + i * .115, 0, .137 - Math.max(0, i - 3) * .022, .133 - Math.max(0, i - 3) * .022, .02, 7, C.snow); }

  T.models = {
    names: Object.keys(SIMPLE), C, BULBS,
    name(text) { return nameplate(new Model(), text).v; },
    simple(name) { const m = new Model(); SIMPLE[name](m); return m.v; },
    building(f, level) { const m = new Model(); BUILD[f.id](m, f, level); return m.v; }
  };
})();
