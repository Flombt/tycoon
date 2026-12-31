using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MobileTycoon.Park
{
    // Opens the landscape as ordinary objects, one per group, and writes back only what the hand has moved, removed or
    // copied. The rest of Paysage.json is left as it was, down to its layout.
    public static class LandscapeHandwork
    {
        const string Menu = "Mobile Tycoon/Paysage/";

        [MenuItem(Menu + "Ouvrir le paysage dans la scène")]
        static void OpenMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Selection.activeGameObject = Open();
            SceneView.lastActiveSceneView?.FrameSelected();
        }

        [MenuItem(Menu + "Relever mes retouches")]
        static void CollectMenu()
        {
            var root = UnityEngine.Object.FindObjectsByType<LandscapeMark>(FindObjectsSortMode.None).FirstOrDefault(m => m.member == -2);
            if (!root) { EditorUtility.DisplayDialog("Paysage", "Ouvrir d’abord le paysage dans la scène.", "Fermer"); return; }
            string done = Renew(root.gameObject, out var fresh);
            Selection.activeGameObject = fresh;
            EditorUtility.DisplayDialog("Paysage", done, "Fermer");
        }

        // The sheet is laid out again from what was written: a later gesture starts from there, never from the first state.
        public static string Renew(GameObject root, out GameObject fresh)
        {
            string done = Collect(root);
            UnityEngine.Object.DestroyImmediate(root);
            fresh = Open();
            return done;
        }

        internal static LandscapePlan Plan(out LandscapeSpec spec, out LandscapeModel[] models)
        {
            var site = JsonUtility.FromJson<ParkSpec>(File.ReadAllText("Assets/Jeu/Donnees/Site.json"));
            spec = JsonUtility.FromJson<LandscapeSpec>(File.ReadAllText(LandscapeAuthoring.Data));
            models = LandscapeAuthoring.Library(spec, false);
            return new LandscapePlan(new LandscapeLand(spec, site, new ParkRoad(site.parking)), models);
        }

        public static GameObject Open()
        {
            var plan = Plan(out var spec, out var models);
            var root = new GameObject("Paysage · retouche");
            root.AddComponent<LandscapeMark>();
            var paint = new Material(Shader.Find("Mobile Tycoon/Park Landscape")) { name = "Paysage" };
            paint.SetTexture("_MainTex", LandscapePalette.Paint(spec));
            paint.SetFloat("_Vary", spec.variation);
            var soil = new Material(Shader.Find("Standard")) { name = "Sol", color = new Color(.45f, .68f, .5f) };
            soil.SetFloat("_Glossiness", 0);
            Block(root, "Sol", plan.land.area, -.05f, soil);
            var lot = new Material(soil) { name = "Terrain constructible", color = new Color(.93f, .72f, .6f) };
            foreach (var z in plan.land.Zones) Block(root, "Terrain constructible", z, .01f, lot);
            for (int i = 0; i < plan.groups.Count; i++)
            {
                var g = plan.groups[i];
                var t = new GameObject(g.id + (g.recipe.Length > 0 ? " · " + g.recipe : "")).transform;
                t.SetParent(root.transform);
                t.SetPositionAndRotation(new Vector3(g.x, plan.land.Height(g.x, g.z), g.z), Quaternion.Euler(0, g.turn, 0));
                var mark = t.gameObject.AddComponent<LandscapeMark>();
                mark.group = g.id; mark.member = -1; mark.recipe = g.recipe; mark.radius = g.radius; mark.seed = (int)g.seed; mark.hand = g.hand;
                mark.from = new Vector3(g.x, g.z, g.turn);
                for (int k = 0; k < g.members.Count; k++)
                {
                    if (!plan.Stands(i, k)) continue;      // given way to a neighbour, a street or a pond
                    var p = plan.At(i, k);
                    var m = models[p.model];
                    var o = new GameObject(m.key);
                    o.AddComponent<MeshFilter>().sharedMesh = m.near;
                    o.AddComponent<MeshRenderer>().sharedMaterial = paint;
                    o.transform.SetParent(t);
                    o.transform.SetPositionAndRotation(new Vector3(p.x, plan.land.Height(p.x, p.z), p.z), Quaternion.Euler(0, p.turn, 0));
                    o.transform.localScale = Vector3.one * p.size;
                    var n = o.AddComponent<LandscapeMark>();
                    n.group = g.id; n.member = k; n.recipe = m.key; n.from = new Vector3(p.x, p.z, p.turn);
                }
            }
            return root;
        }

        static void Block(GameObject root, string name, Rect r, float y, Material m)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Quad);
            o.name = name;
            o.transform.SetParent(root.transform);
            o.transform.SetPositionAndRotation(new Vector3(r.center.x, y, r.center.y), Quaternion.Euler(90, 0, 0));
            o.transform.localScale = new Vector3(r.width, r.height, 1);
            o.GetComponent<Renderer>().sharedMaterial = m;
            SceneVisibilityManager.instance.DisablePicking(o, false);
        }

        public static string Collect(GameObject root)
        {
            var plan = Plan(out var spec, out _);
            var edits = spec.retouches.ToDictionary(e => e.id);
            var poses = spec.poses.ToList();
            var marks = root.GetComponentsInChildren<LandscapeMark>(true);
            int moved = 0, gone = 0, added = 0;
            static float Lean(float a) => Mathf.Round(Mathf.DeltaAngle(0, a) * 10) / 10;
            static float Cm(float v) => Mathf.Round(v * 100) / 100;
            void Edit(string id, float dx, float dz, float r)
            {
                if (Mathf.Abs(dx) < .006f && Mathf.Abs(dz) < .006f && Mathf.Abs(r) < .06f) edits.Remove(id);
                else edits[id] = new EditSpec { id = id, dx = Cm(dx), dz = Cm(dz), r = r };
            }
            var original = new Dictionary<string, LandscapeMark>();
            foreach (var q in marks.Where(m => m.member == -1).GroupBy(m => m.group))
            {
                // Of two objects born from one group, the one that stayed closest to its place is the original.
                var order = q.OrderBy(m => (Flat(m) - (Vector2)m.from).sqrMagnitude).ToArray();
                original[q.Key] = order[0];
                foreach (var copy in order.Skip(1))
                {
                    int n = 1;
                    while (poses.Any(p => p.id == "M" + n)) n++;
                    var at = Flat(copy);
                    var pose = new HandSpec { id = "M" + n, x = Cm(at.x), z = Cm(at.y), r = Lean(copy.transform.eulerAngles.y) };
                    if (copy.recipe.Length > 0) { pose.secteur = plan.groups.Find(g => g.id == copy.group)?.sector; pose.recette = copy.recipe; pose.rayon = Cm(copy.radius); pose.graine = copy.seed; }
                    else
                    {
                        var one = copy.GetComponentsInChildren<LandscapeMark>(true).FirstOrDefault(m => m.member >= 0);
                        if (!one) continue;
                        pose.m = one.recipe; pose.s = Cm(one.transform.lossyScale.x); pose.r = Lean(one.transform.eulerAngles.y);
                    }
                    poses.Add(pose);
                    added++;
                }
            }
            for (int i = 0; i < plan.groups.Count; i++)
            {
                var g = plan.groups[i];
                bool here = original.TryGetValue(g.id, out var mark);
                var hand = poses.Find(p => p.id == g.id);
                if (!here)
                {
                    if (hand != null) poses.Remove(hand); else edits[g.id] = new EditSpec { id = g.id, retirer = true };
                    foreach (string k in edits.Keys.Where(k => k.StartsWith(g.id + "#")).ToArray()) edits.Remove(k);
                    gone++;
                    continue;
                }
                var at = Flat(mark);
                float turn = mark.transform.eulerAngles.y;
                edits.TryGetValue(g.id, out var was);
                bool shifted = (at - (Vector2)mark.from).magnitude > .006f || Mathf.Abs(Mathf.DeltaAngle(turn, mark.from.z)) > .06f;
                if (shifted)
                {
                    moved++;
                    if (hand != null) { if (g.recipe.Length > 0) hand.secteur = g.sector; hand.x = Cm(at.x); hand.z = Cm(at.y); hand.r = Lean(turn); }
                    else Edit(g.id, at.x - g.x + (was?.dx ?? 0), at.y - g.z + (was?.dz ?? 0), Lean(turn - g.turn + (was?.r ?? 0)));
                }
                float a = turn * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                var left = mark.GetComponentsInChildren<LandscapeMark>(true).Where(m => m.member >= 0 && m.group == g.id).GroupBy(m => m.member).ToDictionary(m => m.Key, m => m.First());
                for (int k = 0; k < g.members.Count; k++)
                {
                    string id = g.id + "#" + k;
                    if (!plan.Stands(i, k)) continue;
                    if (!left.TryGetValue(k, out var one)) { edits[id] = new EditSpec { id = id, retirer = true }; gone++; continue; }
                    // Moved on its own, not carried along by its group.
                    var p = g.members[k];
                    var then = Quaternion.Inverse(Quaternion.Euler(0, mark.from.z, 0)) * new Vector3(one.from.x - mark.from.x, 0, one.from.y - mark.from.y);
                    var now = Quaternion.Inverse(mark.transform.rotation) * new Vector3(one.transform.position.x - at.x, 0, one.transform.position.z - at.y);
                    float spin = Mathf.DeltaAngle(one.from.z - mark.from.z, one.transform.eulerAngles.y - turn);
                    if (new Vector2(now.x - then.x, now.z - then.z).magnitude < .01f && Mathf.Abs(spin) < .1f) continue;
                    var own = Flat(one);
                    Edit(id, own.x - (at.x + p.x * c + p.z * s), own.y - (at.y - p.x * s + p.z * c), Lean(one.transform.eulerAngles.y - turn - p.turn));
                    moved++;
                }
            }
            string text = File.ReadAllText(LandscapeAuthoring.Data);
            text = Replace(text, "poses", poses.Select(Line));
            text = Replace(text, "retouches", edits.Values.OrderBy(e => e.id, StringComparer.Ordinal).Select(Line));
            JsonUtility.FromJson<LandscapeSpec>(text).Validate(spec.Models().ToArray());
            File.WriteAllText(LandscapeAuthoring.Data, text);
            AssetDatabase.ImportAsset(LandscapeAuthoring.Data);
            return $"{moved} déplacement(s), {gone} retrait(s), {added} ajout(s)";
        }

        static Vector2 Flat(LandscapeMark m) => new Vector2(m.transform.position.x, m.transform.position.z);
        static string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        static string Q(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        static string Line(EditSpec e) => e.retirer ? $"{{\"id\": {Q(e.id)}, \"retirer\": true}}" : $"{{\"id\": {Q(e.id)}, \"dx\": {N(e.dx)}, \"dz\": {N(e.dz)}, \"r\": {N(e.r)}}}";
        static string Line(HandSpec p) => string.IsNullOrEmpty(p.m)
            ? $"{{\"id\": {Q(p.id)}, \"recette\": {Q(p.recette)}, \"x\": {N(p.x)}, \"z\": {N(p.z)}, \"r\": {N(p.r)}, \"rayon\": {N(p.rayon)}, \"graine\": {p.graine}{(string.IsNullOrEmpty(p.secteur) ? "" : ", \"secteur\": " + Q(p.secteur))}}}"
            : $"{{\"id\": {Q(p.id)}, \"m\": {Q(p.m)}, \"x\": {N(p.x)}, \"z\": {N(p.z)}, \"r\": {N(p.r)}, \"s\": {N(p.s)}}}";

        // Swaps one list of the outer object and touches nothing else.
        static string Replace(string text, string key, IEnumerable<string> lines)
        {
            var body = lines.ToArray();
            string list = body.Length == 0 ? "[]" : "[\n  " + string.Join(",\n  ", body) + "\n ]";
            int depth = 0, last = -1;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '"')
                {
                    int end = i + 1;
                    while (text[end] != '"') end += text[end] == '\\' ? 2 : 1;
                    if (depth == 1 && text.Substring(i + 1, end - i - 1) == key)
                    {
                        int from = end + 1;
                        while (char.IsWhiteSpace(text[from])) from++;
                        if (text[from] == ':')
                        {
                            from++;
                            while (char.IsWhiteSpace(text[from])) from++;
                            return text.Substring(0, from) + list + text.Substring(Close(text, from) + 1);
                        }
                    }
                    i = end;
                }
                else if (c == '{' || c == '[') depth++;
                else if (c == '}' || c == ']') { depth--; if (depth == 0) { last = i; break; } }
            }
            if (body.Length == 0) return text;
            return text.Substring(0, last).TrimEnd() + $",\n \"{key}\": " + list + "\n" + text.Substring(last);
        }

        static int Close(string text, int from)
        {
            int depth = 0;
            for (int i = from; i < text.Length; i++)
            {
                if (text[i] == '"') { i++; while (text[i] != '"') i += text[i] == '\\' ? 2 : 1; }
                else if (text[i] == '{' || text[i] == '[') depth++;
                else if ((text[i] == '}' || text[i] == ']') && --depth == 0) return i;
            }
            throw new InvalidDataException("Paysage.json · liste jamais fermée");
        }
    }
}
