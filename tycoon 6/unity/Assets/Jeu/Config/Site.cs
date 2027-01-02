// Port de js/config/site.js : tout ce qui décrit CE jeu.
// Les prix viennent de Prices.cs, calculé par Tests/Economy.cs. Ne pas les saisir ici.
using System;

namespace Trone
{
    public sealed class Level { public int slots, queue; public double seconds, cost, workSeconds; }
    public sealed class Bay { public int bays, load; public double gap, cost, workSeconds; }
    public sealed class Zone { public string id, label; public double cost; public int needOpen; }
    public sealed class Goal { public string label, kind, target; public int count; public double reward; }
    public sealed class Parking { public string label; public Bay[] levels; }
    public sealed class Season { public int incomePercent, pricePercent; }

    public sealed class Facility
    {
        public string id, label, unit, lane, role, speedLabel, fareLabel, doing;
        public int zone, openLevel, fare;
        public double at;
        public bool batch, hidden, star;
        public Level[] levels;
        public double[] speedCosts, fareCosts;
    }

    // Le rythme des camions. ouverture : secondes avant la première presse et le premier camion ; avance : mètres déjà parcourus par le premier ;
    // ecart : irrégularité des arrivées ; plein, vide : attente allongée quand il ne reste qu'une porte, raccourcie sinon ; sejour : secondes à quai, tirées au sort.
    public sealed class Trafic { public double ouverture, avance, ecart, plein, vide, sejourMin, sejourMax; }

    public sealed class SiteSpec
    {
        public int schema;
        public string id, title, theme, eventName, groupName;
        public double startingCoins, offlineLimitSeconds, offlineRate, warmSeconds, beltSpeed;
        public Trafic trafic;
        public Zone[] zones;
        public Facility[] facilities;
        public Parking parking;
        public Goal[] goals;
        public Season season;

        // Une description neuve partage les textes, jamais les prix : le banc d'essai modifie les siens.
        public SiteSpec Copy() => Site.Poser(Site.Neuf(), Site.Relever(this));
    }

    public sealed class PrixAtelier { public double[] niveaux, vitesse, tarif; }
    public sealed class Prix { public double depart; public PrixAtelier[] ateliers; public double[] quai, zones, objectifs; }

    public static class Site
    {
        // Le site du jeu, prix posés.
        public static readonly SiteSpec Courant = Poser(Neuf(), Prices.Table);

        // Cinq paliers par atelier : places, secondes, file. Le modèle 3D change à chaque palier.
        static Level[] Postes(double secondes, int[] places = null, int[] file = null)
        {
            places = places ?? new[] { 1, 2, 3, 4, 5 };
            file = file ?? new[] { 4, 5, 6, 7, 7 };
            return Array.ConvertAll(new[] { 0, 1, 2, 3, 4 }, k => new Level { slots = places[k], seconds = secondes, queue = file[k], workSeconds = 3 + k });
        }

        public static SiteSpec Neuf()
        {
            // lane : bras du tapis (L monte à gauche, R descend à droite, T et B aile est). at : centre sur ce bras.
            var facilities = new[]
            {
                new Facility { id = "moulage", label = "Moulage", unit = "moulées", zone = 0, lane = "L", at = 5, role = "source", openLevel = 1, fare = 3,
                    speedLabel = "Mouleurs", fareLabel = "Argile", doing = "Au moulage", levels = Postes(6.8) },
                new Facility { id = "emaillage", label = "Émaillage", unit = "émaillées", zone = 0, lane = "L", at = 15, role = "work", openLevel = 0, fare = 3,
                    speedLabel = "Émailleurs", fareLabel = "Émail", doing = "À l’émaillage", levels = Postes(5.2) },
                new Facility { id = "four", label = "Four", unit = "cuites", zone = 0, lane = "L", at = 25, role = "work", batch = true, hidden = true, openLevel = 1, fare = 2,
                    speedLabel = "Chauffe", fareLabel = "Cuisson", doing = "Au four", levels = Postes(6.6, new[] { 3, 5, 7, 9, 12 }) },
                new Facility { id = "chasse", label = "Chasses d’eau", unit = "équipées", zone = 1, lane = "L", at = 36, role = "work", openLevel = 0, fare = 6,
                    speedLabel = "Plombiers", fareLabel = "Mécanisme", doing = "Pose du réservoir", levels = Postes(5.2) },
                new Facility { id = "decor", label = "Décor peint", unit = "peintes", zone = 1, lane = "L", at = 46, role = "work", openLevel = 0, fare = 7,
                    speedLabel = "Peintres", fareLabel = "Motifs", doing = "Au décor", levels = Postes(5.2) },
                new Facility { id = "jets", label = "Jets et musique", unit = "connectées", zone = 2, lane = "T", at = 10, role = "work", openLevel = 0, fare = 10,
                    speedLabel = "Techniciens", fareLabel = "Options", doing = "Réglage des jets", levels = Postes(5.2) },
                new Facility { id = "dorure", label = "Dorure", unit = "dorées", zone = 2, lane = "T", at = 24, role = "work", openLevel = 0, fare = 13,
                    speedLabel = "Doreurs", fareLabel = "Carats", doing = "À la dorure", levels = Postes(5.2) },
                new Facility { id = "royal", label = "Trône royal", unit = "couronnées", zone = 2, lane = "B", at = 21, role = "work", star = true, openLevel = 0, fare = 18,
                    speedLabel = "Tapissiers", fareLabel = "Velours", doing = "Au couronnement", levels = Postes(5.2) },
                new Facility { id = "essai", label = "Banc d’essai", unit = "testées", zone = 1, lane = "R", at = 46, role = "work", star = true, batch = true, openLevel = 0, fare = 9,
                    speedLabel = "Testeurs", fareLabel = "Pression", doing = "Au banc d’essai", levels = Postes(3.4, new[] { 2, 3, 4, 5, 6 }) },
                new Facility { id = "papier", label = "Dérouleurs", unit = "garnies", zone = 1, lane = "R", at = 36, role = "work", openLevel = 0, fare = 7,
                    speedLabel = "Poseurs", fareLabel = "Douceur", doing = "Pose du dérouleur", levels = Postes(5.2) },
                new Facility { id = "abattants", label = "Abattants", unit = "montées", zone = 0, lane = "R", at = 25, role = "work", openLevel = 0, fare = 4,
                    speedLabel = "Monteurs", fareLabel = "Assise", doing = "Pose de l’abattant", levels = Postes(5.2) },
                new Facility { id = "emballage", label = "Emballage", unit = "emballées", zone = 0, lane = "R", at = 15, role = "work", openLevel = 0, fare = 4,
                    speedLabel = "Emballeurs", fareLabel = "Finition", doing = "À l’emballage", levels = Postes(5.2) },
                new Facility { id = "expedition", label = "Expédition", unit = "livrées", zone = 0, lane = "R", at = 4, role = "gate", openLevel = 1, fare = 1,
                    speedLabel = "Cadence", fareLabel = "Livraison", doing = "En stock", levels = Postes(5, new[] { 1, 2, 3, 4, 5 }, new[] { 12, 18, 24, 36, 48 }) },
            };
            foreach (var f in facilities) { f.speedCosts = new double[4]; f.fareCosts = new double[4]; }

            // Dix niveaux de quai : nombre de portes, chargement d'un camion, intervalle entre deux commandes.
            int[] quais = { 1, 2, 2, 3, 3, 4, 4, 5, 5, 6 }, charge = { 5, 5, 6, 7, 8, 9, 10, 12, 14, 16 };
            double[] pause = { 22, 20, 18.5, 17.5, 16.5, 16, 15.5, 15, 14.5, 14 };
            var bays = new Bay[quais.Length];
            for (int k = 0; k < bays.Length; k++) bays[k] = new Bay { bays = quais[k], load = charge[k], gap = pause[k], workSeconds = 3 + k * 0.4 };

            Goal G(string label, string kind, int count, string target = null) => new Goal { label = label, kind = kind, count = count, target = target, reward = 10 };
            return new SiteSpec
            {
                schema = 2, id = "trone-et-cie", title = "Trône & Cie", theme = "usine de toilettes",
                startingCoins = 60, offlineLimitSeconds = 7200, offlineRate = 0.2, warmSeconds = 0, beltSpeed = 2.4,
                trafic = new Trafic { ouverture = 1.5, avance = 88, ecart = 0.25, plein = 1, vide = 0.75, sejourMin = 110, sejourMax = 180 },
                eventName = "Fourgon du plombier", groupName = "Commande du festival",
                zones = new[]
                {
                    new Zone { id = "atelier", label = "L’Atelier", needOpen = 0 },
                    new Zone { id = "confort", label = "Hall Confort", needOpen = 5 },
                    new Zone { id = "royale", label = "Aile Royale", needOpen = 9 },
                },
                facilities = facilities,
                parking = new Parking { label = "Quai des camions", levels = bays },
                goals = new[]
                {
                    G("Livrer 10 cuvettes", "served", 10),
                    G("Ouvrir l’émaillage", "level", 1, "emaillage"),
                    G("Livrer 60 cuvettes", "served", 60),
                    G("Ouvrir 5 ateliers", "open", 5),
                    G("Agrandir le quai au niveau 3", "parking", 3),
                    G("Construire le Hall Confort", "zone", 2),
                    G("Ouvrir le banc d’essai", "level", 1, "essai"),
                    G("Livrer 600 cuvettes", "served", 600),
                    G("Atteindre 4 étoiles", "stars", 40),
                    G("Construire l’Aile Royale", "zone", 3),
                    G("Agrandir le quai au niveau 7", "parking", 7),
                    G("Couronner le premier trône", "level", 1, "royal"),
                    G("Livrer 3 000 cuvettes", "served", 3000),
                    G("Finir le trône royal", "level", 5, "royal"),
                },
                season = new Season { incomePercent = 50, pricePercent = 7 },
            };
        }

        // Pose les prix calculés sur la description. Le banc l'appelle avec ses propres essais.
        public static SiteSpec Poser(SiteSpec site, Prix prix)
        {
            if (prix == null) return site;
            site.startingCoins = prix.depart;
            for (int i = 0; i < site.facilities.Length; i++)
            {
                var f = site.facilities[i]; var p = prix.ateliers[i];
                for (int k = 0; k < p.niveaux.Length; k++) f.levels[k].cost = p.niveaux[k];
                f.speedCosts = (double[])p.vitesse.Clone(); f.fareCosts = (double[])p.tarif.Clone();
            }
            for (int k = 0; k < prix.quai.Length; k++) site.parking.levels[k].cost = prix.quai[k];
            for (int k = 0; k < prix.zones.Length; k++) site.zones[k].cost = prix.zones[k];
            for (int k = 0; k < prix.objectifs.Length; k++) site.goals[k].reward = prix.objectifs[k];
            return site;
        }

        public static Prix Relever(SiteSpec s) => new Prix
        {
            depart = s.startingCoins,
            ateliers = Array.ConvertAll(s.facilities, f => new PrixAtelier { niveaux = Array.ConvertAll(f.levels, l => l.cost), vitesse = (double[])f.speedCosts.Clone(), tarif = (double[])f.fareCosts.Clone() }),
            quai = Array.ConvertAll(s.parking.levels, l => l.cost), zones = Array.ConvertAll(s.zones, z => z.cost), objectifs = Array.ConvertAll(s.goals, g => g.reward),
        };
    }
}
