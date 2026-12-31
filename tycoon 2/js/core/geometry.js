// Lignes et parcours. Portage de Core/Geometry.cs, Core/Course.cs et Core/Network.cs.
var T = globalThis.T = globalThis.T || {};
(function () {
  'use strict';
  const P = (x, y, z) => ({ x, y, z });

  // Une ligne brisée mesurée. Avec un rayon, les angles sont arrondis.
  class Line {
    constructor(points, radius) {
      const pts = [];
      const n = points.length;
      for (let i = 0; i < n; i++) {
        const b = points[i];
        if (!radius || i === 0 || i === n - 1) { pts.push(b); continue; }
        const a = points[i - 1], c = points[i + 1];
        const la = Math.hypot(b.x - a.x, b.z - a.z), lc = Math.hypot(c.x - b.x, c.z - b.z);
        const cut = Math.min(radius, la / 2, lc / 2);
        if (cut < .02) { pts.push(b); continue; }
        const s = P(b.x + (a.x - b.x) * cut / la, b.y, b.z + (a.z - b.z) * cut / la);
        const e = P(b.x + (c.x - b.x) * cut / lc, b.y, b.z + (c.z - b.z) * cut / lc);
        const k = cut > 3 ? 14 : 6;
        for (let j = 0; j <= k; j++) {
          const t = j / k, u = 1 - t;
          pts.push(P(u * u * s.x + 2 * u * t * b.x + t * t * e.x, b.y, u * u * s.z + 2 * u * t * b.z + t * t * e.z));
        }
      }
      this.p = [pts[0]];
      this.d = [0];
      for (let i = 1; i < pts.length; i++) {
        const a = this.p[this.p.length - 1], b = pts[i], l = Math.hypot(b.x - a.x, b.y - a.y, b.z - a.z);
        if (l < 1e-4) continue;
        this.p.push(b);
        this.d.push(this.d[this.d.length - 1] + l);
      }
      this.length = this.d[this.d.length - 1];
    }
    seg(d) {
      let lo = 0, hi = this.d.length - 1;
      while (hi - lo > 1) { const m = lo + hi >> 1; if (this.d[m] <= d) lo = m; else hi = m; }
      return lo;
    }
    at(d) {
      if (this.p.length === 1 || d <= 0) return this.p[0];
      if (d >= this.length) return this.p[this.p.length - 1];
      const i = this.seg(d), a = this.p[i], b = this.p[i + 1], t = (d - this.d[i]) / (this.d[i + 1] - this.d[i]);
      return P(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
    }
    heading(d) {
      if (this.p.length === 1) return P(0, 0, -1);
      const a = this.at(Math.max(0, Math.min(this.length, d) - .25)), b = this.at(Math.min(this.length, Math.max(0, d) + .25));
      const l = Math.hypot(b.x - a.x, b.z - a.z) || 1;
      return P((b.x - a.x) / l, (b.y - a.y) / l, (b.z - a.z) / l);
    }
  }

  // Un véhicule sur sa ligne : vitesse limite, départ, arrivée, accélération et freinage connus d'avance.
  class Course {
    constructor(line, limit, start, end, accel, brake) {
      this.line = line;
      const n = Math.max(2, Math.ceil(line.length / .25) + 1), ds = line.length / (n - 1), v = new Float64Array(n);
      for (let i = 0; i < n; i++) v[i] = limit(i * ds);
      v[0] = Math.min(v[0], start || .001);
      v[n - 1] = Math.min(v[n - 1], end || .001);
      for (let i = 1; i < n; i++) v[i] = Math.min(v[i], Math.sqrt(v[i - 1] * v[i - 1] + 2 * accel * ds));
      for (let i = n - 2; i >= 0; i--) v[i] = Math.min(v[i], Math.sqrt(v[i + 1] * v[i + 1] + 2 * brake * ds));
      this.t = new Float64Array(n);
      for (let i = 1; i < n; i++) this.t[i] = this.t[i - 1] + 2 * ds / Math.max(.05, v[i] + v[i - 1]);
      this.ds = ds;
      this.seconds = this.t[n - 1];
    }
    at(s) {
      if (s <= 0) return 0;
      if (s >= this.seconds) return this.line.length;
      let lo = 0, hi = this.t.length - 1;
      while (hi - lo > 1) { const m = lo + hi >> 1; if (this.t[m] <= s) lo = m; else hi = m; }
      return (lo + (s - this.t[lo]) / (this.t[hi] - this.t[lo])) * this.ds;
    }
  }

  // Toute marche suit ce graphe. Un trajet se cherche avec les terrains ouverts à son départ :
  // un nouveau quartier ne déplace jamais quelqu'un en route.
  class Network {
    constructor(site) {
      this.nodes = site.nodes.map(n => P(n.x, 0, n.z));
      this.links = this.nodes.map(() => []);
      this.ends = new Map();
      this.paths = new Map();
      this.trees = new Map();
      site.edges.forEach((e, i) => {
        const d = Math.max(.01, Math.hypot(this.nodes[e.a].x - this.nodes[e.b].x, this.nodes[e.a].z - this.nodes[e.b].z));
        this.links[e.a].push([e.b, d, e.zone]);
        this.links[e.b].push([e.a, d, e.zone]);
        this.ends.set(Math.min(e.a, e.b) * 4096 + Math.max(e.a, e.b), i);
      });
    }
    tree(from, zones) {
      const key = from * 16 + zones;
      let t = this.trees.get(key);
      if (t) return t;
      const n = this.nodes.length, cost = new Array(n).fill(Infinity), back = new Array(n).fill(-1), done = new Array(n).fill(false);
      cost[from] = 0;
      for (; ;) {
        let at = -1;
        for (let i = 0; i < n; i++) if (!done[i] && cost[i] < Infinity && (at < 0 || cost[i] < cost[at])) at = i;
        if (at < 0) break;
        done[at] = true;
        for (const [to, d, zone] of this.links[at])
          if (zone < zones && cost[at] + d < cost[to]) { cost[to] = cost[at] + d; back[to] = at; }
      }
      t = { cost, back };
      this.trees.set(key, t);
      return t;
    }
    path(from, to, zones) {
      const key = (from * 4096 + to) * 16 + zones;
      if (this.paths.has(key)) return this.paths.get(key);
      let line = null;
      if (from === to) line = new Line([this.nodes[from]]);
      else {
        const back = this.tree(from, zones).back;
        if (back[to] >= 0) {
          const pts = [];
          for (let i = to; i !== from; i = back[i]) pts.push(this.nodes[i]);
          pts.push(this.nodes[from]);
          line = new Line(pts.reverse(), 1.1);
        }
      }
      this.paths.set(key, line);
      return line;
    }
    edges(from, to, zones) {
      const back = this.tree(from, zones).back, r = [];
      if (from === to || back[to] < 0) return r;
      for (let i = to; i !== from; i = back[i]) {
        const e = this.ends.get(Math.min(i, back[i]) * 4096 + Math.max(i, back[i]));
        if (e !== undefined) r.push(e);
      }
      return r;
    }
  }
  Object.assign(T, { P, Line, Course, Network });
})();
