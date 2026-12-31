# Production et régressions

## Première partie et économie

- Configurer `Assets/Tycoon/Config/Site.json`. Le nombre de paliers découle de `maxLevel` par installation. Lister les capacités réelles et l'effet visuel de chaque palier avant de modéliser. Conserver les gains en unités entières, les délais en ticks et les files bornées. Tester le premier achat avec les seuls revenus de la boucle.
- Séparer visite, réservation, service, sortie, recette et chantier. Conserver le trajet d'un occupant jusqu'à la fin de son service ou reporter sa progression normalisée. Un désistement libère la réservation sans valider le service. Tester fermeture en pleine file, autre destination et réouverture.
- Recalculer le devis lors de l'achat. Deux appuis consécutifs doivent produire une seule dépense. Vérifier la dernière pièce, une pièce manquante, la reprise au milieu des travaux, le cas du profil de secours et la comparaison avec un parcours continu.
- Enregistrer ensemble le crédit plafonné et le repère UTC. Tester arrière-plan répété, heure reculée, absence prolongée et redémarrage immédiat. Un paiement dépend de la simulation, même hors champ.
- Pour équilibrer un rebirth, comparer le temps d’accès aux mêmes secteurs depuis le départ, avec les recettes et les achats réels. Fixer un palier facultatif, afficher le bonus permanent et vérifier que les devis des secteurs tardifs augmentent moins vite que les recettes. Contrôler le crédit d’absence séparément des primes ponctuelles et sauvegarder le bonus avec l’état réinitialisé.

## Art et import

Partir d'une clé stable et d'un niveau, d'un manifeste et des sources éditables. Associer à chaque variante emprise maximale, pivot, façade, échelle, places, repères d'entrée et de sortie et trajectoires locales. Estimer les capacités indépendamment du nombre de maillages. Garder les adaptations manuelles hors du fichier généré.

Détecter les changements par empreinte. Préparer les fichiers modifiés, contrôler leur intégrité, puis charger les modèles dans Unity. Si le nouveau modèle est rejeté, restaurer les fichiers antérieurs et le registre. À défaut de variante, employer le niveau compatible précédent avec les places complémentaires ou un modèle provisoire. Vérifier une livraison partielle, son réimport identique et son remplacement à la reprise d'un profil existant. Ne pas réexporter des sources déjà livrées en bon état.

Un export peut inverser les deux axes horizontaux même avec conversion d'axes activée. Comparer un repère de façade du modèle à sa fiche. Appliquer le demi-tour à la seule instance si la rotation rétablit le repère dans la tolérance. Rejeter une autre divergence. Vérifier dans le moteur le contact des pieds, les deux extrémités d'une traversée, les matériaux et les emprises.

Le tracé piéton, les accès en pente et le tablier des ponts doivent partager leur profil de hauteur. Contrôler les appuis sur des prises extraites du modèle à son échelle réelle. Dans le lecteur compilé, vérifier aussi les vitres, les changements de niveau et les croisements en charge.

Dimensionner chaque famille au niveau maximal en réservant les accès puis garder une échelle commune à ses variantes. Vérifier la taille de la même personne au sol et en service. Préférer les appuis nommés du fournisseur. Si les prises sont extraites du maillage, tester les deux diagonales et la conservation des quadrilatères, puis refuser une perte silencieuse des appuis.

Séparer stock commercial, nombre de postes physiques et places de chaque trajet. Pour les moyens de transport, donner au groupe une seule horloge, un seul véhicule et une place par passager. Sauvegarder la phase du cycle. Reprendre en cours de chargement, en mouvement et au retour à vide. Pour deux voies, vérifier deux personnes en prise au même instant, une réservation ou une marche d’approche ne suffit pas.

## Gestion et progression

Séparer les personnes en chemin, en file et en activité. Confronter les départs possibles aux départs de la dernière minute. Proposer le levier qui augmente réellement le débit ou réduit l’attente et chiffrer le gain. Comparer les stratégies sur une durée commune à conditions initiales identiques. Séparer recettes, primes, abandons, attente et variété des visites. Prendre les mesures du moteur cible quand les calculs divergent entre moteurs.

## Parcours des visiteurs

- À la sortie du guichet, diriger chaque visiteur vers l’atelier ouvert et compatible dont la file compte le moins de personnes. Compter aussi les visiteurs déjà en chemin. Départager les files égales selon l’accès, les prérequis, le matériel et la progression du parc. Réserver la place dès l’affectation, dans la simulation. Une fermeture ou un désistement libère la réservation.
- Quand le guichet ou tous les ateliers compatibles sont pleins, faire venir le visiteur jusqu’à l’accueil, puis le diriger directement vers une sortie piétonne. Le guichet encaisse le billet seulement lorsqu’il peut attribuer une place. Montrer un emoji mécontent au-dessus du visiteur pendant le départ. Prévoir des trajets de sortie lisibles qui dégagent les accès aux files.
- Donner à la voiture un arrêt dans une place libre et un repère de débarquement par portière utilisée. Synchroniser l’ouverture, la sortie successive des passagers et la fermeture sur la même horloge. Raccorder le pas de descente à la marche au sol vers l’accueil. Garder la même personne visible de la portière au guichet.
- Vérifier en portrait le débarquement, la bifurcation vers deux files de tailles différentes et le départ quand la dernière place est prise. Tester aussi deux arrivées qui se disputent cette place, la fermeture en cours de trajet et la sauvegarde pendant une réservation ou un débarquement.

## Caméra et commandes

La personne préfère une montée de l'aval vers le haut à droite. Pour reprendre cette vue, utiliser une caméra orthographique, inclinaison 46°, rotation Y −11,5°, roulis nul. Une rotation positive inversait la diagonale. Vérifier que le point au nord se projette plus haut et plus à droite. Régler la largeur selon l'échelle du site et le bas de l'écran occupé par l'interface. Conserver ces axes au recentrage et à l'ouverture d'une fiche.

Rendre visibles le point d'arrivée, le premier gain, le prochain achat et son coût. Vérifier les cibles au pouce à 360 × 640 et 390 × 844. Un glissement ou pincement ne doit laisser aucun achat au relâchement. Tester un rayon au-dessus d'un chemin et les occultations par les toits. Mesurer la carte chargée, préciser l'appareil, le nombre d'images, la population et les limites de comparaison.

Pour la personne, garder la vitesse ×1, un solde fixe en haut à droite et les commandes en bas comme dans Snowlift. Chaque vente automatique met à jour le total en silence, sans message de gain. Vérifier la molette avec des pas de 1 et de 120, le pincement et le recentrage.

Terrain, chemins et sol d'un seul tenant : appliquer [terrain.md](../../../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/terrain.md). Répartir les futurs sites selon le relief. Garder la forêt entière jusqu'au chantier et ouvrir simultanément la clairière, le chemin et la cible tactile. Proposer le devis dans le menu du domaine. Avant achat, vérifier qu'un appui sur le bois et l'ouverture du devis ne révèlent aucune parcelle.

Sur le premier lieu visible, montrer le solde rapporté au prix, puis la disponibilité de l’achat. Retirer le repère une fois acheté. Signaler une ouverture par des changements locaux du terrain, du sentier et du bâtiment. Respecter les mouvements réduits et laisser au joueur le contrôle du cadrage. Le suivi facultatif d’un personnage doit céder immédiatement au glissement.

## Diagnostic depuis le projet

Utiliser le menu de vérification de `Assets/Tycoon/Editor/TycoonChecks.cs` ou l'équivalent PowerShell suivant, éditeur du projet fermé.

```powershell
$version = ((Get-Content ProjectSettings/ProjectVersion.txt -TotalCount 1) -split ': ')[1]
$editor = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe"
$project = (Get-Location).Path
$arguments = "-batchmode -nographics -quit -buildTarget Win64 -projectPath `"$project`" -executeMethod TycoonChecks.Run -logFile -"
$check = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
if ($check.ExitCode) { throw "Échec du contrôle Unity" }
```

Compiler et lancer avec `pwsh -NoProfile -File Tools/Build-Windows.ps1 -Launch`. Le lecteur se trouve dans `Builds/Windows/Tycoon.exe`. Le test PlayMode du projet complète le contrôle logique. Conserver le jeu réel à sa vitesse normale.
