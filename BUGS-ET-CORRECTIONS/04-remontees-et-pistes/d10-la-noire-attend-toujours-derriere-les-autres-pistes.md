[Sommaire](../README.md) · [04 - Remontées et pistes](../04-remontees-et-pistes/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# D10 · La Noire attend toujours derrière les autres pistes

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Demander plusieurs passages de la dameuse puis refermer des pistes déjà entretenues. Observer la plus ancienne demande accessible.

## Cause ou mécanisme

Une priorité fondée sur l’ordre fixe des pistes favorise les premières quand les demandes se renouvellent plus vite que le service. La Noire pouvait rester longtemps fermée.

## Correction dans Snowlift

Mémoriser le pas de fermeture et traiter d’abord la plus ancienne demande dont la voie peut être utilisée sans danger. Préserver cet ordre à la sauvegarde.

## À reprendre dans un autre jeu

Sur une voie partagée, distinguer ancienneté et disponibilité. Une demande momentanément inaccessible garde son ancienneté.

## Critère de vérification

Vérifier l’ordre des fermetures successives avant et après reprise, puis la réouverture de la dernière piste. Conserver les protections des skieurs déjà engagés.

## Repères dans le code du ski

**Code concerné**  
`Grooming.cs` · `Network.cs` · `Restore.cs`

**Suites de tests à consulter**  
`GroomingTests` · `GroomingPlay`

[D09 La dameuse ou un skieur bloque la traversée](../04-remontees-et-pistes/d09-la-dameuse-ou-un-skieur-bloque-la-traversee.md)
