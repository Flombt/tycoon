// Toute la matière du jeu : lieux, prix, durées, objectifs. Aucun calcul ici.
// Équivalent de js/config/site.js : les deux fichiers portent les mêmes nombres.
namespace Orbitri
{
    public sealed class ZoneSpec { public string Name; public double Cost; public int Need; }

    // Share = part des arrivages, Base = gain d'un objet, Sec = durée d'un traitement
    public sealed class LineSpec
    {
        public string Id, Name, Mat, Color;
        public int Zone, Share, Base;
        public double[] At, Cost;
        public double Sec, Open;
    }

    // Gap : 9 pas de tapis exactement (Beat), soit 200 objets par minute. Hold : une barge d’aval qui attend plus longtemps passe avant celles d’amont.
    public sealed class BeltSpec { public double Speed = .68 * Site.HZ / 9, Gap = .68, OutSpeed = 3, OutGap = .7; public int Beat = 9, Hold = 90; }

    public sealed class DockSpec
    {
        public string Name = "Le Quai";
        public int[] Bays = { 1, 1, 2, 2, 2, 3, 3, 3, 4, 4 }, Load = { 6, 9, 8, 10, 13, 12, 14, 17, 16, 20 };
        public double[] Cost = { 60, 240, 750, 2400, 6000, 13000, 25000, 46000, 72000 };
        public int Drop = 36, Travel = 105, Leave = 75, First = 115, Crowd = 60;
        public int[] Gap = { 60, 198 };
    }

    public sealed class ScannerSpec
    {
        public string Name = "Le Portique";
        public double Rate = 26, LevelGain = .7, SpeedGain = .115;
        public double[] Cost = { 150, 1500, 9000, 45000 }, Speed = { 35, 42000 };
    }

    public sealed class PadSpec
    {
        public string Name = "L’Envol";
        public int[] Pads = { 1, 1, 2, 2, 3 }, Cap = { 5, 8, 8, 12, 14 };
        public int Flight = 240, Quiet = 180, Load = 9, Seal = 14;
        public double[] Cost = { 220, 2000, 11000, 50000 }, Fare = { 120, 45000 };
        public double FareGain = .05;
    }

    public sealed class BurnerSpec
    {
        public string Name = "L’Incinérateur";
        public double[] Pay = { 1, 3, 8, 20, 50 }, Cost = { 120, 1100, 6000, 30000 };
    }

    public sealed class SeasonSpec { public int Income = 50, Price = 25, Level = 3; }
    // Une épave se présente : 50 objets à trier, remorqués pour de vrai jusqu'au tapis.
    public sealed class WreckSpec { public int Size = 50, Travel = 210, Drop = 20; }
    public sealed class FindRule { public int First = 34, Every = 80; public double Chance = .05, Bonus = 1; }
    public sealed class FindSpec { public string Id, Name; public int W; }
    public sealed class GoalSpec { public string Kind, Text; public int Target, Count; public long Reward; }

    public sealed class Site
    {
        public const int HZ = 30;
        public static readonly Site Main = new Site();

        public readonly string Id = "orbitri", Name = "Orbitri";
        public readonly int Version = 1, StartingCoins = 20, OfflineLimit = 7200;
        public readonly double OfflineRate = .2;
        public readonly BeltSpec Belt = new BeltSpec();

        // Tracés (mètres, x à droite, z au loin). Le tapis d'arrivée monte, le tapis de sortie redescend à 7 m sur sa droite.
        public readonly double[][] InPath = P(-23, -1.5, -3.5, -1.5, -3.5, 26, 27, 26, 27, 50, 8, 50);
        public readonly double[][] OutPath = P(18, -1.5, 3.5, -1.5, 3.5, 19, 34, 19, 34, 57, 12, 57);
        public readonly double[][] InEnd = P(-3.5, 20, 20.5, 26, 27, 44, 8, 50);
        public readonly double[][] OutEnd = P(3.5, 17.2, 18.2, 19, 34, 41.8, 13.5, 57);
        public readonly double[] Scan = { -3.5, 3.2 }, Bays = { -7, -11.6, -16.2, -20.8 }, Pads = { 7.4, 12.4, 17.4 };
        public readonly double WreckX = -10;
        // Sol de chaque zone : x0, z0, x1, z1. Le quai et l'envol s'élargissent avec leur niveau.
        public readonly double[][] Floors =
        {
            new[] { -7.6, -1, 7, 24.8 }, new[] { -6.4, 15.6, 25.2, 29.6 }, new[] { 23.4, 14.4, 37.6, 48.6 }, new[] { 2.6, 46.4, 38.8, 60.6 },
        };

        public readonly ZoneSpec[] Zones =
        {
            new ZoneSpec { Name = "Premier module", Cost = 0, Need = 0 },
            new ZoneSpec { Name = "Module Est", Cost = 750, Need = 2 },
            new ZoneSpec { Name = "Haute orbite", Cost = 8500, Need = 4 },
            new ZoneSpec { Name = "Anneau Nord", Cost = 36000, Need = 6 },
        };

        public readonly LineSpec[] Lines =
        {
            L("presse", "La Presse", "Ferraille", "#F2762E", 0, 0, 8.4, 22, 4, 7.3, 0, 22, 6700),
            L("granuleur", "Le Granuleur", "Plastique", "#F2609E", 0, 0, 14.8, 19, 7, 8.5, 60, 38, 9000),
            L("verrerie", "La Verrerie", "Verre", "#2FC4E0", 1, 9, 22.5, 16, 15, 10.3, 800, 360, 14000),
            L("atelier", "L’Atelier", "Circuits", "#43B65A", 1, 16, 22.5, 14, 28, 11.4, 2300, 1100, 20000),
            L("centrale", "La Centrale", "Batteries", "#F4B71C", 2, 30.5, 32, 12, 54, 13.7, 7000, 3400, 29000),
            L("corolle", "La Corolle", "Panneaux", "#4A66E8", 2, 30.5, 39.4, 10, 100, 16.3, 17000, 8400, 40000),
            L("etoile", "Le Cœur d’étoile", "Noyaux", "#9A55F5", 3, 18, 53.5, 7, 240, 22, 40000, 17000, 53000),
        };
        public readonly int[] Slots = { 1, 2, 2, 3, 3 }, Hopper = { 3, 4, 5, 6, 8 };
        // Prix d'une ligne : de Cost[0] à Cost[1], en progression géométrique sur ses neuf pas de Cadence et de Valeur.
        public readonly double[] LevelCost = { 1.6, 1.85 };
        public readonly int[] LevelWork = { 3, 5, 8, 12 };
        public readonly int Steps = 9;
        public readonly double LevelGain = .3, FareGain = .15, SpeedGain = .1, SpeedCurve = .6;

        public readonly DockSpec Dock = new DockSpec();
        public readonly ScannerSpec Scanner = new ScannerSpec();
        public readonly PadSpec Pad = new PadSpec();
        public readonly BurnerSpec Burner = new BurnerSpec();
        public readonly SeasonSpec Season = new SeasonSpec();
        public readonly int CleanTarget = 9000;
        public readonly string[] Planets = { "Azurine", "Ocrelune", "Verdance", "Givre-Rose" };
        public readonly WreckSpec Wreck = new WreckSpec();
        public readonly FindRule Find = new FindRule();

        public readonly FindSpec[] Finds =
        {
            F("canard", "Canard de bain", 6), F("tasse", "Tasse du capitaine", 6), F("cle", "Clé de 12", 6), F("ballon", "Ballon perdu", 6),
            F("cactus", "Cactus en pot", 5), F("gant", "Gant égaré", 5), F("reveil", "Réveil cassé", 5), F("theiere", "Théière", 4),
            F("photo", "Appareil photo", 4), F("nain", "Nain de jardin", 3), F("fusee", "Fusée en bois", 3), F("guitare", "Guitare", 3),
            F("globe", "Boule à neige", 2), F("disque", "Disque doré", 2), F("casque", "Casque ancien", 1), F("couronne", "Couronne", 1),
        };

        public readonly GoalSpec[] Goals =
        {
            G("hand", -1, 3, 10, "Sauver 3 objets à la main"),
            G("open", 1, 1, 25, "Installer le Granuleur"),
            G("sorted", -1, 60, 80, "Recycler 60 objets"),
            G("dock", -1, 2, 120, "Quai au niveau 2"),
            G("level", 0, 2, 150, "Presse au niveau 2"),
            G("finds", -1, 2, 250, "Attraper 2 trouvailles"),
            G("zone", -1, 2, 600, "Ouvrir le Module Est"),
            G("open", 2, 1, 600, "Installer la Verrerie"),
            G("sorted", -1, 500, 1500, "Recycler 500 objets"),
            G("open", 3, 1, 2500, "Installer l’Atelier"),
            G("clean", -1, 10, 4000, "Nettoyer 10 % de l’orbite"),
            G("zone", -1, 3, 3000, "Ouvrir la Haute orbite"),
            G("open", 4, 1, 3500, "Installer la Centrale"),
            G("finds", -1, 8, 5000, "Réunir 8 trouvailles"),
            G("open", 5, 1, 6000, "Installer la Corolle"),
            G("clean", -1, 40, 10000, "Nettoyer 40 % de l’orbite"),
            G("zone", -1, 4, 14000, "Ouvrir l’Anneau Nord"),
            G("open", 6, 1, 20000, "Allumer le Cœur d’étoile"),
            G("level", 6, 5, 50000, "Cœur d’étoile au niveau 5"),
            G("clean", -1, 100, 100000, "Rendre le ciel à la planète"),
        };

        static double[][] P(params double[] v)
        {
            var r = new double[v.Length / 2][];
            for (int i = 0; i < r.Length; i++) r[i] = new[] { v[2 * i], v[2 * i + 1] };
            return r;
        }
        static LineSpec L(string id, string name, string mat, string color, int zone, double x, double z, int share, int pay, double sec, double open, double a, double b) =>
            new LineSpec { Id = id, Name = name, Mat = mat, Color = color, Zone = zone, At = new[] { x, z }, Share = share, Base = pay, Sec = sec, Open = open, Cost = new[] { a, b } };
        static FindSpec F(string id, string name, int w) => new FindSpec { Id = id, Name = name, W = w };
        static GoalSpec G(string kind, int target, int count, long reward, string text) =>
            new GoalSpec { Kind = kind, Target = target, Count = count, Reward = reward, Text = text };
    }
}
