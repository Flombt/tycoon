// Kit restauration : contrôle d'import. À copier dans Assets/Editor d'un projet d'essai, jamais dans un jeu.
// Unity -batchmode -quit -nographics -projectPath PROJET -executeMethod ControleUnity.Lancer -racine Assets/Temoin -attendu FICHIER -rapport FICHIER
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEngine;

public static class ControleUnity
{
    [Serializable] public class Noeud { public string nom, maillage; public float[] p, min, max; public float cap; public string[] matieres; public int triangles; }
    [Serializable] public class Fichier { public string nom; public Noeud[] noeuds; }
    [Serializable] public class Attendu { public Fichier[] fbx; }
    static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i < 0 ? d : a[i + 1]; }

    public static void Lancer()
    {
        string racine = Arg("-racine", "Assets/Temoin");
        var attendu = JsonUtility.FromJson<Attendu>(File.ReadAllText(Arg("-attendu", ""))).fbx.ToDictionary(f => f.nom);
        var r = new StringBuilder(); int total = 0, fichiers = 0;
        foreach (var t in AssetDatabase.FindAssets("KR_Palette t:Texture2D", new[] { racine }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(t);
            ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport();
        }
        bool[] essais = Arg("-axes", "") == "deux" ? new[] { true, false } : new[] { true };
        var chemins = AssetDatabase.FindAssets("t:Model", new[] { racine }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(x => x).ToArray();
        foreach (bool axes in essais)
        {
            AssetDatabase.StartAssetEditing();
            foreach (var c in chemins)
            {
                var mi = (ModelImporter)AssetImporter.GetAtPath(c);
                if (mi.bakeAxisConversion == axes && !mi.importAnimation) continue;
                mi.bakeAxisConversion = axes; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.SaveAndReimport();
            }
            AssetDatabase.StopAssetEditing();
            foreach (var c in chemins)
            {
                var d = Verifier(c, attendu[Path.GetFileNameWithoutExtension(c)]);
                r.AppendLine($"{(d.Count == 0 ? "OK" : "ECART")} · axes={axes} · {c} · {string.Join(" | ", d.Take(6))}{(d.Count > 6 ? $" | et {d.Count - 6} autres" : "")}");
                total += d.Count; fichiers++;
            }
        }
        if (Arg("-images", "") != "") Images(racine, Arg("-images", ""));
        r.AppendLine($"TOTAL · {fichiers} imports · {total} écarts");
        File.WriteAllText(Arg("-rapport", "rapport.txt"), r.ToString());
        Debug.Log(r.ToString());
    }

    /// Une image par assemblage dans les quatre orientations, avec la caméra du jeu et les matières importées.
    static void Images(string racine, string dossier)
    {
        Directory.CreateDirectory(dossier);
        var soleil = new GameObject("soleil").AddComponent<Light>(); soleil.type = LightType.Directional; soleil.intensity = .72f; soleil.shadows = LightShadows.Soft; soleil.transform.rotation = Quaternion.Euler(49, 35, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.40f, .42f, .47f);
        var cam = new GameObject("camera").AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 11f; cam.farClipPlane = 200; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.55f, .76f, .36f);
        cam.transform.rotation = Quaternion.Euler(46, -11.5f, 0); cam.transform.position = new Vector3(0, 2.8f, 0) - cam.transform.forward * 60;
        var rt = new RenderTexture(560, 560, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
        foreach (var c in AssetDatabase.FindAssets("t:Model", new[] { racine }).Select(AssetDatabase.GUIDToAssetPath).Where(x => x.Contains("Assemblages")))
        {
            var image = new Texture2D(560 * 4, 560, TextureFormat.RGB24, false);
            var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(c));
            for (int i = 0; i < 4; i++) { go.transform.rotation = Quaternion.Euler(0, 90 * i, 0); cam.Render(); RenderTexture.active = rt; image.ReadPixels(new Rect(0, 0, 560, 560), 560 * i, 0); }
            File.WriteAllBytes(Path.Combine(dossier, Path.GetFileNameWithoutExtension(c) + ".png"), image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    static List<string> Verifier(string chemin, Fichier f)
    {
        var d = new List<string>(); var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(chemin));
        if (go.transform.position.magnitude > 1e-4f || Quaternion.Angle(go.transform.rotation, Quaternion.identity) > .01f) d.Add($"racine {go.transform.position} {go.transform.eulerAngles}");
        var T = new Dictionary<string, Transform>();
        foreach (var t in go.GetComponentsInChildren<Transform>()) T[t.name.Replace("(Clone)", "")] = t;
        var parMaillage = new Dictionary<string, Mesh>();
        foreach (var n in f.noeuds)
        {
            if (!T.TryGetValue(n.nom, out var t)) { d.Add("absent " + n.nom); continue; }
            var p = new Vector3(n.p[0], n.p[1], n.p[2]);
            if ((t.position - p).magnitude > .002f) d.Add($"{n.nom} en {t.position:F3} au lieu de {p:F3}");
            if ((t.lossyScale - Vector3.one).magnitude > .001f) d.Add($"{n.nom} échelle {t.lossyScale:F4}");
            // même convention pour les pièces et les repères : cap = rotation Y, +Z devant
            if (Quaternion.Angle(t.rotation, Quaternion.Euler(0, n.cap, 0)) > .1f) d.Add($"{n.nom} tourné {t.eulerAngles:F1} au lieu de {n.cap:F0}");
            if (n.triangles == 0) continue;
            var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>();
            if (!mf || !mr) { d.Add("sans maillage " + n.nom); continue; }
            var V = mf.sharedMesh.vertices.Select(v => t.TransformPoint(v)).ToArray();
            Vector3 lo = V.Aggregate(Vector3.Min), hi = V.Aggregate(Vector3.Max), a = new Vector3(n.min[0], n.min[1], n.min[2]), b = new Vector3(n.max[0], n.max[1], n.max[2]);
            if ((lo - a).magnitude > .003f || (hi - b).magnitude > .003f) d.Add($"{n.nom} boîte {lo:F2} {hi:F2} au lieu de {a:F2} {b:F2}");
            if (mf.sharedMesh.triangles.Length / 3 != n.triangles) d.Add($"{n.nom} {mf.sharedMesh.triangles.Length / 3} triangles au lieu de {n.triangles}");
            if (parMaillage.TryGetValue(n.maillage, out var m) && m != mf.sharedMesh) d.Add($"{n.nom} duplique le maillage {n.maillage}"); parMaillage[n.maillage] = mf.sharedMesh;
            if (!mr.sharedMaterials.Select(x => x ? x.name : "?").SequenceEqual(n.matieres)) d.Add($"{n.nom} matières {string.Join(",", mr.sharedMaterials.Select(x => x ? x.name : "?"))}");
            foreach (var mat in mr.sharedMaterials)
            {
                if (!mat) continue;
                if (mat.name.StartsWith("KR_Palette") && (!mat.mainTexture || mat.mainTexture.name != mat.name)) d.Add($"{n.nom} palette absente sur {mat.name}");
                if (mat.name == "KR_Verre" && mat.color.a > .9f) d.Add($"{n.nom} verre opaque ({mat.color.a:F2})");
            }
        }
        UnityEngine.Object.DestroyImmediate(go);
        return d;
    }
}
