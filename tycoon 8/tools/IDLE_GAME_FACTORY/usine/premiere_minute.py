"""Compiler et rejouer les mécaniques de référence dans un lecteur Windows isolé."""
import math
import os
from pathlib import Path
import runpy
import shutil
import subprocess
import tempfile

from atelier.themes import couleurs
from . import assemblage, carte, comparaison, conception, plateforme, scelles, unity
from .chaine import Production, Verrou, trouver
from .commun import CACHE, CAMERA, COPIE, IDLE, SOCLE, USINE, Refus, dire, ecrire, empreinte, lire
from .qa3d.dossier import signature


REPERES = USINE / "mecaniques/reperes.json"
ANCRES = {
    "marina": {"ponton-1", "ponton-2", "chenal", "large-1", "large-2"},
    "ferroviaire": {f"{lieu}-{cote}-{voie}" for lieu in ("gare", "voie")
                    for cote in ("ouest", "est") for voie in (1, 2)},
    "aeroport": {"approche", "seuil-piste", "bretelle", "poste-1", "poste-2", "envol"},
}
CAPTURES = ("accueil.png", "en-service.png", "apres-achat.png")
VUES_TRANSPORT = ("accueil.png", "office.png", "en-service.png", "cafe.png", "apres-achat.png")
CONTROLES = {
    "parc": {"cycle-et-vente", "deux-achats"},
    "marina": {"chenal-pontons", "retour-location"},
    "ferroviaire": {"voie-unique", "double-voie"},
    "aeroport": {"piste-et-portes", "rotation-escale"},
}
BRANCHES = ("baseline", "capacity", "cadence")
HZ = 30  # ParkSession.Hz et TransportPrototype.TicksPerSecond
EXE = "PremiereMinute.app" if plateforme.MAC else "PremiereMinute.exe"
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
    if all((jeu / "Fabrique" / fichier).is_file() for fichier in ("concept.json", "carte.json")):
        return "parc"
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


def paquet_lecteur(jeu=None):
    """Même choix que le banc et le jeu. Les transports restent sur le socle."""
    if jeu is None:
        return SOCLE / unity.PAQUET
    jeu = Path(jeu)
    fige = lire(jeu / "Fabrique/etat.json", {}).get("paquet_fige", False)
    paquet = unity.paquet_jeu(jeu, fige)
    if paquet == jeu / unity.PAQUET:
        requis = ("package.json", "Core/ParkSession.cs", "Editor/ParkMechanicsAuthoring.cs",
                  "Park/Mechanics/TransportPreview.cs", "Park/Mechanics/ParkPreview.cs")
        absents = [nom for nom in requis if not (paquet / nom).is_file() or not (paquet / nom).stat().st_size]
        if absents:
            raise Refus("Paquet figé incomplet ou trop ancien pour le témoin parc", [
                f"Fichiers manquants dans {paquet} · {', '.join(absents)}",
                "Restaurer une copie compatible du paquet du jeu. Le témoin conserve le choix du moteur figé."])
    return paquet


def apercu_parc(jeu):
    """Un instantané pour le lecteur, sans écrire de prix ni de modèle dans le jeu."""
    if not jeu:
        raise ValueError("Le mode parc attend le dossier ou le nom du jeu après les étapes concept et carte.")
    dossier = jeu / "Fabrique"
    sources = [dossier / nom for nom in ("concept.json", "carte.json", "parking.json")]
    cle = empreinte(*sources)
    if not all(p.is_file() for p in sources[:2]):
        raise ValueError("Le mode parc attend Fabrique/concept.json et Fabrique/carte.json.")
    paquet = paquet_lecteur(jeu)
    production = Production(jeu)
    for etape in ("concept", "carte"):
        if etape in production.etat["etapes"] and not production.faite(etape):
            raise ValueError(f"Étape {etape} à actualiser avant l’aperçu du parc.")
    concept = production.concept
    conception.exiger(concept)
    plan = lire(sources[1])
    if set(plan.get("terrains", ())) != {i["id"] for i in concept["installations"]}:
        raise ValueError("Les bâtiments de la carte et du concept ne correspondent pas.")
    defauts, _ = carte.controler(plan)
    if defauts:
        raise Refus("Carte du témoin", defauts)
    site = assemblage.assembler(concept, plan)
    entree = next(i for i in site["facilities"] if i["role"] == "entrance")
    choix = concept.get("premier_choix", {})
    cible = choix.get("capacite")
    activite = next((i for i in site["facilities"] if i["role"] == "activity" and i["openLevel"]
                     and (cible is None or i["id"] == cible)), None)
    if not activite:
        raise ValueError("Le premier choix doit désigner une activité ouverte.")
    niveau = activite["openLevel"]
    if niveau >= len(activite["levels"]) or activite["levels"][niveau]["slots"] <= activite["levels"][niveau - 1]["slots"]:
        raise ValueError("Le prochain palier de l’activité choisie doit ajouter des places.")
    guichet = choix.get("guichet", "vitesse")
    prix = assemblage.cout_choix(concept)
    site.update(startingCoins=0, goals=[])
    activite["levels"][niveau]["cost"] = prix
    if guichet == "places":
        entree["levels"][entree["openLevel"]]["cost"] = prix
    else:
        entree["speedCosts"][0] = prix
    fiche = next(i for i in concept["installations"] if i["id"] == activite["id"])
    monde = couleurs(concept.get("ambiance", {}))["monde"]
    if cle != empreinte(*sources):
        raise ValueError("Le concept ou le plan a changé pendant la préparation de l’aperçu.")
    apercu = dict(schema=1, inputs=cle, core=empreinte(paquet / "Core"), site=site,
                  activity=activite["id"], gateUpgrade=guichet, movement=fiche.get("mouvement", ""),
                  provisional=True, pitch=CAMERA[0], yaw=CAMERA[1], decor=[d for d in plan.get("decor", []) if d["zone"] == 0],
                  ground=monde["sol"], path=monde["chemin"], road=monde["route"], edge=monde["lisiere"])
    # L'assemblage et les couleurs peuvent évoluer sans modifier les fichiers du jeu.
    apercu["source"] = signature(apercu)
    return apercu


def empreinte_lecteur(reperes, jeu=None):
    paquet = paquet_lecteur(jeu)
    sources = empreinte(Path(__file__), Path(unity.__file__), paquet, SOCLE / "ProjectSettings",
                        SOCLE / "Packages/manifest.json", SOCLE / "Assets/UI Toolkit", SOCLE / "Tools/NewTycoon.py",
                        SOCLE / "Tools/Commerce/installer.py", SOCLE / "Tools/Commerce/PlayCommerce.cs", reperes)
    return signature(["fige", sources])[:16] if paquet != SOCLE / unity.PAQUET else sources


def manifeste_lecteur(dossier, cle):
    """Relever le lecteur complet, y compris les DLL chargées depuis le sous-dossier Managed."""
    dedans = ("Contents/Info.plist", "Contents/Frameworks/UnityPlayer.dylib", "Contents/Resources/Data/level0")
    for nom in [f"{EXE}/{q}" for q in dedans] if plateforme.MAC else (EXE, "UnityPlayer.dll", "PremiereMinute_Data/level0"):
        if not (dossier / nom).is_file() or not (dossier / nom).stat().st_size:
            raise ValueError(f"Lecteur incomplet · {nom}")
    sorties = {p.relative_to(dossier).as_posix(): scelles.contenu(p) for p in dossier.rglob("*")
               if p.is_file() and p != dossier / "lecteur.json" and p.suffix.lower() not in (".log", ".tmp")}
    return dict(schema=1, empreinte=cle, sorties=sorties)


def cache_valide(dossier, cle):
    try:
        marqueur = lire(dossier / "lecteur.json")
        return (isinstance(marqueur, dict) and marqueur.get("empreinte") == cle
                and marqueur == manifeste_lecteur(dossier, cle))
    except (OSError, ValueError):
        return False


def compiler(reperes, jeu=None):
    paquet = paquet_lecteur(jeu)
    fige = paquet != SOCLE / unity.PAQUET
    cache = CACHE / COPIE / ("figes" if fige else "mecaniques")
    cache.mkdir(parents=True, exist_ok=True)
    with Verrou(cache):
        cle = empreinte_lecteur(reperes, jeu)
        if paquet != paquet_lecteur(jeu):
            raise ValueError("Le choix du paquet Unity a changé avant la compilation.")
        dossier = cache / f"lecteur-{cle}"
        exe = dossier / EXE
        if cache_valide(dossier, cle):
            return exe, cle
        editeur = unity.editeur()
        journal = cache / "unity.log"
        journal.unlink(missing_ok=True)
        dire("  Compilation du lecteur témoin Windows")
        with tempfile.TemporaryDirectory(prefix="u-" if fige else "compilation-", dir=cache) as temp:
            # Une copie figée neuve ne partage ni le paquet géré du socle, ni ses imports Unity.
            # Les chemins d'import Unity peuvent déjà dépasser 90 caractères sous Windows.
            projet = Path(temp) / "P" if fige else cache / "Projet"
            projet.mkdir(exist_ok=True)
            identite = {"id": "premiere-minute", "titre": "Tycoon · Première minute"}
            if fige:
                shutil.copytree(paquet, projet / unity.PAQUET)
                unity.preparer(identite, projet, mettre_a_jour=False)
                if empreinte(projet / unity.PAQUET) != empreinte(paquet):
                    raise ValueError("La copie du paquet figé diffère du paquet du jeu.")
            else:
                unity.preparer(identite, projet)
            layout = projet / "Assets/TemoinMecaniques/Reperes.json"
            layout.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(reperes, layout)
            if cle != empreinte_lecteur(reperes, jeu):
                raise ValueError("Les sources ont changé pendant leur préparation. Relancer la commande.")

            temporaire = Path(temp) / "Lecteur"
            args = [str(editeur), "-batchmode", "-nographics", "-quit", "-buildTarget", plateforme.CIBLE,
                    "-projectPath", str(projet), "-executeMethod", "MobileTycoon.Park.ParkMechanicsAuthoring.BuildWindows",
                    "-mechanic-output", str(temporaire), "-logFile", str(journal)]
            code = subprocess.run(args, timeout=600, creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0)).returncode
            erreurs, texte = unity._erreurs(journal) if journal.is_file() else ([], "")
            if code or "PREMIERE MINUTE PRETE" not in texte or not (temporaire / EXE).exists():
                raise Refus(f"Compilation du témoin Windows en échec · {journal}", erreurs[:12] or texte.splitlines()[-8:])
            if cle != empreinte_lecteur(reperes, jeu):
                raise ValueError("Les sources ont changé pendant la compilation. Relancer la commande.")
            plateforme.MAC or (temporaire / "Jouer.cmd").write_text(
                '@echo off\nstart "" "%~dp0PremiereMinute.exe" -noaudio -screen-fullscreen 0 -screen-width 486 -screen-height 864\n',
                encoding="ascii",
            )
            ecrire(temporaire / "lecteur.json", manifeste_lecteur(temporaire, cle))
            if dossier.exists():
                ancien = Path(tempfile.mkdtemp(prefix="lecteur-incomplet-", dir=cache))
                dossier.rename(ancien / "Lecteur")
            temporaire.rename(dossier)
        return exe, cle


def jouer(exe, mecanique, *suite, parc=None):
    if mecanique == "parc" and not parc:
        raise ValueError("Instantané du parc manquant.")
    args = ["-park-preview", str(parc.resolve())] if mecanique == "parc" else []
    return [str(plateforme.programme(exe)), "-mechanic", mecanique, *args, *ARGUMENTS_LECTEUR, *map(str, suite)]


def compteurs(objet, champs):
    return isinstance(objet, dict) and all(type(objet.get(k)) is int and objet[k] >= 0 for k in champs)


def instantane_valide(donnees):
    return (isinstance(donnees, dict) and comparaison.texte(donnees.get("inputs"))
            and donnees.get("source") == signature({k: v for k, v in donnees.items() if k != "source"}))


def verifier_achats(r, entree, activite, double, prix, seuls):
    """Relier le débit à la fin effective des travaux et aux ventes de chaque établissement."""
    champs = ("gateSlots", "beforePurchase", "afterPurchase", "upgradeTick", "firstUpgradeSaleTick",
              "gateRevenue", "activityRevenue", "otherRevenue")
    if not all(compteurs(r[n], champs) for n in BRANCHES):
        return ["Débits, niveaux ou ventes par établissement manquants."]
    defauts = []
    base, places, guichet = (r[n] for n in BRANCHES)
    if double and (places["gateSales"], places["completed"]) == (guichet["gateSales"], guichet["completed"]):
        defauts.append("Les deux extensions ont produit les mêmes nombres de billets et de passages.")
    for nom in BRANCHES:
        b = r[nom]
        agrandie = double and nom == "cadence"
        guichets = entree["levels"][entree["openLevel"] - 1 + int(agrandie)]["slots"]
        if b["gateSlots"] != guichets:
            defauts.append(f"{nom} · nombre de guichets étranger au niveau acheté.")
        if (b["beforePurchase"] != base["beforePurchase"] or not prix <= b["beforePurchase"] <= b["gross"]
                or b["beforePurchase"] - b["afterPurchase"] != b["debit"]):
            defauts.append(f"{nom} · solde avant ou après achat incohérent.")
        if (b["gateRevenue"] + b["activityRevenue"] + b["otherRevenue"] != b["gross"]
                or (seuls and b["otherRevenue"] != 0)):
            defauts.append(f"{nom} · les ventes par établissement ne correspondent pas aux recettes.")
        for lieu, nombre, recette, augmente in ((entree, "gateSales", "gateRevenue", agrandie),
                                                 (activite, "completed", "activityRevenue", nom == "capacity")):
            minimum = b[nombre] * lieu["fare"]
            if b[recette] < minimum or (not augmente and lieu["openLevel"] == 1 and b[recette] != minimum):
                defauts.append(f"{nom} · recettes incohérentes pour {lieu['id']}.")
        effet, vente = b["upgradeTick"], b["firstUpgradeSaleTick"]
        if nom == "baseline":
            if effet or vente:
                defauts.append("Le parcours sans achat ne doit pas comporter d’amélioration.")
            continue
        if nom == "cadence" and not double:
            if effet != b["purchaseTick"] or not effet < vente <= b["tick"]:
                defauts.append("L’amélioration de vitesse doit être immédiate et suivie d’une vente.")
            continue
        cible = entree if agrandie else activite
        palier = cible["levels"][cible["openLevel"]]
        if not b["purchaseTick"] + round(palier["workSeconds"] * HZ) <= effet <= b["tick"]:
            defauts.append(f"{nom} · fin des travaux absente ou prématurée.")
        if (double or vente) and not effet + round(palier["seconds"] * HZ) <= vente <= b["tick"]:
            defauts.append(f"{nom} · aucune vente cohérente au nouveau niveau.")
    return defauts


def verifier_mesures_parc(r, donnees):
    """Confronter les ventes et l'effet des deux décisions à l'offre effectivement assemblée."""
    if (r.get("source") != donnees["source"] or r.get("activity") != donnees["activity"]
            or r.get("provisional") is not True or donnees.get("provisional") is not True):
        return ["La preuve ne correspond pas au parc fourni."]
    # Les archives antérieures aux empreintes d'assemblage ne contiennent que la clé des entrées.
    if ("inputs" in donnees or len(donnees["source"]) != 16) and not instantane_valide(donnees):
        return ["L’assemblage ne correspond pas à son empreinte."]
    site = donnees["site"]
    if (not compteurs(r, ("ticksPerSecond", "decisionTick", "warmTicks")) or r["ticksPerSecond"] != HZ
            or r["warmTicks"] != site.get("warmSeconds", 0) * HZ or not 0 < r["decisionTick"] < 60 * HZ):
        return ["Horloge ou instant de décision du parc incohérent."]
    entree = next(i for i in site["facilities"] if i["role"] == "entrance")
    activite = next(i for i in site["facilities"] if i["id"] == donnees["activity"] and i["role"] == "activity")
    niveau = activite["openLevel"]
    avant, apres = activite["levels"][niveau - 1:niveau + 1]
    choix = donnees.get("gateUpgrade", "vitesse")
    if choix not in ("vitesse", "places") or r.get("gateUpgrade") != donnees.get("gateUpgrade"):
        return ["Le choix du guichet diffère de l’instantané joué."]
    double = choix == "places"
    caisse = entree["levels"][entree["openLevel"] - 1]
    suivante = entree["levels"][entree["openLevel"]] if double else None
    prix = suivante["cost"] if double else entree["speedCosts"][0]
    if double and suivante["slots"] <= caisse["slots"]:
        return ["Le prochain palier de billetterie doit ajouter des guichets."]
    temps_guichet = round(caisse["seconds"] * HZ)
    seuls = sum(i["openLevel"] > 0 for i in site["facilities"]) == 2
    deux_tarifs = niveau == entree["openLevel"] == 1 and seuls
    if (site["startingCoins"] != 0 or prix <= 0 or prix != apres["cost"] or apres["slots"] <= avant["slots"]):
        return ["Les deux achats doivent avoir le même prix positif et le palier doit ajouter des places."]
    defauts = []
    champs = ("gross", "debit", "firstGainTick", "cycleStartTick", "cycleEndTick",
              "gateServiceTicks", "gateSales", "slots", "peakRiders")
    for nom in BRANCHES:
        b = r[nom]
        if not compteurs(b, champs) or not comparaison.nombre(b.get("gateRate")) or not b["gateRate"]:
            return [f"{nom} · mesures du parc absentes ou invalides."]
        minimum = b["completed"] * activite["fare"] + b["gateSales"] * entree["fare"]
        if (b["debit"] != (0 if nom == "baseline" else prix) or b["gross"] != b["coins"] + b["debit"]
                or b["gross"] < minimum or (deux_tarifs and nom != "capacity" and not (double and nom == "cadence")
                                          and b["gross"] != minimum)):
            defauts.append(f"{nom} · débit ou solde incohérent avec le prix et les ventes.")
        if (not 0 < b["firstGainTick"] <= r["decisionTick"] or b["firstGainTick"] != r["baseline"]["firstGainTick"]
                or b["firstGainTick"] > b["firstCompletionTick"] or not 0 < b["cycleStartTick"] < b["cycleEndTick"] <= b["tick"]
                or b["firstCompletionTick"] > b["cycleEndTick"] or b["gateSales"] == 0
                or not 0 < b["gateServiceTicks"] < b["tick"] - r["decisionTick"]):
            defauts.append(f"{nom} · chronologie du gain, du guichet ou du cycle incohérente.")
        # Le premier tour achevé peut avoir démarré avant la fin des travaux.
        niveaux = (avant, apres) if nom == "capacity" else (avant,)
        duree = b["cycleEndTick"] - b["cycleStartTick"]
        if not any(duree == round(p["seconds"] * HZ) for p in niveaux):
            defauts.append(f"{nom} · durée du cycle étrangère aux paliers joués.")
        if b["slots"] != niveaux[-1]["slots"] or not 0 < b["peakRiders"] <= b["slots"]:
            defauts.append(f"{nom} · capacité ou occupation incohérente.")
    base, places, guichet = (r[n] for n in BRANCHES)
    if (base["gateServiceTicks"] != temps_guichet or places["gateServiceTicks"] != base["gateServiceTicks"]
            or places["gateRate"] != base["gateRate"]):
        defauts.append("L’achat de places dans l’activité a modifié le service au guichet.")
    if double:
        if guichet["gateServiceTicks"] != round(suivante["seconds"] * HZ):
            defauts.append("La durée du guichet ne correspond pas au nouveau palier.")
    elif guichet["gateServiceTicks"] >= base["gateServiceTicks"] or guichet["gateRate"] < base["gateRate"]:
        defauts.append("La durée du service doit diminuer uniquement après l’achat au guichet.")
    if "gateUpgrade" in donnees:
        defauts.extend(verifier_achats(r, entree, activite, double, prix, seuls))
    return defauts


def verifier_transport(r, branches):
    direction = r.get("rightPerRise")
    if type(direction) not in (int, float) or not abs(direction - .283) < .02:
        return ["Vue attendue vers le haut à droite · 28 pixels à droite pour 100 de montée."]
    if (not compteurs(r, ("openingTick", "openingMoving", "openingWaiting", "openingCoins"))
            or r["openingTick"] != 4 * HZ + 4 or not r["openingMoving"] or not r["openingWaiting"]
            or r["openingCoins"] != 24):
        return ["Premier trajet, file ou solde initial non vérifié dès le lancement."]
    base, cafe = r["baseline"], r["cafe"]
    prix = {"baseline": 0, "capacity": 24, "cadence": 20, "cafe": 12}
    recettes = ("transportRevenue", "cafeRevenue", "cafeSales")
    for nom in branches:
        b = r[nom]
        if (not compteurs(b, recettes) or not all(b[k] for k in recettes)
                or b["coins"] != r["openingCoins"] + b["transportRevenue"] + b["cafeRevenue"] - prix[nom]
                or b["firstCompletionTick"] != base["firstCompletionTick"]
                or (nom != "cafe" and b["cafeRevenue"] != b["cafeSales"])):
            return [f"{nom} · ventes, recettes ou solde incohérents."]
    # Le prix est défini à la commande. Certaines boissons ont déjà été commandées avant l’achat.
    invariants = ("completed", "waiting", "waitingTicks", "transportRevenue", "cafeSales")
    if (any(cafe[k] != base[k] for k in invariants)
            or not base["cafeRevenue"] < cafe["cafeRevenue"] <= 2 * cafe["cafeSales"]):
        return ["Le tarif du café doit accroître sa recette sans modifier les ventes ni les trajets."]
    return []


def verifier_branches(r, mecanique, donnees):
    champs = ("tick", "completed", "waiting", "coins", "firstCompletionTick", "purchaseTick", "waitingTicks")
    branches = BRANCHES if mecanique == "parc" else (*BRANCHES, "cafe")
    if any(not compteurs(r.get(n), champs) or r[n]["tick"] != 60 * HZ for n in branches):
        return ["Toutes les branches doivent durer une minute et fournir leurs mesures."]
    base = r["baseline"]
    decision = r.get("decisionTick") if mecanique == "parc" else base["firstCompletionTick"]
    if type(decision) is not int or not 0 < decision < 60 * HZ:
        return ["Instant de décision absent ou hors de la minute."]
    for nom in branches:
        b = r[nom]
        achat = nom != "baseline"
        if (b.get("purchased") is not achat or b["purchaseTick"] != (decision if achat else 0)
                or not 0 < b["firstCompletionTick"] <= b["tick"] or not b["completed"]
                or b["waiting"] > b["waitingTicks"]):
            return [f"{nom} · achat, attente ou premier passage incohérent."]
        if (mecanique != "parc" and nom in ("capacity", "cadence") and b["completed"] <= base["completed"]
                and b["waitingTicks"] >= base["waitingTicks"]):
            return [f"{nom} · l’achat ne change ni les sorties ni l’attente."]
    if mecanique == "parc":
        try:
            return verifier_mesures_parc(r, donnees)
        except (KeyError, IndexError, StopIteration, TypeError, ValueError, OverflowError):
            return ["Instantané du parc ou mesures incomplets."]
    return verifier_transport(r, branches)


def verifier_rapport(mecanique, sortie, r, donnees=None, code=0):
    """Permet aussi de relire une preuve archivée sans relancer Unity."""
    if not isinstance(r, dict):
        raise Refus(f"Témoin {mecanique}", ["Rapport illisible."])
    defauts = []
    if (code or type(r.get("schema")) is not int or r["schema"] != 1 or r.get("mechanic") != mecanique
            or r.get("passed") is not True or r.get("errors") != []):
        defauts.append(f"Rejeu incomplet ou en échec · code {code}")
        if isinstance(r.get("errors"), list):
            defauts.extend(map(str, r["errors"]))
    controles = r.get("checks")
    if (not isinstance(controles, list) or len(controles) != 2
            or not all(isinstance(c, dict) and c.get("passed") is True and comparaison.texte(c.get("id"))
                       and comparaison.texte(c.get("evidence")) for c in controles)
            or {c["id"] for c in controles} != CONTROLES[mecanique]):
        defauts.append("Les deux épreuves critiques identifiées doivent réussir avec leurs observations.")
    if not compteurs(r, ("movementTick",)) or r["movementTick"] >= 60 * HZ or (mecanique == "parc" and not r["movementTick"]):
        defauts.append("Aucun mouvement observé pendant la première minute.")
    defauts.extend(verifier_branches(r, mecanique, donnees))
    attendues = CAPTURES if mecanique == "parc" else VUES_TRANSPORT
    if r.get("captures") != list(attendues):
        defauts.append("Liste des captures absente ou différente des vues attendues.")
    images = set()
    for nom in attendues:
        image = comparaison.empreinte_vue_portrait(sortie, nom)
        if not image or image in images:
            defauts.append(f"Capture portrait absente, invalide ou dupliquée · {nom}")
        images.add(image)
    if defauts:
        raise Refus(f"Témoin {mecanique} · {sortie / 'joueur.log'}", defauts)
    return r


def verifier_lecteur(exe, mecanique, sortie, parc=None):
    donnees = None
    if mecanique == "parc":
        contenu = scelles.contenu(parc)
        donnees = lire(parc)
        if not instantane_valide(donnees):
            raise Refus("Instantané du parc", ["L’assemblage ne correspond pas à son empreinte."])
    sortie.mkdir()
    journal = sortie / "joueur.log"
    with unity._tour_de_revue():
        code = subprocess.run(jouer(exe, mecanique, "-mechanic-proof", sortie, "-logFile", journal, parc=parc),
                              cwd=exe.parent, timeout=100).returncode
    if mecanique == "parc" and scelles.contenu(parc) != contenu:
        raise Refus("Instantané du parc", ["Le fichier a changé pendant le rejeu."])
    valide = verifier_rapport(mecanique, sortie, lire(sortie / "proof.json", {}), donnees, code)
    if mecanique != "parc":
        from .premiere_image import comparer
        comparer(sortie / "accueil.png", mini=True)
    return valide


def ajouter_arguments(p):
    p.add_argument("jeu", nargs="?", type=Path, help="dossier du jeu créé avec usine nouveau")
    famille = p.add_mutually_exclusive_group()
    famille.add_argument("--mecanique", choices=(*ANCRES, "parc"), help="parc utilise le concept et la carte du jeu avant Blender")
    famille.add_argument("--tout", action="store_true", help="rejouer les trois transports du catalogue")
    p.add_argument("--reperes", type=Path, default=REPERES, help="copie adaptée de reperes.json")
    p.add_argument("--sortie", type=Path, help="nouveau dossier de preuves")
    p.add_argument("--ouvrir", action="store_true", help="ouvrir le lecteur en sourdine après les essais")


def commande(o):
    try:
        if os.name != "nt" and not plateforme.MAC:
            raise ValueError("Le témoin graphique utilise Unity pour Windows ou macOS. Les essais .NET du catalogue fonctionnent sans Unity.")
        jeu = trouver(o.jeu) if o.jeu else None
        if jeu and not (jeu / "Fabrique/demande.json").is_file():
            raise ValueError("Dossier de jeu attendu, avec Fabrique/demande.json.")
        nom = o.mecanique or (depuis_demande(jeu) if jeu and not o.tout else "marina")
        apercu = apercu_parc(jeu) if nom == "parc" else None
        rep = o.reperes.resolve(strict=True)
        verifier_reperes(lire(rep))
        destination = o.sortie.resolve() if o.sortie else None
        if destination and destination.exists():
            raise ValueError("Choisir un nouveau dossier de preuves.")
        exe, cle = compiler(rep, jeu) if apercu else compiler(rep)
        base = jeu / "Fabrique" if jeu else CACHE / COPIE
        sortie = destination or Path(tempfile.mkdtemp(prefix="premiere-minute-", dir=base))
        sortie.mkdir(parents=True, exist_ok=destination is None)
        parc = None
        if apercu:
            parc = sortie / "parc.json"
            ecrire(parc, apercu, compact=True)
            contenu = scelles.contenu(parc)
            dire(f"  {apercu['site']['title']} · volumes et prix provisoires · {parc}")
        defauts, modes = [], {}
        for mode in ANCRES if o.tout else [nom]:
            try:
                rapport = verifier_lecteur(exe, mode, sortie / mode, parc)
                modes[mode] = {"preuve": f"{mode}/proof.json", "reussi": True}
                if apercu:
                    if (contenu != scelles.contenu(parc) or apercu_parc(jeu)["source"] != apercu["source"]
                            or empreinte_lecteur(rep, jeu) != cle):
                        raise ValueError("Le parc a changé entre sa préparation et la vérification.")
                    modes[mode].update(source=apercu["source"], entrees=apercu["inputs"], core=apercu["core"], instantane=parc.name,
                                       contenu=contenu, provisoire=True)
                    for controle in rapport["checks"]:
                        dire(f"  {controle['evidence']}")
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
            if parc and scelles.contenu(parc) != contenu:
                raise ValueError("L’instantané a changé depuis sa vérification.")
            subprocess.Popen(jouer(exe, nom, parc=parc), cwd=exe.parent)
    except (OSError, ValueError, subprocess.TimeoutExpired) as err:
        raise Refus("Première minute", [str(err)]) from err
