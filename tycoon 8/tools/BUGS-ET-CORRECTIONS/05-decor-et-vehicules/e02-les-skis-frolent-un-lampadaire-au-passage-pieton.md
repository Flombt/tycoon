[Sommaire](../README.md) · [05 - Décor et véhicules](../05-decor-et-vehicules/README.md) · [Plan de tests](../09-prevention/01-plan-de-tests-pour-un-autre-jeu.md)

# E02 · Les skis frôlent un lampadaire au passage piéton

**Visuel** · Snowlift Valley 1.2.0

## Pour reproduire ou vérifier

Faire sortir un skieur du parking sur la bande blanche. Reproduire sur la voie opposée avec les skis à la main.

## Cause ou mécanisme

Le centre du piéton passait sur le bon marquage, mais le bras et l’équipement dépassaient dans le volume du mobilier.

## Correction dans Snowlift

Décaler de 13 cm le repère piéton par rapport à celui du passage. Partager la même référence de traversée avec la galerie du garage.

## À reprendre dans un autre jeu

Valider l’encombrement maximal du personnage équipé et garder une marge latérale. La largeur du corps au repos est insuffisante.

## Critère de vérification

Examiner les deux voies, les poses de marche et les deux niveaux du parking. Le contrôle automatique du buste doit être complété par une inspection des objets portés.

## Repères dans le code du ski

**Code concerné**  
`StationLayout.cs` · `GarageLayout.cs` · `Parking.cs` · `Visitors.cs`

**Suites de tests à consulter**  
`SimParkingContactTests` · `SimLayoutTests`

[E01 Le trajet du quai mord sur l’abri ou le filet](../05-decor-et-vehicules/e01-le-trajet-du-quai-mord-sur-l-abri-ou-le-filet.md) · [E03 Une voiture et un piéton se coupent dans le garage](../05-decor-et-vehicules/e03-une-voiture-et-un-pieton-se-coupent-dans-le-garage.md)
