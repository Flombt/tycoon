using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    // Assets/Jeu holds what the workshop exported. This turns it into a playable scene,
    // always the same way, and can be run again after any change.
    public static class ParkAuthoring
    {
        const string Root = "Assets/Jeu", Made = Root + "/Scene", ScenePath = Made + "/Parc.unity", Package = "Packages/com.flo.mobile-tycoon/Park";

        [Serializable] sealed class SoundList { public SoundLine[] sons; }
        [Serializable] sealed class SoundLine { public string cle; public float volume = 1, repos = .2f; public int voix = 2; }

        [MenuItem("Mobile Tycoon/Parc/Assembler la scène")]
        public static void Assemble()
        {
            Directory.CreateDirectory(Made);
            AssetDatabase.Refresh();
            var catalog = Get<ParkCatalog>(Made + "/Catalogue.asset");
            catalog.site = Need<TextAsset>(Root + "/Donnees/Site.json");
            catalog.sheet = Need<TextAsset>(Root + "/Donnees/Vue.json");
            var spec = JsonUtility.FromJson<ParkSpec>(catalog.site.text);
            spec.Validate();
            var sheet = JsonUtility.FromJson<ParkSheet>(catalog.sheet.text);

            var colors = Need<Texture2D>(Root + "/Textures/Palette.png");
            var glow = Need<Texture2D>(Root + "/Textures/Palette_Emission.png");
            catalog.palette = Material("Palette", "Park Palette", m => { m.SetTexture("_MainTex", colors); m.SetTexture("_Glow", glow); m.enableInstancing = true; });
            catalog.crowd = Material("Foule", "Park Crowd", m => { m.SetTexture("_MainTex", colors); m.enableInstancing = true; });
            catalog.ground = Material("Sol", "Park Ground", _ => { });
            catalog.marks = Material("Marquages", "Park Marks", _ => { });
            catalog.water = Material("Eau", "Park Water", m => m.color = ParkTools.Hex(sheet.colors.eau));
            catalog.glass = Material("Verre", "Park Glass", _ => { });
            catalog.style = Need<StyleSheet>(Package + "/Interface/Hud.uss");
            catalog.panel = Panel();
            Models(catalog, spec, sheet);
            Sounds(catalog);
            LandscapeAuthoring.Fill(catalog);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Scene(catalog, spec);
            Debug.Log($"Scène assemblée · {catalog.models.Length} modèles, {catalog.outfits.Length} tenues, {catalog.sounds.Length} sons");
        }

        static T Need<T>(string path) where T : UnityEngine.Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            return a ? a : throw new BuildFailedException("Fichier absent ou illisible · " + path);
        }

        static T Get<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        internal static Material Material(string name, string shader, Action<Material> fill)
        {
            var s = Shader.Find("Mobile Tycoon/" + shader);
            if (!s || ShaderUtil.ShaderHasError(s)) throw new BuildFailedException("Shader invalide · " + shader);
            string path = Made + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) AssetDatabase.CreateAsset(m = new Material(s), path);
            m.shader = s;
            fill(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static PanelSettings Panel()
        {
            var p = Get<PanelSettings>(Made + "/Panneau.asset");
            p.themeStyleSheet = AssetDatabase.FindAssets("t:ThemeStyleSheet").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>).FirstOrDefault(t => t);
            if (!p.themeStyleSheet) throw new BuildFailedException("Thème d'interface absent.");
            p.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            p.referenceResolution = new Vector2Int(360, 480);
            p.screenMatchMode = PanelScreenMatchMode.Expand;
            EditorUtility.SetDirty(p);
            return p;
        }

        // ------------------------------------------------------------ meshes
        internal static Mesh Bake(Mesh source, Matrix4x4 at, string name)
        {
            var mesh = new Mesh { name = name, indexFormat = source.indexFormat };
            bool mirror = at.determinant < 0;
            mesh.SetVertices(source.vertices.Select(at.MultiplyPoint3x4).ToArray());
            var turn = at.inverse.transpose;
            mesh.SetNormals(source.normals.Select(n => turn.MultiplyVector(n).normalized).ToArray());
            mesh.SetUVs(0, source.uv);
            var list = source.triangles;
            if (mirror) for (int i = 0; i < list.Length; i += 3) (list[i], list[i + 1]) = (list[i + 1], list[i]);
            mesh.SetTriangles(list, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Models(ParkCatalog catalog, ParkSpec spec, ParkSheet sheet)
        {
            const string box = Made + "/Maillages.asset";
            AssetDatabase.DeleteAsset(box);
            var holder = ScriptableObject.CreateInstance<ParkMeshes>();
            AssetDatabase.CreateAsset(holder, box);
            var models = new List<ModelEntry>();
            var outfits = new List<OutfitEntry>();
            Mesh Keep(Mesh m) { m.UploadMeshData(false); MeshUtility.Optimize(m); AssetDatabase.AddObjectToAsset(m, holder); return m; }
            var parts = sheet.articulations.Select(a => a.nom).ToArray();
            foreach (string path in Directory.GetFiles(Root + "/Modeles", "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal))
            {
                string key = Path.GetFileNameWithoutExtension(path);
                var go = Need<GameObject>(path);
                // The importer mirrors X: a half turn brings the workshop axes back (façade on -Z).
                var world = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)) * go.transform.worldToLocalMatrix;
                var meshes = go.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh).ToArray();
                if (key == "employe" || key.StartsWith("employe-") || key.StartsWith("ville-") || key.StartsWith("parc-") || key.StartsWith("public-")) { outfits.Add(new OutfitEntry { key = key, mesh = Keep(Outfit(key, go, meshes, parts)) }); continue; }
                var entry = new ModelEntry { key = key };
                var mobiles = new List<MobileEntry>();
                foreach (var f in meshes)
                {
                    string name = f.sharedMesh.name, tail = name.StartsWith(key) ? name.Substring(key.Length) : name;
                    var at = world * f.transform.localToWorldMatrix;
                    int cut = tail.IndexOf("_Mobile_", StringComparison.Ordinal);
                    if (cut >= 0)
                    {
                        Vector3 pivot = Pivot(sheet, key, tail.Substring(cut + 8)) ?? at.GetColumn(3);
                        mobiles.Add(new MobileEntry { name = tail.Substring(cut + 8), pivot = pivot, mesh = Keep(Bake(f.sharedMesh, at, name)) });
                    }
                    else if (tail == "_LOD1") entry.far = Keep(Bake(f.sharedMesh, at, name));
                    else if (tail == "_Eau") entry.water = Keep(Bake(f.sharedMesh, at, name));
                    else if (tail == "_Verre") entry.glass = Keep(Bake(f.sharedMesh, at, name));
                    else if (tail == "_LOD0") entry.near = Keep(Bake(f.sharedMesh, at, name));
                    else throw new BuildFailedException($"Pièce inconnue · {key} · {name}");
                }
                if (!entry.near) throw new BuildFailedException("Modèle vide · " + key);
                entry.mobiles = mobiles.ToArray();
                models.Add(entry);
            }
            catalog.models = models.ToArray();
            // Town people first, then the park outfits, the staff, then the supporters: the crowd counts on it.
            catalog.outfits = outfits.OrderBy(o => o.key.StartsWith("ville-") ? 0 : o.key.StartsWith("parc-") ? 1 : o.key.StartsWith("employe") ? 2 : 3).ThenBy(o => o.key, StringComparer.Ordinal).ToArray();
            // An outfit left by an older workshop ("ville-1" beside "ville-01") would join the crowd and bring twins back.
            foreach (var twin in catalog.outfits.Where(o => char.IsDigit(o.key[o.key.Length - 1])).GroupBy(o => o.key.Substring(0, o.key.LastIndexOf('-') + 1) + int.Parse(o.key.Substring(o.key.LastIndexOf('-') + 1))).Where(g => g.Count() > 1))
                throw new BuildFailedException("Tenue en double, l'ancien fichier est à retirer · " + string.Join(", ", twin.Select(o => o.key)));
            var known = new HashSet<string>(models.Select(m => m.key));
            foreach (var f in spec.facilities) for (int i = 1; i <= f.levels.Length; i++) if (!known.Contains(f.id + "_" + i)) throw new BuildFailedException($"Modèle absent · {f.id}_{i}");
            foreach (string key in sheet.decor.Select(d => d.m).Concat(sheet.trees).Concat(new[] { "chantier", "navette", "voiture-1", "mecontent" }).Distinct()) if (!known.Contains(key)) throw new BuildFailedException("Modèle absent · " + key);
            // A seat faces the way its rider does: the backrest, its highest part, stays behind.
            foreach (var m in models.Where(m => m.key == "kart" || m.key == "wagon"))
            {
                var high = m.near.vertices.Where(v => v.y > m.near.bounds.max.y - .12f).ToArray();
                if (ParkCrowd.Mount.MultiplyPoint3x4(new Vector3(0, 0, high.Average(v => v.z))).z >= 0) throw new BuildFailedException("Véhicule monté à l'envers · " + m.key);
            }
            // A model turned, scaled or shifted by the import is refused, not discovered on screen.
            foreach (var s in sheet.stages)
            {
                if (s.boite == null || s.boite.Length != 6) continue;
                var m = models.Find(x => x.key == s.id + "_" + s.level);
                if (m == null) continue;
                var b = m.near.bounds;
                foreach (var x in new[] { m.water, m.glass }) if (x) b.Encapsulate(x.bounds);
                foreach (var x in m.mobiles) b.Encapsulate(new Bounds(x.mesh.bounds.center + x.pivot, x.mesh.bounds.size));
                // A displaced part can stay within the bounds of the whole building.
                // Reconstruct its own bounds from the actual mesh and its installed pivot.
                if (s.mobiles != null)
                foreach (var expected in s.mobiles)
                {
                    var part = m.mobiles.SingleOrDefault(x => x.name == expected.nom);
                    if (part == null || !Pivot(sheet, m.key, expected.nom).HasValue)
                        throw new BuildFailedException($"Mobile ou pivot absent · {m.key} · {expected.nom}");
                    var coords = expected.volume;
                    if (coords == null || coords.Length == 0) continue; // older sheets
                    if (coords.Length != 6) throw new BuildFailedException($"Bornes illisibles · {m.key} · {expected.nom}");
                    var min = new Vector3(coords[0], coords[1], coords[2]);
                    var max = new Vector3(coords[3], coords[4], coords[5]);
                    if ((part.mesh.bounds.min + part.pivot - min).magnitude > .02f ||
                        (part.mesh.bounds.max + part.pivot - max).magnitude > .02f)
                        throw new BuildFailedException($"Pivot ou mobile décalé à l'import · {m.key} · {expected.nom}");
                }
                var low = new Vector3(s.boite[0], s.boite[1], s.boite[2]);
                var high = new Vector3(s.boite[3], s.boite[4], s.boite[5]);
                if ((b.min - low).magnitude > .06f || (b.max - high).magnitude > .06f) throw new BuildFailedException($"Modèle déformé ou retourné à l'import · {m.key} · {b.min} {b.max} au lieu de {low} {high}");
            }
            if (catalog.outfits.Length < 3) throw new BuildFailedException("Personnages absents.");
            EditorUtility.SetDirty(holder);
        }

        static Vector3? Pivot(ParkSheet sheet, string key, string mobile)
        {
            foreach (var p in sheet.pivots) if (p.modele == key && p.nom == mobile) return new Vector3(p.x, p.y, p.z);
            return null;
        }

        // Fourteen rigid parts become one mesh; the second UV set names the part.
        static Mesh Outfit(string key, GameObject go, MeshFilter[] meshes, string[] parts)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var id = new List<Vector2>(); var t = new List<int>();
            foreach (var f in meshes)
            {
                string joint = f.transform.name.Split('.')[0];
                int part = Array.IndexOf(parts, joint);
                if (part < 0) throw new BuildFailedException($"Articulation inconnue · {key} · {joint}");
                int k = v.Count;
                v.AddRange(f.sharedMesh.vertices); n.AddRange(f.sharedMesh.normals); uv.AddRange(f.sharedMesh.uv);
                id.AddRange(Enumerable.Repeat(new Vector2(part, 0), f.sharedMesh.vertexCount));
                t.AddRange(f.sharedMesh.triangles.Select(i => i + k));
            }
            var mesh = new Mesh { name = key };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetUVs(1, id); mesh.SetTriangles(t, 0);
            mesh.bounds = new Bounds(new Vector3(0, .7f, 0), new Vector3(2.2f, 2.4f, 2.2f));
            return mesh;
        }

        static void Sounds(ParkCatalog catalog)
        {
            var list = JsonUtility.FromJson<SoundList>(Need<TextAsset>(Root + "/Donnees/Sons.json").text);
            catalog.sounds = list.sons.Select(s => new SoundEntry { key = s.cle, clip = Need<AudioClip>($"{Root}/Sons/{s.cle}.wav"), volume = s.volume, cooldown = s.repos, voices = s.voix }).ToArray();
        }

        static void Scene(ParkCatalog catalog, ParkSpec spec)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lens = new GameObject("Caméra") { tag = "MainCamera" }.AddComponent<Camera>();
            lens.orthographic = true;
            lens.allowHDR = false;
            lens.allowMSAA = true;
            lens.gameObject.AddComponent<AudioListener>();
            var sun = new GameObject("Soleil").AddComponent<Light>();
            sun.type = LightType.Directional;
            var ui = new GameObject("Interface").AddComponent<UIDocument>();
            var link = new SerializedObject(ui);
            link.FindProperty("m_PanelSettings").objectReferenceValue = Need<PanelSettings>(Made + "/Panneau.asset");
            link.ApplyModifiedPropertiesWithoutUndo();
            var game = new GameObject("Jeu").AddComponent<ParkGame>();
            game.catalog = catalog;
            game.lens = lens;
            game.sun = sun;
            game.document = ui;
            EditorSceneManager.SaveScene(scene, ScenePath);
            string saved = File.ReadAllText(ScenePath);
            catalog = Need<ParkCatalog>(Made + "/Catalogue.asset");      // a new scene unloads what was in memory
            if (saved.Contains("m_PanelSettings: {fileID: 0}") || saved.Contains("catalog: {fileID: 0}") || !catalog.palette || !catalog.style) throw new BuildFailedException("La scène enregistrée a perdu une référence.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = spec.title;
            PlayerSettings.defaultScreenWidth = 486;
            PlayerSettings.defaultScreenHeight = 864;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            QualitySettings.antiAliasing = 4;
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------ desktop player
#if UNITY_EDITOR_OSX
        const BuildTarget Desktop = BuildTarget.StandaloneOSX;
        const string Player = "Tycoon.app", Folder = "Builds/Mac";
#else
        const BuildTarget Desktop = BuildTarget.StandaloneWindows64;
        const string Player = "Tycoon.exe", Folder = "Builds/Windows";
#endif

        // -park-output <folder> [-park-tests] : the test build adds the review mode.
        public static void Produce()
        {
            string[] args = Environment.GetCommandLineArgs();
            int k = Array.IndexOf(args, "-park-output");
            string output = k >= 0 && k + 1 < args.Length ? args[k + 1] : Folder;
            bool tests = args.Contains("-park-tests");
            if (!args.Contains("-park-keep")) Assemble();
            Directory.CreateDirectory(output);
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(output, Player),
                target = Desktop,
                options = BuildOptions.StrictMode,
                extraScriptingDefines = tests ? new[] { "PARK_REVIEW" } : Array.Empty<string>()
            });
            if (result.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Compilation · " + result.summary.result);
            Debug.Log("PARC PRET · " + result.summary.outputPath);
        }

        [MenuItem("Mobile Tycoon/Parc/Compiler le jeu")]
        public static void Player_() => Produce();
        // Only on explicit request, in a disposable copy prepared by "usine telephone".
        // No menu, no call from Produce, no shared output or release signature.
        public static void ProducePhoneDiagnostic()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string signal = Path.Combine(root, "Diagnostic.txt");
            string mark = Path.Combine(root, "Assets/Resources/ParkDiagnostic.txt");
            string[] args = Environment.GetCommandLineArgs();
            int pos = Array.IndexOf(args, "-park-phone-diagnostic");
            if (!Application.isBatchMode || pos < 0 || pos + 1 == args.Length ||
                Directory.Exists(Path.Combine(root, "Fabrique")) || Directory.Exists(Path.Combine(root, "Assets/TycoonPlay")) ||
                !File.Exists(signal) || !File.Exists(mark))
                throw new BuildFailedException("Copie de diagnostic séparée et demande explicite requises.");
            string label = File.ReadAllText(mark).Trim();
            if (label.Length != 64 || label.Any(c => !Uri.IsHexDigit(c)) || args[pos + 1] != label)
                throw new BuildFailedException("Empreinte de préparation différente.");
            ParkPhoneInputs.Verify(root, label);
            var android = NamedBuildTarget.Android;
            string initial = PlayerSettings.GetApplicationIdentifier(android);
            string identity = initial + ".diagnostic";
            if (string.IsNullOrEmpty(initial) || initial.EndsWith(".diagnostic", StringComparison.Ordinal) ||
                File.ReadAllText(signal).Trim() != identity ||
                EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android ||
                EditorUserBuildSettings.buildAppBundle || EditorUserBuildSettings.exportAsGoogleAndroidProject ||
                PlayerSettings.Android.useCustomKeystore || PlayerSettings.GetScriptingBackend(android) != ScriptingImplementation.IL2CPP ||
                (PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0 ||
                PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait ||
                PlayerSettings.GetScriptingDefineSymbols(android).Split(';').Any(d =>
                    d == "TYCOON_PLAY" || d == "PARK_REVIEW" || d == "PARK_PHONE_DIAGNOSTIC"))
                throw new BuildFailedException("Réglages incompatibles avec un diagnostic Android isolé.");
            string output = Path.Combine(root, "Builds/Diagnostic");
            if (Directory.Exists(output)) throw new BuildFailedException("Sortie existante. Utiliser une nouvelle copie.");
            Directory.CreateDirectory(output);
            try
            {
                PlayerSettings.SetApplicationIdentifier(android, identity);
                Assemble();
                if (PlayerSettings.GetApplicationIdentifier(android) != identity || PlayerSettings.Android.useCustomKeystore)
                    throw new BuildFailedException("Identité du diagnostic non isolée.");
                var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = Path.Combine(output, "Parc.apk"),
                    target = BuildTarget.Android,
                    options = BuildOptions.StrictMode | BuildOptions.Development,
                    extraScriptingDefines = new[] { "PARK_PHONE_DIAGNOSTIC" }
                });
                if (result.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Diagnostic Android · " + result.summary.result);
            }
            finally { PlayerSettings.SetApplicationIdentifier(android, initial); }
        }

        [MenuItem("Mobile Tycoon/Parc/Compiler Windows")]
        public static void Windows() => Produce();
    }
}
