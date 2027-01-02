"""Plan de travail et contrôle local des profils. Aucune invocation de modèle."""
import json
from pathlib import Path, PureWindowsPath
import re

RACINE = Path(__file__).resolve().parents[2]
GUIDE = "IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/equipe.md"
LECTEURS = {"qa-capitalisation", "qa-exploration", "qa-parking", "qa-cycles", "regard-exterieur", "performance", "livraison", "coherence-depot", "revue-commit", "revue-push", "suivi-publication"}

# Les chemins abrégés sont développés une fois. Pas de priorité implicite entre intervenants.
PREFIXES = {"u": "IDLE_GAME_FACTORY/usine", "a": "IDLE_GAME_FACTORY/atelier",
            "f": "IDLE_GAME_FACTORY", "t": "MOBILE_TYCOON_FRAMEWORK/Tools",
            "p": "MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon",
            "v": "MOBILE_TYCOON_FRAMEWORK/Assets/Tycoon"}
SOURCES = {
    "qa-eau-visuelle": "f/validation/maritime/eau_blender.py f/validation/maritime/lancer_eau.py f/validation/maritime/VuesEau.cs",
    "qa-navigation": "f/validation/maritime/navigation.py",
    "qa-integration-unity": "KIT_BILLETTERIE/Sources/ControleUnity.cs KIT_RESTAURATION/Sources/ControleUnity.cs "
                            "f/validation/unity/ControleImport.cs f/validation/unity/ContactMaillage.cs f/validation/unity/lancer.py f/validation/parkings/EssaiParkings.cs f/validation/parkings/lancer.py",
    "reproduction-jeu": "f/validation/unity/RejeuParc.cs",
    "qa-geometrie": "u/qa3d/geometrie.py f/validation/qa3d/comparer_imports.py",
    "qa-collisions": "u/qa3d/collisions.py",
    "qa-compatibilite": "u/qa3d/compatibilite.py",
    "qa-vision": "u/qa3d/vues.py u/premiere_image.py u/direction.py u/regard.py",
    "qa-chef": "u/qa3d/chef.py",
    "concepteur": "u/conception.py u/premier_jeu.py f/exemples/*.json Futurs_jeux/*/Fabrique/concept.json",
    "direction-artistique": "a/themes.py a/communs.py a/facades.py a/offices.py u/maquettes.py u/previsualisation.py v/DemoArt/** p/Runtime/VisualTheme.cs p/Park/ParkPanorama.cs "
                            "p/Park/Shaders/ParkGlass.shader p/Park/Shaders/ParkPalette.shader p/Park/Shaders/ParkWater.shader",
    "evenements": "a/escales.py a/heliport.py Integrations/Snowlift/Heliport/**",
    "audio-jeu": "u/audio.py p/Park/ParkLoudness.cs p/Park/ParkSound.cs",
    "modeleur": "KIT_BILLETTERIE/Sources/*.py KIT_RESTAURATION/Sources/*.py "
                "KIT_PAYSAGE/Sources/** a/reperes_mecaniques.py a/habitants.py Futurs_jeux/*/Fabrique/modeles/*.py f/exemples/modeles/*.py "
                 "a/noyau/** a/finition.py a/batir.py a/gabarits.py a/traces.py a/attractions.py u/modeles.py u/aide_atelier.py",
    "terrain-parking": "f/exemples/paysages/*.json Futurs_jeux/*/Fabrique/Paysage.json "
                       "u/carte.py u/parking.py u/parkings/** a/grand_parking.py a/parkings3d.py p/Park/ParkGround.cs p/Park/ParkArrival.cs "
                       "p/Park/Shaders/ParkGround.shader p/Park/Shaders/ParkMarks.shader p/Park/Shaders/ParkLandscape.shader "
                       "p/Park/Landscape/LandscapeLand.cs p/Park/Landscape/LandscapePlan.cs p/Park/Landscape/LandscapeSpec.cs p/Park/Landscape/LandscapeMark.cs "
                       "p/Park/Landscape/ParkScenery.cs KIT_PAYSAGE/Configurations/** KIT_PAYSAGE/installer.py KIT_PAYSAGE/compositions.py",
    "flux-visiteurs": "p/Core/Mechanics/** p/Core/Course.cs p/Core/Crowd.cs p/Core/Geometry.cs p/Core/Network.cs p/Core/ParkSession.Paths.cs "
                      "p/Core/ParkSession.Traffic.cs p/Core/ParkSession.Visitors.cs p/Runtime/RoadPath.cs",
    "animation-visiteurs": "p/Park/ParkCrowd.cs p/Park/ParkAudience.cs p/Park/Shaders/ParkCrowd.shader p/Runtime/VisitorVisual.cs p/Park/ParkMeshes.cs "
                          "Integrations/Snowlift/Visiteurs/Blender/**",
    "simulation-economie": "u/economie.py p/Core/ParkSession.Economy.cs p/Runtime/TycoonSession.cs "
                           "p/Runtime/FixedStepper.cs f/validation/commerce/equilibre.py",
    "commerce-retour": "p/Core/GuestWallet.cs p/Core/ParkSession.Commerce.cs p/Park/Commerce/StoreServices.cs "
                       "t/Commerce/PlayCommerce.cs t/Commerce/installer.py t/Commerce/serveur/service.py t/Commerce/serveur/requirements.txt",
    "sauvegardes": "p/Core/ParkState.cs p/Core/RevisionStore.cs p/Runtime/SiteArchive.cs",
    "interface-son": "p/Park/Mechanics/** p/Park/ParkHud*.cs p/Runtime/TycoonHud.cs p/Runtime/Weather/** "
                     "p/Runtime/WorldGestures.cs p/Runtime/TycoonCamera.cs p/Park/Interface/** p/Park/Commerce/Trade*.cs "
                     "p/Park/Commerce/Resources/** v/UI/** MOBILE_TYCOON_FRAMEWORK/Assets/UI?Toolkit/**",
    "integration-unity": "u/premiere_minute.py u/assemblage.py u/unity.py u/paysage.py u/poste.py u/essai.py p/Park/ParkCatalog.cs p/Park/ParkGame.cs "
                         "p/Park/ParkGeometry.cs p/Park/ParkWorld.cs p/Runtime/SiteDefinition.cs p/Runtime/TycoonGame.cs "
                         "p/Runtime/TycoonWorld.cs p/Editor/** p/Core/ParkSpec.cs p/Core/*.asmdef p/Park/*.asmdef "
                         "p/Core/Notifications/** u/telephone.py p/Park/ParkPhoneProbe.cs "
                         "p/Runtime/*.asmdef t/NewTycoon.py t/Build-Windows.ps1 v/Editor/DemoAuthoring.cs "
                         "v/Editor/TycoonBuild.cs Integrations/Snowlift/appliquer.py Integrations/Snowlift/Visiteurs/appliquer.py "
                         "Integrations/Snowlift/Notifications/appliquer.py Integrations/Snowlift/Notifications/EssaiAndroid.cs "
                         "Integrations/Snowlift/Notifications/verifier_android.py Integrations/Snowlift/Notifications/Telephone/**",
    "qualite-tests": "u/comparaison.py u/planche_premiere_partie.py f/validation/premier-prompt/** f/validation/mecaniques/** "
                     "f/banc/** f/validation/premiere-partie/Cycles/** f/validation/**/test_*.py f/validation/equipe/controle_*.py "
                     "f/validation/notifications/ReminderPolicyTest.java "
                     "u/controle.py u/references.py u/preuves.py u/demarche.py u/coherence.py "
                     "f/validation/unity/verifier_archive_windows.py p/Park/ParkReview.cs p/Park/ParkReview.Works.cs p/Park/ParkReview.Districts.cs p/Park/ParkReview.Opening.cs p/Park/WalkClearance.cs p/Park/Landscape/LandscapeReview.cs v/Tests/** "
                     "v/Editor/TycoonChecks.cs t/Commerce/test_*.py t/Commerce/serveur/test_*.py "
                     ".github/workflows/controle-kit.yml",
    "pilote": "u/qa3d/__init__.py u/qa3d/__main__.py u/qa3d/analyser.py u/qa3d/dossier.py u/qa3d/declarer.py p/Core/ParkSession.cs f/defauts.json u/__init__.py u/__main__.py u/commun.py u/chaine.py u/skills.py u/equipe.py u/lots.py u/garde_git.py u/audit.py u/scelles.py u/repository.py u/repository_policy.py u/repository_learning.py Futurs_jeux/*/Fabrique/audit.json",
}
# Android release overlay: each source follows the specialist who owns its responsibility.
PREFIXES["r"] = "Integrations/Snowlift/AndroidRelease"
SOURCES["direction-artistique"] += " r/GenererIdentite.py f/validation/premiere-partie/composer_chargement.py"
SOURCES["commerce-retour"] += " r/Overlay/Assets/Snowlift/Commerce/**"
SOURCES["sauvegardes"] += " r/Overlay/Assets/Snowlift/Persistence/** r/Overlay/Assets/Plugins/Android/**"
SOURCES["interface-son"] += " r/Overlay/Assets/Snowlift/UI/** r/Overlay/Assets/Snowlift/Presentation/**"
SOURCES["simulation-economie"] += " r/Overlay/Assets/Snowlift/Simulation/**"
SOURCES["integration-unity"] += " r/appliquer.py r/Overlay/Assets/Snowlift/Editor/** r/Overlay/Assets/Snowlift/Snowlift.asmdef r/Overlay/Assets/Snowlift/StationEntrance.cs"
SOURCES["qualite-tests"] += " r/Verifier-AAB.py r/Verifier-Sources.py r/Controles/** r/Overlay/Assets/Snowlift/Tests/**"
SOURCES["integration-unity"] += " Integrations/Snowlift/Circulation/appliquer.py"
SOURCES["qualite-tests"] += " Integrations/Snowlift/Circulation/Verifier-Sources.py Integrations/Snowlift/Circulation/CirculationChecks.cs"
SOURCES["integration-unity"] += " Integrations/Snowlift/HorsLigne/appliquer.py"
SOURCES["qualite-tests"] += " Integrations/Snowlift/HorsLigne/Verifier-Sources.py Integrations/Snowlift/HorsLigne/RewardChecks.cs Integrations/Snowlift/HorsLigne/PacingChecks.cs"
SOURCES["integration-unity"] += " Integrations/Snowlift/OffresPremium/appliquer.py"
SOURCES["interface-son"] += " Integrations/Snowlift/OffresPremium/Overlay/**"
SOURCES["qualite-tests"] += " Integrations/Snowlift/Interface30/BusUnlockChecks.cs Integrations/Snowlift/FlightDeckTests/** Integrations/Snowlift/RaccordOffice/OfficeWalkwayTests.cs Integrations/Snowlift/RaccordOffice/SchoolJunctionTests.cs"
SOURCES["integration-unity"] += " Integrations/Snowlift/Interface30/appliquer.py Integrations/Snowlift/Interface30/Lancer-Version-Test.ps1 Integrations/Snowlift/Interface30/Overlay/** Integrations/Snowlift/RaccordOffice/appliquer.py"
SOURCES["direction-artistique"] += " Integrations/Snowlift/IdentiteVisuelle/Sources/dessins.py Integrations/Snowlift/IdentiteVisuelle/Sources/exporter.py Integrations/Snowlift/IdentiteVisuelle/Sources/rendre-svg.cjs"
SOURCES["modeleur"] += " Integrations/Snowlift/IdentiteVisuelle/Sources/fauteuil.py"
SOURCES["qualite-tests"] += " Integrations/Snowlift/IdentiteVisuelle/Sources/verifier.py"
ROLES = (set(SOURCES) - {"pilote"}) | LECTEURS
PROFILS_CIBLES = {"revue-commit", "revue-push", "suivi-publication", "qa-eau-visuelle", "qa-navigation"}

# Chaque étape automatique a un responsable et un contrôle croisé.
ETAPES = {
    "concept": ("concepteur", "direction-artistique"),
    "carte": ("terrain-parking", "flux-visiteurs"),
    "modeles": ("modeleur", "animation-visiteurs"),
    "sons": ("audio-jeu", "interface-son"),
    "economie": ("simulation-economie", "commerce-retour"),
    "epreuves": ("qualite-tests", "sauvegardes"),
    "compilation": ("integration-unity", "performance"),
    "paysage": ("terrain-parking", "regard-exterieur"),
    "revue": ("regard-exterieur", "qualite-tests"),
    "livraison": ("livraison", "integration-unity"),
}

CONTROLES_3D = (
    ("Mesures sur copie", "qa-geometrie qa-collisions qa-compatibilite"),
    ("Lecture des vues et des zooms", "qa-vision"),
    ("Confrontation des preuves", "qa-chef"),
)

PHASES = (
    ("Cadrage et état du projet", "concepteur direction-artistique integration-unity"),
    ("Plan, progression et reprise", "terrain-parking simulation-economie sauvegardes"),
    ("Visite thématique et paysage sonore", "evenements audio-jeu"),
    ("Attractions, circulation et transactions", "modeleur flux-visiteurs commerce-retour"),
    *CONTROLES_3D,
    ("Mouvement, écrans et gestes", "animation-visiteurs interface-son"),
    ("Préparation du scénario reproductible", "reproduction-jeu qualite-tests"),
    ("Assemblage et contrôle dans le moteur", "integration-unity qa-integration-unity"),
    ("Contrôle des quartiers, des accès et des départs", "qa-exploration qa-parking qa-cycles"),
    ("Revue sur la même version", "regard-exterieur performance"),
    ("Prévention pour les prochains jeux", "qa-capitalisation"),
    ("Contrôle des pièces livrées", "coherence-depot livraison"),
)
MISSIONS = {
    "jeu": PHASES,
    "premiere-minute": (("Cycle de gestion et témoin", "concepteur flux-visiteurs integration-unity"),
                       ("Contrôle de la première décision", "reproduction-jeu qualite-tests regard-exterieur")),
    "capitalisation": (("Cause et témoin", "reproduction-jeu qualite-tests"),
                       ("Contrôle de la prévention", "qa-capitalisation")),
    "exploration": (("Quartiers et lointains", "concepteur terrain-parking direction-artistique"),
                    ("Cadre et gestes", "integration-unity interface-son"),
                    ("Contrôle du déplacement et de la molette", "qa-exploration performance")),
    "accueil": (("Choix du site et de la famille", "concepteur terrain-parking direction-artistique"),
                ("Portique et trajets", "modeleur flux-visiteurs"),
                ("Raccords, circulation et accueil au premier niveau", "qa-collisions qa-exploration qa-parking qualite-tests")),
    "parking": (("Choix du plan, de la taille et de l’emprise", "concepteur terrain-parking"),
                ("Modèles, trajets et priorités", "modeleur flux-visiteurs"),
                ("Plans, progression et contacts", "qa-parking qa-collisions"),
                ("Import et trajets dans le moteur", "qa-integration-unity qualite-tests")),
    "cycles": (("Embarquement et reprise", "flux-visiteurs sauvegardes simulation-economie"),
               ("Jauges et mouvement", "interface-son animation-visiteurs"),
               ("Cas plein et partiel", "reproduction-jeu qualite-tests"), ("Relecture des traces", "qa-cycles")),
    "qa3d": CONTROLES_3D,
    "eau": (("Surfaces et lecture des images", "qa-eau-visuelle qa-vision"),
            ("Contrôle dans le moteur", "qa-integration-unity")),
    "maritime": (("Quais, itinéraires et scénario de navigation", "terrain-parking reproduction-jeu"),
                 ("Eau et trajets des bateaux", "qa-eau-visuelle qa-navigation"),
                 ("Revue dans Unity sur la même version", "qa-integration-unity qa-vision qa-chef")),
    "qa-unity": (("Scénario rejouable", "reproduction-jeu"),
                 ("Vérification dans le moteur", "qa-integration-unity")),
    "reproduction": (("État de départ et premier écart", "reproduction-jeu qualite-tests"),),
    "son": (("Sources et gestes", "audio-jeu interface-son"), ("Retour de pause", "qualite-tests")),
    "evenement": (("Décor et accès", "direction-artistique terrain-parking"),
                  ("Visite, offre et récompense", "evenements interface-son commerce-retour"),
                  ("Vue et refus de l’offre", "regard-exterieur qualite-tests")),
    "depot": (("Conflits et contrôles", "coherence-depot qualite-tests"), ("Relecture", "livraison")),
    "commit": (("Conflits et contenu indexé", "coherence-depot revue-commit suivi-publication"),),
    "push": (("Révisions et destination", "coherence-depot revue-push suivi-publication"),),
    "publication": (("Conflits et index", "coherence-depot revue-commit"),
                    ("Preuves et branche", "qualite-tests revue-push"),
                    ("Tâches et preuve distante", "suivi-publication")),
    "car": (("Accès, passagers et réservation", "terrain-parking commerce-retour flux-visiteurs"),
            ("Repères du moteur et scénario rejouable", "animation-visiteurs integration-unity reproduction-jeu"),
            ("Contacts et charge à la descente", "qa-integration-unity qualite-tests performance")),
    "flux": (("Entrée et réservation", "terrain-parking flux-visiteurs"),
             ("Trajet observé et régression", "animation-visiteurs reproduction-jeu qualite-tests"), ("Charge", "performance")),
    "commerce": (("Valeur et persistance", "simulation-economie sauvegardes"),
                 ("Transaction et écran", "commerce-retour interface-son"), ("Double crédit", "qualite-tests")),
    "modele": (("Gabarit et ancrages", "direction-artistique animation-visiteurs"),
               ("Source du bâtiment", "modeleur"), *CONTROLES_3D, ("Planche rendue", "regard-exterieur"),
               ("Cas jouable et contrôle du modèle importé", "reproduction-jeu qa-integration-unity")),
    "interface": (("Écran et test du geste", "interface-son qualite-tests"), ("Capture", "regard-exterieur")),
    "reprise": (("État et version", "sauvegardes integration-unity"), ("Récupération", "qualite-tests")),
    "livraison": (("Dossier et vérifications", "integration-unity qualite-tests"),
                  ("Mesures et premier regard", "performance regard-exterieur"), ("Avis final", "coherence-depot livraison")),
}


def plan(mission, places):
    if places < 1:
        raise ValueError("Nombre de places positif requis")
    for but, noms in MISSIONS[mission]:
        actifs = noms.split()
        for debut in range(0, len(actifs), places):
            yield but, actifs[debut:debut + places]


def motif(glob):
    debut, reste = glob.replace("?", " ").split("/", 1)
    chemin = PREFIXES.get(debut, debut) + "/" + reste
    return re.compile(re.escape(chemin).replace(r"\*\*", ".*").replace(r"\*", "[^/]*"), re.I)


PREFIXES["alpes"] = "Integrations/Snowlift/Economie"
SOURCES["interface-son"] += " alpes/Overlay/UI/** alpes/Android/UI/**"
SOURCES["animation-visiteurs"] += " alpes/Overlay/Presentation/**"
SOURCES["simulation-economie"] += " alpes/Overlay/Data/** alpes/Overlay/Simulation/** alpes/Android/Simulation/** alpes/Overlay/DomainLayout.cs"
SOURCES["sauvegardes"] += " alpes/Overlay/Persistence/** alpes/Android/Persistence/**"
SOURCES["integration-unity"] += " alpes/appliquer.py alpes/Overlay/Editor/**"
SOURCES["qualite-tests"] += " alpes/Tests/** alpes/Overlay/Tests/**"

# Les intégrations du guide conservent les mêmes responsabilités que le projet Unity.
PREFIXES["guide"] = "Integrations/Snowlift/GuideV*"
SOURCES["commerce-retour"] += " guide/Sources/Commerce/**"
SOURCES["simulation-economie"] += " guide/Sources/Data/** guide/Sources/Simulation/**"
SOURCES["sauvegardes"] += " guide/Sources/Persistence/**"
SOURCES["animation-visiteurs"] += " guide/Sources/Presentation/**"
SOURCES["interface-son"] += " guide/Sources/UI/**"
SOURCES["integration-unity"] += " guide/appliquer.py guide/Sources/Editor/** guide/Sources/StationEntrance.cs"
SOURCES["qualite-tests"] += " guide/Sources/Tests/** guide/Tests/**"

REGLES = [(nom, motif(glob)) for nom, chemins in SOURCES.items() for glob in chemins.split()]


def responsable(chemin):
    p = PureWindowsPath(chemin)
    if p.anchor or ".." in p.parts or not p.name or any(c in str(p) for c in ":*?"):
        raise ValueError(f"Chemin de source relatif attendu · {chemin}")
    cible = p.as_posix()
    cibles = [nom for nom, regle in REGLES if regle.fullmatch(cible)]
    if len(cibles) != 1:
        raise ValueError(f"Attribution à arbitrer · {chemin} · {', '.join(cibles) or 'aucun responsable'}")
    return cibles[0]


def repartir(chemins):
    vus = set()
    for chemin in chemins:
        cle = PureWindowsPath(chemin)
        if cle in vus:
            raise ValueError(f"Fichier attribué deux fois · {chemin}")
        vus.add(cle)
        yield responsable(chemin), chemin


def profil(racine, nom):
    """En-tête YAML volontairement limité aux trois champs utilisés ici."""
    brut = (racine / ".claude/agents" / (nom + ".md")).read_text(encoding="utf-8-sig")
    m = re.fullmatch(r"---\nname: ([a-z-]+)\ndescription: ([^\n]+)\ntools: ([^\n]+)\n---\n\n(.+)", brut, re.S)
    if not m or m[1] != nom or ": " in m[2] or " #" in m[2] or not m[2][0].isalpha():
        raise ValueError(f"En-tête Claude invalide · {nom}")
    outils = "Read, Glob" if nom == "regard-exterieur" else "Read, Glob, Grep"
    if nom not in LECTEURS:
        outils += ", Edit, Write"
    if m[3] != outils:
        raise ValueError(f"Outils inattendus · {nom}")
    corps = m[4].strip()
    if not all(s in corps for s in ("Périmètre", "Preuve", "Ne lance", "aucune écriture" if nom in LECTEURS else "fichiers attribués")):
        raise ValueError(f"Contrat incomplet · {nom}")
    if '"""' in corps or "\\" in corps or re.search(r"python -m usine (produire|modeles|controle)\b", corps):
        raise ValueError(f"Consigne incompatible ou commande réservée au pilote · {nom}")
    return {"name": nom, "description": m[2], "developer_instructions": corps}


def toml(meta):
    texte = (f'# Généré depuis .claude/agents/{meta["name"]}.md\n'
             f'name = "{meta["name"]}"\n'
             f'description = {json.dumps(meta["description"], ensure_ascii=False)}\n'
             f'developer_instructions = """\n{meta["developer_instructions"]}"""\n')
    try:
        import tomllib
    except ImportError:  # Python 3.10, la comparaison exacte reste obligatoire.
        return texte
    if tomllib.loads(texte) != meta:
        raise ValueError(f'Profil TOML invalide · {meta["name"]}')
    return texte


def profils(racine):
    return {racine / ".codex/agents" / (n + ".toml"): toml(profil(racine, n)) for n in sorted(ROLES)}


def depot():
    # L'atelier local assemble son kit depuis depot/. Le clone public est autonome.
    source = RACINE / "IDLE_GAME_FACTORY/depot"
    return source if (source / ".claude/agents").is_dir() else RACINE


def verifier(racine, etapes, guide=None):
    erreurs = []
    def exiger(ok, message):
        if not ok:
            erreurs.append(message)
    exiger(tuple(etapes) == tuple(ETAPES), "Étapes de production non couvertes ou réordonnées")
    for nom, (a, b) in ETAPES.items():
        exiger(a != b and {a, b} <= ROLES, f"Contrôle croisé absent · {nom}")
    for mission in MISSIONS:
        couverts = {n for _, groupe in plan(mission, 3) for n in groupe}
        exiger(len(couverts) >= 2 and couverts <= ROLES and (mission != "jeu" or couverts == ROLES - PROFILS_CIBLES), f"Mission incomplète · {mission}")
    exiger({n for m in MISSIONS for _, g in plan(m, 3) for n in g} == ROLES,
           "Profil sans mission ou mission sans profil")
    racine = Path(racine)
    from . import coherence
    erreurs.extend(coherence.verifier(racine))
    try:
        texte = (guide or racine / GUIDE).read_text(encoding="utf-8")
        for nom in sorted(ROLES):
            exiger(f"`{nom}`" in texte, f"Profil oublié dans le guide · {nom}")
        for p, attendu in profils(racine).items():
            exiger(p.is_file() and p.read_text(encoding="utf-8") == attendu, f"Profil Codex absent ou divergent · {p.name}")
        for p in ("AGENTS.md", "CLAUDE.md", "MEMOIRE.md"):
            exiger(GUIDE in (racine / p).read_text(encoding="utf-8"), f"Accès à l’équipe absent · {p}")
    except (OSError, ValueError) as e:
        erreurs.append(str(e))
    return erreurs


def inventaire(racine):
    """Aucune écriture ni inspection des jeux privés ou des caches Unity."""
    chemins = []
    for dossier in ("f/usine", "f/validation", "f/banc", "f/atelier", "f/exemples",
                    "MOBILE_TYCOON_FRAMEWORK/Assets", "t", "p", "Integrations/Snowlift",
                    "KIT_BILLETTERIE/Sources", "KIT_RESTAURATION/Sources", "KIT_PAYSAGE"):
        debut, _, reste = dossier.partition("/")
        for p in (racine / PREFIXES.get(debut, debut) / reste).rglob("*"):
            donnees = p.suffix.lower() == ".json" and (dossier == "f/exemples" or p.parent == racine / "KIT_PAYSAGE/Configurations")
            if not donnees and p.suffix.lower() not in {".cs", ".java", ".py", ".ps1", ".asmdef", ".csproj", ".uss", ".uxml", ".shader", ".tss"}:
                continue
            if set(p.relative_to(racine).parts) & {"obj", "bin", "__pycache__", ".venv", "Library"}:
                continue
            if p.parent == racine / PREFIXES["u"] and p.name in {"publier.py", "publier_bugs.py"}:
                continue
            chemins.append(p.relative_to(racine).as_posix())
    return sorted(chemins)


def prevention(fiches):
    """Le registre doit conduire à un skill réel et à un responsable du plan."""
    lieux = (RACINE / "IDLE_GAME_FACTORY/.agents/skills", depot() / ".claude/skills")
    skills = {p.parent.name for dossier in lieux for p in dossier.glob("*/SKILL.md")}
    erreurs, vus = [], set()
    for i, fiche in enumerate(fiches, 1):
        champs = ("vu", "origine", "cause", "prevention", "controle", "skill", "agent")
        if not isinstance(fiche, dict) or any(not isinstance(fiche.get(k), str) or not fiche[k].strip() for k in champs):
            erreurs.append(f"Prévention incomplète · fiche {i}")
            continue
        cle = tuple(" ".join(fiche[k].casefold().split()) for k in ("vu", "cause"))
        if cle in vus:
            erreurs.append(f"Défaut déjà recensé · {fiche['vu']}")
        vus.add(cle)
        if fiche["skill"] not in skills:
            erreurs.append(f"Skill inconnu · fiche {i} · {fiche['skill']}")
        if "repere" in fiche and "source" not in fiche:
            erreurs.append(f"Repère sans source · fiche {i}")
        if "source" in fiche:
            chemin = fiche["source"]
            try:
                attendu = responsable(chemin)
                # Le pilote garde seul ses écritures. Une fiche de prévention
                # sur ses sources désigne un lecteur indépendant de ces outils.
                permis = ("coherence-depot", "qa-capitalisation") if attendu == "pilote" else (attendu,)
                if not (RACINE / chemin).is_file() or fiche["agent"] not in permis:
                    erreurs.append(f"Source ou attribution incohérente · fiche {i} · {chemin} · attendu {' ou '.join(permis)}")
                elif "repere" in fiche:
                    # Un nom entier et stable résiste aux changements de lignes.
                    # La revue indépendante vérifie le sens de la référence.
                    repere = fiche["repere"]
                    if (not isinstance(repere, str) or not repere.isidentifier()
                            or not re.search(rf"\b{re.escape(repere)}\b", (RACINE / chemin).read_text(encoding="utf-8-sig"))):
                        erreurs.append(f"Repère absent ou invalide · fiche {i} · {chemin} · {repere}")
            except (OSError, TypeError, ValueError):
                erreurs.append(f"Source invalide · fiche {i}")
        if fiche["agent"] not in ROLES:
            erreurs.append(f"Agent inconnu · fiche {i} · {fiche['agent']}")
    return erreurs if vus else erreurs + ["Aucun cas de prévention exploitable"]


def controle():
    from .chaine import ETAPES as reel
    erreurs = verifier(depot(), reel, RACINE / GUIDE)
    registre = RACINE / "IDLE_GAME_FACTORY/defauts.json"
    erreurs.extend(prevention(json.loads(registre.read_text(encoding="utf-8"))["defauts"]))
    if depot() != RACINE:  # Vérifier aussi les profils actifs dans l’atelier local.
        from . import coherence
        erreurs.extend(coherence.verifier(RACINE))
        for nom in sorted(ROLES):
            for sous_dossier, extension in ((".codex", ".toml"), (".claude", ".md")):
                chemin = Path(sous_dossier) / "agents" / (nom + extension)
                if not (RACINE / chemin).is_file() or (RACINE / chemin).read_bytes() != (depot() / chemin).read_bytes():
                    erreurs.append(f"Profil local à synchroniser · {chemin}")
    for chemin in inventaire(RACINE):
        try:
            responsable(chemin)
        except ValueError as e:
            erreurs.append(str(e))
    return erreurs


def commande(options):
    from .commun import Refus, dire
    try:
        if options.synchroniser:
            contenus = profils(depot())
            for p, contenu in contenus.items():
                if p.exists() and not p.read_text(encoding="utf-8").startswith(contenu.splitlines()[0] + "\n"):
                    raise ValueError(f"Profil personnalisé à arbitrer avant synchronisation · {p.name}")
            for p, contenu in contenus.items():
                if p.exists() and p.read_text(encoding="utf-8") == contenu:
                    continue
                p.parent.mkdir(parents=True, exist_ok=True)
                p.write_text(contenu, encoding="utf-8", newline="\n")
            dire("Profils Codex régénérés depuis les fiches Claude. Relire les changements avant publication.")
            return
        erreurs = controle()
        if erreurs:
            raise Refus("Équipe incomplète", erreurs)
        lots = list(repartir(options.fichiers))
        phases = list(plan(options.mission, options.places))
    except (ValueError, OSError) as exc:
        raise Refus("Équipe à vérifier", [str(exc)]) from exc
    dire(f"{len(ROLES)} spécialités · {len(ETAPES)} étapes · {len(inventaire(RACINE))} sources attribuées")
    dire("Plan indicatif. Le pilote délègue selon les places disponibles. Aucun agent lancé par cette commande.")
    if lots:
        for nom, fichier in lots:
            dire(f"  {nom} · {fichier}")
    else:
        for i, (but, noms) in enumerate(phases, 1):
            dire(f"  {i}. {but} · {', '.join(noms)}")
