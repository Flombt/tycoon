[Sommaire](../README.md) · [08 - Performance et validation](../08-performance-et-validation/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# H05 · D’anciens tests imposent un trajet devenu faux

**Méthode** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Exécuter les mêmes suites sur la base historique et sur la version corrigée. Repérer les échecs déjà présents et les tests qui exigent un passage précis par le siège.

## Cause ou mécanisme

Les tests d’un ancien chemin reprenaient parfois ses durées, ses files et sa répartition. Un changement voulu pouvait apparaître comme un échec. À l’inverse, la simple modification du résultat attendu pourrait masquer une régression.

## Correction dans Snowlift

Adapter les hypothèses dépassées et renforcer les garanties qui doivent rester vraies. Ajouter les tests du car à l’identifiant près, les positions de lecteur, l’unicité des paiements et les reprises. Conserver la comparaison avant et après sur un scénario identique.

## À reprendre dans un autre jeu

Vérifier la logique d’une assertion avant de la changer. Exiger une preuve supplémentaire quand une règle de parcours évolue. Différencier les tests permanents des bancs de diagnostic temporaires.

## Critère de vérification

Consulter la liste des cas et l’inventaire des sources. Compter une seule fois les cas rejoués dans plusieurs passes. Les cas du restaurant couvrent dix graines, trois capacités et deux situations de transport.

## Repères dans le code du ski

**Code concerné**  
`GroupArrivalTests.cs` · `DistributionCheck.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `RestaurantEnduranceTests`

[H04 Une capture fixe fait croire à une collision](../08-performance-et-validation/h04-une-capture-fixe-fait-croire-a-une-collision.md)
