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
            // La jauge résume exactement le rapport annoncé en en-tête, même au passage du palier.
            int span = Continuous ? AlpineEconomy.Next(Level) : Maximum;
            int progress = Continuous ? Level : active;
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
            int required = AlpineEconomy.Required(f, Axis, Level);
            if (!Complete && !Building && required > sim.Level(f, UpgradeAxis.Fare, Unit))
            {
                Action = "Disponible";
                BlockReason = "au niv. " + required;
                Price = "";
            }
            if (Axis == UpgradeAxis.Fare)
            {
                int current = sim.FareCents(f, Unit);
                int next = sim.PreviewFareCents(f, Axis, Unit, target);
                string unit = f switch
                {
                    Facility.Parking => "voiture", Facility.Tickets => "forfait",
                    Facility.Restaurant => "repas", Facility.Lessons => "élève",
                    Facility.Rental => "location", _ => Balance.IsTrail(f) ? "descente" : "visiteur"
                };
                if (!tickets) Name = Complete ? "Niveau général" : "Monter de niveau";
                Value = Complete ? Cents(current) : "+" + Cents(next - current);
                Count = Complete ? Value : Value + " / " + unit;
                Forecast = post + "Par " + unit + " · " + Cents(current) + (Complete ? "" : " → " + Cents(next));
            }
            else if (Balance.IsSeparateProject(f))
            {
                Action = Complete ? "Ouvert" : Building ? "Travaux" : "Construire";
                Caption = Complete ? "Ouvert" : "À construire";
                Value = Name;
                BlockReason = offer.Reason == "Ouvrir la Bleue" ? offer.Reason : "";
                if (BlockReason.Length > 0) Price = "";
            }
            else if (f==Facility.Pool)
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
                if(!Available && !Complete && !Building && !Insufficient && a.end==0 && BlockReason=="")
                {
                    BlockReason=offer.Reason;
                    Action="Bloqué";
                    Price="";
                }
            }
            else if (f==Facility.Lessons)
            {
                var axis=Axis;
                string Show(int n) => axis==UpgradeAxis.Primary ? Cents(sim.LessonFare(n)) :
                    (axis==UpgradeAxis.Pupils ? n+1 : n).ToString();
                Value=Complete ? Show(active) : Show(active)+" → "+Show(target);
                if (axis==UpgradeAxis.Primary) Value="Cours · "+Value;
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
                    Name="Nouvelle ligne";
                    Value=SorbiersLine.Cars(1)+" cabines · "+SorbiersLine.Seats(1)+" places";
                    Action=Complete?"Maximum":"Construire";
                    if(!sim.ActivityUnlocked(f))
                    {
                        Action="Ouvrir";
                        BlockReason="la piste Rouge";
                        Price="";
                    }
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
                        _=>Cents(sim.PreviewFareCents(f, axis, 0, n))
                    };
                    string unit=axis switch
                    {
                        UpgradeAxis.CableSpeed=>" s",
                        UpgradeAxis.CabinSize or UpgradeAxis.CabinQueue=>" pl.",_=>""
                    };
                    Value=(axis==UpgradeAxis.Terminals?"Billet ":"")+Format(active)+(Complete?"":" → "+Format(target))+unit;
                    if(axis==UpgradeAxis.CabinQueue && !Complete)Action="Agrandir";
                    if(axis==UpgradeAxis.CabinCount)Value+=" cabines";
                    if(axis==UpgradeAxis.CabinSize && !Building)
                    {
                        int done=0;
                        foreach(var car in sim.RedCars)if(car.size==a.size)done++;
                        if(done<sim.RedCars.Count)Value=done+" / "+sim.RedCars.Count+" posées";
                    }
                    if(axis==UpgradeAxis.CabinCount && !Building && sim.RedCars.Count<SorbiersLine.Cars(a.count))
                        Value=sim.RedCars.Count+" / "+SorbiersLine.Cars(a.count)+" posées";
                }
                if(axis==UpgradeAxis.CabinSize || axis==UpgradeAxis.CabinQueue)Value=Value.Replace(" pl."," places");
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
                    Value=n==1?"1 tourniquet":gates+(gates==1?" portillon":" portillons");
                }
                Forecast=Name+" · "+Value+(Axis==UpgradeAxis.Line && n>=4?" mains libres":"");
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
                Forecast = Name+" · "+Value+(axis==UpgradeAxis.Primary?" pièces":"");
                if (axis == UpgradeAxis.Ride && f == Facility.Luge && !Complete)
                    Forecast += " · " + Cents(sim.ActivityFare(f,a.level,target,a.stands)) + " par billet";
                if(active==0 && !Complete && !Building) Action="Construire";
                if(axis==UpgradeAxis.Stands && !Available && !Complete && !Building && !Insufficient && a.end==0 && BlockReason=="")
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
                        sim.RestaurantSeats + " → " + (int)sim.Effect(f, Axis, Unit, target) + " places";
                    if (!Complete && !Building) Action = opening ? "Construire" : "Agrandir";
                    if (opening) Caption = "À ouvrir";
                    Forecast = opening ? "2 places et un serveur" :
                        target == 2 ? "4 places et un deuxième serveur" :
                        Complete ? "6 places en terrasse" : "6 places et deux serveurs";
                }
                else if (Axis == UpgradeAxis.Speed)
                {
                    Name = "Service";
                    string Pace(int n) => Cents((long)Math.Round(100 * sim.Effect(f, UpgradeAxis.Speed, 0, n))) + " m/s";
                    Value = Complete ? Pace(active) : Pace(active).Replace(" m/s", "") + " → " + Pace(target);
                    Forecast = "Vitesse · " + Value;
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
                Value = count + (Complete ? "" : " → " + (skis + boards)) + " articles";
                Forecast = "Stock · " + skis + " paires et " + boards + " planches";
            }
            else if (Axis == UpgradeAxis.Speed)
            {
                bool lift = Balance.IsLift(f);
                Name = tickets ? Name : lift ? "Vitesse" : f == Facility.Parking ? "Arrivées" : "Préparation";
                double before = lift ? sim.LiftSeconds(f, active) : sim.Effect(f, Axis, Unit, active);
                double after = lift ? sim.LiftSeconds(f, target) : sim.Effect(f, Axis, Unit, target);
                Value = before <= 0 || !Complete && after <= 0 ? "Ligne fermée" :
                    Complete ? Decimal((float)before) + " s" : TimeChange(before, after);
                Forecast = (tickets ? post : lift ? "Trajet · " : f == Facility.Parking ? "Intervalle · " : "Paire de skis · ") + Value;
            }
            else if (Axis == UpgradeAxis.Bumps || Axis == UpgradeAxis.Slalom)
            {
                int trail = HudPageInfo.TrailIndex(f);
                int n = Axis == UpgradeAxis.Bumps ? sim.BumpsCount(trail) : sim.SlalomCount(trail);
                int next = (int)sim.Effect(f, Axis, Unit, target);
                int gain = sim.PreviewFareCents(f, Axis, Unit, target) - sim.FareCents(f);
                Value = Complete ? n + " en place" : (next == n ? n.ToString() : n + " → " + next) +
                    (gain > 0 ? " · +" + Cents(gain) : "");
                Forecast = Name + " · " + Value + " par descente";
            }
            else if (f == Facility.Parking)
            {
                Name = target >= GarageLayout.Level ? "Sous-sol" : "Parking";
                Value = Complete ? sim.Capacity + " places" : sim.Capacity + " → " + sim.ParkingCapacity(target) + " places";
                Forecast = Complete ? "Parking maximum · " + sim.Capacity + " places" :
                    target >= GarageLayout.Level ? "Sous-sol · " + sim.Capacity + " → " + sim.ParkingCapacity(target) + " places" :
                    (target == 4 ? "Aire B · " : "Parking · ") + sim.Capacity + " → " + sim.ParkingCapacity(target) + " places";
            }
            else if (f == Facility.Rental)
            {
                Name = "Comptoirs";
                Value = Complete ? sim.RentalCount + " postes" : target == 3 ?
                    "Atelier · " + Duration(sim.ServiceSeconds(f, target)) :
                    sim.RentalCount + " → " + (sim.RentalCount + 1) + " postes";
                Forecast = Complete ? "Trois comptoirs ouverts" : target == 3 ?
                    "Atelier · " + Duration(sim.ServiceSeconds(f, target)) + " par location" :
                    (target == 2 ? "Deuxième comptoir" : "Troisième comptoir") + " · +1 poste";
            }
            else
            {
                var fleet = new HudLiftCapacity(sim, f);
                Name = f == Facility.Violet ? "Places" : "Sièges";
                int next = (int)sim.Effect(f, Axis, Unit, target);
                Value = fleet.Target + (Complete ? "" : " → " + next) + " places";
                Forecast = (f == Facility.Violet ? "Cabine" : "Siège") + " · " + Value;
            }
            // Le prix de base du chalet, des gares ou du parc n'est qu'une partie du tarif final.
            // Le supplément encaissé tient aussi compte du niveau général et de la saison.
            if (!Building && (
                Axis == UpgradeAxis.Primary && (f == Facility.Pool || f == Facility.Lessons ||
                    f == Facility.Snowpark || f == Facility.Luge) ||
                Axis == UpgradeAxis.Terminals || Axis == UpgradeAxis.Stands))
            {
                string sale = f == Facility.Pool ? "entrée" : f == Facility.Lessons ? "élève" : "billet";
                string label = Axis == UpgradeAxis.Primary && f == Facility.Snowpark ? "Parc" :
                    Axis == UpgradeAxis.Primary && f == Facility.Luge ? "Piste" :
                    Axis == UpgradeAxis.Primary && f == Facility.Lessons && active > 0 ? "Cours" : Name;
                int before = sim.FareCents(f);
                if (active == 0 && Axis == UpgradeAxis.Primary)
                {
                    Name = label;
                    Value = Cents(sim.PreviewFareCents(f, Axis, Unit, target)) + " / " + sale;
                }
                else
                {
                    Name = label + " · " + active + (Complete ? "" : " → " + target);
                    int gain = Complete ? 0 : sim.PreviewFareCents(f, Axis, Unit, target) - before;
                    Value = (Complete ? Cents(before) : "+" + Cents(gain)) + " / " + sale;
                }
                Forecast = Name + " · " + Value;
            }
            if (BlockReason.Length != 0 && required > 0) Action = "Disponible";
            if (BlockReason.StartsWith("Ouvrir ", StringComparison.Ordinal))
            {
                Action="Ouvrir";
                BlockReason=BlockReason.Substring(7);
            }
            else if (BlockReason.StartsWith("Accessible en saison ", StringComparison.Ordinal))
            {
                Action="Disponible";
                BlockReason=BlockReason.Substring("Accessible ".Length);
            }
            if (!Complete && !Building && offer.Reason == StationSimulation.GuidePurchaseLimitReason)
            {
                Action = "Disponible";
                BlockReason = offer.Reason;
                Price = "";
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
                if ((uint)service >= StationSave.ServiceCount) continue;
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
                case StationEventKind.Boarded:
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

        public static int Tier(int level) => AlpineEconomy.Tier(level) + 1;

        public static string Booth(int level) => Tier(level) switch
        {
            2 => "Bois renforcé", 3 => "Acier", 4 => "Bronze", 5 => "Argent",
            6 => "Or", 7 => "Platine", 8 => "Cristal", 9 => "Légende alpine", _ => "Bois"
        };

        public HudPageInfo(StationSimulation sim, Facility f, HudRowInfo row, int selectedGate = 0,
            HudMinute minute = null)
        {
            LiftChanging = false;
            bool tickets = f == Facility.Tickets;
            int gate = !tickets ? 0 : sim.GateBuilt(selectedGate) ? selectedGate : StationLayout.GateIndex(0);
            int level = sim.Level(f, UpgradeAxis.Fare, gate);
            bool open = sim.ActiveLevel(f) > 0;
            Rank = open ? Tier(level) : 0;
            RankCount = Tier(Balance.MaxLevel(f, UpgradeAxis.Fare));
            int goal = AlpineEconomy.Next(level);
            Current = !open ? row.Building ? "En travaux" : "À construire" :
                Rank == RankCount ? "Niv. " + level + " · Max" : "Niv. " + level + " → " + goal;
            Quality = Rank == RankCount ? "Légende alpine" : Booth(goal) + " au niv. " + goal;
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
            HudMetric Queue(int n) => new HudMetric("En file", Coins(n), HudSymbol.People);
            First = new HudMetric("Revenus/min", Cents(sim.MinuteCents(f, gate)), HudSymbol.Statistics);
            Second = new HudMetric(tickets ? "Tarif " + HudServiceInfo.GateNumber(gate) :
                f == Facility.Restaurant ? "Menu" : f == Facility.Rental ? "Skis" : "Tarif",
                open ? Cents(sim.FareCents(f, gate)) : "—", HudSymbol.Coin);
            if (Balance.IsLift(f))
            {
                int lift = (int)f - (int)Facility.Turquoise;
                var fleet = new HudLiftCapacity(sim, f);
                LiftChanging = fleet.ChangingSize;
                float seconds = sim.RideSeconds(lift);
                Third = new HudMetric("Durée", seconds > 0 ? HudText.Decimal(seconds) + " s" : "—", HudSymbol.Timer);
                Fourth = new HudMetric("Places", fleet.OnLine, f == Facility.Violet ? HudSymbol.Cabin : HudSymbol.Seats);
                Hint = fleet.ChangingSize ? "Pose en gare · " + fleet.Equipped + " / " + fleet.Fleet : "";
            }
            else if (f == Facility.Sorbiers)
            {
                var line = sim.Activity(f);
                Category = "Télécabine";
                Third = new HudMetric("Durée", open ? SorbiersLine.Seconds(line.speed) + " s" : "—", HudSymbol.Timer);
                Fourth = new HudMetric("Places", open ? SorbiersLine.Seats(line.size).ToString() : "—", HudSymbol.RedCabin);
                if (open) Hint = sim.ActivityQueue(f) + " en file · " + sim.RedCars.Count + " cabines";
            }
            else if (f == Facility.Pool)
            {
                Category = "Piscine";
                Third = new HudMetric("Dans l’eau", sim.Bathers + "/" + sim.Pool.Capacity, HudSymbol.Pool);
                Fourth = Queue(sim.PoolQueue);
            }
            else if (f == Facility.Lessons)
            {
                Category = "Loisirs";
                int staff = open ? sim.Lessons.coaches : 0;
                Third = new HudMetric("Élèves", sim.CurrentPupils + "/" + staff * sim.Lessons.Seats, HudSymbol.People);
                Fourth = new HudMetric("Moniteurs", staff.ToString(), HudSymbol.Coach);
            }
            else if (Balance.IsActivity(f))
            {
                var ride = sim.Activity(f);
                if (SurfaceLine.Is(f))
                {
                    Category = "Remontée";
                    Third = new HudMetric("Places", open ? SurfaceLine.Get(f,ride.level).capacity.ToString() : "—", HudSymbol.Lift);
                }
                else
                {
                    Category = "Loisirs";
                    Third = new HudMetric("Guichets", open ? (1 + ride.second).ToString() : "0", HudSymbol.Counter);
                }
                Fourth = Queue(sim.ActivityQueue(f));
            }
            else if (tickets)
            {
                Third = new HudMetric("Guichets", Coins(sim.GateCount), HudSymbol.Counter);
                Fourth = Queue(sim.TicketWaiting(gate));
            }
            else if (f == Facility.Restaurant)
            {
                Third = new HudMetric("Places", sim.ReservedMeals + "/" + sim.RestaurantSeats, HudSymbol.Seats);
                Fourth = new HudMetric("Serveurs", Coins(sim.Waiters), HudSymbol.People);
                if (open && sim.ReservedMeals == sim.RestaurantSeats) Hint = "Terrasse complète";
            }
            else if (f == Facility.Parking)
            {
                int outside = (sim.BarrierCar(0)!=null?1:0)+(sim.BarrierCar(1)!=null?1:0)+(sim.BarrierCar(2)!=null?1:0);
                Third = new HudMetric("Libres", sim.FreeSpaces + "/" + sim.Capacity, HudSymbol.Stall);
                Fourth = new HudMetric("En attente", Coins(outside), HudSymbol.Barrier);
                if (sim.FreeSpaces == 0) Hint = "Parking complet";
            }
            else if (f == Facility.Rental)
            {
                Third = new HudMetric("Paires", sim.StockAvailable(GearKind.Skis) + "/" + sim.StockCapacity(GearKind.Skis), HudSymbol.Skis);
                Fourth = Queue(sim.RentalWaiting);
                if (sim.StockCapacity(GearKind.Snowboard) > 0)
                    Hint = "Planches · " + sim.StockAvailable(GearKind.Snowboard) + "/" + sim.StockCapacity(GearKind.Snowboard) +
                        " libres · " + Cents(sim.RentalPriceCents(GearKind.Snowboard)) + " pièces";
                if (sim.StockBlocked) Hint = "Stock épuisé · En attente d’un retour";
            }
            else
            {
                int trail = TrailIndex(f);
                Third = new HudMetric("Bosses", Coins(sim.BumpsCount(trail)), HudSymbol.Bumps);
                Fourth = new HudMetric("Portes", Coins(sim.SlalomCount(trail)), HudSymbol.Slalom);
                if (row.Axis == UpgradeAxis.Bumps || row.Axis == UpgradeAxis.Slalom)
                {
                    int count = row.Axis == UpgradeAxis.Bumps ? sim.BumpsCount(trail) : sim.SlalomCount(trail);
                    if (count < (int)sim.Effect(f, row.Axis, 0, row.Level))
                        Hint = "Pose dès que la voie est libre";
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
