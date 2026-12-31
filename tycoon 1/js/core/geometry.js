// Tracés : port de Core/Geometry.cs et Runtime/RoadPath.cs. Repère au sol (x, z), en mètres.
// Un tracé sert à la fois à la simulation et au dessin : une seule source par vérité.
var Usine = Usine || {};

(function (U) {
  'use strict';

  class Line {
    constructor(points) {
      this.p = [];
      for (const q of points) {
        const l = this.p[this.p.length - 1];
        if (!l || Math.hypot(l[0] - q[0], l[1] - q[1]) > 1e-4) this.p.push([q[0], q[1]]);
      }
      if (this.p.length === 1) this.p.push([this.p[0][0] + 1e-3, this.p[0][1]]);
      this.at = [0];
      for (let i = 1; i < this.p.length; i++)
        this.at.push(this.at[i - 1] + Math.hypot(this.p[i][0] - this.p[i - 1][0], this.p[i][1] - this.p[i - 1][1]));
      this.length = this.at[this.at.length - 1];
    }

    // Virages arrondis : chaque angle devient un arc dont le rayon tient dans les deux segments voisins.
    static rounded(points, radius) {
      const src = new Line(points).p, out = [src[0]];
      for (let i = 1; i < src.length - 1; i++) {
        const a = src[i - 1], b = src[i], c = src[i + 1];
        const ux = b[0] - a[0], uz = b[1] - a[1], vx = c[0] - b[0], vz = c[1] - b[1];
        const lu = Math.hypot(ux, uz), lv = Math.hypot(vx, vz);
        const dot = Math.max(-1, Math.min(1, (ux * vx + uz * vz) / (lu * lv))), turn = Math.acos(dot);
        if (turn < .02) { out.push(b); continue; }
        const cut = Math.min(radius * Math.tan(turn / 2), lu * .5, lv * .5);
        const s = [b[0] - ux / lu * cut, b[1] - uz / lu * cut], e = [b[0] + vx / lv * cut, b[1] + vz / lv * cut];
        const n = Math.max(3, Math.ceil(turn / .2));
        for (let k = 0; k <= n; k++) {
          const t = k / n, q = 1 - t;            // Bézier quadratique : tangente aux deux segments
          out.push([q * q * s[0] + 2 * q * t * b[0] + t * t * e[0], q * q * s[1] + 2 * q * t * b[1] + t * t * e[1]]);
        }
      }
      out.push(src[src.length - 1]);
      return new Line(out);
    }

    static join(...lines) { return new Line([].concat(...lines.map(l => l.p))); }

    index(d) {
      let lo = 0, hi = this.at.length - 2;
      while (lo < hi) { const m = (lo + hi + 1) >> 1; if (this.at[m] <= d) lo = m; else hi = m - 1; }
      return lo;
    }

    point(d) {
      d = Math.max(0, Math.min(this.length, d));
      const i = this.index(d), t = (d - this.at[i]) / (this.at[i + 1] - this.at[i]);
      return [this.p[i][0] + (this.p[i + 1][0] - this.p[i][0]) * t, this.p[i][1] + (this.p[i + 1][1] - this.p[i][1]) * t];
    }

    // Échantillonné des deux côtés du point : le véhicule tourne sans à-coup.
    dir(d, reach = .55) {
      const a = this.point(d - reach), b = this.point(d + reach), l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1;
      return [(b[0] - a[0]) / l, (b[1] - a[1]) / l];
    }

    slice(from, to) {
      const out = [this.point(from)];
      for (let i = 0; i < this.p.length; i++) if (this.at[i] > from + 1e-3 && this.at[i] < to - 1e-3) out.push(this.p[i]);
      out.push(this.point(to));
      return new Line(out);
    }
  }

  U.Line = Line;
})(Usine);
