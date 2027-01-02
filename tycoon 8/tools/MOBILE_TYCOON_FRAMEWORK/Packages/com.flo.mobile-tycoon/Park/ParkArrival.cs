using System;
using UnityEngine;

namespace MobileTycoon.Park
{
    // One static mesh for the arrival. All coordinates in the same frame as the
    // path network. No colliders, extra facilities, fake cars or visitor spawns.
    internal sealed class ParkArrival
    {
        readonly ParkShapes mesh = new ParkShapes();
        readonly Color milk = Tint(0xfff3d9), navy = Tint(0x263e58), gold = Tint(0xffbb33);
        readonly Color accent, timber, leaves;
        readonly bool space, shore, cliff, kart, garden;
        static Color Tint(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        internal ParkArrival(ParkSpec site)
        {
            string theme = site.theme?.ToLowerInvariant() ?? "";
            space = theme.Contains("spatial") || theme.Contains("espace");
            shore = theme.Contains("aqua") || theme.Contains("plage") || theme.Contains("marina");
            cliff = theme.Contains("escalade") || theme.Contains("montagne") || theme.Contains("alpin");
            kart = theme.Contains("kart") || theme.Contains("circuit");
            garden = theme.Contains("botani") || theme.Contains("jardin");
            accent = Tint(space ? 0x18b6e2 : kart ? 0xe7453e :
                shore ? 0xff5578 : cliff ? 0xf67432 : 0x008d86);
            timber = Tint(space ? 0x9deaf3 : 0xd8904b);
            leaves = Tint(space ? 0x278f98 : 0x42944b);
        }

        // Chamfered boxes and faceted flower heads share the park's vertex colours.
        void Block(float x, float y, float z, float w, float h, float d, Color c, float bevel = 0)
        {
            float a = w / 2, b = d / 2, k = Mathf.Min(Mathf.Min(a, b) * .85f, bevel);
            var p = new Vector3(x, y, z);
            var up = Vector3.up * h;
            Vector3 V(float dx, float dz) => p + new Vector3(dx, 0, dz);
            var ring = k > 0 ? new[] { V(-a,-b+k), V(-a,b-k), V(-a+k,b), V(a-k,b),
                V(a,b-k), V(a,-b+k), V(a-k,-b), V(-a+k,-b) }
                : new[] { V(-a,-b), V(-a,b), V(a,b), V(a,-b) };
            for (int i = 0; i < ring.Length; i++)
            {
                var u = ring[i]; var v = ring[(i+1) % ring.Length];
                mesh.Quad(u, v, v + up, u + up, c);
            }
            for (int i = 1; i < ring.Length - 1; i += 2)
                mesh.Quad(ring[0] + up, ring[i] + up, ring[i+1] + up, ring[i+2] + up, c);
        }


        // Faceted crowns share one draw call with the planter.
        void Crown(float x, float y, float z, float r, float h, Color c, bool spire = false)
        {
            Vector3 V(int i, float t, float s)
            {
                float a = i * (2 * Mathf.PI / 7) + .28f;
                return new Vector3(x + Mathf.Sin(a)*r*s, y+h*t, z+Mathf.Cos(a)*r*s);
            }
            float neck = spire ? .22f : .74f;
            for (int i=0;i<7;i++)
            {
                var a = V(i,.27f,1);
                var b = V(i+1,.27f,1);
                var c1 = V(i+1,.82f,neck);
                var d = V(i,.82f,neck);
                mesh.Quad(V(i,0,.62f),V(i+1,0,.62f),b,a,Color.Lerp(c, navy, .20f));
                mesh.Quad(a,b,c1,d,(i%3)==1 ? Color.Lerp(c, milk, .08f) : c);
                mesh.Quad(d,c1,V(i+1,1,.04f),V(i,1,.04f),Color.Lerp(c,milk,.14f));
            }
        }

        void Island(float x, float z, float y, float w, float d, bool tall, bool parking = false)
        {
            Block(x,y,z,w,.16f,d,navy,.28f);
            Block(x,y+.16f,z,w-.08f,.18f,d-.08f,milk,.28f);
            Block(x,y+.34f,z,w-.32f,.035f,d-.32f,space ? navy : Tint(0x5e493a),.22f);
            float b = y+.375f;
            if (parking)
            {
                // Incline the sign over the kerb, below the shuttle walk in projection.
                Block(x,b,z,1.32f,.44f,.44f,navy,.06f);
                ParkingPlate(new Vector3(x,b+.255f,z-.44f));
                for (int dir=-1;dir<=1;dir+=2)
                {
                    float u=x+dir*1.14f;
                    Crown(u,b,z,.28f,.47f,leaves);
                    Crown(u,b+.35f,z,.18f,.24f,dir<0 ? gold : milk);
                }
                return;
            }
            if (space)
            {
                for (int k=-1;k<=1;k++)
                {
                    float v = x + (w*.5f-.51f)*k;
                    Block(v,b,z,.50f,.33f,.62f,Tint(0x688da9),.09f);
                    Block(v,b+.33f,z,.33f,(tall ? 1.15f : .48f) + (k==0 ? .43f : 0),.44f,
                          k==0 ? Tint(0x65ffff) : Tint(0x54cade),.11f);
                }
                return;
            }
            if (kart && tall)
            {
                // Paddock tyre stacks.
                for (int k=-1;k<=1;k++)
                    for (int t=0;t<(k==0?4:2);t++)
                    {
                        float u=x+(w*.5f-.57f)*k;
                        Block(u,b+t*.33f,z,.93f,.32f,.93f,(t+k+1)%2==0?navy:accent,.39f);
                        Block(u,b+t*.33f+.32f,z,.51f,.009f,.51f,Tint(0x1d2634),.23f);
                    }
                return;
            }
            if (tall)
            {
                if (shore)
                {
                    Block(x,b,z,.28f,2.1f,.28f,timber,.075f);
                    for (int i=0;i<7;i++)
                    {
                        float a=i*2*Mathf.PI/7;
                        Vector3 f = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        Vector3 r = new Vector3(-f.z,0,f.x);
                        var origin = new Vector3(x,b+2.03f,z);
                        var peak = origin + f*.64f + Vector3.up*(i%2==0?.42f:.62f);
                        var tip = origin+f*1.35f-Vector3.up*.29f;
                        mesh.Quad(origin-r*.06f,origin+r*.06f,peak+r*.33f,peak-r*.33f,leaves);
                        mesh.Quad(peak-r*.33f,peak+r*.33f,tip+r*.03f,tip-r*.03f,Tint(0x82c643));
                    }
                }
                else if (cliff)
                {
                    Crown(x,b,z,.65f,2.42f,leaves,true);
                    Crown(x,b+.84f,z,.53f,2.25f,Tint(0x347457),true);
                }
                else
                {
                    Block(x,b,z,.27f,1.56f,.27f,Tint(0x76513b),.07f);
                    Crown(x,b+1.12f,z,1.00f,1.66f,leaves);
                    Crown(x+.17f,b+1.99f,z-.16f,.56f,1.14f,Tint(0x82bc42));
                    if (garden)
                        for (int i=0;i<6;i++) Crown(x+Mathf.Cos(i)*.78f,b+1.96f,z+Mathf.Sin(i)*.78f,.24f,.37f,i%2==0 ? Tint(0xff6a86) : milk);
                }
            }
            for (int k=-2;k<=2;k++)
            {
                if (k==0 && tall) continue;
                float u=x+k*(w-.94f)*.25f;
                float v=z+(k%2==0?.12f:-.15f);
                float h = (k%2==0 ? .42f : .65f);
                Crown(u,b,v,.37f,h,k%2==0?leaves:Tint(0x87be3d));
                Crown(u,b+h*.76f,v,.19f,.29f,k%2==0 ? gold : k>0?milk:Tint(0xfe5363));
            }
        }


        // Parking sign tilted towards the player to remain readable in portrait.
        void Marker(float x, float z, float floor)
        {
            Block(x,floor,z,.73f,.23f,.69f,navy,.10f);
            Block(x,floor+.23f,z,.16f,1.9f,.16f,navy);
            ParkingPlate(new Vector3(x,floor+2.28f,z));
        }

        void ParkingPlate(Vector3 origin)
        {
            var up = new Vector3(0,.64f,.77f);
            var front = new Vector3(0,.77f,-.64f);
            void Plate(float dx,float dy,float w,float h,float layer,Color color)
            {
                Vector3 c = origin+Vector3.right*dx+up*dy+front*layer;
                Vector3 a = Vector3.right*(w*.5f), b=up*(h*.5f);
                mesh.Quad(c-a-b,c-a+b,c+a+b,c+a-b,color);
            }
            Plate(0,0,1.62f,1.65f,0,milk);
            Plate(0,0,1.44f,1.47f,.022f,Tint(0x095ba3));
            Plate(-.31f,-.01f,.23f,1.13f,.043f,milk);
            Plate(.05f,.445f,.51f,.21f,.043f,milk);
            Plate(.05f,-.02f,.51f,.20f,.043f,milk);
            Plate(.315f,.21f,.21f,.51f,.046f,milk);
        }

        // Openings stay clear for the shuttle platform, the coach and the two pedestrian lanes.
        void Sidewalk(float walk,float edge,float row)
        {
            float v=(edge+row+.76f)*.5f, depth=row+.76f-edge;
            if (depth < .7f) return;
            var paving = space ? Tint(0x98b5ce) : cliff ? Tint(0xdac8ae) : Tint(0xe4ccaa);
            // It ends where the shuttle swings into its bay.
            Block(walk-1.95f,-.028f,v,8.9f,.056f,depth,Tint(0x8f928e),.21f);
            for (int i=3;i<10;i++)
            {
                float x=walk-9.565f+i*1.27f;
                Block(x,.028f,v,1.24f,.014f,depth-.08f,i%3==0?Color.Lerp(paving,milk,.15f):paving,.09f);
                if (x<walk-2.22f)
                    Block(x,.042f,edge+.17f,1.245f,.09f,.32f,kart && i%2==1 ? accent : milk,.035f);
            }
            for (int dir=-1;dir<=1;dir+=2)
            {
                float x=walk+dir*1.89f;
                Block(x,.043f,edge+.57f,.44f,.020f,.83f,space ? accent : gold,.04f);
                for (int i=0;i<3;i++)
                    Block(x,.063f,edge+.31f+.25f*i,.34f,.018f,.06f,milk);
            }
        }

        // Angled paint aligned with each vehicle's final heading, never wider than the bay.
        void Paint(Vector3 center, Vector3 forward)
        {
            Vector3 right = new Vector3(forward.z,0,-forward.x);
            void Stripe(float offset,float run,float w,float d,float h,Color tint)
            {
                var at=center+right*offset+forward*run+Vector3.up*h;
                var a=forward*(d*.5f);
                var b=right*(w*.5f);
                mesh.Quad(at-a-b,at+a-b,at+a+b,at-a+b,tint);
            }
            Stripe(0,0,2.01f,3.31f,0,space?Tint(0x58728a):shore?Tint(0x967253):Tint(0x101e32));
            for (int dir=-1;dir<=1;dir+=2)
            {
                Stripe(.938f*dir,0,.143f,3.26f,.009f,milk);
                Stripe(.69f*dir,-1.56f,.54f,.17f,.009f,milk);
            }
            Stripe(0,1.56f,1.83f,.18f,.009f,space ? accent : gold);
        }

        void Bench(float x, float z)
        {
            Block(x, 0, z, 3.4f, .10f, 1.45f, space ? Tint(0x7d94b4) : Tint(0xcbbba1), .28f);
            foreach (float sign in new[] {-1f, 1f})
            {
                Block(x + sign, .10f, z, .18f, .43f, .70f, navy);
                Block(x + sign, .53f, z + .34f, .14f, .73f, .13f, navy);
                Block(x + sign, .61f, z, .14f, .16f, .75f, navy);
            }
            for (int i = -1; i <= 1; i++) Block(x,.53f,z+i*.24f,2.77f,.114f,.205f,timber,.04f);
            for (int i = 0; i < 2; i++) Block(x,.82f+i*.25f,z+.22f,2.77f,.205f,.109f,timber);
        }

        void Beacon(float x, float z)
        {
            Block(x, 0, z, .6f, .28f, .6f, milk, .12f);
            Block(x, .28f, z, .26f, .55f, .26f, accent);
            Block(x, .83f, z, .135f, 1.8f, .135f, navy);
            Block(x, 2.63f, z, .58f, .12f, .58f, navy);
            Block(x, 2.75f, z, .48f, .52f, .48f, Tint(0xffdf83));
            Block(x, 3.27f, z, .7f, .14f, .7f, navy,.12f);
            Block(x, 3.41f, z, .38f, .17f, .38f, accent,.1f);
        }

        // Legacy scenes without an information pavilion get a physical counter.
        void Office(float x, float z)
        {
            Block(x,0,z,4.2f,.17f,3.8f,milk,.36f);
            Block(x,.17f,z,3.5f,2.12f,2.7f,accent,.19f);
            Block(x,1.12f,z-1.36f,3.1f,1.06f,.08f,navy);
            Block(x,1.02f,z-1.46f,3.4f,.12f,.62f,timber,.06f);
            for (int i=-1;i<=1;i++) Block(x+1.48f*i,1.14f,z-1.43f,.12f,1.16f,.12f,milk);
            Block(x,2.29f,z,4.22f,.22f,3.68f,milk,.32f);
            Block(x,2.51f,z,3.87f,.27f,3.29f,accent,.24f);
            Block(x,2.78f,z,2.05f,.12f,2.05f,Tint(0x1265ac),.58f);
            Block(x,2.9f,z-.24f,.28f,.07f,.88f,milk);
            Block(x,2.9f,z+.55f,.34f,.07f,.34f,milk,.10f);
        }

        // Reserve both sides of the actual crossing, beyond the queue, the return
        // lane and the bus stop. The furniture never sits inside a future bay.
        // The visiting vehicle turns in its own court: a pad that would stand in it is left out.
        internal readonly System.Collections.Generic.List<Bounds> Pads = new System.Collections.Generic.List<Bounds>();

        // What the regular shuttle passes along the pavement.
        internal readonly System.Collections.Generic.List<Bounds> Kerbside = new System.Collections.Generic.List<Bounds>();

        internal ParkShapes Build(ParkSpec site, Bounds info, bool legacy, Rect? court = null)
        {
            if (legacy) Office(info.center.x,info.center.z);
            var gate = Array.Find(site.facilities, f => f.role == "entrance");
            var p = site.parking;
            float walk = site.nodes[p.node].x, curb = p.roadZ + p.roadWidth / 2;
            float row = site.nodes[p.node].z - 1.98f;
            float side = gate.width * .5f + 1.62f;
            float z = gate.z - gate.depth * .5f - 2.5f;
            foreach (float sign in new[] {-1f, 1f})
            {
                float x = gate.x + sign * side;
                if (!(court is Rect lane && lane.Overlaps(new Rect(x - 1.935f, z - 2.45f, 3.87f, 4.9f))))
                {
                    Pads.Add(new Bounds(new Vector3(x,1,z), new Vector3(3.87f,2,4.9f)));
                    Block(x,0,z,3.87f,.044f,4.9f,space ? Tint(0x849fb5) : Tint(0xe4c89e),.42f);
                    Bench(x,z+.55f);
                    Island(x,z-1.18f,.044f,2.68f,1.41f,false);
                    // Use the other end of the bench if the lantern would cover the office.
                    float post = x + sign * 1.42f;
                    if (Mathf.Abs(post - info.center.x) <= info.extents.x + .35f) post = x - sign * 1.42f;
                    Beacon(post,z+1.57f);
                }
                // Keep the crossing, the vehicle bay and the event lane clear.
                if (row > curb + .55f)
                {
                    // The visiting coach turns round beside the east lantern: set it back.
                    bool coach = sign > 0 && !string.IsNullOrWhiteSpace(site.eventName);
                    float post = walk + sign*(coach ? 2.1f : 2.35f), back = row + (coach ? .68f : 0);
                    Beacon(post,back);
                    Kerbside.Add(new Bounds(new Vector3(post,1,back), new Vector3(.7f,2,.7f)));
                }
            }
            if (row > curb + .55f)
            {
                Sidewalk(walk,curb,row);
                // A single planter: further west, the shuttle swings into its bay.
                // Keep its P during construction and every extension when the model
                // supplies the forecourt.
                Island(walk-4.55f,row,.042f,3.12f,1.38f,true,p.levels[0].modelForecourt);
                Kerbside.Add(new Bounds(new Vector3(walk-4.55f,1,row), new Vector3(3.12f,2,1.38f)));
            }
            // Inlaid wayfinding chevrons, flush with the road.
            foreach (int dir in new[]{-1,1})
            {
                // Incoming traffic moves east on the south lane. Returning cars
                // and buses head west on the park side (ParkSession.Traffic).
                float x = walk + dir*6.2f, y = .003f, lane = p.roadZ - dir*1.55f;
                Block(x,y,lane,1.44f,.012f,.18f,milk);
                for (int j=0;j<2;j++)
                {
                    Vector3 a = new Vector3(x + dir*.22f,y+.014f,lane), b = a + Vector3.right*(.54f*dir);
                    Vector3 delta = new Vector3(-.6f*dir,0,j==0 ? .48f : -.48f);
                    if (dir == (j==0 ? 1 : -1)) mesh.Quad(a,a+delta,b+delta,b,milk);
                    else mesh.Quad(a,b,b+delta,a+delta,milk);
                }
            }
            return mesh;
        }


        // Check the whole swept capsule, not just the end position. In particular
        // a seemingly empty bay may be needed for reversing or for a door.
        static bool Clear(ParkingLevel level,float x,float z,float radius)
        {
            bool Misses(float[] way,float padding)
            {
                if (way == null) return true;
                var pos = new Vector2(x,z);
                for (int i=3;i<way.Length;i+=3)
                {
                    var a = new Vector2(way[i-3],way[i-1]);
                    var ab = new Vector2(way[i],way[i+2])-a;
                    float t = Mathf.Clamp01(Vector2.Dot(pos-a,ab)/Mathf.Max(.0001f,ab.sqrMagnitude));
                    if ((pos-a-ab*t).sqrMagnitude<(radius+padding)*(radius+padding)) return false;
                }
                return true;
            }
            foreach (var q in level.places)
                if (!Misses(q.arrive,2.1f) || !Misses(q.back,2.1f) ||
                    !Misses(q.leave,2.1f) || !Misses(q.walk,.64f)) return false;
            return true;
        }

        // Extend just the active surface. Offset by millimetres from the original
        // model to keep paint, wheels and footsteps on the same visible plane.
        void Forecourt(ParkingSpec p,ParkingLevel level,float south,float walk)
        {
            float edge=p.roadZ-p.roadWidth*.5f;
            float left=p.x+level.west+.38f, right=p.x+level.east-.38f;
            float w=right-left, d=edge-south, mx=(left+right)*.5f, mz=south+d*.5f;
            if (w<7 || d<6) return;
            Color curb=space ? Tint(0x61dfe6):cliff ? Tint(0xc8b19e):Tint(0xdbceba);
            Color asphalt=space ? Tint(0x172b43):cliff ? Tint(0x26263b):garden?Tint(0x233440):Tint(0x1f262e);
            Block(mx,-.06f,mz,w,.125f,d,curb,.89f);
            Block(mx,.065f,mz+.15f,w-.62f,.010f,d-.34f,asphalt,.74f);

            // Paving continues around the actual lot. Edging is interrupted
            // wherever an access path reaches the perimeter.
            for (int dir=-1;dir<=1;dir+=2)
            {
                float x=mx+dir*(w*.5f-.20f);
                int n=Mathf.Max(1,Mathf.FloorToInt((d-1.6f)/1.31f));
                float step=(d-1.6f)/n;
                for (int i=0;i<n;i++)
                {
                    float z=south+.80f+(i+.5f)*step;
                    if (!Clear(level,x-p.x,z-p.z,step*.56f)) continue;
                    var c=kart && i%2==0?accent:space && i%3==0?gold:milk;
                    Block(x,.066f,z,.33f,.175f,step-.045f,c,.05f);
                }
                if (!space)
                {
                    float u=mx+dir*(w*.5f-2.22f);
                    for (int k=0;k<4;k++)
                    {
                        float v=south+2.10f+2.35f*k;
                        if (v>edge-2.6f) break;
                        if (!Clear(level,u-p.x,v-p.z,2.04f)) continue;
                        Block(u,.075f,v,3.54f,.063f,2.02f,curb,.55f);
                        Island(u,v,.138f,3.04f,1.74f,true);
                        break;
                    }
                }
            }

            // Stone edging at the back of the lot. Separate paving, no extra bays.
            for(int j=0;j<10;j++)
                Block(mx+(j-4.5f)*(w-2)/10f,.075f,south+.45f,(w-2)/10f-.042f,.05f,.63f,curb,.07f);
            // Paint short dashed centre lines down the true entrance lane.
            float lane=p.x+level.places[0].arrive[0];
            float line=lane+1.02f;
            if (line>left+.65f && line<right-.65f && Mathf.Abs(line-walk)>1)
                for(int j=0;j<4;j++)
                    Block(line,.076f,edge-1.42f-j*1.03f,.105f,.006f,.62f,space?Tint(0x71ffff):milk);
            // Walking lane uses the final straight segment of the actual walk.
            float length=4.2f;
            foreach (var stall in level.places)
            {
                var a=stall.walk;
                if (a==null || a.Length<6 || Mathf.Abs(p.x+a[a.Length-3]-walk)>.25f
                    || Mathf.Abs(p.x+a[a.Length-6]-walk)>.25f) { length=0; break; }
                length=Mathf.Min(length,a[a.Length-1]-a[a.Length-4]);
            }
            if (length>1 && walk>left+1.15f && walk<right-1.15f)
            {
                Block(walk,.075f,edge-length*.5f,1.36f,.011f,length,space?Tint(0x217896):Tint(0xd19c60));
                for (int i=0;i<5;i++)
                    Block(walk,.086f,edge-length*(i+.5f)/5,1.11f,.008f,.12f,space?Tint(0x71ffff):milk);
            }
            if (kart)
            {
                float u=p.x+level.places[0].arrive[0];
                for(int i=0;i<6;i++) for(int j=0;j<2;j++)
                    Block(u+(i-2.5f)*.38f,.075f,edge-.28f-.38f*j,.38f,.012f,.38f,(i+j)%2==0 ? navy : milk);
            }
        }

        // Timber planks, white edge posts and striped harbour bollards. Leave
        // the water visible rather than laying a flat roadway over the basin.
        void Pier(ParkingSpec p,ParkingLevel level,float south)
        {
            float x0=float.MaxValue,x1=float.MinValue;
            foreach(var q in level.places)
            {
                float u=p.x+q.arrive[q.arrive.Length-3];
                x0=Mathf.Min(x0,u);
                x1=Mathf.Max(x1,u);
            }
            if (x1-x0<4) return;
            int n=Mathf.Max(1,Mathf.CeilToInt((x1-x0+4.4f)/.58f));
            float step=(x1-x0+4.4f)/n;
            for (int k=0;k<n;k++)
            {
                float x=x0-2.2f+(k+.5f)*step;
                Block(x,.055f,p.z,step-.027f,.018f,2.85f,k%3==1?Tint(0xca854f):Tint(0xb67546));
            }
            foreach(float dir in new[]{-1f,1f})
            {
                float x=dir<0 ? x0-6.84f : x1+6.84f;
                if (x<p.x+level.west+1.6f || x>p.x+level.east-1.6f || !Clear(level,x-p.x,0,2.16f)) continue;
                Block(x-dir*2.64f,-.35f,p.z,5.25f,.386f,1.23f,timber,.10f);
                for (int j=0;j<5;j++)
                    Block(x-dir*(1.71f+.43f*j),.036f,p.z,.39f,.026f,1.21f,Tint(0xd79555));
                Block(x,-.60f,p.z,2.84f,.68f,3.23f,Tint(0x995834),.65f);
                Block(x,.08f,p.z,2.46f,.15f,2.78f,timber,.49f);
                Block(x,.23f,p.z,1.35f,.48f,1.35f,navy,.52f);
                for (int k=0;k<3;k++)
                    Block(x,.71f+.43f*k,p.z,1.12f-.09f*k,.43f,1.12f-.09f*k,k%2==0?Tint(0xec4737):milk,.40f);
                Block(x,2,p.z,1.22f,.13f,1.22f,navy,.17f);
                Block(x,2.13f,p.z,.76f,.58f,.76f,Tint(0xffda65),.23f);
                Block(x,2.71f,p.z,1.15f,.23f,1.15f,accent,.37f);
                Block(x,2.94f,p.z,.48f,.22f,.48f,navy,.18f);
            }
        }


        void SolarArray(float x,float z,float y,float width,float depth)
        {
            Block(x,y,z,width,.22f,depth,Tint(0x9cadbd),.2f);
            int nx=Mathf.Max(2,Mathf.RoundToInt(width/.76f)), nz=Mathf.Max(2,Mathf.RoundToInt(depth/1.05f));
            float step=(width-.2f)/nx, pitch=(depth-.2f)/nz;
            for (int i=0;i<nx;i++) for (int j=0;j<nz;j++)
            {
                float u=x+step*(i-.5f*nx+.5f),v=z+pitch*(j-.5f*nz+.5f);
                Block(u,y+.22f,v,step-.045f,.025f,pitch-.043f,(i+j)%3==0?Tint(0x4863ae):Tint(0x245797));
            }
        }

        void Dock(ParkingSpec p,ParkingLevel level,float south,out float mid)
        {
            float x0=float.MaxValue,x1=float.MinValue,z0=float.MaxValue,z1=float.MinValue;
            foreach(var q in level.places)
            {
                float x=q.arrive[q.arrive.Length-3],z=q.arrive[q.arrive.Length-1];
                x0=Mathf.Min(x0,x); x1=Mathf.Max(x1,x);
                z0=Mathf.Min(z0,z); z1=Mathf.Max(z1,z);
            }
            mid=p.x+(x0+x1)*.5f;
            float w=x1-x0+6.56f, d=z1-z0+5.35f, dock=p.z+(z0+z1)*.5f;
            float length=dock-south;
            if (length>0)
            {
                float cz=south+length*.5f;
                Block(mid,-.28f,cz,3.43f,.28f,length,navy);
                Block(mid,0,cz,3.14f,.014f,length,Tint(0x697f99));
                for (int k=0;k<4;k++)
                    Block(mid,.014f,south+.45f+.55f*k,1.3f,.011f,.15f,milk);
                for (int i=-1;i<=1;i+=2)
                    Block(mid+i*1.53f,.014f,cz,.13f,.017f,length,Tint(0x58f8ef));
            }
            Block(mid,-.71f,dock,w,.29f,d,accent,1.15f);
            Block(mid,-.42f,dock,w-.22f,.36f,d-.22f,Tint(0x69819a),1.02f);
            for (int dir=-1;dir<=1;dir+=2)
            {
                for (int i=0;i<5;i++)
                {
                    float v=dock+(i-2)*1.27f;
                    Block(mid+dir*(w*.5f-.39f),-.06f,v,.27f,.26f,1.12f,i%2==0?gold:milk);
                }
            }

            // On a long docking arm, make the structure of the power grid
            // legible below the actual traffic and pedestrian decks.
            if (z1 < -10 && x1-x0 > 4)
            {
                float v=p.z+z1*.37f;
                Block(mid,-.91f,v,12,.78f,1.08f,navy,.18f);
                for(int dir=-1;dir<=1;dir+=2)
                {
                    float x=mid+dir*4.76f;
                    SolarArray(x,v,-.18f,3.84f,4.87f);
                    for(int i=-1;i<=1;i+=2)
                        Block(x,.01f,v+i*2.45f,3.88f,.18f,.18f,gold);
                }
                for(int i=0;i<7;i++)
                {
                    Block(mid-1.72f,.063f,p.z+.63f-i*1.65f,.14f,.021f,1.14f,Tint(0x6afaff));
                    Block(mid+1.72f,.063f,p.z+.63f-i*1.65f,.14f,.021f,1.14f,Tint(0x6afaff));
                }
            }
        }


        internal ParkShapes Parking(ParkSpec site)
        {
            var p=site.parking;
            var l=p.levels[0];
            float mid=p.x+(l.west+l.east)*.5f, south=p.z+l.South;
            bool flat=true;
            foreach (var stall in l.places)
            {
                foreach (var way in new[]{stall.arrive,stall.leave,stall.back,stall.walk})
                    for(int i=1;i<way.Length;i+=3)
                        if (Mathf.Abs(way[i]-.05f)>.012f) flat=false;
            }
            // Never tile over an opening, grade, lowered courtyard or ramp.
            bool cutout=l.pits!=null && l.pits.Length>0;
            bool arm=l.clearings!=null && l.clearings.Length>0;
            if (flat && arm && space) Dock(p,l,south,out mid);
            if (flat && cutout && shore) Pier(p,l,south);
            // These lots end at the actual lanes, well before their planting reserve.
            // The permanent sidewalk already carries their sign and flowers.
            if (l.modelForecourt) return mesh;
            if (flat && !cutout && !arm)
                Forecourt(p,l,south,site.nodes[p.node].x);

            // Entire landscaped edge leaves before construction of the next lot.
            float apron=south-1.10f;
            Block(mid,-.20f,apron,13.50f,.225f,2.38f,navy,.53f);
            for (int i=0;i<9;i++)
                Block(mid+1.47f*(i-4),.025f,apron,1.44f,.039f,2.21f,
                    space ? Tint(0x99b5ca) : i%2==0?Tint(0xe4c693):Tint(0xeccf9d),.105f);
            Bench(mid,apron);
            Island(mid-3.63f,apron,.064f,3.04f,1.62f,true);
            Island(mid+3.63f,apron,.064f,3.04f,1.62f,false);
            Beacon(mid-5.98f,apron);
            Marker(mid+5.98f,apron,.064f);
            foreach (var stall in l.places)
            {
                var path=stall.arrive;
                int k=path.Length-3;
                var forward=new Vector3(path[k]-path[k-3],0,path[k+2]-path[k-1]).normalized;
                Paint(new Vector3(p.x+path[k],path[k+1]+.052f,p.z+path[k+2]),forward);
            }
            return mesh;
        }
    }
}
