using Input=Snowlift.StationInput;
using TouchPhase=UnityEngine.InputSystem.TouchPhase;
using UnityEngine;
using static Snowlift.StationLayout;

namespace Snowlift
{
    public sealed partial class StationEntrance
    {
        public const float OfficeX=14.97f, OfficeZ=2.84f;
        bool gesture, dragging, pinching, focusing, touchOwnedByUI;
        int originalFinger;
        float lastSpread;
        Vector2 start, previousPoint, midpoint;
        Vector3 beforeFollow, from, to;
        float beforeWidth, fromWidth, toWidth, blend;
        Vector3 beforeSheet;
        float returnWidth;
        bool returnFromService;
        int parkingFocus;
        bool followBus;
        TextMesh sign;
        EntranceSight portal;
        void UpdateSign()
        {
            if(!sign) return;
            sign.text=StationName.ToUpperInvariant();
            sign.characterSize=.108f;
            float w=sign.GetComponent<Renderer>().localBounds.size.x;
            if(w>6.49f)sign.characterSize*=6.49f/w;
        }

        Vector3 subject;
        bool centerOnSheet;
        float sheetZoom;
        void FollowSheet(Vector3 p,float width)
        {
            subject=p;
            sheetZoom=width;
            centerOnSheet=true;
            UpdateSheetTarget();
            Aim(to,toWidth);
        }
        void UpdateSheetTarget()
        {
            float aspect=Mathf.Max(.22f,viewCamera.aspect);
            float cover=hud.HeightFraction;
            if(!float.IsFinite(cover))cover=.62f;
            float header=Mathf.Min(.145f,63*aspect/360f);
            float shift=Mathf.Clamp((cover-header)*.5f,.03f,.39f);
            float width=sheetZoom;
            if(hud.Selected==Facility.Lessons)
            {
                float visible=Mathf.Max(.17f,1-cover-header);
                width=Mathf.Max(width,Mathf.Min(23f,7.7f*aspect/visible));
            }
            if(hud.Selected==Facility.Restaurant)
            {
                float visible=Mathf.Max(.17f,1-cover-header);
                width=Mathf.Max(width,Mathf.Min(18.0f,7.26f*aspect/visible));
            }
            if(hud.Selected==Facility.Parking && !hud.BusStopOpen)
            {
                float visible=Mathf.Max(.163f,1-cover-header);
                width=Mathf.Max(width,Mathf.Min(width*1.35f,14.7f*aspect/visible));
            }
            to=subject-viewCamera.transform.up*(width*shift/aspect);
            if(hud.Selected==Facility.Parking)to=field.FitSheet(to,width);
            toWidth=width;
        }

        int watchedTrail = -1;
        internal void FrameDepot()
        {
            int framedBays=simulation.GroomerCount;
            FollowSheet(GroomRoute.Center(framedBays)+Vector3.up*1.03f,10f+(framedBays-1)*3.76f);
        }
        internal void OpenDepot()
        {
            StopGuideFollow();
            if(!returnFromService)
            {
                beforeSheet=FollowId>0?beforeFollow:field.Center;
                returnWidth=FollowId>0?beforeWidth:field.Width;
                returnFromService=true;
            }
            FollowId=0;
            watchedTrail=-1;
            hud.ShowDepot();
            FrameDepot();
        }
        Vector3 GroomFocus(int index)
        {
            foreach(var depot in depots)
                if(simulation.AssignedTrail(depot.slot)==index)return depot.Focus;
            return GroomRoute.Center(simulation.GroomerCount)+Vector3.up;
        }
        internal void WatchGroomer(int trail)
        {
            StopGuideFollow();
            StopReveal();
            centerOnSheet = returnFromService = false;
            FollowId = 0;
            watchedTrail = trail;
            var snow = simulation.Snow(trail);
            if (!snow.Working && !snow.Dismounting) hud.ShowMessage("En attente du départ");
            Aim(GroomFocus(trail),10);
        }

        void TrackGroomer(float dt)
        {
            if (watchedTrail < 0) return;
            if (hud.IsOpen || FollowId > 0) { watchedTrail = -1; return; }
            var snow = simulation.Snow(watchedTrail);
            if (!snow.Closed && !snow.Dismounting)
            {
                hud.ShowMessage("Piste " + DomainLayout.TrailNames[watchedTrail] + " rouverte");
                watchedTrail = -1;
                return;
            }
            var position=GroomFocus(watchedTrail);
            if (ReducedMotion) { field.Set(position, 12); return; }
            if (focusing) to = position;
            else field.Set(Vector3.Lerp(field.Center, position, 1-Mathf.Exp(-10*dt)), 10);
        }

        public void Recenter()
        {
            StopGuideFollow();
            watchedTrail = -1;
            StopReveal();
            centerOnSheet=false;
            returnFromService=false;
            FollowId=0;
            Aim(field.Origin,ValleyCamera.HomeWidth);
        }
        public void StopFollowing()
        {
            if (FollowId<=0) return;
            FollowId=0;
            Aim(beforeFollow,beforeWidth);
        }
        float focusDuration=.36f;
        void Aim(Vector3 pos,float width,float duration=.36f)
        {
            from=field.Center; fromWidth=field.Width; to=pos; toWidth=width; blend=0; focusDuration=duration;
            focusing=true;
            if(ReducedMotion){ field.Set(to,toWidth); focusing=false; }
        }

        internal void FocusCharterStop()
        {
            StopGuideFollow();
            FollowId=0;
            centerOnSheet=false;
            returnFromService=false;
            Aim(Point(-18.05f,-7.76f,1.28f),20f);
        }

        public void FocusFacility(Facility f)
        {
            StopGuideFollow();
            bool inDrawer=hud!=null && hud.IsOpen;
            if(inDrawer && !returnFromService)
            {
                beforeSheet=FollowId>0?beforeFollow:field.Center;
                returnWidth=FollowId>0?beforeWidth:field.Width;
                returnFromService=true;
            }
            else if(!inDrawer) returnFromService=false;
            FollowId=0;
            Vector3 p;
            float width;
            switch(f)
            {
                case Facility.Parking:
                    int level=simulation.Level(f); parkingFocus=level;
                    if(!hud.BusStopOpen && level>=GarageLayout.Level)
                    {
                        width=32.4f; p=Point(-1.6f,-48.3f,.6f); break;
                    }
                    if(hud.BusStopOpen)
                    {
                        width=20f;
                        p=Point(-18.05f,-7.76f,1.28f);
                        break;
                    }
                    width=level==1?33.45f:level==2||level==4?35.6f:37.5f;
                    float west=level==1?-5.63f:level==2||level==4?-4.45f:-3.45f;
                    p=Point(west,Aisle(level>=4?1:0)-1.74f,.7f);
                    break;
                case Facility.Tickets:
                    gateFocus=simulation.GateCount;
                    // Inclure aussi l'emplacement du prochain chantier.
                    int last=Mathf.Min(gateFocus,StationLayout.GateCount-1);
                    float span=last*StationLayout.GatePitch;
                    width=Mathf.Max(14.65f,span+6.6f);
                    p=Point(BoothX(GateIndex(0))+.55f+span*.5f,-.48f,1.12f);
                    break;
                case Facility.Carpet: case Facility.Rope: case Facility.Tow:
                    width=22;
                    p=SurfaceLine.Get(f,Mathf.Max(1,simulation.ActiveLevel(f))).World(new Vector3(0,1.3f,-1));
                    break;
                case Facility.Sorbiers:
                    width=23;p=SorbiersLine.Base+new Vector3(-1,1.8f,-2.5f);break;
                case Facility.Pisteurs:
                    width=15.8f;p=DomainLayout.Ground(DomainLayout.PatrolX,DomainLayout.PatrolZ)+Vector3.up*1.9f;break;
                case Facility.SpruceTow:
                    width=18.8f;p=DomainLayout.Ground(SpruceWay.Hub+.8f,SpruceWay.StartZ-.8f)+Vector3.up*1.6f;break;
                case Facility.Pool:
                    width=25f;p=PoolLayout.Origin+new Vector3(-.3f,1.4f,.9f);break;
                case Facility.Lessons:
                    width=13.8f;p=StationSimulation.Lodge+new Vector3(.65f,0,-.6f)+Vector3.up*1.6f;break;
                case Facility.Snowpark:
                case Facility.Luge:
                    width=25f;p=ActivityLayout.Origin(f)+new Vector3(.9f,1.3f,simulation.Level(f)==3?3:0);break;
                case Facility.Restaurant: width=11.8f;p=Point(RestaurantLayout.Center(simulation.Season),11.75f,1.68f);break;
                case Facility.Rental: width=15.45f;p=Point(-7.23f,9.98f,1.64f);break;
                case Facility.Turquoise: case Facility.Orange: case Facility.Violet:
                    int l=(int)f-3;
                    width=l==2?18.8f:16.95f; p=DomainLayout.Ground(DomainLayout.CenterX(l)+(l==2?-1.35f:.95f),DomainLayout.StartZ(l)+1.2f)+Vector3.up*2.7f; break;
                default:
                    int trail=f==Facility.School?0:Mathf.Clamp((int)f-5,0,3);
                    RoadPath slope=DomainLayout.Slope(trail);
                    width=(trail==2?74f:trail==0?35.6f:49.5f)*(inDrawer?1f:.94f); p=slope.Position(slope.Length*.54f);
                    break;
            }
            centerOnSheet=false;
            if(inDrawer)FollowSheet(p,width);
            else Aim(p,width);
            if(audit)TraceRun("Fiche "+f);
        }

        public void OpenOffice()=>OpenOffice(0);
        void OpenOffice(int priority)
        {
            StopGuideFollow();
            if(!returnFromService)
            {
                beforeSheet=FollowId>0?beforeFollow:field.Center;
                returnWidth=FollowId>0?beforeWidth:field.Width;
                returnFromService=true;
            }
            FollowId=0;
            hud.ShowOffice(priority);
            const float size=15.8f;
            FollowSheet(new Vector3(OfficeX,1.55f,OfficeZ),size);
            if(audit)TraceRun("Office du tourisme");
        }

        int NearestTrail(Vector2 screen)
        {
            float ratio=viewCamera.pixelWidth/field.Width;
            int closest=-1;
            float best=1;
            for(int i=0;i<4;i++)
            {
                if(!simulation.RouteOpen(i))continue;
                var path=DomainLayout.Slope(i);
                float half=Mathf.Max(viewCamera.pixelWidth*.022f,DomainLayout.Width(i)*.56f*ratio);
                float step=Mathf.Min(1.05f,half*.45f/ratio);
                for(float s=0;s<path.Length+step;s+=step)
                {
                    Vector2 q=viewCamera.WorldToScreenPoint(path.Position(s));
                    float r=(q-screen).sqrMagnitude/(half*half);
                    if(r<best) {closest=i;best=r;}
                }
            }
            return closest;
        }

        void ReadInput()
        {
            if(Input.GetKeyDown(KeyCode.Escape)) { StopGuideFollow(); StopReveal(); hud.Escape(); return; }
            int touches=Input.touchCount;
            if(touches==0) touchOwnedByUI=false;
            if(hud.EditingName || hud.CapturesWorldInput || touchOwnedByUI)
            {
                if(touches>0) touchOwnedByUI=true;
                if(touches>=2) hud.CancelInput();
                gesture=pinching=false;
                return;
            }
            if (Input.GetKeyDown(KeyCode.Home)) Recenter();
            if(touches>=2)
            {
                Vector2 a=Input.GetTouch(0).screenPosition,b=Input.GetTouch(1).screenPosition;
                var mid=(a+b)*.5f;
                float spread=Vector2.Distance(a,b);
                if(!pinching)
                {
                    bool allow=gesture || (!hud.BlocksWorld(a)&&!hud.BlocksWorld(b));
                    hud.CancelInput(); gesture=false;
                    if(!allow || hud.IsOpen) { touchOwnedByUI=true; return; }
                    StopGuideFollow();
                    pinching=true;
                }
                else if(lastSpread>1 && spread>1)
                {
                    centerOnSheet=false; focusing=false; FollowId=0; watchedTrail=-1;
                    field.Pan(mid-midpoint); field.Zoom(mid,lastSpread/spread);
                }
                midpoint=mid; lastSpread=spread; return;
            }
            if(pinching)
            {
                if(touches==0)pinching=false;
                return;
            }
            if(touches==1)
            {
                var t=Input.GetTouch(0);
                if(t.phase==TouchPhase.Began) BeginWorld(t.screenPosition,t.touchId);
                else if(t.touchId==originalFinger && t.phase==TouchPhase.Ended) EndWorld(t.screenPosition);
                else if(t.touchId==originalFinger && t.phase==TouchPhase.Moved) MoveWorld(t.screenPosition);
                else if(t.phase==TouchPhase.Canceled) gesture=false;
                return;
            }
            var mouse=(Vector2)Input.mousePosition;
            float scroll=Input.mouseScrollDelta.y;
            if(Mathf.Abs(scroll)>.01f && !hud.BlocksWorld(mouse))
            {
                StopGuideFollow();
                StopReveal();
                centerOnSheet=false; focusing=false;
                watchedTrail=-1;
                if(Mathf.Abs(scroll)>10)scroll/=120;
                field.Zoom(mouse,Mathf.Pow(.88f,scroll));
                if(audit)TraceRun($"Zoom {scroll} largeur {field.Width}");
            }
            ConsumeMouse();
        }

        void BeginWorld(Vector2 p,int finger)
        {
            StopReveal();
            gesture=!hud.BlocksWorld(p);
            if(finger>=0 && !gesture)touchOwnedByUI=true;
            originalFinger=finger; start=previousPoint=p; dragging=false;
        }
        void StartDragIfNeeded(Vector2 p)
        {
            if(dragging || !gesture || Suspended || Vector2.Distance(start,p)<=Screen.width/45f)return;
            StopGuideFollow();
            dragging=true;
            centerOnSheet=false; focusing=false; FollowId=0; watchedTrail=-1;
        }
        void MoveWorld(Vector2 p)
        {
            StartDragIfNeeded(p);
            if(!dragging || !gesture || Suspended || p==previousPoint)return;
            field.Pan(p-previousPoint);
            previousPoint=p;
        }
        void EndWorld(Vector2 p)
        {
            if(!gesture)return;
            // Traiter aussi le delta de la levée, même sans notification intermédiaire.
            MoveWorld(p);
            if(dragging && audit)TraceRun($"Pan {start} à {p} centre {field.Center}");
            gesture=false;
            if(!dragging && Vector2.Distance(start,p)<=Screen.width/45f && !hud.BlocksWorld(p)) TapWorld(p);
        }

        // Body taps use the projected silhouette first. The wider comfort
        // radius only applies on open snow, beyond a building's own target.
        bool PickGuest(Vector2 point,bool precise)
        {
            if(stage<6)return false;
            int id=0;
            float radius=precise ? Screen.width*Mathf.Max(.014f,.39f/field.Width) : Screen.width/19.4f;
            float best=radius*radius;
            foreach(var pair in guestViews)
            {
                var body=pair.Value.Root.position+Vector3.up*(precise?.88f:.71f);
                Vector2 delta=(Vector2)viewCamera.WorldToScreenPoint(body)-point;
                if(precise) delta.y*=.602f;
                float d=delta.sqrMagnitude;
                if(d<best)
                {
                    best=d;
                    id=pair.Key;
                }
            }
            return FollowGuest(id);
        }

        void WatchTrailGuest(int id)
        {
            if(!FollowGuest(id))return;
            if(returnFromService)
            {
                beforeFollow=beforeSheet;
                beforeWidth=returnWidth;
            }
            centerOnSheet=returnFromService=false;
        }

        bool FollowGuest(int id)
        {
            if(id<=0)return false;
            var client=simulation.FindVisitor(id);
            if(client==null || !client.Visible)return false;
            StopGuideFollow();
            if(FollowId<=0){beforeFollow=field.Center;beforeWidth=field.Width;}
            FollowId=id;
            followBus=client.ByBus;
            if(audit)TraceRun("Suivi "+id);
            Aim(client.Position+Vector3.up*.62f,9.25f);
            return true;
        }

        public void TapWorld(Vector2 p)
        {
            if(TapGuideActor(p))return;
            var ray=viewCamera.ScreenPointToRay(p);
            Vector3 Floor(float y) => ray.origin + ray.direction*((y-ray.origin.y)/ray.direction.y);
            bool Hit(float x,float z,float w,float h,float y=.5f)
            {
                Vector3 target=Floor(y);
                return Mathf.Abs(target.x-x)<w*.5f && Mathf.Abs(target.z-z)<h*.5f;
            }
            if (Hit(PadX,PadZ,5.45f,5.45f,.42f) && Market!=null && !MaximumMode && hud.MapClear)
            {
                if (Market.ShowingFlight && deck.Landed) Market.OpenOffer();
                else hud.ShowMessage(simulation.Wallet.quiet ? "Offres désactivées" :
                    Market.ShowingFlight ? "Hélicoptère en approche" : "Aucun vol en cours");
                return;
            }
            void Open(Facility key) { hud.ShowService(key); if(hud.Selected==key) FocusFacility(key); }
            void Project(Facility key) { hud.ShowOfficeProject(key); if(hud.IsOpen) FocusFacility(key); }
            foreach(var car in simulation.RedCars)
            {
                car.Pose(out var seat,out _);
                if(Hit(seat.x,seat.z,3.8f,4.2f,seat.y+1.5f)){Open(Facility.Sorbiers);return;}
            }
            if(simulation.Lessons.Chalet>0)
            {
                bool large=simulation.Lessons.Chalet>=3;
                if(Hit(StationSimulation.Lodge.x+(large?.65f:0),StationSimulation.Lodge.z,large?6.2f:4.1f,5.6f,StationSimulation.Lodge.y+1.6f))
                {Open(Facility.Lessons);return;}
            }
            if(PickGuest(p,true))return;
            if(sign)
            {
                var panel=sign.transform.position;
                if(Hit(panel.x,panel.z,7.23f,1.81f,panel.y))
                {
                    if(FollowId>0)StopFollowing();
                    hud.ShowName();
                    return;
                }
            }
            var depot=GroomRoute.Center(simulation.GroomerCount);
            if(stage>=7 && Hit(depot.x,depot.z,simulation.GroomerCount*GroomRoute.Spacing,6.65f,1.44f))
            {
                OpenDepot();
                return;
            }
            if(TapsAlert(p) || Hit(OfficeX,OfficeZ,5.62f,6.32f,2f))
            { OpenOffice(); return; }
            if(stage>=16)
            {
                Vector3 gate=DomainLayout.Slope(1).Position(5.29f);
                bool open=simulation.ActiveLevel(Facility.Blue)>0;
                if(simulation.Level(Facility.Pisteurs)>0 && Hit(DomainLayout.PatrolX,DomainLayout.PatrolZ,5.73f,5.18f,
                    DomainLayout.Ground(DomainLayout.PatrolX,DomainLayout.PatrolZ).y+1.93f))
                {Project(Facility.Pisteurs);return;}
                if(Hit(gate.x,gate.z,3.98f,5.42f,gate.y+.84f))
                {
                    if(open) Open(Facility.Blue);
                    else hud.ShowTrails();
                    return;
                }
            }
            if(Hit(.38f,.34f,20.2f,7.85f,1.4f))
            {
                int selected=-1;
                float closest=2.24f;
                Vector3 ground=Floor(1.2f);
                for(int ordinal=0;ordinal<simulation.GateCount;ordinal++)
                {
                    int gate=GateIndex(ordinal);
                    float d=Mathf.Abs(ground.x-(BoothX(gate)+.61f));
                    if(d<closest){selected=gate;closest=d;}
                }
                hud.ShowService(Facility.Tickets,selected);
                if(hud.Selected==Facility.Tickets)FocusFacility(Facility.Tickets);
                return;
            }
            if(simulation.Season>=2)
            {
                bool built=simulation.ActiveLevel(Facility.Sorbiers)>0;
                bool red=Hit(SorbiersLine.X-1.2f,31,20,20,5.6f);
                if(built)
                {
                    red|=Hit(SorbiersLine.X+2.8f,114,22,17,29.3f);
                    foreach(float z in SorbiersLine.Towers)
                        red|=Hit(SorbiersLine.X,z,7,6,SorbiersLine.Foot(z).y+4);
                }
                if(red){Open(Facility.Sorbiers);return;}
            }
            if(simulation.Level(Facility.SpruceTow)>0)
            {
                // La cabane est en aval de la motrice, distincte du guichet de la Bleue.
                if(Hit(36.5f,14,5.6f,7,DomainLayout.Ground(36.5f,14).y+1.6f))
                {Project(Facility.SpruceTow);return;}
                for(float z=SpruceWay.StartZ;z<=SpruceWay.EndZ+1;z+=3)
                    if(Hit(SpruceWay.Hub,z,5.3f,4.2f,DomainLayout.Ground(SpruceWay.Hub,z).y+1.6f))
                    {Project(Facility.SpruceTow);return;}
                if(simulation.ActiveLevel(Facility.SpruceTow)>0)
                {
                    bool Branch(RoadPath way,float from,float to)
                    {
                        for(float d=from;d<to;d+=.85f)
                        {
                            var q=way.Position(d);
                            if(Hit(q.x,q.z,2.25f,2.25f,q.y+.14f))return true;
                        }
                        return false;
                    }
                    // Ne pas voler les contacts de la Bleue dans ses deux raccords.
                    if(Branch(SpruceWay.Spur,5,SpruceWay.Spur.Length)||
                        Branch(SpruceWay.Summit,0,SpruceWay.Summit.Length-4f))
                    {Project(Facility.SpruceTow);return;}
                }
            }
            foreach(var f in SurfaceLine.Types)
            {
                int n=simulation.ActiveLevel(f);
                if(n==0)continue;
                var line=SurfaceLine.Get(f,n);
                bool tow=f==Facility.Tow;
                for(int d=-8;d<=line.length+3;d+=3)
                {
                    var q=line.World(new Vector3(0,d<0?0:tow?SurfaceSnow.West(line.length,d):SurfaceSnow.East(line.length,d),d));
                    float w=d<0?11:8;
                    if(Hit(q.x,q.z,w,4,q.y+(tow?2:1))){Open(f);return;}
                }
            }
            if(simulation.Level(Facility.Pool)>0 && Hit(PoolLayout.Origin.x-.3f,PoolLayout.Origin.z+1,20,20,PoolLayout.Origin.y+1.5f))
            {Open(Facility.Pool);return;}
            bool Attraction(Facility f)
            {
                var o=ActivityLayout.Origin(f);
                if(simulation.Level(f)==0 || !Hit(o.x+1,o.z+1.6f,24,27,1.8f))return false;
                Open(f);return true;
            }
            if(Attraction(Facility.Snowpark) || Attraction(Facility.Luge))return;
            if(stage>=4 && (Hit(-11.65f,7.42f,1.65f,2.02f,1.73f) || Hit(RestaurantLayout.Center(simulation.Season),10.67f,RestaurantLayout.DeckRadius(simulation.Level(Facility.Restaurant))*2,3.8f,.72f) ||
               Hit(RestaurantLayout.Center(simulation.Season),13.21f,RestaurantLayout.DeckRadius(simulation.Level(Facility.Restaurant))*2,4.2f,2.35f))) {Open(Facility.Restaurant);return;}
            if(Hit(-7.24f,10.8f,7.37f,6.7f,1.64f) && stage>=4) {Open(Facility.Rental);return;}
            if(stage>=5)
                for(int l=0;l<(simulation.Season==2?3:1);l++)
                {
                    if(!LiftSystem.Installed(simulation,l))continue;
                    bool shut=l>0 && !simulation.RouteOpen(l+1);
                    float doorX=DomainLayout.LineX(l)-(l==2?DomainLayout.CabinAisle:0);
                    if((l>0 && Hit(doorX,DomainLayout.StartZ(l)-4.8f,3.8f,5.3f,
                            DomainLayout.Ground(0,DomainLayout.StartZ(l)).y+.85f)) ||
                       Hit(DomainLayout.CenterX(l),DomainLayout.StartZ(l),10,8.75f,DomainLayout.Ground(0,DomainLayout.StartZ(l)).y+2f) ||
                       Hit(DomainLayout.CenterX(l),DomainLayout.EndZ(l),10,8.75f,DomainLayout.Ground(0,DomainLayout.EndZ(l)).y+2f))
                    {
                        if(shut)OpenOffice(l+1);
                        else Open((Facility)(3+l));
                        return;
                    }
                }
            if(PickGuest(p,false))return;
            if(stage>=7)
            {
                int trail=NearestTrail(p);
                if(trail>=0)
                {
                    Open(trail==0?Facility.School:(Facility)(5+trail));
                    return;
                }
            }
            if(stage>=15 && simulation.Level(Facility.Parking,UpgradeAxis.BusStop)>0)
            {
                var bus=simulation.Bus;
                if(Hit(-17.84f,-10.45f,2.7f,3.8f,1.8f) ||
                   Hit(-16.84f,-3.6f,5.25f,4.55f,2.65f) ||
                   Hit(BusLayout.InX,BusLayout.StopZ,3.42f,7.38f,1.46f) ||
                   (bus!=null && Hit(bus.Position.x,bus.Position.z,
                       3.04f+3.85f*Mathf.Abs(bus.Forward.x),
                       3.04f+3.85f*Mathf.Abs(bus.Forward.z),1.85f)))
                {
                    hud.ShowBusStop();
                    FocusFacility(Facility.Parking);
                    return;
                }
            }
            if(simulation.Level(Facility.Parking)>=GarageLayout.Level && Hit(0,-50,28,18))
            {Open(Facility.Parking);return;}
            for(int area=0;area<(simulation.ActiveLevel(Facility.Parking)>=GarageLayout.Level?3:simulation.ActiveLevel(Facility.Parking)>=4?2:1);area++)
            {
                var lane=StationSimulation.BarrierPoint(area);
                if(Hit(lane.x+.18f,lane.z-1.11f,5.75f,5.67f,.69f) ||
                   Hit(lane.x+3.35f,lane.z+.12f,3.54f,5.48f,1.96f))
                { Open(Facility.Parking); return; }
            }
            if(Hit(0,Aisle(0),11.2f+5.84f*Mathf.Min(3,simulation.Level(Facility.Parking)),16.24f) ||
               (simulation.ActiveLevel(Facility.Parking)>=4 && Hit(0,Aisle(1),26.91f,16.24f)))
                Open(Facility.Parking);
        }

        void DrawCamera(float dt)
        {
            field.Apron=hud.LowerMargin();
            StepGuideWalk(dt);
            StepInauguration(dt);
            StepReveal(dt);
            TrackGroomer(dt);
            if(hud.Selected==Facility.Tickets && returnFromService && gateFocus!=simulation.GateCount)FocusFacility(Facility.Tickets);
            if(hud.Selected==Facility.Parking && returnFromService &&
               parkingFocus!=simulation.Level(Facility.Parking))FocusFacility(Facility.Parking);
            if(returnFromService && !hud.IsOpen)
            {
                centerOnSheet=false;
                returnFromService=false;
                Aim(beforeSheet,returnWidth);
            }
            if(centerOnSheet && returnFromService && hud.IsOpen)
            {
                var old=to;
                float zoom=toWidth;
                UpdateSheetTarget();
                if(!focusing&&!ReducedMotion&&((to-old).sqrMagnitude>.0003f || Mathf.Abs(zoom-toWidth)>.01f))
                    Aim(to,toWidth);
            }
            if(FollowId>0)
            {
                var v=simulation.FindVisitor(FollowId);
                if(v==null || !v.Trackable)
                {
                    StopFollowing(); hud.ShowMessage(followBus?"De retour à l’arrêt de bus":"De retour à la voiture");
                }
                else
                {
                    followBus=v.ByBus;
                    to=v.Position+Vector3.up*.62f;
                    // Show a little more of the next turn. Let the pull die
                    // away before the final timing gate and the hand-off to walking.
                    if(v.IsSkiing && !ReducedMotion)
                    {
                        float finish=DomainLayout.Slope(v.Trail).Length-v.SlopeDistance;
                        float weight=Mathf.SmoothStep(0,1,Mathf.Min(v.SlopeDistance,finish)/3f);
                        to+=v.Forward*(v.Speed*.163f*weight);
                    }
                    if(!focusing)field.Set(Vector3.Lerp(field.Center,to,1-Mathf.Exp(-11*dt)),field.Width);
                }
            }
            if(focusing)
            {
                blend=Mathf.Min(1,blend+dt/focusDuration);
                float t=blend*blend*(3-2*blend);
                field.Set(Vector3.LerpUnclamped(from,to,t),Mathf.LerpUnclamped(fromWidth,toWidth,t));
                focusing=blend<1;
            }
            else if(centerOnSheet && returnFromService)field.Set(to,toWidth);
            field.Draw();
#if SNOWLIFT_REVIEW && !UNITY_EDITOR
            // Les cadrans et les recettes doivent se projeter avec la même
            // caméra que les personnages du plan d'étude.
            ObservePerson();
#endif
            FitDetail();
            if(portal)portal.Sync(viewCamera.transform,FollowId>0?simulation.FindVisitor(FollowId):null,simulation);
        }
    }
}
