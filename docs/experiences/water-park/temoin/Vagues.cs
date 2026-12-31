// Prototype de débit indépendant du paquet. Le lecteur de preuve ne lit ni n'écrit de sauvegarde.
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
#endif

public class Vagues : MonoBehaviour
{
#if UNITY_EDITOR
    public static void Build()
    {
        PlayerSettings.companyName = "WaterParkLab";
        PlayerSettings.productName = "Water Park - Temoin Vagues";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,
            "lab.waterpark.tempo.vagues");
        PlayerSettings.defaultScreenWidth = 486;
        PlayerSettings.defaultScreenHeight = 864;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.runInBackground = true;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Vagues").AddComponent<Vagues>();
        // Inclure le matériau standard dans le lecteur.
        var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.SetActive(false);
        EditorSceneManager.SaveScene(scene, "Assets/Vagues.unity");
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Vagues.unity" }, "Build/Vagues.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Échec du témoin");
    }
#endif

    sealed class Bassin
    {
        public int places, dernier, depart = -1, sorties;
        public void Pas(int t, ref int file)
        {
            if (depart >= 0)
            {
                if (t - depart < 780) return;
                sorties += places;
                places = 0;
                depart = -1;
            }
            int n = Math.Min(10 - places, file);
            if (n > 0) { file -= n; places += n; dernier = t; }
            if (places == 10 || (places > 0 && t - dernier >= 60)) depart = t;
        }
    }

    sealed class Parc
    {
        public int t, tickets, solde, achat, file, entree, cabines;
        public int[] fin = new int[2];
        public Queue<int> libres = new Queue<int>();
        public Bassin b = new Bassin();
        public int Caisses => achat == 2 ? 2 : 1;
        public int Duree => achat == 1 ? 135 : 150;
        public void Acheter(int choix)
        {
            int prix = choix == 1 ? 13 : 25;
            if (achat != 0 || solde < prix) return;
            achat = choix;
            solde -= prix;
        }
        public void Pas()
        {
            t++;
            if (t % 60 == 1) entree++;
            for (int i = 0; i < Caisses; i++)
            {
                if (fin[i] == t)
                {
                    fin[i] = 0;
                    tickets++;
                    solde += 4;
                    cabines++;
                }
                if (fin[i] == 0 && entree > 0)
                {
                    fin[i] = t + Duree;
                    entree--;
                }
            }
            while (libres.Count > 0 && libres.Peek() == t) { libres.Dequeue(); file++; }
            while (cabines > 0 && libres.Count < 3) { libres.Enqueue(t + 270); cabines--; }
            b.Pas(t, ref file);
            if (tickets != b.sorties + b.places + file + cabines + libres.Count)
                throw new Exception("Conservation des billets");
        }
    }

    Parc p = new Parc();
    Transform[] gens = new Transform[40];
    Transform seconde, eau;
    string proof;
    float dette;
    static Transform Bloc(float x, float y, float z, float w, float h, float d, string hex)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        o.GetComponent<Renderer>().material.color = c;
        o.transform.position = new Vector3(x,y,z);
        o.transform.localScale = new Vector3(w,h,d);
        return o.transform;
    }

    void Start()
    {
        Application.targetFrameRate = 30;
        var cam = new GameObject("Vue").AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 12;
        cam.transform.rotation = Quaternion.Euler(54,-10,0);
        cam.transform.position = -cam.transform.forward * 30;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.3f,.7f,.6f);
        var sun = new GameObject("Soleil").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(55,-25,0);
        sun.intensity = 1.15f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.gray;
        Bloc(0,-.2f,0,10,.4f,22,"FFD794");
        Bloc(0,.01f,0,3,.1f,18,"FFFBE3");
        Bloc(0,.1f,-8,9,.2f,3,"39506E");
        for (int i=0;i<5;i++) Bloc(-3.4f+1.6f*i,.55f,-8,1,.6f,2,"FFA732");
        Bloc(-1,.5f,-3,1.3f,1,1,"FF6246");
        seconde = Bloc(1,.5f,-3,1.3f,1,1,"FF6246");
        for (int i=0;i<3;i++) Bloc(-1.5f+i*1.5f,.5f,.3f,1.25f,1,1,"16AB97");
        Bloc(0,.22f,5.6f,8.5f,.4f,5.5f,"FFF9DF");
        eau = Bloc(0,.5f,5.6f,8,.25f,5,"11C3E2");
        for(int i=0;i<gens.Length;i++)
            gens[i] = Bloc(0,0,0,.4f,.8f,.4f,i%2 == 0 ? "743C96":"FF9A33");
        string[] args = Environment.GetCommandLineArgs();
        int a = Array.IndexOf(args,"-proof");
        if (a >= 0) { proof = args[a+1]; StartCoroutine(Observer()); }
    }

    void Update()
    {
        if (proof != null) return;
        dette += Time.deltaTime;
        while (dette >= 1f/30) { p.Pas(); dette -= 1f/30; }
    }

    void LateUpdate()
    {
        seconde.gameObject.SetActive(p.Caisses == 2);
        int k=0;
        void Gens(int n,float x,float y,float z,float pas,int colonnes)
        {
            for(int i=0;i<n && k<gens.Length;i++) {
                gens[k].gameObject.SetActive(true);
                gens[k++].position = new Vector3(x+(i%colonnes)*pas,y,z-i/colonnes*.62f);
            }
        }
        float h = p.b.depart < 0 ? 0 : Mathf.Sin(p.t*.2f)*.1f;
        eau.position = new Vector3(0,.5f+h,5.6f);
        Gens(p.b.places,-2,.8f+h,6,1,5);
        Gens(p.file,-3,.5f,2.4f,.6f,11);
        Gens(p.libres.Count,-1.5f,.5f,1.2f,1.5f,3);
        Gens(p.cabines,-2,.5f,-.5f,.65f,7);
        for(int i=0;i<2;i++) if(p.fin[i]>0) Gens(1,-1+i*2,.5f,-3.9f,0,1);
        Gens(p.entree,-3,.5f,-4.7f,.65f,10);
        while(k<gens.Length) gens[k++].gameObject.SetActive(false);
    }

    void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width/486f,Screen.height/864f,1));
        var style = new GUIStyle(GUI.skin.box) {fontSize=21};
        GUI.Box(new Rect(8,12,470,55), $"SALINES    ·    {p.t/30} s    ·    {p.solde} pièces",style);
        GUI.Box(new Rect(8,71,470,49), $"Bassin   {p.b.places}/10     ·     Sorties   {p.b.sorties}",style);
        GUI.Box(new Rect(8,716,470,48), $"{p.tickets} billets    ·    {p.Caisses} guichet(s)    ·    {p.Duree/30f:0.0} s",style);
        var button = new GUIStyle(GUI.skin.button) {fontSize=19};
        if(p.achat == 0) {
            GUI.enabled = p.solde >= 13;
            if(GUI.Button(new Rect(8,774,230,70),"Cadence   13",button)) p.Acheter(1);
            GUI.enabled = p.solde >= 25;
            if(GUI.Button(new Rect(246,774,232,70),"Guichet   25",button)) p.Acheter(2);
            GUI.enabled = true;
        } else if (GUI.Button(new Rect(8,774,470,70),"Rejouer",button)) p = new Parc();
    }

    IEnumerator Photo(string nom)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var img = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(proof,nom+".png"), img.EncodeToPNG());
        Destroy(img);
    }
    IEnumerator Observer()
    {
        var essai = new Bassin();
        for (int t=0;t<=105;t++) {
            int f = t==0 || t==45 ? 1:0;
            essai.Pas(t,ref f);
            if (essai.depart != (t<105 ? -1 : 105)) throw new Exception("Délai partiel");
        }
        var plein = new Bassin();
        int groupe=9;
        plein.Pas(0,ref groupe);
        groupe=2;
        plein.Pas(59,ref groupe);
        if(plein.depart!=59 || groupe!=1) throw new Exception("Dernière place");
        Debug.Log("Partiel 0+45 => 105 / complet 9+2 => 59, attente 1");
        string csv="scenario,tick,achat,billets,recette,solde,baigneurs,sorties,cycleTick\n";
        int reference=0;
        for(int choix=0;choix<=2;choix++) {
            p=new Parc();
            for(int t=1;t<=1800;t++) {
                p.Pas();
                if (t==1051 || t==1052 || t==1800)
                {
                    csv += $"{choix},{t},{p.achat},{p.tickets},{4*p.tickets},{p.solde},{p.b.places},{p.b.sorties},{p.b.depart}\n";
                    if(t==1800 || choix==2) yield return Photo($"cas{choix}_{t}");
                }
                if(t==1051 && choix!=0) p.Acheter(choix);
            }
            if(choix==0) reference=p.tickets;
            else if(p.tickets<=reference || p.b.sorties==0) throw new Exception("Achat sans effet");
        }
        File.WriteAllText(Path.Combine(proof,"minute.csv"),csv);
        Application.Quit();
    }
}
