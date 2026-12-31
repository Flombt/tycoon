[Sommaire](../README.md) · [08 - Performance et validation](../08-performance-et-validation/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# H03 · Des piétons se frôlent encore très brièvement

**Limite** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Lancer un groupe à pleine charge. Comparer les paires de positions à 10 Hz pendant 20 minutes, avec fermeture des arrivées à la douzième minute. Exclure les descentes principales et les personnes embarquées.

## Cause ou mécanisme

Plusieurs routes piétonnes partagent encore des intersections. La distance entre les axes des visiteurs ne mesure ni la pose exacte ni le volume des skis.

## Correction dans Snowlift

Les corrections des virages, des files et des retours ont supprimé les longues superpositions de l’essai. Il reste 135 relevés sous 29 cm concernant 99 paires. Le plus long rapprochement dure trois relevés consécutifs.

## À reprendre dans un autre jeu

Distinguer le nombre de relevés, les paires concernées et la durée consécutive. Ne pas ajouter un arrêt d’urgence général à chaque proximité, ce qui peut recréer une attente circulaire.

## Critère de vérification

Reprendre les mêmes paramètres et conserver les coordonnées des cas les plus longs. Exiger zéro rapprochement sous le seuil dans les zones spécifiquement protégées du test de groupe. Ailleurs, comparer la durée et inspecter la pose.

## Repères dans le code du ski

**Code concerné**  
`Activities.cs` · `Visitors.cs` · `SurfaceRide.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SimHighSaturationTests`

[H02 Distinguer un blocage de simulation d’un plantage Windows](../08-performance-et-validation/h02-distinguer-un-blocage-de-simulation-d-un-plantage-windows.md) · [H04 Une capture fixe fait croire à une collision](../08-performance-et-validation/h04-une-capture-fixe-fait-croire-a-une-collision.md)
