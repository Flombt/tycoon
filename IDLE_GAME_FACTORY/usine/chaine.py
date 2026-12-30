"""Le coordinateur : enchaîne les étapes, ne refait que ce qui a changé, s'arrête sur un défaut précis et reprend au même endroit.

Chaque étape déclare ce dont elle dépend. Son empreinte est notée dans Fabrique/etat.json seulement après réussite :
une coupure, un échec ou une fermeture de session ne peuvent donc jamais laisser une étape marquée « faite » à tort."""
import concurrent.futures as cf
import errno
import os
import shutil
import subprocess
import threading
import time
from datetime import datetime
from pathlib import Path

from atelier.traces import GABARIT

from . import carte, conception, economie, modeles, parkings, references, unity
from .premiere_image import REFERENCE as REFERENCE_ACCUEIL
from .commun import JEUX, SOCLE, USINE, Refus, dire, ecrire, empreinte, lire

ICI = Path(__file__).parent
MOTEUR = SOCLE / "Packages/com.flo.mobile-tycoon/Core"

ETAPES = {   # nom : (ce qu'elle garantit, étapes préalables)
    "concept": ("univers cohérent, bâtiments utiles, une nouveauté par zone", ()),
    "carte": ("aucun chevauchement, trajets courts, bâtiments visibles depuis la caméra", ("concept",)),
    "modeles": ("cinq niveaux visibles, places et trajets posés sur le modèle", ("concept",)),
    "sons": ("sons originaux, sans saturation ni claquement", ("concept",)),
    "economie": ("aucun blocage financier sur cinq profils de joueur", ("carte", "modeles")),
    "epreuves": ("personne figé, places libérées, sauvegardes sûres", ("economie",)),
    "compilation": ("projet Unity assemblé et exécutable produit", ("epreuves", "sons", "modeles")),
    "revue": ("gestes, fiches, tailles d'écran, reprise et fluidité dans le vrai jeu", ("compilation",)),
    "livraison": ("jeu Windows final, sans outil de contrôle", ("revue",)),
}


class Production:
    def __init__(self, dossier):
        self.d = Path(dossier).resolve()
        self.f = self.d / "Fabrique"
        self.plume = threading.Lock()          # les étapes parallèles écrivent leur état chacune à leur tour
        self._charger()

    def _charger(self):
        self.etat = lire(self.f / "etat.json", {"etapes": {}})
        self.concept = conception.ouverture(parkings.verser(lire(self.f / "concept.json", {}), self.f))

    # ---------------------------------------------------------------- empreintes
    def cle(self, etape):
        amont = [self.etat["etapes"].get(e, {}).get("cle", "?") for e in ETAPES[etape][1]]
        if etape == "economie" and amont[1] != "?":      # l'équilibre lit les places et les trajets, pas l'apparence
            amont[1] = modeles.places(self.d)
        source = {
            "concept": lambda: [empreinte(self.f / "concept.json", ICI / "conception.py", USINE / "atelier/escales.py", USINE / "atelier/traces.py")] + ([empreinte(self.f / "parking.json")] if self._neuf() else []),
            "carte": lambda: [empreinte(ICI / "carte.py", ICI / "commun.py")] + self._plans(),
            "modeles": lambda: sorted(modeles.attendus(self.concept, self.d).values()),
            "sons": lambda: [empreinte(ICI / "audio.py"), repr(self.concept.get("sons"))],
            "economie": lambda: [empreinte(ICI / "economie.py", ICI / "assemblage.py", USINE / "banc", MOTEUR)] + self._plans(),
            "epreuves": lambda: [empreinte(USINE / "banc", MOTEUR)],
            "compilation": lambda: [empreinte(SOCLE / unity.PAQUET, ICI / "unity.py", SOCLE / "Tools/Commerce/PlayCommerce.cs", SOCLE / "Tools/Commerce/installer.py")]
                + ([empreinte(self.d / "Assets/Jeu/Donnees/Paysage.json", *sorted((self.d / "Assets/Jeu/Paysage").rglob("*.fbx")))] if (self.d / "Assets/Jeu/Donnees/Paysage.json").exists() else []),
            "revue": lambda: [empreinte(ICI / "premiere_image.py", REFERENCE_ACCUEIL)],
            "livraison": lambda: [],
        }[etape]()
        import hashlib
        return hashlib.sha256(repr((etape, amont, source)).encode()).hexdigest()[:16]

    def _neuf(self):
        return bool(self.concept.get("parking")) and parkings.pour(self.concept).neuf

    def _plans(self):
        """un jeu qui garde l'ancien parking n'est pas refait quand la bibliothèque change"""
        return [empreinte(ICI / "parkings")] if self._neuf() else []

    def faite(self, etape):
        e = self.etat["etapes"].get(etape, {})
        return e.get("statut") == "faite" and e.get("cle") == self.cle(etape) and self._present(etape)

    def _present(self, etape):
        if etape == "revue":
            dossier = self.f / "revue"
            return all((dossier / nom).is_file() and (dossier / nom).stat().st_size > 0
                       for nom in ("revue.json", "1-accueil.png", "premiere-image.html", "premiere-image.json"))
        temoin = {"carte": self.f / "carte.json", "economie": self.f / "Site.json", "compilation": self.d / "Builds/Revue/Tycoon.exe",
                  "livraison": self.d / "Builds/Windows/Tycoon.exe", "sons": self.d / "Assets/Jeu/Donnees/Sons.json"}.get(etape)
        return temoin is None or temoin.exists()

    def noter(self, etape, statut, **plus):
        with self.plume:
            self.etat["etapes"][etape] = dict(statut=statut, date=datetime.now().strftime("%d/%m %H:%M"), **plus)
            ecrire(self.f / "etat.json", self.etat)

    # ---------------------------------------------------------------- travail
    def _concept(self):
        conception.exiger(self.concept)
        choix = parkings.figer(self.concept, self.f)
        dire(f"  parking {choix['modele']} ({choix['taille']}) : {', '.join(choix['raisons'])}")
        if not any(i.get("decor3d") == GABARIT for i in self.concept["installations"]) and not list((self.f / "modeles").glob("*.py")):
            dire("  ! aucun modèle propre à ce jeu : modeler au moins l'attraction vedette (references/modeles.md) pour le niveau attendu")
        return dict(zones=len(self.concept["zones"]), batiments=len(self.concept["installations"]))

    def _carte(self):
        k = carte.generer(self.concept)
        ecrire(self.f / "carte.json", k)
        carte.dessin(k, self.f / "carte.svg", self.concept)
        return k["mesures"]

    def _modeles(self):
        r = modeles.construire(self.concept, self.d)
        return dict(modeles=len(r))

    def _sons(self):
        from . import audio  # NumPy est inutile pour le suivi du jeu et les verrous.
        return dict(sons=len(audio.composer(self.concept, self.d)))

    def _economie(self):
        b = economie.equilibrer(self.concept, lire(self.f / "carte.json"), self.f, modeles.places(self.d))
        return {k: b[k] for k in ("duree_h", "premier_achat_s", "zones_min", "attente_max_s", "profils")}

    def _epreuves(self):
        return economie.eprouver(self.f)

    def _compilation(self):
        neuf = not (self.d / "ProjectSettings").exists()
        unity.preparer(self.concept, self.d, not self.etat.get("paquet_fige"))
        compose = neuf and unity.paysage(self.concept, self.d)
        # Contrôler aussi les jeux qui utilisent une copie figée du paquet.
        libelles = references.textes(self.d / unity.PAQUET / "Park")
        if libelles:
            raise Refus("Interface à corriger avant compilation", libelles)
        unity.vue(self.concept, lire(self.f / "carte.json"), self.d)
        t = time.time()
        unity.compiler(self.d, essais=True)
        return dict(secondes=round(time.time() - t), **({"paysage": True} if compose else {}))

    def _revue(self):
        r = unity.reviser(self.d)
        return dict(verifie=r["verifie"], mesures={m["nom"]: round(m["valeur"], 1) for m in r["mesures"]})

    def _livraison(self):
        unity.compiler(self.d, garder=True)
        (self.d / "Jouer.cmd").write_text('@echo off\r\nstart "" "%~dp0Builds\\Windows\\Tycoon.exe" -screen-fullscreen 0 -screen-width 486 -screen-height 864\r\n', encoding="ascii")
        guide(self.d, self.concept, self.etat)
        return dict(executable="Builds/Windows/Tycoon.exe")

    def executer(self, etape):
        if self.faite(etape):
            return
        t = time.time()
        cle = self.cle(etape)
        self.noter(etape, "en cours")
        try:
            mesures = getattr(self, "_" + etape)() or {}
        except Refus as e:
            self.noter(etape, "à corriger", titre=e.titre, defauts=e.defauts[:40])
            raise
        except Exception as e:
            self.noter(etape, "à corriger", titre=type(e).__name__, defauts=[str(e)[:300]])
            raise
        if etape == "concept" or mesures.get("paysage"):
            cle = self.cle(etape)          # le parking puis le paysage de départ viennent d'être figés, ils font partie de l'empreinte
        self.noter(etape, "faite", cle=cle, mesures=mesures, secondes=round(time.time() - t, 1))
        dire(f"{etape:12} {time.time() - t:5.0f} s  {ETAPES[etape][0]}")

    def produire(self, jusque="livraison"):
        from . import lots
        with lots.production(self.d), Verrou(self.f):
            # Un autre lot a pu se terminer depuis la création de cet objet.
            self._charger()
            ordre = list(ETAPES)[:list(ETAPES).index(jusque) + 1]
            self.executer("concept")
            # Carte, modèles et sons n'écrivent jamais les mêmes fichiers : ils avancent ensemble.
            ensemble = [e for e in ("carte", "modeles", "sons") if e in ordre and not self.faite(e)]
            erreurs = []
            with cf.ThreadPoolExecutor(3) as x:
                for a in cf.as_completed([x.submit(self.executer, e) for e in ensemble]):
                    if a.exception():
                        erreurs.append(a.exception())
            if erreurs:
                raise erreurs[0] if len(erreurs) == 1 else Refus("Plusieurs étapes à corriger", [d for e in erreurs for d in (getattr(e, "defauts", None) or [str(e)])])
            for e in ordre:
                if e == "compilation":
                    # La reprise d'une compilation en cache doit aussi relire les preuves.
                    from .qa3d.dossier import exiger_validation
                    from .qa3d.declarer import perimees
                    vieux = perimees(self.d, [i["id"] for i in self.concept["installations"]])
                    if vieux:
                        raise Refus("Déclarations 3D à refaire avec les règles actuelles", [f'python -B -m usine.qa3d declarer "{self.d}" {",".join(vieux)}'])
                    exiger_validation(self.d, self.concept)
                if e not in ("concept", "carte", "modeles", "sons"):
                    self.executer(e)


class Verrou:
    """Exclusion locale entre productions et commandes de modèles d'un même jeu."""

    def __init__(self, dossier):
        self.chemin = Path(dossier) / "production.verrou"

    def __enter__(self):
        # Le système libère le verrou à la fermeture du descripteur, même après
        # une coupure. Garder ce fichier stable pour que tous verrouillent le même objet.
        try:
            mutex = self.chemin.with_suffix(".mutex").open("a+b")
        except OSError as e:
            raise Refus("Verrou de production inaccessible", [str(e)]) from e
        try:
            self._reserver(mutex)
            try:
                self._marquer()
            except OSError as e:
                raise Refus("Témoin de production inaccessible", [str(e)]) from e
        except BaseException:
            mutex.close()
            raise
        self._mutex = mutex
        return self

    def _reserver(self, mutex):
        try:
            if os.name == "nt":
                import msvcrt
                mutex.seek(0)
                msvcrt.locking(mutex.fileno(), msvcrt.LK_NBLCK, 1)
            else:
                import fcntl
                fcntl.flock(mutex, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except OSError as e:
            if e.errno in (errno.EACCES, errno.EAGAIN, errno.EWOULDBLOCK):
                raise Refus("Production déjà en cours", [f"Attendre la fin du travail dans {self.chemin.parent}."]) from e
            raise Refus("Verrou de production indisponible", [str(e)]) from e

    def _marquer(self):
        # Conserver le témoin PID lisible par les versions précédentes. Une seule
        # production peut désormais vérifier et remplacer un témoin abandonné.
        for _ in range(2):
            try:
                with open(self.chemin, "x", encoding="ascii") as f:
                    f.write(str(os.getpid()))
                return
            except FileExistsError:
                qui = self.chemin.read_text(encoding="ascii", errors="ignore").strip()
                pid = int(qui) if qui.isdigit() and len(qui) <= 10 else 0
                if 0 < pid <= 0xffffffff and vivant(pid):
                    raise Refus("Production déjà en cours", [f"Le programme {qui} travaille sur ce jeu : attendre qu'il finisse."])
                self.chemin.unlink(missing_ok=True)
        raise Refus("Production déjà en cours", [str(self.chemin)])

    def __exit__(self, *_):
        try:
            self.chemin.unlink(missing_ok=True)
        finally:
            self._mutex.close()


def vivant(pid):
    if os.name != "nt":
        try:
            os.kill(pid, 0)
            return True
        except PermissionError:
            return True
        except (ProcessLookupError, OverflowError):
            return False
    r = subprocess.run(["tasklist", "/FI", f"PID eq {pid}", "/FO", "CSV", "/NH"], capture_output=True, text=True, errors="replace").stdout
    return f'"{pid}"' in r and "python" in r.lower()


# -------------------------------------------------------------------- dossiers
def nouveau(identifiant, demande, ou=None):
    if not conception.identifiant(identifiant):
        raise Refus("Identifiant invalide", ["minuscules, chiffres et tirets, 48 caractères au plus"])
    d = Path(ou or JEUX) / identifiant
    if (d / "Fabrique/concept.json").exists():
        raise Refus("Ce jeu existe déjà", [f"Reprendre avec : python -m usine produire \"{d}\""])
    (d / "Fabrique").mkdir(parents=True, exist_ok=True)
    ecrire(d / "Fabrique/demande.json", dict(demande=demande, date=datetime.now().strftime("%d/%m/%Y %H:%M")))
    return d


def trouver(nom):
    """dossier complet, ou simple nom d'un jeu de Futurs_jeux ; sans nom, la production la plus récente"""
    if nom:
        for d in (Path(nom), JEUX / nom):
            if (d / "Fabrique").is_dir():
                return d.resolve()
        raise Refus("Jeu introuvable", [f"{nom} : aucun dossier Fabrique. Jeux connus : " + (", ".join(p.name for p in connus()) or "aucun")])
    tous = sorted(connus(), key=lambda p: (p / "Fabrique").stat().st_mtime, reverse=True)
    if not tous:
        raise Refus("Aucune production", ["Commencer par : python -m usine nouveau <identifiant> \"<demande>\""])
    return tous[0]


def connus():
    return [p for p in JEUX.iterdir() if (p / "Fabrique").is_dir()] if JEUX.exists() else []


def resume(p, livrer=False):
    """l'état tient en quelques lignes : c'est tout ce qu'une nouvelle conversation doit lire"""
    L = [f"{p.concept.get('titre') or p.d.name} · {p.d}"]
    if not p.concept:
        L.append("  concept à écrire dans Fabrique/concept.json (demande dans Fabrique/demande.json)")
        return "\n".join(L)
    suite = None
    for e in ETAPES:
        q = p.etat["etapes"].get(e, {})
        ok = suite is None and p.faite(e)
        if not ok and suite is None:
            suite = e
        L.append(f"  {'✓' if ok else '·'} {e:12} " + (q.get("date", "date inconnue") if ok else q.get("titre", "à refaire" if q.get("statut") == "faite" else "à faire")))
        if not ok and q.get("defauts"):
            L += ["      - " + x for x in q["defauts"][:8]]
    if livrer or suite is None:
        from . import lots, preuves
        erreurs = lots.blocages(p.d) + preuves.verifier(p.d)
        if erreurs:
            raise Refus("Dossier de livraison à vérifier", erreurs)
    L.append("  terminé : " + str(p.d / "Jouer.cmd") if suite is None else f"  suite : python -m usine produire \"{p.d}\"")
    return "\n".join(L)


def guide(dossier, concept, etat):
    r = etat["etapes"].get("revue", {}).get("mesures", {})
    b = etat["etapes"].get("economie", {}).get("mesures", {})
    (dossier / "START_HERE.md").write_text(f"""# {concept['titre']}

{concept['univers']}

- Jouer : double-clic sur `Jouer.cmd` (Windows, portrait 486 × 864).
- Modifier : changer `Fabrique/concept.json`, puis lancer `python -m usine produire "{dossier.as_posix()}"` depuis `IDLE_GAME_FACTORY`. Seules les étapes concernées sont refaites.
- Modèles éditables : `Fabrique/Blender/*.blend`. Un modèle propre à ce jeu s'écrit dans `Fabrique/modeles/*.py`.
- `Site.json`, `Vue.json`, la scène et les maillages sont générés : ne pas les corriger à la main.
- Sauvegardes : dossier de l'application, deux profils séparés (partie et essai).

## Vérifié dans le jeu compilé

""" + "\n".join("- " + x for x in r.get("verifie", [])) + "\n" + "\n".join(f"- {k} : {v}" for k, v in r.get("mesures", {}).items()) + f"""

Progression complète calculée : {b.get('duree_h', '?')} h pour un joueur actif.

## Non vérifié

- Aucun essai sur téléphone, aucun APK (à demander explicitement).
- L'intérêt du jeu dans la durée se juge en jouant.
""", encoding="utf-8")
