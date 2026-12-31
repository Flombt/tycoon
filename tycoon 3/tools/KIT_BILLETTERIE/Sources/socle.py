"""Kit billetterie : ce qui est repris du kit restauration (trame, palettes, primitives, pièces, export).
Repère Blender : mètres, façade vers -Y, X à droite, Z en haut, sol à Z = 0. Cap : degrés boussole, 0 = +Y, 90 = +X."""
import importlib.util, os, sys
sys.dont_write_bytecode = True
ICI = os.path.dirname(os.path.abspath(__file__))
RACINE = os.path.dirname(ICI)
KR = os.environ.get('KR_KIT') or os.path.join(os.path.dirname(RACINE), 'KIT_RESTAURATION')
KR_SOURCES = os.path.join(KR, 'Sources')
assert os.path.isfile(os.path.join(KR_SOURCES, 'noyau.py')), 'KIT_RESTAURATION doit se trouver à côté de KIT_BILLETTERIE : ' + KR
if KR_SOURCES not in sys.path:
    sys.path.append(KR_SOURCES)      # après le dossier du kit, qui garde la priorité
import noyau
import pieces as pieces_kr
from noyau import PIECES

# pièces du kit restauration employées telles quelles, sous leur nom d'origine
REPRISES = ('Poteau', 'Poutre_4', 'Rehausse_Poteau', 'Rehausse_4', 'Chemin_2x2', 'Dalle_4x4', 'Jardiniere_1', 'Caisse')

def kr(nom):
    """Charge un script du kit restauration sous un autre nom, car les deux kits ont un batir.py et un controles.py."""
    cle = 'kr_' + nom
    if cle not in sys.modules:
        s = importlib.util.spec_from_file_location(cle, os.path.join(KR_SOURCES, nom + '.py'))
        m = importlib.util.module_from_spec(s); sys.modules[cle] = m; s.loader.exec_module(m)
    return sys.modules[cle]

def complet(nom):
    """Nom publié d'une pièce : KR_ pour une reprise, KB_ pour une pièce du kit billetterie."""
    return ('KR_' if nom in REPRISES else 'KB_') + nom
