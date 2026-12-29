[Sommaire](../README.md) · [03 - Files et croisements](../03-files-et-croisements/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# C06 · Des trajets se croisent deux fois dans le village

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Faire partir un visiteur équipé vers le jardin, un locataire vers l’ouest et un client du snowpark vers le bus ou les bains.

## Cause ou mécanisme

Plusieurs chemins empruntaient une même rangée à contresens. La sortie du snowpark, déjà à l’ouest, pouvait retraverser les cinq guichets avant de revenir.

## Correction dans Snowlift

Distinguer l’origine, la destination et le côté de sortie. Utiliser une allée est différente du retour. Conserver la sortie ouest du snowpark comme point de départ de la suite du parcours.

## À reprendre dans un autre jeu

Construire les itinéraires depuis le point où le visiteur se trouve réellement. Une activité ne doit pas obliger à repasser par un centre fictif.

## Critère de vérification

Comparer le trajet complet avec et sans location. Vérifier que le retour ouest ne fait pas deux traversées du parvis et qu’une bifurcation reste accessible après le chargement.

## Repères dans le code du ski

**Code concerné**  
`FirstRide.cs` · `Activities.cs` · `Network.cs` · `Pool.cs` · `Restaurant.cs`

**Suites de tests à consulter**  
`ActivityEnduranceTests` · `GroupArrivalTests`

## Repère visuel

![Des trajets se croisent deux fois dans le village](../images/suivi-70-snowpark-activity-waiting.jpg)

Capture de la version corrigée.

[C05 Une file d’activité occupe le chemin des passants](../03-files-et-croisements/c05-une-file-d-activite-occupe-le-chemin-des-passants.md)
