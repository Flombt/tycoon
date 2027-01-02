# Bugs et corrections du jeu de ski

À lire **avant** d'écrire une mécanique voisine, et à rejouer après. Les noms de fichiers cités appartiennent au jeu de ski, dont les sources ne sont pas ici ; la section « À reprendre dans un autre jeu » de chaque fiche suffit. Ce que l'usine applique déjà est dans le [registre des défauts](../IDLE_GAME_FACTORY/defauts.json), les défauts d'image dans le [carnet visuel](carnet-visuel.md). Le car de 200 visiteurs a servi d'épreuve d'affluence : ne pas reprendre cette commande dans un nouveau jeu.

Cette bibliothèque regroupe **53 fiches dans huit familles**. Elle distingue les blocages, les défauts visuels, les contrôles préventifs, les réglages demandés et les limites encore visibles. Les fiches décrivent les conditions de reproduction, le mécanisme, le correctif appliqué, la règle à réutiliser et le contrôle associé.

Consulter aussi les [15 cas de boutique, retours et sauvegardes](../IDLE_GAME_FACTORY/validation/commerce/corrections/README.md).

## Entrées rapides

- Un groupe reste bloqué à l’entrée. Commencer par [A01, le car](01-bus-et-guichets/a01-le-car-attend-les-guichets.md) puis [C01, la location](03-files-et-croisements/c01-les-retours-de-skis-immobilisent-tout-le-chalet.md).
- Tous les clients vont au même endroit. Voir [B01, la répartition](02-repartition-et-revenus/b01-le-telesiege-bleu-concentre-les-premiers-trajets.md).
- Un visiteur reste sur place après plusieurs heures. Voir [F01, la boucle d’attente](06-activites-et-services/f01-la-sortie-de-luge-bloque-le-restaurant.md).
- Un personnage touche une barrière. Voir [D01, les battants](04-remontees-et-pistes/d01-les-skieurs-traversent-les-portillons-fermes.md) puis [H04, la mesure](08-performance-et-validation/h04-une-capture-fixe-fait-croire-a-une-collision.md).
- Une partie risque de ne plus se charger. Voir [G03, la compatibilité des éditions](07-sauvegardes-et-interface/g03-deux-editions-interpretent-differemment-la-meme-case.md).

## Pour un prochain tycoon

[Plan de tests](09-prevention/01-plan-de-tests-pour-un-autre-jeu.md) · [Modèle de fiche vierge](09-prevention/02-modele-de-fiche.md)

## Familles de problèmes

- [01 - Bus et guichets](01-bus-et-guichets/README.md) · 7 fiches
- [02 - Répartition et revenus](02-repartition-et-revenus/README.md) · 5 fiches
- [03 - Files et croisements](03-files-et-croisements/README.md) · 6 fiches
- [04 - Remontées et pistes](04-remontees-et-pistes/README.md) · 10 fiches
- [05 - Décor et véhicules](05-decor-et-vehicules/README.md) · 6 fiches
- [06 - Activités et services](06-activites-et-services/README.md) · 8 fiches
- [07 - Sauvegardes et interface](07-sauvegardes-et-interface/README.md) · 6 fiches
- [08 - Performance et validation](08-performance-et-validation/README.md) · 5 fiches

## 01 - Bus et guichets

Débarquement, capacité de l’accueil, priorité entre le groupe et les voitures, encaissement.

| N° | Symptôme ou sujet | Nature |
|---|---|---|
| A01 | [Le car attend les guichets](01-bus-et-guichets/a01-le-car-attend-les-guichets.md) | Blocage |
| A02 | [Le quai se bloque quand la location est pleine](01-bus-et-guichets/a02-le-quai-se-bloque-quand-la-location-est-pleine.md) | Blocage |
| A03 | [Éviter de promettre deux fois la dernière place](01-bus-et-guichets/a03-eviter-de-promettre-deux-fois-la-derniere-place.md) | Prévention |
| A04 | [Les voitures attendent derrière tout le car](01-bus-et-guichets/a04-les-voitures-attendent-derriere-tout-le-car.md) | Circulation |
| A05 | [Le car paraît vide après six personnes](01-bus-et-guichets/a05-le-car-parait-vide-apres-six-personnes.md) | Visuel |
| A06 | [Quand autoriser la commande suivante](01-bus-et-guichets/a06-quand-autoriser-la-commande-suivante.md) | Prévention |
| A07 | [Temps d’encaissement trop long](01-bus-et-guichets/a07-temps-d-encaissement-trop-long.md) | Réglage |

## 02 - Répartition et revenus

Choix du premier trajet, matériel, réservations, recettes et activités ouvertes.

| N° | Symptôme ou sujet | Nature |
|---|---|---|
| B01 | [Le télésiège bleu concentre les premiers trajets](02-repartition-et-revenus/b01-le-telesiege-bleu-concentre-les-premiers-trajets.md) | Circulation |
| B02 | [Un départ temporairement indisponible reste défavorisé](02-repartition-et-revenus/b02-un-depart-temporairement-indisponible-reste-defavorise.md) | Circulation |
| B03 | [Écarter les accès incompatibles](02-repartition-et-revenus/b03-ecarter-les-acces-incompatibles.md) | Prévention |
| B04 | [Une activité directe compte comme une fausse descente](02-repartition-et-revenus/b04-une-activite-directe-compte-comme-une-fausse-descente.md) | Régression corrigée |
| B05 | [Le nouveau départ déforme les recettes des cours](02-repartition-et-revenus/b05-le-nouveau-depart-deforme-les-recettes-des-cours.md) | Réglage |

## 03 - Files et croisements

Location, restitution, sorties, angles, chantiers et priorités de passage.

| N° | Symptôme ou sujet | Nature |
|---|---|---|
| C01 | [Les retours de skis immobilisent tout le chalet](03-files-et-croisements/c01-les-retours-de-skis-immobilisent-tout-le-chalet.md) | Blocage |
| C02 | [Un piéton coupe le virage du précédent](03-files-et-croisements/c02-un-pieton-coupe-le-virage-du-precedent.md) | Circulation |
| C03 | [La sortie ouest des guichets coupe le retour au car](03-files-et-croisements/c03-la-sortie-ouest-des-guichets-coupe-le-retour-au-car.md) | Circulation |
| C04 | [Un chantier déplace un visiteur en pleine marche](03-files-et-croisements/c04-un-chantier-deplace-un-visiteur-en-pleine-marche.md) | Blocage |
| C05 | [Une file d’activité occupe le chemin des passants](03-files-et-croisements/c05-une-file-d-activite-occupe-le-chemin-des-passants.md) | Circulation |
| C06 | [Des trajets se croisent deux fois dans le village](03-files-et-croisements/c06-des-trajets-se-croisent-deux-fois-dans-le-village.md) | Circulation |

## 04 - Remontées et pistes

Portillons, embarquement, arrivées, sommets, cours et dameuses.

| N° | Symptôme ou sujet | Nature |
|---|---|---|
| D01 | [Les skieurs traversent les portillons fermés](04-remontees-et-pistes/d01-les-skieurs-traversent-les-portillons-fermes.md) | Visuel |
| D02 | [Le tourniquet heurte le client suivant](04-remontees-et-pistes/d02-le-tourniquet-heurte-le-client-suivant.md) | Visuel |
| D03 | [Les pieds entrent dans le platelage](04-remontees-et-pistes/d03-les-pieds-entrent-dans-le-platelage.md) | Visuel |
| D04 | [Un siège passe vide ou prend un client trop tard](04-remontees-et-pistes/d04-un-siege-passe-vide-ou-prend-un-client-trop-tard.md) | Blocage |
| D05 | [Les skieurs se rattrapent au freinage](04-remontees-et-pistes/d05-les-skieurs-se-rattrapent-au-freinage.md) | Circulation |
| D06 | [Deux utilisateurs du fil neige partagent la même prise](04-remontees-et-pistes/d06-deux-utilisateurs-du-fil-neige-partagent-la-meme-prise.md) | Visuel |
| D07 | [Les arrivées s’empilent au sommet du téléski](04-remontees-et-pistes/d07-les-arrivees-s-empilent-au-sommet-du-teleski.md) | Blocage |
| D08 | [Les deux sorties de corde coupent le retour du cours](04-remontees-et-pistes/d08-les-deux-sorties-de-corde-coupent-le-retour-du-cours.md) | Circulation |
| D09 | [La dameuse ou un skieur bloque la traversée](04-remontees-et-pistes/d09-la-dameuse-ou-un-skieur-bloque-la-traversee.md) | Blocage |
| D10 | [La Noire attend toujours derrière les autres pistes](04-remontees-et-pistes/d10-la-noire-attend-toujours-derriere-les-autres-pistes.md) | Circulation |

## 05 - Décor et véhicules

Obstacles, routes, garage, terrain, câbles et géométrie des modèles.

| N° | Symptôme ou sujet | Nature |
|---|---|---|
| E01 | [Le trajet du quai mord sur l’abri ou le filet](05-decor-et-vehicules/e01-le-trajet-du-quai-mord-sur-l-abri-ou-le-filet.md) | Visuel |
| E02 | [Les skis frôlent un lampadaire au passage piéton](05-decor-et-vehicules/e02-les-skis-frolent-un-lampadaire-au-passage-pieton.md) | Visuel |
| E03 | [Une voiture et un piéton se coupent dans le garage](05-decor-et-vehicules/e03-une-voiture-et-un-pieton-se-coupent-dans-le-garage.md) | Circulation |
| E04 | [Le nez de la cabine rouge s’enfonce dans le relief](05-decor-et-vehicules/e04-le-nez-de-la-cabine-rouge-s-enfonce-dans-le-relief.md) | Visuel |
| E05 | [Un raccourci traverse les filets du jardin](05-decor-et-vehicules/e05-un-raccourci-traverse-les-filets-du-jardin.md) | Visuel |
| E06 | [Le véhicule de visite traverse le banc du parvis](05-decor-et-vehicules/e06-le-vehicule-de-visite-traverse-le-banc-du-parvis.md) | Visuel |

## 06 - Activités et services

Bains, restaurant, luge, snowpark et Sorbiers.

| N° | Symptôme ou sujet | Nature |
|---|---|---|
| F01 | [La sortie de luge bloque le restaurant](06-activites-et-services/f01-la-sortie-de-luge-bloque-le-restaurant.md) | Blocage |
| F02 | [La caisse de gauche bloque la sortie du snowpark](06-activites-et-services/f02-la-caisse-de-gauche-bloque-la-sortie-du-snowpark.md) | Blocage |
| F03 | [Les skis traversent le bout du rail](06-activites-et-services/f03-les-skis-traversent-le-bout-du-rail.md) | Visuel |
| F04 | [Les clients des bains se bloquent devant les caisses](06-activites-et-services/f04-les-clients-des-bains-se-bloquent-devant-les-caisses.md) | Blocage |
| F05 | [Le visiteur entre dans le mur du vestiaire](06-activites-et-services/f05-le-visiteur-entre-dans-le-mur-du-vestiaire.md) | Visuel |
| F06 | [Le détour du restaurant renvoie les visiteurs vers le parking](06-activites-et-services/f06-le-detour-du-restaurant-renvoie-les-visiteurs-vers-le-parking.md) | Circulation |
| F07 | [La file des Sorbiers est prise du mauvais côté](06-activites-et-services/f07-la-file-des-sorbiers-est-prise-du-mauvais-cote.md) | Circulation |
| F08 | [Les élèves se superposent en classe](06-activites-et-services/f08-les-eleves-se-superposent-en-classe.md) | Circulation |

## 07 - Sauvegardes et interface

Reprise, versions, suivi, textes et affichage sur petit écran.

| N° | Symptôme ou sujet | Nature |
|---|---|---|
| G01 | [Le groupe change de file après rechargement](07-sauvegardes-et-interface/g01-le-groupe-change-de-file-apres-rechargement.md) | Sauvegarde |
| G02 | [Une sauvegarde refuse les repas après une activité directe](07-sauvegardes-et-interface/g02-une-sauvegarde-refuse-les-repas-apres-une-activite-directe.md) | Régression corrigée |
| G03 | [Deux éditions interprètent différemment la même case](07-sauvegardes-et-interface/g03-deux-editions-interpretent-differemment-la-meme-case.md) | Sauvegarde |
| G04 | [La caméra perd un client qui passe sous un toit](07-sauvegardes-et-interface/g04-la-camera-perd-un-client-qui-passe-sous-un-toit.md) | Interface |
| G05 | [Les libellés confondent paiement, attente et activité](07-sauvegardes-et-interface/g05-les-libelles-confondent-paiement-attente-et-activite.md) | Interface |
| G06 | [Les réglages se chevauchent sur petit écran](07-sauvegardes-et-interface/g06-les-reglages-se-chevauchent-sur-petit-ecran.md) | Interface |

## 08 - Performance et validation

Coût de la foule, tests, incidents non reproduits et limites de mesure.

| N° | Symptôme ou sujet | Nature |
|---|---|---|
| H01 | [Le coût de la foule augmente avec chaque nouvel arrivant](08-performance-et-validation/h01-le-cout-de-la-foule-augmente-avec-chaque-nouvel-arrivant.md) | Performance |
| H02 | [Distinguer un blocage de simulation d’un plantage Windows](08-performance-et-validation/h02-distinguer-un-blocage-de-simulation-d-un-plantage-windows.md) | Limite |
| H03 | [Des piétons se frôlent encore très brièvement](08-performance-et-validation/h03-des-pietons-se-frolent-encore-tres-brievement.md) | Limite |
| H04 | [Une capture fixe fait croire à une collision](08-performance-et-validation/h04-une-capture-fixe-fait-croire-a-une-collision.md) | Méthode |
| H05 | [D’anciens tests imposent un trajet devenu faux](08-performance-et-validation/h05-d-anciens-tests-imposent-un-trajet-devenu-faux.md) | Méthode |

## Résultats et limites

Compte rendu détaillé · `630 cas Unity` · 86 simulations complémentaires · Chronologie Windows

Les blocages logiques ont été reproduits et corrigés. Un arrêt brutal du programme n’a pas été reproduit pendant les essais Windows finaux. De brefs rapprochements restent possibles et le temps de visite peut augmenter si une seule remontée est disponible. Les fiches H02 et H03 précisent comment vérifier ces points.
