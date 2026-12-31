// Le témoin de Noise.cs, à coller dans la console du jeu web (http://localhost:8622) : rend la même table de forces.
(async () => {
  const out = [];
  for (const name of ['achat', 'ouvert', 'objectif', 'refus', 'traineau', 'touche', 'musique']) {
    const c = new OfflineAudioContext(1, 48000 * 2, 48000), s = new T.Sound({ musique: 40, effets: 70 });
    // Le même câblage que Sound.wake(), sur un contexte qui calcule sans jouer.
    const real = window.AudioContext, every = window.setInterval;
    window.AudioContext = function () { return new Proxy(c, { get: (o, k) => k === 'state' ? 'running' : typeof o[k] === 'function' ? o[k].bind(o) : o[k], set: (o, k, v) => (o[k] = v, true) }); };
    window.setInterval = () => 0;
    try { s.wake(); } finally { window.AudioContext = real; window.setInterval = every; }
    if (name === 'musique') s.bell(s.music, 261.63, .005, 1.3, .32, 'triangle'); else s.fx(name);
    const d = (await c.startRendering()).getChannelData(0), row = [name];
    for (let i = 0; i < 100; i++) { let e = 0; for (let k = 0; k < 960; k++) e += d[i * 960 + k] ** 2; row.push(Math.sqrt(e / 960).toFixed(4)); }
    out.push(row.join(' '));
  }
  return out.join('\n');
})()
