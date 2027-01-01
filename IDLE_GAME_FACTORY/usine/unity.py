"""Du dossier fabriqué au jeu Windows : projet, données de vue, compilation, revue dans le vrai lecteur."""
import contextlib
import importlib.util
import json
import math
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


ROLES = {"entrance": "Ticket", "change": "Coat", "toilet": "Drop", "food": "Meal", "drink": "Drop", "shop": "Gift", "rest": "Umbrella", "activity": "Play"}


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


def paquet_jeu(dossier, fige):
    """Source prévue pour le banc ET pour l’import. Une première copie peut être figée dès la création."""
    local = Path(dossier) / PAQUET
    if fige and (local.exists() or (Path(dossier) / "Fabrique/paquet.json").is_file()):
        return local
    return SOCLE / PAQUET


def sources_compilation(dossier, fige):
    dossier = Path(dossier)
    paysage = dossier / "Assets/Jeu/Donnees/Paysage.json"
    return [bool(fige), empreinte(paquet_jeu(dossier, fige)),
            paysage.is_file(), empreinte(paysage if paysage.is_file() else dossier / "Fabrique/Paysage.json",
                      dossier / "Assets/Jeu/Paysage"),
            empreinte(dossier / PAQUET, dossier / "Packages/manifest.json",
                      dossier / "Assets/TycoonPlay", dossier / "Assets/UI Toolkit",
                      dossier / "ProjectSettings/ProjectSettings.asset"),
            empreinte(Path(__file__), SOCLE / "Tools/Commerce/PlayCommerce.cs", SOCLE / "Tools/Commerce/installer.py")]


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
    registre = dossier / "Fabrique/paquet.json"
    etat = lire(registre, {})
    fait = etat.get("empreinte")
    cible = dossier / PAQUET
    if not mettre_a_jour and paquet_jeu(dossier, True) == cible:
        if not (cible / "Core").is_dir():
            raise Refus("Paquet figé introuvable", ["Restaurer la copie du jeu avant toute reprise."])
    elif cible.exists() and empreinte(cible) not in (etat.get("copie", fait), voulu):
        raise Refus("Modifications locales du paquet Unity", [
            "Conserver ces sources avec paquet_fige dans Fabrique/etat.json ou réconcilier la copie avec le socle."])
    elif not cible.exists() or fait != voulu:
        neuf = cible.with_name(cible.name + ".neuf")
        shutil.rmtree(neuf, ignore_errors=True)
        shutil.copytree(SOCLE / PAQUET, neuf)
        for meta in cible.rglob("*.meta") if cible.exists() else ():      # les identifiants déjà donnés par Unity restent stables
            m = neuf / meta.relative_to(cible)
            if not m.exists() and m.with_suffix("").exists():
                shutil.copy2(meta, m)
        shutil.rmtree(cible, ignore_errors=True)
        neuf.rename(cible)
        ecrire(registre, {"empreinte": voulu, "copie": empreinte(cible)})
        dire("  paquet Unity à jour")
    if not (dossier / "Packages/manifest.json").is_file():
        shutil.copy2(SOCLE / "Packages/manifest.json", dossier / "Packages/manifest.json")
    from Commerce.installer import equip
    equip(dossier)


def kit_paysage():
    # Le kit et le commerce ont chacun un installer.py.
    spec = importlib.util.spec_from_file_location("kit_paysage", KIT_PAYSAGE / "installer.py")
    kit = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(kit)
    return kit


def amorcer_paysage(concept, dossier):
    """Fixer le choix avant ProjectSettings. Une reprise ne doit pas ressembler à un ancien jeu."""
    dossier = Path(dossier)
    origine = dossier / "Fabrique/Paysage.json"
    if origine.exists() or (dossier / "Assets/Jeu/Donnees/Paysage.json").exists():
        return
    if not (KIT_PAYSAGE / "installer.py").is_file():
        dire("  KIT_PAYSAGE absent de cette copie, le jeu garde la forêt simple")
        return
    from atelier.themes import couleurs
    monde = couleurs(concept["ambiance"])["monde"]
    conf = kit_paysage().depart(concept["ambiance"].get("palette"), bool(monde.get("dalle")), monde["lisiere"], concept["ambiance"].get("paysage"))
    if conf is None:
        dire("  aucun paysage composé pour cette ambiance, le jeu garde son décor simple")
    else:
        ecrire(origine, conf)


def paysage(concept, dossier, *, neuf=True):
    """Installer la recette une fois. Le fichier Unity devient ensuite la source des retouches."""
    dossier = Path(dossier)
    if neuf:
        amorcer_paysage(concept, dossier)
    donnee = dossier / "Assets/Jeu/Donnees/Paysage.json"
    origine = dossier / "Fabrique/Paysage.json"
    initial = not donnee.exists()
    if initial and not origine.is_file():
        return False
    if not (KIT_PAYSAGE / "installer.py").is_file():
        if initial:
            raise Refus("Recette de paysage sans bibliothèque", ["Restaurer KIT_PAYSAGE avant la première installation."])
        return False
    kit = kit_paysage()
    if initial:
        ecrire(donnee, lire(origine))
    try:
        kit.installer(dossier, completer=True)
    except SystemExit as exc:
        raise Refus("Paysage incomplet", [str(exc)]) from exc
    return initial


def rendre_identifiants(dossier):
    """les fichiers .meta créés par le premier import retournent au framework : tous les jeux partagent les mêmes identifiants"""
    n = 0
    for meta in (Path(dossier) / PAQUET).rglob("*.meta"):
        cible = SOCLE / PAQUET / meta.relative_to(Path(dossier) / PAQUET)
        if not cible.exists() and cible.with_suffix("").exists():
            shutil.copy2(meta, cible)
            n += 1
    if n:
        ecrire(Path(dossier) / "Fabrique/paquet.json", {"empreinte": empreinte(SOCLE / PAQUET),
                                                       "copie": empreinte(Path(dossier) / PAQUET)})
    return n


def verifier_elevation(i, n, niveau):
    """Un groupe suit sa nacelle pour tout le cycle, du sol au sommet puis au même quai."""
    mobiles = [m for m in niveau["mobiles"] if m["sorte"] == "elevation"]
    places = niveau["places"]
    if not mobiles and i.get("mouvement") != "elevation" and not any(p.get("mode") == "elevation" for p in places):
        return []
    prefixe = f"{i['id']} N{n} · "
    if i["mode"] != "groupe" or not mobiles or not places:
        return [prefixe + "élévation sans groupe, cabine ou passagers"]
    course = mobiles[0]["vitesse"]
    if not 0 < course <= i["hauteur"] or any(m["vitesse"] != course for m in mobiles):
        return [prefixe + "hauteur de montée incohérente entre les pièces mobiles"]
    sommet = niveau["volume"][1][1] + course
    if sommet > i["hauteur"] + .02:
        return [prefixe + f"sommet à {sommet:.2f} m en mouvement, hauteur prévue {i['hauteur']} m"]
    erreurs = []
    for k, p in enumerate(places, 1):
        r = p["ride"]
        if (p.get("mode") != "elevation" or len(r) != 9 or r[:3] != r[-3:]
                or r[0] != r[3] or r[2] != r[5] or abs(r[4] - r[1] - course) > .011):
            erreurs.append(prefixe + f"place {k} · montée verticale de {course} m puis retour au quai attendus")
    return erreurs


def verifier_rotation(i, n, niveau):
    """Le repère exporté et chaque point échantillonné suivent le même tour rigide."""
    mobiles = [m for m in niveau["mobiles"] if m["sorte"] == "rotation"]
    places = [p for p in niveau["places"] if p.get("mode") == "manege"]
    if not places:
        return []
    prefixe = f"{i['id']} N{n} · "
    if not mobiles or i["mode"] != "groupe" or len(places) != len(niveau["places"]):
        return [prefixe + "rotation sans groupe de sièges complet ou sans plateau"]
    m = mobiles[0]
    x, _, z = m["pivot"]
    tours = m["vitesse"]
    if (not tours or tours != round(tours)
            or any(t["vitesse"] != tours or t["pivot"][::2] != m["pivot"][::2] for t in mobiles)):
        return [prefixe + "les pièces en rotation doivent partager le même axe et le nombre entier de tours"]
    erreurs = []
    for k, p in enumerate(places, 1):
        r = p["ride"]
        divisions = len(r)//3 - 1
        if (len(r)%3 or divisions < 8 * abs(tours) or p.get("laps", 1) != 1
                or math.dist(r[:3], r[-3:]) > .01 or math.hypot(r[0]-x, r[2]-z) < .05):
            erreurs.append(prefixe + f"place {k} · tour complet échantillonné attendu")
            continue
        for j in range(1, divisions+1):
            a = math.tau*tours*j/divisions
            dx, dz = r[0]-x, r[2]-z
            attendu = (x + dx*math.cos(a) - dz*math.sin(a), r[1], z + dx*math.sin(a) + dz*math.cos(a))
            # Les coordonnées de départ, d'arrivée et du pivot sont arrondies au centimètre.
            if math.dist(attendu, r[3*j:3*j+3]) > .029:
                erreurs.append(prefixe + f"place {k} · écart au plateau au repère {j}/{divisions}")
                break
    return erreurs


def verifier_stores(i, n, niveau):
    """Un store par cabine, placé sur l'accès et la sortie, jamais au-dessus de l'occupant."""
    erreurs = []
    lieux = niveau.get("places", [])
    cabines = {j for j, p in enumerate(lieux) if p.get("mode") == "cabine"}
    stores = [m for m in niveau.get("mobiles", ()) if m.get("sorte") == "store"]
    if i.get("decor3d") == "cabines" and (not cabines or len(cabines) != len(lieux)):
        erreurs.append(f"{i['id']} N{n} · chaque cabine doit déclarer sa place")
    noms = {f"store_{j}" for j in cabines}
    if not noms and not stores:
        return erreurs
    # Avant l'assemblage, seul le concept porte le mode. Le lecteur ne ferme
    # les stores que pour les services individuels.
    if i.get("mode") == "groupe" or i.get("batch"):
        erreurs.append(f"{i['id']} N{n} · cabine incompatible avec le mode groupe, utiliser le mode poste")
    if (len(stores) != len(cabines) or any(not isinstance(m.get("nom"), str) for m in stores)
            or {m["nom"] for m in stores} != noms):
        return erreurs + [f"{i['id']} N{n} · un store numéroté par place de cabine attendu"]

    def points(tab):
        if not isinstance(tab, list) or not tab or len(tab) % 3 or not all(
                type(x) in (float, int) and math.isfinite(x) for x in tab):
            raise ValueError
        return [tab[j:j+3] for j in range(0, len(tab), 3)]

    for m in stores:
        j = int(m["nom"][6:])
        p = lieux[j]
        try:
            pivot, = points(m["pivot"])
            (bas,), (haut,) = map(points, m["volume"])
            poste, = points(p["ride"])
            # Une baie alignée sur x ou z. L'autre axe est la profondeur de la toile.
            largeur, axe = sorted((0, 2), key=lambda k: haut[k] - bas[k], reverse=True)
            if (not .59 <= haut[largeur] - bas[largeur] <= 3.01
                    or not .01 <= haut[axe] - bas[axe] <= .15 or not .04 <= haut[1] - bas[1] <= .3
                    or abs(haut[1] - pivot[1]) > .001 or bas[1] - poste[1] < 1.6
                    or any(abs(pivot[k] - (haut[k] + bas[k]) / 2) > .011 for k in (0, 2))
                    or abs(pivot[axe] - poste[axe]) < .3):
                raise ValueError

            def franchit(trajet):
                for a, b in zip(trajet, trajet[1:]):
                    if a[axe] == b[axe]:
                        continue
                    t = (pivot[axe] - a[axe]) / (b[axe] - a[axe])
                    x = a[largeur] + t * (b[largeur] - a[largeur])
                    y = a[1] + t * (b[1] - a[1])
                    if 0 <= t <= 1 and bas[largeur] + .22 <= x <= haut[largeur] - .22 and y + 1.6 <= bas[1]:
                        return True
                return False
            if not (franchit(points(p["access"]) + [poste]) and franchit([poste] + points(p["leave"]))):
                raise ValueError
        except (KeyError, ValueError, TypeError, IndexError):
            erreurs.append(f"{i['id']} N{n} · store de la place {j + 1} mal dimensionné ou hors de son passage")
    return erreurs


def verifier_mouvements(concept, dossier):
    erreurs = []
    for i in concept["installations"]:
        fiche = lire(Path(dossier) / "Fabrique/fiches" / (i["id"] + ".json"))
        for n, niveau in fiche["niveaux"].items():
            erreurs.extend(verifier_elevation(i, n, niveau))
            erreurs.extend(verifier_rotation(i, n, niveau))
            erreurs.extend(verifier_stores(i, n, niveau))
    if erreurs:
        raise Refus("Trajectoires désynchronisées", erreurs)


def vue(concept, carte, dossier):
    """Vue.json : ce que seule l'image utilise, jamais lu par les règles du jeu"""
    dossier = Path(dossier)
    sys.path.insert(0, str(USINE / "atelier"))
    from themes import couleurs, decor
    c = couleurs(concept["ambiance"])
    fiches = dossier / "Fabrique/fiches"
    perso = lire(fiches / "personnages.json")
    etapes, pivots, vues = [], [], []
    for i in concept["installations"]:
        f = lire(fiches / f"{i['id']}.json")
        for n, q in f["niveaux"].items():
            etapes.append(dict(id=i["id"], level=int(n), boite=[v for p in q["volume"] for v in p], employes=q["employes"], publics=q.get("publics", []),
                               mobiles=[dict(nom=m["nom"], sorte=m["sorte"], vitesse=m["vitesse"],
                                             volume=[v for p in m.get("volume", ()) for v in p]) for m in q["mobiles"]]))
            if q.get("enseigneGuichet") is True:
                etapes[-1]["counterSign"] = True
            pivots += [dict(modele=f"{i['id']}_{n}", nom=m["nom"], x=m["pivot"][0], y=m["pivot"][1], z=m["pivot"][2]) for m in q["mobiles"]]
        vues.append(dict(id=i["id"], icon=i.get("icone") or ICONES.get(i.get("decor3d")) or ROLES[i["role"]]))
    for n, q in lire(fiches / "parking.json")["niveaux"].items():
        etapes.append(dict(id="parking", level=int(n), boite=[v for p in q["volume"] for v in p], employes=q["employes"], mobiles=[]))
    for k in range(6):
        pivots.append(dict(modele=f"voiture-{k + 1}", nom="portiere", x=.735, y=0, z=.46))
    arbres = decor(concept["ambiance"])["lisiere"]
    vedettes = [i for i in concept["installations"] if i.get("vedette") and i["role"] == "activity"]
    vedette = max(vedettes, key=lambda i: i["zone"])["id"] if vedettes else ""
    ecrire(dossier / "Assets/Jeu/Donnees/Vue.json", dict(
        star=vedette,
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
    if not lire(dossier / "Fabrique/etat.json", {}).get("paquet_fige"):
        rendre_identifiants(dossier)
    return sortie / "Tycoon.exe"


def mode_revue(dossier):
    """Le lecteur récent compose la scène et l'interface en texture, avec le GPU actif."""
    choix = os.environ.get("USINE_REVUE", "auto")
    if choix == "fenetre":
        return ()
    if choix != "auto":
        raise Refus("Mode de revue inconnu", ["USINE_REVUE · auto ou fenetre"])
    source = Path(dossier) / PAQUET / "Park/ParkReview.cs"
    if source.is_file() and "TycoonCommerce/ReadPanel" in source.read_text(encoding="utf-8"):
        return ("-batchmode",)
    return ()  # anciens paquets sans composition de l’interface hors écran


def reviser(dossier, exe=None, attente=330):
    """la revue joue la vraie partie compilée, avec une sauvegarde jetable, et rend ses mesures"""
    dossier = Path(dossier).resolve()
    exe = Path(exe or dossier / "Builds/Revue/Tycoon.exe")
    mode = mode_revue(dossier)
    for essai in range(3):
        with _tour_de_revue():
            r = _jouer(exe, dossier / "Fabrique/revue", attente, mode)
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
            rapport = _jouer(exe, sortie, attente, ("-park-first-minute-only", *mode_revue(dossier)))
            if not rapport.get("premiereMinute"):
                raise Refus("Lecteur de revue à mettre à jour", ["Recompiler la version de revue de ce jeu."])
            if not rapport.get("masquee") or not rapport["defauts"]:
                if not rapport["defauts"]:
                    from .premiere_image import comparer
                    comparer(sortie / "1-accueil.png")
                return rapport
    raise Refus("Fenêtre de revue masquée à trois reprises", ["Relancer l’essai en laissant le lecteur au premier plan."])


def _jouer(exe, sortie, attente, options=()):
    # Retain the previous failure before a hidden window or a later run replaces it.
    fichier = sortie / "revue.json"
    if fichier.is_file():
        try:
            precedent = lire(fichier)
        except (OSError, ValueError):
            precedent = None
        if not isinstance(precedent, dict) or precedent.get("defauts") != [] or not precedent.get("termine"):
            reserve = sortie.parent / "revues-interrompues" / sortie.name
            reserve.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(fichier, reserve / (empreinte(fichier) + ".json"))
    shutil.rmtree(sortie, ignore_errors=True)
    sortie.mkdir(parents=True, exist_ok=True)
    if any(sortie.iterdir()):
        raise Refus("Revue précédente encore présente", [
            "Fermer le lecteur et libérer les fichiers de " + str(sortie) + " avant de rejouer."])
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
    try:
        rapport = lire(sortie / "revue.json")
    except (OSError, ValueError) as exc:
        raise Refus("Rapport du lecteur illisible", [str(exc)]) from exc
    verifier_sortie(rapport, p.returncode)
    return rapport


def verifier_sortie(rapport, code):
    """Un rapport interrompu ne valide pas une revue. Le lecteur signale ses défauts par le code 3."""
    if not isinstance(rapport, dict) or rapport.get("termine") is not True or not isinstance(rapport.get("defauts"), list):
        raise Refus("Revue interrompue", [f"Code {code}, rapport incomplet"])
    if code != (3 if rapport["defauts"] else 0):
        raise Refus("Arrêt inattendu du lecteur", [f"Code {code}", *map(str, rapport["defauts"])])
