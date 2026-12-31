// L'usine : port de js/config/site.js. Le domaine, sans aucun prix.
// Les prix viennent de Prices.cs, produit par Tests (« prices »). Ne pas les écrire ici.
using System;
using System.Linq;

namespace Usine
{
    public sealed class Facility
    {
        public string id, label, role, verb, team, sign, color;
        public int zone, openLevel;
        public double x, z, fare, seconds, appeal;
        public int dir;                       // sens de circulation : +1 vers l'est, −1 vers l'ouest
        public int[] slots, queue;            // postes par niveau ; places de la file (showroom)
        public double[] pace, work;           // durée relative et durée des travaux, par niveau
        public string[] stages;
        public long[] costs, speedCosts, fareCosts;
    }

    public sealed class Zone
    {
        public string id, label;
        public long cost;
        public int needOpen;
        public double[][] land;               // rectangles [x0, x1, z0, z1]
    }

    public sealed class ParkingLevel { public int stalls; public long cost; public double work; }
    public sealed class Parking { public string label; public double stall; public ParkingLevel[] levels; }
    public sealed class Goal { public string label, kind, target; public int count; public long reward; }

    public sealed class SiteSpec
    {
        public string id = "car-factory", title = "Car Factory";
        public long startingCoins = 60;
        public double offlineLimitSeconds = 7200, offlineRate = .2;
        public int warmSeconds = 75;
        public double carSpeed = 4, pitch = 3, grid = 2.75, walkSpeed = 1.75, bay = 2.6;
        public int incomePercent = 50, pricePercent = 7;                         // millésime
        public double arrivalSeconds = 9.2, appealGain = .115, patience = 75;
        public Zone[] zones;
        public Facility[] facilities;
        public Parking parking;
        public Goal[] goals;

        // Applique le barème calculé, en vérifiant qu'il correspond à cette usine.
        public SiteSpec Apply(PriceSheet prices)
        {
            if (prices == null) return this;
            startingCoins = prices.start;
            foreach (var f in facilities)
            {
                if (!prices.facilities.TryGetValue(f.id, out var p) || p.levels.Length != f.slots.Length) throw new InvalidOperationException("Barème incomplet · " + f.id);
                f.costs = (long[])p.levels.Clone(); f.speedCosts = (long[])p.speed.Clone(); f.fareCosts = (long[])p.fare.Clone();
            }
            for (int i = 0; i < zones.Length; i++) zones[i].cost = prices.zones[i];
            for (int i = 0; i < parking.levels.Length; i++) parking.levels[i].cost = prices.parking[i];
            for (int i = 0; i < goals.Length; i++) goals[i].reward = prices.goals[i];
            return this;
        }
    }

    public static class Site
    {
        static double[] D(params double[] v) => v;
        static int[] N(params int[] v) => v;
        static string[] Stages(params string[] v) => v;
        static double[] Land(double x0, double x1, double z0, double z1) => new[] { x0, x1, z0, z1 };

        // Une station : x, z sur la voie. slots et pace : postes et durée relative par niveau.
        // Une station tardive ouvre déjà rapide, sinon elle étranglerait la chaîne.
        static Facility Station(string id, string label, int zone, double x, double z, int dir, double fare, double seconds, double appeal,
            int[] slots, double[] pace, string team, string sign, string color, string[] stages, int openLevel = 0, string role = "station", string verb = null) => new Facility
            {
                id = id, label = label, zone = zone, x = x, z = z, dir = dir, fare = fare, seconds = seconds, appeal = appeal, role = role, openLevel = openLevel,
                slots = slots, pace = pace, work = D(4, 5, 6, 8, 10), team = team, sign = sign, color = color, stages = stages, verb = verb
            };

        // L'usine du jeu, avec son barème.
        public static SiteSpec Create() => Blank().Apply(Prices.Sheet);

        public static SiteSpec Blank() => new SiteSpec
        {
            zones = new[]
            {
                new Zone { id = "atelier", label = "L'Atelier", needOpen = 0, land = new[] { Land(-15, 18, -8, 18) } },
                new Zone { id = "carrosserie", label = "La Carrosserie", needOpen = 3, land = new[] { Land(18, 57, -8, 18) } },
                new Zone { id = "finitions", label = "Les Finitions", needOpen = 5, land = new[] { Land(18, 57, 18, 42), Land(-20.5, 18, 17, 22), Land(-20.5, -14, -8, 22) } },
                new Zone { id = "technologie", label = "La Technologie", needOpen = 7, land = new[] { Land(-20.5, 18, 17, 42) } },
                new Zone { id = "prestige", label = "Le Circuit", needOpen = 9, land = new[] { Land(-82, -20, 2, 42), Land(-36, -20, -8, 4) } }
            },

            // Dans l'ordre de la chaîne. Chaque station ouverte ajoute une pièce visible et une valeur à la voiture.
            facilities = new[]
            {
                Station("chassis", "Châssis", 0, -8, 0, 1, 4, 7, 1, N(1, 2, 3, 4, 5), D(1, 1, 1, 1, 1), "Soudeurs", "CHÂSSIS", "#e2574c",
                    Stages("Établi", "Presse", "Grande presse", "Ligne robotisée", "Forge automatique"), openLevel: 1, verb: "Presses"),
                Station("moteurs", "Moteurs", 0, 9, 0, 1, 5, 7, 1, N(1, 2, 3, 4, 5), D(1, 1, 1, 1, .95), "Mécaniciens", "MOTEURS", "#f0a02e",
                    Stages("Palan", "Banc moteur", "Atelier V6", "Ligne hybride", "Ligne électrique")),
                Station("carrosserie", "Carrosserie", 1, 26, 0, 1, 9, 8, 1.1, N(2, 3, 4, 5, 5), D(1, 1, 1, 1, .85), "Robots", "CARROSSERIE", "#2f7fc4",
                    Stages("Marteaux", "Soudage", "Robots", "Double ligne", "Cathédrale robotisée")),
                Station("peinture", "Peinture", 1, 43, 0, 1, 12, 8, 1.1, N(2, 3, 4, 5, 5), D(1, 1, 1, 1, .85), "Peintres", "PEINTURE", "#c04a9b",
                    Stages("Pistolets", "Cabine", "Cabine double", "Bain et four", "Nuancier infini")),
                Station("habitacle", "Habitacle", 2, 43, 24, -1, 17, 6.4, 1.1, N(2, 3, 4, 4, 5), D(1, 1, 1, .85, .9), "Selliers", "HABITACLE", "#a4643a",
                    Stages("Sellerie", "Sièges cousus", "Cuir", "Salon mobile", "Première classe")),
                Station("vitrages", "Vitrages", 2, 26, 24, -1, 22, 6.4, 1.1, N(2, 3, 4, 4, 5), D(1, 1, 1, .85, .9), "Verriers", "VITRAGES", "#23a6a0",
                    Stages("Ventouses", "Pare-brise", "Toits vitrés", "Verre trempé", "Verre panoramique")),
                Station("electronique", "Électronique", 3, 9, 24, -1, 30, 7.2, 1.2, N(3, 3, 4, 4, 5), D(1, .85, .95, .82, .88), "Techniciens", "ÉLECTRONIQUE", "#6a5bd0",
                    Stages("Faisceaux", "Phares", "Capteurs", "Aide à la conduite", "Pilote automatique")),
                Station("controle", "Contrôle", 3, -8, 24, -1, 38, 7.2, 1.6, N(3, 3, 4, 4, 5), D(1, .85, .95, .82, .88), "Inspecteurs", "CONTRÔLE", "#2c9b5b",
                    Stages("Loupe", "Banc de freinage", "Tunnel lumineux", "Scanner", "Zéro défaut")),
                Station("soufflerie", "Soufflerie", 4, -25, 24, -1, 50, 7, 1.3, N(3, 3, 4, 4, 5), D(1, .85, .95, .82, .88), "Ingénieurs", "SOUFFLERIE", "#3b8fd9",
                    Stages("Ventilateur", "Turbine", "Veine fermée", "Double turbine", "Mur de vent")),
                Station("circuit", "Piste d'essai", 4, -62, 15, -1, 66, 9, 1.8, N(6, 7, 8, 9, 10), D(1, .97, .94, .9, .85), "Pilotes", "CIRCUIT", "#d8433b",
                    Stages("Piste", "Vibreurs", "Tribune", "Paddock", "Grand Prix"), role: "batch"),
                new Facility
                {
                    id = "showroom", label = "Showroom", role = "showroom", zone = 0, x = -19.5, z = -15, dir = 1, fare = 3, seconds = 9, appeal = 1.6, openLevel = 1,
                    slots = N(2, 3, 4, 5, 6), pace = D(1, 1, 1, .95, .9), work = D(4, 5, 6, 8, 10), queue = N(8, 10, 12, 15, 18), team = "Vendeurs", sign = "SHOWROOM", color = "#0f7f78",
                    stages = Stages("Comptoir", "Vitrine", "Salon", "Galerie", "Palais automobile")
                }
            },

            // Parc de livraison : dix niveaux. Une place garde son numéro d'un niveau à l'autre.
            parking = new Parking
            {
                label = "Parc de livraison", stall = 1.95,
                levels = N(6, 8, 10, 13, 16, 20, 24, 29, 34, 40).Select((stalls, k) => new ParkingLevel { stalls = stalls, work = 3 + k * .5 }).ToArray()
            },

            goals = new[]
            {
                new Goal { label = "Vendre 5 voitures", kind = "served", count = 5 },
                new Goal { label = "Ouvrir les Moteurs", kind = "level", target = "moteurs", count = 1 },
                new Goal { label = "Vendre 25 voitures", kind = "served", count = 25 },
                new Goal { label = "Châssis au niveau 2", kind = "level", target = "chassis", count = 2 },
                new Goal { label = "Ouvrir la Carrosserie", kind = "level", target = "carrosserie", count = 1 },
                new Goal { label = "Ouvrir la Peinture", kind = "level", target = "peinture", count = 1 },
                new Goal { label = "Vendre 150 voitures", kind = "served", count = 150 },
                new Goal { label = "Parc de livraison niveau 4", kind = "parking", count = 4 },
                new Goal { label = "Ouvrir les Vitrages", kind = "level", target = "vitrages", count = 1 },
                new Goal { label = "Atteindre 4 étoiles", kind = "stars", count = 40 },
                new Goal { label = "Vendre 600 voitures", kind = "served", count = 600 },
                new Goal { label = "Ouvrir le Contrôle", kind = "level", target = "controle", count = 1 },
                new Goal { label = "Ouvrir la Soufflerie", kind = "level", target = "soufflerie", count = 1 },
                new Goal { label = "Ouvrir la Piste d'essai", kind = "level", target = "circuit", count = 1 },
                new Goal { label = "Vendre 2 000 voitures", kind = "served", count = 2000 },
                new Goal { label = "Showroom au niveau 5", kind = "level", target = "showroom", count = 5 }
            }
        };
    }
}
