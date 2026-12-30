using UnityEngine;
using UnityEditor.SceneManagement;
using System.IO;
public static class Rejeu {
    public static void Minute(){
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var essai=new GameObject("Centrifugeuse").AddComponent<Orbite>();
        EditorSceneManager.SaveScene(scene, "Assets/Temoin.unity");
        essai.Init();
        var cible=new RenderTexture(486,864,24);
        essai.vue.targetTexture=cible;
        string sortie=Path.Combine(Application.dataPath,"../Preuves");
        Directory.CreateDirectory(sortie);
        for(int i=1;i<=120;i++){
            essai.Pas(i>=42);
            if(i!=6 && i!=41 && i!=48 && i!=120)continue;
            essai.vue.Render();
            RenderTexture.active=cible;
            var pic=new Texture2D(486,864,TextureFormat.RGB24,false);
            pic.ReadPixels(new Rect(0,0,486,864),0,0);
            pic.Apply();
            File.WriteAllBytes(Path.Combine(sortie,i.ToString("D3")+".png"),pic.EncodeToPNG());
            RenderTexture.active=null;
        }
        File.WriteAllText(Path.Combine(sortie,"minute.json"),JsonUtility.ToJson(essai.j,true));
        if(!essai.j.valide)throw new System.Exception("Incoherence du temoin.");
        Debug.Log("TEMOIN ORBITE VALIDE");
    }
}
