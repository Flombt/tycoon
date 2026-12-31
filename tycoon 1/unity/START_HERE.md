# Car Factory, version Unity

Double-cliquer sur `Jouer.command`, ou ouvrir `Builds/Mac/Tycoon.app`. Rien à installer pour jouer.

C'est le jeu web du dossier parent : mêmes règles, prix, modèles et sons. Le paysage, l'accueil et la liste de l'usine sont propres à Unity (voir plus bas). Il a sa propre sauvegarde, dans `~/Library/Application Support/Tycoon/Car Factory/`. La partie commencée dans le navigateur n'est pas reprise.

| Geste | Effet |
|---|---|
| Glisser, molette, pincer | Déplacer et zoomer la carte |
| Toucher un bâtiment ou une parcelle | Ouvrir sa fiche, sans rien dépenser |
| Toucher « Prochaine étape » ou le panneau d'un terrain | Voir ce qu'il apporte, son prix ou sa condition |
| Échap, toucher la carte, glisser l'en-tête vers le bas | Fermer la feuille |
| Flèches, `+`, `-`, `U` | Carte et liste de l'usine au clavier |
| Tab, Entrée, Espace | Parcourir et presser les boutons |

## Dossiers

| Dossier | Contenu |
|---|---|
| `Assets/Jeu/Config/` | `Site` : le domaine ; `Prices` : prix calculés, à ne pas modifier à la main |
| `Assets/Jeu/Core/` | Règles, sans dépendance à Unity : `Session`, `Layout`, `Geometry`, `Wallet`, `Store`, `State`, `Json` ; `Empreintes` (contrôle de fidélité) |
| `Assets/Jeu/View/` | Rendu 3D : `Gl` et `Usine.shader` (moteur), `Kit` et `Models` (modèles), `World` (scène), `Scenery` (paysage, parcelles, cour), `Letters` (enseignes, polices), `CameraRig`, `Overlay` |
| `Assets/Jeu/UI/` | Interface : `Hud`, `Pages`, `Commerce`, `Icons` ; `Html` transforme les pages écrites en HTML en éléments Unity ; `Hud.uss` (style) |
| `Assets/Jeu/Audio/` | Sons et musique calculés |
| `Assets/Jeu/Main.cs` | Boucle de jeu, gestes, sauvegarde, assemblage |
| `Assets/Jeu/Mac.cs` | Ce qu'Unity ne dit pas de la fenêtre : cachée, Retina, couleurs, titre |
| `Assets/Jeu/Epreuve.cs` | Scénario joué tout seul dans le jeu compilé |
| `Assets/Jeu/Editor/Build.cs` | Crée la scène et compile |
| `Tests/` | Règles, économie, prix et comparaison avec le web |

Chaque fichier C# garde le nom du fichier JavaScript dont il vient. La scène `Assets/Jeu/Scene/Game.unity` est générée à chaque compilation : ne pas la modifier à la main.

## Compiler

Unity 6000.2.13f1, menu **Tycoon > Compiler pour Mac**, ou depuis ce dossier :

```bash
~/Unity/6000.2.13f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -quit -buildTarget OSXUniversal -projectPath "$PWD" -executeMethod Build.Mac -logFile Logs/build.log
```

## Vérifier

Avec le SDK .NET 10, sans ouvrir Unity. Remplacer `rules` par `economy`, `prices` ou `empreintes`.

```bash
DOTNET_ROOT=~/.dotnet ~/.dotnet/dotnet run -c Release --project Tests -- rules
```

`empreintes` joue 29 instants de partie et résume chaque fois tout l'état et toutes les positions. Le web doit donner les mêmes lignes, depuis le dossier parent :

```bash
/System/Library/Frameworks/JavaScriptCore.framework/Versions/Current/Helpers/jsc unity/Tests/empreintes.js
```

Le jeu compilé joue son scénario avec une partie jetable, écrit ses images et `resultats.txt`, puis se ferme. Relancer avec `-reprise` à la fin pour vérifier qu'une partie quittée reprend.

```bash
open -n -W Builds/Mac/Tycoon.app --args -screen-fullscreen 0 -screen-width 972 -screen-height 1728 -capture /private/tmp/car-factory-essai
```

Choisir un dossier hors du Bureau : après une compilation, macOS peut bloquer le jeu tant que l'accès au Bureau n'est pas autorisé. Jouer normalement n'est pas concerné.

Ajouter `-mesure` pour chronométrer seulement l'affichage de l'usine maximale (images par seconde, processeur, carte graphique).

Ne pas toucher à la souris pendant l'essai : sans le premier plan, Unity ignore les clics. La session doit être déverrouillée et le Mac éveillé : sinon l'essai s'arrête seul au bout de 30 s et l'écrit dans `resultats.txt`. La taille est en pixels : 972 × 1728 donne 486 × 864 points sur un écran Retina.

## Ce qui diffère du web

- La fenêtre s'ouvre en 486 × 864 points au premier lancement, puis garde la taille choisie.
- Sous 342 points de large, l'interface rétrécit pour garder tous ses boutons à l'écran (essayé à 320 et 243 points) ; les boutons y gardent 40 points à 320. La carte de départ y est un peu plus petite : 7,5 points par mètre, contre 8,6 à 360 points.
- Paysage : collines, champs, ferme, éoliennes, étang et dix sortes d'arbres en bosquets autour de l'usine ; îlots plantés et stocks dans la cour, là où rien ne passe.
- La pastille « Prochaine étape » annonce la station, le terrain ou le millésime qui suit, avec son prix ou sa condition. La parcelle et le panneau du terrain se touchent aussi sur la carte.
- La flèche du début donne le prix du premier achat, et ce qu'il apporte quand la place le permet.
- La liste de l'usine montre d'abord ce qui est ouvert, puis tout ce qui viendra.
- Pas de description pour les lecteurs d'écran, qu'Unity ne transmet pas à macOS.
- « Stockage bloqué par le navigateur » devient « Dossier de sauvegarde inaccessible », et « onglet » devient « fenêtre ».

## Vérifié le 31 décembre 2026

Révision du dépôt suivie : `3509947`.

- Règles : 259 contrôles réussis des deux côtés, dont quatre tirages au niveau maximal sans blocage, aucun client superposé, l'attente des travaux, le bonus gardé au millésime, et deux parties d'avant les mises à jour. Économie et prix identiques au web, usine complète en 155 à 159 minutes.
- Fidélité : les 29 empreintes sont identiques à celles du web.
- Jeu compilé, avec une souris et un clavier simulés, à 486 × 864, 390 × 844, 360 × 640 et 320 × 640 points : bâtiments ouverts entiers au départ, chaque bâtiment et le parc entiers au-dessus de leur fiche, chantiers, achat, glisser, zoom, pages et fenêtres, vente, vitrine au maximum, texte agrandi, quitter et reprendre. Aucune erreur au journal.
- Aux quatre tailles, sur toutes les images de l'essai : chaque bouton fait au moins 40 points et reste dans l'écran. Sur les fiches au maximum, et sur la piste d'essai en texte agrandi : nombres dans leurs cases, mots du dessous alignés.
- Une sauvegarde Unity d'avant la mise à jour s'ouvre avec les mêmes niveaux et ses pièces, puis continue.
- Fluidité, usine au maximum : 119 à 120 images par seconde aux quatre tailles, 120 étant le plafond de l'écran.
- Images d'avant et d'après dans `Validation/mise-a-jour-2026-12-31/` ; celles du 30 décembre dans `Validation/mise-a-jour/`.

Vérifié le 30 décembre et non rejoué depuis : les sons identiques au web, et `Jouer.command` qui ouvre le jeu, l'enregistre et le rouvre.

## Pas encore vérifié

- Le toucher réel de la souris et du trackpad, dont le pincement, et le son à l'oreille, dont le branchement d'un vrai casque.
- Un écran non Retina, un Mac Intel, un autre Mac que celui-ci. L'application n'est pas signée pour être distribuée.
