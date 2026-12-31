// Musique et effets calculés : chaque ligne a sa note, l'usine qui grandit joue plus riche.
(function (g) {
  const O = g.O, SCALE = [0, 2, 4, 7, 9, 12, 14], CHORDS = [[0, 7, 16], [-3, 4, 12], [-7, 0, 9], [-5, 2, 11]], hz = n => 261.63 * 2 ** (n / 12);
  O.Sound = class {
    constructor() { this.music = .4; this.effects = .7; this.last = {}; this.beat = 0; this.next = 0; this.open = 1; }
    // le navigateur n'autorise le son qu'après un geste
    wake() {
      if (this.ctx) { if (this.ctx.state === 'suspended' && !this.asleep) this.ctx.resume(); return; }
      const A = g.AudioContext || g.webkitAudioContext; if (!A) return;
      try {
        const c = this.ctx = new A(), lim = c.createDynamicsCompressor(); lim.connect(c.destination); this.mg = c.createGain(); this.fg = c.createGain(); this.mg.connect(lim); this.fg.connect(lim); this.levels();
        const d = c.createDelay(1), f = c.createGain(), w = c.createGain(); d.delayTime.value = .38; f.gain.value = .34; w.gain.value = .3; this.mg2 = c.createGain(); this.mg2.connect(this.mg); this.mg2.connect(d); d.connect(f); f.connect(d); d.connect(w); w.connect(this.mg);
        const n = c.createBuffer(1, c.sampleRate, c.sampleRate), b = n.getChannelData(0); for (let i = 0; i < b.length; i++) b[i] = Math.random() * 2 - 1; this.noise = n; this.next = c.currentTime + .1;
      } catch (e) { this.ctx = null; }
    }
    levels() { if (!this.ctx) return; this.mg.gain.value = this.music ** 1.5 * .5; this.fg.gain.value = this.effects ** 1.5 * .7; }
    sleep(on) { this.asleep = on; if (this.ctx) on ? this.ctx.suspend() : this.ctx.resume(); }
    note(f, t, len, vol, type = 'sine', to = this.fg, bend = 0) { const c = this.ctx, o = c.createOscillator(), v = c.createGain(); o.type = type; o.frequency.setValueAtTime(f, t); if (bend) o.frequency.exponentialRampToValueAtTime(Math.max(20, f * bend), t + len); v.gain.setValueAtTime(0, t); v.gain.linearRampToValueAtTime(vol, t + Math.min(.02, len / 4)); v.gain.exponentialRampToValueAtTime(.0008, t + len); o.connect(v); v.connect(to); o.start(t); o.stop(t + len + .03); }
    hiss(t, len, vol, f0, f1, q = 1) { const c = this.ctx, s = c.createBufferSource(), f = c.createBiquadFilter(), v = c.createGain(); s.buffer = this.noise; s.loop = true; f.type = 'bandpass'; f.Q.value = q; f.frequency.setValueAtTime(f0, t); f.frequency.exponentialRampToValueAtTime(f1, t + len); v.gain.setValueAtTime(0, t); v.gain.linearRampToValueAtTime(vol, t + len * .15); v.gain.exponentialRampToValueAtTime(.0008, t + len); s.connect(f); f.connect(v); v.connect(this.fg); s.start(t); s.stop(t + len + .03); }
    play(kind, i = 0) {
      const c = this.ctx; if (!c || c.state !== 'running' || !this.effects) return; const t = c.currentTime + .005, gap = { made: .16, launch: .5, scan: .2 }[kind] || .05; if (t - (this.last[kind] || 0) < gap) return; this.last[kind] = t;
      if (kind === 'made') this.note(hz(SCALE[i] + 12), t, .35, .07, 'triangle');
      else if (kind === 'scan') this.note(hz(31), t, .07, .018, 'square');
      else if (kind === 'hand') { this.note(hz(SCALE[i % 7] + 12), t, .16, .22, 'triangle'); this.note(hz(SCALE[i % 7] + 24), t + .06, .26, .16, 'sine'); }
      else if (kind === 'launch') { this.hiss(t, 1.7, .22, 180, 1100, .7); this.note(hz(-12), t, .9, .1, 'sine', this.fg, 2.4); }
      else if (kind === 'buy') { this.note(hz(12), t, .12, .16, 'triangle'); this.note(hz(19), t + .07, .22, .16, 'triangle'); }
      else if (kind === 'built') [0, 4, 7, 12].forEach((n, k) => this.note(hz(n + 12), t + k * .08, .4, .15, 'triangle'));
      else if (kind === 'find') [7, 12, 16, 19, 24].forEach((n, k) => this.note(hz(n + 12), t + k * .07, .5, .13, 'sine'));
      else if (kind === 'goal') [0, 7, 12, 16].forEach((n, k) => this.note(hz(n + 12), t + k * .1, .6, .14, 'triangle'));
      else if (kind === 'zone') { this.hiss(t, 1.2, .12, 300, 1600); [0, 4, 7, 11, 14, 19].forEach((n, k) => this.note(hz(n), t + k * .11, 1, .13, 'triangle')); }
      else if (kind === 'no') this.note(hz(-3), t, .14, .12, 'triangle', this.fg, .8);
      else if (kind === 'tap') this.note(hz(24), t, .05, .05, 'sine');
    }
    tick() {
      const c = this.ctx; if (!c || c.state !== 'running' || !this.music) { if (c) this.next = c.currentTime + .1; return; } if (this.next < c.currentTime - .5) this.next = c.currentTime + .05;
      while (this.next < c.currentTime + .25) {
        const b = this.beat++, t = this.next, ch = CHORDS[(b >> 4) % 4]; this.next += .29;
        if (b % 16 === 0) ch.forEach((n, i) => { this.note(hz(n - 12), t, 5, .075, 'triangle', this.mg2); this.note(hz(n - 12) * 1.004, t, 5, .05, 'sine', this.mg2); if (i === 0) this.note(hz(n - 24), t, 4.4, .16, 'sine', this.mg2); });
        const seed = Math.sin(b * 91.7 + (b >> 6) * 13) * 1e4, r = seed - Math.floor(seed); if (b % 2 === 0 && r < .3 + this.open * .05) this.note(hz(ch[Math.floor(r * 97) % 3] + 12 + (r > .4 ? 12 : 0)), t, 1.5, .05, 'sine', this.mg2);
        if (this.open > 2 && b % 8 === 4) this.note(hz(ch[0] - 12), t, .3, .06, 'triangle', this.mg2); if (this.open > 4 && b % 4 === 2) this.note(hz(36), t, .04, .012, 'square', this.mg2);
      }
    }
  };
})(globalThis);
