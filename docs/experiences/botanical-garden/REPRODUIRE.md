# Reconstruire Belle-Rive sous Windows

Base testée du kit `fdbacaab8fdbccb3f485084d4f1f2ced41218232` avec ce dossier ajouté. Utiliser un clone de travail distinct, sans jeu du même nom. Le projet Unity, les .blend, les sauvegardes, les journaux et les exécutables restent privés dans `Futurs_jeux/botanical-garden`. Le pilote ne réinjecte aucun identifiant .meta dans le paquet commun.

La machine de référence utilise Python 3.14, Pillow, NumPy, .NET 10, Blender 5.3.1 et Unity 6000.2.13f1 avec le module Windows actif et sa licence. Vérifier le [poste](../../../IDLE_GAME_FACTORY/START_HERE.md) et les dépendances du kit. Les commandes suivantes partent de la racine du dépôt. Employer un cache propre hors du dépôt. Lancer chaque étape après le succès de la précédente.

```powershell
$env:USINE_CACHE = "$env:LOCALAPPDATA/IdleGameFactory/BotanicalGarden"
$doc = "docs/experiences/botanical-garden"
python -B "$doc/reproduire.py" installer
python -B "$doc/reproduire.py" verifier
Set-Location IDLE_GAME_FACTORY
$j = "../Futurs_jeux/botanical-garden"
python -B -m usine poste
python -B -m usine previsualiser $j
python -B "$j/jardin.py" epreuves
```

L'installation reprend l'appel à `chaine.nouveau`, les quatre contrôles et la copie exclusive des entrées. Le mode `verifier` répète la copie dans un dossier jetable et compare les quinze sources avec celles utilisées pour produire le jeu. Le test ignore les fins de ligne et les espaces terminaux. L'installation refuse un jeu existant. Le projet actuel a été créé avec le générateur puis les sources ont été développées sur place. La reconstruction a été contrôlée fichier par fichier, sans lancer un deuxième cycle complet de production.

La scène d'étude indépendante se rejoue avec `python -B "$j/Minute/run.py"`. La vente y est synthétique. Le banc TestCycle dépend de la copie locale du moteur. Le pilote installe celle-ci dès l'économie et la réutilise à la compilation. Le profil de départ du test est synthétique pour l'atelier. La roseraie démarre en partie normale. Pour contrôler le sentier de promenade dans Blender, répéter sur les deux vedettes, après la création des modèles, avec une copie neuve par fichier.

```powershell
foreach ($nom in "roseraie","canopee") {
    $copie = "$j/controle-$nom.blend"
    Copy-Item "$j/Fabrique/Blender/$nom.blend" $copie
    blender -b --factory-startup --disable-autoexec $copie -t 2 --python-exit-code 1 -P "$j/sentier.py" -- "$j/Fabrique/fiches/$nom.json" "$j/marche-$nom.json"
}
python -B -m usine.qa3d analyser $j tous
```

Adapter le nom de l'exécutable Blender au poste. Avant de conclure, faire relire chaque niveau et chaque alerte sur les nouvelles vues et remplir les avis de vision selon le [protocole 3D](../../../IDLE_GAME_FACTORY/validation/qa3d/README.md). Conserver le répertoire signé du nouveau calcul. Aucun avis prérempli n'est livré. La série locale a utilisé le même analyseur, deux copies à la fois, avec OptiX.

```powershell
python -B -m usine.qa3d conclure $j tous
python -B -m usine.qa3d verifier $j tous
python -B "$j/jardin.py" compilation
dotnet run --project "$j/TestCycle/TestCycle.csproj" -c Release -- "$j/Fabrique/Site.json" "$j/TestCycle/trace.json"
python -B "$j/jardin.py" revue
python -B -m usine comparer $j --jouer
python -B "$j/jardin.py" livraison
python -B -m usine essayer $j --volume 0
```

La campagne a aussi utilisé `python -B "$j/fond.py" revue` puis `python -B "$j/fond.py" minute` quand plusieurs fenêtres concurrentes interrompaient les clics. Ces deux commandes s'utilisent à la place des deux commandes de revue et de comparaison. Elles lancent le même lecteur Windows avec `-batchmode` et font composer les captures hors écran. Les durées d'image ne représentent alors pas le débit visible. Pour la billetterie sur copie Unity, exécuter `python -B validation/unity/lancer.py $j --sortie ../Futurs_jeux/ControleFinal --niveaux 1 2 3 4 5 --installation accueil` dans un dossier de résultats neuf après compilation.

Laisser le lecteur au premier plan pendant les essais en fenêtre. Sur profil neuf, vérifier le panneau de la roseraie, l'achat du deuxième niveau, la fin des travaux et la conservation du niveau après fermeture et réouverture avec la même commande. Pour jouer hors test, ouvrir `Jouer.cmd` dans le dossier du jeu.

La boucle instrumentale originale de 24 s produite avec Sound demeure locale. Avec `Belle-Rive.wav` à la racine du jeu, le pilote appelle FFmpeg et adoucit les extrémités sur 8 ms. En son absence, le compositeur du kit fournit la musique de remplacement. Le diptyque de direction reste local, sans dépendance d'exécution. Aucun service marchand à configurer pour la progression gratuite.
