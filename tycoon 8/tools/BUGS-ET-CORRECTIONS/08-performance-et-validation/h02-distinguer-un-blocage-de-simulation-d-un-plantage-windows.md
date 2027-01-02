[Sommaire](../README.md) · [08 - Performance et validation](../08-performance-et-validation/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# H02 · Distinguer un blocage de simulation d’un plantage Windows

**Limite** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

En cas de nouvel incident, relever la configuration des caisses et des pistes, l’heure, la dernière action et si la fenêtre continue à réagir. Noter les identifiants encore en attente.

## Cause ou mécanisme

Des attentes circulaires et une dépose dépendante des caisses ont été reproduites. Aucun arrêt brutal du processus n’a été reproduit pendant le parcours Windows final. Sa cause éventuelle reste indéterminée.

## Correction dans Snowlift

Les attentes connues ont été corrigées. Le parcours du lecteur isolé rapproche automatiquement le registre du car des ventes, prêts et retours. En cas de fermeture réelle, conserver le journal du joueur immédiatement après l’incident et une copie de la sauvegarde, sans la modifier.

## À reprendre dans un autre jeu

Comparer le temps du jeu, le dernier mouvement, la dernière vente et l’existence du processus. Une vente ailleurs dans le parc ne prouve pas qu’un groupe précis avance.

## Critère de vérification

Sur la version extraite, exiger une sortie normale du test et le bilan de 200 ventes, 100 prêts et 200 retours. Distinguer une fermeture prévue de l’outil d’un arrêt inattendu.

## Repères dans le code du ski

**Code concerné**  
`DistributionCheck.cs` · `Bus.cs` · `StationSimulation.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `Endurance23Play`

[H01 Le coût de la foule augmente avec chaque nouvel arrivant](../08-performance-et-validation/h01-le-cout-de-la-foule-augmente-avec-chaque-nouvel-arrivant.md) · [H03 Des piétons se frôlent encore très brièvement](../08-performance-et-validation/h03-des-pietons-se-frolent-encore-tres-brievement.md)
