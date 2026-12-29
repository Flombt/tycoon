[Sommaire](../README.md) · [06 - Activités et services](../06-activites-et-services/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# F03 · Les skis traversent le bout du rail

**Visuel** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Suivre l’extrémité du premier rail du snowpark et la réception. Examiner les skis pendant la transition entre les deux points d’appui.

## Cause ou mécanisme

L’extrémité effective du rail dépasse le repère du modèle. La trajectoire commençait la descente avant que les skis aient franchi le rebord.

## Correction dans Snowlift

Relever les points de sortie du rail et retarder la transition vers la réception. Contourner les clôtures latéralement après la figure.

## À reprendre dans un autre jeu

Mesurer le bord réel du modèle importé, y compris les extrémités de l’équipement. Ne pas confondre pivot et limite du volume.

## Critère de vérification

Inspecter la pose à l’approche, au dernier appui et à la réception. Le contrôle des silhouettes doit compléter le balayage limité au buste.

## Repères dans le code du ski

**Code concerné**  
`Activities.cs`

**Suites de tests à consulter**  
`ActivityTests` · `StandsPlay`

[F02 La caisse de gauche bloque la sortie du snowpark](../06-activites-et-services/f02-la-caisse-de-gauche-bloque-la-sortie-du-snowpark.md) · [F04 Les clients des bains se bloquent devant les caisses](../06-activites-et-services/f04-les-clients-des-bains-se-bloquent-devant-les-caisses.md)
