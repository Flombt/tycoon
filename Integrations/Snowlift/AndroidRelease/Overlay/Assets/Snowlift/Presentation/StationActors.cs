using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snowlift
{
    public sealed partial class StationEntrance
    {
        // Même châssis et même palette pour chaque passage au parking.
        // On repère une fois les seuls emplacements de peinture dans l'import.
        readonly Stack<CarView> garage=new Stack<CarView>();
        CarView AddCar(StationSimulation.Car car)
        {
            CarView view;
            if(garage.Count>0)view=garage.Pop();
            else
            {
                GameObject model=Instantiate(hatchback,movingObjects);
                model.transform.localScale=Vector3.one*.86f;
                GroundDecal.Create(model.transform,new Vector3(.10f,-.018f,-.07f),new Vector2(4.65f,2.35f),groundShade);
                view=new CarView(model.transform,model.GetComponent<RoofRack>());
            }
            view.Assign(car,colors);
            return view;
        }
        void Retire(CarView car)
        {
            car.Park();
            // Deux parkings, deux files d'attente et la transition d'un pas.
            if(garage.Count<36)garage.Push(car);
            else Release(car.Root.gameObject);
        }

        int detail;
        internal void FitDetail()
        {
            float scale=viewCamera.pixelHeight/(2*viewCamera.orthographicSize);
            // Une plage commune évite un va-et-vient pendant le pincement.
            int next=scale<(detail==2?8.6f:7.6f)?2:scale<(detail>0?16f:14.25f)?1:0;
            if(next==detail)return;
            detail=next;
            foreach(var v in guestViews.Values)v.Rig.DisplayAtScale(detail);
        }
        readonly Stack<GuestView> closet=new Stack<GuestView>();
        GuestView AddGuest(StationSimulation.Visitor v)
        {
            GuestView view;
            if(closet.Count>0) view=closet.Pop();
            else
            {
                var puppet=Instantiate(riderPrefab,movingObjects);
                var shadow=GroundDecal.Create(puppet.transform,new Vector3(.06f,.012f,-.04f),new Vector2(.76f,.63f),groundShade);
                view=new GuestView(puppet,shadow,lifts);
            }
            view.Assign(v);
            view.Rig.DisplayAtScale(detail);
            return view;
        }
        void Retire(GuestView guest)
        {
            guest.Park();
            if(closet.Count<128)closet.Push(guest);
            else Release(guest.Root.gameObject);
        }

        sealed class CarView
        {
            readonly RoofRack rack;
            public readonly Transform Root;
            public bool Seen;
            readonly Transform[] wheels;
            readonly List<(MeshRenderer renderer,Material[] entries,int slot)> panels=new();
            public CarView(Transform root,RoofRack rack)
            {
                Root=root;
                this.rack=rack;
                var tyres=new List<Transform>(4);
                foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    var used=renderer.sharedMaterials;
                    for(int i=0;i<used.Length;++i)
                        if(used[i] && used[i].name.Contains("Lift turquoise",StringComparison.OrdinalIgnoreCase))
                            panels.Add((renderer,used,i));
                    if(renderer.name.StartsWith("Wheel ",StringComparison.OrdinalIgnoreCase))tyres.Add(renderer.transform);
                }
                wheels=tyres.ToArray();
            }
            public void Assign(StationSimulation.Car car,Material[] colors)
            {
                Root.name="Voiture "+car.Id;
                foreach(var panel in panels)
                {
                    panel.entries[panel.slot]=colors[car.Paint];
                    panel.renderer.sharedMaterials=panel.entries;
                }
                rack.Bind(wheels,colors);
                Root.gameObject.SetActive(true);
            }
            public void Park()
            {
                rack.Unbind();
                Root.name="Voiture retirée";
                Root.gameObject.SetActive(false);
            }
            static readonly Quaternion Forward=Quaternion.Euler(0,90,0);
            public void Apply(StationSimulation sim,StationSimulation.Car car,float dt,bool reduced)
            {
                Root.SetPositionAndRotation(car.Position,Quaternion.LookRotation(car.Forward,Vector3.up)*Forward);
                rack.Sync(sim,car,dt,reduced);
            }
        }
    }

    public static class GroundDecal
    {
        public static GameObject Create(Transform parent, Vector3 position, Vector2 size, Material material,
            bool world = false)
        {
            GameObject stamp = GameObject.CreatePrimitive(PrimitiveType.Quad);
            stamp.name = "Ombre de contact";
            stamp.transform.SetParent(parent, false);
            if (world) stamp.transform.position = position; else stamp.transform.localPosition = position;
            stamp.transform.localRotation = Quaternion.Euler(90, 0, 0);
            stamp.transform.localScale = new Vector3(size.x, size.y, 1);
            var renderer = stamp.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            // CreatePrimitive adds this type natively, so keep its concrete reference in IL2CPP players.
            var collider = stamp.GetComponent<MeshCollider>();
            if (Application.isPlaying) UnityEngine.Object.Destroy(collider);
            else UnityEngine.Object.DestroyImmediate(collider);
            return stamp;
        }
    }

}
