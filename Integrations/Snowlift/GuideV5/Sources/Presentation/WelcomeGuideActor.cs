using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Snowlift
{
    // One purely visual station guide; no visitor ID, reservation, collider or economy.
    // The silhouette intentionally echoes the portrait: golden bobble hat and teal coat.
    internal sealed class WelcomeGuideActor
    {
        static readonly Color32 Ink=new Color32(23,53,74,255), Teal=new Color32(24,163,158,255),
            DarkTeal=new Color32(8,117,118,255), Mint=new Color32(201,240,233,255),
            Gold=new Color32(255,195,79,255), Wool=new Color32(255,230,170,255),
            Coral=new Color32(233,102,88,255), Skin=new Color32(255,198,159,255),
            Cheek=new Color32(245,153,137,255), Hair=new Color32(106,61,50,255),
            Paper=new Color32(255,252,244,255), Pants=new Color32(45,76,98,255);
        const float Size=1.12f, Hip=.685f, LegLength=.31f;
        readonly Transform root, body, head, scarf;
        readonly Transform[] shoulders=new Transform[2], elbows=new Transform[2],
            thighs=new Transform[2], shins=new Transform[2], boots=new Transform[2], eyes=new Transform[2];
        readonly List<Mesh> owned=new List<Mesh>();
        readonly Material paint;
        float phase, blend, stopped, lastTime, breath;
        bool posed, wasWalking, disposed;
        Vector3 lastPosition;
        Vector3 look=Vector3.back;
        internal Vector3 Position => root ? root.position : lastPosition;
#if SNOWLIFT_GUIDE_WALK_REVIEW
        internal float ReviewStridePhase => phase;
        internal float ReviewWalkBlend => blend;
#endif

        internal WelcomeGuideActor(Transform parent)
        {
            root=new GameObject("Léa • guide de la station").transform;
            root.SetParent(parent,false);
            root.localScale=Vector3.one*Size;
            var shader=Resources.Load<Shader>("SnowliftGrooming");
            if(!shader) shader=Shader.Find("Sprites/Default");
            if(!shader) shader=Shader.Find("Standard");
            paint=new Material(shader){name="Léa • palette alpine",hideFlags=HideFlags.DontSave};
            body=Pivot("Manteau",root,new Vector3(0,Hip,0));
            head=Pivot("Visage",body,new Vector3(0,.62f,.016f));
            scarf=Pivot("Écharpe",body,new Vector3(-.12f,.54f,.17f));
            BuildCoat();
            BuildHead();
            BuildScarf();
            for(int i=0;i<2;i++) BuildLimb(i);
            SetVisible(false);
        }

        static Transform Pivot(string name,Transform parent,Vector3 position)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition=position;
            return t;
        }

        void BuildCoat()
        {
            var m=new Pieces();
            m.Form(Ink,0,.115f,0,.235f,.16f,.178f);
            m.Form(DarkTeal,0,.19f,0,.286f,.252f,.207f,soft:.79f);
            m.Form(Teal,0,.324f,.007f,.292f,.25f,.2f,soft:.77f);
            m.Form(DarkTeal,0,.095f,.005f,.278f,.05f,.19f,soft:.72f);
            m.Form(Mint,0,.505f,.014f,.203f,.087f,.162f);
            m.Form(Ink,0,.293f,.199f,.016f,.207f,.013f);
            m.Form(Wool,0,.415f,.211f,.019f,.035f,.016f);
            // Pocket welts and name badge remain legible at gameplay zoom.
            for(int i=0;i<2;i++)
            {
                float s=i==0?-1:1;
                m.Form(Mint,s*.149f,.204f,.181f,.064f,.015f,.012f,Quaternion.Euler(0,0,s*-17));
                m.Form(Ink,s*.193f,.383f,.164f,.027f,.156f,.026f,Quaternion.Euler(0,0,s*-12));
                m.Form(Mint,s*.192f,.401f,.18f,.021f,.118f,.015f,Quaternion.Euler(0,0,s*-12));
            }
            m.Form(Paper,-.102f,.432f,.203f,.058f,.044f,.017f,soft:.75f);
            m.Form(DarkTeal,-.102f,.432f,.218f,.035f,.022f,.009f);
            // Backpack, top flap and the contrasting horizontal pocket.
            m.Form(Ink,0,.31f,-.187f,.226f,.26f,.125f,soft:.71f);
            m.Form(DarkTeal,0,.337f,-.255f,.208f,.22f,.13f,soft:.72f);
            m.Form(Teal,0,.396f,-.31f,.185f,.115f,.082f,soft:.75f);
            m.Form(Mint,0,.21f,-.337f,.155f,.068f,.061f,soft:.75f);
            m.Form(Gold,0,.393f,-.39f,.033f,.045f,.017f);
            Finish(body,m);
        }

        void BuildHead()
        {
            var m=new Pieces();
            m.Form(Hair,0,.092f,-.036f,.23f,.222f,.192f);
            m.Form(Skin,0,.083f,.028f,.207f,.206f,.184f);
            for(int i=0;i<2;i++)
            {
                float s=i==0?-1:1;
                m.Form(Skin,s*.206f,.083f,.008f,.047f,.066f,.045f);
                m.Form(Hair,s*.174f,.17f,.097f,.064f,.108f,.067f,Quaternion.Euler(0,0,s*21));
                m.Form(Cheek,s*.123f,.045f,.175f,.037f,.024f,.014f);
                m.Form(Hair,s*.074f,.157f,.198f,.04f,.011f,.013f,Quaternion.Euler(0,0,s*4));
                eyes[i]=Pivot("Œil",head,new Vector3(s*.078f,.115f,.198f));
                var eye=new Pieces();
                eye.Form(Ink,0,0,0,.023f,.031f,.013f);
                eye.Form(Paper,-.006f,.009f,.011f,.008f,.008f,.004f);
                Finish(eyes[i],eye);
            }
            m.Form(Skin,0,.076f,.204f,.033f,.035f,.028f);
            m.Form(Hair,0,.009f,.185f,.045f,.014f,.012f);
            m.Form(Paper,0,.014f,.197f,.033f,.006f,.004f);
            // The broad brim, knit seams and golden pompom identify her at a distance.
            m.Form(Gold,0,.254f,-.006f,.235f,.172f,.215f,soft:.85f);
            m.Form(Wool,0,.225f,.007f,.245f,.057f,.226f,soft:.72f);
            for(int i=0;i<7;i++)
            {
                float a=i*Mathf.PI*2/7;
                m.Form(Gold,.208f*Mathf.Sin(a),.223f,.2f*Mathf.Cos(a),.019f,.053f,.02f);
            }
            m.Form(Coral,0,.408f,-.015f,.067f,.024f,.063f);
            m.Form(Gold,0,.438f,-.015f,.085f,.078f,.081f);
            m.Form(Wool,-.023f,.46f,.016f,.048f,.047f,.04f);
            Finish(head,m);
        }

        void BuildScarf()
        {
            var m=new Pieces();
            m.Form(Coral,.12f,0,-.055f,.235f,.056f,.172f,soft:.73f);
            m.Form(Coral,0,-.09f,.033f,.061f,.115f,.036f,Quaternion.Euler(0,0,-9),.77f);
            m.Form(Wool,-.012f,-.18f,.035f,.054f,.022f,.035f);
            Finish(scarf,m);
        }

        void BuildLimb(int i)
        {
            float s=i==0?-1:1;
            shoulders[i]=Pivot("Épaule",body,new Vector3(s*.267f,.425f,0));
            elbows[i]=Pivot("Coude",shoulders[i],new Vector3(0,-.23f,0));
            var m=new Pieces();
            m.Form(Teal,0,-.11f,0,.098f,.166f,.104f,soft:.8f);
            m.Form(DarkTeal,0,-.19f,0,.095f,.052f,.098f);
            Finish(shoulders[i],m);
            m=new Pieces();
            m.Form(Teal,0,-.088f,0,.088f,.131f,.093f,soft:.8f);
            m.Form(Mint,0,-.18f,0,.085f,.037f,.087f);
            m.Form(Ink,0,-.226f,.008f,.086f,.077f,.073f);
            m.Form(Ink,-s*.074f,-.207f,.025f,.03f,.043f,.043f);
            Finish(elbows[i],m);
            thighs[i]=Pivot("Cuisse",root,Vector3.zero);
            m=new Pieces();
            m.Form(Pants,0,-.14f,0,.107f,.183f,.112f,soft:.8f);
            Finish(thighs[i],m);
            shins[i]=Pivot("Jambe",root,Vector3.zero);
            m=new Pieces();
            m.Form(Pants,0,-.135f,0,.095f,.175f,.097f,soft:.82f);
            m.Form(DarkTeal,0,-.235f,0,.102f,.061f,.103f);
            Finish(shins[i],m);
            boots[i]=Pivot("Botte",root,Vector3.zero);
            m=new Pieces();
            m.Form(Ink,0,-.041f,.042f,.11f,.065f,.168f,soft:.73f);
            m.Form(Pants,0,.016f,.03f,.103f,.085f,.146f,soft:.79f);
            m.Form(Mint,0,.048f,.125f,.068f,.024f,.029f);
            Finish(boots[i],m);
        }

        void Finish(Transform t,Pieces p)
        {
            var mesh=p.Mesh(t.name);
            owned.Add(mesh);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=t.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial=paint;
            mr.shadowCastingMode=ShadowCastingMode.On;
            mr.receiveShadows=true;
        }

        internal void Place(Vector3 world)
        {
            if(disposed) return;
            root.position=lastPosition=world;
            posed=false; phase=blend=breath=0;
            ApplyPose(false,true,0);
        }

        internal void SetVisible(bool visible)
        {
            if(!disposed && root.gameObject.activeSelf!=visible)
            {
                root.gameObject.SetActive(visible);
                if(visible){posed=false;blend=phase=breath=0;wasWalking=false;}
            }
        }

        internal void Pose(Vector3 position,Vector3 direction,bool walking,bool reduced,float time)
        {
            if(disposed) return;
            float dt=posed?Mathf.Clamp(time-lastTime,0,.10f):0;
            float distance=posed?Vector3.Distance(position,lastPosition):0;
            if(!posed || wasWalking && !walking) stopped=time;
            direction.y=0;
            if(direction.sqrMagnitude>.0001f)
            {
                Vector3 goal=direction.normalized;
                float yaw=Mathf.Atan2(goal.x,goal.z)*Mathf.Rad2Deg;
                float previous=Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg;
                look=Quaternion.Euler(0,(!posed||reduced)?yaw:Mathf.MoveTowardsAngle(previous,yaw,dt*460f),0)*Vector3.forward;
            }
            root.SetPositionAndRotation(position,Quaternion.LookRotation(look,Vector3.up));
            lastPosition=position; lastTime=time;
            posed=true; wasWalking=walking;
            blend=reduced?0:Mathf.MoveTowards(blend,walking?1:0,dt*5.5f);
            // Travel-driven stride, capped to a natural cadence even on accelerated legs.
            phase=Mathf.Repeat(phase+Mathf.Min(distance/.86f,dt*2.35f),1);
            breath+=dt;
            ApplyPose(walking,reduced,Mathf.Max(0,time-stopped));
        }

        void ApplyPose(bool walking,bool reduced,float idleAge)
        {
            float swing=phase*Mathf.PI*2;
            float rise=reduced?0:Mathf.Sin(breath*3)*.008f;
            float y=Hip-.026f*blend*Mathf.Abs(Mathf.Cos(swing))+rise;
            body.localPosition=new Vector3(0,y,0);
            body.localRotation=Quaternion.Euler(blend*5,Mathf.Sin(swing)*blend*3,Mathf.Cos(swing)*blend*2);
            head.localRotation=Quaternion.Euler(-blend*4, reduced?0:Mathf.Sin(breath*1.6f)*3,0);
            scarf.localRotation=Quaternion.Euler(blend*-12,reduced?0:Mathf.Sin(swing)*blend*8,0);
            float waveTime=Mathf.Repeat(idleAge,5.5f);
            float wave=reduced||walking?0:Mathf.Clamp01(waveTime*6)*Mathf.Clamp01((1.85f-waveTime)*4)*(1-blend);
            float blink=reduced?1:Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(breath+1.4f,4.7f)-2.5f)*13);
            for(int i=0;i<2;i++)
            {
                float s=i==0?-1:1, t=Mathf.Repeat(phase+i*.5f,1);
                float forward=Mathf.Cos(t*Mathf.PI*2);
                shoulders[i].localRotation=Quaternion.Euler(-forward*blend*27,0,s*(12+(i==1?125*wave:0)));
                elbows[i].localRotation=Quaternion.Euler(-10-blend*18-(i==1?wave*35:0),0,i==1?Mathf.Sin(idleAge*14)*18*wave:0);
                eyes[i].localScale=new Vector3(1,Mathf.Max(.12f,blink),1);
                PlaceLeg(i,s,y,t);
            }
        }

        void PlaceLeg(int i,float side,float hipY,float t)
        {
            bool plant=t<.5f;
            float transfer=Mathf.Clamp01((t-.5f)*2);
            float z=(plant?.18f-.72f*t:Mathf.Lerp(-.18f,.18f,Mathf.SmoothStep(0,1,transfer)))*blend;
            float lift=plant?0:Mathf.Sin(transfer*Mathf.PI)*.085f*blend;
            var hip=new Vector3(side*.131f,hipY,0);
            var ankle=new Vector3(side*.131f,.106f+lift,z);
            var delta=ankle-hip;
            float length=Mathf.Min(delta.magnitude,2*LegLength-.001f);
            Vector3 axis=delta.normalized;
            Vector3 bend=Vector3.ProjectOnPlane(Vector3.forward,axis).normalized;
            Vector3 knee=hip+axis*length*.5f+bend*Mathf.Sqrt(Mathf.Max(0,LegLength*LegLength-length*length*.25f));
            thighs[i].SetLocalPositionAndRotation(hip,Quaternion.FromToRotation(Vector3.down,knee-hip));
            shins[i].SetLocalPositionAndRotation(knee,Quaternion.FromToRotation(Vector3.down,ankle-knee));
            boots[i].SetLocalPositionAndRotation(ankle,Quaternion.Euler(plant?0:Mathf.Sin(transfer*Mathf.PI)*8*blend,side*3,0));
        }

        internal void Dispose()
        {
            if(disposed) return;
            disposed=true;
            if(root) Release(root.gameObject);
            foreach(var mesh in owned) Release(mesh);
            Release(paint);
        }

        static void Release(Object item)
        {
            if(!item) return;
            if(Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }

        // Colored low-poly ellipsoids share one material and one mesh per joint.
        // Authored at runtime so the current Windows player needs no new asset bundle.
        sealed class Pieces
        {
            readonly List<Vector3> vertices=new List<Vector3>(), normals=new List<Vector3>();
            readonly List<Color32> colors=new List<Color32>();
            readonly List<int> triangles=new List<int>();
            const int Sides=12, Rings=8;
            static float Round(float v,float exponent)=>Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),exponent);
            internal void Form(Color32 color,float x,float y,float z,float rx,float ry,float rz,Quaternion rotation=default,float soft=1)
            {
                if(rotation.x==0 && rotation.y==0 && rotation.z==0 && rotation.w==0) rotation=Quaternion.identity;
                int first=vertices.Count;
                var origin=new Vector3(x,y,z);
                for(int ring=0;ring<=Rings;ring++)
                {
                    float theta=Mathf.PI*ring/Rings;
                    for(int side=0;side<=Sides;side++)
                    {
                        float phi=Mathf.PI*2*side/Sides;
                        Vector3 n=new Vector3(Mathf.Sin(theta)*Mathf.Cos(phi),Mathf.Cos(theta),Mathf.Sin(theta)*Mathf.Sin(phi));
                        Vector3 v=new Vector3(rx*Round(n.x,soft),ry*Round(n.y,soft),rz*Round(n.z,soft));
                        vertices.Add(origin+rotation*v);
                        normals.Add((rotation*new Vector3(Round(n.x,2-soft)/rx,Round(n.y,2-soft)/ry,Round(n.z,2-soft)/rz)).normalized);
                        colors.Add(color);
                    }
                }
                for(int ring=0;ring<Rings;ring++)
                for(int side=0;side<Sides;side++)
                {
                    int a=first+ring*(Sides+1)+side,b=a+1,c=a+Sides+1,d=c+1;
                    if(ring>0){triangles.Add(a);triangles.Add(b);triangles.Add(c);}
                    if(ring<Rings-1){triangles.Add(b);triangles.Add(d);triangles.Add(c);}
                }
            }

            internal Mesh Mesh(string name)
            {
                var m=new Mesh{name="Léa • "+name,hideFlags=HideFlags.DontSave};
                m.SetVertices(vertices); m.SetNormals(normals); m.SetColors(colors);
                m.SetTriangles(triangles,0); m.RecalculateBounds();
                return m;
            }
        }
    }
}
