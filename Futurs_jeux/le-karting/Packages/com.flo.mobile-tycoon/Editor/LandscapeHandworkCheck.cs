using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MobileTycoon.Park
{
    // Moves, removes and copies groups like a hand would, then checks that nothing changed further away.
    // The game's Paysage.json is put back at the end. Batch mode: -executeMethod MobileTycoon.Park.LandscapeHandworkCheck.Run
    public static class LandscapeHandworkCheck
    {
        public static void Run()
        {
            // Unity may be closed in the middle: the game's own file then comes back at the next run.
            const string spare = "Library/Paysage.essai.json";
            if (File.Exists(spare)) File.Copy(spare, LandscapeAuthoring.Data, true); else File.Copy(LandscapeAuthoring.Data, spare);
            string kept = File.ReadAllText(LandscapeAuthoring.Data);
            int faults = 0;
            void Check(bool ok, string what) { Debug.Log($"PAYSAGE {(ok ? "OK" : "DEFAUT")} · {what}"); if (!ok) faults++; }
            try
            {
                var before = Sheet(out var root);
                string quiet = LandscapeHandwork.Collect(root);
                Check(quiet.StartsWith("0 déplacement(s), 0 retrait(s), 0 ajout(s)"), "ouvrir puis relever sans rien toucher · " + quiet);
                Check(Same(before, Sheet(out root)), "décor identique après un relevé à vide");

                var groups = root.GetComponentsInChildren<LandscapeMark>().Where(m => m.member == -1).ToArray();
                var groves = groups.Where(m => m.recipe.Length > 0 && !m.hand && m.transform.childCount > 9).OrderBy(m => m.group, StringComparer.Ordinal).ToArray();
                LandscapeMark a = groves[2], b = Far(groves, a), c = Far(groves, a, b), d = Far(groves, a, b, c);
                var rock = root.GetComponentsInChildren<LandscapeMark>().First(m => m.member >= 0 && new[] { "bloc", "dalle", "dent", "eboulis" }.Any(m.recipe.StartsWith) && new[] { a, b, c, d }.All(g => Away(m, g) > 40));
                var touched = new List<Vector2> { Flat(a), Flat(b), Flat(c), Flat(rock) };
                a.transform.position += new Vector3(4, 0, 3);
                a.transform.Rotate(0, 40, 0);
                var goal = a.transform.GetChild(0).position;
                string first = a.group;
                string lost = b.group;
                UnityEngine.Object.DestroyImmediate(b.gameObject);
                var copy = UnityEngine.Object.Instantiate(c.gameObject, c.transform.parent);
                copy.transform.position += new Vector3(9, 0, 0);
                touched.Add(Flat(copy.GetComponent<LandscapeMark>()));
                rock.transform.position += new Vector3(-1.5f, 0, 1);
                var stone = rock.transform.position;
                string done = LandscapeHandwork.Collect(root);
                Check(done == "2 déplacement(s), 1 retrait(s), 1 ajout(s)", "un bosquet déplacé, un retiré, un copié, un rocher poussé · " + done);

                var after = Sheet(out root);
                Check(after.Keys.All(k => !k.StartsWith(lost + "#")), "le bosquet retiré ne revient pas");
                Check(after.Keys.Select(k => k.Split('#')[0]).Except(before.Keys.Select(k => k.Split('#')[0])).Any(k => k.StartsWith("M")), "la copie est posée sous un nom à elle");
                Check(after.Values.Any(p => Mathf.Abs(p.x - stone.x) < .02f && Mathf.Abs(p.y - stone.z) < .02f), "le rocher est là où la main l’a laissé");
                Check(after.Where(k => k.Key.StartsWith(first + "#")).Any(k => Mathf.Abs(k.Value.x - goal.x) < .05f && Mathf.Abs(k.Value.y - goal.z) < .05f), "le bosquet déplacé garde sa forme et son angle");
                float Reach(Vector3 p) => touched.Min(t => Vector2.Distance(t, new Vector2(p.x, p.y)));
                var far = before.Where(k => Reach(k.Value) > 28).ToArray();
                int off = far.Count(k => !after.TryGetValue(k.Key, out var now) || (now - k.Value).sqrMagnitude > 1e-6f);
                Check(off == 0, $"{far.Length} éléments sur {before.Count}, à plus de 28 m des retouches, {off} changé(s)");
                string again = LandscapeHandwork.Collect(root);
                Check(again.StartsWith("0 déplacement(s), 0 retrait(s), 0 ajout(s)") && Same(after, Sheet(out root)), "un second relevé ne change plus rien · " + again);

                // Moved, collected, put back, collected again: nothing remains of the gesture.
                File.WriteAllText(LandscapeAuthoring.Data, kept);
                Sheet(out root);
                LandscapeMark Again() => root.GetComponentsInChildren<LandscapeMark>().First(m => m.member == -1 && m.group == first);
                Again().transform.position += new Vector3(5, 0, 0);
                LandscapeHandwork.Renew(root, out root);
                Again().transform.position -= new Vector3(5, 0, 0);
                LandscapeHandwork.Renew(root, out root);
                Check(Same(before, Sheet(out root)) && JsonUtility.FromJson<LandscapeSpec>(File.ReadAllText(LandscapeAuthoring.Data)).retouches.All(e => e.id != first), "un geste annulé ne laisse pas de trace");

                // Tuning one sector leaves the others alone.
                File.WriteAllText(LandscapeAuthoring.Data, kept);
                var spec = JsonUtility.FromJson<LandscapeSpec>(kept);
                var s = spec.secteurs.OrderBy(q => q.portee).First();
                s.couverture = Mathf.Min(1, s.couverture + .25f);
                s.tailleMax += .2f;
                File.WriteAllText(LandscapeAuthoring.Data, JsonUtility.ToJson(spec));
                var tuned = Sheet(out root);
                var land = LandscapeHandwork.Plan(out _, out _).land;
                bool Within(Vector3 p) { for (int i = 0; i < 16; i++) for (float r = 0; r <= 30; r += 6) if (land.Sector(p.x + r * Mathf.Cos(i * .3927f), p.y + r * Mathf.Sin(i * .3927f)).id == s.id) return true; return false; }
                var others = before.Where(k => !Within(k.Value)).ToArray();
                off = others.Count(k => !tuned.TryGetValue(k.Key, out var now) || (now - k.Value).sqrMagnitude > 1e-6f);
                Check(off == 0 && !Same(before, tuned), $"secteur « {s.id} » réglé · {others.Length} éléments des autres secteurs, {off} changé(s)");

                // A model of the game's own, then one that takes the place of a library model.
                File.WriteAllText(LandscapeAuthoring.Data, kept);
                spec = JsonUtility.FromJson<LandscapeSpec>(kept);
                var lib = LandscapeAuthoring.Library(spec, false);
                var low = lib.Where(m => m.layer == Layer3D.Rocher).OrderBy(m => m.height).First();
                var high = lib.Where(m => m.layer == Layer3D.Rocher).OrderBy(m => m.height).Last();
                Directory.CreateDirectory(LandscapeAuthoring.Own);
                string mine = LandscapeAuthoring.Own + "/essai-propre-au-jeu.fbx", instead = LandscapeAuthoring.Own + "/" + low.key + ".fbx";
                if (File.Exists(instead)) throw new InvalidOperationException("le jeu a déjà son propre " + low.key);
                try
                {
                    AssetDatabase.CopyAsset($"{LandscapeAuthoring.Models}/{high.key}.fbx", mine);
                    AssetDatabase.CopyAsset($"{LandscapeAuthoring.Models}/{high.key}.fbx", instead);
                    spec.locaux = spec.locaux.Append(new LocalModel { id = "essai-propre-au-jeu", strate = "rocher" }).ToArray();
                    spec.poses = spec.poses.Append(new HandSpec { id = "essai", m = "essai-propre-au-jeu", x = spec.secteurs[1].x, z = spec.secteurs[1].z }).ToArray();
                    File.WriteAllText(LandscapeAuthoring.Data, JsonUtility.ToJson(spec));
                    Check(Sheet(out root).ContainsKey("essai#0"), "un modèle propre au jeu se pose");
                    float now = LandscapeAuthoring.Library(spec, false).First(m => m.key == low.key).height;
                    Check(Mathf.Abs(now - high.height) < .01f, $"un modèle local remplace {low.key} · {low.height:0.00} m, puis {now:0.00} m");
                }
                finally { AssetDatabase.DeleteAsset(mine); AssetDatabase.DeleteAsset(instead); }
            }
            catch (Exception e) { Debug.LogException(e); Check(false, e.Message); }
            File.WriteAllText(LandscapeAuthoring.Data, kept);
            File.Delete(spare);
            Debug.Log($"PAYSAGE {faults} défaut(s) dans l’outil de retouche");
            EditorApplication.Exit(faults == 0 ? 0 : 1);
        }

        static Dictionary<string, Vector3> Sheet(out GameObject root)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            root = LandscapeHandwork.Open();
            return root.GetComponentsInChildren<LandscapeMark>().Where(m => m.member >= 0).ToDictionary(m => m.group + "#" + m.member, m => new Vector3(m.transform.position.x, m.transform.position.z, m.transform.localScale.x));
        }

        static bool Same(Dictionary<string, Vector3> a, Dictionary<string, Vector3> b) => a.Count == b.Count && a.All(k => b.TryGetValue(k.Key, out var v) && (v - k.Value).sqrMagnitude < 1e-6f);
        static Vector2 Flat(LandscapeMark m) => new Vector2(m.transform.position.x, m.transform.position.z);
        static float Away(LandscapeMark a, LandscapeMark b) => Vector2.Distance(Flat(a), Flat(b));
        static LandscapeMark Far(LandscapeMark[] all, params LandscapeMark[] from) => all.First(m => from.All(f => Away(m, f) > 60));
    }
}
