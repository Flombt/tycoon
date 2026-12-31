[Sommaire](../README.md) · [05 - Décor et véhicules](../05-decor-et-vehicules/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# E05 · Un raccourci traverse les filets du jardin

**Visuel** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Suivre le cours de ski et le passage des engins au col près du fil neige. Examiner les niveaux où le serpentin et la largeur du tapis changent.

## Cause ou mécanisme

Une interpolation entre deux points libres passait à travers l’extrémité du filet ou le renvoi de la ligne. Le dévers modifiait aussi les appuis.

## Correction dans Snowlift

Ajouter les points de contournement du col et de la poulie. Aligner la marche sur la hauteur réelle du terrain et séparer les deux descentes dans le jardin.

## À reprendre dans un autre jeu

Contrôler chaque segment sur sa longueur, en particulier après un changement de niveau qui déplace les limites. Échantillonner le sol au point de contact.

## Critère de vérification

Contrôler les entrées de niveau 1 et de niveau 5, le retour de classe, les passages de dameuse et les deux couloirs du jardin.

## Repères dans le code du ski

**Code concerné**  
`SnowNetwork.cs` · `Lessons.cs` · `SurfaceRide.cs` · `SurfaceSnow.cs` · `SurfaceLine.cs`

**Suites de tests à consulter**  
`SnowNetworkTests` · `SurfaceClearanceTests` · `LessonPlay`

[E04 Le nez de la cabine rouge s’enfonce dans le relief](../05-decor-et-vehicules/e04-le-nez-de-la-cabine-rouge-s-enfonce-dans-le-relief.md)
