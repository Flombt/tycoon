"""Du dossier fabriqué au jeu Windows : projet, données de vue, compilation, revue dans le vrai lecteur."""
import contextlib
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import time
import uuid
from pathlib import Path

from .commun import CACHE, IDLE, SOCLE, USINE, Refus, dire, ecrire, empreinte, lire

PAQUET = Path("Packages/com.flo.mobile-tycoon")
KIT_PAYSAGE = IDLE / "KIT_PAYSAGE"
ICONES = {"accueil": "Ticket", "kiosque": "Cone", "boutique": "Gift", "restaurant": "Meal", "transats": "Umbrella", "repos": "Umbrella", "bassin": "Wave", "bains": "Bath",
          "glisse": "Slide", "tour": "Slide", "riviere": "Ring", "boucle": "Wheel", "vagues": "Wave", "manege": "Wheel", "spectacle": "Stage", "aire": "Play", "enclos": "Paw"}


def pictogrammes():
    """noms de l'énumération `HudSymbol` : un nom inconnu s'afficherait comme un ticket, sans prévenir"""
    t = (SOCLE / PAQUET / "Park/Interface/HudIcon.cs").read_text(encoding="utf-8")
    corps = t.split("enum HudSymbol", 1)[1].split("}", 1)[0]
    return set(re.findall(r"\b[A-Z][A-Za-z]+\b", re.sub(r"//.*", "", corps)))


ROLES = {"entrance": "Ticket", "change": "Coat", "toilet": "Drop", "food": "Meal", "shop": "Gift", "rest": "Umbrella", "activity": "Play"}


def editeur():
    voulu = os.environ.get("UNITY_EDITOR")
    if voulu and Path(voulu).is_file():
        return Path(voulu)
    version = (SOCLE / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8").split("\n")[0].split(":")[1].strip()
    lieux = [Path(os.environ.get("ProgramFiles", "C:/Program Files")) / "Unity/Hub/Editor"]
    reglage = Path(os.environ.get("APPDATA", "")) / "UnityHub/secondaryInstallPath.json"      # dossier choisi dans Unity Hub
    if reglage.is_file():
        choisi = json.loads(reglage.read_text(encoding="utf-8") or '""')
        lieux += [Path(choisi)] if choisi else []
    lieux += [Path(f"{d}:/{l}") for d in "CDEFG" for l in ("Unity/Hub/Editor", "Unity/Editor", "Unity", "Program Files/Unity/Hub/Editor")]
    for p in (l / version / "Editor/Unity.exe" for l in lieux):
        if p.is_file():
            return p
    raise Refus("Unity introuvable", [f"Installer Unity {version} exactement, ou indiquer Unity.exe dans la variable UNITY_EDITOR. Détail : python -m usine poste"])


def bibliotheque_entree():
    """Unity.InputSystem.dll, compilée par Unity à la première ouverture du framework puis gardée"""
    garde = CACHE / "Unity.InputSystem.dll"
    faite = SOCLE / "Library/ScriptAssemblies/Unity.InputSystem.dll"
    if not garde.exists():
        if not faite.exists():
            dire("  première ouverture du framework dans Unity, une à trois minutes, une seule fois")
            journal = CACHE / "premiere-ouverture.log"
            CACHE.mkdir(parents=True, exist_ok=True)
            subprocess.run([str(editeur()), "-batchmode", "-nographics", "-quit", "-projectPath", str(SOCLE), "-logFile", str(journal)],
                           creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0), timeout=1800)
            if not faite.exists():
                raise Refus("Unity n'a pas pu ouvrir le framework", _erreurs(journal)[0][:8] or [f"Journal {journal}. Cause fréquente : licence Unity non activée dans Unity Hub."])
        shutil.copy2(faite, garde)
    return garde


def preparer(concept, dossier, mettre_a_jour=True):
    """projet indépendant : réglages et paquet du framework, sans la scène de démonstration"""
    dossier = Path(dossier)
    sys.path.insert(0, str(SOCLE / "Tools"))
    from NewTycoon import write_identity
    if not (dossier / "ProjectSettings").exists():
        with tempfile.TemporaryDirectory(dir=dossier) as t:
            t = Path(t)
            shutil.copytree(SOCLE / "ProjectSettings", t / "ProjectSettings")
            write_identity(t, concept["titre"], concept["id"])
            (t / "ProjectSettings").rename(dossier / "ProjectSettings")
        shutil.copytree(SOCLE / "Assets/UI Toolkit", dossier / "Assets/UI Toolkit", dirs_exist_ok=True)
        shutil.copy2(SOCLE / ".gitignore", dossier / ".gitignore")
    voulu = empreinte(SOCLE / PAQUET)
    fait = lire(dossier / "Fabrique/paquet.json", {}).get("empreinte")
    if fait is None or mettre_a_jour and fait != voulu:
        cible = dossier / PAQUET
        neuf = cible.with_name(cible.name + ".neuf")
        shutil.rmtree(neuf, ignore_errors=True)
        shutil.copytree(SOCLE / PAQUET, neuf)
        for meta in cible.rglob("*.meta") if cible.exists() else ():      # les identifiants déjà donnés par Unity restent stables
            m = neuf / meta.relative_to(cible)
            if not m.exists() and m.with_suffix("").exists():
                shutil.copy2(meta, m)
        shutil.rmtree(cible, ignore_errors=True)
        neuf.rename(cible)
        shutil.copy2(SOCLE / "Packages/manifest.json", dossier / "Packages/manifest.json")
        ecrire(dossier / "Fabrique/paquet.json", {"empreinte": voulu})
        dire("  paquet Unity à jour")
    from Commerce.installer import equip
    equip(dossier)


def paysage(concept, dossier):
    """un jeu neuf part d'un paysage composé, à régler ensuite pour lui ; un Paysage.json présent n'est jamais touché"""
    dossier = Path(dossier)
    donnee = dossier / "Assets/Jeu/Donnees/Paysage.json"
    if donnee.exists():
        return False
    if not (KIT_PAYSAGE / "installer.py").is_file():
        dire("  KIT_PAYSAGE absent de cette copie : le jeu garde la forêt simple")
        return False
    sys.path.insert(0, str(KIT_PAYSAGE))
    from installer import depart, installer
    sys.path.insert(0, str(USINE / "atelier"))
    from themes import couleurs
    monde = couleurs(concept["ambiance"])["monde"]
    conf = depart(concept["ambiance"].get("palette"), bool(monde.get("dalle")), monde["lisiere"])
    if conf is None:
        dire("  aucun paysage composé pour cette ambiance : le jeu garde son décor simple")
        return False
    ecrire(donnee, conf)
    installer(dossier)
    return True


def rendre_identifiants(dossier):
    """les fichiers .meta créés par le premier import retournent au framework : tous les jeux partagent les mêmes identifiants"""
    n = 0
    for meta in (Path(dossier) / PAQUET).rglob("*.meta"):
        cible = SOCLE / PAQUET / meta.relative_to(Path(dossier) / PAQUET)
        if not cible.exists() and cible.with_suffix("").exists():
            shutil.copy2(meta, cible)
            n += 1
    if n:
        ecrire(Path(dossier) / "Fabrique/paquet.json", {"empreinte": empreinte(SOCLE / PAQUET)})
    return n


def vue(concept, carte, dossier):
    """Vue.json : ce que seule l'image utilise, jamais lu par les règles du jeu"""
    dossier = Path(dossier)
    sys.path.insert(0, str(USINE / "atelier"))
    from themes import couleurs
    c = couleurs(concept["ambiance"])
    fiches = dossier / "Fabrique/fiches"
    perso = lire(fiches / "personnages.json")
    etapes, pivots, vues = [], [], []
    for i in concept["installations"]:
        f = lire(fiches / f"{i['id']}.json")
        for n, q in f["niveaux"].items():
            etapes.append(dict(id=i["id"], level=int(n), boite=[v for p in q["volume"] for v in p], employes=q["employes"],
                               mobiles=[dict(nom=m["nom"], sorte=m["sorte"], vitesse=m["vitesse"]) for m in q["mobiles"]]))
            pivots += [dict(modele=f"{i['id']}_{n}", nom=m["nom"], x=m["pivot"][0], y=m["pivot"][1], z=m["pivot"][2]) for m in q["mobiles"]]
        vues.append(dict(id=i["id"], icon=i.get("icone") or ICONES.get(i.get("decor3d")) or ROLES[i["role"]]))
    for n, q in lire(fiches / "parking.json")["niveaux"].items():
        etapes.append(dict(id="parking", level=int(n), boite=[v for p in q["volume"] for v in p], employes=q["employes"], mobiles=[]))
    for k in range(6):
        pivots.append(dict(modele=f"voiture-{k + 1}", nom="portiere", x=.735, y=0, z=.46))
    decor = concept["ambiance"].get("decor", {})
    arbres = decor.get("lisiere") or decor.get("arbre") or c["arbres"]
    ecrire(dossier / "Assets/Jeu/Donnees/Vue.json", dict(
        sign=concept["titre"], emblem=c["embleme"], colors={k: "#" + str(v).lstrip("#") if isinstance(v, str) else "#%02X%02X%02X" % tuple(round(255 * x) for x in v[:3]) for k, v in c["monde"].items()
                                       if k in ("sol", "bord", "chemin", "bordure", "route", "eau", "ciel", "soleil", "ombre", "lisiere") or k == "dalle" and v},
        decor=carte["decor"], trees=arbres, stages=etapes, articulations=perso["articulations"], poses=perso["poses"], looks=vues, pivots=pivots), compact=True)
    shutil.copy2(dossier / "Fabrique/Site.json", dossier / "Assets/Jeu/Donnees/Site.json")


def _erreurs(journal):
    texte = Path(journal).read_text(encoding="utf-8", errors="replace") if Path(journal).exists() else ""
    garde, vus = [], set()
    for l in texte.splitlines():
        if re.search(r"error CS\d+|Shader error|BuildFailedException|Error building Player|FormatException|NullReferenceException|executeMethod .* threw|Multiple Unity instances|No valid Unity", l) and l not in vus:
            vus.add(l)
            garde.append(l.strip()[:260])
    return garde, texte


def compiler(dossier, essais=False, garder=False):
    """une seule ouverture d'Unity : import, assemblage de la scène et exécutable Windows"""
    dossier = Path(dossier).resolve()
    sortie = dossier / "Builds" / ("Revue" if essais else "Windows")
    journal = dossier / "Fabrique" / ("unity-revue.log" if essais else "unity.log")
    journal.unlink(missing_ok=True)
    args = [str(editeur()), "-batchmode", "-nographics", "-quit", "-buildTarget", "Win64", "-projectPath", str(dossier),
            "-executeMethod", "MobileTycoon.Park.ParkAuthoring.Produce", "-park-output", str(sortie), "-logFile", str(journal)]
    args += ["-park-tests"] * essais + ["-park-keep"] * garder
    code = subprocess.run(args, creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0), timeout=3000).returncode
    erreurs, texte = _erreurs(journal)
    if code or "PARC PRET" not in texte:
        raise Refus(f"Unity a refusé la compilation (code {code}, journal {journal})", erreurs[:25] or texte.splitlines()[-12:])
    rendre_identifiants(dossier)
    return sortie / "Tycoon.exe"


def reviser(dossier, exe=None, attente=240):
    """la revue joue la vraie partie compilée, avec une sauvegarde jetable, et rend ses mesures"""
    dossier = Path(dossier).resolve()
    exe = Path(exe or dossier / "Builds/Revue/Tycoon.exe")
    for essai in range(3):
        with _tour_de_revue():
            r = _jouer(exe, dossier / "Fabrique/revue", attente)
        if not r.get("masquee") or not r["defauts"]:
            break
        dire("  fenêtre passée derrière une autre pendant la revue, elle recommence")
    else:
        raise Refus("La revue a perdu le premier plan trois fois", ["Laisser la fenêtre du jeu devant pendant environ une minute et demie, puis relancer la même commande."])
    if r["defauts"]:
        raise Refus("Revue du jeu compilé", r["defauts"])
    from .premiere_image import comparer
    comparer(dossier / "Fabrique/revue/1-accueil.png")
    return r


@contextlib.contextmanager
def _tour_de_revue():
    """une seule revue à la fois sur ce PC : deux fenêtres se voleraient le premier plan"""
    import msvcrt
    # Les copies peuvent isoler USINE_CACHE, mais elles partagent le premier plan.
    dossier = Path(os.environ.get("LOCALAPPDATA") or Path.home()) / "IdleGameFactory"
    dossier.mkdir(parents=True, exist_ok=True)
    with (dossier / "revue.verrou").open("a+b") as f:
        for _ in range(1200):
            try:
                f.seek(0)
                msvcrt.locking(f.fileno(), msvcrt.LK_NBLCK, 1)      # rendu par Windows même si le programme est tué
                break
            except OSError:
                time.sleep(.5)
        else:
            raise Refus("Une autre revue occupe l'écran depuis dix minutes",
                        ["Attendre la fin de la revue en cours, puis relancer l'essai."])
        yield


def premiere_minute(dossier, attente=120):
    """Rejoue l'accueil et le premier achat sur un profil réservé à cet essai."""
    if os.name != "nt":
        raise Refus("La première minute se rejoue sous Windows", ["Utiliser le lecteur de revue Windows du jeu."])
    exe = dossier / "Builds/Revue/Tycoon.exe"
    sortie = dossier / "Fabrique/revue-premiere-minute"
    with _tour_de_revue():
        for _ in range(3):
            rapport = _jouer(exe, sortie, attente, ("-park-first-minute-only",))
            if not rapport.get("premiereMinute"):
                raise Refus("Lecteur de revue à mettre à jour", ["Recompiler la version de revue de ce jeu."])
            if not rapport.get("masquee") or not rapport["defauts"]:
                if not rapport["defauts"]:
                    from .premiere_image import comparer
                    comparer(sortie / "1-accueil.png")
                return rapport
    raise Refus("Fenêtre de revue masquée à trois reprises", ["Relancer l’essai en laissant le lecteur au premier plan."])


def _jouer(exe, sortie, attente, options=()):
    shutil.rmtree(sortie, ignore_errors=True)
    sortie.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="revue-", ignore_cleanup_errors=True) as partie:
        p = subprocess.Popen([str(exe), "-noaudio", "-screen-fullscreen", "0", "-screen-width", "486", "-screen-height", "864", "-park-save", partie, "-park-review", str(sortie), "-logFile", str(sortie / "joueur.log"), *options])
        try:
            p.wait(attente)
        except subprocess.TimeoutExpired:
            p.kill()                                    # seulement le programme lancé ici
            p.wait(20)
            raise Refus("La revue ne se termine pas", [f"Arrêtée après {attente} s, journal {sortie / 'joueur.log'}"])
    if not (sortie / "revue.json").exists():
        raise Refus("La revue n'a rien écrit", [f"Code {p.returncode}, journal {sortie / 'joueur.log'}"])
    return json.loads((sortie / "revue.json").read_text(encoding="utf-8"))
