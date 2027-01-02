[Sommaire](../README.md) · [03 - Files et croisements](../03-files-et-croisements/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# C01 · Les retours de skis immobilisent tout le chalet

**Blocage** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Charger les files de location jusqu’à six personnes, puis observer une restitution lorsqu’il ne reste plus de paires disponibles.

## Cause ou mécanisme

Le dernier rang se serrait à 55 cm du précédent. L’évitement empêchait ce client de rejoindre sa marque. Sa position bloquait le couloir qui devait libérer le matériel. Dans la reproduction, les 44 ensembles restaient engagés.

## Correction dans Snowlift

Espacer les marques de la file et déplacer le dernier rang pour laisser plus de 57 cm jusqu’au couloir de restitution. Protéger la marche dans les deux coudes du retour.

## À reprendre dans un autre jeu

Dimensionner simultanément la file pleine et le trajet de celui qui libère le stock. Une sortie doit fonctionner même quand toutes les entrées sont saturées.

## Critère de vérification

Observer une restitution puis la première location qu’elle rend possible. Couper les arrivées et exiger zéro paire engagée, zéro personne restante, aucun matériel attribué deux fois.

## Repères dans le code du ski

**Code concerné**  
`Visitors.cs` · `StationLayout.cs` · `Network.cs`

**Suites de tests à consulter**  
`SimEquipmentTests` · `RentalPlay` · `Endurance23Play`

[C02 Un piéton coupe le virage du précédent](../03-files-et-croisements/c02-un-pieton-coupe-le-virage-du-precedent.md)
