// Le son : port de IDLE_GAME_FACTORY/usine/audio.py. Tout est calculé ici, aucune ressource extérieure.
// Rien ne joue avant le premier geste ; la musique se compose par petits morceaux pour ne pas figer l'image.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const HZ = 22050, TAU = Math.PI * 2;
  const Theme = { tempo: 104, root: 60, scale: [0, 2, 4, 5, 7, 9, 10] };                          // mixolydien, marimba
  // volume, repos minimal entre deux lectures (s), voix simultanées
  const Voices = { clic: [.34, .06, 1], achat: [.46, .1, 2], refus: [.3, .25, 1], ouverture: [.55, .4, 1], objectif: [.5, .6, 1] };
  const freq = m => 440 * 2 ** ((m - 69) / 12);
  const degree = d => Theme.root + 12 * Math.floor(d / 7) + Theme.scale[((d % 7) + 7) % 7];

  function note(midi, seconds, force) {
    const n = Math.floor(seconds * HZ), y = new Float32Array(n), f = freq(midi) * TAU / HZ;
    for (let i = 0; i < n; i++) {
      const t = i / HZ;
      y[i] = (Math.sin(f * i) * Math.exp(-t * 4.6) + .32 * Math.sin(f * 3.93 * i) * Math.exp(-t * 13) + .1 * Math.sin(f * 9.2 * i) * Math.exp(-t * 30)) * force * Math.min(1, i / 64, (n - i) / 900);
    }
    return y;
  }
  const lay = (track, sound, at, gain) => { const o = Math.floor(at * HZ), n = track.length; for (let i = 0; i < sound.length; i++) track[(o + i) % n] += sound[i] * gain; };
  const level = (tracks, peak) => { let m = 1e-9; for (const t of tracks) for (const v of t) m = Math.max(m, Math.abs(v)); for (const t of tracks) for (let i = 0; i < t.length; i++) t[i] *= peak / m; };

  class Sound {
    constructor() { this.ctx = null; this.music = .4; this.effects = .7; this.last = {}; this.live = {}; this.bank = {}; }
    // À appeler depuis un geste de la personne.
    wake() {
      if (this.ctx) { if (this.ctx.state === 'suspended' && !this.asleep) this.ctx.resume(); return; }
      const A = window.AudioContext || window.webkitAudioContext; if (!A) return;
      try { this.ctx = new A(); } catch (e) { return; }
      this.musicGain = this.ctx.createGain(); this.fxGain = this.ctx.createGain();
      this.musicGain.connect(this.ctx.destination); this.fxGain.connect(this.ctx.destination);
      this.volumes(this.music, this.effects);
      this.compose();
    }
    volumes(music, effects) {
      this.music = music; this.effects = effects;
      if (this.ctx) { this.musicGain.gain.value = music * .5; this.fxGain.gain.value = effects * .9; }
    }
    sleep(on) { this.asleep = on; if (this.ctx) on ? this.ctx.suspend() : this.ctx.resume(); }

    buffer(tracks) { const b = this.ctx.createBuffer(tracks.length, tracks[0].length, HZ); tracks.forEach((t, k) => b.copyToChannel(t, k)); return b; }
    loop(tracks, gain) { const s = this.ctx.createBufferSource(), g = this.ctx.createGain(); s.buffer = this.buffer(tracks); s.loop = true; g.gain.value = gain; s.connect(g).connect(this.musicGain); s.start(); }

    compose() {
      const T = Theme.root, G = Theme.scale, run = (notes, gap, length, force) => { const y = new Float32Array(Math.ceil((gap * notes.length + length) * HZ) + 1); notes.forEach((m, i) => lay(y, note(m, length, force), i * gap, 1)); level([y], .9); return y; };
      this.bank = {
        clic: run([T + 12], .07, .12, .6), achat: run([T + 12, T + 12 + G[4]], .06, .35, .5), refus: run([T - 5, T - 8], .08, .22, .5),
        ouverture: run([T, T + G[2], T + G[4], T + 12, T + 12 + G[2]], .085, .7, .5), objectif: run([T + 12, T + 12 + G[2], T + 12 + G[4], T + 24], .1, .9, .5)
      };
      for (const k in this.bank) this.bank[k] = this.buffer([this.bank[k]]);

      const beat = 60 / Theme.tempo, bars = 16, n = Math.floor(bars * 4 * beat * HZ), left = new Float32Array(n), right = new Float32Array(n);
      const chords = [0, 3, 0, 4, 0, 3, 6, 4], tunes = [[0, null, 2, 4, null, 2, null, 4], [4, null, 2, null, 0, 2, null, null], [0, 2, null, 4, null, 5, 4, null], [2, null, null, 0, null, 2, null, null]];
      const bar = m => {
        const root = chords[m % 8], at = m * 4 * beat;
        for (const b of [0, 2]) { const y = note(degree(root) - 24 + (b && m % 2 ? 7 : 0), beat * 1.8, .55); lay(left, y, at + b * beat, 1); lay(right, y, at + b * beat, 1); }
        for (const [b, k] of [[1, 0], [1, 2], [1, 4], [3, 0], [3, 2], [3, 4]]) { const y = note(degree(root + k), beat * 1.4, .15); lay(left, y, at + b * beat + k * .008, .8); lay(right, y, at + b * beat + k * .008, .55); }
        if (m % 8 !== 7) tunes[(m + (m >> 3)) % 4].forEach((k, b) => { if (k === null) return; const y = note(degree(root + k) + 12, beat * 1.5, .26); lay(left, y, at + b * beat / 2, .55); lay(right, y, at + b * beat / 2, .85); });
        for (let b = 0; b < 8; b++) { const y = new Float32Array(1300); let p = 0; for (let i = 0; i < y.length; i++) { const w = Math.random() * 2 - 1; y[i] = (w - p) * Math.exp(-i / HZ * 60) * (b % 2 ? .035 : .02); p = w; } lay(left, y, at + b * beat / 2, 1); lay(right, y, at + b * beat / 2, 1); }
        if (m + 1 < bars) setTimeout(() => bar(m + 1), 12); else { level([left, right], .82); this.loop([left, right], .8); this.factory(); }
      };
      bar(0);
    }
    // Fond d'atelier : ventilation basse, coups de presse lointains, jets d'air. La boucle se referme sur elle-même.
    factory() {
      const secs = 12, n = secs * HZ, y = new Float32Array(n); let a = 0, b = 0;
      for (let i = 0; i < n; i++) { a += (Math.random() * 2 - 1 - a) * .03; b += (a - b) * .12; y[i] = b * 1.5 * (.75 + .25 * Math.sin(TAU * 3 * i / n)); }
      const f = Math.floor(HZ / 2); for (let i = 0; i < f; i++) y[i] = y[i] * (i / f) + y[n - f + i] * (1 - i / f);
      const out = y.slice(0, n - f);
      const hit = new Float32Array(HZ * .4); for (let i = 0; i < hit.length; i++) { const t = i / HZ; hit[i] = (Math.sin(TAU * 420 * t) + .6 * Math.sin(TAU * 1130 * t) + .3 * Math.sin(TAU * 2290 * t)) * Math.exp(-t * 17) * .05 * Math.min(1, i / 40); }
      for (const t of [.6, 2.1, 2.45, 4.8, 6.9, 7.25, 9.4, 10.6]) lay(out, hit, t, .5 + Math.random() * .5);
      const air = new Float32Array(HZ * .5); let p = 0; for (let i = 0; i < air.length; i++) { const w = Math.random() * 2 - 1; air[i] = (w - p) * .02 * Math.sin(Math.PI * i / air.length) ** 2; p = w; }
      for (const t of [1.4, 5.6, 8.5]) lay(out, air, t, 1);
      this.loop([out], .3 / .4);
    }

    play(key) {
      if (!this.ctx || this.asleep || !this.effects || !this.bank[key]) return;
      const [gain, rest, most] = Voices[key], now = this.ctx.currentTime;
      if (now - (this.last[key] || -9) < rest || (this.live[key] || 0) >= most) return;
      this.last[key] = now; this.live[key] = (this.live[key] || 0) + 1;
      const s = this.ctx.createBufferSource(), g = this.ctx.createGain();
      s.buffer = this.bank[key]; g.gain.value = gain; s.connect(g).connect(this.fxGain);
      s.onended = () => { this.live[key]--; }; s.start();
    }
  }
  U.Sound = Sound;
})(Usine);
