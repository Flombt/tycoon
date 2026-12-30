"""Réservations de sources propres à cette copie. Aucune modification du jeu."""
import argparse
from contextlib import contextmanager, ExitStack
import hashlib
from pathlib import Path, PureWindowsPath
import re
import sys

from . import chaine, equipe
from .commun import CACHE, COPIE, IDLE, Refus, dire, ecrire, empreinte, lire

ACTIFS = {"ouvert", "remis"}


def _registre():
    p = (CACHE / COPIE / "lots" / "registre.json").resolve()
    if p.is_relative_to(IDLE):
        raise ValueError("Choisir un USINE_CACHE hors du dépôt")
    return p


def etat():
    """Lecture seule, même au premier appel. Les lots terminés restent au journal."""
    lots = lire(_registre(), {})
    if not isinstance(lots, dict):
        raise ValueError("Registre de lots invalide")
    for nom, lot in lots.items():
        if not (isinstance(lot, dict) and lot.get("statut") in ("ouvert", "remis", "intégré", "abandonné")
                and isinstance(lot.get("role"), str) and isinstance(lot.get("fichiers"), dict)
                and lot["fichiers"]):
            raise ValueError(f"Lot illisible · {nom}")
    return lots


def _source(chemin, role):
    attendu = equipe.responsable(chemin)
    if attendu != role:
        raise ValueError(f"{chemin} relève de {attendu}, attribution refusée à {role}")
    relatif = PureWindowsPath(chemin)
    p = IDLE.joinpath(*relatif.parts)
    if p.resolve() != p or any(i.endswith((" ", ".")) for i in relatif.parts) or p.is_dir() or p.is_symlink():
        raise ValueError(f"Source directe du dépôt attendue · {chemin}")
    return p


def _cle(dossier):
    return hashlib.sha256(str(Path(dossier).resolve()).casefold().encode()).hexdigest()


def _jeu(chemin):
    morceaux = PureWindowsPath(chemin).parts
    if morceaux[0].lower() == "futurs_jeux":
        return _cle(IDLE / "Futurs_jeux" / morceaux[1])
    return None  # socle commun


def _hors_maquette(chemin):
    """Seules les sources connues comme indépendantes du plan sont admises.

    On ne lance ni simulation, ni export 3D, ni contrôles partagés depuis
    previsualiser. Tout nouveau chemin est bloquant par défaut.
    """
    p = PureWindowsPath(chemin)
    if ".." in p.parts or p.anchor:
        return False
    return (p.is_relative_to("IDLE_GAME_FACTORY/banc")
            or p.is_relative_to("IDLE_GAME_FACTORY/validation/equipe")
            or p == PureWindowsPath("IDLE_GAME_FACTORY/defauts.json")
            or p.match("Futurs_jeux/*/Fabrique/audit.json"))


def blocages(dossier_jeu, *, maquette=False):
    """Liste les lots en cours de ce jeu ou du socle, sans modifier le registre."""
    try:
        jeu = _cle(dossier_jeu)
        return [f"Lot {nom} · {lot['role']} · {lot['statut']} · {', '.join(lot['fichiers'])}"
                for nom, lot in etat().items() if lot["statut"] in ACTIFS
                and any(_jeu(f) in (None, jeu) and not (maquette and _hors_maquette(f))
                        for f in lot["fichiers"])]
    except (OSError, ValueError, IndexError) as e:
        return [f"Réservations à vérifier · {e}"]


@contextmanager
def _transaction():
    dossier = _registre().parent
    dossier.mkdir(parents=True, exist_ok=True)
    with chaine.Verrou(dossier):
        yield dossier


@contextmanager
def production(dossier_jeu, *, maquette=False):
    """Réserver ce jeu sous verrou du registre, puis laisser travailler les autres jeux."""
    with ExitStack() as activite:
        try:
            with _transaction() as dossier:
                refus = blocages(dossier_jeu, maquette=maquette)
                if refus:
                    raise Refus("Lots à intégrer ou abandonner", refus)
                marque = dossier / _cle(dossier_jeu)
                marque.mkdir(exist_ok=True)
                activite.enter_context(chaine.Verrou(marque))
        except (OSError, ValueError) as e:
            raise Refus("Réservation de production impossible", [str(e)]) from e
        yield


def _ouvrir(lots, nom, role, chemins, dossier):
    if nom in lots or not chemins:
        raise ValueError(f"Lot déjà connu ou sans fichier · {nom}")
    reserves = {PureWindowsPath(f): cle for cle, lot in lots.items()
                if lot["statut"] in ACTIFS for f in lot["fichiers"]}
    fichiers = {}
    for _, chemin in equipe.repartir(chemins):
        _source(chemin, role)
        p = PureWindowsPath(chemin)
        if p in reserves:
            raise ValueError(f"{chemin} déjà réservé par {reserves[p]}")
        fichiers[p.as_posix()] = None
    jeux = {_jeu(f) for f in fichiers}
    for temoin in dossier.glob("*/production.verrou"):
        if None not in jeux and temoin.parent.name not in jeux:
            continue
        # Le verrou système fait foi. Un témoin abandonné après coupure peut être repris.
        try:
            with chaine.Verrou(temoin.parent):
                pass
        except Refus as e:
            raise ValueError("Production en cours ou verrou inaccessible sur ce jeu ou le socle") from e
    lots[nom] = dict(role=role, statut="ouvert", fichiers=fichiers)


def _changer(lot, action):
    if lot["statut"] not in ACTIFS:
        raise ValueError("Ce lot est déjà clos")
    if action == "abandonner":
        lot["statut"] = "abandonné"
        return
    if (action, lot["statut"]) not in {("rendre", "ouvert"), ("integrer", "remis")}:
        raise ValueError("Rendre un lot ouvert avant de l’intégrer")
    for f, remise in lot["fichiers"].items():
        p = _source(f, lot["role"])
        if not p.is_file():
            raise ValueError(f"Source absente · {f}")
        actuel = empreinte(p)
        if action == "integrer" and remise != actuel:
            raise ValueError(f"Source modifiée depuis la remise · {f}")
        lot["fichiers"][f] = actuel
    lot["statut"] = "remis" if action == "rendre" else "intégré"


def modifier(action, nom, role=None, fichiers=()):
    """Une seule écriture atomique par transition. Aucun lot ne disparaît."""
    if not re.fullmatch(r"[a-zA-Z0-9][a-zA-Z0-9_.-]{0,63}", nom):
        raise ValueError("Identifiant de lot invalide")
    nom = nom.lower()
    with _transaction() as dossier:
        lots = etat()
        if action == "ouvrir":
            _ouvrir(lots, nom, role, fichiers, dossier)
        elif nom in lots:
            _changer(lots[nom], action)
        else:
            raise ValueError(f"Lot inconnu · {nom}")
        ecrire(_registre(), lots)
        return {nom: lots[nom]}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commandes = parser.add_subparsers(dest="action", required=True)
    commandes.add_parser("etat")
    for action in ("ouvrir", "rendre", "integrer", "abandonner"):
        commande = commandes.add_parser(action)
        commande.add_argument("nom")
        if action == "ouvrir":
            commande.add_argument("role")
            commande.add_argument("fichiers", nargs="+", help="sources relatives à la racine du dépôt")
    args = vars(parser.parse_args())
    try:
        lots = etat() if args["action"] == "etat" else modifier(**args)
        if not lots:
            dire("Aucun lot.")
        for nom, lot in lots.items():
            dire(f"{nom} · {lot['role']} · {lot['statut']} · {', '.join(lot['fichiers'])}")
        return 0
    except (OSError, ValueError, Refus) as e:
        dire(f"REFUS · {e}")
        return 2


if __name__ == "__main__":
    sys.exit(main())
