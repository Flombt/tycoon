using System;

namespace Snowlift
{
    /// Un seul geste pour toutes les fiches. Le moteur garde le dernier mot sur chaque offre.
    /// Les secondes reçues viennent de l'horloge réelle du pilote, jamais de la vitesse de la station.
    public sealed class HudGesture : IDisposable
    {
        public const double Delay = .320;
        // À 30 Hz, six images de repère intermédiaire, neuf à la centaine entière.
        public const double MilestoneDelay = .200, HundredDelay = .300;
        public static double HoldAt(int level) => level>0 && level%100==0 ? HundredDelay : MilestoneDelay;
        const double InitialInterval = .170;
        const double FastInterval = 1d / Balance.Hz;
        const double RampSeconds = 1.5;

        readonly StationSimulation station;
        Offer offer;
        int token;
        long pending;
        double down, next, submitted, previousFrame;
        bool repeating, inFlight;
        public bool Pressed { get; private set; }
        public bool Waiting => pending != 0;
        public bool Repeating => Pressed && repeating;
        public double Interval => Cadence(submitted - down);
        public string Refusal { get; private set; } = "";

        public HudGesture(StationSimulation station)
        {
            this.station = station ?? throw new ArgumentNullException(nameof(station));
            station.Happened += Reply;
        }

        public static double Cadence(double seconds)
        {
            double u = Math.Min(1, Math.Max(0, (seconds - Delay) / RampSeconds));
            return FastInterval + (InitialInterval - FastInterval) * (1 - u) * (1 - u);
        }

        // Le cran qui termine un palier fait partie de sa jauge pleine.
        // L'en-tête donne le niveau absolu, la jauge compte les crans de ce palier.
        public static int Goal(int level) => AlpineEconomy.Next(Math.Max(1, level - 1));
        public static int Span(int level)
        {
            int target = Goal(level), previous = 0;
            while (true)
            {
                int next = AlpineEconomy.Next(Math.Max(1, previous));
                if (next >= target || next <= previous) return Math.Max(1, target - previous);
                previous = next;
            }
        }
        public static int Count(int level) => level - Goal(level) + Span(level);
        public static bool Milestone(int level) => level == Goal(level);
        public static bool IsContinuous(Facility f, UpgradeAxis axis) =>
            axis == UpgradeAxis.Fare && Balance.MaxLevel(f, axis) > 1;

        public bool Begin(Facility target, double now) => Begin(target, UpgradeAxis.Primary, 0, now);

        public bool Begin(Facility target, UpgradeAxis axis, int unit, double now)
        {
            if (Pressed || Waiting || station.Pending) return false;
            offer = station.Offer(target, axis, unit);
            milestoneToPresent = 0;
            Refusal = offer.Reason;
            if (!offer.CanBuy) return false;
            token = token == int.MaxValue ? 1 : token + 1;
            down = submitted = previousFrame = now;
            next = now + Delay;
            repeating = false;
            Pressed = true;
            return true;
        }

        public void Update(double now)
        {
            double frame = now - previousFrame;
            previousFrame = now;
            if (Waiting && !station.Pending)
            {
                // Une annulation globale ou une restauration peut supprimer le message attendu.
                pending = 0;
                Stop();
            }
            if (!Pressed || Waiting || offer.GuideAidCents>0 ||
                !IsContinuous(offer.Facility, offer.Axis) || now + 1e-8 < next)
                return;

            repeating = true;
            submitted = now;
            // Garder uniquement la fraction d'image normale. Après un à-coup,
            // repartir de maintenant sans dette ni rafale de rattrapage.
            const double tolerance = FastInterval + .001;
            double origin = frame > tolerance || now - next > tolerance ? now : next;
            next = origin + Cadence(now - down);
            if (!Submit(token)) Stop();
        }

        public bool End(bool inside)
        {
            if (!Pressed) return false;
            bool tap = inside && !repeating;
            Stop();
            return tap && Submit(0);
        }

        public void Cancel()
        {
            Stop();
            // Pause, fermeture, changement de monde ou suspension pendant un clic autonome.
            if (Waiting) station.CancelPending();
            pending = 0;
        }

        void Stop()
        {
            Pressed = false;
            if (inFlight)
            {
                station.CancelGesture(token);
                pending = 0;
                inFlight = false;
            }
        }

        bool Submit(int gesture)
        {
            if (station.Pending || Waiting) return false;
            Offer current = station.Offer(offer.Facility, offer.Axis, offer.Unit);
            // Ne jamais substituer le nouveau prix d'un autre niveau à celui du bouton pressé.
            if (!current.CanBuy || offer.Level != current.Level || offer.Target != current.Target ||
                offer.Axis != current.Axis || offer.Unit != current.Unit || offer.PriceCents != current.PriceCents ||
                offer.GuideAidCents == 0 && current.GuideAidCents > 0)
            {
                Refusal = current.Reason;
                return false;
            }
            pending = station.Request(offer.GuideAidCents > 0 ? offer : current, gesture);
            inFlight = pending != 0 && gesture > 0;
            return pending != 0;
        }

        void Reply(StationEvent e)
        {
            if (pending == 0 || e.Id != pending ||
                (e.Kind != StationEventKind.Bought && e.Kind != StationEventKind.Refused &&
                 e.Kind != StationEventKind.Season)) return;

            long command = pending;
            pending = 0;
            inFlight = false;
            if (station.LastCommand != command || !station.LastAccepted ||
                e.Facility != offer.Facility || e.Level != offer.Target ||
                e.Axis != offer.Axis || e.Unit != offer.Unit)
            {
                Refusal = station.LastReason;
                Stop();
                return;
            }

            // Examiner immédiatement le solde de la transaction avant les recettes du même tick.
            if (!Repeating) return;
            if (Milestone(e.Level))
            {
                next = Math.Max(next, submitted + HoldAt(e.Level));
                milestoneToPresent = e.Level;
            }
            offer = station.Offer(e.Facility, e.Axis, e.Unit);
            if (!offer.CanBuy || offer.GuideAidCents > 0)
            {
                Refusal = offer.Reason;
                Stop();
            }
        }

        /// Date du premier affichage réel après réception du cran, y compris si aucun tick
        /// n'avait eu lieu sur l'image de la demande.
        public void Presented(double now)
        {
            if (Repeating && !Waiting && milestoneToPresent == offer.Level)
            {
                milestoneToPresent = 0;
                next = Math.Max(next, now + HoldAt(offer.Level));
            }
        }

        int milestoneToPresent;

        public void Dispose()
        {
            Cancel();
            station.Happened -= Reply;
        }
    }
}
