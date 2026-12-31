[Sommaire](../README.md) · [05 - Décor et véhicules](../05-decor-et-vehicules/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# E01 · Le trajet du quai mord sur l’abri ou le filet

**Visuel** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Suivre les pieds depuis la porte du car jusqu’à l’abri puis le retour par le nord, avec le mobilier et la Noire ouverts.

## Cause ou mécanisme

Un déplacement en ligne droite ignorait le montant vitré et le banc. Le filet et les jalons de la Noire réduisaient la largeur de l’allée de retour dans le virage du car.

## Correction dans Snowlift

Entrer par la face ouverte au sud et dissocier les trajets de sortie et de retour. Reculer progressivement la protection avec ses supports dans les secteurs 4 et 5 de la Noire. Régénérer les deux maillages concernés.

## À reprendre dans un autre jeu

Tester un virage dans les deux sens avec les accessoires en main. Si la route est bonne et que l’espace est insuffisant, déplacer ensemble la clôture et ses appuis.

## Critère de vérification

Contrôler la porte, le coin du banc, le montant de l’abri et le filet à l’ouest. Comparer les trajectoires aux triangles visibles puis surveiller l’espacement des 200 à 10 Hz.

## Repères dans le code du ski

**Code concerné**  
`BusLayout.cs` · `Bus.cs` · `CourseBoundary.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `Terrain25Tests`

## Repère visuel

![Le trajet du quai mord sur l’abri ou le filet](../images/bus-35.jpg)

Capture de la version corrigée.

[E02 Les skis frôlent un lampadaire au passage piéton](../05-decor-et-vehicules/e02-les-skis-frolent-un-lampadaire-au-passage-pieton.md)
