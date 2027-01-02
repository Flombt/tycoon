using System;
using System.Globalization;
using System.Text;

namespace Snowlift
{
    public static class HudText
    {
        static readonly NumberFormatInfo French = new NumberFormatInfo
        {
            NumberDecimalSeparator = ",",
            NumberGroupSeparator = "\u202f",
            NumberGroupSizes = new[] { 3 }
        };

        public static string Coins(long amount) => amount.ToString("N0", French);

        // Seuls les montants entiers perdent leur virgule. Aucun aller-retour par un flottant.
        public static string Cents(long cents) => cents % 100 == 0 ? Coins(cents / 100) :
            (cents / 100m).ToString("N2", French);
        public static string WalletCents(long cents) => Cents(cents);
        // Retained for old callers: unavailable controls show just their action and exact price.
        public static string Shortfall(long cents) => "";
        // Afficher 1 s jusqu’à la fin des travaux, même pour une fraction de seconde.
        public static string ConstructionTime(float remaining) =>
            Math.Ceiling(remaining).ToString("0", French) + " s";

        public static string Duration(double value) => value.ToString("0.###", French) + " s";
        public static string Factor(double value) => "×" + value.ToString("0.000#", French);
        public static string Seconds(float value) => value.ToString("0.00", French) + " s";
        public static string Decimal(float n) => n.ToString("0.#", French);
        // Durée à la précision utile. Deux petits gains successifs ne doivent pas disparaître à l’arrondi.
        public static string TimeChange(double before, double after)
        {
            string format = before.ToString("0.0", French) != after.ToString("0.0", French) ? "0.0" :
                before.ToString("0.00", French) != after.ToString("0.00", French) ? "0.00" : "0.###";
            return before.ToString(format, French) + " s → " + after.ToString(format, French) + " s";
        }

        public static string Wallet(long amount)
        {
            if (amount < 1000000) return Coins(amount);
            decimal value = amount;
            int k = 0;
            while (value >= 1000 && k < 6) { k++; value /= 1000; }
            return (Math.Floor(value * 10) / 10).ToString("0.#", French)
                + (k switch { 2 => " M", 3 => " Md", 4 => " T", _ => " ×10" + 3 * k });
        }

        public static string Missing(long amount) => "";

        public static string Trail(int index) => index switch
        {
            0 => "l’École", 1 => "la Bleue", 2 => "la Rouge", 3 => "la Noire", _ => "la piste"
        };

        public static string Service(Facility f) => f switch
        {
            Facility.Parking => "Parking", Facility.Tickets => "Guichets",
            Facility.Pisteurs => "Poste des pisteurs", Facility.SpruceTow => "Téléski des Épicéas",
            Facility.Carpet => "Tapis roulant", Facility.Rope => "Corde", Facility.Tow => "Tire-fesse",
            Facility.Sorbiers => SorbiersLine.Name, Facility.Snowpark => "Snowpark", Facility.Pool => "Les Bains", Facility.Lessons => "Moniteurs de ski", Facility.Luge => "Piste de luge", Facility.Restaurant => "Restaurant", Facility.Rental => "Location", Facility.Turquoise => "Les Mélèzes",
            Facility.Orange => DomainLayout.LiftNames[1], Facility.Violet => DomainLayout.LiftNames[2],
            Facility.School => "École", Facility.Blue => "Bleue", Facility.Red => "Rouge", Facility.Black => "Noire",
            _ => "Haute vallée"
        };

        public static bool TryName(string value, out string name, out string reason)
        {
            name = "";
            reason = "Entre un nom de 1 à 18 caractères.";
            if (value == null || value.Length == 0) return false;
            foreach (char c in value)
            {
                if (char.IsControl(c) || c == '<' || c == '>' || c == '\u2028' || c == '\u2029')
                {
                    reason = "Retire les balises et sauts de ligne.";
                    return false;
                }
            }

            string normalized;
            try { normalized = value.Trim().Normalize(NormalizationForm.FormC); }
            catch (ArgumentException) { return false; }
            int[] starts = StringInfo.ParseCombiningCharacters(normalized);
            if (starts.Length == 0 || starts.Length > 18) return false;
            foreach (char c in normalized)
            {
                var category = char.GetUnicodeCategory(c);
                if (char.IsLetterOrDigit(c) || c == ' ' || c == '\'' || c == '’' || c == '-' ||
                    c == '‐' || c == '‑' || category == UnicodeCategory.NonSpacingMark) continue;
                reason = "Ce caractère n’est pas accepté.";
                return false;
            }
            if (!char.IsLetterOrDigit(normalized[0]) &&
                char.GetUnicodeCategory(normalized[0]) == UnicodeCategory.NonSpacingMark) return false;
            name = normalized;
            reason = "";
            return true;
        }

        public static string Journey(StationSimulation.Visitor v) => v.State switch
        {
            StationSimulation.VisitState.WalkingToGate => "Va au guichet",
            StationSimulation.VisitState.Queueing => "Attend son forfait",
            StationSimulation.VisitState.Paying => v.Paid ? "Attend une place en station" : "Achète son forfait",
            StationSimulation.VisitState.Inside => "Franchit le portillon",
            StationSimulation.VisitState.WalkingToRental => "Va au chalet",
            StationSimulation.VisitState.RentalQueue => "Attend au chalet",
            StationSimulation.VisitState.Renting => v.Rented ? "Attend une place en piste" : v.LoanKind == GearKind.Snowboard ? "Loue une planche" : "Loue ses skis",
            StationSimulation.VisitState.WalkingToLift => "Rejoint le quai",
            StationSimulation.VisitState.LiftQueue => "Attend sur le quai",
            StationSimulation.VisitState.Boarding => "Embarque",
            StationSimulation.VisitState.Riding => v.Lift == 2 ? "Monte en cabine" : "Monte en télésiège",
            StationSimulation.VisitState.Unloading => "Débarque",
            StationSimulation.VisitState.ToSlope => "Rejoint " + Trail(v.Trail),
            StationSimulation.VisitState.Skiing when v.OnLink => v.Loop switch
            {
                LoopPhase.Towing => "Monte aux Épicéas",
                LoopPhase.Traverse => "Rejoint la Bleue",
                LoopPhase.Waiting => "Attend la perche",
                _ => "Rejoint les Épicéas"
            },
            StationSimulation.VisitState.Skiing => DomainLayout.TrailNames[v.Trail] + (v.Regular ? " · Fidèle" : ""),
            StationSimulation.VisitState.ReturningSkis => v.LoanKind == GearKind.Snowboard ? "Rend sa planche" : "Rend ses skis",
            StationSimulation.VisitState.Lesson => v.lessonStage switch
            {
                0 => "Rejoint le cours",
                3 => "Quitte le cours",
                _ => "Cours de ski"
            },
            StationSimulation.VisitState.Activity => Service(v.attraction),
            StationSimulation.VisitState.Bath => v.bath == StationSimulation.PoolStage.Leave ? "Sort des Bains" : Service(Facility.Pool),
            StationSimulation.VisitState.ToRestaurant => "Va au restaurant",
            StationSimulation.VisitState.Ordering => "Attend son repas",
            StationSimulation.VisitState.Dining => "Déjeune en terrasse",
            StationSimulation.VisitState.LeavingRestaurant => "Quitte la terrasse",
            StationSimulation.VisitState.InBus => v.SchoolBus ? "En car scolaire" : "Dans la navette",
            StationSimulation.VisitState.BusReception => v.WaitingInShelter ? "Attend son tour sous l’abri" : "Rejoint l’accueil du groupe",
            StationSimulation.VisitState.BusPlatform => "Arrive au quai des bus",
            StationSimulation.VisitState.InShelter => "À l’abri du retour",
            _ => v.ByBus ? "Rejoint l’abri des bus" : "Retrouve sa voiture"
        };
    }
}
