---
name: tycoon-parking
description: "Parking, voitures, navette et passage piéton d'un jeu tycoon : bibliothèque de 27 configurations en dix niveaux, choisies selon le thème, le relief, l'espace et l'affluence, avec leur route, leurs allées et leur entrée. À appliquer dès qu'il est question de parking, de voitures, d'arrivées de visiteurs, ou quand un jeu n'a pas de vrai parking."
---

# Parking des tycoons

Suivre le [contrat commun](../../../IDLE_GAME_FACTORY/.agents/skills/tycoon-parking/SKILL.md) : choix automatique, règles mesurées, ajout d'une configuration.

À retenir si l'on ne lit que ceci :

1. Appliquer [tycoon-accueil](../tycoon-accueil/SKILL.md) dès le concept et décrire le terrain dans `parking.terrain`. Le plan se choisit seul.
2. On arrive en voiture, on descend, on traverse au passage piéton, on repart avec sa voiture.
3. Un trajet se calcule en entier et ne part que si la voie est libre.
4. Corriger le plan dans `usine/parkings/`, puis refaire le modèle : tout le reste suit.
5. Regarder `8-parking-01.png` à `8-parking-10.png` avant de livrer.
