// Le « Site.json » de cette ville : quartiers, biens, prix, repères.
// Unités : le mètre. x va vers l'est, z vers le sud (vers le joueur), y vers le haut.
(function (T) {
  'use strict';

  // Axes des rues.
  const A = -22, B = 22, C = -62, D = 62;          // avenues nord-sud
  const Z0 = 14, S1 = -22, S2 = -58;                // boulevard, rue des Tilleuls, rue Haute
  const TROTTOIR = 6.4, POCHE = 4.3;                // distance à l'axe : ligne des piétons, place en bordure

  const quai = (x, z, cap) => ({ x, z, cap });       // cap : « o » vers l'ouest, « s » vers le sud, « n » vers le nord

  const maisons = (xs, z, extra) => xs.map((x, i) => Object.assign({
    x, z, porte: [x + .9, z], trottoir: [x + .9, z > S1 ? Z0 - 7.2 : S1 - TROTTOIR],
    panneau: [x - 1.5, 0, z + 1.4], cadran: [x, 8.2, z - 3]
  }, extra && extra(x, i)));

  const ordre = (liste, rang) => rang.map(i => liste[i]);

  const SITE = {
    schema: 1, id: 'cles-en-main', titre: 'Clés en Main',
    depart: 600, marche: 2.8, absenceMax: 7200, absenceTaux: .2, chauffe: 70,
    axes: { A, B, C, D, Z0, S1, S2, TROTTOIR, POCHE },

    quartiers: [
      { id: 'bourg', nom: 'Le Bourg', prix: 0, ouverts: 0 },
      { id: 'jardins', nom: 'Les Jardins', prix: 26000, ouverts: 4 },
      { id: 'lac', nom: 'Le Lac', prix: 230000, ouverts: 7 },
      { id: 'hauteurs', nom: 'Les Hauteurs', prix: 1500000, ouverts: 9 }
    ],

    // role : accueil, notaire, garage, bien
    lieux: [
      {
        id: 'agence', role: 'accueil', quartier: 0, ouvert: 1, nom: 'Agence', metier: 'Conseillère', attrait: 1,
        cadre: [-7, 0, -7, 5, 7, 4.4],
        niveaux: [
          { bureaux: 1, file: 4, prix: 0, chantier: 2 }, { bureaux: 2, file: 5, prix: 4200, chantier: 4 },
          { bureaux: 3, file: 6, prix: 34000, chantier: 7 }, { bureaux: 4, file: 7, prix: 260000, chantier: 10 },
          { bureaux: 5, file: 8, prix: 1500000, chantier: 14 }
        ],
        secondes: 3.4,
        // conseillers : un de plus à chaque palier
        equipe: [900, 3200, 9500, 26000, 64000, 150000, 330000, 640000, 1150000, 1900000, 3000000],
        honoraires: [1800, 14000, 95000, 620000]
      },
      {
        id: 'notaire', role: 'notaire', quartier: 0, ouvert: 1, nom: 'Notaire', metier: 'Notaire', attrait: .6,
        cadre: [7.5, 0, -7, 14.6, 7, 1.6],
        niveaux: [
          { bureaux: 1, prix: 0, chantier: 2 }, { bureaux: 2, prix: 7500, chantier: 4 },
          { bureaux: 3, prix: 70000, chantier: 7 }, { bureaux: 4, prix: 420000, chantier: 10 },
          { bureaux: 5, prix: 1700000, chantier: 14 }
        ],
        secondes: 6, vitesse: [2200, 15000, 110000, 700000]
      },
      {
        id: 'tilleuls', role: 'bien', quartier: 0, ouvert: 1, nom: 'Rue des Tilleuls', bien: 'Maisons de ville', metier: 'Architecte',
        attrait: 1, commission: 620, visite: 5, sejour: 30,
        cadre: [-15, 0, -39.5, 15, 8, -30.5],
        niveaux: [
          { places: 2, prix: 0, chantier: 2 }, { places: 3, prix: 2400, chantier: 4 }, { places: 4, prix: 8200, chantier: 6 },
          { places: 5, prix: 26000, chantier: 8 }, { places: 6, prix: 78000, chantier: 10 }
        ],
        deco: [1100, 4200, 15000, 52000], standing: [1400, 5600, 20000, 68000],
        unites: ordre(maisons([-12.5, -7.5, -2.5, 2.5, 7.5, 12.5], -31), [2, 3, 1, 4, 0, 5]),
        quais: [quai(-10, S1 - POCHE, 'o'), quai(-3, S1 - POCHE, 'o'), quai(4, S1 - POCHE, 'o'), quai(11, S1 - POCHE, 'o')],
        facade: [-14.6, -29.7, 14.6, -29.7]
      },
      {
        id: 'lilas', role: 'bien', quartier: 0, ouvert: 0, nom: 'Résidence des Lilas', bien: 'Appartements', metier: 'Architecte',
        attrait: 1, commission: 980, visite: 5.5, sejour: 50,
        cadre: [-49, 0, -7, -35, 15, 3],
        niveaux: [
          { places: 2, prix: 5200, chantier: 5 }, { places: 3, prix: 9800, chantier: 6 }, { places: 4, prix: 24000, chantier: 8 },
          { places: 5, prix: 64000, chantier: 10 }, { places: 6, prix: 165000, chantier: 12 }
        ],
        deco: [3000, 9500, 32000, 105000], standing: [3800, 12500, 42000, 140000],
        unites: [0, 1, 2, 3, 4, 5].map(i => ({
          x: -42, z: 3, porte: [-42, 3], trottoir: [-42, Z0 - 7.2], etage: i,
          panneau: [-45.6 + (i % 2) * 7.2, 1.55 + i * 2.7, 3.62], banniere: true, cadran: [-46 + (i % 2) * 8, 2.6 + i * 2.7, 3.4]
        })),
        quais: [quai(A - POCHE, -9, 's'), quai(A - POCHE, -1.5, 's')],
        facade: [-50, 4.9, -34, 4.9]
      },
      {
        id: 'garage', role: 'garage', quartier: 1, ouvert: 0, nom: 'Garage', metier: 'Mécanicien', attrait: .3,
        cadre: [-15, 0, -15.2, -8.2, 4, -1],
        niveaux: [
          { voitures: 1, prix: 16000, chantier: 4 }, { voitures: 2, prix: 42000, chantier: 6 }, { voitures: 3, prix: 130000, chantier: 8 },
          { voitures: 4, prix: 420000, chantier: 10 }, { voitures: 6, prix: 1250000, chantier: 12 }
        ],
        vitesse: [18000, 76000, 330000, 1100000]
      },
      {
        id: 'pavillons', role: 'bien', quartier: 1, ouvert: 0, nom: 'Les Pavillons', bien: 'Maisons avec jardin', metier: 'Architecte',
        attrait: 1.2, commission: 1900, visite: 6, sejour: 95,
        cadre: [28.6, 0, -15.4, 55.4, 7, 3],
        niveaux: [
          { places: 1, prix: 19000, chantier: 5 }, { places: 2, prix: 27000, chantier: 6 }, { places: 3, prix: 60000, chantier: 8 },
          { places: 4, prix: 145000, chantier: 10 }, { places: 5, prix: 330000, chantier: 12 }
        ],
        deco: [9500, 28000, 90000, 270000], standing: [12000, 36000, 115000, 340000],
        unites: [
          ...maisons([42, 33, 51], 1.2),
          ...[37.5, 46.5].map(x => ({ x, z: -8.6, porte: [x + .9, -8.6], trottoir: [x + .9, -7], panneau: [x - 1.9, 0, -7.7], cadran: [x, 8, -11.5] }))
        ],
        quais: [quai(B + POCHE, 1.5, 'n'), quai(B + POCHE, -5.5, 'n'), quai(B + POCHE, -12, 'n')],
        facade: [29, 5, 55, 5]
      },
      {
        id: 'lofts', role: 'bien', quartier: 1, ouvert: 0, nom: 'La Manufacture', bien: 'Lofts', metier: 'Architecte',
        attrait: 1.3, commission: 2900, visite: 6, sejour: 105,
        cadre: [28.8, 0, -44, 55.2, 9, -32],
        niveaux: [
          { places: 2, prix: 58000, chantier: 6 }, { places: 3, prix: 74000, chantier: 8 }, { places: 4, prix: 155000, chantier: 9 },
          { places: 5, prix: 330000, chantier: 11 }, { places: 6, prix: 700000, chantier: 13 }
        ],
        deco: [24000, 70000, 210000, 600000], standing: [30000, 88000, 265000, 760000],
        unites: ordre([31, 35.4, 39.8, 44.2, 48.6, 53].map(x => ({
          x, z: -32, porte: [x + .9, -32], trottoir: [x + .9, S1 - TROTTOIR], panneau: [x - 1.2, 0, -30.3], cadran: [x, 8.6, -35]
        })), [2, 3, 1, 4, 0, 5]),
        quais: [quai(33, S1 - POCHE, 'o'), quai(41, S1 - POCHE, 'o'), quai(49, S1 - POCHE, 'o')],
        facade: [29, -29.7, 55, -29.7]
      },
      {
        id: 'peniches', role: 'bien', quartier: 2, ouvert: 0, nom: 'Port des Saules', bien: 'Péniches', metier: 'Capitaine',
        attrait: 1.5, commission: 4800, visite: 6.5, sejour: 135,
        cadre: [-84, -1, -31, -72.6, 4.4, 1],
        niveaux: [
          { places: 1, prix: 155000, chantier: 5 }, { places: 2, prix: 175000, chantier: 6 }, { places: 3, prix: 330000, chantier: 8 },
          { places: 4, prix: 680000, chantier: 10 }, { places: 5, prix: 1350000, chantier: 12 }
        ],
        deco: [62000, 170000, 480000, 1250000], standing: [78000, 215000, 600000, 1550000],
        unites: ordre([-2, -8.5, -15, -21.5, -28].map(z => ({
          x: -78.4, z, porte: [-74, z], trottoir: [C - TROTTOIR, z], panneau: [-70.6, .1, z + 1.7], cadran: [-78.4, 5, z]
        })), [2, 1, 3, 0, 4]),
        quais: [quai(C - POCHE, -13, 's'), quai(C - POCHE, -5.5, 's'), quai(C - POCHE, 2, 's')],
        facade: [-70.4, -31, -70.4, 1]
      },
      {
        id: 'villas', role: 'bien', quartier: 2, ouvert: 0, nom: 'Villas du Lac', bien: 'Villas avec piscine', metier: 'Architecte',
        attrait: 1.7, commission: 7600, visite: 7, sejour: 165,
        cadre: [-55.4, 0, -50.5, -28.6, 7, -30.5],
        niveaux: [
          { places: 1, prix: 330000, chantier: 6 }, { places: 2, prix: 380000, chantier: 8 }, { places: 3, prix: 720000, chantier: 10 },
          { places: 4, prix: 1400000, chantier: 12 }, { places: 5, prix: 2700000, chantier: 14 }
        ],
        deco: [130000, 360000, 980000, 2500000], standing: [165000, 450000, 1200000, 3100000],
        unites: [
          ...maisons([-42, -33, -51], -32),
          ...[-46.5, -37.5].map(x => ({ x, z: -42.6, porte: [x + .9, -42.6], trottoir: [x + .9, -40.8], panneau: [x - .6, 0, -41.6], cadran: [x, 7, -46] }))
        ],
        quais: [quai(-35, S1 - POCHE, 'o'), quai(-42, S1 - POCHE, 'o'), quai(-49, S1 - POCHE, 'o')],
        facade: [-55, -29.7, -29, -29.7]
      },
      {
        id: 'tour', role: 'bien', quartier: 3, ouvert: 0, nom: 'Tour Horizon', bien: 'Appartements avec vue', metier: 'Architecte',
        attrait: 2, commission: 12000, visite: 7, sejour: 200,
        cadre: [35.6, 0, -80.4, 48.4, 34, -67.6],
        niveaux: [
          { places: 2, prix: 1700000, chantier: 8 }, { places: 4, prix: 1500000, chantier: 10 }, { places: 6, prix: 2500000, chantier: 12 },
          { places: 8, prix: 4200000, chantier: 14 }, { places: 10, prix: 7000000, chantier: 16 }
        ],
        deco: [520000, 1300000, 3000000, 6400000], standing: [640000, 1600000, 3700000, 7800000],
        unites: Array.from({ length: 10 }, (_, i) => ({
          x: 42, z: -67.6, porte: [42, -67.6], trottoir: [42, S2 - TROTTOIR], etage: i,
          panneau: [38.4 + (i % 2) * 7.2, 5.5 + i * 3, -67.36], banniere: true, cadran: [38 + (i % 2) * 8, 6 + i * 3, -67.6]
        })),
        quais: [quai(34, S2 - POCHE, 'o'), quai(42, S2 - POCHE, 'o'), quai(50, S2 - POCHE, 'o')],
        facade: [30, -65.6, 54, -65.6]
      },
      {
        id: 'chateau', role: 'bien', quartier: 3, ouvert: 0, nom: 'Domaine du Château', bien: 'Suites de château', metier: 'Intendante',
        attrait: 2.6, commission: 21000, visite: 8, sejour: 250,
        cadre: [-14.6, 0, -87, 14.6, 14, -73],
        niveaux: [
          { places: 1, prix: 3400000, chantier: 10 }, { places: 2, prix: 3200000, chantier: 12 }, { places: 3, prix: 5000000, chantier: 14 },
          { places: 4, prix: 7800000, chantier: 16 }, { places: 5, prix: 12000000, chantier: 20 }
        ],
        deco: [1200000, 2900000, 6200000, 12000000], standing: [1500000, 3500000, 7400000, 14500000],
        // le logis, les deux ailes, puis les deux tours
        unites: [
          { x: 0, porte: [0, -75.4] }, { x: -7.4, porte: [-7.4, -76.4] }, { x: 7.4, porte: [7.4, -76.4] },
          { x: -12.4, porte: [-12.4, -76.2] }, { x: 12.4, porte: [12.4, -76.2] }
        ].map(u => ({
          x: u.x, z: u.porte[1], porte: u.porte, trottoir: [0, S2 - TROTTOIR], via: [[0, -72.6], [u.x, -72.6]],
          panneau: [u.x + (u.x > 8 ? -1.5 : 1.5), 0, -73.6], cadran: [u.x, u.x === 0 ? 11.5 : 9.5, -79]
        })),
        quais: [quai(-9, S2 - POCHE, 'o'), quai(9, S2 - POCHE, 'o')],
        facade: [-14.6, -65.6, 14.6, -65.6]
      }
    ],

    parking: {
      nom: 'Parking', metier: 'Voiturier', cadre: [-12, 0, 21, 12, 3, 35],
      places: [4, 6, 8, 10, 12, 15, 18, 21, 24, 28],
      prix: [0, 1300, 4600, 13000, 38000, 100000, 260000, 620000, 1300000, 2600000],
      chantier: [2, 3, 3, 4, 4, 5, 6, 7, 8, 9]
    },

    objectifs: [
      { nom: 'Première vente', type: 'ventes', but: 1, prime: 400 },
      { nom: 'Recruter un conseiller', type: 'equipe', but: 2, prime: 500 },
      { nom: '5 ventes', type: 'ventes', but: 5, prime: 900 },
      { nom: 'Ouvrir la résidence des Lilas', type: 'niveau', cible: 'lilas', but: 1, prime: 2000 },
      { nom: '20 ventes', type: 'ventes', but: 20, prime: 4000 },
      { nom: 'Parking au niveau 3', type: 'parking', but: 3, prime: 4500 },
      { nom: 'Ouvrir Les Jardins', type: 'quartiers', but: 2, prime: 9000 },
      { nom: 'Un pavillon à vendre', type: 'niveau', cible: 'pavillons', but: 1, prime: 9000 },
      { nom: 'Première voiture d’agence', type: 'niveau', cible: 'garage', but: 1, prime: 12000 },
      { nom: 'Quatre étoiles', type: 'etoiles', but: 40, prime: 20000 },
      { nom: '100 ventes', type: 'ventes', but: 100, prime: 40000 },
      { nom: 'Ouvrir Le Lac', type: 'quartiers', but: 3, prime: 60000 },
      { nom: 'Une péniche à quai', type: 'niveau', cible: 'peniches', but: 1, prime: 60000 },
      { nom: 'Six conseillers', type: 'equipe', but: 6, prime: 90000 },
      { nom: '300 ventes', type: 'ventes', but: 300, prime: 180000 },
      { nom: 'Ouvrir Les Hauteurs', type: 'quartiers', but: 4, prime: 350000 },
      { nom: 'La tour Horizon', type: 'niveau', cible: 'tour', but: 1, prime: 400000 },
      { nom: 'Le château', type: 'niveau', cible: 'chateau', but: 1, prime: 900000 },
      { nom: '1 000 ventes', type: 'ventes', but: 1000, prime: 2500000 },
      { nom: 'Parking au niveau 10', type: 'parking', but: 10, prime: 3000000 }
    ],

    // Une nouvelle ville reprend le plan, change les saisons et ajoute 50 % aux commissions.
    villes: ['Saint-Aubin', 'Valmoré', 'Port-Lanoy', 'Montfleury', 'Aigueblanche', 'Beaulieu-le-Vieux'],
    ville: { gains: 50, prix: 7 }
  };

  T.SITE = SITE;
})(globalThis.T = globalThis.T || {});
