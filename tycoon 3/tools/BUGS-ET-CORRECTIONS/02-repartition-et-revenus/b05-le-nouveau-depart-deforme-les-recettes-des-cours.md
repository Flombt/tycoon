[Sommaire](../README.md) · [02 - Répartition et revenus](../02-repartition-et-revenus/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# B05 · Le nouveau départ déforme les recettes des cours

**Réglage** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Comparer à fréquentation comparable la part de clients des cours avant et après l’accès direct au fil neige. Contrôler aussi les élèves de l’École.

## Cause ou mécanisme

Le fil neige amène désormais des débutants sans passage préalable par le siège. Le même taux d’inscription produit davantage d’élèves sur ce trajet.

## Correction dans Snowlift

Autoriser le cours à partir des bonnes arrivées et éviter une nouvelle inscription du même élève. La base du tirage passe de 40 % à 30 % pour le fil neige. Les bonus de capacité et de moniteurs restent en place.

## À reprendre dans un autre jeu

Quand un trajet change, recalculer la fréquentation des services en aval avant de modifier les prix. Isoler les effets par origine du visiteur.

## Critère de vérification

Rejouer les cours avec et sans accès direct, contrôler effectif, recette et sortie du dernier élève. Ce changement est un choix d’équilibrage à réévaluer pour un autre jeu.

## Repères dans le code du ski

**Code concerné**  
`Lessons.cs` · `FirstRide.cs`

**Suites de tests à consulter**  
`LessonTests` · `LessonPlay` · `SimEconomy20Tests`

[B04 Une activité directe compte comme une fausse descente](../02-repartition-et-revenus/b04-une-activite-directe-compte-comme-une-fausse-descente.md)
