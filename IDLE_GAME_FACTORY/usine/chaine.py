"""Le coordinateur : enchaîne les étapes, ne refait que ce qui a changé, s'arrête sur un défaut précis et reprend au même endroit.

Chaque étape déclare ce dont elle dépend. Son empreinte est notée dans Fabrique/etat.json seulement après réussite :
une coupure, un échec ou une fermeture de session ne peuvent donc jamais laisser une étape marquée « faite » à tort."""
import concurrent.futures as cf
import errno
import json
import os
import shutil
import subprocess
import threading
import time
from datetime import datetime
from pathlib import Path

from atelier.traces import GABARIT

from . import carte, conception, demarche, direction, economie, modeles, parkings, paysage, references, regard, repository, repository_learning, scelles, unity
from .premiere_image import REFERENCE as REFERENCE_ACCUEIL
from .commun import JEUX, USINE, Refus, dire, ecrire, empreinte, lire

ICI = Path(__file__).parent

ETAPES = {   # nom : (ce qu'elle garantit, étapes préalables)
    "concept": ("univers cohérent, bâtiments utiles, une nouveauté par zone", ()),
    "carte": ("aucun chevauchement, trajets courts, bâtiments visibles depuis la caméra", ("concept",)),
    "modeles": ("cinq niveaux visibles, places et trajets posés sur le modèle", ("concept",)),
    "sons": ("sons originaux, sans saturation ni claquement", ("concept",)),
    "economie": ("progression gratuite simulée sur les profils de joueur", ("carte", "modeles")),
    "epreuves": ("personne figé, places libérées, sauvegardes sûres", ("economie",)),
    "compilation": ("projet Unity assemblé et exécutable produit", ("epreuves", "sons", "modeles")),
    "paysage": ("scénario commun.json joué au zoom large, recette réglée pour ce jeu", ("compilation",)),
    "revue": ("gestes, fiches, tailles d'écran, reprise et fluidité dans le vrai jeu", ("compilation",)),
    "livraison": ("jeu Windows final, sans outil de contrôle", ("paysage", "revue")),
}


class Production:
    def __init__(self, dossier):
        self.d = Path(dossier).resolve()
        self.f = self.d / "Fabrique"
        self.plume = threading.Lock()          # les étapes parallèles écrivent leur état chacune à leur tour
        self._charger()

    def _charger(self):
        try:
            self.etat = lire(self.f / "etat.json", {"etapes": {}})
            self.concept = parkings.verser(lire(self.f / "concept.json", {}), self.f)
        except json.JSONDecodeError as e:
            raise Refus("JSON illisible dans Fabrique", [f"Vérifier etat.json, concept.json et parking.json · {e}"]) from e
        if not isinstance(self.etat, dict) or not isinstance(self.etat.get("etapes"), dict):
            raise Refus("État de fabrication illisible", ["Le champ etapes de Fabrique/etat.json doit être un objet."])
        if not isinstance(self.concept, dict):
            raise Refus("Concept invalide", ["Fabrique/concept.json doit contenir un objet."])
        self.concept = conception.ouverture(self.concept)

    # ---------------------------------------------------------------- empreintes
    def cle(self, etape):
        amont = []
        fige = self.etat.get("paquet_fige", False)
        for e in ETAPES[etape][1]:
            # La validation du concept précède toujours ces étapes. Leurs clés
            # suivent leurs propres entrées : un changement de prix ne régénère
            # ni la carte, ni les modèles, ni les fichiers audio.
            if e == "concept" and etape in ("carte", "modeles", "sons"):
                continue
            if fige and e == "paysage":      # un ancien jeu garde ses preuves d'origine
                continue
            precedent = self.etat["etapes"].get(e, {})
            # La simulation consomme les places et les trajets, pas les détails de surface.
            if etape == "economie" and e == "modeles" and precedent.get("cle", "?") != "?":
                amont.append(modeles.places(self.d))
                continue
            amont.append((precedent.get("cle", "?"), sorted(precedent.get("sorties", {}).items())))
        moteur = unity.paquet_jeu(self.d, fige) / "Core"
        source = {
            "concept": lambda: [empreinte(self.f / "concept.json", ICI / "conception.py", USINE / "atelier/escales.py",
                                          USINE / "atelier/traces.py", USINE / "atelier/themes.py",
                                          USINE / "atelier/noyau/palette.py", ICI / "parkings/selection.py")] + ([empreinte(self.f / "parking.json")] if self._neuf() else []),
            "carte": lambda: [empreinte(ICI / "carte.py", ICI / "commun.py", ICI / "parking.py",
                                       USINE / "atelier/themes.py"), carte.entrees(self.concept)] + self._plans(),
            "modeles": lambda: sorted(modeles.attendus(self.concept, self.d).items()) + [
                self.concept.get("ambiance"), empreinte(ICI / "modeles.py", ICI / "unity.py")],
            "sons": lambda: [empreinte(ICI / "audio.py"), self.concept.get("id"),
                             self.concept.get("ambiance", {}).get("palette"), self.concept.get("sons")],
            "economie": lambda: [empreinte(ICI / "economie.py", ICI / "assemblage.py", *economie.sources_banc(moteur)),
                                 self.concept] + self._plans(),
            "epreuves": lambda: [empreinte(*economie.sources_banc(moteur), ICI / "preuves.py")],
            "compilation": lambda: unity.sources_compilation(self.d, fige),
            "paysage": lambda: [empreinte(ICI / "paysage.py"), paysage.sources()],
            "revue": lambda: [empreinte(ICI / "preuves.py", ICI / "comparaison.py",
                                         ICI / "maquettes.py", ICI / "previsualisation.py",
                                         ICI / "direction.py", ICI / "premiere_image.py", REFERENCE_ACCUEIL),
                              direction.signature(self.f)] + ([] if fige else [repository.signature_commerce()]),
            "livraison": lambda: [] if fige else [empreinte(ICI / "regard.py"), regard.signature(self.f)],
        }[etape]()
        import hashlib
        return hashlib.sha256(repr((etape, amont, source)).encode()).hexdigest()[:16]

    def _neuf(self):
        # La clé est demandée AVANT la validation du concept. Ne pas construire
        # de parking à partir de valeurs que le concepteur devra peut-être corriger.
        p = self.concept.get("parking")
        if not isinstance(p, dict):
            return False
        choix = p.get("choix") or p
        return isinstance(choix, dict) and choix.get("modele", "classique") != "classique"

    def _plans(self):
        """un jeu qui garde l'ancien parking n'est pas refait quand la bibliothèque change"""
        return [empreinte(ICI / "parkings")] if self._neuf() else []

    def faite(self, etape):
        if etape == "paysage" and self.etat.get("paquet_fige"):
            return True
        e = self.etat["etapes"].get(etape, {})
        return e.get("statut") == "faite" and e.get("cle") == self.cle(etape) and self._present(etape)

    def sorties(self, etape):
        return scelles.relever(self.d, etape)

    def _present(self, etape):
        attendues = self.etat["etapes"].get(etape, {}).get("sorties")
        if etape in ("epreuves", "livraison") and not self.etat.get("paquet_fige"):
            # Le rapport approfondi reste distinct du cache normal des sept scénarios.
            if economie.reprise_circulation(self.f):
                return False
        if etape == "revue":
            dossier = self.f / "revue"
            for nom in ("revue.json", "1-accueil.png", "premiere-image.html", "premiere-image.json"):
                fichier = dossier / nom
                if not fichier.is_file() or not fichier.stat().st_size:
                    return False
        try:
            return bool(attendues) and attendues == self.sorties(etape)
        except OSError:
            return False

    def noter(self, etape, statut, **plus):
        with self.plume:
            self.etat["etapes"][etape] = dict(statut=statut, date=datetime.now().strftime("%d/%m %H:%M"), **plus)
            ecrire(self.f / "etat.json", self.etat)
            # Conserver aussi les tentatives en échec, qu'une reprise réussie
            # remplace dans etat.json. Ce journal reste dans le jeu local.
            ligne = dict(etape=etape, statut=statut, date=datetime.now().astimezone().isoformat(),
                         **{k: v for k, v in plus.items() if k != "sorties" and k != "mesures"})
            with (self.f / "historique.jsonl").open("a+b") as flux:
                # Une coupure peut laisser la dernière ligne incomplète. Préserver
                # cette ligne sans perdre le premier événement de la reprise.
                if flux.seek(0, 2):
                    flux.seek(-1, 2)
                    if flux.read(1) != b"\n":
                        flux.write(b"\n")
                flux.write((json.dumps(ligne, ensure_ascii=False) + "\n").encode("utf-8"))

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
        # Préparer la recette artistique dès le plan ; conserver toute retouche
        # existante. La validation en jeu reste à faire après compilation.
        if not (self.d / "ProjectSettings").exists():
            unity.amorcer_paysage(self.concept, self.d)
        return k["mesures"]

    def _modeles(self):
        r = modeles.construire(self.concept, self.d)
        if not modeles.a_jour(self.concept, self.d):
            raise Refus("Registre Blender incomplet", ["Vérifier les modèles et les textures avant la simulation."])
        unity.verifier_mouvements(self.concept, self.d)
        return dict(modeles=len(r))

    def _sons(self):
        from . import audio  # NumPy est inutile pour le suivi du jeu et les verrous.
        return dict(sons=len(audio.composer(self.concept, self.d)))

    def _economie(self):
        b = economie.equilibrer(self.concept, lire(self.f / "carte.json"), self.f, modeles.places(self.d))
        return {k: b[k] for k in ("duree_h", "premier_achat_s", "zones_min", "attente_max_s", "profils")}

    def _epreuves(self):
        from .preuves import verifier_promenades, verifier_sorties
        mesures = economie.eprouver(self.f)
        site = lire(self.f / "Site.json")
        erreurs = verifier_sorties(site, mesures, self.etat.get("paquet_fige"))
        if erreurs:
            raise Refus("Sorties de groupe à reprendre", erreurs)
        erreurs = verifier_promenades(site, mesures, self.etat.get("paquet_fige"), self.concept)
        if erreurs:
            raise Refus("Circulation à reprendre", erreurs)
        return mesures

    def _compilation(self):
        if not (self.d / "ProjectSettings").exists():
            unity.amorcer_paysage(self.concept, self.d)
        unity.preparer(self.concept, self.d, not self.etat.get("paquet_fige"))
        compose = unity.paysage(self.concept, self.d, neuf=False)
        # Contrôler aussi les jeux qui utilisent une copie figée du paquet.
        libelles = references.textes(self.d / unity.PAQUET / "Park")
        if libelles:
            raise Refus("Interface à corriger avant compilation", libelles)
        unity.vue(self.concept, lire(self.f / "carte.json"), self.d)
        t = time.time()
        unity.compiler(self.d, essais=True)
        return dict(secondes=round(time.time() - t), **({"paysage": True} if compose else {}))

    def _paysage(self):
        return paysage.jouer(self.d, self.concept)

    def _revue(self):
        from .preuves import confronter_ouverture, lire_masques, revue_complete, verifier_captures
        r = unity.reviser(self.d)
        if not revue_complete(r):
            raise Refus("Revue partielle ou sans mesures", ["Recompiler le lecteur de revue et rejouer le parcours complet."])
        brutes = {m["nom"]: m["valeur"] for m in r["mesures"]}
        mesures = {k: round(v, 1) for k, v in brutes.items()}
        minute = lire(self.f / "equilibre.json", {}).get("premiere_minute")
        site, fige = lire(self.f / "Site.json", {}), self.etat.get("paquet_fige")
        erreurs = confronter_ouverture(minute, mesures, fige, site)
        if erreurs:
            raise Refus("Ouverture différente de la simulation", erreurs)
        erreurs = verifier_captures(self.d, site, brutes, fige)
        if erreurs:
            raise Refus("Vues de revue à reprendre", erreurs)
        if not fige and (masques := lire_masques(brutes)):
            dire("  5-guichet · employés à examiner derrière les cadrans · " + ", ".join(masques))
        from . import previsualisation
        previsualisation.mesurer(self, fige=fige)
        direction.mesurer(self, brutes, fige=fige)
        return dict(verifie=r["verifie"], mesures=mesures)

    def _livraison(self):
        if not self.etat.get("paquet_fige"):
            if economie.reprise_circulation(self.f):
                raise Refus("Circulation à reprendre", ["Rejouer les trente cas avant livraison."])
            demarche.exiger(self, *ETAPES)
            repository.exiger(self, "livraison")
            repository_learning.exiger(self)
            regard.exiger(self.d)      # un défaut visible bloque, quels que soient les autres résultats
        unity.compiler(self.d, garder=True)
        (self.d / "Jouer.cmd").write_text('@echo off\r\nstart "" "%~dp0Builds\\Windows\\Tycoon.exe" -screen-fullscreen 0 -screen-width 486 -screen-height 864\r\n', encoding="ascii", newline="")
        guide(self.d, self.concept, self.etat)
        return dict(executable="Builds/Windows/Tycoon.exe")

    def executer(self, etape):
        if self.faite(etape):
            return
        t = time.time()
        cle = self.cle(etape)
        ancien = self.etat["etapes"].get(etape, {})
        if (etape == "economie" and ancien.get("statut") == "à corriger"
                and ancien.get("cle") == cle
                and str(ancien.get("titre", "")).startswith(("Économie non validée après", "Première minute à corriger avant calibrage"))):
            raise Refus("Économie inchangée", ["Lire le diagnostic précédent et corriger les entrées avant une nouvelle simulation.",
                                                   *ancien.get("defauts", [])])
        self.noter(etape, "en cours", cle=cle)
        try:
            mesures = getattr(self, "_" + etape)() or {}
            sorties = self.sorties(etape)
            if not sorties:
                raise Refus("Étape sans résultat", [etape])
        except Refus as e:
            self._rappeler(etape, e)
            self.noter(etape, "à corriger", cle=cle, secondes=round(time.time() - t, 1), titre=e.titre, defauts=e.defauts[:40])
            raise
        except Exception as e:
            self.noter(etape, "à corriger", cle=cle, secondes=round(time.time() - t, 1), titre=type(e).__name__, defauts=[str(e)[:300]])
            raise
        if etape in ("concept", "compilation"):
            cle = self.cle(etape)          # premier choix du parking ou première installation du paquet
        self.noter(etape, "faite", cle=cle, sorties=sorties, mesures=mesures, secondes=round(time.time() - t, 1))
        dire(f"{etape:12} {time.time() - t:5.0f} s  {ETAPES[etape][0]}")

    def _rappeler(self, etape, refus):
        """trois refus identiques d'affilée : le réglage essayé n'est pas la cause"""
        suite = 0
        journal = self.f / "historique.jsonl"
        for ligne in reversed(journal.read_text(encoding="utf-8", errors="replace").splitlines() if journal.is_file() else []):
            try:
                q = json.loads(ligne)
            except ValueError:
                continue
            if not isinstance(q, dict) or q.get("etape") != etape or q.get("statut") == "en cours":
                continue
            if q.get("titre") != refus.titre or _nu(q.get("defauts")) != _nu(refus.defauts[:40]):
                break
            suite += 1
        if suite >= 2:
            refus.__init__(refus.titre, [f"MÊME REFUS {suite + 1} FOIS. Ne plus changer de valeur au hasard : lire le rapport de l'étape, trouver la cause, puis changer la structure (places, files, trajets, forme)."] + refus.defauts)

    def produire(self, jusque="livraison", *, partager_retour=True):
        from . import lots
        with lots.production(self.d), Verrou(self.f):
            # Un autre lot a pu se terminer depuis la création de cet objet.
            self._charger()
            if not partager_retour and repository_learning.actif(self):
                self.etat["repository_partage"] = False
                ecrire(self.f / "etat.json", self.etat)
            try:
                self._produire_verrouille(jusque)
            except BaseException:
                # Ne jamais masquer le diagnostic initial par un incident de journal.
                try:
                    if repository_learning.actif(self):
                        repository_learning.collecter(self)
                except (Refus, OSError, ValueError):
                    dire("Capitalisation V3 : journal à revoir avant livraison.")
                raise
            if repository_learning.actif(self):
                if jusque == "livraison":
                    retour = repository_learning.finaliser(self)
                    if retour is not None and partager_retour and self.etat.get("repository_partage", True):
                        try:
                            chemin = repository_learning.enregistrer_retour(retour)
                            dire(f"Capitalisation V3 : retour commun intégré · {chemin.name} · publication à contrôler.")
                        except (Refus, OSError, ValueError):
                            dire("Capitalisation V3 : retour public conservé localement ; intégration à reprendre.")
                else:
                    repository_learning.collecter(self)

    def _produire_verrouille(self, jusque):
        ordre = list(ETAPES)[:list(ETAPES).index(jusque) + 1]
        ressources = None if self.etat.get("paquet_fige") else repository.catalogue()
        demarche.exiger(self, "concept")
        repository.exiger(self, "concept", ressources)
        self.executer("concept")
        demarche.exiger(self, *(e for e in ("carte", "modeles") if e in ordre))
        for phase in ("carte", "modeles", "sons"):
            if phase in ordre:
                repository.exiger(self, phase, ressources)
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
                exiger_validation(self.d, self.concept)
            if e not in ("concept", "carte", "modeles", "sons"):
                # Même un résultat en cache doit relire la couverture.
                demarche.exiger(self, e)
                repository.exiger(self, e, None if e == "livraison" else ressources)
                if e == "livraison":
                    repository_learning.exiger(self)
                self.executer(e)


def _nu(defauts):
    """un défaut sans ses chiffres : la même faute mesurée deux fois reste la même faute"""
    return sorted({"".join(c for c in str(d) if not c.isdigit()) for d in defauts or [] if not str(d).startswith("MÊME REFUS")})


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
    from . import audit
    if not conception.identifiant(identifiant):
        raise Refus("Identifiant invalide", ["minuscules, chiffres et tirets, 48 caractères au plus"])
    d = Path(ou or JEUX) / identifiant
    f = d / "Fabrique"
    try:
        f.mkdir(parents=True, exist_ok=False)
    except FileExistsError as e:
        raise Refus("Ce projet existe déjà", [f'Consulter son état avec python -m usine etat "{d}"']) from e
    lot_repository = repository_learning.nouvel_identifiant()
    ecrire(f / "demande.json", dict(demande=demande, date=datetime.now().strftime("%d/%m/%Y %H:%M"),
                                    repository_engine=3, lot_repository=lot_repository))
    ecrire(f / repository_learning.VERSION, {"schema": 3, "lot": lot_repository})
    ecrire(f / "audit.json", audit.base())
    demarche.completer(f)
    p = Production(d)
    repository.preparer(p)
    repository_learning.initialiser(p)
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
    couverture = repository.bilan(p)
    manquants = [n for n, statut in couverture.items() if statut not in ("appliqué", "écarté", "hérité")]
    if couverture:
        L.append(f"  Repository Engine · {len(couverture) - len(manquants)}/{len(couverture)} ressources traitées"
                 f" · {len(manquants)} à traiter · usine ressources <jeu>")
    if not p.concept:
        L += [f"  ! preuve « {nom} » avant {e} · {d[0]}" for e, nom, d in demarche.manques(p, ("concept",))]
        L.append("  concept à écrire dans Fabrique/concept.json (demande dans Fabrique/demande.json)")
        return "\n".join(L)
    suite, preuves_dues = None, {}
    for e, nom, d in demarche.manques(p):
        preuves_dues.setdefault(e, []).append((nom, d))
    for e in ETAPES:
        if preuves_dues.get(e):
            L += [f"  ! preuve « {nom} » avant {e} · {d[0]}" for nom, d in preuves_dues[e]]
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
    if suite is None and manquants:
        L.append("  livraison à reprendre · preuves Repository Engine manquantes ou périmées")
    else:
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

""" + "\n".join(f"- {k} : {v}" for k, v in lire(dossier / demarche.FICHE, {}).get("limites", {}).items() if v) + """
- Aucun APK sans demande explicite.
""", encoding="utf-8")
