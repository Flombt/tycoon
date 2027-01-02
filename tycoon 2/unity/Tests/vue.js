// Le témoin JavaScript de View.cs : chaque maillage, puis chaque instance de plusieurs centaines d'images, résumés par une empreinte.
(function () {
  'use strict';
  const S = T.Session;
  const hash = words => { let h = 2166136261; for (const w of words) h = Math.imul(h ^ w, 16777619) >>> 0; return h; };
  const pack = geo => {   // le rangement de gl.js
    const n = geo.length / 10, buf = new ArrayBuffer(n * 20), f = new Float32Array(buf), b = new Int8Array(buf), u = new Uint8Array(buf);
    for (let i = 0; i < n; i++) {
      const o = i * 10, q = i * 20;
      f[i * 5] = geo[o]; f[i * 5 + 1] = geo[o + 1]; f[i * 5 + 2] = geo[o + 2];
      for (let k = 0; k < 3; k++) { b[q + 12 + k] = Math.round(geo[o + 3 + k] * 127); u[q + 16 + k] = Math.round(Math.max(0, Math.min(1, geo[o + 6 + k])) * 255); }
      u[q + 19] = Math.round(geo[o + 9] / 4 * 255);
    }
    return new Uint32Array(buf);
  };
  class B {
    constructor(mesh, fixed, shadow) { this.mesh = mesh; this.shadow = shadow; this.n = 0; this.v = []; }
    clear() { this.n = 0; this.v = []; return this; }
    add(x, y, z, yaw, sx, sy, sz, pitch, tint, extra) {
      this.v.push(x, y, z, yaw || 0, sx === undefined ? 1 : sx, sy === undefined ? 1 : sy, sz === undefined ? 1 : sz, pitch || 0, tint ? tint[0] : 1, tint ? tint[1] : 1, tint ? tint[2] : 1, extra === undefined ? 1 : extra);
      this.n++;
    }
    get h() { return hash(new Uint32Array(new Float32Array(this.v).buffer)); }
  }
  let show = false;
  const e = {
    meshes: new Map(),
    upload(name, geo) { const m = { name }; this.meshes.set(name, m); print('maillage ' + name + ' ' + geo.length / 10 + ' ' + hash(pack(geo))); return m; },
    batch(mesh, fixed, shadow) { return new B(mesh, fixed, shadow !== false); },
    render(view, sun, list, halos, o) {
      if (!show) return;
      for (const b of list) print(b.mesh.name + ' ' + b.n + ' ' + b.shadow + ' ' + b.h);
      print('halos ' + halos.n + ' ' + halos.h);
      print('vue ' + hash(new Uint32Array(new Float32Array([...view.right, ...view.up, ...view.forward, ...view.center, ...view.half, view.pitch, ...sun.dir, ...sun.color, ...sun.sky, ...sun.bounce, ...sun.clear, sun.night]).buffer)));
    }
  };
  const site = T.makeSite(), cam = new T.Camera();
  const play = (s, seconds, buys, o) => {
    const w = new T.World(e, s);
    cam.resize(486, 864); cam.home();
    for (let k = 0; k < seconds * 30; k++) {
      s.step();
      if (buys && k % 60 === 0) {
        const kinds = ['parking', 'zone', 'level', 'level', 'speed'], kind = kinds[Math.floor(s.random() * 5)], i = kind === 'zone' ? s.state.zones : kind === 'parking' ? 0 : Math.floor(s.random() * site.facilities.length), q = s.quote(kind, i);
        s.state.coins += 400;
        if (!q.reason) s.buy(q);
      }
      if (k === 200) cam.pan(120, 77); if (k === 260) cam.zoom(1.3, 100, 500); if (k === 330) cam.frame(12, 9, 14, .4, .1); if (k === 420) cam.goHome();
      cam.bounds = w.bounds; cam.update(1 / 30, o.still);
      show = k % 20 === 0;
      w.frame(1 / 30, cam, { alpha: .37, still: !!o.still, flakes: 0, pixel: 1, gift: o.gift });
      if (show) {
        print('cadrans ' + w.dials.length + ' ' + hash(new Uint32Array(new Float32Array([].concat(...w.dials.map(d => [d.x, d.y, d.z, d.t, d.big ? 1 : 0]))).buffer)));
        const hits = [];
        for (let y = 20; y < 864; y += 60) for (let x = 20; x < 486; x += 60) { const h = w.pick(cam, x, y); hits.push(h ? h.kind + (h.index === undefined ? '' : h.index) : '-'); }
        print('touches ' + hits.join(' '));
      }
    }
  };
  site.facilities.forEach(f => f.levels.forEach((_, l) => { e.upload(f.id + '-' + (l + 1), T.models.building(f, l + 1)); }));
  for (const n of ['Chez Noël', 'Là-haut sur la montagne', 'ÇA VA, L’Île d\'Œuvre ?', 'Ñandú & Ø 12!']) e.upload('nom-' + n.length, T.models.name(n));
  const a = new S(site); a.state.seed = 77;
  play(a, 900, true, { gift: true });
  play(S.complete(site, 240), 120, false, {});
  const c = S.complete(site, 60); c.state.wallet.queue = 50;
  play(c, 90, false, { still: true, gift: true });
})();
