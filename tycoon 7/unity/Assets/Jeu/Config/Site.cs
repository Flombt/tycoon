// Le « Site.json » de cette ville : quartiers, biens, prix, repères. Port de js/config/site.js.
// Unités : le mètre. x va vers l'est, z vers le sud (vers le joueur), y vers le haut.
// La vue seule convertit vers le repère d'Unity : aucun signe n'est retourné ici.
using System;
using System.Linq;

namespace ClesEnMain
{
    public sealed class Quartier { public string id, nom; public double prix; public int ouverts; }
    public sealed class Niveau { public int bureaux, file, places, voitures; public double prix, chantier; }
    public sealed class Unite
    {
        public double x, z;
        public double[] porte, trottoir, panneau, cadran;
        public double[][] via = Array.Empty<double[]>();
        public int etage = -1;
        public bool banniere;
    }
    public sealed class Quai { public double x, z; public char cap; public double[] pied; }  // cap : o, s, n
    public sealed class Lieu
    {
        public string id, role, nom, bien, metier;       // role : accueil, notaire, garage, bien
        public int quartier;
        public bool ouvert;
        public double attrait, commission, visite, sejour, secondes;
        public double[] cadre, facade, deco, standing, vitesse, equipe, honoraires;
        public Niveau[] niveaux;
        public Unite[] unites = Array.Empty<Unite>();
        public Quai[] quais = Array.Empty<Quai>();
        public double[] PrixA => deco ?? vitesse;
    }
    public sealed class Stationnement { public string nom, metier; public double[] cadre, prix, chantier; public int[] places; }
    public sealed class Objectif { public string nom, type, cible; public double but, prime; }

    public static class Site
    {
        // Axes des rues : avenues nord-sud, puis boulevard, rue des Tilleuls, rue Haute.
        public const double A = -22, B = 22, C = -62, D = 62, Z0 = 14, S1 = -22, S2 = -58;
        // Distance à l'axe : ligne des piétons, place en bordure.
        public const double TROTTOIR = 6.4, POCHE = 4.3;

        public const int schema = 1;
        public const string id = "cles-en-main", titre = "Clés en Main";
        public const double depart = 600, marche = 2.8, absenceMax = 7200, absenceTaux = .2;
        public const int chauffe = 70;

        // Une nouvelle ville reprend le plan, change les saisons et ajoute 50 % aux commissions.
        public static readonly string[] villes = { "Saint-Aubin", "Valmoré", "Port-Lanoy", "Montfleury", "Aigueblanche", "Beaulieu-le-Vieux" };
        public const double villeGains = 50, villePrix = 7;

        static double[] P(params double[] v) => v;
        static Quai Q(double x, double z, char cap) => new Quai { x = x, z = z, cap = cap };
        static Niveau[] Places(params double[] v)          // places, prix, chantier
        {
            var r = new Niveau[v.Length / 3];
            for (int i = 0; i < r.Length; i++) r[i] = new Niveau { places = (int)v[i * 3], prix = v[i * 3 + 1], chantier = v[i * 3 + 2] };
            return r;
        }
        static Unite[] Maisons(double[] xs, double z) => xs.Select(x => new Unite
        {
            x = x, z = z, porte = P(x + .9, z), trottoir = P(x + .9, z > S1 ? Z0 - 7.2 : S1 - TROTTOIR),
            panneau = P(x - 1.5, 0, z + 1.4), cadran = P(x, 8.2, z - 3)
        }).ToArray();
        static Unite[] Ordre(Unite[] liste, params int[] rang) => rang.Select(i => liste[i]).ToArray();

        public static readonly Quartier[] quartiers =
        {
            new Quartier { id = "bourg", nom = "Le Bourg", prix = 0, ouverts = 0 },
            new Quartier { id = "jardins", nom = "Les Jardins", prix = 26000, ouverts = 4 },
            new Quartier { id = "lac", nom = "Le Lac", prix = 230000, ouverts = 7 },
            new Quartier { id = "hauteurs", nom = "Les Hauteurs", prix = 1500000, ouverts = 9 }
        };

        public static readonly Lieu[] lieux =
        {
            new Lieu
            {
                id = "agence", role = "accueil", quartier = 0, ouvert = true, nom = "Agence", metier = "Conseillère", attrait = 1,
                cadre = P(-7, 0, -7, 5, 7, 4.4),
                niveaux = new[]
                {
                    new Niveau { bureaux = 1, file = 4, prix = 0, chantier = 2 }, new Niveau { bureaux = 2, file = 5, prix = 4200, chantier = 4 },
                    new Niveau { bureaux = 3, file = 6, prix = 34000, chantier = 7 }, new Niveau { bureaux = 4, file = 7, prix = 260000, chantier = 10 },
                    new Niveau { bureaux = 5, file = 8, prix = 1500000, chantier = 14 }
                },
                secondes = 3.4,
                // conseillers : un de plus à chaque palier
                equipe = P(900, 3200, 9500, 26000, 64000, 150000, 330000, 640000, 1150000, 1900000, 3000000),
                honoraires = P(1800, 14000, 95000, 620000)
            },
            new Lieu
            {
                id = "notaire", role = "notaire", quartier = 0, ouvert = true, nom = "Notaire", metier = "Notaire", attrait = .6,
                cadre = P(7.5, 0, -7, 14.6, 7, 1.6),
                niveaux = new[]
                {
                    new Niveau { bureaux = 1, prix = 0, chantier = 2 }, new Niveau { bureaux = 2, prix = 7500, chantier = 4 },
                    new Niveau { bureaux = 3, prix = 70000, chantier = 7 }, new Niveau { bureaux = 4, prix = 420000, chantier = 10 },
                    new Niveau { bureaux = 5, prix = 1700000, chantier = 14 }
                },
                secondes = 6, vitesse = P(2200, 15000, 110000, 700000)
            },
            new Lieu
            {
                id = "tilleuls", role = "bien", quartier = 0, ouvert = true, nom = "Rue des Tilleuls", bien = "Maisons de ville", metier = "Architecte",
                attrait = 1, commission = 620, visite = 5, sejour = 30,
                cadre = P(-15, 0, -39.5, 15, 8, -30.5),
                niveaux = Places(2, 0, 2, 3, 2400, 4, 4, 8200, 6, 5, 26000, 8, 6, 78000, 10),
                deco = P(1100, 4200, 15000, 52000), standing = P(1400, 5600, 20000, 68000),
                unites = Ordre(Maisons(P(-12.5, -7.5, -2.5, 2.5, 7.5, 12.5), -31), 2, 3, 1, 4, 0, 5),
                quais = new[] { Q(-10, S1 - POCHE, 'o'), Q(-3, S1 - POCHE, 'o'), Q(4, S1 - POCHE, 'o'), Q(11, S1 - POCHE, 'o') },
                facade = P(-14.6, -29.7, 14.6, -29.7)
            },
            new Lieu
            {
                id = "lilas", role = "bien", quartier = 0, ouvert = false, nom = "Résidence des Lilas", bien = "Appartements", metier = "Architecte",
                attrait = 1, commission = 980, visite = 5.5, sejour = 50,
                cadre = P(-49, 0, -7, -35, 15, 3),
                niveaux = Places(2, 5200, 5, 3, 9800, 6, 4, 24000, 8, 5, 64000, 10, 6, 165000, 12),
                deco = P(3000, 9500, 32000, 105000), standing = P(3800, 12500, 42000, 140000),
                unites = Enumerable.Range(0, 6).Select(i => new Unite
                {
                    x = -42, z = 3, porte = P(-42, 3), trottoir = P(-42, Z0 - 7.2), etage = i,
                    panneau = P(-45.6 + (i % 2) * 7.2, 1.55 + i * 2.7, 3.62), banniere = true, cadran = P(-46 + (i % 2) * 8, 2.6 + i * 2.7, 3.4)
                }).ToArray(),
                quais = new[] { Q(A - POCHE, -9, 's'), Q(A - POCHE, -1.5, 's') },
                facade = P(-50, 4.9, -34, 4.9)
            },
            new Lieu
            {
                id = "garage", role = "garage", quartier = 1, ouvert = false, nom = "Garage", metier = "Mécanicien", attrait = .3,
                cadre = P(-15, 0, -15.2, -8.2, 4, -1),
                niveaux = new[]
                {
                    new Niveau { voitures = 1, prix = 16000, chantier = 4 }, new Niveau { voitures = 2, prix = 42000, chantier = 6 },
                    new Niveau { voitures = 3, prix = 130000, chantier = 8 }, new Niveau { voitures = 4, prix = 420000, chantier = 10 },
                    new Niveau { voitures = 6, prix = 1250000, chantier = 12 }
                },
                vitesse = P(18000, 76000, 330000, 1100000)
            },
            new Lieu
            {
                id = "pavillons", role = "bien", quartier = 1, ouvert = false, nom = "Les Pavillons", bien = "Maisons avec jardin", metier = "Architecte",
                attrait = 1.2, commission = 1900, visite = 6, sejour = 95,
                cadre = P(28.6, 0, -15.4, 55.4, 7, 3),
                niveaux = Places(1, 19000, 5, 2, 27000, 6, 3, 60000, 8, 4, 145000, 10, 5, 330000, 12),
                deco = P(9500, 28000, 90000, 270000), standing = P(12000, 36000, 115000, 340000),
                unites = Maisons(P(42, 33, 51), 1.2).Concat(P(37.5, 46.5).Select(x => new Unite
                {
                    x = x, z = -8.6, porte = P(x + .9, -8.6), trottoir = P(x + .9, -7), panneau = P(x - 1.9, 0, -7.7), cadran = P(x, 8, -11.5)
                })).ToArray(),
                quais = new[] { Q(B + POCHE, 1.5, 'n'), Q(B + POCHE, -5.5, 'n'), Q(B + POCHE, -12, 'n') },
                facade = P(29, 5, 55, 5)
            },
            new Lieu
            {
                id = "lofts", role = "bien", quartier = 1, ouvert = false, nom = "La Manufacture", bien = "Lofts", metier = "Architecte",
                attrait = 1.3, commission = 2900, visite = 6, sejour = 105,
                cadre = P(28.8, 0, -44, 55.2, 9, -32),
                niveaux = Places(2, 58000, 6, 3, 74000, 8, 4, 155000, 9, 5, 330000, 11, 6, 700000, 13),
                deco = P(24000, 70000, 210000, 600000), standing = P(30000, 88000, 265000, 760000),
                unites = Ordre(P(31, 35.4, 39.8, 44.2, 48.6, 53).Select(x => new Unite
                {
                    x = x, z = -32, porte = P(x + .9, -32), trottoir = P(x + .9, S1 - TROTTOIR), panneau = P(x - 1.2, 0, -30.3), cadran = P(x, 8.6, -35)
                }).ToArray(), 2, 3, 1, 4, 0, 5),
                quais = new[] { Q(33, S1 - POCHE, 'o'), Q(41, S1 - POCHE, 'o'), Q(49, S1 - POCHE, 'o') },
                facade = P(29, -29.7, 55, -29.7)
            },
            new Lieu
            {
                id = "peniches", role = "bien", quartier = 2, ouvert = false, nom = "Port des Saules", bien = "Péniches", metier = "Capitaine",
                attrait = 1.5, commission = 4800, visite = 6.5, sejour = 135,
                cadre = P(-84, -1, -31, -72.6, 4.4, 1),
                niveaux = Places(1, 155000, 5, 2, 175000, 6, 3, 330000, 8, 4, 680000, 10, 5, 1350000, 12),
                deco = P(62000, 170000, 480000, 1250000), standing = P(78000, 215000, 600000, 1550000),
                unites = Ordre(P(-2, -8.5, -15, -21.5, -28).Select(z => new Unite
                {
                    x = -78.4, z = z, porte = P(-74, z), trottoir = P(C - TROTTOIR, z), panneau = P(-70.6, .1, z + 1.7), cadran = P(-78.4, 5, z)
                }).ToArray(), 2, 1, 3, 0, 4),
                quais = new[] { Q(C - POCHE, -13, 's'), Q(C - POCHE, -5.5, 's'), Q(C - POCHE, 2, 's') },
                facade = P(-70.4, -31, -70.4, 1)
            },
            new Lieu
            {
                id = "villas", role = "bien", quartier = 2, ouvert = false, nom = "Villas du Lac", bien = "Villas avec piscine", metier = "Architecte",
                attrait = 1.7, commission = 7600, visite = 7, sejour = 165,
                cadre = P(-55.4, 0, -50.5, -28.6, 7, -30.5),
                niveaux = Places(1, 330000, 6, 2, 380000, 8, 3, 720000, 10, 4, 1400000, 12, 5, 2700000, 14),
                deco = P(130000, 360000, 980000, 2500000), standing = P(165000, 450000, 1200000, 3100000),
                unites = Maisons(P(-42, -33, -51), -32).Concat(P(-46.5, -37.5).Select(x => new Unite
                {
                    x = x, z = -42.6, porte = P(x + .9, -42.6), trottoir = P(x + .9, -40.8), panneau = P(x - .6, 0, -41.6), cadran = P(x, 7, -46)
                })).ToArray(),
                quais = new[] { Q(-35, S1 - POCHE, 'o'), Q(-42, S1 - POCHE, 'o'), Q(-49, S1 - POCHE, 'o') },
                facade = P(-55, -29.7, -29, -29.7)
            },
            new Lieu
            {
                id = "tour", role = "bien", quartier = 3, ouvert = false, nom = "Tour Horizon", bien = "Appartements avec vue", metier = "Architecte",
                attrait = 2, commission = 12000, visite = 7, sejour = 200,
                cadre = P(35.6, 0, -80.4, 48.4, 34, -67.6),
                niveaux = Places(2, 1700000, 8, 4, 1500000, 10, 6, 2500000, 12, 8, 4200000, 14, 10, 7000000, 16),
                deco = P(520000, 1300000, 3000000, 6400000), standing = P(640000, 1600000, 3700000, 7800000),
                unites = Enumerable.Range(0, 10).Select(i => new Unite
                {
                    x = 42, z = -67.6, porte = P(42, -67.6), trottoir = P(42, S2 - TROTTOIR), etage = i,
                    panneau = P(38.4 + (i % 2) * 7.2, 5.5 + i * 3, -67.36), banniere = true, cadran = P(38 + (i % 2) * 8, 6 + i * 3, -67.6)
                }).ToArray(),
                quais = new[] { Q(34, S2 - POCHE, 'o'), Q(42, S2 - POCHE, 'o'), Q(50, S2 - POCHE, 'o') },
                facade = P(30, -65.6, 54, -65.6)
            },
            new Lieu
            {
                id = "chateau", role = "bien", quartier = 3, ouvert = false, nom = "Domaine du Château", bien = "Suites de château", metier = "Intendante",
                attrait = 2.6, commission = 21000, visite = 8, sejour = 250,
                cadre = P(-14.6, 0, -87, 14.6, 14, -73),
                niveaux = Places(1, 3400000, 10, 2, 3200000, 12, 3, 5000000, 14, 4, 7800000, 16, 5, 12000000, 20),
                deco = P(1200000, 2900000, 6200000, 12000000), standing = P(1500000, 3500000, 7400000, 14500000),
                // le logis, les deux ailes, puis les deux tours
                unites = new[] { P(0, -75.4), P(-7.4, -76.4), P(7.4, -76.4), P(-12.4, -76.2), P(12.4, -76.2) }.Select(p => new Unite
                {
                    x = p[0], z = p[1], porte = p, trottoir = P(0, S2 - TROTTOIR), via = new[] { P(0, -72.6), P(p[0], -72.6) },
                    panneau = P(p[0] + (p[0] > 8 ? -1.5 : 1.5), 0, -73.6), cadran = P(p[0], p[0] == 0 ? 11.5 : 9.5, -79)
                }).ToArray(),
                quais = new[] { Q(-9, S2 - POCHE, 'o'), Q(9, S2 - POCHE, 'o') },
                facade = P(-14.6, -65.6, 14.6, -65.6)
            }
        };

        public static readonly Stationnement parking = new Stationnement
        {
            nom = "Parking", metier = "Voiturier", cadre = P(-12, 0, 21, 12, 3, 35),
            places = new[] { 4, 6, 8, 10, 12, 15, 18, 21, 24, 28 },
            prix = P(0, 1300, 4600, 13000, 38000, 100000, 260000, 620000, 1300000, 2600000),
            chantier = P(2, 3, 3, 4, 4, 5, 6, 7, 8, 9)
        };

        static Objectif O(string nom, string type, double but, double prime, string cible = null) => new Objectif { nom = nom, type = type, but = but, prime = prime, cible = cible };
        public static readonly Objectif[] objectifs =
        {
            O("Première vente", "ventes", 1, 400),
            O("Recruter un conseiller", "equipe", 2, 500),
            O("5 ventes", "ventes", 5, 900),
            O("Ouvrir la résidence des Lilas", "niveau", 1, 2000, "lilas"),
            O("20 ventes", "ventes", 20, 4000),
            O("Parking au niveau 3", "parking", 3, 4500),
            O("Ouvrir Les Jardins", "quartiers", 2, 9000),
            O("Un pavillon à vendre", "niveau", 1, 9000, "pavillons"),
            O("Première voiture d’agence", "niveau", 1, 12000, "garage"),
            O("Quatre étoiles", "etoiles", 40, 20000),
            O("100 ventes", "ventes", 100, 40000),
            O("Ouvrir Le Lac", "quartiers", 3, 60000),
            O("Une péniche à quai", "niveau", 1, 60000, "peniches"),
            O("Six conseillers", "equipe", 6, 90000),
            O("300 ventes", "ventes", 300, 180000),
            O("Ouvrir Les Hauteurs", "quartiers", 4, 350000),
            O("La tour Horizon", "niveau", 1, 400000, "tour"),
            O("Le château", "niveau", 1, 900000, "chateau"),
            O("1 000 ventes", "ventes", 1000, 2500000),
            O("Parking au niveau 10", "parking", 10, 3000000)
        };

        static Site() => Prices.Appliquer();
    }
}
