using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MobileTycoon.Park
{
    // Flat shapes: the ground plane and the lines painted on it. Paths are not shapes, see ParkGround.
    sealed class ParkShapes
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> faces = new List<int>();

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            int k = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            for (int i = 0; i < 4; i++) colors.Add(color);
            faces.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }

        public void Rect(float x0, float x1, float z0, float z1, float y, Color color) =>
            Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), color);

        public Mesh Build(string name)
        {
            var normals = new Vector3[points.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetNormals(normals);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
