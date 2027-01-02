// Ce qui flotte au-dessus de la ville : cadrans de service, hésitations, repère d'amélioration possible.
(function (T) {
  'use strict';
  const S = T.SITE, X = T.Session;
  T.Calque = class {
    constructor(canvas) { this.c = canvas; this.g = canvas.getContext('2d'); this.zones = []; this.tenus = new Map(); this.ecarts = {}; this.perdus = 0; }
    // Cadran doré : 20 unités, anneau ivoire, fond bleu nuit, rempli depuis midi (Park/View/ServiceDial.cs).
    cadran(x, y, r, part, motif) {
      const g = this.g, P = Math.PI * 2; part = Math.max(0, Math.min(1, part));
      g.beginPath(); g.arc(x, y + r * .1, r * 1.08, 0, P); g.fillStyle = 'rgba(8,24,40,.35)'; g.fill();
      g.beginPath(); g.arc(x, y, r, 0, P); g.fillStyle = '#fff6df'; g.fill(); g.beginPath(); g.arc(x, y, r * .82, 0, P); g.fillStyle = '#17304d'; g.fill();
      g.beginPath(); g.moveTo(x, y); g.arc(x, y, r * .82, -P / 4, -P / 4 + P * part); g.closePath(); g.fillStyle = '#ffc93f'; g.fill();
      g.strokeStyle = 'rgba(23,48,77,.55)'; g.lineWidth = Math.max(.6, r * .045); g.beginPath(); for (let i = 0; i < 20; i++) { const a = i / 20 * P; g.moveTo(x + Math.cos(a) * r * .62, y + Math.sin(a) * r * .62); g.lineTo(x + Math.cos(a) * r * .82, y + Math.sin(a) * r * .82); } g.stroke();
      g.beginPath(); g.arc(x, y, r * .5, 0, P); g.fillStyle = '#fff6df'; g.fill(); if (motif) this.motif(motif, x, y, r * .36);
    }
    motif(m, x, y, r) {
      const g = this.g; g.save(); g.translate(x, y); g.scale(r, r); g.lineCap = g.lineJoin = 'round'; g.strokeStyle = g.fillStyle = '#17304d'; g.lineWidth = .3; g.beginPath();
      if (m === 'visite') { g.moveTo(-.9, 0); g.lineTo(0, -.8); g.lineTo(.9, 0); g.moveTo(-.6, -.1); g.lineTo(-.6, .8); g.lineTo(.6, .8); g.lineTo(.6, -.1); g.stroke(); }
      else if (m === 'signe') { g.moveTo(-.8, .8); g.lineTo(-.5, .1); g.lineTo(.5, -.9); g.lineTo(.8, -.6); g.lineTo(-.2, .5); g.closePath(); g.fill(); }
      else if (m === 'chantier') { g.lineWidth = .42; g.moveTo(-.7, .8); g.lineTo(.3, -.3); g.stroke(); g.beginPath(); g.moveTo(-.3, -.7); g.lineTo(.8, .1); g.lineWidth = .6; g.stroke(); }
      else { g.lineWidth = .3; g.moveTo(-.7, -.4); g.lineTo(.7, -.4); g.moveTo(-.7, .1); g.lineTo(.7, .1); g.moveTo(-.7, .6); g.lineTo(.2, .6); g.stroke(); }
      g.restore();
    }
    rond(x, y, w, h, r) { const g = this.g; g.beginPath(); g.moveTo(x + r, y); g.arcTo(x + w, y, x + w, y + h, r); g.arcTo(x + w, y + h, x, y + h, r); g.arcTo(x, y + h, x, y, r); g.arcTo(x, y, x + w, y, r); g.closePath(); }
    // Le plus petit écart à l'écran entre deux points d'une liste, en mètres : deux cadrans voisins ne se touchent jamais.
    ecart(cle, cam, points) { let d = this.ecarts[cle]; if (d === undefined) { d = 1e9; const q = points.map(p => cam.ecran(...p)); q.forEach((a, i) => { for (let j = 0; j < i; j++) d = Math.min(d, Math.hypot(a[0] - q[j][0], a[1] - q[j][1]) / cam.zoom); }); this.ecarts[cle] = d; } return d; }
    dessiner(s, cam, part, o) {
      const g = this.g, d = o.densite, e = s.e, t = e.tic + part; g.setTransform(d, 0, 0, d, 0, 0); g.clearRect(0, 0, cam.w, cam.h); this.zones = []; cam.places = []; this.perdus = 0;
      if (o.cache) return;
      const r = Math.max(10, Math.min(17, cam.zoom * .95)), vu = (x, y) => x > -50 && x < cam.w + 50 && y > -60 && y < cam.h + 60, boites = cam.boites;
      const poser = (x, y, z, f) => { const p = cam.ecran(x, y, z); if (vu(p[0], p[1])) f(p[0], p[1]); };
      // Un cadran se pousse de lui-même hors des boutons et des autres cadrans ; trop loin de son sujet, il ne dirait plus rien : on ne le montre pas.
      const cadran = (x, y, z, k, p, motif) => poser(x, y, z, (a, b) => { const m = k > 3 && cam.placer(a, b, k * 1.1, k * 2.4); if (m) this.cadran(m[0], m[1], k, p, k > 7 ? motif : null); else this.perdus++; });
      if (o.guide) poser(o.guide.x, o.guide.y, o.guide.z, (x, y) => { cam.boites = boites.concat([[x - 19, y - 52, x + 19, y + 4]]); });
      // Hésitation : l'aiguille balaie l'arc, la zone verte emporte la vente. Elle se touche : elle passe la première et ne change pas de place.
      const doutes = [];
      for (const c of e.clients) if (c.ph === 'doute') { const p = S.lieux[c.lieu].unites[c.unite].porte; poser(p[0] + .2, 3.4, p[1] + .6, (x, y) => {
        x = Math.max(50, Math.min(cam.w - 50, x)); y = Math.max(118, Math.min(cam.h - Math.max(cam.vhaut, 80) - 50, y - 34)); const v = this.tenus.get(c.id); let m = v && cam.libre(x + v[0], y + v[1], 46) ? [x + v[0], y + v[1], 46] : null;
        if (m) cam.places.push(m); else m = cam.placer(x, y, 46, 240); if (!m) cam.places.push(m = [x, y, 46]); this.tenus.set(c.id, [m[0] - x, m[1] - y]); doutes.push([c, m[0], m[1]]); }); }
      if (this.tenus.size > doutes.length + 20) for (const id of this.tenus.keys()) if (!doutes.some(q => q[0].id === id)) this.tenus.delete(id);
      for (let i = 0; i < e.lieux.length; i++) if (e.lieux[i].fin) { const c = S.lieux[i].cadre, h = i === 0 ? 6 : Math.min(7, c[4]); cadran((c[0] + c[3]) / 2, h, (c[2] + c[5]) / 2, r * 1.35, s.avancee(i, part), 'chantier'); }
      if (e.parkingFin) cadran(0, 3, 27, r * 1.35, s.avancee(-1, part), 'chantier');
      const bs = this.ecart('bureaux', cam, [0, 1, 2, 3].map(i => [X.BUREAU(i).x, 3, 3])) * cam.zoom / 2.24;
      for (const c of e.clients) {
        const p = (t - c.depuis) / (c.jusqua - c.depuis);
        if (c.ph === 'visite') { const U = S.lieux[c.lieu].unites; cadran(...U[c.unite].cadran, Math.min(r, this.ecart(c.lieu, cam, U.map(u => u.cadran)) * cam.zoom / 2.24), p, 'visite'); }
        else if (c.ph === 'bureau') {                       // entre la tête de l'employé et l'enseigne : il ne cache ni l'un ni l'autre
          const tete = cam.ecran(c.x, 2.2, 2.1)[1], k = Math.min(r * .8, bs, (tete - cam.ecran(c.x, 3.36, 1.22)[1]) / 2 - 1.5);
          poser(c.x, 3, 3, a => { const m = k > 3 && cam.placer(a, tete - k * 1.1 - 1, k * 1.1, k * 2.4); if (m) this.cadran(m[0], m[1], k, p, k > 7 ? 'dossier' : null); else this.perdus++; });
        }
        else if (c.ph === 'signe') { const k = e.signatures.indexOf(c.id), m = e.signatures.length; cadran(11 + (k - (m - 1) / 2) * 2.3, (e.lieux[1].niveau > 2 ? 9.6 : 6.6), 1, Math.min(r * .85, 2.2 * cam.zoom / 2.24), p, 'signe'); }
      }
      // Une amélioration est possible : une pastille verte, sans texte.
      if (!o.discret) for (const m of o.reperes || []) poser(m.x, m.y, m.z, (x, y) => { const q = cam.placer(x, y, 15, 34); if (!q) return; x = q[0]; y = q[1] + (o.reduit ? 0 : Math.sin(o.t * 3 + m.x) * 2.5); g.beginPath(); g.arc(x, y + 1.5, 12, 0, 6.3); g.fillStyle = 'rgba(8,40,30,.35)'; g.fill(); g.beginPath(); g.arc(x, y, 12, 0, 6.3); g.fillStyle = '#fff'; g.fill(); g.beginPath(); g.arc(x, y, 9.8, 0, 6.3); g.fillStyle = '#1f9d63'; g.fill(); g.beginPath(); g.moveTo(x, y - 5); g.lineTo(x + 5, y + .7); g.lineTo(x + 1.900, y + .7); g.lineTo(x + 1.900, y + 5); g.lineTo(x - 1.900, y + 5); g.lineTo(x - 1.900, y + .7); g.lineTo(x - 5, y + .7); g.closePath(); g.fillStyle = '#fff'; g.fill(); });
      for (const [c, x, y] of doutes) this.hesitation(s, c, x, y, part, o);
      if (o.guide) poser(o.guide.x, o.guide.y, o.guide.z, (x, y) => { const b = o.reduit ? 0 : Math.abs(Math.sin(o.t * 3.2)) * 9; g.save(); g.translate(x, y - 14 - b); g.beginPath(); g.moveTo(0, 14); g.lineTo(-15, -6); g.lineTo(-6, -6); g.lineTo(-6, -24); g.lineTo(6, -24); g.lineTo(6, -6); g.lineTo(15, -6); g.closePath(); g.lineJoin = 'round'; g.lineWidth = 6; g.strokeStyle = '#fff'; g.stroke(); g.fillStyle = '#e0533a'; g.fill(); g.restore(); });
      cam.boites = boites;
    }
    hesitation(s, c, x, y, part, o) {
      const g = this.g, R = 33, a0 = Math.PI * .86, a1 = Math.PI * 2.14, l = a1 - a0; this.zones.push({ id: c.id, x, y, r: 46 });
      g.save(); g.beginPath(); g.moveTo(x - 9, y + 26); g.lineTo(x, y + 46); g.lineTo(x + 9, y + 26); g.fillStyle = '#fff9ec'; g.fill(); g.beginPath(); g.arc(x, y + 2.5, R + 9, 0, 6.3); g.fillStyle = 'rgba(8,24,40,.28)'; g.fill(); g.beginPath(); g.arc(x, y, R + 8, 0, 6.3); g.fillStyle = '#fff9ec'; g.fill();
      g.lineWidth = 9; g.lineCap = 'round'; g.beginPath(); g.arc(x, y, R - 1, a0, a1); g.strokeStyle = '#f0b9a8'; g.stroke(); g.lineCap = 'butt'; g.beginPath(); g.arc(x, y, R - 1, a0 + l * c.zone, a0 + l * (c.zone + .25)); g.strokeStyle = '#1f9d63'; g.stroke();
      const a = a0 + l * s.aiguille(c, part); g.lineCap = 'round'; g.lineWidth = 5; g.strokeStyle = '#17354a'; g.beginPath(); g.moveTo(x + Math.cos(a) * 9, y + Math.sin(a) * 9); g.lineTo(x + Math.cos(a) * (R + 1), y + Math.sin(a) * (R + 1)); g.stroke(); g.beginPath(); g.arc(x, y, 8, 0, 6.3); g.fillStyle = '#17354a'; g.fill();
      g.fillStyle = '#17354a'; g.font = '800 11px ui-rounded,"Arial Rounded MT Bold",system-ui,sans-serif'; g.textAlign = 'center'; g.fillText('+25 %', x, y + 27); g.restore(); void o;
    }
    sous(px, py) { return this.zones.find(z => Math.hypot(z.x - px, z.y - py) < z.r); }
  };
})(globalThis.T);
