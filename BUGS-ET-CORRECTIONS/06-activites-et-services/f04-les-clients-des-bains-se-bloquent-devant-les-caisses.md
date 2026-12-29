[Sommaire](../README.md) · [06 - Activités et services](../06-activites-et-services/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# F04 · Les clients des bains se bloquent devant les caisses

**Blocage** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Remplir les bains, ouvrir les trois caisses puis libérer une seule place dans l’eau. Observer les clients qui quittent la double file.

## Cause ou mécanisme

Plusieurs personnes pouvaient se croiser en diagonale entre le fond de la file et les caisses. Les distances y sont réduites et une réservation déjà attribuée pouvait enfermer la sortie à gauche.

## Correction dans Snowlift

Remplir les postes dans l’ordre qui garde la sortie libre. Sérialiser la traversée, attendre l’arrivée au poste réservé et passer au-delà des derniers poteaux avant de tourner.

## À reprendre dans un autre jeu

Placer l’ordre d’attribution en fonction de la géométrie des sorties. Une place payante doit avoir un débouché réalisable.

## Critère de vérification

Saturer les trois postes en partant de la double file. Libérer les places une par une puis couper les arrivées. Contrôler que tous les clients finissent et qu’aucun n’est facturé deux fois.

## Repères dans le code du ski

**Code concerné**  
`Pool.cs` · `Activities.cs`

**Suites de tests à consulter**  
`PoolTests` · `Pool22Play` · `PoolPlay`

[F03 Les skis traversent le bout du rail](../06-activites-et-services/f03-les-skis-traversent-le-bout-du-rail.md) · [F05 Le visiteur entre dans le mur du vestiaire](../06-activites-et-services/f05-le-visiteur-entre-dans-le-mur-du-vestiaire.md)
