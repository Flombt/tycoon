using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System;

public class Grimpe : MonoBehaviour
{
    public Shader shader;
    readonly Dictionary<string,Material> palette = new Dictionary<string,Material>();
    readonly Transform[] grimpeurs = new Transform[4];
    readonly float[] departs = new float[4];
    readonly List<string> journal = new List<string>();
    int voies=2, solde=126, termines, actifs, entrees;
    float t;
    string sortie;
    const string bleu="10374D", corail="F56548", turquoise="11B6AC", creme="FFF3BD";

    static Color Teinte(string rgb) {ColorUtility.TryParseHtmlString("#"+rgb, out var c); return c;}
    Transform Forme(float x,float y,float z,float w,float h,float d,string rgb,PrimitiveType type=PrimitiveType.Cube)
    {
        var g = GameObject.CreatePrimitive(type);
        g.transform.position = new Vector3(x,y,z);
        g.transform.localScale = new Vector3(w,h,d);
        if (!palette.TryGetValue(rgb,out var mat))
        {
            mat = new Material(shader){color=Teinte(rgb)};
            palette[rgb]=mat;
        }
        g.GetComponent<Renderer>().sharedMaterial=mat;
        return g.transform;
    }

    static float Centre(int i) => (i-1.5f)*2.1f;
    void Mur(int debut,string couleur)
    {
        float centre=Centre(debut)+1.05f;
        Forme(centre,2.55f,0,4,5.1f,.62f,couleur);
        Forme(centre,5.14f,0,4.14f,.22f,.75f,creme);
        Forme(centre,.08f,-1.6f,4,.16f,2.5f,bleu);
        for(int i=debut;i<debut+2;i++)
        {
            float x=Centre(i);
            for(int j=0;j<10;j++)
                Forme(x-.43f+(j%2)*.34f,.45f+j*.45f,-.41f,.39f,.21f,.31f,j%3==0?bleu:creme,PrimitiveType.Sphere);
            Forme(x+.52f,2.55f,-.46f,.035f,5,.035f,bleu);
            var grimpeur=new GameObject("Voie "+(i+1)).transform;
            Forme(0,.35f,0,.39f,.46f,.25f,"FFBF23").SetParent(grimpeur);
            Forme(0,.7f,0,.38f,.37f,.37f,"935941",PrimitiveType.Sphere).SetParent(grimpeur);
            Forme(0,.83f,0,.43f,.23f,.45f,creme,PrimitiveType.Sphere).SetParent(grimpeur);
            foreach(int s in new[]{-1,1})
            {
                Forme(.11f*s,.1f,0,.14f,.25f,.2f,bleu).SetParent(grimpeur);
                Forme(.24f*s,.43f+.1f*s,0,.1f,.35f,.2f,bleu).SetParent(grimpeur);
            }
            grimpeurs[i]=grimpeur;
            departs[i]=t+2+(i%2)*1.5f;
        }
    }

    void Start()
    {
        var args=Environment.GetCommandLineArgs();
        int k=Array.IndexOf(args,"-preuve");
        if(k>=0) sortie=args[k+1];
        var cam=new GameObject("Camera").AddComponent<Camera>();
        cam.orthographic=true;
        cam.orthographicSize=10.4f;
        cam.transform.rotation=Quaternion.Euler(46,-11.5f,0);
        cam.transform.position=new Vector3(0,1.8f,-2)-cam.transform.forward*24;
        var soleil=new GameObject("Soleil").AddComponent<Light>();
        soleil.type=LightType.Directional;
        soleil.intensity=1.15f;
        soleil.transform.rotation=Quaternion.Euler(50,27,0);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.64f,.66f,.73f);
        Forme(0,-.2f,0,50,.4f,50,"8CCDA0");
        Forme(0,.02f,-8,2,.05f,14,"F4D6A6");
        Forme(0,.03f,-3.3f,8,.06f,1.5f,"F4D6A6");
        foreach(int s in new[]{-1,1}) Forme(s*1.1f,.9f,-6,.23f,1.8f,.3f,bleu);
        Forme(0,1.85f,-6,2.8f,.38f,.56f,corail);
        Mur(0,corail);
        if(sortie!=null) StartCoroutine(Preuve());
    }
    void Note(string action) => journal.Add(FormattableString.Invariant($"{t:F2},{action},{solde},{voies},{actifs},{termines}"));
    void Acheter()
    {
        if(voies!=2 || solde<55) return;
        solde-=55; voies=4; Mur(2,turquoise); Note("achat_fissure");
    }
    void Update()
    {
        t+=Math.Min(Time.deltaTime,.05f)*(sortie==null?1:3);
        for(int i=0;i<voies;i++)
        {
            float a=t-departs[i];
            if(a>=14)
            {
                actifs--; termines++; solde+=8; Note("retour_"+i);
                departs[i]+=16; a-=16;
            }
            if(a>=0 && !grimpeurs[i].gameObject.activeSelf)
            {
                actifs++; entrees++; solde+=6; Note("billet_"+i);
            }
            grimpeurs[i].gameObject.SetActive(a>=0);
            float h=Mathf.Clamp01(Mathf.Min(a/8,(14-a)/4));
            grimpeurs[i].position=new Vector3(Centre(i)-.3f+.82f*Mathf.Clamp01((a-8)/2),.18f+4*h,-.74f);
        }
    }
    void OnGUI()
    {
        GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/486f,Screen.height/864f,1));
        var style=new GUIStyle(GUI.skin.label){fontSize=22,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        style.normal.textColor=Color.white;
        void Bloc(int y,string texte,string fond){
            GUI.color=Teinte(fond); GUI.DrawTexture(new Rect(24,y,438,66),Texture2D.whiteTexture);
            GUI.color=Color.white; GUI.Label(new Rect(24,y,438,66),texte,style);
        }
        Bloc(38,"Dalle corail      •      "+solde+" pièces",bleu);
        Bloc(124,"En voie   "+actifs+" / "+voies+"      |      Retours   "+termines,bleu);
        Bloc(682,"Billet   6      •      Voie   8      •      14 s",bleu);
        if(voies==2 && GUI.Button(new Rect(24,764,438,66),"")) Acheter();
        Bloc(764,voies==2?"Ouvrir Fissure    ·    55":"Fissure ouverte    ·    2 voies",voies==2?"AE3A36":"096B68");
    }
    IEnumerator Photo(string nom)
    {
        yield return new WaitForEndOfFrame();
        var img=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(sortie,nom+".png"),img.EncodeToPNG()); Destroy(img);
    }
    IEnumerator Preuve()
    {
        Directory.CreateDirectory(sortie);
        journal.Add("secondes,action,solde,voies,actifs,retours");
        Note("depart");
        yield return Photo("accueil");
        yield return new WaitUntil(()=>t>=9);
        yield return Photo("traversee");
        bool ok=actifs==2 && solde==138;
        yield return new WaitUntil(()=>t>=16.5f);
        ok &= termines==1 && solde==146;
        Acheter();
        ok &= solde==91 && voies==4;
        yield return new WaitUntil(()=>t>=23);
        yield return Photo("apres-achat");
        ok &= actifs==4;
        yield return new WaitUntil(()=>t>=34.5f);
        ok &= termines==6 && solde==126+entrees*6+termines*8-55 && t<60;
        Note(ok?"OK":"ECHEC");
        File.WriteAllLines(Path.Combine(sortie,"cycle.csv"),journal);
        Application.Quit(ok?0:1);
    }
}
