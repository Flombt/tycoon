// Les objets mobiles : port de js/view/models.js. Voitures montées pièce par pièce, personnages, bras robots, véhicules de service.
// Repère d'un objet : x vers l'avant, y vers le haut, posé au sol.
using System;
using System.Linq;
using UnityEngine;

namespace Usine
{
    public sealed class Models
    {
        const string Dark = "#2b3440", Metal = "#aeb8c2", Steel = "#7f8b98", Chrome = "#e4ebf1", Gold = "#ffc233";
        static Color[] Tones(params string[] l) => l.Select(Tone.Rgb).ToArray();

        // Douze teintes, choisies à la peinture. Avant : tôle nue.
        public static readonly Color[] Hues = Tones("#e5383b", "#f77f00", "#ffd23f", "#6bbf3b", "#12a89d", "#2f80ed", "#1c3f94", "#8e4ec6", "#f06ba8", "#f6f4ec", "#4a5361", "#b8322a");
        public static readonly Color Raw = Tone.Rgb("#a9b4bf");

        // Citadine, coupé, baroudeur : même châssis, trois silhouettes.
        sealed class Look { public (double x, double y)[] hull; public double[] cabin; public (double x, double y, double z) light, tail; }
        static readonly Look[] Looks =
        {
            new Look { hull = new[] { (-.98, .22), (-1.02, .42), (-.97, .64), (-.6, .70), (.3, .68), (.78, .60), (1.0, .48), (1.04, .3), (1.0, .2), (-.92, .17) },
                cabin = new[] { -.24, .66, 1.2, .96, .4, .82, .74, -.05 }, light = (1.0, .46, .33), tail = (-1.0, .52, .36) },
            new Look { hull = new[] { (-1.02, .2), (-1.06, .44), (-1.0, .62), (-.55, .60), (.25, .55), (.82, .46), (1.05, .36), (1.07, .24), (1.0, .17), (-.96, .15) },
                cabin = new[] { -.22, .56, 1.12, .92, .33, .62, .66, -.08 }, light = (1.0, .38, .36), tail = (-1.04, .5, .36) },
            new Look { hull = new[] { (-1.0, .26), (-1.04, .5), (-1.0, .78), (-.6, .81), (.32, .79), (.84, .74), (1.0, .6), (1.05, .38), (1.0, .24), (-.94, .21) },
                cabin = new[] { -.3, .78, 1.36, .98, .42, 1.14, .84, -.03 }, light = (1.02, .58, .34), tail = (-1.03, .62, .37) }
        };
        static readonly int[] Sides = { -1, 1 };

        sealed class CarParts { public Piece frame, wheels, rims, kart, engine, hull, glass, roof, seats, lights, trim, aero, stripes; }
        readonly CarParts[] cars;
        public readonly Piece torso, head, hair, longHair, helmet, leg, bag, armBase, armLow, armHigh, motor, cable, seat, pane, fan, puff, chip, scan, truck, coach, mast, jib, crate, cone;
        public readonly Piece[] trees, lightTrees; public readonly Piece rotor;
        readonly Gl gl;

        CarParts Car(Look look)
        {
            var o = new CarParts(); const double wheel = .215, axle = .62;
            Shape Wheels(string rim)
            {
                var m = new Shape();
                foreach (double x in new[] { -axle, axle }) foreach (int s in Sides)
                {
                    m.Paint("#232a33").Roll(x, wheel, s * .455, wheel, .17);
                    m.Paint(rim, gloss: 1).Roll(x, wheel, s * .535, wheel * .62, .02);
                    m.Paint("#232a33").Roll(x, wheel, s * .54, wheel * .2, .025);
                }
                return m;
            }
            var frame = new Shape().Paint(Dark).Box(0, .14, 0, 1.86, .1, .5, .03).Paint(Steel, gloss: .5);
            foreach (int s in Sides) frame.Box(0, .2, s * .24, 1.9, .07, .08, .02);
            foreach (double x in new[] { -axle, axle }) frame.Box(x, .18, 0, .1, .07, .84, .02);
            o.frame = gl.Upload(frame); o.wheels = gl.Upload(Wheels("#c9d2da")); o.rims = gl.Upload(Wheels(Gold));
            // Avant la caisse : la voiturette roule déjà.
            o.kart = gl.Upload(new Shape().Paint("#e2574c").Box(-.3, .24, 0, .42, .1, .44, .04).Box(-.52, .28, 0, .1, .42, .44, .04).Paint(Dark).Beam((.28, .3, 0), (.08, .56, 0), .05).Box(.06, .52, 0, .06, .05, .3, .02).Paint("#f0a02e").Box(.92, .16, 0, .1, .14, .7, .04).Box(-.95, .16, 0, .08, .14, .7, .03));
            o.engine = gl.Upload(new Shape().Paint(Metal, gloss: 1).Box(.62, .26, 0, .42, .26, .42, .05).Paint("#e07b2a", gloss: .6).Box(.62, .5, .09, .4, .08, .1, .03).Box(.62, .5, -.09, .4, .08, .1, .03).Paint(Dark).Roll(.36, .4, 0, .11, .06, 'x', 10));

            var hull = new Shape().Paint((string)null, tint: 1, gloss: 1).Extrude(look.hull, .5, .075, 0, true);
            hull.Paint("#20262e");
            foreach (double x in new[] { -axle, axle }) foreach (int e in Sides) hull.Roll(x, wheel + .02, e * .47, wheel + .05, .07);   // passages de roue
            var c = look.cabin;
            hull.Box(c[0], c[1] - .02, 0, c[2] * .94, .06, c[3] * .84, .02);                                                              // habitacle ouvert
            o.hull = gl.Upload(hull);
            var seats = new Shape();
            foreach (double x in new[] { .12, -.42 }) foreach (double z in new[] { -.2, .2 }) seats.Paint("#b8743f").Box(c[0] + x, c[1] + .02, z, .26, .09, .28, .04).Box(c[0] + x - .14, c[1] + .04, z, .09, .3, .28, .04);
            seats.Paint(Dark).Box(c[0] + .42, c[1] + .06, -.2, .04, .14, .2, .02);
            o.seats = gl.Upload(seats);
            double y = c[1], h = c[4];
            o.glass = gl.Upload(new Shape().Paint("#27455c", gloss: 1).Frustum(c[0], y, 0, c[2], c[3], h, c[5], c[6], c[7]));
            var roof = new Shape().Paint((string)null, tint: 1, gloss: 1).Box(c[0] + c[7], y + h - .02, 0, c[5] * 1.05, .075, c[6] * 1.05, .035);
            foreach (int s in Sides)
            {
                double zb = s * c[3] / 2 * .995, zt = s * c[6] / 2 * 1.0, x = c[0];
                roof.Beam((x - .06, y, zb), (x - .06 + c[7], y + h, zt), .06);
            }
            o.roof = gl.Upload(roof);
            var (lx, ly, lz) = look.light; var (tx, ty, tz) = look.tail;
            var lights = new Shape();
            foreach (int s in Sides) { lights.Paint("#fff6cf", glow: .55).Box(lx, ly - .055, s * lz, .07, .11, .19, .03); lights.Paint("#ff3b30", glow: .4).Box(tx, ty - .05, s * tz, .06, .1, .16, .025); }
            o.lights = gl.Upload(lights);
            var trim = new Shape().Paint(Chrome, gloss: 1).Box(1.05, .19, 0, .07, .09, .86, .03).Box(-1.05, .2, 0, .07, .09, .86, .03).Paint("#fffdf4").Box(1.095, .2, 0, .02, .08, .26, .008).Paint("#1f2731").Box(lx + .03, ly - .07, 0, .05, .1, .34, .02);
            foreach (int s in Sides) trim.Paint((string)null, tint: 1, gloss: 1).Box(c[0] + c[2] * .43, c[1] + .06, s * .54, .09, .09, .1, .03);
            o.trim = gl.Upload(trim);
            var back = look.hull[2];
            var aero = new Shape().Paint((string)null, tint: 1, gloss: 1).Box(back.x + .08, back.y + .2, 0, .22, .045, .96, .02).Paint("#20262e").Box(back.x + .1, back.y - .02, .3, .08, .23, .05, .015).Box(back.x + .1, back.y - .02, -.3, .08, .23, .05, .015);
            foreach (int s in Sides) aero.Box(0, .15, s * .5, .86, .07, .07, .02);
            o.aero = gl.Upload(aero);
            // Bandes de course, posées sur le capot, le toit et le coffre.
            double Up(double x)
            {
                var p = look.hull;
                for (int k = 2; k < 6; k++) if (x >= p[k].x && x <= p[k + 1].x) { double t = (x - p[k].x) / (p[k + 1].x - p[k].x); return p[k].y + (p[k + 1].y - p[k].y) * t; }
                return p[5].y;
            }
            var stripes = new Shape().Paint("#fffdf4", gloss: .6);
            foreach (double s in new[] { -.13, .13 })
            {
                double x0 = c[0] + c[2] / 2 - .02, x1 = .97; const int n = 5;
                for (int k = 0; k < n; k++) { double a = x0 + (x1 - x0) * k / n, b = x0 + (x1 - x0) * (k + 1) / n; stripes.Flat((a, Up(a) + .012, s - .06), (b, Up(b) + .012, s - .06), (b, Up(b) + .012, s + .06), (a, Up(a) + .012, s + .06)); }
                stripes.Box(c[0] + c[7], y + h + .05, s, c[5] * .98, .014, .12, .004);
            }
            o.stripes = gl.Upload(stripes);
            return o;
        }

        static Shape Tinted(double gloss = 0) => new Shape().Paint((string)null, tint: 1, gloss: gloss);

        public Models(Gl gl)
        {
            this.gl = gl;
            cars = Looks.Select(Car).ToArray();

            // Personnages : trois volumes et deux jambes, lisibles à trente pixels.
            torso = gl.Upload(Tinted().Cylinder(0, .3, 0, .155, .36, 10, .115, false).Sphere(0, .66, 0, .115, .05, 10).Cylinder(.02, .36, .17, .05, .27, 6, .045).Cylinder(.02, .36, -.17, .05, .27, 6, .045));
            head = gl.Upload(Tinted().Sphere(0, .86, 0, .165, .17, 12).Paint("#2a2f38").Sphere(.152, .88, .055, .02, .028, 6).Sphere(.152, .88, -.055, .02, .028, 6));
            hair = gl.Upload(Tinted().Sphere(-.022, .885, 0, .178, .165, 12, 0, 1.6).Box(-.125, .8, 0, .1, .12, .26, .04));
            longHair = gl.Upload(Tinted().Box(-.09, .6, 0, .15, .34, .3, .06));
            helmet = gl.Upload(Tinted(.7).Sphere(-.01, .9, 0, .188, .17, 12, 0, 1.55).Box(.12, .9, 0, .16, .03, .26, .012));
            leg = gl.Upload(Tinted().Box(0, .04, 0, .1, .3, .1, .03).Paint("#39424e").Box(.025, 0, 0, .17, .07, .11, .025));
            bag = gl.Upload(Tinted().Box(-.17, .4, 0, .12, .26, .22, .05));

            // Bras robot en trois segments : base, bras, avant-bras avec outil.
            armBase = gl.Upload(new Shape().Paint(Dark).Cylinder(0, 0, 0, .26, .1, 14).Paint((string)null, tint: 1, gloss: .5).Cylinder(0, .1, 0, .2, .26, 14, .16).Roll(0, .42, 0, .15, .28, 'z', 12));
            armLow = gl.Upload(Tinted(.5).Box(0, -.05, 0, .16, 1.0, .16, .05).Paint(Dark).Roll(0, .92, 0, .11, .24, 'z', 12));
            armHigh = gl.Upload(Tinted(.5).Box(.36, -.065, 0, .8, .13, .13, .045).Paint(Dark).Box(.8, -.05, 0, .14, .1, .1, .03).Paint(Chrome, gloss: 1).Box(.9, -.02, 0, .12, .04, .04, .01));
            motor = gl.Upload(new Shape().Paint(Metal, gloss: 1).Box(0, -.3, 0, .42, .26, .42, .05).Paint("#e07b2a", gloss: .6).Box(0, -.06, .1, .4, .08, .1, .03).Box(0, -.06, -.1, .4, .08, .1, .03));
            cable = gl.Upload(new Shape().Paint("#38424e").Box(0, 0, 0, .035, 1, .035, .001));
            seat = gl.Upload(new Shape().Paint("#b8743f").Box(0, 0, 0, .3, .1, .3, .04).Box(-.15, .04, 0, .09, .34, .3, .04));
            pane = gl.Upload(new Shape().Paint("#8fd3e8", gloss: 1, glow: .1).Box(0, -.02, 0, .62, .035, .7, .01).Paint(Dark).Cylinder(0, .01, .18, .07, .06, 8).Cylinder(0, .01, -.18, .07, .06, 8));
            var f = new Shape().Paint("#eef4f8", gloss: .6);
            for (int k = 0; k < 6; k++)
            {
                double t = k / 6.0 * Math.PI * 2, c = Math.Cos(t), s = Math.Sin(t); const double q = .16;
                f.Face((0, 0, -1), (c * .1 - s * q, s * .1 + c * q, .06), (c * .1 + s * q, s * .1 - c * q, -.06), (c * .95 + s * q, s * .95 - c * q, -.06), (c * .95 - s * q, s * .95 + c * q, .06));
            }
            fan = gl.Upload(f.Paint("#ff7a45").Roll(0, 0, 0, .17, .24, 'z', 12));
            puff = gl.Upload(Tinted().Sphere(0, 0, 0, .5, .5, 8));
            chip = gl.Upload(new Shape().Paint((string)null, tint: 1, glow: .25).Box(0, -.5, 0, 1, 1, 1, .1));
            scan = gl.Upload(new Shape().Paint((string)null, tint: 1, glow: 1).Box(0, 0, 0, .05, 1, .05, .01));

            // Camion porte-voitures, car de clients, grue de chantier.
            var tr = new Shape().Paint("#0f7f78", gloss: .8).Box(2.6, .45, 0, 1.3, 1.5, 1.5, .16).Paint("#27455c", gloss: 1).Box(2.95, 1.15, 0, .7, .6, 1.52, .08).Paint("#fff9ec").Box(2.6, 1.9, 0, 1.1, .1, 1.36, .05).Paint(Dark).Box(0, .4, 0, 6, .16, 1.2, .05).Paint("#e9eef2").Box(-.7, .62, 0, 4.7, .1, 1.5, .04).Box(-.7, 1.98, 0, 4.7, .1, 1.5, .04);
            foreach (double x in new[] { -3, -.7, 1.55 }) foreach (int s in Sides) tr.Paint("#ffbe2e").Box(x, .66, s * .72, .1, 1.4, .08, .02);
            foreach (double x in new[] { -2.4, -1.7, 1.6, 2.7 }) foreach (int s in Sides) tr.Paint("#232a33").Roll(x, .34, s * .66, .34, .24).Paint("#dfe6ec").Roll(x, .34, s * .785, .18, .02);
            truck = gl.Upload(tr.Paint("#fff6cf", glow: .6).Box(3.27, .62, .5, .06, .16, .22, .03).Box(3.27, .62, -.5, .06, .16, .22, .03));
            var co = new Shape().Paint("#fff4dc", gloss: .8).Box(0, .34, 0, 6, 1.55, 1.7, .2).Paint("#ff9f2e", gloss: .8).Box(0, .5, 0, 6.03, .4, 1.73, .1).Paint("#27455c", gloss: 1).Box(-.1, 1.12, 0, 5.4, .55, 1.73, .06).Box(2.9, .98, 0, .24, .72, 1.5, .08).Paint("#fff4dc");
            for (int k = -2; k <= 2; k++) co.Box(k * 1.05, 1.1, 0, .09, .6, 1.75, .02);
            co.Paint("#ff9f2e").Box(-.4, 1.86, 0, 3, .14, 1.1, .06);
            foreach (double x in new[] { -1.9, 1.9 }) foreach (int s in Sides) co.Paint("#232a33").Roll(x, .36, s * .76, .36, .24).Paint("#dfe6ec").Roll(x, .36, s * .885, .19, .02);
            coach = gl.Upload(co.Paint("#fff6cf", glow: .6).Box(3.0, .6, .6, .06, .16, .22, .03).Box(3.0, .6, -.6, .06, .16, .22, .03));
            var ma = new Shape().Paint("#ffb52e");
            for (int y = 0; y < 6; y++) foreach (int a in Sides) ma.Beam((a * .2, y, a * .2), (-a * .2, y + 1, a * .2), .07);
            foreach (var (a, b) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) ma.Box(a * .2, 0, b * .2, .08, 6.2, .08, .01);
            mast = gl.Upload(ma.Paint("#7a8591").Box(0, 0, 0, 1.3, .3, 1.3, .08));
            var ji = new Shape().Paint("#ffb52e").Box(1.4, 0, 0, 5.4, .16, .16, .02).Box(1.4, .36, 0, 5.2, .08, .08, .01).Paint("#7a8591").Box(-1.1, -.24, 0, .7, .5, .46, .06).Paint("#fff9ec").Box(.1, -.5, .32, .5, .6, .36, .05);
            for (int k = 0; k < 9; k++) ji.Paint("#ffb52e").Beam((-1 + k * .58, .06, 0), (-.7 + k * .58, .4, 0), .05);
            jib = gl.Upload(ji);
            crate = gl.Upload(new Shape().Paint("#c78b4b").Box(0, 0, 0, .8, .55, .8, .05).Paint("#a56d33").Box(0, .2, 0, .84, .1, .84, .02));
            cone = gl.Upload(new Shape().Paint("#ff7a2e").Box(0, 0, 0, .34, .05, .34, .02).Cylinder(0, .05, 0, .12, .36, 10, .035).Paint("#ffffff").Cylinder(0, .19, 0, .088, .08, 10, .07, false));

            // Arbres et buissons.
            // De loin, les mêmes en plus simple : personne ne compte leurs facettes.
            Piece[] Grow(int n)
            {
                Shape Leafy(string trunk, string a, string b, double h, double r = .74, double ry = .72) => new Shape().Paint(trunk).Cylinder(0, 0, 0, .13, h * .5, 7, .09, false).Paint(a, sway: .5).Sphere(0, h * .72, 0, r, ry, n).Paint(b, sway: .8).Sphere(.18, h * .72 + ry * .7, -.1, r * .7, ry * .7, n - 1);
                Shape Fir(string a, string b, double h) => new Shape().Paint("#8a5a3a").Cylinder(0, 0, 0, .12, .6, 7, .1, false).Paint(a, sway: .3).Cylinder(0, .45, 0, .78, .95 * h, n, .3, false).Cylinder(0, .45 + .6 * h, 0, .62, .9 * h, n, .18, false).Paint(b, sway: .5).Cylinder(0, .45 + 1.2 * h, 0, .45, .95 * h, n, 0, false);
                var birch = Leafy("#f1efe6", "#9ccc52", "#b7dd6b", 2.5, .62, .86).Paint("#5a5f63"); for (int k = 0; k < 3; k++) birch.Cylinder(0, .3 + k * .32, 0, .125, .06, 7, .122, false);
                return new[]
                {
                    Leafy("#8a5a3a", "#4fae52", "#66c25f", 1.9), Leafy("#8a5a3a", "#3d9c5a", "#55b56b", 2.4), Fir("#2f8f5b", "#3da56b", 1),
                    new Shape().Paint("#5dba5a", sway: .2).Sphere(0, .22, 0, .5, .36, n).Paint("#74cb68", sway: .3).Sphere(.3, .2, .16, .32, .28, n - 1),
                    birch, new Shape().Paint("#7a5236").Cylinder(0, 0, 0, .12, .7, 7, .1, false).Paint("#4c9a48", sway: .4).Sphere(0, 1.75, 0, .46, 1.35, n).Paint("#62b055", sway: .6).Sphere(.06, 2.35, -.05, .34, .95, n - 1),
                    Leafy("#7a5236", "#f2a7bd", "#f9c3d2", 1.8, .8, .66), Leafy("#7a5236", "#e9a94a", "#f3c266", 2.0),
                    new Shape().Paint("#a7afb3").Sphere(0, 0, 0, .6, .45, 7), Fir("#257a52", "#2f8f5b", 1.45)
                }.Select(gl.Upload).ToArray();
            }
            trees = Grow(10); lightTrees = Grow(7);
            var ro = new Shape().Paint("#f4f6f5"); for (int k = 0; k < 3; k++) { double a = k * Math.PI * 2 / 3; ro.Beam((0, 0, 0), (Math.Cos(a) * 4.6, Math.Sin(a) * 4.6, 0), .24); }
            rotor = gl.Upload(ro.Paint("#e5744c").Roll(0, 0, -.1, .34, .4, 'z', 12));
        }

        // Dessine une voiture dans son état exact : un bit par station franchie.
        public void DrawCar(int look, int hue, int parts, double x, double y, double z, double dx, double dz, double s = 1)
        {
            var g = cars[look]; int p = parts; Color tint = (p & 8) != 0 ? Hues[hue] : Raw;
            void Put(Piece k, Color? t = null) => gl.Put(k, x, y, z, dx, dz, t, s);
            Put(g.frame); Put((p & 512) != 0 ? g.rims : g.wheels);
            if ((p & 4) == 0) { Put(g.kart); if ((p & 2) != 0) Put(g.engine); return; }
            Put(g.hull, tint);
            if ((p & 32) != 0) { Put(g.glass); Put(g.roof, tint); } else if ((p & 16) != 0) Put(g.seats);
            if ((p & 64) != 0) Put(g.lights);
            if ((p & 128) != 0) Put(g.trim, tint);
            if ((p & 256) != 0) Put(g.aero, tint);
            if ((p & 512) != 0) Put(g.stripes);
        }

        static readonly Color[] Skin = Tones("#f6cfae", "#eab58c", "#c98a5e", "#9a623d", "#6d4329"), HairTone = Tones("#2b2320", "#5b3a26", "#8a5a33", "#d9a441", "#b8b2a7", "#a83f2c"),
            Shirt = Tones("#ff6b57", "#2f80ed", "#ffc233", "#3fb96f", "#a35bd6", "#ff8fb1", "#17a2a2", "#f58a2c", "#f4f1e6", "#3c4a63"), Pants = Tones("#35506f", "#4b4f5c", "#8a6b4f", "#2f3a48", "#5a7bb0");

        // look : graine d'apparence. step : distance parcourue, pour le pas.
        public void DrawPerson(int look, double x, double y, double z, double dx, double dz, double step, bool moving = false, double hop = 0, double lean = 0, bool carries = false, Color? shirt = null, Color? pants = null, Color? hat = null)
        {
            const double s = 1.12;
            double w = moving ? Math.Sin(step * 7) * .13 : 0, px = -dz * .075 * s, pz = dx * .075 * s;
            hop += moving ? Math.Abs(Math.Cos(step * 7)) * .035 : 0;
            Color legs = pants ?? Pants[look % 5], top = shirt ?? Shirt[(look >> 2) % 10];
            gl.Put(leg, x + dx * w + px, y + Math.Max(0, w) * .3, z + dz * w + pz, dx, dz, legs, s);
            gl.Put(leg, x - dx * w - px, y + Math.Max(0, -w) * .3, z - dz * w - pz, dx, dz, legs, s);
            gl.Put(torso, x, y + hop, z, dx, dz, top, s, s, lean);
            gl.Put(head, x, y + hop, z, dx, dz, Skin[(look >> 1) % 5], s, s, lean);
            if (hat != null) gl.Put(helmet, x, y + hop, z, dx, dz, hat, s, s, lean);
            else { var h = HairTone[(look >> 3) % 6]; gl.Put(hair, x, y + hop, z, dx, dz, h, s, s, lean); if (look % 3 == 0) gl.Put(longHair, x, y + hop, z, dx, dz, h, s, s, lean); }
            if (carries) gl.Put(bag, x, y + hop, z, dx, dz, Shirt[(look >> 5) % 10], s);
        }

        // Pose d'un bras robot : a = épaule, b = coude, en radians depuis l'horizontale. Rend la pointe de l'outil.
        public (double x, double y, double z) DrawArm(double x, double y, double z, double dx, double dz, double a, double b, Color color, double s = 1)
        {
            double sy = y + .42 * s, l = .92 * s, ex = Math.Cos(a) * l, ey = Math.Sin(a) * l, t = .95 * s;
            gl.Put(armBase, x, y, z, dx, dz, color, s);
            gl.Put(armLow, x, sy, z, dx, dz, color, s, s, a - Math.PI / 2);
            gl.Put(armHigh, x + dx * ex, sy + ey, z + dz * ex, dx, dz, color, s, s, b);
            return (x + dx * (ex + Math.Cos(b) * t), sy + ey + Math.Sin(b) * t, z + dz * (ex + Math.Cos(b) * t));
        }
    }
}
