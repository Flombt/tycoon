using System;

namespace MobileTycoon.Park
{
    // Mesures propres au banc. Les anciennes copies du moteur fournissent déjà les trajets.
    public sealed partial class ParkSession
    {
        // The closest any car drives past a parked one, over every pair of places of every level.
        internal float MesurerMargeParking(out string who)
        {
            float best = 9;
            who = "";
            for (int k = 0; k < stalls.Length; k++)
                foreach (var s in stalls[k].Values)
                {
                    float ins = s.arrive.Seconds, outs = s.back.Seconds + Kerbs + s.leave.Seconds;
                    foreach (bool entering in new[] { true, false })
                        for (float t = 0; t < (entering ? ins : outs); t += Beat * StepSeconds)
                        {
                            var pose = entering ? Drive(s.arrive, t, 1) : Leaving(s, t);
                            foreach (var other in stalls[k].Values)
                            {
                                if (other == s) continue;
                                P3 far = other.arrive.Line.At(float.MaxValue) - pose.At;
                                if (far.x * far.x + far.z * far.z > 14 || MathF.Abs(far.y) > 1.4f) continue;
                                float gap = Apart(pose, Drive(other.arrive, float.MaxValue, 1), CarLength, CarWidth);
                                if (gap < best) { best = gap; who = $"parking N{k + 1}, place {s.id} {(entering ? "à l'entrée" : "à la sortie")} devant la place {other.id}, x {pose.At.x:0.0}, z {pose.At.z:0.0}"; }
                            }
                        }
                }
            return best;
        }

        // The longest step anybody takes in one tick on foot in the car park, over every place of every level.
        internal float MesurerPasParking(out string who)
        {
            float best = 0;
            who = "";
            for (int k = 0; k < stalls.Length; k++)
                foreach (var s in stalls[k].Values)
                    foreach (var trail in new[] { s.walk, s.home })
                    {
                        P3 last = trail.At(0, trail.Side(0));
                        for (float d = step; d < trail.Line.Length + step; d += step)
                        {
                            P3 at = trail.At(d, trail.Side(d));
                            float m = (at - last).Length;
                            if (m > best) { best = m; who = $"parking N{k + 1}, place {s.id}, {(trail == s.walk ? "aller" : "retour")} à {d:0.0} m sur {trail.Line.Length:0.0}, x {at.x:0.0}, z {at.z:0.0}"; }
                            last = at;
                        }
                    }
            return best;
        }
    }
}
