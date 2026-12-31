# Capitalisation de Snowlift Valley

Ce que la station de ski a démontré avant que le squelette soit extrait. Les rapports cités restent avec les sources du jeu, qui ne sont pas dans ce dépôt.

## Ce que les preuves permettent d’affirmer

| Système | Preuve source et degré de validation | Adaptation |
| --- | --- | --- |
| Caméra 2,5D, gestuelle, cadrage portrait et HUD | Vérifications caméra à 360 et 390 px, achats et navigation à la souris. Les tests et le jeu Windows étayent la manipulation. Le tactile physique n’est pas établi. | Projection, largeur, glissement et pivot de zoom repris de `ValleyCamera`. Écoute brute et ownership repris de `StationInput` et `StationControls`. Bornes définies par le site. |
| Visiteurs, files, service et paiements | Rapport 1.0.28 associé à **367 Edit Mode et 73 Play Mode réussis**. Le parcours location a ses scénarios de saturation et de reprise. | Classe `RoadPath` extraite de `StationLayout`. Réservations, pas fixe, positions précédentes, devis et crédit unique adaptés de `StationSimulation`, `Visitors` et `Transactions`. |
| Économie, construction, amélioration, progression, absence | Reprise Windows du même client et du même siège. Vérifications de travaux interrompus et mesures détaillées des compteurs. | Centimes entiers, paliers configurables, construction différée, fenêtre de recettes et reprise plafonnée. Une archive de site remplace le portefeuille alpin. |
| Mouvement, interactions de scène et retour visuel | Le même visiteur embarque, s’assoit, débarque et revient. Les essais relèvent des contacts et des cas de file en charge. | Phase de marche issue de `RiderMotion`, effets aux événements, positions interpolées, pivots ou Animator remplaçables. Gestes de ski, assises, portiques, prêt de skis, restau et pistes restent dans le domaine Snowlift. |
| Sauvegarde et options | Fermeture, état de secours et crédit d’absence comparés avec une partie témoin. | CRC et publication par fichier temporaire repris de `ValleyFormat` et `ValleyArchive`. Deux révisions, configuration stable et préférence de mouvements réduits. |
| Cadence et compatibilité mobile | Mesures sur PC, gestes et dimensions simulés, ancien APK contrôlé en structure. La campagne indique l’absence de téléphone connecté. | Mutualisation des matériaux, pool visiteur, nombre d’effets borné, zone sûre et profil portrait. Performance et tactile restent à mesurer sur téléphone. |

Les résultats d’une livraison ont le périmètre de cette livraison. Le dossier de travail a lui aussi une contre-épreuve de parking qui indique **32 échecs préexistants sur 383 cas communs** et un nouveau test réussi. Cela ne permet pas de déclarer la branche de travail entièrement validée.

## Corrections à transmettre

| Cause constatée | Correction éprouvée | Prévention |
| --- | --- | --- |
| Une personne avec réservation de groupe attendait en tête et bloquait le quai. | Réserve la place à côté et libère la file. Reteste le groupe avec un décalage d’arrivée et la relance. | Vérifier les droits sur la place, le rang visible et le cas de saturation. Garder les sorties séparées des arrivées. |
| La souris restait capturée par un enfant. L’ancien glissement interceptait le geste suivant. | Fin de geste traitée sur sa cible capturée, remise à zéro et coordonnées relues après défilement. | Rejouer appui, déplacement, relâchement, hors-focus, retour et pression sur une commande voisine. |
| Une mutation appliquée pendant la reprise pouvait décaler l’état ou répéter l’absence. | État, horloge et portefeuille contrôlés ensemble. Rejeu de 602 pas face à une session continue et deuxième relance à la même date. | Figer un instantané détaché et publier avant d’annoncer un changement durable. Vérifier la révision de secours. |
| L’écartement et les pivots des sièges passaient à travers les visiteurs. | Ajustement de la tangente, de la garde, du rayon, de la pose et de la sortie au quai. | Tester une silhouette en mouvement et la capacité maximale. Contrôler les dégagements entre images ainsi qu’aux poses clés. |
| Changement de cible ou D3D12 sur le poste, malgré un binaire Windows déjà présent. | Cible x64 explicite, D3D11 et vérification de la fermeture du candidat. | Vérifier le résultat du build et lancer l’exécutable de ce build avant livraison. |

## Préférences et méthode

Les consignes actuelles demandent un Windows portrait rapidement jouable, des contrôles ciblés et un APK sur demande explicite. Le journal rapporte le souhait d’un profil d’essai sans contrainte de monnaie pour Snowlift et l’intérêt des manipulations immédiates. Le framework livre un témoin avec économie active. Le solde initial est réglable par projet.

Les choix visuels attestés concernent la lecture des bâtiments et des flux à petite taille, la scène de miniature en volume et le cadrage oblique. En revue, comparer même angle, même format, même trajet, au moins une fois avec interface et au niveau maximal. Pour une régression, conserver une graine ou un état, le premier pas divergent, une cause testable et une preuve avant/après. Le décor alpin, ses modèles et sons, le plan de station, les saisons et les équilibres chiffrés lui restent propres.

Pour préparer un autre jeu, voir les [pratiques réutilisables](../RETOUR-EXPERIENCE.md).
