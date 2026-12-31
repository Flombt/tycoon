[Sommaire](../README.md) · [01 - Bus et guichets](../01-bus-et-guichets/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# A03 · Éviter de promettre deux fois la dernière place

**Prévention** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Laisser une seule place au chalet. Faire arriver un client du parking pendant qu’un passager marche déjà vers la caisse.

## Cause ou mécanisme

Ne compter que les personnes physiquement en file ignore celles qui se dirigent vers elle. Deux décisions du même pas peuvent utiliser la même capacité.

## Correction dans Snowlift

Au début du pas, soustraire des places libres les visiteurs déjà engagés vers la location. Réduire ce solde dès l’autorisation d’entrer, y compris si un client vient du parking.

## À reprendre dans un autre jeu

Compter les places occupées et réservées. Libérer la réservation exactement une fois à la prise de place ou à l’annulation.

## Critère de vérification

Tester deux admissions au même instant pour une seule place. Vérifier ensuite que les retours libèrent tout le stock et qu’aucun prêt en double n’apparaît.

## Repères dans le code du ski

**Code concerné**  
`Bus.cs` · `Parking.cs` · `StationSimulation.cs`

**Suites de tests à consulter**  
`SimEquipmentTests` · `GroupArrivalTests`

[A02 Le quai se bloque quand la location est pleine](../01-bus-et-guichets/a02-le-quai-se-bloque-quand-la-location-est-pleine.md) · [A04 Les voitures attendent derrière tout le car](../01-bus-et-guichets/a04-les-voitures-attendent-derriere-tout-le-car.md)
