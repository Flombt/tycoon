# Orbitri, version Unity

Double-cliquer sur `Jouer.command`, ou ouvrir `Builds/Mac/Tycoon.app`. Rien à installer pour jouer.

À jour du dépôt `Flombt/tycoon` jusqu'à la révision `74f8ed7` (01/01/2027) ; le détail des changements est dans le `README.md` du dossier parent.

Le jeu est le même que la version web du dossier parent : mêmes règles, prix, modèles et sons. L'accueil et la page Usine lui sont propres (voir les écarts). Il a sa propre sauvegarde, dans `~/Library/Application Support/Tycoon/Orbitri/`. La partie commencée dans le navigateur n'est pas reprise.

## Dossiers

| Dossier | Contenu |
|---|---|
| `Assets/Jeu/Config/` | `Site.cs` : lignes, prix, objectifs, trouvailles, plan du sol |
| `Assets/Jeu/Core/` | Règles, sans dépendance à Unity : `Session`, `Wallet`, `Store`, `State`, `Track`, `Js` (calculs identiques à ceux du navigateur) |
| `Assets/Jeu/View/` | Rendu 3D : `Stage` et `Orbitri.shader` (moteur), `Kit`, `Models`, `Station` (formes calculées), `World` (scène), `CameraRig`, `Overlay` |
| `Assets/Jeu/UI/` | Interface : `Hud`, `Pages`, `Icons`, `Numbers`, `Node` (éléments affichés), `Hud.uss` (style) |
| `Assets/Jeu/Audio/` | `Sound.cs` : sons et musique calculés |
| `Assets/Jeu/Main.cs` | Boucle de jeu, gestes, sauvegarde, assemblage |
| `Assets/Jeu/Capture.cs` | Contrôle automatique du jeu compilé |
| `Assets/Jeu/Editor/Build.cs` | Crée la scène et compile |
| `Tests/` | Contrôles des règles, comparaison avec le web |

Chaque fichier C# porte le nom du fichier JavaScript dont il vient.

## Compiler

Unity 6000.2.13f1, menu **Orbitri > Créer la scène** puis **File > Build**, ou en ligne de commande depuis ce dossier :

```sh
~/Unity/6000.2.13f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -quit -buildTarget OSXUniversal -projectPath "$PWD" -executeMethod Build.Mac -logFile Logs/build.log
```

## Vérifier

Règles et économie, avec le SDK .NET 10 :

```sh
DOTNET_ROOT=~/.dotnet ~/.dotnet/dotnet run --project Tests -- rules
```

```sh
DOTNET_ROOT=~/.dotnet ~/.dotnet/dotnet run --project Tests -- economy
```

Comparaison avec le web : parties entières et nombres affichés, puis tous les modèles 3D.

```sh
sh Tests/comparer.sh
```

```sh
sh Tests/modeles.sh
```

Jeu compilé : un scénario se joue seul avec une partie jetable, puis la fenêtre se ferme. Le dossier donné reçoit les images et `journal.txt`.

```sh
"Builds/Mac/Tycoon.app/Contents/MacOS/Orbitri" -screen-fullscreen 0 -screen-width 486 -screen-height 864 -capture "$PWD/Validation"
```

Même commande avec `-capture "$PWD/Validation/reprise" -partie "$PWD/Validation/partie" -reprise` : le jeu relancé doit retrouver la partie du scénario, puis afficher les gains d'une absence.

`-calme 1` lance le jeu comme si macOS demandait de réduire les animations. Le journal donne aussi le temps de calcul par image.

Le scénario vérifie aussi que la station démarre vide, que la première barge est entière à l'écran en moins de 5 s, que l'enseigne est dégagée, et que les textes des boutons gardent une marge (texte normal et agrandi, gains ×2 actifs ou non).

Avec `-endurance` au lieu de `-reprise`, la station complète tourne cinquante secondes à pleine charge et le jeu crée des centaines de milliers de maillages. S'il se fige, il l'écrit dans `journal.txt` et se ferme seul.

`python3 Tests/web.py Validation/web` relève les mêmes images dans la version web, avec Google Chrome. Pour comparer en 1280 × 800, ajouter `-rapport 1` au jeu : ces images sont prises à un pixel par point.

## Écarts avec la version web

- **Police** : le jeu utilise SF Rounded, comme Safari. Chrome ne la propose pas et affiche Arial Rounded : la largeur des textes, et parfois un retour à la ligne, diffèrent de ses captures. Hors de macOS, ces deux polices n'existent pas et Unity prend la sienne. `Read`, dans `Main.cs`, la fabrique par une méthode interne d'Unity : la méthode publique écrit six fois « Unable to load font face for [] font asset. » au journal de lancement. Si une autre version d'Unity n'a plus cette méthode, le jeu reprend la publique : ces lignes reviennent, sans effet sur les textes.
- **Accueil** : un repère au-dessus de la Presse montre l'amélioration payable avec le solde de départ et ce qu'elle apporte. Il ouvre la fiche sans rien dépenser et disparaît après l'achat.
- **Usine** : la feuille montre la prochaine étape, puis ce qui est en service, puis tous les projets avec leur prix ou leur condition. Le web commence par les achats possibles et ne liste pas les lignes des modules fermés.
- **Son** : même synthèse ; le compresseur du navigateur est imité, pas identique.

## Non vérifié

- Fluidité sur un autre Mac ou à une cadence d'écran donnée. Sur un Mac M5 occupé par d'autres travaux, avec `-endurance` en 972 × 1728, la station complète se calcule à 517 images par seconde en moyenne sur deux passages, contre 541 avant la mise à jour du 01/01/2027, mesurés à la suite. À l'écran, avec le scénario complet et un Mac chargé, les deux versions donnent 30 à 43 images par seconde.
- Lecture du réglage « Réduire les animations » quand il est activé dans macOS : il était désactivé, et l'activation a été simulée avec `-calme 1`.
- Doigts sur un écran tactile (glisser, pincer) : seule la souris a été simulée.
- Compilation et rendu sur iPhone, Android et Windows.
- Écoute des sons par une oreille humaine : seul leur niveau est mesuré.
