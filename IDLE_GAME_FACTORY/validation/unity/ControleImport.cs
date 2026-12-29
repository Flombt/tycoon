using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MobileTycoon.Park.Qualite
{
    // Injecté dans Assets/Editor d'une copie. Aucun objet ParkGame ne charge de partie réelle.
    public static class ControleImport
    {
        const string Catalogue = "Assets/Jeu/Scene/Catalogue.asset";
        const float TolImport = .06f;
        const float AuDessusDesPieds = .20f;
        static string sortie;
        static string installation;
        static int[] niveaux;
        static uint graine;
        static int code;
        static StreamWriter contacts;

        [Serializable] sealed class Rapport
        {
            public string jeu, versionUnity, graphique, installation;
            public uint graine;
            public int hz = ParkSession.Hz;
            public float seuilPieds = AuDessusDesPieds;
            public List<Palier> niveaux = new List<Palier>();
        }

        [Serializable] sealed class Palier
        {
            public int niveau, trianglesProche, trianglesLoin;
            public Vector3 origine, echelle, borneMin, borneMax;
            public float ecartFicheM, erreurPivotM;
            public bool lodProche, lodLoin, importValide, traceIdentique;
            public string image;
            public RejeuParc.Resultat rejeu;
            public List<Passage> passages = new List<Passage>();
        }

        [Serializable] sealed class Passage
        {
            public int visiteur, guichet, echantillons, intersections;
            public long premierContact = -1, dernierContact = -1;
            public string phase, image;
            public Vector3 premierPoint, axeAuContact;
        }

        static string Parametre(string cle)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, cle);
            if (i < 0 || i + 1 >= args.Length)
                throw new ArgumentException("Argument attendu · " + cle);
            return args[i + 1];
        }

        public static void Executer()
        {
            try
            {
                sortie = Parametre("-audit-sortie");
                installation = Parametre("-audit-installation");
                niveaux = Parametre("-audit-niveaux").Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToArray();
                graine = uint.Parse(Parametre("-audit-graine"), CultureInfo.InvariantCulture);
                ParkAuthoring.Assemble();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSettings.enterPlayModeOptionsEnabled = true;
                EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
                EditorApplication.playModeStateChanged += Etat;
                EditorApplication.EnterPlaymode();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(2);
            }
        }

        static void Etat(PlayModeStateChange etat)
        {
            if (etat == PlayModeStateChange.EnteredPlayMode)
                EditorApplication.delayCall += Observer;
            else if (etat == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.playModeStateChanged -= Etat;
                EditorApplication.delayCall += () => EditorApplication.Exit(code);
            }
        }

        static void Observer()
        {
            code = 2;
            try
            {
                var catalog = AssetDatabase.LoadAssetAtPath<ParkCatalog>(Catalogue);
                var sheet = JsonUtility.FromJson<ParkSheet>(catalog.sheet.text);
                var spec = JsonUtility.FromJson<ParkSpec>(catalog.site.text);
                int index = Array.FindIndex(spec.facilities, f => f.id == installation && f.role == "entrance");
                if (index < 0) throw new ArgumentException("Billetterie d'entrée introuvable · " + installation);
                var rapport = new Rapport { jeu = spec.id, installation = installation, versionUnity = Application.unityVersion,
                    graphique = SystemInfo.graphicsDeviceType.ToString(), graine = graine };
                contacts = new StreamWriter(Path.Combine(sortie, "contacts.csv"));
                contacts.WriteLine("niveau,visiteur,guichet,phase,tick,x_m,y_m,z_m");
                var pose = new PoseVisiteur(sheet);
                foreach (int niveau in niveaux)
                {
                    if (niveau < 1 || niveau > spec.facilities[index].levels.Length)
                        throw new ArgumentException("Niveau inexistant · " + niveau);
                    rapport.niveaux.Add(ObserverNiveau(catalog, sheet, spec, index, niveau, pose));
                }
                File.WriteAllText(Path.Combine(sortie, "resultat.json"), JsonUtility.ToJson(rapport, true));
                bool incomplet = rapport.niveaux.Any(n => !n.rejeu.complet || !n.traceIdentique ||
                    n.passages.Count != n.rejeu.visitesAttendues * 2 || n.passages.Any(p => p.echantillons == 0));
                code = incomplet ? 2 : rapport.niveaux.Any(n => !n.importValide ||
                    n.passages.Any(p => p.intersections > 0)) ? 1 : 0;
            }
            catch (Exception e) { Debug.LogException(e); }
            finally
            {
                contacts?.Dispose();
                EditorApplication.ExitPlaymode();
            }
        }

        static Palier ObserverNiveau(ParkCatalog catalog, ParkSheet sheet, ParkSpec spec, int index, int n, PoseVisiteur pose)
        {
            var scenario = new Palier { niveau = n };
            var batiment = spec.facilities[index];
            var racine = new GameObject("Contrôle N" + n);
            var camera = new GameObject("Objectif de diagnostic").AddComponent<Camera>();
            camera.transform.SetParent(racine.transform);
            camera.enabled = false;
            camera.orthographic = true;
            camera.farClipPlane = 180;
            var soleil = new GameObject("Jour").AddComponent<Light>();
            soleil.transform.SetParent(racine.transform);
            soleil.type = LightType.Directional;

            // ParkCrowd calcule les matrices envoyées au shader. Les tenues sont
            // rendues ensuite à partir de ces données, au moment du contact.
            var catalogueDiagnostic = Object.Instantiate(catalog);
            catalogueDiagnostic.outfits = Array.ConvertAll(catalog.outfits, o => new OutfitEntry { key = o.key });
            ParkWorld monde = null;
            ContactMaillage decor = null;
            var tenues = Array.ConvertAll(catalog.outfits, o => new Tenue(o.mesh));
            int tenuesVille = catalog.outfits.Count(o => o.key.StartsWith("ville-", StringComparison.Ordinal));
            int tenuesParc = catalog.outfits.Count(o => o.key.StartsWith("parc-", StringComparison.Ordinal));
            var passages = new Dictionary<(int, int, Phase), Passage>();
            try
            {
                monde = new ParkWorld(catalogueDiagnostic, sheet, spec, racine.transform, camera, soleil);
                scenario.rejeu = RejeuParc.Jouer(spec, index, n, graine, jeu =>
                {
                    var foule = monde.Crowd;
                    foule.Capture(jeu);
                    if (decor == null)
                    {
                        decor = Installer(monde, racine.transform, camera, jeu, sheet, batiment, scenario);
                        scenario.image = $"n{n}-modele.png";
                        Photo(camera, new Vector3(batiment.x, 1.1f, batiment.z), 10.2f, 46, -11.5f, scenario.image);
                    }
                    foule.Draw(1, ParkSession.StepSeconds, false, camera);
                    foreach (var v in jeu.Visitors)
                    {
                        if (v.goal != index || v.level != n || v.slot < 0 ||
                            (v.phase != Phase.Access && v.phase != Phase.Leave)) continue;
                        var cle = (v.id, v.slot, v.phase);
                        if (!passages.TryGetValue(cle, out var mesure))
                        {
                            mesure = new Passage { visiteur = v.id, guichet = v.slot + 1,
                                phase = v.phase == Phase.Access ? "arrivée" : "sortie" };
                            passages.Add(cle, mesure);
                        }
                        int tenue = v.dressed && tenuesParc > 0 ? tenuesVille + v.look % tenuesParc : v.look % tenuesVille;
                        if (!foule.Position(v.id, out var origine)) throw new InvalidOperationException("Acteur absent");
                        pose.Lire(foule, tenue, origine, out var rac, out var clips);
                        var mesh = tenues[tenue];
                        pose.Poser(mesh, rac, clips);
                        mesure.echantillons++;
                        if (!decor.Chercher(mesh.poses, mesh.triangles, origine.y + AuDessusDesPieds, out var impact)) continue;
                        contacts.WriteLine(FormattableString.Invariant($"{n},{v.id},{v.slot+1},{mesure.phase},{jeu.Tick},{impact.x:F4},{impact.y:F4},{impact.z:F4}"));
                        mesure.dernierContact = jeu.Tick;
                        if (mesure.intersections++ != 0) continue;
                        mesure.premierContact = jeu.Tick;
                        mesure.premierPoint = impact;
                        mesure.axeAuContact = origine;
                        mesure.image = $"n{n}-{v.phase.ToString().ToLowerInvariant()}-g{v.slot+1}.png";
                        Preuve(camera, mesh, catalog.palette, impact, mesure.image);
                    }
                });
                scenario.passages = passages.Values.OrderBy(x => x.guichet).ThenBy(x => x.phase, StringComparer.Ordinal).ToList();
                var temoin = RejeuParc.Jouer(spec, index, n, graine, _ => {});
                scenario.traceIdentique = temoin.signature == scenario.rejeu.signature && temoin.complet;
                return scenario;
            }
            finally
            {
                monde?.Dispose();
                racine.SetActive(false);
                Object.Destroy(racine);
                Object.Destroy(catalogueDiagnostic);
            }
        }

        static ContactMaillage Installer(ParkWorld monde, Transform racine, Camera camera, ParkSession jeu,
                                          ParkSheet sheet, FacilitySpec f, Palier n)
        {
            monde.Draw(jeu, 1, 0, true, camera, 31);
            var t = racine.Find($"Parc/{f.id}/{f.id}_{n.niveau}");
            if (!t) throw new InvalidOperationException("Niveau absent du parc");
            var proche = t.Find("Proche").GetComponent<MeshFilter>();
            var loin = t.Find("Loin").GetComponent<MeshFilter>();
            n.lodProche = proche.GetComponent<MeshRenderer>().enabled && !loin.GetComponent<MeshRenderer>().enabled;
            monde.Draw(jeu, 1, 0, true, camera, 60);
            n.lodLoin = !proche.GetComponent<MeshRenderer>().enabled && loin.GetComponent<MeshRenderer>().enabled;
            monde.Draw(jeu, 1, 0, true, camera, 31);
            var s = sheet.stages.Single(x => x.id == f.id && x.level == n.niveau);
            if (s.boite == null || s.boite.Length != 6) throw new InvalidOperationException("Cotes de référence manquantes");
            var b = proche.sharedMesh.bounds;
            var min = new Vector3(s.boite[0], s.boite[1], s.boite[2]);
            var max = new Vector3(s.boite[3], s.boite[4], s.boite[5]);
            n.origine = t.position;
            n.echelle = t.lossyScale;
            n.borneMin = b.min;
            n.borneMax = b.max;
            n.erreurPivotM = Vector3.Distance(n.origine, new Vector3(f.x, 0, f.z));
            n.ecartFicheM = Mathf.Max((b.min-min).magnitude, (b.max-max).magnitude);
            n.trianglesProche = proche.sharedMesh.triangles.Length / 3;
            n.trianglesLoin = loin.sharedMesh.triangles.Length / 3;
            n.importValide = n.lodProche && n.lodLoin && n.ecartFicheM <= TolImport &&
                n.erreurPivotM <= .001f && Vector3.Distance(n.echelle, Vector3.one) <= .001f &&
                n.trianglesLoin > 0 && n.trianglesProche > 0;
            return new ContactMaillage(proche.sharedMesh, proche.transform.localToWorldMatrix);
        }

        sealed class Tenue
        {
            public readonly Vector3[] source, poses;
            public readonly Vector2[] uv;
            public readonly int[] articulations, triangles;
            public Tenue(Mesh m)
            {
                source = m.vertices;
                poses = new Vector3[m.vertexCount];
                uv = m.uv;
                articulations = Array.ConvertAll(m.uv2, p => Mathf.RoundToInt(p.x));
                triangles = m.triangles;
            }
        }

        // Les matrices des tenues proviennent du même calcul Motion que le rendu.
        // On réévalue côté CPU l'interpolation bilinéaire de la texture RGBAHalf
        // et le mélange de poses de ParkCrowd.shader pour mesurer les triangles.
        sealed class PoseVisiteur
        {
            delegate void Mouvement(string pose, string part, float angle, out Vector3 turn, out Vector3 shift);
            const BindingFlags Prive = BindingFlags.NonPublic;
            readonly FieldInfo instances = typeof(ParkCrowd).GetField("places", Prive | BindingFlags.Instance);
            readonly FieldInfo etats = typeof(ParkCrowd).GetField("states", Prive | BindingFlags.Instance);
            readonly Matrix4x4[,] os;
            readonly Matrix4x4[] transformees;

            public PoseVisiteur(ParkSheet sheet)
            {
                var t = typeof(ParkCrowd);
                int frames = (int)t.GetField("Frames", Prive | BindingFlags.Static).GetRawConstantValue();
                var motion = (Mouvement)t.GetMethod("Motion", Prive | BindingFlags.Static).CreateDelegate(typeof(Mouvement));
                int parts = sheet.articulations.Length;
                os = new Matrix4x4[sheet.poses.Length * (frames + 1), parts];
                transformees = new Matrix4x4[parts];
                var posesMonde = new Matrix4x4[parts];
                for (int p = 0; p < sheet.poses.Length; p++)
                {
                    var compos = sheet.poses[p];
                    for (int f = 0; f <= frames; f++)
                    {
                        float angle = f / (float)frames * Mathf.PI * 2;
                        for (int j = 0; j < parts; j++)
                        {
                            var a = sheet.articulations[j];
                            var r = compos.rotations;
                            var q = new Quaternion(r[4*j], r[4*j+1], r[4*j+2], r[4*j+3]);
                            motion(compos.nom, a.nom, angle, out var turn, out var shift);
                            var local = Matrix4x4.TRS(new Vector3(a.x, a.y, a.z) + shift, q * Quaternion.Euler(turn), Vector3.one);
                            var m = a.parent < 0 ? local : posesMonde[a.parent] * local;
                            posesMonde[j] = m;
                            for (int k = 0; k < 3; k++)
                                for (int col = 0; col < 4; col++)
                                    m[k,col] = Mathf.HalfToFloat(Mathf.FloatToHalf(m[k,col]));
                            os[p*(frames+1)+f, j] = m;
                        }
                    }
                }
            }

            public void Lire(ParkCrowd foule, int tenue, Vector3 origine, out Matrix4x4 rac, out Vector4 clips)
            {
                var inst = ((List<Matrix4x4>[])instances.GetValue(foule))[tenue];
                var states = ((List<Vector4>[])etats.GetValue(foule))[tenue];
                int trouve = -1;
                for (int i = 0; i < inst.Count; i++)
                {
                    Vector3 p = inst[i].GetColumn(3);
                    if ((p-origine).sqrMagnitude > 1e-10f) continue;
                    if (trouve >= 0) throw new InvalidOperationException("Deux acteurs à la même position pour cette tenue");
                    trouve = i;
                }
                if (trouve < 0) throw new InvalidOperationException("Matrice de l'acteur introuvable");
                rac = inst[trouve];
                clips = states[trouve];
            }

            Matrix4x4 Ligne(float ligne, int partie)
            {
                int i = Mathf.FloorToInt(ligne);
                int j = Mathf.Min(i + 1, os.GetLength(0) - 1);
                return Melanger(os[i,partie], os[j,partie], ligne-i);
            }

            static Matrix4x4 Melanger(Matrix4x4 a, Matrix4x4 b, float t)
            {
                for (int i = 0; i < 3; i++)
                    a.SetRow(i, Vector4.LerpUnclamped(a.GetRow(i), b.GetRow(i), t));
                return a;
            }

            public void Poser(Tenue tenue, Matrix4x4 rac, Vector4 clips)
            {
                for (int i = 0; i < transformees.Length; i++)
                    transformees[i] = rac * Melanger(Ligne(clips.x, i), Ligne(clips.y, i), clips.z);
                for (int i = 0; i < tenue.source.Length; i++)
                    tenue.poses[i] = transformees[tenue.articulations[i]].MultiplyPoint3x4(tenue.source[i]);
            }
        }

        static void Preuve(Camera camera, Tenue tenue, Material palette, Vector3 impact, string fichier)
        {
            var acteur = new GameObject("Pose au premier contact");
            var mesh = new Mesh { name = "Tenue posée au tick observé", vertices = tenue.poses,
                triangles = tenue.triangles, uv = tenue.uv };
            mesh.RecalculateNormals();
            acteur.AddComponent<MeshFilter>().sharedMesh = mesh;
            acteur.AddComponent<MeshRenderer>().sharedMaterial = palette;
            var repere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            repere.name = "Point mesuré";
            repere.transform.position = impact;
            repere.transform.localScale = Vector3.one * .075f;
            var rouge = new Material(Shader.Find("Unlit/Color")) { color = new Color(.95f, .03f, .25f) };
            repere.GetComponent<MeshRenderer>().sharedMaterial = rouge;
            try { Photo(camera, impact, 1.65f, 19, 53, fichier); }
            finally
            {
                acteur.SetActive(false);
                repere.SetActive(false);
                Object.Destroy(acteur);
                Object.Destroy(repere);
                Object.Destroy(mesh);
                Object.Destroy(rouge);
            }
        }

        static void Photo(Camera camera, Vector3 centre, float hauteur, float angle, float cap, string fichier)
        {
            camera.transform.rotation = Quaternion.Euler(angle, cap, 0);
            camera.transform.position = centre - camera.transform.forward * 90;
            camera.orthographicSize = hauteur / 2;
            var tex = RenderTexture.GetTemporary(900, 600, 24);
            var pixel = new Texture2D(tex.width, tex.height, TextureFormat.RGB24, false);
            var avant = RenderTexture.active;
            try
            {
                camera.targetTexture = tex;
                camera.Render();
                RenderTexture.active = tex;
                pixel.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                pixel.Apply();
                File.WriteAllBytes(Path.Combine(sortie, fichier), pixel.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = avant;
                RenderTexture.ReleaseTemporary(tex);
                Object.Destroy(pixel);
            }
        }
    }
}
