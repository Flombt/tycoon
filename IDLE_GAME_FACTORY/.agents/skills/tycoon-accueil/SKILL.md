---
name: tycoon-accueil
description: Concevoir une entrée identifiable au niveau 1, choisir des modules de parking extensibles selon le lieu et intégrer leur route dans un jeu tycoon. À appliquer dès la conception et lors des modifications des accès.
---

# Organiser l’arrivée

Consulter la [bible visuelle](../../../../BIBLE_VISUELLE/README.md) par thème et étape avant de concevoir ou de retoucher une vue. Ouvrir les images, retenir un principe adapté au lieu et citer le contrôle sur la capture du jeu. Après chaque livraison, examiner les nouveaux candidats avec le guide de maintenance. Comparer les fiches canopee, lacets et bras selon le relief et la place disponible avant de choisir le plan.

## Construire une entrée qui annonce le lieu

Dès le premier niveau, dessiner une silhouette ample et reconnaissable à la caméra du jeu. Encadrer la traversée par un portique, un pavillon ou une structure propre à l’univers. Intégrer le guichet au bâtiment et garder la caisse, le visiteur servi et son indicateur visibles. Tester le chemin du trottoir à la première activité et le retour. Le modèle garde le passage libre aux épaules, y compris au virage. Un changement de couleur, un nom au-dessus d’une caisse isolée ou un grand panneau ne suffisent pas.

## Choisir une implantation réalisable

La [bibliothèque de parkings](../tycoon-parking/SKILL.md) choisit le plan pendant l’étape `concept`. Lui décrire le terrain réel dans `parking.terrain` : relief, largeur, profondeur, visiteurs attendus. Lire ensuite la raison du choix et les trois plans suivants avec `python -m usine parkings choisir JEU`.

Comparer les modules réellement disponibles avec le site. Pour chaque famille candidate, relever les dimensions des dix niveaux, la capacité, les raccords de voirie, la place pour manœuvrer, la hauteur, le relief, les obstacles et l’espace restant pour la dernière extension. Éliminer les candidats incompatibles avant de choisir la silhouette la plus juste.

| Terrain | Solution à examiner | Motif de refus |
| --- | --- | --- |
| Plaine ou large clairière | Îlots de surface qui s’étendent latéralement, auvents adaptés au climat | Extension sur une future attraction ou une voie piétonne |
| Centre dense ou emprise étroite | Étages, ou passage progressif au souterrain avec rampe et accès piéton indépendant | Hauteur insuffisante, rampe infaisable, sous-sol inondable ou sortie cachée |
| Relief | Terrasses étagées ou galerie dans le relief | Pente excessive, trajet coupé, terrasse flottante |
| Quai, station ou autre site contraint | Modules compacts et extensibles, accès raccordés au moyen de transport du lieu | Place inaccessible, flux incompatible ou débarquement dans le décor |

Le terrain passe avant le thème. Imposer un plan avec `parking.modele` quand le lieu l’exige. Si la bibliothèque ne propose aucun module adapté, transmettre l’emprise, les raccords et le besoin au modeleur. Ne pas annoncer une variante disponible avant inspection. Ne substituer ni maquette fictive ni parking standard inadapté. Modifier réellement la géométrie, les matériaux et les accessoires selon le lieu, par exemple une coursive pressurisée dans une base spatiale.

## Vérifier le trajet complet

Concevoir la route avec le parking et le paysage. Réserver son extension, faire arriver la voie depuis une limite crédible, raccorder les entrées, sorties et arrêts. Éviter la bande droite qui coupe toute la scène. Suivre la périphérie ou le relief quand c’est praticable. Aucun bout de route ni apparition de véhicule au dézoom. Garder le passage piéton court, visible et protégé. Aligner le tracé, les trajectoires et les réservations. Vérifier la descente, l’encaissement, le retour au véhicule et la sortie.

Le pilote lance la mission `accueil` du [plan d’équipe](../idle-game-factory/references/equipe.md). Remettre le choix motivé du module, les emprises initiale et maximale, une vue de l’entrée dès le niveau 1 et une trace du changement de niveau le plus risqué avec une voiture déjà garée. Lors d’une extension souterraine, vérifier le passage des rampes et la continuité de la place réservée. Suivre les [contrôles de circulation](../idle-game-factory/references/parking.md) et la [revue 3D](../../../validation/qa3d/README.md).
