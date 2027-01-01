#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using S=Snowlift.StationSimulation;

namespace Snowlift.Tests
{
    public sealed partial class ValleyLayoutPlay
    {
        static void Photo(Camera cam,string name,Vector3 target,float width,float angle=46,float yaw=ValleyCamera.Yaw,int w=1600,int h=1024)
        {
            var args=System.Environment.GetCommandLineArgs();
            int i=System.Array.IndexOf(args,"-proof");
            if(i<0)return;
            var old=cam.targetTexture;
            var previous=RenderTexture.active;
            var output=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,4);
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            float aspect=cam.aspect;
            try
            {
                cam.targetTexture=output;cam.aspect=w/(float)h;
                ValleyCamera.Frame(cam,angle,target,width,yaw);
                cam.Render();RenderTexture.active=output;
                tex.ReadPixels(new Rect(0,0,w,h),0,0);
                File.WriteAllBytes(Path.Combine(args[i+1],name+".png"),tex.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=previous;
                cam.targetTexture=old;cam.aspect=aspect;
                Object.Destroy(tex);
                RenderTexture.ReleaseTemporary(output);
            }
        }

        [UnityTest]
        public IEnumerator SettingsOmitsCharterAndBeginnerSignRenders()
        {
            yield return SceneManager.LoadSceneAsync("ValDesPins");
            yield return null;
            var host=Object.FindFirstObjectByType<StationEntrance>();
            host.enabled=false;
            host.ReducedMotion=true;
            var sim=new S();
            host.SetTestStation(sim);host.Advance(.05);
            host.Hud.Update(Time.unscaledTimeAsDouble);
            host.Hud.ShowSettings();
            yield return null;yield return null;
            var root=host.GetComponent<UIDocument>().rootVisualElement;
            Assert.IsNull(root.Q("bus-200"));
            host.Hud.Back();
            Assert.IsFalse(host.Hud.IsOpen);
            Assert.IsTrue(sim.TryCallCharter());
            Assert.AreEqual(200,sim.Bus?.Visitors);
            for(int i=0;i<240;i++)sim.Step(S.StepSeconds);
            host.Advance(.05);
            Assert.IsTrue(Object.FindFirstObjectByType<BusView>().vehicle.gameObject.activeInHierarchy);

            host.SetTestStation(S.CreateMaximum());host.Advance(.05);
            yield return null;
            Assert.NotNull(GameObject.Find("JardinPanneau").GetComponent<MeshFilter>().sharedMesh);
            Photo(Camera.main,"Panneau-Debutants",new Vector3(53.35f,1.3f,.45f),11,w:900,h:640);
        }

        [UnityTest]
        public IEnumerator SeeValley()
        {
            yield return SceneManager.LoadSceneAsync("ValDesPins");yield return null;
            var host=Object.FindFirstObjectByType<StationEntrance>();
            var cam=Camera.main;
            var sim=S.CreateMaximum();
            host.SetTestStation(sim);host.Advance(.05);
            yield return null;yield return null;
            Photo(cam,"Panorama",new Vector3(8,6,36),212,w:1500,h:1190);
            Photo(cam,"Carte",new Vector3(8,0,40),212,w:486,h:864);
            Photo(cam,"Refuge",new Vector3(40,10,60),32,w:960,h:830);
            Photo(cam,"Jardin",new Vector3(53,5,33),49,w:830,h:1000);
            Photo(cam,"Atelier",new Vector3(29,0,4),43,w:1060,h:636);
            Photo(cam,"Ouest",new Vector3(-40,0,-13),52,w:800,h:960);
            Photo(cam,"Bains",new Vector3(-67,2,18),48,w:880,h:824);
            Photo(cam,"Village",new Vector3(1,.65f,8),32,w:486,h:864);
            Photo(cam,"Col",new Vector3(83,22,108),59,w:940,h:740);
            Photo(cam,"Noire",new Vector3(-38,10,52),33,w:786,h:730);
            void View(string title,float x,float y,float z,float width)
                =>Photo(cam,title,new Vector3(x,y,z),width,w:900,h:640);
            View("Debutants",56,1,1,25);
            View("Tapis",64,9,47,29);
            View("Traverse",74,6,36,21);
            View("Bifurcation",-4,24,110,24);
            View("Rouge",-7,23,102,19);
            View("Portillon",-37,10,53,16);
            View("Acces",14,0,6,19);
            View("Cours",25,10,56,30);
            View("Slalom",38,10,60,21);
            View("Luge",44,0,-29,26);
            View("Parc",-40,0,-29,26);
            View("Ponton",-54,0,3,28);
            View("BainsPres",-65,2,7,23);
            View("Aiguillage",48,0,-4,23);
            View("Arolles",-20,0,5,27);
            View("Sorbiers",82,1,5,29);
            View("File",84,4,23,27);
            View("Sommet",8,10,55,22);
            View("Basse",3,0,3,28);
            View("Crete",73,13,64,33);
            View("Sortie",80,27,114,21);
            View("Virage",-27,17,84,38);
            View("NoireHaut",-41,11,69,29);
            View("RouteNord",35,24,115,53);
            View("RouteEst",95,23,92,42);
            View("TrajetLuge",46,0,-15,28);
            View("TrajetParc",-38,0,-14,31);
            Assert.IsNotNull(Object.FindFirstObjectByType<SpruceView>());
            var surface=GameObject.Find("Descentes").GetComponent<MeshFilter>();
            Assert.IsTrue(surface.GetComponent<Renderer>().sharedMaterial.shader.isSupported);
            int steps=0;
            while(steps++<12000 && !sim.Lessons.crew.Any(c=>c.phase==LessonState.Phase.Down && c.along>4))
                sim.Step(S.StepSeconds);
            Assert.Greater(sim.CurrentPupils,0);
            for(int i=0;i<3;i++)
            {
                if(i>0)for(int j=0;j<52;j++)sim.Step(S.StepSeconds);
                host.Advance(.05);yield return null;
                View("Eleves"+i,40,10,60,21);
                View("Passage"+i,-38,10,53,18);
            }
            Debug.Log($"SNOWLIFT_RESEAU {surface.sharedMesh.vertexCount} sommets, {surface.sharedMesh.triangles.Length/3} triangles, {sim.CurrentPupils} élèves");
            Assert.IsNotNull(S.Restore(sim.Export()));
            host.SetTestStation(new S());host.Advance(.05);yield return null;
        }
    }
}
#endif
