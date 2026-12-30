"""Adaptation Water Park pour le kit fdbacaa. Exécuter avec python -B."""
import argparse
import hashlib
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

SOURCE = Path(__file__).resolve().parent
ROOT = SOURCE.parents[2]
GAME = ROOT / 'Futurs_jeux/water-park'
os.environ['USINE_CACHE'] = str(ROOT.parent / ('.' + ROOT.name + '-cache'))
sys.path.insert(0, str(ROOT / 'IDLE_GAME_FACTORY'))
from usine import chaine, economie, modeles, unity
from usine.commun import ecrire, lire, Refus
from rive import corriger

BRIEF = "Crée Water Park Tycoon, un tycoon sur un parc aquatique."


def installer():
    files = [Path('concept.json')]
    for group, ext in [('modeles', '*.py'), ('Parametres3D', '*.json')]:
        files.extend(p.relative_to(SOURCE) for p in (SOURCE / group).glob(ext))
    if not GAME.exists():
        chaine.nouveau(GAME.name, BRIEF)
    for rel in files:
        dest = GAME / 'Fabrique' / rel
        if dest.exists() and dest.read_bytes() != (SOURCE / rel).read_bytes():
            raise ValueError(f'Source locale différente, conservée : {rel}')
    for rel in files:
        dest = GAME / 'Fabrique' / rel
        dest.parent.mkdir(parents=True, exist_ok=True)
        if not dest.exists():
            shutil.copyfile(SOURCE / rel, dest)


def regler(production, out):
    """Tarifs calibrés sur cette carte. Le jury et les épreuves restent ceux du kit."""
    c = lire(production.f / 'concept.json')
    c['parking'] = production.concept['parking']
    for spec in c['installations']:
        if spec['id'] == 'tour':
            spec['attrait'] = 45
        if spec['id'] == 'billetterie':
            spec['prix'] = 11
    prices = lire(SOURCE / 'tarifs.json')
    site = out / 'Site.json'
    places = corriger(modeles.places(production.d))
    data = economie.assembler(c, lire(production.f / 'carte.json'), places, prices)
    for facility in data['facilities']:
        if facility['id'] in ('vagues', 'riviere', 'tour', 'bains'):
            facility['speedLabel'] = 'Pompes'
    ecrire(site, data, compact=True)
    records = economie.banc('jouer', site, 9)
    errors = economie.juger(c, records)
    profiles = {r['profil']: round(r['fin'], 1) for r in records}
    if len(profiles) != 7:
        raise ValueError('Sept profils requis')
    active = next(r for r in records if r['profil'] == 'actif')
    report = dict(tours=1, defauts=errors, duree_h=round(active['fin']/60, 2),
                  premier_achat_s=active['premier'], achats_3min=active['achats3'],
                  zones_min=active['zones'], revenus=[active['revenu10'], active['revenuFin']],
                  attente_max_s=max(r['secheresse'] for r in records if r['profil'] != 'absent'),
                  occupation=active['usage'], note=active['note'], profils=profiles)
    ecrire(out / 'prix.json', prices)
    ecrire(out / 'equilibre.json', report)
    ecrire(out / 'parties.json', records)
    if errors:
        raise Refus('Revoir la progression', errors)
    return report


class Salines(chaine.Production):
    # Les clés du kit ne connaissent pas ce lanceur ni ses entrées propres.
    def executer(self, etape):
        if etape not in ('economie','epreuves','compilation','revue','livraison'):
            return super().executer(etape)
        stamp = self.f / ('salines-' + etape + '.txt')
        digest = hashlib.sha256()
        for filename in ('fabriquer.py','rive.py','tarifs.json','verification/transition.cs.txt'):
            digest.update((SOURCE / filename).read_bytes())
        digest.update((self.d / unity.PAQUET / 'Core/ParkSession.cs').read_bytes())
        key = digest.hexdigest()
        if self.faite(etape) and (not stamp.exists() or stamp.read_text() != key):
            self.noter(etape, 'à refaire')
        super().executer(etape)
        stamp.write_text(key, encoding='ascii')

    def _economie(self):
        return regler(self, self.f)


def revue_locale(production):
    """Ajouter neuf prises de vue dans la copie privée des tests Unity."""
    unity.preparer(production.concept, production.d)
    path = production.d / unity.PAQUET / 'Park/ParkReview.cs'
    original = (ROOT / 'MOBILE_TYCOON_FRAMEWORK' / unity.PAQUET / 'Park/ParkReview.cs').read_text(encoding='utf8')
    anchor = 'yield return Shot("7-vedette");'
    if original.count(anchor) != 1:
        raise ValueError('Version du lecteur de revue non reconnue')
    check = (SOURCE / 'verification/transition.cs.txt').read_text(encoding='utf8')
    modified = original.replace(anchor, anchor+'\n'+check)
    # Le retour depuis le point info referme la fiche avec une animation.
    corrections = [
        ('if (game.ExpectsInformation) yield return DirectoryFromMap();',
         'if (game.ExpectsInformation) { yield return DirectoryFromMap(); yield return new WaitForSecondsRealtime(.55f); }'),
        ('0, Longest(), game.Session.Site.facilities.Length - 1',
         '0, Longest(), Array.FindIndex(game.Session.Site.facilities, f => f.id == "vagues"), game.Session.Site.facilities.Length - 1'),
        ('sheets++;', 'sheets++; if (name == "fiche La Grande Marée") yield return Shot($"fiche-vagues-{w}-{large}");')
    ]
    for before, after in corrections:
        if modified.count(before) != 1:
            raise ValueError(f'Ancre de contrôle introuvable {before}')
        modified = modified.replace(before, after)
    current = path.read_text(encoding='utf8')
    if current == original:
        path.write_text(modified, encoding='utf8')
    elif current != modified:
        raise ValueError('Revue locale différente, conservée')


def moteur_local(production):
    """Conserver les deux secondes pendant la fin d'un chantier collectif."""
    unity.preparer(production.concept, production.d)
    core = production.d / unity.PAQUET / 'Core'
    path = core / 'ParkSession.cs'
    original = (ROOT / 'MOBILE_TYCOON_FRAMEWORK' / unity.PAQUET / 'Core/ParkSession.cs').read_text(encoding='utf8')
    anchor = 'active[i] < Slots(i) && !f.draining && Tick - f.boardAt'
    if original.count(anchor) != 1:
        raise ValueError('Version du moteur non reconnue')
    result = original.replace(anchor, anchor.replace('!f.draining', '(!f.draining || IsCyclicRide(i))'))
    current = path.read_text(encoding='utf8')
    if current == original:
        path.write_text(result, encoding='utf8')
    elif current != result:
        raise ValueError('Moteur local différent, conservé')
    # Le banc doit utiliser exactement la copie que va importer Unity.
    compiler = economie.compiler
    economie.compiler = lambda moteur=core: compiler(moteur)


def enregistrer_boucle(path):
    """Source privée Sound. Lecture stéréo, fondu de bord et conversion à 32 kHz."""
    import numpy as np
    from usine import audio
    if hashlib.sha256(path.read_bytes()).hexdigest() != 'c665bafe72bc3b9c3c82d80d5a11e5dfc7656e7e989adfac356f571dcf27fa9f':
        raise ValueError('Version du morceau différente')
    pcm = subprocess.check_output(['ffmpeg','-v','error','-i',str(path),'-af',
        'afade=t=in:d=0.01,afade=t=out:st=39.95:d=0.05','-ac','2','-ar',str(audio.HZ),
        '-f','f32le','pipe:1'])
    track = np.frombuffer(pcm, dtype='<f4').reshape(-1, 2)
    if len(track) != 40 * audio.HZ:
        raise ValueError('Durée de boucle différente')
    audio.musique = lambda config, rng: track


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('action', choices=['installer','tester','produire'])
    parser.add_argument('--jusque', choices=chaine.ETAPES, default='livraison')
    parser.add_argument('--musique', type=Path)
    opt = parser.parse_args()
    installer()
    if opt.action == 'installer':
        return
    p = Salines(GAME)
    moteur_local(p)
    if opt.action == 'tester':
        with tempfile.TemporaryDirectory(dir=GAME) as tmp:
            print(regler(p, Path(tmp)))
            print(economie.eprouver(Path(tmp)))
        return
    if opt.musique:
        enregistrer_boucle(opt.musique.resolve())
    # Garder les .meta dans le paquet du jeu, même lors du premier import.
    unity.rendre_identifiants = lambda dossier: 0
    os.chdir(ROOT / 'IDLE_GAME_FACTORY')
    if opt.jusque in ('compilation','revue','livraison'):
        revue_locale(p)
    p.produire(opt.jusque)
    print(chaine.resume(p))


if __name__ == '__main__':
    main()
