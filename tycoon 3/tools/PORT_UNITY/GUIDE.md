# Porter un tycoon web vers Unity

Le jeu web de `tycoon N` devient un vrai projet Unity dans `tycoon N/unity`. C'est un **portage** : mêmes règles, mêmes prix, mêmes textes, même style visuel, même interface, mêmes sons. Rien n'est réinventé, rien n'est retiré.

## Ce qui sert de base

| Source | Ce qu'on en tire |
|---|---|
| `tycoon N/js`, `css`, `index.html` | La vérité sur le jeu : chaque règle, modèle, texte et réaction |
| `tycoon N/tests` | Les contrôles à porter et les résultats de référence |
| `tycoon 3/unity/Packages/com.flo.mobile-tycoon` | Le socle, déjà copié dans chaque projet : `FixedStepper`, `RevisionStore`, `SiteArchive`, `GuestWallet`, caméra, gestes, HUD, icônes, sons. Le code web en est souvent un portage, son README donne les correspondances |
| `tycoon 3/unity` | Un jeu fini : scène, compilation, lanceur, `Docs` du framework |

Réutiliser le socle quand il fait la même chose. S'il diffère du jeu web, c'est le jeu web qui a raison : écrire la classe dans `Assets/Jeu`. Ne pas modifier le paquet, ni rien hors de `tycoon N`.

## Rangement, le même pour tous

```
tycoon N/unity/
  Jouer.command            double-clic pour jouer
  START_HERE.md            comment jouer, modifier, vérifier
  Assets/Jeu/Config/       Site.cs, Prices.cs
  Assets/Jeu/Core/         Session.cs, Economy.cs, Wallet.cs, Store.cs…  sans UnityEngine
  Assets/Jeu/View/         Kit.cs, Models.cs, World.cs, CameraRig.cs, shaders
  Assets/Jeu/UI/           Hud.cs, Pages.cs, Icons.cs, Hud.uss
  Assets/Jeu/Audio/        Sound.cs
  Assets/Jeu/Main.cs       boucle, gestes, sauvegarde, assemblage
  Assets/Jeu/Scene/        Game.unity, créée par le code d'Editor
  Assets/Jeu/Editor/       Build.cs
  Tests/                   projet .NET : Rules, Economy (et Prices)
```

Un fichier C# porte le nom de son équivalent JavaScript. `Core` et `Config` ont leur propre `.asmdef` avec `noEngineReferences`, pour être testés sans Unity.

## Ordre de travail

1. Lire tout le jeu web et son README. Prendre des captures de référence.
2. Porter `Config` et `Core`, puis les tests, et comparer au JavaScript avant de dessiner quoi que ce soit.
3. Porter la vue, compiler, regarder. Puis l'interface, puis les sons.
4. Comparer image par image avec le web, corriger, livrer.

## Pièges connus

- **Nombres.** JavaScript calcule en `double`. `Math.round(x)` vaut `Math.Floor(x + .5)`. `Array.sort` est stable, `List.Sort` ne l'est pas. `|0`, `>>>` et les débordements d'entiers comptent dans les tirages au hasard. Écrire et lire les nombres en `InvariantCulture`.
- **Repère.** WebGL est main droite, Unity main gauche. Vérifier qu'aucune enseigne ni aucun trajet n'est en miroir, et le sens des faces.
- **Couleurs.** Le projet est en espace linéaire, les couleurs web sont en sRGB.
- **Rendu.** Pipeline intégré, sans URP. Les modèles restent calculés par le code, en `Mesh`, dessinés par instances. Un shader seulement trouvé par `Shader.Find` disparaît du jeu compilé : le référencer depuis la scène, un matériau ou `Resources`.
- **Interface.** UI Toolkit. Tester 486 × 864, une fenêtre large, et les accents français.
- **Sauvegarde.** Dans `Application.persistentDataPath`, deux révisions alternées. Les profils « essai » et « tout au maximum » restent séparés de la partie.
- **Aucun paiement, aucune publicité réelle**, comme sur le web.

## Compiler et essayer

Toujours passer par la file d'attente, en arrière-plan : six portages partagent ce Mac.

```bash
python3 "tycoon 3/tools/PORT_UNITY/tour.py" unity -batchmode -nographics -quit -buildTarget OSXUniversal -projectPath "<projet>" -executeMethod Build.Mac -logFile "<projet>/Logs/build.log"
```

```bash
python3 "tycoon 3/tools/PORT_UNITY/tour.py" ecran "<projet>/Builds/Mac/Tycoon.app/Contents/MacOS/<nom>" -screen-fullscreen 0 -screen-width 486 -screen-height 864 -capture "<dossier>"
```

- `Build.Mac` crée la scène, compile vers `Builds/Mac/Tycoon.app` et sort avec un code d'erreur en cas d'échec.
- `-capture <dossier>` est une option à écrire dans `Main.cs` : le jeu joue un scénario court avec une sauvegarde jetable, enregistre ses images et ses erreurs, puis se ferme seul. Jamais une fenêtre laissée ouverte.
- `-nographics` ne dessine rien : les images viennent du jeu compilé.
- Tests sans Unity : `~/.dotnet/dotnet run --project Tests -- rules | economy | prices`, avec `DOTNET_ROOT=~/.dotnet`.
- Référence JavaScript : `sh "tycoon N/tests/run.sh" rules | economy | prices`. Pour voir le web, servir le dossier avec `python3 -m http.server` sur le port 8620 + N, puis arrêter ce serveur.
- N'arrêter que les programmes lancés par sa propre session.

## C'est fini quand

- les règles portées passent toutes, et l'économie donne les mêmes résultats que le JavaScript à partir du même départ (ou l'écart est expliqué et chiffré) ;
- le jeu compilé démarre d'un double-clic, sans erreur dans son journal ;
- acheter, ouvrir chaque fiche, glisser, zoomer, quitter et reprendre fonctionnent dans le jeu compilé ;
- les captures Unity et web du même moment se ressemblent, au départ et tout au maximum ;
- `START_HERE.md` et le `README.md` du tycoon expliquent comment jouer à la version Unity, et disent ce qui n'a pas été vérifié.

La version web reste intacte tant que la version Unity n'a pas été validée par la personne.

## Trouvailles à partager

Un piège qui servira aux autres portages s'ajoute en une ligne à `NOTES.md`, dans ce dossier. Le relire avant chaque nouvelle étape.
