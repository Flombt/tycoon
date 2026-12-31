# Tycoon

Ce dépôt sert à fabriquer un jeu mobile de gestion complet à partir d'une phrase, au niveau de la station de ski qui sert de référence. La personne veut un jeu jouable dès la première livraison, sans valider les étapes ni redemander les mêmes corrections.

## Nouvelle conversation

Lire d’abord la [mémoire du projet](MEMOIRE.md). Si elle a déjà été lue dans cette conversation, passer directement à la demande. Pour une question ou une mise à jour des règles, ne lancer aucune fabrication. Les étapes suivantes concernent une demande de jeu.

Pour un nouveau jeu demandé avec un thème ou une phrase courte, exécute `python -B -m usine demarrer -- "<demande d’origine>"` depuis `IDLE_GAME_FACTORY`. Tu peux aussi transmettre la phrase en UTF-8 sur l’entrée standard avec `--stdin`. Réutilise le brief de la demande actuelle s’il a déjà été généré. Poursuis ensuite la fabrication dans la même conversation. Les choix explicites de la personne priment. Sur un poste sans Python, reprends le [prompt type du README](README.md#prompt-type-à-copier) et remplace l’univers.

## Marche à suivre

1. **À la première installation ou si le poste change, préparer le PC.** Depuis `IDLE_GAME_FACTORY` : `python -m usine poste`. Pour chaque outil manquant, donner la commande affichée et l'exécuter avec l'accord de la personne. Le compte et la licence Unity se créent par elle. Puis `python -m usine controle` : la première fois, il ouvre le squelette dans Unity une à trois minutes.
2. **Suivre [le skill de l'usine](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md)**, dans l'ordre. À chaque création, reprise ou correction, appliquer [tycoon-essais](.claude/skills/tycoon-essais/SKILL.md) pour cibler un ou deux scénarios critiques et éviter les essais longs redondants.
3. **Avant d’écrire le concept**, consulter les [écrans validés et les refus](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/snowlift.md), regarder les captures du [niveau attendu](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/niveau-attendu.md) et lire les [décisions déjà prises](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/decisions.md).
4. **Ne pas refaire les erreurs déjà faites.** Quatre fiches d'une page : [terrain et chemins](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/terrain.md), [parking](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/parking.md), [déplacements et collisions](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/deplacements.md), [leçons](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/lecons.md). Avant d'ajouter ou de modifier une mécanique, chercher le cas dans [BUGS-ET-CORRECTIONS](BUGS-ET-CORRECTIONS/README.md).
5. **Prévisualiser le concept avant Blender** avec `python -B -m usine previsualiser <jeu>`. Regarder le plan et les deux vues cibles. Si tu peux générer des images, illustrer les cadrages avec le brief du jeu et rattacher les résultats exploitables. Modeler deux à quatre attractions propres au jeu, vedette comprise, avec les [outils de premier jeu](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/premier-jeu.md).
6. **Comparer les captures avec le jeu** avec `python -B -m usine comparer <jeu> --jouer`. Regarder la première partie et les captures de la revue complète, parking compris, corriger, faire juger les captures par `regard-exterieur` avec `python -B -m usine regard <jeu>`, puis livrer `Jouer.cmd`. Un défaut visuel bloque la livraison même si tous les tests passent.

Dès le concept et à la reprise des mécaniques concernées, appliquer [tycoon-exploration](IDLE_GAME_FACTORY/.agents/skills/tycoon-exploration/SKILL.md) pour les quartiers, les lointains et le zoom, [tycoon-accueil](IDLE_GAME_FACTORY/.agents/skills/tycoon-accueil/SKILL.md) pour l’entrée, le parking extensible et la route, et [tycoon-cycles](IDLE_GAME_FACTORY/.agents/skills/tycoon-cycles/SKILL.md) pour les départs et jauges.

## Économie du jeu

Pour chaque nouveau jeu idle ou tycoon et chaque reprise de ces mécaniques, appliquer par défaut `tycoon-initiative`, `tycoon-evenements`, `tycoon-boutique`, `tycoon-retour`, `tycoon-publicites` et `tycoon-interface`. Adapter l’événement au décor réel du jeu, conserver un parcours gratuit complet et une seule offre latérale discrète. Retirer des écrans les sous-titres explicatifs, les conversions en euros approximatives et les soldes répétés. Respecter les choix explicites de la personne et vérifier visuellement les écrans avant livraison. Les services marchands restent inactifs sans configuration dédiée. Voir le [guide des réglages et des contrôles](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/commerce.md).

## Ce qui ne se négocie pas

- Une entrée visible dès le premier niveau et un parking extensible en dix niveaux, adapté au lieu avec sa voie d’accès.
- Un terrain qui s'agrandit avec chaque bâtiment, sans emplacement annoncé ni pancarte « + ».
- Un sol d'un seul tenant, des chemins droits, un parvis net devant chaque bâtiment.
- Personne ne traverse le décor, aucun modèle ne rentre dans un autre.
- Pas de texte parasite, jamais la différence entre un prix et le solde, toujours « Tout au maximum » dans les réglages.

Ne pas lire tout le dépôt : le skill dit quoi ouvrir et quand. Pour comprendre comment les pièces s'emboîtent, le [squelette](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/squelette.md) tient en une page.

## Skills

| Skill | Quand |
| --- | --- |
| `idle-game-factory` | créer, reprendre, faire évoluer un jeu |
| `tycoon-exploration` | quartiers, lointains progressifs et zoom |
| `tycoon-accueil` | entrée au niveau 1, modules de parking et route |
| `tycoon-cycles` | cadence et jauges du client et du manège |
| `tycoon-terrain` | sol, chemins, forêt, emplacements, agrandissement |
| `tycoon-parking` | parking, voitures, navette, passage piéton |
| `tycoon-deplacements` | trajets, collisions, modèles qui se traversent |
| `tycoon-essais` | choisir les tests critiques et éviter les répétitions à chaque modification |
| `tycoon-boutique` | Joyaux, échanges, achats réels et essais |
| `tycoon-retour` | Absences, gains gratuits et options ×2 ou ×3 |
| [`tycoon-notifications`](.claude/skills/tycoon-notifications/SKILL.md) | Rappels Android par défaut dès le concept, quota et ouverture de la bonne fiche |
| `tycoon-publicites` | Vidéos facultatives, car spécial et consentement |
| `tycoon-evenements` | Visite du décor, modèle de la zone de départ et animation |
| `tycoon-initiative` | Cadrage, choix délégués et amélioration utile |
| `tycoon-interface` | tout écran, fiche, bouton, réglage, texte |
| `tycoon-bugs` | avant une mécanique, ou devant un blocage |
| `direction-visuelle` | cadrage, personnages, modèles, animation |
| `simulation-unity` | règles, files, transports, sauvegarde |
| `mobile-tycoon` | squelette Unity, parcours des visiteurs, livraison |
| `intent-engine` | demande dictée ou ambiguë |

## À savoir

- La personne ne connaît peut-être rien à la programmation. Lui parler simplement, faire soi-même ce qui peut l'être, et ne demander que ce qu'elle seule peut faire : créer son compte Unity, accepter une installation, dire son idée.
- Les commandes `python -m usine …` se lancent depuis `IDLE_GAME_FACTORY`. Une production dure plusieurs minutes : la lancer en arrière-plan et attendre sa fin.
- Pendant la revue, une fenêtre de jeu s'ouvre et joue seule. Prévenir la personne : si elle passe derrière une autre fenêtre, le contrôle recommence.
- Un essai est discret : son faible, partie à part. Ouvrir un jeu avec `python -m usine essayer <jeu>`, jamais avec `Jouer.cmd`, réservé à la personne. Pas de nouveau jeu pour vérifier une correction.
- Pour un jeu déjà livré, lire [après la livraison](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/apres-livraison.md) avant de changer un bâtiment : la partie de la personne peut en dépendre.
- Si la personne bloque sur l'installation ou un mot, s'appuyer sur [AIDE.md](AIDE.md).
- Un jeu vit dans `Futurs_jeux/<identifiant>`. L'usine et le squelette servent à tous : n'y toucher que pour une correction utile à chaque jeu, suivie de `python -m usine controle`.
- Si le chemin du dépôt est long ou synchronisé (OneDrive), proposer de le placer dans un dossier court comme `C:/tycoon`.
- Pour une création ou une correction de jeu, appliquer le [plan d’équipe](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/equipe.md). Le pilote délègue les lots indépendants à plusieurs agents dans la limite des places disponibles. Il vérifie le partage des sources avec `python -B -m usine equipe` depuis `IDLE_GAME_FACTORY`, réserve les sources avec `python -B -m usine.lots` avant les écritures parallèles, rassemble les preuves et garde seul la main sur les validations partagées. Si la délégation est indisponible, couvrir les mêmes responsabilités et le signaler. Une simple consultation de contexte ne lance aucune équipe.
- Pour les jeux IDLE de Flo, chaque avancée locale validée doit être enregistrée, commitée et envoyée sur `Flombt/tycoon` sans attendre de nouveau rappel. Cette autorisation permanente vise les livrables partageables de la tâche, sur `main` par défaut. Activer [tycoon-publication](IDLE_GAME_FACTORY/.agents/skills/tycoon-publication/SKILL.md) et l’agent `suivi-publication` à chaque avancée et dès toute mention de push ou d’envoi sur le repo. Suivre le [contrôle Git](IDLE_GAME_FACTORY/validation/equipe/GIT.md) et confirmer chaque tâche sur GitHub. Respecter toute limite explicite du tour. Une simple consultation ou relecture reste en lecture seule.
- Ne déclarer vérifié que ce que `python -m usine etat` montre comme fait.

## Première minute et comparaison

Pour un jeu neuf, appliquer [tycoon-premiere-minute](IDLE_GAME_FACTORY/.agents/skills/tycoon-premiere-minute/SKILL.md) avant les modèles définitifs. Rejouer l’exemple de marina, de réseau ferroviaire ou d’aéroport si son cycle convient. Sinon, faire une scène de départ centrée sur la mécanique demandée. Relier la première décision à un effet mesurable sur le jeu livré.

Pour comparer deux révisions du kit sur des demandes identiques, suivre le [comparatif du premier prompt](IDLE_GAME_FACTORY/validation/premier-prompt/README.md).

## Prévenir les récidives

Appliquer [tycoon-capitalisation](IDLE_GAME_FACTORY/.agents/skills/tycoon-capitalisation/SKILL.md) dès qu’un bug ou une idée automatisable apparaît. Créer ou renforcer le skill pour toute procédure reproductible. Pour un problème important, créer un agent spécialisé si la responsabilité manque. Intégrer la prévention par défaut, inscrire le contrôle dans le registre et transmettre la preuve à `qa-capitalisation` avant livraison.
