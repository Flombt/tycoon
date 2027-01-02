# Clés en Main, version Unity

Double-cliquer sur `Jouer.command`, ou ouvrir `Builds/Mac/Tycoon.app`. Rien à installer pour jouer.

Mêmes règles, prix, textes, modèles, interface et sons que la version web du dossier parent. À jour de la révision `74f8ed7` du dépôt `Flombt/tycoon` (commit 116, 1er janvier 2027). La sauvegarde est à part, dans `~/Library/Application Support/com.flo.tycoon.cles_en_main/` : la partie commencée dans le navigateur n'est pas reprise.

## Dossiers

| Dossier | Contenu |
|---|---|
| `Assets/Jeu/Config/` | `Site.cs` : quartiers, biens, objectifs ; `Prices.cs` : prix **calculés**, à ne pas modifier à la main |
| `Assets/Jeu/Core/` | Règles, sans dépendance à Unity : `Session` (la ville), `Layout` (trajets), `Wallet` (joyaux), `Store` (sauvegarde), `State`, `Js` (calculs identiques à ceux du navigateur) |
| `Assets/Jeu/View/` | Rendu 3D : `Gl` et ses deux shaders (moteur), `Kit` et `Models` (modèles calculés), `World` (ville), `Campagne` (champs, animaux, terrains en attente ; propre à Unity), `CameraRig` (cadrage calculé d'après le volume du lieu), `Places` (place des cadrans, sans se toucher ni passer sous un bouton), `Overlay` (leur dessin, les flèches), `Fenetre` (réglages de macOS) |
| `Assets/Jeu/UI/` | Interface : `Pages` (contenu des fiches), `Hud` et `Hud.uss` (style), `Balises`, `Svg`, `Icons`, `Polices` |
| `Assets/Jeu/Audio/` | `Sound.cs` : sons et musique calculés |
| `Assets/Jeu/Main.cs` | Boucle de jeu, gestes, sauvegarde, assemblage |
| `Assets/Jeu/Capture.cs` | Joue une partie tout seul et photographie l'écran |
| `Assets/Jeu/Editor/Build.cs` | Crée la scène et compile |
| `Tests/` | Contrôles des règles et comparaison avec le web |

Chaque fichier C# porte le nom du fichier JavaScript dont il vient.

## Compiler

Unity 6000.2.13f1, menu **Jeu > Compiler pour Mac**, ou depuis ce dossier :

```sh
~/Unity/6000.2.13f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -quit -buildTarget OSXUniversal -projectPath "$PWD" -executeMethod Build.Mac -logFile Logs/build.log
```

## Vérifier

Règles et économie, avec le SDK .NET 10 :

```sh
DOTNET_ROOT=~/.dotnet ~/.dotnet/dotnet run -c Release --project Tests -- rules
```

```sh
DOTNET_ROOT=~/.dotnet ~/.dotnet/dotnet run -c Release --project Tests -- all-profiles 6
```

```sh
DOTNET_ROOT=~/.dotnet ~/.dotnet/dotnet run -c Release --project Tests -- prices
```

Vue et campagne : lieux et cadrans jamais cachés à quatre tailles d'écran, conseillers et enseigne visibles derrière les cadrans, personne de figé, première voiture en moins de cinq secondes, sens de la profondeur, rien sur les routes, aucune grande zone nue :

```sh
DOTNET_ROOT=~/.dotnet ~/.dotnet/dotnet run -c Release --project Tests -- vue
```

Neuf parties écrites par les versions d'avant les 30 et 31 décembre 2026 et le 1er janvier 2027, rouvertes puis jouées dix minutes (même sortie que `sh tests/run.sh old-saves` côté web) :

```sh
DOTNET_ROOT=~/.dotnet ~/.dotnet/dotnet run -c Release --project Tests -- old-saves
```

Comparaison avec le web (modèles, ville, textes des fiches), sans lancer Unity :

```sh
sh Tests/comparer.sh
```

Parties jouées toutes seules dans le jeu compilé, avec images dans `Logs/scenario/` : une vraie partie et sa reprise, le bac à sable, la vitrine, les vues de la ville à tous les zooms, un essai intensif de 40 s contre le gel et deux parties de la veille :

```sh
sh Tests/scenario.sh
```

Quand d'autres jeux attendent l'écran, un seul tour pour les huit parties : `python3 "../../tycoon 3/tools/PORT_UNITY/tour.py" ecran env TOUR=1 sh Tests/scenario.sh`.

Dans une petite fenêtre, en points réels (le scénario vérifie la taille obtenue) :

```sh
sh Tests/scenario.sh Logs/petit 360 640
```

Derniers résultats, le 1er janvier 2027 : 30 épreuves de règles réussies, barème, cinq profils et neuf anciennes parties identiques au web, 225 modèles, 9 images de ville et 159 pages identiques, aucune zone nue de 16 m ni objet sur les routes. Le scénario en huit parties passe sans raté en 486 × 864 et en 360 × 640 points réels (4 290 contrôles à chaque taille), reprise de partie et deux parties de la veille comprises. Texte des boutons : 4,1 points au moins jusqu'à l'icône ou au bord. Essai contre le gel : environ 186 000 modèles recréés en 40 s, image la plus longue 108 ms. Ville complète : 117 et 118 images par seconde (111 pour la version d'avant, le même jour), environ 1 ms de calcul par image. Captures avant et après : `Validation/mise-a-jour-2027-01-01/`.

## Écarts avec la version web

- **Sens de la vue** : la profondeur monte vers la droite (28 pixels pour 100), comme dans les autres jeux de la série. Le web monte vers la gauche. La lumière est retournée avec la vue.
- **Campagne** : champs, vergers, fermes, moulins, étangs, collines, animaux et tracteurs autour de la ville, au lieu de prairies unies. Un quartier ouvert mais pas encore construit est cultivé, et le champ part au début des travaux. Aucun effet sur les règles.
- **Premier achat** : une bulle au-dessus de la flèche dit ce qu'il apporte. La toucher ouvre la fiche, sans rien dépenser.
- **Son** : la musique commence dès l'ouverture. Un navigateur attend le premier geste.
- **Police** : c'est l'arrondie de macOS (Arial Rounded), celle que Chrome affiche. Safari en choisit une autre, donc l'aspect y diffère un peu.
- **Trackpad** : pincer zoome, comme défiler à deux doigts. Unity ne transmet pas ce geste, le jeu le demande lui-même à macOS (`Fenetre.cs`).
- **Sauvegarde** : deux fichiers sur le disque, au lieu du stockage du navigateur. Le contenu est le même.

## Pas vérifié

- Souris, molette et trackpad réels : les essais envoient des gestes simulés, pincement compris.
- Écran tactile et pincement à deux doigts.
- Le son à l'oreille : seuls le nombre de notes et le niveau sont mesurés.
- Mac à processeur Intel, écran non Retina, Windows et téléphone.
- Une longue partie jouée par une personne.
- Un vrai casque branché ou débranché en cours de partie : le changement de sortie audio est simulé, et la musique reprend.
- La fluidité quand d'autres programmes occupent le Mac : 18 à 42 images par seconde mesurées le 30 décembre pendant des rendus vidéo, pas refaite depuis.
