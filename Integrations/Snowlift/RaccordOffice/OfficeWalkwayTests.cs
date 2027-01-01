using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Snowlift.Tests
{
    public sealed class OfficeWalkwayTests
    {
        [Test]
        public void SinglePathReachesOfficeWithoutMovingTheCrossing()
        {
            var method=typeof(StationLayout).GetMethod("OfficeWalkMesh",BindingFlags.Static|BindingFlags.NonPublic);
            Assert.NotNull(method);
            var mesh=(Mesh)method.Invoke(null,null);
            try
            {
                Assert.AreEqual(-21f,mesh.bounds.min.z,.002f);
                Assert.Greater(mesh.bounds.max.z,-2.01f);
                Assert.AreEqual(StationLayout.CrossingX,mesh.bounds.center.x,.002f);
                var v=mesh.vertices;var t=mesh.triangles;
                bool Covered(Vector3 p)
                {
                    for(int i=0;i<t.Length;i+=3)
                    {
                        var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];
                        bool Inside(Vector3 u,Vector3 w)=>Vector3.Cross(w-u,p-u).y>=-.00001f;
                        if(Vector3.Cross(b-a,c-a).y>0 && Inside(a,b) && Inside(b,c) && Inside(c,a))return true;
                    }
                    return false;
                }
                for(float z=-20.55f;z<=-1.74f;z+=.075f)
                foreach(float x in new[]{12.41f,12.68f,12.95f})
                    Assert.IsTrue(Covered(new Vector3(x,StationLayout.OfficeWalkHeight,z)),"Passage discontinu");
                Assert.Less(mesh.bounds.max.x,13.27f-.08f);
                foreach(var n in mesh.normals)Assert.Greater(n.y,.99f);
            }
            finally{Object.DestroyImmediate(mesh);}
        }
    }
}
