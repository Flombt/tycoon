using System;
using System.Collections.Generic;
using UnityEngine;

namespace Snowlift
{
    public sealed partial class StationSimulation
    {
        readonly List<PurchaseCommand> requests = new List<PurchaseCommand>(8);
        long lastSubmitted;
        internal bool GuideAidEnabled { get; set; }
        bool GuideAidActive => GuideAidEnabled && !Unlimited && Season == 1;

        static int GuideStandBit(Facility facility) => facility switch
        {
            Facility.Parking => 1, Facility.Tickets => 2,
            Facility.School => 4, Facility.Turquoise => 8, _ => 0
        };

        internal bool RegisterGuideStand(Facility facility)
        {
            int bit = GuideStandBit(facility);
            if (!GuideAidActive || bit == 0 || (s.guideAidStops & bit) != 0) return false;
            s.guideAidStops |= bit;
            return true;
        }

        bool GuideAidAvailable(Facility facility, UpgradeAxis axis) =>
            GuideAidActive && axis == UpgradeAxis.Fare &&
            (s.guideAidStops & ~s.guideAidUsed & GuideStandBit(facility)) != 0;
        public bool Pending => requests.Count != 0;
        public long LastCommand => s.lastProcessed;
        public bool LastAccepted { get; private set; }
        public string LastReason { get; private set; } = "";
        public int Level(Facility f) => Balance.IsSeparateProject(f) ? Project(f).paid : f == Facility.Pool ? s.pool.Paid(UpgradeAxis.Primary) : f == Facility.Lessons ? Lessons.Paid(UpgradeAxis.Primary) : Balance.IsActivity(f) ? Activity(f).Paid(UpgradeAxis.Primary) : s.levels[(int)f];
        public int ActiveLevel(Facility f) => Balance.IsSeparateProject(f) ? Project(f).active : f == Facility.Pool ? s.pool.level : f == Facility.Lessons ? Lessons.fare : Balance.IsActivity(f) ? Activity(f).level : s.active[(int)f];
        public float Remaining(Facility f) => Math.Max(0, (Balance.IsSeparateProject(f) ? Project(f).end : f == Facility.Pool ? s.pool.end : f == Facility.Lessons ? Lessons.end : Balance.IsActivity(f) ? Activity(f).end : s.ends[(int)f]) - Tick) / (float)Balance.Hz;
        public float Progress(Facility f)
        {
            if (Balance.IsSeparateProject(f))
            {
                var p = Project(f);
                return p.end <= Tick ? 1f : Mathf.Clamp01(1f - (p.end - Tick) / (float)p.duration);
            }
            if (f == Facility.Pool) return Mathf.Clamp01(1f - (s.pool.end - Tick) / (float)PoolState.WorkTicks);
            if (f == Facility.Lessons) return Mathf.Clamp01(1f - (Lessons.end - Tick) / (float)LessonState.WorkTicks);
            if (Balance.IsActivity(f)) return Activity(f).Progress(Tick);
            int index = (int)f;
            return s.ends[index] <= Tick ? 1f :
                Mathf.Clamp01(1f - (float)(s.ends[index] - Tick) / s.durations[index]);
        }

        ref StationSave.MountainProject Project(Facility f)
        {
            if (f == Facility.Pisteurs) return ref s.pisteurs;
            if (f == Facility.SpruceTow) return ref s.spruceTow;
            throw new ArgumentOutOfRangeException(nameof(f));
        }

        void BuyProject(Facility f, int target, int ticks, long end)
        {
            ref var p = ref Project(f);
            p.paid = target;
            p.duration = ticks;
            p.end = end;
            if (ticks == 0) p.active = target;
        }

        void FinishProject(Facility f)
        {
            ref var p = ref Project(f);
            if (p.end == 0 || Tick < p.end) return;
            p = p.Complete();
            Emit(StationEventKind.Opened, f, (int)f);
        }

        // Même portefeuille que les aménagements. Une enseigne n'est ni un niveau,
        // ni un investissement ouvrant la saison suivante.
        public int SignPriceCents => Unlimited ? 0 : 1000;
        public bool CanPayForSign => CoinsCents >= SignPriceCents &&
            SpentCents <= long.MaxValue - SignPriceCents;

        internal bool TryPayForSign()
        {
            if (!CanPayForSign) return false;
            s.coinsCents -= SignPriceCents;
            s.spentCents += SignPriceCents;
            return true;
        }

        public Offer Offer(Facility f) => Offer(f, UpgradeAxis.Primary);

        public Offer Offer(Facility f, UpgradeAxis axis, int unit = 0)
        {
            if ((uint)f >= StationSave.ServiceCount) throw new ArgumentOutOfRangeException(nameof(f));
            if (!Supported(f, axis, unit))
                return new Offer(this, f, axis, unit, 0, 0, 0, "Option indisponible", 0);
            int level = Level(f, axis, unit);
            int cap = Balance.MaxLevel(f, axis);
            int price = balance.PriceCents(f, axis, level);
            long missing = Unlimited ? 0 : Math.Max(0, price - CoinsCents);
            int guideAid = 0;
            bool primary = axis == UpgradeAxis.Primary;
            string reason = "";
            string bath = f == Facility.Pool ? PoolReason(axis, level) : "";
            int required = AlpineEconomy.Required(f,axis,level);
            if (bath != "") reason = bath;
            else if (f == Facility.Lessons && !LessonsUnlocked) reason = "Ouvrir la Bleue";
            else if (f == Facility.Lessons && Lessons.end != 0) reason = "Chantier en cours";
            else if (f == Facility.Lessons && !primary && Lessons.fare == 0) reason = "Construire le chalet";
            else if (Balance.IsActivity(f) && Activity(f).end != 0) reason = "Chantier en cours";
            else if (Balance.IsActivity(f) && !ActivityUnlocked(f)) reason = f==Facility.Tow?"Ouvrir la Noire":f==Facility.Sorbiers?"Ouvrir la Rouge":f==Facility.Snowpark?"Accessible en saison 2":"Terminer une descente École";
            else if (Balance.IsActivity(f) && !primary && ActiveLevel(f) == 0) reason = "Ouvrir l’attraction";
            else if (axis == UpgradeAxis.SecondDesk && ActiveLevel(f) < 2) reason = "Piste niveau 2";
            else if (primary && level != ActiveLevel(f)) reason = "Chantier en cours";
            else if (f == Facility.SpruceTow && ActiveLevel(Facility.Blue) == 0) reason = "Ouvrir la Bleue";
            else if (Balance.IsBusAxis(axis) && !BusStopReady &&
                (axis != UpgradeAxis.BusStop || level != 0))
                reason = s.bus.paid ? "Arrêt en construction" : "Construire l’arrêt de bus";
            else if (!primary && f == Facility.Restaurant && ActiveLevel(f) == 0)
                reason = "Construire le restaurant";
            else if (level >= cap)
                reason = primary && Balance.IsTrail(f) ? "Ouverte" : "Niveau maximal";
            else if (axis == UpgradeAxis.Stands && ActiveLevel(f) <= level)
                reason = "Parc niveau " + (level + 1);
            else if ((f == Facility.Red || f == Facility.Black || f == Facility.Orange || f == Facility.Violet) && Season < 2)
                reason = "Accessible en saison 2";
            else if (axis == UpgradeAxis.GroomFleet && GroomerCount>=OpenSlopes) reason = "Ouvrir une autre piste";
            else if (!primary && f == Facility.Tickets && !GateBuilt(unit)) reason = "Guichet fermé";
            else if (!primary && Balance.IsTrail(f) && ActiveLevel(f) == 0) reason = "Ouvrir la piste";
            else if (f == Facility.Orange && ActiveLevel(Facility.Red) == 0) reason = "Ouvrir la Rouge";
            else if (f == Facility.Violet && ActiveLevel(Facility.Black) == 0) reason = "Ouvrir la Noire";
            else if (f == Facility.Season && (Descents < 50 || SeasonRuns(1) < 8 || Families < 3))
                reason = "Objectifs de saison à remplir";
            else if (f >= Facility.Blue && f <= Facility.Black && !PathExists(1 + (int)f - (int)Facility.Blue))
                reason = "Itinéraire indisponible";
            else if (required>Level(f,UpgradeAxis.Fare,unit)) reason = "Disponible au niveau " + required;
            else
            {
                if (GuideAidAvailable(f, axis)) guideAid = (int)missing;
                if (!Unlimited && SpentCents > long.MaxValue - (price - guideAid)) reason = "Plafond comptable";
                else if (missing > guideAid) reason = "Solde insuffisant";
            }
            return new Offer(this, f, axis, unit, level, Math.Min(cap, level + 1), price, reason,
                missing - guideAid, reason == "" ? guideAid : 0);
        }

        // L'identifiant croissant est local au profil et conservé même si le geste est annulé.
        public PurchaseCommand Prepare(Offer offer, int gesture = 0) =>
            new PurchaseCommand(checked(++s.nextCommand), offer, gesture);

        public long Submit(PurchaseCommand command)
        {
            if (requests.Count >= 8 || command.Id <= lastSubmitted || command.Id <= s.lastProcessed ||
                command.Id > s.nextCommand) return 0;
            lastSubmitted = command.Id;
            requests.Add(command);
            return command.Id;
        }

        public long Request(Offer offer, int gesture = 0) => Submit(Prepare(offer, gesture));

        public void CancelPending() => requests.Clear();

        public void CancelGesture(int gesture)
        {
            if (gesture <= 0) return;
            for (int i = requests.Count - 1; i >= 0; i--)
                if (requests[i].Gesture == gesture) requests.RemoveAt(i);
        }

        void ProcessCommands()
        {
            // Les effets émis au cours d'une transaction ne peuvent avancer une autre commande.
            long cutoff = s.nextCommand;
            while (requests.Count != 0 && requests[0].Id <= cutoff)
            {
                PurchaseCommand intent = requests[0];
                requests.RemoveAt(0);
                if (intent.Id <= s.lastProcessed) continue;
                s.lastProcessed = intent.Id;
                Offer proposed = intent.Offer;
                var f = proposed.Facility;
                var axis = proposed.Axis;
                int unit = proposed.Unit;
                Offer current = Offer(f, axis, unit);
                // L'aide affichée est réservée à cette commande. Une recette ne relève pas le débit confirmé.
                int debit = Unlimited ? 0 : proposed.PlayerPriceCents;
                if (proposed.Owner != this || proposed.Season != Season || proposed.Tick > Tick ||
                    proposed.Level != current.Level || proposed.Target != current.Target ||
                    proposed.PriceCents != current.PriceCents)
                    LastReason = "Offre périmée";
                else if (!proposed.CanBuy) LastReason = proposed.Reason;
                else if (!current.CanBuy) LastReason = current.Reason;
                else if (proposed.GuideAidCents > 0 && !GuideAidAvailable(f, axis)) LastReason = "Offre périmée";
                else if (CoinsCents < debit) LastReason = "Solde insuffisant";
                else if (SpentCents > long.MaxValue - debit) LastReason = "Plafond comptable";
                else if (current.Target != current.Level + 1) LastReason = "Niveau invalide";
                else LastReason = "";
                LastAccepted = LastReason == "";
                if (!LastAccepted)
                {
                    Emit(StationEventKind.Refused, f, intent.Id, 0, axis, unit);
                    continue;
                }

                if (f == Facility.Season)
                {
                    TrySeason(intent.Id);
                    return;
                }
                long total = checked(SpentCents + debit);
                bool primary = axis == UpgradeAxis.Primary;
                int ticks = primary ? balance.BuildTicks(f, current.Level) : 0;
                long end = ticks == 0 ? 0 : checked(Tick + ticks);
                int index = (int)f;
                s.coinsCents -= debit; s.spentCents = total;
                // L'ouverture est un objectif distinct. Les axes d'une piste ouverte comptent.
                if (!primary || !Balance.IsTrail(f) && !Balance.IsSeparateProject(f)) s.upgraded = true;
                if (Balance.IsSeparateProject(f)) BuyProject(f, current.Target, ticks, end);
                else if (axis == UpgradeAxis.Fare && index >= StationSave.Facilities)
                    s.activityRanks[index - StationSave.Facilities] = current.Target - 1;
                else if (f == Facility.Pool) s.pool.Build(axis, Tick);
                else if (f == Facility.Lessons) Lessons.Build(axis, Tick);
                else if (Balance.IsActivity(f)) Activity(f).Build(axis, Tick);
                else if (primary)
                {
                    s.levels[index] = current.Target;
                    s.durations[index] = ticks; s.ends[index] = end;
                    if (ticks == 0) s.active[index] = current.Target;
                }
                else if(axis==UpgradeAxis.GroomFleet) s.groomers=current.Target;
                else if (Balance.IsGrooming(axis))
                {
                    for(int i=0;i<4;i++)
                    {
                        if(i!=0 && !Snow(i).Working)continue;
                        if(axis==UpgradeAxis.GroomSpeed)Snow(i).speed=current.Target;
                        else Snow(i).width=current.Target;
                    }
                }
                else if (axis == UpgradeAxis.Stock)
                    s.stockLevel = current.Target;
                else if (Balance.IsBusAxis(axis))
                    BuyBusUpgrade(axis, current.Target);
                else
                {
                    s.increments[Index(f, axis, unit)] = current.Target - 1;
                    if (axis == UpgradeAxis.Bumps || axis == UpgradeAxis.Slalom)
                        InstallMarkers();
                    if (axis == UpgradeAxis.Speed && Balance.IsLift(f))
                    {
                        int lift = index - (int)Facility.Turquoise;
                        var line = s.lines[lift];
                        line.startSpeed = line.speed;
                        line.targetSpeed = Balance.Speed(lift, current.Target);
                        line.rampStart = Tick;
                    }
                }
                if (proposed.GuideAidCents > 0) s.guideAidUsed |= GuideStandBit(f);
                Emit(StationEventKind.Bought, f, intent.Id, -debit, axis, unit);
            }
        }

        void FinishWorks()
        {
            AdvanceCoaches();
            FinishPool();
            FinishActivity(Facility.Luge);
            FinishActivity(Facility.Snowpark);
            FinishActivity(Facility.Sorbiers);
            foreach(var ride in SurfaceLine.Types)if(Activity(ride).end!=0)FinishSurface(ride);
            if(s.sorbiers.level>0)s.fleet.Advance(s.sorbiers);
            for (int index = 0; index < s.ends.Length; index++)
            {
                if (s.ends[index] == 0 || Tick < s.ends[index]) continue;
                Facility f = (Facility)index;
                if (f == Facility.Parking) s.preferredParking = s.active[index];
                if (f >= Facility.Blue && f <= Facility.Black)
                    s.preferredTrail = 1 + index - (int)Facility.Blue;
                s.ends[index] = 0;
                s.active[index] = s.levels[index];
                Emit(StationEventKind.Opened, f, index);
            }
            // Finish legacy Blue first: migrated projects can share its original deadline.
            FinishProject(Facility.Pisteurs);
            FinishProject(Facility.SpruceTow);
        }

        // Construire le premier pas du nouveau domaine à part. La même simulation
        // reste propriétaire de l'interface et des anciennes commandes. Les vues
        // et témoins ne reçoivent aucun événement avant l'écriture durable.
        internal Func<StationSimulation,string> PublishSeason;
        void TrySeason(long command)
        {
            CancelPending();
            var notices=new List<StationEvent>(20);
            var candidate=new StationSimulation(seedStation:false,balance:balance);
            candidate.Happened+=notices.Add;
            candidate.bonusThisTick=bonusThisTick;
            candidate.NextSeason(s);
            candidate.Emit(StationEventKind.Season,Facility.Season,command);
            candidate.CompleteStep();
            candidate.Happened-=notices.Add;
            var refusal=PublishSeason?.Invoke(candidate);
            if(!string.IsNullOrEmpty(refusal))
            {
                LastAccepted=false;
                LastReason=refusal;
                Emit(StationEventKind.Refused,Facility.Season,command);
                return;
            }
            pendingBonus=null;
            ResetLinks();
            s=candidate.s;
            markersPending=candidate.markersPending;
            RebuildLinks();
            foreach(var notice in notices)Happened?.Invoke(notice);
        }

        void NextSeason(StationSave old, bool seedStation = true)
        {
            ResetLinks();
            s = new StationSave
            {
                wallet = NextWallet(old), surface = old.CopySurface(), luge = old.luge.Copy(), lessons = old.lessons.Copy(), pool = old.pool.Copy(),
                pisteurs = old.pisteurs.Complete(), spruceTow = old.spruceTow.Complete(),
                unlimited = old.unlimited, coinsCents = old.unlimited ? 0 : Balance.OpeningFunds * 100, tick = old.tick,
                bonusThrough = old.bonusThrough, bonusLength = old.bonusLength,
                bonusOfferUntil = old.bonusOfferUntil,
                lastUtc = old.lastUtc, rng = old.rng, appearanceRng = old.appearanceRng,
                routeRng = old.routeRng, sequence = old.sequence, nextId = old.nextId,
                nextCommand = old.nextCommand, lastProcessed = old.lastProcessed,
                regulars=new List<StationSave.Regular>(old.regulars),
                runs = (int[])old.runs.Clone(), arrivals = old.arrivals, departures = old.departures,
                installedBumps = (int[])old.installedBumps.Clone(), installedSlalom = (int[])old.installedSlalom.Clone(),
                firstSale = old.firstSale, upgraded = old.upgraded, groomers=old.groomers
            };
            foreach(var a in s.surface)a.release=0;
            foreach (Facility f in new[]{Facility.Luge,Facility.Lessons,Facility.Carpet,Facility.Rope,Facility.Pool})
                s.activityRanks[(int)f-StationSave.Facilities]=old.activityRanks[(int)f-StationSave.Facilities];
            Array.Clear(s.lessons.crew, 0, s.lessons.crew.Length);
            for (int i = (int)Facility.Blue; i <= (int)Facility.Black; i++)
                s.active[i] = s.levels[i] = old.levels[i];
            for (int i = 0; i < 4; i++)
                foreach (var axis in new[] { UpgradeAxis.Fare, UpgradeAxis.Bumps, UpgradeAxis.Slalom })
                {
                    int slot = Index(TrailFacility(i), axis, 0);
                    s.increments[slot] = old.increments[slot];
                }
            s.active[(int)Facility.Season] = s.levels[(int)Facility.Season] = 2;
            for (int i = 0; i < 4; i++)
            {
                s.snow[i].speed = old.snow[i].speed;
                s.snow[i].width = old.snow[i].width;
            }
            InstallMarkers();
            CreateFleet();
            if (seedStation) SeedStation();
        }

        // Partie indépendante. Les achats passent par les règles du jeu, sans visiteurs
        // pendant les travaux et sans commandes sur le profil du joueur.
        internal static StationSimulation CreateMaximum()
        {
            var game = new StationSimulation(seedStation: false, unlimited: true) { ArrivalsEnabled = false };
            game.NextSeason(game.s, seedStation: false);
            game.previewSurface=true;
            void Max(Facility f, UpgradeAxis axis, int unit = 0)
            {
                int limit = Balance.MaxLevel(f, axis);
                if (limit == 0) return;
                while (game.Level(f, axis, unit) < limit)
                {
                    var offer = game.Offer(f, axis, unit);
                    if (!offer.CanBuy) throw new InvalidOperationException($"{f} {axis} · {offer.Reason}");
                    game.Request(offer);
                    game.Step(StepSeconds);
                    if (!game.LastAccepted) throw new InvalidOperationException(game.LastReason);
                    for (int i = 0; i < 10 * Balance.Hz && game.ActiveLevel(f, axis, unit) < offer.Target; i++)
                        game.Step(StepSeconds);
                    if (game.ActiveLevel(f, axis, unit) != offer.Target)
                        throw new InvalidOperationException($"Travaux inachevés · {f} {axis}");
                }
            }

            // Les pistes ouvrent leurs remontées et les places des dameuses.
            foreach (var trail in new[] { Facility.Blue, Facility.Red, Facility.Black })
                Max(trail, UpgradeAxis.Primary);
            // General levels unlock capacity. Always complete them before fitting chairs.
            foreach (var lift in new[] { Facility.Turquoise, Facility.Orange, Facility.Violet })
                Max(lift, UpgradeAxis.Fare);
            var axes = (UpgradeAxis[])Enum.GetValues(typeof(UpgradeAxis));
            foreach (Facility f in Enum.GetValues(typeof(Facility)))
            foreach (var axis in axes)
            {
                int units = f == Facility.Tickets && (axis == UpgradeAxis.Speed || axis == UpgradeAxis.Fare)
                    ? StationLayout.GateCount : 1;
                for (int unit = 0; unit < units; unit++) Max(f, axis, unit);
            }
            // Laisser les sièges passer en gare et accueillir les premiers clients.
            game.ArrivalsEnabled = true;
            for (int i = 0; i < 90 * Balance.Hz; i++) game.Step(StepSeconds);
            return game;
        }

        void Credit(int actorId, StationEventKind kind, Facility f, int cents, int unit = 0, UpgradeAxis axis = UpgradeAxis.Fare)
        {
            long paid = bonusThisTick && cents > 0 ? cents * 2L : cents;
            if (paid > 0)
            {
                long coins = checked(CoinsCents + paid);
                long earned = checked(EarnedCents + paid);
                s.coinsCents = coins; s.earnedCents = earned; s.firstSale = true;
                s.receipts.Add(new StationSave.Receipt { tick = Tick, amountCents = paid, serviceKey = 1+(int)f, unit=unit, doubled = bonusThisTick, busFare = kind == StationEventKind.BusArrived });
            }
            else if(kind==StationEventKind.Arrived)s.freeArrivals.Add(Tick);
            Emit(kind, f, actorId, paid, axis, unit);
        }

        public long WindowIncome => WindowIncomeCents / 100;
        public long WindowIncomeCents => ReceiptWindow(true);

        public float IncomePerMinute => s.observedTicks == 0 ? 0 :
            WindowIncomeCents * (60f * Balance.Hz) / (100f * s.observedTicks);

        public void MarkTime(long utcSeconds) => s.lastUtc = Math.Max(s.lastUtc, utcSeconds);

        internal (long Credit, long Seconds) ForecastAbsence(long utcSeconds)
        {
            if (s.lastUtc <= 0 || utcSeconds <= s.lastUtc || s.observedTicks < 60 * Balance.Hz)
                return default;

            long seconds = Math.Min(7200, utcSeconds - s.lastUtc);
            long credit = checked((long)((decimal)ReceiptWindow(false) * seconds * Balance.Hz / (5 * s.observedTicks)));
            return (credit, seconds);
        }

        public long ApplyAbsence(long utcSeconds) => ApplyAbsenceCents(utcSeconds) / 100;
        public long ApplyAbsenceCents(long utcSeconds)
        {
            var (credit, seconds) = ForecastAbsence(utcSeconds);
            if (seconds == 0)
            {
                MarkTime(utcSeconds);
                return 0;
            }
            s.coinsCents = checked(CoinsCents + credit);
            s.wallet.RememberReturn(credit, seconds);
            s.lastUtc = utcSeconds;
            return credit;
        }
    }
}
