using System;

namespace Snowlift
{
    /// SeatTarget est une commande. Seule la capacité des véhicules présents sur
    /// le câble indique ce que la ligne transporte déjà. Les modèles des niveaux
    /// 25, 50, 75 et 400 peuvent changer sans ajouter une seule place.
    public readonly struct HudLiftCapacity
    {
        public readonly int Target, Smallest, Largest, Fleet, Equipped, Updated;
        readonly bool cabins;
        public bool ChangingSize => Equipped < Fleet;
        public bool ChangingModel => Updated < Fleet;
        public bool Installing => ChangingSize || ChangingModel;

        public HudLiftCapacity(StationSimulation sim, Facility line)
        {
            if (!Balance.IsLift(line)) throw new ArgumentOutOfRangeException(nameof(line));
            int lift = (int)line - (int)Facility.Turquoise;
            cabins = line == Facility.Violet;
            Target = sim.SeatTarget(lift);
            int min = int.MaxValue, max = 0, count = 0, equipped = 0;
            var fleet = sim.Chairs;
            for (int i = 0; i < fleet.Count; i++)
            {
                var chair = fleet[i];
                if (chair.Lift != lift) continue;
                count++;
                min = Math.Min(min, chair.Capacity);
                max = Math.Max(max, chair.Capacity);
                if (chair.Capacity == Target) equipped++;
            }
            Fleet = count;
            Smallest = count == 0 ? 0 : min;
            Largest = max;
            Equipped = equipped;
            Updated = sim.UpdatedChairs(lift);
        }

        string Vehicle => cabins ? "cabine" : "siège";
        public string OnLine => Fleet == 0 ? "—" :
            Smallest == Largest ? Smallest.ToString() : Smallest + "–" + Largest;
        public string Row => ChangingSize ? "Cible " + Target + " places" : Target + " places";
        public string Order => "Commande · " + Target + " places par " + Vehicle;
        public string InUse => Fleet + " " + Vehicle + (Fleet > 1 ? "s" : "") + " de " + Target + " places";

        public string Progress(bool primary)
        {
            // A visual variant alone adds no seats and needs no status line.
            if (!ChangingSize) return "";
            return primary ? "Pose des places en gare" : "Cible " + Target + " places";
        }
    }
}
