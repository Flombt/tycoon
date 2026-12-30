---
name: tycoon-terrain
description: Terrain, chemins et agrandissement de la carte dans un jeu de la famille tycoon. À appliquer pour tout ce qui touche au sol, aux allées, aux clairières, à la forêt, aux emplacements de bâtiments, à l'ouverture d'une zone, ou quand des chemins se superposent, clignotent ou montrent des raccords.
---

# Terrain des tycoons

Lire [terrain.md](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/terrain.md) : règles, refus déjà reçus, fichiers concernés et contrôles, avec une image avant, pendant et après.

À retenir si l'on ne lit que ceci :

1. Aucun emplacement montré d'avance : ni parcelle, ni piquet, ni pancarte « + », ni zone à toucher. La forêt couvre ce qui n'est pas acheté.
2. Le terrain grandit avec chaque bâtiment, à sa taille, relié au chemin existant.
3. Un seul sol : réunir les surfaces, puis dessiner les bords. Jamais des bandes ou des modèles de chemin superposés.
4. Appliquer [tycoon-exploration](../tycoon-exploration/SKILL.md). Répartir les quartiers sur les côtés, avec des segments nets et un parvis par bâtiment.
5. Chacun marche sur un chemin dessiné. Le dessin et le trajet viennent de la même liste.
6. Composer le paysage par secteurs avec le [kit paysage](../../../KIT_PAYSAGE/README.md) : silhouettes variées, bords habillés, futures parcelles fondues dans le décor. Sans `Paysage.json`, le jeu garde une grille d’un seul arbre.
7. Vérifier avec la revue de l'usine, puis regarder `2-terrain-apres.png` et `5-vue-large.png`.

## Paysage et maquette

La maquette initiale reprend les essences, mélanges, tailles et poses individuelles du kit. Les groupes procéduraux restent indicatifs avant le premier passage dans Unity. Si le jeu utilise le kit, contrôler les deux états du plan dans `Fabrique/revue/paysage-accueil.csv` et `paysage-parc.csv`. Les maquettes de revue réutilisent les positions du lecteur et sa caméra.

Dans `projection.json`, distinguer les éléments actifs, les pieds projetés à l’écran et les masquages possibles de l’office. Comparer les densités par quartier en tenant compte des zones encore fermées. Seule la capture permet de juger l’effet du feuillage réel et de l’éclairage.
