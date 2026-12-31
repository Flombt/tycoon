"""Installe le scénario de revue de Karting dans la copie privée uniquement."""
from pathlib import Path
import sys

root=Path('../Futurs_jeux/karting').resolve()
here=Path(__file__).parent
leaf=Path('Packages/com.flo.mobile-tycoon/Park/ParkReview.cs')
original=(Path('../MOBILE_TYCOON_FRAMEWORK')/leaf).read_text('utf8')
src=(here/'Revue.cs.txt').read_text('utf8')
needle='        IEnumerator Run()'
assert original.count(needle)==1 and original.startswith('#if UNITY_EDITOR || PARK_REVIEW')
revised=original.replace(needle,'        '+src.rstrip()+'\n\n'+needle)
revised=revised.replace('if (report.premiereMinute) game.Speed = 0;', '''bool chrono = Array.IndexOf(Environment.GetCommandLineArgs(), "-kart-chrono") >= 0;
            if (report.premiereMinute || chrono) game.Speed = 0;''')
revised=revised.replace('            FirstView();','''            FirstView();
            if (chrono) { yield return ChronoKart(); yield break; }''',1)
# La fermeture de la fiche du point d'information dure 120 ms.
# Attendre sa disparition effective avant de chercher les boutons du bandeau.
first='if (game.ExpectsInformation) yield return DirectoryFromMap();'
assert revised.count(first)==1
revised=revised.replace(first,first+"""
                float limit=Time.realtimeSinceStartup+2;
                while (Find("facilities")==null && Time.realtimeSinceStartup<limit) yield return null;
""")
if len(sys.argv)==1:
    assert not (root/'Builds/Revue/Tycoon.exe').exists(), 'Installer avant la compilation de revue'
    target=root/leaf
    assert target.read_text('utf8') in (original,revised), 'Revue modifiée localement'
    target.write_text(revised,'utf8')
else:
    sys.path.insert(0,str(Path.cwd()))
    from usine.unity import _tour_de_revue, _jouer
    assert (root/leaf).read_text('utf8')==revised
    for name,args in [('chronos',['-kart-chrono']),('exploration',['-park-exploration-only'])]:
        for _ in range(3):
            with _tour_de_revue():
                r=_jouer(root/'Builds/Revue/Tycoon.exe',root/'Fabrique'/name,150,args)
            if not r.get('masquee') or not r['defauts']:
                break
        print(name,r,flush=True)
        if r['defauts'] or not r['termine']: raise SystemExit(1)
