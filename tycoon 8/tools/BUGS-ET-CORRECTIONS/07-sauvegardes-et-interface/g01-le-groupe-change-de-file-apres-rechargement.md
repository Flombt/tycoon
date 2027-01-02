[Sommaire](../README.md) · [07 - Sauvegardes et interface](../07-sauvegardes-et-interface/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# G01 · Le groupe change de file après rechargement

**Sauvegarde** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Sauvegarder avec des voyageurs à bord, sous l’abri, sur le quai et en route. Recharger à 50, 130 et 420 secondes dans le scénario de groupe.

## Cause ou mécanisme

Les nouveaux états et compteurs n’existaient pas dans le format 15. Une simple reconstruction à partir de la présence du car oublie les personnes déjà déposées et la priorité en cours.

## Correction dans Snowlift

Passer au format 16. Conserver la rotation, les huit compteurs, l’identifiant du groupe et l’alternance. Reconstruire accueil, personnes attendues et retours depuis les visiteurs. Initialiser les données absentes des anciennes parties sans leur attribuer un nouveau trajet.

## À reprendre dans un autre jeu

Séparer les décisions persistantes des quantités dérivées. Tester le chargement à chaque frontière entre deux états, y compris si l’arrêt permanent n’a pas été acheté.

## Critère de vérification

Comparer l’effectif à l’accueil et les compteurs avant et après chaque chargement. Vérifier la commande suivante et les 200 identifiants. Le banc de séries ajoute 954 restaurations de simulation.

## Repères dans le code du ski

**Code concerné**  
`StationSave.cs` · `BusRestore.cs` · `Bus.cs` · `Restore.cs` · `ValleyMigration.cs`

**Suites de tests à consulter**  
`GroupArrivalTests` · `SimRestoreTests`

[G02 Une sauvegarde refuse les repas après une activité directe](../07-sauvegardes-et-interface/g02-une-sauvegarde-refuse-les-repas-apres-une-activite-directe.md)
