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

Le lecteur est compilé dans un projet dédié du cache et réutilisé tant que ses sources restent identiques. `--tout` rejoue les trois transports du catalogue. Le mode normal laisse le joueur cliquer sur les achats. Chaque transport compare quatre parties de soixante secondes depuis le même état. Observer la rotation de référence, puis les achats de capacité, de cadence et de tarif au café. Le dernier doit augmenter les recettes sans changer le nombre de ventes ou les trajets. Le tarif d’une boisson déjà commandée est conservé. Le JSON accompagne cinq vues du transport (accueil, office, service, café et après achat) et trois du parc (accueil, service et après achat). `--sortie` permet de choisir un dossier neuf pour les conserver. Examiner les captures à la taille du jeu.

Dès que le jeu possède un concept et une carte à jour, `python -B -m usine premiere-minute "<dossier du jeu>"` choisit le mode `parc`. On peut aussi le préciser avec `--mecanique parc`. Le lecteur utilise des volumes et des tarifs provisoires. Examiner le premier gain, le coût des deux choix et l’effet de chacun face au témoin sans achat. Confirmer ensuite ces effets avec les modèles et les tarifs réels du jeu.

La maquette sans Blender utilise la durée de préparation du concept. Après tarification, `ParkSpec.OpenForVisitors()` cherche une arrivée animée et conserve le même calendrier pour le banc et le joueur. Les sept profils partent d’une copie de cet état. La simulation à 60 et 180 secondes de `Fabrique/equilibre.json` donne `amorce_s` et la première vente de chaque métier. La revue les compare aux pas du lecteur. Un premier paiement ne correspond pas nécessairement à un billet. Une prestation peut être encaissée avant le prochain passage au guichet.

Avant la création de la carte, le mode automatique cherche une correspondance unique entre la demande et les trois transports. En cas d’ambiguïté, indiquer `--mecanique`. Les preuves restent dans `Fabrique` ou dans le dossier neuf indiqué par `--sortie`.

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
