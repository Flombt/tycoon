            // Extension du trajet de revue uniquement. La progression se fait sur les pas réels.
            game.Speed = 0;
            foreach (string key in new[] { "luna", "aster" })
            {
                int index = Array.FindIndex(sim.Site.facilities, f => f.id == key);
                var attraction = sim.Site.facilities[index];
                game.View.Aim(new Vector3(attraction.x, 0, attraction.z), 23, true);
                bool reached = false;
                for (int step=0; step < 420 * ParkSession.Hz; step++)
                {
                    sim.Step();
                    if (step % 240 == 0) yield return null;
                    if (!sim.Visitors.Any(v => v.goal == index && v.phase == Phase.Ride &&
                           (sim.Tick-v.since)*2 >= v.until-v.since && (sim.Tick-v.since)*2 <= v.until-v.since+1)) continue;
                    reached = true;
                    break;
                }
                if (!reached) Fault(key + " absent à mi-cycle");
                game.World.Crowd.Capture(sim);
                yield return null;
                yield return null;
                yield return Shot("7-" + key);
                if (key == "aster")
                {
                    var tablier = GameObject.Find("Mobile lanceur").transform;
                    float altitude = tablier.localPosition.y;
                    sim.State.reducedMotion = true;
                    yield return null;
                    yield return null;
                    float rise = altitude - tablier.localPosition.y;
                    Value("levée du lanceur en mètres", rise);
                    if (rise < 1.80f || rise > 1.85f) Fault("Levée non conforme");
                    yield return Shot("7-aster-reduit");
                    sim.State.reducedMotion = false;
                }
            }
            game.Speed = 1;
