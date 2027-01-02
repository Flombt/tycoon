[Sommaire](../README.md) · [01 - Bus et guichets](../01-bus-et-guichets/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# A01 · Le car attend les guichets

**Blocage** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Appeler 200 personnes avec un véhicule devant le car et les caisses déjà occupées. Suivre le nombre de personnes encore à bord.

## Cause ou mécanisme

Le quai ordinaire était limité à 12. Quand il se remplissait, la dépose spéciale attendait que la file de vente libère une place. Une interruption de vente immobilisait donc aussi le véhicule.

## Correction dans Snowlift

Séparer la descente, l’accueil sous l’abri et la sortie vers le quai. Faire descendre une personne tous les 12 pas à 30 Hz puis limiter le nombre de marcheurs en sortie. Sous le toit, le passager existe toujours, sans occuper un rang de guichet.

## À reprendre dans un autre jeu

Pour une arrivée massive, distinguer la capacité de déchargement du débit de la prochaine opération. Conserver un état explicite pour les personnes en attente.

## Critère de vérification

Station au maximum, le dernier passager est au sol à 1 min 42 contre 18 min 27 dans la comparaison Unity. Contrôler 200 identifiants distincts et 79,6 s entre premier et dernier débarquement.

## Repères dans le code du ski

**Code concerné**  
`Bus.cs` · `BusLayout.cs` · `Actors.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SimBusTests`

## Repère visuel

![Le car attend les guichets](../images/bus-35.jpg)

Capture de la version corrigée.

[A02 Le quai se bloque quand la location est pleine](../01-bus-et-guichets/a02-le-quai-se-bloque-quand-la-location-est-pleine.md)
