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

        // The Blender asset has its tail on +Z, so its physical nose is -Z.
        const float ClearBeforeDrift = .40f;
        const float DriftX = 34, DriftZ = 22;
        float facing;

        static float Drift(float q)
        {
            float d = Mathf.Clamp01((q - ClearBeforeDrift) / (1 - ClearBeforeDrift));
            return d * d * (2 - d);
        }

        float FlightYaw(float q, bool incoming)
        {
            float routeYaw = Mathf.Atan2(DriftX, DriftZ) * Mathf.Rad2Deg;
            // Inbound follows -route, outbound follows +route. Rotate only above the pad.
            float travelYaw = incoming ? routeYaw : routeYaw + 180;
            float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(q / ClearBeforeDrift));
            return yaw + Mathf.DeltaAngle(yaw, travelYaw) * t;
        }

        // Clear the trees vertically, turn in place, then translate nose-first.
        // On an interrupted approach, hold horizontal position until the new cap is safe.
        public void Draw(float seconds, bool incoming, bool reduced)
        {
            float dt = Mathf.Clamp(seconds, 0, .15f);
            float next = reduced ? (incoming ? 1 : 0) :
                Mathf.MoveTowards(phase, incoming ? 1 : 0, dt / (incoming ? 6.4f : 5.2f));
            float targetYaw = FlightYaw(1 - next, incoming);
            facing = reduced || phase <= 0 ? targetYaw : Mathf.MoveTowardsAngle(facing, targetYaw, dt * 180);
            if (!reduced && phase > 0 &&
                Mathf.Abs(Drift(1 - next) - Drift(1 - phase)) > .000001f &&
                Mathf.Abs(Mathf.DeltaAngle(facing, targetYaw)) > 12)
                next = phase;
            phase = next;
            if (body.gameObject.activeSelf != (phase > 0)) body.gameObject.SetActive(phase > 0);
            if (phase <= 0) { speed = 0; return; }
            float q = 1 - phase;
            float lift = q * q * (3 - 2 * q);
            float drift = Drift(q);
            body.localPosition = new Vector3(DriftX * drift, .20f + 16 * lift, DriftZ * drift);
            body.localRotation = Quaternion.Euler(-9 * drift, facing, 4 * drift);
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
