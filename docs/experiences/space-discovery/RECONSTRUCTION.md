# Reconstruire Space Discovery Tycoon

Utiliser une copie Windows neuve à la révision de cette expérience. Base du kit `fdbacaab8fdbccb3f485084d4f1f2ced41218232`. L’installation utilise le dossier privé ignoré `Futurs_jeux/space-discovery`. Prévoir Python avec les dépendances de la fabrique dont NumPy, .NET SDK 10, Blender 5.3 et Unity 6000.2.13f1 activé avec le lecteur Windows. Depuis la racine en PowerShell, contrôler le succès de chaque étape.

```powershell
$doc = 'docs/experiences/space-discovery'
$phrase = 'Crée Space Discovery Tycoon, un tycoon sur un parc de découverte de l’espace.'
Push-Location IDLE_GAME_FACTORY
python -B -m usine poste
python -B -m usine equipe
python -B -m usine demarrer -- $phrase
python -B -m usine nouveau space-discovery $phrase
Pop-Location
python -B "$doc/installer.py"
python -B "$doc/installer.py" --verifier
Set-Location IDLE_GAME_FACTORY
$d = '../Futurs_jeux/space-discovery'
python -B -m usine premiere-minute $d
python -B -m usine previsualiser $d
python -B -m usine produire space-discovery --jusque modeles
python -B "$d/Fabrique/prevol.py" orbite
python -B "$d/Fabrique/revue_parallele.py"
```

Le [copieur](installer.py) vérifie les 15 sources en ignorant les différences de fins de ligne et refuse les écarts. La vérification a aussi été exécutée dans un dossier vide puis sur la production locale. Le parking et la palette proviennent du [concept](source/concept.json). Le kit ne propose pas de témoin de transport adapté à cette attraction. Exécuter le [témoin autonome](source/Temoin/Assets/Orbite.cs) avec Unity et `-batchmode -quit -force-d3d11 -projectPath` suivi du chemin absolu de Fabrique/Temoin puis `-executeMethod Rejeu.Minute`. Lire les quatre captures et la trace sous Preuves. Son tarif de 25 est une hypothèse initiale, remplacée par 20 après équilibrage.

## Admission

Refaire la lecture visuelle dans Fabrique/Qualite3D avec les profils de contrôle du kit. Relire les cinq niveaux, les sept angles et les zooms de chaque bâtiment. Renseigner les avis par niveau dans vision.json pour les empreintes obtenues. Traiter les signalements par mesure, puis les soumettre au responsable QA. Sur Comète, vérifier la distance des sommets 278 et 426, le volume positif des deux coques et le contact cerise/crème au zoom avant toute contre-mesure dans contre-mesures.json. Les avis de cette production ne sont pas un certificat pour de nouveaux fichiers.

```powershell
python -B -m usine.qa3d conclure $d tous
python -B -m usine.qa3d verifier $d tous
python -B "$d/Fabrique/station.py" epreuves
python -B "$d/Fabrique/station.py" compilation
python -B "$d/Fabrique/station.py" explorer
python -B "$d/Fabrique/station.py" livraison
python -B -m usine comparer space-discovery --reference ski --jouer
python -B "$d/Fabrique/station.py" verifier
python -B -m usine etat space-discovery
python -B -m usine.preuves $d
python -B -m usine essayer space-discovery --volume 0
```

Dès l’économie, passer par [station.py](source/station.py) pour reproduire les affectations, le moteur corrigé, la levée du [lanceur](source/AsterLift.cs.inc) et les sons. L’adaptateur contrôle le contrat du kit et désactive la remontée des métadonnées Unity. Après changement du kit ou des sources locales, repartir sur une copie neuve. Conserver la fenêtre de revue au premier plan. La comparaison et l’essai utilisent des profils distincts des parties ordinaires. Lancer ensuite Jouer.cmd pour une partie normale.

## Contenu et droits

Le lot publie les sources originales et les relevés techniques de l’expérience. Modèles, véhicules, personnages, matériaux, interface et effets sont produits à partir de ces scripts et des bibliothèques de la base commune, avec les conditions de réutilisation du kit. La piste originale Sound de 40 s, l’illustration préparatoire, les exécutables et les fichiers de travail restent locaux. Pour reproduire la boucle exacte, placer le WAV privé Aster.wav dans Fabrique avant les épreuves, avec FFmpeg accessible. En son absence, le générateur du kit compose la musique. Il s’agit d’une reconstruction fonctionnelle, la bande-son et les identifiants générés peuvent différer.

Voir les [tests portables et propositions communes](propositions/README.md) pour la comparaison avec le moteur de base. Les lancer depuis la racine du dépôt.
