// Musique et bruitages fabriqués en direct : aucun fichier audio. Musique à 40 %, effets à 70 % par défaut.
(function (T) {
  'use strict';
  const N = n => 440 * Math.pow(2, (n - 69) / 12);
  const ACCORDS = [[48, 64, 67, 71], [45, 60, 64, 67], [41, 57, 60, 64], [43, 59, 62, 65], [48, 64, 67, 72], [40, 59, 64, 67], [41, 60, 65, 69], [43, 59, 62, 67]];
  const AIR = [76, 0, 79, 0, 81, 79, 0, 76, 74, 0, 76, 0, 72, 0, 0, 0, 72, 74, 76, 0, 79, 0, 84, 0, 83, 0, 79, 0, 76, 0, 74, 0, 81, 0, 79, 76, 0, 79, 0, 74, 0, 76, 0, 72, 0, 0, 69, 72, 74, 0, 74, 76, 77, 0, 76, 0, 74, 0, 71, 0, 67, 0, 0, 0];
  T.Son = class {
    constructor(reglages) { this.g = reglages; this.pret = false; this.pas = 0; this.dernier = {}; }
    // Un navigateur n'autorise le son qu'après un geste.
    demarrer() {
      if (this.pret) { if (this.c.state === 'suspended' && !document.hidden) this.c.resume(); return; }
      const A = window.AudioContext || window.webkitAudioContext; if (!A) return;
      try { this.c = new A(); } catch (e) { return; }
      const c = this.c, l = c.createDynamicsCompressor(); l.connect(c.destination);
      this.musique = c.createGain(); this.effets = c.createGain(); this.musique.connect(l); this.effets.connect(l);
      const d = c.createDelay(1), f = c.createGain(); d.delayTime.value = .33; f.gain.value = .22; this.musique.connect(d); d.connect(f); f.connect(l);
      this.pret = true; this.regler(); this.suite = c.currentTime + .15; this.horloge = setInterval(() => this.jouer(), 120);
    }
    regler() { if (!this.pret) return; const t = this.c.currentTime; this.musique.gain.setTargetAtTime(this.g.musique / 100 * .5, t, .1); this.effets.gain.setTargetAtTime(this.g.effets / 100 * .8, t, .03); }
    pause(oui) { if (!this.pret) return; if (oui) this.c.suspend(); else { this.c.resume(); this.suite = Math.max(this.suite, this.c.currentTime + .1); } }
    note(sortie, f, t, duree, vol, type, attaque) {
      const c = this.c, o = c.createOscillator(), g = c.createGain(); o.type = type || 'sine'; o.frequency.value = f; g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(vol, t + (attaque || .008)); g.gain.exponentialRampToValueAtTime(.0006, t + duree);
      o.connect(g); g.connect(sortie); o.start(t); o.stop(t + duree + .05); return o;
    }
    jouer() {
      const c = this.c; if (c.state !== 'running') return; if (this.suite < c.currentTime - .5) this.suite = c.currentTime + .05;
      while (this.suite < c.currentTime + .4) {
        if (this.g.musique > 0) {
          const k = this.pas % 128, m = ACCORDS[(k >> 3) % 8], t = this.suite + (k % 2 ? .025 : 0), air = AIR[k % 64], tour = Math.floor(this.pas / 128) % 3;
          if (k % 8 === 0) { this.note(this.musique, N(m[0]), t, 1.5, .3, 'triangle'); for (const n of m.slice(1)) this.note(this.musique, N(n), t, 2.3, .045, 'sine', .35); }
          if (k % 8 === 5) this.note(this.musique, N(m[0] + 7), t, .6, .16, 'triangle');
          if (k % 4 === 2) for (const n of m.slice(1)) this.note(this.musique, N(n + 12), t, .22, .035, 'triangle');
          if (air && tour !== 2 && !(tour === 1 && k % 4 === 1)) { this.note(this.musique, N(air), t, .75, .13, 'sine'); this.note(this.musique, N(air + 12), t, .22, .035, 'sine'); }
        }
        this.pas++; this.suite += .272;
      }
    }
    effet(nom) {
      if (!this.pret || this.g.effets <= 0 || this.c.state !== 'running') return;
      const t = this.c.currentTime, e = this.effets, n = (m, d, l, v, ty) => this.note(e, N(m), t + d, l, v, ty);
      if (this.dernier[nom] > t - .07) return; this.dernier[nom] = t;
      if (nom === 'achat') { n(72, 0, .16, .22, 'triangle'); n(76, .05, .16, .2, 'triangle'); n(84, .1, .3, .22, 'triangle'); }
      else if (nom === 'vente') { n(88, 0, .5, .11); n(93, .07, .6, .1); }
      else if (nom === 'touche') n(79, 0, .06, .14, 'triangle'); else if (nom === 'ouvre') { n(67, 0, .1, .13); n(74, .05, .14, .13); } else if (nom === 'ferme') { n(74, 0, .1, .1); n(67, .05, .12, .1); }
      else if (nom === 'refus') { n(55, 0, .12, .16, 'triangle'); n(52, .08, .16, .14, 'triangle'); } else if (nom === 'doute') { n(76, 0, .1, .16); n(83, .09, .18, .16); }
      else if (nom === 'reussi') [72, 76, 79, 84, 88].forEach((m, i) => n(m, i * .06, .35, .17, 'triangle')); else if (nom === 'rate') { n(64, 0, .2, .16, 'triangle'); n(60, .13, .3, .15, 'triangle'); }
      else if (nom === 'fete') [60, 64, 67, 72, 76, 79, 84].forEach((m, i) => n(m, i * .075, .55, .17, 'triangle')); else if (nom === 'joyau') [84, 91, 96].forEach((m, i) => n(m, i * .07, .45, .12));
    }
  };
})(globalThis.T);
