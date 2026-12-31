[Sommaire](../README.md) · [08 - Performance et validation](../08-performance-et-validation/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# H04 · Une capture fixe fait croire à une collision

**Méthode** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Superposer les positions des visiteurs aux triangles d’une seule image de référence. Observer les fauteuils, les battants et les tourniquets.

## Cause ou mécanisme

Une chaise occupée et un portillon fermé sur l’image de référence sont de faux positifs possibles. Un rendu masqué du lecteur peut aussi livrer une image noire malgré une simulation active.

## Correction dans Snowlift

Séparer le décor fixe, les contacts attendus et les objets animés. Projeter les arêtes des battants et des tourniquets à la pose de chaque passage. Examiner les captures de scène. Pour confirmer l’affichage final, contrôler aussi le lecteur quand il est visible au premier plan.

## À reprendre dans un autre jeu

Ne pas déclarer une collision de jeu à partir d’une projection 2D ou d’un objet animé figé. Consigner ce que la mesure ne couvre pas.

## Critère de vérification

29 896 échantillons de position examinés sur le décor, 53 380 contrôles sur les objets mobiles et 201 maillages non lisibles exclus. Les sphères du buste n’incluent pas tous les accessoires.

## Repères dans le code du ski

**Code concerné**  
`GateLeaves.cs` · `PassReader.cs` · `RiderMotion.cs`

**Suites de tests à consulter**  
`SurfaceClearanceTests` · `GroupArrivalTests`

## Repère visuel

![Une capture fixe fait croire à une collision](../images/battantssorbiers.jpg)

Capture de la version corrigée.

[H03 Des piétons se frôlent encore très brièvement](../08-performance-et-validation/h03-des-pietons-se-frolent-encore-tres-brievement.md) · [H05 D’anciens tests imposent un trajet devenu faux](../08-performance-et-validation/h05-d-anciens-tests-imposent-un-trajet-devenu-faux.md)
