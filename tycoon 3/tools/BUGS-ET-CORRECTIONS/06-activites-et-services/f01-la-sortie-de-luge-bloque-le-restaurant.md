[Sommaire](../README.md) · [06 - Activités et services](../06-activites-et-services/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# F01 · La sortie de luge bloque le restaurant

**Blocage** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Rejouer le test de quatre heures avec la graine 1148 et le niveau 2. Observer la jonction de la luge, de la Bleue et du restaurant après plusieurs heures simulées.

## Cause ou mécanisme

Dans la reproduction, 4468 attendait 4490 qui attendait 4502 qui attendait 4468. Le visiteur de retour s’immobilisait au milieu du dernier virage. L’attente a dépassé 357 secondes.

## Correction dans Snowlift

Décider de la priorité sur le bord de l’allée, au point précédant le virage. Une personne déjà engagée termine la traversée. Enregistrer qui la bloque pour détecter les attentes réciproques.

## À reprendre dans un autre jeu

Pour un blocage rare, journaliser l’identifiant du prochain agent attendu. Reconstituer la boucle de dépendances et déplacer la décision hors du carrefour.

## Critère de vérification

Le cas isolé qui échouait a réussi après correction. Les six scénarios de quatre heures ont été relancés. Vérifier la libération de la zone après fermeture des arrivées, en plus de la progression des ventes.

## Repères dans le code du ski

**Code concerné**  
`Activities.cs` · `Visitors.cs` · `Restaurant.cs`

**Suites de tests à consulter**  
`ActivityEnduranceTests` · `RestaurantEnduranceTests`

## Repère visuel

![La sortie de luge bloque le restaurant](../images/suivi-74-luge-activity-waiting.jpg)

Capture de la version corrigée.

[F02 La caisse de gauche bloque la sortie du snowpark](../06-activites-et-services/f02-la-caisse-de-gauche-bloque-la-sortie-du-snowpark.md)
