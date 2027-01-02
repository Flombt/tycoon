// Ce qui bouge autour des cuvettes, sans image : les gestes de chacun, le store du banc d'essai, le fourgon du plombier. Mêmes calculs que Gestes.cs.
(function (TF) {
  'use strict';
  const { PHASE: P, HZ, Line, clamp } = TF, sin = Math.sin, cos = Math.cos;
  const METIERS = { moulage: 'tourne', emaillage: 'pulverise', chasse: 'visse', decor: 'peint', jets: 'branche', dorure: 'frotte', royal: 'couronne', essai: 'vanne', papier: 'enroule', abattants: 'cloue', emballage: 'emballe' };
  const creneau = (u, periode, duree) => { const a = ((u % periode) + periode) % periode; return a < duree ? sin(a / duree * Math.PI) ** 2 : 0; };     // un geste de temps en temps

  // Une pose : les deux bras [lever, écarter], le buste penché, le corps tourné, la tête. Chacun a son rythme, son décalage et sa main :
  // deux voisins ne font jamais le même geste au même instant. « Mouvements réduits » ralentit tout et garde un tiers de l'ampleur.
  const pose = (geste, n, t, calme) => {
    const k = calme ? 0.3 : 1, u = t * (0.84 + (n * 3 % 5) * 0.08) * (calme ? 0.4 : 1) + n * 1.9, s = (v, a) => sin(u * v) * a * k, c = (v, a) => cos(u * v) * a * k;
    const o = { g: [0, 0.12], d: [0, -0.12], penche: 0, tourne: 0, tete: sin(u * 0.7 + n * 2) * 0.16 * k, pas: 0, bob: sin(u * 2.4) * 0.012 * k }, met = (g0, g1, d0, d1, penche = 0, tourne = 0) => { o.g = [g0, g1]; o.d = [d0, d1]; o.penche = penche; o.tourne = tourne; };
    switch (geste) {
      case 'tourne': met(-1.15 + s(5, 0.18), 0.3 + c(5, 0.18), -1.15 - s(5, 0.18), -0.3 + c(5, 0.18), 0.17 + s(2.5, 0.04)); break;
      case 'pulverise': met(-0.35, 0.05, -1.5 + s(5.2, 0.12), -0.05 + s(2.6, 0.5), 0.05, s(2.6, 0.24)); break;
      case 'visse': met(-1.4, 0.34, -1.2 + s(4, 0.1), -0.25 + s(11, 0.28), 0.2 + s(1.6, 0.06)); break;
      case 'peint': met(-0.85, 0.42, -1.5 + s(3.2, 0.5), -0.18 + c(1.6, 0.2), 0.06, s(1.1, 0.1)); break;
      case 'branche': met(-1.6 + s(7, 0.24), 0.36, -1 + s(5.3, 0.3), -0.36, 0.16, s(1.7, 0.08)); break;
      case 'frotte': met(-1, 0.24, -1.25 + s(8, 0.16), -0.1 + c(8, 0.36), 0.14 + s(4, 0.03)); break;
      case 'couronne': met(-2.2 + s(2.2, 0.35), 0.26, -1.35 + s(4.4, 0.3), -0.3 + c(2.2, 0.16), 0.04 - s(2.2, 0.07), s(1.1, 0.14)); break;
      case 'vanne': met(-1.3 + c(3, 0.14), 0.16 + s(3, 0.48), -1.3 - c(3, 0.14), -0.16 + s(3, 0.48), 0.08, s(3, 0.1)); break;
      case 'enroule': met(-1.1 + s(5, 0.5), 0.12, -1.1 + c(5, 0.5), -0.12, 0.08); break;
      case 'cloue': met(-0.95, 0.32, -1.1 - Math.abs(sin(u * 4.6)) * 0.95 * k, -0.12, 0.14); break;
      case 'emballe': met(-1.05, -0.2 + s(3.4, 0.5), -1.05, 0.2 - s(3.4, 0.5), 0.15, s(1.7, 0.14)); break;
      case 'marteau': met(-1.5 + s(10, 0.8), 0.12, -0.5, -0.12, 0.08); break;
      case 'pelle': met(-0.9 + s(4, 0.45), 0.25, -0.9 + s(4, 0.45), -0.12, 0.18 - s(4, 0.16), c(2, 0.18)); break;
      case 'salut': met(-2.7 + s(8, 0.25), -0.15, -0.1, -0.12); break;
      case 'porte': o.pas = s(9, 0.6); met(-1.35, 0.12, -1.35, -0.12, -0.05); break;
      case 'marche': { const w = s(9, 1); o.pas = w * 0.6; o.bob = Math.abs(c(9, 1)) * 0.05; met(w * 0.6, 0.12, -w * 0.6, -0.12); break; }
      default: switch (n % 5) {                                                            // personne n'attend au garde-à-vous
        case 0: met(-1 + s(1.2, 0.05), 0.75, -0.9 - s(1.2, 0.05), -0.75, -0.03, s(0.5, 0.2)); break;                                    // bras croisés
        case 1: { const e = creneau(u, 7, 2.4) * k; met(0.15, -0.5, -0.1 - 2.4 * e, -0.12 - 0.2 * e, 0, s(0.45, 0.35)); break; }        // main sur la hanche, puis au casque
        case 2: met(-1.25, 0.45, -1.15 + s(3.1, 0.14), -0.42 + s(6.3, 0.07), 0.12); o.tete = s(0.6, 0.3); break;                        // note sur son carnet
        case 3: { const e = creneau(u, 8, 3) * k; met(-2.7 * e, 0.12 - 0.3 * e, -2.7 * e, -0.12 + 0.3 * e, -0.1 * e, s(0.6, 0.12)); break; }   // s'étire
        default: met(0.5 + s(1.1, 0.06), 0.3, 0.5 - s(1.1, 0.06), -0.3, 0.04, s(0.7, 0.4));                                             // mains dans le dos, regarde la chaîne
      }
    }
    if (n % 2 && geste !== 'marche' && geste !== 'repos') { [o.g, o.d] = [[o.d[0], -o.d[1]], [o.g[0], -o.g[1]]]; o.tourne = -o.tourne; }        // une personne sur deux est gauchère
    return o;
  };
  const metier = (spec, actif) => !actif ? 'repos' : spec.hidden ? 'pelle' : METIERS[spec.id];

  // Le store d'une cabine du banc d'essai : 1 fermé. Baissé pendant l'essai seulement, relevé pour laisser entrer et sortir la cuvette.
  const STORE = { avant: 0.82, large: 1.64, haut: 3, bas: 0.5, temps: 8 };
  const store = (it, tick, calme) => { if (!it || it.phase !== P.WORK) return 0; const q = Math.min(tick - it.since, it.until - tick) / STORE.temps; return calme ? q > 0 ? 1 : 0 : clamp(q, 0, 1); };

  // Le fourgon du plombier : il arrive par la route, se gare, repart par la route. Une offre reprise d'une sauvegarde le trouve déjà garé.
  const G = TF.yard.guest, arc = R => Array.from({ length: 11 }, (_, k) => { const a = k / 10 * Math.PI / 2; return [-34 - R * cos(a), -42 + R * sin(a)]; });
  const VIENT = new Line([[-56.4, -78], ...arc(22.4), [G, -19.6], [G, -4.4]], 2.4), RECULE = new Line([[G, -4.4], [G, -7.6]]), PART = new Line([[G, -7.6], [G, -5], [-18.4, -5], [-18.4, -16.5], [-26, -16.5], ...arc(25.5).reverse(), [-59.5, -78]], 2.4);
  class Visite {
    constructor(present) { this.etat = present ? 'la' : ''; this.d = 0; this.depuis = 9; }
    // libre(x, z) : personne à moins de quatre mètres de ce point. Le fourgon s'arrête plutôt que de couper la route.
    avancer(dt, present, libre) {
      this.depuis += dt;
      if (!this.etat) { if (present && libre(-56.4, -78) && libre(-56.4, -73)) { this.etat = 'vient'; this.d = 0; } return; }
      if (this.etat === 'la') { if (!present && this.depuis > 1 && [[G, -10], [-18.4, -6], [-18.4, -11.6]].every(p => libre(...p))) { this.etat = 'recule'; this.d = 0; } return; }
      const l = { vient: VIENT, recule: RECULE, part: PART }[this.etat], reste = l.length - this.d, v = this.etat === 'recule' ? 2.5 : this.etat === 'vient' ? Math.min(10, 1 + reste * 0.9) : Math.min(11, 2 + this.d * 0.7);
      const q = l.at(this.d), e = l.at(Math.min(l.length, this.d + 4.4)); if (this.etat !== 'recule' && reste > 5 && !libre(e.x + q.dx * 0.4, e.z + q.dz * 0.4)) return;
      this.d += v * dt; if (this.d < l.length) return;
      this.d = 0; this.depuis = 0; this.etat = { vient: 'la', recule: 'part', part: '' }[this.etat];
    }
    pose() {
      if (!this.etat) return null; if (this.etat === 'la') return { x: G, z: -4.4, dx: 0, dz: 1 };
      const q = { vient: VIENT, recule: RECULE, part: PART }[this.etat].at(this.d), s = this.etat === 'recule' ? -1 : 1; return { x: q.x, z: q.z, dx: q.dx * s, dz: q.dz * s };
    }
  }
  // La composition du paysage : bois serrés, lisières de buissons, clairières fleuries, rochers groupés. a : le tirage, b : lequel des deux arbres.
  const pente = (x, a, b) => { const q = clamp((x - a) / (b - a), 0, 1); return q * q * (3 - 2 * q); };
  const plante = (x, z, a, b) => {
    const bois = sin(x * 0.11 + 1.3) + sin(z * 0.13 - 0.7) + sin((x + z) * 0.07), foret = pente(bois, -0.1, 0.9), lisiere = Math.max(0, 1 - Math.abs(bois + 0.05) / 0.75), pre = (1 - foret) * pente(sin(x * 0.31) + sin(z * 0.27 + 1), 0.35, 0.9), roc = pente(sin(x * 0.23 + 4) + sin(z * 0.19 + 2), 1.25, 1.6);
    const A = 0.05 + 0.75 * foret, B = A + 0.05 + 0.36 * lisiere, F = B + 0.03 + 0.5 * pre * (1 - lisiere), R = F + 0.35 * roc; return a < A ? b < 0.55 ? 'arbreA' : 'arbreB' : a < B ? 'buisson' : a < F ? 'fleur' : a < R ? 'rocher' : '';
  };
  TF.gestes = { plante, pose, metier, store, STORE, Visite };
})(globalThis.TF = globalThis.TF || {});
