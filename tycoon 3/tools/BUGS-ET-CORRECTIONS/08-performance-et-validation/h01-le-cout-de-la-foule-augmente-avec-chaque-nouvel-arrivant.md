[Sommaire](../README.md) · [08 - Performance et validation](../08-performance-et-validation/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# H01 · Le coût de la foule augmente avec chaque nouvel arrivant

**Performance** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Comparer une station peu occupée au pic d’un car, avec voitures et services actifs. Mesurer séparément le pas de simulation et le rendu.

## Cause ou mécanisme

Rechercher tous les autres visiteurs pour chaque marcheur multiplie les comparaisons entre personnes éloignées. Certains totaux du car étaient également recalculés trop souvent.

## Correction dans Snowlift

Indexer les marcheurs dans des cellules spatiales une fois par pas et consulter le voisinage utile dans un ordre stable. Garder les contrôles qui dépendent d’un tronçon entier. Maintenir les compteurs du car et les reconstruire à la reprise.

## À reprendre dans un autre jeu

Optimiser le nombre d’agents examinés avant de baisser la fréquence de simulation. Conserver les contrôles globaux qui ne sont pas strictement locaux.

## Critère de vérification

Tester les limites de cellule, la stabilité de l’ordre et la reprise. Le banc de cars a atteint 373 visiteurs simultanés. Il ne s’agit pas d’une mesure de fréquence d’images ni d’une garantie de performance sur un autre PC.

## Repères dans le code du ski

**Code concerné**  
`Visitors.cs` · `StationSimulation.cs` · `Bus.cs` · `BusRestore.cs`

**Suites de tests à consulter**  
`SimHighSaturationTests` · `SimHighReplayTests` · `GroupArrivalTests`

[H02 Distinguer un blocage de simulation d’un plantage Windows](../08-performance-et-validation/h02-distinguer-un-blocage-de-simulation-d-un-plantage-windows.md)
