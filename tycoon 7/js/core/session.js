// La ville entière avance ici, 30 fois par seconde, affichée ou non.
// Règles reprises de Core/ParkSession : un piéton n'en bloque jamais un autre, une place
// promise appartient toujours à quelqu'un, un devis n'est payé qu'une fois.
(function (T) {
  'use strict';
  const S = T.SITE, R = T.Reseau, P = T.Portefeuille, HZ = 30, TRANCHES = 12, TRANCHE = 10 * HZ;
  const PAS = S.marche / HZ, ECART = 1.3;
  const IDX = {}; S.lieux.forEach((l, i) => IDX[l.id] = i);
  const AGENCE = IDX.agence, NOTAIRE = IDX.notaire, GARAGE = IDX.garage;
  const BIENS = S.lieux.map((l, i) => l.role === 'bien' ? i : -1).filter(i => i >= 0);
  const BUREAU = i => ({ x: [-1, -3.3, 1.3, -5.6, 3.6][i], z: 2.1, client: 4.1 });
  const FILES = { agence: [-6.2, 5.6, 5, 5.6, 5, 12], notaire: [11, 2.5, 11, 5.3, 15.3, 5.3, 15.3, -14] };
  const PLACES = 12;                                 // familles qui tiennent dans la file dessinée, sans se superposer
  // Circulation. Un véhicule est une suite de disques : rayon, puis distance du centre au disque de tête.
  const GABARIT = { car: [1.2, 3.8], camion: [1.05, 1.9], tele: [1.05, 1.5] }, AUTO = [.9, 1.2], MAILLE = .9, JEU = .15, FAMILLE = .6;
  const PATIENCE_AUTO = 12 * HZ, PATIENCE_PIED = 20 * HZ;   // au-delà, on passe avant ceux qui ne sont pas encore engagés
  const PATIENCE = c => 95 + c.air % 31;            // secondes de file acceptées : propres à chaque famille, fixées à son arrivée
  const PORTE = 18, ENTREE = -50;                    // pas pour fermer la portière ; d'où arrive la toute première voiture
  const ticks = s => Math.max(1, Math.round(s * HZ));
  const inverse = p => { const r = []; for (let i = p.length - 2; i >= 0; i -= 2) r.push(p[i], p[i + 1]); return r; };
  const o = {};

  class Session {
    constructor(etat, graine) {
      this.e = etat || Session.neuf();
      if (graine) this.e.graine = graine;
      this.ecouteurs = [];
      this.illimite = false; this.vitrine = false;
      this.offert = null; this.circulation();
      if (etat) this.verifier(); else this.preparer();
      this.compter();
    }

    static neuf() {
      const e = {
        schema: S.schema, site: S.id, nom: '', tic: 0, pieces: S.depart, gagne: 0, vu: 0, numero: 1, graine: 2463534242,
        ventes: 0, visites: 0, perdus: 0, complets: 0, ville: 0, quartiers: 1, objectif: 0, parking: 1, parkingFin: 0,
        note: .5, equipe: 1, honoraires: 1, boost: 0, prochaine: 8, passage: 360, revenus: new Array(TRANCHES).fill(0),
        lieux: S.lieux.map(l => ({ id: l.id, niveau: l.ouvert ? 1 : 0, a: 1, b: 1, fin: 0, debut: 0, ventes: 0, recettes: 0 })),
        unites: S.lieux.map(l => l.role === 'bien' && l.ouvert ? l.niveaux[0] : null).map(n => n ? Array.from({ length: n.places }, () => Session.unite()) : []),
        clients: [], agents: [], vehicules: [], bureaux: [{ agent: 0, client: 0 }], signatures: [0], car: null,
        portefeuille: P.neuf()
      };
      return e;
    }
    static unite() { return { e: 'libre', client: 0, depuis: 0, fin: 0, camion: 0 }; }

    // Une ville neuve ouvre prête et vide : la conseillère est à son bureau, personne n'est encore arrivé.
    preparer() {
      const e = this.e; this.embaucher(); this.flotte();
      const a = e.agents[0], w = BUREAU(0); a.ph = 'bureau'; a.bureau = 0; a.x = w.x; a.z = w.z; e.bureaux[0].agent = a.id;
    }
    // La vitrine « tout au maximum » montre au contraire une ville déjà pleine de monde.
    peupler() {
      const e = this.e; this.embaucher(); this.muet = true;
      for (let i = 150 * HZ; i > 0; i--) this.pas();
      this.muet = false; e.revenus.fill(0);
      for (const l of e.lieux) l.ventes = l.recettes = 0;
    }

    // Tout construit, pour regarder la fin du jeu. Jamais enregistré.
    static complete(modele) {
      const e = Session.neuf();
      Object.assign(e, { quartiers: 4, parking: 10, equipe: S.lieux[AGENCE].equipe.length + 1, honoraires: 5, objectif: S.objectifs.length, note: .95, nom: modele ? modele.nom : '', ville: modele ? modele.ville : 0 });
      if (modele) { e.portefeuille.couleurs = modele.portefeuille.couleurs.slice(); e.portefeuille.couleur = modele.portefeuille.couleur; }
      S.lieux.forEach((l, i) => {
        const s = e.lieux[i];
        s.niveau = l.niveaux.length; s.a = s.b = 5;
        if (l.role === 'bien') e.unites[i] = Array.from({ length: l.niveaux[4].places }, () => Session.unite());
      });
      e.bureaux = Array.from({ length: 5 }, () => ({ agent: 0, client: 0 })); e.signatures = [0, 0, 0, 0, 0];
      const s = Object.create(Session.prototype);
      Object.assign(s, { e, ecouteurs: [], illimite: true, vitrine: true, offert: null }); s.circulation();
      s.flotte(); s.peupler(); s.compter();
      return s;
    }

    verifier() {
      const e = this.e, faux = (ok, quoi) => { if (!ok) throw new Error('Sauvegarde incompatible · ' + quoi); };
      const n = (v, a, b) => Number.isFinite(v) && v >= a && v <= b;
      faux(e.schema === S.schema && e.site === S.id, 'version');
      faux(n(e.tic, 0, 1e12) && n(e.pieces, 0, 1e18) && n(e.gagne, 0, 1e18) && e.graine > 0, 'compteurs');
      faux(n(e.quartiers, 1, S.quartiers.length) && n(e.parking, 1, 10) && n(e.equipe, 1, S.lieux[AGENCE].equipe.length + 1) && n(e.honoraires, 1, 5), 'domaine');
      faux(Array.isArray(e.lieux) && e.lieux.length === S.lieux.length && e.unites.length === S.lieux.length && e.revenus.length === TRANCHES, 'contenu');
      e.lieux.forEach((s, i) => {
        const l = S.lieux[i];
        faux(s.id === l.id && n(s.niveau, 0, l.niveaux.length) && n(s.a, 1, 5) && n(s.b, 1, 5), l.nom);
        if (l.role === 'bien') faux(e.unites[i].length === (s.niveau ? l.niveaux[s.niveau - 1].places : 0), 'biens de ' + l.nom);
      });
      P.valider(e.portefeuille);
      for (const c of e.clients) c.att = c.att || 0;     // absents des parties écrites avant le 31 décembre 2026
      for (const a of e.agents) a.att = a.att || 0;
      for (const v of e.vehicules) { v.pret = v.pret || 0; v.gene = v.gene || 0; }
      faux(e.agents.length <= e.equipe && e.bureaux.length === S.lieux[AGENCE].niveaux[e.lieux[AGENCE].niveau - 1].bureaux, 'équipe');
      // Les promesses doivent être tenues par des personnes vivantes. Sinon la rue repart vide, la progression reste.
      const vivants = new Map(e.clients.map(c => [c.id, c])), equipe = new Map(e.agents.map(a => [a.id, a])), cars = new Map(e.vehicules.map(v => [v.id, v]));
      let sain = vivants.size === e.clients.length && equipe.size === e.agents.length && cars.size === e.vehicules.length;
      const promises = new Set();
      e.unites.forEach((us, i) => us.forEach((u, k) => { if (u.client) { promises.add(u.client); const c = vivants.get(u.client); if (!c || c.lieu !== i || c.unite !== k) sain = false; } }));
      for (const c of e.clients) {
        if (c.agent && !equipe.has(c.agent)) sain = false;
        if (c.voiture && !cars.has(c.voiture)) sain = false;
        if (c.place >= 0 && !cars.has(c.auto)) sain = false;
        // Une famille qui revient sans acheter ne retient plus de bien : c'est normal, sa voiture la ramène.
        const revient = c.ph === 'retourVoiture' || c.ph === 'trajet' && cars.has(c.voiture) && cars.get(c.voiture).retour;
        if (c.lieu >= 0 && !c.vente && !revient && !promises.has(c.id)) sain = false;
        if (c.pts && c.pts.some(v => !Number.isFinite(v))) sain = false;
      }
      if (!sain) this.vider();
    }
    vider() {
      const e = this.e;
      e.clients = []; e.agents = []; e.vehicules = []; e.car = null;
      e.bureaux.forEach(b => { b.agent = b.client = 0; }); e.signatures.fill(0);
      e.unites.forEach(us => us.forEach(u => { if (u.client) Object.assign(u, Session.unite()); u.camion = 0; }));
      this.embaucher(); this.flotte();
    }

    ecouter(f) { this.ecouteurs.push(f); }
    dire(type, d) { if (this.muet) return; for (const f of this.ecouteurs) f(type, d || {}); }
    hasard() { let x = this.e.graine; x ^= x << 13; x ^= x >>> 17; x ^= x << 5; this.e.graine = x >>> 0 || 1; return (this.e.graine & 0xffffff) / 0x1000000; }

    // ---------------------------------------------------------------- un pas
    pas() {
      const e = this.e;
      e.tic++;
      if (e.tic % TRANCHE === 0) e.revenus[(e.tic / TRANCHE) % TRANCHES] = 0;
      this.arrivees();
      this.travaux();
      this.guichets();
      this.rouler();
      for (let i = 0; i < e.clients.length;) if (this.avancer(e.clients[i])) i++; else e.clients.splice(i, 1);
      for (const a of e.agents) this.agent(a);
      this.biens();
      if (e.car) this.autocar();
      if (e.tic % HZ === 0) this.objectifs();
      if (e.tic % (120 * HZ) === 0) P.echantillon(e.portefeuille, this.parMinute, this.plancher);
    }

    get attrait() { let a = 0; this.e.lieux.forEach((s, i) => { if (s.niveau) a += S.lieux[i].attrait * (1 + .15 * (s.niveau - 1)); }); return a; }
    get demande() { return 2.9 * (1 + .17 * this.attrait) * (.6 + .5 * this.e.note); }     // familles par minute

    arrivees() {
      const e = this.e;
      if (e.tic >= e.passage) {                      // la circulation du boulevard, sans arrêt
        const p = e.vehicules.filter(v => v.t === 'passage').length < 5 && R.passer(this.hasard() < .5 ? -1 : 1), libre = !p || this.entreeLibre(p);
        if (p && libre) this.vehicule('passage', [[p, 0]]);
        e.passage = e.tic + (libre ? ticks(5 + this.hasard() * 11) : HZ);
      }
      if (e.tic < e.prochaine) return;
      const place = this.placeLibre(), presque = this.garees() >= S.parking.places[e.parking - 1] * .8;      // presque plein : on vient moins souvent
      e.prochaine = e.tic + ticks(60 / this.demande * (.65 + .7 * this.hasard()) * (presque ? 1.25 : 1));
      if (place < 0) { e.complets++; return; }
      // Un autocar arrêté passe d'abord : les familles en voiture patientent tant qu'il n'a pas vidé ses places.
      if (this.attendus() >= (!e.car || !e.car.arrive ? this.attenteMax : e.car.reste > 0 ? this.fileMax : this.attenteCar)) return;
      const p = R.garer(place, e.parking);
      if (!this.entreeLibre(p)) { e.prochaine = e.tic + 12; return; }
      const v = this.vehicule('client', [[p, 0]]);
      v.place = place;
      if (e.tic < HZ) { while (v.x < ENTREE) { v.s++; this.poser(v); } v.v = 8.5; }      // la toute première voiture entre aussitôt à l'écran
    }
    // Personne n'apparaît sur un véhicule qui vient d'entrer.
    entreeLibre(p) { return !this.e.vehicules.some(v => v.ph === 'route' && (v.x - p[0]) * (v.x - p[0]) + (v.z - p[1]) * (v.z - p[1]) < 200); }
    garees() { let n = 0; for (const v of this.e.vehicules) if (v.t === 'client' && v.place >= 0) n++; return n; }
    // Le parking se remplit par rangées continues, depuis l'entrée. Le numéro d'une place ne change jamais : une voiture garée ne bouge pas.
    placeLibre() {
      const pris = new Set(this.e.vehicules.filter(v => v.t === 'client' && v.place >= 0).map(v => v.place));
      for (const i of R.rangees(S.parking.places[this.e.parking - 1])) if (!pris.has(i)) return i;
      return -1;
    }
    attendus() { let n = 0; for (const c of this.e.clients) if (c.ph === 'venir' || c.ph === 'rang' || c.ph === 'file') n++; for (const v of this.e.vehicules) if (v.t === 'client' && v.ph === 'route' && !v.sort) n++; return n; }
    get attenteMax() { return this.fileMax + this.e.lieux[AGENCE].niveau * 2; }
    get attenteCar() { return Math.min(this.attenteMax, PLACES); }
    get fileMax() { return S.lieux[AGENCE].niveaux[this.e.lieux[AGENCE].niveau - 1].file; }

    famille(place, auto) {
      const e = this.e, h = this.hasard(), c = {
        id: e.numero++, n: h < .3 ? 1 : h < .72 ? 2 : 3, air: Math.floor(this.hasard() * 1e6), place, auto, ph: 'venir', pts: null, s: 0, jusqua: 0,
        depuis: e.tic, rang: 0, lieu: -1, unite: -1, agent: 0, voiture: 0, quai: -1, vente: false, bonus: 1, humeur: 0, att: 0
      };
      e.clients.push(c);
      return c;
    }

    // ---------------------------------------------------------------- véhicules
    vehicule(t, legs) {
      const v = { id: this.e.numero++, t, legs, i: 0, s: 0, v: 0, ph: 'route', air: Math.floor(this.hasard() * 1e6), bloque: 0, force: 0, pret: 0, gene: 0 };
      this.poser(v); this.e.vehicules.push(v);
      return v;
    }
    poser(v) {
      const [p, r] = v.legs[v.i] || v.legs[v.legs.length - 1]; R.situer(p, v.s, o);
      v.x = o.x; v.z = o.z; v.dx = r ? -o.dx : o.dx; v.dz = r ? -o.dz : o.dz;
    }
    // ---------------------------------------------------------------- circulation
    // Chacun réserve ce qu'il lui faut pour s'arrêter ; un piéton engagé réserve la fin de sa traversée.
    // On n'avance que dans un espace libre : personne ne passe donc à travers personne.
    // Tout se recalcule à chaque pas à partir de l'état : rien de plus à sauver.
    circulation() { this.zones = []; this.nz = 0; this.pietons = []; this.np = 0; this.bords = []; this.nb = 0; this.marcheurs = []; this.nm = 0; this.pres = []; this.pres.n = []; }
    // Point du trajet à `m` mètres devant, prolongé tout droit au bout.
    devant(v, m, ou) {
      const p = v.legs[v.i][0], l = R.longueur(p), u = v.s + m;
      if (u <= l) R.situer(p, u, ou); else { R.situer(p, l, ou); ou.x += ou.dx * (u - l); ou.z += ou.dz * (u - l); }
      return ou;
    }
    // Disques occupés : la caisse, puis la distance d'arrêt (n), puis le chemin des prochaines secondes (m).
    // Une marche arrière réserve toute sa manœuvre : elle ne s'interrompt pas au milieu de l'allée.
    zone(v, z) {
      const [r, nez] = GABARIT[v.t] || AUTO, leg = v.legs[v.i], rec = leg[1], sx = rec ? -v.dx : v.dx, sz = rec ? -v.dz : v.dz, p = z.p;
      const reste = R.longueur(leg[0]) - v.s, bout = nez + (rec || !v.sort && v.t !== 'passage' ? reste : 1e9);
      const dur = rec ? bout : Math.min(bout, nez + v.v * v.v / 18 + .3), loin = Math.min(bout, dur + Math.max(v.v * 1.6, 8));
      let n = 0;
      for (let k = nez; k > 0; k -= MAILLE) { p[n++] = v.x - sx * k; p[n++] = v.z - sz * k; }
      for (let m = 0; m < dur; m += MAILLE) { this.devant(v, m, o); p[n++] = o.x; p[n++] = o.z; }
      this.devant(v, dur, o); p[n++] = o.x; p[n++] = o.z; z.n = n;
      for (let m = dur + MAILLE; m < loin; m += MAILLE) { this.devant(v, m, o); p[n++] = o.x; p[n++] = o.z; }
      z.m = n; z.v = v; z.r = r; z.x = v.x; z.z = v.z; z.portee = loin + nez + r; z.veut = v.pret; z.rang = v.t === 'passage' ? 0 : 1;
      z.presse = v.gene >= PATIENCE_AUTO || v.pret > 0;
      return z;
    }
    zoneNeuve() { return this.zones[this.nz] || (this.zones[this.nz] = { p: [], n: 0, m: 0 }); }
    touche(p, n, x, z, d) { d *= d; for (let i = 0; i < n; i += 2) { const ex = p[i] - x, ez = p[i + 1] - z; if (ex * ex + ez * ez < d) return true; } return false; }

    dedans(z, w, n, rayon) { for (let i = 0; i < z.n; i += 2) if (this.touche(w.p, n, z.p[i], z.p[i + 1], z.r + rayon + JEU)) return true; return false; }

    // Ceux qui marchent : les engagés réservent leur traversée, ceux qui attendent se rangent au bord.
    relever() {
      const e = this.e, q = e.quartiers; this.np = this.nb = this.nm = 0;
      for (const c of e.clients) if (c.pts) this.releverUn(c, c.agent ? 1.6 : 0, q);
      for (const a of e.agents) if (a.pts) this.releverUn(a, 0, q);
    }
    releverUn(c, avance, q) {
      R.situer(c.pts, c.s, o);
      const w = this.marcheurs[this.nm] || (this.marcheurs[this.nm] = {}); this.nm++; w.c = c; w.x = o.x; w.z = o.z; w.dx = o.dx; w.dz = o.dz;
      const k = R.coupes(c.pts, q); let i = 0;
      while (i < k.length && k[i + 1] + .9 < c.s) i += 2;
      if (i >= k.length) return;
      const engage = c.s >= k[i] - avance; let fin = k[i + 1];
      for (let j = i + 2; j < k.length && k[j] - avance <= c.s; j += 2) fin = k[j + 1];
      if (engage && c.att) fin = Math.min(fin, c.s);
      if (c.att) { const b = this.bords[this.nb] || (this.bords[this.nb] = {}); this.nb++; R.situer(c.pts, k[i], o); b.c = c; b.x = o.x; b.z = o.z; }
      if (!engage && !(c.att && this.e.tic - c.att >= PATIENCE_PIED)) return;
      const f = this.pietons[this.np] || (this.pietons[this.np] = { p: [] }); this.np++;
      f.n = 0; f.x = w.x; f.z = w.z; f.engage = engage;
      const a = Math.max(k[i] - avance, engage ? c.s - .9 : 0, 0); f.portee = fin - a + 4;
      for (let s = a; ; s += FAMILLE) { R.situer(c.pts, Math.min(s, fin), o); f.p[f.n++] = o.x; f.p[f.n++] = o.z; if (s >= fin) break; }
    }
    // Au bord : on attend si un véhicule n'a plus la place de s'arrêter. Ceux qui attendent font la queue.
    auBord(c, avance) {
      const k = R.coupes(c.pts, this.e.quartiers); let i = 0;
      while (i < k.length && k[i] - avance <= c.s) i += 2;
      if (i >= k.length) { c.att = 0; return false; }
      const d = k[i] - avance - .35 - c.s;
      if (d > 6) { c.att = 0; return false; }
      R.situer(c.pts, k[i], o); const bx = o.x, bz = o.z; let rang = 0;
      for (let j = 0; j < this.nb; j++) { const b = this.bords[j]; if (b.c !== c && b.c.att && (!c.att || b.c.att < c.att || b.c.att === c.att && b.c.id < c.id) && Math.abs(b.x - bx) + Math.abs(b.z - bz) < 1.5) rang++; }
      if (d > rang * 1.1) return false;
      // Devant le garage les voitures vont au pas : trois secondes suffisent, ensuite on contourne.
      R.situer(c.pts, k[i] + .1, o); if (c.att && this.e.tic - c.att > 3 * HZ && R.manoeuvre(o.x, o.z)) return false;
      const patient = c.att && this.e.tic - c.att >= PATIENCE_PIED, a = Math.max(0, k[i] - avance), f = k[i + 1];
      for (let j = 0; j < this.nz; j++) {
        const w = this.zones[j], n = w.presse && !patient ? w.m : w.veut ? 0 : w.n;
        if (i > 0 && this.touche(w.p, w.m, c.x, c.z, w.r + FAMILLE + JEU + .1)) continue;      // devant le garage, sur le chemin d'une voiture : on se dégage
        if (!n || Math.abs(w.x - bx) > w.portee + f - a + 2 || Math.abs(w.z - bz) > w.portee + f - a + 2) continue;
        for (let s = a; ; s += FAMILLE) {
          R.situer(c.pts, Math.min(s, f), o);
          if (this.touche(w.p, n, o.x, o.z, w.r + FAMILLE + JEU)) { if (!c.att) c.att = this.e.tic; return true; }
          if (s >= f) break;
        }
      }
      c.att = 0;
      return false;
    }
    // Deux familles sur le même chemin au même instant : celle de derrière laisse un pas d'écart, sans jamais s'arrêter.
    serre(c) {
      R.situer(c.pts, c.s, o); const { x, z, dx, dz } = o;
      for (let j = 0; j < this.nm; j++) {
        const w = this.marcheurs[j]; if (w.c === c || w.c.att || w.dx * dx + w.dz * dz < .8) continue;
        const ex = w.x - x, ez = w.z - z, d = ex * dx + ez * dz;
        if (d > 1.25 || d < 0 || Math.abs(ex * dz - ez * dx) > .5 || d < .01 && w.c.id > c.id) continue;
        return true;
      }
      return false;
    }

    // Deux chemins qui se croisent : celui qui est déjà sur le chemin de l'autre finit de passer.
    // Sinon le boulevard passe avant, puis le plus ancien. Personne ne s'arrête ainsi en travers.
    cede(z, w) {
      if (w.veut) return false;
      const moi = this.dedans(z, w, w.m, w.r), lui = this.dedans(w, z, z.m, z.r);
      return moi !== lui ? lui : !moi && (w.rang < z.rang || w.rang === z.rang && w.v.id < z.v.id);
    }

    // Prêt à quitter une place : on part quand la manœuvre est libre d'un bout à l'autre.
    // Après douze secondes la place est réservée : ceux qui arrivent s'arrêtent avant, les piétons aussi.
    partir(v, z) {
      const [r, nez] = GABARIT[v.t] || AUTO, vieux = this.e.tic - v.pret >= PATIENCE_AUTO, bout = v.legs[0][1] ? R.longueur(v.legs[0][0]) : 9;
      for (let m = 0; ; m += MAILLE) {
        this.devant(v, Math.min(m, bout) + nez, o);
        for (let j = 0; j < this.nz; j++) {
          const w = this.zones[j]; if (w === z || w.veut && (w.veut > v.pret || w.veut === v.pret && w.v.id > v.id)) continue;
          if (this.touche(w.p, vieux ? w.n : w.m, o.x, o.z, r + w.r + JEU)) return false;
        }
        for (let j = 0; j < this.np; j++) { const f = this.pietons[j]; if ((f.engage || !vieux) && this.touche(f.p, f.n, o.x, o.z, r + FAMILLE + JEU)) return false; }
        if (m >= bout) return true;
      }
    }
    rouler() {
      const e = this.e, vs = e.vehicules, travaux = e.parkingFin && e.tic >= e.parkingFin, pres = this.pres;
      this.relever(); this.nz = 0;
      for (const v of vs) if (v.ph === 'route' && (!v.pret || e.tic - v.pret >= PATIENCE_AUTO)) { this.zone(v, this.zoneNeuve()); this.nz++; }
      for (let i = 0; i < vs.length; i++) {
        const v = vs[i];
        if (v.ph !== 'route') continue;
        let z = null; for (let j = 0; j < this.nz; j++) if (this.zones[j].v === v) { z = this.zones[j]; break; }
        if (v.pret) {
          if (v.t !== 'camion' && v.t !== 'tele' && e.tic - v.pret < PORTE || !this.partir(v, z)) continue;
          v.pret = 0; if (v.t === 'client') v.liberer = e.tic + 90;
          if (!z) { z = this.zoneNeuve(); this.nz++; }
          this.zone(v, z);
        }
        const [pts, rec] = v.legs[v.i], l = R.longueur(pts), reste = l - v.s, sx = rec ? -v.dx : v.dx, sz = rec ? -v.dz : v.dz;
        let but = rec ? 2.6 : Math.abs(v.x) > 66 ? 12 : v.t === 'agence' ? this.allure : v.t === 'client' ? 8.5 : 8;
        const fin = v.i === v.legs.length - 1 && !v.sort;
        if (travaux && v.t === 'client' && !v.sort && v.x < -46 && v.x > -60) but = Math.min(but, Math.max(0, (-47 - v.x) * .6));   // attend l'ouverture du parking
        if (fin) but = Math.min(but, Math.max(.8, Math.sqrt(2 * 4 * reste)));
        // dans un virage on ralentit
        R.situer(pts, v.s + 3.5, o);
        const vir = (rec ? -1 : 1) * (o.dx * v.dx + o.dz * v.dz);
        if (vir < .97) but = Math.min(but, 4.4);
        // jusqu'où la voie est-elle libre ?
        const [r, nez] = GABARIT[v.t] || AUTO, vise = Math.min(but, v.v + 1), loin = vise * vise / 7.2 + MAILLE;
        let np = 0, frein = 0; const jeu = v.bloque > 45 ? JEU - .4 : JEU;   // à l'arrêt depuis un moment : on se faufile
                                  // frein : 1 un piéton, 2 un véhicule
        if (v.force > 0) v.force--;
        else for (let j = 0; j < this.nz; j++) {
          const w = this.zones[j], d = w.portee + loin + nez + r + 1;
          if (w.v === v || Math.abs(w.x - v.x) > d || Math.abs(w.z - v.z) > d) continue;
          if (w.veut && this.dedans(z, w, w.n, w.r)) continue;   // déjà dans la place demandée : on en sort
          pres[np] = w; pres.n[np++] = this.cede(z, w) ? w.m : w.n;
        }
        const nv = np, scan = rec || fin ? Math.min(loin, reste) : loin;
        for (let j = 0; j < this.np; j++) { const f = this.pietons[j], d = f.portee + loin + nez + r + 1; if (Math.abs(f.x - v.x) < d && Math.abs(f.z - v.z) < d && (f.engage || !this.dedans(z, f, f.n, FAMILLE))) pres[np++] = f; }
        let libre = loin;
        for (let m = 0; m <= scan && np && !frein; m += MAILLE) {
          this.devant(v, m + nez, o);
          for (let j = 0; j < np; j++) {
            const w = pres[j]; if (!w) continue;
            const auto = j < nv, d = r + (auto ? jeu + w.r : JEU + FAMILLE), n = auto && m > 0 ? pres.n[j] : w.n;
            if (!this.touche(w.p, n, o.x, o.z, m > 0 ? d : r + (auto ? w.r : FAMILLE) - .3)) continue;
            // déjà l'un dans l'autre : celui qui est derrière attend, l'autre s'en va
            if (m === 0 && (auto ? (w.x - v.x) * sx + (w.z - v.z) * sz < .01 && w.v.id > v.id || (w.x - v.x) * sx + (w.z - v.z) * sz < -.01 : false)) { pres[j] = null; continue; }
            frein = auto ? 2 : 1; libre = Math.max(0, m - MAILLE); break;
          }
        }
        if (frein) but = Math.min(but, libre <= 0 ? 0 : Math.sqrt(10 * libre) * .85);
        if (but < .25 && v.v < .3) { if (frein === 1) v.gene++; else if (frein === 2 && ++v.bloque > 8 * HZ) { v.bloque = 0; v.force = 45; } } else if (v.v > 1) v.bloque = v.gene = 0;
        v.v = but > v.v ? Math.min(but, v.v + 4.5 / HZ) : Math.max(but, v.v - 9 / HZ);
        v.s += v.v / HZ;
        if (v.s >= l - .02) {
          if (v.i < v.legs.length - 1) { v.i++; v.s = 0; v.v = rec ? 0 : v.v; }
          else { v.s = l; v.v = 0; this.poser(v); z.n = z.m = 0; this.arrive(v); continue; }
        }
        this.poser(v); this.zone(v, z);
      }
      for (let i = vs.length - 1; i >= 0; i--) if (vs[i].ph === 'parti') vs.splice(i, 1);
    }
    // Un véhicule garé repart : il attend que sa manœuvre soit libre.
    lancer(v, legs) { v.legs = legs; v.i = 0; v.s = 0; v.v = 0; v.ph = 'route'; v.pret = this.e.tic; }
    arrive(v) {
      const e = this.e;
      if (v.sort || v.t === 'passage') { v.ph = 'parti'; return; }
      v.ph = 'range';
      if (v.t === 'client') {
        const c = this.famille(v.place, v.id), d = R.descendre(v.place);
        c.pts = d.concat(R.pieton(R.PORTES.traversee, R.PORTES.agence, e.quartiers).slice(2)); c.s = 0;
      } else if (v.t === 'agence') {
        const c = e.clients.find(k => k.voiture === v.id);
        if (v.retour) {
          v.retour = false; v.ph = 'range';
          if (c) this.descendreGarage(c, v);
        } else if (c) {
          const l = S.lieux[c.lieu], u = l.unites[c.unite], q = l.quais[c.quai];
          c.ph = 'approche'; c.pts = R.pieton(q.pied, u.trottoir, e.quartiers).concat(...(u.via || []), u.porte); c.s = 0;
        }
      } else if (v.t === 'camion') { v.ph = 'decharge'; v.fin = e.tic + ticks(7); }
      else if (v.t === 'car') { e.car.arrive = true; e.car.suivant = e.tic + 15; }
      else if (v.t === 'tele') this.dire('tele');
    }
    // Portière d'un véhicule garé : ouverte tant que quelqu'un en descend ou y monte, fermée avant de rouler.
    portiere(v) {
      if (v.ph === 'route' || v.ph === 'parti') return false;
      for (const c of this.e.clients) {
        if (!c.pts) continue;
        const sort = c.s < 2.4, monte = R.longueur(c.pts) - c.s < 2.4;
        if (v.t === 'client') { if (c.auto === v.id && (c.ph === 'venir' && sort || c.ph === 'reprise' && monte)) return true; }
        else if (v.t === 'car') { if (c.place === -2 && (c.ph === 'venir' && sort || c.ph === 'reprise' && monte)) return true; }
        else if (c.voiture === v.id && (c.ph === 'approche' && sort || (c.ph === 'versVoiture' || c.ph === 'retourVoiture') && monte)) return true;
      }
      return false;
    }
    flotte() {
      const e = this.e, n = e.lieux[GARAGE].niveau ? S.lieux[GARAGE].niveaux[e.lieux[GARAGE].niveau - 1].voitures : 0;
      let k = e.vehicules.filter(v => v.t === 'agence').length;
      for (; k < n; k++) { const b = R.BOX(k), v = this.vehicule('agence', [[[b.x - .01, b.z, b.x, b.z], 0]]); v.ph = 'range'; v.box = k; v.s = .01; this.poser(v); }
    }

    // ---------------------------------------------------------------- clients
    avancer(c) {
      const e = this.e;
      if (c.pts) {
        if (this.auBord(c, c.agent ? 1.6 : 0)) return true;
        c.s += (c.ph === 'reprise' ? PAS * 1.08 : PAS) * (this.serre(c) ? .7 : 1);
        const l = R.longueur(c.pts);
        R.situer(c.pts, c.s, o); c.x = o.x; c.z = o.z;
        if (c.s < l) return true;
        c.s = l; c.pts = null;
        return this.etape(c);
      }
      switch (c.ph) {
        case 'file': case 'fileNotaire': {
          const but = this.rang(c) * ECART;
          if (c.s > but) c.s = Math.max(but, c.s - PAS * .8);
          R.situer(FILES[c.ph === 'file' ? 'agence' : 'notaire'], c.s, o); c.x = o.x; c.z = o.z;
          if (c.ph === 'file' && e.tic - c.depuis > ticks(PATIENCE(c))) { this.decevoir(c); return true; }
          return true;
        }
        case 'bureau': if (e.tic >= c.jusqua) this.partirVisiter(c); return true;
        case 'visite': if (e.tic >= c.jusqua) this.decider(c); return true;
        case 'doute': if (e.tic >= c.jusqua) { c.humeur = 0; this.finVisite(c, false); } return true;
        case 'signe': if (e.tic >= c.jusqua) this.signer(c); return true;
        case 'reprise': return this.etape(c);
      }
      return true;
    }
    // Le rang compte aussi ceux qui marchent encore vers leur place : personne ne se superpose.
    rang(c) {
      const n = c.ph === 'fileNotaire' || c.ph === 'rangNotaire'; let r = 0;
      for (const d of this.e.clients) if (d.rang < c.rang && (n ? d.ph === 'fileNotaire' || d.ph === 'rangNotaire' : d.ph === 'file' || d.ph === 'rang')) r++;
      return r;
    }
    // Le trajet en cours vient de finir : que fait-on ici ?
    etape(c) {
      const e = this.e;
      switch (c.ph) {
        case 'venir': c.rang = e.numero++; c.ph = 'rang'; c.depuis = e.tic; this.verFile(c, 'agence'); return true;
        case 'rang': c.ph = 'file'; c.s = c.suite; return true;
        case 'verBureau': c.ph = 'bureau'; c.depuis = e.tic; c.jusqua = e.tic + ticks(S.lieux[AGENCE].secondes); return true;
        case 'versVoiture': {
          const v = e.vehicules.find(k => k.id === c.voiture), q = S.lieux[c.lieu].quais[c.quai], r = R.allerBien(v.box, q, e.quartiers);
          this.lancer(v, [[r.recul, 1], [r.route, 0]]); c.ph = 'trajet'; return true;
        }
        case 'approche': case 'marche': {
          c.ph = 'visite'; c.depuis = e.tic; c.jusqua = e.tic + ticks(S.lieux[c.lieu].visite); e.visites++; return true;
        }
        case 'retourVoiture': {
          const v = e.vehicules.find(k => k.id === c.voiture);
          this.lancer(v, [[R.rentrer(v.box, S.lieux[c.lieu].quais[c.quai], e.quartiers), 0]]); v.retour = true; c.ph = 'trajet';
          this.dire('demarre', { x: v.x, z: v.z });
          return true;
        }
        case 'versNotaire': c.rang = e.numero++; c.ph = 'rangNotaire'; this.verFile(c, 'notaire'); return true;
        case 'rangNotaire': c.ph = 'fileNotaire'; c.s = c.suite; return true;
        case 'entreNotaire': c.ph = 'signe'; c.depuis = e.tic; c.jusqua = e.tic + ticks(this.dureeNotaire()); return true;
        case 'reprise': {
          if (c.place === -2) { if (e.car) e.car.revenus++; return false; }
          const v = e.vehicules.find(k => k.id === c.auto);
          if (v && e.parkingFin && e.tic >= e.parkingFin) return true;      // une seconde de patience : l'enrobé sèche
          if (v) { this.lancer(v, [[R.reculer(v.place), 1], [R.quitter(v.place, e.parking), 0]]); v.sort = true; }
          return false;
        }
      }
      return true;
    }
    verFile(c, nom) {
      c.ph = nom === 'agence' ? 'rang' : 'rangNotaire';
      const de = nom === 'agence' ? R.PORTES.agence : R.PORTES.notaire;
      c.suite = Math.min(this.rang(c) * ECART, R.longueur(FILES[nom])); R.situer(FILES[nom], c.suite, o);
      c.pts = R.net([de[0], de[1], o.x, o.z]); c.s = 0;
    }

    // Qui est servi : une famille avance si un conseiller est au bureau et si un bien est libre.
    guichets() {
      const e = this.e;
      for (const v of e.vehicules) if (v.liberer && e.tic >= v.liberer) { v.place = -1; v.liberer = 0; }
      const tete = this.tete('file');
      if (tete && tete.s < .4) for (let i = 0; i < e.bureaux.length; i++) {
        const b = e.bureaux[i], a = b.agent && e.agents.find(k => k.id === b.agent);
        if (b.client || !a || a.ph !== 'bureau') continue;
        const [l, u] = this.choisir();
        if (l < 0) break;
        const w = BUREAU(i);
        Object.assign(e.unites[l][u], { e: 'reserve', client: tete.id, depuis: e.tic });
        tete.lieu = l; tete.unite = u; tete.agent = a.id; tete.bureau = i; b.client = tete.id;
        tete.ph = 'verBureau'; tete.pts = R.net([tete.x, tete.z, w.x, 4.9, w.x, w.client]); tete.s = 0;
        break;
      }
      const n = this.tete('fileNotaire');
      if (n && n.s < .4) for (let i = 0; i < e.signatures.length; i++) if (!e.signatures[i]) {
        e.signatures[i] = n.id; n.ph = 'entreNotaire'; n.pts = [n.x, n.z, 11, 1.5]; n.s = 0; break;
      }
    }
    tete(ph) { let t = null; for (const c of this.e.clients) if (c.ph === ph && (!t || c.rang < t.rang)) t = c; return t; }
    // Le bien libre dans l'ensemble le moins chargé, avec une préférence légère pour les plus beaux.
    choisir() {
      let mieux = -1, unite = -1, score = -9;
      for (const i of BIENS) {
        const us = this.e.unites[i];
        let libres = 0, k = -1;
        us.forEach((u, j) => { if (u.e === 'libre') { libres++; if (k < 0 || u.depuis < us[k].depuis) k = j; } });
        if (!libres) continue;
        const s = libres / us.length + .07 * Math.log(S.lieux[i].commission) + this.hasard() * .3;
        if (s > score) { score = s; mieux = i; unite = k; }
      }
      return [mieux, unite];
    }

    partirVisiter(c) {
      const e = this.e, l = S.lieux[c.lieu], u = l.unites[c.unite], a = e.agents.find(k => k.id === c.agent), w = BUREAU(c.bureau);
      e.bureaux[c.bureau] = { agent: 0, client: 0 };
      a.ph = 'suit'; a.client = c.id; a.pts = null; a.bureau = -1;
      const debut = [w.x, w.client, w.x, 4.75, ...R.PORTES.agenceSortie];
      const pied = R.pieton(R.PORTES.agenceSortie, u.trottoir, e.quartiers);
      const auto = R.longueur(pied) > 45 && this.voitureLibre(c.lieu);
      if (auto) {
        const [v, q] = auto, b = R.BOX(v.box);
        v.ph = 'attend'; c.voiture = v.id; c.quai = q; c.ph = 'versVoiture';
        c.pts = R.net(debut.concat(R.pieton(R.PORTES.agenceSortie, R.PORTES.garage, e.quartiers).slice(2), [-15.2, b.z, -14.2, b.z + .9]));
      } else { c.ph = 'marche'; c.pts = R.net(debut.concat(pied.slice(2), ...(u.via || []), u.porte)); }
      c.s = 0;
    }
    voitureLibre(l) {
      const e = this.e, v = e.vehicules.find(k => k.t === 'agence' && k.ph === 'range' && !e.clients.some(c => c.voiture === k.id));
      if (!v) return null;
      const q = this.quaiLibre(l);
      return q < 0 || !R.allerBien(v.box, S.lieux[l].quais[q], e.quartiers) ? null : [v, q];
    }
    // Une place dont les voisines sont vides, sinon n'importe laquelle. Un camion attend une place sans voisin : il ne peut pas se glisser entre deux véhicules.
    quaiLibre(l, seul) {
      const e = this.e, n = S.lieux[l].quais.length, pris = i => i >= 0 && i < n && (e.clients.some(c => c.lieu === l && c.quai === i) || e.vehicules.some(v => v.t === 'camion' && v.lieu === l && v.quai === i));
      let secours = -1;
      for (let i = 0; i < n; i++) if (!pris(i)) { if (!pris(i - 1) && !pris(i + 1)) return i; if (secours < 0) secours = i; }
      return seul ? -1 : secours;
    }
    chance(i) { return Math.min(1, .6 + .09 * (this.e.lieux[i].a - 1)); }
    decider(c) {
      const e = this.e;
      if (e.ventes < 3 && e.ville === 0 || this.hasard() < this.chance(c.lieu)) { this.conclure(c); return; }
      // Une hésitation se rattrape : un appui dans la zone verte emporte la vente, mieux payée.
      c.ph = 'doute'; c.depuis = e.tic; c.jusqua = e.tic + ticks(7); c.zone = .2 + this.hasard() * .45;
      const u = S.lieux[c.lieu].unites[c.unite]; c.x = u.porte[0]; c.z = u.porte[1] + .8;
      this.dire('doute', { client: c });
    }
    aiguille(c, plus) { const t = ((this.e.tic + (plus || 0) - c.depuis) / 66) % 2; return t > 1 ? 2 - t : t; }
    negocier(id, plus) {
      const c = this.e.clients.find(k => k.id === id);
      if (!c || c.ph !== 'doute') return null;
      const a = this.aiguille(c, plus), ok = a >= c.zone - .035 && a <= c.zone + .285;
      if (ok) { c.bonus = 1.25; this.conclure(c); } else { c.humeur = -1; this.finVisite(c, false); }
      return ok;
    }
    conclure(c) {
      const e = this.e, u = e.unites[c.lieu][c.unite];
      c.vente = true; c.humeur = 1; u.e = 'vendu'; u.client = 0; u.depuis = e.tic; u.fin = e.tic + ticks(S.lieux[c.lieu].sejour); u.camion = 1;
      this.dire('coeur', { lieu: c.lieu, unite: c.unite });
      this.finVisite(c, true);
    }
    finVisite(c, vendu) {
      const e = this.e, l = S.lieux[c.lieu], u = l.unites[c.unite], a = e.agents.find(k => k.id === c.agent);
      if (!vendu) { Object.assign(e.unites[c.lieu][c.unite], { e: 'libre', client: 0, depuis: e.tic }); e.note = Math.max(.1, e.note - .006); }
      const sortie = [...u.porte].concat(...(u.via || []).slice().reverse(), u.trottoir);
      if (c.voiture) { c.ph = 'retourVoiture'; c.pts = R.net(sortie.concat(R.pieton(u.trottoir, l.quais[c.quai].pied, e.quartiers).slice(2))); }
      else {
        a.ph = 'retour'; a.client = 0; a.pts = R.net(sortie.concat(R.pieton(u.trottoir, R.PORTES.agencePorte, e.quartiers).slice(2), [5.1, -1])); a.s = 1.2;
        c.agent = 0; this.suite(c, sortie, u.trottoir);
      }
      c.s = 0;
    }
    suite(c, sortie, de) {                          // chez le notaire, ou retour à la voiture
      if (c.vente) { c.ph = 'versNotaire'; c.pts = R.net(sortie.concat(R.pieton(de, R.PORTES.notaire, this.e.quartiers).slice(2))); }
      else this.rentrerChezSoi(c, sortie, de);
    }
    rentrerChezSoi(c, sortie, de) {
      c.ph = 'reprise'; c.s = 0; c.lieu = -1; c.unite = -1; c.quai = -1;
      const q = this.e.quartiers;
      if (c.place === -2) c.pts = R.net(sortie.concat(R.pieton(de, R.PORTES.car, q).slice(2)));
      else c.pts = R.net(sortie.concat(R.pieton(de, R.PORTES.traversee, q).slice(2), inverse(R.descendre(c.place)).slice(2)));
    }
    descendreGarage(c, v) {
      const e = this.e, b = R.BOX(v.box), a = e.agents.find(k => k.id === c.agent), sortie = [-14.2, b.z + .9, -15.2, b.z, ...R.PORTES.garage];
      if (a) { a.ph = 'retour'; a.client = 0; a.s = 1.2; a.pts = R.net(sortie.concat(R.pieton(R.PORTES.garage, R.PORTES.agencePorte, e.quartiers).slice(2), [5.1, -1])); }
      c.voiture = 0; c.agent = 0; c.quai = -1; c.s = 0;
      this.suite(c, sortie, R.PORTES.garage);
    }
    decevoir(c) {
      const e = this.e;
      e.perdus++; e.note = Math.max(.1, e.note - .035); c.humeur = -1;
      this.rentrerChezSoi(c, [c.x, c.z, c.x, R.nord], [3.4, R.nord]);
      c.pts = R.net([c.x, c.z].concat(c.pts.slice(2)));
    }
    signer(c) {
      const e = this.e, i = c.lieu, gain = this.illimite && this.vitrine ? 0 : this.gain(this.commission(i) * c.bonus);
      e.signatures[e.signatures.indexOf(c.id)] = 0;
      e.pieces += gain; e.gagne += gain; e.ventes++; e.lieux[i].ventes++; e.lieux[i].recettes += gain;
      e.revenus[Math.floor(e.tic / TRANCHE) % TRANCHES] += e.boost > e.tic ? gain / 2 : gain;
      e.note += (1 - e.note) * .022;
      const u = c.unite;
      this.rentrerChezSoi(c, [9.6, 1.9, 9.2, 5.6, ...R.PORTES.notaireSortie], R.PORTES.notaireSortie);
      this.dire('vente', { lieu: i, unite: u, gain });
    }

    // ---------------------------------------------------------------- équipe
    embaucher() {
      const e = this.e;
      while (e.agents.length < e.equipe) e.agents.push({ id: e.numero++, ph: 'pause', pts: null, s: 0, client: 0, bureau: -1, air: Math.floor(this.hasard() * 1e6), x: -1, z: 1.4, att: 0 });
    }
    agent(a) {
      const e = this.e;
      if (a.pts) {
        if (this.auBord(a, 0)) return;
        a.s += PAS; R.situer(a.pts, a.s, o); a.x = o.x; a.z = o.z;
        if (a.s >= R.longueur(a.pts)) { a.pts = null; a.ph = a.ph === 'place' ? 'bureau' : 'pause'; }
        return;
      }
      if (a.ph !== 'pause') return;
      const i = e.bureaux.findIndex(b => !b.agent);
      if (i < 0) return;
      e.bureaux[i].agent = a.id; a.bureau = i; a.ph = 'place'; a.s = 0;
      a.pts = R.net([-1, 1.3, BUREAU(i).x, 1.6, BUREAU(i).x, BUREAU(i).z]);
    }

    // ---------------------------------------------------------------- biens et déménagements
    biens() {
      const e = this.e;
      let camions = 0;
      for (const v of e.vehicules) if (v.t === 'camion') {
        camions++;
        if (v.ph === 'decharge' && e.tic >= v.fin) { this.lancer(v, [[v.retour, 0]]); v.sort = true; v.quai = -1; }
      }
      for (const i of BIENS) {
        const us = e.unites[i];
        for (let k = 0; k < us.length; k++) {
          const u = us[k];
          if (u.e !== 'vendu') continue;
          if (u.camion && camions < 5) {
            const q = this.quaiLibre(i, true), r = q >= 0 && R.livrer(S.lieux[i].quais[q], e.quartiers);
            if (r && !this.entreeLibre(r.aller)) continue;
            if (r) { const v = this.vehicule('camion', [[r.aller, 0]]); v.retour = r.retour; v.lieu = i; v.quai = q; v.unite = k; camions++; }
            if (q >= 0) u.camion = 0;
          }
          if (e.tic >= u.fin) { Object.assign(u, Session.unite()); u.depuis = e.tic; this.dire('libre', { lieu: i, unite: k }); }
        }
      }
    }

    // ---------------------------------------------------------------- travaux
    travaux() {
      const e = this.e;
      for (let i = 0; i < e.lieux.length; i++) {
        const s = e.lieux[i];
        if (!s.fin || e.tic < s.fin) continue;
        s.fin = 0; s.niveau++;
        const n = S.lieux[i].niveaux[s.niveau - 1];
        if (S.lieux[i].role === 'bien') while (e.unites[i].length < n.places) { const u = Session.unite(); u.depuis = e.tic; e.unites[i].push(u); }
        if (i === AGENCE) while (e.bureaux.length < n.bureaux) e.bureaux.push({ agent: 0, client: 0 });
        if (i === NOTAIRE) while (e.signatures.length < n.bureaux) e.signatures.push(0);
        if (i === GARAGE) this.flotte();
        this.dire('ouvert', { lieu: i, neuf: s.niveau === 1 });
      }
      // Le parking s'étend quand plus personne n'y manœuvre. Ceux qui sont encore loin prennent la nouvelle entrée.
      if (e.parkingFin && e.tic >= e.parkingFin && !e.vehicules.some(v => v.t === 'client' && v.ph === 'route' && v.x > -46 && v.x < 40)) {
        e.parkingFin = 0; e.parking++; e.prochaine = Math.min(e.prochaine, e.tic + 10);
        for (const v of e.vehicules) if (v.t === 'client' && v.ph === 'route' && !v.sort) v.legs = [[R.garer(v.place, e.parking), 0]];
        this.dire('ouvert', { lieu: -1 });
      }
    }

    // Un chantier reste à 99 % jusqu'à l'ouverture réelle : le parking attend que plus aucune voiture n'y roule.
    avancee(i, plus = 0) { const e = this.e, s = i < 0 ? { fin: e.parkingFin, debut: e.parkingDebut } : e.lieux[i]; return !s.fin ? 1 : Math.max(0, Math.min(.99, (e.tic + plus - s.debut) / (s.fin - s.debut))); }
    attente(i) { const e = this.e; return i < 0 && e.parkingFin && e.tic >= e.parkingFin ? 'Voie occupée' : ''; }

    // ---------------------------------------------------------------- autocar « portes ouvertes »
    inviter() {
      const e = this.e;
      if (e.car) return false;
      const r = R.escale(-10), v = this.vehicule('car', [[r.aller, 0]]);
      e.car = { id: v.id, reste: P.GROUPE, revenus: 0, arrive: false, suivant: 0, retour: r.retour };
      return true;
    }
    autocar() {
      const e = this.e, k = e.car;
      if (!k.arrive) return;
      if (k.reste > 0) {
        if (e.tic < k.suivant || this.attendus() >= this.attenteCar) return;
        const c = this.famille(-2, 0);
        c.pts = R.pieton(R.PORTES.car, R.PORTES.agence, e.quartiers).slice(); c.s = 0;
        k.reste--; k.suivant = e.tic + ticks(1.6);
      } else if (k.revenus >= P.GROUPE) {
        const v = e.vehicules.find(w => w.id === k.id);
        if (v) { this.lancer(v, [[k.retour, 0]]); v.sort = true; }
        e.car = null;
      }
    }
    television(arrive) {
      const e = this.e, v = e.vehicules.find(k => k.t === 'tele' && !k.sort);
      if (arrive && !v) { const r = R.escale(12), w = this.vehicule('tele', [[r.aller, 0]]); w.apres = r.retour; }
      else if (!arrive && v && v.ph === 'range') { this.lancer(v, [[v.apres, 0]]); v.sort = true; }
    }

    // ---------------------------------------------------------------- économie
    commissionA(i, niveau, standing, honoraires) {
      return S.lieux[i].commission * (1 + .3 * (niveau - 1)) * (1 + .15 * (standing - 1)) * (1 + .08 * (honoraires - 1)) * (100 + this.e.ville * S.ville.gains) / 100;
    }
    commission(i) { const s = this.e.lieux[i]; return T.arrondi(this.commissionA(i, Math.max(1, s.niveau), s.b, this.e.honoraires)); }
    gain(v) { return T.arrondi(v) * (this.e.boost > this.e.tic ? 2 : 1); }
    dureeNotaire(v) { return S.lieux[NOTAIRE].secondes * (1 - .11 * ((v || this.e.lieux[NOTAIRE].a) - 1)); }
    // Voitures d'agence : 8 m/s au départ, 13 au dernier réglage du garage.
    allureA(a) { return 8 + 1.25 * (a - 1); }
    get allure() { return this.allureA(this.e.lieux[GARAGE].a); }
    get fenetre() { return Math.max(1, Math.min(this.e.tic, (TRANCHES - 1) * TRANCHE + this.e.tic % TRANCHE)) / (60 * HZ); }
    get parMinute() { return this.e.revenus.reduce((a, b) => a + b, 0) / this.fenetre; }
    get plancher() { return S.lieux[IDX.tilleuls].commission; }
    get minute() { return P.minute(this.e.portefeuille, this.parMinute, this.plancher); }
    get ouverts() { return this.e.lieux.filter(l => l.niveau > 0).length; }
    compter() { return { libres: BIENS.reduce((n, i) => n + this.e.unites[i].filter(u => u.e === 'libre').length, 0), total: BIENS.reduce((n, i) => n + this.e.unites[i].length, 0) }; }
    saison(prix, q) { return T.arrondi(prix * (100 + this.e.ville * S.ville.prix * q) / 100); }

    // quoi : niveau, a, b, equipe, honoraires, parking, quartier
    devis(quoi, i) {
      const e = this.e, l = S.lieux[i], s = e.lieux[i], d = (rang, prix, refus) => ({ quoi, i, rang, prix, refus: refus || (this.illimite || e.pieces >= prix ? '' : 'solde'), max: false });
      const fin = rang => ({ quoi, i, rang, prix: 0, refus: 'max', max: true });
      if (quoi === 'quartier') {
        if (i !== e.quartiers || i >= S.quartiers.length) return fin(e.quartiers);
        const q = S.quartiers[i];
        return d(e.quartiers, this.saison(q.prix, i), this.ouverts < q.ouverts ? 'ouverts' : '');
      }
      if (quoi === 'parking') return e.parking >= 10 ? fin(10) : d(e.parking, S.parking.prix[e.parking], e.parkingFin ? 'travaux' : '');
      if (quoi === 'equipe') return e.equipe > l.equipe.length ? fin(e.equipe) : d(e.equipe, l.equipe[e.equipe - 1]);
      if (quoi === 'honoraires') return e.honoraires > l.honoraires.length ? fin(e.honoraires) : d(e.honoraires, l.honoraires[e.honoraires - 1]);
      const liste = quoi === 'niveau' ? l.niveaux.map(n => n.prix) : quoi === 'a' ? [0].concat(l.deco || l.vitesse) : [0].concat(l.standing || []);
      const rang = quoi === 'niveau' ? s.niveau : s[quoi];
      if (rang >= liste.length) return fin(rang);
      return d(rang, this.saison(liste[rang], l.quartier), l.quartier >= e.quartiers ? 'quartier' : quoi === 'niveau' && s.fin ? 'travaux' : quoi !== 'niveau' && !s.niveau ? 'ferme' : '');
    }
    // Le devis est recalculé au moment de l'appui : deux appuis ne paient qu'une fois.
    acheter(vu) {
      const d = this.devis(vu.quoi, vu.i), e = this.e;
      if (d.refus || d.rang !== vu.rang || d.prix !== vu.prix) return false;
      if (!this.illimite) e.pieces -= d.prix;
      const s = e.lieux[vu.i];
      switch (vu.quoi) {
        case 'quartier': e.quartiers++; break;
        case 'parking': e.parkingDebut = e.tic; e.parkingFin = e.tic + ticks(S.parking.chantier[e.parking]); break;
        case 'equipe': e.equipe++; this.embaucher(); break;
        case 'honoraires': e.honoraires++; break;
        case 'niveau': s.debut = e.tic; s.fin = e.tic + ticks(S.lieux[vu.i].niveaux[s.niveau].chantier); break;
        default: s[vu.quoi]++;
      }
      this.dire('achat', d);
      return true;
    }

    // Trente minutes de commissions doublées. Seul le devis affiché peut être payé.
    devisBoost() { return this.offert = { prix: this.illimite ? 0 : T.arrondi(Math.max(900, this.e.pieces * .35)) }; }
    get boostReste() { return Math.max(0, this.e.boost - this.e.tic) / HZ; }
    acheterBoost(d) {
      if (!d || d !== this.offert || this.boostReste > 0 || !this.illimite && this.e.pieces < d.prix) return false;
      this.offert = null; if (!this.illimite) this.e.pieces -= d.prix;
      this.e.boost = this.e.tic + 1800 * HZ;
      return true;
    }

    // ---------------------------------------------------------------- objectifs, villes, absence
    avancement(b) {
      const e = this.e;
      switch (b.type) {
        case 'ventes': return e.ventes;
        case 'equipe': return e.equipe;
        case 'parking': return e.parking;
        case 'quartiers': return e.quartiers;
        case 'etoiles': return Math.floor(e.note * 50 + .001);
        case 'niveau': return e.lieux[IDX[b.cible]].niveau;
      }
      return 0;
    }
    objectifs() {
      const e = this.e, b = S.objectifs[e.objectif];
      if (!b || this.vitrine || this.avancement(b) < b.but) return;
      e.objectif++;
      const prime = this.prime(b); e.pieces += prime;
      this.dire('objectif', { nom: b.nom, prime });
    }
    prime(b) { return T.arrondi(b.prime * (100 + this.e.ville * S.ville.gains) / 100); }
    get peutPartir() { return !this.vitrine && this.e.quartiers >= S.quartiers.length && this.e.lieux.every(l => l.niveau >= 3); }
    nouvelleVille() {
      if (!this.peutPartir) return false;
      const e = this.e, double = Math.max(0, e.boost - e.tic), garde = { ville: e.ville + 1, ventes: e.ventes, gagne: e.gagne, objectif: e.objectif, nom: e.nom, portefeuille: e.portefeuille, vu: e.vu, visites: e.visites };
      garde.portefeuille.base = garde.portefeuille.absence = garde.portefeuille.typique = 0; P.refermer(garde.portefeuille);
      const n = Session.neuf(); n.graine = e.graine; n.ville = garde.ville;
      this.e = n; this.preparer(); Object.assign(this.e, garde);
      if (double) this.e.boost = this.e.tic + double;
      this.dire('ville');
      return true;
    }
    marquer(utc) { this.e.vu = Math.max(this.e.vu, utc); }
    // Une fraction du revenu ordinaire observé, plafonnée à deux heures, créditée une seule fois.
    absence(utc) {
      const e = this.e; let gain = 0;
      if (e.vu > 0 && utc > e.vu && e.tic > 60 * HZ && !this.vitrine) {
        const s = Math.min(S.absenceMax, utc - e.vu);
        gain = s < 60 ? 0 : T.arrondi(this.minute / 60 * s * S.absenceTaux);
        if (e.ventes === 0) gain = 0;
        e.pieces += gain; P.retour(e.portefeuille, gain, s);
      }
      this.marquer(utc);
      return gain;
    }
    encaisserRetour(ticket, fois) {
      const p = this.e.portefeuille;
      if (ticket !== p.ticket || !p.base) return false;
      const prix = fois === 3 ? P.prixTriple(p) : fois === 2 ? P.prixDouble(p) : 0;
      if (p.joyaux < prix) return false;
      p.joyaux -= prix; this.e.pieces += p.base * (fois - 1); p.base = p.absence = 0;
      return true;
    }
    echanger(k, minute) {
      const x = P.ECHANGES[k], p = this.e.portefeuille;
      if (p.joyaux < x.joyaux) return false;
      p.joyaux -= x.joyaux; this.e.pieces += T.arrondi(minute * x.minutes);
      return true;
    }
    peindre(id) {
      const c = P.COULEURS.find(k => k.id === id), p = this.e.portefeuille;
      if (!p.couleurs.includes(id)) { if (p.joyaux < c.joyaux) return false; p.joyaux -= c.joyaux; p.couleurs.push(id); }
      p.couleur = id;
      return true;
    }
    accepter() {                                     // visite spéciale en cours
      const p = this.e.portefeuille;
      if (p.offre === 'tele') { const g = p.prime; this.e.pieces += g; P.refermer(p); this.television(false); return { tele: g }; }
      if (p.offre === 'car') { if (!this.inviter()) return null; P.refermer(p); return { car: P.GROUPE }; }
      return null;
    }
  }

  Object.assign(Session, { HZ, BUREAU, PATIENCE, FILES, IDX, AGENCE, NOTAIRE, GARAGE, BIENS, ECART });
  T.Session = Session;
})(globalThis.T);
