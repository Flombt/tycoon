// Écrit chaque maillage du jeu en binaire, dans le même ordre que modeles.js, pour les comparer sommet par sommet.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Orbitri.Tests
{
    static class Meshes
    {
        public static int Run(string file)
        {
            using var w = new StreamWriter(file);
            string N(double v) { v = Math.Round(v, 5); return (v == 0 ? 0 : v).ToString("0.#####", CultureInfo.InvariantCulture); }
            void Put(string name, Kit k)
            {
                w.WriteLine($"{name} {k.N} {k.I.Count} {N(k.Alpha)} {(k.Flat ? 1 : 0)} {(k.I.Count > 0 ? string.Join(' ', k.I) : "")}");
                for (int i = 0; i < k.V.Count; i += 10) { for (int j = 0; j < 10; j++) { if (j > 0) w.Write(' '); w.Write(N(k.V[i + j])); } w.Write('\n'); }
            }
            foreach (var name in new List<string>(Models.Names))
            {
                if (name == "deb") for (int a = 0; a < 21; a++) Put($"deb{a / 3}{a % 3}", Models.Make(name, a / 3 * 10 + a % 3));
                else if (name == "prod") for (int a = 0; a < 7; a++) Put("prod" + a, Models.Make(name, a));
                else if (name == "find") for (int a = 0; a < 16; a++) Put("find" + a, Models.Make(name, a));
                else if (name == "line" || name == "pane") for (int a = 0; a < 35; a++) Put($"{name}{a / 5}:{a % 5 + 1}", Models.Make(name, a / 5 * 10 + a % 5 + 1));
                else
                {
                    var levels = name == "tower" ? new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 } : name == "gyro" ? new[] { 135, 160, 185 } : name == "wreck" ? new[] { 0, 1, 2, 3, 4 } : name == "rock" ? new[] { 0, 1, 2 } : name == "lot" ? new[] { 0, 1, 2, 3, 4, 5, 6 }
                        : Array.IndexOf("scanner burner crane barge pad gantry capsule".Split(' '), name) >= 0 ? new[] { 1, 2, 3, 4, 5 } : new[] { 0 };
                    foreach (int l in levels) Put(name + ":" + l, Models.Make(name, l));
                }
            }
            int sign = 0; foreach (var name in new[] { "Orbitri", "Écume & Noël Ça", "WWWWWWWWWWWWWWWWWW", "zoé", "", "★", "0123456789-.,!?:", "+/#*()=%_'&Œß", "L’Étoile ñ ů" }) Put("enseigne" + sign++, Models.Sign(name));
            var site = Site.Main; var plan = new Plan(site);
            Put("sol0", Station.Floor(Station.Outline(new double[] { 1, 0, 0, 0 }, -7, 7.4)));
            Put("sol1", Station.Floor(Station.Outline(new double[] { 1, .4, 0, 0 }, -9.3, 9.1)));
            Put("sol2", Station.Floor(Station.Outline(new double[] { 1, 1, 1, 1 }, -20.8, 17.4)));
            for (int z = 0; z < 4; z++)
            {
                Put("arrivee" + z, Station.Belt(plan.In, Math.Min(plan.Bay[z], plan.Wreck) - 1.3, plan.InEnd[z], 1, site.Belt.Speed));
                Put("sortie" + z, Station.Belt(plan.Out, plan.Pad[Math.Min(2, z)] - .9, plan.OutEnd[z], -1, site.Belt.OutSpeed));
            }
            return 0;
        }
    }
}
