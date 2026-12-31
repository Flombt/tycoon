# Mémoire des jeux idle et tycoon

Au premier message d’une nouvelle conversation, lire cette page une fois. Elle regroupe les décisions réutilisables du projet. Les [décisions détaillées](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/decisions.md) et les fiches liées précisent chaque règle. Une instruction explicite plus récente de la personne prévaut dans son périmètre.

## Partir de la demande du jour

- **Question, idée ou mise à jour des règles.** Répondre à la demande. La consultation du dépôt ne déclenche ni création de jeu, ni ouverture de fenêtre, ni compilation, ni envoi.
- **Outils de production.** Appliquer [tycoon-outils-externes](IDLE_GAME_FACTORY/.agents/skills/tycoon-outils-externes/SKILL.md) dès qu’un personnage articulé, une pièce rigide, une texture ou un cycle d’attraction justifie un outil intégré.
- **Montage vidéo.** Pour une bande-annonce ou un assemblage de rushes, appliquer [tycoon-montage](IDLE_GAME_FACTORY/.agents/skills/tycoon-montage/SKILL.md) dès la demande. Préparer le plan de coupe, lancer l’export MoviePy et livrer le MP4 avec son plan rééditable.
- **Nouveau jeu.** Suivre [idle-game-factory](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/SKILL.md). Avant le concept, consulter les [références visuelles](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/niveau-attendu.md), le [plan de tests](BUGS-ET-CORRECTIONS/09-prevention/01-plan-de-tests-pour-un-autre-jeu.md) et les cas pertinents des [52 fiches de la station](BUGS-ET-CORRECTIONS/README.md) et des [15 fiches sur les arrivées, l’interface et le commerce](IDLE_GAME_FACTORY/validation/commerce/corrections/README.md). Adapter les capacités, les trajets et le décor au jeu demandé. Passer par les [outils de premier jeu](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/premier-jeu.md) pour garder les mêmes repères entre le brief, le plan avant construction et le premier achat joué sous Windows.
- **Premier écran.** Ski Tycoon est le nom employé par Flo pour Snowlift Valley. Comparer la première partie du nouveau jeu à la station et vérifier le trajet du point d’information vers la fiche d’une installation. [Recette de la première partie](IDLE_GAME_FACTORY/validation/premiere-partie/README.md)
- **Sens de la vue.** Le parc monte vers le haut à droite comme dans Snowlift, dans chaque jeu, entraînement et mini-test. Mesurer la projection au sol à l’ouverture, après recentrage et au dézoom. Viser 28 pixels vers la droite pour 100 de montée.
- **Envie de continuer.** Ouvrir sur un lieu prêt et vide, puis faire entrer la première voiture en moins de cinq secondes ([ouverture](IDLE_GAME_FACTORY/.agents/skills/tycoon-accueil/SKILL.md#ouverture-dune-partie-neuve)). Aucune activité simulée avant la première image. Rendre visible un premier gain accessible et son effet, puis la prochaine attraction avec son coût ou le quartier à débloquer. Tester ce que comprend une personne qui découvre la carte sans consigne. [Première minute](IDLE_GAME_FACTORY/.agents/skills/tycoon-premiere-minute/SKILL.md)
- **Reprise.** Identifier le jeu visé et vérifier son état local. Pour un jeu de la fabrique, lancer `python -m usine etat` depuis `IDLE_GAME_FACTORY` et consulter le journal du jeu. Repartir du dernier résultat vérifié. Préserver les modifications locales et les sauvegardes. Une partie, un dossier de travail ou une conversation privée ne se reconstitue pas depuis ce dépôt.

## Accueil, découverte et temps de service

- Appliquer [Accueil](IDLE_GAME_FACTORY/.agents/skills/tycoon-accueil/SKILL.md), [Exploration](IDLE_GAME_FACTORY/.agents/skills/tycoon-exploration/SKILL.md) et [Cycles](IDLE_GAME_FACTORY/.agents/skills/tycoon-cycles/SKILL.md) dès la conception. Choisir ensemble l’arrivée et son accès, ouvrir des quartiers latéraux avec des repères lointains et afficher les cadrans circulaires de Snowlift au guichet et sur les manèges.
- Pour une création ambitieuse, la préférence de projet est d’essayer Astra 6.3 en réflexion élevée s’il est disponible, avant 6.2 seul. Garder le réglage demandé par la personne. Comparer les résultats à brief, durée et critères identiques avant de conclure sur leur qualité.

## Travail en équipe

Pour une création ou une correction de jeu, appliquer le [plan d’équipe](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/equipe.md). Le pilote délègue les lots indépendants à plusieurs agents dans la limite des places disponibles. Il vérifie le partage des sources avec `python -B -m usine equipe` depuis `IDLE_GAME_FACTORY`, réserve les sources avec `python -B -m usine.lots` avant les écritures parallèles, rassemble les preuves et garde seul la main sur les validations partagées. Si la délégation est indisponible, couvrir les mêmes responsabilités et le signaler. Une simple consultation de contexte ne lance aucune équipe.

Pour les jeux IDLE de Flo, chaque avancée locale validée doit être enregistrée, commitée et envoyée sur `Flombt/tycoon` sans attendre de nouveau rappel. Cette autorisation permanente vise les livrables partageables de la tâche, sur `main` par défaut. Activer [tycoon-publication](IDLE_GAME_FACTORY/.agents/skills/tycoon-publication/SKILL.md) et l’agent `suivi-publication` à chaque avancée et dès toute mention de push ou d’envoi sur le repo. Suivre le [contrôle Git](IDLE_GAME_FACTORY/validation/equipe/GIT.md) et confirmer chaque tâche sur GitHub. Respecter toute limite explicite du tour. Une simple consultation ou relecture reste en lecture seule.

## Contrôles 3D

Pour chaque bâtiment de la fabrique, lancer la [revue 3D à cinq agents](IDLE_GAME_FACTORY/validation/qa3d/README.md) après les modèles et la carte. Modifier librement les formes et les designs du jeu en cours, sans accord préalable et avec autant d’essais que nécessaire, jusqu’au [niveau attendu](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/niveau-attendu.md#le-regard-qui-bloque-la-livraison). Travailler sur copie et ne toucher à aucun autre jeu. Une image non examinée reste à vérifier. La compilation exige des preuves complètes pour les modèles en cours.

Pour les bassins et les ports, appliquer les [contrôles de l’eau et de la navigation](IDLE_GAME_FACTORY/validation/maritime/README.md). Écarter toute échelle ou rampe déconnectée, toute marche qui se coupe visuellement dans la berge et toute plaque opaque qui masque la surface animée. Contrôler les ancrages, les appuis et les passages depuis la caméra de jeu et en vue rasante.

Pour un écart de gameplay lié à un modèle importé, faire rejouer le même cas par les [agents d’intégration Unity et de reproduction](IDLE_GAME_FACTORY/validation/unity/README.md) sur une copie. Conserver le tick, la position et l’état du visiteur pour vérifier la correction.

## Regard avant livraison

Tous les contrôles peuvent passer sur un jeu laid. Un agent qui n’a pas construit le jeu juge les captures sur sept points : paysage, ouverture, parking, modèles, office, public animé et boutons. Un seul défaut bloque la livraison. Commande : `python -B -m usine regard <jeu>`.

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
| [Visites et publicité](IDLE_GAME_FACTORY/.agents/skills/tycoon-evenements/SKILL.md) | Choisir un événement lié au lieu. L’hélicoptère et la commande de test de 200 visiteurs appartiennent à Snowlift. Le car facultatif de 50 visiteurs est une offre distincte. Une seule offre latérale discrète, masquable. Aucune publicité forcée. |
| [Économie](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/commerce.md) | Parcours gratuit intégral, joyau turquoise unique, une confirmation par dépense. Au retour, conserver la base gratuite, proposer ×2 par vidéo ou ×3 contre des joyaux. Aucun double crédit ni prélèvement sur un autre profil. Signaler les simulations. Services réels inactifs sans configuration dédiée. |
| [Notifications](IDLE_GAME_FACTORY/.agents/skills/tycoon-notifications/SKILL.md) | Dès le concept d’un nouveau tycoon, choisir un jalon utile et la bonne fiche à ouvrir. Sur Android, après consentement, viser 18 h 30 heure locale et limiter à deux notifications par jour. |
| [Essais](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/essais.md) | Commencer par un ou deux scénarios critiques. Réutiliser les résultats encore valables. Justifier un test long par un risque lié à la durée ou une demande explicite. Aucun jeu jetable pour vérifier un correctif. Tester sur une copie, préserver les autres applications et respecter le silence demandé. |
| [Livraison](IDLE_GAME_FACTORY/.agents/skills/idle-game-factory/references/telephone.md) | Windows vertical 486 × 864 par défaut. Ne compiler ni tester d’APK sans demande explicite pour la tâche en cours. Aucun envoi externe sans autorisation. Distinguer vérifications effectuées, simulations et limites. |

## Faire évoluer la mémoire

Quand une préférence durable est précisée, corriger la règle à sa source et vérifier les consignes voisines. Un bug réutilisable rejoint le [registre des défauts](IDLE_GAME_FACTORY/defauts.json) avec sa cause, son correctif et un contrôle ciblé. Garder les particularités d’un jeu dans son dossier. Ne jamais publier les conversations brutes, les sauvegardes, les identifiants privés ou les chemins personnels.

## Première minute et comparaison

Pour un jeu neuf, appliquer [tycoon-premiere-minute](IDLE_GAME_FACTORY/.agents/skills/tycoon-premiere-minute/SKILL.md) avant les modèles définitifs. Rejouer l’exemple de marina, de réseau ferroviaire ou d’aéroport si son cycle convient. Sinon, faire une scène de départ centrée sur la mécanique demandée. Relier la première décision à un effet mesurable sur le jeu livré.

Pour comparer deux révisions du kit sur des demandes identiques, suivre le [comparatif du premier prompt](IDLE_GAME_FACTORY/validation/premier-prompt/README.md).

## Prévenir les récidives

Appliquer [tycoon-capitalisation](IDLE_GAME_FACTORY/.agents/skills/tycoon-capitalisation/SKILL.md) dès qu’un bug ou une idée automatisable apparaît. Créer ou renforcer le skill pour toute procédure reproductible. Pour un problème important, créer un agent spécialisé si la responsabilité manque. Intégrer la prévention par défaut, inscrire le contrôle dans le registre et transmettre la preuve à `qa-capitalisation` avant livraison.

Le [bilan de Port d’Azur](IDLE_GAME_FACTORY/validation/maritime/PORT-AZUR.md) documente la première minute, le débarquement avec file active, les places de service et les preuves d’une scène Unity native. Suivre la [vérification de la livraison Windows](IDLE_GAME_FACTORY/validation/unity/README.md#valider-une-scène-unity-native-et-son-lecteur) si un ZIP fait partie de la remise.
