// Les bâtiments, les habitants, les véhicules et le mobilier. Origine d'un bien : le pied de sa porte, façade au sud.
// Traduction directe de js/view/models.js ; les enseignes, qui demandent une police, sont dessinées par Signes.cs.
using System;
using System.Collections.Generic;

namespace ClesEnMain
{
  public static class Modeles
  {
  const string CREME = "#f7efdf", BOIS = "#a9713f", PIERRE = "#d9cfbd", OR = "#f2bd3c", FER = "#39424e", ARDOISE = "#56657a", TUILE = "#c8553a";
  static double[] A(params double[] l) => l;
  static string[] L(params string[] l) => l;
  static (double, double)[] T(params double[][] l) => Array.ConvertAll(l, q => (q[0], q[1]));

  // ------------------------------------------------------------------ enseignes : place de chacune dans la planche de 1024 × 1024
  public static readonly Dictionary<string, double[]> REG = new Dictionary<string, double[]> {
    ["enseigne"] = A(0, 784, 1024, 168), ["vendre"] = A(0, 128, 512, 176), ["vendu"] = A(512, 128, 512, 176), ["notaire"] = A(0, 304, 512, 112), ["garage"] = A(512, 304, 512, 112), ["lilas"] = A(0, 416, 512, 112), ["horizon"] = A(512, 416, 512, 112),
    ["parking"] = A(0, 528, 160, 160), ["demenage"] = A(176, 528, 560, 112), ["tele"] = A(752, 528, 256, 112), ["car"] = A(176, 648, 700, 112)
  };
  static double[] uv(string k) { var r = REG[k]; return A((r[0] + 2) / 1024, (r[1] + 2) / 1024, (r[0] + r[2] - 2) / 1024, (r[1] + r[3] - 2) / 1024); }

  // ------------------------------------------------------------------ pièces communes
  static void fenetre(Forme f, double x, double y, double w, double h, string cadre = null, bool nue = false, bool volets = false, bool fleurs = false) {
    Rvb c = cadre ?? CREME; double r = 1 + Math.Floor(f.alea() * 250);
    f.b(x - w / 2 - .09, y - .09, 0, x + w / 2 + .09, y + h + .09, .07, c);
    f.face(A(x - w / 2, y, .08), A(x + w / 2, y, .08), A(x + w / 2, y + h, .08), A(x - w / 2, y + h, .08), A(0, 0, 1), "#ffffff", M.VITRE, r);
    if (!nue) { f.b(x - .035, y, .08, x + .035, y + h, .11, c); if (h > 1.1) f.b(x - w / 2, y + h * .58, .08, x + w / 2, y + h * .58 + .06, .11, c); }
    f.b(x - w / 2 - .14, y - .17, 0, x + w / 2 + .14, y - .08, .2, c);
    if (volets) foreach (var s in A(-1, 1)) f.b(x + s * (w / 2 + .3) - .19, y - .04, 0, x + s * (w / 2 + .3) + .19, y + h + .04, .08, "#ffffff", M.T2);
    if (fleurs) { f.b(x - w / 2, y - .22, .08, x + w / 2, y - .02, .36, BOIS); for (double i = 0; i < 4; i++) f.boule(x - w / 2 + (i + .5) * w / 4, y + .08, .23, .17, .15, .15, L("#e8425c", "#f6b52e", "#f27fb0", "#ffffff")[(int)((i + r) % 4)], 0, 0, 5, 3); }
  }
  static void porte(Forme f, double x, double w, double h, string cadre = null, int m = M.T2) {
    f.b(x - w / 2 - .14, 0, 0, x + w / 2 + .14, h + .16, .1, cadre ?? CREME); f.b(x - w / 2, .05, .08, x + w / 2, h, .14, "#ffffff", m);
    f.face(A(x - w / 2 + .15, h * .55, .15), A(x + w / 2 - .15, h * .55, .15), A(x + w / 2 - .15, h - .18, .15), A(x - w / 2 + .15, h - .18, .15), A(0, 0, 1), "#fff", M.VITRE, 40);
    f.boule(x + w / 2 - .15, h * .46, .2, .06, .06, .06, OR, 0, 0, 5, 3); f.b(x - w / 2 - .3, 0, 0, x + w / 2 + .3, .1, .62, PIERRE);
  }
  static void auvent(Forme f, double x0, double x1, double y, double d, int m) { double k = Math.Max(3, Js.Round((x1 - x0) / .45)), l = (x1 - x0) / k; for (double i = 0; i < k; i++) { double a = x0 + i * l; string c = i % 2 != 0 ? "#fff8ea" : "#ffffff"; int mm = i % 2 != 0 ? 0 : m; f.face(A(a, y, 0), A(a + l, y, 0), A(a + l, y - .38, d), A(a, y - .38, d), A(0, .93, .36), c, mm); f.face(A(a, y - .38, d), A(a + l, y - .38, d), A(a + l, y - .58, d), A(a, y - .58, d), A(0, 0, 1), c, mm); } }
  static void cheminee(Forme f, double x, double y, double z, double h) { f.b(x - .28, y, z - .28, x + .28, y + h, z + .28, "#b9674b"); f.b(x - .36, y + h, z - .36, x + .36, y + h + .14, z + .36, PIERRE); f.cyl(x, y + h + .14, z, .13, .11, .3, 6, "#8d4a35"); }
  static void lucarne(Forme f, double x, double y, double z) { f.b(x - .62, y, z - 1.5, x + .62, y + 1.05, z, "#ffffff", M.T0); f.a(x, y + .22, z, 0, () => fenetre(f, 0, 0, .7, .7, nue: true)); f.toit(x - .62, y + 1.05, z - 1.5, x + .62, .5, z, 'z', .14, "#ffffff", "#ffffff", M.T1, M.T0); }
  static void pot(Forme f, double x, double z, double e) { f.cyl(x, 0, z, .2 * e, .27 * e, .42 * e, 7, TUILE); f.boule(x, .72 * e, z, .34 * e, .36 * e, .34 * e, "#ffffff", M.FEUILLE, 20, 6, 4); }

  // ------------------------------------------------------------------ biens
  public static Forme maison(int k, int st) {
    var f = new Forme(); double l = 2.38, p = 7.8, h = k == 2 ? 5.2 : 5.7; f.graine = 31 * k + st + 3;
    f.b(-l, 0, -p, l, .35, 0, PIERRE); f.b(-l + .02, .35, -p, l - .02, h, -.02, "#ffffff", M.T0); f.b(-l + .01, .35, -p - .02, l - .01, .78, .02, "#d2d2d2", M.T0); foreach (var s in A(-1, 1)) f.b(s * (l - .13) - .125, .78, -.3, s * (l - .13) + .125, h - .2, .03, "#e6e6e6", M.T0);
    f.b(-l, 2.86, -.05, l, 3.02, .08, CREME); f.b(-l, h - .2, -p, l, h, .14, CREME);
    porte(f, .9, 1, 2.2); fenetre(f, -1.05, .95, 1.35, 1.35, fleurs: st > 1);
    foreach (var x in A(-1.15, 1.05)) fenetre(f, x, 3.6, .95, 1.4, volets: st > 2, fleurs: st > 1);
    if (k == 0) { f.toit(-l, h, -p, l, 2.3, 0, 'x', .3, "#ffffff", "#ffffff", M.T1, M.T0); cheminee(f, 1.6, h + 1, -p / 2 - 1, 2); if (st > 3) lucarne(f, -.9, h + .4, -.75); if (st > 4) lucarne(f, 1, h + .4, -.75); }
    else if (k == 1) { f.toit(-l, h, -p, l, 2.5, 0, 'z', .28, "#ffffff", "#ffffff", M.T1, M.T0); f.a(0, h + .45, 0, 0, () => fenetre(f, 0, 0, .8, .95, nue: st < 3)); cheminee(f, -1.7, h + .3, -4.6, 2); if (st > 3) { f.b(-1.9, 3.2, 0, 1.9, 3.32, .75, CREME); for (double i = 0; i < 13; i++) f.b(-1.86 + i * .3, 3.3, .66, -1.8 + i * .3, 3.95, .72, FER); f.b(-1.9, 3.95, .64, 1.9, 4.02, .75, FER); } }
    else { f.combles(-l - .12, h, -p, l + .12, h + 2.1, .12, .55, .75, "#ffffff", M.T1, "#8a94a3"); f.combles(-l + .43, h + 2.1, -p + .75, l - .43, h + 2.75, -.63, .9, 1.3, "#a7b0bd", 0); cheminee(f, 1.5, h + 1.6, -5, 1.3); lucarne(f, -1.05, h + .3, .02); lucarne(f, 1.05, h + .3, .02); }
    if (st > 2) f.a(-1.05, 2.72, .02, 0, () => auvent(f, -.95, .95, .1, .45, M.T2));
    if (st > 1) { pot(f, 1.95, .45, 1); if (st > 3) pot(f, -.1, .45, 1); }
    if (st > 4) { f.b(1.62, 2.1, .1, 1.72, 2.2, .5, FER); f.b(1.56, 1.72, .36, 1.78, 2.08, .58, "#ffd98a", M.LAMPE); f.boule(0, h + (k == 2 ? 2.6 : 2.75), k == 1 ? .1 : -p / 2, .16, .3, .16, OR, 0, 0, 6, 4); }
    return f;
  }
  public static Forme pavillon(int k, int st) {
    var f = new Forme(); double p = 5.6; f.graine = 71 + k * 5 + st;
    f.b(-2.9, 0, -p, 2.9, .3, -.02, PIERRE); f.b(-2.8, .3, -p, 2.8, 3.1, -.04, "#ffffff", M.T0); f.b(-2.82, .3, -p - .02, 2.82, .7, 0, "#d2d2d2", M.T0);
    f.toit(-2.8, 3.1, -p, 2.8, 1.9, 0, 'x', .4, "#ffffff", "#ffffff", M.T1, M.T0);
    f.b(-2.85, 3.02, -1.2, -.1, 3.1, .5, CREME);
    f.b(-2.7, .3, -1, -.15, 3.2, .55, "#ffffff", M.T0); f.toit(-2.7, 3.2, -2.2, -.15, 1.25, .55, 'z', .25, "#ffffff", "#ffffff", M.T1, M.T0);
    f.a(-1.42, 0, .56, 0, () => { fenetre(f, 0, .95, 1.5, 1.35, fleurs: st > 1, volets: false); fenetre(f, 0, 3.32, .6, .5, nue: true); });
    porte(f, .9, .95, 2.15); fenetre(f, 2.12, 1.05, .8, 1.15, volets: st > 2); cheminee(f, 1.7, 3.9, -3.4, 1.5);
    f.b(.1, 2.55, 0, 1.75, 2.68, .95, CREME); foreach (var x in A(.2, 1.62)) f.b(x, 0, .8, x + .1, 2.55, .9, CREME);
    if (st > 3) lucarne(f, 1.5, 3.55, -.7);
    if (st > 4) { f.b(-2.9, .02, -p - .9, 2.9, 2.5, -p, "#dff2f2", M.VITRE); }
    return f;
  }
  public static Forme jardin(int d) {                                 // clôture et potager d"un pavillon, selon l"aménagement
    var f = new Forme(); double X = 3.9; f.plat(-X, -6.6, X, 1.3, .075, "#8fc65a", M.HERBE, .5); f.plat(.45, -.2, 1.35, 1.9, .09, "#e6d7b9", M.DALLE);
    Action<double, double, double, double> planche = (x0, z0, x1, z1) => { double l = Js.Hypot(x1 - x0, z1 - z0), k = Js.Round(l / .36); f.a(x0, 0, z0, Math.Atan2(-(z1 - z0), x1 - x0), () => { f.b(0, .3, -.03, l, .38, .03, "#ffffff"); for (double i = 0; i <= k; i++) f.b(i * l / k - .06, 0, -.045, i * l / k + .06, .68, .045, "#ffffff", 0, .05); }); };
    if (d > 0) { planche(-X, 1.25, .3, 1.25); planche(1.5, 1.25, X, 1.25); planche(X, 1.25, X, -5.5); planche(-X, -5.5, -X, 1.25); }
    if (d > 1) for (double i = 0; i < 6; i++) f.boule(-3.5 + (i % 3) * .55, .2, .8 - (i > 2 ? .55 : 0), .2, .2, .2, L("#ef5a72", "#f7c13b", "#b679d8")[(int)(i % 3)], 0, 0, 5, 3);
    if (d > 2) { f.b(2.7, 0, -3.4, 3.6, .1, -1.4, BOIS); for (double i = 0; i < 3; i++) f.boule(3.15, .25, -3 + i * .7, .3, .25, .25, "#ffffff", M.FEUILLE, 10, 6, 3); }
    if (d > 3) { foreach (var x in A(2.55, 3.65)) f.b(x, 0, -.3, x + .08, 1.7, -.2, BOIS); f.b(2.5, 1.65, -.35, 3.8, 1.75, -.15, BOIS); f.b(2.75, .45, -.45, 3.5, .53, -.05, "#e8674d"); }
    if (d > 4) { f.cyl(-3.2, .02, -.9, .5, .55, .35, 10, PIERRE); f.disque(-3.2, .36, -.9, .46, .46, 10, "#58b8cf", M.EAU); f.cyl(-3.2, .3, -.9, .08, .05, .6, 6, PIERRE); }
    return f;
  }
  public static Forme loft(int k, int st) {
    var f = new Forme(); double l = 2.2, p = 11.6, h = 6.4; string B = L("#b55d42", "#a9563f", "#bf6a4a")[k]; f.graine = 13 + k + st;
    f.b(-l, 0, -p, l, h, -.04, B); f.b(-l - .02, 0, -.05, l + .02, .5, .06, PIERRE); foreach (var x in A(-l, l - .24)) f.b(x, 0, 0, x + .24, h, .16, ((Rvb)B).Nuance(.86));
    f.b(-l - .02, h - .28, -.05, l + .02, h + .1, .2, PIERRE); f.b(-l - .01, 3.3, 0, l + .01, 3.46, .12, ((Rvb)B).Nuance(.8));
    fenetre(f, -.85, .9, 1.7, 2, cadre: FER); porte(f, .9, 1.1, 2.5, cadre: FER); fenetre(f, 0, 3.75, 3.2, 1.75, cadre: FER);
    foreach (var x in A(-.8, .8)) f.b(x - .03, 3.75, .08, x + .03, 5.5, .13, FER);
    // toit en dents de scie : verrière au nord, tuiles au sud
    for (double i = 0; i < 3; i++) { double z = -i * p / 3; f.face(A(-l, h, z), A(l, h, z), A(l, h + 1.7, z - p / 3 + .7), A(-l, h + 1.7, z - p / 3 + .7), A(0, .88, .47), "#8c5a49"); f.face(A(-l, h, z - p / 3), A(l, h, z - p / 3), A(l, h + 1.7, z - p / 3 + .7), A(-l, h + 1.7, z - p / 3 + .7), A(0, .4, -.9), "#fff", M.VITRE, 90); foreach (var s in A(-1, 1)) f.tri(A(s * l, h, z), A(s * l, h, z - p / 3), A(s * l, h + 1.7, z - p / 3 + .7), A(s, 0, 0), B); f.face(A(-1.3, h + .42, z - .72), A(1.3, h + .42, z - .72), A(1.3, h + 1.3, z - 2.2), A(-1.3, h + 1.3, z - 2.2), A(0, .88, .47), "#fff", M.VITRE, 120 + i * 30); }
    if (st > 1) f.a(.9, 2.9, .05, 0, () => auvent(f, -.8, .8, 0, .7, M.T2));
    if (st > 2) { f.b(-1.9, 3.36, 0, 1.9, 3.48, .85, FER); for (double i = 0; i < 12; i++) f.b(-1.86 + i * .33, 3.48, .78, -1.82 + i * .33, 4.1, .82, FER); f.b(-1.9, 4.1, .75, 1.9, 4.16, .85, FER); }
    if (st > 3) foreach (var x in A(-1.2, 1.2)) pot(f, x, .5, 1.05);
    if (st > 4) { f.b(-l, h + .1, -.1, l, h + .28, .24, OR); }
    return f;
  }
  public static Forme etageLilas(int k, int st) {
    var f = new Forme(); double X = 6.6, p = 9.6, h = 2.7; f.graine = 5 + k * 3 + st;
    f.b(-X, 0, -p, X, h - .02, -.05, k != 0 ? "#f3e2c4" : "#efd7b4"); foreach (var s in A(-1, 1)) f.b(s * (X - .2) - .22, 0, -.6, s * (X - .2) + .22, h - .16, 0, k != 0 ? "#dfc9a3" : "#dabd93"); f.b(-X - .04, 0, -p, X + .04, .34, .02, k != 0 ? "#e2cea9" : "#dcc299"); f.b(-X - .08, h - .16, -p - .08, X + .08, h, .1, CREME);
    foreach (var x in A(-5.1, -2.55, 2.55, 5.1)) fenetre(f, x, .75, 1.15, 1.45, volets: st > 1, fleurs: st > 2 && x * x > 9);
    f.b(-1.35, 0, -.05, 1.35, .14, .95, CREME); fenetre(f, 0, .3, 1.7, 2); for (double i = 0; i < 9; i++) f.b(-1.3 + i * .32, .14, .84, -1.25 + i * .32, .85, .9, FER); f.b(-1.35, .85, .8, 1.35, .92, .95, FER);
    if (st > 3) { f.a(0, 2.5, .02, 0, () => auvent(f, -1.35, 1.35, .05, .5, M.T2)); }
    f.a(X, 0, -p / 2, Math.PI / 2, () => { foreach (var x in A(-3, 0, 3)) fenetre(f, x, .75, 1.1, 1.4); });
    return f;
  }
  public static Forme baseLilas() { var f = new Forme(); f.b(-6.75, 0, -9.75, 6.75, .4, .05, PIERRE); f.b(-1.4, 0, 0, 1.4, .2, 1.3, PIERRE); f.b(-1.1, .2, 0, 1.1, .38, .8, PIERRE); return f; }
  public static Forme toitLilas(int st) {
    var f = new Forme(); f.combles(-6.9, 0, -9.9, 6.9, 1.9, .28, 1.1, 1.3, "#ffffff", M.T1, "#7f8896"); if (st < 5) f.combles(-5.6, 1.9, -8.4, 5.6, 2.7, -1.2, 2.2, 2.4, "#98a2b1", 0); foreach (var x in A(-4, 0, 4)) lucarne(f, x, .2, .02);
    f.b(-3, .1, .2, 3, 1.05, .32, "#6d4a94"); f.signe(-2.9, .15, 2.9, 1, .34, uv("lilas")); cheminee(f, 5, 1.5, -6, 1.1); cheminee(f, -5, 1.5, -6, 1.1);
    if (st > 4) { f.cyl(0, 1.9, -4.8, 1.2, 1.1, .5, 10, CREME); f.boule(0, 2.4, -4.8, 1.05, .9, 1.05, "#79b7a6", 0, 0, 10, 5); f.boule(0, 3.45, -4.8, .12, .35, .12, OR, 0, 0, 5, 4); }
    return f;
  }
  public static Forme peniche(int k, int st) {                             // l"arrière au quai (est), la proue vers le large
    var f = new Forme(); string C = L("#2f6f8f", "#a8433a", "#2f7a55", "#7d5496", "#d08a2e")[k % 5];
    f.poly(new[] { A(0, 1.9), A(0, -1.9), A(-8.6, -1.9), A(-10.7, -.7), A(-11, 0), A(-10.7, .7), A(-8.6, 1.9) }, .78, "#c99a62");
    var c = new[] { A(0, 1.95), A(-8.6, 1.95), A(-10.8, .75), A(-11.1, 0), A(-10.8, -.75), A(-8.6, -1.95), A(0, -1.95), A(0, 1.95) };
    for (int i = 0; i < c.Length - 1; i++) { double a = c[i][0], b = c[i][1], d = c[i + 1][0], e = c[i + 1][1], l = Js.Hypot(d - a, e - b), nx = -(e - b) / l, nz = (d - a) / l, s = nx * ((a + d) / 2 + 5) + nz * (b + e) / 2 > 0 ? 1 : -1; f.face(A(a, -.1, b * .93), A(d, -.1, e * .93), A(d, .72, e), A(a, .72, b), A(nx * s, 0, nz * s), C); f.face(A(a, .72, b), A(d, .72, e), A(d, .98, e), A(a, .98, b), A(nx * s, 0, nz * s), "#fff4dc"); }
    f.b(-8.2, .78, -1.45, -2.6, 2.75, 1.45, "#ffffff", M.T0); f.b(-8.45, 2.75, -1.65, -2.35, 2.92, 1.65, "#ffffff", M.T1); f.b(-8.22, .78, -1.47, -2.58, 1.1, 1.47, "#d2d2d2", M.T0);
    f.a(-5.4, 0, 1.46, 0, () => { foreach (var x in A(-1.9, -.3, 1.3)) fenetre(f, x, 1.35, .95, .85, fleurs: st > 1); }); f.a(-2.6, .78, 0, Math.PI / 2, () => porte(f, 0, .8, 1.7));
    f.b(-3.9, 2.92, -.9, -2.6, 4.1, .9, "#ffffff", M.T0); f.b(-4.05, 4.1, -1.05, -2.45, 4.24, 1.05, C); f.a(-3.25, 3, .91, 0, () => fenetre(f, 0, .25, .9, .62, nue: true));
    if (st > 2) { f.b(-7.8, 2.92, -1.2, -4.6, 3.08, 1.2, "#7fb04a", M.HERBE); for (double i = 0; i < 4; i++) f.boule(-7.3 + i * .8, 3.2, .6, .28, .25, .25, L("#f2657d", "#ffd34d")[(int)(i % 2)], 0, 0, 5, 3); }
    if (st > 3) { f.cyl(-6.2, 2.92, -.3, .04, .04, 1.9, 5, BOIS); f.cyl(-6.2, 4.4, -.3, 1.25, .05, .5, 8, "#ffffff", M.T2); }
    if (st > 4) { for (double i = 0; i < 9; i++) f.boule(-9.8 + i * 1.1, 3.6 - Math.Sin(i / 8 * Math.PI) * .4 + (i / 8) * .9, 1.3, .1, .1, .1, "#ffe09a", M.LAMPE, 0, 5, 3); f.cyl(-10, .8, 1.3, .05, .04, 3, 5, BOIS); }
    f.b(-.4, .7, -.45, 4.6, .8, .45, BOIS); foreach (var z in A(-.45, .4)) { f.b(-.2, 1.45, z, 4.4, 1.51, z + .05, FER); foreach (var x in A(0, 2.1, 4.2)) f.b(x, .8, z, x + .05, 1.45, z + .05, FER); }
    f.tronc(4.4, .05, -.45, 5.2, .75, .45, .3, 0, BOIS); f.cyl(-1, .8, -1.5, .2, .2, .35, 7, FER);
    return f;
  }
  public static Forme villa(int k, int st) {
    var f = new Forme(); f.graine = 91 + k + st;
    f.b(-3.6, 0, -6.4, 1.9, .22, .2, "#e8dcc4", M.DALLE); f.b(-3.4, .22, -6, 1.7, 3.2, -.05, "#fbf7ee"); f.b(-3.7, 3.2, -6.3, 2, 3.45, .5, "#ffffff", M.T1); f.b(-3.42, .22, -6.02, 1.72, .6, -.02, "#d9cfbf");
    f.b(-1.6, 3.45, -5.9, 1.7, 6, -1.2, "#fbf7ee"); f.b(-1.9, 6, -6.2, 2, 6.25, -.8, "#ffffff", M.T1); if (st < 5) f.combles(-1.7, 6.25, -6, 1.8, 6.95, -1, 1.5, 1.9, "#e2e2e2", M.T1);
    fenetre(f, -1.75, .45, 2.4, 2.4, cadre: "#4c5562"); porte(f, .9, 1.05, 2.35, cadre: "#4c5562"); f.a(0, 3.45, -1.2, 0, () => fenetre(f, .05, .4, 2.5, 1.7, cadre: "#4c5562"));
    f.b(-3.4, 3.45, -1.15, -1.7, 3.55, .35, BOIS); f.face(A(-3.4, 3.5, .4), A(1.8, 3.5, .4), A(1.8, 4.2, .4), A(-3.4, 4.2, .4), A(0, 0, 1), "#fff", M.VITRE, 255); f.b(-3.4, 4.2, .37, 1.8, 4.26, .43, "#c9d2d8");
    f.b(2.05, 0, -6.9, 4.2, .16, -.6, "#efe5d0", M.DALLE); f.plat(2.3, -6.6, 3.95, -1, .2, "#44b9d6", M.EAU, .4); f.b(2.9, .16, -1, 3.4, .3, -.4, "#fff");
    if (st > 1) foreach (var z in A(-5.6, -4.4)) { f.b(2, .16, z, 2.9 - .75, .5, z + .8, "#fff"); }
    if (st > 2) { f.cyl(-2.7, 3.55, -3.6, .04, .04, 2, 5, FER); f.cyl(-2.7, 5, -3.6, 1.2, .05, .45, 8, "#ffffff", M.T2); f.b(-3.1, 3.55, -3, -2.3, 3.9, -2.2, "#fff"); }
    if (st > 3) { pot(f, 1.6, .55, 1.2); pot(f, -3.2, .6, 1.2); }
    if (st > 4) { f.b(-1.2, 6.25, -4.8, 1.3, 6.4, -2, "#2c4b74", M.VITRE); f.b(-3.4, 3.28, .5, 1.8, 3.4, .56, "#ffdf9b", M.LAMPE); }
    return f;
  }
  public static Forme etageTour(int k, int st) {
    var f = new Forme(); double X = 6.2; f.graine = 17 + k * 7 + st;
    f.b(-X, 0, -12.6, X, 2.98, -.2, k != 0 ? "#e8edf0" : "#dbe3e8"); f.b(-X - .25, 2.78, -12.85, X + .25, 3, .1, "#ffffff", st > 2 ? M.MARQUE : 0);
    Action<Action<Action>, int> cote = (a, l) => a(() => { for (double i = 0; i < l; i++) { double x = -X + 1.24 + i * 2.48; if (l == 5 && i == 2) continue; fenetre(f, x, .4, 2, 2.1, cadre: "#50606e"); } });
    cote(g => f.a(0, 0, -.2, 0, g), 5); cote(g => f.a(X, 0, -6.4, Math.PI / 2, g), 5);
    f.b(-1.2, 0, -.2, 1.2, .16, .95, "#ffffff"); fenetre(f, 0, .3, 1.9, 2.2, cadre: "#50606e"); f.face(A(-1.2, .16, .95), A(1.2, .16, .95), A(1.2, .95, .95), A(-1.2, .95, .95), A(0, 0, 1), "#fff", M.VITRE, 255);
    if (st > 1) foreach (var x in A(-1.05, 1.05)) f.boule(x, .45, .6, .3, .36, .26, "#ffffff", M.FEUILLE, 10, 6, 4);
    return f;
  }
  public static Forme halleTour() { var f = new Forme(); f.b(-6.6, 0, -12.9, 6.6, .3, .3, PIERRE); f.b(-5.6, .3, -12, 5.6, 3.98, -.8, "#2f4356"); f.a(0, .3, -.8, 0, () => { foreach (var x in A(-4.2, -2.1, 2.1, 4.2)) fenetre(f, x, .3, 1.8, 2.8, cadre: "#c9a55a"); porte(f, 0, 1.6, 2.8, cadre: OR); }); foreach (var x in A(-5.9, -2.9, 2.9, 5.9)) f.cyl(x, .3, -.3, .22, .22, 3.7, 8, "#ffffff"); f.b(-6.6, 3.8, -12.9, 6.6, 4, .3, "#fff"); f.b(-2.4, 3.1, .3, 2.4, 4, .42, "#14364c"); f.signe(-2.3, 3.15, 2.3, 3.95, .44, uv("horizon")); return f; }
  public static Forme toitTour(int st) { var f = new Forme(); f.b(-6.4, 0, -12.8, 6.4, .5, 0, "#cfd8de"); f.b(-5.9, .5, -12.3, 5.9, .55, -.5, "#7ab356", M.HERBE); f.b(-2.4, .5, -9.6, 2.4, 2.6, -5.4, "#f5f7f8"); f.b(-2.7, 2.6, -9.9, 2.7, 2.8, -5.1, "#ffffff", M.MARQUE); foreach (var (x, z) in T(A(-4.4, -2.5), A(4.2, -3), A(-4.6, -8), A(4.4, -9.5))) f.boule(x, 1.3, z, .9, .95, .9, "#ffffff", M.FEUILLE, 40, 7, 5); f.cyl(1.6, 2.8, -8, .06, .04, 4, 5, FER); f.boule(1.6, 6.9, -8, .16, .16, .16, "#ff5a4d", M.LAMPE, 0, 6, 4); if (st > 4) { f.plat(-4.8, -2, 1.5, -1, .6, "#44b9d6", M.EAU, .3); } return f; }
  const string CP = "#efe3cb", CT = "#4a6180";
  static void toitAigu(Forme f, double x0, double z0, double x1, double z1, double y, double h, double m) { f.combles(x0 - .3, y, z0 - .3, x1 + .3, y + h, z1 + .3, m, m * .9, CT, 0); f.b(x0 + m - .2, y + h, z0 + m, x1 - m + .2, y + h + .12, z1 - m, "#c6a14f"); }
  public static Forme chateau(int q, int st) {                             // 0 : logis, 1 : aile, 2 : tour
    var f = new Forme(); f.graine = 41 + q + st;
    if (q == 0) {
      f.b(-3.7, 0, -11, 3.7, .7, .1, PIERRE); f.b(-3.6, .7, -10.8, 3.6, 8.4, -.1, CP); foreach (var y in A(4.1, 8.2)) f.b(-3.7, y, -10.9, 3.7, y + .22, .12, "#fffaf0"); toitAigu(f, -3.6, -10.8, 3.6, 0, 8.4, 4.4, 3.4);
      for (double i = 0; i < 4; i++) f.b(-1.7 + i * .12, 0, .1, 1.7 - i * .12, .7 - i * .17, .5 + i * .35, "#fffaf0");
      f.a(0, .7, 0, 0, () => porte(f, 0, 1.5, 2.6, m: 0)); foreach (var x in A(-2.5, 2.5)) { fenetre(f, x, 1.4, 1, 2); fenetre(f, x, 4.9, 1, 2.1, fleurs: st > 1); } fenetre(f, 0, 4.9, 1.5, 2.3);
      f.b(-1.3, 8.4, -1.6, 1.3, 10.3, .05, CP); f.a(0, 8.8, .05, 0, () => fenetre(f, 0, 0, .9, 1, nue: true)); f.toit(-1.3, 10.3, -2.4, 1.3, 1.5, .05, 'z', .2, CT, CP);
      if (st > 2) foreach (var x in A(-2.6, 2.6)) { f.cyl(x, .7, .5, .05, .05, 4.6, 5, BOIS); f.face(A(x, 3.9, .5), A(x + .95, 3.8, .5), A(x + .95, 5.1, .5), A(x, 5.2, .5), A(0, 0, 1), "#fff", M.MARQUE); }
      if (st > 4) f.boule(0, 13.2, -5.4, .22, .7, .22, OR, 0, 0, 6, 5);
    } else if (q == 1) {
      f.b(-3.8, 0, -9, 3.8, .6, .1, PIERRE); f.b(-3.7, .6, -8.8, 3.7, 6.4, -.1, CP); f.b(-3.8, 3.4, -8.9, 3.8, 3.6, .1, "#fffaf0"); f.b(-3.8, 6.3, -8.9, 3.8, 6.55, .16, "#fffaf0"); toitAigu(f, -3.7, -8.8, 3.7, 0, 6.5, 3.1, 3.2);
      f.a(0, .1, .03, 0, () => porte(f, 0, 1.1, 2.4, m: 0)); foreach (var x in A(-2.5, 2.5)) fenetre(f, x, 1.1, 1, 1.8); foreach (var x in A(-2.5, 0, 2.5)) { fenetre(f, x, 4, 1, 1.8, fleurs: st > 1); if (st > 3) lucarne(f, x, 6.6, .1); }
    } else {
      f.cyl(0, 0, -2.2, 2.45, 2.35, .8, 14, PIERRE); f.cyl(0, .8, -2.2, 2.2, 2.2, 8.6, 14, CP); f.cyl(0, 9.2, -2.2, 2.5, 2.5, .4, 14, "#fffaf0"); f.cyl(0, 9.6, -2.2, 2.75, .05, 4.8, 14, CT); f.boule(0, 14.5, -2.2, .16, .4, .16, OR, 0, 0, 6, 4);
      f.a(0, 0, .08, 0, () => { porte(f, 0, .95, 2.2, m: 0); foreach (var y in A(3.4, 6.4)) fenetre(f, 0, y, .85, 1.6, nue: true, fleurs: st > 1); });
      if (st > 2) { f.cyl(0, 14.6, -2.2, .04, .03, 1.7, 5, FER); f.face(A(0, 15.6, -2.2), A(1.1, 15.4, -2.2), A(1.1, 16, -2.2), A(0, 16.2, -2.2), A(0, 0, 1), "#fff", M.MARQUE); }
    }
    return f;
  }

  // ------------------------------------------------------------------ agence, notaire, garage, parking (repère du monde, recentré)
  public static Forme agence(int v, double cx, double cz) {
    var f = new Forme(); f.graine = 60 + v;
    f.a(-cx, 0, -cz, 0, () => {
      int et = v < 2 ? 0 : v < 5 ? 1 : 2; double H = 3.3, x0 = -7, x1 = 5;
      f.b(-7.2, 0, 1.1, 5.2, .09, 4.95, v > 2 ? "#d8b183" : "#cfa677"); for (double i = 0; i < 10; i++) f.b(-7.2, .09, 1.3 + i * .37, 5.2, .095, 1.33 + i * .37, "#a87f52");
      f.b(x0, 0, -7, x1, .3, 1, PIERRE); f.b(x0, .3, -7, x1, H, .95, "#fbf4e6"); f.b(x0 - .02, .3, -7.02, x1 + .02, .52, .97, "#dccdb2"); foreach (var x in A(x0 + .2, x1 - .2)) f.b(x - .22, .52, .5, x + .22, H, 1, "#eaddc4"); f.b(x0 - .15, H, -7.15, x1 + .15, H + .22, 1.2, "#ffffff", M.MARQUE);
      f.a(-1, 0, .96, 0, () => { foreach (var x in A(-4.7, -2.7, 2.7, 4.7)) fenetre(f, x, .55, 1.75, 2.1, cadre: "#ffffff"); porte(f, 0, 1.7, 2.5, m: M.MARQUE, cadre: "#ffffff"); });
      f.a(-1, 3.12, 1, 0, () => auvent(f, -6, 6, .1, .5, M.MARQUE));
      f.a(5, 0, -1, Math.PI / 2, () => porte(f, 0, .95, 2.15, m: M.MARQUE)); f.a(5, 0, -4.5, Math.PI / 2, () => fenetre(f, 0, .9, 1.6, 1.4));
      void ardoises(double X0, double y, double z0, double X1, double z1, double h, string c, int m) { f.combles(X0, y, z0, X1, y + h, z1, 1.9, (z1 - z0) / 2 - .35, c, m); f.b(X0 + 1.8, y + h, (z0 + z1) / 2 - .42, X1 - 1.8, y + h + .14, (z0 + z1) / 2 + .42, "#f6e6c8"); }
      if (et == 0) { ardoises(x0 - .25, H + .22, -7.25, x1 + .25, 1.15, 1.75, "#cf6a4c", 0); cheminee(f, 2.9, H + 1, -4.6, 1.3); foreach (var x in A(-4.4, 2.4)) lucarne(f, x, H + .75, -.55); }
      for (int e = 0; e < et; e++) {
        double y = H + .22 + e * 2.9, r = e * 1.1 + (v == 2 ? 2.2 : 0), X0 = x0 + r, X1 = x1 - (e != 0 ? 1.4 : 0);
        f.b(X0, y, -6.9, X1, y + 2.75, .5 - e * 1.2, e != 0 ? "#f4ead6" : "#fffaf0"); f.b(X0 - .15, y + 2.75, -7.05, X1 + .15, y + 2.93, .75 - e * 1.2, "#ffffff", e != 0 ? M.MARQUE : 0);
        double k = Math.Floor((X1 - X0 - .4) / 2), m = (X0 + X1) / 2; f.a(m, y, .51 - e * 1.2, 0, () => { for (double i = 0; i < k; i++) fenetre(f, (i - (k - 1) / 2) * 2, e == 0 ? 1.3 : .6, 1.4, e == 0 ? 1.2 : 1.6, cadre: "#ffffff", fleurs: v > 3 && e == 0); });
        f.a(X1, y, -3.2, Math.PI / 2, () => { foreach (var x in A(-1.6, 1.4)) fenetre(f, x, .6, 1.4, 1.6, cadre: "#ffffff"); });
        if (v == 2 && e == 0) { f.b(x0 + .1, y, -6.8, X0, y + .06, .62, "#d8b183"); foreach (var z in A(-.2, -3, -5.8)) f.a(x0 + 1.1, y, z, 0, () => pot(f, 0, 0, 1.2)); f.b(x0 + .05, y, .6, X0, y + .7, .7, "#ffffff", M.MARQUE); }
      }
      double yt = H + .22 + et * 2.9;
      if (v == 2) ardoises(x0 + 2, yt + .03, -7.1, x1 + .2, .8, 1.5, "#cf6a4c", 0); if (v > 4) ardoises(x0 + .9, yt + .03, -7.1, x1 - 1.2, -.4, 1.5, "#ffffff", M.MARQUE);
      if (v > 2 && v < 5) { f.b(-6.8, yt, -6.8, 4.8, yt + .06, .4, "#d8b183"); for (double i = 0; i < 6; i++) f.b(-6.8, yt + .06, -6.4 + i * 1.15, 4.8, yt + .07, -6.1 + i * 1.15, "#c49a69"); f.b(-6.9, yt, .4, 4.9, yt + .55, .52, "#f4ead6"); foreach (var x in A(-4, -1, 2)) f.b(x - .9, yt + .07, -5.9, x + .9, yt + .5, -5.1, "#7fb04a", M.HERBE); foreach (var (x, z) in T(A(-5.4, -1.2), A(3.4, -1.4), A(-5.2, -5.4))) f.a(x, yt, z, 0, () => pot(f, 0, 0, 1.35)); }
      if (v > 3) { double z = v > 4 ? -3.75 : -3.4, k = v > 4 ? 1.5 : 0; f.cyl(-1, yt + k, z, .09, .09, 1.7, 6, FER); f.a(-1, yt + k + 2.5, z, 0, () => { for (double i = 0; i < 14; i++) { double a = i / 14 * Math.PI * 2; f.boule(Math.Cos(a) * .72 - 1, Math.Sin(a) * .72, 0, .2, .2, .16, OR, 0, 0, 5, 4); } f.b(-.35, -.13, -.13, 2, .13, .13, OR); f.b(1.35, -.65, -.12, 1.58, 0, .12, OR); f.b(1.75, -.55, -.12, 1.98, 0, .12, OR); }); }
      double ly = H + .06; f.b(-6.8, ly, 1.02, 4.8, ly + 1.9, 1.2, "#ffffff", M.MARQUE); f.signe(-6.7, ly + .07, 4.7, ly + 1.81, 1.22, uv("enseigne"));
      foreach (var x in A(-6.8, 4.8)) pot(f, x, 4.4, 1.2 + v * .06);
    });
    return f;
  }
  public static Forme bureau(int v) { var f = new Forme(); f.b(-.85, 0, -.32, .85, .74, .32, v > 2 ? "#b57a4a" : "#d2a877"); f.b(-.95, .74, -.42, .95, .82, .42, "#fffaf0"); f.b(-.9, .1, .33, .9, .68, .36, "#ffffff", M.MARQUE); f.b(-.7, .82, -.1, -.14, 1.2, -.04, FER); f.b(-.5, .82, -.12, -.34, .9, 0, FER); f.b(.2, .82, -.2, .62, .85, .1, "#ffffff"); f.boule(.75, .95, -.15, .12, .14, .12, "#fff", M.FEUILLE, 0, 5, 3); return f; }
  public static Forme notaire(int v, double cx, double cz) {
    var f = new Forme(); f.graine = 77; f.a(-cx, 0, -cz, 0, () => {
      double x0 = 7.7, x1 = 14.4, m = 11, H = v > 2 ? 6.8 : 4.4; const string S = "#ece2cf";
      f.b(x0 - .15, 0, -7, x1 + .15, .4, 1.15, PIERRE); f.b(x0, .4, -6.9, x1, H, .55, S); f.b(x0 - .02, .4, -6.92, x1 + .02, .85, .57, "#cfc3ab"); f.b(x0 - .15, H, -7, x1 + .15, H + .3, 1.24, "#fffaf0");
      f.a(m, .1, .56, 0, () => { porte(f, 0, 1.15, 2.6, m: 0); foreach (var x in A(-2.35, 2.35)) fenetre(f, x, .9, 1.1, 1.8); if (v > 2) foreach (var x in A(-2.35, 0, 2.35)) fenetre(f, x, 4.3, 1.1, 1.7, fleurs: v > 3); });
      foreach (var x in A(x0 + .35, m - 1.15, m + 1.15, x1 - .35)) { f.cyl(x, .4, .95, .24, .2, H - .55, 9, "#fffaf0"); f.b(x - .3, H - .17, .65, x + .3, H, 1.25, "#fffaf0"); }
      if (v < 5) { f.toit(x0, H + .3, -6.9, x1, 1.5, 1.05, 'z', .2, ARDOISE, S); f.cyl(m, H + .8, 1.06, .42, .42, .02, 12, OR); f.a(m, H + .78, 1.1, 0, () => { f.b(-.04, -.25, 0, .04, .28, .05, OR); f.b(-.32, .16, 0, .32, .22, .05, OR); foreach (var s in A(-1, 1)) f.b(s * .3 - .11, -.06, 0, s * .3 + .11, 0, .05, OR); }); }
      else { f.combles(x0, H + .3, -6.9, x1, H + .62, 1, .5, .5, "#d8ccb4", 0); f.cyl(m, H + .6, -2.6, 2.2, 2.1, 1.3, 14, "#fffaf0"); f.boule(m, H + 1.9, -2.6, 2.1, 1.8, 2.1, "#6fae9d", 0, 0, 14, 6); f.cyl(m, H + 3.6, -2.6, .3, .25, .6, 8, "#fffaf0"); f.boule(m, H + 4.4, -2.6, .16, .35, .16, OR, 0, 0, 6, 4); }
      f.b(m - 2, H - 1.02 + .72, 1.26, m + 2, H + .32, 1.36, "#24344c"); f.signe(m - 1.95, H - .28, m + 1.95, H + .3, 1.38, uv("notaire"));
      f.b(x0, 0, 1.1, x1, .1, 6.6, "#efe6d6", M.DALLE); if (v > 1) foreach (var x in A(x0 + .5, x1 - .4)) pot(f, x, 1.75, 1.25);
      if (v > 3) foreach (var x in A(x0 + .4, x1 - .3)) { f.cyl(x, .1, 3.4, .07, .05, 2.6, 6, FER); f.boule(x, 2.85, 3.4, .22, .25, .22, "#ffe3a1", M.LAMPE, 0, 6, 4); }
    }); return f;
  }
  public static Forme garage(int k, double cx, double cz) {              // un vrai atelier : murs, fenêtres, toit de tuiles, les voitures le nez dehors
    var f = new Forme(); f.a(-cx, 0, -cz, 0, () => {
      double n0 = -1.1, n1 = -2.4 - (k - 1) * 2.35 - 1.3; const string MUR = "#f2e8d6";
      f.b(-14.2, 0, n1, -8.2, .05, n0, "#6e7680", M.BITUME); f.b(-8.75, 0, n1, -8.3, 3.5, n0 - .1, MUR); f.b(-10.9, 0, n1 - .02, -8.75, 2.75, n1 + .16, MUR);
      f.b(-10.9, 0, n0 - .1, -8.3, 2.7, n0 + .06, MUR); f.b(-10.92, 0, n0 - .12, -8.28, .5, n0 + .1, "#cdbb9b");
      f.a(-9.6, 0, n0 + .07, 0, () => fenetre(f, 0, .8, 1.5, 1.05));
      // toit en appentis, du faîte contre le mur jusqu'à l'auvent des places
      double o = -11.2, e = -8.1, a = n1 - .2, b = n0 + .2, bas = 2.72, haut = 3.72, l = Js.Hypot(e - o, haut - bas);
      f.pan(A(o, bas + .14, a), A(o, bas + .14, b), A(e, haut + .14, b), A(e, haut + .14, a), A(-(haut - bas) / l, (e - o) / l, 0), "#ffffff", M.MARQUE);
      f.face(A(o, bas, b), A(e, haut, b), A(e, haut + .14, b), A(o, bas + .14, b), A(0, 0, 1), "#fffaf0"); f.face(A(o, bas, a), A(e, haut, a), A(e, haut + .14, a), A(o, bas + .14, a), A(0, 0, -1), "#fffaf0"); f.face(A(o, bas, a), A(o, bas, b), A(o, bas + .14, b), A(o, bas + .14, a), A(-1, 0, 0), "#fffaf0"); f.face(A(e, 2.9, a), A(e, 2.9, b), A(e, haut + .14, b), A(e, haut + .14, a), A(1, 0, 0), "#e2d5bd");
      f.tri(A(-10.9, 2.7, n0 + .06), A(-8.3, 2.7, n0 + .06), A(-8.3, 3.62, n0 + .06), A(0, 0, 1), MUR);
      for (double i = 0; i <= k; i++) { double z = Math.Min(n0 - .15, -1.22 - i * 2.35); f.b(-11, 0, z - .06, -10.88, 2.78, z + .06, FER); f.b(-13.9, .05, z - .05, -8.8, .065, z + .05, "#ffffff"); }
      f.b(-11.1, 2.1, n0 + .12, -8.2, 2.92, n0 + .24, "#ffffff", M.MARQUE); f.signe(-11, 2.15, -8.3, 2.87, n0 + .26, uv("garage"));
      for (double i = 0; i < k; i++) { f.b(-9.05, .7, -2.7 - i * 2.35, -8.75, 1.6, -2.15 - i * 2.35, "#dfe7ec"); f.boule(-9.1, 1.4, -2.4 - i * 2.35, .07, .07, .07, "#5df09a", M.LAMPE, 0, 5, 3); }
    }); return f;
  }
  public static Forme chantier(double l, double h, double p) {
    var f = new Forme(); double nx = Math.Max(2, Js.Round(l / 2)), ny = Math.Max(1, Js.Round(h / 2.2)); const string J = "#e9b64a";
    f.b(-l / 2, 0, -p, l / 2, h * .8, -.7, "#d9cdb6"); f.b(-l / 2 - .1, 0, -p, l / 2 + .1, .3, -.5, PIERRE);
    for (double i = 0; i <= nx; i++) foreach (var z in A(0, -.62)) f.b(-l / 2 + i * l / nx - .04, 0, z - .04, -l / 2 + i * l / nx + .04, h + .5, z + .04, J);
    for (double j = 1; j <= ny; j++) { f.b(-l / 2, j * h / ny - .08, -.64, l / 2, j * h / ny, .02, BOIS); f.b(-l / 2, j * h / ny + .55, -.02, l / 2, j * h / ny + .61, .02, J); }
    for (double i = 0; i < nx; i++) if (i % 2 == 0) f.face(A(-l / 2 + i * l / nx, .4, .03), A(-l / 2 + (i + 1) * l / nx, .4, .03), A(-l / 2 + (i + 1) * l / nx, h, .03), A(-l / 2 + i * l / nx, h, .03), A(0, 0, 1), "#fff", M.MARQUE);
    f.b(-l / 2, 0, .5, -l / 2 + 1.2, .5, 1.2, "#c98a4b"); f.cyl(l / 2 - .7, 0, 1, .4, .05, .8, 8, "#f07b32"); return f;
  }

  // ------------------------------------------------------------------ personnes et véhicules
  public static Forme personne(int k) {                                // 0–2 : habitants, 3–4 : conseillers
    var f = new Forme(); bool ag = k > 2, jupe = k == 1; int H = M.T3, tor = ag ? M.MARQUE : M.T0;
    foreach (var s in A(-1, 1)) f.membre(s < 0 ? 3 : 4, .74, () => { f.b(s * .115 - .085, .06, -.09, s * .115 + .085, .78, .09, "#ffffff", M.T1); f.b(s * .115 - .09, 0, -.1, s * .115 + .09, .09, .17, "#3a3036"); });
    if (jupe) f.tronc(-.27, .52, -.2, .27, .9, .2, .07, .06, "#ffffff", M.T0);
    f.tronc(-.24, .72, -.15, .24, 1.3, .15, .04, .02, "#ffffff", tor); f.b(-.07, 1.28, -.06, .07, 1.38, .06, "#ffffff", M.T2);
    if (ag) { f.face(A(-.09, .8, .155), A(.09, .8, .155), A(.1, 1.28, .14), A(-.1, 1.28, .14), A(0, 0, 1), "#ffffff"); f.b(-.03, .86, .15, .03, 1.24, .17, "#2b3a55"); }
    foreach (var s in A(-1, 1)) f.membre(s < 0 ? 1 : 2, 1.24, () => { f.b(s * .3 - .065, .8, -.075, s * .3 + .065, 1.28, .075, "#ffffff", tor); f.b(s * .3 - .055, .66, -.06, s * .3 + .055, .8, .06, "#ffffff", M.T2); if (ag && s > 0) f.b(.24, .5, -.16, .4, .86, .22, "#fff3d6"); });
    f.boule(0, 1.56, 0, .205, .225, .205, "#ffffff", M.T2, 0, 8, 6); foreach (var s in A(-1, 1)) f.boule(s * .08, 1.57, .19, .026, .034, .02, "#2a2230", 0, 0, 5, 3);
    f.boule(0, 1.63, -.035, .228, .2, .222, "#ffffff", H, 0, 8, 6);
    if (k == 1 || k == 4) { f.b(-.2, 1.26, -.24, .2, 1.62, -.08, "#ffffff", H, .05); } if (k == 2) { f.cyl(0, 1.68, 0, .33, .31, .04, 10, "#efd9a4"); f.cyl(0, 1.7, 0, .2, .17, .17, 9, "#efd9a4"); }
    return f;
  }
  static void roues(Forme f, double x, double[] zs, double r) { foreach (var z in zs) foreach (var s in A(-1, 1)) f.a(s * x, r, z, 0, () => { const int K = 10; for (double i = 0; i < K; i++) { double a = i / (double)K * 6.2832, b = (i + 1) / (double)K * 6.2832; double[] P = A(Math.Cos(a) * r, Math.Sin(a) * r), Q = A(Math.Cos(b) * r, Math.Sin(b) * r); f.face(A(-.13, P[0], P[1]), A(.13, P[0], P[1]), A(.13, Q[0], Q[1]), A(-.13, Q[0], Q[1]), A(0, Math.Cos(a), Math.Sin(a)), "#2b2f36"); f.tri(A(s * .13, 0, 0), A(s * .13, P[0], P[1]), A(s * .13, Q[0], Q[1]), A(s, 0, 0), "#2b2f36"); f.tri(A(s * .135, 0, 0), A(s * .135, P[0] * .55, P[1] * .55), A(s * .135, Q[0] * .55, Q[1] * .55), A(s, 0, 0), "#d8dde2"); } }); }
  static void feux(Forme f, double x, double y, double z0, double z1) { foreach (var s in A(-1, 1)) { f.b(s * x - .16, y, z1 - .04, s * x + .16, y + .16, z1 + .03, "#fff2c9", M.LAMPE); f.b(s * x - .16, y, z0 - .03, s * x + .16, y + .14, z0 + .04, "#e8323c", M.LAMPE); } }
  public static Forme voiture(int k) {                                 // 0 : compacte, 1 : berline, 2 : break, 3 : voiture d"agence
    var f = new Forme(); int m = k == 3 ? M.MARQUE : M.T0; double L = A(1.75, 2.1, 2.05, 1.8)[k], X = .86;
    f.tronc(-X, .28, -L, X, .5, L, -.03, -.03, "#ffffff", m); f.tronc(-X - .03, .5, -L - .03, X + .03, .86, L + .03, .1, .12, "#ffffff", m);
    double c0 = A(-1.5, -1.25, -1.85, -1.5)[k], c1 = A(.75, .85, .8, .75)[k], y1 = k == 2 ? 1.46 : 1.42;
    f.tronc(-X + .08, .86, c0, X - .08, y1, c1, .14, .38, "#ffffff", M.VITRE); f.b(-X + .22, y1 - .02, c0 + .36, X - .22, y1 + .06, c1 - .38, "#ffffff", m, .03);
    foreach (var s in A(-1, 1)) { f.b(s * (X - .1) - .03, .86, (c0 + c1) / 2 - .05, s * (X - .1) + .03, y1, (c0 + c1) / 2 + .05, "#ffffff", m); f.b(s * (X + .1) - .09, .88, c1 - .3, s * (X + .1) + .09, 1.02, c1 - .15, "#ffffff", m); }
    f.b(-X, .3, L, X, .44, L + .08, "#3c434c"); f.b(-X, .3, -L - .08, X, .44, -L, "#3c434c"); feux(f, .6, .58, -L - .02, L + .02); roues(f, X - .02, A(-L * .62, L * .62), .33);
    if (k == 2) foreach (var s in A(-1, 1)) f.b(s * .55 - .03, y1 + .06, c0 + .4, s * .55 + .03, y1 + .16, c1 - .5, "#c9d0d6");
    if (k == 3) { f.b(-.5, y1 + .05, -.55, .5, y1 + .42, -.35, "#fffaf0"); f.signe(-.48, y1 + .08, .48, y1 + .39, -.34, uv("enseigne")); f.a(0, 0, -.9, Math.PI, () => f.signe(-.48, y1 + .08, .48, y1 + .39, .34 - .69, uv("enseigne"))); }
    return f;
  }
  public static Forme camion() { var f = new Forme(); f.b(-1, .4, -2.9, 1, 2.75, 1, "#fbf3e2", 0, .06); f.b(-1.02, .4, -2.92, 1.02, .75, 1.02, "#f4b63f"); foreach (var s in A(-1, 1)) f.a(s * 1.02, 0, -.95, s * Math.PI / 2, () => f.signe(-1.8, 1.1, 1.8, 1.85, .01, uv("demenage"))); f.tronc(-.98, .4, 1.05, .98, 1.3, 2.75, 0, .04, "#f4b63f"); f.tronc(-.95, 1.3, 1.1, .95, 2.15, 2.65, .08, .3, "#fff", M.VITRE); f.b(-.86, 2.12, 1.15, .86, 2.26, 2.3, "#f4b63f", 0, .05); feux(f, .68, .72, -2.94, 2.76); roues(f, .92, A(-1.8, 1.9), .42); return f; }
  public static Forme tele() { var f = new Forme(); f.b(-.98, .4, -2.5, .98, 2.3, 1.1, "#ffffff", 0, .08); f.b(-1, .8, -2.52, 1, 1.05, 1.12, "#d23a4b"); foreach (var s in A(-1, 1)) f.a(s * 1, 0, -.7, s * Math.PI / 2, () => f.signe(-.9, 1.2, .9, 2, .01, uv("tele"))); f.tronc(-.96, .4, 1.1, .96, 1.2, 2.45, 0, .04, "#ffffff"); f.tronc(-.93, 1.2, 1.1, .93, 2.1, 2.3, .08, .28, "#fff", M.VITRE); f.cyl(0, 2.3, -1, .07, .07, .9, 6, FER); f.a(0, 3.3, -1, .5, () => { f.cyl(0, 0, 0, .1, .95, .35, 12, "#eef2f5"); f.boule(0, .55, 0, .08, .08, .08, "#d23a4b", 0, 0, 5, 3); }); feux(f, .68, .66, -2.54, 2.46); roues(f, .9, A(-1.5, 1.6), .4); return f; }
  public static Forme autocar() { var f = new Forme(); f.b(-1.2, .4, -5, 1.2, 1.35, 5, "#17a0a5"); f.b(-1.18, 1.35, -4.98, 1.18, 2.4, 4.98, "#fff", M.VITRE); for (double i = 0; i <= 6; i++) f.b(-1.21, 1.35, -4.95 + i * 1.64, 1.21, 2.4, -4.83 + i * 1.64, "#fff6de"); f.b(-1.2, 2.4, -5, 1.2, 2.95, 5, "#fff6de", 0, .14); foreach (var s in A(-1, 1)) f.a(s * 1.21, 0, 0, s * Math.PI / 2, () => f.signe(-2.6, .55, 2.6, 1.25, .01, uv("car"))); feux(f, .85, .75, -5.02, 5.02); roues(f, 1.08, A(-3.2, 3.3), .46); return f; }

  // ------------------------------------------------------------------ nature, mobilier, effets
  public static Forme arbre(int k) {
    var f = new Forme(); const int W = 120; f.graine = 9 + k;
    if (k == 0) { f.cyl(0, 0, 0, .2, .13, 1.7, 6, "#8a5d3b"); f.boule(0, 2.75, 0, 1.35, 1.3, 1.35, "#ffffff", M.FEUILLE, W); f.boule(.65, 2.2, .45, .85, .75, .85, "#ececec", M.FEUILLE, W, 7, 4); f.boule(-.6, 2.35, .35, .8, .75, .8, "#f4f4f4", M.FEUILLE, W, 7, 4); }
    if (k == 1) { f.cyl(0, 0, 0, .17, .12, 1.4, 6, "#94694a"); f.boule(0, 2.7, 0, 1, 1.65, 1, "#ffffff", M.FEUILLE, W); f.boule(.2, 1.9, .3, .85, .8, .8, "#e8e8e8", M.FEUILLE, W, 7, 4); }
    if (k == 2) { f.cyl(0, 0, 0, .18, .14, .8, 6, "#7a5136"); for (double i = 0; i < 4; i++) f.cyl(0, .7 + i * .88, 0, 1.28 - i * .27, .12, 1.35, 8, ((Rvb)"#5f9f74").Nuance(.8 + i * .09), 0); }
    if (k == 3) { f.boule(0, .42, 0, .62, .52, .55, "#ffffff", M.FEUILLE, 40, 7, 4); f.boule(.42, .3, .15, .4, .34, .4, "#e6e6e6", M.FEUILLE, 40, 6, 3); }
    if (k == 4) { f.cyl(0, 0, 0, .13, .1, 1, 6, "#94694a"); f.boule(0, 1.55, 0, .68, .72, .68, "#ffffff", M.FEUILLE, 40); }
    if (k == 5) { f.cyl(0, 0, 0, .16, .12, 1.5, 6, "#7d5b41"); f.boule(0, 2.5, 0, 1.15, 1, 1.15, "#ffffff", M.T0, 0); f.boule(.5, 2.1, .4, .75, .65, .7, "#f1f1f1", M.T0, 0, 7, 4); f.boule(-.5, 2.2, .35, .7, .6, .7, "#fafafa", M.T0, 0, 7, 4); }
    if (k == 6) { f.cyl(0, 0, 0, .15, .1, 1.1, 6, "#6d4a33"); for (double i = 0; i < 6; i++) f.cyl(0, .8 + i * .78, 0, 1.02 - i * .145, .1, 1.15, 7, ((Rvb)"#4c8a68").Nuance(.8 + i * .07), 0); }
    if (k == 7) { f.cyl(0, 0, 0, .27, .18, 1.5, 7, "#7c5638"); f.boule(0, 2.5, 0, 1.3, 1, 1.25, "#ffffff", M.FEUILLE, W); foreach (var (x, y, z, r, c) in new[] { (1.0, 2.35, .25, .85, "#ededed"), (-1, 2.3, .2, .9, "#e4e4e4"), (.1, 3.25, -.2, .95, "#f8f8f8"), (.15, 2.05, .85, .75, "#dedede") }) f.boule(x, y, z, r, r * .8, r, c, M.FEUILLE, W, 7, 4); }
    return f;
  }
  public static readonly Dictionary<string, Func<Forme>> petits = new Dictionary<string, Func<Forme>> {
    ["lampadaire"] = () => { var f = new Forme(); f.cyl(0, 0, 0, .16, .1, .35, 7, FER); f.cyl(0, .35, 0, .055, .045, 2.9, 6, FER); f.b(-.45, 3.2, -.03, .45, 3.26, .03, FER); foreach (var s in A(-1, 1)) { f.boule(s * .45, 3.02, 0, .17, .2, .17, "#fff0c4", M.LAMPE, 0, 7, 5); f.cyl(s * .45, 3.18, 0, .2, .03, .16, 7, FER); } return f; },
    ["banc"] = () => { var f = new Forme(); foreach (var x in A(-.65, .65)) f.b(x - .05, 0, -.2, x + .05, .42, .2, FER); for (double i = 0; i < 3; i++) f.b(-.85, .42, -.2 + i * .14, .85, .47, -.1 + i * .14, BOIS); f.b(-.85, .62, -.26, .85, .88, -.21, BOIS); foreach (var x in A(-.65, .65)) f.b(x - .03, .4, -.27, x + .03, .87, -.22, FER); return f; },
    ["bac"] = () => { var f = new Forme(); f.b(-.75, 0, -.32, .75, .45, .32, "#fffaf0", 0, .05); for (double i = 0; i < 5; i++) { f.boule(-.56 + i * .28, .56, (i % 2) * .14 - .07, .2, .2, .2, "#ffffff", M.FEUILLE, 10, 5, 3); f.boule(-.56 + i * .28, .74, (i % 2) * .16 - .08, .12, .1, .12, L("#ef4d6b", "#ffcf3f", "#ffffff")[(int)(i % 3)], 0, 0, 5, 3); } return f; },
    ["fanions"] = () => { var f = new Forme(); foreach (var x in A(-3, 3)) f.cyl(x, 0, 0, .06, .05, 3.5, 6, "#fffaf0"); string[] C = L("#ef4d6b", "#ffcf3f", "#2eb3a8", "#5b8de0"); for (double i = 0; i < 12; i++) { double x = -2.75 + i * .5, y = 3.4 - Math.Sin((i + .5) / 12 * Math.PI) * .6; f.tri(A(x - .19, y, 0), A(x + .19, y, 0), A(x, y - .42, 0), A(0, .2, 1), C[(int)(i % 4)], 0); } return f; },
    ["statue"] = () => { var f = new Forme(); f.b(-.55, 0, -.55, .55, .9, .55, PIERRE, 0, .08); f.cyl(0, .9, 0, .16, .13, .7, 7, OR); f.boule(0, 2.05, 0, .5, .5, .14, OR, 0, 0, 10, 6); f.b(-.1, 1.2, -.08, .1, 1.7, .08, OR); return f; },
    ["fontaine"] = () => { var f = new Forme(); f.cyl(0, 0, 0, 2.3, 2.3, .45, 18, PIERRE); f.disque(0, .47, 0, 2.05, 2.05, 18, "#4bb9d2", M.EAU); f.cyl(0, .4, 0, .4, .25, 1.1, 9, PIERRE); f.cyl(0, 1.4, 0, .4, 1.05, .28, 12, PIERRE); f.disque(0, 1.7, 0, .92, .92, 12, "#4bb9d2", M.EAU); f.cyl(0, 1.6, 0, .13, .09, .7, 7, PIERRE); f.boule(0, 2.45, 0, .3, .34, .3, "#d9f4fb", 0, 0, 7, 5); return f; },
    ["poteau"] = () => { var f = new Forme(); f.b(-.05, 0, -.05, .05, 1.95, .05, "#8a5a35"); f.b(-.62, 1.08, -.04, .62, 1.86, .04, "#8a5a35"); f.signe(-.6, 1.1, .6, 1.84, .06, uv("vendre")); return f; },
    ["poteauVendu"] = () => { var f = new Forme(); f.b(-.05, 0, -.05, .05, 1.95, .05, "#8a5a35"); f.b(-.62, 1.08, -.04, .62, 1.86, .04, "#8a5a35"); f.signe(-.6, 1.1, .6, 1.84, .06, uv("vendu")); return f; },
    ["banniere"] = () => { var f = new Forme(); f.b(-.95, 0, -.03, .95, .8, .03, "#fffaf0"); f.signe(-.93, .02, .93, .78, .045, uv("vendre")); return f; },
    ["banniereVendu"] = () => { var f = new Forme(); f.b(-.95, 0, -.03, .95, .8, .03, "#fffaf0"); f.signe(-.93, .02, .93, .78, .045, uv("vendu")); return f; },
    ["parking"] = () => { var f = new Forme(); f.cyl(0, 0, 0, .07, .06, 2.4, 6, FER); f.b(-.5, 2.1, -.05, .5, 3.1, .05, "#ffffff"); f.signe(-.46, 2.14, .46, 3.06, .08, uv("parking")); return f; },
    ["barriere"] = () => { var f = new Forme(); f.b(-.18, 0, -.18, .18, 1, .18, "#ffffff", M.MARQUE); f.a(0, .85, 0, 0, () => { for (double i = 0; i < 6; i++) f.b(.18 + i * .5, -.05, -.05, .68 + i * .5, .05, .05, i % 2 != 0 ? "#ffffff" : "#e8503a"); }); return f; },
    ["carton"] = () => { var f = new Forme(); f.b(-.3, 0, -.25, .3, .45, .25, "#c9935a"); f.b(-.05, .45, -.25, .05, .46, .25, "#f0dcb4"); return f; },
    ["confetti"] = () => { var f = new Forme(); f.b(-.09, -.09, -.02, .09, .09, .02, "#ffffff", M.T0); return f; },
    ["piece"] = () => { var f = new Forme(); f.a(0, 0, 0, 0, () => { const int K = 12; for (double i = 0; i < K; i++) { double a = i / (double)K * 6.2832, b = (i + 1) / (double)K * 6.2832; foreach (var s in A(1, -1)) f.tri(A(0, 0, s * .05), A(Math.Cos(a) * .3, Math.Sin(a) * .3, s * .05), A(Math.Cos(b) * .3, Math.Sin(b) * .3, s * .05), A(0, 0, s), "#ffcf3f", M.LAMPE); f.face(A(Math.Cos(a) * .3, Math.Sin(a) * .3, .05), A(Math.Cos(b) * .3, Math.Sin(b) * .3, .05), A(Math.Cos(b) * .3, Math.Sin(b) * .3, -.05), A(Math.Cos(a) * .3, Math.Sin(a) * .3, -.05), A(Math.Cos(a), Math.Sin(a), 0), "#d9962a"); } }); return f; },
    ["coeur"] = () => { var f = new Forme(); var p = new List<double[]>(); for (double i = 0; i < 22; i++) { double t = i / 22 * 6.2832; p.Add(A(.02 * 16 * Math.Pow(Math.Sin(t), 3), .02 * (13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t)))); } for (int i = 0; i < 22; i++) { double[] a = p[i], b = p[(i + 1) % 22]; f.tri(A(0, 0, .06), A(a[0], a[1], .06), A(b[0], b[1], .06), A(0, .2, 1), "#ff4d6d", M.LAMPE); } return f; },
    ["fumee"] = () => { var f = new Forme(); f.boule(0, 0, 0, .5, .45, .5, "#f1ece4", 0, 0, 7, 4); return f; },
    ["portiere"] = () => { var f = new Forme(); f.b(0, -.3, -.06, .92, .28, .02, "#ffffff", M.T0); f.b(.1, .28, -.045, .86, .78, .005, "#ffffff", M.VITRE); f.b(.06, -.26, -.09, .88, .24, -.06, "#4a4f57"); return f; },
    ["rochers"] = () => { var f = new Forme(); foreach (var (x, z, r, h, c) in new[] { (0.0, 0.0, .95, .8, "#b9b5aa"), (1.15, .35, .6, .48, "#a5a196"), (-.9, .5, .68, .5, "#c8c4b8"), (.35, .95, .42, .3, "#d2cec2"), (-.35, -.9, .55, .55, "#a9a599") }) f.boule(x, h * .32, z, r, h, r * .85, c, 0, 1, 7, 4); f.boule(-.05, .75, -.05, .45, .2, .36, "#8fb06a", 0, 1, 6, 3); foreach (var (x, z) in T(A(1.7, -.3), A(-1.55, -.2), A(-.3, 1.5))) f.boule(x, .2, z, .32, .3, .3, "#e6e6e6", M.FEUILLE, 30, 6, 3); return f; },
    ["canard"] = () => { var f = new Forme(); f.boule(0, .12, 0, .2, .16, .32, "#fffdf5", 0, 0, 7, 4); f.boule(0, .42, .24, .12, .12, .13, "#fffdf5", 0, 0, 6, 4); f.b(-.05, .38, .34, .05, .43, .46, "#f29a2e"); return f; },
    ["velo"] = () => { var f = new Forme(); roues(f, .0, A(-.5, .5), .32); f.b(-.03, .55, -.4, .03, .62, .45, "#e8503a"); f.b(-.22, .85, .38, .22, .9, .43, FER); f.b(-.09, .78, -.4, .09, .84, -.15, FER); return f; },
  };
  }
}
