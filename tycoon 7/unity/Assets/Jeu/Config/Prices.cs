// Fichier calculé par Tests/Prices : ne pas le modifier à la main.
// Parcours idéal : 151 achats en 163 minutes, revenu final 180065 par minute.
using System.Collections.Generic;

namespace ClesEnMain
{
    public static class Prices
    {
        public static readonly Dictionary<string, double[]> PRIX = new Dictionary<string, double[]>
        {
            ["equipe:agence"] = new double[] { 465, 605, 1100, 2850, 7800, 11500, 27000, 40500, 76500, 120000, 185000 },
            ["a:tilleuls"] = new double[] { 285, 635, 4350, 7850 },
            ["parking"] = new double[] { 425, 555, 1200, 3700, 9000, 22000, 43000, 77000, 185000 },
            ["b:tilleuls"] = new double[] { 335, 1150, 5550, 9050 },
            ["niveau:lilas"] = new double[] { 285, 840, 2700, 9700, 22500 },
            ["niveau:tilleuls"] = new double[] { 375, 1650, 5450, 12000 },
            ["honoraires:agence"] = new double[] { 405, 6300, 42500, 170000 },
            ["a:notaire"] = new double[] { 575, 6050, 32500, 110000 },
            ["niveau:agence"] = new double[] { 650, 5350, 22500, 100000 },
            ["a:lilas"] = new double[] { 730, 1950, 5750, 16000 },
            ["b:lilas"] = new double[] { 690, 2200, 6900, 20000 },
            ["niveau:notaire"] = new double[] { 795, 9650, 41000, 160000 },
            ["quartier"] = new double[] { 2500, 22500, 95500 },
            ["niveau:pavillons"] = new double[] { 2100, 5250, 9650, 24000, 36500 },
            ["niveau:garage"] = new double[] { 3600, 6300, 10000, 22500, 43000 },
            ["a:pavillons"] = new double[] { 4750, 6200, 13500, 33500 },
            ["b:pavillons"] = new double[] { 5100, 7900, 19500, 41000 },
            ["niveau:lofts"] = new double[] { 5400, 8550, 11000, 28500, 54500 },
            ["a:garage"] = new double[] { 5300, 9650, 20000, 44500 },
            ["a:lofts"] = new double[] { 5550, 7600, 23000, 38000 },
            ["b:lofts"] = new double[] { 8100, 10500, 26500, 49500 },
            ["niveau:peniches"] = new double[] { 21500, 30000, 46500, 60500, 125000 },
            ["a:peniches"] = new double[] { 19500, 31000, 46500, 110000 },
            ["b:peniches"] = new double[] { 22000, 33500, 56500, 100000 },
            ["niveau:villas"] = new double[] { 28000, 38500, 50000, 92000, 160000 },
            ["a:villas"] = new double[] { 27000, 38000, 72500, 140000 },
            ["b:villas"] = new double[] { 35500, 50000, 94000, 160000 },
            ["niveau:tour"] = new double[] { 83500, 110000, 145000, 190000, 310000 },
            ["a:tour"] = new double[] { 98500, 130000, 170000, 280000 },
            ["b:tour"] = new double[] { 94500, 125000, 180000, 285000 },
            ["niveau:chateau"] = new double[] { 97000, 130000, 170000, 230000, 305000 },
            ["a:chateau"] = new double[] { 110000, 160000, 210000, 290000 },
            ["b:chateau"] = new double[] { 140000, 180000, 235000, 320000 }
        };

        public static void Appliquer()
        {
            var P = PRIX;
            for (int i = 0; i < P["parking"].Length; i++) Site.parking.prix[i + 1] = P["parking"][i];
            for (int i = 0; i < P["quartier"].Length; i++) Site.quartiers[i + 1].prix = P["quartier"][i];
            foreach (var l in Site.lieux)
            {
                var n = P["niveau:" + l.id];
                int d = l.niveaux.Length - n.Length;
                for (int i = 0; i < n.Length; i++) l.niveaux[i + d].prix = n[i];
                if (P.TryGetValue("a:" + l.id, out var a)) { if (l.deco != null) l.deco = a; else l.vitesse = a; }
                if (P.TryGetValue("b:" + l.id, out var b)) l.standing = b;
                if (l.equipe != null) { l.equipe = P["equipe:" + l.id]; l.honoraires = P["honoraires:" + l.id]; }
            }
        }
    }
}
