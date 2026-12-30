---
name: tycoon-cycles
description: Régler les départs complets ou partiels des attractions de tycoon et synchroniser les petites jauges de caisse et de cycle avec la simulation. À appliquer aux manèges, aux files et à leur affichage.
---

# Départ des manèges et jauges

## Décider dans la simulation

Pour chaque attraction à départ collectif, compter les visiteurs réellement embarqués et la capacité effective du groupe. Les places réservées, personnes en route et clients de la file ne déclenchent pas le départ. Séparer chaque manège et, pour plusieurs véhicules autonomes, chaque groupe.

| Situation | Résultat attendu |
| --- | --- |
| Aucune personne embarquée | Aucun départ. Réinitialiser le délai quand le groupe se vide. |
| Dernière place occupée | Départ immédiat sans délai supplémentaire. |
| Groupe partiel | Démarrer dès que deux secondes de simulation ont passé depuis le dernier embarquement effectif. |
| Nouvelle personne embarquée avant le départ | Remettre le délai à zéro si le groupe reste partiel. |
| Cycle actif | Garder les places et la durée du groupe. Traiter les suivants au prochain embarquement et libérer chaque place une fois à la sortie. |
| Chantier arrivé à échéance pendant l’embarquement | Fermer les nouvelles admissions, garder le délai du groupe et appliquer le niveau après sa sortie. |

Traiter les embarquements du pas courant avant d’évaluer la condition de départ. Ne pas redémarrer le délai à chaque image ni à chaque arrivée en file. Utiliser l’horloge de simulation pour l’attente et le cycle. Préserver le temps écoulé après pause et recharge. Vérifier la migration si la sauvegarde change. Le service individuel en caisse garde son propre temps. Les équipements continus ou les services sans départ collectif conservent leur cadence.

## Afficher le temps utile

- Pendant l’encaissement, placer une petite jauge **au-dessus du personnage effectivement servi**, une par poste actif. La retirer au paiement ou à l’annulation.
- Pendant le tour, afficher une petite jauge **au-dessus du manège** du début à la fin du cycle. Masquer celle du tour pendant le chargement. Suivre la progression réelle, y compris après un changement de vitesse. Aucun second minuteur lié à la fréquence du rendu.
- Réutiliser le cadran circulaire `ServiceDial` du [HUD Unity](../../../../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park/ParkHud.cs) pour chaque temporisation dans le monde. Reprendre le diamètre de 20 unités, l’ombre douce, le fin cercle ivoire, le fond bleu nuit, le secteur doré qui progresse depuis midi dans le sens horaire et le moyeu clair de Snowlift. Refuser les barres droites et les compteurs textuels. À distance, réduire puis masquer les cadrans devenus illisibles. Les réafficher à l’approche sans déplacer leur ancrage.
- Employer des repères projetés depuis le monde, sans texte explicatif. Borner la progression, préserver la lisibilité au zoom et masquer les indicateurs hors champ. Les jauges ne captent ni clic, ni molette, ni geste tactile. Libérer les indicateurs d’un groupe terminé ou d’un personnage réaffecté.

## Deux essais courts

1. Remplir la dernière place avant deux secondes. Vérifier le départ dans le même pas, la jauge de tour et sa disparition à la sortie.
2. Avec une capacité d’au moins trois, embarquer deux visiteurs à 0 puis 1,5 s. Vérifier l’absence de départ à 2 s et le départ au premier pas atteignant 3,5 s si personne d’autre ne monte. Contrôler la jauge du visiteur en caisse, la transition et la reprise avec le même identifiant.

Lorsque le manège évolue, rejouer aussi la fin de chantier pendant cette attente. Comparer le pas du départ partiel avec et sans rechargement. Le contrôle fait partie du [banc des cycles](../../../validation/premiere-partie/README.md#départ-des-manèges-et-cadrans).

Le pilote utilise la mission `cycles` du [plan d’équipe](../idle-game-factory/references/equipe.md). Transmettre à `qa-cycles` les instants, la capacité, les identifiants, les états et les captures correspondantes. Obtenir une preuve de simulation et une preuve visuelle distinctes.
