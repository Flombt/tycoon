// Pièces qui volent vers le portefeuille, montants, confettis : un simple canevas 2D par-dessus la scène.
(function (T) {
  'use strict';
  T.Fx = class {
    constructor(canvas) { this.c = canvas; this.x = canvas.getContext('2d'); this.coins = []; this.texts = []; this.paper = []; this.rings = []; this.busy = []; }
    resize(w, h, dpr) { this.c.width = w * dpr; this.c.height = h * dpr; this.dpr = dpr; this.w = w; this.h = h; }
    fly(from, to, n, done, gem) {
      if (!T.prefs.particles) { done && done(0); return; }
      for (let i = 0; i < n && this.coins.length < 90; i++) { const a = Math.random() * 6.28, r = 20 + Math.random() * 46; this.coins.push({ x: from[0], y: from[1], mx: from[0] + Math.cos(a) * r * 1.6, my: from[1] + Math.sin(a) * r - 40, to, t: -i * 0.035, d: 0.62 + Math.random() * 0.2, i, done, gem }); }
    }
    text(p, value, size = 18, color = '#fff6d8') { if (this.texts.length > 26) this.texts.shift(); this.texts.push({ x: p[0] + (Math.random() - 0.5) * 14, y: p[1], value, size, color, t: 0 }); }
    // Le montant d'une vente ordinaire s'efface le temps de passer sur une étiquette ou un compteur : il ne recouvre jamais leur texte
    covers(t, y) { const a = t.value.length * t.size * 0.42 + 2, b = t.size * 0.8; return t.size < 20 && this.busy.some(r => t.x + a > r[0] && t.x - a < r[2] && y + b > r[1] && y - b < r[3]); }
    ring(p, color) { this.rings.push({ x: p[0], y: p[1], color, t: 0 }); }
    confetti(n = 110, colors = ['#ffd23c', '#ff5f7e', '#3fd0c0', '#5b8cff', '#fff4dd']) {
      if (!T.prefs.particles) return;
      for (let i = 0; i < n; i++) this.paper.push({ x: this.w * (0.5 + (Math.random() - 0.5) * 0.3), y: this.h * 0.42, vx: (Math.random() - 0.5) * 900, vy: -260 - Math.random() * 620, c: colors[i % colors.length], a: Math.random() * 6, w: (Math.random() - 0.5) * 16, s: 6 + Math.random() * 7, t: 0 });
    }
    draw(dt, veil) {                                // veil : une fenêtre est ouverte, seuls les confettis passent devant
      const x = this.x; x.setTransform(this.dpr, 0, 0, this.dpr, 0, 0); x.clearRect(0, 0, this.w, this.h);
      const keep = (list, f) => { let n = 0; for (const o of list) if (f(o)) list[n++] = o; list.length = n; };
      keep(this.rings, r => { r.t += dt * 2.2; if (r.t > 1) return false; x.globalAlpha = 1 - r.t; x.strokeStyle = r.color; x.lineWidth = 7 * (1 - r.t); x.beginPath(); x.arc(r.x, r.y, 14 + 90 * (1 - (1 - r.t) ** 3), 0, 6.3); x.stroke(); return true; });
      x.globalAlpha = 1;
      keep(this.coins, c => {
        c.t += dt; if (c.t < 0) return true;
        const k = c.t / c.d; if (k >= 1) { c.done && c.done(c.i); return false; }
        if (veil) return true;
        const e = k * k * (3 - 2 * k), px = (1 - e) ** 2 * c.x + 2 * (1 - e) * e * c.mx * 1.02 + e * e * c.to[0], py = (1 - e) ** 2 * c.y + 2 * (1 - e) * e * c.my + e * e * c.to[1], s = 9 * (k < 0.15 ? k / 0.15 : 1), q = Math.abs(Math.cos(c.t * 13 + c.i));
        if (c.gem) { x.fillStyle = '#22c3d6'; x.strokeStyle = '#0d5b78'; x.lineWidth = 1.5; x.beginPath(); x.moveTo(px, py + s); x.lineTo(px - s, py - s * 0.2); x.lineTo(px - s * 0.5, py - s * 0.8); x.lineTo(px + s * 0.5, py - s * 0.8); x.lineTo(px + s, py - s * 0.2); x.closePath(); x.fill(); x.stroke(); }
        else { x.fillStyle = '#c67d0d'; x.beginPath(); x.ellipse(px, py + 1.5, s * (0.35 + 0.65 * q), s, 0, 0, 6.3); x.fill(); x.fillStyle = '#ffce3a'; x.beginPath(); x.ellipse(px, py, s * (0.35 + 0.65 * q) * 0.92, s * 0.92, 0, 0, 6.3); x.fill(); x.fillStyle = '#fff0a8'; x.beginPath(); x.ellipse(px - s * 0.2 * q, py - s * 0.25, s * 0.28 * q, s * 0.3, 0, 0, 6.3); x.fill(); }
        return true;
      });
      x.textAlign = 'center'; x.textBaseline = 'middle'; x.lineJoin = 'round';
      keep(this.texts, t => { t.t += dt; if (t.t > 0.95) return false; if (veil) return true; const k = t.t / 0.95, s = t.size * (k < 0.12 ? 0.5 + k / 0.12 * 0.65 : 1.15 - Math.min(0.15, (k - 0.12) * 1.2)); x.globalAlpha = k > 0.65 ? (1 - k) / 0.35 : 1; x.font = '800 ' + s + 'px ' + T.FONT; const y = t.y - 58 * (1 - (1 - k) ** 2); if (this.covers(t, y)) return true; x.lineWidth = s * 0.24; x.strokeStyle = 'rgba(28,38,44,.85)'; x.strokeText(t.value, t.x, y); x.fillStyle = t.color; x.fillText(t.value, t.x, y); return true; });
      x.globalAlpha = 1;
      keep(this.paper, p => { p.t += dt; if (p.t > 3 || p.y > this.h + 20) return false; p.vy += 900 * dt; p.vx *= 1 - 1.6 * dt; p.vy *= 1 - 1.2 * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.a += p.w * dt; x.save(); x.translate(p.x, p.y); x.rotate(p.a); x.scale(1, Math.cos(p.t * 9 + p.w)); x.fillStyle = p.c; x.beginPath(); x.roundRect(-p.s / 2, -p.s / 2, p.s, p.s, 2.5); x.fill(); x.restore(); return true; });
    }
  };
})(globalThis.T = globalThis.T || {});
