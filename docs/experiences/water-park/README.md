# Water Park Tycoon · Les Salines du Phare

Jeu original pour Windows, portrait 486 × 864. Kit de départ [fdbacaa](https://github.com/Flombt/tycoon/tree/fdbacaab8fdbccb3f485084d4f1f2ced41218232). Le [bilan de l'expérience](AUDIT.md) rapproche les résultats des références. Le [lot de propositions](candidats/README.md) reste indépendant du jeu.

## Jouer localement

Dans la copie de production, ouvrir `Futurs_jeux/water-park/Jouer.cmd`. Sélectionner la Porte des Salines puis améliorer les caissiers pour 3 pièces. La première vague part après l'arrivée en voiture, le bracelet et le vestiaire. Le bouton Parc et le point d'information donnent accès aux mêmes installations. Les options permettent de visiter le parc au maximum sans changer la partie normale. Les vidéos sont facultatives et simulées. Les paiements réels restent inactifs.

## Reconstruction depuis la racine du dépôt

Utiliser une copie Windows neuve à la révision de cette expérience. Prérequis du kit, Python avec Pillow et NumPy, .NET 10, Blender 5.3 et Unity 6000.2.13f1 activé avec cible Windows. Le code est dans ce dossier. Le projet Unity, les modèles compilés, les profils et le lecteur restent locaux. Le programme conserve les sources existantes en cas de divergence.

~~~powershell
$lot = 'docs/experiences/water-park'
$jeu = 'Futurs_jeux/water-park'
$env:USINE_CACHE = Join-Path (Split-Path $PWD -Parent) ('.' + (Split-Path $PWD -Leaf) + '-cache')
python -B "$lot/fabriquer.py" installer
Push-Location IDLE_GAME_FACTORY
python -B -m usine poste
python -B -m usine previsualiser water-park
python -B -m usine produire water-park --jusque modeles
python -B -m usine.qa3d analyser ../Futurs_jeux/water-park tous
Pop-Location
python -B "$lot/fabriquer.py" tester
python -B "$lot/verification/immersion.py"
~~~

**Relecture obligatoire** selon le [protocole QA3D](../../../IDLE_GAME_FACTORY/validation/qa3d/README.md). Ouvrir les vues, les zooms et les mesures de chaque niveau. Compléter les neuf fichiers vision.json dans les dossiers courants. Comparer les propositions d'immersion à la profondeur des trajets et aux matériaux. Uniquement après confirmation, reporter chaque proposition validée dans le contre-mesures.json correspondant au même stamp. Les rapports et signatures d'une autre copie ne se réutilisent pas.

~~~powershell
Push-Location IDLE_GAME_FACTORY
python -B -m usine.qa3d conclure ../Futurs_jeux/water-park tous
python -B -m usine.qa3d verifier ../Futurs_jeux/water-park tous
Pop-Location
python -B "$lot/fabriquer.py" produire
Push-Location IDLE_GAME_FACTORY
python -B -m usine comparer water-park --jouer
python -B -m usine.preuves ../Futurs_jeux/water-park
python -B -m usine etat water-park
Pop-Location
dotnet build "$lot/verification/essai.csproj" -c Release --artifacts-path Futurs_jeux/test-maree
& 'Futurs_jeux/test-maree/bin/essai/release/essai.exe' "$jeu/Fabrique/Site.json"
python -B "$lot/verification/controle.py"
python -B "$lot/verification/reprise.py"
~~~

Le contrôle complémentaire exige aussi les six prises de la fiche des vagues et les trois transitions de chaque visiteur suivi. Le dernier test ouvre deux fois le lecteur sur un profil neuf. Acheter les caissiers à la Porte des Salines, laisser entrer quelques groupes puis fermer la fenêtre. À la réouverture, vérifier le niveau des caissiers, patienter encore quelques secondes et fermer à nouveau. Le script contrôle les deux sauvegardes. Pour rejouer la [maquette indépendante](temoin/Vagues.cs), copier le dossier `temoin` sous `Futurs_jeux/temoin-vagues` dans une destination neuve et lancer `python -B Futurs_jeux/temoin-vagues/essai.py`. Ne pas exécuter ce dernier depuis les sources publiables.

## Écarts et dépendances

- Utiliser le lanceur du lot après les modèles. Il conserve le moteur, le calcul des prix contrôlé par les sept profils, les épreuves, les admissions 3D et les compilations de la fabrique. Il apporte le [barème](tarifs.json), le [seuil mouillé](rive.py) et les prises de vue du lecteur de revue. Les fichiers .meta restent dans le paquet du jeu. L'identifiant de produit est `com.flo.tycoon.water_park`.
- La musique originale de 40 s a été créée avec Sound. La source et son fichier de continuation restent privés. Dans la copie locale, ajouter `--musique chemin-du-wav` à la commande produire dès le premier passage des sons, avec FFmpeg installé. Le lanceur confirme l'identité de la piste. Sans cet argument, le kit utilise son accompagnement procédural du concept. La reconstruction publique n'est donc pas identique sur le plan audio.
- L’assemblage complète les clés de reprise du kit pour les cinq étapes de l’économie à la livraison. Le moteur privé maintient les deux secondes pendant les travaux du bassin. Le banc économique, le test de départ et Unity utilisent cette même copie. Le [cas de référence](candidats/chantier.md) explique l’écart. Changer la musique après la génération des sons demande une nouvelle copie. Vérifier la concordance du Site.json du banc et du projet. Les scripts ne nécessitent aucune modification en place du framework.
