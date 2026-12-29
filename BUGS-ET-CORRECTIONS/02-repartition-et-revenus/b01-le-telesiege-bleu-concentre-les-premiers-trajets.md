[Sommaire](../README.md) · [02 - Répartition et revenus](../02-repartition-et-revenus/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# B01 · Le télésiège bleu concentre les premiers trajets

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Ouvrir tout le domaine, commander un car et compter la première destination de chaque passager, avant ses éventuelles activités suivantes.

## Cause ou mécanisme

L’ancienne décision sélectionnait une piste du réseau principal. Les activités accessibles seulement après la descente n’entraient jamais dans le choix initial.

## Correction dans Snowlift

Construire une liste de huit départs depuis le village. La cabine violette, le tapis, le fil neige, le téléski, les Sorbiers, la luge et le snowpark rejoignent le turquoise. L’orange reste une correspondance.

## À reprendre dans un autre jeu

Distinguer les points d’entrée de la carte des correspondances. Tester le premier choix par personne, car le total de toutes les visites masque les détours.

## Critère de vérification

Sous Windows le premier départ a accueilli 25 personnes sur six sites, 24 au téléski et 26 aux Sorbiers. Vérifier qu’aucune remontée préalable ne figure dans le trajet des visiteurs directs.

## Repères dans le code du ski

**Code concerné**  
`FirstRide.cs` · `Network.cs` · `Visitors.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SimHighNetworkTests`

## Repère visuel

![Le télésiège bleu concentre les premiers trajets](../images/suivi-72-violet-liftqueue-approach.jpg)

Capture de la version corrigée.

[B02 Un départ temporairement indisponible reste défavorisé](../02-repartition-et-revenus/b02-un-depart-temporairement-indisponible-reste-defavorise.md)
