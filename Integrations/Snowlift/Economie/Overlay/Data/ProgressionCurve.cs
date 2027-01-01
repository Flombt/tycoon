using System;

namespace Tycoon.Economy
{
    // Independent of Unity, a game's service enum and any save schema.
    public sealed class ProgressionCurve
    {
        readonly int[] milestones, points;
        readonly double linear, exponent;
        public int Limit => points.Length - 1;

        public ProgressionCurve(int[] stages, int[] gains, double linearGrowth, double growth,
                                int bonusDivisor, int minimumBonus)
        {
            if (stages == null || gains == null || stages.Length < 2 || stages.Length != gains.Length ||
                stages[0] != 1 || !(linearGrowth >= 0) || !(growth >= 0) || bonusDivisor <= 0 || minimumBonus < 0)
                throw new ArgumentException("Invalid progression parameters");
            for (int i=0; i<stages.Length; i++)
                if (gains[i]<1 || (i>0 && stages[i]<=stages[i-1]))
                    throw new ArgumentException("Stages must be strictly increasing and gains positive");
            linear=linearGrowth;
            exponent=growth;
            milestones=(int[])stages.Clone();
            points=new int[checked(stages[stages.Length-1]+1)];
            for (int n=2; n<=Limit; n++)
            {
                int tier=Tier(n);
                int extra=milestones[tier]==n ? Math.Max(minimumBonus,points[n-1]/bonusDivisor) : 0;
                points[n]=checked(points[n-1]+gains[tier]+extra);
            }
        }

        public int Tier(int level)
        {
            int n=0;
            while (n+1<milestones.Length && level>=milestones[n+1]) n++;
            return n;
        }
        public int Next(int level)=>milestones[Math.Min(Tier(level)+1,milestones.Length-1)];
        public int AddedCents(int level,int centsPerPoint)=>checked(points[level]*centsPerPoint);
        public static int Cents(double coins)
        {
            if (!(coins>=0)) throw new ArgumentOutOfRangeException(nameof(coins));
            return checked((int)Math.Round(100*coins,MidpointRounding.AwayFromZero));
        }
        public int PriceCents(int level,int startingCoins,double pace)
        {
            if (level<1 || level>=Limit) return 0;
            double x=level-1;
            return Cents(startingCoins*(1+linear*x)*Math.Exp(exponent*x*pace));
        }
    }
}
