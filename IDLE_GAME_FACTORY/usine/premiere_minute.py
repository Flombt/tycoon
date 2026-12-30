"""Compiler et rejouer les mécaniques de référence dans un lecteur Windows isolé."""
import math
import os
from pathlib import Path
import runpy
import shutil
import subprocess
import tempfile

from . import unity
from .chaine import Verrou
from .commun import CACHE, COPIE, IDLE, SOCLE, USINE, Refus, dire, ecrire, empreinte, lire


REPERES = USINE / "mecaniques/reperes.json"
ANCRES = {
    "marina": {"ponton-1", "ponton-2", "chenal", "large-1", "large-2"},
    "ferroviaire": {f"{lieu}-{cote}-{voie}" for lieu in ("gare", "voie")
                    for cote in ("ouest", "est") for voie in (1, 2)},
    "aeroport": {"approche", "seuil-piste", "bretelle", "poste-1", "poste-2", "envol"},
}
CAPTURES = ("accueil.png", "office.png", "en-service.png", "cafe.png", "apres-achat.png")
EXE = "PremiereMinute.exe"
ARGUMENTS_LECTEUR = ("-noaudio", "-screen-fullscreen", "0", "-screen-width", "486", "-screen-height", "864")


def verifier_reperes(source):
    """Les trois scènes et leurs repères partagent un contrat avec la simulation et Blender."""
    if not isinstance(source, dict) or source.get("schema") != 1 or not isinstance(source.get("layouts"), list):
        raise ValueError("Format des repères inattendu.")
    vus = set()
    for plan in source["layouts"]:
        if not isinstance(plan, dict) or not isinstance(plan.get("id"), str):
            raise ValueError("Identifiant de scène attendu.")
        nom = plan["id"]
        if nom not in ANCRES or nom in vus or not isinstance(plan.get("anchors"), list):
            raise ValueError(f"Scène inconnue, répétée ou sans repères · {nom}")
        vus.add(nom)
        noms, positions = set(), set()
        for ancre in plan["anchors"]:
            if not isinstance(ancre, dict) or not isinstance(ancre.get("id"), str):
                raise ValueError(f"Repère illisible · {nom}")
            identifiant = ancre["id"]
            if identifiant in noms or identifiant not in ANCRES[nom]:
                raise ValueError(f"Repère inconnu ou répété · {nom}/{identifiant}")
            noms.add(identifiant)
            point = tuple(ancre.get(c) for c in "xyz")
            if not all(type(v) in (float, int) and math.isfinite(v) for v in point):
                raise ValueError(f"Position non finie · {nom}/{identifiant}")
            if point in positions:
                raise ValueError(f"Repères superposés · {nom}/{identifiant}")
            positions.add(point)
        if noms != ANCRES[nom]:
            raise ValueError(f"Repères manquants · {nom} · {', '.join(sorted(ANCRES[nom] - noms))}")
    if vus != set(ANCRES):
        raise ValueError(f"Scènes manquantes · {', '.join(sorted(set(ANCRES) - vus))}")


def depuis_demande(jeu):
    entree = lire(jeu / "Fabrique/demande.json", {})
    prompt = IDLE / "docs/prompt.py"
    if not prompt.is_file():
        prompt = USINE / "depot/docs/prompt.py"
    if not prompt.is_file():
        raise ValueError("Générateur de brief introuvable. Indiquer --mecanique.")
    famille = runpy.run_path(str(prompt))["choisir_mecanique"](entree.get("demande", ""))
    if famille not in ANCRES:
        raise ValueError("Aucune correspondance unique dans le catalogue. Indiquer --mecanique si elle convient.")
    return famille


def empreinte_lecteur(reperes):
    return empreinte(Path(__file__), SOCLE / unity.PAQUET, SOCLE / "ProjectSettings", SOCLE / "Packages/manifest.json",
                     SOCLE / "Assets/UI Toolkit", reperes)


def compiler(reperes):
    cache = CACHE / COPIE / "mecaniques"
    cache.mkdir(parents=True, exist_ok=True)
    editeur = unity.editeur()
    cle = empreinte_lecteur(reperes)
    dossier = cache / f"lecteur-{cle}"
    with Verrou(cache):
        exe = dossier / EXE
        if exe.is_file() and (dossier / "lecteur.json").is_file() and (dossier / "UnityPlayer.dll").is_file():
            return exe, cle
        projet = cache / "Projet"
        projet.mkdir(exist_ok=True)
        unity.preparer({"id": "premiere-minute", "titre": "Tycoon · Première minute"}, projet)
        layout = projet / "Assets/TemoinMecaniques/Reperes.json"
        layout.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(reperes, layout)
        if cle != empreinte_lecteur(reperes):
            raise ValueError("Les sources ont changé pendant leur préparation. Relancer la commande.")

        journal = cache / "unity.log"
        journal.unlink(missing_ok=True)
        dire("  Compilation du lecteur témoin Windows")
        with tempfile.TemporaryDirectory(prefix="compilation-", dir=cache) as temp:
            temporaire = Path(temp) / "Lecteur"
            args = [str(editeur), "-batchmode", "-nographics", "-quit", "-buildTarget", "Win64",
                    "-projectPath", str(projet), "-executeMethod", "MobileTycoon.Park.ParkMechanicsAuthoring.BuildWindows",
                    "-mechanic-output", str(temporaire), "-logFile", str(journal)]
            code = subprocess.run(args, timeout=600, creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0)).returncode
            erreurs, texte = unity._erreurs(journal) if journal.is_file() else ([], "")
            if code or "PREMIERE MINUTE PRETE" not in texte or not (temporaire / EXE).is_file():
                raise Refus(f"Compilation du témoin Windows en échec · {journal}", erreurs[:12] or texte.splitlines()[-8:])
            if cle != empreinte_lecteur(reperes):
                raise ValueError("Les sources ont changé pendant la compilation. Relancer la commande.")
            ecrire(temporaire / "lecteur.json", {"empreinte": cle})
            (temporaire / "Jouer.cmd").write_text(
                '@echo off\nstart "" "%~dp0PremiereMinute.exe" -noaudio -screen-fullscreen 0 -screen-width 486 -screen-height 864\n',
                encoding="ascii",
            )
            if dossier.exists():
                ancien = Path(tempfile.mkdtemp(prefix="lecteur-incomplet-", dir=cache))
                dossier.rename(ancien / "Lecteur")
            temporaire.rename(dossier)
        return exe, cle


def jouer(exe, mecanique, *suite):
    return [str(exe), "-mechanic", mecanique, *ARGUMENTS_LECTEUR, *map(str, suite)]


def verifier_lecteur(exe, mecanique, sortie):
    sortie.mkdir()
    journal = sortie / "joueur.log"
    with unity._tour_de_revue():
        code = subprocess.run(jouer(exe, mecanique, "-mechanic-proof", sortie, "-logFile", journal),
                              cwd=exe.parent, timeout=100).returncode
    r = lire(sortie / "proof.json", {})
    defauts = list(r.get("errors", []))
    controles = r.get("checks", [])
    if code or r.get("mechanic") != mecanique or r.get("passed") is not True:
        defauts.append(f"Rejeu incomplet ou en échec · code {code}")
    if len(controles) != 2 or not all(c.get("passed") is True for c in controles):
        defauts.append("Les deux épreuves critiques doivent réussir.")
    direction = r.get("rightPerRise")
    if type(direction) not in (int, float) or not abs(direction - .283) < .02:
        defauts.append("Vue attendue vers le haut à droite · 28 pixels à droite pour 100 de montée.")
    bilan = r.get("baseline", {})
    if r.get("openingMoving", 0) < 1 or r.get("openingWaiting", 0) < 1 or r.get("openingCoins") != 24:
        defauts.append("Premier trajet, file ou solde initial non vérifié dès le lancement.")
    if any(bilan.get(champ, 0) <= 0 for champ in ("transportRevenue", "cafeRevenue", "cafeSales")):
        defauts.append("Recettes séparées du transport et du café absentes de la première minute.")
    for nom in CAPTURES:
        fichier = sortie / nom
        if not fichier.is_file() or fichier.stat().st_size < 24:
            defauts.append(f"Capture absente ou tronquée · {nom}")
    if defauts:
        raise Refus(f"Témoin {mecanique} · {journal}", defauts)
    from .premiere_image import comparer
    comparer(sortie / "accueil.png", mini=True)
    return r


def ajouter_arguments(p):
    p.add_argument("jeu", nargs="?", type=Path, help="dossier du jeu créé avec usine nouveau")
    famille = p.add_mutually_exclusive_group()
    famille.add_argument("--mecanique", choices=tuple(ANCRES))
    famille.add_argument("--tout", action="store_true", help="rejouer les trois mécaniques")
    p.add_argument("--reperes", type=Path, default=REPERES, help="copie adaptée de reperes.json")
    p.add_argument("--sortie", type=Path, help="nouveau dossier de preuves")
    p.add_argument("--ouvrir", action="store_true", help="ouvrir le lecteur en sourdine après les essais")


def commande(o):
    try:
        if os.name != "nt":
            raise ValueError("Le témoin graphique utilise Unity pour Windows. Les essais .NET du catalogue fonctionnent sans Unity.")
        jeu = o.jeu.resolve(strict=True) if o.jeu else None
        if jeu and not (jeu / "Fabrique/demande.json").is_file():
            raise ValueError("Dossier de jeu attendu, avec Fabrique/demande.json.")
        nom = o.mecanique or (depuis_demande(jeu) if jeu and not o.tout else "marina")
        rep = o.reperes.resolve(strict=True)
        verifier_reperes(lire(rep))
        destination = o.sortie.resolve() if o.sortie else None
        if destination and destination.exists():
            raise ValueError("Choisir un nouveau dossier de preuves.")
        exe, cle = compiler(rep)
        base = jeu / "Fabrique" if jeu else CACHE / COPIE
        sortie = destination or Path(tempfile.mkdtemp(prefix="premiere-minute-", dir=base))
        sortie.mkdir(parents=True, exist_ok=destination is None)
        defauts, modes = [], {}
        for mode in ANCRES if o.tout else [nom]:
            try:
                verifier_lecteur(exe, mode, sortie / mode)
                modes[mode] = {"preuve": f"{mode}/proof.json", "reussi": True}
                dire(f"  {mode} · deux épreuves passées")
            except (Refus, OSError, subprocess.TimeoutExpired, ValueError) as err:
                modes[mode] = {"reussi": False}
                defauts.append(str(err))
        ecrire(sortie / "rejeu.json", {"schema": 1, "empreinte": cle, "mecaniques": modes})
        dire(f"  Lecteur · {exe}")
        dire(f"  Preuves · {sortie}")
        if defauts:
            raise Refus("Contrôle de la première minute", defauts)
        if o.ouvrir:
            subprocess.Popen(jouer(exe, nom), cwd=exe.parent)
    except (OSError, ValueError, subprocess.TimeoutExpired) as err:
        raise Refus("Première minute", [str(err)]) from err
