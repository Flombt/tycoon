---
name: tycoon-accueil
description: Concevoir une entrée identifiable au niveau 1, choisir des modules de parking extensibles selon le lieu et intégrer leur route dans un jeu tycoon. À appliquer dès la conception et lors des modifications des accès.
---

# Organiser l’arrivée

## Construire une entrée qui annonce le lieu

Dès le premier niveau, dessiner une silhouette ample et reconnaissable à la caméra du jeu. Encadrer la traversée par un portique, un pavillon ou une structure propre à l’univers. Intégrer le guichet au bâtiment et garder la caisse, le visiteur servi et son indicateur visibles. Tester le chemin du trottoir à la première activité et le retour. Le modèle garde le passage libre aux épaules, y compris au virage. Un changement de couleur, un nom au-dessus d’une caisse isolée ou un grand panneau ne suffisent pas.

Comparer un achat avant et après à la taille du joueur. Vérifier les éléments de façade sous le store, la position du guide de départ sur l’écran et les sommets en mouvement. Une nacelle doit rester visible malgré les compteurs. Partir de la hauteur prévue dans la maquette et mesurer l’enveloppe réellement exportée après Blender.

## Choisir une implantation réalisable

La [bibliothèque de parkings](../tycoon-parking/SKILL.md) choisit le plan pendant l’étape `concept`. Lui décrire le terrain réel dans `parking.terrain` : relief, largeur, profondeur, visiteurs attendus. Lire ensuite la raison du choix et les trois plans suivants avec `python -B -m usine parkings choisir <jeu>`, une fois le concept écrit.

Comparer les modules réellement disponibles avec le site. Pour chaque famille candidate, relever les dimensions des dix niveaux, la capacité, les raccords de voirie, la place pour manœuvrer, la hauteur, le relief, les obstacles et l’espace restant pour la dernière extension. Éliminer les candidats incompatibles avant de choisir la silhouette la plus juste.

| Terrain | Solution à examiner | Motif de refus |
| --- | --- | --- |
| Plaine ou large clairière | Îlots de surface qui s’étendent latéralement, auvents adaptés au climat | Extension sur une future attraction ou une voie piétonne |
| Centre dense ou emprise étroite | Étages, ou passage progressif au souterrain avec rampe et accès piéton indépendant | Hauteur insuffisante, rampe infaisable, sous-sol inondable ou sortie cachée |
| Relief | Terrasses étagées ou galerie dans le relief | Pente excessive, trajet coupé, terrasse flottante |
| Quai, station ou autre site contraint | Modules compacts et extensibles, accès raccordés au moyen de transport du lieu | Place inaccessible, flux incompatible ou débarquement dans le décor |

Le terrain passe avant le thème. Imposer un plan avec `parking.modele` quand le lieu l’exige. Si la bibliothèque ne propose aucun module adapté, transmettre l’emprise, les raccords et le besoin au modeleur. Ne pas annoncer une variante disponible avant inspection. Ne substituer ni maquette fictive ni parking standard inadapté. Modifier réellement la géométrie, les matériaux et les accessoires selon le lieu, par exemple une coursive pressurisée dans une base spatiale.

## Vérifier le trajet complet

**Circulation routière à droite.** Dans un parc terrestre à circulation à droite, positionner chaque voiture sur la voie droite de son propre sens de marche (non celui de la caméra), y compris à la sortie et après une extension. Calculer le déport selon la normale locale du trajet et la largeur réelle de la chaussée; conserver les raccords de manœuvres et la signalisation des voies spécialisées. Tester les deux sens, les passages piétons avec l’enveloppe réelle du véhicule, les niveaux voisins et un départ déjà en cours dans une sauvegarde. Aucun recentrage visuel ni téléportation à la reprise. Vérifier une capture au tracé réel, en complément des mesures.

Concevoir la route avec le parking et le paysage. Réserver son extension, faire arriver la voie depuis une limite crédible, raccorder les entrées, sorties et arrêts. Éviter la bande droite qui coupe toute la scène. Suivre la périphérie ou le relief quand c’est praticable. Aucun bout de route ni apparition de véhicule au dézoom. Garder le passage piéton court, visible et protégé. Aligner le tracé, les trajectoires et les réservations. Vérifier la descente, l’encaissement, le retour au véhicule et la sortie.

Si le travail est réparti, le pilote lance la mission `accueil` du [plan d’équipe](../idle-game-factory/references/equipe.md). Remettre le choix motivé du module, les emprises initiale et maximale, une vue de l’entrée dès le niveau 1 et une trace du changement de niveau le plus risqué avec une voiture déjà garée. Lors d’une extension souterraine, vérifier le passage des rampes et la continuité de la place réservée. Suivre les [contrôles de circulation](../idle-game-factory/references/parking.md) et la [revue 3D](../../../validation/qa3d/README.md).

## Première carte sur un profil neuf

Appliquer aussi aux entraînements et aux mini-tests. Utiliser la densité de Snowlift comme repère et adapter le relief, les couleurs et les métiers au lieu. Sans geste, montrer une attraction identifiable en volume, un service complémentaire ouvert, le guichet, son entrée, le parking et un office physique gratuit. Le guichet ne compte pas comme second revenu. Vérifier la clientèle et les recettes des deux métiers dès le niveau 1. Un vestiaire sans activité qui l’utilise ne convient pas.

Réserver le passage avant de semer le décor. Aligner chemin piéton, traversée, bordures et stationnement. Installer des bancs, des plantations ou fleurs adaptées et des repères de circulation. Ne pas ajouter de fausses places exploitables. Garder libres l’agrandissement et les sorties. Vérifier les ombres, les objets flottants et les masquages par les commandes.

Toucher l’office sur la carte, retrouver chacune des installations une fois, les ouvertes avant les projets, et vérifier les conditions des futures zones. Revenir d’une fiche sans frais. L’office ne s’améliore pas. Dans un mini-test, montrer les capacités et achats disponibles du scénario. Comparer les captures du lecteur et rejouer le [contrôle de départ](../../../validation/premiere-partie/README.md).

## Ouverture d’une partie neuve

Lire dans l’ordre `1-ouverture`, `1-premiere-voiture`, `1-premiers-visiteurs`. Distinguer la création, la première carrosserie entièrement à l’écran (au plus 5 s) et la prise de vue. La revue exige une voiture sur la chaussée avant la descente, avec une marge de 10 % du cadre et un petit côté projeté d’au moins 8 px. Vérifier le sens des flèches et l’accès à l’office. Sur un parking dont le modèle fournit le parvis, le P doit rester visible en face du portail à tous les niveaux sans ajouter un îlot provisoire dans l’herbe.

Sur les dix niveaux, contrôler les 1 800 pas avant la prise de vue. Compter les pas avec au moins une paire à moins de 9 m. Conserver le minimum et la distance à l’instant de la capture. Une photo à 9 000 mm indique le plafond du calcul, y compris sans paire proche. Un niveau entier sans rapprochement ne démontre aucun croisement. Ces distances en simulation complètent la relecture des vues du passage piéton.

Le parc est prêt et vide : bâtiments ouverts, aucun visiteur, aucune voiture garée, aucune recette. La première voiture entre par la route en moins de cinq secondes, se gare, puis dépose ses passagers. Les suivantes arrivent à intervalles irréguliers, plus longs quand le parking se remplit, réglables par `arrivees.intervalle` du concept. Une sauvegarde reprend exactement où elle s’est arrêtée.

Ne jamais simuler une activité avant la première image pour la rendre vivante : ni préparation cachée, ni visiteur posé d’avance, ni voiture déjà garée. L’envie d’entrer vient des bâtiments, du paysage et de l’arrivée elle-même.

### Cycle complet des visiteurs et véhicules

Le moteur commun `ParkSession` est la seule source du cycle, jamais un préchauffage, un script de décor ou un compteur indépendant. Le tick zéro doit être réellement dessiné vide, capital de 100 unités (100 € pour l’euro), aucune recette ; la voiture arrive ensuite. Le mode explicite « tout au maximum » et la reprise d’une sauvegarde sont distincts et ne changent pas la première partie.

Chaque voiture réserve sa place, rejoint la place, s'immobilise, ouvre sa portière puis dépose un groupe identifié un passager après l'autre. Le groupe conserve le même identifiant de voiture jusqu'au retour. La durée de visite dépend du parking et varie de façon déterministe entre les familles ; elle est fixée au stationnement et conservée après sauvegarde. Lorsque l'échéance ou la saturation invite au départ, on termine l'activité en cours mais n'en réserve pas de nouvelle. Le visiteur à pied termine son segment, celui en file remonte jusqu'au chemin en libérant une seule réservation. Les promesses de place inutilisées sont libérées. Le retour passe par le vrai trottoir, traverse selon les créneaux libres, rejoint sa propre portière, et la voiture ne part qu'après le dernier passager. Pas de disparition dans le parc, de changement de véhicule ni de rotation artificielle des voitures. Les tribunes ne créent pas un public indépendant lorsque personne n'a payé son entrée.

**Navette régulière rare :** aucune admission avant 180 secondes de partie, puis au moins 180 à 205 secondes entre les décisions d'admission, soit environ un nouveau groupe toutes les trois à quatre minutes aux horaires existants. Un véhicule de retour passe plus tôt si des visiteurs attendent ; ne jamais retarder ces retours pour respecter le délai d'admission. La capacité et les créneaux de circulation restent ceux du parking. Le car spécial volontaire de 30 visiteurs, disponible uniquement après achat et ouverture de l’arrêt, est un autre mécanisme : ne pas le rendre automatique, ni le confondre avec la navette.

Un car ne s’arrête que s’il dépose ou reprend quelqu’un. Chaque visiteur a une visite bornée, rentre et libère sa place de parking. La simulation accélérée de trente minutes aux niveaux 1, 2, 3, 5, 10 et parc complet, avec une graine fixe et une seconde au parc complet (7 cas), bloque la livraison : 45 secondes au plus sans arrivée, aucun arrêt vide, aucun visiteur sans fin, un parking qui se libère. Résultats dans `Fabrique/circulation.json`. Pour un changement du moteur de circulation ou un défaut dépendant des graines, appliquer le contrôle approfondi (`usine circulation-complete <jeu>`, 30 cas). Le contrôle court `cycle-visiteurs` suit précisément la première voiture (arrivée, stationnement, chaque passager, retour, départ, réutilisation de la place), la sortie de file et sa reprise, et la navette aux niveaux 2 et maximal. Ce témoin court est également inclus dans le contrôle `circuler` obligatoire ; ne pas relancer toute la matrice pour un détail cosmétique. Inspecter ensuite l’ouverture, une portière, la file qui se vide et un départ sur la vraie caméra Unity ; les mesures du moteur ne constituent pas une preuve visuelle.

Au terme de chaque scénario, vérifier aussi les promeneurs, la dernière navette et les déposes en cours. La portée choisie, les sept ou trente relevés, les capacités et les seuils sont recoupés à la [relecture](../idle-game-factory/references/essais.md). Garder les dixièmes de seconde quand un dépassement est proche du seuil.

## Office

L’office est un vrai bâtiment dès le départ : murs, porte, fenêtres, toit en volume, enseigne et accessoires accordés au lieu. Jamais une dalle sous une toile. Il se voit sur le premier écran, se touche, ne coûte rien et ne s’améliore pas. Le style vient de la palette, ou de `ambiance.office` dans le [concept](../idle-game-factory/references/concept.md). La capture `1-office.png` se compare au niveau attendu.

## Composer la première image

Avant de réserver les volumes, dessiner la scène de départ en portrait. Donner au paysage un motif qui identifie le thème sans texte. Lier cette silhouette à la première activité et au parcours. Distinguer par la toiture, les matériaux et la fonction le guichet, le second commerce et le point d’information. Préserver leurs accès sous les compteurs. Une grande surface uniforme demande une justification visible, par exemple un bassin navigable.

Aménager les emprises libres avec des jardins ou des infrastructures réversibles. Libérer chaque parcelle au début des travaux et vérifier l’emprise maximale, les chemins et le niveau suivant. Adapter bordures, îlots, éclairage, bancs, panneaux et marquages aux places et au thème. Garder les rampes et l’eau visibles. Ne jamais présenter des places de décor comme une capacité disponible.

Le paquet Park compose ces éléments dans `ParkPanorama` et `ParkArrival`. Pour une nouvelle famille, concevoir un relief, un geste animé et des accessoires propres au site. Relire le décor de repli avant de l’accepter. Appliquer l’[ouverture d’une partie neuve](#ouverture-dune-partie-neuve). Reprendre directement une sauvegarde existante, sans rien rejouer. Contrôler à l’écran la première voiture, ses passagers, puis les encaissements séparés. Distinguer toute animation de décor de la simulation.

Comparer la capture initiale au jeu de ski et à la version précédente, avec les commandes visibles. Examiner aussi un écran étroit. La grille de contraste aide à repérer les zones à revoir. La densité seule ne valide ni la composition, ni les occultations, ni la qualité des modèles. Appliquer la [recette visuelle](../../../validation/premiere-partie/README.md) aux jeux, copies, entraînements et scénarios courts.

Dans la prévisualisation, contrôler aussi l’échelle des visiteurs. Un pavillon éloigné ou un volume trop haut peut faire reculer la caméra alors que tous les bâtiments entrent dans le cadre. Si l’échelle passe sous 9 pixels par mètre à 486 × 864 ou si l’office impose un recul excessif, comparer la silhouette à un visiteur sur la vraie capture avant de modifier le plan. Conserver un diagnostic distinct du contrôle de débordement.

## Sens de la carte

Du bas de l’écran vers le fond du parc, la carte monte vers le haut à droite comme dans Snowlift. Rejeter une montée verticale ou vers la gauche, y compris dans les entraînements, les mini-tests et les vues de reprise. Sur le paquet Park, utiliser `OpeningView` en projection orthographique à 46° et −11,5°. Mesurer à l’écran le sens de l’axe de profondeur au sol après ouverture, recentrage et dézoom. La cible est de 28 pixels à droite pour 100 de montée. Dans une capture PNG, cela signifie que x augmente et que y diminue. Le sens de circulation d’un véhicule ne définit pas la perspective.

## Donner envie de poursuivre la visite

Suivre les quatre points de [la première minute](../tycoon-premiere-minute/SKILL.md#donner-envie-de-poursuivre-la-visite).

## Rapprocher la maquette de la capture

Avant Blender, examiner les trois projections portrait de l’enveloppe prévue. Après le passage dans Unity, ouvrir `Fabrique/revue/projection.json` et les deux images `maquette-accueil.png` et `maquette-parc.png` à côté des captures correspondantes. Les maquettes initiales restent intactes.

Contrôler la marge au-dessus des pièces mobiles avec les dimensions des fiches exportées. Sur l’accueil, le lecteur indique une hauteur relative depuis le bas et la maquette une distance depuis le haut. Après conversion, un écart de plus d’un demi-pixel déclenche un refus. Le point culminant à l’écran dépend aussi de la profondeur. Pour une ancienne copie figée sans relevé, signaler que la concordance reste à examiner.

Faire correspondre la vue d’accueil à `1-accueil.png` et le plan dézoomé à `4-panorama.png`. Dans le relevé, comparer les modèles, les densités par quartier et les arbres susceptibles de cacher le point d’information. La [procédure du terrain](../../../../.claude/skills/tycoon-terrain/SKILL.md) distingue les pieds dans le cadre du feuillage réellement visible. Le contrôleur d’archive relit les deux maquettes, les relevés et les empreintes des captures sans les recréer.

## Comparer l’intention et la scène jouée

Au terme de `usine produire <jeu> --jusque revue`, ouvrir `Fabrique/revue/direction.html`. La comparaison conserve d’abord l’illustration associée à chaque vue dans `previsualisation/vues.json`, sinon la maquette de départ. Le rapport signale une référence antérieure lorsque le plan, son décor ou les outils ont changé. Sans intention enregistrée, il présente uniquement la maquette recalée et le lecteur. Toute retouche d’une référence retenue invalide la revue.

1. Lire ensemble l’image prévue, la projection des positions relevées et la capture. Activer le quadrillage pour retrouver les écarts de clarté. Une différence de palette, de cadrage ou de textures mérite une explication, sans imposer aux nouveaux thèmes les couleurs de la référence.
2. Examiner les trois intensités sur le même accueil. Comparer les ombres, les toits, les lisières et le premier visuel d’attraction. La part de tons extrêmes et les arbres par quartier aident à choisir une variante. L’essai restaure l’éclairage du jeu.
3. Vérifier `projection.json` pour le départ en 486 × 864 et les mesures `portraits_lecteur` en 390 × 844 et 360 × 640. Le lecteur recalcule la caméra de départ sur chaque format. Tout sommet au-delà de la bande réservée aux compteurs ou à plus d’un demi-pixel des volumes exportés bloque la revue.

Les deux rapports sont relus à partir des chiffres bruts et des pixels des images. Ne pas modifier une maquette pour qu’elle concorde avec le lecteur après coup.

Les deux vues d’ouverture complémentaires sont `1-accueil-390x844.png` et `1-accueil-360x640.png`. Le rapport vérifie leurs dimensions et les associe aux mesures de caméra. Sur un paquet figé antérieur à ces deux essais, conserver le relevé disponible. Le CSV du parc accompagne `4-panorama.png` et non la vue du parking `4-parc-complet.png`.

### Remplissage progressif en début de carrière

Préserver la première arrivée (moins de cinq secondes) et le trajet d'origine. Les deuxième à huitième véhicules ne doivent pas arriver en rafale : conserver la deuxième proche de l’ouverture, puis espacer les troisième à cinquième d’environ 27 à 31 secondes de jeu après le stationnement précédent dans les jeux à circulation séquentielle, ou 27 à 34 secondes entre admissions dans le socle Park. Laisser la demande retrouver progressivement sa cadence normale dès la sortie du démarrage ; les extensions et améliorations doivent accélérer le flux. Ne jamais ralentir la vitesse physique pour simuler un délai économique. Enregistrer compteur d’arrivées et prochaine échéance avec la partie. Mesurer les huit premières admissions et stations, avec parking vide et argent de départ, et rejouer une reprise entre deuxième et troisième. Cible par défaut pour tout parking initial de huit places comparable : environ 4 min sans départ ni achat (Snowlift validé à 3 min 59,6 s). Adapter la cadence au nombre de places et aux contraintes physiques pour un autre plan ; justifier et mesurer toute exception. Un parc sans circulation automobile adapte le principe au premier cycle de visiteurs.
