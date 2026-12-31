// Le paysage et l'accueil, propres à la version Unity : la fontaine-trône, les parcelles à bâtir, les jardins du quai, les repères lointains.
// Rien ici ne compte dans la partie : aucune place, aucun client, aucune recette. Un jardin disparaît quand le jeu a besoin de sa place.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Trone
{
    public static class Paysage
    {
        public enum Genre { Lac = 1, Carriere, Labour, Ble, Pre, Place }
        // Centre, demi-dimensions, genre, angle. À l'écart de la route, des trois halls et de leurs ateliers.
        public static readonly (double x, double z, double rx, double rz, Genre g, double a)[] Lieux =
        {
            (31, 16, 10, 12, Genre.Lac, 0), (-31, 26, 9.5, 10, Genre.Carriere, 0), (-36, 2, 9, 6.5, Genre.Ble, 0.12), (-33, 52, 9, 8, Genre.Labour, -0.1), (-8, 82, 12, 7, Genre.Pre, 0), (4, -36, 15, 7.5, Genre.Place, 0),
            (-28, -52, 7, 8, Genre.Ble, 0.1), (29, -54, 7, 8, Genre.Lac, 0), (62, 30, 11, 9, Genre.Labour, 0.2), (58, -2, 10, 8, Genre.Pre, 0), (24, 84, 13, 6, Genre.Ble, -0.08), (-62, 14, 9, 11, Genre.Pre, 0),
        };
        public static double Bord(double x, double z)      // distance au lieu le plus proche, négative dedans
        {
            double m = 1e3; foreach (var l in Lieux) m = Math.Min(m, (Js.Hypot((x - l.x) / l.rx, (z - l.z) / l.rz) - (l.g == Genre.Lac || l.g == Genre.Carriere || l.g == Genre.Pre ? 1 : 1.3)) * Math.Min(l.rx, l.rz)); return m;
        }
        const int G = MAT.Gloss, M = MAT.Metal, L = MAT.Glow, W = MAT.Water, T = MAT.Tint;
        static double[] A(params double[] v) => v;
        static double[][] A(params double[][] v) => v;

        static void Cuvette(Forme f, int couleur, int m) { Models.Pieces["argile"](f); f.Box(0, 0.6, 0.44, 0.7, 0.52, 0.26, couleur, m, 0.08); f.Box(0, 1.1, 0.44, 0.78, 0.1, 0.34, couleur, m, 0.04); f.Ring(0, 0.6, -0.07, 0.34, 0.45, 0.05, couleur, m, 22); }
        public static readonly Dictionary<string, Action<Forme>> Modeles = new Dictionary<string, Action<Forme>>
        {
            // L'enseigne de la maison : un trône couronné, visible de loin, au milieu de son bassin.
            ["trone"] = f =>
            {
                f.Cyl(0, 0, 0, 1.75, 1.7, 0.4, C.creme, 0, 30); f.Ring(0, 0.4, 0, 1.66, 1.66, 0.07, C.or, M, 34); f.Loft(0, 0, A(A(0.41, 1.6, 1.6), A(0.411, 0, 0)), C.eau, W, 28); f.Cyl(0, 0.2, 0, 1.15, 1, 0.5, C.teal, G, 26); f.Cyl(0, 0.7, 0, 1.02, 0.95, 0.22, C.blanc, G, 26);
                f.At(0, 0.9, 0, 0, 2.15); foreach (string k in new[] { "bol", "reservoir", "dorure", "royal" }) Models.Pieces[k](f); f.End();
            },
            ["topiaire"] = f => { f.Cyl(0, 0, 0, 0.62, 0.7, 0.42, C.creme, 0, 18); f.Cyl(0, 0.36, 0, 0.58, 0.58, 0.1, 0x6B4A32, 0, 16); f.At(0, 0.44, 0, 0, 1.75); Cuvette(f, 0xFFFFFF, T); f.End(); },
            ["massif"] = f =>
            {
                f.Loft(0, 0, A(A(0, 1.12, 0.95), A(0.16, 1.05, 0.88), A(0.2, 0.7, 0.6), A(0.22, 0, 0)), 0x6B4A32, 0, 20);
                for (int k = 0; k < 19; k++) { double a = k * 2.4, r = 0.21 * Math.Sqrt(k + 0.4), x = Math.Cos(a) * r, z = Math.Sin(a) * r * 0.85; f.Ball(x, 0.26, z, 0.15, 0.14, 0.15, C.feuille, 0, 6); f.Ball(x, 0.42, z, 0.12, 0.1, 0.12, new[] { C.rose, C.blanc, C.jaune }[k < 4 ? 2 : k % 2], 0, 7); }
            },
            ["haie"] = f => f.Box(0, 0, 0, 3.3, 0.62, 0.5, 0xFFFFFF, T, 0.18),
            ["banc"] = f => { foreach (double x in A(-0.7, 0.7)) f.Box(x, 0, 0, 0.1, 0.42, 0.42, C.nuit, 0, 0.03); foreach (double z in A(-0.14, 0.06, 0.26)) f.Box(0, 0.42, z, 1.8, 0.07, 0.16, C.bois, 0, 0.02); foreach (double y in A(0.6, 0.82)) f.Box(0, y, 0.38, 1.8, 0.14, 0.07, C.bois, 0, 0.02); },
            // Une parcelle à bâtir : quatre piquets, une corde, un panneau.
            ["parcelle"] = f =>
            {
                double[] X = A(-4, 4), Z = A(2.2, 9.8); foreach (double x in X) foreach (double z in Z) { f.Cyl(x, 0, z, 0.09, 0.08, 0.8, C.boisF, 0, 8); f.Ball(x, 0.84, z, 0.12, 0.12, 0.12, C.orange, 0, 8); }
                foreach (double z in Z) f.Rod(A(-4, 0.62, z), A(4, 0.62, z), 0.03, C.blanc, 0, 5); foreach (double x in X) f.Rod(A(x, 0.62, 2.2), A(x, 0.62, 9.8), 0.03, C.blanc, 0, 5);
                f.Ball(-2.2, 0, 7.4, 1, 0.55, 0.8, 0xC9A578, 0, 12); f.Ball(-1.4, 0, 7, 0.6, 0.35, 0.5, 0xBB9468, 0, 10); foreach (double k in A(0, 1, 2)) f.Box(2.1, k * 0.2, 7.6, 1.7 - k * 0.3, 0.18, 0.9, k == 1 ? C.boisF : C.bois, 0, 0.03);
            },
            ["panneau"] = f => { foreach (double x in A(-0.55, 0.55)) f.Cyl(x, 0, 0, 0.07, 0.07, 1.15, C.boisF, 0, 8); f.Box(0, 0.75, 0, 1.7, 0.95, 0.12, C.orange, G, 0.06); f.Box(0, 0.83, -0.05, 1.5, 0.79, 0.06, C.creme, 0, 0.04); f.Box(0, 1.17, -0.1, 0.7, 0.13, 0.05, C.vert, 0, 0.02); f.Box(0, 0.89, -0.1, 0.13, 0.7, 0.05, C.vert, 0, 0.02); },

            ["peuplier"] = f => { f.Cyl(0, 0, 0, 0.18, 0.14, 0.8, C.boisF, 0, 8); f.Loft(0, 0, A(A(0.5, 0.3, 0.3), A(1.1, 0.66, 0.66), A(2.4, 0.58, 0.58), A(3.8, 0.24, 0.24), A(4.2, 0, 0)), 0xFFFFFF, T, 11); },
            ["bouleau"] = f => { f.Cyl(0, 0, 0, 0.12, 0.09, 2.2, 0xEFEBE0, 0, 8); foreach (double y in A(0.5, 0.95, 1.4)) f.Box(0.06, y, -0.08, 0.1, 0.05, 0.05, C.noir, 0, 0.01); f.Ball(0, 2.5, 0, 0.72, 0.85, 0.72, 0xFFFFFF, T, 11); f.Ball(0.35, 2, 0.1, 0.45, 0.4, 0.45, 0xFFFFFF, T, 9); f.Ball(-0.35, 2.15, -0.1, 0.42, 0.42, 0.42, 0xFFFFFF, T, 9); },
            ["cerisier"] = f => { f.Cyl(0, 0, 0, 0.19, 0.13, 1.2, 0x7A5142, 0, 8); f.Ball(0, 1.75, 0, 1.15, 0.75, 1.15, 0xFFFFFF, T, 12); f.Ball(0.5, 2.2, -0.1, 0.65, 0.5, 0.65, 0xFFFFFF, T, 10); f.Ball(-0.5, 2.1, 0.2, 0.6, 0.5, 0.6, 0xFFFFFF, T, 10); },
            ["souche"] = f => { f.Cyl(0, 0, 0, 0.36, 0.28, 0.4, C.boisF, 0, 12); f.Cyl(0, 0.38, 0, 0.24, 0.24, 0.05, 0xD9B07A, 0, 12); f.At(0.9, 0.2, 0.3, 0.5, 1, 0, Math.PI / 2).Cyl(0, -0.8, 0, 0.2, 0.2, 1.6, C.boisF, 0, 10).End(); },

            ["maison"] = f =>
            {
                f.Box(0, 0, 0, 4, 2.3, 3.2, C.creme, 0, 0.08); foreach (int s in new[] { -1, 1 }) f.At(0, 2.95, s * 0.92, 0, 1, s * 0.66).Box(0, -0.1, 0, 4.5, 0.2, 2.4, 0xFFFFFF, T, 0.05).End(); foreach (double x in A(-1.92, 1.92)) f.Box(x, 2.2, 0, 0.14, 0.75, 1.9, C.creme, 0, 0.02);
                f.Box(0, 0, -1.62, 0.8, 1.5, 0.12, C.boisF, 0, 0.04); foreach (double x in A(-1.25, 1.25)) { f.Box(x, 0.9, -1.62, 0.8, 0.8, 0.1, C.blanc, 0, 0.03); f.Box(x, 0.97, -1.66, 0.64, 0.66, 0.08, 0x8FD4F2, G, 0.02); } f.Box(1.2, 2.7, 0.7, 0.5, 1.4, 0.5, C.brique, 0, 0.04);
            },
            ["clocher"] = f =>
            {
                f.Box(0, 0, 1.8, 3.2, 2.8, 5, C.creme, 0, 0.08); foreach (int s in new[] { -1, 1 }) f.At(s * 0.85, 3.4, 1.9, 0, 1, 0, -s * 0.72).Box(0, -0.1, 0, 2.3, 0.2, 5.3, C.teal, 0, 0.05).End(); f.Box(0, 0, -1.3, 2, 5.2, 2, C.blanc, 0, 0.08);
                f.Box(0, 3.7, -2.32, 0.9, 0.9, 0.08, C.or, M, 0.04); f.Cone(0, 5.2, -1.3, 1.5, 2.6, C.teal, 0, 4); f.Ball(0, 7.9, -1.3, 0.16, 0.16, 0.16, C.or, M, 8); f.Box(0, 0, -2.34, 0.9, 1.7, 0.1, C.boisF, 0, 0.04);
            },
            ["moulin"] = f => { f.Loft(0, 0, A(A(0, 2, 2), A(5.4, 1.25, 1.25), A(5.5, 1.45, 1.45), A(7, 0, 0)), C.blanc, 0, 16); f.Cone(0, 5.4, 0, 1.6, 1.9, C.rouge, 0, 16); f.Box(0, 0, -1.95, 0.9, 1.7, 0.2, C.boisF, 0, 0.05); f.Box(0, 3, -1.62, 0.6, 0.7, 0.14, 0x8FD4F2, G, 0.03); f.Rod(A(0, 5.2, -0.8), A(0, 5.2, -2), 0.16, C.boisF); },
            ["ailes"] = f => { for (int k = 0; k < 4; k++) f.At(0, 0, 0, 0, 1, 0, k * Math.PI / 2).Box(0, 0, 0, 0.12, 3.5, 0.1, C.boisF, 0, 0.02).Box(0.36, 0.7, 0, 0.7, 2.7, 0.05, C.creme, 0, 0.02).End(); f.Ball(0, 0, -0.05, 0.25, 0.25, 0.2, C.rouge, 0, 10); },
            ["pelleteuse"] = f =>
            {
                foreach (double x in A(-0.8, 0.8)) f.Box(x, 0, 0, 0.5, 0.6, 2.8, C.noir, 0, 0.2); f.Box(0, 0.6, 0.3, 1.9, 0.9, 2.2, C.jaune, G, 0.15); f.Box(-0.4, 1.5, 0.1, 0.95, 1, 1.1, 0x8FD4F2, G, 0.08); f.Box(-0.4, 2.45, 0.1, 1.1, 0.12, 1.25, C.jaune, G, 0.04);
                f.Rod(A(0.5, 1.2, -0.6), A(0.5, 3, -2.3), 0.17, C.jaune); f.Rod(A(0.5, 3, -2.3), A(0.5, 1, -3.8), 0.14, C.jaune); f.Box(0.5, 0.5, -3.9, 1, 0.7, 0.7, C.acierF, M, 0.12);
            },
            ["tas"] = f => { f.Loft(0, 0, A(A(0, 1.7, 1.5), A(0.5, 1.35, 1.2), A(1.1, 0.55, 0.5), A(1.3, 0, 0)), C.argile, 0, 11, true); f.Ball(1.5, 0.05, 0.6, 0.7, 0.45, 0.6, 0xB97D57, 0, 9); },
            ["botte"] = f => { f.At(0, 0.6, 0, 0, 1, 0, Math.PI / 2).Cyl(0, -0.55, 0, 0.6, 0.6, 1.1, 0xE9C25A, 0, 16).End(); },
            ["barque"] = f => { f.Loft(0, 0, A(A(0, 0.35, 1), A(0.45, 0.62, 1.6), A(0.46, 0.5, 1.42), A(0.2, 0.3, 1), A(0.2, 0, 0)), C.rouge, 0, 16); foreach (double z in A(-0.5, 0.5)) f.Box(0, 0.3, z, 0.95, 0.07, 0.26, C.bois, 0, 0.02); },
            ["roseaux"] = f => { for (int k = 0; k < 9; k++) { double a = k * 2.3, r = 0.16 * k; double x = Math.Cos(a) * r * 0.6, z = Math.Sin(a) * r * 0.45, h = 0.9 + k % 3 * 0.25; f.Cyl(x, 0, z, 0.035, 0.02, h, C.feuilleC, 0, 5); if (k % 2 == 0) f.Cyl(x, h - 0.1, z, 0.07, 0.07, 0.35, C.boisF, 0, 7); } },
            ["voiture"] = f =>
            {
                f.Box(0, 0.28, 0, 1.5, 0.55, 3, 0xFFFFFF, MAT.TintGloss, 0.18); f.Box(0, 0.78, -0.15, 1.3, 0.55, 1.6, 0x8FD4F2, G, 0.16); f.Box(0, 1.24, -0.15, 1.2, 0.12, 1.4, 0xFFFFFF, MAT.TintGloss, 0.05);
                foreach (int s in new[] { -1, 1 }) { foreach (double z in A(-0.95, 0.95)) f.At(s * 0.72, 0.3, z, 0, 1, 0, Math.PI / 2).Cyl(0, -0.12, 0, 0.3, 0.3, 0.24, C.noir, 0, 12).End(); f.Box(s * 0.5, 0.48, 1.5, 0.26, 0.16, 0.05, 0xFFF3B8, L, 0.03); }
            },
        };

        // Ce qui est posé une fois pour toutes, loin de l'usine.
        public static readonly (string m, double x, double z, double ry, double s, int c)[] Poses =
        {
            ("maison", -7, -32, 0.1, 1, 0xCB6B4C), ("maison", -1.5, -33.5, -0.06, 1.05, 0x4E7FBF), ("clocher", 5, -35, 0, 1, 0xFFFFFF), ("maison", 11, -33, 0.08, 1, 0xE0913F), ("maison", 16, -36, -0.35, 1, 0xCB6B4C), ("maison", -6, -40, 0.2, 1, 0x35A08E), ("maison", 1, -41, -0.1, 0.95, 0xCB6B4C), ("maison", 11, -41, 0, 1.05, 0x4E7FBF),
            ("pelleteuse", -32, 27, 0.7, 1.25, 0xFFFFFF), ("tas", -27, 21, 0, 1.2, 0xFFFFFF), ("tas", -35.5, 21, 1, 1, 0xFFFFFF), ("tas", -27.5, 31.5, 2, 1.3, 0xFFFFFF), ("moulin", -8, 83, 0.1, 1.25, 0xFFFFFF), ("moulin", 60, 0, -0.1, 1.1, 0xFFFFFF),
            ("barque", 29, 13, 0.9, 1.2, 0xFFFFFF), ("barque", 33.5, 20, -0.5, 1.2, 0xFFFFFF), ("barque", 28, -53, 0.3, 1.1, 0xFFFFFF), ("roseaux", 22.5, 11, 0, 1.4, 0xFFFFFF), ("roseaux", 24, 24.5, 1, 1.5, 0xFFFFFF), ("roseaux", 39.5, 12, 2, 1.4, 0xFFFFFF), ("roseaux", 24, -49, 0, 1.3, 0xFFFFFF),
            ("botte", -40, 4, 0.5, 1.2, 0xFFFFFF), ("botte", -33, 0, 1.4, 1.2, 0xFFFFFF), ("botte", -36, 6, -0.4, 1.2, 0xFFFFFF), ("botte", -28, -54, 0.2, 1.2, 0xFFFFFF), ("botte", 20, 83, 0.2, 1.3, 0xFFFFFF), ("botte", 29, 86, 1.1, 1.3, 0xFFFFFF), ("maison", -62, 14, 0.4, 1.1, 0xCB6B4C), ("maison", 52, 24, -0.2, 1.1, 0x35A08E),
        };

        // La voie d'en face, que les camions n'empruntent jamais : tout droit, puis un quart de tour de chaque côté.
        const double R = 22.4, Droit = 68, Arc = R * Math.PI / 2, Bout = 40;
        public const double Tour = Droit + 2 * Arc + 2 * Bout;
        public static (double x, double z, double dx, double dz) Voie(double d)
        {
            d -= Bout; if (d < 0) return (-34 - R, -42 + d, 0, 1); if (d < Arc) { double a = d / R; return (-34 - R * Math.Cos(a), -42 + R * Math.Sin(a), Math.Sin(a), Math.Cos(a)); }
            d -= Arc; if (d < Droit) return (-34 + d, -42 + R, 1, 0);
            d -= Droit; if (d < Arc) { double a = d / R; return (34 + R * Math.Sin(a), -42 + R * Math.Cos(a), Math.Cos(a), -Math.Sin(a)); } return (34 + R, -42 - (d - Arc), 0, -1);
        }
    }

    public sealed partial class Monde
    {
        readonly Dictionary<string, Maille> decors;
        static readonly Rgb BUIS = H(0x3F9150), TAILLE = H(0x57A84A), HERBE = new Rgb(0.60, 0.79, 0.37), TERRE = new Rgb(0.80, 0.86, 0.55), BLANC = new Rgb(1, 1, 1);
        static readonly Rgb[] VOITURES = L(0xE5484D, 0xFFCE52, 0xFAF8F3, 0x4E9BE8);

        // Les parcelles encore vides d'un hall ouvert, et le jardin sur les portes que le quai n'a pas encore.
        void Accueil(Action<string, double, double, double, double, Rgb, double> Add)
        {
            for (int i = 0; i < s.frames.Length; i++)
            {
                var spec = s.site.facilities[i]; if (spec.zone >= s.state.zones || i == s.gate || s.state.facilities[i].level > 0 && (neuf || sols.TryGetValue(spec.id, out double g) && g >= 1)) continue;
                var fr = s.frames[i]; Pt a = fr.World(-4.9, 1.2), b = fr.World(4.9, spec.lane == "B" ? 14.9 : 11.6); Add("lot-" + spec.id, Math.Min(a.x, b.x), Math.Min(a.z, b.z), Math.Max(a.x, b.x), Math.Max(a.z, b.z), TERRE, 0);
            }
            int bays = s.Dock().bays; if (bays < 6) Add("jardin", Yard.Bays[5] - 1.55, -6.2, Yard.Bays[bays] + 1.55, -2, HERBE, 1);
        }
        void DessinerPaysage(bool calme)
        {
            foreach (var q in Paysage.Poses) if (cam.Vu(q.x, q.z, 10)) scene.Add(decors[q.m], Mat.At(q.x, q.m == "barque" ? calme ? 0 : Math.Sin(t * 1.3 + q.x) * 0.06 : 0, q.z, q.ry + (q.m == "barque" && !calme ? Math.Sin(t * 0.4 + q.x) * 0.1 : 0), q.s), H(q.c));
            foreach (var q in Paysage.Poses) if (q.m == "moulin" && cam.Vu(q.x, q.z, 12)) scene.Add(decors["ailes"], Mat.At(q.x, 0, q.z, q.ry, q.s) * Mat.At(0, 5.2, -2.05, 0, 1, 0, calme ? 0.4 : t * 0.7));
            for (int i = 0; i < s.frames.Length; i++)
            {
                var spec = s.site.facilities[i]; var f = s.state.facilities[i]; if (f.level > 0 || f.finishAt > 0 || spec.zone >= s.state.zones) continue;
                var fr = s.frames[i]; var c = Centre(i, 6); if (!cam.Vu(c.x, c.z, 9)) continue; scene.Add(decors["parcelle"], Mat.At(fr.x, 0, fr.z, Math.Atan2(fr.ox, fr.oz))); var p = fr.World(0, 4.6); scene.Add(decors["panneau"], Mat.At(p.x, 0, p.z, 0, 1.15));
            }
            int bays = s.Dock().bays;
            for (int b = bays; b < 6; b++)
            {
                double x = Yard.Bays[b]; bool buis = b % 2 == 1; scene.Add(decors["haie"], Mat.At(x, 0, -5.8), BUIS);
                if (buis) scene.Add(decors["topiaire"], Mat.At(x, 0, -3.7), TAILLE); else { scene.Add(decors["massif"], Mat.At(x, 0, -4.5, x)); scene.Add(decors["banc"], Mat.At(x, 0, -2.7)); }
            }
            if (calme) return;
            for (int k = 0; k < 4; k++)
            {
                double d = (t * 6.5 + 74 + k * Paysage.Tour / 4 + (k % 2) * 9) % Paysage.Tour; var q = Paysage.Voie(d); if (cam.Vu(q.x, q.z, 4)) scene.Add(decors["voiture"], Mat.At(q.x, 0, q.z, Math.Atan2(q.dx, q.dz)), VOITURES[k]);
            }
        }
        // Les contrôleurs contournent le bassin au lieu de le traverser.
        static double Contourner(double x, double z) { double d = Math.Abs(z - 12.2); if (d > 3.4) return x; double q = Js.Clamp((3.4 - d) / 1.5, 0, 1); q = q * q * (3 - 2 * q); return Js.Lerp(x, -2.08, q); }
    }
}
