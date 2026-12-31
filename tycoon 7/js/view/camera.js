// Caméra orthographique inclinée à 46°, tournée de 11,5° : mêmes angles que Park/View/ParkCamera.cs.
(function (T) {
  'use strict';
  const { orthographique, croix } = T.mat, E = 46 * Math.PI / 180, Y = -11.5 * Math.PI / 180;
  const O = [Math.sin(Y) * Math.cos(E), Math.sin(E), Math.cos(Y) * Math.cos(E)], D = [Math.cos(Y), 0, -Math.sin(Y)], H = croix(O, D);
  const BORNES = [[-30, 30, -36, 34], [-32, 52, -42, 34], [-84, 54, -46, 34], [-86, 56, -84, 34]];
  // Ce qui est ouvert dans une ville neuve : l'agence, le notaire, les deux premières maisons et le parking.
  const DEPART = [[-7.3, 0, 5], [-7.3, 4.6, -7], [-5.2, 5.4, -39.2], [5.3, 5.4, -39.2], [-5.2, 9.2, -34.6], [5.3, 9.2, -34.6], [15, 0, 6], [14.6, 6.4, -7], [-9.6, 0, 36], [9.6, 0, 36]], BAS = 80;
  const HAUT = 64;                                       // place prise en haut par les compteurs
  T.Camera = class {
    constructor() { this.x = this.vx = 0; this.z = this.vz = 6; this.zoom = this.vzoom = 13; this.w = this.h = 1; this.haut = 0; this.vhaut = 0; this.elan = [0, 0]; this.quartiers = 1; this.oeil = O; this.accueil = { x: 0, z: 3.5 }; this.ouverture = 1; this.suit = null; this.sujet = null; this.boites = []; this.places = []; }
    taille(w, h) { const avant = this.base, chez = avant && !this.partie && !this.sujet && !this.suit; this.w = w; this.h = h; this.base = Math.max(9, Math.min(w / 30, h / 40)); const q = this.montrer(DEPART, 0, HAUT + 6, BAS, 0, this.base); this.accueil = { x: q[0], z: q[1] }; this.ouverture = q[2] / this.base; if (avant && avant !== this.base) { this.vzoom *= this.base / avant; this.zoom *= this.base / avant; } this.borner(); this.cadrer(); if (chez) { this.rentrer(); this.x = this.vx; this.z = this.vz; this.zoom = this.vzoom; } }
    borner() {
      const b = BORNES[this.quartiers - 1]; this.vx = Math.max(b[0], Math.min(b[1], this.vx)); this.vz = Math.max(b[2], Math.min(b[3], this.vz));
      this.vzoom = Math.max(this.base * .34, Math.min(this.base * 2.6, this.vzoom));
    }
    // Un déplacement en pixels devient un déplacement au sol.
    glisser(px, py) { this.sujet = null; const a = -px / this.zoom, b = -py / this.zoom / Math.sin(E); this.vx += D[0] * a + Math.sin(Y) * b; this.vz += D[2] * a + Math.cos(Y) * b; this.x = this.vx; this.z = this.vz; this.borner(); this.x = this.vx; this.z = this.vz; }
    zoomer(k, px, py) { this.sujet = null; const [ax, az] = this.sol(px, py); this.vzoom *= k; this.borner(); this.zoom = this.vzoom; const [bx, bz] = this.sol(px, py); this.vx += ax - bx; this.vz += az - bz; this.borner(); this.x = this.vx; this.z = this.vz; }
    aller(x, z, zoom) { this.sujet = null; this.vx = x; this.vz = z; if (zoom) this.vzoom = this.base * zoom; this.elan = [0, 0]; this.borner(); }
    rentrer() { this.suit = null; this.aller(this.accueil.x, this.accueil.z, this.ouverture); }
    // Montre un volume en entier entre les compteurs du haut et la fiche du bas, hauteur comprise.
    viser(cadre) { this.suit = null; this.elan = [0, 0]; this.sujet = cadre; this.cadrer(); }
    cadrer() {
      const k = this.sujet; if (!k) return; const P = [0, 1, 2, 3, 4, 5, 6, 7].map(i => [k[i & 1 ? 3 : 0], k[i & 2 ? 4 : 1], k[i & 4 ? 5 : 2]]), q = this.montrer(P, this.vhaut, HAUT, 36, 0, this.base * 1.25);
      this.vx = q[0]; this.vz = q[1]; this.vzoom = q[2];
    }
    // La vue qui montre des points dans la partie libre de l'écran : bande de `haut` pixels en haut, `bas` en bas, en plus de la fiche.
    montrer(P, fiche, haut, bas, mini, maxi) {
      let u0 = 1e9, u1 = -1e9, v0 = 1e9, v1 = -1e9;
      for (const p of P) { const u = p[0] * D[0] + p[2] * D[2], v = p[0] * H[0] + p[1] * H[1] + p[2] * H[2]; u0 = Math.min(u0, u); u1 = Math.max(u1, u); v0 = Math.min(v0, v); v1 = Math.max(v1, v); }
      const zoom = Math.max(mini, Math.min(maxi, (this.w - 24) / (u1 - u0), Math.max(60, this.h - fiche - haut - bas) / (v1 - v0))), u = (u0 + u1) / 2, v = (v0 + v1) / 2 + (haut - bas) / 2 / zoom, d = D[0] * H[2] - D[2] * H[0];
      return [(u * H[2] - D[2] * v) / d, (D[0] * v - u * H[0]) / d, zoom];
    }
    // Une place pour un cadran de rayon r près de (x, y) : ni coupé par le bord, ni sous l'interface, ni sur un autre cadran. Rien s'il faut s'éloigner de plus de `loin`.
    libre(x, y, r) { return x >= r + 2 && x <= this.w - r - 2 && y >= r + 2 && y <= this.h - r - 2 && !this.boites.some(b => x + r > b[0] && x - r < b[2] && y + r > b[1] && y - r < b[3]) && !this.places.some(p => Math.hypot(p[0] - x, p[1] - y) < p[2] + r); }
    placer(x, y, r, loin) {
      let m = null, d = loin; const voir = (a, b) => { const l = Math.hypot(a - x, b - y); if (l <= d && (!m || l < d) && this.libre(a, b, r)) { d = l; m = [a, b, r]; } };
      voir(x, y);
      if (!m) {
        const X = [x, r + 2, this.w - r - 2], Y = [y, r + 2, this.h - r - 2]; for (const b of this.boites) { X.push(b[0] - r - .5, b[2] + r + .5); Y.push(b[1] - r - .5, b[3] + r + .5); }
        for (const p of this.places) { const e = p[2] + r + .5; voir(p[0], p[1] - e); voir(p[0], p[1] + e); voir(p[0] - e, p[1]); voir(p[0] + e, p[1]); const t = Math.hypot(x - p[0], y - p[1]); if (t > .01) voir(p[0] + (x - p[0]) / t * e, p[1] + (y - p[1]) / t * e); }
        for (const a of X) voir(a, y); for (const b of Y) voir(x, b);
      }
      if (m) this.places.push(m); return m;
    }
    get partie() { return Math.hypot(this.vx - this.accueil.x, this.vz - this.accueil.z) > 5 || Math.abs(this.vzoom / this.base / this.ouverture - 1) > .3; }
    avancer(dt, doux) {
      if (this.suit) { this.sujet = null; const p = this.suit(); if (p) { this.vx = p[0]; this.vz = p[1]; this.borner(); } else this.suit = null; }
      if (this.elan[0] || this.elan[1]) { this.glisser(this.elan[0] * dt, this.elan[1] * dt); const k = Math.exp(-5 * dt); this.elan[0] *= k; this.elan[1] *= k; if (Math.hypot(...this.elan) < 12) this.elan = [0, 0]; }
      const k = doux ? 1 - Math.exp(-7 * dt) : 1; this.x += (this.vx - this.x) * k; this.z += (this.vz - this.z) * k; this.zoom += (this.vzoom - this.zoom) * k; this.haut += (this.vhaut - this.haut) * k;
    }
    // `haut` : pixels couverts par une fiche en bas. Le point visé reste au milieu de la partie visible.
    calculer() {
      const lx = this.w / 2 / this.zoom, ly = this.h / 2 / this.zoom, m = this.haut / 2 / this.zoom;
      this.c = [this.x - H[0] * m, -H[1] * m, this.z - H[2] * m];
      this.vp = orthographique(D, H, O, this.c, lx, ly, 260); this.rayon = Math.min(170, Math.hypot(lx, ly / Math.sin(E)) + 7 + m);
      this.lx = lx; this.ly = ly;
    }
    ecran(x, y, z) { const a = x - this.c[0], b = y - this.c[1], c = z - this.c[2]; return [this.w / 2 + (a * D[0] + c * D[2]) * this.zoom, this.h / 2 - (a * H[0] + b * H[1] + c * H[2]) * this.zoom]; }
    rayonDe(px, py) { const a = (px - this.w / 2) / this.zoom, b = (this.h / 2 - py) / this.zoom, c = this.c || [this.x, 0, this.z]; return [0, 1, 2].map(i => c[i] + D[i] * a + H[i] * b); }
    sol(px, py) { this.calculer(); const p = this.rayonDe(px, py), t = -p[1] / O[1]; return [p[0] + O[0] * t, p[2] + O[2] * t]; }
    visible(x, z, r) { const a = x - this.c[0], c = z - this.c[2], b = -this.c[1]; return Math.abs(a * D[0] + c * D[2]) < this.lx + r && Math.abs(a * H[0] + b * H[1] + c * H[2]) < this.ly + r; }
    // Le volume le plus proche de l'œil sous le doigt.
    toucher(px, py, volumes) {
      const p = this.rayonDe(px, py); let mieux = null, loin = -Infinity;
      for (const v of volumes) {
        const [x0, y0, z0, x1, y1, z1] = v.cadre, a = [x0, y0, z0], b = [x1, y1, z1]; let t0 = -1e9, t1 = 1e9;
        for (let i = 0; i < 3; i++) { if (Math.abs(O[i]) < 1e-6) continue; const u = (a[i] - p[i]) / O[i], w = (b[i] - p[i]) / O[i]; t0 = Math.max(t0, Math.min(u, w)); t1 = Math.min(t1, Math.max(u, w)); }
        if (t0 <= t1 && t1 > loin) { loin = t1; mieux = v; }
      }
      return mieux;
    }
  };
})(globalThis.T);
