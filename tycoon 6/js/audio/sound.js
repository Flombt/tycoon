// Port de audio.py : musique de marimba et effets entièrement calculés, aucun fichier son.
(function (TF) {
  'use strict';
  const SUITE = [0, 4, 5, 3, 0, 4, 3, 4], GAMME = [0, 2, 4, 5, 7, 9, 11], TEMPO = 60 / 104 / 2;
  const MOTIFS = [[0, 2, 4, 2, 5, 4, 2, null], [4, null, 2, 4, 7, null, 5, 4], [0, 2, 4, 7, 5, null, 4, 2], [2, null, 4, 5, 4, 2, 1, null]];
  const note = d => 261.63 * 2 ** ((GAMME[((d % 7) + 7) % 7] + 12 * Math.floor(d / 7)) / 12);
  class Son {
    constructor(prefs) { this.prefs = prefs; this.pas = 0; }
    // Les navigateurs n'autorisent le son qu'après un premier geste.
    eveiller() {
      if (!this.c) {
        const A = globalThis.AudioContext || globalThis.webkitAudioContext; if (!A) return;
        const c = this.c = new A(); this.sortie = c.createDynamicsCompressor(); this.sortie.connect(c.destination);
        this.m = c.createGain(); this.e = c.createGain(); this.m.connect(this.sortie); this.e.connect(this.sortie);
        const n = c.createBuffer(1, c.sampleRate, c.sampleRate), d = n.getChannelData(0); let s = 1; for (let i = 0; i < d.length; i++) { s = s * 16807 % 2147483647; d[i] = s / 1073741823 - 1; }
        this.bruit = n; this.suite = c.currentTime + 0.1; this.volumes(); this.horloge = setInterval(() => this.composer(), 180);
      }
      if (this.c.state === 'suspended' && !document.hidden) this.c.resume();
    }
    pause(oui) { if (this.c) { if (oui) this.c.suspend(); else { this.suite = Math.max(this.suite, this.c.currentTime + 0.1); this.c.resume(); } } }
    volumes() { if (!this.c) return; const t = this.c.currentTime; this.m.gain.setTargetAtTime(this.prefs.musique / 100 * 0.5, t, 0.05); this.e.gain.setTargetAtTime(this.prefs.effets / 100 * 0.8, t, 0.05); }
    lame(f, t, v, d, vers, type = 'sine') {
      const c = this.c, g = c.createGain(); g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(v, t + 0.004); g.gain.exponentialRampToValueAtTime(0.0004, t + d); g.connect(vers);
      for (const [k, a] of [[1, 1], [3.93, 0.16]]) { const o = c.createOscillator(), h = c.createGain(); o.type = type; o.frequency.value = f * k; h.gain.value = a; o.connect(h); h.connect(g); o.start(t); o.stop(t + d); }
    }
    souffle(t, d, f0, f1, v, q = 1) {
      const c = this.c, s = c.createBufferSource(), b = c.createBiquadFilter(), g = c.createGain(); s.buffer = this.bruit; s.loop = true; b.type = 'bandpass'; b.Q.value = q;
      b.frequency.setValueAtTime(f0, t); b.frequency.exponentialRampToValueAtTime(f1, t + d); g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(v, t + d * 0.18); g.gain.exponentialRampToValueAtTime(0.0005, t + d);
      s.connect(b); b.connect(g); g.connect(this.e); s.start(t); s.stop(t + d);
    }
    composer() {
      if (!this.prefs.musique || this.c.state !== 'running') { this.suite = Math.max(this.suite, this.c.currentTime + 0.1); return; }
      while (this.suite < this.c.currentTime + 0.5) {
        const p = this.pas++, t = this.suite, mesure = Math.floor(p / 8), k = p % 8, acc = SUITE[mesure % 8], phrase = Math.floor(mesure / 8) % 3, m = MOTIFS[(mesure + phrase) % 4][k];
        if (k === 0 || k === 4) this.lame(note(acc - 14 + (k ? 4 : 0)), t, 0.34, 0.5, this.m);
        if (k % 2) for (const q of [0, 2, 4]) this.lame(note(acc + q - 7), t, 0.055, 0.24, this.m);
        if (m !== null && !(phrase === 1 && mesure % 2)) this.lame(note(acc + m), t, 0.2, 0.42, this.m);
        if (phrase === 2 && k % 4 === 2) this.lame(note(acc + 9), t, 0.07, 0.35, this.m);
        this.suite += TEMPO * (k % 2 ? 0.94 : 1.06);
      }
    }
    jouer(quoi) {
      if (!this.c || this.c.state !== 'running' || !this.prefs.effets) return;
      const t = this.c.currentTime + 0.005, n = (d, q, v = 0.3, l = 0.3) => this.lame(note(d), t + q, v, l, this.e);
      if (quoi === 'clic') n(7, 0, 0.14, 0.09); else if (quoi === 'refus') { n(0, 0, 0.2, 0.14); n(-2, 0.09, 0.2, 0.2); } else if (quoi === 'achat') { n(4, 0); n(7, 0.07); n(11, 0.14, 0.26, 0.4); }
      else if (quoi === 'ouverture') { this.souffle(t, 1.5, 1500, 260, 0.42, 0.8); [0, 2, 4, 7, 9].forEach((d, k) => n(d + 4, 0.1 + k * 0.08, 0.24, 0.5)); } else if (quoi === 'objectif') [4, 6, 8, 11, 13].forEach((d, k) => n(d, k * 0.09, 0.25, 0.55));
      else if (quoi === 'chasse') { this.souffle(t, 0.9, 900, 1700, 0.22); this.souffle(t + 0.55, 1.1, 1500, 180, 0.3, 2.2); }
      else if (quoi === 'vente') { if (t - (this.vente || 0) < 0.16) return; this.vente = t; n(11 + (this.pas % 3), 0, 0.07, 0.16); }
    }
  }
  TF.Son = Son;
})(globalThis.TF = globalThis.TF || {});
