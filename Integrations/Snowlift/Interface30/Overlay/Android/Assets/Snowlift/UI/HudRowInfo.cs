using System;
using System.Collections.Generic;
using static Snowlift.HudText;

namespace Snowlift
{
    /// Les données d'une ligne restent liées à un seul poste et à une seule offre,
    /// y compris au moment où le chantier du prochain guichet prend fin.
    public readonly partial struct HudRowInfo
    {
        readonly StationSimulation owner;
        readonly Facility service;
        readonly int season;
        public readonly UpgradeAxis Axis;
        public readonly int Gate, Unit, Level, Maximum;
        public readonly bool Available, Building, Complete, Insufficient, Construction, Continuous;
        public readonly string Name, Value, Caption, Count, Action, Price, Forecast, Missing, BlockReason;
        public readonly float Fill;
        public readonly int PriceCents;
        public readonly long MissingCents;

        public static int Rows(StationSimulation sim, Facility f) => f == Facility.Tickets
            ? Math.Min(sim.GateCount + 1, StationLayout.GateCount) : HudServiceInfo.AxisCount(f);

        public static int Index(StationSimulation sim, Facility f, UpgradeAxis axis, int selectedGate)
        {
            if (f == Facility.Tickets)
                return axis == UpgradeAxis.Primary ? sim.GateCount < StationLayout.GateCount ? sim.GateCount : -1 :
                    (axis == UpgradeAxis.Speed || axis == UpgradeAxis.Fare) && sim.GateBuilt(selectedGate)
                        ? HudServiceInfo.GateNumber(selectedGate) - 1 : -1;
            for (int i = 0; i < Rows(sim, f); i++) if (HudServiceInfo.AxisAt(f, i) == axis) return i;
            return -1;
        }

        public HudRowInfo(StationSimulation sim, Facility f, int index, bool fares = false)
        {
            if ((uint)index >= Rows(sim, f)) throw new ArgumentOutOfRangeException(nameof(index));
            BlockReason = "";
            owner = sim;
            service = f;
            season = sim.Season;
            bool tickets = f == Facility.Tickets;
            Construction = tickets && index == sim.GateCount;
            Gate = tickets ? StationLayout.GateIndex(index) : 0;
            Axis = !tickets ? HudServiceInfo.AxisAt(f, index) :
                Construction ? UpgradeAxis.Primary : fares ? UpgradeAxis.Fare : UpgradeAxis.Speed;
            Unit = Construction ? 0 : Gate;
            Offer offer = sim.Offer(f, Axis, Unit);
            Level = offer.Level;
            Maximum = Balance.MaxLevel(f, Axis);
            int active = sim.ActiveLevel(f, Axis, Unit);
            Continuous = HudGesture.IsContinuous(f, Axis);
            Available = offer.CanBuy;
            Building = active < Level;
            Complete = !Building && Level == Maximum;
            Insufficient = !Building && !Complete && offer.MissingCents > 0 && offer.Reason == "Solde insuffisant";
            PriceCents = Building || Complete ? 0 : offer.PriceCents;
            MissingCents = Insufficient ? offer.MissingCents : 0;
            Price = Building || Complete ? "" : Cents(PriceCents);
            Missing = "";
            int target = Building ? Level : offer.Target;
            int progress = Continuous ? HudGesture.Count(Level) : active;
            int span = Continuous ? HudGesture.Span(Level) : Maximum;
            Fill = Building ? sim.Progress(f) : progress / (float)span;
            Count = Building ? (int)(100 * Fill) + " %" : progress + " / " + span;
            Action = Complete ? "Maximum" : Building ? "Travaux" : Construction ? "Construire" :
                Axis == UpgradeAxis.Stock ? "Équiper" :
                Axis == UpgradeAxis.Primary && f == Facility.Parking ? "Agrandir" : "Améliorer";
            Caption = Building ? "Payé" : "Niv. " + active;
            Name = tickets ? "Guichet " + (index + 1) : HudServiceInfo.AxisName(f, Axis);
            Value = "";
            Forecast = "";
            string post = tickets ? "Guichet " + (index + 1) + " · " : "";
            if (f==Facility.Pool)
            {
                var axis=Axis;
                var a=sim.Pool;
                string Show(int n) => axis switch
                {
                    UpgradeAxis.Primary => Cents(sim.PoolFare(n,a.time)), UpgradeAxis.PoolPlaces => PoolState.Baths(n).ToString(),
                    UpgradeAxis.PoolTime => PoolState.Seconds(n).ToString(), UpgradeAxis.PoolHeat => PoolState.Degrees(n).ToString(),
                    UpgradeAxis.PoolQueue => PoolState.Queue(n).ToString(), _ => n.ToString()
                };
                string range=active==0?Show(1):Complete?Show(active):Show(active)+" → "+Show(target);
                Value=axis switch
                {
                    UpgradeAxis.Primary => "Entrée "+range, UpgradeAxis.PoolTime => range+" s", UpgradeAxis.PoolHeat => range+" °C",
                    UpgradeAxis.PoolPlaces or UpgradeAxis.PoolQueue => range+" pl.", _ => range
                };
                string Fare(int n) => Cents(sim.PoolFare(Math.Max(1,a.level),n));
                Forecast=axis switch
                {
                    UpgradeAxis.PoolTime => "Entrée · "+Fare(active)+(Complete?"":" → "+Fare(target))+" pièces",
                    UpgradeAxis.PoolHeat => "Skieurs tentés · "+PoolState.Interest(active,Math.Max(1,a.level))+
                        (Complete?"":" → "+PoolState.Interest(target,Math.Max(1,a.level)))+" %",
                    UpgradeAxis.PoolDesks => active==1?"1 client encaissé à la fois":active+" clients encaissés à la fois",
                    _ => Name+" · "+Value
                };
                if(active==0 && !Building)Action="Construire";
                if(!Available && !Complete && !Building && !Insufficient && a.end==0)
                {
                    BlockReason=offer.Reason;
                    Action="Bloqué";
                    Price="";
                }
            }
            else             if (f==Facility.Lessons)
            {
                var axis=Axis;
                string Show(int n) => axis==UpgradeAxis.Primary ? Cents(sim.LessonFare(n)) :
                    (axis==UpgradeAxis.Pupils ? n+1 : n).ToString();
                Value=Complete ? Show(active) : Show(active)+" → "+Show(target);
                if (axis==UpgradeAxis.Pupils) Value+=" élèves";
                if (axis==UpgradeAxis.Coaches) Value+=" moniteurs";
                Forecast=Name+" · "+Value+(axis==UpgradeAxis.Primary?" pièces":"");
                if(active==0 && !Building) Action="Construire";
            }
            else if (f==Facility.Sorbiers)
            {
                var a=sim.Activity(f);
                var axis=Axis;
                if(axis==UpgradeAxis.Primary)
                {
                    Construction=true;
                    Name="Construire la ligne";
                    Action=sim.ActivityUnlocked(f)?"Construire":"Ouvrir la Rouge";
                    Caption=sim.ActivityUnlocked(f)?"Piste Rouge ouverte":"Saison 2";
                    if(!sim.ActivityUnlocked(f))Price="";
                    if(Building)Action="Travaux";
                }
                else
                {
                    string Format(int n)=>axis switch
                    {
                        UpgradeAxis.CabinSize=>SorbiersLine.Seats(n).ToString(),
                        UpgradeAxis.CabinCount=>SorbiersLine.Cars(n).ToString(),
                        UpgradeAxis.CableSpeed=>SorbiersLine.Seconds(n).ToString(),
                        UpgradeAxis.CabinQueue=>SorbiersLine.Places(n).ToString(),
                        UpgradeAxis.Gates=>SorbiersLine.Readers(n).ToString(),
                        UpgradeAxis.CabinFare=>Cents(sim.SorbiersAmount(SorbiersLine.Fare(n,a.size,a.terminals))),
                        _=>"+"+Cents(sim.SorbiersAmount(10*(n-1)))
                    };
                    string unit=axis switch
                    {
                        UpgradeAxis.CableSpeed=>" s",
                        UpgradeAxis.CabinSize or UpgradeAxis.CabinQueue=>" pl.",_=>""
                    };
                    Value=(axis==UpgradeAxis.Terminals?"Billet ":"")+Format(active)+(Complete?"":" → "+Format(target))+unit;
                    if(axis==UpgradeAxis.CabinQueue && !Complete)Action="Agrandir";
                    if(axis==UpgradeAxis.CabinSize && !Building)
                    {
                        int done=0;
                        foreach(var car in sim.RedCars)if(car.size==a.size)done++;
                        if(done<sim.RedCars.Count)Value=done+" / "+sim.RedCars.Count+" posées";
                    }
                    if(axis==UpgradeAxis.CabinCount && !Building && sim.RedCars.Count<SorbiersLine.Cars(a.count))
                        Value=sim.RedCars.Count+" / "+SorbiersLine.Cars(a.count)+" posées";
                }
                if(axis==UpgradeAxis.CabinQueue && active>=3)Value=Value.Replace(" pl.","");
                Forecast=Value;
            }
            else if (SurfaceLine.Is(f))
            {
                int n=Complete?active:target;
                var l=SurfaceLine.Get(f,n);
                if(Axis==UpgradeAxis.Primary)
                {
                    Name=Service(f)+" · "+l.length+" m";
                    Value=l.speed.ToString("0.##",System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))+" m/s · "+l.capacity+" places";
                    if(active==0 && !Building)Action="Construire";
                }
                else
                {
                    int gates=SurfaceLine.Gates[n].Length;
                    Name="File · "+SurfaceLine.Places[n].Length+" places";
                    Value=n==1?"1 tourniquet":gates+(gates==1?" portillon":" portillons")+(n>=4?" mains libres":"");
                }
                Forecast=Name+" · "+Value;
            }
            else if (Balance.IsActivity(f))
            {
                var a = sim.Activity(f);
                var axis = Axis;
                string Format(int n) => axis switch
                {
                    UpgradeAxis.Primary => Cents(sim.ActivityFare(f,n,a.ride,a.stands)),
                    UpgradeAxis.Line => ActivityState.Places(n).ToString(),
                    UpgradeAxis.Speed => Cents(ActivityState.Ticks(n)*100/Balance.Hz),
                    UpgradeAxis.SecondDesk => (1+n).ToString(),
                    UpgradeAxis.Stands => "+" + 10*n,
                    _ => f==Facility.Snowpark?"+"+(n-1)*25+" %":n==1?"Classique":n==2?"Duo":"Bolide"
                };
                Name = axis switch
                {
                    UpgradeAxis.Primary => f==Facility.Snowpark?"Parc · billet":"Piste · billet", UpgradeAxis.Line => "File d’attente",
                    UpgradeAxis.Stands => Name,
                    UpgradeAxis.Speed => "Guichet", UpgradeAxis.SecondDesk => "2e guichet", _ => f==Facility.Snowpark?"Tapis":"Luges"
                };
                Value = Format(active)+(Complete?"":" → "+Format(target));
                string suffix = axis switch
                {
                    UpgradeAxis.Primary=>"", UpgradeAxis.Line=>" places", UpgradeAxis.Stands=>" % par billet",
                    UpgradeAxis.Speed=>" s", UpgradeAxis.SecondDesk=>" postes", _=>""
                };
                Value+=suffix;
                Forecast = axis==UpgradeAxis.Ride && f==Facility.Luge ? target==2 ? "Duo · 2 places et +10 par billet" :
                    "Bolide · +25 % de vitesse et +30 par billet" : Name+" · "+Value+(axis==UpgradeAxis.Primary?" pièces":"");
                if(active==0 && !Complete && !Building) Action="Construire";
                if(axis==UpgradeAxis.Stands && !Available && !Complete && !Building && !Insufficient && a.end==0)
                {
                    BlockReason=offer.Reason;
                    Action="Bloqué";
                    Price="";
                }
                if(axis==UpgradeAxis.SecondDesk) Caption=active==0?"À ouvrir":"Ouvert";
            }
            else if (f == Facility.Restaurant)
            {
                if (Axis == UpgradeAxis.Primary)
                {
                    bool opening = active == 0;
                    Name = opening ? "Restaurant" : "Terrasse";
                    Value = opening ? "2 places" : Complete ? sim.RestaurantSeats + " places" :
                        sim.RestaurantSeats + " → " + (int)sim.Effect(f, Axis, Unit, target);
                    if (!Complete && !Building) Action = opening ? "Construire" : "Agrandir";
                    if (opening) Caption = "À ouvrir";
                    Forecast = opening ? "2 places et un serveur" :
                        target == 2 ? "4 places et un deuxième serveur" :
                        Complete ? "6 places en terrasse" : "6 places et deux serveurs";
                }
                else if (Axis == UpgradeAxis.Speed)
                {
                    Name = "Serveurs";
                    string Pace(int n) => Cents((long)Math.Round(100 * sim.Effect(f, UpgradeAxis.Speed, 0, n))) + " m/s";
                    Value = Pace(active);
                    Forecast = "Vitesse · " + Value + (Complete ? "" : " → " + Pace(target));
                }
                else
                {
                    Name = "Menu";
                    Value = Cents(sim.FareCents(f));
                    Forecast = "Par repas · " + Value + (Complete ? "" : " → " +
                        Cents(sim.PreviewFareCents(f, Axis, 0, target))) + " pièces";
                }
            }
            else if (Construction)
            {
                Value = "+1 poste";
                Caption = "Une file de plus";
                Forecast = post + "+1 poste de vente";
            }
            else if (Balance.IsGrooming(Axis))
            {
                bool speed = Axis == UpgradeAxis.GroomSpeed;
                string unit = speed ? " m/s" : " m";
                Value = Decimal((float)sim.Effect(f, Axis, 0, active)) + unit;
                Forecast = "Dameuse · " + Value + (Complete ? "" : " → " + Decimal((float)sim.Effect(f, Axis, 0, target)) + unit);
            }
            else if (Axis == UpgradeAxis.Stock)
            {
                int skis = sim.StockCapacity(GearKind.Skis, target);
                int boards = sim.StockCapacity(GearKind.Snowboard, target);
                int count = (int)sim.Effect(f, Axis, Unit, active);
                Value = Complete ? count.ToString() : count + " → " + (skis + boards);
                Forecast = "Stock · " + skis + " paires et " + boards + " planches";
            }
            else if (Axis == UpgradeAxis.Speed)
            {
                bool lift = Balance.IsLift(f);
                string Speed(double v) => lift ? Factor(v) : Duration(v);
                Name = tickets ? Name : lift ? "Câble" : f == Facility.Parking ? "Arrivées" : "Rapidité";
                Value = Speed(sim.Effect(f, Axis, Unit, active));
                string kind = tickets ? post : lift ? "Câble · " : f == Facility.Parking ? "Intervalle · " : "Paire de skis · ";
                Forecast = kind + Value + (Complete ? "" : " → " + Speed(sim.Effect(f, Axis, Unit, target)));
            }
            else if (Axis == UpgradeAxis.Fare || Axis == UpgradeAxis.Bumps || Axis == UpgradeAxis.Slalom)
            {
                string price = Cents(sim.FareCents(f, Unit));
                string future = Cents(sim.PreviewFareCents(f, Axis, Unit, target));
                bool obstacle = Axis == UpgradeAxis.Bumps || Axis == UpgradeAxis.Slalom;
                if (obstacle)
                {
                    int trail = HudPageInfo.TrailIndex(f);
                    int n = Axis == UpgradeAxis.Bumps ? sim.BumpsCount(trail) : sim.SlalomCount(trail);
                    Value = n + " / " + (int)sim.Effect(f, Axis, Unit, Maximum);
                }
                else Value = price;
                string detail = tickets ? post : f == Facility.Rental ? "Skis · " : Balance.IsTrail(f) ? "À l’arrivée · " :
                    Balance.IsLift(f) ? "Passage · " : "Voiture · ";
                Forecast = detail + price + (Complete ? "" : " → " + future) + " pièces";
                if (f == Facility.Rental && sim.StockCapacity(GearKind.Snowboard) > 0)
                {
                    string board = Cents(sim.RentalPriceCents(GearKind.Snowboard));
                    string next = Cents(sim.PreviewRentalCents(GearKind.Snowboard, Axis, target));
                    Forecast = "Skis " + price + (Complete ? "" : "→" + future) +
                        " · Planche " + board + (Complete ? "" : "→" + next);
                }
            }
            else if (f == Facility.Parking)
            {
                Name = target >= GarageLayout.Level ? "Sous-sol" : "Parking";
                Value = Complete ? sim.Capacity + " places" : sim.Capacity + " → " + sim.ParkingCapacity(target);
                Forecast = Complete ? "Parking maximum · " + sim.Capacity + " places" :
                    target >= GarageLayout.Level ? "Sous-sol · " + sim.Capacity + " → " + sim.ParkingCapacity(target) + " places" :
                    (target == 4 ? "Aire B · " : "Parking · ") + sim.Capacity + " → " + sim.ParkingCapacity(target) + " places";
            }
            else if (f == Facility.Rental)
            {
                Name = "Comptoirs";
                Value = sim.RentalCount + " / 3";
                Forecast = Complete ? "Trois comptoirs ouverts" : target == 3 ?
                    "Atelier · " + Duration(sim.ServiceSeconds(f, target)) + " par location" :
                    (target == 2 ? "Deuxième comptoir" : "Troisième comptoir") + " · +1 poste";
            }
            else
            {
                var fleet = new HudLiftCapacity(sim, f);
                Name = f == Facility.Violet ? "Cabines" : "Sièges";
                Value = fleet.Row;
                Forecast = f == Facility.Turquoise ? HudServiceInfo.SeatGoal(Level) :
                    Complete ? fleet.Target + " places" :
                    (f == Facility.Violet ? "Cabine" : "Siège") + " · " + fleet.Target + " → " +
                    (int)sim.Effect(f, Axis, Unit, target) + " places";
            }
            if (Building)
            {
                Caption = "Payé";
                Value = ConstructionTime(sim.Remaining(f));
                Forecast = (tickets ? post : "") + "Ouverture dans " + Value;
            }
        }

        public bool Matches(StationSimulation sim, Facility f, int index, bool fares)
        {
            if (owner != sim || service != f || season != sim.Season || sim.Pending ||
                index < 0 || index >= Rows(sim, f)) return false;
            var live = new HudRowInfo(sim, f, index, fares);
            return Available && live.Available && live.Axis == Axis && live.Unit == Unit &&
                live.Level == Level && live.PriceCents == PriceCents;
        }
    }

    // Fenêtre glissante du profil. Les compteurs portent sur les 60 dernières
    // secondes de simulation observées, sans extrapolation au premier client.
    public sealed class HudMinute
    {
        readonly struct Sale
        {
            public readonly long Tick, Value;
            public readonly int Slot, Count;
            public Sale(long tick, int slot, long value, int count)
            {
                Tick = tick;
                Slot = slot;
                Value = value;
                Count = count;
            }
        }

        const int Refusal = StationSave.ServiceCount;
        readonly StationSimulation sim;
        readonly Queue<Sale> recent = new Queue<Sale>(96);
        readonly int[] totals = new int[Refusal + 1];
        readonly long[] receipts = new long[Refusal + 1];
        int declined;

        public HudMinute(StationSimulation sim,bool resume=false)
        {
            this.sim = sim;
            declined = sim.Refused;
            if(!resume)return;
            var sales=sim.RecentSales;
            var refusals=sim.RecentRefusals;
            long cutoff=sim.Tick-60*Balance.Hz;
            var all=new List<Sale>(sales.Count+refusals.Count+sim.FreeArrivals.Count);
            for(int i=0;i<sales.Count;i++)
            {
                var item=sales[i];
                if(item.tick<=cutoff || item.serviceKey==0)continue;
                int service=item.serviceKey-1;
                // La rangée des remontées donne le nombre de véhicules et le
                // temps de trajet. Les compteurs de ventes couvrent les autres lieux.
                if(service>=(int)Facility.Turquoise && service<=(int)Facility.Violet)continue;
                all.Add(new Sale(item.tick,service,item.amountCents,item.busFare ? 0 : 1));
            }
            foreach(long tick in sim.FreeArrivals)all.Add(new Sale(tick,(int)Facility.Parking,0,1));
            foreach(long tick in refusals)all.Add(new Sale(tick,Refusal,0,1));
            all.Sort((a,b)=>a.Tick.CompareTo(b.Tick));
            foreach(var sale in all)Push(sale);
        }

        public int Count(Facility f) => totals[(int)f];
        public long RevenueCents(Facility f) => receipts[(int)f];
        public int Refused => totals[Refusal];

        void Push(Sale sale)
        {
            totals[sale.Slot] += sale.Count;
            receipts[sale.Slot] += sale.Value;
            recent.Enqueue(sale);
        }

        public void Record(StationEvent e)
        {
            switch (e.Kind)
            {
                case StationEventKind.BusArrived:
                    Push(new Sale(e.Tick, (int)Facility.Parking, e.AmountCents, 0));
                    break;
                case StationEventKind.Ticket:
                case StationEventKind.LessonPaid:
                case StationEventKind.ActivityTicket:
                case StationEventKind.Meal:
                case StationEventKind.Rental:
                case StationEventKind.Descent:
                case StationEventKind.Arrived:
                    Push(new Sale(e.Tick, (int)e.Facility, e.AmountCents, 1));
                    break;
                case StationEventKind.Season:
                    recent.Clear();
                    Array.Clear(totals, 0, totals.Length);
                    Array.Clear(receipts, 0, receipts.Length);
                    declined = sim.Refused;
                    break;
            }
        }

        public void Sync()
        {
            if (sim.Refused > declined) Push(new Sale(sim.Tick, Refusal, 0, sim.Refused - declined));
            declined = sim.Refused;
            long limit = sim.Tick - 60 * Balance.Hz;
            while (recent.Count > 0 && recent.Peek().Tick <= limit)
            {
                Sale expired = recent.Dequeue();
                totals[expired.Slot] -= expired.Count;
                receipts[expired.Slot] -= expired.Value;
            }
        }
    }

    /// Chaque pictogramme accompagne un compteur de la simulation. Les insignes
    /// de qualité utilisent les paliers réellement franchis, sans note arbitraire.
    public readonly partial struct HudPageInfo
    {
        public readonly string Name, Category, Current, Quality, Hint, Preview, Description;
        public readonly int Rank, RankCount;
        public readonly bool LiftChanging;
        public readonly HudMetric First, Second, Third, Fourth;
        public HudMetric Metric(int index) => index switch
        {
            0 => First, 1 => Second, 2 => Third, 3 => Fourth, _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        public static int TrailIndex(Facility f) => f == Facility.School ? 0 : (int)f - (int)Facility.Blue + 1;

        public static int Tier(int level) => level >= 400 ? 8 : level >= 300 ? 7 : level >= 200 ? 6 :
            level >= 100 ? 5 : level >= 75 ? 4 : level >= 50 ? 3 : level >= 25 ? 2 : 1;

        public static string Booth(int level) => Tier(level) switch
        {
            2 => "Auvent en toile", 3 => "Toit en bois", 4 => "Kiosque vitré", 5 => "Chalet équipé",
            6 => "Chalet à lanternes", 7 => "Pavillon", 8 => "Pavillon prestige", _ => "À ciel ouvert"
        };

        public HudPageInfo(StationSimulation sim, Facility f, HudRowInfo row, int selectedGate = 0,
            HudMinute minute = null)
        {
            LiftChanging = false;
            bool tickets = f == Facility.Tickets;
            int gate = tickets && sim.GateBuilt(selectedGate) ? selectedGate : StationLayout.GateIndex(0);
            int level = tickets ? sim.Level(f, UpgradeAxis.Speed, gate) : sim.ActiveLevel(f, row.Axis, row.Unit);
            bool graded = tickets || row.Continuous;
            Rank = graded ? Tier(level) : level;
            RankCount = graded ? Tier(Balance.UpgradeLimit) : row.Maximum;
            int goal = graded ? Balance.NextMilestone(level) : Math.Min(level + 1, row.Maximum);
            Current = tickets ? Rank switch
            {
                6 => "Chalet éclairé", 8 => "Prestige", _ => Booth(level)
            } : "Niveau " + level;
            Quality = Rank == RankCount ? "Niveau maximal" :
                (tickets ? Booth(goal) : "Prochain palier") + " au niv. " + goal;
            if (row.Construction)
            {
                Rank = sim.GateCount;
                RankCount = StationLayout.GateCount;
                Current = Rank + (Rank == 1 ? " guichet ouvert" : " guichets ouverts");
                Quality = row.Building ? "Installation du comptoir" : "Prochain comptoir à ciel ouvert";
            }
            else if (!row.Complete && row.Axis == UpgradeAxis.Primary)
            {
                Quality = f switch
                {
                    Facility.Pool or Facility.Lessons or Facility.Luge or Facility.Snowpark or Facility.Sorbiers => Service(f),
                    Facility.Parking => goal == 4 ? "Aire B au niveau 4" :
                        goal == GarageLayout.Level ? "Sous-sol · 8 nouvelles places" :
                        goal > GarageLayout.Level ? "Sous-sol · 8 places de plus" :
                        (sim.ParkingCapacity(goal) - sim.Capacity) + " places de plus au niv. " + goal,
                    Facility.Rental => goal == 2 ? "Deuxième comptoir au niv. 2" :
                        goal == 3 ? "Atelier au niveau 3" : "Remise au niveau 4",
                    Facility.Turquoise when goal < 100 => "Nouveau modèle au niv. " + goal,
                    Facility.Turquoise when goal == 400 => "Express au niveau 400",
                    _ => (int)sim.Effect(f, row.Axis, 0, goal) + " places au niveau " + goal
                };
            }
            else if (row.Axis == UpgradeAxis.Stock && level == 1) Quality = "Planches au niveau 2";
            Name = tickets ? "Forfaits de ski" : Balance.IsTrail(f) ? "Piste " + Service(f) : Service(f);
            Category = f switch
            {
                Facility.Restaurant => "Terrasse", Facility.Tickets => "Entrée", Facility.Rental => "Matériel", Facility.Parking => "Accès",
                Facility.Turquoise or Facility.Orange => "Télésiège",
                Facility.Violet => "Télécabine", _ => "Piste"
            };
            Preview = row.Forecast;
            Description = "";
            Hint = "";
            string Money(int unit = 0) => Cents(sim.FareCents(f, unit));
            HudMetric Cost(string label, int unit = 0) => new HudMetric(label, Money(unit), HudSymbol.Coin);
            HudMetric Queue(int n) => new HudMetric("En file", Coins(n), HudSymbol.People);
            if(f==Facility.Pool)
            {
                var a=sim.Pool;
                Category="Piscine";
                Rank=a.level; RankCount=5;
                Current=Rank==0?"À construire":"Niveau "+Rank;
                Quality=Service(f);
                First=new HudMetric("Dans l’eau",sim.Bathers+"/"+a.Capacity,HudSymbol.Pool);
                Second=new HudMetric("File",sim.PoolQueue+"/"+(Rank==0?0:PoolState.Queue(a.line)),HudSymbol.People);
                Third=new HudMetric("Entrée",Cents(sim.PoolFare(Math.Max(1,a.level),a.time)),HudSymbol.Fare);
                Fourth=new HudMetric("Gain/min",Cents(minute?.RevenueCents(f)??0),HudSymbol.Coin);
                if(a.lost>0)Hint="Visiteurs perdus : file pleine · "+Wallet(a.lost);
            }
            else             if(f==Facility.Lessons)
            {
                var a=sim.Lessons;
                Category="Loisirs";
                Rank=a.Chalet; RankCount=5;
                Current=Rank==0?"À construire":"Niveau "+Rank;
                Quality=Service(f);
                int staff=Rank==0?0:a.coaches;
                First=new HudMetric("Élèves",sim.CurrentPupils+"/"+(staff*a.Seats),HudSymbol.People);
                Second=new HudMetric("Tarif",Cents(sim.LessonFare(a.fare)),HudSymbol.Fare);
                Third=new HudMetric("Moniteurs",staff.ToString(),HudSymbol.Coach);
                Fourth=new HudMetric("Gain/min",Cents(minute?.RevenueCents(f)??0),HudSymbol.Coin);
                Hint=Rank switch
                {
                    0 => "Des cours avant la descente École ou Bleue",
                    1 => "Chalet niveau 2 : tarif niv. 3",
                    2 => "Chalet niveau 3 : 2 moniteurs et tarif niv. 5",
                    3 => "Chalet niveau 4 : 3 moniteurs et tarif niv. 8",
                    4 => "Chalet niveau 5 : tarif niv. 12 et 6 élèves par cours",
                    _ => a.lost>0 ? "Cours complets : "+Wallet(a.lost) : ""
                };
            }
            else if(f==Facility.Sorbiers)
            {
                var a=sim.Activity(f);
                Category="Télécabine";
                Rank=a.level==0?0:a.size;
                RankCount=3;
                Quality=Service(f);
                bool installing=sim.RedCars.Count<SorbiersLine.Cars(a.count);
                foreach(var c in sim.RedCars)if(c.size!=a.size)installing=true;
                Current=a.level==0?"À construire":installing?"Pose en gare":a.size==3?"Niveau maximal":"Niveau "+a.size;
                int seats=0;
                foreach(var c in sim.RedCars)seats+=c.Capacity;
                bool access=row.Axis is UpgradeAxis.CabinQueue or UpgradeAxis.Gates or UpgradeAxis.CabinFare;
                int q=sim.ActivityQueue(f);
                var queue=new HudMetric("En file",q+" / "+SorbiersLine.Places(a.line),HudSymbol.People);
                First=access?queue:new HudMetric("Places",SorbiersLine.Seats(a.size).ToString(),HudSymbol.RedCabin);
                Second=access?new HudMetric("Attente",Duration(4*((q+SorbiersLine.Readers(a.gates)-1)/SorbiersLine.Readers(a.gates))),HudSymbol.Timer):
                    new HudMetric("Trajet",SorbiersLine.Seconds(a.speed)+" s",HudSymbol.Timer);
                Third=a.level==0?new HudMetric("Billet",Cents(sim.SorbiersFare),HudSymbol.Fare):
                    new HudMetric("Pers./min",UnityEngine.Mathf.RoundToInt(seats*60/(2.2f*SorbiersLine.Seconds(a.speed))).ToString(),HudSymbol.Lift);
                Fourth=a.level==0?new HudMetric("Dénivelé","23 m",HudSymbol.Peaks):
                    access?new HudMetric("Perdus",Wallet(a.lost),HudSymbol.Minus):queue;
            }
            else if (SurfaceLine.Is(f))
            {
                var a=sim.Activity(f);
                var l=SurfaceLine.Get(f,Math.Max(1,a.level));
                Category="Remontée";Rank=a.level;RankCount=5;
                Current=Rank==0?"À construire":"Niveau "+Rank;
                Quality=Service(f);
                First=new HudMetric("File",sim.ActivityQueue(f)+"/"+SurfaceLine.Places[a.line].Length,HudSymbol.People);
                Second=new HudMetric("Billet",Cents(sim.ActivityFare(f,l.level,1)),HudSymbol.Ticket);
                Third=new HudMetric("Montées",l.Trips.ToString(),HudSymbol.Lift);
                Fourth=new HudMetric("Gain/min",Cents(minute?.RevenueCents(f)??0),HudSymbol.Coin);
            }
            else if (Balance.IsActivity(f))
            {
                var a=sim.Activity(f);
                Category="Loisirs";
                Rank=a.level; RankCount=3;
                Current=a.level==0?"À construire":"Niveau "+a.level;
                Quality=Service(f);
                First=new HudMetric("File",sim.ActivityQueue(f)+"/"+a.Capacity,HudSymbol.People);
                Second=new HudMetric("Billet",Cents(sim.ActivityFare(f,a.level,a.ride,a.stands)),HudSymbol.Ticket);
                Third=new HudMetric("Guichets",a.level==0?"0":(1+a.second).ToString(),HudSymbol.Counter);
                Fourth=new HudMetric("Gain/min",Cents(minute?.RevenueCents(f)??0),HudSymbol.Coin);
                if (a.level == 0) Description = "Après le ski, une descente facultative";
                if (a.lost > 0) Hint = "Visiteurs perdus : file pleine · " + Wallet(a.lost);
            }
            else if (tickets)
            {
                First = minute == null ? new HudMetric("Forfaits", Wallet(sim.Admitted), HudSymbol.Ticket) :
                    new HudMetric("Gain/min", Cents(minute.RevenueCents(f)), HudSymbol.Ticket);
                Second = Cost("Tarif " + HudServiceInfo.GateNumber(gate), gate);
                Third = new HudMetric("Guichets", sim.GateCount + " / " + StationLayout.GateCount, HudSymbol.Counter);
                Fourth = Queue(sim.Waiting);
                if (!row.Construction && sim.TicketWaiting(gate) > 0)
                {
                    int waiting = sim.TicketWaiting(gate);
                    string queue = "Guichet " + HudServiceInfo.GateNumber(gate) + " · " + waiting + " en file";
                    if (waiting >= 4) Hint = queue;
                    else Description = queue;
                }
            }
            else if (f == Facility.Restaurant)
            {
                First = new HudMetric("Places", sim.ReservedMeals + " / " + sim.RestaurantSeats, HudSymbol.Seats);
                Second = Cost("Menu");
                Third = new HudMetric("Serveurs", Coins(sim.Waiters), HudSymbol.People);
                Fourth = minute == null ? new HudMetric("Repas", Wallet(sim.Meals), HudSymbol.Meal) :
                    new HudMetric("Gain/min", Cents(minute.RevenueCents(f)), HudSymbol.Coin);
                if (sim.RestaurantSeats == 0)
                {
                    Current = row.Building ? "En travaux" : "À construire";
                    Quality = "Restaurant d’altitude";
                }
                if (sim.RestaurantSeats > 0 && sim.ReservedMeals == sim.RestaurantSeats)
                    Hint = "Terrasse complète";
            }
            else if (f == Facility.Parking)
            {
                if (row.Axis == UpgradeAxis.Primary && !row.Building && !row.Complete)
                {
                    int gain = sim.PreviewFareCents(f, row.Axis, 0, level + 1) - sim.FareCents(f);
                    Preview += "\n+" + Cents(gain) + " pièces par voiture";
                }
                int outside=(sim.BarrierCar(0)!=null?1:0)+(sim.BarrierCar(1)!=null?1:0)+(sim.BarrierCar(2)!=null?1:0);
                First = new HudMetric("Libres", sim.FreeSpaces + " / " + sim.Capacity, HudSymbol.Stall);
                Second = Cost("Tarif");
                Third = minute == null ? new HudMetric("Arrivées", Wallet(sim.Arrived), HudSymbol.Car) :
                    new HudMetric("Autos/min", Coins(minute.Count(f)), HudSymbol.Car);
                Fourth = new HudMetric("En attente", Coins(outside), HudSymbol.Barrier);
                Hint = outside>1 ? "Plusieurs voitures attendent aux barrières." :
                    outside>0 ? "Une voiture attend une place." :
                    sim.FreeSpaces==0 && (sim.BarrierOpen(0)>.045f || sim.BarrierOpen(1)>.045f) ?
                        "La dernière place est réservée." :
                    sim.FreeSpaces==0 ? "Complet. La prochaine voiture attendra." :
                    row.Axis == UpgradeAxis.Primary && sim.RentalWaiting >= 4 ? "La location a déjà une file d’attente." :
                    row.Axis == UpgradeAxis.Primary && sim.Waiting >= 4 ? "Les guichets ont déjà une file d’attente." :
                    "";
            }
            else if (f == Facility.Rental)
            {
                string Stock(GearKind kind) => sim.StockAvailable(kind) + " / " + sim.StockCapacity(kind);
                First = new HudMetric("Paires", Stock(GearKind.Skis), HudSymbol.Skis);
                Second = new HudMetric("Planches", Stock(GearKind.Snowboard), HudSymbol.Board);
                Third = minute == null ? new HudMetric("Locations", Wallet(sim.Rentals), HudSymbol.Chalet) :
                    new HudMetric("Prêts/min", Coins(minute.Count(f)), HudSymbol.Chalet);
                Fourth = Queue(sim.RentalWaiting);
                if (sim.StockBlocked) Hint = "Stock épuisé · En attente d’un retour";
                else if (sim.RentalWaiting >= 4) Hint = sim.RentalWaiting + " en file à la location";
            }
            else if (Balance.IsLift(f))
            {
                int lift = (int)f - (int)Facility.Turquoise;
                var fleet = new HudLiftCapacity(sim, f);
                bool primary = row.Axis == UpgradeAxis.Primary;
                LiftChanging = fleet.Installing;
                if (primary)
                {
                    if (fleet.ChangingSize)
                    {
                        if (f != Facility.Turquoise) Preview = fleet.Order;
                        if (row.Complete && f == Facility.Turquoise) Quality = "Niveau 400 · Express";
                    }
                    else if (fleet.ChangingModel && row.Complete) Preview = "Express";
                    else if (!row.Complete && (f != Facility.Turquoise || goal >= 100)) Quality = fleet.InUse;
                }
                First = new HudMetric("Places", fleet.OnLine, f == Facility.Violet ? HudSymbol.Cabin : HudSymbol.Seats);
                Second = new HudMetric("Trajet", HudText.Decimal(sim.RideSeconds(lift)) + " s", HudSymbol.Timer);
                // La ligne Tarif reste visible dans la troisième carte. Le confort
                // de la banquette est récompensé à l'arrivée, une fois par skieur.
                Third = primary && f==Facility.Turquoise ?
                    new HudMetric("Confort", (level > 1 ? "+" : "") + Cents(sim.PreviewArrivalCents(Facility.School,level)-sim.FareCents(Facility.School)), HudSymbol.Coin) : Cost("Tarif");
                Fourth = Queue(sim.LiftWaiting(lift));
                Hint = fleet.Installing ? fleet.Progress(primary) : "";
                if (primary && f == Facility.Turquoise && !fleet.Installing && !row.Complete && !row.Insufficient)
                {
                    int gain = sim.PreviewArrivalCents(Facility.School, level + 1)
                        - sim.PreviewArrivalCents(Facility.School, level);
                    Description = "Confort · +" + Cents(gain) + " à l’arrivée";
                }
            }
            else
            {
                int trail = TrailIndex(f);
                int premium = sim.PreviewArrivalCents(f,sim.Level(Facility.Turquoise))-sim.FareCents(f);
                First = Cost(premium>0?"Base":"Gain");
                Second = minute == null ? new HudMetric("Descentes", Wallet(sim.Runs(trail)), HudSymbol.Tracks) :
                    new HudMetric("Tours/min", Coins(minute.Count(f)), HudSymbol.Tracks);
                var traffic=new TrailTraffic(sim,trail);
                if(minute!=null && minute.Count(f)==0 && traffic.Count>0)
                    Second=new HudMetric("En route",Coins(traffic.Count),HudSymbol.Tracks);
                Third = new HudMetric("Bosses", sim.BumpsCount(trail).ToString(), HudSymbol.Bumps);
                Fourth = new HudMetric("Portes", sim.SlalomCount(trail).ToString(), HudSymbol.Slalom);
                if (row.Axis == UpgradeAxis.Bumps || row.Axis == UpgradeAxis.Slalom)
                {
                    int count = row.Axis == UpgradeAxis.Bumps ? sim.BumpsCount(trail) : sim.SlalomCount(trail);
                    if (count < (int)sim.Effect(f, row.Axis, 0, row.Level))
                        Hint = "Pose dès que la voie est libre.";
                }
            }
        }
    }

    // Une réservation existe dès l'affectation de l'itinéraire, bien avant
    // le premier passage payant. Retirer le skieur dès le déchaussage.
    public readonly struct TrailTraffic
    {
        public readonly int Count, Leader;
        public TrailTraffic(StationSimulation sim,int trail)
        {
            Count=Leader=0;
            int best=0;
            for(int i=0;i<sim.Visitors.Count;i++)
            {
                var v=sim.Visitors[i];
                if(v.Trail!=trail || !v.Visible || v.Completed || v.Direct && !v.IsSkiing)continue;
                Count++;
                int priority=(int)v.State;
                if(trail==2 && (v.Lift==1 || v.IsSkiing))priority+=20;
                if(priority<=best)continue;
                best=priority;
                Leader=v.Id;
            }
        }
    }

    public readonly struct HudMetric
    {
        public readonly string Name, Value;
        internal readonly HudSymbol Icon;
        internal HudMetric(string name, string value, HudSymbol icon)
        {
            Name = name;
            Value = value;
            Icon = icon;
        }
    }
}
