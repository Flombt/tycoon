# Snowlift Valley 1.3.0

> **Guide V7** · [Visite de Léa, économie alpine, neige et fiche Autos réunies](GuideV7/README.md). Utiliser ce lot pour assembler un nouveau projet Guide V7 depuis la base Guide V6.

> **Guide V6** · [Tutoriel libre, office et tarifs de chantier](GuideV6/README.md). À intégrer après [V5](GuideV5/README.md), en préservant les travaux parallèles.

> **Guide final V5** · [Visite interactive, économie et sources de l'atelier](GuideV5/README.md). Intégrer après comparaison de la base cible ; préserver les correctifs parallèles.

> **Accès → Autos** · [Cadence de départ à 25 s et ordre des cartes](ArriveesAutos/README.md), pour Windows Économie 1.4.0 et Guide V7.

> **Nouvelle économie** · Appliquer [Économie](Economie/README.md) après Interface30 et les raccords du village. La [recette](Economie/README.md) couvre les 19 sites et les banques de développement v19.

> **Étape précédente** · après HorsLigne puis OffresPremium, appliquer [Interface30](Interface30/README.md). Les anciennes quantités et commandes ci-dessous sont historiques ; les nouvelles offres sont de 30 visiteurs après achat et ouverture de l’arrêt, sans commande publique de 200 visiteurs.

Le [lot visiteurs](Visiteurs/README.md) s’applique à une copie de la 1.3.0 assemblée. Il ajoute deux tenues hivernales et améliore les appuis au parvis.

Le [lot rappels Android](Notifications/README.md) s’applique à une copie de la 1.3.0 assemblée. Il ouvre la fiche de la piste noire au toucher d’un rappel lorsque les gains hors ligne en couvrent le prix.

Cette intégration ajoute la boutique de joyaux, les choix de retour, le car offert de 50 passagers et l'hélistation près du premier parking à une copie de Snowlift Valley 1.2.0. L'original complet, les sauvegardes et les exécutables restent hors du dépôt. La fabrique de nouveaux jeux fonctionne indépendamment du projet de ski.

## Reproduire sur la 1.2.0

Depuis ce dossier, avec Python récent, Git et Unity 6000.2.13f1, choisir une destination neuve et courte.

```powershell
python appliquer.py "RACINE_PROJET_1.2.0" "NOUVELLE_COPIE_1.3.0" --unity "CHEMIN_DE_UNITY.EXE"
```

Le script compare les fichiers au manifeste [sources.json](sources.json), applique [Station.patch](Station.patch) à la copie, vérifie les résultats puis ajoute [le module de commerce](../../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park/Commerce) et [l'hélistation](Heliport/FlightDeck.cs). Avec l'option Unity, il reconstruit le terrain et dégage l'emplacement. Sans cette option, exécuter `Snowlift.EntranceSceneBuilder.AssembleScene` avant de jouer. Les fichiers de travail et les modèles générés sont reconstruits localement. Un projet divergent doit être rapproché manuellement avant application.

Le départ de l’hélicoptère suit l’axe avant réel (−Z) : montée, demi-tour en vol stationnaire puis translation avant. Les [tests de trajectoire](FlightDeckTests/FlightDeckPlay.cs) couvrent les trois issues de l’offre et les inversions en vol.

Le [fichier Blender éditable](Heliport/Alouette.blend) reste hors des ressources Unity. Le [script Blender](../../IDLE_GAME_FACTORY/atelier/heliport.py) produit le fichier éditable, le maillage compact et trois vues de vérification. Pour le rejouer, choisir un dossier neuf.

```powershell
blender -b --factory-startup --python-exit-code 1 --python ../../IDLE_GAME_FACTORY/atelier/heliport.py -- "DOSSIER_NEUF"
```

## Vérifier

Sur une sauvegarde d'essai, suivre l'approche à droite de l'entrée, la pose, le toucher de l'appareil et le départ. Annuler une vidéo, puis en terminer une. Déverrouiller séparément la ligne normale. Contrôler 50 entrées et retours, une sauvegarde au milieu, puis la ligne de 200 visiteurs et le passage au niveau maximal. Tester le retour après 30, 60 et 120 minutes, l'échange, le cadeau gratuit et les deux profils.

Consulter les [captures et chiffres](../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/commerce.md), les [anciennes fiches](../../BUGS-ET-CORRECTIONS/README.md) et les [conditions d'activation](../../MOBILE_TYCOON_FRAMEWORK/Tools/Commerce/README.md). En version Windows, le bouton vidéo joue une simulation, le profil Essai permet de simuler une commande et la partie normale ne déclenche aucun achat en argent réel.
