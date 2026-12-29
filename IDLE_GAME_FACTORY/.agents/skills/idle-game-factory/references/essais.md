# Essayer un jeu sans gêner

## Le son est faible par défaut

Pendant un essai lancé par Claude, le jeu joue à 8 % du volume normal. La personne est souvent à côté : un essai trop fort l'a déjà dérangée.

- La revue de `produire` applique ce volume seule, et refuse un essai trop fort.
- Pour ouvrir le jeu soi-même : `python -m usine essayer <jeu>`. Volume faible, fenêtre 486 × 864, partie à part dans `Fabrique/essai`.
- Ne pas lancer `Jouer.cmd` ni `Tycoon.exe` directement pour un essai : c'est la version de la personne, à son volume et avec sa partie.
- `--volume 0` coupe le son. Monter le volume seulement si la personne veut écouter.
- Le volume d'essai ne change ni les réglages du jeu ni le volume de Windows. Ne pas baisser la musique dans le jeu pour obtenir un essai discret.

## Une seule fenêtre à la fois

- La revue ouvre une fenêtre pendant deux à trois minutes. Prévenir la personne avant.
- Fenêtre masquée : les gestes sont perdus et l'essai recommence, trois fois au plus.
- Ne rien lancer de lourd en même temps, ni Blender ni une autre compilation : le jeu ralentit et des gestes échouent sans vrai défaut.
- Fermer seulement les programmes qu'on a lancés soi-même.

## Refaire le minimum

| Changement | Essai suffisant |
| --- | --- |
| Texte d'une fiche de ce dépôt | `python -m usine controle` |
| Un modèle | `python -m usine modeles <jeu> <id> --vue <dossier>`, regarder la planche, puis `produire` |
| Prix, durées, places | `produire --jusque epreuves`, sans ouvrir de fenêtre |
| Écran, caméra, son, sol | `produire`, puis regarder les captures touchées |
| Moteur, circulation, usine | `controle`, puis `produire` sur un jeu existant |

Ne pas fabriquer un nouveau jeu pour vérifier une correction : reprendre un jeu existant. `produire` ne refait que les étapes touchées.

## Ce que chaque contrôle prouve

| Contrôle | Prouve | Ne prouve pas |
| --- | --- | --- |
| Modèles | places, tailles, trajets qui évitent les murs, niveaux différents | que c'est beau |
| Économie | achats possibles pour cinq profils de joueur | que c'est amusant |
| Épreuves | personne figé, aucun contact, sauvegarde fidèle | l'image |
| Revue | gestes, fiches, tailles d'écran, reprise, fluidité sur ce PC | un téléphone |
| Captures regardées | thème, sol, chemins, lisibilité | le mouvement |

Ce qui n'est dans aucune ligne se dit « non vérifié » : sons écoutés, téléphone, autre PC.
