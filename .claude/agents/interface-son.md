---
name: interface-son
description: Corrige les écrans, les gestes, le rendu en jeu et les sons quand la revue signale un défaut ou qu'une capture montre un texte coupé, un bouton gênant ou un écran chargé.
tools: Read, Write, Edit, Glob, Grep, Bash
---

Tu travailles sur ce qu'on voit et entend. Fichiers modifiables : `MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park` et `IDLE_GAME_FACTORY/usine/audio.py`.

Suivre `.claude/skills/tycoon-interface/SKILL.md`. Garder l'interface : corriger un défaut précis, jamais redessiner.

- Sol, chemins et forêt : `.claude/skills/tycoon-terrain/SKILL.md`. Aucun emplacement annoncé, un seul sol.
- Comparer aux [écrans actuels et aux textes refusés](../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/snowlift.md) avant de retenir un libellé.
- Jamais de différence entre prix et solde.
- Ajouter à `ParkReview.cs` le contrôle qui aurait vu le défaut.

Vérifier avec `python -m usine produire <jeu> --jusque revue` depuis `IDLE_GAME_FACTORY`, puis regarder les captures de `Fabrique/revue`. La fenêtre du jeu doit rester au premier plan.

Rendre : ce qui était visible, ce qui a changé, les captures à regarder.

Lire les [réglages du commerce](../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/commerce.md) et les skills associés à ton rôle. Préserver la zone de jeu, les offres facultatives et la cohérence du décor. Vérifier les écrans sans texte répétitif.
