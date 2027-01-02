# Mobile Tycoon Framework

Pour créer ou reprendre un tycoon mobile Unity, intégrer des modèles ou vérifier une livraison, consulter le [skill commun Mobile Tycoon](.agents/skills/mobile-tycoon/SKILL.md).

Pour créer un jeu complet à partir d'une phrase, passer par l'[IDLE GAME FACTORY](../IDLE_GAME_FACTORY/START_HERE.md) : elle utilise ce paquet et produit tout le reste.

Socle commun des jeux de ce dépôt. Le paquet `com.flo.mobile-tycoon` 0.2.0 contient des composants génériques pour les trajets, la simulation, le stockage, la caméra, l'interface et les gestes, dans `Runtime`. S'y ajoutent `Core` (le moteur de parc, sans dépendance à Unity, éprouvé aussi hors d'Unity) et `Park` (le jeu : monde, foule, interface, sons, revue), utilisés par l'usine. Le projet de référence utilise Unity 6000.2.13f1. La station de ski garde sa simulation, ses règles et ses ressources propres.

Le [guide de démarrage](START_HERE.md) présente la scène témoin et la commande pour créer un jeu dans `Futurs_jeux`.

## Utiliser le paquet

Le générateur intègre une copie du paquet dans chaque jeu. Pour essayer les composants depuis un projet déjà créé, ajoute la dépendance au `Packages/manifest.json` d'un projet Unity placé à la racine du dépôt, aux côtés du framework.

```json
"com.flo.mobile-tycoon": "file:../../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon"
```

Le chemin part du dossier `Packages` du jeu. Adapte-le si le projet Unity se trouve plus bas. Le paquet déclare le système d'entrée Unity 1.14.2 et les modules Unity qu'il utilise. Si le jeu utilise un fichier `.asmdef`, ajoute la référence `MobileTycoon` à l'assemblage appelant.

Construis un `RoadPath` à partir d'au moins deux `Vector3` et d'un rayon de virage positif ou nul. `Position(distance)` interpole suivant la longueur parcourue et borne la distance aux extrémités. `Direction(distance)` échantillonne des deux côtés du point. Partage le même tracé entre la logique de déplacement et sa représentation visuelle.

## Effets météo

Le paquet fournit une [pluie d’eau et une pluie de météorites](Packages/com.flo.mobile-tycoon/Runtime/Weather/README.md), prêtes à insérer entre la vue du jeu et le HUD.

## Mémoire de production

Lis le [retour d'expérience](RETOUR-EXPERIENCE.md) avant de reprendre une mécanique, un choix d'interface ou une méthode de validation.
