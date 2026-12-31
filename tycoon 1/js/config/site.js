// L'usine : équivalent de Site.json (schéma 2 du dépôt), réécrit pour une chaîne de montage.
// Les prix viennent de js/config/prices.js, produit par tests/economy.js. Ne pas les écrire ici.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const stages = (...names) => names;

  // Une station : x, z sur la voie ; dir = sens de circulation (+1 vers l'est, −1 vers l'ouest).
  // slots et pace : postes et durée relative par niveau. Une station tardive ouvre déjà rapide, sinon elle étranglerait la chaîne.
  const station = (id, label, zone, x, z, dir, fare, seconds, appeal, o) =>
    Object.assign({ id, label, zone, x, z, dir, fare, seconds, appeal, role: 'station', openLevel: 0, slots: [1, 2, 3, 4, 5], work: [4, 5, 6, 8, 10] }, o);

  U.Site = {
    schema: 1, id: 'car-factory', title: 'Car Factory', startingCoins: 60,
    offlineLimitSeconds: 7200, offlineRate: .2, warmSeconds: 75,
    carSpeed: 4, pitch: 3, grid: 2.75, walkSpeed: 1.75, bay: 2.6,
    season: { incomePercent: 50, pricePercent: 7 },
    arrival: { seconds: 9.2, appealGain: .115, patience: 75 },

    zones: [
      { id: 'atelier', label: "L'Atelier", cost: 0, needOpen: 0, land: [[-15, 18, -8, 18]] },
      { id: 'carrosserie', label: 'La Carrosserie', cost: 0, needOpen: 3, land: [[18, 57, -8, 18]] },
      { id: 'finitions', label: 'Les Finitions', cost: 0, needOpen: 5, land: [[18, 57, 18, 42], [-20.5, 18, 17, 22], [-20.5, -14, -8, 22]] },
      { id: 'technologie', label: 'La Technologie', cost: 0, needOpen: 7, land: [[-20.5, 18, 17, 42]] },
      { id: 'prestige', label: 'Le Circuit', cost: 0, needOpen: 9, land: [[-82, -20, 2, 42], [-36, -20, -8, 4]] }
    ],

    // Dans l'ordre de la chaîne. Chaque station ouverte ajoute une pièce visible et une valeur à la voiture.
    facilities: [
      station('chassis', 'Châssis', 0, -8, 0, 1, 4, 7, 1, { slots: [1, 2, 3, 4, 5], pace: [1, 1, 1, 1, 1], openLevel: 1, verb: 'Presses', team: 'Soudeurs', sign: 'CHÂSSIS', color: '#e2574c',
        stages: stages('Établi', 'Presse', 'Grande presse', 'Ligne robotisée', 'Forge automatique') }),
      station('moteurs', 'Moteurs', 0, 9, 0, 1, 5, 7, 1, { slots: [1, 2, 3, 4, 5], pace: [1, 1, 1, 1, 0.95], team: 'Mécaniciens', sign: 'MOTEURS', color: '#f0a02e',
        stages: stages('Palan', 'Banc moteur', 'Atelier V6', 'Ligne hybride', 'Ligne électrique') }),
      station('carrosserie', 'Carrosserie', 1, 26, 0, 1, 9, 8, 1.1, { slots: [2, 3, 4, 5, 5], pace: [1, 1, 1, 1, 0.85], team: 'Robots', sign: 'CARROSSERIE', color: '#2f7fc4',
        stages: stages('Marteaux', 'Soudage', 'Robots', 'Double ligne', 'Cathédrale robotisée') }),
      station('peinture', 'Peinture', 1, 43, 0, 1, 12, 8, 1.1, { slots: [2, 3, 4, 5, 5], pace: [1, 1, 1, 1, 0.85], team: 'Peintres', sign: 'PEINTURE', color: '#c04a9b',
        stages: stages('Pistolets', 'Cabine', 'Cabine double', 'Bain et four', 'Nuancier infini') }),
      station('habitacle', 'Habitacle', 2, 43, 24, -1, 17, 6.4, 1.1, { slots: [2, 3, 4, 4, 5], pace: [1, 1, 1, 0.85, 0.9], team: 'Selliers', sign: 'HABITACLE', color: '#a4643a',
        stages: stages('Sellerie', 'Sièges cousus', 'Cuir', 'Salon mobile', 'Première classe') }),
      station('vitrages', 'Vitrages', 2, 26, 24, -1, 22, 6.4, 1.1, { slots: [2, 3, 4, 4, 5], pace: [1, 1, 1, 0.85, 0.9], team: 'Verriers', sign: 'VITRAGES', color: '#23a6a0',
        stages: stages('Ventouses', 'Pare-brise', 'Toits vitrés', 'Verre trempé', 'Verre panoramique') }),
      station('electronique', 'Électronique', 3, 9, 24, -1, 30, 7.2, 1.2, { slots: [3, 3, 4, 4, 5], pace: [1, 0.85, 0.95, 0.82, 0.88], team: 'Techniciens', sign: 'ÉLECTRONIQUE', color: '#6a5bd0',
        stages: stages('Faisceaux', 'Phares', 'Capteurs', 'Aide à la conduite', 'Pilote automatique') }),
      station('controle', 'Contrôle', 3, -8, 24, -1, 38, 7.2, 1.6, { slots: [3, 3, 4, 4, 5], pace: [1, 0.85, 0.95, 0.82, 0.88], team: 'Inspecteurs', sign: 'CONTRÔLE', color: '#2c9b5b',
        stages: stages('Loupe', 'Banc de freinage', 'Tunnel lumineux', 'Scanner', 'Zéro défaut') }),
      station('soufflerie', 'Soufflerie', 4, -25, 24, -1, 50, 7, 1.3, { slots: [3, 3, 4, 4, 5], pace: [1, 0.85, 0.95, 0.82, 0.88], team: 'Ingénieurs', sign: 'SOUFFLERIE', color: '#3b8fd9',
        stages: stages('Ventilateur', 'Turbine', 'Veine fermée', 'Double turbine', 'Mur de vent') }),
      station('circuit', "Piste d'essai", 4, -62, 15, -1, 66, 9, 1.8, { role: 'batch', team: 'Pilotes', sign: 'CIRCUIT', color: '#d8433b', slots: [6, 7, 8, 9, 10], pace: [1, .97, .94, .9, .85],
        stages: stages('Piste', 'Vibreurs', 'Tribune', 'Paddock', 'Grand Prix') }),
      { id: 'showroom', label: 'Showroom', role: 'showroom', zone: 0, x: -19.5, z: -15, dir: 1, fare: 3, seconds: 9, appeal: 1.6, openLevel: 1, slots: [2, 3, 4, 5, 6], pace: [1, 1, 1, .95, .9],
        work: [4, 5, 6, 8, 10], queue: [8, 10, 12, 15, 18], team: 'Vendeurs', sign: 'SHOWROOM', color: '#0f7f78',
        stages: stages('Comptoir', 'Vitrine', 'Salon', 'Galerie', 'Palais automobile') }
    ],

    // Parc de livraison : dix niveaux, comme les parkings du dépôt. Une place garde son numéro d'un niveau à l'autre.
    parking: {
      label: 'Parc de livraison', stall: 1.95,
      levels: [6, 8, 10, 13, 16, 20, 24, 29, 34, 40].map((stalls, k) => ({ stalls, cost: 0, work: 3 + k * .5 }))
    },

    goals: [
      { label: 'Vendre 5 voitures', kind: 'served', count: 5 },
      { label: 'Ouvrir les Moteurs', kind: 'level', target: 'moteurs', count: 1 },
      { label: 'Vendre 25 voitures', kind: 'served', count: 25 },
      { label: 'Châssis au niveau 2', kind: 'level', target: 'chassis', count: 2 },
      { label: 'Ouvrir la Carrosserie', kind: 'level', target: 'carrosserie', count: 1 },
      { label: 'Ouvrir la Peinture', kind: 'level', target: 'peinture', count: 1 },
      { label: 'Vendre 150 voitures', kind: 'served', count: 150 },
      { label: 'Parc de livraison niveau 4', kind: 'parking', count: 4 },
      { label: 'Ouvrir les Vitrages', kind: 'level', target: 'vitrages', count: 1 },
      { label: 'Atteindre 4 étoiles', kind: 'stars', count: 40 },
      { label: 'Vendre 600 voitures', kind: 'served', count: 600 },
      { label: 'Ouvrir le Contrôle', kind: 'level', target: 'controle', count: 1 },
      { label: 'Ouvrir la Soufflerie', kind: 'level', target: 'soufflerie', count: 1 },
      { label: "Ouvrir la Piste d'essai", kind: 'level', target: 'circuit', count: 1 },
      { label: 'Vendre 2 000 voitures', kind: 'served', count: 2000 },
      { label: 'Showroom au niveau 5', kind: 'level', target: 'showroom', count: 5 }
    ]
  };

  // Applique le barème calculé, en vérifiant qu'il correspond à cette usine.
  U.applyPrices = function (site, prices) {
    if (!prices) return site;
    site.startingCoins = prices.start;
    site.facilities.forEach(f => {
      const p = prices.facilities[f.id];
      if (!p || p.levels.length !== f.slots.length) throw new Error('Barème incomplet · ' + f.id);
      f.costs = p.levels; f.speedCosts = p.speed; f.fareCosts = p.fare;
    });
    site.zones.forEach((z, i) => { z.cost = prices.zones[i]; });
    site.parking.levels.forEach((l, i) => { l.cost = prices.parking[i]; });
    site.goals.forEach((g, i) => { g.reward = prices.goals[i]; });
    return site;
  };
})(Usine);
