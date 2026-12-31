// Une seule courbe pour le tapis, les objets et les machines (« une seule source par vérité »).
(function (g) {
  const O = g.O;
  O.Track = class {
    constructor(points, radius = 1.7) {
      const p = this.p = [];
      points.forEach((c, i) => {
        const a = points[i - 1], b = points[i + 1];
        if (!a || !b) { p.push(c.slice()); return; }
        const u = unit(a, c), v = unit(c, b);
        for (let k = 0; k <= 10; k++) {       // quart de cercle entre les deux segments
          const t = k / 10 * Math.PI / 2, s = 1 - Math.sin(t), e = 1 - Math.cos(t);
          p.push([c[0] - u[0] * radius * s + v[0] * radius * e, c[1] - u[1] * radius * s + v[1] * radius * e]);
        }
      });
      const l = this.l = [0];
      for (let i = 1; i < p.length; i++) l.push(l[i - 1] + Math.hypot(p[i][0] - p[i - 1][0], p[i][1] - p[i - 1][1]));
      this.length = l[l.length - 1];
    }
    // position et direction à la distance s ; le résultat est réutilisé pour ne rien allouer
    at(s, out = {}) {
      const { p, l } = this;
      s = Math.max(0, Math.min(this.length, s));
      let a = 0, b = l.length - 1;
      while (b - a > 1) { const m = (a + b) >> 1; if (l[m] <= s) a = m; else b = m; }
      const d = l[b] - l[a] || 1, t = (s - l[a]) / d;
      out.dx = (p[b][0] - p[a][0]) / d; out.dz = (p[b][1] - p[a][1]) / d;
      out.x = p[a][0] + out.dx * d * t; out.z = p[a][1] + out.dz * d * t;
      return out;
    }
    near(x, z) {
      let best = 1e9, at = 0;
      for (let i = 1; i < this.p.length; i++) {
        const [ax, az] = this.p[i - 1], [bx, bz] = this.p[i], ux = bx - ax, uz = bz - az, n = ux * ux + uz * uz || 1;
        const t = Math.max(0, Math.min(1, ((x - ax) * ux + (z - az) * uz) / n));
        const d = Math.hypot(ax + ux * t - x, az + uz * t - z);
        if (d < best) { best = d; at = this.l[i - 1] + t * Math.sqrt(n); }
      }
      return at;
    }
  };
  const unit = (a, b) => { const d = Math.hypot(b[0] - a[0], b[1] - a[1]); return [(b[0] - a[0]) / d, (b[1] - a[1]) / d]; };

  // Implantation : tout ce qui se place se déduit des deux tracés.
  O.Plan = class {
    constructor(site) {
      this.site = site;
      const m = this.in = new O.Track(site.inPath), r = this.out = new O.Track(site.outPath);
      this.scan = m.near(...site.scan);
      // Les quais tombent sur un même pas de tapis (à 3 cm près) : les objets de chaque barge s'intercalent sans trou perdu.
      const step = site.belt.speed / O.HZ;
      this.beat = site.bays.map(x => Math.round((this.scan - m.near(x, site.inPath[0][1])) / step));
      this.bay = this.beat.map(n => this.scan - n * step);
      this.wreck = m.near(site.wreckX, site.inPath[0][1]);
      this.pad = site.pads.map(x => r.near(x, site.outPath[0][1]));
      this.inEnd = site.inEnd.map(p => m.near(...p));
      this.outEnd = site.outEnd.map(p => r.near(...p));
      this.line = site.lines.map(l => {
        const s = m.near(...l.at), u = r.near(...l.at), d = m.at(s);
        return { s, u, x: l.at[0], z: l.at[1], yaw: Math.atan2(d.dx, d.dz) };
      });
    }
  };
})(globalThis);
