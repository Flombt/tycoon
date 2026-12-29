using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tycoon.Commerce
{
    // One static deck, one fuselage and two hinges. The source remains editable in Blender.
    public sealed class FlightDeck : IDisposable
    {
        readonly Transform root, body, main, tail;
        readonly Mesh[] parts = new Mesh[4];
        readonly Material paint;
        float phase, angle, speed;
        public bool Landed => phase >= 1;
        public Vector3 Position => root.position;

        public FlightDeck(Transform parent, Vector3 position, float heading = 51)
        {
            root = new GameObject("Hélistation").transform;
            root.SetParent(parent, false);
            root.position = position;
            var data = Resources.Load<TextAsset>("TycoonCommerce/FlightDeck");
            paint = new Material(Resources.Load<Shader>("TycoonCommerce/Deck"));
            using var r = new BinaryReader(new MemoryStream(data.bytes));
            if (r.ReadUInt32() != 0x31304c48) throw new InvalidDataException("Modèle de piste inconnu");
            Transform Piece(string name, Transform link, int index)
            {
                var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                var t = obj.transform;
                t.SetParent(link, false);
                t.localPosition = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                int count = r.ReadInt32();
                if (count < 3 || count > 65000 || count % 3 != 0) throw new InvalidDataException(name);
                var vertices = new Vector3[count];
                var colors = new Color32[count];
                var ids = new int[count];
                for (int i = 0; i < count; i++)
                {
                    vertices[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    colors[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255);
                    ids[i] = i;
                }
                var mesh = parts[index] = new Mesh { name=name, vertices=vertices, colors32=colors, triangles=ids };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                obj.GetComponent<MeshRenderer>().sharedMaterial = paint;
                return t;
            }
            Piece("Aire H", root, 0);
            body = Piece("Hélicoptère", root, 1);
            main = Piece("Rotor principal", body, 2);
            tail = Piece("Anticouple", body, 3);
            body.gameObject.SetActive(false);
            yaw = heading;
        }

        readonly float yaw;

        // Flight always clears the trees vertically before translating. Keep rotor phase continuous.
        public void Draw(float seconds, bool incoming, bool reduced)
        {
            float dt = Mathf.Clamp(seconds, 0, .15f);
            phase = reduced ? (incoming ? 1 : 0) :
                Mathf.MoveTowards(phase, incoming ? 1 : 0, dt / (incoming ? 6.4f : 5.2f));
            if (body.gameObject.activeSelf != (phase > 0)) body.gameObject.SetActive(phase > 0);
            if (phase <= 0) { speed = 0; return; }
            float q = 1 - phase;
            float lift = q * q * (3 - 2 * q);
            float drift = Mathf.Max(0, (q - .40f) / .60f);
            drift = drift * drift * (2 - drift);
            body.localPosition = new Vector3(34 * drift, .20f + 16 * lift, 22 * drift);
            body.localRotation = Quaternion.Euler(-9 * drift, yaw + 11 * drift, 4 * drift);
            speed = reduced ? 0 : Mathf.MoveTowards(speed, phase < 1 ? 570 : 36, dt * 290);
            angle = Mathf.Repeat(angle + dt * speed, 360);
            main.localRotation = Quaternion.Euler(0, angle, 0);
            tail.localRotation = Quaternion.Euler(-3 * angle, 0, 0);
        }

        public void Dispose()
        {
            foreach (var mesh in parts) if (mesh) Object.Destroy(mesh);
            if (paint) Object.Destroy(paint);
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
