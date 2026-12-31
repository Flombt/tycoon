using System;

namespace Vallee
{
    // Une liste d'instances d'un même maillage : douze flottants chacune, comme sur le web.
    // position + cap, échelle + inclinaison, teinte + réserve.
    public sealed class Batch
    {
        public const int SIZE = 12;
        public readonly string mesh;
        public readonly bool shadow;
        public int n;
        public bool dirty = true;
        public float[] data = new float[SIZE * 16];
        public object gpu;   // le tampon du moteur, qui n'appartient qu'à lui
        public Batch(string mesh, bool shadow) { this.mesh = mesh; this.shadow = shadow; }
        public Batch Clear() { n = 0; dirty = true; return this; }
        public void Add(double x, double y, double z, double yaw = 0, double sx = 1, double sy = 1, double sz = 1, double pitch = 0, double[] tint = null, double extra = 1)
        {
            int o = n * SIZE;
            if (o + SIZE > data.Length) Array.Resize(ref data, data.Length * 2);
            var d = data;
            d[o] = (float)x; d[o + 1] = (float)y; d[o + 2] = (float)z; d[o + 3] = (float)(yaw + 0.0);
            d[o + 4] = (float)sx; d[o + 5] = (float)sy; d[o + 6] = (float)sz; d[o + 7] = (float)(pitch + 0.0);
            if (tint != null) { d[o + 8] = (float)tint[0]; d[o + 9] = (float)tint[1]; d[o + 10] = (float)tint[2]; } else d[o + 8] = d[o + 9] = d[o + 10] = 1;
            d[o + 11] = (float)extra;
            n++;
            dirty = true;
        }
    }
    public sealed class Sun { public double[] dir, color, sky, bounce, clear; public double night; }
    // Ce que la scène demande au moteur. Kit.cs le fait avec Unity ; Tests/ le remplace pour comparer au web.
    public interface IEngine
    {
        bool Has(string mesh);
        void Upload(string mesh, Model model);
        void Render(Look view, Sun sun, System.Collections.Generic.List<Batch> batches, Batch halos, double time, int flakes, double pixel);
    }
}
