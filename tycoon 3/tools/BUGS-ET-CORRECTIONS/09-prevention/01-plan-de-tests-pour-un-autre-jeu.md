# Plan de tests réutilisable pour une simulation de gestion

[Sommaire](../README.md)

## Commencer par les flux

Sur une feuille, représenter le trajet par des états observables. Une personne peut arriver, patienter, acheter, réserver, se déplacer, utiliser un service, restituer un objet puis repartir. Ajouter les raccourcis et les interruptions possibles. Pour chaque changement d’état, noter ce que la personne réserve, consomme, libère et paie.

Dans un parc, le car devient une vague d’entrée. Dans un hôtel, il peut s’agir d’un groupe qui attend des chambres. Au restaurant, les tables remplacent les casiers. Les contrôles ci-dessous restent les mêmes lorsque les noms et les dimensions changent.

## Contrats à vérifier automatiquement

| Règle | Mesure | Signal d’échec |
|---|---|---|
| Conserver les visiteurs | Ensemble des identifiants créés, présents et sortis | Un identifiant disparaît, revient deux fois ou est simultanément dans deux états |
| Éviter les doubles débits | Identifiant du visiteur, service et numéro de prestation | Une première vente est créditée deux fois ou un passage inclus génère une recette |
| Conserver le matériel | Disponible + réservé + prêté + en remise en état | La somme diffère du stock réel ou une même paire appartient à deux personnes |
| Contrôler une capacité | Occupés + réservations valides | Le total dépasse le nombre de places utilisables |
| Vérifier le progrès | Dernier mouvement et dernier changement d’état par individu | Une personne reste bloquée alors que le reste du parc tourne |
| Répartir les arrivées | Première destination par identifiant éligible | Un site utilisable ne reçoit jamais de client ou une voie fermée est sélectionnée |
| Protéger les croisements | Corps, accessoires, distance minimale et durée consécutive | Un obstacle fixe est traversé ou deux corps restent superposés |
| Garantir la reprise | Compteurs, rangs, soldes et réservations avant et après lecture | Un rang ou un droit change, le paiement se répète, la cible de la caméra disparaît |
| Finir le service | Arrivées coupées après le dernier lot | Un siège, une file, un véhicule, une paire ou un visiteur reste engagé sans raison prévue |

Des règles métier peuvent justifier une exception. Par exemple, un billet valable pour plusieurs tours se contrôle par visite et une location renouvelable par contrat.

## Scénarios à rejouer dans l’ordre

1. **Partie neuve.** Une seule entrée et une activité. Relever le premier client, la première vente, le premier départ et le dernier retour. Ajouter une deuxième origine de clients.
2. **Arrivée massive.** Comparer un visiteur seul, un lot inférieur à la capacité du quai, la capacité exacte, une personne de plus puis un lot dix fois supérieur. Répéter alors qu’une navette occupe le quai.
3. **Stock saturé.** Occuper toutes les places disponibles, envoyer un client autonome et un client qui doit louer. Rendre un seul objet pendant que deux clients le demandent. Suivre la réservation jusqu’au retour.
4. **Répartition.** Tout ouvrir puis fermer successivement un départ, une piste de réception et une caisse. Réouvrir en milieu de lot. Comparer les visiteurs éligibles, les affectations et les premiers trajets réellement parcourus.
5. **Vitesses croisées.** Tester la vitesse minimale avec la capacité maximale, puis l’inverse. Inclure les niveaux juste avant et juste après chaque palier de places, de portes ou de forme de file.
6. **Travaux pendant une visite.** Déclencher une modification quand une personne entre, quand le dernier rang est plein et quand un client sort. Recharger au milieu de la transition, puis exiger une évacuation complète.
7. **Ressource commune.** Produire plusieurs demandes concurrentes de nettoyage, de réparation ou de damage. Faire arriver une nouvelle demande pendant qu’une ancienne attend. Vérifier la priorité et la reprise.
8. **Reprise et migration.** Photographier l’état logique pendant le débarquement, au guichet, pendant la montée, pendant la restitution et à l’ultime retour. Tester une copie d’une ancienne version, une partie incompatible et une copie de secours.
9. **Épreuve longue.** Faire varier la graine, les niveaux et les moyens d’arrivée. Dépasser le temps du plus ancien blocage connu. Couper ensuite les arrivées et vérifier que les demandes finissent.
10. **Paquet distribué.** Extraire le ZIP dans un chemin neuf avec espaces et accents. Lancer l’exécutable sur un profil isolé. Utiliser les commandes du jeu, fermer normalement, rouvrir, comparer le solde et les deux profils. Vérifier l’image au premier plan quand celui-ci est disponible.

## À enregistrer pour retrouver un problème

Un relevé par individu doit identifier la version du jeu, le scénario, la graine, le pas de simulation, le groupe, le visiteur, son état, sa position, sa destination, le segment, la personne ou la ressource attendue et le dernier instant de progrès. Ajouter le matériel, le poste, le siège, la réservation et l’événement comptable quand ils existent.

Quand une attente se prolonge, suivre le lien vers la personne qui bloque. Si la chaîne revient au premier individu, relever la boucle complète. Examiner le premier point où l’attente aurait pu être prise en dehors du passage. Enregistrer un cas court à rejouer avant de corriger.

## Vérification de la géométrie

- Éprouver le sol, le volume du corps, les objets portés et les éléments mobiles séparément. Éviter de déduire une collision d’une simple superposition dans la caméra.
- Échantillonner le segment entier en fonction de la vitesse maximale et du plus petit obstacle utile. À chaque pas, vérifier le début et la fin de la traversée. Pour un élément très rapide, vérifier aussi le volume balayé.
- Pour chaque rencontre, noter la distance minimale et le nombre de relevés consécutifs. Conserver la paire d’identifiants et une image à l’instant du rapprochement.
- Les 29 cm, les 10 relevés par seconde et le rayon de 18,5 cm utilisés ici appartiennent à Snowlift. Recalculer les seuils pour une autre échelle ou d’autres corps.

## Comparer deux versions

Garder le même scénario, les mêmes achats, les mêmes entrées et les mêmes points de mesure. Mesurer séparément la durée de vente, l’attente avant la caisse, la durée de la visite et le temps avant le dernier retour. Une vente 1,5 fois plus rapide dure deux tiers de sa durée initiale. La totalité de la visite dépend également des autres services.

Comparer l’ancien et le nouveau comportement avec une résolution identique. Un relevé toutes les minutes ne date pas la dernière vente à la seconde. Déclencher aussi un relevé lors des changements importants. Une simulation accélérée vérifie la logique. La fluidité et la stabilité du lecteur nécessitent leur propre essai en temps réel.

## Conditions pratiques de livraison

- [ ] Le cas initial échoue sur la base de comparaison ou sa non-reproduction est indiquée.
- [ ] Le test qui couvre la correction réussit et son résultat est archivé.
- [ ] Les identifiants, paiements et ressources concordent en fin de vague.
- [ ] Les blocages individuels et la vidange du site ont été contrôlés.
- [ ] Les profils de test utilisent un dossier isolé. Les copies temporaires sont retirées après la validation.
- [ ] Les limites restantes et les modifications d’équilibrage sont documentées.
- [ ] Le contenu du paquet extrait correspond à la livraison, sans profil personnel ni cache d’éditeur.
- [ ] Le jeu s’ouvre, se ferme et retrouve ses profils. Le son des essais est maîtrisé sans couper les applications à préserver.
