// Fichier calculé par Tests/Prices : ne pas le modifier à la main.
// Parcours idéal : 151 achats en 155 minutes, revenu final 200911 par minute.
using System.Collections.Generic;

namespace ClesEnMain
{
    public static class Prices
    {
        public static readonly Dictionary<string, double[]> PRIX = new Dictionary<string, double[]>
        {
            ["equipe:agence"] = new double[] { 450, 975, 1450, 1950, 6150, 14500, 26500, 49000, 67000, 99500, 145000 },
            ["a:tilleuls"] = new double[] { 930, 1350, 3200, 11000 },
            ["parking"] = new double[] { 930, 1200, 1550, 2400, 7950, 22000, 35500, 72000, 215000 },
            ["b:tilleuls"] = new double[] { 930, 1550, 4000, 12500 },
            ["niveau:lilas"] = new double[] { 930, 1450, 1950, 8900, 22500 },
            ["niveau:tilleuls"] = new double[] { 930, 1600, 6250, 14000 },
            ["honoraires:agence"] = new double[] { 1100, 6150, 35000, 170000 },
            ["a:notaire"] = new double[] { 1250, 6750, 27000, 115000 },
            ["niveau:agence"] = new double[] { 1250, 5200, 21000, 84500 },
            ["a:lilas"] = new double[] { 1300, 1700, 6950, 12500 },
            ["b:lilas"] = new double[] { 1300, 1750, 6500, 23500 },
            ["niveau:notaire"] = new double[] { 1350, 10000, 38000, 135000 },
            ["quartier"] = new double[] { 1600, 23500, 85500 },
            ["niveau:pavillons"] = new double[] { 1750, 4350, 10000, 22500, 38000 },
            ["niveau:garage"] = new double[] { 2100, 6750, 11000, 19000, 54000 },
            ["a:pavillons"] = new double[] { 3450, 6600, 12500, 27000 },
            ["b:pavillons"] = new double[] { 3700, 7600, 15000, 34500 },
            ["niveau:lofts"] = new double[] { 5350, 7400, 11500, 31000, 53000 },
            ["a:garage"] = new double[] { 5750, 9500, 19000, 36500 },
            ["a:lofts"] = new double[] { 6650, 11500, 22500, 46000 },
            ["b:lofts"] = new double[] { 6350, 13500, 23500, 50500 },
            ["niveau:peniches"] = new double[] { 19000, 26500, 36000, 54500, 84000 },
            ["a:peniches"] = new double[] { 20000, 27000, 56000, 86500 },
            ["b:peniches"] = new double[] { 19500, 29500, 62000, 105000 },
            ["niveau:villas"] = new double[] { 24500, 37000, 58500, 80000, 185000 },
            ["a:villas"] = new double[] { 28500, 47500, 62000, 120000 },
            ["b:villas"] = new double[] { 26500, 56500, 73500, 135000 },
            ["niveau:tour"] = new double[] { 72500, 95000, 125000, 190000, 270000 },
            ["a:tour"] = new double[] { 89000, 115000, 185000, 240000 },
            ["b:tour"] = new double[] { 91500, 120000, 210000, 295000 },
            ["niveau:chateau"] = new double[] { 95500, 125000, 170000, 225000, 295000 },
            ["a:chateau"] = new double[] { 115000, 150000, 195000, 255000 },
            ["b:chateau"] = new double[] { 115000, 150000, 195000, 305000 }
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
