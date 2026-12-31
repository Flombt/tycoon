"""Adaptateur de production du jeu. Depuis IDLE_GAME_FACTORY, passer l'étape cible."""
import hashlib
from pathlib import Path
import subprocess
import sys
import numpy as np

sys.path.insert(0,str(Path.cwd()))
from usine import chaine, audio, economie, unity
from usine.commun import lire, ecrire, empreinte

root = Path('../Futurs_jeux/karting').resolve()
fab = root / 'Fabrique'
src = Path(__file__).resolve().parent
p = chaine.Production(root)
assert p.concept['id']=='karting' and root.parent == chaine.JEUX
core = root / unity.PAQUET / 'Core'
patch = (src/'Espacement.cs.txt').read_text('utf8').rstrip()
leaf = 'ParkSession.Visitors.cs'
line = 'v.until = Tick + Ticks(Seconds(v.goal, v.level, state.facilities[v.goal].speed));'


def installer():
    unity.preparer(p.concept,root)
    original = (chaine.SOCLE / unity.PAQUET / 'Core' / leaf).read_text('utf8')
    assert original.count(line)==1
    target = core/leaf
    wanted = original.replace(line,line+'\n'+patch)
    if target.read_text('utf8') == original:
        target.write_text(wanted,'utf8')
    if target.read_text('utf8') != wanted:
        raise ValueError('Conflit de versions dans la copie locale')
    # Le banc suit le même code que le joueur. La fonction du kit lie sinon le chemin dès son import.
    compiler = economie.compiler
    economie.compiler = lambda: compiler(core)
    unity.ICONES.update(pins='Wheel',esses='Wheel',viaduc='Wheel')
    # Toutes les métadonnées de cette production restent dans le jeu.
    unity.rendre_identifiants = lambda dossier: 0


def musique(q,g):
    wav = next(fab.glob('music-*.wav'))
    data = subprocess.check_output(['ffmpeg','-v','error','-i',str(wav),'-ac','2','-ar',str(audio.HZ),
                                    '-f','f32le','pipe:1'])
    y=np.frombuffer(data,dtype='<f4').reshape(-1,2).copy()
    a=np.linspace(0,1,int(audio.HZ*.009))[:,None]
    y[:len(a)]*=a
    y[-len(a):]*=a[::-1]
    return y


if __name__ == '__main__':
    installer()
    target = sys.argv[1]
    wav = next(fab.glob('music-*.wav'),None)
    if wav:
        audio.musique=musique
    # La version standard du kit fournit son ambiance si la piste locale est absente.
    state=fab/'adaptation.json'
    key=dict(piste=empreinte(wav) if wav else 'kit',moteur=empreinte(core),
             adaptation=empreinte(Path(__file__),src/'Espacement.cs.txt'))
    if state.exists() and lire(state)!=key:
        raise RuntimeError('Entrées modifiées. Refaire une production isolée avec les sources à jour.')
    ecrire(state,key)
    if target!='installer':
        p.produire(target)
