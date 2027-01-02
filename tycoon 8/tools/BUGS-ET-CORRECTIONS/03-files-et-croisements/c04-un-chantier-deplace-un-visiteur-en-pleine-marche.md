[Sommaire](../README.md) · [03 - Files et croisements](../03-files-et-croisements/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# C04 · Un chantier déplace un visiteur en pleine marche

**Blocage** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Agrandir ou inverser le serpentin d’une file pendant que des personnages sont déjà sur son ancien accès. Sauvegarder puis reprendre pendant le chantier.

## Cause ou mécanisme

L’ancien et le nouveau tracé n’avaient ni la même longueur ni la même entrée. Réutiliser directement l’indice courant sur la nouvelle route pouvait produire un saut de plusieurs mètres, jusqu’à environ 21 m dans les essais.

## Correction dans Snowlift

Conserver l’ancien itinéraire pour les personnes engagées. Faire patienter les nouveaux à une bifurcation commune puis raccorder la suite du chemin. Attendre la libération de l’ancien accès avant de le remplacer.

## À reprendre dans un autre jeu

Ne jamais projeter automatiquement le même numéro de segment sur deux itinéraires de géométrie différente. Prévoir un point commun et une phase de transition.

## Critère de vérification

40 scénarios de 46 commandes pendant les parcours, avec restauration toutes les dix secondes. Surveiller les déplacements d’au moins un mètre en un pas hors montée et exiger que tout le monde sorte.

## Repères dans le code du ski

**Code concerné**  
`QueueWorks.cs` · `Activities.cs` · `SurfaceRide.cs` · `SorbiersRide.cs` · `FirstRide.cs`

**Suites de tests à consulter**  
`SurfaceTests` · `ActivityTests` · `SorbiersTests`

[C03 La sortie ouest des guichets coupe le retour au car](../03-files-et-croisements/c03-la-sortie-ouest-des-guichets-coupe-le-retour-au-car.md) · [C05 Une file d’activité occupe le chemin des passants](../03-files-et-croisements/c05-une-file-d-activite-occupe-le-chemin-des-passants.md)
