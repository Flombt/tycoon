# Tycoon

Ce dépôt sert à fabriquer un jeu mobile de gestion complet à partir d'une phrase, au niveau de la station de ski qui sert de référence. La personne veut un jeu jouable dès la première livraison, sans valider les étapes ni redemander les mêmes corrections.

## Marche à suivre

1. **Préparer le PC.** Depuis `IDLE_GAME_FACTORY` : `python -m usine poste`. Pour chaque outil manquant, donner la commande affichée et l'exécuter avec l'accord de la personne. Le compte et la licence Unity se créent par elle. Puis `python -m usine controle` : la première fois, il ouvre le squelette dans Unity une à trois minutes.
2. **Suivre [le skill de l'usine](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md)**, dans l'ordre. Il suffit pour créer, reprendre ou faire évoluer un jeu.
3. **Avant d'écrire le concept**, regarder les captures du [niveau attendu](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/niveau-attendu.md) et lire les [décisions déjà prises](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/decisions.md).
4. **Ne pas refaire les erreurs déjà faites** : les deux règles de [terrain](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/terrain.md) et les [leçons](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/lecons.md) tiennent en une page chacune. Avant d'ajouter ou de modifier une mécanique, chercher le cas dans [BUGS-ET-CORRECTIONS](BUGS-ET-CORRECTIONS/README.md).
5. **Modeler deux à quatre attractions propres au jeu**, vedette comprise. Le catalogue seul donne un jeu correct, pas un jeu au niveau du ski.
6. **Regarder les captures de la revue** comme un joueur, corriger, puis livrer `Jouer.cmd`.

Ne pas lire tout le dépôt : le skill dit quoi ouvrir et quand. Pour comprendre comment les pièces s'emboîtent, le [squelette](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/squelette.md) tient en une page.

## Skills

| Skill | Quand |
| --- | --- |
| `idle-game-factory` | créer, reprendre, faire évoluer un jeu |
| `tycoon-terrain` | sol, chemins, forêt, emplacements, agrandissement |
| `tycoon-interface` | tout écran, fiche, bouton, réglage, texte |
| `tycoon-bugs` | avant une mécanique, ou devant un blocage |
| `direction-visuelle` | cadrage, personnages, modèles, animation |
| `simulation-unity` | règles, files, transports, sauvegarde |
| `mobile-tycoon` | squelette Unity, parcours des visiteurs, livraison |
| `intent-engine` | demande dictée ou ambiguë |

## À savoir

- Les commandes `python -m usine …` se lancent depuis `IDLE_GAME_FACTORY`. Une production dure plusieurs minutes : la lancer en arrière-plan et attendre sa fin.
- Pendant la revue, une fenêtre de jeu s'ouvre et joue seule. Prévenir la personne : si elle passe derrière une autre fenêtre, le contrôle recommence.
- Un jeu vit dans `Futurs_jeux/<identifiant>`. L'usine et le squelette servent à tous : n'y toucher que pour une correction utile à chaque jeu, suivie de `python -m usine controle`.
- Si le chemin du dépôt est long ou synchronisé (OneDrive), proposer de le placer dans un dossier court comme `C:/tycoon`.
- Un seul Claude suffit. Les agents de `.claude/agents` servent à modeler plusieurs attractions à la fois ou à obtenir un regard neuf sur les captures ; règles de partage dans [équipe](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/equipe.md).
- Ne déclarer vérifié que ce que `python -m usine etat` montre comme fait.
