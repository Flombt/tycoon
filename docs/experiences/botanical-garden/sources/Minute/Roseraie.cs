using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public class Roseraie : MonoBehaviour
{
#if UNITY_EDITOR
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var entry = new GameObject("Visite").AddComponent<Roseraie>();
        entry.paint = new Material(Shader.Find("Standard"));
        AssetDatabase.CreateAsset(entry.paint, "Assets/Teintes.mat");
        const string path = "Assets/Visite.unity";
        if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException(path);
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 486;
        PlayerSettings.defaultScreenHeight = 864;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SplashScreen.show = false;
        string file = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Lecteur/Roseraie.exe"));
        var report = BuildPipeline.BuildPlayer(new[] {path}, file, BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new Exception("Échec du lecteur de la roseraie");
    }
#endif

    [Serializable]
    class Round
    {
        public int tick, capacity = 3, interval = 180, duration = 540;
        public int visitors, sold, returned, cash, peak, purchase, debitTick, firstTicket;
        public bool valid = true;
        public List<int> tickets = new List<int>();
        public List<int> end = new List<int>();
        public bool Buy(int option)
        {
            if (cash < 8 || purchase != 0) return false;
            cash -= 8;
            purchase = option;
            debitTick = tick;
            if (option == 1) { capacity = 4; interval = 135; }
            else { duration = 450; interval = 150; }
            return true;
        }
        public void Step()
        {
            tick++;
            if (tick % 120 == 1) visitors++;
            while (returned < sold && tick >= end[returned]) returned++;
            // Une réservation et sa vente sont atomiques. Les visites en cours gardent leur durée.
            if (tick >= 120 * (sold + 1) && sold - returned < capacity &&
                (sold == 0 || tick >= tickets[sold - 1] + interval))
            {
                if (sold == 0) firstTicket = tick;
                end.Add(tick + duration);
                tickets.Add(tick);
                sold++;
                cash += 4;
            }
            peak = Math.Max(peak, sold - returned);
            valid &= sold <= visitors && sold - returned <= capacity && returned <= sold &&
                cash == sold * 4 - (purchase == 0 ? 0 : 8);
        }
    }

    [Serializable]
    class Summary
    {
        public int hz = 30;
        public Round reference = new Round(), extension = new Round(), guides = new Round();
        public bool ok;
    }

    Round live = new Round();
    readonly List<Transform> people = new List<Transform>();
    float pending;
    string folder;

    public Material paint;
    Transform Block(PrimitiveType kind, Vector3 pos, Vector3 size, string html)
    {
        var go = GameObject.CreatePrimitive(kind);
        ColorUtility.TryParseHtmlString("#" + html, out Color c);
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = paint;
        rend.material.color = c;
        go.transform.position = pos;
        go.transform.localScale = size;
        return go.transform;
    }

    static Vector3 Point(float t)
    {
        float a = Mathf.Lerp(-2f, -3f * Mathf.PI + 2f, t);
        return new Vector3(3.2f * Mathf.Cos(a), 0, 1 + 3.2f * Mathf.Sin(a));
    }

    void Start()
    {
        var cam = new GameObject("Vue").AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 10.4f;
        cam.transform.rotation = Quaternion.Euler(46, -11.5f, 0);
        cam.transform.position = new Vector3(0,0,-1.2f) - 25 * cam.transform.forward;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.white * .8f;
        var light = new GameObject("Jour").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);
        light.shadows = LightShadows.Soft;
        Block(PrimitiveType.Cube, new Vector3(0,-.16f,0), new Vector3(50,.3f,50), "9ACB85");
        Block(PrimitiveType.Cylinder, new Vector3(0,-.01f,1),new Vector3(7.7f,.02f,7.7f),"FFE2AE");
        Block(PrimitiveType.Cylinder, new Vector3(0,.09f,1), new Vector3(5,.1f,5),"256653");
        for (int i=0; i<17; i++)
        {
            float a = 2*Mathf.PI*i/17;
            Block(PrimitiveType.Sphere, new Vector3(Mathf.Cos(a)*2,.64f,1+Mathf.Sin(a)*2),
                  Vector3.one * 1.08f, i%3==0 ? "FA9788" : "D3365F");
        }
        Block(PrimitiveType.Cylinder, new Vector3(0,1.3f,1),new Vector3(.3f,1.3f,.3f),"6D3528");
        Block(PrimitiveType.Sphere, new Vector3(0,2.7f,1), new Vector3(2.6f,1.8f,2.6f),"F3668F");
        foreach (float x in new[] {Point(0).x, Point(1).x})
            Block(PrimitiveType.Cube, new Vector3(x,0,-9), new Vector3(1.3f,.02f,14),"FFE2AE");
        Block(PrimitiveType.Cube, new Vector3(-2.87f,.82f,-2.5f),new Vector3(1.35f,1.64f,1.35f),"FFECC9");
        Block(PrimitiveType.Cube, new Vector3(-2.87f,1.76f,-2.5f),new Vector3(1.5f,.28f,1.5f),"127761");
        string[] args = Environment.GetCommandLineArgs();
        int iArg = Array.IndexOf(args, "-rejeu");
        if (iArg >= 0) { folder = args[iArg+1]; StartCoroutine(Replay()); }
    }

    void DrawPeople()
    {
        while (people.Count < live.visitors)
        {
            var body = Block(PrimitiveType.Capsule, Vector3.zero, new Vector3(.43f,.48f,.43f),
                             people.Count%2==0 ? "056D9B" : "FFA629");
            var head = Block(PrimitiveType.Sphere, new Vector3(0,.55f,0), Vector3.one*.46f,"D38A5B");
            head.SetParent(body, true);
            people.Add(body);
        }
        for (int i=0; i<people.Count; i++)
        {
            Vector3 p;
            if (i < live.returned)
                p = Point(1) + Vector3.back * (live.tick - live.end[i]) / 22;
            else if (i < live.sold)
                p = Point((float)(live.tick-live.tickets[i]) / (live.end[i]-live.tickets[i]));
            else p = Point(0) + Vector3.back * Mathf.Max((120*(i+1)-live.tick)/22f, (i-live.sold)*.87f);
            people[i].position = p + Vector3.up*.51f;
        }
    }

    void Update()
    {
        if (folder != null) return;
        pending += Time.deltaTime*30;
        while (pending >= 1) { live.Step(); pending--; }
        DrawPeople();
    }

    IEnumerator Replay()
    {
        var s = new Summary();
        live = s.extension;
        yield return null;
        for (int tick=1; tick<=1800; tick++)
        {
            s.reference.Step(); s.extension.Step(); s.guides.Step();
            if (tick == 330) { live.Buy(1); s.guides.Buy(2); }
            string name = tick == 70 ? "accueil" : tick == 305 ? "service" :
                          tick == 331 ? "achat" : tick == 545 ? "visite" : null;
            if (name == null) continue;
            DrawPeople();
            yield return null;
            yield return new WaitForEndOfFrame();
            var img = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name+".png"), img.EncodeToPNG());
            Destroy(img);
        }
        s.ok = live.valid && s.reference.valid && s.guides.valid && live.firstTicket == 120 &&
               live.debitTick == 330 && s.guides.debitTick == 330 && live.peak == 4 &&
               live.returned > s.reference.returned && s.guides.returned > s.reference.returned;
        File.WriteAllText(Path.Combine(folder,"proof.json"), JsonUtility.ToJson(s,true));
        Application.Quit(s.ok ? 0 : 2);
    }

    void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width/486f, Screen.height/864f,1));
        var style = new GUIStyle(GUI.skin.box) {fontSize=22, alignment=TextAnchor.MiddleCenter};
        GUI.Box(new Rect(15,22,456,62), $"Roseraie  ·  {live.cash} pièces  ·  {live.tick/30} s", style);
        GUI.Box(new Rect(15,646,456,62), $"{live.sold-live.returned}/{live.capacity} en visite   ·   {live.sold} billets",style);
        GUI.enabled = folder == null && live.cash >= 8 && live.purchase == 0;
        var button = new GUIStyle(GUI.skin.button) {fontSize=21};
        if (GUI.Button(new Rect(15,730,220,82),"4e place\n8 pièces",button)) live.Buy(1);
        if (GUI.Button(new Rect(251,730,220,82),"Guide · 15 s\n8 pièces",button)) live.Buy(2);
    }
}
