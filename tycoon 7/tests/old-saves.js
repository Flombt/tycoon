// Une partie écrite par la version d'avant s'ouvre et continue. Fichiers écrits par le jeu web d'avant chaque mise à jour, 30 puis 31 décembre 2026, 1er janvier 2027.
//   sh tests/run.sh old-saves          même sortie que : dotnet run --project unity/Tests -- old-saves
(function () {
  const X = T.Session; let rates = 0;
  for (const nom of ['mise-a-jour/debut', 'mise-a-jour/milieu', 'mise-a-jour/autocar', 'mise-a-jour-2026-12-31/debut', 'mise-a-jour-2026-12-31/travaux', 'mise-a-jour-2026-12-31/autocar', 'mise-a-jour-2027-01-01/debut', 'mise-a-jour-2027-01-01/parking', 'mise-a-jour-2027-01-01/autocar']) {
    const brut = readFile('unity/Validation/' + nom.replace('/', '/sauvegardes-avant/') + '.txt'), a = new T.Archive({ getItem: k => k.endsWith('/0') ? brut : null, setItem() {}, removeItem() {} }, nom), s = a.lire(e => new X(e));
    if (!s) { rates++; print('RATÉ  ' + nom + ' ne s’ouvre pas'); continue; }
    const avant = s.e.ventes, pieces = Math.floor(s.e.pieces), car = !!s.e.car; for (let i = 0; i < 600 * X.HZ; i++) s.pas();
    if (s.e.ventes <= avant || s.e.car || s.e.parkingFin || s.e.lieux.some(l => l.fin)) { rates++; print('RATÉ  ' + nom + ' ne continue pas'); }
    print('  ' + nom + ' : ' + pieces + ' pièces' + (car ? ', autocar à l’arrêt' : '') + ' ; dix minutes plus tard ' + Math.floor(s.e.pieces) + ' pièces, ' + (s.e.ventes - avant) + ' ventes, ' + s.e.perdus + ' perdus');
  }
  print(rates ? rates + ' ratée(s)' : 'OK : anciennes parties ouvertes');
})();
