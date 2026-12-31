// Synthèse des sons par modes amortis, comme usine/audio.py : aucun fichier, aucun droit à vérifier.
// Un « thock » = un choc très bref (bruit filtré) qui fait sonner les modes graves du boîtier.
(function (T) {
  'use strict';
  const SR = T.SR = 44100, TAU = Math.PI * 2;
  const rnd = () => Math.random() * 2 - 1;

  class Pad {
    constructor(sec) { this.d = new Float32Array(Math.ceil(sec * SR)); }
    // sinusoïde amortie, avec glissement de hauteur facultatif
    mode(f, amp, decay, at = 0, bend = 0, bendTime = 0.02) {
      const d = this.d, i0 = Math.floor(at * SR), n = Math.min(d.length, i0 + Math.ceil(decay * 7 * SR));
      let ph = 0;
      for (let i = i0; i < n; i++) {
        const t = (i - i0) / SR;
        ph += TAU * f * (1 + bend * Math.exp(-t / bendTime)) / SR;
        d[i] += Math.sin(ph) * amp * Math.exp(-t / decay) * Math.min(1, t * 2500);
      }
      return this;
    }
    // bruit entre deux coupures, enveloppe exponentielle ou en cloche
    noise(lo, hi, amp, decay, at = 0, attack = 0.0003) {
      const d = this.d, i0 = Math.floor(at * SR), n = Math.min(d.length, i0 + Math.ceil((attack + decay * 7) * SR));
      const a = 1 - Math.exp(-TAU * hi / SR), b = 1 - Math.exp(-TAU * lo / SR);
      let l1 = 0, l2 = 0, h = 0;
      for (let i = i0; i < n; i++) {
        const t = (i - i0) / SR;
        l1 += a * (rnd() - l1); l2 += a * (l1 - l2); h += b * (l2 - h);
        d[i] += (l2 - h) * amp * (t < attack ? t / attack : Math.exp(-(t - attack) / decay));
      }
      return this;
    }
    add(src, at = 0, gain = 1, rate = 1) {
      const i0 = Math.floor(at * SR);
      for (let i = 0; i0 + i < this.d.length; i++) {
        const p = i * rate, k = Math.floor(p);
        if (k + 1 >= src.length) break;
        this.d[i0 + i] += (src[k] + (src[k + 1] - src[k]) * (p - k)) * gain;
      }
      return this;
    }
    // niveau perçu constant d'un kit à l'autre, crête sous la saturation
    done(level = 0.2, windowSec = 0.05) {
      const d = this.d, n = Math.min(d.length, Math.floor(windowSec * SR));
      let best = 1e-9, sum = 0;
      for (let i = 0; i < d.length; i++) { sum += d[i] * d[i]; if (i >= n) sum -= d[i - n] * d[i - n]; if (sum > best) best = sum; }
      const g = level / Math.sqrt(best / n), fade = Math.min(400, d.length);
      for (let i = 0; i < d.length; i++) d[i] = Math.tanh(d[i] * g * 1.1) * 0.92;
      for (let i = 0; i < fade; i++) d[d.length - 1 - i] *= i / fade;
      return d;
    }
  }
  T.Pad = Pad;
  T.midi = m => 440 * 2 ** ((m - 69) / 12);

  // Voix des kits. s : taille de touche (1 normale, 1.6 espace). up : remontée de la touche.
  const j = () => 1 + rnd() * 0.022;
  const VOICES = {
    thock(p, o, s, up) {
      const k = (o.pitch || 1) * (up ? 1.55 : 1) / s ** 0.42, br = o.bright || 1, a = up ? 0.5 : 1;
      p.mode(112 * k * j(), 1.05 * a, 0.050 * s, 0, 0.35, 0.008).mode(187 * k * j(), 0.95 * a, 0.044, 0, 0.2, 0.006)
        .mode(312 * k * j(), 0.85, 0.032).mode(505 * k * j(), 0.55 * br, 0.022).mode(840 * k * j(), 0.27 * br, 0.013)
        .mode(1530 * k * j(), 0.09 * br, 0.007).mode(2700 * j(), 0.05 * br, 0.004);
      p.noise(120, 1500 * br, 1.5, 0.007).noise(2500, 7000, 0.35 * (o.click === undefined ? 1 : o.click), 0.0016);
      if (s > 1.2 && !up) p.mode(410 * j(), 0.10, 0.03, 0.016).noise(900, 2600, 0.25, 0.006, 0.014);     // stabilisateur
    },
    clicky(p, o, s, up) {
      VOICES.thock(p, { pitch: (o.pitch || 1) * 1.25, bright: 1.3, click: 1 }, s, up);
      const at = up ? 0.004 : 0;
      p.mode(3900 * j(), 0.55, 0.0045, at).mode(5600 * j(), 0.35, 0.003, at).noise(3000, 9000, 1.1, 0.0022, at);
    },
    wood(p, o, s, up) {
      const f = 392 * (up ? 1.5 : 1) / s ** 0.5 * j();
      p.mode(f, 1, 0.055).mode(f * 2.76, 0.42, 0.022).mode(f * 5.4, 0.16, 0.010).mode(f * 0.5, 0.45, 0.035).noise(300, 2600, 0.9, 0.004);
    },
    pop(p, o, s, up) {
      const f = (up ? 620 : 330) / s ** 0.4 * j();
      p.mode(f, 1, 0.034, 0, up ? 0.5 : -0.52, 0.018).mode(f * 2.02, 0.22, 0.016, 0, -0.45, 0.016).noise(700, 3200, 0.25, 0.0025);
    },
    stone(p, o, s, up) {
      const f = 690 * (up ? 1.35 : 1) / s ** 0.45 * j();
      p.mode(f, 0.7, 0.016).mode(f * 1.62, 0.5, 0.011).mode(f * 2.41, 0.3, 0.008).mode(150 / s ** 0.4, 0.95, 0.036).mode(f * 3.8, 0.14, 0.005).noise(400, 3600, 1.2, 0.004);
    },
    glass(p, o, s, up) {
      const f = (up ? 2090 : 1568) / s ** 0.6 * j();
      p.mode(f, 0.42, 0.10).mode(f * 2.32, 0.2, 0.055).mode(f * 4.25, 0.08, 0.025).mode(165, 0.7, 0.035).noise(1500, 6000, 0.35, 0.002);
    },
    typewriter(p, o, s, up) {
      p.mode(205 * j(), 0.8, 0.028).mode(1180 * j(), 0.42, 0.014).mode(2430 * j(), 0.34, 0.010).mode(3820 * j(), 0.2, 0.007).noise(700, 6500, 1.7, 0.0045);
      if (!up) p.noise(1200, 5200, 0.7, 0.004, 0.026).mode(1720 * j(), 0.16, 0.009, 0.026);              // retour de la barre à caractères
      if (s > 1.3 && !up) p.mode(2637, 0.20, 0.30, 0.03).mode(2637 * 2.71, 0.07, 0.16, 0.03);          // clochette de fin de ligne
    },
    drop(p, o, s, up) {
      const f = (up ? 1080 : 700) / s ** 0.5 * j();
      p.mode(f, 0.9, 0.046, 0.004, -0.42, 0.024).mode(f * 1.5, 0.28, 0.03, 0.018, -0.5, 0.02).mode(140, 0.35, 0.03).noise(1200, 4000, 0.18, 0.003);
    },
    brass(p, o, s, up) {
      const f = (up ? 740 : 523) / s ** 0.5 * j();
      p.mode(98, 0.8, 0.05).mode(f, 0.42, 0.13).mode(f * 1.503, 0.24, 0.10).mode(f * 2.67, 0.17, 0.06).mode(f * 4.1, 0.08, 0.03).noise(300, 3800, 0.9, 0.004);
    },
    arcade(p, o, s, up) {
      const f = (up ? 988 : 330) / s ** 0.5, d = p.d;
      let ph = 0;
      for (let i = 0; i < d.length; i++) { const t = i / SR, fr = f * (t < 0.022 ? 1 : 1.5); ph = (ph + fr / SR) % 1; d[i] += ((ph < 0.25 ? 1 : -1) + 0.5) * 0.4 * Math.exp(-t / (up ? 0.014 : 0.03)); }
      p.mode(120, 0.9, 0.03, 0, 1.2, 0.01);
    },
    snow(p, o, s, up) {
      for (let k = 0; k < (up ? 4 : 10); k++) p.noise(900, 5200, 0.7 * Math.random() + 0.25, 0.0022 + Math.random() * 0.003, Math.random() ** 1.5 * 0.055, 0.0006);
      p.noise(150, 900, 1.4, 0.022, 0, 0.004).mode(130 / s ** 0.4, 0.65, 0.04);
    },
    cosmos(p, o, s, up) {
      const f = T.midi(up ? 84 : [72, 74, 76, 79, 81][Math.floor(Math.random() * 5)]) / (s > 1.3 ? 2 : 1);
      p.mode(f, 0.42, 0.26).mode(f * 2.0, 0.16, 0.14).mode(f * 5.42, 0.06, 0.03).mode(120, 0.85, 0.05).noise(400, 2200, 0.5, 0.004);
    }
  };
  T.keySound = function (son, size, up) {
    const p = new Pad(son.voice === 'cosmos' || son.voice === 'glass' || son.voice === 'brass' || (son.voice === 'typewriter' && size > 1.3) ? 0.9 : 0.34);
    VOICES[son.voice](p, son, size, up);
    return p.done(up ? 0.075 : 0.24 * (size > 1.3 ? 1.1 : 1));
  };

  // Sons de l'usine. volume, repos minimal (s), voix simultanées : mêmes colonnes que REGLAGES du dépôt.
  T.SOUNDS = {
    lache:    [0.42, 0.09, 3, () => { const p = new Pad(0.3); VOICES.thock(p, { pitch: 0.82, bright: 0.5, click: 0.2 }, 1.4); return p.done(0.2); }],
    circuit:  [0.30, 0.10, 2, () => new Pad(0.3).noise(1800, 5200, 0.6, 0.012, 0, 0.02).mode(620, 0.5, 0.02, 0.05).mode(1240, 0.3, 0.014, 0.05).noise(500, 4000, 1, 0.004, 0.05).done(0.15)],
    mousse:   [0.42, 0.10, 2, () => new Pad(0.42).noise(60, 520, 2, 0.05, 0, 0.05).mode(92, 0.9, 0.07, 0.045, 0.6, 0.03).done(0.2)],
    switch:   [0.36, 0.10, 2, () => { const p = new Pad(0.5); for (let k = 0; k < 8; k++) { const q = new Pad(0.12); VOICES.thock(q, { pitch: 1.9 + k * 0.09, bright: 1.6, click: 1.6 }, 1); p.add(q.d, k * 0.036, 0.6 + k * 0.04); } return p.done(0.18); }],
    keycap:   [0.44, 0.10, 2, () => { const p = new Pad(0.75); for (let k = 0; k < 10; k++) { const q = new Pad(0.25); VOICES.thock(q, { pitch: 1 + k * 0.07, bright: 0.8, click: 0.6 }, 1); p.add(q.d, k * 0.038 + Math.random() * 0.008, 0.55 + 0.04 * k); } return p.done(0.2); }],
    rgb:      [0.26, 0.12, 2, () => { const p = new Pad(1.1); [72, 76, 79, 83, 86, 91].forEach((m, k) => p.mode(T.midi(m), 0.3, 0.16, k * 0.034).mode(T.midi(m) * 3.01, 0.05, 0.05, k * 0.034)); return p.done(0.13); }],
    test:     [0.36, 0.10, 2, () => { const p = new Pad(0.7); [60, 64, 67, 72, 76].forEach((m, k) => { const q = new Pad(0.2); VOICES.thock(q, { pitch: 1.1, click: 0.8 }, 1); p.add(q.d, k * 0.055, 0.7); p.mode(T.midi(m), 0.34, 0.09, k * 0.055); }); return p.done(0.18); }],
    colis:    [0.40, 0.12, 2, () => new Pad(0.55).noise(900, 4200, 0.8, 0.02, 0, 0.09).mode(330, 0.9, 0.035, 0.16, -0.5, 0.02).mode(130, 0.8, 0.05, 0.16).noise(200, 1600, 1, 0.006, 0.16).done(0.18)],
    vente:    [0.34, 0.07, 4, () => new Pad(0.6).mode(1318.5, 0.5, 0.055).mode(1975.5, 0.55, 0.13, 0.055).mode(3951, 0.12, 0.05, 0.055).mode(5274, 0.06, 0.02).noise(3000, 9000, 0.25, 0.002).done(0.13)],
    piece:    [0.20, 0.035, 5, () => new Pad(0.22).mode(2093, 0.5, 0.035).mode(4186, 0.2, 0.018).mode(6100, 0.08, 0.008).done(0.1)],
    achat:    [0.62, 0.03, 5, () => { const p = new Pad(0.6); VOICES.thock(p, { pitch: 0.95, click: 0.7 }, 1.2); p.mode(T.midi(76), 0.3, 0.10, 0.012).mode(T.midi(83), 0.22, 0.14, 0.05); return p.done(0.24); }],
    machine:  [0.80, 0.2, 1, () => { const p = new Pad(1.9); p.mode(58, 1.5, 0.16, 0, 1.1, 0.04).noise(60, 900, 2.2, 0.03).noise(1500, 6000, 0.7, 0.07, 0.03, 0.02); [60, 67, 72, 76, 79, 84].forEach((m, k) => p.mode(T.midi(m), 0.4, 0.28, 0.10 + k * 0.055).mode(T.midi(m) * 2.76, 0.09, 0.06, 0.10 + k * 0.055)); return p.done(0.24, 0.12); }],
    palier:   [0.66, 0.15, 2, () => { const p = new Pad(1.5); [72, 76, 79, 84, 88].forEach((m, k) => p.mode(T.midi(m), 0.4, 0.24, k * 0.06).mode(T.midi(m) * 4, 0.07, 0.05, k * 0.06)); return p.done(0.2, 0.1); }],
    refus:    [0.40, 0.25, 1, () => new Pad(0.3).mode(165, 0.9, 0.04, 0, 0.1).mode(147, 0.9, 0.05, 0.09).noise(100, 700, 0.7, 0.008).noise(100, 700, 0.7, 0.008, 0.09).done(0.16)],
    clic:     [0.44, 0.03, 3, () => { const p = new Pad(0.2); VOICES.thock(p, { pitch: 1.45, bright: 0.9, click: 0.8 }, 1); return p.done(0.16); }],
    lettre:   [0.30, 0.02, 4, () => new Pad(0.8).mode(523.25, 0.6, 0.17).mode(523.25 * 3.93, 0.18, 0.045).mode(523.25 * 9.2, 0.05, 0.012).done(0.14)],
    mot:      [0.56, 0.2, 2, () => { const p = new Pad(1.6); [[72, 0], [79, 0.07], [84, 0.14], [88, 0.14], [91, 0.21]].forEach(([m, t]) => p.mode(T.midi(m), 0.4, 0.26, t).mode(T.midi(m) * 3.93, 0.1, 0.05, t)); return p.done(0.19, 0.1); }],
    pret:     [0.50, 0.5, 1, () => { const p = new Pad(1.4); for (let k = 0; k < 3; k++) p.mode(T.midi(79 + k * 5), 0.4, 0.2, k * 0.11).mode(T.midi(91 + k * 5), 0.12, 0.1, k * 0.11); return p.done(0.17, 0.1); }],
    frenesie: [0.85, 0.5, 1, () => { const p = new Pad(2.6); p.mode(46, 1.8, 0.34, 0, 2.2, 0.06).noise(60, 700, 2.6, 0.05).noise(1800, 9000, 0.9, 0.35, 0, 0.01); [48, 60, 67, 72, 76, 79, 84].forEach((m, k) => p.mode(T.midi(m) * j(), 0.34, 0.6, k * 0.018).mode(T.midi(m) * 2.004, 0.12, 0.35, k * 0.018)); return p.done(0.27, 0.15); }],
    dore:     [0.62, 0.1, 2, () => { const p = new Pad(1.6); for (let k = 0; k < 9; k++) p.mode(T.midi([84, 88, 91, 96, 100, 103, 108, 103, 108][k]), 0.26, 0.17, k * 0.042); return p.noise(5000, 11000, 0.3, 0.2, 0, 0.05).done(0.16, 0.1); }],
    apparait: [0.34, 0.5, 1, () => new Pad(1).mode(1760, 0.3, 0.2).mode(2637, 0.22, 0.24, 0.06).mode(3520, 0.14, 0.2, 0.12).done(0.1, 0.1)],
    roule:    [0.55, 0.3, 1, () => { const p = new Pad(1.25); let t = 0, k = 0; while (t < 1.05) { const q = new Pad(0.12); VOICES.thock(q, { pitch: 0.9 + k * 0.045, click: 0.9 }, 1); p.add(q.d, t, 0.35 + 0.65 * t); t += 0.095 * (1 - 0.72 * t); k++; } return p.done(0.2); }],
    commun:   [0.60, 0.2, 1, () => reveal([72, 76, 79], 0.2)],
    rare:     [0.64, 0.2, 1, () => reveal([72, 76, 79, 84], 0.3)],
    epique:   [0.70, 0.2, 1, () => reveal([67, 72, 76, 79, 84, 88], 0.45)],
    legende:  [0.80, 0.2, 1, () => reveal([60, 67, 72, 76, 79, 84, 88, 91], 0.7, true)],
    mythe:    [0.90, 0.2, 1, () => reveal([48, 60, 67, 72, 76, 79, 83, 86, 91, 96], 1.0, true)],
    drone:    [0.40, 1, 1, () => { const p = new Pad(1.6), d = p.d; let ph = 0; for (let i = 0; i < d.length; i++) { const t = i / SR, e = Math.sin(Math.PI * t / 1.6) ** 1.5; ph += (150 + 40 * Math.sin(t * 5)) / SR; d[i] = ((ph % 1) - 0.5) * 0.5 * e * (0.7 + 0.3 * Math.sin(TAU * 26 * t)); } for (let q = 0; q < 2; q++) for (let i = 1; i < d.length; i++) d[i] = d[i - 1] + 0.10 * (d[i] - d[i - 1]); return p.done(0.12, 0.2); }],
    neuve:    [0.95, 1, 1, () => { const p = new Pad(4.2); p.noise(200, 5200, 1.1, 0.25, 0, 1.1).mode(42, 2, 0.5, 1.1, 2, 0.08); [48, 55, 60, 64, 67, 72, 76, 79, 84, 88].forEach((m, k) => p.mode(T.midi(m), 0.34, 0.95, 1.1 + k * 0.03).mode(T.midi(m) * 2.003, 0.12, 0.5, 1.1 + k * 0.03)); return p.done(0.26, 0.2); }]
  };
  function reveal(notes, decay, boom) {
    const p = new Pad(0.8 + decay * 2.6);
    if (boom) p.mode(50, 1.6, 0.25, 0, 1.8, 0.05).noise(60, 800, 2, 0.04).noise(4000, 11000, 0.35, 0.35, 0, 0.02);
    else VOICES.pop(p, {}, 1);
    notes.forEach((m, k) => p.mode(T.midi(m), 0.4, decay * 0.55, k * 0.045).mode(T.midi(m) * 3.93, 0.08, 0.05, k * 0.045));
    return p.done(boom ? 0.25 : 0.18, 0.1);
  }
})(globalThis.T = globalThis.T || {});
