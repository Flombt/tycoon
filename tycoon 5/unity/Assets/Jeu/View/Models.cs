// Modèles calculés. Chaque niveau d'un bâtiment change sa silhouette ; les pièces mobiles sont à part.
// Repère d'une ligne : +z = sens du tapis, l'objet entre par −x et le produit sort par +x.
// Équivalent de js/view/models.js, sans dépendance à Unity. Clés : ("line", ligne × 10 + niveau), ("deb", matière × 10 + forme).
using System;
using System.Collections.Generic;
using static System.Math;

namespace Orbitri
{
  public static class Models
  {
  public static class C
  {
    public const string Hull = "#EEE9DF", Hull2 = "#CFCCC6", Steel = "#93A0B0", Dark = "#2B3445", Ink = "#1A2130", Orange = "#FF7A2F", Teal = "#1FB5A8", Glass = "#BDEBF5", Warm = "#FFC46B", White = "#FFFFFF";
  }
  const double P = Math.PI;
  static readonly int[] Sides = { -1, 1 };
  static readonly string[] LINE = Array.ConvertAll(Site.Main.Lines, l => l.Color);
  static readonly double[][] rows = { new[] { 0.0 }, new[] { -1.1, 1.1 }, new[] { -1.75, 0, 1.75 } };
  public static double[] Zs(int n) => rows[Min(n, 3) - 1];
  public static double Reach(int i, int level) => i == 6 ? 4.6 : new[] { 1.7, 2.35, 2.45, 2.75, 2.8 }[Max(0, level - 1)];
  public static double Stem(int L, int i) => 1.35 + L * .16 + (i == 1 && L >= 4 ? .75 : i == 0 ? .15 : 0);
  // cheminées de l'incinérateur : x, z, hauteur, rayon
  public static readonly double[][][] Chimneys =
  {
    new[] { new[] { 0.0, 1.9, 0.9, 0.28 } },
    new[] { new[] { -0.4, 1.9, 1.3, 0.27 }, new[] { 0.45, 1.9, 0.9, 0.24 } },
    new[] { new[] { -0.5, 2.0, 1.4, 0.27 }, new[] { 0.5, 2.0, 1.4, 0.27 } },
    new[] { new[] { -0.55, 2.0, 1.6, 0.27 }, new[] { 0.55, 2.0, 1.6, 0.27 }, new[] { 0.0, 1.4, 1.0, 0.24 } },
    new[] { new[] { -0.6, 1.9, 1.7, 0.28 }, new[] { 0.6, 1.9, 1.7, 0.28 }, new[] { 0.0, 1.6, 2.6, 0.34 } },
  };
  static Kit K(double alpha = 1) => new Kit(alpha);
  static Pt V(double x, double y, double z = 0) => new Pt(x, y, z);
  static Pt V(double x, double y, string c) => new Pt(x, y, 0, c);
  // une ligne : volume plein, puis vitrages dessinés après le reste
  static readonly Dictionary<int, KeyValuePair<Kit, Kit>> twin = new Dictionary<int, KeyValuePair<Kit, Kit>>();
  static KeyValuePair<Kit, Kit> Twin(int a)
  {
    if (twin.TryGetValue(a, out var t)) return t;
    Kit k = K(), G = K(.24);
    lines[a / 10](k, G, a % 10);
    return twin[a] = new KeyValuePair<Kit, Kit>(k, G);
  }
  public static Kit Make(string name, int arg = 0) => defs[name](arg);
  public static IEnumerable<string> Names => defs.Keys;

  static readonly Func<int, Kit>[] debris = {
    // ferraille
    v => { var k = K(); var c = LINE[0]; if (v == 0) { k.In(0, .04, 0, .3).Cube(0, 0, 0, .56, .07, .4, "#B9BEC6", .5, .02).In(.06, .07, 0, .5, 1, .1, .2).Cube(0, 0, 0, .42, .06, .36, c, .4, .02).Out().Out(); k.Cyl(-.1, .1, .06, .09, .18, "#7F8792", .5, 10); }
      else if (v == 1) { k.Ring(0, .12, 0, .21, .075, "#A7AEB8", .5, 18, 8); for (int i = 0; i < 6; i++) k.In(0, .05, 0, i * P / 3).Cube(.29, 0, 0, .12, .14, .12, c, .4, .02).Out(); }
      else { k.In(0, .1, 0, .6).Rod(V(-.32, 0, 0), V(.32, .06, 0), .07, "#A7AEB8", .5).Rod(V(-.2, .02, .12), V(.24, .2, -.1), .055, c, .4).Cube(.28, -.06, 0, .16, .2, .2, "#7F8792", .4, .03).Out(); } return k; },
    // plastique
    v => { var k = K(); var c = LINE[1]; if (v == 0) k.Lathe(0, .02, 0, new[] { V(0, 0), V(.17, 0), V(.19, .05), V(.19, .3), V(.08, .42), V(.08, .5) }, c, .5, 14).Cyl(0, .5, 0, .1, .07, C.White, .4, 12);
      else if (v == 1) k.Lathe(0, .02, 0, new[] { V(0, 0), V(.2, 0), V(.26, .34), V(.23, .34), V(.18, .05), V(0, .05) }, "#FFD2E3", .4, 16).Ring(0, .3, 0, .25, .025, c, .4, 18, 6);
      else k.Cube(0, .02, 0, .44, .3, .3, c, .5, .1).Cube(0, .3, 0, .2, .1, .14, C.White, .4, .04).Ring(0, .3, 0, .13, .02, C.White); return k; },
    // verre
    v => { var k = K(); var c = "#6FE0F2"; if (v == 0) foreach (var (x, z, h, r) in new[] { (0, 0, .5, 0), (.17, .08, .3, 1), (-.16, -.06, .36, 2) }) k.In(x, .02, z, r, 1, .15, .1).Lathe(0, 0, 0, new[] { V(0, 0), V(.11, .02), V(.12, h * .7), V(0, h) }, c, .95, 5).Out();
      else if (v == 1) k.Lathe(0, .02, 0, new[] { V(0, 0), V(.13, 0), V(.14, .24), V(.05, .36), V(.05, .5), V(.07, .52) }, "#8FEBD8", .95, 12);
      else k.In(0, .12, 0, .4, 1, .5).Cyl(0, 0, 0, .27, .07, c, .95, 18).Ring(0, .035, 0, .27, .04, "#E6EEF2", .4).Out(); return k; },
    // circuits
    v => { var k = K(); var c = "#2F9E4B"; if (v == 0) { k.Cube(0, .03, 0, .56, .05, .42, c, .3, .015); k.Cube(-.1, .08, 0, .18, .06, .18, C.Ink, .6, .01); for (int i = 0; i < 3; i++) k.Cube(.14, .08, -.12 + i * .12, .12, .05, .06, "#FFD257", .6, .01); }
      else if (v == 1) { k.Cube(0, .02, 0, .42, .34, .3, "#DDE3E8", .3, .04); k.Cube(0, .06, -.151, .32, .2, .02, "#8CF0A6", 1.7, 0); k.Rod(V(.12, .36, 0), V(.24, .58, 0), .015, C.Steel); }
      else { for (int i = 0; i < 3; i++) k.In(0, .03 + i * .1, 0, i * .35).Cube(0, 0, 0, .44, .05, .3, i % 2 != 0 ? "#48C06A" : c, .3, .01).Cube(0, .05, 0, .14, .03, .14, C.Ink, .5, 0).Out(); } return k; },
    // batteries
    v => { var k = K(); var c = LINE[4]; void cell(double x, double z, double h) => k.Cyl(x, .02, z, .12, h * .7, C.Ink, .5, 12).Cyl(x, .02 + h * .7, z, .12, h * .25, c, .5, 12).Cyl(x, .02 + h * .95, z, .05, .05, "#DDE3E8", .6, 8);
      if (v == 0) { cell(-.13, 0, .46); cell(.14, .04, .4); } else if (v == 1) { k.Cube(0, .02, 0, .5, .3, .3, C.Ink, .4, .04).Cube(0, .1, 0, .51, .1, .31, c, .4, .02).Cyl(-.14, .32, 0, .05, .06, "#E05B4B", .4, 8).Cyl(.14, .32, 0, .05, .06, "#DDE3E8", .4, 8); }
      else k.In(0, .15, 0, .5, 1, 0, P / 2).Cyl(0, -.28, 0, .15, .4, C.Ink, .5, 14).Cyl(0, .12, 0, .15, .14, c, .5, 14).Cyl(0, .26, 0, .06, .05, "#DDE3E8", .6, 8).Out(); return k; },
    // panneaux
    v => { var k = K(); if (v == 0) k.In(0, .06, 0, .4, 1, .12).Cells(.62, .42, 3, 2, LINE[5]).Out(); else if (v == 1) { k.In(0, .06, 0, -.3).Cells(.4, .5, 2, 3, LINE[5]).Out(); k.In(.1, .2, .04, .5, 1, .3, .5).Cells(.3, .4, 2, 2, LINE[5]).Out(); }
      else { k.Cyl(0, .02, 0, .1, .2, "#DDE3E8", .4, 10); foreach (int s in Sides) k.In(s * .26, .14, 0, 0, 1, 0, s * .25).Cells(.32, .34, 2, 2, LINE[5]).Out(); } return k; },
    // noyaux
    v => { var k = K(); var c = LINE[6]; k.Ball(0, .26, 0, .17 + v * .015, "#D9A8FF", 2.1, 14); if (v == 0) k.In(0, .26, 0, 0, 1, .5).Ring(0, 0, 0, .27, .035, "#4A3A66", .6, 22, 6).Out().In(0, .26, 0, 1, 1, 1.3).Ring(0, 0, 0, .27, .035, "#4A3A66", .6, 22, 6).Out();
      else if (v == 1) { for (int i = 0; i < 4; i++) k.In(0, 0, 0, i * P / 2).Cube(.22, .04, 0, .07, .42, .1, "#4A3A66", .5, .02).Out(); k.Cyl(0, .01, 0, .26, .06, c, .5, 14).Cyl(0, .44, 0, .22, .06, c, .5, 14); }
      else { k.Cyl(0, .01, 0, .24, .1, "#4A3A66", .5, 6).Cyl(0, .43, 0, .18, .1, "#4A3A66", .5, 6); } return k; },
  };

  // ------------------------------------------------------------------ produits recyclés
  static readonly Action<Kit>[] products = {
    k => { k.Cube(0, 0, 0, .46, .4, .46, "#C3C9D1", .7, .05).Cube(0, .14, 0, .48, .1, .48, LINE[0], .4, .02); },
    k => { k.Cyl(0, 0, 0, .22, .42, LINE[1], .4, 16).Cyl(0, .4, 0, .24, .06, C.White, .4, 16).Cyl(0, .14, 0, .23, .1, C.White, .3, 16); },
    k => { k.Cube(0, 0, 0, .46, .1, .46, C.Hull, .3, .03); foreach (double x in new[] { -.11, .11 }) foreach (double z in new[] { -.11, .11 }) k.Lathe(x, .1, z, new[] { V(0, 0), V(.085, 0), V(.09, .18), V(.035, .27), V(.035, .36), V(0, .36) }, "#7FE6F5", .98, 10); },
    k => { k.Cube(0, 0, 0, .5, .12, .4, C.Ink, .4, .03).Cube(0, .12, 0, .44, .05, .34, "#43B65A", .4, .01).Cube(0, .17, 0, .18, .06, .18, C.Ink, .6, .02).Cube(.15, .17, 0, .06, .05, .24, "#FFD257", .7, 0); },
    k => { k.Cube(0, 0, 0, .42, .44, .34, C.Ink, .4, .05).Cube(0, .1, 0, .43, .2, .35, LINE[4], .5, .03).Cyl(-.1, .44, 0, .05, .06, C.White, .4, 8).Cyl(.1, .44, 0, .05, .06, C.White, .4, 8); },
    k => { for (int i = 0; i < 3; i++) k.In(0, i * .12, 0).Cells(.52, .4, 3, 2, LINE[5]).Out(); },
    k => { k.Cyl(0, 0, 0, .2, .1, "#4A3A66", .5, 12).Cyl(0, .42, 0, .16, .09, "#4A3A66", .5, 12).Ball(0, .26, 0, .16, "#E3B8FF", 2.5, 14); for (int i = 0; i < 3; i++) k.Rod(V(Cos(i * 2.1) * .17, .08, Sin(i * 2.1) * .17), V(Cos(i * 2.1) * .14, .44, Sin(i * 2.1) * .14), .02, C.Steel); },
  };

  // ------------------------------------------------------------------ seize trouvailles
  static readonly Dictionary<string, Action<Kit>> finds = new Dictionary<string, Action<Kit>> {
    ["canard"] = k => k.Ball(0, .2, 0, .24, "#FFD22E", .5, 16, -1, .8).Ball(.12, .47, 0, .15, "#FFD22E", .5, 14).Cube(.3, .42, 0, .13, .06, .12, "#FF8A1F", .4, .02).Ball(.2, .52, -.1, .03, C.Ink, .8, 8).Ball(.2, .52, .1, .03, C.Ink, .8, 8).In(-.24, .28, 0, 0, 1, 0, .7).Cube(0, 0, 0, .16, .06, .14, "#FFC21A", .4, .03).Out(),
    ["tasse"] = k => k.Lathe(0, .02, 0, new[] { V(0, 0), V(.17, 0), V(.2, .4), V(.17, .4), V(.15, .08), V(0, .08) }, "#F4F1EA", .6, 18).Cyl(0, .3, 0, .16, .03, "#5B3420", .6, 16).In(.22, .22, 0, 0, 1, P / 2).Ring(0, 0, 0, .11, .03, "#E0453B", .5, 16, 6).Out().Cyl(0, .16, 0, .195, .07, "#E0453B", .5, 18),
    ["cle"] = k => k.In(0, .12, 0, .5).Cube(0, -.03, 0, .5, .07, .12, "#C9D0D8", .9, .02).Ring(-.32, 0, 0, .12, .045, "#C9D0D8", .9, 14, 6).Cube(.32, -.04, .09, .18, .09, .08, "#C9D0D8", .9, .02).Cube(.32, -.04, -.09, .18, .09, .08, "#C9D0D8", .9, .02).Cube(0, -.02, 0, .3, .08, .06, "#E0453B", .4, .01).Out(),
    ["ballon"] = k => { k.Ball(0, .3, 0, .29, "#F4F1EA", .5, 18); for (int i = 0; i < 6; i++) k.In(0, .3, 0, i * P / 3, 1, 0, .5).Cyl(0, .265, 0, .085, .03, C.Ink, .5, 5).Out(); k.Cyl(0, .575, 0, .08, .02, C.Ink, .5, 5); },
    ["cactus"] = k => k.Lathe(0, .02, 0, new[] { V(0, 0), V(.14, 0), V(.2, .2), V(.17, .2) }, "#D9673C", .3, 14).Cyl(0, .19, 0, .16, .02, "#5B3420", .1, 12).Cyl(0, .2, 0, .1, .36, "#4DB46A", .3, 10).Ball(0, .55, 0, .1, "#4DB46A", .3, 10).Rod(V(.08, .34, 0), V(.2, .36, 0), .05, "#4DB46A").Rod(V(.2, .34, 0), V(.2, .5, 0), .05, "#4DB46A").Ball(0, .66, 0, .05, "#FF6FA0", 1.2, 8),
    ["gant"] = k => { k.Cube(0, .03, 0, .3, .14, .3, "#EDEAE4", .3, .06).Cube(0, .02, .2, .24, .16, .1, "#E0453B", .4, .03); for (int i = 0; i < 4; i++) k.Rod(V(-.11 + i * .075, .1, -.12), V(-.13 + i * .088, .1, -.33), .036, "#EDEAE4"); k.Rod(V(.12, .1, .04), V(.26, .1, -.07), .04, "#EDEAE4"); },
    ["reveil"] = k => { k.In(0, .27, 0, 0, 1, P / 2).Cyl(0, -.08, 0, .22, .16, "#E0453B", .6, 20).Cyl(0, -.095, 0, .18, .02, "#FFF8E8", .3, 20).Out(); k.Cube(0, .27, -.1, .025, .13, .015, C.Ink, .3, 0).Cube(.04, .26, -.1, .1, .025, .015, C.Ink, .3, 0); foreach (int s in Sides) k.Ball(s * .13, .49, 0, .08, "#F0C75A", .8, 10).Rod(V(s * .1, .1, 0), V(s * .17, .01, 0), .025, C.Steel); },
    ["theiere"] = k => k.Ball(0, .2, 0, .23, "#3E7FD1", .7, 18, -.8, .85).Cyl(0, .36, 0, .12, .05, "#F4F1EA", .6, 14).Ball(0, .43, 0, .04, "#F0C75A", .8, 8).Rod(V(.18, .16, 0), V(.38, .36, 0), .04, "#3E7FD1", .7).In(-.24, .22, 0, 0, 1, P / 2).Ring(0, 0, 0, .12, .03, "#F4F1EA", .5, 16, 6).Out(),
    ["photo"] = k => k.Cube(0, .04, 0, .5, .32, .18, "#3A3F4C", .4, .04).Cube(0, .24, 0, .51, .1, .185, "#D8D3C8", .5, .03).In(0, .19, -.09, 0, 1, -P / 2).Cyl(0, 0, 0, .12, .12, "#1A1E28", .8, 16).Cyl(0, .11, 0, .08, .02, "#7FC8F0", .98, 14).Out().Cube(.15, .36, 0, .1, .05, .08, "#E0453B", .5, .01),
    ["nain"] = k => k.Cyl(0, .02, 0, .15, .26, "#3E7FD1", .3, 12, .12).Ball(0, .34, 0, .11, "#F2C29C", .3, 12).Ball(0, .29, -.05, .11, "#F7F5F0", .2, 12).Lathe(0, .4, 0, new[] { V(.13, 0), V(.02, .3), V(0, .3) }, "#E0453B", .3, 12),
    ["fusee"] = k => { k.Lathe(0, .08, 0, new[] { V(0, 0), V(.09, 0), V(.13, .16), V(.1, .36), V(0, .54) }, "#D9A05B", .3, 14, true).Cyl(0, .26, 0, .13, .06, "#E0453B", .4, 14); for (int i = 0; i < 3; i++) k.In(0, 0, 0, i * 2.094).Cube(.14, .02, 0, .12, .18, .03, "#E0453B", .4, .01).Out(); },
    ["guitare"] = k => k.In(0, .09, 0, .5).Cyl(-.17, -.05, 0, .17, .1, "#C9752F", .7, 16).Cyl(.03, -.05, 0, .13, .1, "#C9752F", .7, 16).Cyl(-.1, .05, 0, .06, .012, C.Ink, .3, 12).Cube(.28, .02, 0, .4, .04, .06, "#4A2C18", .4, .01).Cube(.5, .01, 0, .1, .06, .1, "#4A2C18", .4, .01).Out(),
    ["globe"] = k => k.Cyl(0, .02, 0, .2, .13, "#A03B34", .5, 16).Ball(0, .32, 0, .2, "#D6F2FA", .98, 18, -.75).Lathe(0, .52, 0, new[] { V(.03, -.02), V(0, .03) }, C.White, .4, 8).Cube(0, .15, -.18, .12, .05, .06, "#F0C75A", .7, .01),
    ["disque"] = k => k.In(0, .28, 0, 0, 1, 1.15).Cyl(0, 0, 0, .28, .03, "#F2C24A", .95, 28).Ring(0, .03, 0, .2, .008, "#A97B1C", .9, 28, 4).Ring(0, .03, 0, .14, .008, "#A97B1C", .9, 28, 4).Cyl(0, .028, 0, .08, .015, "#E0453B", .5, 16).Out(),
    ["casque"] = k => k.Ball(0, .26, 0, .26, "#F4F1EA", .6, 18).In(0, .27, -.1, 0, V(.8, .62, 1)).Ball(0, 0, 0, .24, "#E9A93A", .98, 16).Out().Cyl(0, .01, 0, .2, .07, C.Steel, .5, 16).Cube(.26, .18, 0, .05, .16, .14, "#E0453B", .4, .02),
    ["couronne"] = k => { k.Lathe(0, .06, 0, new[] { V(.23, 0), V(.25, .2), V(.22, .2), V(.2, 0) }, "#F6C431", .95, 20); for (int i = 0; i < 6; i++) { var a = i * P / 3; var x = Cos(a) * .235; var z = Sin(a) * .235; k.Lathe(x, .25, z, new[] { V(.06, 0), V(0, .16) }, "#F6C431", .95, 6).Ball(x, .43, z, .035, i % 2 != 0 ? "#E0453B" : "#3EC6D8", .98, 8); } },
  };

  // ------------------------------------------------------------------ sept lignes, cinq niveaux
  static void plinth(Kit k, double len, string c) {
    k.Cube(.5, 0, 0, 4.1, .16, len * 2, C.Dark, .2, .05).Cube(.5, .1, 0, 3.96, .1, len * 2 - .14, C.Hull2, .15, .03);
    foreach (int s in Sides) k.Cube(.5, .12, s * (len - .13), 3.9, .1, .1, c, .3, .02);
    k.Cube(-2.16, 0, 1.45, .98, .34, 1.9, C.Dark, .2, .05).Cube(-2.16, .34, 1.45, .84, .03, 1.76, "#465268", .2, .01);         // plateau d'attente
    k.Cyl(-2.12, 0, 0, .34, .42, c, .4, 16).Cyl(-2.12, .42, 0, .26, .12, C.Dark, .4, 16);                                     // pied du bras
    k.In(2.62, .3, 0, 0, 1, 0, -.12).Cube(0, 0, 0, .8, .08, .72, C.Steel, .5, .02).Cube(0, .06, .36, .8, .1, .05, c, .3, .01).Cube(0, .06, -.36, .8, .1, .05, c, .3, .01).Out();
  }
  static void beacon(Kit k, double x, double y, double z, string c) => k.Cyl(x, y, z, .07, .1, C.Dark, .4, 10).Ball(x, y + .16, z, .1, c, 2.1, 10);

  static readonly Action<Kit, Kit, int>[] lines = {
    // 0 — presse : portiques, vérins, volant d'inertie
    (k, G, L) => {
      var c = LINE[0]; var n = Site.Main.Slots[L - 1]; var H = 2 + L * .22; plinth(k, Reach(0, L), c);
      foreach (double z in Zs(n)) {
        k.Cube(.4, .2, z, 1.75, .5, 1.3, C.Steel, .5, .07).Cube(.4, .66, z, 1.35, .1, 1.02, C.Dark, .6, .03);
        foreach (double x in new[] { -.36, 1.16 }) foreach (int s in Sides) k.Cyl(x, .6, z + s * .5, .085, H - .6, "#D8DDE3", .9, 10);
        k.Cube(.4, H, z, 1.95, .46, 1.4, c, .45, .1).Cube(.4, H + .1, z, 1.98, .1, 1.43, C.Hull, .3, .02).Cyl(.4, H + .46, z, .34, .34 + L * .08, C.Hull, .4, 18).Cyl(.4, H + .78 + L * .08, z, .24, .12, C.Dark, .4, 14);
      }
      if (L >= 2) k.Pipe(new[] { V(1.95, .3, -1.1), V(1.95, H + .2, -1.1), V(1.95, H + .2, 1.1), V(1.95, .3, 1.1) }, .08, "#D8DDE3", .8);
      if (L >= 3) foreach (int s in Sides) k.Cyl(2, .2, s * 1.9, .33, 1.5 + L * .12, C.Hull, .4, 16).Cyl(2, .8, s * 1.9, .345, .16, c, .4, 16).Ball(2, 1.68 + L * .12, s * 1.9, .33, C.Hull, .4, 14, 0, .6);
      if (L >= 4) k.Cube(.4, H + 1.22, 0, .5, .2, 4.4, C.Dark, .4, .05).Cube(.4, H + 1.4, 0, .3, .12, 4.4, c, .4, .03);
      if (L >= 5) { foreach (int s in Sides) k.Cyl(-.7, .2, s * 2.3, .17, H + 1.6, C.Hull2, .4, 12).Cyl(-.7, H + 1.5, s * 2.3, .21, .32, c, .4, 12); beacon(k, .4, H + 1.52, 0, "#FFB067"); beacon(k, .4, H + 1.52, 1.75, "#FFB067"); beacon(k, .4, H + 1.52, -1.75, "#FFB067"); }
    },
    // 1 — granuleur : tambours et silos de billes
    (k, G, L) => {
      var c = LINE[1]; var n = Site.Main.Slots[L - 1]; var len = Reach(1, L); plinth(k, len, c);
      foreach (double z in Zs(n)) {
        foreach (double x in new[] { -.75, .95 }) k.Cube(x, .2, z, .2, .72, 1.1, C.Dark, .3, .04).Cube(x, .82, z, .24, .16, 1.24, C.Hull, .3, .04);
        k.Lathe(-1.02, 1.42, z, new[] { V(.2, 0), V(.5, .55), V(.44, .55), V(.15, 0) }, C.Hull, .4, 16).Ring(-1.02, 1.97, z, .47, .05, c, .4, 20, 6);
      }
      void silo(double x, double z, double h, double r = .42) {
        k.Cyl(x, .2, z, r + .06, .3, C.Dark, .4, 18).Cyl(x, .5 + h, z, r + .06, .14, C.Hull, .4, 18).Lathe(x, .64 + h, z, new[] { V(r, 0), V(.1, .32), V(.1, .46), V(0, .46) }, c, .4, 18);
        G.Cyl(x, .5, z, r, h, C.Glass, .9, 18); k.Cyl(x, .5, z, r - .06, h * .78, "#FF8FBD", .25, 14);
        for (int i = 0; i < 9; i++) if (i == 0 || i % 3 != 0) k.Ball(x + Cos(i * 2.4) * r * .6 * (i % 3) / 2, .5 + h * .78, z + Sin(i * 2.4) * r * .6 * (i % 3) / 2, .1, i % 2 != 0 ? "#FFC1DA" : c, .5, 8);
      }
      silo(1.92, L == 1 ? 1.05 : 0, 1 + L * .18); if (L >= 2) { silo(1.92, 1.7, .8 + L * .14, .36); silo(1.92, -1.7, .8 + L * .14, .36); }
      if (L >= 3) { var h = 2.1 + L * .2; k.Pipe(new[] { V(.1, 1.4, -.9), V(.1, h, -.9), V(.1, h, .9), V(.1, 1.4, .9) }, .11, C.Hull, .5).Cyl(.1, h - .16, 0, .2, .32, c, .4, 14); }
      if (L >= 4) { k.Cube(.6, .2, 2.42, 2, .9, .4, C.Hull, .3, .06); for (int i = 0; i < 4; i++) k.Cube(-.1 + i * .45, .55, 2.21, .3, .3, .03, i % 2 != 0 ? "#FFB3D1" : c, 1.5, .01); k.Cube(.6, .2, -2.45, 2, .6, .4, C.Hull, .3, .06); }
      if (L >= 5) { for (int i = 0; i < 6; i++) k.Cyl(.1, 2.6 + i * .28, 0, .5 - i * .035, .28, i % 2 != 0 ? C.Hull : c, .4, 20); k.Ball(.1, 4.36, 0, .36, "#FFB3D1", 1.5, 16); }
    },
    // 2 — verrerie : fours en dôme, cheminées, cristaux
    (k, G, L) => {
      var c = LINE[2]; var n = Site.Main.Slots[L - 1]; var len = Reach(2, L); var r = n == 3 ? .78 : .92; plinth(k, len, c);
      foreach (double z in Zs(n)) {
        k.Cyl(-.2, .2, z, r + .1, .34, C.Steel, .4, 22).Ball(-.2, .54, z, r, C.Hull, .3, 24, 0, 1.12).Ring(-.2, .56, z, r + .02, .07, c, .4, 26, 6);
        foreach (double a in new[] { 0, -P / 2 }) k.In(-.2, .54, z, a).Cube(r * .82, .02, 0, .36, .52, .56, C.Dark, .3, .1).Cube(r * .82 + .17, .08, 0, .05, .36, .4, "#FF9A3D", 2.6, .04).Out();
        k.Cyl(-.2, .5 + r, z, .2, .5 + L * .16, C.Hull2, .3, 14, .15).Cyl(-.2, .94 + r + L * .16, z, .2, .12, c, .4, 14);
        k.Cube(1.55, .2, z, .5, .5, .5, C.Dark, .3, .06).Cyl(1.55, .7, z, .05, .3, C.Steel, .8, 8).Ring(1.55, .72, z, .2, .035, "#FF9A3D", 2, 16, 6);
      }
      void crystal(double x, double y, double z, double h, double q) { k.Lathe(x, y, z, new[] { V(0, 0), V(q, .05), V(q * 1.1, h * .72), V(0, h) }, "#7DE3F4", .98, 6); }
      if (L >= 2) { crystal(2.12, .2, 0, 1.2, .2); crystal(1.98, .2, .34, .8, .15); }
      if (L >= 3) { k.Cyl(.65, .2, 0, .3, 3 + L * .1, C.Hull, .3, 16, .22).Cyl(.65, 2.2, 0, .3, .2, c, .4, 16).Cyl(.65, 3.1 + L * .1, 0, .3, .14, C.Dark, .4, 16); }
      if (L >= 4) foreach (int s in Sides) { k.Cube(2.05, .2, s * 2.1, .55, .14, .9, C.Hull, .3, .04); crystal(2.05, .34, s * 1.9, 1.5, .2); crystal(2.05, .34, s * 2.3, 1.05, .16); }
      if (L >= 5) { crystal(.65, 3.7, 0, 1.7, .4); for (int i = 0; i < 5; i++) { var a = i * 1.257; k.In(.65 + Cos(a) * .3, 3.72, Sin(a) * .3, -a, 1, 0, -.45); crystal(0, 0, 0, .9, .16); k.Out(); } }
    },
    // 3 — atelier : salles blanches vitrées, lasers, baies de calcul
    (k, G, L) => {
      var c = LINE[3]; var n = Site.Main.Slots[L - 1]; var len = Reach(3, L); var h = 1.45; plinth(k, len, c);
      foreach (double z in Zs(n)) {
        k.Cube(.1, .2, z, 1.95, .5, 1.42, C.Hull, .3, .07).Cube(.1, .42, z, 1.98, .1, 1.45, c, .4, .02).Cube(.1, .7, z, 1.5, .06, 1, "#3A465A", .5, .02);
        foreach (double x in new[] { -.8, 1 }) foreach (int s in Sides) k.Cube(x, .7, z + s * .63, .08, h, .08, C.Hull, .3, .02);
        G.Cube(.1, .7, z, 1.82, h, 1.3, C.Glass, .95, .03);
        k.Cube(.1, .7 + h, z, 2.02, .16, 1.48, C.Hull, .3, .06).Cube(-.35, .86 + h, z, .6, .14, .6, C.Dark, .4, .04).Ring(-.35, 1.01 + h, z, .2, .03, c, .4, 16, 6).Cube(.6, .86 + h, z, .5, .1, .8, c, .4, .03);
        k.Cube(.1, .66 + h, z, 1.4, .04, .1, "#C9FFD8", 2.2, 0);
      }
      void rack(double z, double q) { k.Cube(1.98, .2, z, .62, q, .8, C.Ink, .4, .05); for (int i = 0; i < q / .22 - 1; i++) foreach (double x in new[] { 2.3, 1.66 }) k.Cube(x, .32 + i * .22, z, .02, .06, .6, i % 3 != 0 ? "#4CF08A" : "#FFD257", 1.9, 0); k.Cube(1.98, .2 + q, z, .66, .08, .84, c, .4, .02); }
      if (L >= 2) rack(0, 1.4 + L * .12); else rack(1.05, 1.1);
      if (L >= 3) { rack(1.85, 1.9); rack(-1.85, 1.9); k.Pipe(new[] { V(1.98, 2.2, -1.85), V(1.98, 2.55, -1.85), V(1.98, 2.55, 1.85), V(1.98, 2.2, 1.85) }, .06, "#FFD257", .5); }
      if (L >= 4) { k.Cyl(.6, 2.4, 0, .1, .7, C.Steel, .5, 10).In(.6, 3.15, 0, .7, 1, -.7).Lathe(0, 0, 0, new[] { V(0, 0), V(.42, .1), V(.72, .34), V(.66, .36), V(.38, .16), V(0, .07) }, C.Hull, .4, 22).Rod(V(0, .05, 0), V(0, .5, 0), .03, C.Steel).Ball(0, .52, 0, .08, c, 1.8, 10).Out(); }
      if (L >= 5) { k.Cube(-.35, 2.42, 0, .9, .9, 3.6, C.Hull, .3, .08); G.Cube(-.35, 2.5, 0, 1, .66, 3.4, "#9CF5BE", .95, .03); k.Cube(-.35, 3.32, 0, 1.1, .12, 3.8, c, .4, .04); beacon(k, -.35, 3.44, 1.6, "#7CFFAC"); beacon(k, -.35, 3.44, -1.6, "#7CFFAC"); }
    },
    // 4 — centrale : cellules à charger, bobine
    (k, G, L) => {
      var c = LINE[4]; var n = Site.Main.Slots[L - 1]; var len = Reach(4, L); var h = 1.25 + L * .1; plinth(k, len, c);
      foreach (double z in Zs(n)) {
        k.Cyl(.1, .2, z, .78, .26, C.Dark, .4, 24).Ring(.1, .46, z, .68, .06, c, .4, 26, 6); G.Cyl(.1, .46, z, .6, h, C.Glass, .95, 24);
        k.Cyl(.1, .46 + h, z, .7, .24, C.Hull, .4, 24).Cyl(.1, .7 + h, z, .5, .1, c, .4, 20).Cyl(.1, .8 + h, z, .2, .18, C.Steel, .8, 14);
        for (int i = 0; i < 4; i++) k.In(.1, 0, z, i * P / 2 + .78).Cube(.68, .4, 0, .08, h + .1, .12, C.Hull, .3, .02).Out();
        k.Pipe(new[] { V(.1, .94 + h, z), V(1.7, .94 + h, z), V(1.7, .4, z) }, .055, C.Ink, .4);
      }
      k.Cube(1.98, .2, 0, .6, .7, len * 1.5, C.Hull, .3, .07); for (int i = 0; i < 3; i++) k.Cube(2.29, .42, (i - 1) * .6, .03, .24, .34, i == 1 ? "#FFE27A" : c, 1.7, .01);
      if (L >= 3) foreach (int s in Sides) { k.Cyl(1.98, .9, s * 1.7, .16, .9, C.Steel, .5, 12); for (int i = 0; i < 4; i++) k.Cyl(1.98, 1 + i * .2, s * 1.7, .25, .08, "#8E5C3B", .6, 16); k.Ball(1.98, 1.95, s * 1.7, .17, "#FFF1B0", 1.6, 12); }
      if (L >= 4) k.Ring(.1, h + 1.35, 0, 1.55, .09, C.Hull, .5, 34, 8).Ring(.1, h + 1.35, 0, 1.55, .035, c, 1.6, 34, 6);
      if (L >= 5) { for (int i = 0; i < 4; i++) { var a = i * P / 2 + P / 4; k.Pipe(new[] { V(.1 + Cos(a) * 1.9 * .85, .2, Sin(a) * 2.4), V(.1 + Cos(a) * 1.7, 3, Sin(a) * 1.9), V(.1 + Cos(a) * .6, 3.9, Sin(a) * .6) }, .1, C.Hull, .4); } k.Ring(.1, 3.95, 0, .75, .14, c, .7, 28, 8); }
    },
    // 5 — corolle : fleurs solaires sur tiges
    (k, G, L) => {
      var c = LINE[5]; var n = Site.Main.Slots[L - 1]; var len = Reach(5, L); plinth(k, len, c);
      int stem = -1; foreach (double z in Zs(n)) { stem++;
        var h = Stem(L, stem);
        k.Lathe(.35, .2, z, new[] { V(.62, 0), V(.46, .2), V(.2, .34), V(.13, h - .2), V(.26, h) }, C.Hull, .35, 18).Ring(.35, .5, z, .27, .05, c, .5, 18, 6).Cyl(.35, h + .18, z, .26, .1, c, .5, 16);
        for (int j = 0; j < 3; j++) k.In(.35, .2, z, j * 2.09).Cube(.52, 0, 0, .3, .2, .16, C.Dark, .4, .04).Out();
      }
      k.Cube(2, .2, 0, .6, .5, 1.1, C.Hull, .3, .06).Cube(2, .7, 0, .5, .05, 1, "#2A49B8", .9, .02);
      if (L >= 2) foreach (int s in Sides) k.In(2, .75, s * 1.3, 0, 1, 0, -.35).Cells(.8, 1, 2, 3, c).Out().Cyl(2, .2, s * 1.3, .08, .55, C.Steel, .5, 8);
      if (L >= 3) foreach (int s in Sides) k.Lathe(-1.05, .2, s * 2.1, new[] { V(.28, 0), V(.34, .3), V(.3, .34), V(0, .34) }, C.Hull, .3, 14).Ball(-1.05, .66, s * 2.1, .3, "#4FBF7B", .2, 10).Ball(-.9, .86, s * 2.05, .18, "#6AD493", .2, 8);
      if (L >= 4) k.Pipe(new[] { V(.35, .5, -1.75), V(1.4, 1.1, -1), V(1.4, 1.1, 1), V(.35, .5, 1.75) }, .07, c, .5);
      if (L >= 5) { k.Ring(.35, 1.35, 0, 1.25, .07, C.Hull, .5, 34, 6); for (int i = 0; i < 6; i++) { var a = i * P / 3 + .3; beacon(k, .35 + Cos(a) * 1.25, 1.36, Sin(a) * 1.25, "#9DB0FF"); } }
    },
    // 6 — le cœur d'étoile : la pièce maîtresse
    (k, G, L) => {
      var c = LINE[6]; k.Cube(.5, 0, 0, 4.1, .16, 9.2, C.Dark, .2, .05).Cube(.5, .1, 0, 3.96, .1, 9.06, C.Hull2, .15, .03);
      foreach (int s in Sides) k.Cube(.5, .12, s * 4.47, 3.9, .1, .1, c, .3, .02);
      k.Cube(-2.16, 0, 1.45, .98, .34, 1.9, C.Dark, .2, .05).Cube(-2.16, .34, 1.45, .84, .03, 1.76, "#465268", .2, .01).Cyl(-2.12, 0, 0, .34, .42, c, .4, 16).Cyl(-2.12, .42, 0, .26, .12, C.Dark, .4, 16);
      k.In(2.62, .3, 0, 0, 1, 0, -.12).Cube(0, 0, 0, .8, .08, .72, C.Steel, .5, .02).Out();
      k.Lathe(.5, .2, 0, new[] { V(1.85, 0), V(1.75, .35), V(1.2, .5), V(.8, .9), V(.5, 1) }, "#4A3A66", .5, 32).Ring(.5, .56, 0, 1.72, .08, c, .5, 36, 6).Ring(.5, 1.2, 0, .5, .07, "#D9A8FF", 2.2, 24, 6);
      var N = new[] { 2, 4, 4, 6, 6 }[L - 1];
      for (int i = 0; i < N; i++) { var a = P / 2 + i * 2 * P / N; var x = Cos(a); var z = Sin(a); k.Pipe(new[] { V(.5 + x * 1.75, .3, z * 2.2), V(.5 + x * 1.95, 1.6, z * 2.55), V(.5 + x * 1.75, 2.9, z * 2.3), V(.5 + x * 1.35, 3.6 + L * .08, z * 1.75) }, .14, C.Hull, .4).Ball(.5 + x * 1.3, 3.66 + L * .08, z * 1.7, .2, c, 1.5, 12); }
      void cap(double z, double h) { k.Cyl(.5, .2, z, .62, .3, C.Dark, .4, 22).Cyl(.5, .5, z, .5, h, C.Hull, .4, 22).Ball(.5, .5 + h, z, .5, C.Hull, .4, 18, 0, .7); for (int i = 0; i < 3; i++) k.Ring(.5, .75 + i * h * .3, z, .51, .05, i % 2 != 0 ? "#D9A8FF" : c, 1.7, 22, 6); }
      cap(3.7, 1 + L * .2); cap(-3.7, 1 + L * .2);
      if (L >= 2) foreach (int s in Sides) k.Pipe(new[] { V(.5, 1, s * 3.7), V(.5, .45, s * 2.6), V(.5, .45, s * 1.8) }, .13, c, .5);
      if (L >= 3) foreach (int s in Sides) foreach (double x in new[] { -.95, 1.95 }) k.Cyl(x, .2, s * 3.6, .24, 1.3 + L * .2, C.Hull2, .4, 14).Cyl(x, 1.4 + L * .2, s * 3.6, .28, .16, c, .5, 14).Ball(x, 1.72 + L * .2, s * 3.6, .16, "#D9A8FF", 2, 10);
      if (L >= 4) k.Ring(.5, 4.5, 0, 1.5, .13, C.Hull, .5, 38, 8).Ring(.5, 4.5, 0, 1.36, .05, "#D9A8FF", 2.1, 38, 6);
      if (L >= 5) { k.Ring(.5, 5.1, 0, .95, .1, C.Hull, .5, 30, 8).Ring(.5, 5.1, 0, .84, .04, "#F0DBFF", 2.4, 30, 6); for (int i = 0; i < 6; i++) { var a = i * P / 3; k.Lathe(.5 + Cos(a) * 1.5, 4.55, Sin(a) * 1.5, new[] { V(.13, 0), V(.1, .5), V(0, 1) }, c, .6, 8); } }
    },
  };
  

  // pièces mobiles
  static readonly Dictionary<string, Func<int, Kit>> defs = new Dictionary<string, Func<int, Kit>> {
    ["deb"] = a => debris[a / 10](a % 10),
    ["prod"] = t => { var k = K(); products[t](k); return k; },
    ["find"] = i => { var k = K(); k.In(0, 0, 0, 0, 1.12); finds[Site.Main.Finds[i].Id](k); return k.Out(); },
    ["line"] = a => Twin(a).Key,
    ["pane"] = a => Twin(a).Value,
    ["tag"] = _ => { var k = K(); k.Cyl(0, 0, 0, .4, .05, C.White, .2, 20); k.Flat = true; return k; },
    ["ram"] = _ => K().Cube(0, 0, 0, 1.24, .4, .92, C.Dark, .6, .05).Cube(0, .4, 0, .9, .14, .7, "#FFC04A", .5, .03).Cyl(0, .5, 0, .13, 1.3, "#E4E8EC", .95, 12),
    ["drum"] = _ => { var k = K(); k.In(0, 0, 0, 0, 1, 0, P / 2); k.Lathe(0, -.92, 0, new[] { V(.4, 0), V(.62, .06), V(.62, 1.78), V(.4, 1.84) }, C.Hull, .45, 26); for (int i = 0; i < 3; i++) k.Cyl(0, -.72 + i * .62, 0, .65, .16, LINE[1], .45, 26); for (int i = 0; i < 6; i++) k.In(0, 0, 0, i * P / 3).Cube(.63, -.4, 0, .06, .36, .24, i % 2 != 0 ? "#FFD2E3" : C.Dark, .5, .02).Cube(.63, .2, 0, .06, .36, .24, i % 2 != 0 ? C.Dark : "#FFD2E3", .5, .02).Out(); return k.Out(); },
    ["bubble"] = _ => K(.42).Ball(0, 0, 0, 1, "#8FEAF8", .98, 20),
    ["ember"] = _ => K().Ball(0, 0, 0, 1, "#FF8A2A", 2.2, 12),
    ["head"] = _ => K().Cube(0, .12, 0, .22, .26, .22, C.Hull, .4, .04).Cyl(0, 0, 0, .06, .14, C.Dark, .6, 10).Cube(0, .38, 0, .1, .3, .1, C.Steel, .6, .02),
    ["board"] = _ => K().Cube(0, 0, 0, .9, .05, .62, "#2F9E4B", .3, .015).Cube(-.2, .05, 0, .24, .06, .24, C.Ink, .6, .02).Cube(.22, .05, .14, .2, .05, .1, "#FFD257", .7, .01).Cube(.22, .05, -.12, .2, .05, .1, C.Ink, .6, .01),
    ["charge"] = _ => K().Lathe(0, 0, 0, new[] { V(0, 0), V(.52, 0), V(.52, 1), V(0, 1) }, "#FFCF33", 1.75, 24),
    ["petal"] = _ => { var k = K(); k.Slab(new[] { V(.1, -.1), V(.45, -.3), V(1, -.34), V(1.28, 0), V(1, .34), V(.45, .3), V(.1, .1) }, -.03, .05, C.Hull, .3); k.Slab(new[] { V(.26, -.1), V(.5, -.24), V(.95, -.27), V(1.17, 0), V(.95, .27), V(.5, .24), V(.26, .1) }, .02, .025, "#3557E0", .95); k.Cube(.68, .04, 0, .9, .015, .025, "#AEBBFF", .5, 0).Cube(.62, .04, 0, .02, .015, .48, "#AEBBFF", .5, 0).Cube(.92, .04, 0, .02, .015, .5, "#AEBBFF", .5, 0); return k; },
    ["pistil"] = _ => K().Ball(0, 0, 0, .3, "#FFD257", 1.6, 16, -.2).Ring(0, -.02, 0, .3, .06, C.Hull, .4, 20, 6),
    ["star"] = _ => K().Ball(0, 0, 0, 1, "#B25BFF", 1.75, 26),
    ["gyro"] = R => { var k = K(); k.Ring(0, 0, 0, R / 100.0, .075, C.Hull, .7, 54, 8).Ring(0, 0, 0, R / 100.0 - .08, .03, "#C68BFF", 2.3, 54, 6); foreach (int s in Sides) k.Cube(s * R / 100.0, -.14, 0, .28, .28, .28, LINE[6], .6, .05); return k; },
    ["bone"] = _ => K().Cube(0, .06, 0, .2, .88, .2, C.Hull, .4, .05).Cube(0, .3, 0, .22, .3, .22, C.Orange, .4, .03).In(0, 0, 0, 0, 1, 0, P / 2).Cyl(0, -.15, 0, .15, .3, C.Dark, .5, 14).Out(),
    ["claw"] = _ => K().Cyl(0, 0, 0, .13, .12, C.Dark, .5, 12).Cube(.16, -.18, 0, .05, .2, .12, C.Steel, .6, .02).Cube(-.16, -.18, 0, .05, .2, .12, C.Steel, .6, .02).Cube(0, -.02, 0, .4, .06, .14, C.Orange, .4, .02),

  // ------------------------------------------------------------------ portique de scan
    ["scanner"] = L => {
    var k = K(); var c = C.Teal; void arch(double z, double w, double h) { foreach (int s in Sides) k.Cube(s * w, 0, z, .34, h, .4, C.Hull, .35, .08).Cube(s * w, .1, z, .37, .3, .43, C.Dark, .3, .03).Cube(s * (w - .18), .55, z, .03, h - .9, .12, "#8CF7EA", 2.4, 0); k.Cube(0, h - .1, z, w * 2 + .5, .42, .52, C.Hull, .35, .1).Cube(0, h - .02, z, w * 2 + .54, .12, .55, c, .4, .02).Cube(0, h - .13, z, w * 2 - .4, .05, .14, "#8CF7EA", 2.6, 0); }
    if (L <= 2) arch(0, .95, 1.75); if (L >= 2) arch(L == 2 ? 1 : .95, .95, L == 2 ? 1.75 : 1.95); if (L >= 3) { arch(-.95, .95, 1.95); k.Cube(0, 2.1, 0, 1.7, .3, 1.7, C.Hull, .35, .08).Cube(0, 2.38, 0, 1.2, .08, 1.2, c, .4, .03); }
    k.Cube(1.55, 0, 0, .5, .9, .6, C.Dark, .3, .05).In(1.5, .92, 0, 0, 1, -.35).Cube(0, 0, 0, .55, .42, .06, C.Hull, .3, .03).Cube(0, .05, -.035, .45, .3, .02, "#8CF7EA", 1.9, 0).Out();
    if (L >= 4) k.Cyl(0, 2.46, 0, .09, .5, C.Steel, .5, 10).In(0, 3, 0, .8, 1, -.6).Lathe(0, 0, 0, new[] { V(0, 0), V(.45, .12), V(.75, .38), V(.7, .4), V(.4, .18), V(0, .07) }, C.Hull, .4, 22).Rod(V(0, .05, 0), V(0, .5, 0), .03, C.Steel).Ball(0, .52, 0, .08, "#8CF7EA", 2, 10).Out();
    if (L >= 5) { foreach (double z in new[] { -1.5, 1.5 }) k.In(0, 1.05, z, 0, 1, P / 2).Ring(0, 0, 0, 1.32, .1, C.Hull, .5, 34, 8).Ring(0, 0, 0, 1.2, .04, "#8CF7EA", 2.4, 34, 6).Out(); beacon(k, -.6, 2.42, -.6, "#8CF7EA"); beacon(k, .6, 2.42, -.6, "#8CF7EA"); }
    return k;
  },
    ["beam"] = _ => { var k = K(.3); k.Cube(0, 0, 0, 1.3, 1.1, .03, "#8CF7EA", 1.9, 0); k.Flat = true; return k; },

  // ------------------------------------------------------------------ incinérateur : l'objet arrive par −z
    ["burner"] = L => {
    var k = K(); var w = 1.9 + L * .1; var h = 1.35 + L * .16;
    k.Cube(0, 0, 1.3, w, .24, 2.7, C.Dark, .2, .06).Cube(0, .2, 1.45, w - .2, h, 2.1, "#D8D3C9", .25, .16).Cube(0, .2 + h * .62, 1.45, w - .14, .2, 2.16, C.Orange, .35, .04).Cube(0, .2, 1.45, w - .15, .3, 2.15, "#AFA698", .25, .05).Cube(0, .17 + h, 1.45, w - .5, .1, 1.8, "#B7AC9C", .25, .04);
    k.Cube(0, .25, .4, 1.25, 1, .34, C.Dark, .4, .1).Cube(0, .4, .24, .92, .62, .05, "#FF8A2A", 2.5, .03).Cube(0, 1.02, .22, .95, .1, .1, C.Ink, .3, .02);
    void chimney(double x, double z, double H, double r) => k.Cyl(x, .2 + h, z, r, H, C.Hull, .3, 16, r * .82).Cyl(x, .2 + h + H * .6, z, r * .92, .16, C.Orange, .4, 16).Cyl(x, .16 + h + H, z, r * .98, .16, C.Dark, .3, 16);
    foreach (var q in Chimneys[L - 1]) chimney(q[0], q[1], q[2], q[3]);
    if (L >= 2) k.Pipe(new[] { V(w / 2, .5, 1), V(w / 2 + .3, .5, 1), V(w / 2 + .3, .5, 2.1), V(w / 2, .5, 2.1) }, .09, C.Steel, .6);
    if (L >= 3) foreach (int s in Sides) k.Cube(s * (w / 2 + .02), .7, 1.4, .06, .24, 1.1, "#FF8A2A", 2, .01);
    if (L >= 4) { k.Cyl(-w / 2 - .35, 0, 1.9, .34, 1.7, C.Steel, .5, 16).Ball(-w / 2 - .35, 1.7, 1.9, .34, C.Steel, .5, 14, 0, .6).Ring(-w / 2 - .35, 1, 1.9, .35, .05, C.Orange, .4, 18, 6); }
    if (L >= 5) k.Ring(0, .5 + h + 1.5, 1.7, .9, .08, C.Orange, .5, 28, 6).Ring(0, .5 + h + 1.5, 1.7, .9, .03, "#FFB067", 2, 28, 4);
    return k;
  },

  // ------------------------------------------------------------------ quai : tour de contrôle (10 niveaux), grue, barge
    ["tower"] = L => {
    var k = K(); var F = (L + 1) / 2; var h = .9 + F * .62;
    k.Cube(0, 0, 0, 2, .3, 2, C.Dark, .2, .06).Cube(0, .3, 0, 1.5, h, 1.5, C.Hull, .3, .12).Cube(0, .3, 0, 1.57, .2, 1.57, "#B3A999", .25, .04);
    foreach (var x in new[] { -.7, .7 }) foreach (var z in new[] { -.7, .7 }) k.Cube(x, .3, z, .2, h, .2, C.Hull2, .3, .03);                         // montants d'angle
    // entrée, côté quai : marches, porte vitrée, auvent
    k.Cube(0, 0, -1.12, .8, .15, .34, C.Hull2, .3, .03).Cube(0, .3, -.77, .66, .74, .08, C.Teal, .4, .03).Cube(0, .34, -.81, .46, .62, .04, "#234A57", .95, .01).Cube(0, .34, -.835, .03, .62, .02, C.Hull, .4, 0).Cube(0, 1.06, -.93, .86, .07, .36, C.Orange, .4, .02);
    for (int i = 0; i < F; i++) k.Cube(0, .62 + i * .62, 0, 1.53, .24, 1.1, "#FFD79A", 1.5, .02).Cube(0, .62 + i * .62, 0, 1.1, .24, 1.53, "#FFD79A", 1.5, .02);
    k.Cube(0, .24 + h, 0, 1.76, .1, 1.76, "#C9591C", .35, .03).Cube(0, .3 + h, 0, 1.9, .14, 1.9, C.Orange, .4, .05).Lathe(0, .44 + h, 0, new[] { V(.78, 0), V(.92, .5), V(.86, .56), V(0, .62) }, "#5FC9DC", .95, 8).Cyl(0, 1.04 + h, 0, .78, .1, C.Orange, .4, 8).Cyl(0, 1.12 + h, 0, .56, .08, C.Hull, .4, 8);
    for (int i = 0; i < 8; i++) k.In(0, .44 + h, 0, i * P / 4).Rod(V(.79, 0, 0), V(.93, .5, 0), .03, C.Hull, .4, 6).Out();
    var y = 1.16 + h; k.Rod(V(.3, y, .2), V(.3, y + .6 + L * .08, .2), .03, C.Steel); beacon(k, .3, y + .56 + L * .08, .2, "#FF6A4D");
    if (L >= 2) k.Cube(-1.05, .3, .4, .5, .7, 1, C.Steel, .4, .05).Cube(-1.05, 1, .4, .54, .08, 1.04, C.Orange, .4, .02);
    if (L >= 4) k.Cube(.2, .3, 1.1, 1.3, .9, .6, C.Hull2, .3, .06).Cube(.2, 1.2, 1.1, 1.36, .08, .66, C.Orange, .4, .02);
    if (L >= 6) k.In(-.3, y, -.1, .6, .8, -.6).Lathe(0, .3, 0, new[] { V(0, 0), V(.42, .1), V(.7, .34), V(.64, .36), V(.38, .16), V(0, .07) }, C.Hull, .4, 20).Cyl(0, 0, 0, .06, .34, C.Steel, .5, 8).Out();
    if (L >= 8) foreach (int s in Sides) k.Cyl(s * .82, .3, -.82, .16, h + .3, C.Hull2, .4, 12).Cyl(s * .82, .5 + h, -.82, .2, .2, C.Orange, .4, 12);
    if (L >= 10) k.Ring(0, .9 + h, 0, 1.12, .07, C.Hull, .5, 30, 6).Ring(0, .9 + h, 0, 1.12, .03, "#FFD79A", 2, 30, 4);
    return k;
  },
    ["crane"] = L => K().Cube(0, 0, 0, .9, .3, .9, C.Dark, .3, .06).Cyl(0, .3, 0, .3, .3, C.Orange, .4, 16).Cube(0, .55, 0, .36, 1.04 + L * .12, .36, C.Hull, .35, .06).Cube(0, 1 + L * .12, 0, .5, .5, .5, C.Orange, .4, .08),
    ["boom"] = _ => { var k = K(); k.Cube(0, -.1, 1.05, .22, .22, 2.5, C.Hull, .35, .04).Cube(0, -.12, -.45, .5, .36, .6, C.Dark, .4, .06); for (int i = 0; i < 4; i++) k.Cube(0, .1, .3 + i * .55, .24, .05, .2, C.Orange, .4, .01); k.Rod(V(0, .1, 0), V(0, .55, .3), .04, C.Steel).Rod(V(0, .55, .3), V(0, .1, 2.1), .025, C.Steel); return k; },
    ["cable"] = _ => K().Cyl(0, 0, 0, .025, 1, C.Ink, .3, 6),
    ["barge"] = S => {
    var k = K(); var w = 1.5 + S * .2; var d = 1 + S * .1;
    k.Slab(new[] { V(-w, -d), V(w * .8, -d), V(w * 1.15, -d * .45), V(w * 1.15, d * .45), V(w * .8, d), V(-w, d) }, -.7, .55, C.Hull, .3); k.Slab(new[] { V(-w * .9, -d * .8), V(w * .8, -d * .8), V(w, 0), V(w * .8, d * .8), V(-w * .9, d * .8) }, -1.05, .36, C.Dark, .3);
    foreach (int s in Sides) k.Cube(-.1, -.2, s * (d - .08), w * 1.75, .34, .14, C.Orange, .4, .03); k.Cube(-w + .08, -.2, 0, .14, .34, d * 1.9, C.Orange, .4, .03).Cube(w * .78, -.2, 0, .14, .34, d * 1.9, C.Orange, .4, .03);
    k.Cube(w * .97, -.18, 0, .5, .62, .9, C.Hull, .35, .1).Cube(w * .97 + .2, .08, 0, .2, .26, .7, "#5FC9DC", .95, .04).Cube(-.1, -.17, 0, w * 1.6, .03, d * 1.75, "#3B4557", .2, 0);
    foreach (int s in Sides) k.In(-w - .1, -.45, s * d * .55, 0, 1, 0, P / 2).Cyl(0, 0, 0, .24, .5, C.Steel, .5, 14).Cyl(0, .48, 0, .2, .04, "#7FE3FF", 2.4, 14).Out();
    return k;
  },

  // ------------------------------------------------------------------ envol
    ["pad"] = L => { var k = K(); k.Cyl(0, 0, 0, 1.55, .14, C.Dark, .3, 32).Cyl(0, .12, 0, 1.4, .06, "#5B6678", .3, 32).Ring(0, .18, 0, 1.2, .045, C.Orange, .4, 36, 6).Ring(0, .18, 0, .75, .04, C.White, .4, 30, 6); for (int i = 0; i < 4; i++) k.In(0, 0, 0, i * P / 2 + .78).Cube(.75, .12, 0, .5, .22, .16, C.Steel, .5, .04).Out(); if (L >= 3) for (int i = 0; i < 8; i++) k.In(0, 0, 0, i * P / 4).Cube(1.42, .15, 0, .1, .08, .2, "#FFB067", 2, .01).Out(); return k; },
    ["gantry"] = L => {
    var k = K(); var h = 2.1 + L * .5; k.Cube(0, 0, 0, 1, .24, 1, C.Dark, .3, .06);
    foreach (double x in new[] { -.3, .3 }) foreach (double z in new[] { -.3, .3 }) k.Cube(x, .2, z, .1, h, .1, C.Orange, .4, .02); for (int i = 0; i * .55 < h - .2; i++) k.Cube(0, .5 + i * .55, 0, .73, .06, .73, i % 2 != 0 ? C.Hull : C.Orange, .4, .01);
    k.Cube(0, h + .2, 0, .95, .14, .95, C.Hull, .4, .04); beacon(k, 0, h + .34, 0, "#FF6A4D");
    k.Cube(-.8, h * .62, 0, 1, .12, .3, C.Hull, .4, .03).Cube(-1.24, h * .62 - .06, 0, .16, .26, .42, C.Dark, .4, .04);
    if (L >= 2) k.Cube(.7, .2, 0, .6, 1.2, .8, C.Hull, .3, .08).Cube(.7, .8, -.41, .4, .24, .03, "#FFD79A", 1.6, 0);
    if (L >= 4) k.Cube(-.8, h * .32, 0, 1, .12, .3, C.Hull, .4, .03).Cyl(.6, 1.4, .1, .32, 1, C.Hull2, .4, 14).Ball(.6, 2.4, .1, .32, C.Hull2, .4, 12, 0, .6);
    if (L >= 5) k.In(0, h + .75, 0, .5, .8, -.6).Lathe(0, 0, 0, new[] { V(0, 0), V(.45, .12), V(.75, .38), V(.7, .4), V(.4, .18), V(0, .07) }, C.Hull, .4, 20).Out();
    return k;
  },
    ["capsule"] = L => {
    var k = K(); var r = .62 + L * .04; var h = 1.35 + L * .14; for (int i = 0; i < 4; i++) k.In(0, 0, 0, i * P / 2 + P / 4).Cube(r + .12, .06, 0, .32, .7, .09, C.Orange, .4, .03).Out();
    k.Lathe(0, .1, 0, new[] { V(r * .5, 0, C.Ink), V(r * .72, .16, C.Ink), V(r * .8, .2), V(r, .45), V(r, .45 + h * .5), V(r * .98, .45 + h * .5, C.Orange), V(r * .96, .6 + h * .5), V(r * .8, h + .3, C.Orange), V(r * .36, h + .78, C.Orange), V(0, h + .92, C.Orange) }, C.Hull, .45, 26, true);
    k.Ring(0, .5 + h * .42, 0, r + .005, .035, C.Dark, .4, 26, 6).Cyl(0, h + .98, 0, .035, .35, C.Steel, .5, 6); if (L >= 3) foreach (int s in Sides) k.In(s * (r + .2), .1, 0).Lathe(0, 0, 0, new[] { V(.1, 0), V(.17, .1), V(.17, h * .7), V(0, h * .7 + .3) }, C.Hull2, .4, 14).Out();
    return k;
  },
    ["window"] = _ => { var k = K(); k.Ring(0, 0, 0, .2, .045, C.Dark, .5, 18, 6).Cyl(0, -.03, 0, .18, .05, "#8FE9FF", 1.6, 16); return k; },
    ["gauge"] = _ => K().Ring(0, 0, 0, 1, .05, "#7CF2B8", 2, 30, 6),

  // ------------------------------------------------------------------ épave : cinq tronçons qui partent au tri
    ["wreck"] = i => {
    var k = K(); var c = new[] { "#B9A58C", "#C9BFAE", "#8D97A6", "#C9BFAE", "#B9A58C" }[i]; var x = (i - 2) * 1.7;
    k.In(x, 0, 0, 0, 1, 0, P / 2).Lathe(0, -.84, 0, new[] { V(1.02, 0), V(1.1, .1), V(1.1, 1.55), V(1.02, 1.66) }, c, .3, 18).Lathe(0, -.84, 0, new[] { V(.9, .02), V(.9, 1.64) }, "#3A3F4C", .2, 18).Ring(0, 0, 0, 1.12, .06, i % 2 != 0 ? C.Orange : C.Steel, .4, 22, 6).Out();
    if (i == 1 || i == 3) k.In(x, .1, 1.1, 0, 1, .1).Cube(0, 0, .3, .2, .1, .6, C.Steel).In(0, .04, 1.5).Cells(1.3, 1.9, 3, 4, "#2D3F8C").Out().Out().In(x, .1, -1.1, 0, 1, -.35).Cube(0, 0, -.3, .2, .1, .6, C.Steel).In(0, .04, -1.2).Cells(1.3, 1.3, 3, 3, "#2D3F8C").Out().Out();
    if (i == 0) k.In(x - .84, 0, 0, 0, 1, 0, P / 2).Lathe(0, 0, 0, new[] { V(.4, 0), V(.75, .7), V(.68, .7), V(.34, 0) }, "#4A4F5C", .4, 18).Out(); if (i == 4) k.In(x + .84, 0, 0, 0, 1, 0, -P / 2).Lathe(0, 0, 0, new[] { V(1.02, 0), V(.7, .7), V(0, .95) }, c, .3, 18, true).Out().Cube(x + 1.2, .55, 0, .5, .2, .6, "#5FC9DC", .9, .05);
    if (i == 2) k.Cyl(x, 1, .2, .1, .7, C.Steel, .5, 8).In(x, 1.75, .2, 1, 1, -.7).Lathe(0, 0, 0, new[] { V(0, 0), V(.5, .12), V(.8, .4), V(.74, .42), V(0, .1) }, C.Hull2, .4, 18).Out();
    return k;
  },
    ["tug"] = _ => K().Cube(0, -.3, 0, .9, .6, .7, C.Orange, .4, .14).Cube(.35, 0, 0, .4, .36, .5, "#5FC9DC", .95, .08).Cyl(-.55, -.2, .2, .13, .3, C.Steel, .5, 10).Cyl(-.55, -.2, -.2, .13, .3, C.Steel, .5, 10),

  // ------------------------------------------------------------------ équipe et décor
    ["body"] = _ => K().Cube(0, .42, 0, .34, .4, .24, C.White, .3, .09).Cube(0, .46, .17, .28, .32, .14, C.Orange, .35, .04).Ball(0, .98, 0, .2, C.White, .5, 14).In(0, .98, -.07, 0, V(.86, .68, .9)).Ball(0, 0, 0, .19, "#F0A93B", .98, 12).Out().Cube(0, .56, -.125, .16, .1, .02, C.Teal, 1.3, 0),
    ["leg"] = _ => K().Cube(0, -.4, 0, .13, .4, .15, C.White, .3, .04).Cube(0, -.42, -.03, .15, .1, .22, C.Dark, .3, .03),
    ["arm"] = _ => K().Cube(0, -.32, 0, .1, .34, .12, C.White, .3, .04).Cube(0, -.36, 0, .11, .1, .13, C.Orange, .3, .03),
    ["lamp"] = _ => K().Cyl(0, 0, 0, .16, .12, C.Dark, .3, 12).Cyl(0, .1, 0, .05, 1.9, C.Hull, .3, 10).Cube(0, 1.96, 0, .5, .08, .2, C.Hull, .3, .03).Cube(0, 1.93, 0, .42, .04, .14, "#FFE0A3", 2.4, 0),
    ["crate"] = _ => K().Cube(0, 0, 0, .8, .7, .8, "#7F8FA6", .3, .06).Cube(0, .26, 0, .82, .14, .82, C.Orange, .35, .02).Cube(0, .68, 0, .6, .06, .6, C.Hull2, .3, .02),
    ["garden"] = _ => { var k = K(); k.Cube(0, 0, 0, 1.5, .34, 2.6, C.Hull, .3, .08).Cube(0, .3, 0, 1.3, .06, 2.4, "#5B4030", .05, 0); foreach (var (x, z, s, c) in new[] { (-.3, -.8, 1, "#4FBF7B"), (.25, -.3, .8, "#6AD493"), (-.2, .35, 1.15, "#3DA968"), (.3, .9, .9, "#4FBF7B") }) k.Cyl(x, .3, z, .06, .5 * s, "#7A5334", .1, 8).Ball(x, .3 + .75 * s, z, .36 * s, c, .1, 12).Ball(x + .14 * s, .3 + 1.05 * s, z, .24 * s, c, .1, 10); for (int i = 0; i < 7; i++) k.Ball(-.5 + (i * .37) % 1, .42, -1 + i * .33, .07, new[] { "#FF8FBD", "#FFD257", "#FFFFFF" }[i % 3], .2, 6); return k; },
    ["gardenG"] = _ => K(.16).Lathe(0, .3, 0, new[] { V(1.02, 0), V(1.02, .5), V(.72, 1.25), V(0, 1.6) }, C.Glass, .95, 20),
    ["dome"] = _ => { var k = K(); k.Cyl(0, 0, 0, 1.9, .34, C.Dark, .25, 34).Cyl(0, .3, 0, 1.78, .5, C.Hull, .3, 34).Ring(0, .8, 0, 1.76, .07, C.Teal, .4, 40, 6); for (int i = 0; i < 10; i++) k.In(0, 0, 0, i * P / 5).Cube(1.76, .42, 0, .06, .24, .5, "#FFD79A", 1.6, .02).Out(); for (int i = 0; i < 3; i++) k.In(0, .8, 0, i * P / 3 + .2, V(1, 1, .82), -P / 2).Ring(0, 0, 0, 1.73, .045, C.Hull, .4, 28, 6, .5).Out(); k.Cyl(0, .78, 0, 1.6, .06, "#7FB46A", .1, 30).Cyl(0, .84, 0, .5, .26, C.Hull, .3, 18); for (int i = 0; i < 5; i++) k.In(0, 0, 0, i * 1.257).Cube(1.05, .84, 0, .34, .24, .5, i % 2 != 0 ? C.Orange : C.Teal, .3, .06).Out(); k.Cyl(0, 1.1, 0, .06, .34, "#7A5334", .1, 8).Ball(0, 1.62, 0, .34, "#4FBF7B", .1, 12); return k; },
    ["domeG"] = _ => { var k = K(.26); k.Ball(0, .8, 0, 1.72, "#8FDCF0", .98, 30, 0, .82); return k; },
    ["wing"] = _ => { var k = K(); k.Cyl(0, -.5, 0, .22, .6, C.Steel, .5, 12); for (int i = 0; i < 3; i++) k.In(-1.6 - i * 2.35, 0, 0).Cells(2.2, 3.2, 4, 6, "#2F55D6").Out().Cube(-1.6 - i * 2.35 + 1.17, -.06, 0, .12, .14, 3.3, C.Hull, .3, .02); k.Cube(-3.6, -.1, 0, 7.3, .1, .2, C.Steel, .5, .02); return k; },
    ["tank"] = _ => { var k = K(); k.Cyl(0, 0, 0, .62, .2, C.Dark, .3, 20).Cyl(0, .2, 0, .52, 1.3, C.Hull, .4, 20).Ball(0, 1.5, 0, .52, C.Hull, .4, 18, 0, .7).Ring(0, .6, 0, .53, .05, C.Teal, .4, 22, 6).Ring(0, 1.1, 0, .53, .05, C.Teal, .4, 22, 6); return k; },
    ["forklift"] = _ => K().Cube(0, .16, 0, .7, .4, 1.1, C.Orange, .4, .08).Cube(0, .5, .2, .6, .1, .5, C.Dark, .3, .03).Cube(-.25, .5, -.1, .06, .7, .06, C.Dark).Cube(.25, .5, -.1, .06, .7, .06, C.Dark).Cube(-.25, .5, .5, .06, .7, .06, C.Dark).Cube(.25, .5, .5, .06, .7, .06, C.Dark).Cube(0, 1.18, .2, .66, .07, .76, C.Hull, .3, .02).Cube(0, .1, -.62, .5, 1, .08, C.Steel, .5, .01).Cube(-.16, .1, -.95, .08, .05, .7, C.Steel, .5, 0).Cube(.16, .1, -.95, .08, .05, .7, C.Steel, .5, 0).Cyl(-.36, 0, -.3, .02, .02, C.Dark).Cube(-.36, .02, -.32, .12, .3, .3, C.Ink, .2, .06).Cube(.36, .02, -.32, .12, .3, .3, C.Ink, .2, .06).Cube(-.36, .02, .32, .12, .3, .3, C.Ink, .2, .06).Cube(.36, .02, .32, .12, .3, .3, C.Ink, .2, .06),
  // variantes de bord de piste : mêmes emprises, silhouettes différentes
    ["pins"] = _ => { var k = K(); k.Cube(0, 0, 0, 1.5, .34, 2.6, C.Hull2, .3, .08).Cube(0, .3, 0, 1.3, .06, 2.4, "#5B4030", .05, 0); foreach (var (x, z, h, c, d) in new[] { (-.25, -.85, 1.5, "#2F8F5B", "#46A870"), (.28, -.1, 1.15, "#3C9E62", "#58BB7F"), (-.2, .75, 1.75, "#27804F", "#3F9F69") }) k.Cyl(x, .3, z, .07, .3, "#7A5334", .1, 8).Lathe(x, .5, z, new[] { V(0, 0), V(.4, .04), V(.16, h * .55) }, c, .1, 10).Lathe(x, .5 + h * .36, z, new[] { V(0, 0), V(.31, .04), V(0, h * .64) }, d, .1, 10); for (int i = 0; i < 5; i++) k.Ball(.42 - (i % 2) * .1, .4, -1 + i * .5, .1, i % 2 != 0 ? "#6AD493" : "#9BE2A4", .1, 7); return k; },
    ["potager"] = _ => { var k = K(); k.Cube(0, 0, 0, 1.5, .3, 2.6, "#B98A5E", .2, .05).Cube(0, .27, 0, 1.34, .06, 2.44, "#4E3729", .05, 0); for (int r = 0; r < 3; r++) for (int i = 0; i < 6; i++) { double x = -.42 + r * .42, z = -1 + i * .4; if (r == 1) k.Ball(x, .42, z, .15, "#8CD67A", .1, 8, -1, .8).Ball(x, .5, z, .08, "#C5EE9A", .1, 6); else k.Lathe(x, .32, z, new[] { V(.03, 0), V(.13, .24), V(0, .34) }, r != 0 ? "#3DA968" : "#57BD70", .1, 7).Ball(x + .07, .44, z - .05, .06, r != 0 ? "#FF6B4A" : "#FFD257", .4, 6); } return k; },
    ["silo"] = _ => { var k = K(); k.Cyl(0, 0, 0, .62, .2, C.Dark, .3, 20).Cyl(0, .2, 0, .44, 2.1, "#DCE6EE", .4, 20).Lathe(0, 2.3, 0, new[] { V(.44, 0), V(.2, .34), V(0, .36) }, "#3E7FD1", .5, 20).Cyl(0, .5, 0, .46, .3, "#3E7FD1", .4, 20).Cyl(0, 1.5, 0, .455, .12, "#3E7FD1", .4, 20); for (int i = 0; i < 7; i++) k.Cube(0, .35 + i * .28, -.5, .26, .04, .05, C.Steel, .5, 0); foreach (int s in Sides) k.Cube(s * .14, .25, -.5, .03, 1.9, .05, C.Steel, .5, 0); return k.Pipe(new[] { V(.4, .45, .2), V(.62, .45, .2), V(.62, .1, .2) }, .07, C.Orange, .4); },
    ["pile"] = _ => K().Cube(0, 0, 0, .8, .62, .8, "#C79A62", .15, .03).Cube(0, .2, 0, .82, .08, .82, "#8F6A3E", .15, .01).In(.03, .62, .02, .35).Cube(0, 0, 0, .62, .5, .62, "#7F8FA6", .3, .05).Cube(0, .18, 0, .64, .1, .64, C.Teal, .35, .02).Out().In(-.02, 1.12, 0, -.2).Cube(0, 0, 0, .4, .3, .4, "#E9E2D4", .3, .04).Cube(0, .1, 0, .42, .06, .42, C.Orange, .35, .01).Out(),
  // emplacement réservé à une ligne : tracé au sol à sa couleur, plots et panneau
    ["lot"] = i => {
    var k = K(); var c = LINE[i]; var z = i == 6 ? 4.4 : 1.6; k.Cube(.4, 0, 0, 3.9, .03, z * 2 - .1, "#59647A", .15, 0);
    foreach (var x in new[] { -1.6, 2.4 }) foreach (int s in Sides) { int q = x < 0 ? 1 : -1; k.Cube(x + q * .35, .03, s * z, .8, .03, .1, c, .3, 0).Cube(x, .03, s * (z - .35), .1, .03, .8, c, .3, 0).Cyl(x + q * .3, .03, s * (z - .3), .17, .05, C.Dark, .2, 10).Lathe(x + q * .3, .08, s * (z - .3), new[] { V(.13, 0), V(.08, .18), V(.08, .18, C.White), V(.05, .3, C.White), V(.05, .3), V(0, .42) }, C.Orange, .2, 10); }
    k.Cyl(.4, .03, -z + .5, .05, .9, C.Steel, .5, 8).In(.4, .82, -z + .44, 0, 1, .5).Cube(0, 0, 0, 1.1, .62, .07, C.Hull, .3, .03).Cube(0, .07, -.045, .94, .48, .03, c, .5, .01).Cube(0, .14, -.07, .1, .34, .02, C.White, .4, 0).Cube(0, .26, -.07, .34, .1, .02, C.White, .4, 0).Out();
    return k.In(1.3, .03, .5, .3).Cube(0, 0, 0, .9, .1, .7, "#8F6A3E", .1, .02).Cube(-.1, .1, 0, .5, .36, .5, "#7F8FA6", .3, .04).Cube(-.1, .2, 0, .52, .1, .52, c, .3, .02).Out();
  },

  // ------------------------------------------------------------------ autour de la station
    ["rock"] = v => {
    var k = K(); string a = new[] { "#8D8478", "#7C7A85", "#94806C" }[v], b = new[] { "#6E675F", "#605F6B", "#756352" }[v], d = new[] { "#A79D8F", "#9896A2", "#AE9A84" }[v];
    k.In(0, 0, 0, v * 1.3, V(1.15, .8, .95), .2).Ball(0, 0, 0, 1, a, .05, 9).Out().In(.62, .2, -.3, v, V(1, .8, 1.1)).Ball(0, 0, 0, .6, d, .05, 8).Out().In(-.6, -.12, .36, 1 + v, V(1.1, .85, 1)).Ball(0, 0, 0, .66, b, .05, 8).Out().Ball(.1, -.4, .5, .55, b, .05, 8).Ball(-.25, .45, -.35, .42, d, .05, 7);
    foreach (var (x, y, z, r) in new[] { (.1, .74, .1, .2), (-.62, .42, -.05, .13), (.7, .62, -.45, .14) }) k.In(x, y, z, 0, 1, 0, x * -.6).Cyl(0, 0, 0, r, .05, b, .05, 9).Out();
    if (v == 2) foreach (var (x, z, h, r) in new[] { (.1, -.75, .9, .5), (-.2, -.7, .6, -.3), (.38, -.62, .55, .9) }) k.In(x, .25, z, r, 1, -.55).Lathe(0, 0, 0, new[] { V(.1, 0), V(.14, h * .7), V(0, h) }, "#67E0D2", 1.25, 6).Out();
    return k;
  },
    ["relic"] = _ => {
    var k = K(); k.In(0, 0, 0, 0, 1, 0, P / 2).Lathe(0, -2, 0, new[] { V(0, 0), V(.9, 0), V(1, .2), V(1, 2.9), V(.8, 3.2), V(.8, 4), V(.66, 4), V(.66, 3.4), V(0, 3.3) }, "#B8AFA0", .3, 18).Cyl(0, -1.2, 0, 1.04, .3, "#8B6F52", .3, 18).Cyl(0, .2, 0, 1.03, .16, "#7D8794", .3, 18).Out();
    k.Cube(-.4, 1, 0, .5, .3, .5, C.Steel, .4, .04).Cyl(-.4, 1.25, 0, .07, .7, C.Steel, .5, 8).In(-.4, 2, 0, .8, 1, -.8).Lathe(0, 0, 0, new[] { V(0, 0), V(.6, .14), V(1, .5), V(.94, .52), V(.5, .22), V(0, .08) }, C.Hull2, .3, 20).Out();
    k.In(-.3, 0, 1.1, .1, 1, .12).Cube(0, 0, .3, .16, .1, .7, C.Steel).In(0, .04, 2.1).Cells(1.5, 2.8, 3, 5, "#33488F").Out().Out(); return k.In(-.3, 0, -1.1, -.25, 1, -.5).Cube(0, 0, -.3, .16, .1, .7, C.Steel).In(0, .04, -1.5).Cells(1.5, 1.6, 3, 3, "#33488F").Out().Out();
  },
    ["anneau"] = _ => {
    var k = K(); k.Ring(0, 0, 0, 7, .5, "#A9A79F", .3, 44, 9, .68).Ring(0, .1, 0, 7, .42, "#8C6A4E", .3, 44, 8, .2).Ball(0, 0, 0, 1.3, "#BDB8AC", .3, 18).Cyl(0, 1, 0, .6, 1.1, "#7D8794", .4, 14).Cyl(0, 2.1, 0, .1, 1.5, C.Steel, .5, 8);
    for (int i = 0; i < 4; i++) { double a = .25 + i * 1.25, x = Cos(a), z = Sin(a); k.Rod(V(x * 1.1, 0, z * 1.1), V(x * 6.8, 0, z * 6.8), .16, "#7D8794", .4); k.In(x * 7, -.7, z * 7, -a).Cube(0, 0, 0, 1.5, 1.4, 1.9, i % 2 != 0 ? "#C9C2B4" : "#9AA3AF", .3, .2).Cube(0, 1.2, 0, .9, .4, 1.2, "#8C6A4E", .3, .06).Cube(.76, .5, 0, .04, .3, 1.2, "#FFC98A", 1.3, 0).Out(); }
    return k;
  },
    ["bouee"] = _ => K().Lathe(0, -.5, 0, new[] { V(0, 0), V(.3, .2), V(.42, .5), V(.3, .72), V(0, .76) }, C.Orange, .4, 14).Ring(0, 0, 0, .42, .07, C.Hull, .4, 18, 6).Cyl(0, .22, 0, .06, .5, C.Steel, .5, 8).Ball(0, .8, 0, .14, "#8CF7EA", 2.2, 10),
  };

  // ------------------------------------------------------------------ enseigne : le nom de la station en diodes, 5 × 7 points par lettre
  static readonly Dictionary<char, string> glyphs = new Dictionary<char, string> {
    ['A'] = "EHHVHHH", ['B'] = "UHHUHHU", ['C'] = "EHGGGHE", ['D'] = "UHHHHHU", ['E'] = "VGGUGGV", ['F'] = "VGGUGGG", ['G'] = "EHGNHHF", ['H'] = "HHHVHHH", ['I'] = "E44444E",
    ['J'] = "72222IC", ['K'] = "HIKOKIH", ['L'] = "GGGGGGV", ['M'] = "HRLLHHH", ['N'] = "HHPLJHH", ['O'] = "EHHHHHE", ['P'] = "UHHUGGG", ['Q'] = "EHHHLID", ['R'] = "UHHUKIH",
    ['S'] = "FGGE11U", ['T'] = "V444444", ['U'] = "HHHHHHE", ['V'] = "HHHHHA4", ['W'] = "HHHLLLA", ['X'] = "HHA4AHH", ['Y'] = "HHHA444", ['Z'] = "V1248GV", ['0'] = "EHJLPHE",
    ['1'] = "4C4444E", ['2'] = "EH1248V", ['3'] = "V2421HE", ['4'] = "26AIV22", ['5'] = "VGU11HE", ['6'] = "68GUHHE", ['7'] = "V124888", ['8'] = "EHHEHHE", ['9'] = "EHHF12C",
    ['-'] = "000V000", ['.'] = "00000CC", [','] = "0000C48", ['!'] = "4444404", ['?'] = "EH12404", ['\''] = "C480000", [':'] = "0CC0CC0", ['&'] = "CIK8LID", ['+'] = "044V440",
    ['/'] = "0124800", ['#'] = "AAVAVAA", ['*'] = "04LELA0", ['('] = "2488842", [')'] = "8422248", ['='] = "00V0V00", ['%'] = "OP248J3", ['_'] = "000000V",
  };
  static readonly Dictionary<char, string> marks = new Dictionary<char, string> { ['\u0300'] = "84", ['\u0301'] = "24", ['\u0302'] = "4A", ['\u0303'] = "DI", ['\u0308'] = "0A", ['\u030a'] = "4A", ['\u030c'] = "A4" };
  sealed class Letter { public string Rows, Top; public bool Low; }
  static int Bits(char c) => c <= '9' ? c - '0' : c - 'A' + 10;
  // lettres prêtes à poser : sept rangées, plus deux au-dessus pour un accent et une dessous pour une cédille
  // lettres accentuées écrites en toutes lettres : la décomposition Unicode n'est pas présente sur toutes les plateformes
  const string ACCENTED = "ÀÁÂÃÄÅÇÈÉÊËÌÍÎÏÑÒÓÔÕÖÙÚÛÜÝĆĈČĎĚĜĢĤĨĴĶĹĻĽŃŅŇŔŖŘŚŜŞŠŢŤŨŮŴŶŸŹŽ",
               PLAIN    = "AAAAAACEEEEIIIINOOOOOUUUUYCCCDEGGHIJKLLLNNNRRRSSSSTTUUWYYZZ",
               ACCENT   = "01234570124012430123401241126662723271761761761276763522416", MARKS = "\u0300\u0301\u0302\u0303\u0308\u030a\u030c\u0327";
  static List<Letter> Letters(string name)
  {
    var o = new List<Letter>(); string t = name.Replace('’', '\'').Replace('‘', '\'').Replace("œ", "OE").Replace("Œ", "OE").Replace("æ", "AE").Replace("Æ", "AE").Replace("ß", "SS").ToUpperInvariant();
    for (int i = 0; i < ACCENTED.Length; i++) t = t.Replace(ACCENTED[i].ToString(), PLAIN[i].ToString() + MARKS[ACCENT[i] - '0']);
    try { t = t.Normalize(System.Text.NormalizationForm.FormD); } catch (ArgumentException) { /* caractère coupé : les lettres lisibles restent */ }
    foreach (char c in t)
    {
      var last = o.Count > 0 ? o[o.Count - 1] : null;
      if (marks.TryGetValue(c, out string top)) { if (last != null && last.Rows != null) last.Top = top; }
      else if (c == '\u0327') { if (last != null && last.Rows != null) last.Low = true; }
      else if (c == ' ') o.Add(new Letter()); else if (glyphs.TryGetValue(c, out string rows)) o.Add(new Letter { Rows = rows });
    }
    while (o.Count > 0 && o[0].Rows == null) o.RemoveAt(0); while (o.Count > 0 && o[o.Count - 1].Rows == null) o.RemoveAt(o.Count - 1); return o;
  }
  public static Kit Sign(string name)
  {
    var L = Letters(name); if (L.Count == 0) L = Letters(Site.Main.Name);
    var k = K(); int up = L.Exists(l => l.Top != null) ? 2 : 0, down = L.Exists(l => l.Low) ? 1 : 0, cols = -1; foreach (var l in L) cols += l.Rows != null ? 6 : 4;
    double p = Min(.16, Min(8.0 / cols, 1.26 / (7 + up + down))), w = Max(4.4, cols * p + .7), h = 1.56;
    foreach (int s in Sides) k.Cube(s * (w / 2 - .5), 0, .62, .34, .9, .4, C.Dark, .3, .05).Cube(s * (w / 2 - .5), 0, .1, .5, .16, 1.5, C.Hull2, .3, .04);
    k.In(0, .2, -.4, 0, 1, .72).Cube(0, 0, .1, w, h, .2, C.Hull, .35, .07).Cube(0, .1, -.01, w - .2, h - .2, .06, C.Ink, .5, .02).Cube(0, h - .03, .1, w + .1, .1, .3, C.Orange, .4, .03).Cube(0, -.04, .1, w + .1, .08, .28, C.Teal, .4, .03);
    void row(double at, double y1, int v) { for (int a = 0; a < 5; a++) if ((v & 16 >> a) != 0) { int b = a; while (b < 4 && (v & 16 >> b + 1) != 0) b++; k.Cube(at + (a + b + 1) * p / 2, y1 + p * .07, -.055, (b - a + 1) * p - p * .14, p * .86, .05, "#FFE2AE", 1.9, 0); a = b; } }
    double x = -cols * p / 2, y = h / 2 - (7 + up + down) * p / 2;
    foreach (var l in L) { if (l.Rows != null) { for (int r = 0; r < 7; r++) row(x, y + (down + 6 - r) * p, Bits(l.Rows[r])); if (l.Top != null) for (int r = 0; r < 2; r++) row(x, y + (down + 8 - r) * p, Bits(l.Top[r])); if (l.Low) row(x, y, 4); } x += (l.Rows != null ? 6 : 4) * p; }
    k.Out(); foreach (int s in Sides) beacon(k, s * (w / 2 - .1), 1.28, .78, "#8CF7EA"); return k;
  }
  }
}
