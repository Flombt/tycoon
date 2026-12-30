using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace MobileTycoon.Park
{
    // Assets/Jeu/Paysage holds the library models this game chose, and its own in Locaux/. A local model that bears the
    // name of a library one replaces it. Assets/Jeu/Donnees/Paysage.json composes them.
    public static class LandscapeAuthoring
    {
        public const string Data = "Assets/Jeu/Donnees/Paysage.json", Models = "Assets/Jeu/Paysage", Own = Models + "/Locaux", Sheet = Models + "/bibliotheque.json";
        const string Box = "Assets/Jeu/Scene/Paysage.asset";

        [Serializable] sealed class LibraryFile { public LibraryLine[] modeles = Array.Empty<LibraryLine>(); }
        [Serializable] sealed class LibraryLine { public string id, strate; public float hauteur; }

        public static void Fill(ParkCatalog catalog)
        {
            catalog.landscape = AssetDatabase.LoadAssetAtPath<TextAsset>(Data);
            AssetDatabase.DeleteAsset(Box);
            if (!catalog.landscape) { catalog.scenics = Array.Empty<LandscapeModel>(); catalog.scenery = null; return; }
            catalog.scenery = ParkAuthoring.Material("Paysage", "Park Landscape", m => m.enableInstancing = true);
            catalog.scenics = Library(JsonUtility.FromJson<LandscapeSpec>(catalog.landscape.text), true);
        }

        public static LandscapeModel[] Library(LandscapeSpec spec, bool keep)
        {
            var lines = File.Exists(Sheet) ? JsonUtility.FromJson<LibraryFile>(File.ReadAllText(Sheet)).modeles : Array.Empty<LibraryLine>();
            var paths = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (string folder in new[] { Models, Own })
                if (Directory.Exists(folder))
                    foreach (string p in Directory.GetFiles(folder, "*.fbx")) paths[Path.GetFileNameWithoutExtension(p)] = p.Replace('\\', '/');
            var used = new HashSet<string>(spec.Models());
            ParkMeshes holder = null;
            if (keep) AssetDatabase.CreateAsset(holder = ScriptableObject.CreateInstance<ParkMeshes>(), Box);
            var list = new List<LandscapeModel>();
            foreach (var (key, path) in paths)
            {
                if (!used.Contains(key)) continue;
                bool local = path.StartsWith(Own);
                var line = Array.Find(lines, l => l.id == key);
                string layer = Array.Find(spec.locaux, l => l.id == key)?.strate ?? line?.strate;
                if (layer == null) throw new BuildFailedException($"Paysage · indiquer la strate de {key} dans « locaux » (arbre, rocher, buisson ou sol)");
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!go) throw new BuildFailedException("Paysage · modèle illisible · " + path);
                var m = new LandscapeModel { key = key, layer = layer switch { "arbre" => Layer3D.Arbre, "rocher" => Layer3D.Rocher, "buisson" => Layer3D.Buisson, "sol" => Layer3D.Sol, _ => throw new BuildFailedException("Paysage · strate inconnue · " + layer) } };
                foreach (var f in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!f.sharedMesh) continue;
                    // The three groups of a file stand side by side in the .blend: only the shape matters, not where it was laid out.
                    var at = Matrix4x4.TRS(Vector3.zero, f.transform.rotation, f.transform.lossyScale);
                    var mesh = ParkAuthoring.Bake(f.sharedMesh, at, f.sharedMesh.name);
                    if (f.name.EndsWith("_LOD1")) m.far = mesh; else m.near = mesh;
                }
                if (!m.near) throw new BuildFailedException("Paysage · modèle vide · " + key);
                Measure(m);
                if (!local && line != null && Mathf.Abs(m.height - line.hauteur) > .02f + .02f * line.hauteur)
                    throw new BuildFailedException($"Paysage · {key} mesure {m.height:0.00} m au lieu de {line.hauteur:0.00} : import retourné ou mis à l’échelle");
                foreach (var mesh in new[] { m.near, m.far })
                    if (mesh && keep) { MeshUtility.Optimize(mesh); mesh.UploadMeshData(false); AssetDatabase.AddObjectToAsset(mesh, holder); }
                list.Add(m);
            }
            if (keep) EditorUtility.SetDirty(holder);
            spec.Validate(list.Select(m => m.key).ToArray());
            return list.ToArray();
        }

        static void Measure(LandscapeModel m)
        {
            var v = m.near.vertices;
            m.height = v.Max(p => p.y);
            float Wide(IEnumerable<Vector3> set, float share)
            {
                var d = set.Select(p => Mathf.Sqrt(p.x * p.x + p.z * p.z)).OrderBy(x => x).ToArray();
                return d.Length == 0 ? 0 : d[Mathf.Min(d.Length - 1, (int)(d.Length * share))];
            }
            m.spread = Wide(v.Where(p => p.y > m.height * .3f), .82f);
            m.foot = m.layer == Layer3D.Arbre ? Wide(v.Where(p => p.y < .05f), 1) : Wide(v.Where(p => p.y < .3f), .9f);
            if (m.foot < .05f) m.foot = m.spread * .5f;
            m.root = m.layer == Layer3D.Arbre ? Wide(v.Where(p => p.y < -.3f), 1) : m.foot;
            if (m.layer == Layer3D.Arbre && m.root < .02f) throw new BuildFailedException($"Paysage · le tronc de {m.key} doit descendre d’au moins 0,3 m sous le sol, pour tenir sur une pente");
        }
    }
}
