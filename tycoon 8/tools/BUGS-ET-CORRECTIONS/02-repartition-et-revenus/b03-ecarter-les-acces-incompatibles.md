[Sommaire](../README.md) · [02 - Répartition et revenus](../02-repartition-et-revenus/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# B03 · Écarter les accès incompatibles

**Prévention** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Alterner snowboardeurs, skieurs équipés et locataires. Fermer une piste pour damage ou modifier son accès pendant que des clients marchent vers elle.

## Cause ou mécanisme

Une activité achetée peut rester indisponible. Une place déjà promise au départ du village n’est pas encore visible à son comptoir.

## Correction dans Snowlift

Vérifier l’ouverture, le matériel, les travaux, la piste de réception et la capacité en comptant les approches déjà engagées. Conserver la préférence d’une nouvelle piste tant que la réservation n’a pas abouti.

## À reprendre dans un autre jeu

Centraliser les conditions de choix et réserver dès la décision. Éviter de consommer un tirage ou une préférence lorsqu’aucun trajet n’a été trouvé.

## Critère de vérification

Un snowboardeur ne prend ni le tapis, ni le fil neige, ni le téléski. Refuser une file pleine, puis l’accepter à sa réouverture. Surveiller les personnes en approche pendant une sauvegarde.

## Repères dans le code du ski

**Code concerné**  
`FirstRide.cs` · `Network.cs` · `SurfaceRide.cs` · `QueueWorks.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SurfaceTests` · `GroomingTests`

## Repère visuel

![Écarter les accès incompatibles](../images/suivi-76-tow-activity-ascent.jpg)

Capture de la version corrigée.

[B02 Un départ temporairement indisponible reste défavorisé](../02-repartition-et-revenus/b02-un-depart-temporairement-indisponible-reste-defavorise.md) · [B04 Une activité directe compte comme une fausse descente](../02-repartition-et-revenus/b04-une-activite-directe-compte-comme-une-fausse-descente.md)
