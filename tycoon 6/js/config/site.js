// Équivalent web de Site.json (ParkSpec, schéma 2) : tout ce qui décrit CE jeu.
// Les prix viennent de prices.js, calculé par tests/economy.js. Ne pas les saisir ici.
(function (TF) {
  'use strict';

  // Cinq paliers par atelier : places, secondes, file. Le modèle 3D change à chaque palier.
  const postes = (secondes, places = [1, 2, 3, 4, 5], file = [4, 5, 6, 7, 7]) =>
    places.map((slots, k) => ({ slots, seconds: secondes, queue: file[k], cost: 0, workSeconds: 3 + k }));

  // lane : bras du tapis (L monte à gauche, R descend à droite, T et B aile est). at : centre sur ce bras.
  const facilities = [
    { id: 'moulage', label: 'Moulage', unit: 'moulées', zone: 0, lane: 'L', at: 5, role: 'source', openLevel: 1, fare: 3,
      speedLabel: 'Mouleurs', fareLabel: 'Argile', doing: 'Au moulage', levels: postes(6.8) },
    { id: 'emaillage', label: 'Émaillage', unit: 'émaillées', zone: 0, lane: 'L', at: 15, role: 'work', openLevel: 0, fare: 3,
      speedLabel: 'Émailleurs', fareLabel: 'Émail', doing: 'À l’émaillage', levels: postes(5.2) },
    { id: 'four', label: 'Four', unit: 'cuites', zone: 0, lane: 'L', at: 25, role: 'work', batch: true, hidden: true, openLevel: 1, fare: 2,
      speedLabel: 'Chauffe', fareLabel: 'Cuisson', doing: 'Au four', levels: postes(6.6, [3, 5, 7, 9, 12]) },
    { id: 'chasse', label: 'Chasses d’eau', unit: 'équipées', zone: 1, lane: 'L', at: 36, role: 'work', openLevel: 0, fare: 6,
      speedLabel: 'Plombiers', fareLabel: 'Mécanisme', doing: 'Pose du réservoir', levels: postes(5.2) },
    { id: 'decor', label: 'Décor peint', unit: 'peintes', zone: 1, lane: 'L', at: 46, role: 'work', openLevel: 0, fare: 7,
      speedLabel: 'Peintres', fareLabel: 'Motifs', doing: 'Au décor', levels: postes(5.2) },
    { id: 'jets', label: 'Jets et musique', unit: 'connectées', zone: 2, lane: 'T', at: 10, role: 'work', openLevel: 0, fare: 10,
      speedLabel: 'Techniciens', fareLabel: 'Options', doing: 'Réglage des jets', levels: postes(5.2) },
    { id: 'dorure', label: 'Dorure', unit: 'dorées', zone: 2, lane: 'T', at: 24, role: 'work', openLevel: 0, fare: 13,
      speedLabel: 'Doreurs', fareLabel: 'Carats', doing: 'À la dorure', levels: postes(5.2) },
    { id: 'royal', label: 'Trône royal', unit: 'couronnées', zone: 2, lane: 'B', at: 21, role: 'work', star: true, openLevel: 0, fare: 18,
      speedLabel: 'Tapissiers', fareLabel: 'Velours', doing: 'Au couronnement', levels: postes(5.2) },
    { id: 'essai', label: 'Banc d’essai', unit: 'testées', zone: 1, lane: 'R', at: 46, role: 'work', star: true, batch: true, openLevel: 0, fare: 9,
      speedLabel: 'Testeurs', fareLabel: 'Pression', doing: 'Au banc d’essai', levels: postes(3.4, [2, 3, 4, 5, 6]) },
    { id: 'papier', label: 'Dérouleurs', unit: 'garnies', zone: 1, lane: 'R', at: 36, role: 'work', openLevel: 0, fare: 7,
      speedLabel: 'Poseurs', fareLabel: 'Douceur', doing: 'Pose du dérouleur', levels: postes(5.2) },
    { id: 'abattants', label: 'Abattants', unit: 'montées', zone: 0, lane: 'R', at: 25, role: 'work', openLevel: 0, fare: 4,
      speedLabel: 'Monteurs', fareLabel: 'Assise', doing: 'Pose de l’abattant', levels: postes(5.2) },
    { id: 'emballage', label: 'Emballage', unit: 'emballées', zone: 0, lane: 'R', at: 15, role: 'work', openLevel: 0, fare: 4,
      speedLabel: 'Emballeurs', fareLabel: 'Finition', doing: 'À l’emballage', levels: postes(5.2) },
    { id: 'expedition', label: 'Expédition', unit: 'livrées', zone: 0, lane: 'R', at: 4, role: 'gate', openLevel: 1, fare: 1,
      speedLabel: 'Cadence', fareLabel: 'Livraison', doing: 'En stock', levels: postes(5, [1, 2, 3, 4, 5], [12, 18, 24, 36, 48]) },
  ];
  facilities.forEach(f => { f.speedCosts = [0, 0, 0, 0]; f.fareCosts = [0, 0, 0, 0]; });

  // Dix niveaux de quai : nombre de portes, chargement d'un camion, intervalle entre deux commandes.
  const quais = [1, 2, 2, 3, 3, 4, 4, 5, 5, 6], charge = [5, 5, 6, 7, 8, 9, 10, 12, 14, 16], pause = [22, 20, 18.5, 17.5, 16.5, 16, 15.5, 15, 14.5, 14];

  TF.site = {
    schema: 2, id: 'trone-et-cie', title: 'Trône & Cie', theme: 'usine de toilettes',
    startingCoins: 60, offlineLimitSeconds: 7200, offlineRate: 0.2, warmSeconds: 0, beltSpeed: 2.4,
    // Le rythme des camions. ouverture : secondes avant la première presse et le premier camion ; ecart : irrégularité des arrivées ;
    // plein, vide : attente allongée quand il ne reste qu’une porte, raccourcie sinon ; sejour : secondes à quai, tirées au sort pour chaque camion.
    trafic: { ouverture: 1.5, avance: 88, ecart: 0.25, plein: 1, vide: 0.75, sejour: [110, 180] },
    eventName: 'Fourgon du plombier', groupName: 'Commande du festival',
    zones: [
      { id: 'atelier', label: 'L’Atelier', cost: 0, needOpen: 0 },
      { id: 'confort', label: 'Hall Confort', cost: 0, needOpen: 5 },
      { id: 'royale', label: 'Aile Royale', cost: 0, needOpen: 9 },
    ],
    facilities,
    parking: { label: 'Quai des camions', levels: quais.map((bays, k) => ({ bays, load: charge[k], gap: pause[k], cost: 0, workSeconds: 3 + k * 0.4 })) },
    goals: [
      { label: 'Livrer 10 cuvettes', kind: 'served', count: 10 },
      { label: 'Ouvrir l’émaillage', kind: 'level', target: 'emaillage', count: 1 },
      { label: 'Livrer 60 cuvettes', kind: 'served', count: 60 },
      { label: 'Ouvrir 5 ateliers', kind: 'open', count: 5 },
      { label: 'Agrandir le quai au niveau 3', kind: 'parking', count: 3 },
      { label: 'Construire le Hall Confort', kind: 'zone', count: 2 },
      { label: 'Ouvrir le banc d’essai', kind: 'level', target: 'essai', count: 1 },
      { label: 'Livrer 600 cuvettes', kind: 'served', count: 600 },
      { label: 'Atteindre 4 étoiles', kind: 'stars', count: 40 },
      { label: 'Construire l’Aile Royale', kind: 'zone', count: 3 },
      { label: 'Agrandir le quai au niveau 7', kind: 'parking', count: 7 },
      { label: 'Couronner le premier trône', kind: 'level', target: 'royal', count: 1 },
      { label: 'Livrer 3 000 cuvettes', kind: 'served', count: 3000 },
      { label: 'Finir le trône royal', kind: 'level', target: 'royal', count: 5 },
    ].map(g => ({ ...g, reward: 10 })),
    season: { incomePercent: 50, pricePercent: 7 },
  };

  // Pose les prix calculés sur la description. Le banc l'appelle avec ses propres essais.
  TF.poserPrix = function (site, prix) {
    if (!prix) return site;
    site.startingCoins = prix.depart;
    site.facilities.forEach(f => {
      const p = prix.ateliers[f.id];
      p.niveaux.forEach((c, k) => { f.levels[k].cost = c; });
      f.speedCosts = p.vitesse.slice(); f.fareCosts = p.tarif.slice();
    });
    site.parking.levels.forEach((l, k) => { l.cost = prix.quai[k]; });
    site.zones.forEach((z, k) => { z.cost = prix.zones[k]; });
    site.goals.forEach((g, k) => { g.reward = prix.objectifs[k]; });
    return site;
  };
})(globalThis.TF = globalThis.TF || {});
