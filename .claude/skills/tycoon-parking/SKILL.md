---
name: tycoon-parking
description: "Parking, voitures, navette et passage piéton d'un jeu tycoon : dix niveaux, dix modèles différents, circulation sans contact. À appliquer dès qu'il est question de parking, de voitures, d'arrivées de visiteurs, ou quand un jeu n'a pas de vrai parking."
---

# Parking des tycoons

Lire [parking.md](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/parking.md) : les dix niveaux, la circulation, les fichiers et les contrôles.

À retenir si l'on ne lit que ceci :

1. Appliquer [tycoon-accueil](../tycoon-accueil/SKILL.md) dès le concept. Choisir le modèle et la voie qui conviennent au site. Prévoir dix niveaux et une extension réalisable.
2. On arrive en voiture, on descend, on traverse au passage piéton, on repart avec sa voiture.
3. Un trajet se calcule en entier et ne part que si la voie est libre.
4. Changer une place ou un trajet dans `usine/parking.py`, puis refaire le modèle : tout le reste suit.
5. Regarder `8-parking-01.png` à `8-parking-10.png` avant de livrer.
