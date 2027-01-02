// Port de js/view/models.js : tous les modèles du jeu. La cuvette est faite de pièces que chaque atelier ajoute vraiment.
using System;
using System.Collections.Generic;

namespace Trone
{
  public static class C
  {
    public const int blanc = 0xF6F4EE, creme = 0xF3E6CC, bois = 0xC58A4E, boisF = 0x9A6536, acier = 0xB9C4CF, acierF = 0x7C8A99, nuit = 0x2B3A55, noir = 0x353B47, or = 0xF7C145, orF = 0xD9982B, brique = 0xCB6B4C, briqueF = 0xA9523A, rouge = 0xE5484D, bleu = 0x2F86F0, teal = 0x13A39A, vert = 0x35B26B, violet = 0x8662E8, orange = 0xFF8A30, rose = 0xF58FB4, jaune = 0xFFCE52, eau = 0x55C4EE, argile = 0xC98F68, carton = 0xD9A566, velours = 0xC22A4A, feuille = 0x4E9E45, feuilleC = 0x74BE4F;
  }

  public static class Models
  {
    const int G = MAT.Gloss, M = MAT.Metal, L = MAT.Glow, W = MAT.Water;
    static double[] A(params double[] v) => v;
    static double[][] A(params double[][] v) => v;
    static int[] A(params int[] v) => v;
    public static Forme Make(Action<Forme> f) { var o = new Forme(); f(o); return o; }

    // ------------------------------------------------------------------ la cuvette
    static readonly double[][] BOL = A(A(0, 0.27, 0.36, 0.04), A(0.05, 0.27, 0.36, 0.04), A(0.09, 0.22, 0.3, 0.05), A(0.24, 0.21, 0.29, 0.03), A(0.4, 0.32, 0.42, -0.04), A(0.52, 0.38, 0.49, -0.07), A(0.58, 0.38, 0.49, -0.07), A(0.6, 0.35, 0.46, -0.07), A(0.6, 0.3, 0.4, -0.07), A(0.5, 0.27, 0.36, -0.06), A(0.36, 0.16, 0.2, -0.02), A(0.34, 0, 0, -0.02));
    public static readonly Dictionary<string, Action<Forme>> Pieces = new Dictionary<string, Action<Forme>>
    {
      ["argile"] = f => { f.Loft(0, 0, BOL, 0xFFFFFF, MAT.Tint, 20); f.Box(0, 0.12, 0.42, 0.5, 0.48, 0.24, 0xFFFFFF, MAT.Tint, 0.07); },
      ["bol"] = f => { f.Loft(0, 0, BOL, 0xFFFFFF, MAT.TintGloss, 20); f.Box(0, 0.12, 0.42, 0.5, 0.48, 0.24, 0xFFFFFF, MAT.TintGloss, 0.07); f.Loft(0, 0, A(A(0.41, 0.2, 0.26, -0.04), A(0.411, 0, 0, -0.04)), C.eau, W, 16); },
      ["reservoir"] = f => { f.Box(0, 0.6, 0.44, 0.7, 0.52, 0.26, 0xFFFFFF, MAT.TintGloss, 0.06); f.Box(0, 1.1, 0.44, 0.76, 0.08, 0.32, 0xFFFFFF, MAT.TintGloss, 0.035); f.Cyl(0, 1.17, 0.44, 0.075, 0.075, 0.04, C.acier, M, 14); f.Rod(A(0.24, 0.95, 0.3), A(0.37, 0.95, 0.28), 0.025, C.acier, M); },
      ["decor"] = f => { f.Loft(0, 0, A(A(0.43, 0.345, 0.445, -0.045), A(0.5, 0.383, 0.493, -0.065)), 0xFFFFFF, MAT.TintGloss, 20);
        for (int k = 0; k < 7; k++) { double a = -Math.PI * (0.08 + k * 0.14), x = Math.Cos(a) * 0.385, z = -0.07 + Math.Sin(a) * 0.5; f.Ball(x, 0.47, z, 0.035, 0.035, 0.035, k % 2 != 0 ? C.blanc : C.jaune, G, 6); } },
      ["jets"] = f => { f.Box(0.44, 0.52, 0.06, 0.13, 0.12, 0.44, C.nuit, G, 0.04); for (int k = 0; k < 3; k++) f.Box(0.45, 0.635, -0.08 + k * 0.13, 0.07, 0.02, 0.07, A(0x5CF0E0, 0xFFD54F, 0xFF7FB0)[k], L, 0.01); f.Box(-0.43, 0.54, 0.1, 0.06, 0.06, 0.3, 0x5CF0E0, L, 0.02); },
      ["dorure"] = f => { f.Loft(0, 0, A(A(0, 0.3, 0.39, 0.04), A(0.06, 0.3, 0.39, 0.04), A(0.08, 0.26, 0.34, 0.045)), C.or, M, 20); f.Ring(0, 0.56, -0.07, 0.375, 0.485, 0.03, C.or, M, 26); f.Box(0, 1.08, 0.44, 0.79, 0.045, 0.35, C.or, M, 0.02); },
      ["royal"] = f => { f.Ring(0, 1.24, 0.44, 0.19, 0.19, 0.035, C.or, M, 18);
        for (int k = 0; k < 6; k++) { double a = k / 6.0 * Math.PI * 2; f.Cone(Math.Cos(a) * 0.19, 1.25, 0.44 + Math.Sin(a) * 0.19, 0.06, 0.2, C.or, M, 6); f.Ball(Math.Cos(a) * 0.19, 1.46, 0.44 + Math.Sin(a) * 0.19, 0.03, 0.03, 0.03, C.rouge, G, 6); }
        f.Ball(0, 1.27, 0.44, 0.17, 0.13, 0.17, C.velours, 0, 12); f.Ring(0, 0.65, -0.07, 0.31, 0.41, 0.075, C.velours, 0, 26, 0.05); },
      ["essai"] = f => { f.At(0.2, 0.84, 0.305, 0, 1, Math.PI / 2).Cyl(0, -0.02, 0, 0.12, 0.12, 0.04, C.vert, G, 14).End(); f.Box(0.18, 0.79, 0.27, 0.03, 0.07, 0.02, C.blanc, 0, 0.005); f.At(0.2, 0.79, 0.27, 0, 1, 0, -0.7).Box(0.03, 0, 0, 0.03, 0.12, 0.02, C.blanc, 0, 0.005).End(); },
      ["papier"] = f => { f.Rod(A(-0.47, 0.72, 0.18), A(-0.47, 0.72, -0.2), 0.022, C.acier, M); f.At(-0.47, 0.72, 0.13, 0, 1, -Math.PI / 2).Cyl(0, 0, 0, 0.115, 0.115, 0.26, 0xFFFFFF, 0, 14, 0.01).End(); f.Box(-0.575, 0.5, 0, 0.012, 0.23, 0.24, 0xFFFFFF, 0, 0.004); },
      ["abattant"] = f => { f.Ring(0, 0.625, -0.07, 0.31, 0.41, 0.065, 0xFFFFFF, MAT.TintGloss, 28, 0.032); f.At(0, 0.66, 0.27, 0, 1, -1.42).Loft(0, -0.4, A(A(0, 0.34, 0.42), A(0.05, 0.35, 0.43), A(0.07, 0.31, 0.39), A(0.07, 0, 0)), 0xFFFFFF, MAT.TintGloss, 22).End(); },
      ["colis"] = f => { foreach (var x in A(-0.36, 0, 0.36)) f.Box(x, -0.14, 0.02, 0.22, 0.05, 1.12, C.bois, 0, 0.01); foreach (var z in A(-0.42, 0.04, 0.48)) f.Box(0, -0.2, z, 0.98, 0.07, 0.14, C.boisF, 0, 0.01);
        f.Box(0, 0.23, -0.31, 0.62, 0.09, 0.06, C.rouge, G, 0.02); f.Ball(-0.12, 0.33, -0.36, 0.13, 0.08, 0.05, C.rouge, G, 10); f.Ball(0.12, 0.33, -0.36, 0.13, 0.08, 0.05, C.rouge, G, 10); f.Ball(0, 0.32, -0.38, 0.06, 0.06, 0.05, 0xFF7074, G, 8); },
    };

    // ------------------------------------------------------------------ les gens : quelques pièces animées
    public static readonly Dictionary<string, Action<Forme>> Gens = new Dictionary<string, Action<Forme>>
    {
      ["corps"] = f => { f.Box(0, 0.42, 0, 0.5, 0.56, 0.36, 0xFFFFFF, MAT.Tint, 0.13); f.Box(0, 0.42, 0.13, 0.32, 0.36, 0.14, 0x34507A, 0, 0.05); f.Box(0, 0.42, 0, 0.51, 0.1, 0.37, 0x34507A, 0, 0.05); },
      ["tete"] = f => { f.Ball(0, 0, 0, 0.225, 0.22, 0.215, 0xFFFFFF, MAT.Tint, 16); f.Ball(-0.08, 0.02, 0.2, 0.026, 0.036, 0.02, 0x2B2B33, G, 6); f.Ball(0.08, 0.02, 0.2, 0.026, 0.036, 0.02, 0x2B2B33, G, 6); f.Ball(0, -0.04, 0.215, 0.035, 0.03, 0.03, 0xEBA98A, 0, 6); },
      ["casque"] = f => { f.Loft(0, 0, A(A(0.05, 0.25, 0.25), A(0.14, 0.24, 0.24), A(0.24, 0.15, 0.15), A(0.27, 0, 0)), 0xFFFFFF, MAT.TintGloss, 16); f.Loft(0, 0, A(A(0.045, 0.3, 0.33, 0.04), A(0.075, 0.29, 0.32, 0.04), A(0.08, 0.2, 0.2)), 0xFFFFFF, MAT.TintGloss, 16); f.Box(0, 0.12, 0, 0.06, 0.17, 0.46, C.blanc, 0, 0.03); },
      ["bras"] = f => { f.Box(0, -0.36, 0, 0.14, 0.38, 0.15, 0xFFFFFF, MAT.Tint, 0.06); f.Ball(0, -0.38, 0, 0.085, 0.085, 0.085, 0xF2C09A, 0, 8); },
      ["jambe"] = f => { f.Box(0, -0.38, 0, 0.17, 0.36, 0.18, 0x34507A, 0, 0.05); f.Box(0, -0.43, 0.04, 0.19, 0.12, 0.28, 0x3A2F2B, 0, 0.05); },
    };

    // ------------------------------------------------------------------ véhicules (avant vers +z)
    static void Roues(Forme f, double[] zs, double x, double r = 0.36) { foreach (var z in zs) foreach (var s in A(-1, 1)) f.At(s * x, r, z, 0, 1, 0, Math.PI / 2).Cyl(0, -0.13, 0, r, r, 0.26, C.noir, 0, 16).Cyl(0, -0.14, 0, r * 0.5, r * 0.5, 0.28, C.acier, M, 12).End(); }
    public static void Camion(Forme f) {
      f.Box(0, 0.42, 0, 1.7, 0.24, 4.9, C.noir, 0, 0.06); Roues(f, A(1.65, -0.85, -1.7), 0.82);
      f.Box(0, 0.6, 1.72, 1.86, 1.05, 1.36, 0xFFFFFF, MAT.TintGloss, 0.16); f.Box(0, 1.5, 1.6, 1.74, 0.62, 1.1, 0xFFFFFF, MAT.TintGloss, 0.16);
      f.Box(0, 1.52, 2.13, 1.5, 0.46, 0.1, 0x8FD4F2, G, 0.04); foreach (var s in A(-1, 1)) { f.Box(s * 0.86, 1.54, 1.66, 0.06, 0.4, 0.62, 0x8FD4F2, G, 0.03); f.Box(s * 0.64, 0.78, 2.4, 0.3, 0.2, 0.06, 0xFFF3B8, L, 0.03); }
      f.Box(0, 0.5, 2.42, 1.8, 0.2, 0.12, C.acierF, M, 0.05);
      f.Box(0, 0.62, -0.85, 2.04, 1.96, 3.24, C.blanc, G, 0.1); f.Box(0, 0.98, -0.85, 2.07, 0.24, 3.26, 0xFFFFFF, MAT.TintGloss, 0.05);
      foreach (var s in A(-1, 1)) f.At(s * 1.035, 1.88, -0.85, 0, 1, 0, s * -Math.PI / 2).Loft(0, 0, A(A(0, 0.44, 0.58, 0.1), A(0.03, 0.42, 0.56, 0.1), A(0.03, 0.27, 0.38, 0.1), A(0.01, 0.27, 0.38, 0.1), A(0.01, 0, 0, 0.1)), 0xFFFFFF, MAT.TintGloss, 20).End();
      f.Box(0, 0.7, -2.48, 1.76, 1.75, 0.04, 0x5C6B80, 0, 0.02);
    }
    public static void Fourgon(Forme f) {
      f.Box(0, 0.4, 0, 1.76, 1.36, 3.7, C.teal, G, 0.26); Roues(f, A(1.15, -1.15), 0.8, 0.34); f.Box(0, 1.1, 1.76, 1.5, 0.52, 0.16, 0x8FD4F2, G, 0.06); f.Box(0, 0.42, 1.84, 1.6, 0.2, 0.14, C.blanc, G, 0.05);
      foreach (var s in A(-1, 1)) { f.Box(s * 0.6, 0.74, 1.85, 0.28, 0.18, 0.06, 0xFFF3B8, L, 0.03); f.Box(s * 0.88, 1.1, 0.8, 0.05, 0.42, 0.8, 0x8FD4F2, G, 0.03); }
      f.At(0, 1.78, 0.6, 0, 1, -1.25).Cyl(0, 0, 0, 0.09, 0.09, 2.3, C.bois, 0, 12).Loft(0, 0, A(A(-0.62, 0.62, 0.62), A(-0.5, 0.64, 0.64), A(-0.3, 0.42, 0.42), A(-0.12, 0.2, 0.2), A(0.08, 0.14, 0.14)), C.rouge, G, 20).End();
    }

    // Des lettres en relief, traits arrondis, lisibles de la vue de départ. Une hauteur de lettre vaut 1.
    static double[][] Courbe(int n, double rx, Func<int, double> angle) { var o = new double[n][]; for (int k = 0; k < n; k++) o[k] = A(0.36 + rx * Math.Cos(angle(k)), 0.5 + 0.5 * Math.Sin(angle(k))); return o; }
    static double[] P(double x, double y) => new[] { x, y };
    static readonly Dictionary<char, (double l, double[][][] traits)> LETTRES = new Dictionary<char, (double, double[][][])>
    {
      ['T'] = (0.62, new[] { A(P(0, 1), P(0.62, 1)), A(P(0.31, 1), P(0.31, 0)) }), ['R'] = (0.56, new[] { A(P(0, 0), P(0, 1), P(0.36, 1), P(0.54, 0.88), P(0.54, 0.64), P(0.36, 0.5), P(0, 0.5)), A(P(0.3, 0.5), P(0.56, 0)) }),
      ['N'] = (0.58, new[] { A(P(0, 0), P(0, 1), P(0.58, 0), P(0.58, 1)) }), ['E'] = (0.5, new[] { A(P(0.5, 1), P(0, 1), P(0, 0), P(0.5, 0)), A(P(0, 0.52), P(0.42, 0.52)) }),
      ['Ô'] = (0.72, new[] { Courbe(13, 0.36, k => k / 6.0 * Math.PI), A(P(0.14, 1.2), P(0.36, 1.4), P(0.58, 1.2)) }), ['C'] = (0.6, new[] { Courbe(9, 0.36, k => (0.25 + k * 0.1875) * Math.PI) }), ['I'] = (0, new[] { A(P(0, 0), P(0, 1)) }),
      ['&'] = (0.66, new[] { A(P(0.66, 0), P(0.14, 0.72), P(0.18, 0.93), P(0.32, 1), P(0.46, 0.92), P(0.44, 0.72), P(0.08, 0.38), P(0.03, 0.16), P(0.16, 0), P(0.36, 0.02), P(0.64, 0.4)) }), [' '] = (0.2, new double[0][][]),
    };
    static void Ecrire(Forme f, string texte, double y, double h, int col, int m, double r = 0.085) {     // centré sur x = 0, face aux z négatifs
      const double pas = 0.26; double x = -pas; foreach (char c in texte) x += LETTRES[c].l + pas; x = -x * h / 2;
      foreach (char c in texte) { var (l, traits) = LETTRES[c]; foreach (var t in traits) for (int k = 0; k < t.Length; k++) { var b = A(x + t[k][0] * h, y + t[k][1] * h, 0); f.Ball(b[0], b[1], b[2], r * h, r * h, r * h, col, m, 8); if (k > 0) f.Rod(A(x + t[k - 1][0] * h, y + t[k - 1][1] * h, 0), b, r * h, col, m, 6); } x += (l + pas) * h; }
    }
    static void Fenetre(Forme f, double x, double y, double z, double w, double h) { f.Box(x, y, z, w + 0.16, h + 0.16, 0.1, C.blanc, 0, 0.03); f.Box(x, y + 0.08, z - 0.05, w, h, 0.06, 0x8FD4F2, G, 0.02); f.Box(x, y + 0.08, z - 0.08, 0.05, h, 0.04, C.blanc, 0, 0.01); f.Box(x, y - 0.06, z - 0.08, w + 0.3, 0.08, 0.2, C.bois, 0, 0.02); }
    static void Maison(Forme f, int n) {
      double h = n > 1 ? 3.7 : 2.3, d = 1.7; f.Box(0, 0, 0, 4, 0.22, 3.9, 0xC9BDA8, 0, 0.05); f.Box(0, 0.2, 0, 3.5, h, d * 2, C.creme, 0, 0.06); f.Box(0, 0.2, 0, 3.56, 0.42, d * 2 + 0.06, C.brique, 0, 0.04);
      foreach (var s in A(-1, 1)) foreach (var e in A(-1, 1)) f.Box(s * 1.7, 0.2, e * (d - 0.04), 0.24, h, 0.24, C.blanc, 0, 0.04);
      f.Box(0, 0.2, -d - 0.02, 1.16, 1.72, 0.14, C.blanc, 0, 0.04); foreach (var s in A(-1, 1)) { f.Box(s * 0.25, 0.2, -d - 0.08, 0.47, 1.56, 0.1, C.teal, G, 0.03); f.Box(s * 0.25, 0.95, -d - 0.13, 0.28, 0.6, 0.05, 0x8FD4F2, G, 0.02); f.Ball(s * 0.07, 0.9, -d - 0.17, 0.045, 0.045, 0.045, C.or, M, 6); Fenetre(f, s * 1.12, 0.95, -d - 0.02, 0.56, 0.78); }
      f.Box(0, 0.1, -d - 0.42, 1.5, 0.12, 0.6, 0xC9BDA8, 0, 0.03); for (int k = 0; k < 6; k++) f.At(-0.75 + k * 0.3, 2.06, -d - 0.34, 0, 1, -0.5).Box(0, 0, 0, 0.3, 0.06, 0.72, k % 2 != 0 ? C.blanc : C.rouge, 0, 0.01).End();
      foreach (var z in A(-0.85, 0.75)) f.At(1.76, 0, z, -Math.PI / 2).Box(0, 0.95, 0, 0.78, 0.9, 0.08, C.blanc, 0, 0.02).Box(0, 1.02, -0.04, 0.62, 0.76, 0.06, 0x8FD4F2, G, 0.02).End();
      if (n > 1) { f.Box(0, 2.18, 0, 3.66, 0.14, d * 2 + 0.16, C.teal, G, 0.04); foreach (var x in A(-1.1, 0, 1.1)) Fenetre(f, x, 2.62, -d - 0.02, 0.6, 0.76); foreach (var z in A(-0.85, 0.75)) f.At(1.76, 0, z, -Math.PI / 2).Box(0, 2.58, 0, 0.78, 0.86, 0.08, C.blanc, 0, 0.02).Box(0, 2.65, -0.04, 0.62, 0.72, 0.06, 0x8FD4F2, G, 0.02).End(); }
      double pente = 0.66, y = h + 0.2, c = Math.Cos(pente), T = Math.Tan(pente); int toit = n > 2 ? C.violet : C.teal;      // deux versants épais, un faîtage, deux pignons
      foreach (var s in A(-1, 1)) f.At(0, y + d * T / 2 + 0.06, s * (d / 2 + 0.08), 0, 1, s * pente).Box(0, -0.09, 0, 4.1, 0.18, (d + 0.5) / c, toit, 0, 0.05).End();
      foreach (var s in A(-1, 1)) for (int k = 0; k < 5; k++) f.Box(s * 1.66, y + k * d * T / 5 - 0.02, 0, 0.16, d * T / 5 + 0.02, d * 2 * (1 - (k + 0.6) / 5), C.creme, 0, 0.01);
      f.Rod(A(-2.05, y + d * T + 0.14, 0), A(2.05, y + d * T + 0.14, 0), 0.11, n > 2 ? C.or : C.blanc, n > 2 ? M : 0); f.Box(1.25, y + 0.5, 1.05, 0.5, 1.3, 0.5, C.brique, 0, 0.04); f.Box(1.25, y + 1.76, 1.05, 0.62, 0.14, 0.62, C.creme, 0, 0.03);
      f.At(0, y + d * T / 2 + 0.24, -d / 2 - 0.16, 0, 1, Math.PI / 2 - pente); f.Box(0, -1.05, 0.02, 4.3, 2.16, 0.16, C.or, M, 0.06); f.Box(0, -0.97, -0.04, 4.14, 2, 0.16, C.nuit, 0, 0.05); f.At(0, 0, -0.16); Ecrire(f, "TRÔNE", -0.24, 0.86, 0xFFE9B0, L); Ecrire(f, "& CIE", -0.82, 0.4, C.blanc, L, 0.1); f.End(); f.End();      // l'enseigne, couchée sur le versant qu'on voit
      if (n > 1) foreach (var s in A(-1, 1)) { f.Cyl(s * 1.95, 0.2, -d - 0.3, 0.05, 0.04, 3.6, C.acier, M, 8); f.Box(s * 1.95 + 0.32, 3.2, -d - 0.3, 0.6, 0.42, 0.04, s > 0 ? C.rouge : C.jaune, 0, 0.01); f.Ball(s * 1.95, 3.84, -d - 0.3, 0.08, 0.08, 0.08, C.or, M, 8); }
      if (n > 2) { double Y = y + d * T; f.Box(0, Y - 0.3, 0.5, 1.2, 1.5, 1.2, C.blanc, 0, 0.05); f.At(0, Y + 0.72, -0.12, 0, 1, Math.PI / 2).Cyl(0, -0.03, 0, 0.42, 0.42, 0.06, C.or, M, 18).Cyl(0, -0.07, 0, 0.34, 0.34, 0.06, C.blanc, 0, 18).End(); f.Box(0.05, Y + 0.7, -0.2, 0.05, 0.26, 0.03, C.nuit, 0, 0.01); f.Box(0.1, Y + 0.68, -0.2, 0.22, 0.05, 0.03, C.nuit, 0, 0.01); f.Loft(0, 0.5, A(A(Y + 1.2, 0.82, 0.82), A(Y + 1.34, 0.78, 0.78), A(Y + 1.75, 0.55, 0.55), A(Y + 2, 0.18, 0.18), A(Y + 2.3, 0, 0)), C.or, M, 20); }
    }

    // ------------------------------------------------------------------ nature et décor
    public static readonly Dictionary<string, Action<Forme>> Decor = new Dictionary<string, Action<Forme>>
    {
      ["arbreA"] = f => { f.Cyl(0, 0, 0, 0.2, 0.15, 0.9, C.boisF, 0, 8); f.Loft(0, 0, A(A(0.6, 0.5, 0.5), A(0.8, 1.15, 1.15), A(2.1, 0.45, 0.45), A(2.15, 0, 0)), 0xFFFFFF, MAT.Tint, 12); f.Loft(0, 0, A(A(1.7, 0.4, 0.4), A(1.85, 0.86, 0.86), A(3.3, 0, 0)), 0xFFFFFF, MAT.Tint, 12); },
      ["arbreB"] = f => { f.Cyl(0, 0, 0, 0.2, 0.16, 1.1, C.boisF, 0, 8); f.Ball(0, 1.8, 0, 1.1, 1, 1.1, 0xFFFFFF, MAT.Tint, 14); f.Ball(0.45, 2.4, 0.2, 0.7, 0.65, 0.7, 0xFFFFFF, MAT.Tint, 12); f.Ball(-0.5, 2.2, -0.2, 0.6, 0.55, 0.6, 0xFFFFFF, MAT.Tint, 12); },
      ["buisson"] = f => { f.Ball(0, 0.28, 0, 0.55, 0.42, 0.5, 0xFFFFFF, MAT.Tint, 10); f.Ball(0.4, 0.22, 0.1, 0.36, 0.3, 0.36, 0xFFFFFF, MAT.Tint, 10); },
      ["fleur"] = f => { foreach (var q in A(A(0, 0, 0.34), A(0.28, 0.14, 0.26), A(-0.22, 0.2, 0.3), A(0.08, -0.26, 0.24))) { double x = q[0], z = q[1], h = q[2]; f.Cyl(x, 0, z, 0.02, 0.02, h, C.feuille, 0, 4); f.Ball(x, h + 0.04, z, 0.1, 0.07, 0.1, 0xFFFFFF, MAT.Tint, 7); f.Ball(x, h + 0.09, z, 0.04, 0.03, 0.04, C.jaune, 0, 5); } },
      ["rocher"] = f => { f.Loft(0, 0, A(A(0, 0.62, 0.5), A(0.3, 0.55, 0.44), A(0.52, 0.28, 0.24), A(0.55, 0, 0)), 0xB9B7AC, 0, 7, true); f.Loft(0.6, 0.2, A(A(0, 0.3, 0.28), A(0.22, 0.2, 0.18), A(0.24, 0, 0)), 0xA9A89E, 0, 6, true); },
      ["bac"] = f => { f.Box(0, 0, 0, 1.5, 0.42, 1.5, C.blanc, 0, 0.1); f.Box(0, 0.36, 0, 1.24, 0.08, 1.24, 0x6B4A32, 0, 0.03); f.Ball(0, 0.75, 0, 0.55, 0.48, 0.55, C.feuilleC, 0, 12); for (int k = 0; k < 7; k++) { double a = k * 0.9; f.Ball(Math.Cos(a) * 0.48, 0.62 + (k % 3) * 0.14, Math.Sin(a) * 0.48, 0.1, 0.09, 0.1, A(C.rose, C.blanc, C.jaune)[k % 3], 0, 7); } },
      ["lampe"] = f => { f.Cyl(0, 0, 0, 0.16, 0.12, 0.2, C.nuit, 0, 10); f.Cyl(0, 0.1, 0, 0.06, 0.05, 2.5, C.nuit, 0, 8); f.Ball(0, 2.72, 0, 0.24, 0.24, 0.24, 0xFFF1C2, L, 12); f.Cyl(0, 2.9, 0, 0.2, 0.05, 0.12, C.nuit, 0, 10); },
      // La fontaine de la cour intérieure : la mascotte de l'usine.
      ["fontaine"] = f => { f.Cyl(0, 0, 0, 1.95, 1.9, 0.4, C.creme, 0, 30); f.Loft(0, 0, A(A(0.41, 1.68, 1.68), A(0.411, 0, 0)), C.eau, W, 26); f.Cyl(0, 0.2, 0, 0.8, 0.62, 0.55, C.blanc, 0, 20); f.At(0, 0.72, 0, 0, 1.55);
        f.Loft(0, 0, BOL, C.blanc, G, 26); f.Box(0, 0.12, 0.42, 0.5, 0.48, 0.24, C.blanc, G, 0.07); f.Box(0, 0.6, 0.44, 0.7, 0.52, 0.26, C.blanc, G, 0.06); f.Box(0, 1.1, 0.44, 0.76, 0.08, 0.32, C.or, M, 0.035); f.Loft(0, 0, A(A(0.52, 0.27, 0.36, -0.06), A(0.521, 0, 0, -0.06)), C.eau, W, 18); f.Ring(0, 0.6, -0.07, 0.34, 0.45, 0.035, C.or, M, 28); f.End(); },
      ["boule"] = f => f.Ball(0, 0, 0, 0.5, 0.5, 0.5, 0xFFFFFF, MAT.Tint, 10),
      ["eclat"] = f => f.Ball(0, 0, 0, 0.5, 0.5, 0.5, 0xFFFFFF, MAT.TintGlow, 8),
      ["goutte"] = f => f.Ball(0, 0, 0, 0.5, 0.5, 0.5, C.eau, W, 8),
      ["piece"] = f => f.At(0, 0, 0, 0, 1, Math.PI / 2).Cyl(0, -0.05, 0, 0.3, 0.3, 0.1, C.or, M, 16).Cyl(0, -0.07, 0, 0.18, 0.18, 0.14, C.jaune, M, 12).End(),
      ["latte"] = f => f.Box(0, 0, 0, 0.72, 0.03, 0.09, 0x6C7686, 0, 0.01),
      // La maison de l'usine, dans la cour : un vrai bâtiment, avec portes, fenêtres, toit et enseigne. Un étage au deuxième hall, un clocheton doré au troisième.
      ["accueil1"] = f => Maison(f, 1), ["accueil2"] = f => Maison(f, 2), ["accueil3"] = f => Maison(f, 3),
      // Le store d'une cabine d'essai, accroché à son linteau : un mètre de haut, déroulé par l'échelle.
      ["store"] = f => { var t = A(C.teal, C.creme, C.vert, C.creme, C.teal, C.creme, C.vert); for (int k = 0; k < 7; k++) f.Box(0, -(k + 1) / 7.0, 0, 0.1, 1 / 7.0, Gestes.Large - 0.14, t[k], 0, 0.004); f.Box(0, -1, 0, 0.14, 0.05, Gestes.Large - 0.08, C.acier, M, 0.01); },
      ["echafaud"] = f => { foreach (var x in A(-1.6, 1.6)) foreach (var z in A(-1.6, 1.6)) f.Cyl(x, 0, z, 0.07, 0.07, 3, C.jaune, 0, 8); foreach (var y in A(1.2, 2.5)) { f.Box(0, y, 0, 3.5, 0.1, 3.5, C.bois, 0, 0.03); foreach (var s in A(-1.6, 1.6)) { f.Rod(A(-1.6, y + 0.45, s), A(1.6, y + 0.45, s), 0.05, C.jaune); f.Rod(A(s, y + 0.45, -1.6), A(s, y + 0.45, 1.6), 0.05, C.jaune); } } f.Rod(A(-1.6, 0, -1.66), A(1.6, 1.2, -1.66), 0.05, C.orange); f.Rod(A(1.6, 1.2, -1.66), A(-1.6, 2.5, -1.66), 0.05, C.orange); },
      ["diable"] = f => { f.Box(0, 0.12, 0.3, 0.8, 0.06, 0.9, C.orange, 0, 0.02); foreach (var s in A(-0.3, 0.3)) { f.Rod(A(s, 0.15, -0.12), A(s, 1.05, -0.24), 0.035, C.orange); f.At(s, 0.13, -0.1, 0, 1, 0, Math.PI / 2).Cyl(0, -0.05, 0, 0.13, 0.13, 0.1, C.noir, 0, 12).End(); } },
      ["quai"] = f => { f.Box(0, 0, 0, 2.5, 0.34, 0.8, 0x9AA5B2, 0, 0.05); for (int k = 0; k < 6; k++) f.Box(-1.04 + k * 0.415, 0.3, -0.3, 0.21, 0.06, 0.2, k % 2 != 0 ? C.noir : C.jaune, 0, 0.01); foreach (var s in A(-1.42, 1.42)) { f.Cyl(s, 0, -0.15, 0.13, 0.13, 0.95, C.jaune, 0, 10); f.Cyl(s, 0.42, -0.15, 0.137, 0.137, 0.2, C.noir, 0, 10, 0.001); } },
    };

    // ------------------------------------------------------------------ les ateliers : X le long du tapis, Z vers le fond
    static void Tambour(Forme f, double x, double z, double r, double h, int col, int m = 0) { f.Cyl(x, 0, z, r, r, h, col, m, 20); f.Ring(x, h * 0.33, z, r, r, 0.05, C.acierF, M, 20); f.Ring(x, h * 0.72, z, r, r, 0.05, C.acierF, M, 20); }
    static void Caisse(Forme f, double x, double y, double z, double s, double ry = 0, int ruban = C.creme) => f.At(x, y, z, ry).Box(0, 0, 0, s, s * 0.8, s, C.carton, 0, 0.03).Box(0, 0.005, 0, s * 0.2, s * 0.81, s * 1.01, ruban, 0, 0.02).End();
    static readonly Dictionary<string, Action<Forme, int, int>> Signature = new Dictionary<string, Action<Forme, int, int>>
    {
      ["moulage"] = (f, n, places) => {
        for (int k = 0; k < 1 + (n >> 1); k++) { double x = -3 + k * 2.9; f.Cyl(x, 0.5, 9.9, 0.95, 0.95, 1.5 + n * 0.32, C.creme, G, 22); f.Cone(x, 2 + n * 0.32, 9.9, 1.05, 0.9, C.orange, 0, 22); f.Cyl(x, 0.1, 9.9, 0.4, 0.9, 0.5, C.acierF, M, 16); foreach (var s in A(-0.6, 0.6)) f.Cyl(x + s, 0, 9.4, 0.08, 0.08, 0.7, C.acierF, M, 6); }
        f.Ball(3.3, 0.05, 9.6, 1.15 + n * 0.08, 0.7 + n * 0.12, 0.95, C.argile, 0, 14); f.Ball(2.6, 0.02, 9.1, 0.6, 0.45, 0.55, 0xB97D57, 0, 12);
        if (n > 3) f.Pipe(A(A(-3, 3.3 + n * 0.1, 9.9), A(-3, 4.4, 9.9), A(2.8, 4.4, 9.9), A(2.8, 3.4, 9.9)), 0.16, C.acier, M);
      },
      ["emaillage"] = (f, n, places) => {
        double w = 4 + n * 0.9; f.Box(0, 0, 9.9, w, 2.1 + n * 0.22, 0.3, 0xDDF1F4, G, 0.08); f.Box(0, 2 + n * 0.22, 9.6, w + 0.3, 0.2, 1.1, C.teal, G, 0.06);
        for (int k = 0; k < 2 + n; k++) { double x = -w / 2 + 0.6 + k * (w - 1.2) / (1 + n); f.Box(x, 0.9 + (k % 3) * 0.3, 9.72, 0.34, 1.2 + n * 0.2 - (k % 3) * 0.3, 0.07, A(0x9FE3E8, 0xFFFFFF, 0xF9C8D8, 0xBFD9FF)[k % 4], G, 0.03); }
        for (int k = 0; k < Math.Min(4, 1 + n); k++) Tambour(f, -3.4 + k * 2.25, 8.95, 0.42, 0.85, A(0x7FD6DE, C.blanc, C.rose, C.jaune)[k], G);
        if (n > 2) { f.Ball(3.6, 2.9, 9.9, 0.95, 0.95, 0.95, C.teal, G, 18); f.Cyl(3.6, 0, 9.9, 0.3, 0.2, 2.1, C.acierF, M, 10); }
      },
      ["four"] = (f, n, places) => {   // le four-bouteille des porcelainiers
        double r = 2.1 + n * 0.14, h = 3.2 + n * 0.62;
        f.At(0, 0, 4.7); f.Loft(0, 0, A(A(0, r + 0.22, r + 0.22), A(0.3, r + 0.2, r + 0.2), A(0.32, r, r), A(h * 0.42, r * 0.98, r * 0.98), A(h * 0.68, r * 0.62, r * 0.62), A(h, r * 0.33, r * 0.33), A(h + 0.25, r * 0.4, r * 0.4), A(h + 0.25, r * 0.26, r * 0.26), A(h, 0, 0)), C.brique, 0, 26);
        for (int k = 0; k < 1 + (n >> 1); k++) f.Ring(0, h * (0.2 + k * 0.17), 0, r * (1 - k * 0.12), r * (1 - k * 0.12), 0.09, C.acierF, M, 26);
        void Porte(double a) => f.At(Math.Sin(a) * r * 0.9, 0.3, Math.Cos(a) * r * 0.9, a).Box(0, 0, 0, 1.36, 1.5, 0.36, C.briqueF, 0, 0.12).Box(0, 0.08, 0.14, 0.96, 1.16, 0.16, 0xFFA63D, L, 0.1).Box(0, 0.12, 0.2, 0.6, 0.76, 0.12, 0xFFE08A, L, 0.08).End();
        foreach (var a in A(0, Math.PI / 2, Math.PI, -Math.PI / 2)) Porte(a); f.End();
        if (n > 2) foreach (var s in n > 4 ? A(-1, 1) : A(1)) { f.Cyl(s * 3.1, 0, 9.4, 0.7, 0.42, 3.1 + n * 0.3, C.briqueF, 0, 18); f.Ring(s * 3.1, 3 + n * 0.3, 9.4, 0.42, 0.42, 0.1, C.creme, 0, 18); }
        for (int k = 0; k < n; k++) f.Rod(A(-3.9 + (k % 3) * 0.4 + (k > 2 ? 0.2 : 0), 0.18 + (k > 2 ? 0.34 : 0), 8.6), A(-3.9 + (k % 3) * 0.4 + (k > 2 ? 0.2 : 0), 0.18 + (k > 2 ? 0.34 : 0), 10), 0.18, C.bois, 0, 10);
      },
      ["chasse"] = (f, n, places) => {
        double h = 1.5 + n * 0.45, r = 1.1 + n * 0.12; foreach (var q in A(A(-0.8, 9.2), A(0.8, 9.2), A(-0.8, 10.6), A(0.8, 10.6))) f.Rod(A(q[0] * 1.25, 0, q[1]), A(q[0], h, q[1]), 0.1, C.acierF, M);
        f.Cyl(0, h, 9.9, r, r, 1.5 + n * 0.1, C.bleu, G, 24); f.Cone(0, h + 1.5 + n * 0.1, 9.9, r + 0.12, 0.8, C.blanc, G, 24); f.Ring(0, h + 0.5, 9.9, r, r, 0.08, C.blanc, G, 24);
        f.Pipe(A(A(1.1, h + 0.3, 9.6), A(3.4, h + 0.3, 9.6), A(3.4, 0, 9.6)), 0.15, C.acier, M); if (n > 1) f.Pipe(A(A(-1.1, h + 0.3, 9.6), A(-3.4, h + 0.3, 9.6), A(-3.4, 0, 9.6)), 0.15, C.orange, M);
        for (int k = 0; k < n; k++) f.Box(2.2 + (k % 2) * 0.86, k / 2 * 0.56, 9, 0.72, 0.52, 0.4, C.blanc, G, 0.06);
      },
      ["decor"] = (f, n, places) => {
        int[] cols = A(C.rouge, C.orange, C.jaune, C.vert, C.bleu, C.violet, C.rose);
        for (int k = 0; k < 2 + n; k++) { double x = -2.7 + k * 6.4 / (1 + n); f.Cyl(x, 0, 9.4, 0.56, 0.56, 0.95 + (k % 2) * 0.3, C.blanc, G, 18); f.Cyl(x, 0.88 + (k % 2) * 0.3, 9.4, 0.5, 0.5, 0.1, cols[k], G, 18); f.Box(x + 0.1, 0.3, 8.85, 0.22, 0.7 + (k % 2) * 0.3, 0.05, cols[k], G, 0.02); }
        if (n > 1) for (int k = 0; k < Math.Min(5, n + 1); k++) { double r = 1.35 + n * 0.12 - k * 0.19; for (int s = 0; s < 14; s++) { double a = s / 14.0 * Math.PI, b = (s + 1) / 14.0 * Math.PI; f.Rod(A(-3.9, Math.Sin(a) * r + 0.2, 10.2 + Math.Cos(a) * r), A(-3.9, Math.Sin(b) * r + 0.2, 10.2 + Math.Cos(b) * r), 0.11, cols[k], G, 7); } }
        f.At(3.4, 1.2, 9.5, 0, 1, 0.2, -0.35).Cyl(0, 0, 0, 0.12, 0.1, 1.7, C.bois, 0, 10).Cyl(0, -0.3, 0, 0.17, 0.17, 0.35, C.acier, M, 10).End();
      },
      ["jets"] = (f, n, places) => {
        f.Cyl(0, 0, 10.4, 1.7 + n * 0.12, 1.7 + n * 0.12, 0.45, C.blanc, G, 28); f.Loft(0, 10.4, A(A(0.46, 1.5 + n * 0.12, 1.5 + n * 0.12), A(0.461, 0, 0)), C.eau, W, 24); f.Cyl(0, 0.3, 10.4, 0.5, 0.3, 0.6 + n * 0.16, C.acier, M, 16); if (n > 2) f.Cyl(0, 0.8 + n * 0.16, 10.4, 0.25, 0.8, 0.22, C.blanc, G, 22);
        foreach (var s in A(-1, 1)) for (int k = 0; k < 1 + (n > 1 ? 1 : 0) + (n > 3 ? 1 : 0); k++) { f.Box(s * 3.4, k * 0.98, 10, 1.05, 0.94, 0.9, C.nuit, G, 0.1); foreach (var z in A(-1, 1)) f.At(s * 3.4, k * 0.98 + 0.47, 10 + z * 0.44, 0, 1, Math.PI / 2).Cyl(0, -0.04, 0, 0.33, 0.33, 0.08, A(0x5CF0E0, C.rose, C.jaune)[k], L, 16).Cyl(0, -0.06, 0, 0.18, 0.18, 0.12, C.noir, 0, 12).End(); }
      },
      ["dorure"] = (f, n, places) => {
        double r = 1.1 + n * 0.14; f.Cyl(0, 0, 10.2, r + 0.4, r + 0.3, 0.35, C.nuit, 0, 24); f.Loft(0, 10.2, A(A(0.4, 0.5, 0.5), A(0.7, r * 0.95, r * 0.95), A(1.3 + n * 0.12, r, r), A(1.6 + n * 0.12, r * 0.86, r * 0.86), A(1.72 + n * 0.12, r, r), A(1.72 + n * 0.12, r * 0.8, r * 0.8), A(1.6 + n * 0.12, r * 0.74, r * 0.74)), C.or, M, 26); f.Loft(0, 10.2, A(A(1.61 + n * 0.12, r * 0.76, r * 0.76), A(1.62 + n * 0.12, 0, 0)), 0xFFD65C, L, 22);
        for (int k = 0; k < n * 3; k++) { int q = k / 5, i = k % 5; f.Box(-3.6 + (i % 3) * 0.56 + (i > 2 ? 0.28 : 0), q * 0.5 + (i > 2 ? 0.25 : 0), 9.4, 0.5, 0.23, 0.8, C.or, M, 0.05); }
        if (n > 2) foreach (var s in A(-1, 1)) { f.Cyl(s * 3.6, 0, 10.6, 0.26, 0.2, 2 + n * 0.2, C.blanc, G, 14); f.Ball(s * 3.6, 2.2 + n * 0.2, 10.6, 0.34, 0.34, 0.34, C.or, M, 14); }
      },
      ["royal"] = (f, n, places) => {   // le trône géant, tourné vers la vue, sur son tapis rouge
        double s = 1.5 + n * 0.3; f.Box(0, 0, 12.6, 6.4, 0.26, 3.9, C.blanc, G, 0.08); f.Box(0, 0.25, 12.6, 5.4, 0.18, 3, C.velours, 0, 0.05); f.At(0, 0.42, 12.4, Math.PI, s);
        f.Loft(0, 0, BOL, n > 2 ? C.or : C.blanc, n > 2 ? M : G, 28); f.Box(0, 0.12, 0.42, 0.5, 0.48, 0.24, n > 2 ? C.or : C.blanc, n > 2 ? M : G, 0.07); f.Box(0, 0.6, 0.44, 0.7, 0.52, 0.26, n > 3 ? C.or : C.blanc, n > 3 ? M : G, 0.06); f.Box(0, 1.1, 0.44, 0.8, 0.08, 0.34, C.or, M, 0.03);
        f.Ring(0, 0.62, -0.07, 0.31, 0.41, 0.075, C.velours, 0, 26, 0.05); f.Loft(0, 0, A(A(0.5, 0.27, 0.36, -0.06), A(0.501, 0, 0, -0.06)), C.eau, W, 18);
        if (n > 1) { f.Ring(0, 1.22, 0.44, 0.2, 0.2, 0.04, C.or, M, 18); for (int k = 0; k < 6; k++) { double a = k / 6.0 * 6.283; f.Cone(Math.Cos(a) * 0.2, 1.22, 0.44 + Math.Sin(a) * 0.2, 0.07, 0.24, C.or, M, 8); f.Ball(Math.Cos(a) * 0.2, 1.48, 0.44 + Math.Sin(a) * 0.2, 0.035, 0.035, 0.035, k % 2 != 0 ? C.rouge : C.bleu, G, 8); } f.Ball(0, 1.26, 0.44, 0.17, 0.13, 0.17, C.velours, 0, 12); }
        f.End(); foreach (var e in n > 3 ? A(-1, 1, -0.72, 0.72) : new double[] { -1, 1 }) { double x = e * 3.5; f.Cyl(x, 0, 11.4, 0.09, 0.08, 1.7 + n * 0.15, C.or, M, 10); f.Ball(x, 1.78 + n * 0.15, 11.4, 0.16, 0.16, 0.16, C.or, M, 10); f.Box(x + 0.4, 0.85 + n * 0.15, 11.4, 0.74, 0.8, 0.05, C.velours, 0, 0.02); }
      },
      ["essai"] = (f, n, places) => {   // colonnes d'eau sous pression
        for (int k = 0; k < 2 + n; k++) { double x = -3.8 + k * 7.6 / (1 + n), h = 1.8 + n * 0.3 + (k % 2) * 0.7; f.Cyl(x, 0, 9.9, 0.5, 0.5, 0.35, C.nuit, G, 18); f.Cyl(x, 0.35, 9.9, 0.38, 0.38, h, C.eau, W, 18); f.Cyl(x, 0.35 + h, 9.9, 0.5, 0.5, 0.28, C.acier, M, 18); }
        // Une cabine par poste : deux montants et un linteau au-devant de la cuvette. Le store s'y déroule pendant l'essai.
        for (int k = 0; k < places; k++) { double x = Geo.Grid[k][0], z = Geo.Grid[k][1]; foreach (var s in A(-1, 1)) { f.Cyl(x + Gestes.Avant, 0, z + s * Gestes.Large / 2, 0.07, 0.06, Gestes.Haut, C.blanc, G, 10); f.Box(x + Gestes.Avant, 0, z + s * Gestes.Large / 2, 0.34, 0.1, 0.26, C.nuit, 0, 0.03); } f.Box(x + Gestes.Avant, Gestes.Haut - 0.06, z, 0.26, 0.26, Gestes.Large + 0.2, C.vert, G, 0.06); }
        f.Pipe(A(A(-3.8, 0.9, 9.4), A(3.8, 0.9, 9.4)), 0.13, C.vert, G); f.Box(0, 0, 8.95, 1.3, 1.05, 0.5, C.nuit, G, 0.08); f.Box(0, 0.5, 8.68, 1, 0.4, 0.05, 0x7CF5A4, L, 0.03);
      },
      ["papier"] = (f, n, places) => {
        for (int k = 0; k < 1 + (n > 1 ? 1 : 0) + (n > 3 ? 1 : 0); k++) { double r = 0.95 + n * 0.12 - k * 0.18, x = A(-0.2, 2.9, -3.1)[k]; f.Cyl(x, 0, 10, r, r, 1.5 + n * 0.22 - k * 0.2, 0xFFFFFF, 0, 28, 0.06); f.Cyl(x, 0.02, 10, r * 0.36, r * 0.36, 1.52 + n * 0.22 - k * 0.2, C.carton, 0, 18, 0.02); for (int q = 1; q < 4; q++) f.Ring(x, 1.5 + n * 0.22 - k * 0.2, 10, r * (0.36 + q * 0.15), r * (0.36 + q * 0.15), 0.02, 0xE3E0EC, 0, 24); f.Box(x + r * 0.7, 0.03, 9.35 - r * 0.4, 0.8, 0.05, 1.1, 0xFFFFFF, 0, 0.02); }
        for (int k = 0; k < n * 2; k++) f.Cyl(3.7 - (k % 2) * 0.62, k / 2 * 0.42, 8.95, 0.27, 0.27, 0.4, A(0xFFFFFF, C.rose, 0xBFD9FF)[k % 3], 0, 14);
      },
      ["abattants"] = (f, n, places) => {
        double s = 1.3 + n * 0.2; int col = A(C.orange, C.orange, C.violet, C.violet, C.or)[n - 1], m = n > 4 ? M : G; f.At(0, 0.2, 10.4, Math.PI / 2, s, -Math.PI / 2 - 0.12).Ring(0, 0, -0.95, 0.62, 0.86, 0.2, col, m, 34, 0.12).End(); f.Box(0, 0, 10.4, 0.9, 0.35, 2.6, C.nuit, G, 0.1);
        for (int k = 0; k < Math.Min(4, 1 + n); k++) { double x = A(-3.4, 3.4, -2.2, 2.3)[k]; for (int q = 0; q < 2 + n; q++) f.Ring(x, 0.1 + q * 0.16, 9.3, 0.36, 0.44, 0.09, A(C.blanc, C.bois, C.rose, 0xBFD9FF, C.jaune)[(q + k) % 5], G, 18, 0.06); }
      },
      ["emballage"] = (f, n, places) => {
        double[][] P = A(A(-3.6, 0, 1.3), A(-2.2, 0, 1.2), A(-2.9, 1.04, 1.1), A(3.4, 0, 1.4), A(2, 0, 1.1), A(2.8, 1.12, 1.1), A(0.4, 0, 1.2), A(-3.3, 1.92, 0.9), A(3.1, 2, 0.9), A(-0.9, 0, 1), A(-0.2, 0.94, 1));
        for (int k = 0; k < Math.Min(P.Length, 2 + n * 2); k++) Caisse(f, P[k][0], P[k][1], 9.8, P[k][2], (k * 1.7 % 0.3) - 0.15, A(C.creme, C.rouge, C.teal)[k % 3]);
        if (n > 1) { f.Box(0, 0, 10.7, 1.4 + n * 0.14, 1.9 + n * 0.3, 0.8, C.violet, G, 0.08); f.Box(0, 0.01, 10.28, 0.3, 1.9 + n * 0.3, 0.06, C.jaune, G, 0.02); foreach (var s in A(-1, 1)) f.At(s * 0.42, 2.1 + n * 0.3, 10.6, 0, 1, 0, s * 0.5).Ball(0, 0, 0, 0.46, 0.26, 0.2, C.jaune, G, 12).End(); }
      },
      ["expedition"] = (f, n, places) => {   // l'entrepôt : murs, soubassement, toit à deux versants, porte et fenêtres ; il s'allonge à chaque palier
        double h = 1.9 + n * 0.16, L1 = 5 + n * 0.8, z = 11.6, d = 0.95, a = 4.6 - L1, m = 4.6 - L1 / 2, pente = 0.62, T = Math.Tan(pente), c = Math.Cos(pente); int toit = n > 3 ? C.violet : C.teal;
        f.Box(m, 0, z, L1, h, d * 2, C.creme, 0, 0.05); f.Box(m, 0, z, L1 + 0.06, 0.4, d * 2 + 0.06, C.brique, 0, 0.04); foreach (var x in A(a + 0.1, 4.5)) foreach (var s in A(-1, 1)) f.Box(x, 0, z + s * (d - 0.02), 0.22, h, 0.22, C.blanc, 0, 0.03);
        foreach (var s in A(-1, 1)) f.At(m, h + d * T / 2 + 0.06, z + s * (d / 2 + 0.06), 0, 1, s * pente).Box(0, -0.08, 0, L1 + 0.5, 0.16, (d + 0.36) / c, toit, 0, 0.04).End(); f.Rod(A(a - 0.24, h + d * T + 0.13, z), A(4.84, h + d * T + 0.13, z), 0.1, C.blanc);
        foreach (var x in A(a + 0.08, 4.52)) for (int k = 0; k < 4; k++) f.Box(x, h + k * d * T / 4 - 0.02, z, 0.14, d * T / 4 + 0.02, d * 2 * (1 - (k + 0.6) / 4), C.creme, 0, 0.01);
        f.At(4.62, 0, z, Math.PI / 2); f.Box(0.36, 0, 0, 0.74, 1.5, 0.1, C.blanc, 0, 0.03).Box(0.36, 0, 0.05, 0.58, 1.4, 0.08, C.bleu, G, 0.03); f.Box(-0.46, 0.75, 0, 0.66, 0.74, 0.1, C.blanc, 0, 0.03).Box(-0.46, 0.83, 0.04, 0.52, 0.58, 0.08, 0x8FD4F2, G, 0.02); f.Ball(0.36, 1.78, 0.14, 0.12, 0.12, 0.12, 0xFFF1C2, L, 8); f.End();      // le pignon tourné vers la route
        for (int k = 0; k < 2 + n; k++) { double x = a + (k + 0.5) * L1 / (2 + n); f.Box(x, 0.8, z + d, 0.62, 0.7, 0.1, C.blanc, 0, 0.03); f.Box(x, 0.87, z + d + 0.04, 0.48, 0.56, 0.06, 0x8FD4F2, G, 0.02); }
        if (n > 1) for (int k = 0; k < n - 1; k++) f.At(a + (k + 0.7) * L1 / n, h + d * T / 2 + 0.16, z - d / 2 - 0.06, 0, 1, -pente).Box(0, 0, 0, 0.7, 0.07, 0.62, 0x8FD4F2, G, 0.02).End();      // verrières
        if (n > 2) { f.Box(a + 0.9, h + 0.4, z + 0.42, 0.44, 1.1, 0.44, C.brique, 0, 0.04); f.Box(a + 0.9, h + 1.46, z + 0.42, 0.56, 0.12, 0.56, C.creme, 0, 0.03); }
        if (n > 4) { f.Cyl(4.5, h + d * T, z, 0.05, 0.04, 1.7, C.acier, M, 8); f.Box(4.5, h + d * T + 1.15, z + 0.42, 0.04, 0.5, 0.8, C.jaune, 0, 0.01); f.Ball(4.5, h + d * T + 1.74, z, 0.1, 0.1, 0.1, C.or, M, 8); }
        for (int k = 0; k < 2 + n; k++) { double x = a + 0.5 + k * (L1 - 1) / (1 + n); Caisse(f, x, 0, 10.2, 0.66, (k * 1.7 % 0.3) - 0.15, A(C.creme, C.teal, C.rouge)[k % 3]); if (k % 2 == 1) Caisse(f, x, 0.53, 10.2, 0.52, 0.1, A(C.rouge, C.creme)[(k % 4) >> 1]); }      // les colis, à l'abri du mur
      },
    };
    // Postes, rouleaux et mobilier communs, puis la silhouette propre au palier.
    static readonly Dictionary<string, int> Teintes = new Dictionary<string, int>
    {
      ["moulage"] = C.orange, ["emaillage"] = C.teal, ["four"] = C.brique, ["chasse"] = C.bleu, ["decor"] = C.rose, ["jets"] = C.violet, ["dorure"] = C.or, ["royal"] = C.velours, ["essai"] = C.vert,
      ["papier"] = C.creme, ["abattants"] = C.violet, ["emballage"] = C.rouge, ["expedition"] = C.teal,
    };
    public static Forme Atelier(Facility spec, int n) => Make(f =>
    {
      int col = Teintes[spec.id];
      if (spec.role == "gate") { Signature["expedition"](f, n, 0); return; }
      foreach (var s in spec.role == "source" ? A(1) : A(-1, 1))
      {
        double x = s * Geo.SpurU; f.Box(x, 0.36, 4.75, 1.02, 0.14, 7.9, C.acierF, M, 0.03); foreach (var e in A(-0.52, 0.52)) f.Box(x + e, 0.34, 4.75, 0.08, 0.26, 7.9, col, G, 0.03); foreach (var z in A(1.4, 4.7, 8.2)) f.Box(x, 0, z, 0.8, 0.4, 0.16, C.nuit, 0, 0.03);
        for (double z = 1; z < 8.6; z += 0.34) f.Rod(A(x - 0.45, 0.5, z), A(x + 0.45, 0.5, z), 0.055, C.acier, M, 6);
      }
      if (!spec.hidden) for (int k = 0; k < spec.levels[n - 1].slots; k++) { var g = Geo.Grid[k]; f.Cyl(g[0], 0, g[1], 0.5, 0.36, 0.5, C.nuit, G, 18); f.Cyl(g[0], 0.44, g[1], 0.62, 0.62, 0.28, C.blanc, G, 22); f.Ring(g[0], 0.6, g[1], 0.62, 0.62, 0.05, col, G, 22); }
      Signature[spec.id](f, n, spec.levels[n - 1].slots);
    });

    public static Forme Tapis(int e) => Make(f =>
    {
      var l = Geo.Belts[e]; double b = l.length; f.Strip(l, 0.46, 0.3, 0.52, 0x4A5363, 0, 0, b); foreach (var s in A(-1, 1)) f.Strip(l, 0.07, 0.24, 0.62, 0xEEF2F6, G, 0, b, s * 0.55);
      for (double d = 1; d < b; d += 2.6) { var q = l.At(d); f.At(q.x, 0, q.z, Math.Atan2(q.dx, q.dz)).Box(0, 0, 0, 0.9, 0.3, 0.18, C.acierF, M, 0.03).End(); }
    });
  }
}
