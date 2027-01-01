using System;
using static Snowlift.Facility;
using static Snowlift.StationSimulation;

namespace Snowlift
{
    // L'objectif reste la piste. La ligne verte peut proposer un détour
    // finançable pour débloquer une file, sans jamais engager de dépense.
    internal readonly struct HudInvestment
    {
        internal readonly Offer Next, Alternative;
        internal readonly bool FirstChoice;
        internal bool Visible => Next.PriceCents > 0;
        internal bool Compare => Alternative.PriceCents > 0;

        public HudInvestment(StationSimulation game)
        {
            Next = Alternative = default;
            FirstChoice = false;
            if (game.Unlimited || !game.FirstSale) return;
            if (!game.Upgraded && game.Season == 1)
            {
                FirstChoice = true;
                Next = game.Offer(Parking);
                Alternative = game.Offer(Tickets);
            }
            else if (game.Level(Blue) == 0) Next = game.Offer(Blue);
            else if (game.ActiveLevel(Blue) > 0 && game.Level(SpruceTow) == 0) Next = game.Offer(SpruceTow);
            else if (game.Season == 2)
            {
                if (game.Level(Red) == 0)
                {
                    Next = game.Offer(Red);
                    if (game.Level(Black) == 0) Alternative = game.Offer(Black);
                }
                else if (game.Level(Black) == 0) Next = game.Offer(Black);
            }
        }

        public static string Name(Facility f) => f switch
        {
            Parking => "Parking", Tickets => "Guichet 2", Red => "Rouge",
            Black => "Noire", SpruceTow => "Téléski des Épicéas", Pisteurs => "Poste des pisteurs", _ => "Bleue"
        };

        // Les besoins à l’entrée dépendent du débit en aval. Ne pas agrandir
        // en priorité l'amont d'un service où les personnes sont déjà bloquées.
        public bool Suggest(StationSimulation game,out Offer service,out string reason)
        {
            reason = null;
            service = default;
            if (!Visible || game.Pending || !FirstChoice && (Next.CanBuy || Alternative.CanBuy)) return false;
            long gap = Compare ? Math.Min(Next.MissingCents,Alternative.MissingCents) : Next.MissingCents;
            bool Useful(Offer offer) => offer.CanBuy && (!game.Upgraded || gap >= offer.PriceCents);

            if (game.StockBlocked)
            {
                var stock = game.Offer(Rental,UpgradeAxis.Stock);
                if (!Useful(stock)) return false;
                service = stock;
                reason = "Stock épuisé";
                return true;
            }

            var line = new HudWaitingLine(game);
            bool longWait = line.Count >= 2 && line.Ticks >= 12*Balance.Hz;
            bool crowded = line.Count >= 4;
            if (line.Service == Rental && (longWait || crowded))
            {
                var rental = game.Offer(Rental);
                if (!Useful(rental)) return false;
                service = rental;
                reason = line.Count + " en file au chalet";
                return true;
            }
            if (line.Service == Tickets && (longWait || crowded))
            {
                var counter = game.Offer(Tickets);
                if (Useful(counter))
                {
                    service = counter;
                    reason = line.Count + " au guichet " + HudServiceInfo.GateNumber(line.Unit);
                    return true;
                }
                if (crowded && !FirstChoice) return false;
            }

            if (line.Service >= Turquoise && line.Service <= Violet &&
                (line.Ticks >= 20*Balance.Hz && crowded || line.Count >= 6))
            {
                var f = line.Service.Value;
                if (f == Turquoise && game.BusStopReady && game.Level(f) < 100)
                {
                    Offer seats = game.Offer(f);
                    int total = Balance.RangeCostCents(f,UpgradeAxis.Primary,seats.Level,100);
                    if (Useful(seats) && game.CoinsCents >= total && gap >= total)
                    {
                        service = seats;
                        reason = "Bus actifs";
                        return true;
                    }
                }
                var cable = game.Offer(f,UpgradeAxis.Speed);
                if (!Useful(cable)) return false;
                service = cable;
                reason = line.Count + " en file au départ";
                return true;
            }
            var parking = game.Offer(Parking);
            if (Useful(parking) && game.FreeSpaces == 0 &&
                (game.BarrierCar(0)?.State == DriveState.Waiting || game.BarrierCar(1)?.State == DriveState.Waiting || game.BarrierCar(2)?.State == DriveState.Waiting))
            {
                service = parking;
                reason = "Parking plein";
                return true;
            }
            if (FirstChoice && parking.CanBuy && !Alternative.CanBuy)
            {
                service = parking;
                reason = "Premier achat";
                return true;
            }
            return false;
        }

        internal static string OfferText(StationSimulation game,Offer o) =>
            o.Facility == Turquoise && o.Axis == UpgradeAxis.Primary && o.Level < 100 ?
                "3 places pour " + HudText.Cents(Balance.RangeCostCents(o.Facility,o.Axis,o.Level,100)) :
                Benefit(game,o) + " pour " + HudText.Cents(o.PriceCents);

        static string Benefit(StationSimulation game,Offer o) => o.Facility switch
        {
            Parking => "+" + (game.ParkingCapacity(o.Target)-game.Capacity) + " places",
            Tickets => "+1 guichet",
            Rental when o.Axis==UpgradeAxis.Stock => "Stock",
            Rental => o.Target==3 ? "Service rapide" : "+1 poste",
            _ => "Câble"
        };
    }
}
