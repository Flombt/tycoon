# Modèles 3D

`python -m usine modeles <jeu> <id> --vue <dossier>` construit un bâtiment et produit une seule planche avec ses cinq niveaux et des visiteurs en place. La regarder une fois ; ne pas multiplier les rendus.

## Ajouter un modèle propre à un jeu

Créer `Fabrique/modeles/<nom>.py` :

```python
from gabarits import *

@gabarit('fusee')
def fusee(n):              # n : niveau, de 1 à 5
    C, F, l, p, k = s.C, s.F, s.l, s.p, s.k      # couleurs, façade (vers -Y), largeur, profondeur, places
    ...
```

`python -m usine atelier` liste toutes les briques, `python -m usine atelier garde poutre` donne leurs paramètres.

Pour une visite à pied surélevée, `coursive(L, demi)` pose le plancher, les garde-corps et les appuis le long de la même ligne que le trajet donné à `place`.

`place(...)` pose un visiteur avec son trajet, `employe(...)` un membre de l'équipe, `mobile(nom, sorte, pivot, vitesse)` une pièce animée (`rotation`, `toupie`, `houle`, `balance`). Un exemple complet et vérifié : [montagnes_russes.py](../../../../exemples/modeles/montagnes_russes.py), circuit à véhicules de cinq niveaux. Pour une autre famille, lire le gabarit voisin de `atelier/gabarits.py` avant d'écrire : quelques fonctions suffisent.

Dans le concept, l'installation prend `"decor3d": "fusee"`. Sur un `circuit`, `monture` choisit le véhicule de chaque visiteur (`wagon`, `kart`, `bouee`, `barque`, `cheval`…) : il suit la pente et le virage de la ligne donnée à `place`.

Ordre de travail qui marche :

1. Une fonction calcule la ligne de l'action (rail, câble, toboggan) à partir du niveau et de l'emprise. Tout le reste en découle : supports, bords, trajet.
2. Le quai devant, entrée à gauche en `-l/4`, sortie à droite en `+l/4`, aux mêmes endroits à tous les niveaux.
3. Une pièce maîtresse par niveau, avec `with part('Nom'):` pour que les messages la désignent.
4. Construire, regarder la planche, corriger. Compter 10 à 30 secondes par essai.

Si le modèle peut servir à d'autres thèmes, l'ajouter à `atelier/gabarits.py`, à la liste de [concept.md](concept.md) et aux pictogrammes de `usine/unity.py`.

## Finition automatique

`atelier/finition.py` passe sur chaque niveau avant les contrôles. Elle applique les échelles, remonte les pièces enterrées, ferme les volumes percés, ramène dans la parcelle ce qui dépasse un peu, sépare les faces superposées, dégage une plante posée dans un passage et fixe une enseigne qui flotte. Elle range aussi les planchers sous le nom « Sol » et les sièges occupés sous « Assise ». Inutile de refaire ces réglages dans un gabarit.

## Avant l'intégration : la revue 3D

1. `python -B -m usine.qa3d declarer <jeu> tous` mesure sans image, en une à deux minutes pour douze bâtiments. La commande déclare les assemblages que la mesure prouve et liste le reste.
2. Corriger dans le modèle chaque point listé, puis recommencer jusqu'à zéro.
3. Seulement ensuite, `analyser`, relire les images et `conclure`. Les images coûtent plusieurs minutes par bâtiment : ne pas les produire tant que l'étape 1 signale un point. `analyser` s'arrête d'ailleurs avant les images quand un défaut grave est mesuré ; `--images` les force pour comprendre un cas.

## Contrôles automatiques

Nombre de places, emprise, hauteur, triangles, trajets qui traversent un mur, pieds sur le sol, espacement des visiteurs, silhouette assez différente d'un niveau à l'autre, orientation et taille exactes après import dans Unity.

## Ce qui se juge à l'œil

- Le niveau 1 a l'air modeste mais fini, le niveau 5 donne envie.
- Les visiteurs sont dans le bassin, sur le siège, sous la douche, pas à côté.
- La façade et l'action se voient depuis la caméra du jeu.
- Toits, garde-corps, escaliers et eau sont soignés.

Les `.blend` éditables sont dans `Fabrique/Blender`. Une retouche à la main serait perdue à la prochaine construction : la reporter dans le gabarit.
