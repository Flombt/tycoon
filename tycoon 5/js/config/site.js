// Toute la matière du jeu : lieux, prix, durées, objectifs. Aucun calcul ici.
// Équivalent de Site.json dans Flombt/tycoon.
(function (g) {
  const O = g.O = g.O || {};
  O.HZ = 30;

  O.SITE = {
    id: 'orbitri', version: 1, name: 'Orbitri',
    startingCoins: 20,
    offlineLimit: 7200, offlineRate: .2,
    // gap : 9 pas de tapis exactement, soit 200 objets par minute. hold : une barge d'aval qui attend plus longtemps passe avant celles d'amont.
    belt: { speed: .68 * O.HZ / 9, gap: .68, beat: 9, hold: 90, outSpeed: 3, outGap: .7 },

    // Tracés (mètres, x à droite, z au loin). Le tapis d'arrivée monte, le tapis de sortie redescend à 7 m sur sa droite.
    inPath: [[-23, -1.5], [-3.5, -1.5], [-3.5, 26], [27, 26], [27, 50], [8, 50]],
    outPath: [[18, -1.5], [3.5, -1.5], [3.5, 19], [34, 19], [34, 57], [12, 57]],
    inEnd: [[-3.5, 20], [20.5, 26], [27, 44], [8, 50]],
    outEnd: [[3.5, 17.2], [18.2, 19], [34, 41.8], [13.5, 57]],
    scan: [-3.5, 3.2], bays: [-7, -11.6, -16.2, -20.8], pads: [7.4, 12.4, 17.4], wreckX: -10,
    // Sol de chaque zone : x0, z0, x1, z1. Le quai et l'envol s'élargissent avec leur niveau.
    floors: [[-7.6, -1, 7, 24.8], [-6.4, 15.6, 25.2, 29.6], [23.4, 14.4, 37.6, 48.6], [2.6, 46.4, 38.8, 60.6]],

    zones: [
      { name: 'Premier module', cost: 0, need: 0 },
      { name: 'Module Est', cost: 750, need: 2 },
      { name: 'Haute orbite', cost: 8500, need: 4 },
      { name: 'Anneau Nord', cost: 36000, need: 6 },
    ],

    // role line : share = part des arrivages, base = gain d'un objet, sec = durée d'un traitement
    lines: [
      { id: 'presse', name: 'La Presse', mat: 'Ferraille', color: '#F2762E', zone: 0, at: [0, 8.4], share: 22, base: 4, sec: 7.3, open: 0, cost: [22, 6700] },
      { id: 'granuleur', name: 'Le Granuleur', mat: 'Plastique', color: '#F2609E', zone: 0, at: [0, 14.8], share: 19, base: 7, sec: 8.5, open: 60, cost: [38, 9000] },
      { id: 'verrerie', name: 'La Verrerie', mat: 'Verre', color: '#2FC4E0', zone: 1, at: [9, 22.5], share: 16, base: 15, sec: 10.3, open: 800, cost: [360, 14000] },
      { id: 'atelier', name: 'L’Atelier', mat: 'Circuits', color: '#43B65A', zone: 1, at: [16, 22.5], share: 14, base: 28, sec: 11.4, open: 2300, cost: [1100, 20000] },
      { id: 'centrale', name: 'La Centrale', mat: 'Batteries', color: '#F4B71C', zone: 2, at: [30.5, 32], share: 12, base: 54, sec: 13.7, open: 7000, cost: [3400, 29000] },
      { id: 'corolle', name: 'La Corolle', mat: 'Panneaux', color: '#4A66E8', zone: 2, at: [30.5, 39.4], share: 10, base: 100, sec: 16.3, open: 17000, cost: [8400, 40000] },
      { id: 'etoile', name: 'Le Cœur d’étoile', mat: 'Noyaux', color: '#9A55F5', zone: 3, at: [18, 53.5], share: 7, base: 240, sec: 22, open: 40000, cost: [17000, 53000] },
    ],
    slots: [1, 2, 2, 3, 3], hopper: [3, 4, 5, 6, 8],
    // Prix d'une ligne : de cost[0] à cost[1], en progression géométrique sur ses neuf pas de Cadence et de Valeur.
    levelCost: [1.6, 1.85], levelWork: [3, 5, 8, 12], steps: 9,
    levelGain: .3, fareGain: .15, speedGain: .1, speedCurve: .6,

    dock: { name: 'Le Quai', bays: [1, 1, 2, 2, 2, 3, 3, 3, 4, 4], load: [6, 9, 8, 10, 13, 12, 14, 17, 16, 20],
      cost: [60, 240, 750, 2400, 6000, 13000, 25000, 46000, 72000], drop: 36, travel: 105, leave: 75, first: 115, gap: [60, 198], crowd: 60 },
    scanner: { name: 'Le Portique', rate: 26, levelGain: .7, speedGain: .115,
      cost: [150, 1500, 9000, 45000], speed: [35, 42000] },
    pad: { name: 'L’Envol', pads: [1, 1, 2, 2, 3], cap: [5, 8, 8, 12, 14], flight: 240, quiet: 180, load: 9, seal: 14,
      cost: [220, 2000, 11000, 50000], fareGain: .05, fare: [120, 45000] },
    burner: { name: 'L’Incinérateur', pay: [1, 3, 8, 20, 50], cost: [120, 1100, 6000, 30000] },

    season: { income: 50, price: 25, level: 3 },
    cleanTarget: 9000,
    planets: ['Azurine', 'Ocrelune', 'Verdance', 'Givre-Rose'],

    // Une épave se présente : 50 objets à trier, remorqués pour de vrai jusqu'au tapis.
    wreck: { size: 50, travel: 210, drop: 20 },
    find: { first: 34, every: 80, chance: .05, bonus: 1 },

    finds: [
      { id: 'canard', name: 'Canard de bain', w: 6 }, { id: 'tasse', name: 'Tasse du capitaine', w: 6 },
      { id: 'cle', name: 'Clé de 12', w: 6 }, { id: 'ballon', name: 'Ballon perdu', w: 6 },
      { id: 'cactus', name: 'Cactus en pot', w: 5 }, { id: 'gant', name: 'Gant égaré', w: 5 },
      { id: 'reveil', name: 'Réveil cassé', w: 5 }, { id: 'theiere', name: 'Théière', w: 4 },
      { id: 'photo', name: 'Appareil photo', w: 4 }, { id: 'nain', name: 'Nain de jardin', w: 3 },
      { id: 'fusee', name: 'Fusée en bois', w: 3 }, { id: 'guitare', name: 'Guitare', w: 3 },
      { id: 'globe', name: 'Boule à neige', w: 2 }, { id: 'disque', name: 'Disque doré', w: 2 },
      { id: 'casque', name: 'Casque ancien', w: 1 }, { id: 'couronne', name: 'Couronne', w: 1 },
    ],

    goals: [
      { kind: 'hand', count: 3, reward: 10, text: 'Sauver 3 objets à la main' },
      { kind: 'open', target: 1, count: 1, reward: 25, text: 'Installer le Granuleur' },
      { kind: 'sorted', count: 60, reward: 80, text: 'Recycler 60 objets' },
      { kind: 'dock', count: 2, reward: 120, text: 'Quai au niveau 2' },
      { kind: 'level', target: 0, count: 2, reward: 150, text: 'Presse au niveau 2' },
      { kind: 'finds', count: 2, reward: 250, text: 'Attraper 2 trouvailles' },
      { kind: 'zone', count: 2, reward: 600, text: 'Ouvrir le Module Est' },
      { kind: 'open', target: 2, count: 1, reward: 600, text: 'Installer la Verrerie' },
      { kind: 'sorted', count: 500, reward: 1500, text: 'Recycler 500 objets' },
      { kind: 'open', target: 3, count: 1, reward: 2500, text: 'Installer l’Atelier' },
      { kind: 'clean', count: 10, reward: 4000, text: 'Nettoyer 10 % de l’orbite' },
      { kind: 'zone', count: 3, reward: 3000, text: 'Ouvrir la Haute orbite' },
      { kind: 'open', target: 4, count: 1, reward: 3500, text: 'Installer la Centrale' },
      { kind: 'finds', count: 8, reward: 5000, text: 'Réunir 8 trouvailles' },
      { kind: 'open', target: 5, count: 1, reward: 6000, text: 'Installer la Corolle' },
      { kind: 'clean', count: 40, reward: 10000, text: 'Nettoyer 40 % de l’orbite' },
      { kind: 'zone', count: 4, reward: 14000, text: 'Ouvrir l’Anneau Nord' },
      { kind: 'open', target: 6, count: 1, reward: 20000, text: 'Allumer le Cœur d’étoile' },
      { kind: 'level', target: 6, count: 5, reward: 50000, text: 'Cœur d’étoile au niveau 5' },
      { kind: 'clean', count: 100, reward: 100000, text: 'Rendre le ciel à la planète' },
    ],
  };
})(globalThis);
