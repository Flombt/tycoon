"""Diagnostic sur copies, sans admission. Depuis IDLE_GAME_FACTORY."""
import sys, subprocess, shutil, tempfile, json
from pathlib import Path
from collections import Counter
sys.path.insert(0,str(Path.cwd()))
from usine.commun import ecrire, lire
from usine.modeles import blender
from usine.qa3d.dossier import parametrer

jeu=Path(__file__).resolve().parents[1]
f=jeu/'Fabrique'
for nom in sys.argv[1:]:
    cfg=parametrer(jeu,nom)
    target=f/'Prevol'/nom/cfg['stamp']
    target.mkdir(parents=True,exist_ok=True)
    copie=target/'copie.blend'
    if not (target/'mesures.json').exists():
        shutil.copyfile(f/'Blender'/(nom+'.blend'),copie)
        ecrire(target/'entree.json',cfg)
        with (target/'mesure.log').open('wb') as log:
            subprocess.run([str(blender()),'-b','--factory-startup','--disable-autoexec',str(copie),'--python-exit-code','1','-P','usine/qa3d/analyser.py','--',str(target),'--mesures'],stdout=log,stderr=subprocess.STDOUT,check=True)
    print(nom,Counter(i['code'] for i in lire(target/'mesures.json')['issues']),flush=True)
