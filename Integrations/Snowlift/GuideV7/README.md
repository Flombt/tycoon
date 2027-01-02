# Ski Tycoon · Guide V7

Le projet V7 réunit la visite de Léa, l’office et ses chantiers indépendants du [Guide V6](../GuideV6/README.md) avec le niveau, la capacité et la vitesse des [19 sites de l’économie alpine](../Economie/README.md). Les constructions présentes dans les deux lots utilisent le barème alpin. Le poste des pisteurs reste à 500 pièces et le téléski des Épicéas à 3 000. La Bleue coûte 1 840 pièces et reste indépendante de ces deux chantiers. Une partie neuve commence avec 100 pièces. Le guide accepte le premier investissement admissible choisi par le joueur, par exemple le niveau de la piste École à 21 pièces.

La V6 mobile vérifiait les sources du guide seulement. Sa copie d’assemblage utilisait encore l’ancien système économique. Les trois commits d’origine figurent dans l’historique de la V6, mais leurs fichiers de jeu se trouvaient dans une autre intégration. Le [bilan à 72 heures](../Economie/BILAN.md) reste celui de l’économie alpine avant la fusion. Le contrôle des deux illustrations et du capital de départ de la fabrique vient de `7fb7fc7`.

Les [chutes de neige](../Neige/README.md) et la [fiche Autos](../ArriveesAutos/README.md) sont comprises dans cet assemblage. La neige suit le calendrier de jeu. Les trois boutons de la [recette météo](../ApercusMeteo/README.md) ont été retirés après validation. Dans la fiche Autos, « Arrivées » précède « Parking » et annonce `25,0 s → 24,5 s` dès l’ouverture.

Pendant la visite, Léa peut compléter le prix d’un niveau au parking, aux guichets, à la piste École et aux Mélèzes après être arrivée au stand. L’aide couvre la somme qui manque, une fois par bâtiment, et s’applique directement au devis choisi. Les achats payés entièrement avec les pièces du joueur restent disponibles et ne consomment pas l’aide. La sauvegarde conserve les aides ouvertes et utilisées. Aux Mélèzes, « Voir les projets » mène à l’office même à zéro pièce et avant la première descente.

En fin de visite, Léa rappelle que le nom de la station se change dans les réglages. « Nommer ma station » ouvre la fiche animée avec le nom actuel sélectionné. Le joueur peut garder le nom ou inscrire gratuitement sa première enseigne depuis la visite, même à zéro pièce.

## Premiers investissements

Aux Mélèzes, la troisième place coûte 1 000 pièces à partir du niveau 50, une montée rapporte 1,50 pièce au niveau 1 et les trois premières vitesses coûtent 200, 275 et 350 pièces. Le parking passe à 400 puis 1 600. Les deux premiers postes de location coûtent 500 et 3 300, et les premiers stocks 275 et 1 250.

## Écran de chargement

[Le PNG 540 × 960 approuvé](Sources/Branding/LoadingScreen.png) reprend la scène de Val des Pins et le troisième modèle visuel des Mélèzes (niveau 50). Unity l’affiche en fond statique avant la scène. Le trait de chargement appartient à la composition fixe. La [recette commune](../../../IDLE_GAME_FACTORY/validation/premiere-partie/CHARGEMENT.md) décrit le brief, la capture native et le montage.

Compiler le lecteur Windows depuis la copie V7 assemblée avec `-executeMethod Snowlift.GuideV7LoadingScreen.BuildWindows` et un `-snowBuild` inédit. L’assemblage de l’APK et l’export iOS appliquent le même fond. L’icône du lanceur provient de la configuration de production habituelle.

## Préparer le projet

Depuis ce dossier, utiliser Python 3.10+, Git et la copie V6 Windows ou la copie mobile qui a servi de base à l’APK V6. La copie mobile V7 sert aux deux cibles mobiles. Le script assemble le guide et l’économie, applique les correctifs Neige, Autos, Renommage et Économie de début, puis vérifie la scène, les dépendances et les sources de la version complète.

```powershell
python -B appliquer.py PROJET_V6_WINDOWS PROJET_V7_WINDOWS --platform Windows
python -B appliquer.py PROJET_V6_MOBILE PROJET_V7_MOBILE --platform Mobile
python -B appliquer.py PROJET_V7_MOBILE --platform Mobile --verify-installed
```

Les entrées Unity `Snowlift.AndroidRelease.BuildGuideV7Apk` et `Snowlift.GuideV7IosExport.Build` vérifient le manifeste de la même copie avant assemblage. Android conserve l’identifiant candidat et configure le code 13009. L’export iPhone conserve son identifiant et configure `1.3.0` build 7. L’[APK Android Guide V7](https://media.githubusercontent.com/media/Flombt/tycoon/main/Ski-Tycoon.apk) distribué à la racine reprend le jeu sans boutons météo, la neige automatique et le renommage en fin de visite. La signature de test correspond à celle de la V6. La version iPhone distribuée correspond toujours à la V6.

## Publier l’APK Android

Compiler un APK ou une IPA uniquement sur demande explicite de Flo pour la tâche en cours. Pour un APK demandé, utiliser une copie Mobile assemblée et vérifiée. Le paquet distribué à la racine du dépôt utilise l’identifiant `com.flombt.snowliftvalley.candidate` et le certificat de test déjà utilisé. Prévoir un `versionCode` supérieur à celui de l’APK publié. Pour Guide V7, ce code est défini dans AndroidRelease.cs. Lors de sa prochaine augmentation, actualiser l’empreinte de cette source dans sources.json avant de réassembler la copie.

```powershell
Unity.exe -batchmode -quit -buildTarget Android -projectPath PROJET_V7_MOBILE -executeMethod Snowlift.AndroidRelease.BuildGuideV7Apk -snowApk NOUVEAU.apk -logFile Unity-Android.log
```

Vérifier l’archive, l’identifiant, le numéro de version, la signature et l’alignement 16 Kio avec les outils Android. Remplacer `Ski-Tycoon.apk` à la racine de `Flombt/tycoon` sur `main` via Git LFS. Vérifier la révision distante puis le SHA-256 du binaire téléchargé depuis GitHub. Noter le résultat et préciser si un essai sur appareil a eu lieu.

## Reprise d’une carrière

Le schéma 20 importe une fois les deux profils et leurs fichiers de secours dans `Stations-Guide-V7`. Le dossier `Stations-Joyaux` de la V6 reste disponible pour un retour arrière. La reprise garde les chantiers payés, les options de Léa et les capacités déjà achetées. Une montée en cours se termine avec les passagers et le tarif qu’elle avait au moment de la sauvegarde. Certains niveaux historiques sont adaptés aux nouveaux paliers et plafonds.

## Contrôles

- Moteur Mono sur Windows · 15 contrôles de visite et de capital initial, 44 contrôles de chantiers et de catalogue, 162 lignes de devis et 1 000 niveaux des Mélèzes. Les essais alpins partagés vérifient aussi 23 633 achats, les doubles soumissions et les variantes des trois remontées.
- Reprise · 10 contrôles sur des états de test, dont un chantier payé et un siège occupé. Le lecteur Unity a ouvert deux profils archivés et récupéré le secours d’une carrière en conservant la progression du guide. Une deuxième ouverture a retrouvé la migration enregistrée.
- Lecteur Windows · visite complète à 486 × 864 et 360 × 640 avec reprise du suivi au toucher de Léa, fiche sans aide injectée, achat de 21 pièces, descente, office et fin de la visite.
- Visite à solde nul · lancer la recette `GuideWalkReview` avec `-snowlift-guide-solde-zero oui`. Elle vérifie deux achats personnels à l’École, le niveau aidé aux Mélèzes à zéro pièce, la reprise de l’aide utilisée dans l’archive et la fin de la visite avant toute descente. `GuideAidChecks` couvre aussi les devis simultanés, les variations du solde, le maintien et la séparation des profils.
- Nom de la station · le parcours Windows vérifie « Garder le nom » en 486 × 864, puis le renommage à zéro pièce en 360 × 640. La recette vérifie le tarif du renommage depuis les réglages et la persistance du nom comme de la fin de visite.
- Just Play · arrivée de Léa et fiche Autos à 486 × 864. Après retrait des aperçus, contrôle des réglages et des débuts et fins des trois premières chutes automatiques dans le lecteur Windows.
- Assemblage · le manifeste compare 95 entrées Windows et 100 entrées mobiles. La garde accepte la copie reconstituée et refuse une modification de Balance ou du parcours de Léa. Le code C# du jeu compile avec les symboles Windows, Android publics et iOS. Le lecteur Android V7 a été reconstruit avec Unity 6000.2.13f1. L’archive, l’identifiant, la signature, les permissions et l’alignement 16 Kio ont été vérifiés. Le test sur appareil reste à effectuer.
