# Mémoire des jeux idle et tycoon

**Repository Engine V3 obligatoire.** Pour chaque nouveau jeu, le plan de ressources est créé par `usine nouveau`. Consulter `Fabrique/REPOSITORY.md`, traiter les ressources par phase avec `usine ressources <jeu>` et suivre le [skill commun](IDLE_GAME_FACTORY/.agents/skills/tycoon-repository-engine/SKILL.md). La chaîne sélectionne les ressources selon le thème, exige le traitement de chaque unité des catalogues et refuse les omissions, preuves périmées et exclusions non justifiées, y compris lors d'une reprise. Le bilan distingue applications, héritages et exclusions. Chaque nouveau jeu capitalise ses difficultés et ses améliorations vérifiées, avant de transmettre un retour anonyme pour les prochains jeux.

Au premier message d’une nouvelle conversation, lire cette page une fois. Elle regroupe les décisions réutilisables du projet. Les [décisions détaillées](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/decisions.md) et les fiches liées précisent chaque règle. Une instruction explicite plus récente de la personne prévaut dans son périmètre.

## Partir de la demande du jour

- **Question, idée ou mise à jour des règles.** Répondre à la demande. La consultation du dépôt ne déclenche ni création de jeu, ni ouverture de fenêtre, ni compilation, ni envoi.
- **Outils de production.** Appliquer [tycoon-outils-externes](IDLE_GAME_FACTORY/.agents/skills/tycoon-outils-externes/SKILL.md) dès qu’un personnage articulé, une pièce rigide, une texture ou un cycle d’attraction justifie un outil intégré.
- **Montage vidéo.** Pour une bande-annonce ou un assemblage de rushes, appliquer [tycoon-montage](IDLE_GAME_FACTORY/.agents/skills/tycoon-montage/SKILL.md) dès la demande. Préparer le plan de coupe, lancer l’export MoviePy et livrer le MP4 avec son plan rééditable.
- **Mode Qualité par défaut (2 h à 2 h 30).** Viser 120 à 150 minutes à complexité comparable au Karting, dont 69 à 90 minutes réservées aux modèles 3D et au paysage. Prévoir un lieu original, un plan hiérarchisé, des bâtiments finis à cinq niveaux et des quartiers riches, vivants et lisibles à la caméra réelle. Réinvestir le temps économisé dans la création et non dans de nouvelles simulations : 12 minutes indicatives pour les contrôles ciblés, réduction de 75 % du temps de contrôles répétitifs à mesurer. Le mode Rapide (90 min) et le mode Premium (180 min ou plus) restent des choix explicites. Suivre [le parcours de production et ses budgets](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/production-rapide.md). Préparer la carte et la recette de paysage avant les modèles, réutiliser les preuves intactes et traiter tout défaut bloquant.
- **Nouveau jeu.** Suivre les onze étapes obligatoires en tête du [skill de l’usine](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md). La chaîne refuse d’avancer ou de livrer sans la preuve de chaque étape.
- **Visite interactive par défaut.** Un personnage 3D marche dans le parc et guide les cinq premières minutes ; suivi volontaire, toucher direct, étapes liées aux faits réels, achat uniquement explicite. Bouton compact centré ; fiches libres de toute aide injectée, premier achat au choix. Adapter chaque trajet au thème et vérifier le lecteur avec la [recette obligatoire](IDLE_GAME_FACTORY/validation/premiere-partie/GUIDE-INTERACTIF.md).
- **Premier écran.** Ski Tycoon est le nom employé par Flo pour Snowlift Valley. Comparer la première partie du nouveau jeu à la station et vérifier le trajet du point d’information vers la fiche d’une installation. [Recette de la première partie](IDLE_GAME_FACTORY/validation/premiere-partie/README.md)
- **Sens de la vue.** Le parc monte vers le haut à droite comme dans Snowlift, dans chaque jeu, entraînement et mini-test. Mesurer la projection au sol à l’ouverture, après recentrage et au dézoom. Viser 28 pixels vers la droite pour 100 de montée.
- **Envie de continuer.** Ouvrir au tick zéro sur un lieu prêt et vide, avec 100 unités de monnaie (100 € si euro), puis faire entrer la première voiture en moins de cinq secondes ([ouverture](IDLE_GAME_FACTORY/.agents/skills/tycoon-accueil/SKILL.md#ouverture-dune-partie-neuve)). Aucune activité simulée avant la première image. Rendre visible un premier gain accessible et son effet, puis la prochaine attraction avec son coût ou le quartier à débloquer. Tester ce que comprend une personne qui découvre la carte sans consigne. [Première minute](IDLE_GAME_FACTORY/.agents/skills/tycoon-premiere-minute/SKILL.md)
- **Reprise.** Identifier le jeu visé et vérifier son état local. Pour un jeu de la fabrique, lancer `python -m usine etat` depuis `IDLE_GAME_FACTORY` et consulter le journal du jeu. Repartir du dernier résultat vérifié. Préserver les modifications locales et les sauvegardes. Une partie, un dossier de travail ou une conversation privée ne se reconstitue pas depuis ce dépôt.

## Cycle de vie des visiteurs et des voitures

- Les voitures roulent sur la voie droite de leur propre sens sur les routes terrestres à circulation à droite, avec raccords de manœuvre et priorités piétonnes cohérentes. Tester la géométrie, la reprise et la caméra réelle. [Témoin Snowlift](Integrations/Snowlift/Circulation/README.md).

- Le premier écran d'une partie neuve est dessiné au tick zéro, sans visiteur, voiture ni public ajouté d'avance. La première voiture apparaît en cinq secondes au plus. Une sauvegarde reprend ses visiteurs sans préchauffage.
- Chaque famille a son propre véhicule et une durée de visite finie, variable et persistée. À l'échéance elle termine seulement ce qu'elle fait ; les files et promesses abandonnées sont libérées en marchant. Retour à la portière, départ après le dernier passager, puis réutilisation de la place. La vue ne crée pas de population indépendante.
- Navette : nouveaux groupes au plus une fois toutes les trois minutes, retours maintenus sur l'horaire normal, aucun arrêt inutile. Le car spécial volontaire de 30 visiteurs reste distinct, disponible uniquement après achat et ouverture de l’arrêt de bus. [Contrat et contrôle](IDLE_GAME_FACTORY/.agents/skills/tycoon-accueil/SKILL.md#cycle-complet-des-visiteurs-et-véhicules). Le banc obligatoire `circuler` vérifie également `cycle-visiteurs` et ses reprises ; regarder les animations dans le lecteur avant de valider un nouveau jeu.

## Accueil, découverte et temps de service

- Choisir ensemble l’arrivée et son accès, ouvrir des quartiers latéraux avec des repères lointains et afficher les cadrans circulaires de Snowlift au guichet et sur les manèges : [Accueil](IDLE_GAME_FACTORY/.agents/skills/tycoon-accueil/SKILL.md), [Exploration](IDLE_GAME_FACTORY/.agents/skills/tycoon-exploration/SKILL.md), [Cycles](IDLE_GAME_FACTORY/.agents/skills/tycoon-cycles/SKILL.md).
- Pour une création ambitieuse, la préférence de projet est d’essayer Astra 6.3 en réflexion élevée s’il est disponible, avant 6.2 seul. Garder le réglage demandé par la personne. Comparer les résultats à brief, durée et critères identiques avant de conclure sur leur qualité.

## Équipe et publication

- Déléguer est facultatif ([plan d’équipe](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/equipe.md)). Seul le regard extérieur avant livraison doit venir d’un agent qui n’a pas construit le jeu.
- Fabrique, règles et contrôles validés : commit et envoi sur `main` de `Flombt/tycoon`, sans redemander. Jeu fini : sa propre branche, seulement si la personne le demande, sans `Builds/Revue`. Procédure : [tycoon-publication](IDLE_GAME_FACTORY/.agents/skills/tycoon-publication/SKILL.md), relue par `suivi-publication`.

## Contrôles 3D

Pour chaque bâtiment encore sans preuve valide de la fabrique, lancer la [revue 3D](IDLE_GAME_FACTORY/validation/qa3d/README.md) après les modèles et la carte. Modifier librement les formes et les designs du jeu en cours, sans accord préalable et avec autant d’essais que nécessaire, jusqu’au [niveau attendu](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/niveau-attendu.md#le-regard-qui-bloque-la-livraison). Travailler sur copie et ne toucher à aucun autre jeu. Une image non examinée reste à vérifier. Les preuves existantes intactes sont réutilisées automatiquement ; les voisins sont sélectionnés selon leurs enveloppes sur la carte réelle, tous niveaux et orientations confondus. La compilation exige des preuves complètes pour les modèles en cours.

Pour les bassins et les ports, appliquer les [contrôles de l’eau et de la navigation](IDLE_GAME_FACTORY/validation/maritime/README.md). Écarter toute échelle ou rampe déconnectée, toute marche qui se coupe visuellement dans la berge et toute plaque opaque qui masque la surface animée. Contrôler les ancrages, les appuis et les passages depuis la caméra de jeu et en vue rasante.

Pour un écart de gameplay lié à un modèle importé, faire rejouer le même cas par les [agents d’intégration Unity et de reproduction](IDLE_GAME_FACTORY/validation/unity/README.md) sur une copie. Conserver le tick, la position et l’état du visiteur pour vérifier la correction.

## Regard avant livraison

Tous les contrôles peuvent passer sur un jeu laid. Un agent qui n’a pas construit le jeu juge les captures sur sept points : paysage, ouverture, parking, modèles, office, public animé et boutons. Un seul défaut bloque la livraison, de même qu’une capture sans phrase du juge. Commande : `python -B -m usine regard <jeu>`.

## Quelle image fait foi ?

Ouvrir les [écrans et contre-exemples de Snowlift](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/snowlift.md) avant de dessiner ou de modifier une interface. Utiliser les écrans 1.3.0 pour la boutique et les commandes du parc pour le nouveau thème. Les anciennes images expliquent un geste ou une proportion. Elles ne justifient pas de rétablir les sous-titres ou boutons supprimés. Pour un défaut connu, choisir le [contrôle correspondant à la modification](IDLE_GAME_FACTORY/validation/snowlift/README.md).

## Ce qui existe déjà

La [fabrique](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md) et le [framework Unity](MOBILE_TYCOON_FRAMEWORK/README.md) servent aux nouveaux jeux. La [mise à jour Snowlift 1.3.0](Integrations/Snowlift/README.md) documente la boutique, les retours, le car offert et le modèle Blender de l’hélicoptère. Les [résultats Windows](IDLE_GAME_FACTORY/validation/commerce/README.md) distinguent les essais réalisés des services marchands encore à configurer. Vérifier le journal et les changements récents du projet concerné avant de reprendre une tâche.

## Ce qu’on garde et ce qu’on écarte

| Sujet | Consigne |
| --- | --- |
| [Interface](.claude/skills/tycoon-interface/SKILL.md) | Conserver les couleurs, portraits et commandes validés. Dégager la carte. Garder l’action, la quantité, le prix exact et les confirmations utiles. Supprimer les sous-titres explicatifs, les soldes répétés, les conversions en euros estimées, les messages à chaque vente et le montant manquant. Aucun achat en faisant défiler. |
| [Carte](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/terrain.md) | Un seul sol, chemins droits, parvis dégagés, parking visible à dix niveaux. Le terrain s’ouvre à l’achat. Aucune parcelle annoncée, pancarte « + » ou superposition de chemins. Modèles 3D cohérents, sans copies d’un autre jeu. |
| [Paysage](KIT_PAYSAGE/README.md) | De vraies masses : forêts denses, lisières, clairières, rochers groupés, repères lointains. Modèles soignés en plusieurs variantes. Aucune grande surface vide, aucune répétition visible, aux trois zooms. Les futures parcelles se fondent dans le décor, qui recule à l’achat et reste stable ailleurs. Composition propre à chaque jeu. |
| [Parkings](IDLE_GAME_FACTORY/.agents/skills/tycoon-parking/SKILL.md) | Bibliothèque de 27 plans en neuf familles, dix niveaux chacun. Des rangées continues, orientées du même côté, qui s’étendent depuis l’entrée. Le plan se choisit seul selon thème, relief, espace et affluence, puis reste figé. Un jeu déjà fabriqué garde le sien. Corriger le plan, jamais le modèle seul. |
| [Visiteurs](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/deplacements.md) | Personnages articulés. Aucun public ni figurant de décor figé, dans aucun jeu : il respire, tourne la tête, applaudit, et s’arrête avec « mouvements réduits ». Chaque visite se termine et libère sa place. Répartir les arrivées entre les activités ouvertes selon la charge, personnes en route comprises. Réserver la place avant la vente, la libérer à la sortie. Aucun passage obligé par la première attraction. Éviter les blocages à la descente et les traversées de barrières, objets ou bâtiments. |
| [Visites et publicité](IDLE_GAME_FACTORY/.agents/skills/tycoon-evenements/SKILL.md) | Choisir un événement lié au lieu. L’hélicoptère appartient à Snowlift. Après récompense, refus ou expiration, il s’élève, pivote sur place puis repart nez en avant, sans marche arrière ; mesurer le vecteur du nez importé contre la trajectoire (y compris changement de sens en vol). Aucun bouton de bus de 200 visiteurs. Le car facultatif de 30 visiteurs exige un arrêt de bus débloqué par achat, à l’affichage et au crédit de la récompense. Une seule offre latérale discrète, masquable. Aucune publicité forcée. |
| [Économie](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/commerce.md) | Parcours gratuit intégral, joyau turquoise unique, une confirmation par dépense. Au retour, conserver la base gratuite, proposer ×2 par vidéo ou ×3 contre des joyaux. Aucun double crédit ni prélèvement sur un autre profil. Signaler les simulations. Services réels inactifs sans configuration dédiée. |
| [Notifications](IDLE_GAME_FACTORY/.agents/skills/tycoon-notifications/SKILL.md) | Dès le concept d’un nouveau tycoon, choisir un jalon utile et la bonne fiche à ouvrir. Sur Android, après consentement, viser 18 h 30 heure locale et limiter à deux notifications par jour. |
| [Essais](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/essais.md) | Commencer par un ou deux scénarios critiques. Réutiliser les résultats encore valables. Justifier un test long par un risque lié à la durée ou une demande explicite. Aucun jeu jetable pour vérifier un correctif. Tester sur une copie, préserver les autres applications et respecter le silence demandé. |
| [Livraison](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/telephone.md) | Windows vertical 486 × 864 par défaut. Ne compiler ni tester d’APK sans demande explicite pour la tâche en cours. Distinguer vérifications effectuées, simulations et limites. |


## Carrière, sauvegarde et récompenses

- Toutes les carrières doivent être jouables sans Internet dès la première ouverture. Sauvegarde locale automatique au plus 5 secondes entre snapshots durables, et immédiatement après les décisions économiques, à la suspension et à la fermeture. Pas de bouton manuel ; état d'erreur et reprise automatique. Voir [tycoon-retour](IDLE_GAME_FACTORY/.agents/skills/tycoon-retour/SKILL.md).
- Fiches et commandes : afficher « Place » au-dessus du nombre seul, supprimer « En ligne », les sous-titres de modèle/niveau et les montants manquants. Le bouton affiche « Améliorer » sans « +1 » et conserve le prix même grisé. Voir [correction Snowlift](Integrations/Snowlift/Interface30/README.md).
- Après chaque nouvelle version locale de **recette** validée, lancer une partie neuve avec un identifiant de sauvegarde de recette propre à cette version (Snowlift : `-snowlift-banc` + empreinte du DLL). Les relances de la même version sauvegardent normalement. Ne pas effacer les sauvegardes des joueurs ni modifier la migration de la version publique.
- Aux jonctions du village, réunir les surfaces piétonnes réellement parcourues et éviter les languettes de neige ou bordures traversant les parvis : prolonger le chemin jusqu’à la destination, réserver son emprise, coucher le ruban neigeux de service sous le dallage au raccord, puis contrôler la capture du lecteur. [Raccords Snowlift](Integrations/Snowlift/RaccordOffice/README.md).
- Toute correction graphique d'un début ou d'une fin de parcours se valide d'abord sur une partie neuve au niveau 1, à la caméra du jeu : continuité du revêtement, absence de plaque superposée, cohérence des bordures selon les branches réellement ouvertes, détails à l'échelle. Regarder ensuite les variantes intermédiaires et maximales, jamais l'inverse.
- Première voiture rapide, suivantes espacées pour que les premiers revenus ne saturent pas le démarrage : environ quatre minutes pour un parking initial comparable de huit places sans départ ni achat. Conduite à droite dans le sens de marche. Ne pas modifier le solde de départ en calibrant les prix. Contrôler les huit premières arrivées et la reprise de leur calendrier : [tycoon-accueil](IDLE_GAME_FACTORY/.agents/skills/tycoon-accueil/SKILL.md).
- Cartes vidéo facultatives, détaillées et thématiques : récompense exacte et décompte, une carte à la fois pendant cinq minutes visibles puis cinq minutes de repos global après collecte, refus ou expiration. Les fournisseurs indisponibles n'inventent aucun visionnage ni gain. Voir [tycoon-evenements](IDLE_GAME_FACTORY/.agents/skills/tycoon-evenements/SKILL.md) et [tycoon-publicites](IDLE_GAME_FACTORY/.agents/skills/tycoon-publicites/SKILL.md).
- [Correctif Snowlift Windows/Android](Integrations/Snowlift/HorsLigne/README.md) : les particularités du rythme de ski et ses essais restent dans cette intégration.

## Faire évoluer la mémoire

Quand une préférence durable est précisée, corriger la règle à sa source et vérifier les consignes voisines. Un bug réutilisable rejoint le [registre des défauts](IDLE_GAME_FACTORY/defauts.json) avec sa cause, son correctif et un contrôle ciblé. Garder les particularités d’un jeu dans son dossier. Ne jamais publier les conversations brutes, les sauvegardes, les identifiants privés ou les chemins personnels.

## Prévenir les récidives

Un bug utile aux autres jeux se corrige à la source, avec un contrôle et une ligne au registre : [tycoon-capitalisation](IDLE_GAME_FACTORY/.agents/skills/tycoon-capitalisation/SKILL.md). Une règle que la chaîne ne contrôle pas finit oubliée : préférer un refus à une consigne.

Le [bilan de Port d’Azur](IDLE_GAME_FACTORY/validation/maritime/PORT-AZUR.md) documente la première minute, le débarquement avec file active, les places de service et les preuves d’une scène Unity native. Suivre la [vérification de la livraison Windows](IDLE_GAME_FACTORY/validation/unity/README.md#valider-une-scène-unity-native-et-son-lecteur) si un ZIP fait partie de la remise.

