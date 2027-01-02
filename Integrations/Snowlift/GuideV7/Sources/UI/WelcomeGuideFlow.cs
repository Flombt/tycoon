namespace Snowlift
{
    internal enum GuideStage { Welcome, Arrival, FirstSale, Upgrade, FirstDescent, NextProject, Complete }
    internal enum GuideAction { None, Start, Parking, Tickets, Upgrade, Lift, Office, Finish }

    // Only observed facts enter the guide. It never advances the simulation,
    // grants money, modifies facilities or interprets a menu click as a purchase.
    internal readonly struct GuideFacts
    {
        public readonly long Tick;
        public readonly bool Arrival, FirstSale, Upgraded, FirstDescent, NextProjectOpened, Career;
        public readonly bool SchoolVisited, LiftVisited;

        public GuideFacts(long tick, bool arrival, bool firstSale, bool upgraded,
            bool firstDescent, bool nextProjectOpened, bool career, bool schoolVisited = false, bool liftVisited = false)
        {
            Tick = tick;
            Arrival = arrival;
            FirstSale = firstSale;
            Upgraded = upgraded;
            FirstDescent = firstDescent;
            NextProjectOpened = nextProjectOpened;
            Career = career;
            SchoolVisited = schoolVisited;
            LiftVisited = liftVisited;
        }
    }

    internal readonly struct GuideCue
    {
        public readonly GuideStage Stage;
        public readonly GuideAction Action;
        public readonly string Title, Text, Button, Progress;
        public readonly bool Visible;

        internal GuideCue(GuideStage stage, GuideAction action, string title,
            string text, string button, string progress)
        {
            Stage = stage;
            Action = action;
            Title = title;
            Text = text;
            Button = button;
            Progress = progress;
            Visible = true;
        }
    }

    internal static class WelcomeGuideFlow
    {
        // Simulation time, not wall-clock time: pausing, relaunching and slow
        // devices do not shorten the player's opportunity to discover the game.
        internal const int SchoolVisitedFlag = 32, LiftVisitedFlag = 16;
        internal const int SchoolExplainedFlag = 64, GuideRenameUsedFlag = 128;
        internal const int StoredFlags = 15 | SchoolVisitedFlag | LiftVisitedFlag | SchoolExplainedFlag | GuideRenameUsedFlag;
        internal const long TickRate = 30;
        internal const long EndTick = 5 * 60 * TickRate;
        const long FirstSaleWait = 25 * TickRate;
        const long DescentWait = 150 * TickRate;
        const long ProjectAt = 180 * TickRate;

        internal static long ElapsedTicks(long tick,long startTick) => System.Math.Max(0,tick-startTick);

        internal static GuideCue Evaluate(GuideFacts facts, bool started,
            bool dismissed, bool officeSeen)
        {
            if (dismissed || !facts.Career || facts.Tick >= EndTick) return default;
            if (!started) return Welcome();
            // A player exploring independently may skip any already-achieved
            // milestone, including the first project, without repeating it.
            if (facts.NextProjectOpened) return Complete();
            // Prefer a concrete action over endless waiting for a simulated event.
            // The late fallback invites exploration; it never claims sales or runs.
            bool readyForLift = facts.Upgraded || facts.SchoolVisited;
            if (facts.LiftVisited || (readyForLift && (facts.FirstDescent || facts.Tick >= DescentWait)) ||
                facts.Tick >= ProjectAt)
                return officeSeen ? Complete() : Project(facts.FirstDescent);
            if (readyForLift) return Descent(facts.Upgraded);
            if (!facts.FirstDescent && !facts.FirstSale && facts.Tick < FirstSaleWait)
                return facts.Arrival ? Sales() : Arrival();
            return Upgrade(facts.FirstSale);
        }

        // Observation stages use terrain and camera, never a service drawer.
        internal static bool ObservesMap(GuideAction action) => action == GuideAction.Parking ||
            action == GuideAction.Tickets || action == GuideAction.Lift;

        internal static bool HasWorldTarget(GuideAction action) => ObservesMap(action) ||
            action == GuideAction.Upgrade || action == GuideAction.Office;

        static GuideCue Welcome() => new GuideCue(GuideStage.Welcome, GuideAction.Start,
            "Bienvenue à ta station !", "Moi, c'est Léa. Suis-moi sur le terrain, on va accueillir les premiers skieurs !",
            "C'est parti", "1 / 6");

        static GuideCue Arrival() => new GuideCue(GuideStage.Arrival, GuideAction.Parking,
            "Place aux visiteurs", "Les premières voitures vont arriver. Regarde le parking prendre vie.",
            "Voir les arrivées", "2 / 6");

        static GuideCue Sales() => new GuideCue(GuideStage.FirstSale, GuideAction.Tickets,
            "Un premier visiteur !", "Regarde les forfaits au guichet. La station commence à tourner.",
            "Voir les guichets", "3 / 6");

        static GuideCue Upgrade(bool sold) => new GuideCue(GuideStage.Upgrade, GuideAction.Upgrade,
            sold ? "Premier forfait vendu !" : "À nous de jouer !", "Choisis une amélioration pour la piste école.",
            "Voir la piste école", "4 / 6");

        static GuideCue Descent(bool upgraded) => new GuideCue(GuideStage.FirstDescent, GuideAction.Lift,
            upgraded ? "Bien joué !" : "Aux Mélèzes", "Les remontées conduisent les skieurs au sommet. Observe leur trajet !",
            "Voir les skieurs", "5 / 6");

        static GuideCue Project(bool skied) => new GuideCue(GuideStage.NextProject, GuideAction.Office,
            skied ? "Première descente !" : "Un domaine à construire", "L'office présente les prochains chantiers.",
            "Voir les projets", "6 / 6");

        static GuideCue Complete() => new GuideCue(GuideStage.Complete, GuideAction.Finish,
            "Un nom pour ta station", "Tu peux renommer ta station dans les réglages. Choisis son nom dès maintenant !",
            "Nommer ma station", "6 / 6");
    }
}
