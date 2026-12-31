// Même scène sonore que « Tests mix » : notre table de mixage doit rendre ce que rend WebAudio dans Chrome.
(async () => {
  const SR = 48000, c = new OfflineAudioContext(2, SR * 5, SR), A = Object.create(T.Audio.prototype), rnd = T.random(5);
  Math.random = () => rnd.next();
  A.prefs = { music: 40, effects: 70 }; A.ctx = c;
  const comp = c.createDynamicsCompressor(); comp.threshold.value = -14; comp.knee.value = 18; comp.ratio.value = 4; comp.attack.value = 0.004; comp.release.value = 0.14;
  A.out = c.createGain(); A.out.connect(comp); comp.connect(c.destination); A.fx = c.createGain(); A.fx.connect(A.out); A.music = c.createGain(); A.music.gain.value = 0; A.music.connect(A.out);
  const ir = c.createBuffer(2, Math.floor(0.55 * SR), SR);
  for (let ch = 0; ch < 2; ch++) { const d = ir.getChannelData(ch); let l = 0; for (let i = 0; i < d.length; i++) { const t = i / SR; l += 0.28 * ((Math.random() * 2 - 1) - l); d[i] = l * Math.exp(-t / 0.085) * (t < 0.004 ? 0 : 1); } }
  const conv = c.createConvolver(); conv.buffer = ir; A.room = c.createGain(); A.room.gain.value = 0.5; A.room.connect(conv); conv.connect(A.out);
  A.hiss = c.createBuffer(1, SR, SR); { const d = A.hiss.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1; }
  A.volumes();
  const shot = (at, data, gain, rate, pan, wet) => { const s = c.createBufferSource(), g = c.createGain(); s.buffer = A.buffer(data); s.playbackRate.value = rate; g.gain.value = gain; let tail = g; if (pan) { const p = c.createStereoPanner(); p.pan.value = pan; g.connect(p); tail = p; } s.connect(g); tail.connect(A.fx); const w = c.createGain(); w.gain.value = wet; tail.connect(w); w.connect(A.room); s.start(at); };
  const parts = (globalThis.PARTS || 'keys,sounds,tones,hush').split(',');
  if (parts.includes('keys')) for (let i = 0; i < 24; i++) shot(i * 45 * 128 / SR, T.keySound(T.KITS[i % 16].son, i % 5 ? 1 : 1.7, i % 2 > 0), 1, 0.97 + i * 0.002, (i % 7 - 3) * 0.15, 0.4);
  if (parts.includes('sounds')) Object.keys(T.SOUNDS).forEach((n, i) => shot((100 + i * 50) * 128 / SR, T.SOUNDS[n][3](), T.SOUNDS[n][0], 1.02, 0, 0.35));
  if (parts.includes('tones')) for (let i = 0; i < 20; i++) A.tone(0.1 + i * 0.2, 40 + i * 3, 0.2, 0.3 + i * 0.05, i % 2 ? 'triangle' : 'sine', i % 4 === 1 ? 1800 : 0);
  if (parts.includes('hush')) for (let i = 0; i < 10; i++) { const s = c.createBufferSource(), f = c.createBiquadFilter(), g = c.createGain(), at = 0.2 + i * 0.4; s.buffer = A.hiss; f.type = 'bandpass'; f.frequency.value = i % 2 ? 1900 : 7500; f.Q.value = 0.8; g.gain.value = 0.09; g.gain.setValueAtTime(0.09, at); g.gain.exponentialRampToValueAtTime(0.0001, at + 0.12); s.connect(f); f.connect(g); g.connect(A.music); s.start(at, i * 0.05, 0.17); }
  const b = await c.startRendering(), o = new Float32Array(b.length * 2); for (let ch = 0; ch < 2; ch++) { const d = b.getChannelData(ch); for (let i = 0; i < d.length; i++) o[i * 2 + ch] = d[i]; }
  let s = ''; const u = new Uint8Array(o.buffer); for (let i = 0; i < u.length; i += 32768) s += String.fromCharCode.apply(null, u.subarray(i, i + 32768));
  return btoa(s);
})()
