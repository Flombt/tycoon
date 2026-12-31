// Outil de vérification : avance l'horloge du jeu à la main, même si la fenêtre est masquée. Jamais chargé par index.html.
(function () {
  let t = performance.now();
  T.jeu.loop = T.jeu.loop.bind(T.jeu);
  const real = window.requestAnimationFrame;
  T.avancer = (seconds, fps) => {
    const step = 1000 / (fps || 30), n = Math.round(seconds * 1000 / step);
    window.requestAnimationFrame = () => 0;
    T.jeu.last = t;
    const start = performance.now();
    for (let i = 0; i < n; i++) T.jeu.loop(t += step);
    T.jeu.slow = 0;
    return (performance.now() - start) / n;
  };
  T.rendre = () => { window.requestAnimationFrame = real; T.jeu.last = performance.now(); real(q => T.jeu.loop(q)); };
})();
