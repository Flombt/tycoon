using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MobileTycoon.Park.Qualite
{
    // Exécuté dans une copie assemblée, avec le matériau et le modèle importés du jeu.
    public static class VuesEau
    {
        [Serializable] sealed class Relevé
        {
            public string modele, unity, shader, graphique;
            public int trianglesEau, fileRendu, pixelsModifies;
            public bool shaderSupporte;
            public float ecartTempsS;
            public string[] vues;
        }

        static string sortie;
        static string modele;
        static Camera camera;
        static Bounds cadre;
        static Relevé releve;
        static Color32[] premiere;
        static float debut;
        static int code;

        static string Argument(string cle)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, cle);
            if (i < 0 || i + 1 >= args.Length)
                throw new ArgumentException("Argument attendu · " + cle);
            return args[i+1];
        }

        public static void Executer()
        {
            try
            {
                sortie = Argument("-eau-sortie");
                modele = Argument("-eau-modele");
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
                EditorApplication.delayCall += Preparer;
            else if (etat == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.playModeStateChanged -= Etat;
                EditorApplication.delayCall += () => EditorApplication.Exit(code);
            }
        }

        static void Preparer()
        {
            try
            {
                var catalogue = AssetDatabase.LoadAssetAtPath<ParkCatalog>("Assets/Jeu/Scene/Catalogue.asset");
                var modeleEau = catalogue.Model(modele);
                if (modeleEau == null || !modeleEau.water || !modeleEau.near || !catalogue.water)
                    throw new InvalidOperationException("Modèle, géométrie d’eau ou matériau absent · " + modele);
                var site = JsonUtility.FromJson<ParkSpec>(catalogue.site.text);
                var sheet = JsonUtility.FromJson<ParkSheet>(catalogue.sheet.text);
                var f = site.facilities.FirstOrDefault(x => modele.StartsWith(x.id+"_") &&
                    int.TryParse(modele.Substring(x.id.Length+1), out _));
                if (f == null) throw new InvalidOperationException("Implantation du modèle absente.");
                var racine = new GameObject(modele).transform;
                racine.position = new Vector3(f.x, 0, f.z);
                Piece("Berge", modeleEau.near, catalogue.palette, racine);
                var eau = Piece("Eau", modeleEau.water, catalogue.water, racine);
                Piece("Verre", modeleEau.glass, catalogue.glass, racine);
                cadre = racine.Find("Berge").GetComponent<Renderer>().bounds;
                cadre.Encapsulate(eau.bounds);
                var fond = GameObject.CreatePrimitive(PrimitiveType.Plane);
                fond.transform.position = racine.position - Vector3.up*.015f;
                fond.transform.localScale = Vector3.one * 30;
                var m = new Material(Shader.Find("Standard")) { color = ParkTools.Hex(sheet.colors.sol) };
                fond.GetComponent<Renderer>().sharedMaterial = m;
                var soleil = new GameObject("Jour").AddComponent<Light>();
                soleil.type = LightType.Directional;
                soleil.intensity = 1.04f;
                soleil.color = ParkTools.Hex(sheet.colors.soleil);
                soleil.transform.rotation = Quaternion.Euler(49, 35, 0);
                RenderSettings.ambientLight = new Color(.52f, .50f, .46f);
                camera = new GameObject("Caméra de contrôle").AddComponent<Camera>();
                camera.enabled = false;
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = ParkTools.Hex(sheet.colors.lisiere);
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 180;
                var shader = catalogue.water.shader;
                releve = new Relevé { modele=modele, unity=Application.unityVersion,
                    graphique=SystemInfo.graphicsDeviceType.ToString(), shader=shader.name,
                    shaderSupporte=shader.isSupported, fileRendu=catalogue.water.renderQueue,
                    trianglesEau=modeleEau.water.triangles.Length/3,
                    vues=new[]{"eau-vue-jeu-a.png", "eau-vue-jeu-b.png", "eau-vue-rasante.png"} };
                premiere = Prendre(46, -11.5f, releve.vues[0]);
                debut = Time.time;
                EditorApplication.update += Suite;
            }
            catch (Exception e) { Fin(2, e); }
        }

        static Renderer Piece(string nom, Mesh mesh, Material material, Transform racine)
        {
            if (!mesh) return null;
            var instance = new GameObject(nom);
            instance.transform.SetParent(racine, false);
            instance.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = instance.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            return r;
        }

        static void Suite()
        {
            if (Time.time - debut < .55f) return;
            try
            {
                releve.ecartTempsS = Time.time-debut;
                var pixels = Prendre(46, -11.5f, releve.vues[1]);
                for (int i = 0; i < pixels.Length; i++)
                {
                    var a = pixels[i];
                    var b = premiere[i];
                    if (Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b) > 18)
                        releve.pixelsModifies++;
                }
                Prendre(13, 30, releve.vues[2]);
                File.WriteAllText(Path.Combine(sortie,"rendu-unity.json"), JsonUtility.ToJson(releve,true));
                Fin(releve.shaderSupporte ? 0 : 1);
            }
            catch (Exception e) { Fin(2, e); }
        }

        static Color32[] Prendre(float inclinaison, float cap, string nom)
        {
            camera.orthographicSize = Mathf.Max(cadre.size.x, cadre.size.z) * .40f;
            camera.transform.rotation = Quaternion.Euler(inclinaison, cap, 0);
            camera.transform.position = cadre.center - camera.transform.forward * 72;
            var cible = RenderTexture.GetTemporary(900, 600, 24);
            var pixel = new Texture2D(cible.width, cible.height, TextureFormat.RGB24, false);
            var avant = RenderTexture.active;
            try
            {
                camera.targetTexture = cible;
                camera.Render();
                RenderTexture.active = cible;
                pixel.ReadPixels(new Rect(0,0,cible.width,cible.height), 0, 0);
                pixel.Apply();
                File.WriteAllBytes(Path.Combine(sortie,nom),pixel.EncodeToPNG());
                return pixel.GetPixels32();
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = avant;
                RenderTexture.ReleaseTemporary(cible);
                Object.Destroy(pixel);
            }
        }

        static void Fin(int resultat, Exception e = null)
        {
            EditorApplication.update -= Suite;
            if (e != null) Debug.LogException(e);
            code = resultat;
            EditorApplication.ExitPlaymode();
        }
    }
}
