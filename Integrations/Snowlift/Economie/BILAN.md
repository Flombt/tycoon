# Ski Tycoon · Ce que change une place de plus

À la station des Mélèzes, **le niveau paie mieux chaque passage, le siège accueille un passager de plus et la vitesse raccourcit le trajet**. Doubler la capacité d’une ligne peu fréquentée ne double donc pas sa recette. Lors de l’achat de la troisième place par le profil équilibré, la ligne a offert 48 places en trois minutes au lieu de 32, pour les mêmes 15 passagers et 85,50 pièces. Avec une file imposée de douze personnes, le dernier passager est en revanche sorti **25,2 secondes plus tôt**.

| Avant, niveau 1 | Nouvelle fiche, niveau 12 | Troisième place disponible | Après les deux achats |
|---|---|---|---|
| ![Trois progressions de même prix](Preuves/avant.png) | ![Gain et durée](Preuves/niveau-12.png) | ![Prix au niveau 50](Preuves/niveau-50.png) | ![Trois places et trajet plus court](Preuves/trois-places.png) |

Les images viennent du lecteur Windows en portrait. [Même niveau au départ](Preuves/debut.png) · [Après redémarrage](Preuves/reprise.png) · [Huit places au maximum](Preuves/niveau-1000.png). La trésorerie est alimentée uniquement pour les démonstrations de palier. Le symbole ∞ identifie le mode maximum.

## Diagnostic et choix de progression

L’ancienne fiche montrait le prochain palier à 25 alors que plusieurs axes du moteur allaient jusqu’à 400. La même grille demandait trois fois 20 à l’ouverture et trois fois 34,50 au niveau 12. Acheter un rang de sièges n’ajoutait une place qu’à certains seuils. L’ancien « Câble » donnait un coefficient de vitesse. L’affichage séparait mal la capacité potentielle et le revenu réellement encaissé.

La nouvelle première ligne sert à augmenter le revenu par visite. Au niveau 12 des Mélèzes, la vente de base est de **1,65**, le prochain gain de **0,05** et le prix de **24,99**. La seconde ligne reste visible jusqu’au déblocage puis demande de payer la place. La troisième affiche le temps actuel et le temps prévu. La jauge de niveau est conservée. Les états de chantier, de verrouillage, de fonds insuffisants et de maximum sont distincts. La file apparaît dans le bandeau. Le compteur de recette additionne les encaissements des 60 dernières secondes de jeu, y compris au démarrage où il peut encore valoir zéro.

| Niveau | Apparence de la remontée | Prix du niveau suivant | Place débloquée, sur achat séparé |
|---:|---|---:|---:|
| 1 | Bois | 19 | 2 incluses |
| 25 | Bois renforcé | 32,65 | — |
| 50 | Acier | 49,32 | 3ᵉ pour 1 650 |
| 100 | Bronze | 91,61 | — |
| 150 | Argent | 148,66 | 4ᵉ pour 4 750 |
| 300 | Or | 455,79 | 5ᵉ pour 13 500 |
| 500 | Platine | 1 486,14 | 6ᵉ pour 38 000 |
| 800 | Cristal | 6 804,45 | 7ᵉ pour 112 000 |
| 1 000 | Légende alpine | Maximum | 8ᵉ pour 285 000 |

Pour le passage du niveau n au suivant, x vaut n − 1. Le prix en pièces est **base × (1 + 0,024x) × exp(0,0036 × rythme × x)**, arrondi une seule fois au centime. La base et le rythme varient selon le site. Les 999 niveaux payants des Mélèzes coûtent 3 545 144,49 pièces au total. Les gains par point sont propres à chaque site. Les neuf stades apportent respectivement 1, 1, 2, 2, 3, 4, 6, 8 et 10 points par niveau. À l’entrée d’un stade, le moteur ajoute 4 % des points antérieurs arrondis par défaut, avec un minimum de deux points. Aux Mélèzes, un point vaut 0,05 pièce avant le coefficient de saison.

Après k achats, le prix de la vitesse suivante est de **350 × 1,134ᵏ** aux Mélèzes. La vitesse relative vaut **1 + 0,58k / (34 + k)** avec 40 achats. Le trajet mesuré passe de **30,67 à 30,17 s**, puis tend vers **23,25 s** à son maximum. La seconde ligne aérienne emploie 0,46 et la cabine 0,39. Les prix de départ sont de 1 850 et 3 150. Les sièges de la deuxième ligne coûtent 2,45 fois ceux des Mélèzes. La cabine part à quatre places. Les passages à six puis huit places coûtent 16 800 et 96 200 aux niveaux 100 et 500.

## Les 19 sites et les services transversaux

| Équipement | Dépenses et effets distincts |
|---|---|
| [Parking](Preuves/parking.png), [billetterie](Preuves/guichet.png), location | Agrandissements du parking de 490 à 398 000, guichets de 740 à 68 000, postes de location de 610 à 15 900. Cinq guichets peuvent progresser séparément. La location a aussi son stock de skis et de planches. Les durées de service ont un plancher et conservent leurs fractions de tick. |
| Deux télésièges et une télécabine | Déblocages par le réseau de pistes. Recette pour chaque embarquement réel. Le rééquipement s’effectue à vide et respecte les passagers en vol. |
| École, Bleue, Rouge, Noire | Les pistes supérieures ouvrent pour 1 840, 14 100 et 48 600. Bosse, slalom et entretien ont des effets dédiés. La flotte, la lame et la vitesse des dameuses restent liées aux pistes ouvertes. |
| [Restaurant](Preuves/restaurant.png) et [moniteurs](Preuves/moniteurs.png) | Restaurant à 2 380, puis salles et service. Chalet de cours à 1 580, groupes et effectifs séparés. Les repas et les leçons restent facturés aux clients servis. |
| Luge et snowpark | Constructions à 4 160 et 22 800. Parcours, accès, débit, vitesse, second guichet et stands selon les équipements disponibles. |
| Sorbiers, tapis, corde et tire-fesse | Le niveau général agit sur chaque vente. Les équipements physiques gardent leurs propres capacités, lignes ou intervalles. |
| [Bains](Preuves/bains.png) | Bâtiment de 65 000 à 235 000 par extension, places dans l’eau et temps de bain distincts. |
| Services annexes | Arrêt à 3 650, dessertes et cadence séparées. Les trajets de car ne sont pas imputés à un autre bâtiment. La saison 2 conserve sa logique de redémarrage partiel et son multiplicateur. Aucun commerce absent de la carte n’a été inventé. |

Les icônes sont dessinées dans Unity. Les neuf étapes modifient les détails et matériaux. Les changements 3D concernent surtout les remontées, jusqu’aux places occupables et aux portillons. Les autres bâtiments conservent leurs évolutions physiques propres. Les grands paliers utilisent un retour lumineux et sonore. Le système respecte les préférences de réduction des effets et de son.

## Équilibrage mesuré

Les cinq profils utilisent les mêmes offres et les mêmes visiteurs que la partie normale. Une stratégie privilégie une catégorie d’achats selon un cycle déterministe. Une fois son objectif choisi, elle économise jusqu’à pouvoir payer. Il ne s’agit donc pas d’un joueur omniscient cherchant le meilleur placement à chaque image. La première commande est programmée à huit secondes. Aucun essai illimité, vidéo, crédit de test ou achat en argent réel dans ces mesures.

### Quel effort demande un achat ?

La partie commence avec 100 pièces. La première amélioration est immédiatement accessible. Sans dépenser, la station produit l’équivalent de 19 pièces en 20,63 s. Le premier achat à huit secondes est un choix de scénario et ne mesure aucune attente imposée. Avec les 100 pièces initiales et sans autre dépense, la première vitesse devient finançable à **3 min 21 s**, la Bleue à **16 min 07 s** et le restaurant à **20 min 39 s**.

Les 1 650 pièces d’une troisième place sont réunies en 14 min 37 s sans dépenses. Ce délai ne tient pas compte du niveau 50. Avec constructions, changement de saison et autres investissements, l’achat réel a lieu après **2 h 03** chez le profil capacité et **5 h 01** chez le profil équilibré. Le joueur qui veut cette place tôt doit donc privilégier les niveaux des Mélèzes. Il faudra observer sur téléphone si ce premier seuil arrive trop tard.

Le premier réglage demandait 985 000 pièces pour la dernière extension des bains. Un profil a économisé 5 h 52 pour cet achat. Le prix a été ramené à 235 000 et le haut de la courbe du parking à 398 000. Dans la nouvelle simulation, les bains demandent 38 min 30 s au profil équilibré pour cette extension. Le plus long intervalle entre deux achats des cinq profils passe de 10 h 21 sous l’ancienne économie à 1 h 23 au maximum. Ce délai mesure la fidélité à la cible choisie. D’autres achats restent possibles pendant l’épargne.

### Profil équilibré en continu

Les recettes sont cumulées sur les deux saisons, avant dépenses. Les files et les places offertes sont mesurées sur les trois remontées principales. La saison 2 réinitialise certaines installations, ce qui explique le recul du niveau des Mélèzes entre 30 minutes et une heure.

| Durée | Recettes en pièces | Sites ouverts | Niveau des Mélèzes | Places | Attente moyenne |
|---|---:|---:|---:|---:|---:|
| 5 min | 422,20 | 5 | 3 | 2 | 11,09 s |
| 15 min | 1 570,40 | 6 | 7 | 2 | 38,96 s |
| 30 min | 3 241,90 | 6 | 10 | 2 | 33,52 s |
| 1 h | 7 595,02 | 7 | 6 | 2 | 23,74 s |
| 3 h | 46 410,85 | 11 | 33 | 2 | 18,27 s |
| 6 h | 302 906,20 | 14 | 50 | 3 | 16,92 s |
| 12 h | 1 744 825,48 | 19 | 50 | 3 | 14,82 s |
| 24 h | 8 030 988,09 | 19 | 127 | 3 | 13,73 s |
| 48 h | 24 189 595,91 | 19 | 427 | 5 | 12,77 s |
| 72 h | 69 372 528,71 | 19 | 962 | 7 | 12,36 s |

Auparavant, le même profil encaissait 643,35 pièces en cinq minutes et ouvrait neuf sites en une heure. Il atteignait le plafond de 400 aux Mélèzes en trois jours, avec six places. La nouvelle progression est plus lente au départ. Elle autorise ensuite davantage de dépenses sur les sites déjà ouverts.

### Comparaison au bout de trois jours

| Priorité | Recettes continues | Niveau des Mélèzes | Places | Occupation cumulée | Niveau avec retours |
|---|---:|---:|---:|---:|---:|
| Niveaux | 102 468 160,55 | 1 000 | 8 | 4,40 % | 148 |
| Vitesse | 43 271 004,15 | 738 | 6 | 6,95 % | 54 |
| Capacité | 85 371 087,16 | 1 000 | 8 | 4,94 % | 57 |
| Construction | 79 568 110,49 | 998 | 7 | 4,79 % | 94 |
| Équilibre | 69 372 528,71 | 962 | 7 | 5,46 % | 73 |

Les retours reproduisent une première heure active puis cinq minutes de jeu par heure. Cela représente 415 minutes actives en trois jours. Les cinq profils accèdent aux 19 sites. L’équilibré reçoit 1 782 088 pièces en activité et 4 021 949,17 en absence. Aucun avantage publicitaire n’est compté.

**Ce que les moyennes cachent.** Le profil niveaux finit 20 % devant le deuxième et génère 2,37 fois les recettes de la stratégie vitesse. Le seuil d’alerte automatique de 50 % devant le deuxième n’est pas franchi. Il reste un écart important avec le dernier. Après les premières files, la demande devient la contrainte principale. L’occupation cumulée du profil équilibré tombe de 50 % à cinq minutes à 5,46 % après trois jours. Une place ou une vitesse supplémentaire peut alors réduire l’attente sans augmenter immédiatement les ventes. Pour un prochain essai humain, observer d’abord la fréquentation des lignes supérieures et le délai du troisième siège. Les deux premiers profils à atteindre 1 000 le font après environ 65 h et 70 h de jeu actif.

## Vérifications et limites

- **Achats.** 23 631 achats payants, 22 977 incréments de revenus positifs, 23 810 prix relus sur les fiches, 179 essais à un centime près puis au solde exact, 179 doubles soumissions et 93 plafonds. Le débit cumulé du test financé est de 36 948 028 106 centimes. Les montants n’ont pas été reconvertis depuis un texte pour débiter le joueur.
- **Transport.** 21 scénarios de douze passagers. À vitesse initiale et tarif identique, la dernière sortie intervient après 156,7 s avec deux sièges, 131,5 s avec trois et 107,3 s avec huit. Les trois essais encaissent les mêmes 3 228 pièces au tarif de test de haut niveau. Les sièges sont remplacés à vide. Le test vérifie aussi la reprise en vol.
- **Persistance.** 170 reprises, dont 75 pendant des travaux. Mono pouvait refuser la dameuse en fin de parcours pour un écart de 0,0019 mm entre deux calculs flottants. Après correction, le scénario de construction à six heures reprend. Les quatre pistes acceptent l’extrémité au demi-tour et au retour, tout en rejetant un décalage d’un millimètre et une valeur non numérique.
- **Interfaces.** 158 lignes et 30 relevés, 1 000 niveaux aux Mélèzes, six capacités et 40 vitesses. Lecteur Windows en 360 × 640, 390 × 844 et 486 × 864, texte agrandi et mode maximum compris. Correction du texte coupé, de la jauge de palier et du reflet qui traversait le gain. Après relance, le profil conserve le niveau 50 et trois places. Le dernier raccord de l’École a été intégré et contrôlé sur les formats 360 et 486.
- **Performances.** Deux passages de 60 s après 10 s de chauffe par version sur le lecteur Windows à 486 × 864, ordre inversé au second passage. Au premier, le 95ᵉ percentile du temps par image passe de 8,65 à 12,40 ms. Au second, il passe de 12,78 à 12,53 ms. Le coût médian de l’interface reste entre 0,047 et 0,056 ms. Ces mesures en ouverture, avant le dernier raccord du terrain, sont sensibles à la charge de la machine. Elles ne prouvent ni un gain constant ni la fluidité sur téléphone à pleine capacité.
- **Portée.** Les parcours longs utilisent le moteur C# à 30 pas par seconde sous .NET. Les tests ciblés s’exécutent sous Mono. Les différences de flottants peuvent modifier l’ordre des arrivées. Les contrôles longs ont précédé la tolérance de fin de damage et le dernier raccord visuel. Le lecteur Windows réemploie la scène existante et le code de jeu recompilé. Les sources Android publiques compilent avec les références du lecteur. Aucun APK, test matériel Android ou passage complet de la suite historique dans l’éditeur Unity. Plusieurs anciens scénarios de la 1.3.0 supposent encore les anciens tarifs. Les essais automatiques ne mesurent pas la rétention.

## Données reproductibles

[Installation et reproduction](README.md) · [Ancien barème en jeu](Mesures/avant.csv) · [Courbes par site](Mesures/courbes.csv) · [Épargne sans achat](Mesures/ouverture.csv) · [50 relevés en continu](Mesures/continu.csv) · [50 relevés avec absences](Mesures/retours.csv) · [Décisions du profil équilibré, extrait](Mesures/decisions.csv) · [Scénarios avec et sans achat](Mesures/impact.csv) · [Temps par image](Mesures/performances.csv)

Les colonnes financières suffixées `_ct` sont en centimes. Les intervalles suffixés `_s` sont en secondes. Une valeur de −1 pour une première action indique qu’elle n’a pas encore eu lieu. Pour l’amortissement, elle indique que les ventes récentes ne permettent pas cette estimation. Les noms techniques Turquoise, Orange et Violet désignent les trois lignes aériennes.
