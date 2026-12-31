[Sommaire](../README.md) · [01 - Bus et guichets](../01-bus-et-guichets/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# A06 · Quand autoriser la commande suivante

**Prévention** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Commander un autre car pendant une visite, puis recommencer après le dernier retour. Tester aussi une commande passée pendant une navette ordinaire.

## Cause ou mécanisme

Le départ physique du véhicule et la fin de la visite sont deux événements distincts. Un état déduit du seul car présent confond les deux.

## Correction dans Snowlift

Conserver la demande en attente sur une navette, identifier le groupe, suivre ses participants jusqu’au retour et vider les compteurs lors de la prochaine commande. Ne retirer les retours que lorsque leur état le permet.

## À reprendre dans un autre jeu

Pour chaque lot, distinguer demandé, arrivé, en visite et terminé. Faire dépendre la clôture des membres du lot.

## Critère de vérification

Le second appel est refusé pendant la visite puis accepté après les 200 retours. Six séries totalisent 40 cars et 8 000 retours avec zéro visiteur restant à la clôture.

## Repères dans le code du ski

**Code concerné**  
`Bus.cs` · `BusRestore.cs` · `StationSimulation.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SimBusTests`

[A05 Le car paraît vide après six personnes](../01-bus-et-guichets/a05-le-car-parait-vide-apres-six-personnes.md) · [A07 Temps d’encaissement trop long](../01-bus-et-guichets/a07-temps-d-encaissement-trop-long.md)
