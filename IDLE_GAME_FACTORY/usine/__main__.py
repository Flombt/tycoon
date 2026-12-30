"""python -m usine poste                               ce PC a-t-il tous les outils ? à lancer en premier
python -m usine nouveau <id> "<demande>" [--ou DOSSIER_PARENT]
python -m usine produire [jeu] [--jusque etape]     reprend toujours au bon endroit
python -m usine etat [jeu]                          où en est la production
python -m usine essayer [jeu] [--volume 0.08]       ouvrir le jeu à faible volume, sur une partie d'essai
python -m usine modeles <jeu> <id...> [--vue DOSSIER]   refaire ou regarder quelques modèles
python -m usine controle                            l'usine elle-même : moteur, code, exemples
python -m usine parkings [liste|choisir|controle|circulation|modeles|exporter] …   la bibliothèque de parkings
python -m usine equipe [--mission jeu] [sources...]  répartir les tâches et vérifier les profils
python -m usine skills [--lu [nom...]]              skills nouveaux ou modifiés ; --lu quand ils sont appliqués"""
import argparse
import sys
from pathlib import Path

from . import chaine, equipe, modeles, skills
from .commun import Refus, dire


def main():
    for s in (sys.stdout, sys.stderr):
        s.reconfigure(encoding="utf-8")
    a = argparse.ArgumentParser(prog="usine", description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    s = a.add_subparsers(dest="quoi", required=True)
    q = s.add_parser("nouveau"); q.add_argument("id"); q.add_argument("demande"); q.add_argument("--ou")
    q = s.add_parser("produire"); q.add_argument("jeu", nargs="?"); q.add_argument("--jusque", default="livraison", choices=list(chaine.ETAPES))
    q = s.add_parser("etat"); q.add_argument("jeu", nargs="?")
    q = s.add_parser("essayer"); q.add_argument("jeu", nargs="?"); q.add_argument("--volume", type=float)
    q = s.add_parser("modeles"); q.add_argument("jeu"); q.add_argument("noms", nargs="+"); q.add_argument("--vue")
    q = s.add_parser("controle"); q = s.add_parser("poste")
    q = s.add_parser("parkings", help="bibliothèque de parkings : voir, choisir, contrôler, exporter")
    q.add_argument("action", nargs="?", default="liste", choices=("liste", "choisir", "controle", "circulation", "modeles", "exporter")); q.add_argument("arguments", nargs="*")
    q.add_argument("--taille", default="moyen", choices=("compact", "moyen", "grand")); q.add_argument("--concept"); q.add_argument("--vue")
    q = s.add_parser("skills"); q.add_argument("--lu", nargs="*")
    q = s.add_parser("equipe", help="contrôler les rôles et proposer une répartition")
    q.add_argument("--mission", choices=sorted(equipe.MISSIONS), default="jeu")
    q.add_argument("--places", type=int, default=3, help="places disponibles en parallèle, hors pilote")
    q.add_argument("--synchroniser", action="store_true", help="réécrire les profils Codex à partir des sources Claude")
    q.add_argument("fichiers", nargs="*", help="chemins relatifs à la racine du dépôt")
    o = a.parse_args()
    try:
        if o.quoi == "nouveau":
            d = chaine.nouveau(o.id, o.demande, o.ou)
            dire(f"Dossier prêt : {d}\nÉcrire maintenant {d / 'Fabrique/concept.json'} (contrat : references/concept.md), puis : python -m usine produire \"{d}\"")
            dire(skills.annonce() or "  Skills : aucun changement depuis la dernière production")
        elif o.quoi == "produire":
            p = chaine.Production(chaine.trouver(o.jeu))
            p.produire(o.jusque)
            dire(chaine.resume(p, livrer=o.jusque == "livraison"))
        elif o.quoi == "etat":
            dire(chaine.resume(chaine.Production(chaine.trouver(o.jeu))))
        elif o.quoi == "essayer":
            from . import essai
            essai.ouvrir(chaine.trouver(o.jeu), o.volume)
        elif o.quoi == "equipe":
            equipe.commande(o)
        elif o.quoi == "modeles":
            from . import lots
            dossier = chaine.trouver(o.jeu)
            with lots.production(dossier), chaine.Verrou(dossier / "Fabrique"):
                p = chaine.Production(dossier)
                modeles.construire(p.concept, p.d, o.noms, [f"vue={Path(o.vue).as_posix()}"] if o.vue else [])
        elif o.quoi == "parkings":
            from .parkings import commande
            commande.executer(o)
        elif o.quoi == "poste":
            from . import poste
            poste.tout()
        elif o.quoi == "skills":
            if o.lu is not None:
                dire("Lus et appliqués : " + ", ".join(skills.marquer(o.lu)))
            dire(skills.annonce() or "Aucun skill nouveau ou modifié.")
        else:
            from . import controle
            controle.tout()
            dire(skills.annonce())
    except Refus as e:
        dire("\nREFUS · " + str(e))
        sys.exit(2)


if __name__ == "__main__":
    main()
