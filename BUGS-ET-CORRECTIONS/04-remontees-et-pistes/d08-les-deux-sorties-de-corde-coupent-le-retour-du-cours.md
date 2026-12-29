[Sommaire](../README.md) · [04 - Remontées et pistes](../04-remontees-et-pistes/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# D08 · Les deux sorties de corde coupent le retour du cours

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Faire arriver deux usagers du fil neige et un élève au même point. Suivre la sortie de droite, le premier virage et la descente du jardin.

## Cause ou mécanisme

Les deux sorties rejoignaient le premier virage par des côtés incompatibles. Un arrêt sur le point commun pouvait empêcher les autres de le quitter.

## Correction dans Snowlift

Déplacer la jonction à l’aplomb de la seconde sortie, décalée de 1,70 m. Attendre en amont. Séparer les retours du jardin et maintenir des couloirs distincts pour les cours.

## À reprendre dans un autre jeu

Faire prendre la priorité avant le point commun. La zone de fusion sert au mouvement et doit rester libre à l’arrêt.

## Critère de vérification

Observer les deux sorties et l’élève en même temps, avec un groupe complet. Vérifier la descente, le retour en classe et la libération du sommet.

## Repères dans le code du ski

**Code concerné**  
`SurfaceRide.cs` · `SurfaceLine.cs` · `SurfaceSnow.cs` · `Lessons.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `LessonTests` · `LessonPlay`

[D07 Les arrivées s’empilent au sommet du téléski](../04-remontees-et-pistes/d07-les-arrivees-s-empilent-au-sommet-du-teleski.md) · [D09 La dameuse ou un skieur bloque la traversée](../04-remontees-et-pistes/d09-la-dameuse-ou-un-skieur-bloque-la-traversee.md)
