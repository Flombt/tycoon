---
name: tycoon-premiere-minute
description: Construire et vérifier la première minute d’un tycoon avant les modèles définitifs. Choisir une mécanique jouable de la bibliothèque, adapter ses passages et rejouer le premier achat.
---

# Première minute jouable

1. Reprendre la demande originale et identifier le cycle propre au lieu. Écrire ce qui arrive à l’entrée, ce qui doit être réservé, à quel moment le service est payé et ce qui termine le cycle. Quand une prestation est gratuite, vérifier que les ventes restent à zéro pièce et qu’aucune hausse tarifaire n’est proposée. Fixer un premier choix entre capacité et cadence quand ces deux paramètres ont un effet observable.
2. Consulter le [catalogue](../../../mecaniques/README.md). Pour une marina, un réseau ferroviaire ou un aéroport, lancer `python -B -m usine premiere-minute "<jeu>"` avec la mécanique adaptée. Pour un parc à entrée payante, ce témoin est facultatif : préparer son plan avec `python -B -m usine produire "<jeu>" --jusque carte` puis lancer `python -B -m usine premiere-minute "<jeu>" --mecanique parc`. Ce témoin reprend ses arrivées, ses files, son premier choix et sa carte avant Blender. Une mécanique incompatible demande un scénario court autour de l’activité propre au lieu.
3. Observer en portrait l’arrivée, le service, un premier encaissement et la conséquence d’un achat dans les soixante premières secondes. Comparer les états avant et après. Corriger la cause d’un trajet, d’un premier écran ou d’une décision sans effet avant de lancer tous les modèles. Réutiliser les preuves tant que les sources et les conditions sont identiques.
4. Adapter le territoire, la progression, les modèles et les écrans. Rejouer le même parcours sur le jeu livré et conserver les résultats séparés du témoin. Faire examiner l’accueil et une vue de progression selon les [références de finition](../idle-game-factory/references/niveau-attendu.md#références-de-finition-pour-une-première-livraison). Repérer les volumes provisoires, les coupures de décor, les trajectoires visibles et les textes superflus. Mobiliser le plan `premiere-minute` pour séparer réalisation et relecture. Comparer les trois trajectoires à 60 et 180 secondes dans `Fabrique/equilibre.json` après l’export réel. Noter les écarts de débit liés aux temps d’accès des modèles. La maquette du parc ouvre vide, comme le jeu. Pour une partie neuve, confronter la première voiture et les premières ventes de la simulation tarifée aux valeurs relevées dans le lecteur. Vérifier la lisibilité des deux prix avant d’avoir assez de pièces et ouvrir l’office sans achat. Sur les transports, examiner aussi la file et le solde de la branche café.

Pour une évolution de l’usine, mesurer la part de jeux exploitables dès le premier prompt avec [le comparatif](../../../validation/premier-prompt/README.md). Définir les conditions et les contrôles avant de produire les deux versions.

## Comprendre le tarif retenu

Lire dans `Fabrique/equilibre.json` l’issue et l’explication de `calibration`. Le premier essai ayant le moins de défauts peut rester refusé. Même après la réussite des sept profils, une option de départ indisponible bloque la validation. Le banc refuse les mesures numériques non finies.

- Vérifier dans `calibration.occupation` les passages préparatoires, dont la marge diffère du jugement final.
- Relier la `decision` de chaque entrée de `tentatives` aux `diagnostics` et aux `changements` réellement simulés. Le champ `suivant`, lorsqu’il existe, reprend la même règle, le même profil et la même installation. Pour les pourcentages, lire les écarts en points. Une piste restant à vérifier accompagne les échecs sans résolution observée.
- Lire `calibration.effets_choix` à 60 et 180 secondes face au témoin sans achat. Le solde tient déjà compte du prix payé. Comparer les secondes-personnes en file avec le débit avant de décider si l’alternative est intéressante. Si plusieurs paramètres ont changé ensemble, rejouer une variante isolée pour attribuer un effet à un seul réglage.

## Donner envie de poursuivre la visite

1. Montrer dès la première seconde un lieu reconnaissable, prêt et encore vide, puis sa [première arrivée](../tycoon-accueil/SKILL.md#ouverture-dune-partie-neuve) en moins de cinq secondes. Ne simuler aucune activité avant la première image. Choisir un relief, un bâtiment ou un ouvrage qui fait comprendre le thème même en masquant le titre. Laisser au joueur le temps de regarder et la liberté de toucher la carte.
2. Exposer une décision qu’il peut prendre dans la première minute, avec l’argent de ses premiers visiteurs. Montrer le bénéfice réel, par exemple une place supplémentaire. Le repère ouvre la fiche sans débit, le bouton d’achat y indique le prix. Après l’achat, laisser finir le cycle en cours, vérifier le changement visible et le nouveau débit de visiteurs.
3. Donner une raison de continuer. Dans l’office, afficher après les équipements ouverts la prochaine attraction, avec son prix ou le quartier requis. Pour un réseau, montrer ce que le prochain trajet ou le prochain équipement permettra. Rattacher la promesse au contenu jouable du lieu, sans fenêtre imposée ni récompense fictive.
4. Faire essayer une partie neuve sans donner la solution. Noter ce que la personne a compris, la première action qu’elle a choisie et ce qu’elle aimerait débloquer ensuite. Si l’un des trois manque, revoir le plan ou le retour visuel et refaire l’essai. Distinguer cette observation des contrôles automatiques et d’une mesure de rétention.
