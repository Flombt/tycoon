using UnityEngine;

namespace Snowlift
{
    public sealed partial class LiftSystem
    {
        static void Dress(Carrier c, Variant v, int lift)
        {
            if (lift != 2) ExtendAnchors(c, v.Seats);
            float pitch = DomainLayout.Pitch(lift, v.Seats);
            Bind(c.Jaw, v.Grip);
            Bind(c.Frame, v.Frame); Bind(c.Bar, v.Restraint);
            Bind(c.Shield, v.Shield); Bind(c.ShieldGlass, v.ShieldGlass);
            Bind(c.Windows, v.Windows);
            Bind(c.DoorA, v.Leaf); Bind(c.GlassA, v.LeafGlass);
            Bind(c.DoorB, v.SecondLeaf); Bind(c.GlassB, v.SecondGlass);
            c.Current = v.Stage;
            c.Capacity = v.Seats;
            for (int i = 0; i < c.Seats.Length; ++i)
            {
                bool active = i < v.Seats;
                Visible(c.Seats[i].gameObject, active);
                if (lift == 2) Visible(c.Racks[i].gameObject, active);
                else Bind(c.Rests[i],active?v.Pedal:null);
                if (!active) continue;
                // Use the domain's seat evaluator, not a second set of offsets.
                c.Seats[i].localPosition = DomainLayout.Seat(lift, Vector3.up * DomainLayout.Drop,
                    Vector3.forward, i, v.Seats);
                bool facingBack = lift == 2 && i >= v.Seats / 2;
                c.Seats[i].localRotation = facingBack ? Quaternion.Euler(0, 180f, 0) : Quaternion.identity;
                if (lift == 2) c.Racks[i].localPosition = RackPoint(i, v.Seats, v.RackSide);
                else
                {
                    var rest = c.Rests[i].transform;
                    rest.localPosition = new Vector3(c.Seats[i].localPosition.x+pitch*.5f,.184f,.57f)-BarPivot;
                    rest.localScale = new Vector3(pitch/DomainLayout.SeatPitch, 1, 1);
                }
            }
        }

        void MoveCarrier(Line line, StationSimulation.Chair chair, StationSimulation sim, float speed, bool reduced, int tier)
        {
            int lift = chair.Lift;
            Carrier c = line.Fleet[chair.Id % 100 - 1];
            // Le manifeste ne grandit qu'à vide, au retour à l'atelier.
            Variant v = SeatSkin(line, lift, tier, chair.Capacity);
            if (v.Seats != chair.Capacity) throw new System.InvalidOperationException("Capacité de siège incohérente");
            if (c.Current != v.Stage || c.Frame.sharedMesh != v.Frame) Dress(c, v, lift);

            Vector3 tangent = chair.Forward;
            Vector3 flat = new Vector3(tangent.x, 0, tangent.z);
            Quaternion yaw = flat.sqrMagnitude > .00001f ? Quaternion.LookRotation(flat) : c.Root.rotation;
            c.Root.SetPositionAndRotation(chair.Position - Vector3.up * DomainLayout.Drop, yaw);
            if (tangent.sqrMagnitude > .00001f) c.Clamp.rotation = Quaternion.LookRotation(tangent);

            float unload = DomainLayout.Unload(lift);
            float closed = Closed(chair.Distance, unload, speed);
            // Physical barriers keep their trajectory even with decorative motion disabled.
            if (lift != 2)
            {
                c.Bar.transform.localRotation = Quaternion.Euler(-106f * (1f - closed), 0, 0);
                float support = Ramp(1.69f,2.08f,chair.Distance/speed)*Ramp(1.69f,2.08f,(unload-chair.Distance)/speed);
                var hinges = Quaternion.Euler(0,-90f*(1f-support),0);
                for(int i=0;i<c.Capacity;i++)c.Rests[i].transform.localRotation=hinges;
                if (v.Shield != null)
                    c.Shield.transform.localRotation = Quaternion.Euler(-68f * (1f - closed), 0, 0);
                return;
            }

            float open=sim.CabinDoor(chair);
            c.DoorA.transform.localPosition=Vector3.forward*(open*v.DoorTravel);
            if(v.SecondLeaf!=null)c.DoorB.transform.localPosition=Vector3.back*(open*v.DoorTravel);
            // Les équipements du voyageur restent visibles du chalet à l'arrivée.
            // Le déplacement jusqu'au casier est assuré par son propre gréement.
            for(int i=0;i<c.Skis.Length;i++)Visible(c.Skis[i],false);
        }

        // Old baked arrival meshes have two known snow solids first.
        // Remove those alone, preserving arrows, ramps and chair hardware.
        static Mesh ContinuousArrival(Mesh old)
        {
            if(!old)return old;
            const int layer=32*18,prefix=2*layer;
            var uv=old.uv;
            if(uv.Length<prefix)return old;
            for(int i=0;i<prefix;i++)
            {
                float expected=((i<layer?28:4)+.5f)/35f;
                if(Mathf.Abs(uv[i].x-expected)>.0001f)return old;
            }
            var mesh=Instantiate(old);
            mesh.name=old.name+" - continuous school apron";
            var faces=mesh.triangles;
            var keep=new System.Collections.Generic.List<int>(faces.Length);
            for(int i=0;i<faces.Length;i+=3)
            {
                if(faces[i]<prefix && faces[i+1]<prefix && faces[i+2]<prefix)continue;
                keep.Add(faces[i]);keep.Add(faces[i+1]);keep.Add(faces[i+2]);
            }
            mesh.SetTriangles(keep,0);
            return mesh;
        }

        static void Hardware(Line line, int lift, Variant target, int level, bool unlocked,
            StationSimulation sim, float nearest, float since, float position, bool reset, bool reduced)
        {
            if (reset) line.BoostTick = line.ShopTick = -1000;
            int seats = sim.SeatTarget(lift);
            if (line.Installed != target.Stage || line.LastLevel != level || reset)
            {
                Bind(line.Lower, target.Lower);
                if(lift==0)
                {
                    var previous=line.Upper.sharedMesh;
                    if(previous && previous.name.EndsWith(" - continuous school apron"))Destroy(previous);
                    Bind(line.Upper, ContinuousArrival(target.Upper));
                }
                else Bind(line.Upper, target.Upper);
                Bind(line.LowerRoof, target.LowerRoof);
                Bind(line.UpperRoof, target.UpperRoof);
                line.LowerRoof.transform.localPosition=target.LowerHinge;
                line.UpperRoof.transform.localPosition=target.UpperHinge;
                Bind(line.LowerGlass, target.LowerGlass);
                Bind(line.UpperGlass, target.UpperGlass);
                Bind(line.Supports, target.Supports);
                Bind(line.Drive, target.Wheel);
                Bind(line.Return, target.Wheel);
                for (int i = 0; i < line.RollersMesh.Length; ++i) Bind(line.RollersMesh[i], target.Sheave);
                if (lift != 2) FitGates(line, target, seats);
                else foreach (var gate in line.GateMesh) Bind(gate,null);
                if (!reset && !reduced) line.ShopTick = sim.Tick;
                line.Installed = target.Stage;
                if(line.Belt)Visible(line.Belt.gameObject, target.Stage == 400);
            }
            Visible(line.Running, unlocked);
            Visible(line.Locked, !unlocked);

            float length = DomainLayout.Cable(lift).Length;
            float travelled = reset ? position : Mathf.Repeat(position - line.LastDistance, length);
            if (reset) line.Angle = line.SheaveAngle = line.BeltPhase = 0;
            line.LastDistance = position;
            float sign = lift == 2 ? 1 : -1;
            line.Angle = Mathf.Repeat(line.Angle + sign * travelled / DomainLayout.TurnRadius * Mathf.Rad2Deg, 360f);
            line.SheaveAngle = Mathf.Repeat(line.SheaveAngle + travelled / RollerRadius * Mathf.Rad2Deg, 360f);
            var turn = Quaternion.Euler(0, line.Angle, 0);
            line.DriveWheel.localRotation = turn;
            line.ReturnWheel.localRotation = turn;
            var ascending = Quaternion.Euler(line.SheaveAngle, 0, 0);
            var descending = Quaternion.Euler(-line.SheaveAngle, 0, 0);
            for (int i = 0; i < line.Rollers.Length; ++i)
                line.Rollers[i].localRotation = (i & 1) == 0 ? ascending : descending;

            // Retract flush with the deck, including posts, before an empty wide
            // carrier sweeps the platform. No rigid railing inside the swept circle.
            float window = StationSimulation.ApproachWindow(lift,seats,sim.LiftMetersPerSecond(lift));
            float open = 1 - Ramp(.95f, 1.57f, since) * Ramp(window, window + .47f, nearest);
            if (reduced) open = open > 0 ? 1 : 0;
            if (lift != 2)
                for (int i = 0; i < seats; ++i)
                    line.Gates[i].localPosition = new Vector3(GateX(i, seats, DomainLayout.Pitch(lift, seats)), -.92f * open, 0);

            Retool(line, lift, target, level, sim, reset, reduced);
            if (target.Stage == 400)
            {
                line.BeltPhase = Mathf.Repeat(line.BeltPhase + travelled, .4f);
                line.Belt.localPosition = Vector3.forward * (reduced ? 0f : line.BeltPhase);
            }
        }

        internal static float HingeAngle(float t) =>
            8.5f * (1 - Ramp(0, 14, t)) + 1.15f * Ramp(13, 16, t) * (1 - Ramp(16, 20, t));

        // The hinge is on the uphill edge at departure and the downhill edge
        // at arrival. Only the cowling moves. The drive, rope, guides, decks
        // and occupied vehicle attachments keep their exact world coordinates.
        static void Retool(Line line, int lift, Variant target, int level, StationSimulation sim, bool reset, bool reduced)
        {
            var facility = (Facility)((int)Facility.Turquoise + lift);
            long tick = sim.Tick;
            if (reduced) line.ShopTick = -1000;
            float hinge = HingeAngle(tick - line.ShopTick);
            line.LowerRoof.transform.localRotation = Quaternion.Euler(hinge, 0, 0);
            line.UpperRoof.transform.localRotation = Quaternion.Euler(-hinge, 0, 0);
            if (reset || reduced) line.BoostTick = -1000;
            else if (line.LastLevel != level) line.BoostTick = tick;
            line.LastLevel = level;
            float pulse = 1f - Ramp(0, 10, tick - line.BoostTick);
            float progress = Mathf.Sqrt(level / (float)Balance.MaxLevel(facility));
            line.Progress.localScale = new Vector3(progress, 1 + .52f * pulse, 1);
            line.Gear.localRotation = Quaternion.Euler(0, 0, (reduced?0:-line.SheaveAngle) - level * 9f + 52f * pulse);

            // The fan follows actual cable travel during acceleration.
            float kick = Meter(line.Speed, sim.ActiveLevel(facility, UpgradeAxis.Speed),
                Balance.MaxLevel(facility, UpgradeAxis.Speed), tick, reset, reduced);
            line.Speed.Case.transform.localPosition = new Vector3(0, target.RoofHeight + .07f * kick, -1.02f);
            line.Fan.localRotation = Quaternion.Euler(0, reduced?0:line.SheaveAngle * 2f + kick * 68f, 0);
            if(line.Fare?.Case)
            {
                float push = Meter(line.Fare, sim.ActiveLevel(facility, UpgradeAxis.Fare),
                    Balance.MaxLevel(facility, UpgradeAxis.Fare), tick, reset, reduced);
                line.Fare.Case.transform.localRotation = Quaternion.Euler(-11f * push, 0, 0);
            }
        }

        static float Meter(Instrument instrument, int level, int max, long tick, bool reset, bool reduced)
        {
            if (reset || reduced) instrument.Changed = -1000;
            if (instrument.Level != level)
            {
                int index = Mathf.RoundToInt((instrument.Models.Length - 1) * Mathf.InverseLerp(1,max,level));
                if (instrument.Case.sharedMesh != instrument.Models[index])
                    Bind(instrument.Case, instrument.Models[index]);
                if (!reset && !reduced) instrument.Changed = tick;
                instrument.Level = level;
            }
            float impulse = 1f - Ramp(0, 11, tick - instrument.Changed);
            float angle = Mathf.Lerp(-107f, 107f, Mathf.InverseLerp(1,max,level));
            instrument.Needle.localRotation = Quaternion.Euler(0, angle + 16 * impulse, 0);
            return impulse;
        }
    }
}
