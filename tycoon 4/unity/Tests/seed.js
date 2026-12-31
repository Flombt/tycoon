// Tirage imposé pour comparer les parties simulées : remplace Math.random par le générateur du jeu, graine 99.
{ const r = T.random(99); Math.random = () => r.next(); }
globalThis.finish = s => print('état ' + s.state.coins + ' ' + s.state.total + ' ' + s.state.gems + ' ' + s.rng.state);
