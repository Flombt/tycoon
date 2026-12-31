---
name: idle-game-factory
description: Produire un jeu mobile tycoon ou idle complet à partir d'une simple phrase de la personne, écrite ou dictée (« j'aimerais un tycoon sur un parc aquatique », « fais-moi un idle de ferme », « nouveau jeu comme le ski mais dans l'espace »), reprendre une production interrompue ou faire évoluer un jeu déjà fabriqué. Couvre concept, carte, modèles 3D, économie, personnages, interface, sons, compilation Windows et contrôles.
---

# IDLE GAME FACTORY

Une phrase suffit. Le but est un jeu Windows jouable, pas un plan. Ne pas demander à la personne de valider des étapes intermédiaires : l'usine contrôle elle-même et ne s'arrête que sur un défaut réel.

## À chaque création ou reprise

À chaque avancée validée de Flo et à toute mention de push, appliquer [tycoon-publication](../tycoon-publication/SKILL.md) avec `suivi-publication`. Enregistrer et vérifier séparément chaque tâche sur GitHub. Respecter les limites explicites du tour.

Avant le concept ou une modification d’interface, regarder les [repères visuels et contre-exemples de Snowlift](references/snowlift.md). Pour une mécanique, retrouver son [scénario de régression](../../../validation/snowlift/README.md). Les captures d’archives servent à l’étude du mouvement et des volumes. Les règles actuelles de la carte et de la boutique priment.

Pour chaque nouveau jeu idle ou tycoon et chaque reprise de ces mécaniques, appliquer par défaut `tycoon-initiative`, `tycoon-evenements`, `tycoon-boutique`, `tycoon-retour`, `tycoon-publicites` et `tycoon-interface`. Adapter l’événement au décor réel du jeu, conserver un parcours gratuit complet et une seule offre latérale discrète. Retirer des écrans les sous-titres explicatifs, les conversions en euros approximatives et les soldes répétés. Respecter les choix explicites de la personne et vérifier visuellement les écrans avant livraison. Les services marchands restent inactifs sans configuration dédiée. Lire les [réglages et références](references/commerce.md) pour appliquer ces compétences dès la conception. Avant de dessiner le premier écran, consulter les [15 cas de boutique et de reprise](../../../validation/commerce/corrections/README.md). Adapter les exemples de décor au lieu et à son public.

Dès le concept, appliquer [tycoon-exploration](../tycoon-exploration/SKILL.md), [tycoon-accueil](../tycoon-accueil/SKILL.md) et [tycoon-cycles](../tycoon-cycles/SKILL.md). En reprise, rouvrir le contrat touché. Confier la relecture des vues, gestes et traces aux profils du [plan d’équipe](references/equipe.md).

Pour chaque nouveau tycoon, appliquer [tycoon-notifications](../tycoon-notifications/SKILL.md) dès le concept. Choisir le jalon du jeu qui mérite un rappel et la fiche à ouvrir dans l’APK.

Appliquer [tycoon-capitalisation](../tycoon-capitalisation/SKILL.md) dès tout bug ou idée automatisable. Avant livraison, faire examiner les preuves par `qa-capitalisation`. Chaque fabrication dispose d’un [journal et d’un audit](../tycoon-capitalisation/SKILL.md#journal-de-fabrication). Consigner aussi les manipulations répétées qui fonctionnent mais coûtent trop de temps.

**Tests critiques en premier.** À chaque création, reprise ou correction, [choisir un ou deux scénarios à risque](references/essais.md) avant les essais complémentaires. Réutiliser les résultats encore valables. Ne prolonger les tests que si la durée peut révéler un défaut précis ou si la personne le demande.

Comparer le premier lancement à Ski Tycoon avec la [recette de la première partie](../../../validation/premiere-partie/README.md). Cadrer l’arrivée, le parking et l’activité ouverte. Le point d’information ouvre le même répertoire Parc que le bouton sur l’écran.

Avant la liste complète des bâtiments et les modèles définitifs, appliquer [tycoon-premiere-minute](../tycoon-premiere-minute/SKILL.md). Rejouer le cycle choisi, constater les premiers gains et mesurer l'effet d'un achat sur la cadence ou la capacité.

## Démarrer

Se placer dans le dossier `IDLE_GAME_FACTORY` (deux niveaux au-dessus de `.agents/skills`). La première fois sur un PC, `python -m usine poste` dit quels outils manquent et comment les installer.

1. **Reprise ?** `python -m usine etat` donne en quelques lignes où en est la dernière production. Reprendre le journal et les fiches touchées sans refaire les étapes validées. Pour continuer : `python -m usine produire <jeu>`.
2. **Nouveau jeu.** Prendre le brief de `python -B -m usine demarrer -- "<phrase de la personne>"`. Avant de lancer la génération ou d’écrire le concept, lire [les leçons](references/lecons.md), ouvrir l’index des fiches de Snowlift Valley indiqué en tête et lire le plan de tests et les fiches qui correspondent au projet. Retenir les cas à prévenir dans les mécaniques prévues et adapter les contrôles aux flux, à l’échelle et aux capacités du jeu. Lancer ensuite `python -m usine nouveau <identifiant> "<phrase de la personne>"`.
3. **Écrire `Fabrique/concept.json`** en suivant [le contrat du concept](references/concept.md). Avant d'écrire, regarder les images du [niveau attendu](references/niveau-attendu.md) et lire les [décisions déjà prises](references/decisions.md). Avant de modeler, lancer `python -B -m usine previsualiser <jeu>`, ouvrir le plan d’implantation et les vues cibles. Avec un outil d’image disponible, rattacher des illustrations cohérentes avec la carte. Suivre le [parcours du premier jeu](references/premier-jeu.md). Dès que le concept contient une entrée et une activité ouverte, tester son premier arbitrage selon [la première minute](../tycoon-premiere-minute/SKILL.md).
4. **Modeler deux à quatre attractions propres au jeu**, avec [les parcours paramétrables](references/premier-jeu.md) ou dans `Fabrique/modeles/` avec [la méthode](references/modeles.md) et l'exemple [montagnes_russes.py](../../../exemples/modeles/montagnes_russes.py). Le catalogue de l'atelier couvre le reste.
5. **Contrôler les bâtiments avant Unity.** Préparer la carte et les modèles avec `python -B -m usine produire <jeu> --jusque modeles`. Appliquer le [protocole des cinq agents](../../../validation/qa3d/README.md) à toutes les installations. Le pilote fait examiner les rendus et conclure la revue sur copie. Reprendre formes et designs sans demander d’accord, autant de fois que nécessaire, jusqu’au [niveau attendu](references/niveau-attendu.md#le-regard-qui-bloque-la-livraison). Après validation, reprendre avec `python -m usine produire <jeu>` pour les sons, l’économie, les épreuves, Unity, la revue du jeu et Windows.
6. **En cas de refus**, la sortie nomme chaque défaut. Corriger la cause, relancer la même commande : seules les étapes touchées sont refaites. Voir [corriger](references/corriger.md).
7. **Regarder** la planche de `python -B -m usine comparer <jeu> --jouer` pour un jeu de la fabrique. Comparer le premier écran aux maquettes et aux archives, puis regarder l’achat réellement payé et son effet. Regarder aussi les captures de `Fabrique/revue/` du parc complet, de la vedette (`7-vedette.png`) et du parking (`8-parking-01.png` à `10`). Pour une scène Unity native, rejouer la [recette dans son propre lecteur](../../../validation/premiere-partie/README.md). Corriger avec les questions du [niveau attendu](references/niveau-attendu.md).
8. **Composer le paysage.** La première compilation pose un paysage complet dans `Assets/Jeu/Donnees/Paysage.json`, choisi parmi les huit milieux du [kit paysage](../../../../KIT_PAYSAGE/README.md), neige comprise. Le régler pour ce jeu : secteurs, silhouettes, eaux, repères. Passer le scénario `commun.json`, puis regarder les vues proche, normale et large, au départ et parc complet.
9. **Faire juger les captures par un regard neuf.** Lancer `python -B -m usine regard <jeu>`, confier la page à l’agent `regard-exterieur`, qui n’a pas construit le jeu, puis enregistrer sa réponse dans `Fabrique/regard/verdict.json`. Un défaut de paysage, d’ouverture, de parking, de modèle, d’office, de public ou de bouton bloque la livraison, même si tous les tests passent. Corriger la source, refaire les captures, refaire juger.
10. **Livrer.** Vérifier les cas de régression retenus à l’étape 2 à partir des épreuves existantes. Compléter les essais si une mécanique présente un cas absent du banc. Pour un ZIP Windows, appliquer le [contrôle d’archive](../../../validation/unity/README.md#valider-une-scène-unity-native-et-son-lecteur). Donner à la personne le chemin de `Jouer.cmd` et indiquer les contrôles effectués et les limites.

Comment les pièces s'emboîtent et quel fichier fait quoi : [squelette](references/squelette.md).

## Skills à appliquer

`python -m usine skills` signale ceux qui sont nouveaux ou ont changé depuis la dernière production. Lire seulement ceux-là, adapter l'usine, ajouter une ligne au tableau si le skill est nouveau, puis `python -m usine skills --lu`. Ils priment sur l'usine. Les autres sont déjà appliqués par les étapes : ne les ouvrir que dans la situation indiquée.

| Quand | Skill |
| --- | --- |
| Joyaux, échanges, achats réels et essais | [tycoon-boutique](../tycoon-boutique/SKILL.md) |
| Absences, gains gratuits et options ×2 ou ×3 | [tycoon-retour](../tycoon-retour/SKILL.md) |
| Rappels Android d’un nouveau tycoon ou reprise de ces rappels | [tycoon-notifications](../tycoon-notifications/SKILL.md) |
| Personnage articulé, pièce technique, texture ou cycle propre au jeu | [tycoon-outils-externes](../tycoon-outils-externes/SKILL.md) |
| Demande de montage de rushes ou de bande-annonce | [tycoon-montage](../tycoon-montage/SKILL.md) |
| Vidéos facultatives, car spécial et consentement | [tycoon-publicites](../tycoon-publicites/SKILL.md) |
| Visite du décor, modèle de la zone de départ et animation | [tycoon-evenements](../tycoon-evenements/SKILL.md) |
| Cadrage, choix délégués et amélioration utile | [tycoon-initiative](../tycoon-initiative/SKILL.md) |
| Demande dictée, ambiguë ou mêlant plusieurs idées | [intent-engine](../../../../.claude/skills/intent-engine/SKILL.md) |
| Toute modification d'écran, de fiche, de bouton ou de réglage | [tycoon-interface](../../../../.claude/skills/tycoon-interface/SKILL.md) |
| Quartiers latéraux, décors progressifs et zoom | [tycoon-exploration](../tycoon-exploration/SKILL.md) |
| Route, parking extensible et entrée au premier niveau | [tycoon-accueil](../tycoon-accueil/SKILL.md) |
| Départs en groupe et jauges de service ou de tour | [tycoon-cycles](../tycoon-cycles/SKILL.md) |
| Sol, chemins, forêt, emplacements, ouverture d'une zone | [terrain.md](references/terrain.md) |
| Demande courte ou sans idée précise | [idees.md](references/idees.md) |
| Choisir les tests critiques, ouvrir un jeu ou régler le volume | [essais.md](references/essais.md) |
| Changer un jeu déjà livré | [apres-livraison.md](references/apres-livraison.md) |
| Version téléphone demandée | [telephone.md](references/telephone.md) |
| Parking, voitures, navette, passage piéton | [tycoon-parking](../tycoon-parking/SKILL.md), [les 27 plans](references/parking.md) |
| Trajets des personnages, collisions, modèles qui se traversent | [deplacements.md](references/deplacements.md) |
| Trains, trams et navettes qui partagent un passage | [Répertoire et trajets des réseaux de transport](../../../validation/premiere-partie/RESEAUX-DE-TRANSPORT.md) |
| Bassins, rives, accès à l’eau, bateaux | [Contrôles de l’eau et de la navigation](../../../validation/maritime/README.md) |
| Avant d'écrire ou de modifier une mécanique, et dès qu'un visiteur se bloque | [lecons.md](references/lecons.md), puis les [52 fiches de bugs du ski](../../../../BUGS-ET-CORRECTIONS/README.md) |
| Files, guichet, voitures, refus, équipe, livraison | [mobile-tycoon](../../../../MOBILE_TYCOON_FRAMEWORK/.agents/skills/mobile-tycoon/SKILL.md) et sa [production](../../../../MOBILE_TYCOON_FRAMEWORK/.agents/skills/mobile-tycoon/references/production.md) |
| Modèle 3D qui n'existe pas dans l'atelier | [modeles.md](references/modeles.md) |
| Direction artistique 2,5D, cadrage, petits personnages | [direction-visuelle](../../../../.claude/skills/direction-visuelle/SKILL.md) |
| Simulation Unity inhabituelle | [simulation-unity](../../../../.claude/skills/simulation-unity/SKILL.md) |

## Règles fixes

- Le terrain s'agrandit avec chaque bâtiment. Aucun emplacement annoncé, ni parcelle, ni pancarte « + ». Un seul sol, sans morceaux de chemin superposés, avec des chemins droits et un parvis net devant chaque bâtiment.
- Adapter l’entrée, la route et les dix niveaux du parking au site. Montrer l’arrivée dès le premier écran. Ouvrir les quartiers latéraux avec leurs propres lointains.
- Une partie neuve ouvre sur un parc prêt et vide. La première voiture entre en moins de cinq secondes. Aucune activité simulée avant la première image. Voir l’[ouverture](../tycoon-accueil/SKILL.md#ouverture-dune-partie-neuve).
- Aucun public ni personnage de décor figé, dans aucun jeu.
- Personne ne traverse le décor, aucun modèle ne rentre dans un autre. Un contact trouvé se corrige à la source, jamais en relâchant le contrôle.
- Chaque jeu garde dans ses réglages « Tout au maximum » : la personne y regarde le jeu terminé, sans toucher à sa partie.
- Ne jamais afficher la différence entre un prix et le solde (« −123 », « Il manque… ») : bouton gris et prix seul.
- Un jeu vit dans `Futurs_jeux/<identifiant>`. Ne jamais modifier un autre jeu ni ses sauvegardes.
- `Site.json`, `Vue.json`, la scène et les maillages sont générés. Corriger la source, jamais le résultat.
- Une correction utile à tous les jeux va dans l'usine ou le framework, avec un contrôle qui l'empêche de revenir et une ligne dans [defauts.json](../../../defauts.json). Une particularité reste dans le jeu.
- Un essai lancé par un agent joue à faible volume et sur une partie à part : `python -m usine essayer <jeu>`, jamais `Jouer.cmd`. Ne pas créer un jeu de plus pour vérifier une correction.
- Windows portrait 486 × 864. Ne compiler ni tester un APK sans demande explicite de la personne pour la tâche en cours. Publier ou envoyer uniquement sur demande ; une mission qui demande des envois réguliers vaut accord pour sa propre branche, jamais pour `main`.
- Ne déclarer vérifié que ce que `etat` montre comme fait. Le reste se dit « non vérifié ».
- Aucune ressource extérieure par défaut. Sons et modèles sont calculés ici.
- Ni vidéo, ni rendu décoratif, ni rapport : les captures de la revue suffisent. Exception : une mission d'expérimentation qui demande un journal ou un audit. L'écrire dans `docs/experiences/<jeu>/`, et copier le concept et les modèles sources dans `exemples/` : `Futurs_jeux` n'est jamais publié.

## Répartir le travail

Appliquer le [plan d’équipe](references/equipe.md) à chaque création ou intervention sur un jeu. Le pilote délègue les lots indépendants à plusieurs agents disponibles, vérifie les sources attribuées et centralise les commandes qui produisent des fichiers communs. L’usine parallélise déjà ses propres calculs. Faire examiner les résultats sur la même version.

- Chaîne standard de la fabrique. Vérifier la livraison avec `python -B -m usine.preuves "../Futurs_jeux/<jeu>"`.
- Scène Unity native avec une chaîne dédiée. Rejouer le vérificateur de cette chaîne et suivre la [validation du lecteur et des preuves](../../../validation/unity/README.md#valider-une-scène-unity-native-et-son-lecteur).
