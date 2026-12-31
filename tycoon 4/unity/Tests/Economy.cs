// Portage de tests/economy.js : un joueur simulé mesure le rythme d'une première génération.
using System;
using System.Collections.Generic;
using System.Linq;
using Thock;

static class Economy
{
    public static void Run(double kps, uint seed)
    {
        var random = new Mulberry(seed);
        var s = new Session(Session.Fresh(3)); var log = new List<string>();
        double longest = 0, last = 0, key = 0, over = 0; const int MAX = 3 * 3600;
        for (int t = 0; t < MAX * Site.HZ && over == 0; t++)
        {
            s.Step();
            double sec = (double)t / Site.HZ; bool playing = kps > 0 && sec % 60 < 35;                  // frappe 35 s par minute
            if (playing && (key += kps / Site.HZ) >= 1) { key -= 1; s.Press(random.Next() < .8 ? s.Word[s.state.typed] : '\0'); }
            if (s.state.charge >= 100 && playing) s.StartFrenzy();
            if (s.droneLeft > 0 && s.droneLeft < 20) s.OpenDrone();
            for (int k = 0; k < Site.GOALS.Length; k++) s.Claim(k);
            if (s.state.gems >= 10) s.OpenCrate();
            if (t % 15 == 0)
            {                                                    // meilleur temps de retour
                Quote best = null; double score = double.PositiveInfinity;
                void Consider(Quote q, double gain) { if (q.cost < 0 || q.reason != null && (q.reason.Contains("requise") || q.reason.Contains("maximum"))) return; double w = Math.Max(0, q.cost - s.state.coins) / s.Rate + q.cost / gain; if (w < score) { score = w; best = q; } }
                double m = s.Multiplier * s.state.halls / s.Period;
                for (int i = 0; i < 8; i++)
                {
                    int l = s.state.stations[i], next = Site.MILESTONES.FirstOrDefault(x => x > l); var q = s.Quote("station", i);
                    if (l > 0 && next > 0 && next - l <= 6) { double c = 0; for (int k = l; k < next; k++) c += s.LevelCost(i, k); Consider(q, (s.StationValue(i, next) - s.StationValue(i, l)) * m * q.cost / c); }
                    Consider(q, Math.Max(1e-9, (s.StationValue(i, l + 1) - (l > 0 ? s.StationValue(i, l) : 0)) * m));
                }
                Consider(s.Quote("cadence"), s.Rate * (1 / Site.CADENCE.ratio - 1)); if (s.state.model + 1 < Site.MODELS.Length) Consider(s.Quote("model"), s.Rate * (Site.MODELS[s.state.model + 1].mult / Site.MODELS[s.state.model].mult - 1)); Consider(s.Quote("halls"), s.Rate / s.state.halls);
                if (best != null && best.available)
                {
                    s.Buy(best); longest = Math.Max(longest, sec - last); last = sec;
                    string note = best.kind == "station" ? best.level > 0 ? null : Site.STATIONS[best.index].name : best.kind == "model" ? Site.MODELS[s.state.model].name : best.kind == "halls" ? "Hall " + s.state.halls : null;
                    if (note != null) log.Add(Num.Fixed(sec / 60, 1) + " min  " + note + "   (" + Num.Coins(s.Rate) + "/s)");
                }
            }
            if (s.PlatesReady > 0) { over = sec; log.Add(Num.Fixed(sec / 60, 1) + " min  Génération prête, " + s.PlatesReady + " plaques"); }
            s.Drain();
        }
        Console.WriteLine(kps + " touches/s"); Console.WriteLine(string.Join("\n", log));
        Console.WriteLine("attente la plus longue : " + Num.Fixed(longest, 0) + " s ; niveaux " + string.Join(",", s.state.stations) + " ; cadence " + s.state.cadence + " ; kits " + s.state.kits.Count);
        Console.WriteLine("état " + Json.Number(s.state.coins) + " " + Json.Number(s.state.total) + " " + Json.Number(s.state.gems) + " " + s.rng.State);
    }
}
