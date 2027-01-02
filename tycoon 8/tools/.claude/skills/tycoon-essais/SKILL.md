---
name: tycoon-essais
description: Choisir les tests critiques d’un jeu idle ou tycoon, éviter les essais longs redondants et vérifier le jeu sur une partie isolée à faible volume. Appliquer avant une création, une reprise, une correction, une revue ou une livraison.
---

# Essais des tycoons

Lire [essais.md](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/essais.md).

**Commencer par un ou deux tests critiques** selon la gravité et la probabilité d’échec. Réutiliser les résultats encore valides. Un test d’endurance se justifie par un défaut susceptible d’apparaître avec le temps ou par une demande explicite. Arrêter dès que le résultat attendu est établi.

1. Ouvrir un jeu avec `python -m usine essayer <jeu>` à faible volume. Ajouter `--volume 0` si le silence est demandé, y compris aux relances. Ne pas modifier le volume des autres applications ni utiliser `Jouer.cmd` pour un essai.
2. Ne jamais toucher à la partie de la personne.
3. Prévenir avant d'ouvrir une fenêtre, et ne rien lancer de lourd pendant la revue.
4. Reprendre un jeu existant pour vérifier une correction.
5. Dire « non vérifié » pour ce qui ne l'a pas été.
