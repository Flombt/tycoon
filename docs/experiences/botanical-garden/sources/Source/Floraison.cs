using System.Collections.Generic;
using MobileTycoon.Park;
using UnityEngine;
using UnityEngine.Rendering;

namespace BelleRive
{
    // Une visite engagée sur le circuit fait butiner un papillon.
    // Les temps de vol viennent exclusivement de la partie, y compris au retour.
    public sealed class Floraison : MonoBehaviour
    {
        ParkGame game;
        Mesh mesh;
        MeshRenderer display;
        int roses = -1, canopy = -1;
        ParkSession previous;
        long lastTick = -1;
        readonly List<Vector3> points = new List<Vector3>(5400);
        readonly List<Color32> colors = new List<Color32>(5400);
        readonly List<int> indices = new List<int>(5400);

        static readonly Color32 Ink = new Color32(23, 23, 44, 255);
        static readonly Color32 Sun = new Color32(255, 188, 21, 255);
        static readonly Color32 Sky = new Color32(32, 181, 255, 255);
        static readonly Color32 Pearl = new Color32(255, 241, 161, 255);
        // Plan de l'aile droite, du thorax au bord antérieur puis au lobe arrière.
        static readonly Vector2[] Edge = {
            new Vector2(.025f,.09f), new Vector2(.32f,.34f), new Vector2(.45f,.28f),
            new Vector2(.41f,.085f), new Vector2(.29f,.008f), new Vector2(.34f,-.163f),
            new Vector2(.21f,-.257f), new Vector2(.03f,-.092f)
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var park = Object.FindFirstObjectByType<ParkGame>();
            if (!park || park.GetComponent<Floraison>()) return;
            park.gameObject.AddComponent<Floraison>().game = park;
        }

        void Prepare(ParkSession session)
        {
            var sites = session.Site.facilities;
            roses = System.Array.FindIndex(sites, f => f.id == "roseraie");
            canopy = System.Array.FindIndex(sites, f => f.id == "canopee");
            if (session.Site.id != "botanical-garden" || !game.catalog.marks)
            {
                enabled = false;
                return;
            }
            var host = new GameObject("Pollinisateurs");
            host.transform.SetParent(transform, true);
            mesh = new Mesh { name = "Papillons de Belle-Rive" };
            mesh.MarkDynamic();
            host.AddComponent<MeshFilter>().sharedMesh = mesh;
            display = host.AddComponent<MeshRenderer>();
            display.sharedMaterial = game.catalog.marks;
            display.shadowCastingMode = ShadowCastingMode.Off;
            display.enabled = false;
        }

        void LateUpdate()
        {
            if (!game || !game.Ready) return;
            var session = game.Session;
            if (!mesh) Prepare(session);
            if (!mesh) return;
            var lens = game.lens;
            if (!game.Preferences.particles || session.State.reducedMotion ||
                lens.pixelHeight < lens.orthographicSize * 19f)
            {
                display.enabled = false;
                lastTick = -1;
                return;
            }
            if (session == previous && lastTick == session.Tick) return;
            previous = session;
            lastTick = session.Tick;
            points.Clear();
            indices.Clear();
            colors.Clear();
            var visitors = session.Visitors;
            for (int i = 0; i < visitors.Count; i++)
            {
                var v = visitors[i];
                if (v.phase != Phase.Ride || v.goal < 0 || (v.goal != roses && v.goal != canopy)) continue;
                var site = session.Site.facilities[v.goal];
                var elapsed = (session.Tick - v.since) * ParkSession.StepSeconds;
                float scale = Mathf.Clamp01(2.4f * Mathf.Min(elapsed, (v.until - session.Tick) * ParkSession.StepSeconds));
                if (scale <= .02f) continue;
                float u = session.RideProgress(v);
                float seed = (v.id % 37) * 2.4f;
                bool tropical = v.goal == canopy;
                Vector3 p;
                // Bandes de fleurs extérieures de la roseraie ou premier plan du figuier.
                if (tropical)
                {
                    p = new Vector3(Mathf.Lerp(-3.37f,3.37f,u),1.96f,-4.21f);
                }
                else
                {
                    float x = Mathf.Clamp01((u-.34f)/.32f);
                    float z = Mathf.Clamp01(Mathf.Min(u,1-u)/.34f);
                    p = new Vector3(Mathf.Lerp(-6.43f,6.43f,x),1.72f+.32f*(v.level-1),Mathf.Lerp(-4.65f,5.48f,z));
                }
                float beat = elapsed * 2.65f + seed;
                p += new Vector3(site.x + .21f*Mathf.Cos(beat), .14f + .13f*Mathf.Sin(beat*1.9f),
                                 site.z + .18f*Mathf.Sin(beat));
                float heading = tropical ? 90 : Mathf.SmoothStep(0,90,(u-.29f)*10) + Mathf.SmoothStep(0,90,(u-.61f)*10);
                float flap = .47f + .72f*Mathf.Sin(elapsed*29 + seed);
                Draw(p, Quaternion.Euler(0,heading + 18*Mathf.Sin(beat),0), scale, flap,
                     tropical || (v.id & 1) == 0 ? Sky : Sun);
            }
            display.enabled = points.Count > 0;
            if (!display.enabled) return;
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
        }

        void Draw(Vector3 p, Quaternion q, float size, float angle, Color32 color)
        {
            var forward = q * Vector3.forward * size;
            var right = q * Vector3.right * size;
            var up = Vector3.up * size;
            var head = p + .18f * forward;
            var tail = p - .19f * forward;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var root = p + sign*.035f*right;
                var top = p + .048f*up;
                var bottom = p - .042f*up;
                Face(head,root,top,Ink);
                Face(tail,root,top,Ink);
                Face(head,root,bottom,Ink);
                Face(tail,root,bottom,Ink);
                var axis = sign*Mathf.Cos(angle)*right + Mathf.Sin(angle)*up;
                var center = p + axis*.164f + forward*.031f;
                for (int i = 0; i < Edge.Length; i++)
                {
                    var a = Edge[i];
                    var b = Edge[(i+1)%Edge.Length];
                    var outer = p + axis*a.x + forward*a.y;
                    var next = p + axis*b.x + forward*b.y;
                    var inner = Vector3.Lerp(center,outer,.79f);
                    var end = Vector3.Lerp(center,next,.79f);
                    Face(center,inner,end,i == 1 ? Pearl : color);
                    Face(inner,outer,next,Ink);
                    Face(inner,next,end,Ink);
                }
            }
        }

        // Les deux côtés des ailes ont leurs propres normales.
        void Face(Vector3 a, Vector3 b, Vector3 c, Color32 tone)
        {
            int k = points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            points.Add(c); points.Add(b); points.Add(a);
            for (int i = 0; i < 6; i++)
            {
                indices.Add(k+i);
                colors.Add(tone);
            }
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }
    }
}
