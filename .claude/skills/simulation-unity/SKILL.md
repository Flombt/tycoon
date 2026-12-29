---
name: simulation-unity
description: Ajouter ou corriger une règle de simulation d'un tycoon (files, réservations, achats, trajets, sauvegardes, gains hors ligne, nouvelle façon de jouer) sans casser le moteur commun.
---

# Simulation

Le moteur est `MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Core`, en C# sans Unity. Il est éprouvé hors d'Unity par `IDLE_GAME_FACTORY/banc`, en quelques secondes.

## Invariants

- Une place est réservée par une seule personne. Une file pleine bloque l'entrée avec une issue définie. Une sortie avant le service rend la réservation. Rejouer un signal de fin laisse le visiteur dans un état cohérent.
- Le guichet encaisse une fois, et seulement s'il peut attribuer une place.
- Pour chaque achat : calculer le prix, valider solde et déblocage, puis débiter et améliorer ensemble. Cas à tester : double appui, solde exactement égal au prix.
- Identifiants stables pour tout ce qui est sauvegardé. Une ancienne partie s'ouvre toujours.
- Gains hors ligne : heure future, heure absente et même intervalle rejoué ne créditent rien de trop.
- Un seul propriétaire de la position sur chaque trajet. L'image suit.
- Le résultat ne dépend pas du nombre d'images par seconde. Horloge et graine sont injectées dans les essais.

## Ajouter une règle

1. Écrire la règle dans `Core/`, l'image dans `Park/`.
2. Ajouter l'épreuve qui échoue sans elle dans `banc/Epreuves.cs`.
3. `python -m usine controle`, puis `python -m usine produire <jeu>` jusqu'à la revue.
4. Si le défaut pouvait toucher un autre jeu, une ligne dans `defauts.json`.
