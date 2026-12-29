[Sommaire](../README.md) · [03 - Files et croisements](../03-files-et-croisements/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# C05 · Une file d’activité occupe le chemin des passants

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Remplir les dernières places d’une attraction. Envoyer un nouveau client pendant qu’un autre attend, puis faire sortir les clients du comptoir.

## Cause ou mécanisme

Les activités annexes ne reprenaient pas toutes les protections des files de forfait. Le client arrivé en dernier rejoignait le précédent avant qu’il ait avancé.

## Correction dans Snowlift

Conserver le rang des marcheurs et tester la place réellement dégagée dans le couloir et le sas. Contrôler aussi les personnes à l’approche et à la sortie du service.

## À reprendre dans un autre jeu

Distinguer la place logique dans une file du droit physique d’avancer. Les deux conditions sont nécessaires.

## Critère de vérification

Observer la dernière marque avec une file vide puis complète et refaire l’essai sur les niveaux qui changent son sens. La file doit se vider sans emprisonner les autres flux.

## Repères dans le code du ski

**Code concerné**  
`Activities.cs` · `SurfaceRide.cs` · `SorbiersRide.cs` · `Visitors.cs`

**Suites de tests à consulter**  
`ActivityEnduranceTests` · `SurfaceTests`

[C04 Un chantier déplace un visiteur en pleine marche](../03-files-et-croisements/c04-un-chantier-deplace-un-visiteur-en-pleine-marche.md) · [C06 Des trajets se croisent deux fois dans le village](../03-files-et-croisements/c06-des-trajets-se-croisent-deux-fois-dans-le-village.md)
