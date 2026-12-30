using System;
using UnityEngine;
using System.Collections.Generic;

public class Orbite : MonoBehaviour {
    [Serializable] public class Journal {
        public List<string> trace=new List<string>();
        public int sas, vols, pleins, partiels, clients, caisse, avant, apres, capacite, secondes;
        public bool valide;
    }
    public Journal j=new Journal();
    int t, queue, charges, retour=-1, dernier=-1, places=4;
    public Camera vue;
    Transform bras;
    TextMesh etiquette;
    GameObject[] sieges=new GameObject[6], passagers=new GameObject[6], file=new GameObject[16];
    GameObject Forme(string nom, PrimitiveType type, Vector3 pos, Vector3 echelle, string hex, Transform parent=null){
        var g=GameObject.CreatePrimitive(type);
        g.name=nom;
        g.transform.SetParent(parent?parent:transform,false);
        g.transform.localPosition=pos;
        g.transform.localScale=echelle;
        var m=new Material(Shader.Find("Unlit/Color"));
        ColorUtility.TryParseHtmlString("#"+hex,out Color co);
        m.color=co;
        g.GetComponent<Renderer>().sharedMaterial=m;
        return g;
    }
    public void Init(){
        vue=new GameObject("Portrait").AddComponent<Camera>();
        vue.orthographic=true; vue.orthographicSize=10.4f;
        vue.transform.SetPositionAndRotation(new Vector3(0,20,-16), Quaternion.Euler(54,0,0));
        vue.clearFlags=CameraClearFlags.SolidColor;
        vue.backgroundColor=new Color(.025f,.055f,.14f);
        var txt=new GameObject("Tableau");
        txt.transform.SetParent(vue.transform,false);
        txt.transform.localPosition=new Vector3(0,8.2f,3);
        etiquette=txt.AddComponent<TextMesh>();
        etiquette.anchor=TextAnchor.MiddleCenter; etiquette.alignment=TextAlignment.Center;
        etiquette.fontSize=54; etiquette.characterSize=.09f;
        var cube=PrimitiveType.Cube; var roue=PrimitiveType.Cylinder;
        Forme("Piste",cube,new Vector3(0,-.3f,-3),new Vector3(3,.3f,13),"314669");
        Forme("Sas",cube,new Vector3(0,1.9f,-8),new Vector3(4,.48f,1),"FF9840");
        foreach(int s in new[]{-1,1})Forme("Porte",cube,new Vector3(s*1.7f,.9f,-8),new Vector3(.5f,2,1),"C4E9FF");
        bras=new GameObject("Rotor").transform; bras.position=new Vector3(0,0,2);
        Forme("Anneau",roue,Vector3.zero,new Vector3(9,.1f,9),"22E2CF",bras);
        Forme("Plateforme",roue,new Vector3(0,.14f,0),new Vector3(8.7f,.1f,8.7f),"17366B",bras);
        Forme("Pivot",roue,new Vector3(0,.5f,0),new Vector3(2,.5f,2),"FF9840",bras);
        for(int i=0;i<6;i++){
            sieges[i]=Forme("Capsule",roue,Vector3.zero,new Vector3(1.7f,.3f,1.7f),"EDF8FF",bras);
            passagers[i]=Forme("Visiteur",PrimitiveType.Sphere,Vector3.zero,Vector3.one,"FF9840",bras);
        }
        for(int i=0;i<file.Length;i++)file[i]=Forme("File",PrimitiveType.Sphere,new Vector3(i%2-.5f,.5f,-3-i/2*.8f),Vector3.one*.68f,"FF9840");
        Dessin();
    }
    void Note(string s){j.trace.Add(t*0.5f+"s "+s+" solde="+j.caisse);}
    public void Pas(bool achat){
        t++;
        if(t%6==2 && t!=8){j.sas++; queue++; j.caisse+=4; Note("sas +4");}
        if(t==retour){
            j.clients+=charges; j.caisse+=charges*6; Note("retour "+charges+" x6");
            charges=0; retour=-1;
        }
        if(achat && places==4 && j.caisse>=25 && retour<0){
            j.avant=j.caisse; j.caisse-=25; j.apres=j.caisse; places=6; Note("achat N2 -25");
        }
        if(retour<0){
            if(queue>0 && charges<places){queue--; charges++; dernier=t; Note("montee "+charges);}
            if(charges==places || (charges>0 && t-dernier>=4)){
                if(charges==places)j.pleins++; else j.partiels++;
                j.vols++; retour=t+36; Note("depart "+charges+"/"+places+" attente="+(t-dernier)*.5f);
            }
        }
        j.capacite=places; j.secondes=t/2;
        j.valide=j.avant-j.apres==25 && j.pleins>0 && j.partiels>0 && j.caisse==j.sas*4+j.clients*6-25 && j.sas==queue+charges+j.clients;
        Dessin();
    }
    void Dessin(){
        bras.rotation=Quaternion.Euler(0,retour<0?0:(retour-t)*20,0);
        for(int i=0;i<6;i++){
            var p=Quaternion.Euler(0,360*i/places,0)*Vector3.forward*3.1f;
            sieges[i].SetActive(i<places); passagers[i].SetActive(i<charges);
            sieges[i].transform.localPosition=p+Vector3.up*.6f;
            passagers[i].transform.localPosition=p+Vector3.up*1.22f;
        }
        for(int i=0;i<file.Length;i++)file[i].SetActive(i<queue);
        etiquette.text="SPACE DISCOVERY  /  "+t*.5f+" s\n"+j.caisse+" cr    "+charges+" / "+places+" places\n"+(retour<0?"Embarquement":"Vol : "+(retour-t)*.5f+" s");
    }
    float attente;
    void Start(){if(!vue)Init();}
    void Update(){attente+=Time.deltaTime;while(attente>=.5f && t<120){attente-=.5f;Pas(t>=41);}}
}
