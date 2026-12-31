using System;

namespace MobileTycoon.Park
{
    public sealed partial class ParkSession
    {
        // Simulate real trips before resetting the till. The player, the first-minute
        // comparisons and the seven economy profiles must open on the same step.
        internal static ParkSession OpenForVisitors(ParkSpec s)
        {
            float cadence = s.arrival.carSeconds;
            int warm = s.warmSeconds;
            try
            {
                int stalls=s.parking.levels[0].stalls;
                // Longer paths and compulsory changing rooms delay the first ride.
                // Keep one group on the approach while earlier visitors reach it.
                var ride=Array.Find(s.facilities,f=>f.role=="activity" && f.openLevel>0);
                bool far=ride!=null && ride.z>28 && Array.Exists(s.facilities,f=>f.openLevel>0 && f.role=="change");
                float spacing=far ? 115 : stalls>=5 || s.theme?.Contains("ferme") == true ? 58 : 78;
                // Small car parks can fill up before the first ride starts, and then
                // no car moves. Keep the first spacing that shows both at once.
                foreach (float gap in new[]{spacing,90,108,115,125,140})
                {
                    s.arrival.carSeconds=Math.Max(cadence,gap);
                    s.warmSeconds=warm;
                    if (Prime(s)) break;
                }
                var result=new ParkSession(s);
                // The next group follows the normal play cadence after opening.
                result.State.nextCarAt=Math.Min(result.State.nextCarAt, result.Tick+(long)(cadence*Hz));
                return result;
            }
            finally
            {
                s.arrival.carSeconds=cadence;
                s.warmSeconds=warm;
            }
        }

        // True when a ride and a moving car share the opening view.
        static bool Prime(ParkSpec s)
        {
            int original = s.warmSeconds;
            if (original > 180) return false;
            int start=Math.Min(original,25);
            ParkSession sample;
            try { s.warmSeconds=start; sample=new ParkSession(s); }
            finally { s.warmSeconds=original; }
            // Estimate the opening window once, never during a frame.
            const int wait=60;
            int horizon=original-start+108;
            int gate=Array.FindIndex(s.facilities,f=>f.role=="entrance");
            if (gate<0) return false;
            var scores=new int[horizon+1];
            var ready=new bool[horizon+1];
            var tickets=new int[horizon+wait+1];
            for (int step=0; step<tickets.Length; step++)
            {
                if (step!=0)
                    for (int i=0;i<Hz;i++) sample.Step();
                tickets[step]=sample.State.facilities[gate].served;
                if (step>horizon) continue;
                int active=0, queue=0, movement=0, service=0;
                foreach (var visitor in sample.Visitors)
                {
                    if (visitor.phase==Phase.Queue) queue++;
                    if (visitor.phase!=Phase.Ride || visitor.goal<0 || visitor.goal>=s.facilities.Length) continue;
                    if (s.facilities[visitor.goal].role=="activity") active++;
                    else if (s.facilities[visitor.goal].role!="entrance") service++;
                }
                foreach (var car in sample.State.cars)
                    if (car.phase!=CarPhase.Parked && Math.Abs(sample.Where(car,sample.Tick*ParkSession.StepSeconds).At.x)<14) movement++;
                int score=(active>0 ? 245 : 0) + Math.Min(3,active)*9 + Math.Min(2,queue)*4
                    + Math.Min(14,sample.Visitors.Count) + (service>0?24:0) + (movement>0?160:0) + Math.Min(5,sample.State.cars.Count)*10;
                ready[step]=active>0 && movement>0;
                scores[step]=score;
            }
            int best=-1; bool alive=false;
            for(int step=0;step<=horizon;step++)
            {
                int next=tickets[step+wait]-tickets[step];
                if (next<1) continue;
                int score=scores[step]+Math.Min(4,next)*6 + (step+2<=horizon?scores[step+2]/2:0);
                bool both=step+2<=horizon && ready[step] && ready[step+1] && ready[step+2];
                if (both) score+=900;
                if (score>best) { best=score; alive=both; s.warmSeconds=start+step; }
            }
            return alive;
        }
    }
}
