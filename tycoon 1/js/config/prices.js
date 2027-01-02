// Barème calculé par tests/economy.js. Quatre prix relevés le 1er janvier 2027 pour qu'un achat vaille toujours au moins deux clients :
// Moteurs (équipe 15 → 25), Showroom (niveau 2 : 16 → 25, équipe 12 → 25, qualité 17 → 30).
var Usine = Usine || {};
Usine.Prices = {
 "start": 60,
 "zones": [ 0, 180, 700, 3200, 10000 ],
 "parking": [ 0, 50, 95, 600, 1200, 2100, 5500, 9000, 15000, 23000 ],
 "goals": [ 10, 10, 40, 40, 60, 60, 220, 220, 340, 340, 900, 1100, 2700, 2400, 3600, 3500 ],
 "facilities": {
  "chassis": {
   "levels": [ 0, 13, 75, 270, 700 ],
   "speed": [ 40, 65, 100, 500 ],
   "fare": [ 30, 85, 270, 750 ]
  },
  "moteurs": {
   "levels": [ 25, 30, 110, 310, 700 ],
   "speed": [ 25, 55, 140, 600 ],
   "fare": [ 25, 55, 230, 500 ]
  },
  "carrosserie": {
   "levels": [ 45, 470, 850, 1700, 3200 ],
   "speed": [ 220, 550, 1600, 3000 ],
   "fare": [ 280, 650, 1500, 3200 ]
  },
  "peinture": {
   "levels": [ 150, 330, 850, 1600, 3300 ],
   "speed": [ 170, 600, 1500, 3000 ],
   "fare": [ 230, 600, 1800, 3400 ]
  },
  "habitacle": {
   "levels": [ 850, 1600, 3300, 6500, 11000 ],
   "speed": [ 1800, 3100, 6000, 8000 ],
   "fare": [ 1500, 2800, 6500, 9500 ]
  },
  "vitrages": {
   "levels": [ 750, 1900, 3300, 6500, 11000 ],
   "speed": [ 1800, 4000, 5500, 8500 ],
   "fare": [ 1700, 3100, 6000, 9500 ]
  },
  "electronique": {
   "levels": [ 3700, 7000, 11000, 16000, 26000 ],
   "speed": [ 7500, 9000, 12000, 25000 ],
   "fare": [ 6500, 10000, 16000, 24000 ]
  },
  "controle": {
   "levels": [ 4200, 7000, 12000, 17000, 25000 ],
   "speed": [ 6500, 9000, 13000, 24000 ],
   "fare": [ 6500, 10000, 15000, 23000 ]
  },
  "soufflerie": {
   "levels": [ 12000, 16000, 27000, 35000, 44000 ],
   "speed": [ 15000, 22000, 29000, 40000 ],
   "fare": [ 15000, 25000, 35000, 46000 ]
  },
  "circuit": {
   "levels": [ 15000, 18000, 28000, 37000, 45000 ],
   "speed": [ 13000, 22000, 33000, 44000 ],
   "fare": [ 16000, 24000, 35000, 43000 ]
  },
  "showroom": {
   "levels": [ 0, 25, 130, 650, 1700 ],
   "speed": [ 25, 130, 280, 550 ],
   "fare": [ 30, 50, 360, 650 ]
  }
 }
};
Usine.applyPrices(Usine.Site, Usine.Prices);
