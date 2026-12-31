// Ce qui flotte au-dessus de la carte : cadrans de service (port de ServiceDial.cs), chantiers, gains, humeurs, bulle d'offre.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const TAU = Math.PI * 2;

  U.Overlay = class {
    constructor(canvas) { this.canvas = canvas; this.c = canvas.getContext('2d'); this.floats = []; }
    resize(w, h, ratio) { this.canvas.width = Math.round(w * ratio); this.canvas.height = Math.round(h * ratio); this.w = w; this.h = h; this.ratio = ratio; }
    gain(x, z, coins) { this.floats.push({ x, z, text: '+' + U.money(coins), age: 0 }); if (this.floats.length > 14) this.floats.shift(); }

    // Cadran : unités du dépôt (20), mis à l'échelle r.
    dial(x, y, r, part) {
      const c = this.c, k = r / 9.35, ring = (radius, color) => { c.beginPath(); c.arc(x, y, radius * k, 0, TAU); c.fillStyle = color; c.fill(); };
      c.beginPath(); c.arc(x, y + 1.1 * k, 9.35 * k, 0, TAU); c.fillStyle = 'rgba(19,45,65,.44)'; c.fill();
      ring(9.1, 'rgb(255,251,232)'); ring(8.05, 'rgb(16,54,71)');
      c.beginPath(); c.moveTo(x, y); c.arc(x, y, 6.35 * k, -Math.PI / 2, -Math.PI / 2 + TAU * Math.max(0, Math.min(1, part))); c.closePath(); c.fillStyle = 'rgb(255,194,61)'; c.fill();
      ring(1.35, 'rgb(252,251,237)');
    }
    pill(x, y, text, size, back, ink, icon) {
      const c = this.c; c.font = `800 ${size}px "Avenir Next","Nunito",system-ui,sans-serif`;
      const w = c.measureText(text).width + size * (icon ? 2.5 : 1.3), h = size * 1.75;
      c.fillStyle = 'rgba(19,45,65,.3)'; this.round(x - w / 2, y - h / 2 + 2.5, w, h, h / 2); c.fill();
      c.fillStyle = back; this.round(x - w / 2, y - h / 2, w, h, h / 2); c.fill();
      if (icon) this.coin(x - w / 2 + size * 1.05, y, size * .58);
      c.fillStyle = ink; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText(text, x + (icon ? size * .6 : 0), y + size * .05);
      return [w, h];
    }
    round(x, y, w, h, r) { const c = this.c; c.beginPath(); c.moveTo(x + r, y); c.arcTo(x + w, y, x + w, y + h, r); c.arcTo(x + w, y + h, x, y + h, r); c.arcTo(x, y + h, x, y, r); c.arcTo(x, y, x + w, y, r); c.closePath(); }
    coin(x, y, r) { const c = this.c; for (const [q, f] of [[1, '#e79a12'], [.9, '#ffc233'], [.58, '#ffe08a']]) { c.beginPath(); c.arc(x, y, r * q, 0, TAU); c.fillStyle = f; c.fill(); } }
    face(x, y, r, sad) {
      const c = this.c; c.beginPath(); c.arc(x, y, r, 0, TAU); c.fillStyle = sad ? '#ff6b57' : '#3fcf8e'; c.fill(); c.lineWidth = r * .16; c.strokeStyle = '#fff'; c.stroke();
      c.fillStyle = '#17354a'; for (const s of [-1, 1]) { c.beginPath(); c.arc(x + s * r * .34, y - r * .16, r * .13, 0, TAU); c.fill(); }
      c.beginPath(); c.strokeStyle = '#17354a'; c.lineWidth = r * .15; sad ? c.arc(x, y + r * .62, r * .36, Math.PI * 1.15, Math.PI * 1.85) : c.arc(x, y + r * .08, r * .42, .25, Math.PI - .25); c.stroke();
    }

    // Rien de ce qui flotte ne passe sous un bouton, sous la barre du haut ni sur un autre repère.
    free(x, y, w, h) {
      const a = x - w / 2 - 2, b = y - h / 2 - 2, c = x + w / 2 + 2, d = y + h / 2 + 2;
      return a > 0 && b > 0 && c < this.w && d < this.h && !this.busy.some(r => a < r[2] && c > r[0] && b < r[3] && d > r[1]);
    }
    take(x, y, w, h) { this.busy.push([x - w / 2, y - h / 2, x + w / 2, y + h / 2]); }
    // La place libre la plus proche, à « reach » points au plus, ou rien.
    near(x, y, w, h, reach = 60) {
      if (!this.around) { this.around = []; for (let i = -20; i <= 20; i++) for (let j = -20; j <= 20; j++) this.around.push([i * 6, j * 6]); this.around.sort((a, b) => Math.hypot(...a) - Math.hypot(...b) || a[1] - b[1] || a[0] - b[0]); }
      for (const [i, j] of this.around) if (Math.hypot(i, j) > reach) break; else if (this.free(x + i, y + j, w, h)) { this.take(x + i, y + j, w, h); return [x + i, y + j]; }
      return null;
    }
    wide(text, size, icon) { this.c.font = `800 ${size}px "Avenir Next","Nunito",system-ui,sans-serif`; return this.c.measureText(text).width + size * (icon ? 2.5 : 1.3); }

    draw(g, t, dt, time, camera, world, o) {
      const c = this.c, k = camera.scale, site = g.site, Hz = U.FactorySession.Hz;
      c.setTransform(this.ratio, 0, 0, this.ratio, 0, 0); c.clearRect(0, 0, this.w, this.h);
      this.busy = o.busy.slice();
      const seen = p => p[0] > -40 && p[1] > -40 && p[0] < this.w + 40 && p[1] < this.h + 40;
      // Premier geste : montrer où toucher. Placé d'abord, il garde sa place.
      if (o.hint) {
        const [x, y, z] = world.crest(g, 0), p = camera.project(x, y - .5, z), b = o.reduced ? 0 : Math.abs(Math.sin(time * 3)) * 9;
        if (this.free(p[0], p[1] - 28, 34, 58)) {
          this.take(p[0], p[1] - 28, 34, 58);
          c.fillStyle = '#ffbe2e'; c.strokeStyle = '#fff'; c.lineWidth = 3; c.lineJoin = 'round'; c.beginPath(); c.moveTo(p[0], p[1] - 4 - b); c.lineTo(p[0] - 14, p[1] - 24 - b); c.lineTo(p[0] - 6, p[1] - 24 - b); c.lineTo(p[0] - 6, p[1] - 42 - b); c.lineTo(p[0] + 6, p[1] - 42 - b); c.lineTo(p[0] + 6, p[1] - 24 - b); c.lineTo(p[0] + 14, p[1] - 24 - b); c.closePath(); c.stroke(); c.fill();
        }
      }
      // Chantiers : le cadran et, dessous, le temps qui reste ou ce qu'on attend encore.
      const works = (x, y, z, over, part, left, word) => {
        const p = camera.project(x, y, z); if (!seen(p)) return;
        const r = Math.max(13, Math.min(20, k * .8)), size = Math.max(10, r * .72), text = left > 0 ? U.duration(left) : word, w = Math.max(2 * r, this.wide(text, size)), h = r * 2.75 + size * .9, q = this.near(p[0], over ? p[1] - h / 2 - 3 : p[1] - r + h / 2, w, h);
        if (q) { this.dial(q[0], q[1] - h / 2 + r, r, part); this.pill(q[0], q[1] - h / 2 + r * 2.75, text, size, '#fff9ec', '#17354a'); }
      };
      site.facilities.forEach((f, i) => { if (g.building(i)) works(...world.crest(g, i), g.level(i) > 0 && f.role !== 'batch', g.buildProgress(i), (g.state.facilities[i].finishAt - g.tick) / Hz, g.waitingFor(i)); });
      if (g.state.parkingAt) works(3 + Math.min(20, g.stallCount) * 1.95, 5.6, -12, false, g.parkingProgress, (g.state.parkingAt - g.tick) / Hz, '');

      // Cadrans : au-dessus des guichets, à côté des postes (au-dessus, ils mordaient sur l'enseigne), seulement quand on est assez près pour qu'ils servent.
      if (k > 8.6) {
        const r = Math.max(6, Math.min(11, k * .42)), at = (x, y, z, part, up) => { const p = camera.project(x, y, z), top = p[1] - up; if (this.free(p[0], top, 2 * r, 2 * r)) { this.take(p[0], top, 2 * r, 2 * r); this.dial(p[0], top, r, part); } };
        site.facilities.forEach((f, i) => {
          const st = g.state.facilities[i]; if (!st.level) return;
          if (f.role === 'batch') { if (st.runUntil) { const p = camera.project(-62, 4.4, 15); if (this.free(p[0], p[1], r * 3.4, r * 3.4)) this.dial(p[0], p[1], r * 1.7, (g.tick + t - st.runFrom) / (st.runUntil - st.runFrom)); } return; }
          for (let q = 0; q < g.slots(i); q++) {
            const v = g.taken[i][q]; if (!v || (v.phase !== 'work' && v.phase !== 'desk') || g.tick >= v.until) continue;
            const part = (g.tick + t - v.since) / Math.max(1, v.until - v.since);
            if (f.role === 'showroom') { const [x] = g.layout.desk(q); at(x - .1, 1.5, -13.75, part, r + 1); } else at(f.x - f.dir * 3.05, .9, f.z + q * site.bay + .9, part, 0);
          }
        });
      }
      if (k > 8.6) for (const v of g.state.clients) if (v.phase === 'home' || v.phase === 'wait') { const q = g.placeClient(v, t); if (!q) continue; const p = camera.project(q.x, 1.5, q.z), r = Math.max(5, Math.min(9, k * .3)); if (this.free(p[0], p[1] - r, 2 * r, 2 * r)) this.face(p[0], p[1] - r, r, v.sad); }

      const size = Math.max(11, Math.min(17, k * .62));
      this.floats = this.floats.filter(f => {
        f.age += dt * (o.reduced ? 1.6 : 1); if (f.age > 1.5) return false;
        const p = camera.project(f.x, 2 + (o.reduced ? 0 : f.age * 1.7), f.z); if (!seen(p)) return true;
        c.globalAlpha = Math.min(1, (1.5 - f.age) * 2.5, f.age * 9); c.font = `900 ${size}px "Avenir Next","Nunito",system-ui,sans-serif`; c.textAlign = 'center'; c.textBaseline = 'middle';
        c.lineWidth = size * .3; c.lineJoin = 'round'; c.strokeStyle = '#17354a'; c.strokeText(f.text, p[0], p[1]); c.fillStyle = '#ffd34d'; c.fillText(f.text, p[0], p[1]); c.globalAlpha = 1;
        return true;
      });
      if (world.offer) {
        const prime = world.offer.kind === 'prime', text = prime ? '+' + U.money(g.state.wallet.offerCash) : '50 clients', p = camera.project(world.offer.x, 4.4, world.offer.z), q = seen(p) && this.near(p[0], p[1], this.wide(text, 14, prime), 31);
        if (q) this.pill(q[0], q[1] + (o.reduced ? 0 : Math.sin(time * 3) * 3), text, 14, prime ? '#ffd34d' : '#fff9ec', prime ? '#5b3a00' : '#17354a', prime);
      }
    }
  };
})(Usine);
