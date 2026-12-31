# Reconstruire Karting Tycoon

Employer une copie de travail neuve du kit basée sur `fdbacaab8fdbccb3f485084d4f1f2ced41218232` avec ce dossier ajouté. La livraison a utilisé Windows 64 bits, Unity 6000.2.13f1, Blender 5.3.1, Python 3, .NET 10 et les dépendances du kit. Pillow et NumPy servent aux témoins. FFmpeg ne sert qu’à convertir une musique personnelle. Conserver les fichiers UTF-8. Les commandes ci-dessous partent de `IDLE_GAME_FACTORY`. Exécuter les blocs dans l’ordre et arrêter en cas d’erreur. Ne pas écraser un jeu existant.

## Préparer le projet

```powershell
$d = '../docs/experiences/karting'
$j = '../Futurs_jeux/karting'
$f = "$j/Fabrique"
if (Test-Path -LiteralPath $j) { throw 'Copie neuve attendue' }
$idee = 'Crée Karting Tycoon, un tycoon sur un parc de karting.'
python -B -m usine poste
python -B -m usine equipe --places 3
python -B -m usine demarrer -- "$idee"
python -B -m usine nouveau karting "$idee"
Copy-Item -LiteralPath "$d/concept.json","$d/modeles","$d/prelude" -Destination $f -Recurse
python -B -m usine previsualiser karting
python -B "$f/prelude/prelude.py"
python -B "$d/adapter.py" modeles
python -B "$d/mesures.py" pins esses viaduc tables
```

Le prélude joue un essai isolé de cadence et de reprise. Le catalogue première minute du kit n’avait pas d’entrée Karting. Les corrections de géométrie sont déjà dans les six scripts. Les modèles Blender, les FBX, les profils et le projet complet restent locaux. Pour une régénération en équipe, réserver et intégrer les sources par `usine.lots` avant la production. Ici les copies et la production sont séquentielles.

## Vérifier les modèles

```powershell
python -B "$d/instantane.py" preparer optix
```

Sur CPU, omettre `optix`. Le script utilise deux processus et le contrôleur du kit. Il compare les empreintes des modèles, des fiches et des exports à l’intégration. Ne pas réutiliser un dossier partiellement produit après une modification. Préserver l’ancien instantané sous un autre nom local avant une nouvelle génération.

Ouvrir les rendus et zooms depuis `$f/lot-homologue/Fabrique/Qualite3D`. Relire aussi les mesures, les collisions, les quatre rotations et les transitions. Créer sous `$f/lot-homologue/Fabrique` un fichier UTF-8 `observations.json` avec un objet par identifiant de bâtiment. Chaque objet associe `stamp` à l’empreinte de son `vision.json` et `notes` à un dictionnaire avec les clés `"1"` à `"5"` et les constats réellement vus. Reporter les anomalies visuelles dans `issues` au [format du kit](../../../IDLE_GAME_FACTORY/validation/qa3d/README.md). Ne reporter aucune approbation depuis les preuves d’une autre version.

```powershell
python -B "$d/instantane.py" integrer
python -B "$d/coutures.py" $j "$f/lot-homologue/Fabrique/observations.json"
python -B -m usine.qa3d conclure $j tous
python -B -m usine.qa3d verifier $j tous
python -B "$d/synthese.py"
```

La synthèse ouvre les dix HTML et leurs CSV et exige une décision favorable sur chaque dossier courant. Toute alerte autre que les coutures mineures prévues demande une revue séparée.

## Compiler et rejouer

L’adaptateur installe l’espacement dans la copie privée et lie le banc à ce même moteur. Il vérifie l’empreinte des entrées. Lancer les étapes de production avec cet adaptateur. Le scénario de revue est conditionné à l’éditeur ou au lecteur d’essai. Le contenu de `Builds/Windows` est compilé sans ce scénario.

```powershell
python -B "$d/adapter.py" installer
python -B "$d/raccord.py"
python -B "$d/revue.py"
python -B "$d/adapter.py" epreuves
dotnet build "$d/contre_la_montre" -t:Rebuild -c Release
dotnet "$d/contre_la_montre/bin/Release/net10.0/Chrono.dll" "$f/Site.json"
python -B "$d/adapter.py" compilation
python -B -m usine comparer karting --jouer
python -B "$d/revue.py" jouer
python -B "$d/adapter.py" revue
python -B "$d/adapter.py" livraison
python -B -m usine etat karting
python -B -m usine.preuves $j
python -B "$d/lecteur.py"
```

Réserver le premier plan à la revue. Le lecteur d’essai simule les entrées Unity sur un profil temporaire. Le dernier script ouvre puis ferme normalement deux fois l’exécutable livré avec `-park-save` dans `Fabrique/essai` et le son du jeu à zéro. Il refuse une partie d’essai déjà présente. Pour jouer depuis le dossier local, ouvrir `Futurs_jeux/karting/Jouer.cmd`. Ne pas s’en servir pour les tests.

Les ressources du socle, le paquet commercial en mode essai et les outils sont fournis par la base. Les effets viennent du kit. La musique originale Sound de la copie locale reste hors Git. Sans fichier local `music-*.wav` dans Fabrique, le kit produit sa propre ambiance. Pour un morceau dont vous détenez les droits, en placer un seul avant le premier appel de l’adaptateur. La procédure reconstruit le jeu avec les mêmes mécaniques et modèles. Les empreintes des fichiers binaires et la musique peuvent différer.
