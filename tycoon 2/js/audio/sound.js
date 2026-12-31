// Tous les sons sont calculés : aucun fichier audio. La musique est une boîte à musique qui improvise sans fin.
(function () {
  'use strict';
  const SCALE = [0, 2, 4, 7, 9, 12, 14, 16, 19], CHORDS = [[0, 4, 7], [9, 12, 16], [5, 9, 12], [7, 11, 14]], hz = n => 261.63 * Math.pow(2, n / 12);
  class Sound {
    constructor(settings) { this.settings = settings; this.ctx = null; this.next = 0; this.beat = 0; this.at = 4; this.last = 0; }
    // Le navigateur n'autorise le son qu'après un premier geste.
    wake() {
      if (this.ctx) { if (this.ctx.state === 'suspended') this.ctx.resume(); return; }
      const A = window.AudioContext || window.webkitAudioContext;
      if (!A) return;
      const c = this.ctx = new A();
      this.music = c.createGain(); this.effects = c.createGain();
      const echo = c.createDelay(1), back = c.createGain(), soft = c.createBiquadFilter();
      echo.delayTime.value = .33; back.gain.value = .32; soft.type = 'lowpass'; soft.frequency.value = 2600;
      this.music.connect(soft); soft.connect(c.destination); soft.connect(echo); echo.connect(back); back.connect(echo); back.connect(c.destination);
      this.effects.connect(c.destination);
      this.volumes();
      this.next = c.currentTime + .3;
      setInterval(() => this.play(), 120);
    }
    volumes() { if (!this.ctx) return; this.music.gain.value = this.settings.musique / 100 * .5; this.effects.gain.value = this.settings.effets / 100 * .6; }
    pause(on) { if (this.ctx) on ? this.ctx.suspend() : this.ctx.resume(); }
    bell(out, f, t, length, v, type) {
      const c = this.ctx;
      for (const [k, g] of [[1, 1], [2.01, .28], [3.98, .09]]) {
        const o = c.createOscillator(), a = c.createGain();
        o.type = type || 'sine'; o.frequency.value = f * k;
        a.gain.setValueAtTime(0, t); a.gain.linearRampToValueAtTime(v * g, t + .006); a.gain.exponentialRampToValueAtTime(.0001, t + length / Math.sqrt(k));
        o.connect(a); a.connect(out); o.start(t); o.stop(t + length + .05);
      }
    }
    play() {
      const c = this.ctx;
      if (!c || c.state !== 'running' || !this.settings.musique) { if (c) this.next = Math.max(this.next, c.currentTime + .1); return; }
      while (this.next < c.currentTime + .4) {
        const chord = CHORDS[(this.beat >> 3) % 4], b = this.beat % 8, t = this.next;
        if (b === 0) this.bell(this.music, hz(chord[0] - 12), t, 2.6, .32, 'triangle');
        if (b === 4) this.bell(this.music, hz(chord[2] - 12), t, 1.8, .2, 'triangle');
        if (b % 2 === 0) this.bell(this.music, hz(chord[(b >> 1) % 3]), t, 1.3, .12);
        // La mélodie marche par petits pas et revient toujours vers l'accord.
        if (b % 2 === 0 ? Math.random() < .72 : Math.random() < .26) {
          this.at = Math.max(1, Math.min(SCALE.length - 1, this.at + [-2, -1, -1, 1, 1, 2][Math.floor(Math.random() * 6)]));
          this.bell(this.music, hz(SCALE[this.at] + 12), t, 1.7, .26);
        }
        this.beat++;
        this.next += .31;
      }
    }
    fx(name) {
      const c = this.ctx;
      if (!c || c.state !== 'running' || !this.settings.effets) return;
      const t = c.currentTime + .005, n = (k, d, l, v, type) => this.bell(this.effects, hz(k), t + d, l, v, type);
      if (name === 'vente') { if (t - this.last < .16) return; this.last = t; n(24 + SCALE[Math.floor(Math.random() * 5)], 0, .22, .055); }
      else if (name === 'achat') { n(12, 0, .3, .3); n(19, .07, .5, .3); }
      else if (name === 'ouvert') [0, 4, 7, 12].forEach((k, i) => n(k + 12, i * .08, .8, .26));
      else if (name === 'objectif') [7, 12, 16, 19, 24].forEach((k, i) => n(k + 12, i * .09, 1.1, .24));
      else if (name === 'refus') n(-5, 0, .16, .22, 'triangle');
      else if (name === 'traineau') for (let i = 0; i < 7; i++) n(31 + (i % 2) * 2, i * .09, .16, .12);
      else n(17, 0, .1, .12);
    }
  }
  T.Sound = Sound;
})();
