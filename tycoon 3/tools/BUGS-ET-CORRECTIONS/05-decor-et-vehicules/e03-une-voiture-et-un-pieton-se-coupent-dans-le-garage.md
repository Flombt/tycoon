[Sommaire](../README.md) · [05 - Décor et véhicules](../05-decor-et-vehicules/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# E03 · Une voiture et un piéton se coupent dans le garage

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Utiliser le parking souterrain avec des arrivées et des sorties simultanées. Observer la rampe et les deux sens de la galerie.

## Cause ou mécanisme

Les flux partageaient une intersection. Un test effectué au seul centre de la voiture détectait trop tard un piéton déjà engagé.

## Correction dans Snowlift

Définir une zone de traversée à la hauteur du sous-sol et une zone d’approche pour chaque sens de circulation. Retenir la voiture devant les passants engagés et empêcher de nouvelles entrées quand elle traverse.

## À reprendre dans un autre jeu

Définir un point d’arrêt et la longueur occupée pour chaque véhicule. Comparer aussi l’altitude afin de ne pas bloquer les passants de l’étage supérieur.

## Critère de vérification

Tester entrée, sortie, rampe vide et galerie pleine. Vérifier que les visiteurs rejoignent leur véhicule et que les places sont rendues en fin de vague.

## Repères dans le code du ski

**Code concerné**  
`GarageLayout.cs` · `Parking.cs` · `Visitors.cs`

**Suites de tests à consulter**  
`SimParkingContactTests` · `SimParking23Tests` · `SimFleet23Tests`

[E02 Les skis frôlent un lampadaire au passage piéton](../05-decor-et-vehicules/e02-les-skis-frolent-un-lampadaire-au-passage-pieton.md) · [E04 Le nez de la cabine rouge s’enfonce dans le relief](../05-decor-et-vehicules/e04-le-nez-de-la-cabine-rouge-s-enfonce-dans-le-relief.md)
