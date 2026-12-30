# Mécaniques jouables du catalogue

Chaque exemple du catalogue associe une simulation à 30 pas par seconde, une scène Unity en portrait, une décision de gestion et deux contrôles rapides. Lancer le témoin dès le début, puis reprendre la règle et ses mesures dans le jeu du thème.

| Mécanique | Cycle et premier choix | Épreuves à regarder |
| --- | --- | --- |
| `marina` | Réserver un bateau et son ponton, embarquer, louer, revenir, encaisser et préparer la prochaine location. Ajouter une place équipée ou accélérer l’entretien. | Deux bateaux et un seul chenal. Retour, encaissement et effet de chaque achat. |
| `ferroviaire` | Desservir deux gares dans les deux sens. Doubler la voie ou augmenter le débit à quai. | Réservation des sections et des jonctions. Trajets opposés, attente et effet des achats. |
| `aeroport` | Réserver la piste et un poste, faire atterrir, préparer et faire repartir les avions. Ouvrir un autre poste ou accélérer le service au sol. | Piste et postes occupés sans recouvrement logique. Rotation complète et débit après achat. |

## Vérifier et jouer

Depuis `IDLE_GAME_FACTORY` sur un poste avec Unity 6000.2.13f1 et la cible Windows installée.

```powershell
python -B -m usine premiere-minute --mecanique marina --ouvrir
python -B -m usine premiere-minute --tout
```

Le lecteur est compilé dans un projet dédié du cache et réutilisé tant que ses sources restent identiques. Les trois modes sont accessibles dans le même lecteur. Le mode normal laisse le joueur cliquer sur les achats. Le rejeu part de l’état initial et compare soixante secondes simulées avec les deux achats et sans achat. Le dossier affiché contient le JSON et les captures de l’accueil, du service et de l’après-achat. `--sortie` permet de choisir un dossier neuf pour les conserver. Examiner les captures à la taille du jeu.

Avec un dossier créé par `usine nouveau`, `python -B -m usine premiere-minute "<dossier du jeu>"` choisit la mécanique si la demande correspond à un seul exemple. Le rapport est enregistré dans `Fabrique`. On peut préciser `--mecanique` si la demande mélange plusieurs activités. Pour un univers sans correspondance, concevoir une scène équivalente centrée sur son propre cycle de gestion.

Les contrôles logiques sont aussi exécutables sur un poste avec .NET 10, sans ouvrir l’éditeur.

```powershell
dotnet run --project validation/mecaniques/Scenarios.csproj -- --minute
```

## Adapter les scènes

Le [noyau C#](../../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Core/Mechanics/TransportPrototype.cs) peut être utilisé depuis le paquet Unity. Suivre la demande, le mouvement et les recettes avec ses états et ses repères. L’[exemple de scène](../../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park/Mechanics/TransportPreview.cs) montre comment lire ces états, faire l’achat sur la même session et animer un véhicule sur ses segments. Conserver un trajet stable lorsque le modèle arrive au terminus. Pour une production avec sauvegarde, rendre persistants la file, les réservations, les cycles et les achats, puis tester la reprise avec la simulation du jeu.

Les [repères JSON](reperes.json) sont la source des points de passage du témoin. Dupliquer le fichier pour adapter les coordonnées, conserver les identifiants des points utilisés par la simulation, puis lancer `usine premiere-minute --reperes "<copie.json>"`. L’[outil Blender](../atelier/reperes_mecaniques.py) crée des objets nommés sur ces mêmes points dans un nouveau fichier. Il convertit les axes et conserve le mètre comme unité.

```powershell
blender -b --factory-startup -t 2 --python-exit-code 1 -P atelier/reperes_mecaniques.py -- marina --sortie "../reperes-marina.blend"
```

La géométrie des témoins sert à vérifier l’implantation et le choix de gestion. Pour la livraison, utiliser des modèles propres au nouveau thème, tester le gabarit complet des véhicules et rejouer les cas sur le jeu assemblé. Les contrôles se complètent avec les guides [eau et navigation](../validation/maritime/README.md) et [réseau ferroviaire](../validation/premiere-partie/RESEAUX-DE-TRANSPORT.md).

## Mesurer le premier prompt

Pour comparer deux révisions avec la même demande, le même temps et le même modèle, utiliser le [comparatif du premier prompt](../validation/premier-prompt/README.md). Les captures d’un témoin éprouvent les outils communs. Le comparatif utilise des observations sur les jeux effectivement livrés à partir du prompt.
