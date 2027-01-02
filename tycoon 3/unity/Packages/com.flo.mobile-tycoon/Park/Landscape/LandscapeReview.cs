#if UNITY_EDITOR || PARK_REVIEW
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace MobileTycoon.Park
{
    // -park-landscape <folder> : plays scenario.json in the compiled game, on a throwaway save, and writes pictures,
    // costs and faults next to it. -park-former-forest runs the same scenario with the forest from before.
    public sealed class LandscapeReview : MonoBehaviour
    {
        [Serializable] sealed class Scenario { public int largeur = 972, hauteur = 1728; public Step[] etapes = Array.Empty<Step>(); }
        [Serializable] sealed class Step { public string fait, nom, id; public float x, z, l = 34, x2, z2; public int images = 6; public bool ecran; }
        [Serializable] sealed class Report { public bool termine; public List<string> defauts = new List<string>(), controles = new List<string>(); public List<Line> mesures = new List<Line>(); }
        [Serializable] sealed class Line { public string nom; public float valeur; }

        readonly Report report = new Report();
        ParkGame game;
        string folder;
        Scenario script;
        RenderTexture screen;

        public void Begin(ParkGame game, string folder)
        {
            this.game = game;
            this.folder = folder;
            Application.logMessageReceived += (text, stack, type) => { if (type != LogType.Log && type != LogType.Warning) Fault("Journal · " + text); };
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-park-save") < 0) { Fault("La revue exige -park-save, pour ne jamais toucher une vraie partie."); End(); return; }
            script = JsonUtility.FromJson<Scenario>(File.ReadAllText(Path.Combine(folder, "scenario.json")));
            screen = new RenderTexture(script.largeur, script.hauteur, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { antiAliasing = 4 };
            game.UnderReview = true;
            AudioListener.volume = 0;
            StartCoroutine(Guard(Run()));
        }

        void Fault(string text) { if (report.defauts.Count < 80 && !report.defauts.Contains(text)) report.defauts.Add(text); }
        void Value(string name, float v) => report.mesures.Add(new Line { nom = name, valeur = v });

        void End()
        {
            report.termine = report.defauts.Count == 0;
            File.WriteAllText(Path.Combine(folder, "paysage.json"), JsonUtility.ToJson(report, true));
            Application.Quit();
        }

        IEnumerator Guard(IEnumerator run)
        {
            while (true)
            {
                bool more;
                try { more = run.MoveNext(); } catch (Exception e) { Fault(e.ToString()); break; }
                if (!more) break;
                yield return run.Current;
            }
            End();
        }

        IEnumerator Run()
        {
            game.lens.targetTexture = screen;
            for (int i = 0; i < 8; i++) yield return null;
            var g = game.Session;
            g.State.reducedMotion = true;
            foreach (var s in script.etapes)
            {
                switch (s.fait)
                {
                    case "achat": yield return Buy(s.id); break;
                    case "tout": yield return Everything(-1); break;
                    case "parcelle": yield return Lot(s.l == 34 ? 52 : s.l); break;
                    case "coins": yield return Corners(s.nom); break;
                    case "vue": Aim(s.x, s.z, s.l); yield return null; yield return null; Shoot(s.nom); break;
                    case "controle": yield return null; Inspect(s.nom); break;
                    case "travelling":
                        for (int i = 0; i < s.images; i++) { float t = i / Mathf.Max(1f, s.images - 1); Aim(Mathf.Lerp(s.x, s.x2, t), Mathf.Lerp(s.z, s.z2, t), s.l); yield return null; yield return null; Shoot($"{s.nom}-{i + 1:00}"); }
                        break;
                    case "plan": Write(s.nom); break;
                    case "mesure": yield return Cost(s); break;
                    default: Fault("Étape inconnue · " + s.fait); break;
                }
            }
        }

        // The three steps below read the map of the game: the same scenario serves them all.
        IEnumerator Everything(int but)
        {
            var g = game.Session;
            for (int i = 0; i < g.Site.zones.Length; i++)
            {
                if (i >= g.State.zones) yield return Buy("zone:" + i);
                for (int f = 0; f < g.Site.facilities.Length; f++) if (f != but && g.Site.facilities[f].zone == i && !g.Raised(f)) yield return Buy(g.Site.facilities[f].id);
            }
        }

        // The largest building of the last ground, before and after its purchase, in the same frame.
        IEnumerator Lot(float width)
        {
            var g = game.Session;
            var all = g.Site.facilities;
            int k = Enumerable.Range(0, all.Length).Where(f => !g.Raised(f)).OrderByDescending(f => all[f].zone).ThenByDescending(f => all[f].width * all[f].depth).DefaultIfEmpty(-1).First();
            if (k < 0) { Fault("Plus aucun bâtiment à acheter pour l’étape « parcelle »"); yield break; }
            yield return Everything(k);
            Aim(all[k].x, all[k].z + 6, width);
            yield return null; yield return null;
            Shoot("parcelle-avant");
            Inspect("avant " + all[k].id);
            yield return Buy(all[k].id);
            Aim(all[k].x, all[k].z + 6, width);
            yield return null; yield return null;
            Shoot("parcelle-apres");
            Inspect("après " + all[k].id);
        }

        // The widest view, from the middle and from the four corners the camera can reach.
        IEnumerator Corners(string name)
        {
            var z = game.Session.Site.zones;
            float x0 = z.Min(q => q.x0), x1 = z.Max(q => q.x1), z0 = z.Min(q => q.z0), z1 = z.Max(q => q.z1), wide = Mathf.Clamp((x1 - x0) * 1.38f, 66, 128);
            foreach (var (tag, x, y) in new[] { ("centre", (x0 + x1) / 2, (z0 + z1) / 2), ("nord-ouest", x0, z1), ("nord-est", x1, z1), ("sud-ouest", x0, z0 - 20), ("sud-est", x1, z0 - 20) })
            {
                Aim(x, y, wide);
                yield return null; yield return null;
                Shoot((string.IsNullOrEmpty(name) ? "large" : name) + "-" + tag);
            }
        }

        void Aim(float x, float z, float width)
        {
            game.View.Limits = new Bounds(new Vector3(x, 0, z), Vector3.one * 900);
            game.View.Aim(new Vector3(x, 0, z), width, true);
        }

        void Shoot(string name)
        {
            game.lens.Render();
            var t = new Texture2D(screen.width, screen.height, TextureFormat.RGB24, false);
            var flat = RenderTexture.GetTemporary(screen.width, screen.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(screen, flat);
            var kept = RenderTexture.active;
            RenderTexture.active = flat;
            t.ReadPixels(new Rect(0, 0, screen.width, screen.height), 0, 0, false);
            RenderTexture.active = kept;
            RenderTexture.ReleaseTemporary(flat);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }

        IEnumerator Buy(string id)
        {
            var g = game.Session;
            long kept = g.State.coins;
            g.State.coins = 1_000_000_000;
            if (!id.StartsWith("zone:") && !id.StartsWith("parking") && !Array.Exists(g.Site.facilities, f => f.id == id)) { Fault("Bâtiment inconnu dans ce jeu · " + id); g.State.coins = kept; yield break; }
            int k = id.StartsWith("zone:") ? int.Parse(id.Substring(5)) : Array.FindIndex(g.Site.facilities, f => f.id == id);
            var offer = id.StartsWith("zone:") ? g.Quote(Upgrade.Zone, k) : id.StartsWith("parking") ? g.Quote(Upgrade.Parking, 0) : g.Quote(Upgrade.Level, k);
            if (!game.Purchase(offer)) Fault("Achat refusé · " + id);
            g.State.coins = kept;
            for (int i = 0; i < 240 * ParkSession.Hz; i++)
            {
                bool working = id.StartsWith("parking") ? g.State.parkingAt != 0 : !id.StartsWith("zone:") && g.Building(k);
                if (!working) break;
                g.Step();
                if (i % 900 == 0) yield return null;
            }
            for (int i = 0; i < 25 * ParkSession.Hz; i++) { g.Step(); game.World.Crowd.Capture(g); }
            // The ground settles in one image with reduced motion; leave it a few all the same.
            for (int i = 0; i < 5; i++) yield return null;
        }

        // Everything the eye could miss, for every plant that stands at this moment.
        readonly ParkReview.LandmarkCheck landmarkCheck = new ParkReview.LandmarkCheck();
        void Inspect(string when)
        {
            landmarkCheck.Inspect(game, Fault);
            var w = game.World.Scenery;
            if (w == null)
            {
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-park-former-forest") < 0) Fault("Aucun paysage composé : ce jeu garde l’ancienne forêt. Installer une configuration avec KIT_PAYSAGE/installer.py.");
                return;
            }
            var site = game.Session.Site;
            var ground = game.World.Land;
            if (ground.Growing || w.Moving) Fault(when + " · sol ou végétation encore en transition");
            int standing = 0, seams = 0, hidden = 0;
            float slack = 0;
            var perModel = new Dictionary<string, int>();
            for (int i = 0; i < w.plan.plants.Count; i++)
            {
                if (!w.Shown(i)) continue;
                var p = w.plan.plants[i];
                var m = w.plan.models[p.model];
                standing++;
                if (p.seam) seams++;
                perModel[m.key] = perModel.TryGetValue(m.key, out int n) ? n + 1 : 1;
                float foot = m.foot * p.size;
                string who = $"{when} · {m.key} en {p.x:0.0} / {p.z:0.0}";
                if (ground.Paved(p.x, p.z) < foot) Fault(who + " · sur un passage");
                if (ground.At(ParkGround.Layer.Soil, p.x, p.z) < 0) Fault(who + " · dans une parcelle ouverte");
                if (w.land.Road(p.x, p.z) < foot) Fault(who + " · sur la route");
                if (w.land.Patch(p.x, p.z, out _) < foot * .5f) Fault(who + " · dans un bassin");
                for (int f = 0; f < site.facilities.Length; f++)
                {
                    var q = site.facilities[f];
                    if (game.Session.Raised(f) && Mathf.Abs(p.x - q.x) < q.width * .5f + foot && Mathf.Abs(p.z - q.z) < q.depth * .5f + foot) Fault(who + " · contre " + q.id);
                }
                if (m.layer == Layer3D.Arbre)
                    for (float k = .7f; k < m.height * p.size * .9f; k += .7f) if (ground.Paved(p.x + .2f * k, p.z + k) < 0) { Fault(who + " · masque un passage"); break; }
                // Foot in the ground all around: lift the real mesh against the real relief.
                var at = w.Pose(i);
                float gap = float.MinValue, stand = m.root * .8f;
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4;
                    var low = at.MultiplyPoint3x4(new Vector3(Mathf.Cos(a) * stand, m.layer == Layer3D.Arbre ? -.3f : 0, Mathf.Sin(a) * stand));
                    gap = Mathf.Max(gap, low.y - w.land.Height(low.x, low.z));
                }
                slack = Mathf.Max(slack, gap);
                if (gap > .22f) Fault($"{who} · décollé de {gap:0.00} m");
            }
            string spread = Spread(w, ground, when);
            // Visitors under way: nobody walks through a trunk or a rock.
            foreach (var v in game.Session.Visitors)
            {
                if (!game.World.Crowd.Position(v.id, out var at)) continue;
                foreach (int i in Near(w, at.x, at.z))
                {
                    var p = w.plan.plants[i];
                    float r = w.plan.models[p.model].foot * p.size * .8f + .2f;
                    if (w.Shown(i) && (p.x - at.x) * (p.x - at.x) + (p.z - at.z) * (p.z - at.z) < r * r) hidden++;
                }
            }
            if (hidden > 0) Fault($"{when} · {hidden} visiteurs dans le décor");
            report.controles.Add($"{when} · {standing} éléments debout, dont {seams} de raccord · {perModel.Count} modèles · jeu maximal au sol {slack:0.00} m · {game.Session.Visitors.Count} visiteurs contrôlés{spread}");
        }

        // What makes a map look stamped or empty: neighbours standing in one another, one tree everywhere, a bare stretch.
        string Spread(ParkScenery w, ParkGround ground, string when)
        {
            var plan = w.plan;
            var order = Enumerable.Range(0, plan.plants.Count).Where(i => w.Shown(i) && !plan.plants[i].seam).OrderBy(i => plan.plants[i].x).ToArray();
            for (int a = 0; a < order.Length; a++)
                for (int b = a + 1; b < order.Length; b++)
                {
                    var p = plan.plants[order[a]];
                    var q = plan.plants[order[b]];
                    if (q.x - p.x > 14) break;
                    if (p.group == q.group) continue;
                    float room = plan.Room(p, q) - .02f;
                    if ((q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z) < room * room) Fault($"{when} · {plan.Model(p).key} et {plan.Model(q).key} se traversent en {p.x:0.0} / {p.z:0.0}");
                }
            var tall = order.Select(i => plan.plants[i]).Where(p => plan.Model(p).layer == Layer3D.Arbre).ToArray();
            var most = tall.GroupBy(p => p.model).OrderByDescending(g => g.Count()).First();
            float share = most.Count() / (float)tall.Length;
            if (share > .32f) Fault($"{when} · {plan.models[most.Key].key} fait {share:P0} des arbres : un seul modèle se répète");
            var raised = order.Select(i => plan.plants[i]).Where(p => plan.Model(p).layer != Layer3D.Sol).ToArray();
            float bare = 0, bx = 0, bz = 0;
            var area = w.land.area;
            for (float z = area.yMin + 6; z < area.yMax - 6; z += 4)
                for (float x = area.xMin + 6; x < area.xMax - 6; x += 4)
                {
                    // Open ground with a purpose does not count: what is bought, the road, water, a view.
                    if (ground.At(ParkGround.Layer.Soil, x, z) < 1 || w.land.Road(x, z) < 2 || w.land.Patch(x, z, out _) < 2 || w.land.Open(x, z, 3, 0)) continue;
                    float near = float.MaxValue;
                    foreach (var p in raised) near = Mathf.Min(near, (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z));
                    if (near > bare) (bare, bx, bz) = (near, x, z);
                }
            bare = Mathf.Sqrt(bare);
            if (bare > 14.5f) Fault($"{when} · rien à moins de {bare:0} m autour de {bx:0} / {bz:0}");
            return $" · arbre le plus fréquent {share * 100:0} % · plus grand vide {bare:0.0} m de rayon";
        }

        // Where everything stands, one line each: two of these files tell what a change really moved.
        void Write(string name)
        {
            var w = game.World.Scenery;
            if (w == null) return;
            WritePlan(w, Path.Combine(folder, name + ".csv"), false);
        }

        // The landscape scenarios keep their seven-column interchange format.
        // A full game review also records what is needed to redraw the composition.
        internal static int WritePlan(ParkScenery w, string path, bool detailed)
        {
            var lines = new List<string>();
            int visible = 0;
            for (int i = 0; i < w.plan.plants.Count; i++)
            {
                var p = w.plan.plants[i];
                var m = w.plan.models[p.model];
                string group = p.group < 0 ? "raccord" : w.plan.groups[p.group].id;
                int shown = w.Shown(i) ? 1 : 0;
                visible += shown;
                if (!detailed)
                    lines.Add(FormattableString.Invariant($"{group};{m.key};{p.x:0.00};{p.z:0.00};{p.turn:0};{p.size:0.000};{shown}"));
                else
                {
                    float y = w.plan.Place(p, 1f).m13;
                    lines.Add(FormattableString.Invariant($"{group};{m.key};{p.x:R};{p.z:R};{p.turn:R};{p.size:R};{shown};{y:R};{m.spread:R};{m.height:R};{m.layer.ToString().ToLowerInvariant()}"));
                }
            }
            lines.Sort(StringComparer.Ordinal);
            File.WriteAllLines(path, lines);
            return visible;
        }

        static IEnumerable<int> Near(ParkScenery w, float x, float z)
        {
            for (int i = 0; i < w.plan.plants.Count; i++) if (Mathf.Abs(w.plan.plants[i].x - x) < 4 && Mathf.Abs(w.plan.plants[i].z - z) < 4) yield return i;
        }

        // The same picture drawn a few hundred times, each one waited for: nothing else enters the measure.
        IEnumerator Cost(Step s)
        {
            Aim(s.x, s.z, s.l);
            var small = new RenderTexture(486, 864, 24) { antiAliasing = 4 };
            game.lens.targetTexture = small;
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var faces = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            for (int i = 0; i < 20; i++) yield return null;
            var times = new List<float>();
            var clock = new System.Diagnostics.Stopwatch();
            float drawn = 0, tri = 0;
            for (int i = 0; i < 160; i++)
            {
                yield return null;
                clock.Restart();
                game.lens.Render();
                RenderTexture.active = small;
                pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
                RenderTexture.active = null;
                times.Add((float)clock.Elapsed.TotalMilliseconds);
                drawn = Mathf.Max(drawn, draws.LastValue);
                tri = Mathf.Max(tri, faces.LastValue);
            }
            times.Sort();
            Value(s.nom + " · rendu médian ms", times[times.Count / 2]);
            Value(s.nom + " · rendu 95e centile ms", times[(int)(times.Count * .95f)]);
            Value(s.nom + " · appels de dessin", drawn);
            Value(s.nom + " · triangles", tri);
            if (game.World.Scenery != null) Value(s.nom + " · éléments dessinés", game.World.Scenery.Drawn);
            Value("mémoire Mo", UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576f);
            game.lens.targetTexture = screen;
            Destroy(pixel);
            small.Release();
        }
    }
}
#endif
