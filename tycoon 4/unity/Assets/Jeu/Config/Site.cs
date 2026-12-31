// Toutes les données d'équilibrage du jeu (portage de js/config/site.js). Aucune logique ici.
using System;

namespace Thock
{
    public sealed class Station { public string id, name, made; public int row; public double x, open, @base, value; }
    public sealed class Model { public string name, keys; public double mult, cost; }
    public sealed class Rarity { public string name, color; public double odds, bonus; }
    // son : voir Synth.cs. bright et click valent NaN quand le kit ne les précise pas.
    public sealed class Son { public string voice; public double pitch = 1, bright = double.NaN, click = double.NaN; }
    public sealed class Kit { public string id, name; public int r; public string[] c; public Son son; }
    public sealed class Workshop { public string name, desk, floor, line, metal, trim, belt, sky, ground, mat; }
    public sealed class Goal { public string text, metric; public int n, gems; }

    public static class Site
    {
        public const int HZ = 30;
        public const double STEP = 1.0 / HZ;

        // Machines, dans l'ordre de la ligne. x/row : position sur le serpentin.
        // open : prix d'ouverture · base : prix du niveau 2 · value : pièces ajoutées par niveau
        public static readonly Station[] STATIONS =
        {
            new Station { id = "moule", name = "Moulage", made = "Boîtier", row = 0, x = -7, open = 0d, @base = 25d, value = 5d },
            new Station { id = "circuit", name = "Circuit", made = "Circuit", row = 0, x = 0, open = 120d, @base = 180d, value = 13d },
            new Station { id = "mousse", name = "Mousse", made = "Mousse", row = 0, x = 7, open = 6000d, @base = 2600d, value = 55d },
            new Station { id = "switch", name = "Switches", made = "Switches", row = 1, x = 4.5, open = 200000d, @base = 46000d, value = 300d },
            new Station { id = "keycap", name = "Keycaps", made = "Keycaps", row = 1, x = -4.5, open = 5000000d, @base = 850000d, value = 2100d },
            new Station { id = "rgb", name = "Tunnel RGB", made = "Lumière", row = 2, x = -6.5, open = 170000000d, @base = 22000000d, value = 17000d },
            new Station { id = "test", name = "Banc de frappe", made = "Certificat", row = 2, x = 0.5, open = 7500000000d, @base = 750000000d, value = 160000d },
            new Station { id = "colis", name = "Emballage", made = "Coffret", row = 2, x = 7.5, open = 550000000000d, @base = 48000000000d, value = 1800000d },
        };
        public const double LEVEL_GROWTH = 1.165;
        public static readonly int[] MILESTONES = { 10, 25, 50, 100, 150, 200, 300, 400 };   // chaque palier double la machine

        // Tracé du tapis (x, z) : un serpentin de trois rangées
        public static readonly double[][] ROUTE = { new[] { -10, -8.5 }, new[] { 12, -8.5 }, new[] { 12d, 0 }, new[] { -12d, 0 }, new[] { -12, 8.5 }, new[] { 16, 8.5 } };
        public const double EXIT_GAP = 3.9;          // le collecteur suit toujours la dernière machine
        public const double HALL_PITCH = 40;

        public static class CADENCE { public const double start = 2.4, ratio = 0.932, @base = 280, growth = 4.7; public const int max = 14; }
        public const double SPACING = 4.7;           // écart minimal entre deux claviers sur le tapis
        public const double BELT_MIN = 3;
        public const double DROP_TIME = 0.42;

        public static readonly Model[] MODELS =
        {
            new Model { name = "Macropad", keys = "pad", mult = 1, cost = 0d },
            new Model { name = "Compact 40 %", keys = "forty", mult = 2, cost = 14000d },
            new Model { name = "Classique 60 %", keys = "sixty", mult = 4, cost = 9e5 },
            new Model { name = "TKL", keys = "tkl", mult = 9, cost = 6e7 },
            new Model { name = "Complet 100 %", keys = "full", mult = 22, cost = 26e9 },
            new Model { name = "Ergo scindé", keys = "split", mult = 60, cost = 4e14 },
        };
        public static readonly double[] HALLS = { 0, 14e6, 22e11 };   // halls 2 et 3 : une ligne complète de plus chacun

        public static class PRESS { public const double share = 0.05, floor = 1; }
        public static class COMBO { public const double hold = 1.1, full = 100, speed = 0.6; }
        public static class FRENZY { public const double perKey = 0.9, perWord = 9, seconds = 12, speed = 1.4, value = 3; }
        public static class WORD { public const double seconds = 2.5, floor = 25; public const int gemEvery = 5; }
        public static class GOLD { public const double odds = 1.0 / 40, sale = 8, tap = 20; }
        public static class DRONE { public const double first = 50, min = 150, max = 230, stay = 28, seconds = 90, floor = 150; }

        // Retour de partie : 20 % du revenu ordinaire, deux heures au plus
        public static class AWAY { public const double share = 0.2, capMinutes = 120, offerMinutes = 30; }
        public const int WELCOME_GEMS = 10;
        public const int WELCOME_COINS = 25;      // le premier niveau de la première machine, dès l'ouverture
        public static class GIFT { public const double seconds = 300; public const int gems = 5; }

        public static class PRESTIGE { public const double need = 4e13, scale = 4e13, bonus = 0.12; }

        public static class CRATE { public const int cost = 10, pity = 25; }
        public static readonly Rarity[] RARITY =
        {
            new Rarity { name = "Commun", odds = 0.50, bonus = 0.03, color = "#8fa3ad" },
            new Rarity { name = "Rare", odds = 0.29, bonus = 0.07, color = "#3f9be0" },
            new Rarity { name = "Épique", odds = 0.14, bonus = 0.15, color = "#a55be0" },
            new Rarity { name = "Légendaire", odds = 0.055, bonus = 0.35, color = "#f0a31c" },
            new Rarity { name = "Mythique", odds = 0.015, bonus = 0.80, color = "#ef4b7b" },
        };

        // Chaque kit change la couleur ET le son du clavier. c : touches, modificateurs, accent, boîtier
        public static readonly Kit[] KITS =
        {
            new Kit { id = "creme", name = "Crème 84", r = 0, c = new[] { "#f3ead7", "#b9b3a2", "#ef6a3a", "#dcd2bb" }, son = new Son { voice = "thock", pitch = 1 } },
            new Kit { id = "ardoise", name = "Ardoise", r = 0, c = new[] { "#5c6b7a", "#38434f", "#ffd166", "#2b343d" }, son = new Son { voice = "thock", pitch = 1.5, bright = 2.1, click = 2 } },
            new Kit { id = "menthe", name = "Menthe", r = 0, c = new[] { "#d9f2e6", "#5fbf9f", "#ff7f6b", "#f7fbf8" }, son = new Son { voice = "thock", pitch = 1.22, bright = 1.2, click = 1.6 } },
            new Kit { id = "peche", name = "Pêche", r = 0, c = new[] { "#ffe3d3", "#f7a98b", "#e4577a", "#fff3ea" }, son = new Son { voice = "thock", pitch = 0.92, bright = 0.45, click = 0.2 } },
            new Kit { id = "bureau", name = "Bleu de bureau", r = 0, c = new[] { "#e6ecf2", "#7f97b5", "#2f6fdb", "#cfd8e2" }, son = new Son { voice = "clicky", pitch = 1.1 } },
            new Kit { id = "bambou", name = "Bambou", r = 1, c = new[] { "#efd9a7", "#8a6a3b", "#5d9b4c", "#c9a566" }, son = new Son { voice = "wood", pitch = 1 } },
            new Kit { id = "bulle", name = "Bulle", r = 1, c = new[] { "#cfeeff", "#7cc8ee", "#ff8fc7", "#eefaff" }, son = new Son { voice = "pop", pitch = 1 } },
            new Kit { id = "galet", name = "Galet", r = 1, c = new[] { "#cfcac2", "#77726b", "#3aa6a0", "#4b4843" }, son = new Son { voice = "stone", pitch = 1 } },
            new Kit { id = "miel", name = "Miel", r = 1, c = new[] { "#ffcf5c", "#c9821b", "#6b3b12", "#7a4a17" }, son = new Son { voice = "thock", pitch = 0.74, bright = 0.6, click = 0.5 } },
            new Kit { id = "verre", name = "Verre", r = 2, c = new[] { "#d8fff6", "#8fe3d6", "#4fb8ff", "#b9f0ea" }, son = new Son { voice = "glass", pitch = 1 } },
            new Kit { id = "machine", name = "Machine à écrire", r = 2, c = new[] { "#26292c", "#121416", "#c9a24a", "#3a2c22" }, son = new Son { voice = "typewriter", pitch = 1 } },
            new Kit { id = "goutte", name = "Goutte", r = 2, c = new[] { "#4f8df0", "#2a56b8", "#bff3ff", "#1c3573" }, son = new Son { voice = "drop", pitch = 1 } },
            new Kit { id = "laiton", name = "Laiton", r = 3, c = new[] { "#e2b75a", "#9a6f24", "#1f6f63", "#5b3f12" }, son = new Son { voice = "brass", pitch = 1 } },
            new Kit { id = "arcade", name = "Arcade", r = 3, c = new[] { "#2c2350", "#ff3f81", "#3df5d0", "#15102b" }, son = new Son { voice = "arcade", pitch = 1 } },
            new Kit { id = "neige", name = "Neige", r = 3, c = new[] { "#ffffff", "#bcd9ee", "#6fb4ff", "#e4f1fa" }, son = new Son { voice = "snow", pitch = 1 } },
            new Kit { id = "cosmos", name = "Cosmos", r = 4, c = new[] { "#3b2a7a", "#1b1440", "#ffd76a", "#0e0a26" }, son = new Son { voice = "cosmos", pitch = 1 } },
        };

        // Une ambiance d'atelier par génération
        public static readonly Workshop[] WORLDS =
        {
            new Workshop { name = "Atelier",  desk = "#5f9a8b", floor = "#efe6d3", line = "#d9cdb4", metal = "#3f4d57", trim = "#ef6a3a", belt = "#39444d", sky = "#dff1ff", ground = "#8a7a68", mat = "#2f5e57" },
            new Workshop { name = "Corail",   desk = "#e58a78", floor = "#fff0e4", line = "#f3d5c1", metal = "#6a4152", trim = "#2fa79b", belt = "#553645", sky = "#fff0ea", ground = "#9a6a62", mat = "#a24c56" },
            new Workshop { name = "Lagon",    desk = "#3f8fc0", floor = "#e6f4f7", line = "#c3dfe7", metal = "#2f5274", trim = "#ffb72e", belt = "#2c4560", sky = "#e2f4ff", ground = "#5f7d92", mat = "#245a86" },
            new Workshop { name = "Verger",   desk = "#8fae54", floor = "#f6f1d6", line = "#dfd8ae", metal = "#4f5d38", trim = "#e2553f", belt = "#414c30", sky = "#f6ffe2", ground = "#7d8052", mat = "#55702f" },
            new Workshop { name = "Minuit",   desk = "#312c5c", floor = "#5a5594", line = "#6f69ad", metal = "#231f47", trim = "#ff5fa2", belt = "#1c1838", sky = "#b9b4ff", ground = "#3b2f66", mat = "#221d48" },
        };

        public static readonly string[] WORDS = ("THOCK CLAVIER SWITCH TOUCHE MOUSSE RESSORT KEYCAP FRAPPE LAITON BOITIER PLAQUE CABLE ATELIER USINE TAPIS CREME LINEAIRE TACTILE CLIC LUMIERE COLIS PRESSE CIRCUIT BAMBOU BULLE GALET VERRE GOUTTE NEIGE COSMOS ARCADE RYTHME DOIGTS ESPACE ENTREE MAJUSCULE LETTRE SOUDURE GASKET ARTISAN COLLECTION MACHINE VITESSE CADENCE SATISFAISANT LUBRIFIANT ALUMINIUM POIGNET BUREAU ECRAN CONFORT DOUCEUR RESONANCE PERCUSSION TEMPO").Split(' ');

        // metric : voir Session.Metric
        public static readonly Goal[] GOALS =
        {
            new Goal { text = "Frapper 30 touches", metric = "keys", n = 30, gems = 2 },
            new Goal { text = "Ouvrir le Circuit", metric = "station:1", n = 1, gems = 3 },
            new Goal { text = "Taper 3 mots", metric = "words", n = 3, gems = 3 },
            new Goal { text = "Moulage au niveau 10", metric = "station:0", n = 10, gems = 3 },
            new Goal { text = "Ouvrir la Mousse", metric = "station:2", n = 1, gems = 4 },
            new Goal { text = "Déclencher une frénésie", metric = "frenzies", n = 1, gems = 5 },
            new Goal { text = "Ouvrir un coffret", metric = "crates", n = 1, gems = 4 },
            new Goal { text = "Passer au Compact 40 %", metric = "model", n = 1, gems = 4 },
            new Goal { text = "Ouvrir les Switches", metric = "station:3", n = 1, gems = 5 },
            new Goal { text = "Vendre 200 claviers", metric = "sold", n = 200, gems = 5 },
            new Goal { text = "Atteindre un combo de 100", metric = "combo", n = 100, gems = 5 },
            new Goal { text = "Ouvrir les Keycaps", metric = "station:4", n = 1, gems = 6 },
            new Goal { text = "Attraper 5 claviers dorés", metric = "gold", n = 5, gems = 6 },
            new Goal { text = "Circuit au niveau 50", metric = "station:1", n = 50, gems = 6 },
            new Goal { text = "Taper 40 mots", metric = "words", n = 40, gems = 8 },
            new Goal { text = "Ouvrir le deuxième hall", metric = "halls", n = 2, gems = 8 },
            new Goal { text = "Réunir 5 kits", metric = "kits", n = 5, gems = 8 },
            new Goal { text = "Ouvrir le Tunnel RGB", metric = "station:5", n = 1, gems = 8 },
            new Goal { text = "Frapper 3 000 touches", metric = "keys", n = 3000, gems = 10 },
            new Goal { text = "Ouvrir le Banc de frappe", metric = "station:6", n = 1, gems = 10 },
            new Goal { text = "Vendre 3 000 claviers", metric = "sold", n = 3000, gems = 10 },
            new Goal { text = "Ouvrir l’Emballage", metric = "station:7", n = 1, gems = 12 },
            new Goal { text = "Lancer une nouvelle génération", metric = "generation", n = 1, gems = 20 },
            new Goal { text = "Réunir 12 kits", metric = "kits", n = 12, gems = 25 },
            new Goal { text = "Ouvrir le troisième hall", metric = "halls", n = 3, gems = 15 },
            new Goal { text = "Atteindre la génération 5", metric = "generation", n = 5, gems = 40 },
        };
    }
}
