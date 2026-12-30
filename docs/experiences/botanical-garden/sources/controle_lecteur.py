"""Cycle du jardin et mesures dans le lecteur de revue, uniquement sur le paquet embarqué."""
from pathlib import Path


def installer(dossier):
    # Un chantier ferme les accès. Les personnes déjà assises gardent leur délai.
    motor = Path(dossier)/'Packages/com.flo.mobile-tycoon/Core/ParkSession.cs'
    old = 'active[i] < Slots(i) && !f.draining && Tick - f.boardAt'
    new = 'active[i] < Slots(i) && (!f.draining || IsCyclicRide(i)) && Tick - f.boardAt'
    text = motor.read_text('utf-8-sig')
    if text.count(old) == 1:
        motor.write_text(text.replace(old,new),'utf-8',newline='\n')
    elif text.count(new) != 1:
        raise RuntimeError('Contrôler la règle de départ des groupes en travaux.')
    path = Path(dossier)/'Packages/com.flo.mobile-tycoon/Park/ParkReview.cs'
    code = path.read_text('utf-8-sig')
    if '// Belle-Rive' in code:
        source = Path(dossier).parents[1]/'MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park/ParkReview.cs'
        code = source.read_text('utf-8-sig')
    changes = [
        ('tick < 120 * ParkSession.Hz && !sim.Visitors.Any', 'tick < 600 * ParkSession.Hz && !sim.Visitors.Any'),
        ('sim.Step();', 'sim.Step(); game.World.Crowd.Capture(sim);'),
        ('yield return FirstMinute();',
         '''// Belle-Rive : attendre la nouvelle disposition après fermeture du répertoire.
                yield return new WaitForSecondsRealtime(.45f);
                yield return FirstMinute();'''),
        ('foreach (int i in new[] { sim.Gate, ride })',
         '''float normal = game.Speed;
            game.Speed = 0;
            foreach (int i in new[] { sim.Gate, ride })'''),
        ('''yield return Shot(i == sim.Gate ? "5-guichet" : "6-cycle");
            }
            game.ToggleMaximum();''',
         '''var atService = sim.Visitors.FirstOrDefault(v => v.goal == i && v.phase == Phase.Ride &&
                    (sim.Tick - v.since) * 2 >= v.until - v.since);
                if (atService == null) Fault("Service non observé : " + f.id);
                else Checked($"{f.id} visiteur {atService.id}, début {atService.since}, image {sim.Tick}, fin {atService.until}");
                yield return Shot(i == sim.Gate ? "5-guichet" : "6-cycle");
            }
            game.Speed = normal;
            var rose = sim.Site.facilities.First(a => a.id == "roseraie");
            for (int k = 0; k < 6; k++)
            {
                game.View.Aim(new Vector3(rose.x + (k-2.5f)*.38f, 0, rose.z), 19-k*.6f, true);
                yield return new WaitForSecondsRealtime(.18f);
                yield return Shot("9-roses-" + k);
            }
            game.ToggleMaximum();''')]
    for old,new in changes:
        if code.count(old) != 1:
            raise RuntimeError('Le banc de revue a changé, contrôler les adaptations.')
        code = code.replace(old,new)
    path.write_text(code, 'utf-8', newline='\n')
