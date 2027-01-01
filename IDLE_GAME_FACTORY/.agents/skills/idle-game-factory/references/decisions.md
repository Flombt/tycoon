# Décisions déjà prises

Elles viennent des retours reçus sur la station de ski et Via Ferrata. Les appliquer d'emblée : ce sont les corrections que la personne n'aura pas à redemander. Une demande contraire de sa part l'emporte toujours.

## Écran

Partir du [guide des captures actuelles](snowlift.md). Les exemples de textes supprimés restent dans la documentation, jamais dans l’écran de jeu.

- Garder l'interface existante, sa disposition, ses couleurs et ses portraits. Une refonte des fiches et de nouvelles couleurs ont été refusées.
- Écrire le moins possible : un nom, une valeur, un verbe. Pas de mission permanente, pas de message à chaque vente, pas d'explication de ce qui se voit.
- **Ne jamais afficher la différence entre un prix et le solde**, ni « −123 », ni « Il manque… ». Bouton gris, verbe et prix.
- Toujours « Tout au maximum » dans les réglages : il ouvre le jeu terminé, sans toucher à la partie.
- Supprimer toute commande visible du bus de 200 visiteurs, même dans Snowlift. Le car facultatif de 30 visiteurs est distinct de la navette et n’est disponible qu’après achat et ouverture de l’arrêt. Bloquer les rappels vidéo inéligibles.
- Un glissement, un pincement ou la molette n'achètent jamais.
- Retirer les phrases qui répètent la ligne du dessous. Treize menus du ski ont été validés ainsi, voir la planche du skill `tycoon-interface`.
- Vitesse ×1. Portrait 486 × 864 sur Windows. Caméra orthographique, inclinaison 46°, rotation −11,5°, le domaine monte vers le haut à droite.

## Carte

- **Le terrain s'agrandit en même temps que les bâtiments.** Pas d'emplacement prédéfini, pas de petite pancarte « + », pas de parcelle : la forêt couvre tout jusqu'à l'achat. Détail dans [terrain](terrain.md).
- **Sol d'un seul tenant, fluide à l'œil.** Jamais des morceaux de chemin superposés.
- **Explorer la largeur et la profondeur.** Relier des quartiers latéraux par des segments francs, ouvrir progressivement les lointains et vérifier la molette. Voir [exploration](../../tycoon-exploration/SKILL.md).
- **Accès adaptés au lieu.** Concevoir une entrée forte dès le premier niveau, dix évolutions du parking et une route intégrée au décor. Voir [accueil](../../tycoon-accueil/SKILL.md).

## Progression

- Un achat coûte nettement plus que ce que rapporte un seul visiteur. Seule exception : le tout premier, payé par les deux ou trois premiers. Un premier barème où un skieur payait l'amélioration a été jugé trop facile. Le prix se compte en nombre de passages : quelques-uns au début, plusieurs dizaines à la fin.
- Le tout début est généreux et peu chargé : deux ou trois bâtiments, un premier achat dans la première minute, avec l'argent des premiers visiteurs.
- Chaque amélioration change quelque chose qu'on voit et quelque chose qu'on mesure.
- Peu d'idées, bien finies. Une liste de seize nouveautés a été refusée. L'inspiration est Theme Park Tycoon, puis Supermarket Tycoon.
- La durée d'un séjour doit remplir les bâtiments : si quatre visiteurs arrivent par minute, un bain de dix secondes reste vide.

## Visiteurs

- Chaque groupe embarqué part à pleine capacité ou deux secondes après la dernière montée. Afficher les jauges du client servi et du manège selon le [contrat des cycles](../../tycoon-cycles/SKILL.md).

- Les personnages articulés du jeu, jamais des pions.
- On arrive en voiture ou en navette, on descend, on passe au guichet, on va à l'activité, on repart.
- Au guichet, chacun reçoit l'activité ouverte où il y a le moins de monde, en comptant ceux qui sont en route. La place est réservée avant le billet.
- Tout est complet ? La personne vient jusqu'à l'accueil, ne paie pas, et repart avec un visage mécontent au-dessus de la tête.
- Personne ne se fige, ne saute, ne traverse un mur ou le décor, ne disparaît quand un bâtiment change de niveau. Les trajets sont calculés et testés avant la livraison : [déplacements](deplacements.md).

## Modèles

- Aucun modèle ne rentre dans un autre : bâtiments, arbres, mobilier, voitures, personnages.
- De vrais modèles 3D cohérents entre eux, pas des images ni des formes provisoires. Les défauts remarqués en premier : escaliers, eau, collisions, pieds qui flottent.
- L'objet attendu, pas un à-peu-près : pour la luge, la demande était un bac en plastique moulé, une bouée a été refusée.
- Grandes attractions à leur vraie taille. Une réduction pour tenir dans une case les rend tristes.

## Essais

Le [mode Qualité](production-rapide.md) dirige la production par défaut : estimation de 120 à 150 minutes (2 h à 2 h 30), dont 69 à 90 pour les modèles et le paysage. Rapide (90 min) et Premium (180 min ou plus) nécessitent une demande explicite. Les trois modes gardent 12 minutes indicatives pour les contrôles ciblés et l'objectif de réduction de 75 % du temps de contrôles répétitifs à mesurer. La validation critique et le regard visuel indépendant demeurent.

- [Commencer par un ou deux tests critiques](essais.md) et éviter les répétitions longues. Son faible par défaut, silence si demandé. Préserver le volume du système et des autres applications.
- Pas de mini-jeu fabriqué juste pour vérifier une correction : un jeu existant suffit.

## Livraison

- Livrer Windows par défaut. Ne compiler ni tester d’APK sans demande explicite pour la tâche en cours. Une ancienne autorisation ne vaut pas pour une nouvelle tâche.
- Pas de vidéo, d’image promotionnelle ni de long rapport. La beauté du jeu lui-même est exigée. Dire en quelques phrases ce qui a été vérifié et ce qui ne l'a pas été.
- Ne pas demander de valider des étapes intermédiaires.
- Aucune marque, aucun nom ni modèle copié d'un jeu existant.

## Revenus et propositions de visite

Le jeu fabriqué contient déjà boutique, retours et publicités. Adapter l’événement au décor réel du jeu, conserver un parcours gratuit complet et une seule offre latérale discrète. Retirer des écrans les sous-titres explicatifs, les conversions en euros approximatives et les soldes répétés. Respecter les choix explicites de la personne et vérifier visuellement les écrans avant livraison. Les services marchands restent inactifs sans configuration dédiée. Lire [le barème](commerce.md).

## Première vue des parcs et entraînements

Appliquer [tycoon-accueil](../../tycoon-accueil/SKILL.md) avant la carte et les prix. Prévoir un office cliquable, le guichet, une activité et un service rémunérés dès l’ouverture, une route et un parking aménagé, vide à l’ouverture d’une partie neuve. Contrôler les gestes sur une partie neuve et examiner les captures au cadrage réel. Les mini-tests gardent leur économie courte et signalent les éléments décoratifs dans la revue.

## Relief dès la première image

Flo souhaite retrouver la présence visuelle de Snowlift dans chaque thème, y compris les entraînements et les mini-tests. Le [skill d’accueil](../../tycoon-accueil/SKILL.md) et la [recette de départ](../../../../validation/premiere-partie/README.md) s’appliquent à chaque reprise. Vérifier le relief, les bâtiments reconnaissables, l’aménagement du parking et l’[arrivée de la première voiture](../../tycoon-accueil/SKILL.md#ouverture-dune-partie-neuve) en moins de cinq secondes. Montrer les captures et séparer les résultats de simulation du jugement visuel.

## Orientation et prochaine attraction

Du bas de l’écran vers le fond du parc, la carte monte vers le haut à droite comme dans Snowlift. Rejeter une montée verticale ou vers la gauche, y compris dans les entraînements, les mini-tests et les vues de reprise. Sur le paquet Park, utiliser `OpeningView` en projection orthographique à 46° et −11,5°. Mesurer à l’écran le sens de l’axe de profondeur au sol après ouverture, recentrage et dézoom. La cible est mesurée par la revue. Le sens de circulation d’un véhicule ne définit pas la perspective.

Le premier repère indique le gain accessible. Le premier projet visible dans l’office est une attraction réelle. Vérifier [la première minute](../../tycoon-premiere-minute/SKILL.md) sur un profil vierge.
