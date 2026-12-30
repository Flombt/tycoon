# Tycoon

Au premier message de chaque nouvelle conversation, consulter la [mémoire du projet](MEMOIRE.md). Pour une création ou une reprise, suivre [CLAUDE.md](CLAUDE.md) et les skills utiles. Une demande de contexte seule ne lance aucun jeu.

## Démarrer à partir d’une phrase

Pour un nouveau jeu demandé avec un thème ou une phrase courte, récupère ce dépôt si nécessaire. Depuis `IDLE_GAME_FACTORY`, exécute une fois `python -B -m usine demarrer -- "<demande d’origine>"`. Si tu pilotes le terminal par programme, tu peux transmettre la phrase en UTF-8 avec `--stdin`. Applique le [parcours de conception et de revue](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/premier-jeu.md), y compris le plan et les vues cibles avant Blender.

Prends la sortie comme brief de travail et poursuis la fabrication dans le même chat. Les choix explicites de la personne priment sur les réglages proposés dans le brief. Sur un poste sans Python, reprends le [prompt type du README](README.md#prompt-type-à-copier) et remplace l’univers.

## Travail en équipe

Pour une création ou une correction de jeu, appliquer le [plan d’équipe](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/equipe.md). Le pilote délègue les lots indépendants à plusieurs agents dans la limite des places disponibles. Il vérifie le partage des sources avec `python -B -m usine equipe` depuis `IDLE_GAME_FACTORY`, réserve les sources avec `python -B -m usine.lots` avant les écritures parallèles, rassemble les preuves et garde seul la main sur les validations partagées. Si la délégation est indisponible, couvrir les mêmes responsabilités et le signaler. Une simple consultation de contexte ne lance aucune équipe.

Pour les jeux IDLE de Flo, chaque avancée locale validée doit être enregistrée, commitée et envoyée sur `Flombt/tycoon` sans attendre de nouveau rappel. Cette autorisation permanente vise les livrables partageables de la tâche, sur `main` par défaut. Activer [tycoon-publication](IDLE_GAME_FACTORY/.agents/skills/tycoon-publication/SKILL.md) et l’agent `suivi-publication` à chaque avancée et dès toute mention de push ou d’envoi sur le repo. Suivre le [contrôle Git](IDLE_GAME_FACTORY/validation/equipe/GIT.md) et confirmer chaque tâche sur GitHub. Respecter toute limite explicite du tour. Une simple consultation ou relecture reste en lecture seule.

## Création et reprise

Dès le concept et à la reprise des mécaniques concernées, appliquer [tycoon-exploration](IDLE_GAME_FACTORY/.agents/skills/tycoon-exploration/SKILL.md) pour les quartiers, les lointains et le zoom, [tycoon-accueil](IDLE_GAME_FACTORY/.agents/skills/tycoon-accueil/SKILL.md) pour l’entrée, le parking extensible et la route, et [tycoon-cycles](IDLE_GAME_FACTORY/.agents/skills/tycoon-cycles/SKILL.md) pour les départs et jauges.

Pour chaque nouveau tycoon, appliquer [tycoon-notifications](IDLE_GAME_FACTORY/.agents/skills/tycoon-notifications/SKILL.md) dès le concept pour choisir les jalons qui justifient un rappel Android et la fiche ouverte au toucher.

Pour chaque nouveau jeu idle ou tycoon et chaque reprise de ces mécaniques, appliquer par défaut `tycoon-initiative`, `tycoon-evenements`, `tycoon-boutique`, `tycoon-retour`, `tycoon-publicites` et `tycoon-interface`. Adapter l’événement au décor réel du jeu, conserver un parcours gratuit complet et une seule offre latérale discrète. Retirer des écrans les sous-titres explicatifs, les conversions en euros approximatives et les soldes répétés. Respecter les choix explicites de la personne et vérifier visuellement les écrans avant livraison. Les services marchands restent inactifs sans configuration dédiée.

## Première minute et comparaison

Pour un jeu neuf, appliquer [tycoon-premiere-minute](IDLE_GAME_FACTORY/.agents/skills/tycoon-premiere-minute/SKILL.md) avant les modèles définitifs. Rejouer l’exemple de marina, de réseau ferroviaire ou d’aéroport si son cycle convient. Sinon, faire une scène de départ centrée sur la mécanique demandée. Relier la première décision à un effet mesurable sur le jeu livré.

Pour comparer deux révisions du kit sur des demandes identiques, suivre le [comparatif du premier prompt](IDLE_GAME_FACTORY/validation/premier-prompt/README.md).

## Prévenir les récidives

Appliquer [tycoon-capitalisation](IDLE_GAME_FACTORY/.agents/skills/tycoon-capitalisation/SKILL.md) dès qu’un bug ou une idée automatisable apparaît. Créer ou renforcer le skill pour toute procédure reproductible. Pour un problème important, créer un agent spécialisé si la responsabilité manque. Intégrer la prévention par défaut, inscrire le contrôle dans le registre et transmettre la preuve à `qa-capitalisation` avant livraison.
