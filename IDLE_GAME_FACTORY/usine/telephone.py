"""Copie locale de diagnostic et analyse d'une trace fournie. Ni SDK ni contact avec un appareil."""
from hashlib import sha256
from pathlib import Path
import json
import math
import os
import re
import shutil
import tempfile

from .commun import SOCLE, Refus, ecrire, lire
from .unity import PAQUET


def _exiger(ok, detail):
    if not ok:
        raise Refus("Contrôle téléphone", [detail])


def _rythme(delais):
    # Rang le plus proche par excès. Ne jamais agréger des moyennes de FPS.
    if not delais:
        return None
    d = sorted(delais)
    n = len(d)

    def rang(p):
        return d[math.ceil(n * p / 100) - 1] / 1000

    return dict(images=n, fps=round(n * 1_000_000 / sum(d), 3),
                p50_ms=rang(50), p95_ms=rang(95), p99_ms=rang(99), max_ms=d[-1] / 1000,
                plus_33_ms=sum(x * 30 > 1_000_000 for x in d), plus_100_ms=sum(x > 100_000 for x in d))


def _entier(s, maximum, champ):
    _exiger(re.fullmatch(r"[0-9]{1,16}", s) and int(s) <= maximum, f"Valeur invalide · {champ}")
    return int(s)


def analyser(trace, projet):
    """Analyse hors ligne du format écrit par ParkPhoneProbe, origine non attestée."""
    trace = Path(trace)
    _exiger(trace.is_file() and 0 < trace.stat().st_size <= 16 * 1024**2, "Trace absente, vide ou trop volumineuse.")
    brut = trace.read_bytes()
    try:
        lignes = brut.decode("utf-8-sig").replace("\r\n", "\n").removesuffix("\n").split("\n")
    except UnicodeError as exc:
        raise Refus("Contrôle téléphone", ["Trace illisible, UTF-8 attendu."]) from exc
    _exiger(4 <= len(lignes) <= 600 * 120 + 2 + 3, "Nombre de mesures impossible ou trace tronquée.")
    entete = lignes[0].split(";")
    _exiger(len(entete) == 8 and entete[0] == "parc-1" and entete[1] in ("android", "synthetique"),
            "Format ou origine de la trace inconnus.")
    _, source, cle, application, version, x, y, api = entete
    _exiger(re.fullmatch("[a-f0-9]{64}", cle) and cle == projet["empreinte"]
            and application == projet["application"] + ".diagnostic" and version == projet["version"],
            "Le relevé ne correspond pas à cette copie du jeu, à son identifiant ou à sa version.")
    x, y, api = _entier(x, 16384, "largeur"), _entier(y, 16384, "hauteur"), _entier(api, 999, "API")
    _exiger(0 < x < y and api >= projet["sdk_min"], "Portrait ou niveau d’API incohérent.")
    _exiger(lignes[1] == "us;tick;visiteurs;thermique;memoire_mio", "Colonnes de la sonde inconnues.")
    _exiger(lignes[-1] in ("fin;termine", "fin;thermique"), "Trace incomplète ou interrompue.")
    fin = lignes[-1].split(";")[1]
    ecarts, thermiques, premiere, derniere = [], [], [], []
    precedent = tick0 = avant = arret = None
    manque = visiteurs_max = memoire_max = 0
    secondes_avec_public = set()
    for numero, ligne in enumerate(lignes[2:-1], 3):
        valeurs = ligne.split(";")
        _exiger(len(valeurs) == 5, f"Nombre de valeurs incorrect · ligne {numero}")
        t, tick, visiteurs, statut, memoire = valeurs
        t = _entier(t, 602_000_000, "temps")
        tick = _entier(tick, 10**15, "pas de jeu")
        visiteurs = _entier(visiteurs, 10**6, "visiteurs")
        statut = -1 if statut == "-1" else _entier(statut, 6, "état thermique")
        memoire = _entier(memoire, 1_048_576, "mémoire")
        _exiger(api >= 29 or statut == -1, "État thermique impossible avec cette API.")
        if statut == -1:
            manque += 1
        else:
            thermiques.append(statut)
        if statut >= 3 and arret is None:
            arret = t
        if visiteurs:
            secondes_avec_public.add(t // 1_000_000)
        visiteurs_max = max(visiteurs_max, visiteurs)
        memoire_max = max(memoire_max, memoire)
        if precedent is None:
            _exiger(t == 0, "Mesure initiale à zéro absente.")
            tick0 = tick
        else:
            delta = t - precedent
            # À vitesse normale ParkGame.Update borne delta à 100 ms. Le reliquat
            # d'un pas et les arrondis flottants ne peuvent produire 5 pas.
            _exiger(0 < delta <= 2_000_000 and precedent < 600_000_000 and 0 <= tick - avant <= 4,
                    f"Horloge, interruption ou pas de jeu incohérents · ligne {numero}")
            ecarts.append(delta)
            if t <= 60_000_000:
                premiere.append(delta)
        precedent, avant = t, tick
    _exiger((fin == "thermique" and arret == t) or (fin == "termine" and arret is None and t >= 600_000_000),
            "Durée de dix minutes ou motif de fin incohérent avec le relevé.")
    # Un arrêt thermique précoce doit rester visible même avant l'arrivée des premiers clients.
    if fin == "termine":
        _exiger(tick0 < tick and len(secondes_avec_public) >= 300 and max(secondes_avec_public) >= 540,
                "Parc immobile ou présence de visiteurs insuffisante pour caractériser la charge.")
    if t >= 60_000_000:
        reste = 60_000_000
        for delta in reversed(ecarts):
            if delta > reste:
                break
            derniere.append(delta)
            reste -= delta
    debut = _rythme(premiere) if t >= 60_000_000 else None
    fin_rythme = _rythme(derniere)
    alertes = []
    if source == "synthetique":
        alertes.append("Témoin synthétique. Aucune conclusion sur un appareil.")
    if arret is not None:
        alertes.append("Arrêt thermique. Ne pas poursuivre la charge.")
    if manque:
        alertes.append("Lecture thermique indisponible sur tout ou partie du relevé.")
    if debut and fin_rythme and fin_rythme["p95_ms"] > 1.2 * debut["p95_ms"]:
        alertes.append("95e centile dégradé de plus de 20 % entre les deux minutes.")
    if fin == "termine" and tick - tick0 < t / 1e6 * 30 * .95:
        alertes.append("La simulation a perdu plus de 5 % de ses pas attendus.")
    if fin == "termine" and tick - tick0 > t / 1e6 * 30 * 1.05:
        alertes.append("Simulation plus rapide que la vitesse normale.")
    return dict(schema=1, source=source, appareil_verifie=False, empreinte=cle, trace=sha256(brut).hexdigest(),
                format=[x, y], api=api, fin=fin, duree_s=t / 1e6, images=len(ecarts),
                rythme=_rythme(ecarts), premiere_minute=debut, derniere_minute=fin_rythme,
                thermique=dict(maximum=max(thermiques, default=None), lignes_inconnues=manque,
                               arret_s=None if arret is None else arret / 1e6),
                pas=tick - tick0, visiteurs_max=visiteurs_max, memoire_max_mio=memoire_max or None, alertes=alertes)

# Seules les entrées de la chaîne Parc sont admises dans une copie jetable.
# Le pont commercial, les profils, les journaux, les sorties et les caches restent à part.
ENTREES = {
    Path("Assets/Jeu"): ".asset .fbx .json .mat .png .unity .wav .meta",
    Path("Assets/UI Toolkit"): ".meta .tss .uss",
    PAQUET: ".asmdef .cs .java .json .meta .properties .shader .uss .xml",
    Path("ProjectSettings"): ".asset .json .txt",
}
# Deux illustrations embarquées par le paquet commun. Un autre PNG ou une
# image remplacée dans la copie ne fait pas partie des entrées du diagnostic.
OFFRES = {PAQUET / "Park/Commerce/Resources/TycoonCommerce/Offers" / nom
          for nom in ("bus.png", "flight.png")}
PARAMETRES = Path("ProjectSettings/ProjectSettings.asset")
SITE = Path("Assets/Jeu/Donnees/Site.json")
MARQUE = Path("Assets/Resources/ParkDiagnostic.txt")


def _simple(chemin):
    _exiger(not chemin.is_symlink() and not getattr(chemin, "is_junction", lambda: False)(),
            "Lien ou jonction dans les entrées du diagnostic.")


def _inventaire(d):
    for dossier in ("Assets", "Packages"):
        _simple(d / dossier)
    for relatif, types in ENTREES.items():
        base = d / relatif
        _simple(base)
        _exiger(base.is_dir(), f"Dossier Unity absent · {relatif.as_posix()}")
        for dossier, sous_dossiers, noms in os.walk(base, onerror=_inaccessible):
            for nom in sous_dossiers + noms:
                _simple(Path(dossier) / nom)
            for nom in noms:
                fichier = Path(dossier) / nom
                chemin = fichier.relative_to(d)
                autorise = fichier.suffix.lower() in types.split()
                if chemin in OFFRES:
                    reference = SOCLE / chemin
                    autorise = (reference.is_file() and fichier.is_file()
                                and fichier.stat().st_size == reference.stat().st_size
                                and fichier.read_bytes() == reference.read_bytes())
                _exiger(autorise and fichier.is_file(),
                        "Fichier hors du modèle généré. Examiner le projet avant toute copie.")
                yield chemin
    for autre in ("Assets/Jeu.meta", "Assets/UI Toolkit.meta", "Packages/manifest.json", "Packages/packages-lock.json"):
        _simple(d / autre)
        if (d / autre).is_file():
            yield Path(autre)


def _inaccessible(exc):
    raise Refus("Contrôle téléphone", ["Arborescence incomplète ou illisible."]) from exc


def _empreinte(d, copie=None):
    lignes = []
    for chemin in sorted(_inventaire(d), key=lambda x: x.as_posix()):
        source = d / chemin
        with source.open("rb") as f:
            h = sha256()
            for bloc in iter(lambda: f.read(1024 * 1024), b""):
                h.update(bloc)
        nom = chemin.as_posix()
        _exiger(not any(c in nom for c in "\t\r\n\\"), "Chemin incompatible avec le manifeste.")
        lignes.append(h.hexdigest() + "\t" + nom + "\n")
        if copie:
            cible = copie / chemin
            cible.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(source, cible)
    manifeste = "".join(lignes).encode("utf-8")
    if copie:
        (copie / "Entrees.sha256").write_bytes(manifeste)
    return sha256(manifeste).hexdigest()


def _valeur(texte, champ, section=None):
    # Lecture limitée aux scalaires produits par cette version de Unity.
    if section:
        titre = f"  {section}:\n"
        _exiger(texte.count(titre) == 1, f"Section absente ou répétée · {section}")
        texte = re.split(r"(?m)^  \S", texte.split(titre, 1)[1], maxsplit=1)[0]
    prefixe = "    " if section else "  "
    valeurs = re.findall(r"(?m)^" + prefixe + re.escape(champ) + r":[ \t]*(.*)$", texte)
    _exiger(len(valeurs) == 1, f"Paramètre absent ou répété · {champ}")
    s = valeurs[0].strip()
    if s.startswith('"'):
        try:
            s = json.loads(s)
        except ValueError as exc:
            raise Refus("Contrôle téléphone", [f"Paramètre illisible · {champ}"]) from exc
    return s


def _icones(texte):
    blocs = re.split(r"(?m)^  - m_BuildTarget: ", texte)[1:]
    return any(b.startswith("Android\n") and re.search(r"guid: (?!0{32})[0-9a-f]{32}\b",
               re.split(r"(?m)^  \S", b, maxsplit=1)[0]) for b in blocs)


def examiner(dossier):
    d = Path(dossier).resolve()
    for nom in (PARAMETRES, SITE, "Packages/manifest.json", "Assets/Jeu/Scene/Parc.unity",
                "Fabrique/Site.json", "Fabrique/concept.json", "ProjectSettings/ProjectVersion.txt"):
        _exiger((d / nom).is_file(), f"Projet à assembler · {nom}")
    cle = _empreinte(d)
    s = (d / PARAMETRES).read_text("utf-8-sig")
    application = _valeur(s, "Android", "applicationIdentifier")
    _exiger(re.fullmatch(r"[a-zA-Z][a-zA-Z0-9_]*(\.[a-zA-Z][a-zA-Z0-9_]*)+", application)
            and not application.endswith(".diagnostic"), "Identifiant Android invalide ou déjà réservé au diagnostic.")
    version = _valeur(s, "bundleVersion")
    _exiger(re.fullmatch(r"[a-zA-Z0-9][a-zA-Z0-9._+-]{0,63}", version), "Version absente ou non prise en charge.")

    def nombre(champ):
        return _entier(_valeur(s, champ), 2_147_483_647, champ)

    code = nombre("AndroidBundleVersionCode")
    mini, cible = nombre("AndroidMinSdkVersion"), nombre("AndroidTargetSdkVersion")
    arm64 = bool(nombre("AndroidTargetArchitectures") & 2)
    portrait = nombre("defaultScreenOrientation") == 0
    il2cpp = _valeur(s, "Android", "scriptingBackend") == "1"
    blocages, remarques = [], []
    concept, site = lire(d / "Fabrique/concept.json"), lire(d / SITE)
    _exiger(isinstance(concept, dict) and isinstance(site, dict) and isinstance(concept.get("id"), str)
            and concept["id"] and concept.get("titre"), "Concept ou site illisible.")
    moteur = d / PAQUET
    auteur = moteur / "Editor/ParkAuthoring.cs"
    jeu = moteur / "Park/ParkGame.cs"
    if (not (moteur / "Park/ParkPhoneProbe.cs").is_file() or not (moteur / "Editor/ParkPhoneInputs.cs").is_file()
            or not auteur.is_file() or "ProducePhoneDiagnostic" not in auteur.read_text("utf-8-sig")
            or not jeu.is_file() or "AddComponent<ParkPhoneProbe>()" not in jeu.read_text("utf-8-sig")):
        blocages.append("Le paquet embarqué ne contient pas la sonde et son point d’entrée. Vérifier la révision du jeu.")
    if (site.get("id") != concept["id"] or site.get("title") != concept["titre"]
            or _valeur(s, "productName") != concept["titre"]
            or (d / SITE).read_bytes() != (d / "Fabrique/Site.json").read_bytes()):
        blocages.append("Le titre, le site assemblé ou le concept divergent. Refaire le montage du jeu.")
    if nombre("overrideDefaultApplicationIdentifier") != 1 or application == "com.flo.tycoon.framework":
        blocages.append("Renseigner une identité propre à ce projet.")
    elif application != "com.flo.tycoon." + concept["id"].replace("-", "_"):
        remarques.append("Identité personnalisée. Vérifier que l’identifiant appartient à ce jeu.")
    if not (arm64 and portrait and il2cpp):
        blocages.append("Le profil de diagnostic attend portrait fixe, ARM64 et IL2CPP.")
    if code <= 0 or mini <= 0 or (cible and cible < mini):
        blocages.append("Code de version ou niveaux d’API incohérents.")
    if nombre("androidUseCustomKeystore") or re.search(
            r"(?mi)^  \w*(?:secret|keystorename|keyaliasname|password|netlibkey|updatekey):[ \t]*(?!\"\"[ \t]*$)\S", s):
        blocages.append("Configuration privée ou de signature détectée. Utiliser une copie de développement neutre.")
    if re.search(r"\b(?:TYCOON_PLAY|PARK_PHONE_DIAGNOSTIC|PARK_REVIEW)\b", s):
        blocages.append("Retirer les symboles de commerce ou de test permanents de la copie de développement.")
    manifeste = lire(d / "Packages/manifest.json")
    deps = manifeste.get("dependencies") if isinstance(manifeste, dict) else None
    if not isinstance(deps, dict) or not deps or set(manifeste) != {"dependencies"} or any(
            not k.startswith("com.unity.") or not isinstance(v, str) or not re.fullmatch(r"[\w.+-]+", v)
            for k, v in deps.items()):
        blocages.append("Dépendances externes ou personnalisées à vérifier avant la copie.")
    icone = _icones(s)
    if not icone:
        remarques.append("Aucune référence d’icône Android dédiée. Prévoir et vérifier les variantes avant distribution.")
    if not cible:
        remarques.append("API cible automatique. Relever le niveau effectif sur la machine de compilation.")
    return dict(schema=1, application=application, version=version, code=code, empreinte=cle,
                portrait=portrait, arm64=arm64, il2cpp=il2cpp, sdk_min=mini, sdk_cible=cible,
                icone_referencee=icone, blocages=blocages, remarques=remarques,
                copie_possible=not blocages, appareil_verifie=False, distribution_verifiee=False)

def copier(dossier, destination, projet):
    """Dossier neuf, sans historique. Le marqueur est créé après vérification des octets."""
    source = Path(dossier).resolve()
    cible = Path(destination).resolve()
    _exiger(projet["copie_possible"], "Le projet présente des blocages pour une copie.")
    _exiger(not cible.exists() and not Path(destination).is_symlink() and source not in cible.parents
            and cible.parent.is_dir(), "Choisir un nouveau dossier hors du jeu dans un répertoire existant.")
    with tempfile.TemporaryDirectory(dir=cible.parent, prefix="diagnostic-") as temp:
        stage = Path(temp) / "projet"
        _exiger(_empreinte(source, stage) == projet["empreinte"] == _empreinte(stage)
                and examiner(source) == projet, "Projet modifié pendant la préparation de la copie.")
        # Évite de rendre la méthode de compilation accessible dans le projet de travail.
        (stage / MARQUE).parent.mkdir(parents=True, exist_ok=True)
        (stage / MARQUE).write_text(projet["empreinte"] + "\n", encoding="ascii")
        (stage / "Diagnostic.txt").write_text(projet["application"] + ".diagnostic\n", encoding="ascii")
        _exiger(not cible.exists(), "Le dossier de diagnostic existe déjà.")
        stage.rename(cible)
    return cible


def verifier_copie(cible, projet):
    cible = Path(cible)
    cle = projet["empreinte"]
    _exiger((cible / MARQUE).read_text("ascii").strip() == cle
            and (cible / "Diagnostic.txt").read_text("ascii").strip() == projet["application"] + ".diagnostic"
            and sha256((cible / "Entrees.sha256").read_bytes()).hexdigest() == cle == _empreinte(cible),
            "La copie de diagnostic a été modifiée. Recréer un dossier neuf.")


def diagnostiquer(dossier, *, trace=None, copie=None):
    """Conserver les relevés séparément. Un contrôle seul ne remplace jamais une mesure."""
    d = Path(dossier)
    racine = d / "Fabrique/telephone"
    projet = examiner(d)
    ecrire(racine / "preparation.json", projet)
    if projet["blocages"]:
        raise Refus("Préparation du diagnostic", projet["blocages"])
    if copie:
        copier(d, copie, projet)
        verifier_copie(copie, projet)
    mesures = None
    if trace:
        mesures = analyser(trace, projet)
        ecrire(racine / ("mesures-" + mesures["trace"] + ".json"), mesures)
    return projet, mesures
