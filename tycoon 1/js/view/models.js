// Les objets mobiles : voitures montées pièce par pièce, personnages, bras robots, véhicules de service.
// Repère d'un objet : x vers l'avant, y vers le haut, posé au sol.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const { Mesh, rgb } = U;
  const DARK = '#2b3440', METAL = '#aeb8c2', STEEL = '#7f8b98', CHROME = '#e4ebf1', GOLD = '#ffc233';

  // Douze teintes, choisies à la peinture. Avant : tôle nue.
  const Hues = ['#e5383b', '#f77f00', '#ffd23f', '#6bbf3b', '#12a89d', '#2f80ed', '#1c3f94', '#8e4ec6', '#f06ba8', '#f6f4ec', '#4a5361', '#b8322a'].map(rgb);
  const Raw = rgb('#a9b4bf');

  // Citadine, coupé, baroudeur : même châssis, trois silhouettes.
  const Looks = [
    { hull: [[-.98, .22], [-1.02, .42], [-.97, .64], [-.6, .70], [.3, .68], [.78, .60], [1.0, .48], [1.04, .3], [1.0, .2], [-.92, .17]],
      cabin: [-.24, .66, 1.2, .96, .4, .82, .74, -.05], light: [1.0, .46, .33], tail: [-1.0, .52, .36], top: 1.06 },
    { hull: [[-1.02, .2], [-1.06, .44], [-1.0, .62], [-.55, .60], [.25, .55], [.82, .46], [1.05, .36], [1.07, .24], [1.0, .17], [-.96, .15]],
      cabin: [-.22, .56, 1.12, .92, .33, .62, .66, -.08], light: [1.0, .38, .36], tail: [-1.04, .5, .36], top: .89 },
    { hull: [[-1.0, .26], [-1.04, .5], [-1.0, .78], [-.6, .81], [.32, .79], [.84, .74], [1.0, .6], [1.05, .38], [1.0, .24], [-.94, .21]],
      cabin: [-.3, .78, 1.36, .98, .42, 1.14, .84, -.03], light: [1.02, .58, .34], tail: [-1.03, .62, .37], top: 1.2 }
  ];

  function car(look) {
    const o = {}, wheel = .215, axle = .62;
    const wheels = (rim, m = new Mesh()) => {
      for (const x of [-axle, axle]) for (const s of [-1, 1]) {
        m.paint('#232a33').roll(x, wheel, s * .455, wheel, .17);
        m.paint(rim, { gloss: 1 }).roll(x, wheel, s * .535, wheel * .62, .02);
        m.paint('#232a33').roll(x, wheel, s * .54, wheel * .2, .025);
      }
      return m;
    };
    o.frame = new Mesh().paint(DARK).box(0, .14, 0, 1.86, .1, .5, .03).paint(STEEL, { gloss: .5 });
    for (const s of [-1, 1]) o.frame.box(0, .2, s * .24, 1.9, .07, .08, .02);
    for (const x of [-axle, axle]) o.frame.box(x, .18, 0, .1, .07, .84, .02);
    o.wheels = wheels('#c9d2da'); o.rims = wheels(GOLD);
    // Avant la caisse : la voiturette roule déjà.
    o.kart = new Mesh().paint('#e2574c').box(-.3, .24, 0, .42, .1, .44, .04).box(-.52, .28, 0, .1, .42, .44, .04).paint(DARK).beam([.28, .3, 0], [.08, .56, 0], .05).box(.06, .52, 0, .06, .05, .3, .02).paint('#f0a02e').box(.92, .16, 0, .1, .14, .7, .04).box(-.95, .16, 0, .08, .14, .7, .03);
    o.engine = new Mesh().paint(METAL, { gloss: 1 }).box(.62, .26, 0, .42, .26, .42, .05).paint('#e07b2a', { gloss: .6 }).box(.62, .5, .09, .4, .08, .1, .03).box(.62, .5, -.09, .4, .08, .1, .03).paint(DARK).roll(.36, .4, 0, .11, .06, 'x', 10);

    const hull = o.hull = new Mesh().paint(null, { tint: 1, gloss: 1 }).extrude(look.hull, .5, .075, 0, true);
    hull.paint('#20262e');
    for (const x of [-axle, axle]) for (const e of [-1, 1]) hull.roll(x, wheel + .02, e * .47, wheel + .05, .07);   // passages de roue
    const c = look.cabin;
    hull.box(c[0], c[1] - .02, 0, c[2] * .94, .06, c[3] * .84, .02);                                    // habitacle ouvert
    const seats = o.seats = new Mesh();
    for (const x of [.12, -.42]) for (const z of [-.2, .2]) seats.paint('#b8743f').box(c[0] + x, c[1] + .02, z, .26, .09, .28, .04).box(c[0] + x - .14, c[1] + .04, z, .09, .3, .28, .04);
    seats.paint(DARK).box(c[0] + .42, c[1] + .06, -.2, .04, .14, .2, .02);
    const y = c[1], h = c[4];
    o.glass = new Mesh().paint('#27455c', { gloss: 1 }).frustum(c[0], y, 0, c[2], c[3], h, c[5], c[6], c[7]);
    o.roof = new Mesh().paint(null, { tint: 1, gloss: 1 }).box(c[0] + c[7], y + h - .02, 0, c[5] * 1.05, .075, c[6] * 1.05, .035);
    for (const s of [-1, 1]) {
      const zb = s * c[3] / 2 * .995, zt = s * c[6] / 2 * 1.0, x = c[0];
      o.roof.beam([x - .06, y, zb], [x - .06 + c[7], y + h, zt], .06);
    }
    const [lx, ly, lz] = look.light, [tx, ty, tz] = look.tail;
    o.lights = new Mesh();
    for (const s of [-1, 1]) { o.lights.paint('#fff6cf', { glow: .55 }).box(lx, ly - .055, s * lz, .07, .11, .19, .03); o.lights.paint('#ff3b30', { glow: .4 }).box(tx, ty - .05, s * tz, .06, .1, .16, .025); }
    o.trim = new Mesh().paint(CHROME, { gloss: 1 }).box(1.05, .19, 0, .07, .09, .86, .03).box(-1.05, .2, 0, .07, .09, .86, .03).paint('#fffdf4').box(1.095, .2, 0, .02, .08, .26, .008).paint('#1f2731').box(lx + .03, ly - .07, 0, .05, .1, .34, .02);
    for (const s of [-1, 1]) o.trim.paint(null, { tint: 1, gloss: 1 }).box(c[0] + c[2] * .43, c[1] + .06, s * .54, .09, .09, .1, .03);
    const back = look.hull[2];
    o.aero = new Mesh().paint(null, { tint: 1, gloss: 1 }).box(back[0] + .08, back[1] + .2, 0, .22, .045, .96, .02).paint('#20262e').box(back[0] + .1, back[1] - .02, .3, .08, .23, .05, .015).box(back[0] + .1, back[1] - .02, -.3, .08, .23, .05, .015);
    for (const s of [-1, 1]) o.aero.box(0, .15, s * .5, .86, .07, .07, .02);
    // Bandes de course, posées sur le capot, le toit et le coffre.
    const up = (x) => { const p = look.hull; for (let k = 2; k < 6; k++) if (x >= p[k][0] && x <= p[k + 1][0]) { const t = (x - p[k][0]) / (p[k + 1][0] - p[k][0]); return p[k][1] + (p[k + 1][1] - p[k][1]) * t; } return p[5][1]; };
    // Portière côté clients, articulée à l'avant, et l'ouverture qu'elle découvre.
    const tall = c[1] - .25; o.hinge = c[0] + .58;
    o.door = new Mesh().paint(null, { tint: 1, gloss: 1 }).box(-.33, 0, 0, .64, tall, .045, .02).paint('#39424e').box(-.33, .03, .026, .56, tall - .07, .01, .004).paint(CHROME, { gloss: 1 }).box(-.52, tall * .66, -.03, .12, .035, .03, .01);
    // La vitre et son cadre montent jusqu'au toit : c'est ce qu'on voit dépasser quand elle s'ouvre du côté caché.
    const rise = c[4] - .03; o.pane = new Mesh().paint('#9fd4ea', { gloss: 1, glow: .1 }).box(-.33, tall, 0, .54, rise, .025, .008).paint(CHROME, { gloss: 1 }).box(-.62, tall - .01, 0, .05, rise + .03, .05, .012).box(-.04, tall - .01, 0, .05, rise + .03, .05, .012).box(-.33, tall + rise - .02, 0, .64, .05, .05, .012);
    o.gap = new Mesh().paint('#171c23').box(-.33, .01, 0, .62, tall - .02, .02, .004);
    o.stripes = new Mesh().paint('#fffdf4', { gloss: .6 });
    for (const s of [-.13, .13]) {
      const x0 = c[0] + c[2] / 2 - .02, x1 = .97, n = 5;
      for (let k = 0; k < n; k++) { const a = x0 + (x1 - x0) * k / n, b = x0 + (x1 - x0) * (k + 1) / n; o.stripes.face([[a, up(a) + .012, s - .06], [b, up(b) + .012, s - .06], [b, up(b) + .012, s + .06], [a, up(a) + .012, s + .06]], [0, 1, 0]); }
      o.stripes.box(c[0] + c[7], y + h + .05, s, c[5] * .98, .014, .12, .004);
    }
    return o;
  }

  function models(gl) {
    const m = { cars: Looks.map(car) };

    // Personnages : trois volumes et deux jambes, lisibles à trente pixels.
    m.torso = new Mesh().paint(null, { tint: 1 }).cylinder(0, .3, 0, .155, .36, 10, .115, false).sphere(0, .66, 0, .115, .05, 10);
    m.arm = new Mesh().paint(null, { tint: 1 }).cylinder(0, -.25, 0, .042, .27, 6, .05).paint('#e2ad84').sphere(0, -.27, 0, .048, .05, 6);      // pend de l'épaule : chacun a son geste
    m.head = new Mesh().paint(null, { tint: 1 }).sphere(0, .86, 0, .165, .17, 12).paint('#2a2f38').sphere(.152, .88, .055, .02, .028, 6).sphere(.152, .88, -.055, .02, .028, 6);
    m.hair = new Mesh().paint(null, { tint: 1 }).sphere(-.022, .885, 0, .178, .165, 12, 0, 1.6).box(-.125, .8, 0, .1, .12, .26, .04);
    m.long = new Mesh().paint(null, { tint: 1 }).box(-.09, .6, 0, .15, .34, .3, .06);
    m.helmet = new Mesh().paint(null, { tint: 1, gloss: .7 }).sphere(-.01, .9, 0, .188, .17, 12, 0, 1.55).box(.12, .9, 0, .16, .03, .26, .012);
    m.leg = new Mesh().paint(null, { tint: 1 }).box(0, .04, 0, .1, .3, .1, .03).paint('#39424e').box(.025, 0, 0, .17, .07, .11, .025);
    m.bag = new Mesh().paint(null, { tint: 1 }).box(-.17, .4, 0, .12, .26, .22, .05);

    // Bras robot en trois segments : base, bras, avant-bras avec outil.
    m.armBase = new Mesh().paint(DARK).cylinder(0, 0, 0, .26, .1, 14).paint(null, { tint: 1, gloss: .5 }).cylinder(0, .1, 0, .2, .26, 14, .16).roll(0, .42, 0, .15, .28, 'z', 12);
    m.armLow = new Mesh().paint(null, { tint: 1, gloss: .5 }).box(0, -.05, 0, .16, 1.0, .16, .05).paint(DARK).roll(0, .92, 0, .11, .24, 'z', 12);
    m.armHigh = new Mesh().paint(null, { tint: 1, gloss: .5 }).box(.36, -.065, 0, .8, .13, .13, .045).paint(DARK).box(.8, -.05, 0, .14, .1, .1, .03).paint(CHROME, { gloss: 1 }).box(.9, -.02, 0, .12, .04, .04, .01);
    m.motor = new Mesh().paint(METAL, { gloss: 1 }).box(0, -.3, 0, .42, .26, .42, .05).paint('#e07b2a', { gloss: .6 }).box(0, -.06, .1, .4, .08, .1, .03).box(0, -.06, -.1, .4, .08, .1, .03);
    m.cable = new Mesh().paint('#38424e').box(0, 0, 0, .035, 1, .035, .001);
    m.seat = new Mesh().paint('#b8743f').box(0, 0, 0, .3, .1, .3, .04).box(-.15, .04, 0, .09, .34, .3, .04);
    m.pane = new Mesh().paint('#8fd3e8', { gloss: 1, glow: .1 }).box(0, -.02, 0, .62, .035, .7, .01).paint(DARK).cylinder(0, .01, .18, .07, .06, 8).cylinder(0, .01, -.18, .07, .06, 8);
    m.fan = new Mesh().paint('#eef4f8', { gloss: .6 });
    for (let k = 0; k < 6; k++) { const t = k / 6 * Math.PI * 2, c = Math.cos(t), s = Math.sin(t), q = .16; m.fan.face([[c * .1 - s * q, s * .1 + c * q, .06], [c * .1 + s * q, s * .1 - c * q, -.06], [c * .95 + s * q, s * .95 - c * q, -.06], [c * .95 - s * q, s * .95 + c * q, .06]], [0, 0, -1]); }
    m.fan.paint('#ff7a45').roll(0, 0, 0, .17, .24, 'z', 12);
    m.puff = new Mesh().paint(null, { tint: 1 }).sphere(0, 0, 0, .5, .5, 8);
    m.chip = new Mesh().paint(null, { tint: 1, glow: .25 }).box(0, -.5, 0, 1, 1, 1, .1);
    m.scan = new Mesh().paint(null, { tint: 1, glow: 1 }).box(0, 0, 0, .05, 1, .05, .01);

    // Camion porte-voitures, car de clients, grue de chantier.
    const truck = m.truck = new Mesh().paint('#0f7f78', { gloss: .8 }).box(2.6, .45, 0, 1.3, 1.5, 1.5, .16).paint('#27455c', { gloss: 1 }).box(2.95, 1.15, 0, .7, .6, 1.52, .08).paint('#fff9ec').box(2.6, 1.9, 0, 1.1, .1, 1.36, .05).paint(DARK).box(0, .4, 0, 6, .16, 1.2, .05).paint('#e9eef2').box(-.7, .62, 0, 4.7, .1, 1.5, .04).box(-.7, 1.98, 0, 4.7, .1, 1.5, .04);
    for (const x of [-3, -.7, 1.55]) for (const s of [-1, 1]) truck.paint('#ffbe2e').box(x, .66, s * .72, .1, 1.4, .08, .02);
    for (const x of [-2.4, -1.7, 1.6, 2.7]) for (const s of [-1, 1]) truck.paint('#232a33').roll(x, .34, s * .66, .34, .24).paint('#dfe6ec').roll(x, .34, s * .785, .18, .02);
    truck.paint('#fff6cf', { glow: .6 }).box(3.27, .62, .5, .06, .16, .22, .03).box(3.27, .62, -.5, .06, .16, .22, .03);
    const coach = m.coach = new Mesh().paint('#fff4dc', { gloss: .8 }).box(0, .34, 0, 6, 1.55, 1.7, .2).paint('#ff9f2e', { gloss: .8 }).box(0, .5, 0, 6.03, .4, 1.73, .1).paint('#27455c', { gloss: 1 }).box(-.1, 1.12, 0, 5.4, .55, 1.73, .06).box(2.9, .98, 0, .24, .72, 1.5, .08).paint('#fff4dc');
    for (let k = -2; k <= 2; k++) coach.box(k * 1.05, 1.1, 0, .09, .6, 1.75, .02);
    coach.paint('#ff9f2e').box(-.4, 1.86, 0, 3, .14, 1.1, .06);
    for (const x of [-1.9, 1.9]) for (const s of [-1, 1]) coach.paint('#232a33').roll(x, .36, s * .76, .36, .24).paint('#dfe6ec').roll(x, .36, s * .885, .19, .02);
    coach.paint('#fff6cf', { glow: .6 }).box(3.0, .6, .6, .06, .16, .22, .03).box(3.0, .6, -.6, .06, .16, .22, .03);
    m.mast = new Mesh().paint('#ffb52e');
    for (let y = 0; y < 6; y++) for (const [a, b] of [[-1, -1], [1, 1]]) m.mast.beam([a * .2, y, b * .2], [-a * .2, y + 1, b * .2], .07);
    for (const [a, b] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) m.mast.box(a * .2, 0, b * .2, .08, 6.2, .08, .01);
    m.mast.paint('#7a8591').box(0, 0, 0, 1.3, .3, 1.3, .08);
    m.jib = new Mesh().paint('#ffb52e').box(1.4, 0, 0, 5.4, .16, .16, .02).box(1.4, .36, 0, 5.2, .08, .08, .01).paint('#7a8591').box(-1.1, -.24, 0, .7, .5, .46, .06).paint('#fff9ec').box(.1, -.5, .32, .5, .6, .36, .05);
    for (let k = 0; k < 9; k++) m.jib.paint('#ffb52e').beam([-1 + k * .58, .06, 0], [-.7 + k * .58, .4, 0], .05);
    m.crate = new Mesh().paint('#c78b4b').box(0, 0, 0, .8, .55, .8, .05).paint('#a56d33').box(0, .2, 0, .84, .1, .84, .02);
    m.cone = new Mesh().paint('#ff7a2e').box(0, 0, 0, .34, .05, .34, .02).cylinder(0, .05, 0, .12, .36, 10, .035).paint('#ffffff').cylinder(0, .19, 0, .088, .08, 10, .07, false);

    // Arbres et rochers, en deux finesses ; ailes des moulins.
    m.trees = U.grow(10); m.lightTrees = U.grow(7);
    m.rotor = new Mesh().paint('#f4f6f5'); for (let k = 0; k < 3; k++) { const a = k * Math.PI * 2 / 3; m.rotor.beam([0, 0, 0], [Math.cos(a) * 4.6, Math.sin(a) * 4.6, 0], .24); }
    m.rotor.paint('#e5744c').roll(0, 0, -.1, .34, .4, 'z', 12);
    return send(m, gl);
  }
  function send(m, gl) {
    const r = {};
    for (const k in m) r[k] = typeof m[k] === 'number' ? m[k] : m[k] instanceof Mesh ? gl.upload(m[k]) : Array.isArray(m[k]) ? m[k].map(x => x instanceof Mesh ? gl.upload(x) : send(x, gl)) : send(m[k], gl);
    return r;
  }

  // Dessine une voiture dans son état exact : un bit par station franchie.
  function drawCar(gl, m, c, x, y, z, dx, dz, s = 1) {
    const g = m.cars[c.look], p = c.parts, tint = p & 8 ? Hues[c.hue] : Raw, put = (k, t) => gl.put(g[k], x, y, z, dx, dz, t, s);
    put('frame'); put(p & 512 ? 'rims' : 'wheels');
    if (!(p & 4)) { put('kart'); if (p & 2) put('engine'); return; }
    put('hull', tint);
    if (p & 32) { put('glass'); put('roof', tint); } else if (p & 16) put('seats');
    if (p & 64) put('lights');
    if (p & 128) put('trim', tint);
    if (p & 256) put('aero', tint);
    if (p & 512) put('stripes');
  }

  const Skin = ['#f6cfae', '#eab58c', '#c98a5e', '#9a623d', '#6d4329'].map(rgb), HairTone = ['#2b2320', '#5b3a26', '#8a5a33', '#d9a441', '#b8b2a7', '#a83f2c'].map(rgb);
  const Shirt = ['#ff6b57', '#2f80ed', '#ffc233', '#3fb96f', '#a35bd6', '#ff8fb1', '#17a2a2', '#f58a2c', '#f4f1e6', '#3c4a63'].map(rgb), Pants = ['#35506f', '#4b4f5c', '#8a6b4f', '#2f3a48', '#5a7bb0'].map(rgb);
  // look : graine d'apparence. step : distance parcourue, pour le pas.
  function drawPerson(gl, m, look, x, y, z, dx, dz, step, o = {}) {
    const s = 1.12, w = o.moving ? Math.sin(step * 7) * .13 : 0, hop = (o.moving ? Math.abs(Math.cos(step * 7)) * .035 : 0) + (o.hop || 0), px = -dz * .075 * s, pz = dx * .075 * s;
    const pants = o.pants || Pants[look % 5], shirt = o.shirt || Shirt[(look >> 2) % 10], lean = o.lean || 0;
    gl.put(m.leg, x + dx * w + px, y + Math.max(0, w) * .3, z + dz * w + pz, dx, dz, pants, s);
    gl.put(m.leg, x - dx * w - px, y + Math.max(0, -w) * .3, z - dz * w - pz, dx, dz, pants, s);
    gl.put(m.torso, x, y + hop, z, dx, dz, shirt, s, s, lean);
    const arm = (a, e) => {
      const f = (.02 * Math.cos(lean) - .62 * Math.sin(lean)) * s, u = (.02 * Math.sin(lean) + .62 * Math.cos(lean)) * s, q = e * .165 * s, ax = x + dx * f - dz * q, az = z + dz * f + dx * q;
      gl.put(m.arm, ax, y + hop + u, az, dx, dz, shirt, s, s, a);
      if (o.tool && e < 0) { const r = .31 * s; gl.put(m.chip, ax + dx * Math.sin(a) * r, y + hop + u - Math.cos(a) * r, az + dz * Math.sin(a) * r, dx, dz, o.tool, .1, .17, a); }
    };
    arm(o.moving ? w * 3.4 : o.left || 0, 1); arm(o.moving ? -w * 3.4 : o.right || 0, -1);
    gl.put(m.head, x, y + hop, z, dx, dz, Skin[(look >> 1) % 5], s, s, lean);
    if (o.helmet) gl.put(m.helmet, x, y + hop, z, dx, dz, o.helmet, s, s, lean);
    else { const h = HairTone[(look >> 3) % 6]; gl.put(m.hair, x, y + hop, z, dx, dz, h, s, s, lean); if (look % 3 === 0) gl.put(m.long, x, y + hop, z, dx, dz, h, s, s, lean); }
    if (o.bag) gl.put(m.bag, x, y + hop, z, dx, dz, Shirt[(look >> 5) % 10], s);
  }
  // Au volant : on ne voit que le buste, mains devant.
  function drawDriver(gl, m, look, x, y, z, dx, dz) {
    const s = .92, top = Shirt[(look >> 2) % 10]; x -= dx * .3; z -= dz * .3;
    gl.put(m.torso, x, y, z, dx, dz, top, s); gl.put(m.head, x, y, z, dx, dz, Skin[(look >> 1) % 5], s); gl.put(m.hair, x, y, z, dx, dz, HairTone[(look >> 3) % 6], s);
    for (const e of [-1, 1]) gl.put(m.arm, x - dz * e * .15, y + .57, z + dx * e * .15, dx, dz, top, s, s, 1.25);
  }
  // Portière côté clients, ouverte de « open » (0 à 1). Avant la caisse, il n'y a pas de portière.
  function drawDoor(gl, m, car, x, y, z, dx, dz, open) {
    if (!(car.parts & 4) || open <= 0) return;
    const g = m.cars[car.look], a = open * 1.5, c = Math.cos(a), s = Math.sin(a), hx = x + dx * g.hinge + dz * .51, hz = z + dz * g.hinge - dx * .51;
    gl.put(g.gap, hx, y + .24, hz, dx, dz); gl.put(g.door, hx, y + .23, hz, dx * c - dz * s, dz * c + dx * s, car.parts & 8 ? Hues[car.hue] : Raw);
    if (car.parts & 32) gl.put(g.pane, hx, y + .23, hz, dx * c - dz * s, dz * c + dx * s);
  }
  // Pose d'un bras robot : a = épaule, b = coude, en radians depuis l'horizontale.
  function drawArm(gl, m, x, y, z, dx, dz, a, b, color, s = 1) {
    const sy = y + .42 * s, l = .92 * s, ex = Math.cos(a) * l, ey = Math.sin(a) * l;
    gl.put(m.armBase, x, y, z, dx, dz, color, s);
    gl.put(m.armLow, x, sy, z, dx, dz, color, s, s, a - Math.PI / 2);
    gl.put(m.armHigh, x + dx * ex, sy + ey, z + dz * ex, dx, dz, color, s, s, b);
    const t = .95 * s;
    return [x + dx * (ex + Math.cos(b) * t), sy + ey + Math.sin(b) * t, z + dz * (ex + Math.cos(b) * t)];
  }

  U.Models = { build: models, drawCar, drawPerson, drawDriver, drawDoor, drawArm, Hues, Raw };
})(Usine);
