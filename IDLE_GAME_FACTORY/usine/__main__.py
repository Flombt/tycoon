"""python -m usine demarrer -- "<idée>"                brief et références avant de commencer
python -m usine previsualiser <jeu>                 plan et vues cibles avant Blender
python -m usine attraction <jeu> <id> <famille>      créer un tracé original dans le concept
python -m usine comparer <jeu> [--jouer]             rapprocher les cibles et le jeu Windows
python -m usine comparer-flux <avant> <apres>       comparer deux séries de circulation sans rejouer le parc
python -m usine poste                               ce PC a-t-il tous les outils ? à lancer en premier
python -m usine nouveau <id> "<demande>" [--ou DOSSIER_PARENT]
python -m usine exemple <nom>                      installer un exemple dans un dossier neuf
python -m usine audit <jeu> [--partage]            actualiser les rapports HTML et Markdown des dix domaines
python -m usine telephone <jeu> [--copie <dossier> | --trace <csv>]   vérifier les entrées hors ligne
python -m usine produire [jeu] [--jusque etape]     reprend toujours au bon endroit
python -m usine etat [jeu]                          où en est la production
python -m usine essayer [jeu] [--suivre]            ouvrir le jeu à faible volume ; --suivre photographie trois minutes de partie
python -m usine premiere-minute [jeu]              rejouer une mécanique dans son témoin Windows
python -m usine modeles <jeu> <id...> [--vue DOSSIER]   refaire ou regarder quelques modèles
python -m usine atelier [mots...]                   les briques de modélisation et leurs paramètres
python -m usine controle                            l'usine elle-même : moteur, code, exemples
python -m usine parkings [liste|choisir|controle|circulation|modeles|exporter] …   la bibliothèque de parkings
python -m usine equipe [--mission jeu] [sources...]  répartir les tâches et vérifier les profils
python -m usine skills [--lu [nom...]]              skills nouveaux ou modifiés ; --lu quand ils sont appliqués"""
import argparse
import sys
from pathlib import Path

from atelier import traces

from . import chaine, equipe, modeles, premier_jeu, premiere_minute, skills
from .commun import Refus, dire, ecrire, lire


def outils_premier_jeu(o):
    from . import conception, lots, planche_premiere_partie, previsualisation

    dossier = chaine.trouver(o.jeu)
    with lots.production(dossier, maquette=o.quoi == "previsualiser"), chaine.Verrou(dossier / "Fabrique"):
        p = chaine.Production(dossier)
        if o.quoi == "previsualiser":
            p.executer("concept")
            p.executer("carte")
            sortie = previsualisation.generer(p, {"accueil": o.illustration_accueil, "parc": o.illustration_parc})
            dire(f"Plan, maquettes et brief visuel · {sortie}")
        elif o.quoi == "attraction":
            cible = next((i for i in p.concept.get("installations", []) if i.get("id") == o.installation), None)
            if cible is None:
                raise Refus("Installation introuvable dans le concept", [o.installation])
            creer = cible.get("decor3d") != traces.GABARIT
            if creer:
                cible["decor3d"] = traces.GABARIT
                cible["parcours"] = traces.reglages(o.famille)
                if o.famille == "passerelle":
                    cible.pop("monture", None)
                else:
                    cible["monture"] = "wagon"
            conception.exiger(p.concept)
            if creer:
                ecrire(p.f / "concept.json", p.concept)
            elif cible["parcours"]["famille"] != o.famille:
                raise Refus("Cette installation a déjà un tracé", ["Modifier parcours dans concept.json pour changer de famille."])
            dire(f"Tracé éditable dans {p.f / 'concept.json'} · {o.installation}")
            if o.vue:
                modeles.construire(p.concept, p.d, [o.installation], [f"vue={Path(o.vue).resolve().as_posix()}"])
        else:
            page, defauts = planche_premiere_partie.generer(p, o.reference, o.jouer)
            dire(f"Planche de comparaison · {page}")
            if defauts:
                raise Refus("Première minute à corriger", defauts)


def main():
    for s in (sys.stdout, sys.stderr):
        s.reconfigure(encoding="utf-8")
    a = argparse.ArgumentParser(prog="usine", description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    s = a.add_subparsers(dest="quoi", required=True)
    q = s.add_parser("demarrer", help="préparer le brief et choisir les références")
    q.add_argument("idee", nargs="?")
    q.add_argument("--stdin", action="store_true", help="lire l'idée en UTF-8")
    q.add_argument("--reference", choices=premier_jeu.MODELES)
    q = s.add_parser("previsualiser", help="générer le plan et les vues du jeu provisoire")
    q.add_argument("jeu")
    q.add_argument("--illustration-accueil", type=Path)
    q.add_argument("--illustration-parc", type=Path)
    q = s.add_parser("attraction", help="créer un parcours à cinq niveaux dans le concept")
    q.add_argument("jeu")
    q.add_argument("installation")
    q.add_argument("famille", choices=traces.FAMILLES)
    q.add_argument("--vue", help="lancer aussi Blender et produire la planche des niveaux")
    q = s.add_parser("comparer", help="examiner les cibles et captures Windows côte à côte")
    q.add_argument("jeu")
    q.add_argument("--reference", choices=premier_jeu.MODELES)
    q.add_argument("--jouer", action="store_true", help="rejouer la première minute sur un profil temporaire")
    q = s.add_parser("nouveau"); q.add_argument("id"); q.add_argument("demande"); q.add_argument("--ou")
    q = s.add_parser("exemple", help="copier le concept et ses seuls modèles spécifiques dans un projet neuf")
    q.add_argument("nom", choices=sorted(premier_jeu.exemples()))
    q.add_argument("--ou", type=Path, help="dossier parent des jeux")
    q.add_argument("--id", help="nouvel identifiant en cas de variante")
    q = s.add_parser("produire"); q.add_argument("jeu", nargs="?"); q.add_argument("--jusque", default="livraison", choices=list(chaine.ETAPES))
    q.add_argument("--sans-partage", action="store_true", help="conserver le retour V3 uniquement dans ce jeu, y compris les reprises")
    q = s.add_parser("etat"); q.add_argument("jeu", nargs="?")
    q = s.add_parser("ressources", help="plan de couverture Repository Engine et preuves par jeu")
    q.add_argument("jeu")
    choix = q.add_mutually_exclusive_group()
    choix.add_argument("--traiter", metavar="ID")
    choix.add_argument("--lot", type=Path, help="liste JSON de décisions spécifiques au jeu")
    choix.add_argument("--gabarit", choices=list(chaine.ETAPES), help="lot à compléter pour une phase, sans valider")
    choix.add_argument("--importer-demarche", action="store_true", help="réutiliser les notes des cinq skills après relecture")
    q.add_argument("--decision", choices=("applique", "hors-perimetre"))
    q.add_argument("--note")
    q.add_argument("--preuve")
    q.add_argument("--repere", help="champ JSON Pointer ou citation exacte dans une preuve texte")
    q.add_argument("--retenir", action="append", help="chemin du dépôt retenu dans un catalogue (répéter)")
    q = s.add_parser("comparer-ressources", help="comparer deux bilans V2 sans notes privées")
    q.add_argument("avant", type=Path); q.add_argument("apres", type=Path)
    q = s.add_parser("capitaliser", help="Repository Engine V3 : signaux, revue et retour anonyme")
    q.add_argument("jeu")
    choix = q.add_mutually_exclusive_group()
    choix.add_argument("--gabarit", action="store_true", help="préparer la revue indépendante")
    choix.add_argument("--valider", type=Path, help="attester la revue et les preuves réellement vérifiées")
    choix.add_argument("--integrer", action="store_true", help="intégrer le retour anonyme après livraison, sans pousser")
    q = s.add_parser("regard", help="préparer la revue visuelle d’un agent qui n’a pas construit le jeu, ou lire son verdict")
    q.add_argument("jeu", nargs="?"); q.add_argument("--verdict", action="store_true", help="contrôler le verdict enregistré")
    q = s.add_parser("audit", help="actualiser les rapports locaux HTML et Markdown des dix domaines de production")
    q.add_argument("jeu")
    q.add_argument("--reference", type=Path, help="audit JSON précédent pour comparer les mêmes opérations. Par défaut, Fabrique/audit-reference.json si présent")
    q.add_argument("--partage", action="store_true", help="préparer les copies HTML et Markdown sans journal et la grille JSON à relire avant publication")
    q = s.add_parser("telephone", help="contrôler le projet ou une trace locale sans lancer Unity ou un appareil")
    q.add_argument("jeu")
    choix = q.add_mutually_exclusive_group()
    choix.add_argument("--copie", type=Path, help="préparer un dossier de diagnostic neuf, sans compilation")
    choix.add_argument("--trace", type=Path, help="analyser un CSV fourni pour cette révision du jeu")
    q = s.add_parser("circulation-complete", help="approfondir la circulation sur toutes les graines"); q.add_argument("jeu")
    q = s.add_parser("comparer-flux", help="comparer deux relevés de circulation du même parc en lecture seule")
    q.add_argument("avant", type=Path, help="premier rapport JSON avec son Site.json ou dossier du jeu")
    q.add_argument("apres", type=Path, help="second rapport JSON avec son Site.json ou dossier du jeu")
    q.add_argument("--archives", action="store_true", help="admettre pour comparaison les anciennes mesures sans empreinte de site")
    q.add_argument("--json", action="store_true", help="retourner les moyennes et les écarts par scénario au format JSON")
    q = s.add_parser("essayer"); q.add_argument("jeu", nargs="?"); q.add_argument("--volume", type=float); q.add_argument("--suivre", action="store_true")
    premiere_minute.ajouter_arguments(s.add_parser("premiere-minute", help="jouer et contrôler le premier choix de gestion"))
    q = s.add_parser("modeles"); q.add_argument("jeu"); q.add_argument("noms", nargs="+"); q.add_argument("--vue")
    q = s.add_parser("controle"); q = s.add_parser("poste")
    q = s.add_parser("atelier", help="chercher une brique de modélisation"); q.add_argument("mots", nargs="*")
    q = s.add_parser("parkings", help="bibliothèque de parkings : voir, choisir, contrôler, exporter")
    q.add_argument("action", nargs="?", default="liste", choices=("liste", "choisir", "controle", "mesurer", "circulation", "modeles", "exporter")); q.add_argument("arguments", nargs="*")
    q.add_argument("--taille", default="moyen", choices=("compact", "moyen", "grand")); q.add_argument("--concept"); q.add_argument("--vue")
    q = s.add_parser("skills"); q.add_argument("--lu", nargs="*")
    q = s.add_parser("equipe", help="contrôler les rôles et proposer une répartition")
    q.add_argument("--mission", choices=sorted(equipe.MISSIONS), default="jeu")
    q.add_argument("--places", type=int, default=3, help="places disponibles en parallèle, hors pilote")
    q.add_argument("--synchroniser", action="store_true", help="réécrire les profils Codex à partir des sources Claude")
    q.add_argument("fichiers", nargs="*", help="chemins relatifs à la racine du dépôt")
    o = a.parse_args()
    try:
        if o.quoi == "demarrer":
            if o.stdin:
                if o.idee is not None:
                    a.error("passer l’idée en argument ou sur l’entrée standard")
                sys.stdin.reconfigure(encoding="utf-8-sig")
            dire(premier_jeu.brief(sys.stdin.read() if o.stdin else o.idee or "", o.reference))
        elif o.quoi in {"previsualiser", "attraction", "comparer"}:
            outils_premier_jeu(o)
        elif o.quoi == "exemple":
            d = premier_jeu.instancier(o.nom, o.ou, o.id)
            dire(f'Exemple prêt · {d}\nPlan et maquettes · python -m usine previsualiser "{d}"\n'
                 f'Premier essai · python -m usine premiere-minute "{d}" --mecanique parc')
        elif o.quoi == "nouveau":
            d = chaine.nouveau(o.id, o.demande, o.ou)
            dire(f'Dossier prêt · {d}\nÉcrire {d / "Fabrique/concept.json"} avec references/concept.md.\n'
                 f'Plan et maquettes · python -m usine previsualiser "{d}"\n'
                 f'Preuves à remplir au fil des étapes · {d / "Fabrique/demarche.json"}\n'
                 'Puis préparer les modèles et leur revue 3D avant la compilation.')
            dire("  Étape 2 du skill : ouvrir les images, lire les cinq skills de conception.")
            dire(f"  Repository Engine · {d / 'Fabrique/REPOSITORY.md'} · traiter les ressources avant chaque phase.")
            dire(f"  Apprentissage V3 · {d / 'Fabrique/REPOSITORY-priorites.md'} · capitaliser au fil des étapes.")
        elif o.quoi == "produire":
            p = chaine.Production(chaine.trouver(o.jeu))
            p.produire(o.jusque, partager_retour=not o.sans_partage)
            dire(chaine.resume(p, livrer=o.jusque == "livraison"))
        elif o.quoi == "etat":
            dire(chaine.resume(chaine.Production(chaine.trouver(o.jeu))))
        elif o.quoi == "ressources":
            from . import repository
            p = chaine.Production(chaine.trouver(o.jeu))
            with chaine.Verrou(p.f):
                p._charger()
                if o.gabarit:
                    if o.decision or o.note or o.preuve or o.repere or o.retenir:
                        a.error("--gabarit ne valide aucune décision")
                    dire(f"Gabarit à compléter · {repository.gabarit(p, o.gabarit)}")
                    return
                if o.traiter:
                    etats = repository.traiter(p, o.traiter, o.decision, o.note, o.preuve,
                                               retenus=o.retenir, repere=o.repere)
                elif o.lot:
                    try:
                        lot = lire(o.lot)
                    except (OSError, ValueError) as exc:
                        raise Refus("Lot de ressources illisible", [str(exc)]) from exc
                    etats = repository.traiter_lot(p, lot)
                elif o.importer_demarche:
                    etats = repository.importer_demarche(p)
                else:
                    if o.decision or o.note or o.preuve or o.repere or o.retenir:
                        a.error("--decision, --note et --preuve nécessitent --traiter")
                    etats = repository.preparer(p)
                for nom, statut in etats.items():
                    if statut not in ("appliqué", "écarté", "hérité"):
                        dire(f"  {nom} · {statut}")
                dire(f"Bilan des ressources · {p.f / repository.RAPPORT}")
        elif o.quoi == "comparer-ressources":
            from . import repository
            dire(repository.comparer(o.avant, o.apres))
        elif o.quoi == "capitaliser":
            from . import repository_learning as apprentissage
            p = chaine.Production(chaine.trouver(o.jeu))
            with chaine.Verrou(p.f):
                p._charger()
                if o.gabarit:
                    dire(f"Revue à confier à qa-capitalisation · {apprentissage.gabarit(p)}")
                elif o.valider:
                    apprentissage.valider(p, o.valider)
                    dire("Revue de capitalisation enregistrée ; vérifier les améliorations et leur publication.")
                elif o.integrer:
                    dire(f"Retour anonyme intégré · {apprentissage.integrer(p)} · suivre tycoon-publication.")
                else:
                    q = apprentissage.collecter(p)
                    dire(f"{len(q['signaux'])} signaux · {p.f / apprentissage.RAPPORT}")
        elif o.quoi == "regard":
            from . import regard
            dossier = chaine.trouver(o.jeu)
            if o.verdict:
                regard.exiger(dossier)
                dire("Regard extérieur favorable. La livraison peut continuer.")
            else:
                ou = regard.preparer(dossier)
                dire(f"À donner à un agent qui n’a pas construit le jeu · {ou / 'consigne.txt'}\nPages à juger · {ou / 'regard.html'}\n"
                     f"Sa réponse, sans la modifier, sous · {ou / 'verdict.json'}\nPuis · python -m usine regard \"{dossier}\" --verdict")
        elif o.quoi == "audit":
            from . import audit
            p = chaine.Production(chaine.trouver(o.jeu))
            with chaine.Verrou(p.f):
                p._charger()
                bilan = audit.generer(p, partage=o.partage, reference=o.reference)
                from . import repository_learning
                if repository_learning.actif(p):
                    repository_learning.collecter(p)
                dire(f"Bilan de production · {bilan.with_suffix('.html')}")
                dire(f"Version Markdown · {bilan}")
                dire(f"Chiffres sans texte libre · {p.f / 'AUDIT-chiffres.md'}")
                if o.reference is not None or (p.f / "audit-reference.json").exists():
                    dire(f"Évolution sur le même périmètre · {p.f / 'AUDIT-progression.md'}")
                if o.partage:
                    dire(f"Brouillons sans journal · {p.f / 'AUDIT-partage.md'} et {p.f / 'AUDIT-partage.html'}")
                    dire(f"Grille sans constats pour une prochaine référence · {p.f / 'AUDIT-grille.json'}")
                    dire("Relire les textes et les sources avant toute copie dans docs/experiences/<jeu>/.")
        elif o.quoi == "telephone":
            from . import telephone
            dossier = chaine.trouver(o.jeu)
            with chaine.Verrou(dossier / "Fabrique"):
                try:
                    projet, mesures = telephone.diagnostiquer(dossier, trace=o.trace, copie=o.copie)
                except (OSError, ValueError) as exc:
                    raise Refus("Contrôle téléphone", ["Fichiers illisibles ou incomplets. Revoir la copie du projet."]) from exc
            dire(f"Préparation locale · {dossier / 'Fabrique/telephone/preparation.json'}")
            for remarque in projet["remarques"]:
                dire("  · " + remarque)
            if o.copie:
                dire(f"Copie de diagnostic sans compilation · {o.copie}")
                dire("Empreinte de préparation · " + projet["empreinte"])
            if mesures:
                dire(f"Relevé {mesures['source']} · {mesures['duree_s']} s · {mesures['images']} intervalles")
                if mesures["rythme"]:
                    r = mesures["rythme"]
                    dire(f"{r['fps']} images/s · 95e centile {r['p95_ms']} ms · 99e centile {r['p99_ms']} ms")
                for remarque in mesures["alertes"]:
                    dire("  · " + remarque)
                dire("Mesures · " + str(dossier / "Fabrique/telephone" / ("mesures-" + mesures["trace"] + ".json")))
            dire("Contrôle hors ligne. Appareil, signature et distribution non vérifiés.")
        elif o.quoi == "comparer-flux":
            from . import economie
            resultat = economie.comparer_flux(o.avant, o.apres, archives=o.archives)
            if o.json:
                import json
                dire(json.dumps(resultat, ensure_ascii=False))
            else:
                economie.afficher_flux(resultat)
        elif o.quoi == "circulation-complete":
            from . import economie
            p = chaine.Production(chaine.trouver(o.jeu))
            with chaine.Verrou(p.f):
                p._charger()
                if p.etat.get("paquet_fige"):
                    raise Refus("Circulation approfondie indisponible sur paquet figé", ["Conserver le diagnostic historique du jeu."])
                if not p.faite("economie"):
                    raise Refus("Économie à valider avant circulation", ["Produire le jeu jusque economie."])
                economie.circuler(p.f, complet=True)
                dire(f"Circulation approfondie : {p.f / 'circulation-complete.json'}")
        elif o.quoi == "essayer":
            from . import essai
            essai.suivre(chaine.trouver(o.jeu)) if o.suivre else essai.ouvrir(chaine.trouver(o.jeu), o.volume)
        elif o.quoi == "premiere-minute":
            premiere_minute.commande(o)
        elif o.quoi == "equipe":
            equipe.commande(o)
        elif o.quoi == "atelier":
            from . import aide_atelier
            print(aide_atelier.texte(o.mots))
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
