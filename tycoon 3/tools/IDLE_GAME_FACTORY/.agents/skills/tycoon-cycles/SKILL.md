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

Traiter les embarquements du pas courant avant d’évaluer la condition de départ. Ne pas redémarrer le délai à chaque image ni à chaque arrivée en file. Utiliser l’horloge de simulation pour l’attente et le cycle. Préserver le temps écoulé après pause et recharge. Vérifier la migration si la sauvegarde change. Le service individuel en caisse garde son propre temps. Les équipements continus ou les services sans départ collectif conservent leur cadence.

## Places et sorties

Tester chaque palier avec une file saturée. Relever les places réellement atteintes avant le départ. Sélectionner les places proches suffisant à la file et desservir d’abord le fond de cette sélection. Préserver les numéros à la reprise. Avec une file courte, contrôler aussi le départ sans détour inutile. Deux personnes qui rejoignent une même allée au même instant doivent sortir en décalé, à vitesse de marche constante. Préserver l’ancien trajet jusqu’au dernier sortant pendant des travaux.

Dans `Fabrique/epreuves.json`, examiner le nombre de passagers, l’écart de position à la reprise, le délai de sortie et la durée maximale de rapprochement à moins de 34 cm. Distinguer une traversée brève et une marche superposée. Pour un support mobile, comparer la pose du voyageur à un repère de la pièce à l’aller, au point haut et au retour. Vérifier la vente unique, même si la partie est rechargée à l’instant du paiement.

Sur les départs collectifs, comparer le nombre de passagers au minimum entre les places et la file réellement disponible. Rejouer aussi une file de deux devant au moins trois sièges. Dans une pente immergée, examiner le trajet horizontal avant de décaler les sorties. Le recalage sur une marche sèche ne doit pas introduire de contremarche sous l’eau.

Pour les rotations et les élévations, la revue du lecteur remplit les niveaux extrêmes et compare les positions affichées à quatre instants du mouvement. Lire les six vues de charge quand le parc comporte trois manèges. Au premier niveau admissible, la vue supplémentaire `6-file-courte` isole trois visiteurs sur une copie de la configuration. Contrôler séparément les places physiques, les passagers attendus et les passagers embarqués. Le contrôle automatique porte sur le point d’appui du personnage. Relire le contact des pieds, les mains et les occlusions en mouvement.

## Afficher le temps utile

- Pendant l’encaissement, placer une petite jauge **au-dessus du personnage effectivement servi**, une par poste actif. La retirer au paiement ou à l’annulation.
- Pendant le tour, afficher une petite jauge **au-dessus du manège** du début à la fin du cycle. Masquer celle du tour pendant le chargement. Suivre la progression réelle, y compris après un changement de vitesse. Aucun second minuteur lié à la fréquence du rendu.
- Réutiliser le cadran circulaire `ServiceDial` du [HUD Unity](../../../../MOBILE_TYCOON_FRAMEWORK/Packages/com.flo.mobile-tycoon/Park/ParkHud.cs) pour chaque temporisation dans le monde. Reprendre le diamètre de 20 unités, l’ombre douce, le fin cercle ivoire, le fond bleu nuit, le secteur doré qui progresse depuis midi dans le sens horaire et le moyeu clair de Snowlift. Refuser les barres droites et les compteurs textuels. À distance, réduire puis masquer les cadrans devenus illisibles. Les réafficher à l’approche sans déplacer leur ancrage.
- Employer des repères projetés depuis le monde, sans texte explicatif. Borner la progression, préserver la lisibilité au zoom et masquer les indicateurs hors champ. Les jauges ne captent ni clic, ni molette, ni geste tactile. Libérer les indicateurs d’un groupe terminé ou d’un personnage réaffecté.
- Un chantier peut attendre le dernier voyageur ou une voiture après la durée prévue. Garder la jauge sous 100 % jusqu’à l’ouverture et indiquer la cause de l’attente dans la fiche. Vérifier le palier, le devis et la reprise avant et après le départ du dernier client.

## Trois essais courts

1. Remplir la dernière place avant deux secondes. Vérifier le départ dans le même pas, la jauge de tour et sa disparition à la sortie.
2. Avec une capacité d’au moins trois, embarquer deux visiteurs à 0 puis 1,5 s. Vérifier l’absence de départ à 2 s et le départ au premier pas atteignant 3,5 s si personne d’autre ne monte. Contrôler la jauge du visiteur en caisse, la transition et la reprise avec le même identifiant.
3. Aux niveaux 1 et 5, remplir la file puis vérifier que le premier départ emmène toutes les personnes présentes, dans la limite des places. Le contrôle `validation/premiere-partie/Cycles` rejoue ce cas.

Si le travail est réparti, le pilote utilise la mission `cycles` du [plan d’équipe](../idle-game-factory/references/equipe.md). Transmettre à `qa-cycles` les instants, la capacité, les identifiants, les états et les captures correspondantes. Obtenir une preuve de simulation et une preuve visuelle distinctes.

## Mesurer les sorties sans manquer un croisement

Le banc conserve les poses au pas et suit aussi le segment linéaire entre deux poses de chaque paire, jusqu’au retour sur l’allée. Dans `epreuves.json`, vérifier `sorties_interruptions` à zéro. Pour chaque palier, rapprocher `_superposition_s`, `_continu_s`, `_segments` et `_marge_continue_s` de `sorties_limite_s`. Le seuil temporel dérive de l’écart d’une rangée, de la vitesse de marche et de la fréquence de simulation. Une série trop longue à l’une des deux mesures suffit au refus.

`_croisements_entre_pas` compte les passages brefs qui échapperaient aux poses prises seules. Observer les plus faibles marges dans le lecteur. Le test porte sur les positions simulées à moins de 34 cm, avec un écart de hauteur d’un mètre au plus. Les gestes des personnages et l’épaisseur des accessoires restent à regarder dans la vue animée.

## Suivre le dernier occupant à l’écran

Le lecteur de revue monte une partie jetable, avance après l’échéance et lit la jauge rendue, le texte et le bouton dans la fiche. Pour l’installation, vérifier `3-travaux-installation.png` puis `3-travaux-sortie.png`. Même à zéro place occupée, le dernier client peut encore sortir. Le chantier reste à 99 %. Pour le parking, la revue provoque un arrêt de navette ou cherche une voiture qui retarde réellement le passage au niveau supérieur. Une extension immédiate sans navette ni voiture bloquante n’a pas de preuve d’attente.

Sur les captures `3-travaux-*-fin.png`, la barre mesure à nouveau le niveau courant divisé par le nombre de niveaux. L’essai fournit le prix du palier suivant et contrôle que l’amélioration redevient possible, sauf au maximum. Rapprocher ces vues des valeurs `travaux_*` de `revue.json` et du scénario de charge du banc. Le nombre de pas part du constat d’attente et non du début des travaux.

## Lire le personnel derrière les cadrans

Pour une entrée avec employés et postes de type `guichet`, examiner `5-guichet` à sa taille réelle, pendant une vente au dernier niveau. Le lecteur mesure les cadrans de cette entrée, à leur échelle d’affichage, et quatre repères par employé sur la pose rendue. Sous `masques du guichet`, la valeur de chaque poste additionne 1 pour la tête, 2 pour le torse, 4 pour la main gauche et 8 pour la droite lorsque le point projeté tombe sur le disque. Les postes suivent l’ordre des employés de la fiche. Le coin transparent et l’ombre ne comptent pas.

La position horizontale du cadran suit toujours le client servi. Le lecteur calcule le dégagement vertical d’après la rangée fixe des employés proches, pour que chaque geste ne déplace pas la jauge. Il déduit l’espace déjà libéré par la réduction du cadran et borne la montée à l’enveloppe réservée au contrôle des enseignes. Un bouton ou un autre cadran peut forcer le retour à l’ancrage initial. Vérifier ce cas près des bords de l’écran.

Exiger un paiement visible, tous les repères et un bilan cohérent. Un recouvrement signale où regarder. Zéro ne garantit ni que toute la silhouette est dégagée ni que le geste est lisible à un autre instant. Relire le visage et les mains sur la capture, puis comparer l’implantation des postes si la gêne est importante. Garder la jauge liée au client et conserver les résultats de la lecture indépendante.
