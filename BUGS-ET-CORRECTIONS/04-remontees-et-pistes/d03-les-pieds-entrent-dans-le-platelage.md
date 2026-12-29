[Sommaire](../README.md) · [04 - Remontées et pistes](../04-remontees-et-pistes/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# D03 · Les pieds entrent dans le platelage

**Visuel** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Suivre les chaussures et la planche avant, pendant et après le contrôle. Comparer un client équipé et un client de la location.

## Cause ou mécanisme

Le quai est plus haut que la neige d’environ 30,5 mm. Compenser seulement le rendu désaccordait la position du corps avec le suivi et les mesures de proximité.

## Correction dans Snowlift

Ajouter localement 32 mm au passage sur les lames pour les positions actuelle et précédente en file de remontée. Conserver la position de marche normale ailleurs.

## À reprendre dans un autre jeu

Appliquer la correction de hauteur une seule fois à l’endroit partagé par le personnage, la caméra et les mesures.

## Critère de vérification

Tester les trois lecteurs, une position dans la file et une autre à l’extérieur. Relancer le test de location après l’ajustement, car sa mesure des pieds a révélé cette régression.

## Repères dans le code du ski

**Code concerné**  
`Actors.cs` · `PassReader.cs` · `RiderMotion.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `RentalPlay`

## Repère visuel

![Les pieds entrent dans le platelage](../images/tourniquetcabine.jpg)

Capture de la version corrigée.

[D02 Le tourniquet heurte le client suivant](../04-remontees-et-pistes/d02-le-tourniquet-heurte-le-client-suivant.md) · [D04 Un siège passe vide ou prend un client trop tard](../04-remontees-et-pistes/d04-un-siege-passe-vide-ou-prend-un-client-trop-tard.md)
