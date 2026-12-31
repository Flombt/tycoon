[Sommaire](../README.md) · [06 - Activités et services](../06-activites-et-services/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# F06 · Le détour du restaurant renvoie les visiteurs vers le parking

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Faire déjeuner un personnage puis l’envoyer aux bains, à une activité ou à la restitution. Comparer le premier segment avec celui du retour au parking.

## Cause ou mécanisme

La décision de la prochaine halte intervenait après le trajet commun vers le parking. Certains clients devaient remonter à contre-courant dans la même allée.

## Correction dans Snowlift

Choisir la prochaine halte dès la bifurcation de la terrasse et reprendre le bon côté de l’allée. Conserver les priorités avant les traversées.

## À reprendre dans un autre jeu

Choisir le prochain service au dernier point commun des chemins possibles, avant le détour irréversible.

## Critère de vérification

Rejouer les trois capacités de terrasse, avec et sans bus, sur dix graines. Vérifier les repas, les recettes, les retours et la vidange du site.

## Repères dans le code du ski

**Code concerné**  
`Restaurant.cs` · `Activities.cs` · `Pool.cs`

**Suites de tests à consulter**  
`RestaurantTests` · `RestaurantEnduranceTests` · `RestaurantPlay`

[F05 Le visiteur entre dans le mur du vestiaire](../06-activites-et-services/f05-le-visiteur-entre-dans-le-mur-du-vestiaire.md) · [F07 La file des Sorbiers est prise du mauvais côté](../06-activites-et-services/f07-la-file-des-sorbiers-est-prise-du-mauvais-cote.md)
