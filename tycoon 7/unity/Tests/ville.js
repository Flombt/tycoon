// Empreinte des images composées par le jeu web, à comparer à `Tests -- world` (voir Tests/comparer.sh).
(function (T) {
  const X = T.Session, emp = u => { let h = 2166136261; for (const b of u) h = Math.imul(h ^ b, 16777619); return h >>> 0; }, f32 = x => String(Math.fround(x));
  class Muet {
    constructor() { this.maillages = new Map(); this.lots = new Map(); this.halos = []; }
    maillage(nom, f) { const v = this.maillages.get(nom); if (v) this.lots.delete(v); const m = { nom, forme: f, rayon: f.rayon() }; this.maillages.set(nom, m); return m; }
    texte() { } commencer() { for (const l of this.lots.values()) l.length = 0; this.halos = []; } finir() { }
    poser(m, i) { let l = this.lots.get(m); if (!l) this.lots.set(m, l = []); l.push(i); }
  }
  T.Modeles.signes = () => null;
  const jouer = (s, sec) => { for (let i = 0; i < sec * 30; i++) s.pas(); };
  const octets = l => { const o = new Uint8Array(l.length * 64); l.forEach((f, i) => o.set(new Uint8Array(f.buffer), i * 64)); return o; };
  const image = (nom, s, v, r, cam) => {
    for (let k = 0; k < 6; k++) { s.pas(); cam.avancer(1 / 30, true); v.dessiner(s, cam, 1 / 30, .5); }
    const g = r.maillages.get('sol').forme, { sommets, indices } = g.octets(); let h = emp(new Uint8Array(sommets)); for (const i of indices) h = Math.imul(h ^ i, 16777619);
    print('# ' + nom + ' sol ' + g.n + ' ' + (h >>> 0) + ' vue ' + [...cam.vp.slice(0, 3)].map(f32).join(' '));
    for (const [m, l] of [...r.lots].filter(q => q[1].length && q[0].nom !== 'sol').sort((a, b) => a[0].nom < b[0].nom ? -1 : 1)) print(m.nom + ' ' + l.length + ' ' + emp(octets(l)));
    print('halos ' + r.halos.length + ' ' + emp(new Uint8Array(new Float32Array(r.halos.flat()).buffer)));
    print('volumes ' + v.volumes.map(q => q.lieu + ':' + q.cadre.join()).join(' '));
    const L = v.lum; print('lumiere ' + [...L.soleil, ...L.lumiere, ...L.ciel, ...L.sol, ...L.fond, ...L.feuille, L.nuit].map(f32).join(' '));
  };
  for (const [nom, complet] of [['depart', 0], ['complet', 1]]) {
    const s = complet ? X.complete(null) : new X(), r = new Muet(), v = new T.Ville(r), cam = new T.Camera(); cam.taille(486, 864); cam.quartiers = s.e.quartiers; cam.rentrer(); cam.x = cam.vx; cam.z = cam.vz; cam.zoom = cam.vzoom;
    image(nom, s, v, r, cam); jouer(s, 60); image(nom + ' 60 s', s, v, r, cam); cam.aller(-20, -20, .4); v.heure = .8; jouer(s, 40); image(nom + ' nuit', s, v, r, cam);
    if (!complet) { s.e.pieces = 1e7; for (const i of [0, 1, 2, 3]) { const d = s.devis('niveau', i); if (!d.refus) s.acheter(d); } image('chantiers', s, v, r, cam); }
    // cadrage de chaque fiche, puis place des cadrans avec des boutons, une fiche et la flèche du premier achat
    const ar = a => a.map(x => String(Math.fround(x))).join(' '), rien = () => { }, cal = new T.Calque({ getContext: () => new Proxy({}, { get: () => rien, set: () => true }) });
    for (const [w, h] of [[486, 864], [360, 640], [1280, 800]]) {
      const c = new T.Camera(); c.taille(w, h); c.quartiers = 4; print('ouverture ' + ar([c.accueil.x, c.accueil.z, c.ouverture])); c.vhaut = h * .5;
      for (let i = -1; i < s.e.lieux.length; i++) { c.viser(v.cadre(s, i)); print('fiche ' + i + ' ' + ar([c.vx, c.vz, c.vzoom, ...v.cadre(s, i)])); }
      c.vhaut = 0; c.rentrer(); for (let k = 0; k < 6; k++) { c.x = c.vx; c.z = c.vz; c.zoom = c.vzoom; c.calculer(); jouer(s, 3); c.boites = [[w - 230, 12, w - 14, 58], [0, h - 78, w, h]]; cal.dessiner(s, c, .5, { densite: 1, reperes: [{ x: 0, y: 5, z: 0 }, { x: 1, y: 5, z: 0 }], guide: k % 2 ? { x: -1, y: 5, z: 0 } : null, reduit: true, t: 0 }); print('cadrans ' + cal.perdus + ' ' + ar(c.places.flat())); }
    }
    s.e.ville = 3; jouer(s, 60); v.heure = .6; image(nom + ' autre saison', s, v, r, cam);
  }
})(globalThis.T);
