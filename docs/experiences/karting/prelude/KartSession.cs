using UnityEngine;
using System.IO;
using System;

// Scène indépendante de décision. Ouvrir Sandbox/Assets/Piste.unity et appuyer sur Lecture.
public class KartSession : MonoBehaviour
{
    const int Hz=30;
    [Serializable] public class Race
    {
        public int tick, next=2*Hz, level, sales, cash, departures;
        public int[] start={-1,-1}, end={-1,-1};
        public float Duration => 12*(1-.07f*level);
        public float Gap => 6/(1+.12f*level);
        public bool Buy()
        {
            if(cash<12 || level==4) return false;
            cash-=12;
            level++;
            return true;
        }
        public void Step()
        {
            tick++;
            for(int i=0;i<2;i++)
            {
                if(end[i]==tick) { cash+=12; sales++; start[i]=end[i]=-1; }
                if(start[i]==-1 && tick>=next)
                {
                    start[i]=tick;
                    end[i]=tick+Mathf.CeilToInt(Duration*Hz);
                    next=tick+Mathf.CeilToInt(Gap*Hz);
                    departures++;
                }
            }
        }
        public float Progress(int i) => (float)(tick-start[i])/(end[i]-start[i]);
        public void Until(int seconds) { while(tick<seconds*Hz) Step(); }
    }

    Race race = new Race();
    Transform[] karts = new Transform[2];
    Transform guest;
    float elapsed;
    static Vector3 V(float x,float z,float y=0) => new Vector3(x,y,z);
    const float Radius=3.5f, Arc=Radius*Mathf.PI, Length=18+Arc;
    static Vector3 Point(float t)
    {
        float s=t*Length;
        if(s<9) return V(-Radius,s-3);
        if(s>9+Arc) return V(Radius,6-(s-9-Arc));
        float a=(s-9)/Radius;
        return V(-Radius*Mathf.Cos(a),6+Radius*Mathf.Sin(a));
    }
    static Quaternion Heading(float t) => Quaternion.LookRotation(Point(t+.001f)-Point(t-.001f));
    Transform Box(string label,Vector3 where,Vector3 size,string rgb,Transform parent=null)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=label;
        g.transform.SetParent(parent ?? transform,false);
        g.transform.localPosition=where;
        g.transform.localScale=size;
        ColorUtility.TryParseHtmlString("#"+rgb,out Color c);
        g.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Unlit/Color")){color=c};
        return g.transform;
    }
    void Layout()
    {
        Box("Prairie",V(0,0,-.2f),V(70,70,.3f),"80BB80");
        for(int i=0;i<100;i++)
        {
            float t=(i+.5f)*.01f;
            Quaternion q=Heading(t);
            Box("Bitume",Point(t),V(2.4f,.42f,.10f),"283546").rotation=q;
            for(int j=-1;j<2;j+=2)
                Box("Vibreur",Point(t)+q*V(1.23f*j,0,.06f),V(.24f,.39f,.08f),i%4<2?"EA4638":"FEF1D2").rotation=q;
        }
        Box("Parvis",V(0,-5),V(10,4,.09f),"F5D99A");
        Box("Accueil",V(.7f,-5,.9f),V(2.4f,1.8f,1.8f),"1A7482");
        Box("Toit",V(.7f,-5,1.95f),V(2.8f,2.1f,.32f),"F23F34");
        Box("Parking",V(0,-9),V(10,4,.08f),"596677");
        for(int i=0;i<4;i++) Box("Auto",V(2*i-2,-9,.5f),V(1.5f,2.9f,.93f),i%2==0?"E67940":"FFEBC7");
        guest=Box("Pilote",V(-3.5f,-9,.6f),V(.6f,.6f,1.1f),"FFF3C5");
        for(int i=0;i<2;i++)
        {
            var k=karts[i]=new GameObject("Kart "+i).transform;
            k.SetParent(transform);
            Box("Châssis",V(0,0,.28f),V(1.1f,1.6f,.38f),i==0?"FFBE23":"05C4CB",k);
            Box("Casque",V(0,-.16f,.74f),V(.65f,.65f,.65f),"FFF9DF",k);
            for(int j=0;j<4;j++) Box("Roue",V((j%2-.5f)*1.1f,(j/2-.5f)*1.06f,.25f),V(.25f,.46f,.46f),"102232",k);
        }
        Draw();
    }
    void Draw()
    {
        guest.gameObject.SetActive(race.tick<2*Hz);
        guest.position=V(-Radius,-9+3f*race.tick/Hz,.6f);
        for(int i=0;i<2;i++)
        {
            bool active=race.start[i]>=0;
            karts[i].gameObject.SetActive(active);
            if(active) karts[i].SetPositionAndRotation(Point(race.Progress(i)),Heading(race.Progress(i)));
        }
    }
    void Start() { Layout(); }
    void Update()
    {
        elapsed+=Time.deltaTime;
        while(elapsed>=1f/Hz) { elapsed-=1f/Hz; race.Step(); }
        Draw();
    }
    void OnGUI()
    {
        GUI.Box(new Rect(8,8,300,35),$"Paddock     {race.cash} pièces     {race.sales} arrivées");
        GUI.enabled=race.cash>=12 && race.level<4;
        if(GUI.Button(new Rect(8,Screen.height-70,300,60),$"Mécanos +{race.level}   •   12 pièces\nTour {race.Duration:F2} s   /   Écart {race.Gap:F2} s")) race.Buy();
    }

#if UNITY_EDITOR
    [Serializable] class Results
    {
        public int sales60, baseline60, firstPaidTick, afterBuyCoins;
        public float seconds, gap, minimumDistance=100;
        public bool resumed;
    }
    static void CheckFact(bool ok,string detail) { if(!ok) throw new Exception(detail); }
    static void Photo(Camera cam,string name)
    {
        var target=new RenderTexture(486,864,24);
        cam.targetTexture=target;
        cam.Render();
        RenderTexture.active=target;
        var pixels=new Texture2D(486,864,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,486,864),0,0);
        File.WriteAllBytes(name+".png",pixels.EncodeToPNG());
        RenderTexture.active=null;
        cam.targetTexture=null;
        target.Release();
    }
    public static void Check()
    {
        var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        var demo=new GameObject("Chrono").AddComponent<KartSession>();
        var c=new GameObject("Vision").AddComponent<Camera>();
        c.orthographic=true;
        c.orthographicSize=11;
        c.transform.rotation=Quaternion.Euler(46,-11.5f,0);
        c.transform.position=-c.transform.forward*32;
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,"Assets/Piste.unity");
        demo.Layout();
        var report=new Results();
        var baseline=new Race();
        baseline.Until(60);
        report.baseline60=baseline.sales;
        var r=demo.race;
        Photo(c,"accueil");
        r.Until(10); demo.Draw(); Photo(c,"en-service");
        CheckFact(r.cash==0 && !r.Buy() && r.departures==2,"Réservation");
        r.Until(14);
        report.firstPaidTick=r.tick;
        CheckFact(r.sales==1 && r.cash==12 && r.Buy() && !r.Buy(),"Paiement");
        report.seconds=r.Duration; report.gap=r.Gap; report.afterBuyCoins=r.cash;
        r.Until(23); demo.Draw(); Photo(c,"apres-achat");
        r.Until(60);
        report.sales60=r.sales;
        CheckFact(r.cash==12*(r.sales-1) && r.sales>baseline.sales,"Gain de cadence");
        var stress=new Race{cash=48};
        stress.Until(3);
        for(int i=0;i<4;i++) CheckFact(stress.Buy(),"Amélioration");
        stress.Until(9);
        var restored=JsonUtility.FromJson<Race>(JsonUtility.ToJson(stress));
        while(stress.tick<60*Hz)
        {
            stress.Step(); restored.Step();
            if(stress.start[0]>=0 && stress.start[1]>=0)
                report.minimumDistance=Mathf.Min(report.minimumDistance,Vector3.Distance(Point(stress.Progress(0)),Point(stress.Progress(1))));
            CheckFact(JsonUtility.ToJson(stress)==JsonUtility.ToJson(restored),"Reprise");
        }
        report.resumed=true;
        CheckFact(report.minimumDistance>2,"Rattrapage");
        File.WriteAllText("rapport.json",JsonUtility.ToJson(report,true));
    }
#endif
}
