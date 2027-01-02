# Corriger

Chercher d'abord le symptôme dans [defauts.json](../../../../defauts.json) : `python -m usine controle` relit aussi ce registre. Puis dans les [leçons](lecons.md) et les [fiches de bugs du ski](../../../../../BUGS-ET-CORRECTIONS/README.md) : le cas a souvent déjà été vécu.

| Refus | Où agir |
| --- | --- |
| Concept | `Fabrique/concept.json` |
| Carte | emprises trop grandes ou trop de bâtiments dans une zone ; sinon `usine/carte.py` |
| Modèles | gabarit nommé dans le message |
| Économie | paliers trop proches, attraction trop courte ; attente dans les dix premières minutes : réglage `elan` des vingt premiers prix ; sinon les règles de `usine/economie.py` |
| Simulation | moteur `MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Core`, éprouvé par `banc/` |
| Sol, chemins, forêt | [terrain.md](terrain.md), `Core/ParkSession.Paths.cs` et `Park/ParkGround.cs` |
| Voitures, piétons, navette | [parking.md](parking.md) : trajets dans `usine/parking.py`, circulation dans `Core/ParkSession.Traffic.cs` |
| Contact ou traversée | [deplacements.md](deplacements.md) |
| Paysage | recette `Assets/Jeu/Donnees/Paysage.json`, vues de `Fabrique/paysage/`, puis recompiler |
| Revue 3D | gabarit ou pièce nommés, refaire `analyser` pour ce seul bâtiment. Vue non lue : l’ouvrir et compléter `vision.json` |
| Regard extérieur | la source du défaut décrit, puis captures et jugement à refaire. Jamais le constat |
| Preuves | `Fabrique/demarche.json`, cases nommées dans le refus |
| Compilation | message C# du journal `Fabrique/unity-revue.log` |
| Revue | interface et rendu, dossier `Park/` du paquet. Gestes ignorés ou boutons introuvables d'un coup : le PC était trop chargé, relancer sans autre fabrication à côté |

## Méthode

1. Reproduire avec le contrôle qui a refusé, pas avec une hypothèse.
2. Corriger la cause. Ne jamais relâcher une limite pour faire passer un contrôle, sauf si le contrôle lui-même est faux : le démontrer alors avec un cas mesuré.
3. Rejouer le cas qui échouait et [cibler le risque voisin](essais.md) le plus plausible selon le changement. Élargir les tests si le résultat reste incertain.
4. Si le défaut pouvait toucher un autre jeu, ajouter le contrôle et une ligne à `defauts.json`.
5. `python -m usine controle` avant de finir quand l'usine ou le framework a changé.

## Après trois échecs sur le même défaut

La chaîne affiche « MÊME REFUS 3 FOIS ». Changer d'approche plutôt que de réglage : places, files, mode ou gabarit. En économie, fixer les places avant les prix. Si le jeu reste bloqué, ne rien livrer et dire précisément ce qui manque.

## Ajouter une mécanique

Règles dans `Core/`, image dans `Park/`, épreuve dans `banc/Epreuves.cs`. Une place réservée est toujours rendue, un seul propriétaire décide de la position d'un personnage, et tout trajet est calculable depuis l'état sauvegardé.
