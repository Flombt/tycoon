// Lecture des sons : voix limitées et repos minimal (contrat de ParkSound.cs), mixage et musique générative.
(function (T) {
  'use strict';
  const PENTA = [0, 2, 4, 7, 9];                       // tout ce qui monte en jeu monte dans cette gamme
  const degree = n => PENTA[((n % 5) + 5) % 5] + 12 * Math.floor(n / 5);

  T.Audio = class {
    constructor(prefs) { this.prefs = prefs; this.ctx = null; this.bank = {}; this.last = {}; this.live = {}; this.keys = null; this.keyId = ''; this.coin = 0; }

    // À appeler depuis un vrai geste : les navigateurs l'exigent.
    start() {
      if (this.ctx) { if (this.ctx.state === 'suspended') this.ctx.resume(); return; }
      const AC = window.AudioContext || window.webkitAudioContext;
      if (!AC) return;
      const c = this.ctx = new AC({ latencyHint: 'interactive' });
      const comp = c.createDynamicsCompressor();
      comp.threshold.value = -14; comp.knee.value = 18; comp.ratio.value = 4; comp.attack.value = 0.004; comp.release.value = 0.14;
      this.out = c.createGain(); this.out.connect(comp); comp.connect(c.destination);
      this.fx = c.createGain(); this.fx.connect(this.out);
      this.music = c.createGain(); this.music.gain.value = 0; this.music.connect(this.out);
      // petite pièce boisée : c'est elle qui donne du corps aux chocs
      const ir = c.createBuffer(2, Math.floor(0.55 * c.sampleRate), c.sampleRate);
      for (let ch = 0; ch < 2; ch++) { const d = ir.getChannelData(ch); let l = 0; for (let i = 0; i < d.length; i++) { const t = i / c.sampleRate; l += 0.28 * ((Math.random() * 2 - 1) - l); d[i] = l * Math.exp(-t / 0.085) * (t < 0.004 ? 0 : 1); } }
      const conv = c.createConvolver(); conv.buffer = ir;
      this.room = c.createGain(); this.room.gain.value = 0.5; this.room.connect(conv); conv.connect(this.out);
      this.queue = Object.keys(T.SOUNDS);
      this.setKit(this.wantKit || T.KITS[0]);
      this.volumes();
      this.nextBeat = c.currentTime + 0.3; this.beat = 0;
    }
    // La banque se remplit par petits lots pour ne jamais bloquer une image.
    warm() { if (this.ctx && this.queue.length) this.clip(this.queue.shift()); }
    buffer(data) { const b = this.ctx.createBuffer(1, data.length, T.SR); b.copyToChannel(data, 0); return b; }
    clip(name) { return this.bank[name] || (this.bank[name] = this.buffer(T.SOUNDS[name][3]())); }

    setKit(kit) {
      this.wantKit = kit;
      if (!this.ctx || this.keyId === kit.id) return;
      this.keyId = kit.id;
      const make = (size, up, n) => Array.from({ length: n }, () => this.buffer(T.keySound(kit.son, size, up)));
      this.keys = { down: make(1, false, 7), up: make(1, true, 4), wideDown: make(1.7, false, 3), wideUp: make(1.7, true, 2) };
    }
    volumes() {
      if (!this.ctx) return;
      const t = this.ctx.currentTime, p = this.prefs;
      this.fx.gain.setTargetAtTime(p.effects / 100 * 1.25, t, 0.03);
      this.room.gain.setTargetAtTime(p.effects / 100 * 0.5, t, 0.03);
      this.music.gain.setTargetAtTime(p.music / 100 * 0.5, t, 0.2);
    }
    shot(buffer, gain, rate, pan, wet) {
      const c = this.ctx, s = c.createBufferSource(), g = c.createGain();
      s.buffer = buffer; s.playbackRate.value = rate; g.gain.value = gain;
      let tail = g;
      if (pan && c.createStereoPanner) { const p = c.createStereoPanner(); p.pan.value = T.clamp(pan, -0.8, 0.8); g.connect(p); tail = p; }
      s.connect(g); tail.connect(this.fx);
      if (wet) { const w = c.createGain(); w.gain.value = wet; tail.connect(w); w.connect(this.room); }
      s.start();
      return s;
    }
    play(name, o = {}) {
      if (!this.ctx || !this.prefs.effects || this.ctx.state !== 'running') return;
      const [volume, rest, voices] = T.SOUNDS[name], now = this.ctx.currentTime;
      if (now - (this.last[name] || -9) < rest || (this.live[name] || 0) >= voices) return;
      this.last[name] = now; this.live[name] = (this.live[name] || 0) + 1;
      const rate = o.semi !== undefined ? 2 ** (o.semi / 12) : 0.965 + Math.random() * 0.07;   // jamais deux fois exactement pareil
      this.shot(this.clip(name), volume * (o.gain === undefined ? 1 : o.gain) * (0.9 + Math.random() * 0.1), rate, o.pan, 0.35).onended = () => { this.live[name]--; };
    }
    key(up, wide, pan) {
      if (!this.ctx || !this.keys || !this.prefs.effects) return;
      const list = this.keys[(wide ? 'wide' : '') + (up ? (wide ? 'Up' : 'up') : (wide ? 'Down' : 'down'))];
      let k = Math.floor(Math.random() * list.length);
      if (k === this.lastKey) k = (k + 1) % list.length;
      this.lastKey = k;
      this.shot(list[k], 1, 0.97 + Math.random() * 0.06, pan * 0.55, 0.4);
    }
    // une marche de gamme par lettre juste : le mot devient une phrase musicale
    letter(n, combo) { this.play('lettre', { semi: degree(n + Math.min(4, Math.floor(combo / 40))), gain: 0.9 }); }
    sale(gain, pan) { this.coin = (this.coin + 1) % 8; this.play('vente', { semi: [0, 2, 4, 7, 4, 7, 9, 12][this.coin] - 5, gain, pan }); }
    buy(streak) { this.play('achat', { semi: degree(Math.min(streak, 14)) - 2 }); }

    // ---- musique : quatre accords doux, basse, balai et quelques notes au hasard de la gamme ----
    pump(frenzy) {
      const c = this.ctx;
      if (!c || c.state !== 'running') return;
      if (this.nextBeat < c.currentTime - 0.5) this.nextBeat = c.currentTime + 0.05;
      while (this.nextBeat < c.currentTime + 0.25) { if (this.prefs.music) this.bar(this.nextBeat, this.beat, frenzy); this.nextBeat += 60 / 84 / 2; this.beat++; }
    }
    tone(at, midi, gain, decay, type = 'sine', cut = 0) {
      const c = this.ctx, o = c.createOscillator(), g = c.createGain();
      o.type = type; o.frequency.value = T.midi(midi);
      g.gain.setValueAtTime(0, at); g.gain.linearRampToValueAtTime(gain, at + 0.012); g.gain.exponentialRampToValueAtTime(0.0001, at + decay);
      if (cut) { const f = c.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = cut; o.connect(f); f.connect(g); } else o.connect(g);
      g.connect(this.music); o.start(at); o.stop(at + decay + 0.02);
    }
    hush(at, gain, decay, hz) {
      const c = this.ctx;
      if (!this.hiss) { this.hiss = c.createBuffer(1, c.sampleRate, c.sampleRate); const d = this.hiss.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1; }
      const s = c.createBufferSource(), f = c.createBiquadFilter(), g = c.createGain();
      s.buffer = this.hiss; f.type = 'bandpass'; f.frequency.value = hz; f.Q.value = 0.8;
      g.gain.setValueAtTime(gain, at); g.gain.exponentialRampToValueAtTime(0.0001, at + decay);
      s.connect(f); f.connect(g); g.connect(this.music); s.start(at, Math.random() * 0.5, decay + 0.05);
    }
    bar(at, n, frenzy) {
      const CH = [[41, 57, 60, 64, 67], [40, 55, 59, 62, 67], [38, 57, 60, 65, 69], [36, 55, 59, 64, 67]], ch = CH[Math.floor(n / 8) % 4], k = n % 8;
      if (k === 0) ch.slice(1).forEach((m, i) => { this.tone(at + i * 0.018, m, 0.10, 2.9); this.tone(at + i * 0.018, m + 12, 0.022, 1.4, 'triangle', 1800); });
      if (k === 5) ch.slice(2).forEach(m => this.tone(at, m, 0.05, 1.1));
      if (k === 0 || k === 3) this.tone(at, ch[0], 0.24, k ? 0.5 : 0.95);
      if (k === 0 || k === 4) { this.tone(at, 31, 0.32, 0.16); }
      if (k === 2 || k === 6) this.hush(at, 0.09, 0.12, 1900);
      this.hush(at + (k % 2 ? 0.03 : 0), k % 2 ? 0.035 : 0.022, 0.05, 7500);
      if (Math.random() < (frenzy ? 0.95 : 0.3)) this.tone(at + (k % 2 ? 0.03 : 0), 72 + degree(Math.floor(Math.random() * 8)), frenzy ? 0.07 : 0.05, 0.8);
      if (frenzy) this.tone(at + 60 / 84 / 4, 84 + degree(Math.floor(Math.random() * 6)), 0.05, 0.35, 'triangle', 4000);
    }
    suspend(on) { if (this.ctx) on ? this.ctx.suspend() : this.ctx.resume(); }
  };
})(globalThis.T = globalThis.T || {});
