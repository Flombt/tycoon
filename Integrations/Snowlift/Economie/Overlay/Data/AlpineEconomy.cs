using System;
using Tycoon.Economy;
using static Tycoon.Economy.ProgressionCurve;
using static Snowlift.UpgradeAxis;

namespace Snowlift
{
    // One row per site. Quote in cents, never round-trip through the formatted price.
    public static class AlpineEconomy
    {
        public const int Limit = 1000, SpeedLimit = 41, MarkerLimit = 9;
        static readonly int[] Milestones = { 1, 25, 50, 100, 150, 300, 500, 800, Limit };
        static readonly int[] Gains = { 1, 1, 2, 2, 3, 4, 6, 8, 10 };
        static readonly int[] SeatGates = { 0, 50, 150, 300, 500, 800, Limit };
        static readonly int[] CabinGates = { 0, 100, 500 };
        static readonly int[] SeatCost = { 0, 1650, 4750, 13500, 38000, 112000, 285000 };
        static readonly int[] MarkerCost = { 0, 260, 530, 980, 2100, 4200, 8500, 17000, 36000 };
        // rise in cents, first upgrade in coins, initial speed price, marginal pace
        readonly struct Site
        {
            public readonly int Rise, Cost, SpeedCost;
            public readonly double Pace;
            public Site(int rise,int cost,int speed=0,double pace=1)
            { Rise=rise; Cost=cost; SpeedCost=speed; Pace=pace; }
        }
        static readonly Site[] Sites = {
            new(3,14,380,.91), new(13,28,490,1.05), new(9,24,415,1.03),
            new(5,19,350), new(16,78,1850,1.1), new(24,118,3150,1.15),
            new(13,57), new(23,105), new(36,175), default, new(7,21),
            new(19,53), new(14,46), new(31,130), new(41,210), new(12,39),
            new(6,23), new(8,31), new(17,89), new(50,280,0,1.12)
        };
        static readonly ProgressionCurve Curve=new(Milestones,Gains,.024,.0036,25,2);
        public static int Tier(int level)=>Curve.Tier(level);
        public static int Next(int level)=>Curve.Next(level);
        public static int Required(Facility f,UpgradeAxis axis,int current)
        {
            if(axis!=Primary || !Balance.IsLift(f))return 0;
            var gates=f==Facility.Violet?CabinGates:SeatGates;
            return (uint)current<gates.Length?gates[current]:0;
        }
        public static int Add(Facility f,int level) =>
            level<=1 ? 0 : Curve.AddedCents(level,Sites[(int)f].Rise);

        // A shared curve is independent of the current bank and temporary bonuses.
        static readonly int[,] Levels=BuildLevels();
        static int[,] BuildLevels()
        {
            var prices=new int[Sites.Length,Limit];
            for(int i=0;i<Sites.Length;i++)
            for(int n=1;n<Limit;n++)
            {
                var site=Sites[i];
                prices[i,n]=Curve.PriceCents(n,site.Cost,site.Pace);
            }
            return prices;
        }
        public static int ContinuousPrice(Facility f,UpgradeAxis axis,int current)
        {
            if((uint)f>=Sites.Length || current<1 || current>=Balance.MaxLevel(f,axis))return 0;
            if(axis==Fare)return Levels[(int)f,current];
            if(axis==Primary && Balance.IsLift(f))
                return f==Facility.Violet ? (current==1?16800:96200)*100 :
                    Cents(SeatCost[current]*(f==Facility.Orange?2.45:1));
            if(axis==Speed && Sites[(int)f].SpeedCost>0)
                return Cents(Sites[(int)f].SpeedCost*Math.Pow(1.134,current-1));
            if(axis==Bumps || axis==Slalom)
                return Cents(MarkerCost[current]*(axis==Slalom?1.27:1)*Sites[(int)f].Cost/21d);
            return 0;
        }
        // Time reductions saturate smoothly. Never accelerate boarding animations.
        public static float LiftSpeed(int lift,int n)
        {
            int x=Math.Max(0,Math.Min(SpeedLimit,n)-1);
            double maximum=lift==0?.58:lift==1?.46:.39;
            return (float)(1+maximum*x/(34+x));
        }
        public static int ServiceScale(int level)
        {
            int x=Math.Max(0,Math.Min(SpeedLimit,level)-1);
            return 10000-6000*x/(32+x);
        }
    }
}
