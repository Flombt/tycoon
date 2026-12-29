[Sommaire](../README.md) · [03 - Files et croisements](../03-files-et-croisements/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# C02 · Un piéton coupe le virage du précédent

**Circulation** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Amener en même temps une personne du parking et une du quai au coude d’une file. Arrêter la personne de tête juste après le virage.

## Cause ou mécanisme

Le test de direction se fondait sur l’orientation du corps. Après un changement de segment, elle pouvait encore indiquer l’ancienne direction. Un agent arrêté pouvait également disparaître du test de priorité.

## Correction dans Snowlift

Tenir compte des segments d’entrée et de sortie, du rang et de l’occupation réelle de la sortie du virage. Laisser terminer la traversée entamée avant d’admettre le suivant.

## À reprendre dans un autre jeu

Tester une trajectoire à l’arrêt et dans les deux angles du virage. La position et le segment suivi sont plus fiables que l’animation du personnage.

## Critère de vérification

Faire avancer les deux files à vitesses différentes. Mesurer la distance dans les angles, puis vérifier que les deux trajectoires se terminent. De rares rapprochements subsistent ailleurs, voir H03.

## Repères dans le code du ski

**Code concerné**  
`Visitors.cs` · `Bus.cs` · `Parking.cs`

**Suites de tests à consulter**  
`SimHighSaturationTests` · `SimParkingContactTests`

[C01 Les retours de skis immobilisent tout le chalet](../03-files-et-croisements/c01-les-retours-de-skis-immobilisent-tout-le-chalet.md) · [C03 La sortie ouest des guichets coupe le retour au car](../03-files-et-croisements/c03-la-sortie-ouest-des-guichets-coupe-le-retour-au-car.md)
