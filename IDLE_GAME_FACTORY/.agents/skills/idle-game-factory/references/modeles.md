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

`place(...)` pose un visiteur avec son trajet, `employe(...)` un membre de l'équipe, `mobile(nom, sorte, pivot, vitesse)` une pièce animée (`rotation`, `toupie`, `houle`, `balance`). Un exemple complet et vérifié : [montagnes_russes.py](../../../../exemples/modeles/montagnes_russes.py), circuit à véhicules de cinq niveaux. Pour une autre famille, lire le gabarit voisin de `atelier/gabarits.py` avant d'écrire : quelques fonctions suffisent.

Dans le concept, l'installation prend `"decor3d": "fusee"`. Sur un `circuit`, `monture` choisit le véhicule de chaque visiteur (`wagon`, `kart`, `bouee`, `barque`, `cheval`…) : il suit la pente et le virage de la ligne donnée à `place`.

Ordre de travail qui marche :

1. Une fonction calcule la ligne de l'action (rail, câble, toboggan) à partir du niveau et de l'emprise. Tout le reste en découle : supports, bords, trajet.
2. Le quai devant, entrée à gauche en `-l/4`, sortie à droite en `+l/4`, aux mêmes endroits à tous les niveaux.
3. Une pièce maîtresse par niveau, avec `with part('Nom'):` pour que les messages la désignent.
4. Construire, regarder la planche, corriger. Compter 10 à 30 secondes par essai.

Si le modèle peut servir à d'autres thèmes, l'ajouter à `atelier/gabarits.py`, à la liste de [concept.md](concept.md) et aux pictogrammes de `usine/unity.py`.

## Contrôles automatiques

Nombre de places, emprise, hauteur, triangles, trajets qui traversent un mur, pieds sur le sol, espacement des visiteurs, silhouette assez différente d'un niveau à l'autre, orientation et taille exactes après import dans Unity.

## Ce qui se juge à l'œil

- Le niveau 1 a l'air modeste mais fini, le niveau 5 donne envie.
- Les visiteurs sont dans le bassin, sur le siège, sous la douche, pas à côté.
- La façade et l'action se voient depuis la caméra du jeu.
- Toits, garde-corps, escaliers et eau sont soignés.

Les `.blend` éditables sont dans `Fabrique/Blender`. Une retouche à la main serait perdue à la prochaine construction : la reporter dans le gabarit.
