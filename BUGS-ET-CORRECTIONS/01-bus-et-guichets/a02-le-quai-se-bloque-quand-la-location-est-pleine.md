[Sommaire](../README.md) · [01 - Bus et guichets](../01-bus-et-guichets/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# A02 · Le quai se bloque quand la location est pleine

**Blocage** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Saturer les casiers, présenter un passager sans équipement devant plusieurs personnes déjà équipées et laisser une caisse libre.

## Cause ou mécanisme

Le premier client ne pouvait pas avancer. Un ordre strict entre des clients qui n’avaient pas besoin de la même ressource immobilisait les autres.

## Correction dans Snowlift

Garder deux ordres d’arrivée stables selon le besoin de location. Libérer d’abord une personne équipée si la location est indisponible. Maintenir le rang de ceux qui attendent des skis.

## À reprendre dans un autre jeu

Dans une file qui alimente des services différents, distinguer les conditions d’admission et conserver l’ordre au sein de chaque groupe.

## Critère de vérification

Remplir puis libérer le stock. Les visiteurs autonomes doivent passer et le premier en attente de location doit reprendre sa place. Sur le car complet, 100 prêts seulement pour 200 visiteurs.

## Repères dans le code du ski

**Code concerné**  
`Bus.cs` · `Parking.cs` · `Visitors.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SimEquipmentTests`

[A01 Le car attend les guichets](../01-bus-et-guichets/a01-le-car-attend-les-guichets.md) · [A03 Éviter de promettre deux fois la dernière place](../01-bus-et-guichets/a03-eviter-de-promettre-deux-fois-la-derniere-place.md)
