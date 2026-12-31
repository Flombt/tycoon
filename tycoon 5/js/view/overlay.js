// Cadrans, gains et main d'aide : un calque transparent qui ne prend jamais le clic.
(function (g) {
  const O = g.O;
  O.Overlay = class {
    constructor(canvas) { this.c = canvas; this.x = canvas.getContext('2d'); this.floats = []; }
    size(w, h, ratio) { this.w = w; this.h = h; this.ratio = ratio; this.c.width = Math.round(w * ratio); this.c.height = Math.round(h * ratio); }
    // un gain part d'un point du décor
    float(at, text, kind = 'coin') { if (this.floats.length > 14) this.floats.shift(); this.floats.push({ at, text, kind, t: 0 }); }
    coin(x, y, r) { const c = this.x; c.fillStyle = '#C97A06'; c.beginPath(); c.arc(x, y + r * .12, r, 0, 7); c.fill(); c.fillStyle = '#FFC93C'; c.beginPath(); c.arc(x, y, r, 0, 7); c.fill(); c.strokeStyle = '#FFE89A'; c.lineWidth = r * .16; c.beginPath(); c.arc(x, y, r * .68, 0, 7); c.stroke(); }
    draw(cam, dials, hint, dt, big, calm, blocks = []) {
      const c = this.x, k = cam.scale, p = {}; c.setTransform(this.ratio, 0, 0, this.ratio, 0, 0); c.clearRect(0, 0, this.w, this.h);
      if (k > 12.5) for (const d of dials) {
        cam.project(d.x, d.y, d.z, p); if (p.x < -20 || p.y < -20 || p.x > this.w + 20 || p.y > this.h + 20) continue; const r = Math.max(9.5, Math.min(17, k * .46));
        if (blocks.some(b => p.x > b.left - r && p.x < b.right + r && p.y > b.top - r && p.y < b.bottom + r)) continue;     // jamais à moitié sous un bouton
        c.save(); c.shadowColor = 'rgba(8,14,34,.45)'; c.shadowBlur = 5; c.shadowOffsetY = 2; c.fillStyle = '#FFF8E9'; c.beginPath(); c.arc(p.x, p.y, r, 0, 7); c.fill(); c.restore();
        c.fillStyle = '#1B2A52'; c.beginPath(); c.arc(p.x, p.y, r * .8, 0, 7); c.fill();
        if (d.f > 0) { c.fillStyle = d.gold ? '#FF9A3D' : '#FFC93C'; c.beginPath(); c.moveTo(p.x, p.y); c.arc(p.x, p.y, r * .8, -Math.PI / 2, -Math.PI / 2 + d.f * Math.PI * 2); c.fill(); }
        c.fillStyle = '#FFF8E9'; c.beginPath(); c.arc(p.x, p.y, r * .2, 0, 7); c.fill();
      }
      let n = 0; c.textBaseline = 'middle'; const size = big ? 20 : 16.5;
      for (const f of this.floats) {
        f.t += dt / 1.35; if (f.t >= 1) continue; this.floats[n++] = f; cam.project(...f.at, p); const up = calm ? 14 : 52 * (1 - (1 - f.t) ** 2), a = Math.min(1, (1 - f.t) * 3), s = f.t < .12 && !calm ? .6 + f.t * 3.4 : 1;
        c.save(); c.globalAlpha = a; c.translate(p.x, p.y - up); c.scale(s, s); c.font = `800 ${size}px ui-rounded,"SF Pro Rounded","Arial Rounded MT Bold",Nunito,system-ui,sans-serif`; const w = c.measureText(f.text).width, x = -w / 2 + (f.kind === 'coin' ? size * .5 : 0);
        if (f.kind === 'coin') this.coin(x - size * .62, 0, size * .43); c.lineJoin = 'round'; c.lineWidth = 4; c.strokeStyle = 'rgba(15,24,54,.88)'; c.strokeText(f.text, x, 1); c.fillStyle = f.kind === 'coin' ? '#FFE27A' : '#fff'; c.fillText(f.text, x, 1); c.restore();
      }
      this.floats.length = n;
      if (hint) { // main d'aide : seulement pendant les premiers gestes
        const t = performance.now() / 1000, b = calm ? 0 : Math.abs(Math.sin(t * 3)) * 9, x = hint.x, y = hint.y; c.save(); c.strokeStyle = 'rgba(255,255,255,.9)'; c.lineWidth = 3; c.beginPath(); c.arc(x, y, 17 + b * .5, 0, 7); c.stroke();
        c.translate(x + 7 + b * .5, y + 9 + b); c.rotate(-.38); c.shadowColor = 'rgba(8,14,34,.5)'; c.shadowBlur = 7; c.fillStyle = '#fff'; c.strokeStyle = '#1B2A52'; c.lineWidth = 2.4; c.lineJoin = 'round'; c.beginPath(); c.moveTo(-5, 22); c.lineTo(-5, 2); c.arc(0, 2, 5, Math.PI, 0); c.lineTo(5, 14); c.lineTo(14, 16); c.quadraticCurveTo(19, 18, 18, 24); c.lineTo(15, 37); c.lineTo(-3, 37); c.lineTo(-13, 25); c.quadraticCurveTo(-12, 19, -5, 23); c.closePath(); c.fill(); c.shadowBlur = 0; c.stroke(); c.restore();
      }
    }
  };
})(globalThis);
