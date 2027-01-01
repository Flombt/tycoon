namespace Snowlift
{
    public sealed partial class StationSimulation
    {
        int ActivitySale(Facility f,int basis) =>
            SeasonCents(checked(basis+AlpineEconomy.Add(f,Level(f,UpgradeAxis.Fare))));

        public double LiftSeconds(Facility f,int speedLevel) =>
            Balance.IsLift(f) ? PreviewRideSeconds((int)f-(int)Facility.Turquoise,speedLevel) : 0;

        // Rolling receipts. Never annualise an incomplete minute or a vacant seat.
        public long MinuteCents(Facility f,int unit=0)
        {
            long sum=0;
            for(int i=s.receipts.Count-1;i>=0;i--)
            {
                var r=s.receipts[i];
                if(r.tick<=Tick-60*Balance.Hz) break;
                if(r.serviceKey==(int)f+1 && !r.busFare && (f!=Facility.Tickets || r.unit==unit))
                    sum=checked(sum+r.amountCents);
            }
            return sum;
        }
    }
}
