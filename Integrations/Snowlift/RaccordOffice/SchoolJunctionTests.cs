using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using static Snowlift.DomainLayout;

namespace Snowlift.Tests
{
    public sealed class SchoolJunctionTests
    {
        static Vector3[] Apron(int seats)
        {
            var method=typeof(StationLayout).Assembly.GetType("Snowlift.GroomingView")
                .GetMethod("SculptSchoolDeparture",BindingFlags.Static|BindingFlags.NonPublic);
            var vertices=new Vector3[76];
            var uv=new Vector2[76];
            for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(-1,0);
            vertices[0]=Slope(0).Position(0);
            method.Invoke(null,new object[]{vertices,uv,seats});
            return vertices;
        }

        [Test]
        public void ContinuousApronPreservesStripEndsAndGrowsWithTheSeats()
        {
            var two=Apron(2);var six=Apron(6);
            var origin=Slope(0).Position(0);
            var right=SnowTracks.Across(0,0);
            float maxTwo=float.MinValue,maxSix=float.MinValue;
            for(int i=1;i<two.Length;i++)
            {
                maxTwo=Mathf.Max(maxTwo,two[i].z);
                maxSix=Mathf.Max(maxSix,six[i].z);
                Assert.IsFalse(float.IsNaN(two[i].x));
            }
            Assert.That(maxTwo,Is.GreaterThan(59f));
            Assert.That(maxSix,Is.GreaterThan(maxTwo+.8f));
            foreach(int i in new[]{2,74})
            {
                var delta=two[i]-origin;delta.y=0;
                Assert.AreEqual(SnowHalfWidth(0,0),delta.magnitude,.002f);
                Assert.AreEqual(two[i],six[i]);
            }
        }
    }
}
