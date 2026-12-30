using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MobileTycoon.Park.Qualite
{
    // Injecté dans Assets/Editor d'un projet d'essai. Les voitures et les passagers sont ceux de ParkSession,
    // les obstacles sont les triangles des FBX importés par ParkImport.
    public static class EssaiParkings
    {
        const float Large = .72f, Long = 1.44f, Corps = .17f, Rue = 3.9f;

        [Serializable] sealed class Rapport { public string versionUnity; public bool temoinMur, temoinSol; public List<Palier> paliers = new List<Palier>(); }
        [Serializable] sealed class Palier
        {
            public string parking;
            public int niveau, places, voitures, posesVoiture, posesMarcheur, triangles;
            public float ecartMinimal = 99, ecartFicheM;
            public List<string> defauts = new List<string>();
        }

        static readonly Collider[] touches = new Collider[8];

        public static void Executer()
        {
            int code = 2;
            try
            {
                var args = Environment.GetCommandLineArgs();
                string sortie = args[Array.IndexOf(args, "-essai-sortie") + 1];
                var niveaux = args[Array.IndexOf(args, "-essai-niveaux") + 1].Split(',').Select(int.Parse).ToArray();
                AssetDatabase.Refresh();
                var r = new Rapport { versionUnity = Application.unityVersion };
                foreach (var fichier in Directory.GetFiles("Assets/Essai", "*.json").OrderBy(f => f, StringComparer.Ordinal))
                {
                    string cle = Path.GetFileNameWithoutExtension(fichier);
                    var spec = JsonUtility.FromJson<ParkSpec>(File.ReadAllText(fichier));
                    spec.Validate();
                    foreach (int n in niveaux) r.paliers.Add(Jouer(cle, spec, n, r));
                }
                File.WriteAllText(sortie, JsonUtility.ToJson(r, true));
                code = r.temoinMur && r.temoinSol && r.paliers.Count > 0 && r.paliers.All(p => p.defauts.Count == 0) ? 0 : 1;
            }
            catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(code);
        }

        static Vector3 V(P3 p) => new Vector3(p.x, p.y, p.z);

        static ParkSession Plein(ParkSpec s, int niveau)
        {
            var j = new ParkSession(s);
            j.State.coins = 4_000_000_000_000;
            j.State.visitors.Clear();
            j.State.cars.Clear();
            j.State.zones = s.zones.Length;
            foreach (var f in j.State.facilities) f.level = s.facilities.First(x => x.id == f.id).levels.Length;
            j.State.parkingLevel = niveau;
            return new ParkSession(s, JsonUtility.FromJson<ParkState>(JsonUtility.ToJson(j.State)));
        }

        static Palier Jouer(string cle, ParkSpec s, int niveau, Rapport rapport)
        {
            var p = new Palier { parking = cle, niveau = niveau, places = s.parking.levels[niveau - 1].places.Length };
            string chemin = $"Assets/Jeu/Modeles/{cle}/parking_{niveau}.fbx";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (!source) { p.defauts.Add("modèle absent · " + chemin); return p; }
            Vector3 origine = new Vector3(s.parking.x, 0, s.parking.z);
            // même pose que ParkAuthoring.Models : l'import inverse X, un demi-tour rend les axes de l'atelier
            var modele = new GameObject(cle);
            modele.transform.SetPositionAndRotation(origine, Quaternion.Euler(0, 180, 0));
            var piece = UnityEngine.Object.Instantiate(source, modele.transform);
            piece.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            piece.transform.localScale = Vector3.one;
            var ajouts = new List<GameObject> { modele };
            try
            {
                bool vide = true;
                Bounds boite = default;
                foreach (var f in modele.GetComponentsInChildren<MeshFilter>())
                {
                    if (f.name.Contains("LOD1") || f.name.Contains("Eau")) continue;
                    f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
                    p.triangles += f.sharedMesh.triangles.Length / 3;
                    var b = f.GetComponent<Renderer>().bounds;
                    if (vide) boite = b; else boite.Encapsulate(b);
                    vide = false;
                }
                if (vide) { p.defauts.Add("aucun maillage proche importé"); return p; }
                Physics.SyncTransforms();
                var l = s.parking.levels[niveau - 1];
                // un pivot, une échelle ou un axe perdu à l'import décale tout le parking
                p.ecartFicheM = Mathf.Max(boite.min.x - origine.x - l.places.Min(q => q.arrive[q.arrive.Length - 3]), l.places.Max(q => q.arrive[q.arrive.Length - 3]) - (boite.max.x - origine.x));
                if (p.ecartFicheM > 0) p.defauts.Add($"le modèle ne couvre pas ses places, écart {p.ecartFicheM:0.00} m");

                var vues = new HashSet<(int, int, int, int, int)>();
                var marches = new HashSet<(int, int, int, int, int)>();
                var parties = new HashSet<int>();
                (Vector3 at, Quaternion cap)? premiere = null;
                Vector3? etage = null;
                var cages = new List<Vector2>();
                foreach (var w in l.places.Select(q => q.walk))
                    for (int i = 3; i + 2 < w.Length; i += 3)
                        if (Mathf.Abs(w[i] - w[i - 3]) + Mathf.Abs(w[i + 2] - w[i - 1]) < .05f && Mathf.Abs(w[i + 1] - w[i - 2]) > .5f)
                            cages.Add(new Vector2(origine.x + w[i], origine.z + w[i + 2]));
                var j = Plein(s, niveau);
                for (int k = 0; k < 300 * ParkSession.Hz; k++)
                {
                    if (j.State.nextCarAt > j.Tick + 45) j.State.nextCarAt = j.Tick + 45;
                    if (k == 110 * ParkSession.Hz) foreach (var v in j.Visitors) if (v.paid) v.wants = 0;
                    j.Step();
                    if (k % 3 != 0) continue;
                    float t = j.Tick * ParkSession.StepSeconds;
                    float jeu = j.Clearance(t, out string qui);
                    p.ecartMinimal = Mathf.Min(p.ecartMinimal, jeu);
                    if (jeu < 0) Noter(p, $"{qui} se touchent à {jeu:0.00} m");
                    foreach (var c in j.State.cars)
                    {
                        parties.Add(c.id);
                        var pose = j.Where(c, t);
                        Vector3 at = V(pose.At), nez = V(pose.Nose), ici = at - origine;
                        if (ici.z > Rue || !vues.Add(Cle(ici, nez, 8))) continue;
                        var cap = Quaternion.LookRotation(nez, Vector3.up);
                        premiere ??= (at, cap);
                        if (Voiture(at, cap, out var mur)) Noter(p, $"voiture dans « {mur} » en {ici:F1}");
                        if (Mathf.Abs(ici.y) > .3f) { etage ??= at; if (!Appui(at, .2f)) Noter(p, $"voiture sans sol en {ici:F2}, {Ecart(at)}"); }
                    }
                    foreach (var v in j.Visitors)
                    {
                        if (v.phase == Phase.Shuttle || v.phase == Phase.Seated || v.phase == Phase.Ride) continue;
                        var stance = j.Where(v);
                        Vector3 at = V(stance.At), ici = at - origine;
                        if (ici.z > Rue || ici.z < l.South - 1 || ici.x < l.west - 1 || ici.x > l.east + 1 || !marches.Add(Cle(ici, V(stance.Facing), 6))) continue;
                        if (cages.Any(c => Mathf.Abs(c.x - at.x) < 1.15f && Mathf.Abs(c.y - at.z) < 1.15f)) continue;     // dans la cabine ou sa porte, dont le contrôle des plans garantit qu'elle ne barre aucune allée
                        if (Marcheur(at, out var mur)) Noter(p, $"marcheur dans « {mur} » en {ici:F1}");
                        if (Mathf.Abs(ici.y) > .3f && !Appui(at, .32f)) Noter(p, $"marcheur sans sol en {ici:F2}, {Ecart(at)}");
                    }
                }
                p.voitures = parties.Count; p.posesVoiture = vues.Count; p.posesMarcheur = marches.Count;
                if (p.voitures == 0 || p.posesMarcheur == 0) p.defauts.Add("aucune circulation, le contrôle ne prouve rien");

                // témoins : un mur posé sur un trajet et un sol retiré doivent être vus
                if (premiere is var (ou, sens) && !rapport.temoinMur)
                {
                    var bloc = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    ajouts.Add(bloc);
                    bloc.transform.position = ou + Vector3.up;
                    bloc.transform.localScale = new Vector3(.2f, 2, .2f);
                    Physics.SyncTransforms();
                    rapport.temoinMur = Voiture(ou, sens, out _);
                    bloc.SetActive(false);
                }
                if (etage is Vector3 haut && !rapport.temoinSol)
                {
                    bool avant = Appui(haut, .2f);
                    modele.SetActive(false);
                    Physics.SyncTransforms();
                    rapport.temoinSol = avant && !Appui(haut, .2f);
                }
            }
            finally { foreach (var g in ajouts) UnityEngine.Object.DestroyImmediate(g); }
            return p;
        }

        static (int, int, int, int, int) Cle(Vector3 a, Vector3 n, float pas) =>
            (Mathf.RoundToInt(a.x * pas), Mathf.RoundToInt(a.y * pas), Mathf.RoundToInt(a.z * pas), Mathf.RoundToInt(n.x * 5), Mathf.RoundToInt(n.z * 5));

        static void Noter(Palier p, string defaut) { if (p.defauts.Count < 12 && !p.defauts.Contains(defaut)) p.defauts.Add(defaut); }

        // La caisse au-dessus des roues, puis l'habitacle, plus court et plus étroit.
        static bool Voiture(Vector3 at, Quaternion cap, out string qui) =>
            Touche(Physics.OverlapBoxNonAlloc(at + cap * new Vector3(0, .60f, 0), new Vector3(Large, .26f, Long), touches, cap), out qui) ||
            Touche(Physics.OverlapBoxNonAlloc(at + cap * new Vector3(0, 1.10f, 0), new Vector3(.5f, .26f, .75f), touches, cap), out qui);

        static bool Marcheur(Vector3 at, out string qui) =>
            Touche(Physics.OverlapCapsuleNonAlloc(at + Vector3.up * .58f, at + Vector3.up * 1.15f, Corps, touches), out qui);

        static bool Touche(int n, out string qui) { qui = n > 0 ? touches[0].name : ""; return n > 0; }

        static string Ecart(Vector3 at) => Physics.Raycast(at + Vector3.up * .5f, Vector3.down, out var sol, 1.2f) ? $"sol à {sol.point.y - at.y:+0.00;-0.00} m" : "aucun sol";

        static bool Appui(Vector3 at, float jeu) => Physics.Raycast(at + Vector3.up * .5f, Vector3.down, out var sol, 1.2f) && Mathf.Abs(sol.point.y - at.y) <= jeu;
    }
}
