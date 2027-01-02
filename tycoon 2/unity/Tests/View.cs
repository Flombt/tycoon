using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Vallee
{
    // Chaque maillage, puis chaque instance de plusieurs centaines d'images, résumés par une empreinte.
    // Témoin JavaScript : Tests/vue.js. Les deux textes doivent être identiques.
    static class View
    {
        static readonly StringBuilder text = new StringBuilder();
        static void Print(string s) => text.Append(s).Append('\n');
        static uint Hash(byte[] b)
        {
            uint h = 2166136261;
            for (int i = 0; i < b.Length; i += 4) h = unchecked((h ^ BitConverter.ToUInt32(b, i)) * 16777619);
            return h;
        }
        static uint Hash(float[] f, int n) { var b = new byte[n * 4]; Buffer.BlockCopy(f, 0, b, 0, n * 4); return Hash(b); }
        static uint Hash(List<double> d) { var f = new float[d.Count]; for (int i = 0; i < f.Length; i++) f[i] = (float)d[i]; return Hash(f, f.Length); }

        sealed class Engine : IEngine
        {
            readonly HashSet<string> meshes = new HashSet<string>();
            public bool show;
            public bool Has(string mesh) => meshes.Contains(mesh);
            public void Upload(string name, Model m) { meshes.Add(name); Print("maillage " + name + " " + m.v.Count / 10 + " " + Hash(m.Pack())); }
            public void Render(Look v, Sun sun, List<Batch> list, Batch halos, double time, int flakes, double pixel)
            {
                if (!show) return;
                foreach (var b in list) Print(b.mesh + " " + b.n + " " + (b.shadow ? "true" : "false") + " " + Hash(b.data, b.n * Batch.SIZE));
                Print("halos " + halos.n + " " + Hash(halos.data, halos.n * Batch.SIZE));
                var d = new List<double>();
                foreach (var p in new[] { v.right, v.up, v.forward, v.center }) { d.Add(p.x); d.Add(p.y); d.Add(p.z); }
                d.Add(v.halfX); d.Add(v.halfY); d.Add(v.pitch);
                foreach (var a in new[] { sun.dir, sun.color, sun.sky, sun.bounce, sun.clear }) d.AddRange(a);
                d.Add(sun.night);
                Print("vue " + Hash(d));
            }
        }
        static void Play(Engine e, CameraRig cam, Session s, int seconds, bool buys, bool still, bool gift)
        {
            var site = s.site;
            var w = new World(e, s);
            cam.Resize(486, 864); cam.Home();
            for (int k = 0; k < seconds * 30; k++)
            {
                s.Step();
                if (buys && k % 60 == 0)
                {
                    string kind = new[] { "parking", "zone", "level", "level", "speed" }[(int)Math.Floor(s.Random() * 5)];
                    int i = kind == "zone" ? s.state.zones : kind == "parking" ? 0 : (int)Math.Floor(s.Random() * site.facilities.Count);
                    var q = s.Quote(kind, i);
                    s.state.coins += 400;
                    if (q.Open) s.Buy(q);
                }
                if (k == 200) cam.Pan(120, 77);
                if (k == 260) cam.Zoom(1.3, 100, 500);
                if (k == 330) cam.Frame(12, 9, 14, .4, .1);
                if (k == 420) cam.GoHome();
                cam.bounds = w.bounds; cam.Update(1 / 30.0, still);
                e.show = k % 20 == 0;
                w.Frame(1 / 30.0, cam, .37, still, 0, 1, gift);
                if (!e.show) continue;
                var d = new List<double>();
                foreach (var o in w.dials) { d.Add(o.x); d.Add(o.y); d.Add(o.z); d.Add(o.t); d.Add(o.big ? 1 : 0); }
                Print("cadrans " + w.dials.Count + " " + Hash(d));
                var hits = new List<string>();
                for (int y = 20; y < 864; y += 60) for (int x = 20; x < 486; x += 60) { var h = w.Pick(cam, x, y); hits.Add(h == null ? "-" : h.kind + (h.index < 0 ? "" : h.index.ToString())); }
                Print("touches " + string.Join(" ", hits));
            }
        }
        public static int Run(string folder)
        {
            var e = new Engine();
            var site = SiteMap.Make();
            var cam = new CameraRig();
            foreach (var f in site.facilities) for (int l = 1; l <= f.levels.Length; l++) e.Upload(f.id + "-" + l, Models.Building(f, l));
            foreach (string n in new[] { "Chez Noël", "Là-haut sur la montagne", "ÇA VA, L’Île d'Œuvre ?", "Ñandú & Ø 12!" }) e.Upload("nom-" + n.Length, Models.Name(n));
            var a = new Session(site);
            a.state.seed = 77;
            Play(e, cam, a, 900, true, false, true);
            Play(e, cam, Session.Complete(site, 240), 120, false, false, false);
            var c = Session.Complete(site, 60);
            c.state.wallet.queue = 50;
            Play(e, cam, c, 90, false, true, true);
            File.WriteAllText(Path.Combine(folder, "vue.cs.txt"), text.ToString());
            Console.WriteLine("vue.cs.txt écrit");
            return 0;
        }
    }
}
