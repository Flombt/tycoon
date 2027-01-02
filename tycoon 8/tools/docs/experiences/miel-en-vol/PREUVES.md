# Épreuves, résultats et limites

[Retour au bilan](README.md) · [Audit détaillé](AUDIT.md) · [Journal des décisions](JOURNAL.md)

## Cinq terrains d’essai

Les cinq copies ont été rejouées avec le même banc et leurs propres géométries, tarifs et horaires. Chaque ligne regroupe sept profils de progression. Le nombre de mesures inclut des valeurs descriptives. Il ne faut pas l’interpréter comme un nombre de tests indépendants.

| Parc | Mesures | Fin du profil actif | Attente voiture la plus longue | Attente piéton la plus longue | Retour du dernier passager du car au niveau maximal |
| --- | ---: | ---: | ---: | ---: | ---: |
| Le Val des Fossiles | 136 | 3,06 h | 38,0 s | 9,6 s | 2 158,97 s |
| La Ferme aux Tilleuls | 196 | 3,05 h | 28,7 s | 5,2 s | 2 076,47 s |
| La Fête des Lampions | 196 | 3,11 h | 29,1 s | 10,4 s | 2 246,00 s |
| Lagon Tycoon | 136 | 3,06 h | 54,9 s | 33,8 s | 2 048,47 s |
| Montgolfières du Miel | 276 | 2,46 h | 25,3 s | 8,4 s | 1 595,37 s |
| **Ensemble** | **940** | **35 parcours simulés** | **54,9 s** | **33,8 s** | **2 246,00 s** |

Les essais de progression et de charge de ces cinq copies ne déclarent aucun défaut. Ces résultats mesurent les scénarios du banc, aux tirages retenus. Le jeu Windows complet et les revues graphiques de cette livraison concernent le verger.

### Ce que ces autres projets ont révélé

- Sur la fête, 50 entrées donnaient initialement 49 retours à 45 minutes. Les repas et pauses pouvaient rallonger le programme d’un passager. La correction conserve les effets des pauses et la liberté des visiteurs individuels. Le banc suit désormais chaque passager au départ et au dernier retour, y compris après deux rechargements.
- Le Val et la fête enregistrent respectivement 149 et 118 services gratuits. Une prestation à zéro reste à zéro, sans accroissement artificiel du revenu ni offre d’augmentation de tarif.
- À la ferme, le circuit de tracteurs ne distinguait ses deux derniers niveaux que de 11 % au contrôle de silhouette. Le seuil de 12 % a été conservé. Le témoin voisin vérifie également la rivière.
- Dans le bassin à vagues, un recalage sur des marches immergées rapprochait les nageurs pendant 0,667 à 0,700 s. Les cinq paliers mesurent ensuite 0,433 / 0,200 / 0,467 / 0,367 / 0,467 s pour un seuil de 0,50 s. Ce test laisse possibles les croisements brefs.

## Une vente et deux décisions observées au même instant

Le banc et le lecteur démarrent après 4 080 pas de préparation à 30 pas par seconde. La billetterie encaisse au pas 349, le ballon au pas 406 et les gaufres au pas 416. Au moment du premier choix, le joueur a 18 pièces. Les deux améliorations coûtent 12 pièces. Le lecteur Windows achète effectivement le deuxième niveau du ballon et débite une seule fois les 12 pièces.

| Choix au pas 406 | Solde à 60 s | Solde à 180 s | Recettes à 180 s | Temps cumulé dans les files depuis le choix à 180 s |
| --- | ---: | ---: | ---: | ---: |
| Ne rien acheter | 74 | 271 | 271 | 616,5 secondes-personnes |
| Agrandir la billetterie | 74 | 265 | 277 | 640,4 secondes-personnes |
| Agrandir le ballon | 62 | 311 | 323 | 542,3 secondes-personnes |

À une minute, le guichet a remboursé son coût, le ballon ne l’a pas encore fait. À trois minutes, le ballon dégage 40 pièces de plus et économise 74,2 secondes-personnes d’attente par rapport au témoin. Cette conclusion dépend de la charge et des tarifs du verger. Les trois parcours partent du même état et ne font aucun autre achat. Le temps cumulé additionne les attentes individuelles.

Le premier réglage laissait le bâtisseur 213 secondes sans offre accessible. Après le deuxième, l’attente maximale hors absence est de 151 secondes chez l’obstiné. Le profil actif effectue son premier achat au bout de 14 secondes et atteint les zones suivantes à 8,87 et 63,47 minutes actives. Le distrait termine en 152,7 minutes. Le profil absent reste un témoin de reprise dont le temps actif exclut les périodes d’absence.

## Géométrie, circulation et preuve d’import

| Contrôle | Résultat et interprétation |
| --- | --- |
| Modèles éditables | 10 bâtiments sur 5 niveaux. 350 vues de la série retenue examinées. 29 réserves visuelles mineures restent consignées. La première série en comptait 18. Le contenu et les angles réexaminés ont évolué. |
| Géométrie | 220 origines conformes, 4 378 volumes fermés, 115 maillages dont 15 animés. Maximum par niveau de 7 808 triangles en vue proche et 6 520 en vue lointaine. |
| Passages | 495 trajets et 2 824 segments. La marge résiduelle la plus faible du contrôle est de 10,12 cm au niveau 5 de Pollen après prise en compte du rayon de 22 cm. |
| Contacts | 55 paires examinées, dont 45 liaisons fixes sous la tolérance de 3 mm et 10 cas de manches à air sans obstacle au sol. Ces cas ont été qualifiés et conservés dans les dossiers. |
| Voisinage | 144 000 configurations orientées et 1 125 combinaisons aux emplacements du plan réel, soit 45 paires de bâtiments × 25 couples de niveaux. Les cas synthétiques ne sont pas des parties jouées. |
| Réimport | 103 paires de FBX réimportées. Concordance des matrices, sommets, triangles, normales, UV, noms et affectations de matières. Une substitution et un fichier absent sont détectés. Les deux textures de palette sont identiques octet par octet. |
| Copie du catalogue | Le concept, la carte, le site, les prix, l’équilibre, les épreuves et le paysage concordent en JSON. Les onze fichiers WAV sont identiques. Une comparaison binaire de FBX n’a pas valeur de comparaison de géométrie. |
| Billetterie dans Unity | Quinze passages aux cinq niveaux, sans les erreurs de rotation que l’ancien outil laissait passer malgré ses indicateurs au vert. |
| Réseau du verger | 41 tronçons sur le plan, 28 ouverts, 27 engagés dans les parcours, dont 22 dans les deux sens. Respectivement 4, 0 et 0 boucles. Un trajet engagé décrit un itinéraire choisi et ne garantit pas la fin de chaque traversée. |

Le banc de stationnement utilise la géométrie du modèle orienté dans Unity. Le calcul du plan, le placement sur modèle et le rendu en partie ont des portées différentes.

- Les dix niveaux du verger fournissent 5 464 poses de voitures et 11 005 échantillons de marcheurs. Les 21 710 points de roue sur l’emprise sont supportés à la tolérance de 20 cm. Les 146 points sur la rue restent distincts.
- Sur neuf familles aux niveaux 1, 5 et 10, quatre appuis manquaient dans des virages en épi. Après correction, 88 736 points sur 88 736 sont supportés. Le plan en épi seul a aussi été rejoué sur ses dix niveaux, avec 39 307 appuis. Ce dernier contrôle recoupe le précédent.
- Le contrôle de l’assemblage du parvis couvre 27 plans en trois tailles. Les neuf variantes végétalisées déclarent leur sol intégré au seul premier niveau. Les 72 autres gardent leur fonctionnement initial. Les [captures commentées dans le bilan](README.md) montrent le premier et le deuxième niveau du verger.

## Lecteur Windows en portrait

La première minute et le parcours intégral ont des rapports distincts. Le premier compte 14 contrôles et 8 mesures. Le parcours intégral compte 58 contrôles, 87 mesures et 63 captures PNG, sans défaut automatique déclaré. Les vues citées ci-dessous ont aussi été examinées.

| Essai | Résultat observé |
| --- | --- |
| Défilement | Formats 360 × 640, 390 × 844 et 486 × 864, chacun en texte normal et agrandi. La position de la liste passe de 0 à 72 puis à 0. La ligne suivie se déplace, sans dérive de caméra, débit ni changement de profil. |
| Zoom | Les crans 1 et 120 conduisent à la même largeur de 35,9908 unités. Les événements sont simulés par le système d’entrée du lecteur. |
| Six charges du parc | Ballon 2 puis 10 passagers, Ronde 4 puis 12, dirigeable 4 puis 12. Sur les quatre instants du tour, 44 passagers donnent 176 positions comparées. Le point d’appui est contrôlé à 15 mm. Ce contrôle ne mesure pas chaque orteil à chaque image. |
| File courte sur copie | Trois voyageurs pour quatre places. L’attendu est de trois, le lecteur embarque les trois. Douze positions supplémentaires comparées et un écart maximal de 0,00245 mm sur ce relevé. |
| Relief et croissance | 28 allées ouvertes vérifiées sous le relief et 436 images de croissance contrôlées. Les emprises et les sommets bas ne couvrent pas toutes les faces et les parties mobiles. |
| Charge du lecteur | Au 95e centile, 0,459 ms en vue proche et 0,399 ms en vue large. Mémoire signalée de 213,8 Mo. Le rendu hors écran ne mesure pas le temps de présentation. |
| Rendu du paysage | Dans un essai à part et à trajectoire identique, la variante ancienne du parc entier affiche 1 410 517 triangles et 203 appels de dessin. La composition retenue descend à 1 081 434 triangles et monte à 249 appels. Les durées de rendu au 95e centile passent de 1,98 à 2,74 ms dans ce relevé. |

Le budget du paysage illustre l’intérêt d’une mesure multidimensionnelle. Le gain de triangles n’a pas diminué le nombre d’appels de dessin. Une seule paire de mesures sur ordinateur ne suffit pas pour promettre un gain de fluidité sur mobile. L’essai du paysage ne suit pas le même parcours que la revue de charge.

La campagne couvre l’exécutable Windows. Aucun APK, aucune IPA, aucune transaction réelle, aucun essai sur appareil physique. Le comptage des événements sonores et l’identité des fichiers ne valident pas à eux seuls la qualité d’écoute. Les achats et les offres récompensées restent en mode d’essai.

## Cas négatifs et compatibilité

- En retirant séparément les quatre temps d’image, la mémoire et chacun des deux compteurs, on obtenait sept rapports encore acceptés. Aujourd’hui, les sept sont refusés. Un compteur nul reste distinct d’un compteur absent. Le rapport réel est accepté.
- Une empreinte de modèle ou de palette est modifiée en conservant taille et date. L’étape est déclarée à reprendre. Le remplacement de la seule fiche Markdown directement référencée par un guide déclenche aussi une alerte.
- Trois substitutions d’images destinées à montrer des états différents ont été refusées. Le contrôle compare les données d’en-tête et les flux PNG compressés, indépendamment des autres métadonnées. Elle ne reconnaît pas toutes les images réencodées ou recadrées. La comparaison humaine garde sa place.
- Un nom de fonction est associé à un autre fichier du même responsable. Le nouveau contrôle rejette cette référence et un nom tronqué. Il ne prouve pas qu’une fonction contient la bonne logique.
- Une copie du moteur de `d4f514e` ne possédait pas deux propriétés employées par le banc de charge. La première compilation fournit onze diagnostics distincts. Le banc économique limité conserve les mesures de `minute`, `tarifer`, `occuper` et `jouer` calculées directement avec cet ancien moteur. Le résultat signale l’ouverture approximative, y compris au rechargement du cache. Les épreuves de charge restent refusées avant et après mise en cache. Les fichiers de ce moteur gardent la même empreinte.
- Les erreurs de compilation étrangères à ces deux propriétés, y compris une erreur du moteur actuel, restent bloquantes. La procédure de reprise et les limites des contrôles sont dans le [guide des essais](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/essais.md).

## Refaire les vérifications

Depuis `IDLE_GAME_FACTORY`, utiliser les jeux d’essai et les copies prévues par les guides. Les commandes ci-dessous supposent que le témoin a été créé sous le nom `essai-verger`, comme dans le [bilan](README.md). Pour une copie déjà produite, utiliser son identifiant à la place.

```powershell
python -B -m usine equipe --mission capitalisation --places 4
python -B -m usine controle
python -I -S -B usine/references.py
python -I -S -B -m unittest discover -s validation/equipe
python -B -m unittest discover -s validation/equipe
python -B validation/premiere-partie/test_ouverture.py
python -I -S -B validation/snowlift/test_references.py
dotnet run --project validation/mecaniques/Scenarios.csproj -- --minute
dotnet run --project validation/premiere-partie/Cycles/Cycles.csproj -- ../Futurs_jeux/essai-verger/Fabrique/Site.json
python -B -m usine.preuves ../Futurs_jeux/essai-verger
```

Le test des cycles utilise le site produit jusqu’à l’étape `epreuves`. La dernière commande demande de terminer la revue et la livraison au préalable. Poursuivre la procédure de [fabrication](../../../IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md) sur la copie pour obtenir ces preuves. Pour une nouvelle création, reprendre les [contrôles 3D](../../../IDLE_GAME_FACTORY/validation/qa3d/README.md), les [imports Unity](../../../IDLE_GAME_FACTORY/validation/unity/README.md) et les [contrôles de parking](../../../IDLE_GAME_FACTORY/validation/parkings/README.md). La version isolée de Python ne charge pas Pillow. Relancer avec les dépendances avant de conclure sur les images.

### Résultat de la dernière campagne

| Vérification | Résultat et portée |
| --- | --- |
| Suite de l’équipe avec Pillow | **269 tests réussis**, aucun saut. |
| Même suite en mode isolé | 266 réussites et trois tests d’image non exécutés. Ce deuxième passage recoupe le premier. |
| Références et ouverture | Neuf essais des références, huit essais de la première partie et 22 essais des règles de rappel sans APK, tous réussis. |
| Scénarios de simulation | Six scénarios de transport et huit scénarios de cycle validés, avec reprise d’un embarquement ancien et file courte. |
| Dossier du jeu | Neuf étapes à jour et preuves cohérentes. Les 145 éléments de l’archive Windows vérifiés. Les sources de développement restent séparées de la distribution. |
| Contrôle du ZIP du kit | Le contrôle de l’index dans un dossier temporaire profond passe sur une extraction de la révision `27462a0`, puis sur la même extraction assortie des rapports. Les répertoires voisins du kit restent hors de la copie. |

Le [sommaire par domaine](AUDIT.md#index-constats) et la page HTML locale partagent les mêmes 134 identifiants. Le document public contient 265 renvois vers 84 fichiers du dépôt. Les 76 fiches de prévention ajoutées ont toutes leur source citée dans le rapport. Le contrôle automatique porte sur les chemins des fichiers et sur les ancres explicites des constats. Le sens des références et les titres Markdown libres ont été relus séparément.

## Deux contrôles ajoutés après la première livraison

Sur une seule plateforme, l’ancien contrôle acceptait une capture manquante ou la vue pleine en double. Les deux erreurs ont été reproduites, puis refusées avant la validation de la revue et lors de la relecture du dossier. Les dix-sept images fixes sont complétées ici par sept images déterminées à partir des modes de transport et des tailles de file. L’essai couvre aussi le retrait d’une mesure, une dérive de 15,01 mm et une installation à niveau unique.

| Trois personnes sur quatre places | Quatre personnes sur la même plateforme |
| --- | --- |
| ![Le siège au premier plan est vide](preuves/groupe-3.png) | ![Un quatrième voyageur occupe le siège](preuves/groupe-4.png) |

Les deux captures montrent une différence au premier plan et dans la file. Le décor peut masquer certains passagers. Les positions sont vérifiées dans la scène. L’unicité des 63 fichiers est une observation supplémentaire de cette production. Le [contrôle systématique](../../../IDLE_GAME_FACTORY/usine/preuves.py) porte sur les 17 vues fixes et les essais de groupe applicables.

Le [test des cotes](../../../IDLE_GAME_FACTORY/validation/equipe/test_parkings.py) déduit les contacts des pneus dessinés par le générateur et les confronte aux sondes du [banc Unity](../../../IDLE_GAME_FACTORY/validation/parkings/EssaiParkings.cs). Une copie mémoire décale un point de 1 cm en longueur. Une autre le relève de 1 cm. Dans chaque cas, les trois carrosseries échouent. Elles passent après restauration. Les cotes restent déclarées des deux côtés et une divergence est désormais détectée.
