# Après la première livraison

La personne joue, puis demande des changements. Une demande se règle à un seul endroit, puis `python -m usine produire <jeu>` refait les étapes touchées.

## Où agir

| Demande | Où |
| --- | --- |
| Nom, couleurs, ciel, décor | `titre`, `ambiance` dans `Fabrique/concept.json` |
| « Trop lent », « trop facile » | `duree_h` dans le concept, jamais un prix à la main |
| Une attraction plus grande, plus belle | son modèle dans `Fabrique/modeles/`, son `emprise` et sa `hauteur` dans le concept |
| Un bâtiment ou une zone de plus | `installations` ou `zones` dans le concept, avec la précaution ci-dessous |
| Musique, ambiance | `sons` dans le concept, `son` d'un bâtiment |
| Un écran, un bouton, un texte | squelette, dossier `Park/` : tous les jeux en profitent |
| Quelqu'un se bloque ou traverse quelque chose | [corriger.md](corriger.md), puis [deplacements.md](deplacements.md) |

## Protéger la partie de la personne

- Ajouter, retirer, renommer (`id`) ou changer l'ordre d'un bâtiment rend l'ancienne partie illisible. Le jeu la met de côté sans l'effacer, puis en commence une neuve.
- **Le dire avant de le faire**, si la personne a déjà joué. « Tout au maximum » permet de voir le résultat sans rien rejouer.
- Changer un titre, une couleur, un modèle ou un son garde la partie.
- Nouvelle règle dans le moteur : augmenter le schéma de sauvegarde et convertir l'ancien, comme le fait `ParkSession.Restore` pour le premier.

## Lire un retour

- Une capture entourée vaut une demande précise : corriger ce point, puis chercher le même défaut ailleurs dans le jeu.
- « C'est moche » ou « c'est bizarre » : regarder la capture, nommer la cause en une phrase, corriger. Ne pas demander une liste.
- Une remarque qui vaut pour tous les jeux devient une règle : contrôle dans l'usine, ligne dans [defauts.json](../../../../defauts.json), phrase dans [decisions.md](decisions.md). La personne ne doit pas la répéter au jeu suivant.
- [Cibler les tests critiques](essais.md) sur ce qui a changé. Réutiliser les résultats encore valables. Une retouche de texte ne justifie pas de relancer un test d’endurance.

## Conserver le travail

`Futurs_jeux` n'est pas envoyé avec ce dépôt. Pour garder un jeu, proposer une copie du dossier ou un dépôt à lui ; `Fabrique/` suffit pour tout reconstruire, `Library/` et `Builds/` se refont.
