[Sommaire](../README.md) · [06 - Activités et services](../06-activites-et-services/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# F02 · La caisse de gauche bloque la sortie du snowpark

**Blocage** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Ouvrir les deux comptoirs. Faire repartir un client pendant qu’un autre avance depuis le bout de la file vers le comptoir de gauche.

## Cause ou mécanisme

Le couloir du client servi et celui du client entrant se superposaient. Une caisse libre ne garantissait pas une voie libre devant elle.

## Correction dans Snowlift

Décaler l’attribution de la caisse qui condamnerait le couloir. Laisser sortir le client déjà engagé et vérifier que le sas du tapis est libre. Appliquer le même contrôle aux croisements de la luge.

## À reprendre dans un autre jeu

Pour un guichet donnant sur une voie unique, réserver la zone de dégagement autant que le poste de travail.

## Critère de vérification

Alterner les comptoirs et répéter avec les files pleines. Vérifier les deux sens, le changement de rang et le départ du dernier client à la fermeture.

## Repères dans le code du ski

**Code concerné**  
`Activities.cs` · `QueueWorks.cs`

**Suites de tests à consulter**  
`ActivityTests` · `ActivityEnduranceTests`

## Repère visuel

![La caisse de gauche bloque la sortie du snowpark](../images/suivi-70-snowpark-activity-waiting.jpg)

Capture de la version corrigée.

[F01 La sortie de luge bloque le restaurant](../06-activites-et-services/f01-la-sortie-de-luge-bloque-le-restaurant.md) · [F03 Les skis traversent le bout du rail](../06-activites-et-services/f03-les-skis-traversent-le-bout-du-rail.md)
