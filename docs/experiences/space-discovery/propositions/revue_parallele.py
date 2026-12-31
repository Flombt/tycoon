"""Exécute le même audit Blender sur deux copies indépendantes à la fois.
Lancer depuis IDLE_GAME_FACTORY. N'écrit aucun avis humain."""
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import sys, time
sys.path.insert(0,str(Path.cwd()))
from usine.chaine import Verrou
from usine.commun import lire
from usine.qa3d.__main__ import analyser
from usine.qa3d.dossier import chemin, examiner, parametrer

def revue(nom):
    debut=time.monotonic()
    cfg=parametrer(jeu,nom)
    dest=chemin(jeu,cfg)
    if not dest.exists():
        analyser(jeu,cfg,dest)
    bilan,_,_=examiner(dest,cfg)
    assert lire(dest/'chef.json')==bilan
    print(nom,round(time.monotonic()-debut,1),bilan['counts'],flush=True)

if __name__=='__main__':
    jeu=Path(__file__).resolve().parents[1]
    with Verrou(jeu/'Fabrique'):
        noms=[x['id'] for x in lire(jeu/'Fabrique/concept.json')['installations']]
        with ThreadPoolExecutor(2) as pool:
            list(pool.map(revue,noms))
