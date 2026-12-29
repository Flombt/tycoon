# Tycoon

Ce dépôt sert à fabriquer un jeu mobile de gestion complet à partir d'une phrase, au niveau de la station de ski qui sert de référence. La personne veut un jeu jouable dès la première livraison, sans valider les étapes ni redemander les mêmes corrections.

## Marche à suivre

1. **Préparer le PC.** Depuis `IDLE_GAME_FACTORY` : `python -m usine poste`. Pour chaque outil manquant, donner la commande affichée et l'exécuter avec l'accord de la personne. Le compte et la licence Unity se créent par elle. Puis `python -m usine controle` : la première fois, il ouvre le squelette dans Unity une à trois minutes.
2. **Suivre [le skill de l'usine](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md)**, dans l'ordre. Il suffit pour créer, reprendre ou faire évoluer un jeu.
3. **Avant d'écrire le concept**, regarder les captures du [niveau attendu](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/niveau-attendu.md) et lire les [décisions déjà prises](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/decisions.md).
4. **Ne pas refaire les erreurs déjà faites.** Quatre fiches d'une page : [terrain et chemins](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/terrain.md), [parking](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/parking.md), [déplacements et collisions](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/deplacements.md), [leçons](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/lecons.md). Avant d'ajouter ou de modifier une mécanique, chercher le cas dans [BUGS-ET-CORRECTIONS](BUGS-ET-CORRECTIONS/README.md).
5. **Modeler deux à quatre attractions propres au jeu**, vedette comprise. Le catalogue seul donne un jeu correct, pas un jeu au niveau du ski.
6. **Regarder les captures de la revue** comme un joueur, parking compris, corriger, puis livrer `Jouer.cmd`.

## Ce qui ne se négocie pas

- Un vrai parking en dix niveaux, dix modèles différents, en bas du premier écran. Il est fourni.
- Un terrain qui s'agrandit avec chaque bâtiment, sans emplacement annoncé ni pancarte « + ».
- Un sol d'un seul tenant, des chemins droits, un parvis net devant chaque bâtiment.
- Personne ne traverse le décor, aucun modèle ne rentre dans un autre.
- Pas de texte parasite, jamais la différence entre un prix et le solde, toujours « Tout au maximum » dans les réglages.

Ne pas lire tout le dépôt : le skill dit quoi ouvrir et quand. Pour comprendre comment les pièces s'emboîtent, le [squelette](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/squelette.md) tient en une page.

## Skills

| Skill | Quand |
| --- | --- |
| `idle-game-factory` | créer, reprendre, faire évoluer un jeu |
| `tycoon-terrain` | sol, chemins, forêt, emplacements, agrandissement |
| `tycoon-parking` | parking, voitures, navette, passage piéton |
| `tycoon-deplacements` | trajets, collisions, modèles qui se traversent |
| `tycoon-essais` | avant d'ouvrir un jeu ou de lancer un essai |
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
- Un seul Claude suffit. Les agents de `.claude/agents` servent à modeler plusieurs attractions à la fois ou à obtenir un regard neuf sur les captures ; règles de partage dans [équipe](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/equipe.md).
- Ne déclarer vérifié que ce que `python -m usine etat` montre comme fait.
