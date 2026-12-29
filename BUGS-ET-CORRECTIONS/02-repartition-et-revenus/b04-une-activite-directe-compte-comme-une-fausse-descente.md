[Sommaire](../README.md) · [02 - Répartition et revenus](../02-repartition-et-revenus/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# B04 · Une activité directe compte comme une fausse descente

**Régression corrigée** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Faire commencer la visite par le tapis ou la luge puis déjeuner et rendre le matériel. Comparer les mouvements de caisse avec le journal du visiteur.

## Cause ou mécanisme

Le code historique supposait une remontée principale et une descente avant les activités annexes. Une piste de retour utilisée comme repère pouvait être interprétée comme une piste parcourue.

## Correction dans Snowlift

Marquer le premier départ direct séparément et utiliser une remontée principale égale à −1. L’activité valide sa propre prestation, puis rejoint le retour commun. Comptabiliser les visites directes sans ajouter de descente fictive.

## À reprendre dans un autre jeu

Distinguer la destination, le trajet technique et l’événement facturable. Partager la fin de visite sans simuler les étapes sautées.

## Critère de vérification

Contrôler les 200 identifiants, les tickets et les retours une seule fois. Avant et après le premier manège, vérifier que les compteurs des pistes non parcourues n’ont pas augmenté.

## Repères dans le code du ski

**Code concerné**  
`FirstRide.cs` · `Activities.cs` · `Network.cs` · `SurfaceRide.cs` · `SorbiersRide.cs` · `Actors.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `ActivityTests` · `SimEconomyTests`

## Repère visuel

![Une activité directe compte comme une fausse descente](../images/suivi-75-carpet-activity-ascent.jpg)

Capture de la version corrigée.

[B03 Écarter les accès incompatibles](../02-repartition-et-revenus/b03-ecarter-les-acces-incompatibles.md) · [B05 Le nouveau départ déforme les recettes des cours](../02-repartition-et-revenus/b05-le-nouveau-depart-deforme-les-recettes-des-cours.md)
