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
        const float Large = .72f, Long = 1.44f, Corps = .17f, Rue = 3.9f, JeuVoiture = .2f;

        // atelier/communs.py, voiture() : les trois carrosseries ont les mêmes pneus.
        // Centre de bande à (0,56 + 0,76)/2, hauteur d'axe et rayon de 0,28 m.
        static readonly Vector3[] pneus = {
            new Vector3(-.64f, 0, -.92f), new Vector3(.64f, 0, -.92f),
            new Vector3(-.64f, 0,  .94f), new Vector3(.64f, 0,  .94f)
        };

        [Serializable] sealed class Rapport { public string versionUnity; public bool temoinMur, temoinSol, temoinRoues; public List<Palier> paliers = new List<Palier>(); }
        [Serializable] sealed class Palier
        {
            public string parking;
            public int niveau, places, voitures, posesVoiture, posesMarcheur, triangles;
            public int appuisVoiture, appuisMarcheur;
            public int sondesRoues, appuisRoues, horsRueRoues;
            public bool temoinMur, temoinSol, temoinRoues;
            public float ecartMinimal = 99, ecartFicheM, ecartRoueMax;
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
                    foreach (int n in niveaux) r.paliers.Add(Jouer(cle, spec, n));
                }
                r.temoinMur = r.paliers.Count > 0 && r.paliers.All(p => p.temoinMur);
                r.temoinSol = r.paliers.Count > 0 && r.paliers.All(p => p.temoinSol);
                r.temoinRoues = r.paliers.Count > 0 && r.paliers.All(p => p.temoinRoues);
                File.WriteAllText(sortie, JsonUtility.ToJson(r, true));
                code = r.temoinMur && r.temoinSol && r.temoinRoues && r.paliers.All(p => p.defauts.Count == 0) ? 0 : 1;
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

        static Palier Jouer(string cle, ParkSpec s, int niveau)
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
                (Vector3 at, Quaternion cap)? sol = null;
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
                        if (Voiture(at, cap, out var mur)) Noter(p, $"voiture dans « {mur} » en {ici:F1}");
                        else premiere ??= (at, cap);
                        // Un parking plat doit prouver ses appuis autant qu’une rampe.
                        bool complet = SonderRoues(p, at, cap, origine);
                        if (Appui(at, JeuVoiture))
                        {
                            p.appuisVoiture++;
                            if (complet) sol ??= (at, cap);
                        }
                        else Noter(p, $"voiture sans sol en {ici:F2}, {Ecart(at)}");
                    }
                    foreach (var v in j.Visitors)
                    {
                        if (v.phase == Phase.Shuttle || v.phase == Phase.Seated || v.phase == Phase.Ride) continue;
                        var stance = j.Where(v);
                        Vector3 at = V(stance.At), ici = at - origine;
                        if (ici.z > Rue || ici.z < l.South - 1 || ici.x < l.west - 1 || ici.x > l.east + 1) continue;
                        if (cages.Any(c => Mathf.Abs(c.x - at.x) < 1.15f && Mathf.Abs(c.y - at.z) < 1.15f)) continue;     // dans la cabine ou sa porte, dont le contrôle des plans garantit qu'elle ne barre aucune allée
                        if (!marches.Add(Cle(ici, V(stance.Facing), 6))) continue;
                        if (Marcheur(at, out var mur)) Noter(p, $"marcheur dans « {mur} » en {ici:F1}");
                        if (Appui(at, .32f)) p.appuisMarcheur++;
                        else Noter(p, $"marcheur sans sol en {ici:F2}, {Ecart(at)}");
                    }
                }
                p.voitures = parties.Count; p.posesVoiture = vues.Count; p.posesMarcheur = marches.Count;
                if (p.posesVoiture == 0 || p.posesMarcheur == 0) p.defauts.Add("aucune circulation, le contrôle ne prouve rien");
                if (p.sondesRoues == 0 || p.sondesRoues + p.horsRueRoues != 4 * p.posesVoiture || p.appuisRoues != p.sondesRoues)
                    Noter(p, $"appuis des roues incomplets · {p.appuisRoues}/{p.sondesRoues}, {p.horsRueRoues} côté rue");

                // témoins : un mur posé sur un trajet et un sol retiré doivent être vus
                if (premiere is var (ou, sens))
                {
                    var bloc = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    ajouts.Add(bloc);
                    bloc.transform.position = ou + Vector3.up;
                    bloc.transform.localScale = new Vector3(.2f, 2, .2f);
                    Physics.SyncTransforms();
                    p.temoinMur = Voiture(ou, sens, out _);
                    bloc.SetActive(false);
                }
                if (sol is var (appui, rotation))
                {
                    bool avant = Appui(appui, JeuVoiture);
                    modele.SetActive(false);
                    Physics.SyncTransforms();
                    p.temoinSol = avant && !Appui(appui, JeuVoiture);

                    // Même pose initialement soutenue aux quatre roues. Ne laisser du sol que sous le pivot.
                    var plot = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    ajouts.Add(plot);
                    plot.transform.localScale = new Vector3(.3f, .1f, .3f);
                    plot.transform.position = appui - .05f * Vector3.up;
                    Physics.SyncTransforms();
                    var essai = new Palier();
                    p.temoinRoues = Appui(appui, JeuVoiture) && !SonderRoues(essai, appui, rotation, origine)
                        && essai.sondesRoues == 4 && essai.appuisRoues == 0 && essai.defauts.Count > 0;
                }
                if (!p.temoinMur) Noter(p, "témoin manqué · mur sur une voie libre");
                if (!p.temoinSol) Noter(p, "témoin manqué · sol retiré");
                if (!p.temoinRoues) Noter(p, "témoin manqué · appui sous le seul centre de la voiture");
            }
            finally { foreach (var g in ajouts) UnityEngine.Object.DestroyImmediate(g); }
            return p;
        }

        static (int, int, int, int, int) Cle(Vector3 a, Vector3 n, float pas) =>
            (Mathf.RoundToInt(a.x * pas), Mathf.RoundToInt(a.y * pas), Mathf.RoundToInt(a.z * pas), Mathf.RoundToInt(n.x * 5), Mathf.RoundToInt(n.z * 5));

        static void Noter(Palier p, string defaut) { if (p.defauts.Count < 12 && !p.defauts.Contains(defaut)) p.defauts.Add(defaut); }

        static bool SonderRoues(Palier p, Vector3 at, Quaternion cap, Vector3 origine)
        {
            int appuis = 0;
            foreach (var pneu in pneus)
            {
                // Même rotation que ParkWorld.Facing, y compris le tangage en rampe.
                Vector3 roue = at + cap * pneu;
                // À la jonction, le pivot est encore au parking et un essieu peut déjà être côté rue.
                if (roue.z - origine.z > Rue) { p.horsRueRoues++; continue; }
                p.sondesRoues++;
                if (Physics.Raycast(roue + Vector3.up * .5f, Vector3.down, out var sol, 1.2f))
                {
                    float ecart = Mathf.Abs(sol.point.y - roue.y);
                    p.ecartRoueMax = Mathf.Max(p.ecartRoueMax, ecart);
                    if (ecart <= JeuVoiture) { p.appuisRoues++; appuis++; continue; }
                }
                Noter(p, $"roue {pneu:F2} en {roue - origine:F2}, {Ecart(roue)}");
            }
            return appuis == 4;
        }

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
