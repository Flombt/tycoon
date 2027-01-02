[Sommaire](../README.md) · [06 - Activités et services](../06-activites-et-services/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# F08 · Les élèves se superposent en classe

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Former un cours complet, conserver un élève au dernier rang puis faire arriver les suivants par l’entrée et la sortie du fil neige.

## Cause ou mécanisme

Le dernier rang empiétait sur l’arrivée et deux élèves rejoignaient leur place par la même diagonale. Le retour des cours partageait une partie du trajet d’accès.

## Correction dans Snowlift

Longer le fond de la classe avant d’entrer par la colonne attribuée. Maintenir 75 cm entre rangées et séparer les voies d’arrivée et de retour.

## À reprendre dans un autre jeu

Vérifier l’occupation réelle de la dernière rangée et tester aussi des groupes incomplets. Une place vide en première ligne ne rend pas visible le défaut du fond.

## Critère de vérification

Suivre un élève au dernier rang et un élève quittant la classe, puis vérifier que le moniteur termine avec son groupe et que le passage reste libre.

## Repères dans le code du ski

**Code concerné**  
`Lessons.cs` · `SurfaceRide.cs` · `Activities.cs`

**Suites de tests à consulter**  
`LessonTests` · `LessonPlay`

[F07 La file des Sorbiers est prise du mauvais côté](../06-activites-et-services/f07-la-file-des-sorbiers-est-prise-du-mauvais-cote.md)
