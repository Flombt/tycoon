"""Adaptateur local de la fabrique pour Belle-Rive."""
from pathlib import Path
import os
import subprocess
import sys

repo = next(p for p in Path(__file__).resolve().parents if (p/'IDLE_GAME_FACTORY/usine').is_dir())
game = repo/'Futurs_jeux/botanical-garden'
sys.path.insert(0, str(repo/'IDLE_GAME_FACTORY'))
os.environ.setdefault('USINE_CACHE', str(Path(os.environ['LOCALAPPDATA'])/'IdleGameFactory/BotanicalGarden'))
from usine import audio, chaine, unity, economie
from usine.commun import empreinte, Refus
import numpy as np


def boucle(track):
    data = subprocess.check_output(['ffmpeg','-v','error','-i',str(track),'-ac','2',
                                    '-ar',str(audio.HZ),'-f','f32le','-'])
    y = np.frombuffer(data, dtype='<f4').copy().reshape(-1,2)
    if len(y) < audio.HZ:
        raise ValueError('Boucle trop courte')
    ramp = np.linspace(0,1,int(.008*audio.HZ))[:,None]
    y[:len(ramp)] *= ramp
    y[-len(ramp):] *= ramp[::-1]
    return y


def ajuster(site):
    gate = next(i for i in site['facilities'] if i['id']=='accueil')
    for level in gate['levels']:
        for seat in level['places']:
            seat['access'][-1] = seat['ride'][2] = seat['leave'][2] = -1.94
            seat['leave'][5] = -1.94
            seat['leave'][3] = seat['leave'][6] = round(seat['ride'][0] + .774, 3)
    level = next(i for i in site['facilities'] if i['id']=='clairiere')['levels'][1]
    if level['stage']=='Bancs jumeaux':
        level['stage']='Parasols jumeaux'
    return site


def produire(etape):
    # Le paquet est embarqué dans le jeu. Aucun .meta ne remonte vers le socle.
    unity.rendre_identifiants = lambda dossier: 0
    import controle_lecteur
    # Les rotations source sont arrondies à quatre décimales dans la fiche.
    vue = unity.vue
    def normaliser(concept, carte, dossier):
        from math import hypot
        from usine.commun import lire, ecrire
        vue(concept, carte, dossier)
        path = dossier/'Assets/Jeu/Donnees/Vue.json'
        data = lire(path)
        for pose in data['poses']:
            values = pose['rotations']
            for start in range(0, len(values), 4):
                q = values[start:start+4]
                norm = hypot(*q)
                if len(q)!=4 or not .999 < norm < 1.001:
                    raise ValueError('Pose à contrôler : '+pose['nom'])
                values[start:start+4] = [v/norm for v in q]
        ecrire(path, data, compact=True)
    unity.vue = normaliser
    # Toutes les simulations et le lecteur utilisent le même moteur et les mêmes parcours.
    p = chaine.Production(game)
    if etape in ('economie','epreuves','compilation','revue','livraison'):
        unity.preparer(p.concept, game)
        controle_lecteur.installer(game)
        compiler = economie.compiler
        economie.compiler = lambda: compiler(game/unity.PAQUET/'Core')
        assembler = economie.assembler
        economie.assembler = lambda *a, **k: ajuster(assembler(*a, **k))
    wav = game/'Belle-Rive.wav'
    if wav.exists():
        key = empreinte(wav, Path(__file__))
        audio.musique = lambda q,g: boucle(wav)
        # Identifie la prise dans le cache du compositeur.
        compose = audio.composer
        def sound(c, folder):
            return compose(dict(c, sons=dict(c['sons'], prise=key)), folder)
        audio.composer = sound
    source = game/'Source/Floraison.cs'
    target = game/'Assets/Jeu/Floraison.cs'
    stamp = game/'Fabrique/fabrication-locale.txt'
    signature = empreinte(source, game/"controle_lecteur.py", Path(__file__), *([wav] if wav.exists() else []))
    if etape in ('economie','epreuves','compilation','revue','livraison'):
        if not target.exists() or target.read_bytes() != source.read_bytes():
            target.parent.mkdir(exist_ok=True, parents=True)
            target.write_bytes(source.read_bytes())
        if not stamp.exists() or stamp.read_text() != signature:
            for stage in ('sons','economie','epreuves','compilation','revue','livraison'):
                if stage in p.etat['etapes']:
                    p.noter(stage, 'à refaire')
    p.produire(etape)
    if etape in ('economie','epreuves','compilation','revue','livraison'):
        stamp.write_text(signature)


if __name__ == '__main__':
    try:
        produire(sys.argv[1] if len(sys.argv)>1 else 'livraison')
    except Refus as err:
        sys.exit(str(err))
