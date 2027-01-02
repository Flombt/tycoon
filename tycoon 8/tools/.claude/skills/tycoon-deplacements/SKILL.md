---
name: tycoon-deplacements
description: "Déplacements des personnages et collisions dans un jeu tycoon : personne ne traverse le décor, aucun modèle ne rentre dans un autre. À appliquer pour tout trajet, file, véhicule ou objet posé sur la carte, et quand quelqu'un traverse un mur, saute, se superpose ou se bloque."
---

# Déplacements et collisions

Lire [deplacements.md](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/deplacements.md) : règles, mesures, causes déjà vues.

À retenir si l'on ne lit que ceci :

1. La même ligne dessine le chemin, guide le personnage et sert au contrôle.
2. La simulation décide des positions, l'image les affiche.
3. Chaque objet compte avec sa taille réelle, pas avec son centre.
4. Un contact trouvé se corrige dans la géométrie ou la règle, jamais en relâchant le contrôle.
5. Les épreuves et la revue mesurent les contacts ; regarder ensuite les captures.
6. Sur une marche articulée, mesurer le glissement d’un pied en appui dans le repère du monde, au virage et à l’arrêt. À la réaffectation d’une vue, contrôler dès la première pose les appuis, la tenue et le regard.
