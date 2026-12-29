[Sommaire](../README.md) · [01 - Bus et guichets](../01-bus-et-guichets/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# A04 · Les voitures attendent derrière tout le car

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Lancer un groupe de 200 puis garer plusieurs voitures après lui. Observer si leurs clients réussissent à se présenter au guichet.

## Cause ou mécanisme

Le rang lié à l’identifiant favorisait tout un lot au détriment de la source suivante. Inverser mécaniquement la priorité aurait bloqué le car.

## Correction dans Snowlift

Quand les deux sources sont prêtes, laisser passer les voitures après cinq admissions du car avec un seul guichet ou après deux avec plusieurs guichets. La priorité disponible est réutilisable quand l’autre côté est vide.

## À reprendre dans un autre jeu

Arbitrer entre sources à capacité partagée. Mesurer séparément le délai de la voiture et celui du lot.

## Critère de vérification

Le test vérifie qu’une voiture a été servie dans les 120 premières secondes et que les 200 passagers reviennent. Mesurer aussi la durée totale sur une petite station, qui peut augmenter.

## Repères dans le code du ski

**Code concerné**  
`Bus.cs` · `Parking.cs` · `BusRestore.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SimParking23Tests`

[A03 Éviter de promettre deux fois la dernière place](../01-bus-et-guichets/a03-eviter-de-promettre-deux-fois-la-derniere-place.md) · [A05 Le car paraît vide après six personnes](../01-bus-et-guichets/a05-le-car-parait-vide-apres-six-personnes.md)
